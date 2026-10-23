using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

[Serializable]
public sealed class GardenNeighborOrder
{
    public int id;
    public string kind = "plant", itemId, wish;
    public int count, reward;
    public double createdAt;
    // Tablica próśb (rytm dnia): mieszkaniec i jego termin bezpłatnej wymiany. Prośba Haliny (`current`) ma pusty
    // `resident` i termin w GardenNeighborOrderState.nextSwapAtMs, jak przed tablicą.
    public string resident;
    public double nextSwapAtMs;
}

[Serializable]
public sealed class GardenNeighborOrderState
{
    public GardenNeighborOrder current;
    public int done, seq;
    public double nextSwapAtMs;
    // Gifts are owned inventory entries. Placement has not been migrated yet.
    public string[] giftIds = Array.Empty<string>();
    // Prośby Basi i Zdzisława (addytywnie; stary zapis = pusta tablica). Własny licznik, żeby kolejność próśb Haliny
    // (klucz seed:order:seq) się nie zmieniła.
    public GardenNeighborOrder[] others = Array.Empty<GardenNeighborOrder>();
    public int othersSeq, othersDone;
}

/// <summary>
/// Original voluntary, timeless Halina order from core/garden/orders.js.
/// Currently supports the six migrated flower species. Rewards use source plain prices;
/// fulfillment accepts every quality and consumes the cheapest actual crop lots first.
/// No deadline, friendship bonus, or pretend decoration placement is added.
/// </summary>
public sealed class GardenNeighborOrders : MonoBehaviour
{
    public NativeGarden garden;
    public event Action Changed;
    public string LastGift { get; private set; }

    public const int GiftEvery = 3;
    public const double SwapCooldownMs = 30 * 60000.0;
    public static double SwapWaitMs(GardenNeighborOrderState orders,double nowMs)=>Math.Max(0,(orders?.nextSwapAtMs??0)-nowMs);
    public bool CanSwap(double nowMs=-1){Ensure();return Ready&&SwapWaitMs(garden.state.neighborOrders,nowMs<0?NowMs():nowMs)==0;}
    public double SwapRemainingMs=>Ready?SwapWaitMs(garden.state.neighborOrders,NowMs()):0;
    static readonly string[] Gifts = { "can", "planter", "lantern", "feeder" };
    static readonly string[] Wishes = {
        "na stół dla wnuków", "do wazonu w kuchni", "dla koleżanki z klubu",
        "na parapet", "na niedzielę", "dla sąsiada z naprzeciwka"
    };
    // Source PLANT_IDS is Object.keys(PLANTS), not the Unity bed ordering.
    static readonly string[] SourceFlowerOrder = { "daisy", "pansy", "sunflower", "tulip", "lavender", "rose" };
    bool Ready => garden != null && garden.state != null && garden.state.plants != null && garden.beds != null;

    public GardenNeighborOrder Current
    {
        get { Ensure(); return Ready ? garden.state.neighborOrders.current : null; }
    }

    public GardenNeighborOrderState Orders
    {
        get { Ensure(); return Ready ? garden.state.neighborOrders : null; }
    }

    public void Ensure()
    {
        if (!Ready) return;
        var orders = garden.state.neighborOrders ?? (garden.state.neighborOrders = new GardenNeighborOrderState());
        orders.done = Math.Max(0, orders.done);
        orders.seq = Math.Max(orders.seq, orders.current?.id ?? 0);
        orders.seq = Math.Max(0, orders.seq);
        if (orders.giftIds == null) orders.giftIds = Array.Empty<string>();
        // Unity serializes an unset inline DTO as an all-empty object rather than null.
        // Treat only that authored placeholder as missing; keep real saved requests intact.
        if (orders.current == null || (orders.current.id == 0 && orders.current.count == 0 &&
            string.IsNullOrWhiteSpace(orders.current.itemId))) New();
        orders.others ??= Array.Empty<GardenNeighborOrder>();
        orders.othersSeq = Math.Max(0, orders.othersSeq); orders.othersDone = Math.Max(0, orders.othersDone);
        if (!BoardOpen) return;
        for (int slot = 1; slot < Residents.Length; slot++)
        {
            var order = Other(orders, Residents[slot]);
            if (order == null || order.count <= 0 || string.IsNullOrWhiteSpace(order.itemId)) NewOther(slot);
        }
    }

    // --- Tablica 3 próśb: Halina (slot 0, dawna jedna prośba), Basia i Pan Zdzisław od rozdziału 3 Kroniki. ---
    // Basia bierze 4–6 sztuk na stragan i bukiety (cena × 1,8 + 2), Zdzisław 1–2 kwiaty z trzech najdłuższych upraw
    // „dla motyli” (× 2,5 + 5); Halina bez zmian (× 1,6 + 2). Prośba zabiera najtańsze partie, a stragan płaci za wyborny
    // plon 1,7 × ceny, więc przy 1,4 oddanie kwiatów bywało gorsze od sprzedaży (Docs/Analiza/tablica_prosb_symulacja.py).
    public static readonly string[] Residents = { "halina", "basia", "zdzislaw" };
    public const int BoardChapter = 3;
    public const double BasiaRate = 1.8, ZdzislawRate = 2.5;
    public bool BoardOpen => Ready && garden.state.story != null && garden.state.story.chapter >= BoardChapter;
    int selected;
    public int Selected { get => BoardOpen ? selected : 0; set => selected = Math.Max(0, Math.Min(Residents.Length - 1, value)); }
    static readonly string[] BasiaWishes = { "na bukiety na stragan", "na sobotni targ", "dla klientki z miasta" };
    static readonly string[] ZdzislawWishes = { "dla motyli przy altanie", "do zielnika", "na pokaz w klubie ogrodników" };
    public static string Heading(int slot) => slot == 1 ? "Basia · stragan" : slot == 2 ? "Pan Zdzisław · sąsiad" : "Pani Halina · sąsiadka";
    public static string Letter(int slot) => slot == 1 ? "Kwiaty na stragan i do bukietów.\nWiększe zamówienie, lepsza cena."
        : slot == 2 ? "Kwiaty dla motyli przy altanie.\nMało, ale rzadkie i dobrze płaci." : "Kwiaty dla sąsiadki.\nWybierz chwilę, która Ci pasuje.\nProśbę możesz wymienić.";
    public static string ResidentName(int slot) => slot == 1 ? "Basia" : slot == 2 ? "Pan Zdzisław" : "Halina";

    static GardenNeighborOrder Other(GardenNeighborOrderState orders, string resident)
    {
        foreach (var order in orders?.others ?? Array.Empty<GardenNeighborOrder>()) if (order != null && order.resident == resident) return order;
        return null;
    }

    public GardenNeighborOrder SlotOrder(int slot)
    {
        Ensure();
        if (!Ready || slot <= 0) return Ready ? garden.state.neighborOrders.current : null;
        return BoardOpen && slot < Residents.Length ? Other(garden.state.neighborOrders, Residents[slot]) : null;
    }

    public GardenNeighborOrder NewOther(int slot, double nowMs = -1)
    {
        if (!Ready || slot <= 0 || slot >= Residents.Length) return null;
        var orders = garden.state.neighborOrders;
        var pool = KnownFlowers();
        if (pool.Count == 0 || orders.othersSeq == int.MaxValue) return null;
        // Zdzisław: tylko trzy najdłużej rosnące znane kwiaty (prośba „na później”, nie z jednej sesji).
        if (slot == 2) { pool.Sort((a, b) => b.growMinutes.CompareTo(a.growMinutes)); if (pool.Count > 3) pool.RemoveRange(3, pool.Count - 3); }
        orders.othersSeq++;
        string resident = Residents[slot];
        var rng = new EmberGardenRng(EmberGardenRng.HashString(garden.state.seed.ToString(CultureInfo.InvariantCulture) + ":order:" + resident + ":" + orders.othersSeq.ToString(CultureInfo.InvariantCulture)));
        var pick = pool[Math.Min(pool.Count - 1, (int)(rng.Next() * pool.Count))];
        int count = slot == 1 ? rng.Int(4, 6) : rng.Int(1, 2);
        double price = Math.Max(1, pick.productPrice);
        int reward = slot == 1 ? (int)Math.Floor(price * count * BasiaRate + .5) + 2 : (int)Math.Floor(price * count * ZdzislawRate + .5) + 5;
        var old = Other(orders, resident);
        var order = new GardenNeighborOrder {
            id = orders.othersSeq, itemId = pick.id, count = count, reward = reward, resident = resident,
            wish = rng.Pick(slot == 1 ? BasiaWishes : ZdzislawWishes), createdAt = nowMs < 0 ? NowMs() : nowMs,
            nextSwapAtMs = old?.nextSwapAtMs ?? 0
        };
        var list = new List<GardenNeighborOrder>();
        foreach (var other in orders.others ?? Array.Empty<GardenNeighborOrder>()) if (other != null && other.resident != resident) list.Add(other);
        list.Add(order);
        orders.others = list.ToArray();
        return order;
    }

    public int HaveFor(int slot)
    {
        var order = SlotOrder(slot);
        return order == null || order.count <= 0 || string.IsNullOrWhiteSpace(order.itemId) ? 0 : garden.InventoryCount(order.itemId);
    }

    public bool CanFulfillSlot(int slot)
    {
        var order = SlotOrder(slot);
        return order != null && order.kind == "plant" && order.count > 0 && HaveFor(slot) >= order.count;
    }

    public string ItemNameFor(int slot) { var order = SlotOrder(slot); return order == null ? "" : ProductName(order.itemId); }

    public double SwapWaitSlotMs(int slot, double nowMs)
    {
        if (slot <= 0) return SwapWaitMs(garden?.state?.neighborOrders, nowMs);
        var order = SlotOrder(slot);
        return order == null ? 0 : Math.Max(0, order.nextSwapAtMs - nowMs);
    }
    public double SwapRemainingSlotMs(int slot) => Ready ? SwapWaitSlotMs(slot, NowMs()) : 0;

    public GardenNeighborOrder SwapSlot(int slot, double nowMs = -1)
    {
        if (slot <= 0) return Swap(nowMs);
        Ensure();
        if (!Ready || !BoardOpen) return null;
        nowMs = nowMs < 0 ? NowMs() : nowMs;
        if (!GardenCultivationClock.ValidTimestamp(nowMs) || nowMs > GardenCultivationClock.MaxTimestampMs - SwapCooldownMs) return null;
        if (SwapWaitSlotMs(slot, nowMs) > 0) { garden.Status(ResidentName(slot) + ": następną prośbę wymienisz bezpłatnie po 30 minutach od poprzedniej wymiany."); return null; }
        var next = NewOther(slot, nowMs);
        if (next == null) return null;
        next.nextSwapAtMs = nowMs + SwapCooldownMs;
        garden.RefreshState();
        garden.Status(ResidentName(slot) + " ma inną prośbę. Kolejna bezpłatna wymiana za 30 minut.");
        Changed?.Invoke();
        return next;
    }

    public bool FulfillSlot(int slot, double nowMs = -1)
    {
        if (slot <= 0) return Fulfill(nowMs);
        if (!CanFulfillSlot(slot)) { if (garden != null) garden.Status("Zbierz kwiaty dla: " + ResidentName(slot) + ". Ta prośba nie ma terminu."); return false; }
        var orders = garden.state.neighborOrders;
        var finished = SlotOrder(slot);
        if (!garden.ConsumeProducts(finished.itemId, finished.count)) return false;
        orders.othersDone++;
        garden.AddCarePoints(15);
        NewOther(slot, nowMs);
        garden.story?.Record("order", 1);
        garden.RefreshState();
        garden.Reward(garden.halina != null ? garden.halina.position : garden.transform.position, finished.reward);
        garden.Status("Dziękuję! " + ResidentName(slot) + " " + (slot == 1 ? "zapłaciła " : "zapłacił ") + finished.reward + " monet.");
        Changed?.Invoke();
        return true;
    }

    public GardenNeighborOrder New(double nowMs = -1)
    {
        if (!Ready) return null;
        var orders = garden.state.neighborOrders ?? (garden.state.neighborOrders = new GardenNeighborOrderState());
        var pool = KnownFlowers();
        if (pool.Count == 0 || orders.seq == int.MaxValue) return null;
        orders.seq = Math.Max(0, orders.seq) + 1;
        string randomKey = garden.state.seed.ToString(CultureInfo.InvariantCulture) + ":order:" + orders.seq.ToString(CultureInfo.InvariantCulture);
        var rng = new EmberGardenRng(EmberGardenRng.HashString(randomKey));
        double remaining = rng.Next() * pool.Count * 3;
        PlantRule pick = pool[0];
        foreach (var flower in pool)
        {
            remaining -= 3;
            if (remaining <= 0) { pick = flower; break; }
        }
        int count = rng.Int(2, 3);
        // JavaScript Math.round for positive amounts rounds halves upward.
        int reward = (int)Math.Floor(Math.Max(1, pick.productPrice) * count * 1.6 + .5) + 2;
        orders.current = new GardenNeighborOrder {
            id = orders.seq, itemId = pick.id, count = count, reward = reward,
            wish = rng.Pick(Wishes), createdAt = nowMs < 0 ? NowMs() : nowMs
        };
        return orders.current;
    }

    List<PlantRule> KnownFlowers()
    {
        var pool = new List<PlantRule>();
        foreach (string id in SourceFlowerOrder)
        {
            bool known = garden.CanGrowSpecies(id);
            if (!known) continue;
            var rule=garden.RuleForSpecies(id);if(rule!=null)pool.Add(rule);
        }
        return pool;
    }

    public GardenNeighborOrder Swap(double nowMs = -1)
    {
        Ensure();
        if(!Ready)return null;
        nowMs=nowMs<0?NowMs():nowMs;
        if(!GardenCultivationClock.ValidTimestamp(nowMs)||nowMs>GardenCultivationClock.MaxTimestampMs-SwapCooldownMs)return null;
        if(!CanSwap(nowMs)){garden.Status("Następną prośbę Haliny wymienisz bezpłatnie po upływie 30 minut od poprzedniej wymiany.");return null;}
        var next = New(nowMs);
        if (next == null) return null;
        garden.state.neighborOrders.nextSwapAtMs=nowMs+SwapCooldownMs;
        LastGift = null;
        garden.RefreshState();
        garden.Status("Halina ma inną prośbę. Kolejna bezpłatna wymiana za 30 minut.");
        Changed?.Invoke();
        return next;
    }

    public int Have()
    {
        var order = Current;
        if (order == null || order.count <= 0 || string.IsNullOrWhiteSpace(order.itemId)) return 0;
        return garden.InventoryCount(order.itemId);
    }

    public bool CanFulfill()
    {
        var order = Current;
        return order != null && order.kind == "plant" && order.count > 0 && Have() >= order.count;
    }

    public bool Fulfill(double nowMs = -1)
    {
        if (!CanFulfill())
        {
            if (garden != null) garden.Status("Zbierz kwiaty dla Haliny. Ta prośba nie ma terminu.");
            return false;
        }
        var orders = garden.state.neighborOrders;
        var finished = orders.current;
        if(!garden.ConsumeProducts(finished.itemId,finished.count))return false;
        orders.done++;
        garden.AddCarePoints(15);
        LastGift = orders.done % GiftEvery == 0 ? Gifts[(orders.done / GiftEvery - 1) % Gifts.Length] : null;
        if (LastGift != null)
        {
            var owned = new List<string>(orders.giftIds ?? Array.Empty<string>()) { LastGift };
            orders.giftIds = owned.ToArray();
        }
        orders.current = null;
        New(nowMs);
        garden.story?.Record("order", 1);
        // Save new order and consumed stock before starting visual coin flights.
        garden.RefreshState();
        garden.Reward(garden.halina != null ? garden.halina.position : garden.transform.position, finished.reward);
        garden.Status("Dziękuję! Halina zapłaciła " + finished.reward + " monet." +
            (LastGift == null ? "" : " Prezent zapisano w Twoich zasobach: " + GiftName(LastGift) + "."));
        Changed?.Invoke();
        return true;
    }

    public string ItemName()
    {
        var order = Current;
        return order == null ? "" : ProductName(order.itemId);
    }

    public string Text()
    {
        var order = Current;
        return order == null ? "" : order.count + " × " + ProductName(order.itemId).ToLowerInvariant() + " " + order.wish;
    }

    public static string ProductName(string id)
    {
        return id switch {
            "daisy" => "Bukiet stokrotek", "pansy" => "Bukiet bratków", "sunflower" => "Głowa słonecznika",
            "tulip" => "Bukiet tulipanów", "lavender" => "Wiązka lawendy", "rose" => "Płatki różane", _ => id
        };
    }

    public static string GiftName(string id)
    {
        return id switch { "can" => "konewka", "planter" => "donica", "lantern" => "latarenka", "feeder" => "karmnik", _ => id };
    }

    static double NowMs() => (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds;
}
