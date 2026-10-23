using System;
using System.Globalization;

/// <summary>
/// Pure helpers ported from source core/garden/plants.js, weather.js, seasons.js,
/// economy.js, simulate.js and resilience.js. NativeGarden uses the moisture step,
/// growth rate and the default planting moisture. GardenCultivationClock now integrates
/// fixed live/offline steps and locally observed weather history. NativeGarden uses the
/// source harvest RNG/quality and unit pricing with care-aware inventory lots. Colour
/// varieties and complete source health episodes remain unported. These helpers do not mutate saves.
/// </summary>
public static class GardenCultivationRules
{
    public const double WaterDose = 30, RainGainPerMm = 18, DrainAbove = 85, DrainRate = 4, StressMargin = 10;
    public const double GiftGrowMinutes = .42;
    public const double DefaultPlantMoisture = 20;
    public const int StepMs = 5000, MaxCatchupHours = 72, TutorialProtectedHarvests = 3;
    public const double ClockAheadLimitMs = 10 * 60000.0, GuestCooldownMs = 2 * 3600000.0;

    public static bool GuestAvailable(double lastGuestAtMs, double nowMs) =>
        Finite(nowMs) && nowMs >= 0 && Finite(lastGuestAtMs) && lastGuestAtMs >= 0 &&
        (lastGuestAtMs == 0 || nowMs - lastGuestAtMs >= GuestCooldownMs);

    // Świeży plon (rytm dnia): zbiór najwyżej 2 h po dojrzeniu podnosi jakość o stopień, tylko w uprawach od 60 min, bo
    // krótkie gatunki i tak zbiera się w tej samej sesji (Docs/Analiza/rytm_dnia_symulacja.py: gracz aktywny +0,4–2,5%
    // monet, wizyty co 1 h +18%). readyAtMs == 0 (stary zapis, autorska scena) to brak premii, nigdy kara.
    public const double FreshWindowMs = 2 * 3600000.0, FreshMinGrowMinutes = 60;
    public static bool FreshHarvest(double readyAtMs, double harvestedAtMs, double growMinutes) =>
        Finite(readyAtMs) && readyAtMs > 0 && Finite(harvestedAtMs) && Finite(growMinutes) &&
        growMinutes >= FreshMinGrowMinutes && harvestedAtMs - readyAtMs <= FreshWindowMs;
    public static string HigherQuality(string quality) => quality == "weak" ? "plain" : quality == "plain" ? "fine" : quality == "fine" ? "grand" : quality;

    public readonly struct Weather
    {
        public readonly double temp, rain, wind, cloud;
        public Weather(double temp, double rain, double wind, double cloud)
        { this.temp = temp; this.rain = rain; this.wind = wind; this.cloud = cloud; }
    }

    public readonly struct WaterResult
    {
        public readonly bool ok, wet;
        public readonly string reason;
        public readonly double before, after;
        public WaterResult(bool ok, string reason, double before, double after, bool wet)
        { this.ok = ok; this.reason = reason; this.before = before; this.after = after; this.wet = wet; }
    }

    public readonly struct MoistureResult
    {
        public readonly double moisture, rainMmGain, evaporationPerHour;
        public MoistureResult(double moisture, double rainMmGain, double evaporationPerHour)
        { this.moisture = moisture; this.rainMmGain = rainMmGain; this.evaporationPerHour = evaporationPerHour; }
    }

    public readonly struct StressResult
    {
        public readonly double stress, stressTotal;
        public readonly string kind;
        public StressResult(double stress, double stressTotal, string kind)
        { this.stress = stress; this.stressTotal = stressTotal; this.kind = kind; }
    }

    public readonly struct HarvestResult
    {
        public readonly int count;
        public readonly string quality;
        public HarvestResult(int count, string quality) { this.count = count; this.quality = quality; }
    }

    public readonly struct ClockPlan
    {
        public readonly bool valid, repairFutureClock;
        public readonly double fromMs, settledUntilMs, lastSeenAtMs, skippedMs, aheadMs;
        public readonly int steps;
        public ClockPlan(bool valid, bool repair, double from, double until, double seen, double skipped, double ahead, int steps)
        { this.valid = valid; repairFutureClock = repair; fromMs = from; settledUntilMs = until; lastSeenAtMs = seen; skippedMs = skipped; aheadMs = ahead; this.steps = steps; }
    }

    public static double EvaporationFactor(double temp) => Math.Max(.25, Math.Min(2.2, .35 + (temp - 5) / 25));

    public static double GrowthTempFactor(double temp) => temp < 2 ? .3 : temp < 8 ? .65 : temp <= 27 ? 1 : temp <= 33 ? .85 : .65;

    public static Weather PlotWeather(Weather sample, bool greenhouse, double? greenhouseTemp = null) => greenhouse ?
        new Weather(greenhouseTemp.HasValue && Finite(greenhouseTemp.Value) ? greenhouseTemp.Value : 22, 0, 0, Math.Min(sample.cloud, 40)) : sample;

    public static double SeasonalGrowthMultiplier(bool inGreenhouse, bool hasSeason, bool favored, string seasonId)
    {
        if (inGreenhouse) return 1.25;
        if (!hasSeason) return 1;
        if (favored) return 1.3;
        return seasonId == "winter" ? .5 : 1;
    }

    public static double GrowthRate(double moisture, double lo, double hi, string sun, Weather sample,
        bool dead = false, bool gift = false, bool hasPlot = false, string soilRequirement = null,
        string soilType = null, string fertilizer = null, bool greenhouse = false,
        bool hasSeason = false, bool favored = false, string seasonId = null)
    {
        if (dead) return 0;
        double wet = 1;
        if (moisture < lo || moisture > hi)
            wet = moisture < lo - StressMargin || moisture > hi + StressMargin ? .15 : .5;
        double sunlight = 1;
        bool sunny = sample.cloud < 40 && sample.rain == 0;
        if (sun == "sun") sunlight = sunny ? 1.1 : sample.cloud >= 70 ? .9 : 1;
        if (sun == "half" && sunny && sample.temp > 28) sunlight = .85;
        double soil = hasPlot && !string.IsNullOrEmpty(soilRequirement) && soilType != soilRequirement ? .75 : 1;
        double compost = hasPlot && fertilizer == "compost" ? 1.25 : 1;
        double season = gift ? 1 : SeasonalGrowthMultiplier(greenhouse, hasSeason, favored, seasonId);
        // The source does not clamp this product to 1.5 despite its descriptive comment.
        return wet * GrowthTempFactor(sample.temp) * sunlight * soil * compost * season;
    }

    public static double GrowMinutes(double speciesMinutes, bool gift) => gift ? GiftGrowMinutes : speciesMinutes;

    public static double GrowthAfterStep(double growth, double minutes, double dtHours, double rate, double pollinatorExtraMinutes = 0) =>
        growth < 1 ? Math.Min(1, growth + (dtHours * 60 * rate + pollinatorExtraMinutes) / minutes) : growth;

    public static MoistureResult StepMoisture(double moisture, double dryRate, Weather sample, double hour,
        double dtHours, bool cover = false, bool greenhouse = false, bool droughtActive = false, double? greenhouseTemp = null)
    {
        sample = PlotWeather(sample, greenhouse, greenhouseTemp);
        bool night = hour < 6 || hour >= 21;
        double evaporation = dryRate * EvaporationFactor(sample.temp) * (1 + Math.Min(.5, sample.wind / 100)) *
            (sample.cloud >= 70 ? .75 : 1) * (night ? .6 : 1);
        if (cover) evaporation *= .7;
        if (greenhouse) evaporation *= .6;
        if (droughtActive && !greenhouse && !cover) evaporation *= 2.2;
        double rain = sample.rain > 0 && !cover ? sample.rain : 0;
        double value = moisture - evaporation * dtHours + rain * RainGainPerMm * dtHours;
        // Source drains BEFORE clamping and may cross below 85. Do not clamp to 85 here.
        if (value > DrainAbove) value -= DrainRate * dtHours;
        return new MoistureResult(Math.Max(0, Math.Min(100, value)), rain * dtHours, evaporation);
    }

    public static StressResult StepStress(double stress, double total, string previousKind, double moisture, double lo, double hi, double dtHours)
    {
        string outside = moisture < lo - StressMargin ? "dry" : moisture > hi + StressMargin ? "wet" : null;
        if (outside != null) return new StressResult(stress + dtHours, total + dtHours, outside);
        return new StressResult(stress > 0 ? Math.Max(0, stress - dtHours * 2) : stress, total, previousKind);
    }

    public static WaterResult WaterPlot(bool present, bool dead, double moisture, double hi, bool force = false, bool copperCan = false)
    {
        if (!present) return new WaterResult(false, "empty", moisture, moisture, false);
        if (dead) return new WaterResult(false, "dead", moisture, moisture, false);
        if (moisture > hi && !force) return new WaterResult(false, "already_wet", moisture, moisture, true);
        double after = Math.Min(100, moisture + WaterDose * (copperCan ? 1.2 : 1));
        // The source has no water-energy charge, coin charge, or studnia prerequisite.
        return new WaterResult(true, null, moisture, after, after > hi);
    }

    public static double SafeDryWaterDose(bool present, bool dead, double moisture, double lo, double hi) =>
        !present || dead || moisture >= lo ? 0 : Math.Max(0, Math.Min(WaterDose, hi - 5 - moisture));

    public static double DrainTarget(double hi) => hi - 5;

    public static HarvestResult RollHarvest(uint seed, long cycleId, int yieldMin, int yieldMax, double tolerance,
        double stressTotal, bool weak = false, bool nibbled = false, bool potassium = false, bool hardened = false)
    {
        var rng = CycleRng(seed, cycleId, "harvest");
        int count = rng.Int(yieldMin, yieldMax);
        if (weak || nibbled) count = Math.Max(1, count - 1);
        string quality = weak ? "weak" : stressTotal > tolerance / 2 ? "plain" : QualityForRoll(stressTotal, rng.Next(), potassium);
        if (hardened) quality = HigherQuality(quality);
        return new HarvestResult(count, quality);
    }

    public static string QualityForRoll(double stressTotal, double roll, bool potassium)
    {
        double bonus = potassium ? .2 : 0;
        if (stressTotal < 1) return roll < .25 + bonus ? "grand" : roll < .7 + bonus ? "fine" : "plain";
        return roll < .35 + bonus ? "fine" : "plain";
    }

    public static string RollColor(uint seed, long cycleId, string[] ids, double[] chances)
    {
        if (ids == null || ids.Length == 0 || chances == null || chances.Length != ids.Length)
            throw new ArgumentException("A source species needs matching color IDs and chances.");
        double roll = CycleRng(seed, cycleId, "color").Next();
        for (int i = 0; i < ids.Length; i++) { roll -= chances[i]; if (roll <= 0) return ids[i]; }
        return ids[0];
    }

    public static string NewPlantColor(uint seed, long cycleId, string species, bool hasPlot, string soilType, string[] ids, double[] chances) =>
        species == "hydrangea" && hasPlot ? (soilType == "peat_acidic" ? "blue" : "pink") : RollColor(seed, cycleId, ids, chances);

    public static string ResolveEpisode(uint seed, string episodeId, int rulesVersion, double stress, double tolerance,
        string difficulty, int harvests, bool protectFirst, bool gift)
    {
        var rng = new EmberGardenRng(EmberGardenRng.HashString(seed.ToString(CultureInfo.InvariantCulture) + ":" + episodeId + ":" + rulesVersion.ToString(CultureInfo.InvariantCulture)));
        double roll = rng.Next();
        bool severe = stress >= tolerance * 2;
        string result;
        if (difficulty == "easy") result = severe ? (roll < .7 ? "weak" : roll < .92 ? "none" : "dead") : (roll < .8 ? "weak" : "none");
        else result = severe ? (roll < .5 ? "weak" : roll < .7 ? "none" : "dead") : (roll < .7 ? "weak" : roll < .9 ? "none" : "dead");
        if (result == "dead" && (harvests < TutorialProtectedHarvests || protectFirst && gift)) result = "weak";
        return result;
    }

    public static double QualityMultiplier(string quality) => quality == "weak" ? .6 : quality == "fine" ? 1.3 : quality == "grand" ? 1.7 : 1;

    public static double ItemUnitPrice(double basePrice, string quality, double agedMultiplier = 1)
    {
        double aged = agedMultiplier != 0 && Finite(agedMultiplier) ? agedMultiplier : 1;
        return Math.Max(1, Math.Floor(basePrice * QualityMultiplier(quality) * aged + .5));
    }

    public static ClockPlan PlanAdvance(double lastSimAtMs, double nowMs, bool vacation = false)
    {
        if (!Finite(nowMs) || !Finite(lastSimAtMs)) return new ClockPlan(false, false, lastSimAtMs, lastSimAtMs, nowMs, 0, 0, 0);
        double ahead = lastSimAtMs - nowMs;
        if (ahead > ClockAheadLimitMs)
            // Caller must also shift future timestamps in all source-owned domains.
            return new ClockPlan(true, true, nowMs, nowMs, nowMs, 0, ahead, 0);
        if (nowMs < lastSimAtMs) return new ClockPlan(true, false, lastSimAtMs, lastSimAtMs, nowMs, 0, 0, 0);
        if (vacation) return new ClockPlan(true, false, nowMs, nowMs, nowMs, nowMs - lastSimAtMs, 0, 0);
        double span = MaxCatchupHours * 3600000.0;
        double skipped = Math.Max(0, nowMs - lastSimAtMs - span);
        double from = lastSimAtMs + skipped;
        int steps = (int)Math.Floor((nowMs - from) / StepMs);
        return new ClockPlan(true, false, from, from + steps * StepMs, nowMs, skipped, 0, steps);
    }

    static EmberGardenRng CycleRng(uint seed, long cycleId, string salt) => new EmberGardenRng(EmberGardenRng.HashString(
        seed.ToString(CultureInfo.InvariantCulture) + ":" + cycleId.ToString(CultureInfo.InvariantCulture) + ":" + salt));
    static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
}
