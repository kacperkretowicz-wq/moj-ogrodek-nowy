using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Isolated care/quality/inventory fixtures; no scene object or user's save is accessed.</summary>
public static class GardenQualityEvidence
{
    [Serializable] public sealed class Result { public bool passed; public int checks; public string[] evidence, errors; }
    const double Start = 1770000000000;
    static PlantRule Rose => new PlantRule { id="rose",name="Róża Angielska",growMinutes=300,dryRate=7,
        moistureMin=30,moistureMax=70,sun="sun",yieldMin=2,yieldMax=4,productPrice=16,tolerance=14,rarity="rare" };
    static UnityGardenSave Fixture()
    {
        var save=new UnityGardenSave {schema=3,plants=new GardenPlantState[6],stock=new[]{new GardenStock{species="rose",inventory=7,seeds=2}}};
        for(int i=0;i<6;i++)save.plants[i]=new GardenPlantState{species="rose",growth=.1f,moisture=50};
        return save;
    }
    static UnityGardenSave Copy(UnityGardenSave save)=>JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(save));
    static int QualityCount(GardenStock stock,string quality){int total=0;foreach(var lot in stock.lots)if(lot.quality==quality)total+=lot.count;return total;}

    public static string Run(GardenSpeciesCatalog catalog=null)
    {
        var evidence=new List<string>();var errors=new List<string>();int checks=0;
        void Check(bool condition,string text){checks++;evidence.Add((condition?"PASS ":"FAIL ")+text);if(!condition)errors.Add(text);}
        string directory=null,path=null;
        try
        {
            var rose=Rose;
            if(catalog){var actual=catalog.Find("rose")?.rule;Check(actual!=null&&actual.tolerance==14&&actual.rarity=="rare"&&actual.productPrice==25,
                "The active flower catalog has the actual source rose care threshold, rarity and base price.");}
            // Exercise Unity's real null-array round trip before normalization:
            // older inventory must survive even when its absent lots become [].
            var legacy=Copy(Fixture());GardenCropInventory.Ensure(legacy);var stock=legacy.stock[0];
            Check(stock.inventory==7&&stock.seeds==2&&stock.lots.Length==1&&stock.lots[0].quality=="plain"&&stock.lots[0].count==7&&!stock.lots[0].ageKnown,
                "Legacy aggregate stock becomes one plain unknown-age lot, preserving all products and seeds.");
            GardenCropInventory.Ensure(legacy);Check(stock.inventory==7&&stock.lots[0].count==7,
                "Repeated normalization never counts the compatibility mirror twice.");
            GardenCropInventory.Add(stock,2,"fine",null,Start);GardenCropInventory.Add(stock,3,"grand",null,Start+1000);
            Check(stock.inventory==12&&stock.lots.Length==3&&stock.seeds==2,
                "Fine and grand crops remain distinct owned lots and their aggregate mirror stays exact.");
            GardenCropInventory.Add(stock,1,"fine",null,Start+5000);
            Check(GardenCropInventory.FindLot(stock,new GardenCropSelection("rose","fine",null)).harvestedAtMs==Start,
                "Merging fresh crops preserves the oldest known harvest time.");
            GardenCropInventory.Add(stock,1,"plain",null,Start);
            Check(!GardenCropInventory.FindLot(stock,new GardenCropSelection("rose","plain",null)).ageKnown&&stock.inventory==14,
                "Merging a fresh plain crop into legacy plain stock keeps its unknown age and correct quantity.");
            Check(GardenCultivationRules.ItemUnitPrice(16,"grand")==27&&GardenCultivationRules.ItemUnitPrice(16,"grand")*3==81,
                "Source unit rounding values three grand roses at 27 each, 81 total.");
            Check(GardenCultivationRules.QualityForRoll(0,.249999,false)=="grand"&&GardenCultivationRules.QualityForRoll(0,.25,false)=="fine"&&
                GardenCultivationRules.QualityForRoll(0,.7,false)=="plain"&&GardenCultivationRules.QualityForRoll(1,.1,false)=="fine",
                "Quality boundaries retain source strict thresholds and remove grand chance after one stress hour.");
            long fineCycle=1;while(GardenCultivationRules.RollHarvest(31,fineCycle,2,4,14,7).quality!="fine"&&fineCycle<1000)fineCycle++;
            Check(GardenCultivationRules.RollHarvest(31,fineCycle,2,4,14,7).quality=="fine"&&GardenCultivationRules.RollHarvest(31,fineCycle,2,4,14,7.00001).quality=="plain",
                "Stress exactly at half tolerance still rolls; strictly greater stress forces plain quality.");
            var normal=GardenCultivationRules.RollHarvest(31,9,2,4,14,0);var weak=GardenCultivationRules.RollHarvest(31,9,2,4,14,0,true);
            var nibbled=GardenCultivationRules.RollHarvest(31,9,2,4,14,0,false,true);
            Check(weak.quality=="weak"&&weak.count==Math.Max(1,normal.count-1)&&nibbled.count==Math.Max(1,normal.count-1)&&nibbled.quality==normal.quality,
                "Existing source weakness/nibbling fields reduce quantity once and preserve the exact quality semantics.");
            var hardened=GardenCultivationRules.RollHarvest(31,fineCycle,2,4,14,7,false,false,false,true);
            Check(hardened.quality=="grand","An existing source hardened flag promotes fine to grand by one tier.");

            var ordered=new GardenStock{species="rose",inventory=0,seeds=3};GardenCropInventory.Ensure(ordered);
            GardenCropInventory.Add(ordered,3,"grand");GardenCropInventory.Add(ordered,2,"fine");GardenCropInventory.Add(ordered,2,"plain");GardenCropInventory.Add(ordered,1,"weak");
            Check(GardenCropInventory.ConsumeCheapest(ordered,rose,2)&&QualityCount(ordered,"weak")==0&&QualityCount(ordered,"plain")==1&&
                QualityCount(ordered,"fine")==2&&QualityCount(ordered,"grand")==3&&ordered.seeds==3,
                "Halina-style consumption takes lowest actual unit prices first and preserves valuable crops and seeds.");
            var exact=Fixture();exact.stock=new[]{ordered};
            var selections=new[]{new GardenCropSelection("rose","grand",null),new GardenCropSelection("rose","fine",null),new GardenCropSelection("rose","grand",null)};
            string beforePreview=JsonUtility.ToJson(exact);
            Check(GardenCropInventory.TrySelect(exact,selections,false,out var preview)&&JsonUtility.ToJson(exact)==beforePreview&&
                preview.Length==2&&preview[0].quality=="grand"&&preview[0].count==2&&preview[1].quality=="fine"&&preview[1].count==1,
                "Preview groups exact selected lots in first-use order without consuming any crops.");
            var missing=new[]{new GardenCropSelection("rose","grand",null),new GardenCropSelection("rose","weak",null)};
            Check(!GardenCropInventory.TrySelect(exact,missing,true,out _)&&JsonUtility.ToJson(exact)==beforePreview,
                "A missing selected lot rejects the whole composition without partial consumption.");
            Check(GardenCropInventory.TrySelect(exact,selections,true,out var consumed)&&consumed[0].quality==preview[0].quality&&
                consumed[0].count==preview[0].count&&QualityCount(ordered,"grand")==1&&QualityCount(ordered,"fine")==1&&ordered.inventory==3,
                "Composition consumes exactly the previewed grand/fine stems and updates the aggregate once.");
            var stems=new[]{new GardenBouquetStem{id="rose",quality="grand",color="pink"},new GardenBouquetStem{id="rose",quality="plain",color="pink"}};
            Check(GardenBouquets.Value(stems,"jar","round")==71,
                "A mixed-quality two-rose round jar bouquet keeps source whole-bouquet rounding and is worth 71.");

            var care=Fixture();GardenCultivationClock.Ensure(care,Start);GardenHarvestState.Begin(care,care.plants[0],Start);
            care.plants[0].moisture=0;care.plants[0].stress=care.plants[0].stressTotal=0;
            GardenCultivationClock.Advance(care,_=>rose,Start+2*3600000,_=>12);
            Check(Math.Abs(care.plants[0].stressTotal-2)<1e-10&&Math.Abs(care.plants[0].stress-2)<1e-10&&care.plants[0].stressKind=="dry",
                "Actual fixed cultivation steps accumulate two hours of severe dryness into persisted care history.");
            care.plants[0].moisture=50;GardenCultivationClock.Advance(care,_=>rose,Start+3*3600000,_=>12);
            Check(care.plants[0].stress<1e-8&&Math.Abs(care.plants[0].stressTotal-2)<1e-10,
                "An hour of good moisture recovers current stress twice as fast while retaining total stress for crop quality.");
            var migrated=Fixture();GardenHarvestState.Ensure(migrated,Start);long oldId=migrated.plants[0].cycleId;
            Check(oldId>0&&!migrated.plants[0].careTracked,"A pre-quality crop gains a stable ID but no fabricated healthy care history.");
            migrated.plants[0].stressTotal=8;GardenHarvestState.Begin(migrated,migrated.plants[0],Start+1);
            Check(migrated.plants[0].cycleId!=oldId&&migrated.plants[0].careTracked&&migrated.plants[0].stressTotal==0&&migrated.plants[0].watered==0,
                "A real newly planted cycle gets a new persisted RNG identity and clean tracked care history.");
            migrated.plants[0].nibbled=migrated.plants[0].hardened=migrated.plants[0].weak=true;
            GardenHarvestState.Begin(migrated,migrated.plants[0],Start+2,true);
            Check(!migrated.plants[0].weak&&migrated.plants[0].nibbled&&migrated.plants[0].hardened,
                "Perennial reset matches the actual source: clears weakness, retains existing nibbling/hardening flags.");
            var roundtrip=Copy(care);var rolled=GardenCultivationRules.RollHarvest(care.seed,care.plants[0].cycleId,2,4,14,care.plants[0].stressTotal);
            var rerolled=GardenCultivationRules.RollHarvest(roundtrip.seed,roundtrip.plants[0].cycleId,2,4,14,roundtrip.plants[0].stressTotal);
            Check(rolled.count==rerolled.count&&rolled.quality==rerolled.quality&&roundtrip.plants[0].cycleId==care.plants[0].cycleId,
                "Reloading a crop preserves its care and produces the same deterministic quantity/quality.");

            directory=Path.Combine(Path.GetTempPath(),"MojOgrodek-Quality-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);path=Path.Combine(directory,"fixture.json");
            var repository=new GardenSaveRepository(path);GardenCropInventory.Ensure(care);repository.Write(care);var saved=repository.Load();
            // Unity JsonUtility measured a single-ULP change at ~2 stress hours.
            // This tolerance is many orders below one 5000 ms stress step; inventory,
            // identifiers and quality outcomes continue to use exact assertions.
            Check(saved!=null&&saved.plants[0].careTracked&&Math.Abs(saved.plants[0].stressTotal-care.plants[0].stressTotal)<1e-12&&saved.stock[0].inventory==7&&saved.stock[0].lots[0].count==7,
                "A real isolated save file preserves care history, crop identity and migrated stock without changing quantities.");
            var bad=Copy(care);bad.stock[0].inventory=999;repository.Write(bad);saved=repository.Load();
            Check(saved!=null&&saved.stock[0].inventory==7&&saved.stock[0].lots[0].count==7,
                "A corrupt compatibility total is rejected and recovers the valid atomic lot backup.");
        }
        catch(Exception error){errors.Add(error.GetType().Name+": "+error.Message);}
        finally
        {
            if(path!=null)foreach(string suffix in new[]{"",".bak",".tmp"})if(File.Exists(path+suffix))File.Delete(path+suffix);
            if(directory!=null&&Directory.Exists(directory))Directory.Delete(directory,false);
        }
        return JsonUtility.ToJson(new Result{passed=errors.Count==0,checks=checks,evidence=evidence.ToArray(),errors=errors.ToArray()},true);
    }
}
