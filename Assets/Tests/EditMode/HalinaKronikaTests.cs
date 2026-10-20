using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Audyt B4 i B1 (20.10): odstęp 30 min między wymianami prośby Haliny oraz Kronika, która nie pokazuje
// zadania niemożliwego do wykonania. Typy gry leżą w Assembly-CSharp, więc test woła je po nazwie
// (jak MapaStraganTests).
public class HalinaKronikaTests
{
    static Type Typ(string nazwa) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(nazwa)).FirstOrDefault(t => t != null);
    static void Pole(object o, string nazwa, object w) => o.GetType().GetField(nazwa).SetValue(o, w);

    const double Minuta = 60000, Start = 1.7e12;

    static object Prosby(double ostatniaWymiana)
    {
        var s = Activator.CreateInstance(Typ("GardenNeighborOrderState"));
        Pole(s, "lastSwapAtMs", ostatniaWymiana);
        return s;
    }

    static bool MoznaWymienic(object stan, double teraz) =>
        (bool)Typ("GardenNeighborOrders").GetMethod("CanSwapAt").Invoke(null, new[] { stan, (object)teraz });

    static int MinutDoWymiany(object stan, double teraz) =>
        (int)Typ("GardenNeighborOrders").GetMethod("SwapMinutesLeft").Invoke(null, new[] { stan, (object)teraz });

    [Test]
    public void WymianaProsbyMaOdstep30Minut()
    {
        Assert.IsTrue(MoznaWymienic(null, Start), "brak stanu: wymiana dostępna");
        Assert.IsTrue(MoznaWymienic(Prosby(0), Start), "stary zapis bez pola: wymiana dostępna");
        var po = Prosby(Start);
        Assert.IsFalse(MoznaWymienic(po, Start + Minuta), "minutę po wymianie: czekamy");
        Assert.AreEqual(29, MinutDoWymiany(po, Start + Minuta));
        Assert.AreEqual(1, MinutDoWymiany(po, Start + 29.5 * Minuta), "reszta minut zaokrąglana w górę");
        Assert.IsFalse(MoznaWymienic(po, Start + 30 * Minuta - 1));
        Assert.IsTrue(MoznaWymienic(po, Start + 30 * Minuta), "po 30 min: wymiana dostępna");
        Assert.AreEqual(0, MinutDoWymiany(po, Start + 30 * Minuta));
        Assert.IsTrue(MoznaWymienic(po, Start - Minuta), "zegar cofnięty przed wymianę: traktujemy jak naprawę zegara");
    }

    static object Zadanie(string rodzaj, bool stan)
    {
        var t = Activator.CreateInstance(Typ("GardenStoryTask"));
        Pole(t, "kind", rodzaj); Pole(t, "stateCheck", stan); Pole(t, "count", 1);
        return t;
    }

    static bool Obslugiwane(object zadanie) =>
        (bool)Typ("GardenStory").GetMethod("IsSupported").Invoke(null, new[] { zadanie });

    [Test]
    public void KronikaRozrozniaRodzajeZadanKtoreGraLiczy()
    {
        foreach (var r in new[] { "plant", "water", "harvest", "sell", "serve", "observe", "order", "bouquet", "gift", "drain" })
            Assert.IsTrue(Obslugiwane(Zadanie(r, false)), r);
        foreach (var r in new[] { "plots", "dew", "wisdom", "species" })
            Assert.IsTrue(Obslugiwane(Zadanie(r, true)), r + " (stan)");
        foreach (var r in new[] { "decor", "animals", "cellar", "house", "land", "greenhouse" })
            Assert.IsFalse(Obslugiwane(Zadanie(r, true)), r + " (stan)");
        foreach (var r in new[] { "feed", "cook", "trip", "market", "exhibition" })
            Assert.IsFalse(Obslugiwane(Zadanie(r, false)), r);
        Assert.IsFalse(Obslugiwane(null));
    }

    [Test]
    public void DwaPierwszeRozdzialyKronikiSaWykonalne()
    {
        // Źródło rozdziałów (to samo co GardenStoryBook.asset). Rozdziały 1–2 muszą używać tylko liczonych rodzajów;
        // trzeci (ozdoby) dziś czeka na „Urządź” i pokazuje „Ciąg dalszy Kroniki wkrótce”.
        string json = File.ReadAllText(Path.Combine(Application.dataPath, "Data/GardenStorySource.json"));
        var typZrodla = typeof(Zrodlo);
        var zrodlo = (Zrodlo)JsonUtility.FromJson(json, typZrodla);
        Assert.GreaterOrEqual(zrodlo.chapters.Length, 3);
        for (int c = 0; c < 2; c++)
            foreach (var t in zrodlo.chapters[c].tasks)
                Assert.IsTrue(Obslugiwane(Zadanie(t.kind, t.stateCheck)), zrodlo.chapters[c].id + ": " + t.kind);
        Assert.IsTrue(zrodlo.chapters[2].tasks.Any(t => !Obslugiwane(Zadanie(t.kind, t.stateCheck))),
            "rozdział 3 nadal ma zadanie bez systemu w grze — gdy to się zmieni, zaktualizuj test i listę w GardenStory");
    }

    [Serializable] class Zrodlo { public Rozdzial[] chapters; }
    [Serializable] class Rozdzial { public string id; public Zad[] tasks; }
    [Serializable] class Zad { public string kind; public bool stateCheck; }
}
