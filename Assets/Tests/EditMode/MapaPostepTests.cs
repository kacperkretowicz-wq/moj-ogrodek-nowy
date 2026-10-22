using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// B5/B12: miejsca czekające na funkcję nie pobierają pieniędzy, pary działają,
// a nowe prezenty awansu są sadzalne i księgowane w całości bez przepełnienia.
public class MapaPostepTests
{
    static Type Typ(string nazwa) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(nazwa)).First(t => t != null);
    static object Pole(object o, string nazwa) => o.GetType().GetField(nazwa).GetValue(o);
    static void Pole(object o, string nazwa, object wartosc) => o.GetType().GetField(nazwa).SetValue(o, wartosc);
    static object Wlasciwosc(object o, string nazwa) => o.GetType().GetProperty(nazwa).GetValue(o);
    static object Nowy(string nazwa, params (string pole, object wartosc)[] dane)
    {
        var o = Activator.CreateInstance(Typ(nazwa));
        foreach (var d in dane) Pole(o, d.pole, d.wartosc);
        return o;
    }
    static Array Tablica(string nazwa, params object[] dane)
    {
        var tablica = Array.CreateInstance(Typ(nazwa), dane.Length);
        for (int i = 0; i < dane.Length; i++) tablica.SetValue(dane[i], i);
        return tablica;
    }
    static Delegate Kupione(Func<object, bool> sprawdz)
    {
        var oferta = Expression.Parameter(Typ("Ember.Mapa.MapaOferta"), "oferta");
        return Expression.Lambda(typeof(Func<,>).MakeGenericType(oferta.Type, typeof(bool)),
            Expression.Invoke(Expression.Constant(sprawdz), Expression.Convert(oferta, typeof(object))), oferta).Compile();
    }
    readonly List<UnityEngine.Object> obiekty = new();
    GameObject Root(string nazwa)
    {
        var go = new GameObject(nazwa); go.SetActive(false); obiekty.Add(go); return go;
    }
    object Oferta(string id, string rodzaj, int rabaty = 0, int stopien = 1) =>
        Nowy("Ember.Mapa.MapaOferta", ("id", id), ("nazwa", id), ("rodzaj", rodzaj), ("rabatyPoZakupie", rabaty), ("stopien", stopien), ("monety", 120));
    Component Miejsce(string id, int stopien, params object[] oferty)
    {
        var m = Root(id).AddComponent(Typ("Ember.Mapa.MapaMiejsce"));
        Pole(m, "id", id); Pole(m, "stopien", stopien); Pole(m, "oferty", Tablica("Ember.Mapa.MapaOferta", oferty)); return m;
    }
    void Ustaw(Component miejsce, int poziom, int rabaty, Func<object, bool> kupione = null, Sprite znak = null)
    {
        miejsce.GetType().GetMethod("Ustaw").Invoke(miejsce, new object[] {
            poziom, Kupione(kupione ?? (_ => false)), new Func<string, bool>(_ => false), null, null, znak, rabaty });
    }
    static string Stan(Component miejsce) => Wlasciwosc(miejsce, "Stan").ToString();
    static object Zapis(int punkty = 4020, int od = 10)
    {
        var zapis = Nowy("UnityGardenSave", ("coins", 0), ("wisdom", punkty), ("plants", Tablica("GardenPlantState")),
            ("unlockedSpecies", new[] { "daisy", "basil" }),
            ("progression", Nowy("GardenProgressionState", ("initialized", true), ("celebrated", od))));
        return zapis;
    }
    static object Awans(object zapis, Predicate<string> dostepne = null) =>
        Typ("GardenProgressionRules").GetMethod("AdvanceWithAvailableGifts").Invoke(null, new object[] { zapis, dostepne });
    static object Stock(object zapis, string id) => ((Array)Pole(zapis, "stock")).Cast<object>().FirstOrDefault(s => (string)Pole(s, "species") == id);
    [TearDown]
    public void Posprzataj()
    {
        foreach (var o in obiekty) if (o) UnityEngine.Object.DestroyImmediate(o);
        obiekty.Clear();
    }

    [TestCase("szklarnia")]
    [TestCase("parcela")]
    [TestCase("pasieka")]
    [TestCase("lowisko")]
    public void MiejsceBezFunkcjiMaWkrotceTakzePoDawnymZakupie(string rodzaj)
    {
        var oferta = Oferta("nieczynne", rodzaj);
        var m = Miejsce("przyszle", 1, oferta);
        foreach (bool kupione in new[] { false, true })
        {
            Ustaw(m, 100, 16, _ => kupione);
            Assert.That(Stan(m), Is.EqualTo("Wkrotce"));
            Assert.That(Wlasciwosc(m, "Nastepna"), Is.Null);
            Assert.That(m.GetType().GetMethod("Etykieta").Invoke(m, null), Is.EqualTo("Wkrótce"));
        }
    }

    [Test]
    public void OranzeriaSprzedajePareBezKupionychSzklarni()
    {
        var para = Oferta("para-16", "para", 16, 15);
        var budynek = Oferta("szklarnia-3", "szklarnia", 0, 15);
        // Nawet odwrotna kolejność nieczynnych ofert nie powinna ukryć pary.
        var m = Miejsce("m15", 15, budynek, para);
        Ustaw(m, 15, 14);
        Assert.That(Stan(m), Is.EqualTo("DoKupienia"));
        Assert.That(Wlasciwosc(m, "Nastepna"), Is.SameAs(para));
        Ustaw(m, 15, 16, o => ReferenceEquals(o, para));
        Assert.That(Stan(m), Is.EqualTo("Wkrotce"));
        Assert.That(Wlasciwosc(m, "Nastepna"), Is.Null);
    }

    [Test]
    public void GuardZakupuOdrzucaNieczynnaOferteNawetPrzyZlymStanieUi()
    {
        var g = Root("Ogród testu").AddComponent(Typ("NativeGarden"));
        var zapis = Zapis(); Pole(zapis, "coins", 1000); Pole(zapis, "mapUnlocks", new[] { "dawny-wpis" }); Pole(g, "state", zapis);
        var gra = Root("Mapa testu").AddComponent(Typ("Ember.Mapa.MapaGra"));
        gra.GetType().GetProperty("Ogrod").SetValue(gra, g);
        var oferta = Oferta("nieczynne", "szklarnia"); var m = Miejsce("m05", 5, oferta);
        // Odświeżenie UI nie jest zabezpieczeniem płatności: wstrzykujemy starą ofertę i dostępny stan.
        m.GetType().GetField("<Nastepna>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(m, oferta);
        var argumenty = new object[] { m, null };
        Assert.That(gra.GetType().GetMethod("Kup").Invoke(gra, argumenty), Is.False);
        Assert.That(argumenty[1], Is.EqualTo("Będzie w kolejnej wersji."));
        Assert.That(Pole(zapis, "coins"), Is.EqualTo(1000));
        Assert.That((string[])Pole(zapis, "mapUnlocks"), Is.EqualTo(new[] { "dawny-wpis" }));
        Assert.That(Wlasciwosc(gra, "WykonaneAkcje"), Is.EqualTo(0));
    }

    [Test]
    public void Para1112OdStopnia7NadalWymagaPoprzedniejPary()
    {
        var m = Miejsce("m10", 7, Oferta("para-12", "para", 12, 7));
        Ustaw(m, 6, 10); Assert.That(Stan(m), Is.EqualTo("Zablokowane"));
        Assert.That(Wlasciwosc(m, "Powod"), Is.EqualTo("Od stopnia 7"));
        Ustaw(m, 7, 8); Assert.That(Stan(m), Is.EqualTo("Zablokowane"));
        Assert.That(Wlasciwosc(m, "Powod"), Is.EqualTo("Najpierw: Rabaty 9–10"));
        Ustaw(m, 7, 10); Assert.That(Stan(m), Is.EqualTo("DoKupienia"));
    }

    [Test]
    public void ScenaIZrodlaGeneratoraZachowujaStopien7()
    {
        bool Pasuje(string sciezka, string wzor) => System.Text.RegularExpressions.Regex.IsMatch(
            File.ReadAllText(sciezka), wzor, System.Text.RegularExpressions.RegexOptions.Singleline);
        Assert.That(Pasuje("Tools/Mapa/obiekty.json", "\"m10\": \\{.*?\"stopien\": 7"), Is.True, "źródło stopnia miejsca");
        Assert.That(Pasuje("Tools/SceneLoop/W2/Source/r8/katalog-odblokowan-r8.json", "\"id\": \"para-12\",.*?\"stopien\": 7"), Is.True, "źródło oferty pary");
        StringAssert.Contains("\"Locked\": \"2 grządki · od stopnia 7\"", File.ReadAllText("Tools/SceneLoop/W2/Source/r8/katalog-odblokowan-r8.json"));
        Assert.That(Pasuje("Assets/Scenes/Mapa/MapaOgrodu.unity", "  id: m10\\r?\\n.*?  stopien: 7\\r?\\n.*?  - id: para-12\\r?\\n.*?    stopien: 7\\r?\\n"), Is.True, "miejsce i oferta sceny");
    }

    [Test]
    public void Tabliczka7ZachowujeBoundsIPoZakupiePokazujeOdznake()
    {
        var tekstura = new Texture2D(238, 259); obiekty.Add(tekstura);
        var stara = Sprite.Create(tekstura, new Rect(0, 0, 238, 259), new Vector2(.5f, .5f), 300f); obiekty.Add(stara);
        var pusta = Sprite.Create(tekstura, new Rect(0, 0, 238, 259), new Vector2(.5f, .5f), 300f); obiekty.Add(pusta);
        var para = Oferta("para-12", "para", 12, 7);
        var m = Miejsce("m10", 7, para);
        var tab = new GameObject("Tabliczka"); tab.transform.SetParent(m.transform, false);
        var sr = tab.AddComponent<SpriteRenderer>(); sr.sprite = stara;
        Pole(m, "tabliczka", sr); Pole(m, "tabliczkaBezLiczby", pusta);
        var przed = sr.bounds;
        Ustaw(m, 6, 10);
        var numer = tab.GetComponentInChildren<TextMesh>(true);
        Assert.That(numer, Is.Not.Null); Assert.That(numer.text, Is.EqualTo("7"));
        Assert.That(numer.gameObject.activeSelf, Is.True);
        Assert.That(sr.sprite, Is.SameAs(pusta));
        Assert.That(sr.bounds.center, Is.EqualTo(przed.center)); Assert.That(sr.bounds.size, Is.EqualTo(przed.size));
        Ustaw(m, 7, 12, _ => true, stara);
        Assert.That(Stan(m), Is.EqualTo("Odblokowane"));
        Assert.That(numer.gameObject.activeSelf, Is.False);
        Assert.That(tab.transform.Find("Odblokowane"), Is.Not.Null);
        Assert.That(sr.sprite, Is.SameAs(pusta));
        Assert.That(sr.bounds.center, Is.EqualTo(przed.center)); Assert.That(sr.bounds.size, Is.EqualTo(przed.size));
    }

    [Test]
    public void NowePrezentyMoznaPosadzicIOtrzymujeSieJeTylkoRaz()
    {
        var zapis = Zapis();
        var wynik = Awans(zapis, id => id == "basil");
        var prezenty = (string[])Pole(wynik, "giftSpecies");
        Assert.That(prezenty, Is.EqualTo(Enumerable.Repeat("basil", 5).ToArray()));
        Assert.That(Pole(Stock(zapis, "basil"), "seeds"), Is.EqualTo(5));
        Assert.That(Pole(zapis, "coins"), Is.EqualTo(775));
        Assert.That(Stock(zapis, "fig"), Is.Null); Assert.That(Stock(zapis, "tree_of_life"), Is.Null);
        var json = JsonUtility.ToJson(zapis);
        var wczytany = JsonUtility.FromJson(json, Typ("UnityGardenSave"));
        Assert.That((string[])Pole(Awans(wczytany, id => id == "basil"), "giftSpecies"), Is.Empty);
        Assert.That(Pole(Stock(wczytany, "basil"), "seeds"), Is.EqualTo(5));
    }

    [Test]
    public void PublicznyAdvanceZachowujePodpisJednegoArgumentu()
    {
        var zapis = Zapis();
        var metoda = Typ("GardenProgressionRules").GetMethod("Advance");
        Assert.That(metoda.GetParameters().Length, Is.EqualTo(1));
        var wynik = metoda.Invoke(null, new[] { zapis });
        Assert.That(((string[])Pole(wynik, "giftSpecies")).Length, Is.EqualTo(5));
        Assert.That(Pole(zapis, "coins"), Is.EqualTo(775));
    }

    [Test]
    public void KilkaPrezentowJednegoGatunkuSprawdzaLacznePrzepelnienie()
    {
        var zapis = Zapis();
        Pole(zapis, "stock", Tablica("GardenStock", Nowy("GardenStock", ("species", "basil"), ("seeds", int.MaxValue - 2))));
        var wynik = Awans(zapis, id => id == "basil");
        Assert.That(Pole(wynik, "rewardPending"), Is.True);
        Assert.That(Pole(zapis, "coins"), Is.EqualTo(0)); Assert.That(Pole(Pole(zapis, "progression"), "celebrated"), Is.EqualTo(10));
        Assert.That(Pole(Stock(zapis, "basil"), "seeds"), Is.EqualTo(int.MaxValue - 2));
        Pole(Stock(zapis, "basil"), "seeds", int.MaxValue - 5);
        wynik = Awans(zapis, id => id == "basil");
        Assert.That(Pole(wynik, "rewardPending"), Is.False);
        Assert.That(Pole(Stock(zapis, "basil"), "seeds"), Is.EqualTo(int.MaxValue));
        Assert.That(Pole(zapis, "coins"), Is.EqualTo(775));
    }

    [Test]
    public void BrakJakiegokolwiekGatunkuWKataloguZostawiaNagrodeDoOdebrania()
    {
        var zapis = Zapis(); var wynik = Awans(zapis, _ => false);
        Assert.That(Pole(wynik, "rewardPending"), Is.True);
        Assert.That(Pole(zapis, "coins"), Is.EqualTo(0));
        Assert.That(Pole(Pole(zapis, "progression"), "celebrated"), Is.EqualTo(10));
        wynik = Awans(zapis, id => id == "basil");
        Assert.That(Pole(wynik, "rewardPending"), Is.False);
        Assert.That(Pole(Stock(zapis, "basil"), "seeds"), Is.EqualTo(5));
    }
}
