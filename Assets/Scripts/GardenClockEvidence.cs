using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Deterministic clock/save fixtures with no NativeGarden object, scene mutations or
/// player-profile access. Root may invoke Run through the live Editor after compilation.
/// Clock mechanics are covered here; this is not full garden/visual/device acceptance.
/// </summary>
public static class GardenClockEvidence
{
    [Serializable] public sealed class Result { public bool passed; public int checks; public string[] evidence, errors; }
    static readonly PlantRule Daisy = new PlantRule { id = "daisy", growMinutes = 120, dryRate = 4,
        moistureMin = 30, moistureMax = 70, sun = "half", yieldMin = 1, yieldMax = 3 };
    const double Start = 1770000000000;
    static PlantRule Rule(string species) => species == "daisy" ? Daisy : null;
    static double DayHour(double _) => 12;
    static UnityGardenSave Fixture()
    {
        var save = new UnityGardenSave { schema = 2, plants = new GardenPlantState[6],
            coins = 83, stock = new[] { new GardenStock { species = "daisy", inventory = 7, seeds = 2 } } };
        for (int i = 0; i < save.plants.Length; i++) save.plants[i] = new GardenPlantState { species = "daisy", growth = .1f, moisture = 50 };
        return save;
    }
    static UnityGardenSave Copy(UnityGardenSave save) => JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(save));
    static bool SamePlants(UnityGardenSave a, UnityGardenSave b)
    {
        for (int i = 0; i < a.plants.Length; i++)
            if (a.plants[i].growth != b.plants[i].growth || a.plants[i].moisture != b.plants[i].moisture || a.plants[i].planted != b.plants[i].planted) return false;
        return true;
    }

    public static string Run()
    {
        var evidence = new List<string>(); var errors = new List<string>(); int checks = 0;
        void Check(bool condition, string description) { checks++; evidence.Add((condition ? "PASS " : "FAIL ") + description); if (!condition) errors.Add(description); }
        string directory = null, path = null;
#if UNITY_EDITOR
        string previousValidationPath = UnityEditor.SessionState.GetString(GardenSaveRepository.ValidationSavePathKey, "");
#endif
        try
        {
            var legacy = Fixture(); var original = Copy(legacy);
            Check(GardenCultivationClock.Ensure(legacy, Start) && legacy.schema == GardenCultivationClock.SaveSchema,
                "An old profile gains an additive saved clock at the supplied current time.");
            var first = GardenCultivationClock.Advance(legacy, Rule, Start, DayHour);
            Check(first.steps == 0 && SamePlants(legacy, original) && legacy.coins == 83 && legacy.stock[0].inventory == 7 && legacy.stock[0].seeds == 2,
                "Migration preserves plants, coins, stock and seeds without invented past growth.");
            Check(!GardenCultivationClock.Ensure(legacy, Start + 60000) && legacy.clock.lastSimAtMs == Start,
                "Repeated clock normalization does not erase pending elapsed time.");
            var fractional = GardenCultivationClock.Advance(legacy, Rule, Start + 4999, DayHour);
            Check(fractional.steps == 0 && legacy.clock.lastSimAtMs == Start && legacy.clock.lastSeenAtMs == Start + 4999,
                "A partial 4999 ms remains unconsumed in the saved clock.");
            var whole = GardenCultivationClock.Advance(legacy, Rule, Start + 5000, DayHour);
            Check(whole.steps == 1 && legacy.clock.lastSimAtMs == Start + 5000 && legacy.plants[0].growth > original.plants[0].growth,
                "The next millisecond settles exactly one complete 5000 ms cultivation step.");

            var online = Fixture(); GardenCultivationClock.Ensure(online, Start);
            GardenCultivationClock.Observe(online, Start, Start + 900000, GardenCultivationClock.FallbackWeather);
            GardenCultivationClock.Observe(online, Start + 900000, Start + 1800000, new GardenCultivationRules.Weather(16, 1, 14, 82));
            GardenCultivationClock.Observe(online, Start + 1800000, Start + 3600000, GardenCultivationClock.FallbackWeather);
            var offline = Copy(online);
            for (int i = 1; i <= 720; i++) GardenCultivationClock.Advance(online, Rule, Start + i * 5000, DayHour);
            var catchup = GardenCultivationClock.Advance(offline, Rule, Start + 3600000, DayHour);
            Check(catchup.steps == 720 && SamePlants(online, offline) && online.clock.lastSimAtMs == offline.clock.lastSimAtMs,
                "One hour online and one hour offline give identical saved float states over immutable weather history.");
            string settledWeather = JsonUtility.ToJson(offline.weatherHistory);
            GardenCultivationClock.Observe(offline, Start, Start + 3600000, new GardenCultivationRules.Weather(30, 3, 34, 95));
            Check(JsonUtility.ToJson(offline.weatherHistory) == settledWeather,
                "A later weather observation cannot rewrite the already observed and settled past.");
            var gap = GardenCultivationClock.WeatherAt(offline.weatherHistory, Start + 3600001);
            Check(gap.temp == 18 && gap.rain == 0 && gap.wind == 8 && gap.cloud == 45,
                "An unobserved offline gap uses the original mild fallback instead of the present rain toggle.");

            var midpoint = Fixture(); GardenCultivationClock.Ensure(midpoint, Start);
            GardenCultivationClock.Observe(midpoint, Start, Start + 2500, GardenCultivationClock.FallbackWeather);
            var rain = new GardenCultivationRules.Weather(16, 1, 14, 82);
            GardenCultivationClock.Observe(midpoint, Start + 2500, Start + 5000, rain);
            float expectedMoisture = (float)GardenCultivationRules.StepMoisture(50, Daisy.dryRate, rain, 12, 5000 / 3600000.0).moisture;
            GardenCultivationClock.Advance(midpoint, Rule, Start + 5000, DayHour);
            Check(midpoint.plants[0].moisture == expectedMoisture,
                "A weather boundary at the midpoint selects the new half-open interval exactly as the source.");

            var capped = Fixture(); GardenCultivationClock.Ensure(capped, Start);
            var cap = GardenCultivationClock.Advance(capped, Rule, Start + 96 * 3600000.0, DayHour);
            Check(cap.steps == 51840 && cap.skippedMs == 24 * 3600000.0 && capped.clock.skippedMs == cap.skippedMs && capped.clock.lastSimAtMs == Start + 96 * 3600000.0,
                "A 96 hour absence settles at most 72 hours and records the skipped 24 hours.");
            Check(capped.stock[0].inventory == 7 && capped.coins == 83,
                "Offline maturity never invents automatic harvesting, products, coin income or chapter rewards.");
            var vacation = Fixture(); GardenCultivationClock.Ensure(vacation, Start); var beforeVacation = Copy(vacation); vacation.clock.vacation = true;
            var paused = GardenCultivationClock.Advance(vacation, Rule, Start + 3600000, DayHour);
            Check(paused.steps == 0 && SamePlants(vacation, beforeVacation) && vacation.clock.skippedMs == 3600000,
                "Vacation catches up the clock while preserving moisture and growth.");
            vacation.clock.vacation = false; GardenCultivationClock.Advance(vacation, Rule, Start + 3605000, DayHour);
            Check(vacation.plants[0].growth > beforeVacation.plants[0].growth && vacation.clock.skippedMs == 3600000,
                "Returning from vacation settles only new time and never replays the skipped hour.");

            var backwards = Fixture(); GardenCultivationClock.Ensure(backwards, Start); var backwardPlants = Copy(backwards);
            var rollback = GardenCultivationClock.Advance(backwards, Rule, Start - 600000, DayHour);
            Check(rollback.steps == 0 && !rollback.clockRepaired && SamePlants(backwards, backwardPlants) && backwards.clock.lastSimAtMs == Start,
                "A clock rollback of exactly ten minutes waits with no negative growth or replay.");
            var future = Fixture(); GardenCultivationClock.Ensure(future, Start + 600001); future.wellReadyAtMs = future.clock.lastSimAtMs + 60000;
            future.lastGuestAtMs = future.clock.lastSimAtMs - 60000;
            GardenCultivationClock.Observe(future, future.clock.lastSimAtMs, future.clock.lastSimAtMs + 10000, rain);
            var repair = GardenCultivationClock.Advance(future, Rule, Start, DayHour);
            Check(repair.clockRepaired && repair.steps == 0 && future.clock.lastSimAtMs == Start && future.wellReadyAtMs == Start + 60000 && future.lastGuestAtMs == Start - 60000 && future.weatherHistory.intervals.Length == 0,
                "A rollback over ten minutes repairs the anchor, well and rabbit cooldown without retaining erroneous future weather.");

            var readiness = Fixture(); GardenCultivationClock.Ensure(readiness, Start);
            readiness.plants[0].growth = .99999f; readiness.plants[1].planted = false; float emptyMoisture = readiness.plants[1].moisture;
            var ready = GardenCultivationClock.Advance(readiness, Rule, Start + 5000, DayHour);
            var again = GardenCultivationClock.Advance(readiness, Rule, Start + 10000, DayHour);
            Check(ready.newlyReady == 1 && again.newlyReady == 0 && readiness.plants[0].growth == 1 && readiness.plants[1].moisture == emptyMoisture,
                "Maturity is reported once, mature plants remain mature and empty beds are not cultivated.");

            directory = Path.Combine(Path.GetTempPath(), "MojOgrodek-Clock-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
            path = Path.Combine(directory, "fixture.json"); var repository = new GardenSaveRepository(path);
            repository.Write(offline); var restored = repository.Load();
            Check(restored != null && SamePlants(restored, offline) && restored.clock.lastSimAtMs == offline.clock.lastSimAtMs &&
                JsonUtility.ToJson(restored.weatherHistory) == JsonUtility.ToJson(offline.weatherHistory),
                "Clock, crop floats and weather history survive a real isolated file write and reload.");
            var damaged = Copy(offline); damaged.clock.lastSimAtMs = -1; repository.Write(damaged);
            var recovered = repository.Load();
            Check(recovered != null && recovered.clock.lastSimAtMs == offline.clock.lastSimAtMs && SamePlants(recovered, offline),
                "An invalid clock recovers the valid atomic backup without losing crops.");
            repository.Write(offline);
            Check(repository.PreservedCopy != null && Directory.GetFiles(directory, "fixture.json.nieczytelny-*").Length == 1 && File.Exists(repository.PreservedCopy),
                "The rejected primary is copied once before the recovered backup overwrites it.");
            damaged = Copy(offline);
            damaged.weatherHistory.intervals[1].fromMs = damaged.weatherHistory.intervals[0].fromMs;
            repository.Write(damaged); recovered = repository.Load();
            Check(recovered != null && JsonUtility.ToJson(recovered.weatherHistory) == JsonUtility.ToJson(offline.weatherHistory),
                "Overlapping weather history rejects the primary and recovers the ordered immutable backup.");
#if UNITY_EDITOR
            // Preserve the caller's QA override. These paths are local fixtures only;
            // no real player profile is read or written by this safety check.
            string normal = Path.Combine(directory, "normal-profile-never-written.json");
            GardenSaveRepository.ClearValidationPath();
            Check(GardenSaveRepository.ResolvePath(normal) == normal,
                "No Editor QA override leaves the normal profile path unchanged.");
            UnityEditor.SessionState.SetString(GardenSaveRepository.ValidationSavePathKey, path);
            Check(GardenSaveRepository.ResolvePath(normal) == Path.GetFullPath(path) && !File.Exists(normal),
                "An Editor SessionState override selects the separate absolute fixture path.");
            UnityEditor.SessionState.SetString(GardenSaveRepository.ValidationSavePathKey, normal);
            bool samePathRejected = false;
            try { GardenSaveRepository.ResolvePath(normal); } catch (InvalidOperationException) { samePathRejected = true; }
            Check(samePathRejected, "Editor QA refuses an override pointing at the normal player profile itself.");
            GardenSaveRepository.ClearValidationPath();
            Check(GardenSaveRepository.ResolvePath(normal) == normal,
                "Explicit static cleanup removes the Editor profile override.");
#endif
        }
        catch (Exception error) { errors.Add(error.GetType().Name + ": " + error.Message); }
        finally
        {
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(previousValidationPath)) GardenSaveRepository.ClearValidationPath();
            else UnityEditor.SessionState.SetString(GardenSaveRepository.ValidationSavePathKey, previousValidationPath);
#endif
            if (path != null) foreach (string suffix in new[] { "", ".bak", ".tmp" }) if (File.Exists(path + suffix)) File.Delete(path + suffix);
            // The isolated fixture folder also holds preserved copies of rejected files.
            if (directory != null && Directory.Exists(directory)) { foreach (string file in Directory.GetFiles(directory, "fixture.json.nieczytelny-*")) File.Delete(file); Directory.Delete(directory, false); }
        }
        return JsonUtility.ToJson(new Result { passed = errors.Count == 0, checks = checks, evidence = evidence.ToArray(), errors = errors.ToArray() }, true);
    }
}
