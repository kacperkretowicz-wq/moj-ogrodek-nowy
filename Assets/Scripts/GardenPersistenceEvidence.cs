using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Isolated persistence fixtures. This does not read a player's profile or alter the active garden.
/// A caller must inspect the returned passed/errors fields; this is not a visual acceptance test.
/// </summary>
public static class GardenPersistenceEvidence
{
    [Serializable]
    public sealed class Result
    {
        public bool passed;
        public int checks;
        public string[] evidence, errors;
    }

    [Serializable]
    sealed class LegacyProfile
    {
        public int coins = 120, water = 24;
        public GardenPlantState[] plants;
    }

    public static string Run(GardenLayoutData layout, GardenSpeciesCatalog catalog = null)
    {
        var evidence = new List<string>();
        var errors = new List<string>();
        int checks = 0;
        void Check(bool condition, string description)
        {
            checks++;
            if (!condition) throw new InvalidOperationException(description);
            evidence.Add(description);
        }
        string directory = null, savePath = null;
        GameObject fixture = null;
        try
        {
            Check(layout != null && layout.IsValid, "Source layout supplied and valid.");
            directory = Path.Combine(Path.GetTempPath(), "MojOgrodek-Persistence-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            savePath = Path.Combine(directory, "fixture.json");
            var repository = new GardenSaveRepository(savePath);
            Check(repository.Load() == null, "A missing temporary profile returns no save.");

            // Keep inactive before adding NativeGarden, preventing its Awake/player-profile I/O.
            fixture = new GameObject("Isolated garden persistence fixture");
            fixture.SetActive(false);
            var garden = fixture.AddComponent<NativeGarden>();
            garden.speciesCatalog = catalog;
            var halina = new GameObject("Fixture NPC"); halina.transform.SetParent(fixture.transform, false);
            garden.halina = halina.transform;
            garden.beds = new GardenBed[6];
            garden.state = new UnityGardenSave { plants = new GardenPlantState[6], stock = null };
            for (int i = 0; i < 6; i++)
            {
                garden.state.plants[i] = new GardenPlantState { species = "daisy", planted = true, inventory = i == 0 ? 4 : i == 1 ? 3 : 0, seeds = i == 0 ? 2 : i == 1 ? 5 : 0 };
                var bedRoot = new GameObject("Fixture bed " + i);
                bedRoot.transform.SetParent(fixture.transform, false);
                bedRoot.transform.position = GardenNavigation.World(new Vector2(layout.slots[i].x, layout.slots[i].z));
                bedRoot.AddComponent<BoxCollider2D>();
                var soil = new GameObject("Soil").AddComponent<SpriteRenderer>(); soil.transform.SetParent(bedRoot.transform, false);
                var flower = new GameObject("Flower").AddComponent<SpriteRenderer>(); flower.transform.SetParent(bedRoot.transform, false);
                garden.beds[i] = new GardenBed {
                    root = bedRoot.transform, soil = soil, flowers = new[] { flower }, phases = new Sprite[4],
                    rule = new PlantRule { id = "daisy", name = "Fixture daisy", growMinutes = 60, moistureMin = 30, yieldMin = 1, yieldMax = 2, seedPrice = 8, productPrice = 3 }
                };
            }
            var initialRoots = new Transform[6]; var initialPositions = new Vector3[6]; var initialScales = new Vector3[6];
            for (int i = 0; i < 6; i++) { initialRoots[i] = garden.beds[i].root; initialPositions[i] = initialRoots[i].position; initialScales[i] = initialRoots[i].localScale; }

            // Real legacy JSON has no stock field. Do not depend on Unity's treatment of
            // serializing null arrays in the new DTO to manufacture this old-save fixture.
            File.WriteAllText(savePath, JsonUtility.ToJson(new LegacyProfile { plants = garden.state.plants }, true));
            var legacy = repository.Load();
            Check(legacy != null && legacy.plants.Length == 6 && legacy.stock?.Length == 1 && legacy.stock[0].inventory == 7 && legacy.stock[0].seeds == 7,
                "Legacy six-bed file loads into one canonical crop owner without losing products or seeds.");
            garden.state = legacy;
            Check(garden.InventoryCount("daisy") == 7 && garden.SeedCount("daisy") == 7, "Legacy stock aggregates repeated species: seven products and seven seeds.");
            bool cleared = true; foreach (var plant in garden.state.plants) cleared &= plant.inventory == 0 && plant.seeds == 0;
            Check(cleared && garden.state.stock.Length == 1 && garden.state.schema == GardenCultivationClock.SaveSchema, "Legacy per-bed counters migrate once into a single global owner.");
            Check(garden.InventoryCount("daisy") == 7 && garden.SeedCount("daisy") == 7, "Repeated stock reads do not duplicate legacy inventory.");
            repository.Write(garden.state);
            var migrated = repository.Load();
            Check(migrated.stock.Length == 1 && migrated.stock[0].inventory == 7 && migrated.stock[0].seeds == 7, "Migrated global stock persists and reloads exactly.");

            var expansion = fixture.AddComponent<GardenExpansion>(); expansion.garden = garden; expansion.sourceSlots = layout;
            garden.expansion = expansion;
            Check(garden.AddPlotPair(new[] { layout.slots[6], layout.slots[7] }), "A source pair creates two real additional bed objects.");
            Check(garden.beds.Length == 8 && garden.state.plants.Length == 8 && !garden.state.plants[6].planted && !garden.state.plants[7].planted, "Eight scene beds have eight states; added beds are empty.");
            var identities = new HashSet<Transform>(); bool positionsMatch = true;
            for (int i = 0; i < 8; i++) {
                identities.Add(garden.beds[i].root);
                positionsMatch &= Vector3.Distance(garden.beds[i].root.position, GardenNavigation.World(new Vector2(layout.slots[i].x, layout.slots[i].z))) < .001f;
            }
            Check(identities.Count == 8 && positionsMatch, "Eight distinct bed transforms occupy the original eight source positions.");
            bool originalsUnchanged = true;
            for (int i = 0; i < 6; i++) originalsUnchanged &= garden.beds[i].root == initialRoots[i] && garden.beds[i].root.position == initialPositions[i] && garden.beds[i].root.localScale == initialScales[i];
            Check(originalsUnchanged, "Adding beds preserves all six initial fixture identities, positions and scales.");
            int childrenBefore = fixture.transform.childCount;
            var invalidSecond = new GardenPlotSlot { index = 900, x = layout.slots[9].x, z = layout.slots[9].z };
            Check(!garden.AddPlotPair(new[] { layout.slots[8], invalidSecond }) && fixture.transform.childCount == childrenBefore && garden.beds.Length == 8,
                "An invalid second slot leaves no first-slot orphan or partial bed purchase.");
            garden.state.coins = 80;
            repository.Write(garden.state);
            var expanded = repository.Load();
            Check(expanded != null && expanded.plants.Length == 8 && expanded.coins == 80 && expanded.stock[0].inventory == 7,
                "An expanded eight-bed profile persists with exact coins and global stock.");
            Check(File.Exists(savePath + ".bak") && !File.Exists(savePath + ".tmp"), "Atomic replacement retains a backup and consumes its temporary file.");

            garden.state.coins = 25; repository.Write(garden.state);
            File.WriteAllText(savePath, "{ corrupt fixture");
            var recovered = repository.Load();
            Check(recovered != null && recovered.coins == 80 && recovered.plants.Length == 8,
                "Corrupt primary JSON recovers the previous valid eight-bed backup.");
            var invalid = new UnityGardenSave { plants = new GardenPlantState[7] };
            File.WriteAllText(savePath, JsonUtility.ToJson(invalid));
            recovered = repository.Load();
            Check(recovered != null && recovered.coins == 80 && recovered.plants.Length == 8,
                "Invalid odd plot count recovers the valid backup.");

            var duplicate = JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(expanded));
            duplicate.coins = 13;
            duplicate.stock = new[] {
                new GardenStock { species = "daisy", inventory = 7, seeds = 7 },
                new GardenStock { species = "daisy", inventory = 9, seeds = 1 }
            };
            File.WriteAllText(savePath, JsonUtility.ToJson(duplicate));
            recovered = repository.Load();
            Check(recovered != null && recovered.coins == 80 && recovered.stock.Length == 1 && recovered.stock[0].inventory == 7,
                "Duplicate global stock rejects the primary and recovers a single-owner backup.");

            var filteredRepository = new GardenSaveRepository(savePath, id => catalog != null ? catalog.Find(id) != null : id == "daisy");
            var unknownPlant = JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(expanded));
            unknownPlant.coins = 12; unknownPlant.plants[0].species = "unknown-grown-species";
            File.WriteAllText(savePath, JsonUtility.ToJson(unknownPlant));
            recovered = filteredRepository.Load();
            Check(recovered != null && recovered.coins == 12 && recovered.plants[0].species == GardenSaveRepository.MigratedPlotSpecies &&
                !recovered.plants[0].planted && recovered.plants[0].growth == 0 && filteredRepository.MigratedPlots == 1 && !filteredRepository.FoundUnreadable,
                "An unavailable planted species migrates to an empty daisy bed instead of rejecting the primary save.");
            var compatibility = new GardenSaveRepository(savePath).Load();
            Check(compatibility != null && compatibility.coins == 12 && compatibility.plants[0].species == "unknown-grown-species",
                "The optional catalog predicate preserves repository use without a species filter.");

            var unknownStock = JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(expanded));
            unknownStock.coins = 44;
            unknownStock.stock = new[] {
                new GardenStock { species = "daisy", inventory = 7, seeds = 7 },
                new GardenStock { species = "unknown-retained-stock", inventory = 5, seeds = 2 }
            };
            GardenCropInventory.Ensure(unknownStock);
            File.WriteAllText(savePath, JsonUtility.ToJson(unknownStock));
            var retained = filteredRepository.Load();
            Check(retained != null && retained.coins == 44 && retained.stock.Length == 2 && retained.stock[1].inventory == 5 && retained.stock[1].seeds == 2,
                "Catalog validation retains unknown inventory and seeds without deleting ownership.");
            filteredRepository.Write(retained);
            retained = filteredRepository.Load();
            Check(retained != null && retained.stock[1].species == "unknown-retained-stock" && retained.stock[1].inventory == 5 && retained.stock[1].seeds == 2,
                "Unknown retained stock survives a subsequent atomic write and reload.");

            var future = JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(expanded)); future.schema = GardenCultivationClock.SaveSchema + 1;
            File.WriteAllText(savePath, JsonUtility.ToJson(future));
            string futureText = File.ReadAllText(savePath), backupText = File.ReadAllText(savePath + ".bak");
            bool futureRejected = false;
            try { filteredRepository.Load(); }
            catch (NotSupportedException) { futureRejected = true; }
            Check(futureRejected && File.ReadAllText(savePath) == futureText && File.ReadAllText(savePath + ".bak") == backupText,
                "Future schema still rejects explicitly and leaves both primary and backup unchanged.");
        }
        catch (Exception error) { errors.Add(error.GetType().Name + ": " + error.Message); }
        finally
        {
            // This object tree contains only fixtures created above; never destroy game content.
            if (fixture != null) UnityEngine.Object.DestroyImmediate(fixture);
            if (savePath != null)
            {
                try {
                    foreach (string suffix in new[] { "", ".bak", ".tmp" }) if (File.Exists(savePath + suffix)) File.Delete(savePath + suffix);
                    if (Directory.Exists(directory)) Directory.Delete(directory, false);
                }
                catch (Exception error) { errors.Add("Temporary fixture cleanup: " + error.Message); }
            }
        }
        return JsonUtility.ToJson(new Result { passed = errors.Count == 0, checks = checks, evidence = evidence.ToArray(), errors = errors.ToArray() }, true);
    }
}
