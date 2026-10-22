#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;

/// <summary>Actual-JS fixtures plus native serializer/repository boundaries; never opens the user's profile.</summary>
public static class GardenProgressionEvidence
{
    [Serializable] public sealed class Result{public bool passed;public int checks,wisdomVectors,unlockVectors;public string[] evidence,errors;}
    [Serializable] sealed class WisdomCase{public int points,level,currentLevelPoints,nextLevelPoints;public string title;public float progress;}
    [Serializable] sealed class UnlockCase{public int points,harvests,level;public string[] fresh;}
    [Serializable] sealed class SourceCases{public WisdomCase[] levels;public UnlockCase[] unlocks;}
    static readonly string[] Initial={"rose","daisy","sunflower","lavender","pansy","tulip"};
    static UnityGardenSave Fixture(int points=0,int celebrated=1)
    {
        var save=new UnityGardenSave{coins=0,wisdom=points,plants=new GardenPlantState[6],stock=new[]{new GardenStock{species="rose",inventory=7,seeds=2}},unlockedSpecies=(string[])Initial.Clone(),progression=new GardenProgressionState{initialized=true,celebrated=celebrated}};
        for(int i=0;i<6;i++)save.plants[i]=new GardenPlantState{species="rose",growth=.5f,moisture=50};GardenCropInventory.Ensure(save);return save;
    }
    static bool Same(string[] a,string[] b){if(a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return true;}
    static GardenStock Stock(UnityGardenSave save,string id){foreach(var stock in save.stock)if(stock.species==id)return stock;return null;}
    public static string Run(GardenSpeciesCatalog catalog=null)
    {
        var evidence=new List<string>();var errors=new List<string>();int wisdomVectors=0,unlockVectors=0;string folder=null;
        void Check(bool ok,string text){evidence.Add((ok?"PASS ":"FAIL ")+text);if(!ok)errors.Add(text);}
        try
        {
            var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Editor/Evidence/progression-source-cases.json");if(!asset)throw new InvalidOperationException("Actual source progression fixtures are missing.");var source=JsonUtility.FromJson<SourceCases>(asset.text);
            bool levelsMatch=true;foreach(var test in source.levels){var actual=GardenProgressionRules.Wisdom(test.points);wisdomVectors++;levelsMatch&=actual.points==test.points&&actual.level==test.level&&actual.title==test.title&&actual.currentLevelPoints==test.currentLevelPoints&&actual.nextLevelPoints==test.nextLevelPoints&&Mathf.Abs(actual.progress-test.progress)<.000001f;}
            Check(wisdomVectors==300&&levelsMatch,"All 300 actual JS wisdom threshold-minus/at/plus vectors match level, title, thresholds and progress.");
            bool unlocksMatch=true;foreach(var test in source.unlocks){var save=Fixture(test.points,test.level);save.harvests=test.harvests;var actual=GardenProgressionRules.Advance(save);unlockVectors++;unlocksMatch&=Same(actual.species,test.fresh);}
            Check(unlockVectors==270&&unlocksMatch,"All 270 actual JS unlock states match the exact supported-species order and harvest OR level semantics.");
            int supported=0;foreach(var rule in GardenProgressionSourceData.Species)if(rule.supportedGround)supported++;Check(GardenProgressionSourceData.Levels.Length==100&&GardenProgressionSourceData.Species.Length==66&&supported==30,"Source tables retain 100 levels, 66 records and exactly 30 supported outdoor coin crops.");
            bool catalogMatch=catalog&&catalog.entries?.Length==52;foreach(var entry in catalog?.entries??Array.Empty<GardenSpeciesVisual>()){var meta=GardenProgressionRules.Species(entry.rule.id);catalogMatch&=meta!=null&&entry.rule.unlockHarvests==meta.harvests&&entry.rule.reqLevel==meta.level&&entry.rule.needsGreenhouse==meta.greenhouse&&entry.rule.dewPrice==meta.dewPrice&&entry.rule.storyOnly==meta.storyOnly&&entry.rule.group==meta.group&&entry.phases?.Length==4;}
            Check(catalogMatch,"All 52 retained catalog entries have refreshed source unlock metadata and four accepted phases.");
            var basil=GardenProgressionRules.Species("basil");Check(!GardenProgressionRules.Eligible(basil,6,1)&&GardenProgressionRules.Eligible(basil,7,1)&&GardenProgressionRules.Eligible(basil,0,2),"Basil opens after seven harvests OR wisdom level two, not both.");
            Check(!GardenProgressionRules.Eligible(GardenProgressionRules.Species("sun_rose"),100000,100),"Story-only Sun Rose stays excluded even at maximum harvests and level.");
            var legacy=Fixture(60);legacy.schema=4;legacy.carePoints=75;legacy.progression=null;legacy.coins=83;GardenProgressionRules.Ensure(legacy);var old=GardenProgressionRules.Advance(legacy);
            Check(legacy.progression.celebrated==4&&!old.LeveledUp&&old.coins==0&&legacy.coins==83&&GardenProgressionRules.TotalPoints(legacy)==135&&Stock(legacy,"rose").inventory==7&&Stock(legacy,"rose").seeds==2,"Schema-four migration preserves both point ledgers and stock and never pays historical level rewards.");
            foreach(bool nullArray in new[]{true,false}){var implicitInitial=Fixture();implicitInitial.schema=2;implicitInitial.unlockedSpecies=nullArray?null:Array.Empty<string>();implicitInitial.progression=null;implicitInitial=JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(implicitInitial));GardenProgressionRules.Ensure(implicitInitial);Check(Same(implicitInitial.unlockedSpecies,Initial),"Actual JsonUtility missing/empty legacy unlock array retains all six accepted initial discoveries: "+nullArray);}
            var jump=Fixture(135);var reward=GardenProgressionRules.Advance(jump);Check(reward.fromLevel==1&&reward.level==4&&reward.coins==45&&jump.coins==45&&Stock(jump,"basil").seeds==1&&Stock(jump,"zinnia").seeds==1,"A real 1-to-4 jump pays exactly 10+15+20 coins and one basil/zinnia seed each.");
            var again=GardenProgressionRules.Advance(jump);Check(!again.LeveledUp&&again.coins==0&&again.giftSpecies.Length==0&&jump.coins==45&&Stock(jump,"basil").seeds==1,"Repeated progression checks cannot duplicate level coins or seed gifts.");
            var copy=JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(jump));again=GardenProgressionRules.Advance(copy);Check(!again.LeveledUp&&copy.progression.celebrated==4&&copy.coins==45&&Stock(copy,"rose").inventory==7,"Actual JsonUtility roundtrip preserves level receipt and quality stock without duplicate payout.");
            Check(copy.plants.Length==6&&copy.plants[0].growth==.5f&&copy.plants[0].moisture==50,"Progression never adds plot objects or rewrites cultivation state.");
            var pouch=Fixture(30);pouch.stock=new[]{new GardenStock{species="basil",seeds=999}};GardenCropInventory.Ensure(pouch);GardenProgressionRules.Advance(pouch);Check(Stock(pouch,"basil").seeds==1000,"Actual source addSeeds has no 999 cap; a level gift increments 999 to 1000 without truncation.");
            var later=Fixture(4020,10);var lateReward=GardenProgressionRules.Advance(later);bool plantable=true;foreach(string id in lateReward.giftSpecies)plantable&=GardenProgressionRules.PlantableGift(later,id)==id;Check(lateReward.coins==775&&lateReward.giftSpecies.Length==5&&plantable&&Stock(later,"fig")==null&&Stock(later,"tree_of_life")==null,"New level gifts use plantable species, without inventing greenhouse or dew cultivation.");
            var full=Fixture(30);full.coins=int.MaxValue;var overflow=GardenProgressionRules.Advance(full);var pending=GardenProgressionRules.Advance(full);Check(overflow.rewardPending&&pending.rewardPending&&!pending.Changed&&full.coins==int.MaxValue&&full.progression.celebrated==1&&Stock(full,"basil")==null,"Full integer coin ledger keeps rewards pending; an unchanged retry neither pays nor marks the level claimed.");
            full.coins-=10;reward=GardenProgressionRules.Advance(full);Check(reward.coins==10&&full.coins==int.MaxValue&&full.progression.celebrated==2&&Stock(full,"basil").seeds==1,"After ledger space returns, the pending award is delivered exactly once.");
            var fullSeeds=Fixture(30);fullSeeds.stock=new[]{new GardenStock{species="basil",seeds=int.MaxValue}};GardenCropInventory.Ensure(fullSeeds);pending=GardenProgressionRules.Advance(fullSeeds);Check(pending.rewardPending&&fullSeeds.coins==0&&fullSeeds.progression.celebrated==1&&Stock(fullSeeds,"basil").seeds==int.MaxValue,"A full integer seed stack preserves the whole pending award instead of losing or wrapping the gift.");
            var collected=Fixture();GardenProgressionRules.RecordHarvest(collected,"rose");GardenProgressionRules.RecordHarvest(collected,"rose");GardenProgressionRules.RecordHarvest(collected,"basil");Check(Same(collected.progression.harvestedSpecies,new[]{"rose","basil"}),"Only explicit successful harvest records create unique Chronicle species evidence; existing plain stock is not fabricated history.");
            folder=Path.Combine(Application.temporaryCachePath,"garden-progression-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"fixture.json");var repository=new GardenSaveRepository(path,id=>id=="rose");repository.Write(jump);var loaded=repository.Load();Check(loaded.schema==GardenCultivationClock.SaveSchema&&loaded.progression.celebrated==4&&loaded.coins==45&&Stock(loaded,"basil").seeds==1&&Stock(loaded,"rose").inventory==7,"A real isolated repository save/reload preserves schema-five receipts, exact seeds and old lots.");
            repository.Write(jump);var bad=JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(jump));bad.progression.celebrated=0;File.WriteAllText(path,JsonUtility.ToJson(bad));loaded=repository.Load();Check(loaded!=null&&loaded.progression.celebrated==4&&loaded.coins==45,"Malformed schema-five progression recovers a valid backup without weakening lot-sum validation.");
            bad.schema=GardenCultivationClock.SaveSchema+1;File.WriteAllText(path,JsonUtility.ToJson(bad));bool future=false;try{repository.Load();}catch(NotSupportedException){future=true;}Check(future,"Future schema rejection never falls back and overwrites a newer profile.");
        }
        catch(Exception error){errors.Add(error.GetType().Name+": "+error.Message);}
        finally{if(folder!=null&&Directory.Exists(folder)){foreach(var path in Directory.GetFiles(folder))File.Delete(path);Directory.Delete(folder,false);}}
        return JsonUtility.ToJson(new Result{passed=errors.Count==0,checks=evidence.Count,wisdomVectors=wisdomVectors,unlockVectors=unlockVectors,evidence=evidence.ToArray(),errors=errors.ToArray()},true);
    }
}
#endif
