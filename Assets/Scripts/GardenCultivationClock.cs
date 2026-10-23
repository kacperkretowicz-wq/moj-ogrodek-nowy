using System;
using System.Collections.Generic;

[Serializable]
public sealed class GardenClockState
{
    public double lastSimAtMs, lastSeenAtMs, skippedMs;
    public bool vacation;
}

[Serializable]
public sealed class GardenWeatherInterval
{
    public double fromMs, toMs, temp, rain, wind, cloud;
    // "observed-demo" is the locally selected presentation weather, not a live forecast.
    public string source = "observed-demo";
    public GardenCultivationRules.Weather Sample => new GardenCultivationRules.Weather(temp, rain, wind, cloud);
}

[Serializable]
public sealed class GardenWeatherHistory
{
    public GardenWeatherInterval[] intervals = Array.Empty<GardenWeatherInterval>();
}

public readonly struct GardenAdvanceResult
{
    public readonly int steps, newlyReady;
    public readonly double skippedMs, aheadMs;
    public readonly bool clockRepaired;
    public GardenAdvanceResult(int steps, int ready, double skipped, bool repaired, double ahead)
    { this.steps = steps; newlyReady = ready; skippedMs = skipped; clockRepaired = repaired; aheadMs = ahead; }
}

/// <summary>
/// Saved cultivation clock. The renderer only asks this clock to settle; it never owns
/// elapsed growth. Source simulate.js uses whole 5000 ms steps, midpoint weather/hour,
/// a 72 hour catch-up cap, vacation and clock repair after a rollback over ten minutes.
/// This slice settles moisture and growth only; it does not fabricate other source domains.
/// </summary>
public static class GardenCultivationClock
{
    public const int SaveSchema = 5;
    public const double MaxTimestampMs = 253402214399999;
    public static readonly GardenCultivationRules.Weather FallbackWeather = new GardenCultivationRules.Weather(18, 0, 8, 45);

    public static bool Ensure(UnityGardenSave save, double nowMs)
    {
        if (save == null) throw new ArgumentNullException(nameof(save));
        if (!ValidTimestamp(nowMs)) throw new ArgumentOutOfRangeException(nameof(nowMs));
        if (save.schema > SaveSchema) throw new NotSupportedException("Save was created by a newer Unity prototype.");
        bool migrated = save.clock == null;
        if (migrated)
        {
            // Earlier profiles have no trustworthy timestamp. Begin now rather than
            // attributing invented offline weather or growth to the user's old plants.
            save.clock = new GardenClockState { lastSimAtMs = nowMs, lastSeenAtMs = nowMs };
        }
        save.weatherHistory ??= new GardenWeatherHistory();
        save.weatherHistory.intervals ??= Array.Empty<GardenWeatherInterval>();
        // The old grid only identifies a two-hour range, not the claim instant. Its end
        // (capped at the last known clock) preserves a full cooldown without enabling
        // a boundary double claim, including an old save loaded after a clock rollback.
        if (save.lastGuestAtMs == 0 && save.rainRewardWindow >= 0)
            save.lastGuestAtMs = Math.Min(Math.Max(nowMs, Math.Max(save.clock.lastSimAtMs, save.clock.lastSeenAtMs)),
                ((double)save.rainRewardWindow + 1) * GardenCultivationRules.GuestCooldownMs);
        save.rainRewardWindow = -1;
        GardenCropInventory.Ensure(save);
        GardenHarvestState.Ensure(save, nowMs);
        GardenProgressionRules.Ensure(save);
        save.schema = SaveSchema;
        return migrated;
    }

    public static GardenAdvanceResult Advance(UnityGardenSave save, Func<string, PlantRule> ruleForSpecies,
        double nowMs, Func<double, double> localHour = null)
    {
        if (save == null || save.plants == null) throw new ArgumentNullException(nameof(save));
        if (ruleForSpecies == null) throw new ArgumentNullException(nameof(ruleForSpecies));
        Ensure(save, nowMs);
        var clock = save.clock;
        var plan = GardenCultivationRules.PlanAdvance(clock.lastSimAtMs, nowMs, clock.vacation);
        if (!plan.valid) return default;
        if (plan.repairFutureClock)
        {
            // Preserve the remaining cooldowns when correcting the garden's time anchor.
            if (save.wellReadyAtMs > nowMs && Finite(save.wellReadyAtMs))
                save.wellReadyAtMs = Math.Max(nowMs, save.wellReadyAtMs - plan.aheadMs);
            if (save.lastGuestAtMs > 0 && Finite(save.lastGuestAtMs))
                save.lastGuestAtMs = Math.Max(0, save.lastGuestAtMs - plan.aheadMs);
            if (save.neighborOrders != null && save.neighborOrders.nextSwapAtMs > nowMs && Finite(save.neighborOrders.nextSwapAtMs))
                save.neighborOrders.nextSwapAtMs = Math.Max(nowMs, save.neighborOrders.nextSwapAtMs - plan.aheadMs);
            foreach (var order in save.neighborOrders?.others ?? Array.Empty<GardenNeighborOrder>())
                if (order != null && order.nextSwapAtMs > nowMs && Finite(order.nextSwapAtMs)) order.nextSwapAtMs = Math.Max(nowMs, order.nextSwapAtMs - plan.aheadMs);
            if (save.lastDailyGiftAtMs > 0 && Finite(save.lastDailyGiftAtMs))
                save.lastDailyGiftAtMs = Math.Max(0, save.lastDailyGiftAtMs - plan.aheadMs);
            foreach (var plant in save.plants)
            {
                if (plant.plantedAtMs > nowMs && Finite(plant.plantedAtMs)) plant.plantedAtMs = Math.Max(nowMs, plant.plantedAtMs - plan.aheadMs);
                if (plant.readyAtMs > nowMs && Finite(plant.readyAtMs)) plant.readyAtMs = Math.Max(nowMs, plant.readyAtMs - plan.aheadMs);
            }
            // These local observations belong to the erroneous future; they must not
            // become weather for the current period after repairing the anchor.
            var kept = new List<GardenWeatherInterval>();
            foreach (var interval in save.weatherHistory.intervals)
                if (interval.toMs <= nowMs) kept.Add(interval);
            save.weatherHistory.intervals = kept.ToArray();
        }
        clock.skippedMs += plan.skippedMs;
        int ready = 0;
        var rules = new PlantRule[save.plants.Length];
        for (int i = 0; i < rules.Length; i++)
        {
            rules[i] = ruleForSpecies(save.plants[i].species);
            if (rules[i] == null || rules[i].growMinutes <= 0)
                throw new InvalidOperationException("No cultivation rule for " + save.plants[i].species);
        }
        double time = plan.fromMs;
        const double hours = GardenCultivationRules.StepMs / 3600000.0;
        var hourAt = localHour ?? LocalHour;
        for (int step = 0; step < plan.steps; step++)
        {
            double midpoint = time + GardenCultivationRules.StepMs / 2.0;
            var sample = WeatherAt(save.weatherHistory, midpoint);
            double hour = hourAt(midpoint);
            for (int i = 0; i < save.plants.Length; i++)
            {
                var plant = save.plants[i];
                // Dojrzała roślina czeka na zbiór bez schnięcia i stresu. Podlać jej nie można, więc spadek jakości przy
                // czekaniu był karą bez wyjścia; gatunek „cozy” nagradza powrót (świeży plon), a nie karze nieobecności.
                if (!plant.planted || plant.growth >= 1) continue;
                var rule = rules[i];
                plant.moisture = (float)GardenCultivationRules.StepMoisture(plant.moisture, rule.dryRate, sample, hour, hours).moisture;
                plant.rainMm += sample.rain * hours;
                if (plant.careTracked)
                {
                    var stress = GardenCultivationRules.StepStress(plant.stress, plant.stressTotal, plant.stressKind,
                        plant.moisture, rule.moistureMin, rule.moistureMax, hours);
                    plant.stress = stress.stress; plant.stressTotal = stress.stressTotal; plant.stressKind = stress.kind;
                }
                double rate = GardenCultivationRules.GrowthRate(plant.moisture, rule.moistureMin, rule.moistureMax, rule.sun, sample);
                float before = plant.growth;
                // Jednorazowy prezent samouczka (T13) rośnie 25 s; zwykła roślina — czas gatunku.
                plant.growth = (float)GardenCultivationRules.GrowthAfterStep(before, GardenCultivationRules.GrowMinutes(rule.growMinutes, plant.gift), hours, rate);
                // Chwila dojrzenia w czasie symulacji (koniec kroku), więc po długiej nieobecności świeży plon już minął.
                if (before < 1 && plant.growth >= 1) { ready++; plant.readyAtMs = time + GardenCultivationRules.StepMs; }
            }
            time += GardenCultivationRules.StepMs;
        }
        clock.lastSimAtMs = plan.settledUntilMs;
        clock.lastSeenAtMs = plan.lastSeenAtMs;
        PruneHistory(save.weatherHistory, Math.Min(nowMs, clock.lastSimAtMs) - GardenCultivationRules.MaxCatchupHours * 3600000.0);
        return new GardenAdvanceResult(plan.steps, ready, plan.skippedMs, plan.repairFutureClock, plan.aheadMs);
    }

    public static GardenCultivationRules.Weather WeatherAt(GardenWeatherHistory history, double timeMs)
    {
        var intervals = history?.intervals;
        if (intervals == null) return FallbackWeather;
        int lo = 0, hi = intervals.Length - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            var interval = intervals[mid];
            if (timeMs < interval.fromMs) hi = mid - 1;
            else if (timeMs >= interval.toMs) lo = mid + 1;
            else return interval.Sample;
        }
        // Unknown offline periods use the original mild fallback, never the present
        // rain toggle applied retrospectively to an entire absence.
        return FallbackWeather;
    }

    public static void Observe(UnityGardenSave save, double fromMs, double toMs, GardenCultivationRules.Weather sample)
    {
        if (save?.clock == null || !ValidTimestamp(fromMs) || !ValidTimestamp(toMs) || toMs <= fromMs) return;
        save.weatherHistory ??= new GardenWeatherHistory();
        var intervals = new List<GardenWeatherInterval>(save.weatherHistory.intervals ?? Array.Empty<GardenWeatherInterval>());
        // Settled history is immutable. New observations append after the previous
        // observation and cannot overwrite weather belonging to an earlier toggle.
        fromMs = Math.Max(fromMs, save.clock.lastSimAtMs);
        if (intervals.Count > 0) fromMs = Math.Max(fromMs, intervals[^1].toMs);
        if (toMs <= fromMs) return;
        var last = intervals.Count > 0 ? intervals[^1] : null;
        if (last != null && last.toMs == fromMs && last.temp == sample.temp && last.rain == sample.rain &&
            last.wind == sample.wind && last.cloud == sample.cloud && last.source == "observed-demo")
        {
            // Extending the end preserves every sample in the already settled prefix.
            intervals[^1] = Interval(last.fromMs, toMs, sample);
        }
        else intervals.Add(Interval(fromMs, toMs, sample));
        save.weatherHistory.intervals = intervals.ToArray();
    }

    static GardenWeatherInterval Interval(double from, double to, GardenCultivationRules.Weather sample) =>
        new GardenWeatherInterval { fromMs = from, toMs = to, temp = sample.temp, rain = sample.rain, wind = sample.wind, cloud = sample.cloud };

    static void PruneHistory(GardenWeatherHistory history, double cutoffMs)
    {
        if (history?.intervals == null || history.intervals.Length == 0 || history.intervals[0].toMs > cutoffMs) return;
        int first = 0;
        while (first < history.intervals.Length && history.intervals[first].toMs <= cutoffMs) first++;
        var kept = new GardenWeatherInterval[history.intervals.Length - first];
        Array.Copy(history.intervals, first, kept, 0, kept.Length);
        history.intervals = kept;
    }

    public static double LocalHour(double timeMs)
    {
        var local = DateTimeOffset.FromUnixTimeMilliseconds((long)timeMs).LocalDateTime;
        return local.Hour + local.Minute / 60.0;
    }
    public static bool ValidTimestamp(double value) => Finite(value) && value >= 0 && value <= MaxTimestampMs;
    public static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
}
