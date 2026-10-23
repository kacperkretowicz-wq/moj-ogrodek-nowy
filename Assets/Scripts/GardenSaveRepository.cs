using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// One persistent file per Unity profile. The Three.js save is never read or overwritten.
public sealed class GardenSaveRepository
{
    [Serializable] sealed class VersionProbe {public int schema=int.MinValue;}
    public const string ValidationSavePathKey = "MojOgrodek.ValidationSavePath";
    public static string ResolvePath(string normalProfilePath)
    {
        if (string.IsNullOrWhiteSpace(normalProfilePath)) throw new ArgumentException("A profile path is required.", nameof(normalProfilePath));
#if UNITY_EDITOR
        string validationPath = UnityEditor.SessionState.GetString(ValidationSavePathKey, "");
        if (!string.IsNullOrWhiteSpace(validationPath))
        {
            if (!Path.IsPathRooted(validationPath)) throw new InvalidOperationException("The Editor validation profile must use an absolute path.");
            string resolved = Path.GetFullPath(validationPath);
            if (string.Equals(resolved, Path.GetFullPath(normalProfilePath), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The Editor validation profile must be separate from the player profile.");
            return resolved;
        }
#endif
        return normalProfilePath;
    }
    public static void ClearValidationPath()
    {
#if UNITY_EDITOR
        UnityEditor.SessionState.EraseString(ValidationSavePathKey);
#endif
    }
    // Editor validation profile (PlayMode tests, MapaScenariusz, *Evidence) or a batch run: deterministic fixtures.
    public static bool ValidationRun
    {
        get
        {
#if UNITY_EDITOR
            if (!string.IsNullOrWhiteSpace(UnityEditor.SessionState.GetString(ValidationSavePathKey, ""))) return true;
#endif
            return Application.isBatchMode;
        }
    }
    public const string MigratedPlotSpecies = "daisy";
    readonly string path;
    readonly Predicate<string> knownPlantSpecies;
    bool recoveredFromBackup,skipRotation;
    // Files that existed but could not be read. Each is copied once before the first overwrite.
    readonly List<string> unreadable = new List<string>();
    public bool FoundUnreadable {get;private set;}
    public string PreservedCopy {get;private set;}
    public int MigratedPlots {get;private set;}
    public GardenSaveRepository(string filePath, Predicate<string> knownSpecies = null)
    {
        path = filePath;
        knownPlantSpecies = knownSpecies;
    }
    public UnityGardenSave Load()
    {
        unreadable.Clear();FoundUnreadable=false;MigratedPlots=0;
        foreach(string candidate in new[]{path,path+".bak"}){
            if(!File.Exists(candidate))continue;
            try{string json=File.ReadAllText(candidate);var version=JsonUtility.FromJson<VersionProbe>(json);var data=JsonUtility.FromJson<UnityGardenSave>(json);
                // JsonUtility applies field initializers when old JSON omits schema.
                // Probe presence separately so the newest DTO initializer cannot label
                // an old six-bed profile as already migrated.
                if(data!=null&&version?.schema==int.MinValue&&data.schema==GardenCultivationClock.SaveSchema)data.schema=1;
                // Earlier schemas have no canonical lots. Normalize only this known
                // legacy domain before strict validation; future saves are never migrated.
                if(data!=null&&data.schema<4)GardenCropInventory.Ensure(data);
                if(data!=null&&data.schema<5)GardenProgressionRules.Ensure(data);
                int migrated=MigrateUnknownPlants(data);Validate(data);recoveredFromBackup=candidate!=path;MigratedPlots=migrated;return data;}
            // Future schema stays an explicit rejection; any other failure leaves this file for the preserved copy.
            catch(Exception e) when(!(e is NotSupportedException)){unreadable.Add(candidate);FoundUnreadable=true;Debug.LogWarning("Nie można odczytać zapisu Unity: "+e.Message);}
        }
        return null;
    }
    /// <summary>A caller that cannot use the existing files (e.g. a newer schema) keeps copies of both before writing.</summary>
    public void MarkUnreadable()
    {
        foreach(string candidate in new[]{path,path+".bak"})if(File.Exists(candidate)&&!unreadable.Contains(candidate))unreadable.Add(candidate);
        FoundUnreadable|=unreadable.Count>0;
    }
    public void Write(UnityGardenSave state)
    {
        if(state==null)throw new ArgumentNullException(nameof(state));
        if(!PreserveUnreadable())return;
        GardenCultivationClock.Ensure(state,DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        string temporary=path+".tmp";
        File.WriteAllText(temporary,JsonUtility.ToJson(state,true));
        // An unreadable primary is never rotated into .bak; its copy is already preserved.
        bool rotate=!recoveredFromBackup&&!skipRotation;
        if(File.Exists(path))File.Replace(temporary,path,rotate?path+".bak":null);else File.Move(temporary,path);recoveredFromBackup=false;skipRotation=false;
    }
    // Copies each unreadable file once to "<path>.nieczytelny-<unixMs>" (".bak" suffix for the backup).
    // A failed copy skips the write, so the unreadable file is never overwritten without its copy.
    bool PreserveUnreadable()
    {
        if(unreadable.Count==0)return true;
        string copy=path+".nieczytelny-"+DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        try{foreach(string file in unreadable.ToArray()){if(File.Exists(file)){File.Copy(file,file==path?copy:copy+".bak");PreservedCopy=copy;}if(file==path)skipRotation=true;unreadable.Remove(file);}}
        catch(Exception e) when(e is IOException||e is UnauthorizedAccessException){Debug.LogWarning("Nie można zachować kopii nieczytelnego zapisu: "+e.Message);return false;}
        return true;
    }
    // An unknown species on a bed becomes an empty daisy bed instead of rejecting the whole save.
    // Unknown stock stays owned (Validate); unknown unlocked or harvested ids are inert and never rejected.
    int MigrateUnknownPlants(UnityGardenSave data)
    {
        if(knownPlantSpecies==null||data?.plants==null||!knownPlantSpecies(MigratedPlotSpecies))return 0;
        int migrated=0;
        for(int i=0;i<data.plants.Length;i++){var plant=data.plants[i];if(plant==null||string.IsNullOrWhiteSpace(plant.species)||knownPlantSpecies(plant.species))continue;
            data.plants[i]=new GardenPlantState{species=MigratedPlotSpecies,planted=false,growth=0,moisture=(float)GardenCultivationRules.DefaultPlantMoisture};migrated++;}
        return migrated;
    }
    void Validate(UnityGardenSave data)
    {
        if (data?.plants == null || data.plants.Length < 6 || data.plants.Length > 24 || (data.plants.Length - 6) % 2 != 0)
            throw new FormatException("Invalid plot count.");
        // Keep future-schema rejection distinct from corruption. Load must not silently
        // fall back to an older backup and later overwrite a newer-format profile.
        if (data.schema > GardenCultivationClock.SaveSchema) throw new NotSupportedException("Save was created by a newer Unity prototype.");
        if(data.wisdom<0||data.carePoints<0||data.harvests<0)throw new FormatException("Invalid wisdom or harvest counters.");
        if(!GardenCultivationClock.ValidTimestamp(data.lastGuestAtMs))throw new FormatException("Invalid guest reward timestamp.");
        if(data.neighborOrders!=null&&!GardenCultivationClock.ValidTimestamp(data.neighborOrders.nextSwapAtMs))throw new FormatException("Invalid neighbor order swap deadline.");
        if(!GardenCultivationClock.ValidTimestamp(data.lastDailyGiftAtMs))throw new FormatException("Invalid daily gift timestamp.");
        foreach(var order in data.neighborOrders?.others??Array.Empty<GardenNeighborOrder>())if(order!=null&&!GardenCultivationClock.ValidTimestamp(order.nextSwapAtMs))throw new FormatException("Invalid resident request swap deadline.");
        if(data.schema>=5)
        {
            if(data.progression==null||!data.progression.initialized||data.progression.celebrated<1||data.progression.celebrated>100||data.progression.harvestedSpecies==null)
                throw new FormatException("Invalid wisdom progression metadata.");
            var harvested=new HashSet<string>(StringComparer.Ordinal);foreach(var id in data.progression.harvestedSpecies)if(string.IsNullOrWhiteSpace(id)||!harvested.Add(id))throw new FormatException("Invalid harvested species registry.");
        }
        if (data.clock != null && (!GardenCultivationClock.ValidTimestamp(data.clock.lastSimAtMs) ||
            !GardenCultivationClock.ValidTimestamp(data.clock.lastSeenAtMs) ||
            !GardenCultivationClock.Finite(data.clock.skippedMs) || data.clock.skippedMs < 0))
            throw new FormatException("Invalid cultivation clock.");
        double previousEnd = -1;
        foreach (var interval in data.weatherHistory?.intervals ?? Array.Empty<GardenWeatherInterval>())
        {
            if (interval == null || !GardenCultivationClock.ValidTimestamp(interval.fromMs) ||
                !GardenCultivationClock.ValidTimestamp(interval.toMs) || interval.fromMs >= interval.toMs || interval.fromMs < previousEnd ||
                !GardenCultivationClock.Finite(interval.temp) || !GardenCultivationClock.Finite(interval.rain) || interval.rain < 0 ||
                !GardenCultivationClock.Finite(interval.wind) || interval.wind < 0 ||
                !GardenCultivationClock.Finite(interval.cloud) || interval.cloud < 0 || interval.cloud > 100)
                throw new FormatException("Invalid weather history.");
            previousEnd = interval.toMs;
        }
        var cycleIds = new HashSet<long>();
        foreach (var plant in data.plants)
        {
            if (plant == null || string.IsNullOrWhiteSpace(plant.species) || !float.IsFinite(plant.growth) ||
                !float.IsFinite(plant.moisture) || plant.growth < 0 || plant.growth > 1 || plant.moisture < 0 || plant.moisture > 100)
                throw new FormatException("Invalid plant state.");
            if (knownPlantSpecies != null && !knownPlantSpecies(plant.species))
                throw new FormatException("Saved plant species is unavailable: " + plant.species);
            if (plant.cycleId < 0 || plant.watered < 0 || !GardenCultivationClock.Finite(plant.stress) || plant.stress < 0 ||
                !GardenCultivationClock.Finite(plant.stressTotal) || plant.stressTotal < 0 ||
                !GardenCultivationClock.Finite(plant.rainMm) || plant.rainMm < 0 ||
                !GardenCultivationClock.ValidTimestamp(plant.plantedAtMs) || !GardenCultivationClock.ValidTimestamp(plant.readyAtMs) ||
                plant.cycleId > 0 && !cycleIds.Add(plant.cycleId) || plant.careTracked && plant.cycleId == 0)
                throw new FormatException("Invalid crop care history or cycle identifier.");
        }
        if (data.stock == null) return; // Legacy per-bed inventory is migrated by NativeGarden.
        var species = new HashSet<string>(StringComparer.Ordinal);
        foreach (var stock in data.stock)
        {
            if (stock == null || string.IsNullOrWhiteSpace(stock.species) || stock.inventory < 0 || stock.seeds < 0)
                throw new FormatException("Invalid stock state.");
            if (!species.Add(stock.species)) throw new FormatException("Duplicate stock species: " + stock.species);
            if(stock.lotsInitialized&&stock.lots==null)throw new FormatException("Initialized crop metadata is missing.");
            if (stock.lots != null)
            {
                long count = 0; var keys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var lot in stock.lots)
                {
                    if (lot == null || lot.count <= 0 || !GardenCropInventory.KnownQuality(lot.quality) ||
                        lot.ageKnown && !GardenCultivationClock.ValidTimestamp(lot.harvestedAtMs))
                        throw new FormatException("Invalid crop lot.");
                    string key = lot.quality + "\0" + GardenCropSelection.EmptyColor(lot.color);
                    if (!keys.Add(key)) throw new FormatException("Duplicate crop lot.");
                    count += lot.count;
                }
                if (count > int.MaxValue || count != stock.inventory) throw new FormatException("Crop lot total differs from its compatibility aggregate.");
            }
            // Unknown stock is retained. It is not a planted object requiring a sprite/rule,
            // and deleting it would lose inventory that a later catalog may restore.
        }
    }
}
