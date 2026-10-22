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

    // NPC z postacią 3D (MapaPostac3D, jak MapaNpc.Zbuduj) i wysokością ze sceny; bez odsunięcia i postoju na starcie.
    Component Npc3D(string nazwa)
    {
        var tekst = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Mapa/MapaOgrodu.unity"));
        var w = Regex.Match(tekst, @"\r?\n  wzor: ""?" + Regex.Escape(nazwa) + @"""?\r?\n  trasa:\r?\n.*?  wysokosc: ([-.\d]+)", RegexOptions.Singleline);
        Assert.That(w.Success, Is.True, "wysokość NPC musi pochodzić z aktualnej sceny");
        float wysokosc = float.Parse(w.Groups[1].Value, CultureInfo.InvariantCulture);
        var n = Npc(nazwa, wysokosc, 0f, 1, Vector2.zero);
        var typ3D = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Ember.Mapa.MapaPostac3D")).First(t => t != null);
        var p = (Component)typ3D.GetMethod("Zbuduj").Invoke(null, new object[] { nazwa, n.transform, wysokosc });
        Assert.That(p, Is.Not.Null, $"{nazwa}: brak modelu 3D w Resources/Postacie3D");
        Ustaw(n, "<Postac3D>k__BackingField", p); Ustaw(n, "<Postac>k__BackingField", p.transform);
        return n;
    }

    // Start NPC 3D na łuku s (przyciętym do trasy) w kierunku `kierunek`, stopy postaci w tym miejscu.
    static void Start3D(Component n, float s, int kierunek)
    {
        s = Mathf.Clamp(s, 0f, Pole<float[]>(n, "dlug").Last());
        Ustaw(n, "s", s); Ustaw(n, "kierunek", kierunek); Ustaw(n, "poz", (Vector3)Punkt(n, s));
        Ustaw(n, "kierunekTrasy", Typ.GetMethod("KierunekDrogi", Prywatne).Invoke(n, null));
        var p = Pole<Component>(n, "<Postac3D>k__BackingField");
        p.GetType().GetMethod("UstawPozycje").Invoke(p, new object[] { Punkt(n, s) });
    }

    // Łuki, na których wygładzone trasy dwóch NPC są najbliżej: siatka 300 × 300 jak w det.py, więc starty testu
    // i lustra są te same, a spotkanie zostaje w teście, gdy planer przesunie trasy.
    static (float, float) NajblizszeMiejsceTras(Component a, Component b)
    {
        const int N = 300;
        float la = Pole<float[]>(a, "dlug").Last(), lb = Pole<float[]>(b, "dlug").Last();
        var pb = Enumerable.Range(0, N).Select(j => Punkt(b, lb * j / (N - 1))).ToArray();
        float best = float.MaxValue, sa = 0f, sb = 0f;
        for (int i = 0; i < N; i++)
        {
            var pa = Punkt(a, la * i / (N - 1));
            for (int j = 0; j < N; j++)
            {
                float d = (pa - pb[j]).sqrMagnitude;
                if (d < best) { best = d; sa = la * i / (N - 1); sb = lb * j / (N - 1); }
            }
        }
        return (sa, sb);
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
        if (metodaKroku == null) metodaKroku = Typ.GetMethod("Krok", Prywatne);
        metodaKroku.Invoke(n, ArgumentKroku);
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
        var h = Npc("Pani Halina", .27f, 8.496880f, 1, new Vector2(.010047f, .091520f));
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

    // Spotkanie Haliny i Basi z postaciami 3D (FAIL SzkieletIChodMieszkancow w CI na 7376fee, gdy trasy się spotkały).
    // Odsunięcie od sąsiada 0,16 j/s w kadrze dawało w pionie kadru 0,62 j/s po gruncie: kroki w miejscu nie nadążały
    // i podparta stopa wychodziła poza zasięg nogi (poprawka 224e93c), a odsunięcie razem z marszem po trasie
    // przekraczało tempo nóg (MaxOdsunieciaGruntu, SkalaPredkosci z odsunięciem). Starty jako odległość na łuku od
    // miejsca, w którym trasy są najbliżej (siatka det.py; na trasach 16cc374 Halina 7,569, Basia 1,006), wybrane
    // z przeglądu 324 startów: poślizg w 1–2 s na trasach sprzed i po PR #15. Bez odsunięcia po gruncie pierwsze
    // cztery 25–52% podparcia (trasy 16cc374); ostatni bez limitu sumy 6,4% (trasy po PR #15). Ze wszystkimi
    // poprawkami 0 w 324 startach na obu wersjach tras.
    [TestCase(.9f, 1, -.6f, 1)]
    [TestCase(1.2f, 1, -.9f, 1)]
    [TestCase(.9f, 1, -.9f, 1)]
    [TestCase(1.2f, -1, -.9f, -1)]
    [TestCase(.9f, 1, -1.2f, 1)]
    public void SpotkaniePostaci3DBezPoslizguPodpartejStopy(float odH, int kH, float odB, int kB)
    {
        var h = Npc3D("Pani Halina");
        var b = Npc3D("Basia");
        var (sH, sB) = NajblizszeMiejsceTras(h, b);
        Start3D(h, sH + odH, kH); Start3D(b, sB + odB, kB);
        TestContext.WriteLine($"Trasy najbliżej: Halina s={sH:F3}, Basia s={sB:F3}");
        Sasiedzi(h, b);
        for (int klatka = 0; klatka < 30 * 10; klatka++) { Krok(h, 1f / 30f); Krok(b, 1f / 30f); }
        int podparcia = 0;
        foreach (var n in new[] { h, b })
        {
            var p = Pole<Component>(n, "<Postac3D>k__BackingField");
            T Czytaj<T>(string nazwa) => (T)p.GetType().GetProperty(nazwa).GetValue(p);
            float poslizg = Czytaj<float>("PoslizgStopy"), podparcie = Czytaj<float>("DlugoscPodparcia");
            podparcia += Czytaj<int>("CzystePodparcia");
            string opis = $"{Pole<string>(n, "wzor")}: poślizg {poslizg:F5} j. ({poslizg / podparcie:P1} podparcia {podparcie:F3} j.) "
                + $"w {Czytaj<int>("CzystePodparcia")} podparciach; najgorszy przesuw: {Czytaj<string>("OpisPoslizgu")}";
            TestContext.WriteLine(opis);
            Assert.That(poslizg, Is.LessThanOrEqualTo(podparcie * .03f), opis);   // próg odbioru PlayMode (MapaScenariuszPostacie3D)
        }
        Assert.That(podparcia, Is.GreaterThan(10), "postacie muszą iść, a nie tylko stać przy sobie");
    }
}
