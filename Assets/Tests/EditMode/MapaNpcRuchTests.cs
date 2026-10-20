using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

// Rzeczywisty kontroler i trasy sceny; bez otwierania mapy, chronionego ogrodu ani zapisu.
public class MapaNpcRuchTests
{
    static readonly BindingFlags Prywatne = BindingFlags.Instance | BindingFlags.NonPublic;
    static Type Typ => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Ember.Mapa.MapaNpc")).First(t => t != null);
    static void Ustaw(object n, string pole, object wartosc) => Typ.GetField(pole, Prywatne | BindingFlags.Public).SetValue(n, wartosc);
    static T Pole<T>(object n, string pole) => (T)Typ.GetField(pole, Prywatne | BindingFlags.Public).GetValue(n);
    static Vector2 Punkt(Component n, float s) => (Vector2)Typ.GetMethod("Punkt", Prywatne).Invoke(n, new object[] { s });
    static readonly object[] ArgumentKroku = new object[1];
    GameObject korzen;
    UnityEngine.Random.State los;

    [SetUp]
    public void Przygotuj()
    {
        los = UnityEngine.Random.state;
        UnityEngine.Random.InitState(31051987);
        korzen = new GameObject("Regresja ruchu NPC z CI 39399886456");
    }

    [TearDown]
    public void Posprzataj()
    {
        if (korzen) UnityEngine.Object.DestroyImmediate(korzen);
        UnityEngine.Random.state = los;
    }

    Component Npc(string nazwa, float wysokosc, float s, int kierunek, Vector2 bok, float v = 0f)
    {
        var go = new GameObject(nazwa); go.transform.SetParent(korzen.transform);
        var n = go.AddComponent(Typ);
        var tekst = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Mapa/MapaOgrodu.unity"));
        var fragment = Regex.Match(tekst, @"\r?\n  wzor: ""?" + Regex.Escape(nazwa) + @"""?\r?\n  trasa:\r?\n(?<trasa>.*?)  postoje:", RegexOptions.Singleline);
        Assert.That(fragment.Success, Is.True, "trasa NPC musi pochodzić z aktualnej sceny");
        var trasa = Regex.Matches(fragment.Groups["trasa"].Value, @"\{x: ([-.\d]+), y: ([-.\d]+)\}")
            .Cast<Match>().Select(m => new Vector2(float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), float.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture))).ToArray();
        Ustaw(n, "wzor", nazwa); Ustaw(n, "trasa", trasa); Ustaw(n, "wysokosc", wysokosc);
        Ustaw(n, "<Postac>k__BackingField", go.transform); Ustaw(n, "skala", Vector3.one);
        Typ.GetMethod("Wygladz", Prywatne).Invoke(n, null);
        Ustaw(n, "s", s); Ustaw(n, "kierunek", kierunek); Ustaw(n, "odsuniecie", bok); Ustaw(n, "v", v);
        Ustaw(n, "poz", (Vector3)(Punkt(n, s) + bok));
        Ustaw(n, "kierunekTrasy", Typ.GetMethod("KierunekDrogi", Prywatne).Invoke(n, null));
        return n;
    }

    void Sasiedzi(params Component[] npc)
    {
        var tablica = Array.CreateInstance(Typ, npc.Length);
        for (int i = 0; i < npc.Length; i++) { tablica.SetValue(npc[i], i); Ustaw(npc[i], "priorytet", i); }
        foreach (var n in npc) Ustaw(n, "sasiedzi", tablica);
    }

    static void Krok(Component n, float dt)
    {
        ArgumentKroku[0] = dt;
        Typ.GetMethod("Krok", Prywatne).Invoke(n, ArgumentKroku);
    }

    [TestCase(30, false)]
    [TestCase(60, false)]
    [TestCase(30, true)]
    public void ParaZatrzymanaWCIWznawiaObieTrasyBezWejsciaWSasiada(int fps, bool odwrotnaKolejnosc)
    {
        var h = Npc("Pani Halina", .27f, 8.496880f, 1, new Vector2(.010047f, .091520f));
        var b = Npc("Basia", .25f, .000512f, 1, new Vector2(.040412f, -.080417f));
        Sasiedzi(h, b);
        Assert.That(Vector2.Distance(Pole<Vector3>(h, "poz"), Pole<Vector3>(b, "poz")), Is.EqualTo(.148504f).Within(.0001f), "odtwarza styk z logu CI");
        float startH = Pole<float>(h, "s"), startB = Pole<float>(b, "s"), minOdstep = float.MaxValue;
        for (int klatka = 0; klatka < fps * 12; klatka++)
        {
            Krok(odwrotnaKolejnosc ? b : h, 1f / fps); Krok(odwrotnaKolejnosc ? h : b, 1f / fps);
            minOdstep = Mathf.Min(minOdstep, Vector2.Distance(Pole<Vector3>(h, "poz"), Pole<Vector3>(b, "poz")));
            Assert.That(Pole<Vector2>(h, "odsuniecie").magnitude, Is.LessThanOrEqualTo(.27f * .36f + .00001f));
            Assert.That(Pole<Vector2>(b, "odsuniecie").magnitude, Is.LessThanOrEqualTo(.25f * .36f + .00001f));
        }
        Assert.That(minOdstep, Is.GreaterThanOrEqualTo(.27f * .55f - .0001f), "zachowuje istniejący bezpieczny odstęp");
        Assert.That(Pole<float>(h, "s") - startH, Is.GreaterThan(.2f), "Halina musi przejść dalej, a nie tylko poruszyć nogami");
        Assert.That(Pole<float>(b, "s") - startB, Is.GreaterThan(.2f), "Basia musi odejść od początku swojej trasy");
    }
}
