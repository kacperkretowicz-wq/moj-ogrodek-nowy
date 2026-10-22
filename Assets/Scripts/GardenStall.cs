using System;

[Serializable]
public sealed class GardenStallState
{
    // seq: number of the offer the stall currently shows. A sale accepts only the current
    // number and advances it, so a double tap or a stale panel cannot pay a second time.
    public int seq, served, coinsEarned;
    public bool firstSale;
    public string lastCustomer;
}

// Runtime only: reopening the sale panel starts a new visit; buying/switching tabs does not.
public sealed class GardenStallVisit
{
    public readonly string customer;
    public bool served { get; private set; }
    public GardenStallVisit(string customer) { this.customer = customer; }
    public bool Serve() { if (served) return false; served = true; return true; }
}

/// <summary>Price and amount shown to the player before confirmation.</summary>
public readonly struct GardenStallOffer
{
    public readonly int seq, count, unitPrice, available;
    public readonly long total;
    public readonly GardenCropSelection selection;
    public readonly string customer;
    public GardenStallOffer(int seq, GardenCropSelection selection, int count, int available, int unitPrice, string customer)
    {
        this.seq = seq; this.selection = selection; this.count = count; this.available = available;
        this.unitPrice = unitPrice; total = (long)unitPrice * count; this.customer = customer;
    }
    public bool Valid => selection != null && count > 0 && count <= available && unitPrice > 0;
}

public readonly struct GardenStallReceipt
{
    public readonly bool ok, firstSale, servedCustomer;
    public readonly string message;
    public readonly GardenStallOffer offer;
    public GardenStallReceipt(bool ok, string message, GardenStallOffer offer, bool firstSale, bool servedCustomer = false)
    { this.ok = ok; this.message = message; this.offer = offer; this.firstSale = firstSale; this.servedCustomer = servedCustomer; }
    public long total => ok ? offer.total : 0;
}

/// <summary>
/// T14 basic stall: the player sells one chosen crop lot (species, quality, color) in a chosen
/// amount to a named customer. Price = catalog product price x quality multiplier, the same rule
/// as the basket (GardenCropInventory.UnitPrice); no mockup prices and no extra premium.
/// One accepted offer consumes the crops and pays exactly once; the first sale is a one-time
/// tutorial quest flag. NativeGarden owns the call, story events and saving.
/// </summary>
public static class GardenStall
{
    public const string FirstCustomer = "basia";
    public static string CustomerName(string id) => id == FirstCustomer ? "Basia zza płotu" : id ?? "";
    // Polish plural of "moneta": 1 moneta, 2-4 monety (except 12-14), otherwise monet.
    public static string Monety(long n)
    {
        long r = Math.Abs(n) % 100, d = Math.Abs(n) % 10;
        if (n == 1) return "moneta";
        return d >= 2 && d <= 4 && (r < 12 || r > 14) ? "monety" : "monet";
    }

    public static GardenStallState Ensure(UnityGardenSave save)
    {
        if (save == null) throw new ArgumentNullException(nameof(save));
        var stall = save.stall ??= new GardenStallState();
        stall.seq = Math.Max(0, stall.seq); stall.served = Math.Max(0, stall.served); stall.coinsEarned = Math.Max(0, stall.coinsEarned);
        // A legacy or hand-edited save that already counts a served customer has had its first sale.
        if (stall.served > 0) stall.firstSale = true;
        return stall;
    }

    public static GardenStallOffer Quote(UnityGardenSave save, Func<string, PlantRule> rules, GardenCropSelection selection, int count, string customer)
    {
        var stall = Ensure(save);
        var rule = selection == null || rules == null ? null : rules(selection.species);
        var stock = rule == null ? null : FindStock(save, selection.species);
        var lot = GardenCropInventory.FindLot(stock, selection);
        if (rule == null || lot == null || lot.count < 1) return new GardenStallOffer(stall.seq, selection, 0, 0, 0, customer);
        return new GardenStallOffer(stall.seq, selection, count, lot.count, GardenCropInventory.UnitPrice(rule, lot), customer);
    }

    public static bool Sell(UnityGardenSave save, Func<string, PlantRule> rules, GardenStallOffer offer, out GardenStallReceipt receipt, GardenStallVisit visit = null)
    {
        var stall = Ensure(save);
        if (offer.seq != stall.seq) return Fail(offer, "Ta oferta jest już nieaktualna. Sprawdź stragan jeszcze raz.", out receipt);
        if (offer.selection == null || offer.count < 1) return Fail(offer, "Wybierz plony i liczbę sztuk.", out receipt);
        if (visit != null && visit.customer != offer.customer) return Fail(offer, "Ta oferta jest dla innego klienta. Otwórz jego stragan.", out receipt);
        var now = Quote(save, rules, offer.selection, offer.count, offer.customer);
        if (now.available < offer.count) return Fail(offer, "W koszyku nie ma już tylu plonów.", out receipt);
        if (now.unitPrice != offer.unitPrice) return Fail(offer, "Cena się zmieniła. Sprawdź nową kwotę przed sprzedażą.", out receipt);
        if (now.total > int.MaxValue - (long)save.coins) return Fail(offer, "Ta sprzedaż przekracza limit monet.", out receipt);
        if (!GardenCropInventory.Take(save, offer.selection, offer.count)) return Fail(offer, "Nie udało się wziąć plonów z koszyka.", out receipt);
        save.coins += (int)now.total;
        stall.seq = stall.seq == int.MaxValue ? 0 : stall.seq + 1;
        bool served = visit != null && visit.Serve();
        if (served) stall.served = stall.served == int.MaxValue ? int.MaxValue : stall.served + 1;
        stall.coinsEarned = (int)Math.Min(int.MaxValue, (long)stall.coinsEarned + now.total);
        bool first = !stall.firstSale;
        stall.firstSale = true;
        stall.lastCustomer = offer.customer;
        receipt = new GardenStallReceipt(true, CustomerName(offer.customer) + " kupuje " + now.count + " szt. za " + now.total + " " + Monety(now.total) + ".", now, first, served);
        return true;
    }

    static bool Fail(GardenStallOffer offer, string message, out GardenStallReceipt receipt)
    { receipt = new GardenStallReceipt(false, message, offer, false); return false; }

    static GardenStock FindStock(UnityGardenSave save, string species)
    { foreach (var stock in save.stock ?? Array.Empty<GardenStock>()) if (stock != null && stock.species == species) return stock; return null; }
}
