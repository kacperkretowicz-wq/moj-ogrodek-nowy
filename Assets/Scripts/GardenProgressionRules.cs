using System;
using System.Collections.Generic;

[Serializable] public sealed class GardenProgressionState
{
    public bool initialized;
    public int celebrated;
    public string[] harvestedSpecies = Array.Empty<string>();
}

public readonly struct GardenWisdomLevel
{
    public readonly int level,points;
    public readonly string title;
    public GardenWisdomLevel(int level,int points,string title){this.level=level;this.points=points;this.title=title;}
}

public readonly struct GardenWisdomInfo
{
    public readonly int level,points,currentLevelPoints,nextLevelPoints;
    public readonly string title;
    public readonly float progress;
    public GardenWisdomInfo(GardenWisdomLevel current,int points,int next){level=current.level;this.points=points;title=current.title;currentLevelPoints=current.points;nextLevelPoints=next;progress=next<0?1:(float)Math.Max(0,Math.Min(1,(points-current.points)/(double)(next-current.points)));}
}

public sealed class GardenSpeciesUnlock
{
    public readonly string id,name,group;
    public readonly int harvests,level,dewPrice;
    public readonly bool greenhouse,storyOnly,supportedGround;
    public GardenSpeciesUnlock(string id,string name,string group,int harvests,int level,bool greenhouse,int dew,bool storyOnly,bool supported){this.id=id;this.name=name;this.group=group;this.harvests=harvests;this.level=level;this.greenhouse=greenhouse;dewPrice=dew;this.storyOnly=storyOnly;supportedGround=supported;}
}

public sealed class GardenProgressionChange
{
    public int fromLevel,level,coins;
    public string[] species=Array.Empty<string>(),giftSpecies=Array.Empty<string>();
    public bool rewardPending;
    public bool LeveledUp=>level>fromLevel;
    public bool Changed=>LeveledUp||species.Length>0;
}

/// <summary>Pure source progression, restricted to the 30 existing outdoor coin crops. Never adds plot objects.</summary>
public static class GardenProgressionRules
{
    public static int TotalPoints(UnityGardenSave save)=>(int)Math.Min(int.MaxValue,Math.Max(0L,save?.wisdom??0)+Math.Max(0L,save?.carePoints??0));
    public static GardenWisdomInfo Wisdom(int points)
    {
        points=Math.Max(0,points);var levels=GardenProgressionSourceData.Levels;int index=0;
        while(index+1<levels.Length&&points>=levels[index+1].points)index++;
        return new GardenWisdomInfo(levels[index],points,index+1<levels.Length?levels[index+1].points:-1);
    }
    public static GardenSpeciesUnlock Species(string id){foreach(var rule in GardenProgressionSourceData.Species)if(rule.id==id)return rule;return null;}
    public static bool Eligible(GardenSpeciesUnlock rule,int harvests,int level)=>rule!=null&&!rule.storyOnly&&rule.harvests<900&&(harvests>=rule.harvests||rule.level>1&&level>=rule.level);
    public static int HarvestPoints(string rarity)=>rarity=="mythic"?25:rarity=="exotic"?14:rarity=="rare"?8:4;
    public static string Gift(int level)=>level switch{2=>"basil",4=>"zinnia",6=>"bellflower",8=>"carnation",10=>"sage",12=>"lucky_bamboo",14=>"fig",16=>"sapphire_iris",18=>"silver_edelweiss",20=>"tree_of_life",_=>null};
    public static void Ensure(UnityGardenSave save)
    {
        if(save==null)throw new ArgumentNullException(nameof(save));
        if(save.progression==null||!save.progression.initialized)
        {
            // Source legacy policy: previous levels are acknowledged, not paid a second time.
            save.progression=new GardenProgressionState{initialized=true,celebrated=Wisdom(TotalPoints(save)).level};
        }
        save.progression.harvestedSpecies??=Array.Empty<string>();
        if(save.unlockedSpecies==null||save.unlockedSpecies.Length==0)save.unlockedSpecies=new[]{"rose","daisy","sunflower","lavender","pansy","tulip"};
    }
    public static void RecordHarvest(UnityGardenSave save,string species)
    {
        Ensure(save);if(string.IsNullOrWhiteSpace(species)||Array.IndexOf(save.progression.harvestedSpecies,species)>=0)return;
        var list=new List<string>(save.progression.harvestedSpecies){species};save.progression.harvestedSpecies=list.ToArray();
    }
    public static string PlantableGift(UnityGardenSave save,string intended,Predicate<string> available=null)
    {
        bool CanPlant(string id){var rule=Species(id);return rule!=null&&rule.supportedGround&&!rule.greenhouse&&!rule.storyOnly&&rule.dewPrice==0&&Array.IndexOf(save.unlockedSpecies,id)>=0&&(available==null||available(id));}
        if(CanPlant(intended))return intended;
        // Ten sam zapis daje ten sam prezent: najnowszy odkryty gatunek, który rzeczywiście można posadzić.
        for(int i=save.unlockedSpecies.Length-1;i>=0;i--)if(CanPlant(save.unlockedSpecies[i]))return save.unlockedSpecies[i];
        return null;
    }
    public static GardenProgressionChange Advance(UnityGardenSave save)=>AdvanceWithAvailableGifts(save,null);
    public static GardenProgressionChange AdvanceWithAvailableGifts(UnityGardenSave save,Predicate<string> available)
    {
        Ensure(save);var info=Wisdom(TotalPoints(save));var result=new GardenProgressionChange{fromLevel=save.progression.celebrated,level=info.level};
        var unlocked=new List<string>(save.unlockedSpecies);var fresh=new List<string>();
        foreach(var rule in GardenProgressionSourceData.Species)if(rule.supportedGround&&!unlocked.Contains(rule.id)&&Eligible(rule,save.harvests,info.level)){unlocked.Add(rule.id);fresh.Add(rule.id);}
        save.unlockedSpecies=unlocked.ToArray();result.species=fresh.ToArray();
        if(info.level<=save.progression.celebrated){result.level=result.fromLevel;return result;}
        long bonus=0;for(int level=save.progression.celebrated+1;level<=info.level;level++)bonus+=level*5;
        if(bonus>(long)int.MaxValue-save.coins){result.level=result.fromLevel;result.rewardPending=true;return result;}
        var gifts=new List<string>();var additions=new Dictionary<string,int>();
        for(int level=save.progression.celebrated+1;level<=info.level;level++)
        {
            string intended=Gift(level);if(intended==null)continue;string gift=PlantableGift(save,intended,available);
            if(gift==null){result.level=result.fromLevel;result.rewardPending=true;return result;}
            gifts.Add(gift);additions[gift]=additions.TryGetValue(gift,out int count)?count+1:1;
        }
        foreach(var addition in additions)foreach(var existing in save.stock??Array.Empty<GardenStock>())
            if(existing.species==addition.Key&&(long)existing.seeds+addition.Value>int.MaxValue){result.level=result.fromLevel;result.rewardPending=true;return result;}
        GardenCropInventory.Ensure(save);
        foreach(string gift in gifts)
        {
            GardenStock stock=null;foreach(var existing in save.stock)if(existing.species==gift){stock=existing;break;}
            if(stock==null){stock=new GardenStock{species=gift,lots=Array.Empty<GardenCropLot>(),lotsInitialized=true};Array.Resize(ref save.stock,save.stock.Length+1);save.stock[^1]=stock;}
            stock.seeds++;
        }
        save.progression.celebrated=info.level;save.coins+=(int)bonus;result.coins=(int)bonus;result.giftSpecies=gifts.ToArray();return result;
    }
}
