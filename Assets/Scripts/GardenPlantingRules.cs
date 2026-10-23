using System;
using System.Collections.Generic;

// Jedna decyzja dla polecenia Posadź, HUD i dymka. Wybór nie zużywa nasion ani monet.
public static class GardenPlantingRules
{
    public static string Species(UnityGardenSave save,string preferred,Predicate<string> canPlant)
    {
        if(save==null||canPlant==null)return null;
        bool Allowed(string id)=>!string.IsNullOrWhiteSpace(id)&&canPlant(id);
        if(Allowed(preferred)&&Seeds(save,preferred)>0)return preferred;
        foreach(var stock in save.stock??Array.Empty<GardenStock>())
            if(stock!=null&&stock.seeds>0&&Allowed(stock.species))return stock.species;
        return Allowed(preferred)?preferred:null;
    }

    static int Seeds(UnityGardenSave save,string species)
    {foreach(var stock in save.stock??Array.Empty<GardenStock>())if(stock!=null&&stock.species==species)return stock.seeds;return 0;}

    // Prezenty samouczka (25 s zamiast czasu gatunku): obie stokrotki startu mapy, póki nie było zbioru. Rozdział 1 Kroniki
    // chce 2 zbiorów, a z jednym prezentem drugi plon był najwcześniej po 12 min (bot pierwszych minut 23.10.2026,
    // Docs/Analiza/pierwsze_minuty_prezent.py). Stary zapis z samą flagą tutorialGift liczy się jako jeden prezent.
    public const int TutorialGiftCount=2;
    public static int TutorialGiftsUsed(UnityGardenSave save)=>save==null?0:Math.Max(save.tutorialGifts,save.tutorialGift?1:0);
    public static bool IsTutorialGift(UnityGardenSave save,string species)=>save!=null&&save.harvests==0&&species==NativeGarden.TutorialGiftSpecies&&TutorialGiftsUsed(save)<TutorialGiftCount;
    public static void UseTutorialGift(UnityGardenSave save){save.tutorialGifts=TutorialGiftsUsed(save)+1;save.tutorialGift=true;}

    // Tylko nowy profil mapy. Istniejący zapis i autorska scena T02 nie przechodzą tą ścieżką.
    public static void PrepareMapStart(UnityGardenSave save)
    {
        if(save?.plants==null)throw new ArgumentNullException(nameof(save));
        string[] start={"tulip","daisy","tulip","radish","pansy","daisy"};
        for(int i=0;i<save.plants.Length;i++)
        {
            var plant=save.plants[i]??(save.plants[i]=new GardenPlantState());
            plant.planted=false;plant.growth=0;plant.gift=false;plant.readyAtMs=0;
            if(i<start.Length)plant.species=start[i];
        }
        var unlocked=new List<string>(save.unlockedSpecies==null||save.unlockedSpecies.Length==0?new[]{"rose","daisy","sunflower","lavender","pansy","tulip"}:save.unlockedSpecies);
        foreach(string species in start)if(!unlocked.Contains(species))unlocked.Add(species);
        save.unlockedSpecies=unlocked.ToArray();save.clock=null;
    }
}
