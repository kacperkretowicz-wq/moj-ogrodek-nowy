using System;
using System.Collections.Generic;

// Potwierdzenie już zaksięgowanego prezentu dnia (monety i nasiona są w zapisie przed pokazem).
public sealed class GardenDailyGiftReceipt
{
    public readonly int number,coins,seeds;
    public readonly string species;
    public GardenDailyGiftReceipt(int number,int coins,string species,int seeds){this.number=number;this.coins=Math.Max(0,coins);this.species=species??"";this.seeds=Math.Max(0,seeds);}
}

/// <summary>
/// Rytm dnia (ANALIZA_GATUNKU rozdz. 3 p.8): prezent raz na dzień ogrodu, bez serii do stracenia. „Dzień” to 20 h od
/// poprzedniego odbioru, jak u królika (GuestAvailable), a nie północ: cofnięcie zegara przez północ ani zmiana strefy
/// nie dają drugiego prezentu, a „poranny” jest tylko w tekście. Od odebranego rozdziału 1 Kroniki, żeby nie przerywać
/// samouczka. Nasiona są gatunku, który gracz już uprawia: „Posadź” najpierw zużywa nasiona ze Spiżarni, także innego
/// gatunku, więc obca paczka zajęłaby rabatę (Docs/Analiza/rytm_dnia_symulacja.py).
/// </summary>
public static class GardenDailyGift
{
    public const double CooldownMs = 20 * 3600000.0;
    public const int Seeds = 2;
    public static int Coins(int level) => 15 + 5 * Math.Max(1, Math.Min(10, level));
    public static bool Unlocked(UnityGardenSave save) => save?.story != null && save.story.chapter >= 1;
    public static bool Ready(double lastAtMs, double nowMs) =>
        GardenCultivationClock.Finite(nowMs) && nowMs >= 0 && GardenCultivationClock.Finite(lastAtMs) && lastAtMs >= 0 &&
        (lastAtMs == 0 || nowMs - lastAtMs >= CooldownMs);
    public static bool Available(UnityGardenSave save, double nowMs) => save != null && Unlocked(save) && Ready(save.lastDailyGiftAtMs, nowMs);
    public static double WaitMs(UnityGardenSave save, double nowMs) =>
        save == null || save.lastDailyGiftAtMs <= 0 || !GardenCultivationClock.Finite(nowMs) ? 0 : Math.Max(0, save.lastDailyGiftAtMs + CooldownMs - nowMs);

    // Najczęstszy gatunek rabat, który można sadzić i który kosztuje (stokrotka bywa gratis); remis — pierwszy alfabetycznie.
    public static string Species(UnityGardenSave save, Predicate<string> canGrow, Func<string, PlantRule> rule)
    {
        if (save?.plants == null || canGrow == null || rule == null) return null;
        var count = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var plant in save.plants)
        {
            string id = plant?.species;
            if (string.IsNullOrWhiteSpace(id) || !canGrow(id) || (rule(id)?.seedPrice ?? 0) <= 0) continue;
            count[id] = count.TryGetValue(id, out int n) ? n + 1 : 1;
        }
        string best = null;
        foreach (var pair in count)
            if (best == null || pair.Value > count[best] || pair.Value == count[best] && string.CompareOrdinal(pair.Key, best) < 0) best = pair.Key;
        return best;
    }

    // Jedna transakcja: monety, nasiona, czas odbioru i licznik w zapisie. Bez gatunku do sadzenia — same monety.
    public static GardenDailyGiftReceipt Claim(UnityGardenSave save, double nowMs, int level, Predicate<string> canGrow, Func<string, PlantRule> rule)
    {
        if (!GardenCultivationClock.ValidTimestamp(nowMs) || !Available(save, nowMs)) return null;
        int coins = Coins(level);
        if (coins > int.MaxValue - save.coins || save.dailyGifts == int.MaxValue) return null;
        string species = Species(save, canGrow, rule);
        if (species != null)
        {
            save.stock ??= Array.Empty<GardenStock>();
            GardenStock stock = null;
            foreach (var existing in save.stock) if (existing != null && existing.species == species) { stock = existing; break; }
            if (stock == null) { stock = new GardenStock { species = species, lots = Array.Empty<GardenCropLot>(), lotsInitialized = true }; Array.Resize(ref save.stock, save.stock.Length + 1); save.stock[^1] = stock; }
            stock.seeds = (int)Math.Min(int.MaxValue, (long)stock.seeds + Seeds);
        }
        save.coins += coins;
        save.lastDailyGiftAtMs = nowMs;
        save.dailyGifts = Math.Max(0, save.dailyGifts) + 1;
        return new GardenDailyGiftReceipt(save.dailyGifts, coins, species, species != null ? Seeds : 0);
    }
}
