using System;
using System.Linq;
using NUnit.Framework;

public class StartINasionaTests
{
    static Type Typ(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);
    static object Nowy(string name,params (string field,object value)[] fields)
    {var o=Activator.CreateInstance(Typ(name));foreach(var f in fields)o.GetType().GetField(f.field).SetValue(o,f.value);return o;}
    static object Pole(object o,string field)=>o.GetType().GetField(field).GetValue(o);
    static Array Tablica(string name,params object[] values)
    {var a=Array.CreateInstance(Typ(name),values.Length);for(int i=0;i<values.Length;i++)a.SetValue(values[i],i);return a;}
    static object Nasiona(string species,int count)=>Nowy("GardenStock",("species",species),("seeds",count));
    static object Zapis(params object[] stock)=>Nowy("UnityGardenSave",("stock",Tablica("GardenStock",stock)),("coins",17));
    static string Wybierz(object save,string preferred,params string[] allowed)=>
        (string)Typ("GardenPlantingRules").GetMethod("Species").Invoke(null,new object[]{save,preferred,new Predicate<string>(s=>allowed.Contains(s))});

    [Test]
    public void PosadzNajpierwZuzywaZapasGatunkuRabaty()
    {
        var tulipan=Nasiona("tulip",2);var rzodkiewka=Nasiona("radish",3);var save=Zapis(rzodkiewka,tulipan);
        Assert.That(Wybierz(save,"tulip","tulip","radish"),Is.EqualTo("tulip"));
        Assert.That(Pole(tulipan,"seeds"),Is.EqualTo(2),"sam podgląd nie zużywa nasion");
        Assert.That(Pole(save,"coins"),Is.EqualTo(17));
    }

    [Test]
    public void ZapasInnegoDozwolonegoGatunkuMaPierwszenstwoPrzedKupnem()
    {
        var save=Zapis(Nasiona("fig",4),Nasiona("rose",0),Nasiona("radish",1));
        Assert.That(Wybierz(save,"rose","rose","radish"),Is.EqualTo("radish"));
        Assert.That(Pole(((Array)Pole(save,"stock")).GetValue(0),"seeds"),Is.EqualTo(4),"niedostępny prezent pozostaje własnością gracza");
        Assert.That(Pole(save,"coins"),Is.EqualTo(17));
    }

    [Test]
    public void PosadzMozeWybracZapasGdyPoprzedniGatunekRabatyJestZamkniety()
    {Assert.That(Wybierz(Zapis(Nasiona("radish",1)),"fig","radish"),Is.EqualTo("radish"));}

    [Test]
    public void BezZapasuPosadzWybieraZakupTylkoDozwolonegoGatunkuRabaty()
    {
        var save=Zapis(Nasiona("fig",2),Nasiona("tulip",0));
        Assert.That(Wybierz(save,"tulip","tulip"),Is.EqualTo("tulip"));
        Assert.That(Wybierz(save,"fig","tulip"),Is.Null);
        Assert.That(Wybierz(save,"tulip","tulip"),Is.EqualTo("tulip"),"odczyt nie zmienia kolejnego wyniku");
    }

    [Test]
    public void NowyProfilMapyMaPusteSzybkieRabatyIOdblokowanaRzodkiewke()
    {
        var original=new[]{"rose","daisy","sunflower","lavender","pansy","tulip"};
        foreach(var unlocked in new string[][]{null,Array.Empty<string>(),original})
        {
        var plants=original.Select(s=>Nowy("GardenPlantState",("species",s),("planted",true),("growth",1f))).ToArray();
        var save=Nowy("UnityGardenSave",("plants",Tablica("GardenPlantState",plants)),("unlockedSpecies",unlocked),
            ("clock",Nowy("GardenClockState",("lastSimAtMs",1000d))));
        Typ("GardenPlantingRules").GetMethod("PrepareMapStart").Invoke(null,new[]{save});
        var expected=new[]{"tulip","daisy","tulip","radish","pansy","daisy"};
        for(int i=0;i<plants.Length;i++)
        {
            Assert.That(Pole(plants[i],"species"),Is.EqualTo(expected[i]));
            Assert.That(Pole(plants[i],"planted"),Is.False);Assert.That(Pole(plants[i],"growth"),Is.EqualTo(0f));
        }
        Assert.That((string[])Pole(save,"unlockedSpecies"),Does.Contain("radish"));
        Assert.That((string[])Pole(save,"unlockedSpecies"),Does.Contain("rose"),"róża zostaje do kupienia na straganie");
        Assert.That((string[])Pole(save,"unlockedSpecies"),Does.Contain("lavender"));
        Assert.That(Pole(save,"clock"),Is.Null);
        Assert.That(Pole(save,"tutorialGift"),Is.False,"prezent stokrotki przyznaje dopiero prawdziwe sadzenie");
        }
    }
}
