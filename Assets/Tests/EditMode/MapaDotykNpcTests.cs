using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// NPC zachowują prawdziwe prostokąty trafienia. Fixture nie otwiera sceny ani profilu gracza.
public class MapaDotykNpcTests
{
    static Type Typ(string nazwa) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(nazwa)).First(t => t != null);
    static readonly BindingFlags Pola = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static object Pole(object o, string nazwa) => o.GetType().GetField(nazwa, Pola).GetValue(o);
    static void Pole(object o, string nazwa, object wartosc) => o.GetType().GetField(nazwa, Pola).SetValue(o, wartosc);
    static object Wywolaj(object o, string metoda, params object[] args) => o.GetType().GetMethod(metoda).Invoke(o, args);

    GameObject korzen;
    Component dotyk;

    [SetUp]
    public void Przygotuj()
    {
        korzen = new GameObject("Rozstrzyganie dotyku NPC testu");
        dotyk = korzen.AddComponent(Typ("Ember.Mapa.MapaDotyk"));
    }

    [TearDown]
    public void Posprzataj() { if (korzen) UnityEngine.Object.DestroyImmediate(korzen); }

    Component Npc(string nazwa, Vector2 pozycja, float wysokosc)
    {
        var go = new GameObject(nazwa); go.transform.SetParent(korzen.transform);
        var n = go.AddComponent(Typ("Ember.Mapa.MapaNpc"));
        Pole(n, "wzor", nazwa); Pole(n, "poz", (Vector3)pozycja); Pole(n, "wysokosc", wysokosc);
        Pole(n, "<Postac>k__BackingField", go.transform);
        return n;
    }

    void Kolejnosc(params Component[] postacie)
    {
        var tablica = Array.CreateInstance(Typ("Ember.Mapa.MapaNpc"), postacie.Length);
        for (int i = 0; i < postacie.Length; i++) tablica.SetValue(postacie[i], i);
        Pole(dotyk, "npc", tablica);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void NakladajacaSieHalinaNiePrzejmujeDotykuBlizejBasi(bool odwrotnie)
    {
        var halina = Npc("Pani Halina", new Vector2(-1.4700154f, .2144692f), .27f);
        var basia = Npc("Basia", new Vector2(-1.3663186f, .1079769f), .25f);
        var punkt = new Vector2(-1.3663186f, .2079769f);
        Kolejnosc(odwrotnie ? basia : halina, odwrotnie ? halina : basia);
        Assert.That(Wywolaj(halina, "Zawiera", punkt), Is.True);
        Assert.That(Wywolaj(basia, "Zawiera", punkt), Is.True);
        Assert.That(Wywolaj(dotyk, "TrafionaPostac", punkt), Is.SameAs(basia));
        Assert.That(Wywolaj(dotyk, "CzyTrafia", punkt), Is.True);
        Assert.That(Pole(halina, "postoj"), Is.EqualTo(0f), "kwerenda nie zatrzymuje Haliny");
        Assert.That(Pole(basia, "postoj"), Is.EqualTo(0f), "kwerenda nie wita Basi");
        Assert.That(Wywolaj(dotyk, "Obsluz", punkt), Is.True);
        Assert.That(Pole(basia, "postoj"), Is.EqualTo(2.5f), "dispatch wita tylko wskazaną Basię");
        Assert.That(Pole(halina, "postoj"), Is.EqualTo(0f));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void JednakowyDystansWybieraPostacZPrzodu(bool odwrotnie)
    {
        var halina = Npc("Pani Halina", Vector2.zero, .25f);
        var basia = Npc("Basia", new Vector2(0f, .05f), .25f);
        Kolejnosc(odwrotnie ? basia : halina, odwrotnie ? halina : basia);
        Assert.That(Wywolaj(dotyk, "TrafionaPostac", new Vector2(0f, .15f)), Is.SameAs(halina), "niższe stopy = postać z przodu");
        Assert.That(Wywolaj(dotyk, "TrafionaPostac", new Vector2(5f, 5f)), Is.Null);
    }

    [Test]
    public void DiagnozaZwracaKopieStanuBezZmianyPredkosciIPostoju()
    {
        var basia = Npc("Basia", new Vector2(-1.36f, .108f), .25f);
        Pole(basia, "s", 1.234567f); Pole(basia, "v", .123456f); Pole(basia, "postoj", 1.25f);
        var stan = Wywolaj(basia, "Diagnoza");
        Assert.That(Pole(stan, "maNogi"), Is.False, "odróżnia brak riga od braku klatek chodu");
        Assert.That(Pole(stan, "v"), Is.EqualTo(.123456f));
        Assert.That(Pole(stan, "postoj"), Is.EqualTo(1.25f));
        Assert.That(Pole(basia, "v"), Is.EqualTo(.123456f));
        Assert.That(Pole(basia, "postoj"), Is.EqualTo(1.25f));
        Pole(basia, "v", 0f);
        Assert.That(Pole(stan, "v"), Is.EqualTo(.123456f), "snapshot nie zmienia się razem z kontrolerem");
        StringAssert.Contains("s=1.234567", (string)Wywolaj(basia, "DiagnostykaRuchu"));
        StringAssert.Contains("rig=False", stan.ToString());
    }
}
