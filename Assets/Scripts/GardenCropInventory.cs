using System;
using System.Collections.Generic;

[Serializable]
public sealed class GardenCropLot
{
    public string quality = "plain", color;
    public int count;
    public bool ageKnown;
    public double harvestedAtMs;
}

[Serializable]
public sealed class GardenCropSelection
{
    public string species, quality = "plain", color;
    public GardenCropSelection() { }
    public GardenCropSelection(string species, string quality, string color)
    { this.species = species; this.quality = quality; this.color = EmptyColor(color); }
    public static string EmptyColor(string color) => string.IsNullOrEmpty(color) ? null : color;
}

public readonly struct GardenHarvestReceipt
{
    public readonly string species, quality, color;
    public readonly int count;
    public readonly double harvestedAtMs;
    public GardenHarvestReceipt(string species, string quality, string color, int count, double at)
    { this.species = species; this.quality = quality; this.color = color; this.count = count; harvestedAtMs = at; }
}

/// <summary>
/// One authoritative lot per species/quality/color. GardenStock.inventory remains a
/// validated compatibility mirror of the lot sum; all crop mutations occur here.
/// Existing saves migrate once to plain lots with unknown age. Seeds keep their owner.
/// </summary>
public static class GardenCropInventory
{
    public static readonly string[] Qualities = { "weak", "plain", "fine", "grand" };
    public static bool KnownQuality(string quality) => Array.IndexOf(Qualities, quality) >= 0;
    public static string QualityName(string quality) => quality == "weak" ? "słaby" : quality == "fine" ? "ładny" : quality == "grand" ? "okazały" : "zwykły";
    public static string QualityPlural(string quality) => quality == "weak" ? "Słabe" : quality == "fine" ? "Ładne" : quality == "grand" ? "Okazałe" : "Zwykłe";

    public static void Ensure(GardenStock stock)
    {
        if (stock == null) throw new ArgumentNullException(nameof(stock));
        if (stock.inventory < 0 || stock.seeds < 0) throw new FormatException("Invalid legacy stock counters.");
        // Unity JSON maps null/missing arrays to empty arrays. Presence must therefore
        // be explicit; an empty uninitialized legacy array must not erase its inventory.
        if (stock.lotsInitialized) return;
        if (stock.lots == null || stock.lots.Length == 0)
            stock.lots = stock.inventory > 0 ? new[] { new GardenCropLot { quality = "plain", count = stock.inventory } } : Array.Empty<GardenCropLot>();
        else
        {
            long existing = 0; foreach (var lot in stock.lots) { if (lot == null) throw new FormatException("Missing crop metadata."); existing += lot.count; }
            if (existing != stock.inventory) throw new FormatException("Uninitialized crop metadata has an inconsistent aggregate.");
        }
        Sync(stock);
    }
    public static void Ensure(UnityGardenSave save)
    {
        bool perBed = save.stock == null;
        if (save.stock != null && save.stock.Length == 0)
            foreach (var plant in save.plants ?? Array.Empty<GardenPlantState>()) if(plant!=null)perBed |= plant.inventory > 0 || plant.seeds > 0;
        if (perBed)
        {
            var stocks = new List<GardenStock>();
            foreach (var plant in save.plants ?? Array.Empty<GardenPlantState>())
            {
                if(plant==null)continue;
                var stock = stocks.Find(item => item.species == plant.species);
                if (stock == null) { stock = new GardenStock { species = plant.species }; stocks.Add(stock); }
                stock.inventory = (int)Math.Min(int.MaxValue, (long)stock.inventory + Math.Max(0, plant.inventory));
                stock.seeds = (int)Math.Min(int.MaxValue, (long)stock.seeds + Math.Max(0, plant.seeds));
                plant.inventory = plant.seeds = 0;
            }
            save.stock = stocks.ToArray();
        }
        foreach (var stock in save.stock) Ensure(stock);
    }
    public static void Sync(GardenStock stock)
    {
        long sum = 0;
        foreach (var lot in stock.lots ?? Array.Empty<GardenCropLot>()) sum += lot.count;
        if (sum < 0 || sum > int.MaxValue) throw new InvalidOperationException("Crop stock exceeds its supported total.");
        stock.inventory = (int)sum;
        stock.lotsInitialized = true;
    }
    static GardenStock Find(UnityGardenSave save, string species)
    { foreach (var stock in save.stock ?? Array.Empty<GardenStock>()) if (stock.species == species) return stock; return null; }
    static bool Same(GardenCropLot lot, GardenCropSelection selection) => lot.quality == selection.quality &&
        GardenCropSelection.EmptyColor(lot.color) == GardenCropSelection.EmptyColor(selection.color);
    public static GardenCropLot FindLot(GardenStock stock, GardenCropSelection selection)
    { if (stock == null) return null; Ensure(stock); foreach (var lot in stock.lots) if (Same(lot, selection)) return lot; return null; }
    public static int Count(UnityGardenSave save, GardenCropSelection selection) => FindLot(Find(save, selection.species), selection)?.count ?? 0;

    public static bool Add(GardenStock stock, int count, string quality = "plain", string color = null, double harvestedAtMs = -1)
    {
        if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
        if (!KnownQuality(quality)) throw new ArgumentException("Unknown crop quality.", nameof(quality));
        Ensure(stock);
        if ((long)stock.inventory + count > int.MaxValue) return false;
        if (count == 0) return true;
        bool known = GardenCultivationClock.ValidTimestamp(harvestedAtMs);
        color = GardenCropSelection.EmptyColor(color);
        var selection = new GardenCropSelection(stock.species, quality, color);
        var lot = FindLot(stock, selection);
        if (lot == null)
        {
            lot = new GardenCropLot { count = count, quality = quality, color = color, ageKnown = known, harvestedAtMs = known ? harvestedAtMs : 0 };
            Array.Resize(ref stock.lots, stock.lots.Length + 1); stock.lots[^1] = lot;
        }
        else
        {
            lot.count += count;
            // Same as source addToInventory: mixed stacks retain the oldest known age;
            // any unknown legacy age keeps the merged age unknown.
            if (lot.ageKnown && known) lot.harvestedAtMs = Math.Min(lot.harvestedAtMs, harvestedAtMs);
            else { lot.ageKnown = false; lot.harvestedAtMs = 0; }
        }
        Sync(stock); return true;
    }
    public static int UnitPrice(PlantRule rule, GardenCropLot lot) => (int)GardenCultivationRules.ItemUnitPrice(rule.productPrice, lot.quality);
    static int[] CheapestIndices(GardenStock stock, PlantRule rule)
    {
        var indices = new List<int>(); for (int i = 0; i < stock.lots.Length; i++) indices.Add(i);
        indices.Sort((a, b) => { int price = UnitPrice(rule, stock.lots[a]).CompareTo(UnitPrice(rule, stock.lots[b])); return price != 0 ? price : a.CompareTo(b); });
        return indices.ToArray();
    }
    public static bool ConsumeCheapest(GardenStock stock, PlantRule rule, int count)
    {
        if (count < 0 || stock == null || rule == null) return false;
        Ensure(stock); if (stock.inventory < count) return false;
        int left = count;
        foreach (int index in CheapestIndices(stock, rule)) { int take = Math.Min(left, stock.lots[index].count); stock.lots[index].count -= take; left -= take; if (left == 0) break; }
        RemoveEmpty(stock); return true;
    }
    /// <summary>Atomically removes count units of one exact lot (species/quality/color); nothing changes on failure.</summary>
    public static bool Take(UnityGardenSave save, GardenCropSelection selection, int count)
    {
        if (save == null || selection == null || count < 1 || string.IsNullOrEmpty(selection.species)) return false;
        var stock = Find(save, selection.species); var lot = FindLot(stock, selection);
        if (lot == null || lot.count < count) return false;
        lot.count -= count; RemoveEmpty(stock); return true;
    }
    static void RemoveEmpty(GardenStock stock)
    { var kept = new List<GardenCropLot>(); foreach (var lot in stock.lots) if (lot.count > 0) kept.Add(lot); stock.lots = kept.ToArray(); Sync(stock); }

    public static GardenCropSelection[] Choices(UnityGardenSave save, PlantRule rule)
    {
        var stock = Find(save, rule.id); if (stock == null) return Array.Empty<GardenCropSelection>(); Ensure(stock);
        var result = new List<GardenCropSelection>();
        foreach (int index in CheapestIndices(stock, rule)) { var lot = stock.lots[index]; if (lot.count > 0) result.Add(new GardenCropSelection(rule.id, lot.quality, lot.color)); }
        return result.ToArray();
    }
    static bool SameSelection(GardenCropSelection a, GardenCropSelection b) => a.species == b.species && a.quality == b.quality &&
        GardenCropSelection.EmptyColor(a.color) == GardenCropSelection.EmptyColor(b.color);
    public static bool TryDefaultSelection(UnityGardenSave save, Func<string, PlantRule> rules, string[] species, out GardenCropSelection[] selections)
    {
        var chosen = new List<GardenCropSelection>(); selections = null;
        foreach (string id in species)
        {
            var rule = rules(id); if (rule == null) return false;
            GardenCropSelection pick = null;
            foreach (var choice in Choices(save, rule))
            {
                int used = 0; foreach (var prior in chosen) if (SameSelection(prior, choice)) used++;
                if (Count(save, choice) > used) { pick = choice; break; }
            }
            if (pick == null) return false; chosen.Add(pick);
        }
        selections = chosen.ToArray(); return true;
    }
    public static bool TrySelect(UnityGardenSave save, GardenCropSelection[] selections, bool consume, out GardenCropLot[] taken)
    {
        taken = null; if (selections == null) return false;
        var unique = new List<GardenCropSelection>(); var counts = new List<int>(); var stocks = new List<GardenStock>(); var lots = new List<GardenCropLot>();
        foreach (var selection in selections)
        {
            if (selection == null || string.IsNullOrEmpty(selection.species) || !KnownQuality(selection.quality)) return false;
            int index = unique.FindIndex(prior => SameSelection(prior, selection));
            if (index < 0)
            {
                var stock = Find(save, selection.species); var lot = FindLot(stock, selection); if (lot == null) return false;
                unique.Add(selection); counts.Add(1); stocks.Add(stock); lots.Add(lot);
            }
            else counts[index]++;
        }
        for (int i = 0; i < unique.Count; i++) if (lots[i].count < counts[i]) return false;
        taken = new GardenCropLot[unique.Count];
        for (int i = 0; i < unique.Count; i++)
        {
            var lot = lots[i]; taken[i] = new GardenCropLot { quality = lot.quality, color = lot.color, count = counts[i], ageKnown = lot.ageKnown, harvestedAtMs = lot.harvestedAtMs };
            if (consume) lot.count -= counts[i];
        }
        if (consume) foreach (var stock in stocks) RemoveEmpty(stock);
        return true;
    }
    public static string Summary(GardenStock stock)
    {
        Ensure(stock); var text = new List<string>();
        foreach (string quality in Qualities)
        {
            int count = 0; foreach (var lot in stock.lots) if (lot.quality == quality) count += lot.count;
            if (count > 0) text.Add(QualityPlural(quality) + " ×" + count);
        }
        return string.Join(" · ", text);
    }
}

/// <summary>Persisted IDs and care history for actual new crop cycles; old unknown history remains plain.</summary>
public static class GardenHarvestState
{
    public static void Ensure(UnityGardenSave save, double nowMs)
    {
        long largest = 0; foreach (var plant in save.plants) largest = Math.Max(largest, plant.cycleId);
        save.nextPlantCycleId = Math.Max(1, Math.Max(save.nextPlantCycleId, largest == long.MaxValue ? long.MaxValue : largest + 1));
        foreach (var plant in save.plants) if (plant.planted && plant.cycleId == 0)
        {
            plant.cycleId = Allocate(save); plant.plantedAtMs = nowMs; plant.careTracked = false;
        }
    }
    public static long Allocate(UnityGardenSave save)
    {
        if (save.nextPlantCycleId < 1 || save.nextPlantCycleId == long.MaxValue) throw new InvalidOperationException("Crop cycle identifiers exhausted.");
        return save.nextPlantCycleId++;
    }
    public static void Begin(UnityGardenSave save, GardenPlantState plant, double nowMs, bool regrow = false)
    {
        plant.cycleId = Allocate(save); plant.plantedAtMs = nowMs; plant.careTracked = true;
        plant.stress = plant.stressTotal = plant.rainMm = plant.readyAtMs = 0; plant.stressKind = null; plant.watered = 0;
        plant.weak = false;
        // Source perennial reset clears weakness, but does not clear nibbled/hardened.
        if (!regrow) plant.nibbled = plant.hardened = false;
    }
}
