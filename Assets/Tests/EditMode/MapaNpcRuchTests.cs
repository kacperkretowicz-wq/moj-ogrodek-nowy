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
    static Type typ;
    static Type Typ => typ ?? (typ = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Ember.Mapa.MapaNpc")).First(t => t != null));
    static MethodInfo metodaKroku;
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
        var fragment = Regex.Match(tekst, @"\r?\n  wzor: ""?" + Regex.Escape(nazwa) + @"""?\r?\n  trasa:\r?\n(?<trasa>.*?)  postoje:\r?\n(?<postoje>.*?)  wysokosc:", RegexOptions.Singleline);
        Assert.That(fragment.Success, Is.True, "trasa NPC musi pochodzić z aktualnej sceny");
        Ustaw(n, "wzor", nazwa); Ustaw(n, "trasa", Wektory(fragment.Groups["trasa"].Value)); Ustaw(n, "wysokosc", wysokosc);
        Ustaw(n, "postoje", Wektory(fragment.Groups["postoje"].Value));
        Ustaw(n, "<Postac>k__BackingField", go.transform); Ustaw(n, "skala", Vector3.one);
        Typ.GetMethod("Wygladz", Prywatne).Invoke(n, null);
        Ustaw(n, "s", s); Ustaw(n, "kierunek", kierunek); Ustaw(n, "odsuniecie", bok); Ustaw(n, "v", v);
        Ustaw(n, "poz", (Vector3)(Punkt(n, s) + bok));
        Ustaw(n, "kierunekTrasy", Typ.GetMethod("KierunekDrogi", Prywatne).Invoke(n, null));
        return n;
    }

    static Vector2[] Wektory(string tekst) => Regex.Matches(tekst, @"\{x: ([-.\d]+), y: ([-.\d]+)\}")
        .Cast<Match>().Select(m => new Vector2(float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), float.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture))).ToArray();

    void Sasiedzi(params Component[] npc)
    {
        var tablica = Array.CreateInstance(Typ, npc.Length);
        for (int i = 0; i < npc.Length; i++) { tablica.SetValue(npc[i], i); Ustaw(npc[i], "priorytet", i); }
        foreach (var n in npc) Ustaw(n, "sasiedzi", tablica);
    }

    static void Krok(Component n, float dt)
    {
        ArgumentKroku[0] = dt;
        if (metodaKroku == null) metodaKroku = Typ.GetMethod("Krok", Prywatne);
        metodaKroku.Invoke(n, ArgumentKroku);
    }

    [TestCase(30, false)]
    [TestCase(60, false)]
    [TestCase(30, true)]
    public void ParaZatrzymanaWCIWznawiaObieTrasyBezWejsciaWSasiada(int fps, bool odwrotnaKolejnosc)
    {
        // Styk z CI w tym samym miejscu mapy (±0,001 j.); po przesunięciu tras planerem z sylwetką 0,42 j.
        // (22.10.2026) trasa Haliny jest o 0,05 j. krótsza, więc łuk 8,496880 → 8,447488.
        var h = Npc("Pani Halina", .27f, 8.447488f, 1, new Vector2(.010047f, .091520f));
        var b = Npc("Basia", .25f, .000512f, 1, new Vector2(.040412f, -.080417f));
        Sasiedzi(h, b);
        Assert.That(Vector2.Distance(Pole<Vector3>(h, "poz"), Pole<Vector3>(b, "poz")), Is.EqualTo(.148504f).Within(.0001f), "odtwarza styk z logu CI");
        float startH = Pole<float>(h, "s"), startB = Pole<float>(b, "s"), minOdstep = float.MaxValue, postepH = 0f, postepB = 0f;
        for (int klatka = 0; klatka < fps * 12; klatka++)
        {
            Krok(odwrotnaKolejnosc ? b : h, 1f / fps); Krok(odwrotnaKolejnosc ? h : b, 1f / fps);
            minOdstep = Mathf.Min(minOdstep, Vector2.Distance(Pole<Vector3>(h, "poz"), Pole<Vector3>(b, "poz")));
            postepH = Mathf.Max(postepH, Mathf.Abs(Pole<float>(h, "s") - startH));
            postepB = Mathf.Max(postepB, Mathf.Abs(Pole<float>(b, "s") - startB));
            Assert.That(Pole<Vector2>(h, "odsuniecie").magnitude, Is.LessThanOrEqualTo(.27f * .36f + .00001f));
            Assert.That(Pole<Vector2>(b, "odsuniecie").magnitude, Is.LessThanOrEqualTo(.25f * .36f + .00001f));
        }
        Assert.That(minOdstep, Is.GreaterThanOrEqualTo(.27f * .55f - .0001f), "zachowuje istniejący bezpieczny odstęp");
        // Mierzymy osiągnięty postęp: dojście do końca i prawidłowy powrót nie kasują wyniku.
        Assert.That(postepH, Is.GreaterThan(.2f), "Halina musi przejść dalej, a nie tylko poruszyć nogami");
        Assert.That(postepB, Is.GreaterThan(.2f), "Basia musi odejść od początku swojej trasy");
    }

    [TestCase(0, false)]
    [TestCase(12, true)]
    [TestCase(31051987, false)]
    public void PoMinieciuNpcWielokrotniePrzechodzaObaKonceTras(int seed, bool odwrotnie)
    {
        UnityEngine.Random.InitState(seed);
        var h = Npc("Pani Halina", .27f, 8.447488f, 1, new Vector2(.010047f, .091520f));
        var b = Npc("Basia", .25f, .000512f, 1, new Vector2(.040412f, -.080417f));
        Sasiedzi(h, b);
        var npc = new[] { h, b };
        var wizyty = new int[2, 2]; var ostatniKoniec = new[] { -1, -1 };
        for (int klatka = 0; klatka < 300 * 30; klatka++)
        {
            foreach (var n in odwrotnie ? npc.Reverse() : npc)
            {
                int staryKierunek = Pole<int>(n, "kierunek");
                Vector2 przed = Pole<Vector3>(n, "poz");
                Krok(n, 1f / 30f);
                float s = Pole<float>(n, "s"), dlugosc = Pole<float[]>(n, "dlug").Last();
                if (Pole<int>(n, "kierunek") != staryKierunek)
                    Assert.That(s <= .00001f || s >= dlugosc - .00001f, Is.True, "zwrot tylko na końcu trasy, bez oscylowania po kontakcie");
                Assert.That(Vector2.Distance(przed, Pole<Vector3>(n, "poz")), Is.LessThan(.22f / 30f + .16f / 30f + .001f), "ciągły krok bez teleportu");
                Assert.That(Pole<float>(n, "postoj"), Is.LessThanOrEqualTo(7f), "bez dodatkowego postoju lub timeoutu");
                Assert.That(Pole<Vector2>(n, "odsuniecie").magnitude, Is.LessThanOrEqualTo(Pole<float>(n, "wysokosc") * .36f + .00001f));
                int i = n == h ? 0 : 1, koniec = s <= .00001f ? 0 : s >= dlugosc - .00001f ? 1 : -1;
                if (koniec >= 0 && koniec != ostatniKoniec[i]) wizyty[i, koniec]++;
                ostatniKoniec[i] = koniec;
            }
            Assert.That(Vector2.Distance(Pole<Vector3>(h, "poz"), Pole<Vector3>(b, "poz")), Is.GreaterThanOrEqualTo(.27f * .55f - .0001f));
        }
        foreach (int liczba in wizyty) Assert.That(liczba, Is.GreaterThanOrEqualTo(2), "każdy NPC musi ponownie dojść do obu końców własnej trasy");
    }

    [TestCase(30)]
    [TestCase(60)]
    public void WspollinioweSpotkanieNaProstejWybieraBokIPrzepuszczaObiePostacie(int fps)
    {
        var h = Npc("Pani Halina", .27f, 0f, 1, Vector2.zero);
        var b = Npc("Basia", .25f, 0f, -1, Vector2.zero);
        Sasiedzi(h, b);
        foreach (var n in new[] { h, b })
        {
            Ustaw(n, "trasa", new[] { Vector2.zero, new Vector2(3f, 0f) }); Ustaw(n, "postoje", new Vector2[0]);
            Typ.GetMethod("Wygladz", Prywatne).Invoke(n, null);
            float s = n == h ? 1.41f : 1.59f; Ustaw(n, "s", s); Ustaw(n, "poz", (Vector3)Punkt(n, s));
            Ustaw(n, "kierunekTrasy", n == h ? Vector2.right : Vector2.left);
        }
        float maxH = 1.41f, minB = 1.59f;
        for (int klatka = 0; klatka < 12 * fps; klatka++)
        {
            Krok(h, 1f / fps); Krok(b, 1f / fps);
            maxH = Mathf.Max(maxH, Pole<float>(h, "s")); minB = Mathf.Min(minB, Pole<float>(b, "s"));
            Assert.That(Vector2.Distance(Pole<Vector3>(h, "poz"), Pole<Vector3>(b, "poz")), Is.GreaterThanOrEqualTo(.27f * .55f - .0001f));
        }
        Assert.That(maxH, Is.GreaterThan(2.8f)); Assert.That(minB, Is.LessThan(.2f));
    }
}
