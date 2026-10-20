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
}

[Serializable]
public sealed class GardenNeighborOrderState
{
    public GardenNeighborOrder current;
    public int done, seq;
    // Czas ostatniej wymiany prośby (ms UTC). 0 = wymiana dostępna; pole addytywne w zapisie.
    public double lastSwapAtMs;
    // Gifts are owned inventory entries. Placement has not been migrated yet.
    public string[] giftIds = Array.Empty<string>();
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
    // Jedna darmowa wymiana prośby na 30 min (audyt B4; jak odstęp po odrzuceniu zamówienia w grach farmerskich).
    // Bez tego wymiana do skutku na stokrotki dawała +15 punktów co kilka dotknięć.
    public const double SwapCooldownMs = 30 * 60 * 1000;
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

    /// <summary>Czy wymiana jest dostępna. Zegar cofnięty przed ostatnią wymianę traktujemy jak naprawę zegara.</summary>
    public static bool CanSwapAt(GardenNeighborOrderState orders, double nowMs) =>
        orders == null || orders.lastSwapAtMs <= 0 || nowMs < orders.lastSwapAtMs || nowMs >= orders.lastSwapAtMs + SwapCooldownMs;

    /// <summary>Pełne minuty (w górę) do następnej wymiany; 0, gdy wymiana jest dostępna.</summary>
    public static int SwapMinutesLeft(GardenNeighborOrderState orders, double nowMs) =>
        CanSwapAt(orders, nowMs) ? 0 : (int)Math.Ceiling((orders.lastSwapAtMs + SwapCooldownMs - nowMs) / 60000.0);

    public bool CanSwap(double nowMs = -1) => Ready && CanSwapAt(Orders, nowMs < 0 ? NowMs() : nowMs);

    public int MinutesToSwap(double nowMs = -1) => Ready ? SwapMinutesLeft(Orders, nowMs < 0 ? NowMs() : nowMs) : 0;

    public GardenNeighborOrder Swap(double nowMs = -1)
    {
        Ensure();
        if (!Ready) return null;
        if (nowMs < 0) nowMs = NowMs();
        if (!CanSwapAt(garden.state.neighborOrders, nowMs))
        {
            garden.Status("Halina zastanawia się nad nową prośbą. Wymiana za " + SwapMinutesLeft(garden.state.neighborOrders, nowMs) + " min.");
            return null;
        }
        var next = New(nowMs);
        if (next == null) return null;
        garden.state.neighborOrders.lastSwapAtMs = nowMs;
        LastGift = null;
        garden.RefreshState();
        garden.Status("Nowa prośba Haliny. Kolejną wymianę zaproponuje za 30 min.");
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
