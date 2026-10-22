using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Gesty, powitania i poza kości na kopiach prawdziwych NPC ze sceny ogrodu (bez zapisu chronionej sceny).
// Plan szkieletu 20.10.2026, punkty 1, 2, 5 i 6 (Docs/Handoff/PRZEKAZANIE_2026-10-20_SZKIELET_PLAN.md).
public class MapaNpcGestyTests
{
    const string Ogrod = "Assets/Scenes/MojOgrodekSprite.unity";
    const BindingFlags Pola = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static Type Typ(string nazwa) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(nazwa)).First(t => t != null);
    static Type TypNpc => Typ("Ember.Mapa.MapaNpc");
    static void Pole(object o, string n, object v) => o.GetType().GetField(n, Pola).SetValue(o, v);
    static T Czytaj<T>(object o, string n) => (T)o.GetType().GetField(n, Pola).GetValue(o);
    static object Wywolaj(object o, string n, params object[] args) => o.GetType().GetMethod(n, Pola).Invoke(o, args);
    static readonly int StanIdle = Animator.StringToHash("Idle");

    Scene otwarta;
    GameObject magazyn;

    [TearDown]
    public void Posprzataj()
    {
        if (magazyn) UnityEngine.Object.DestroyImmediate(magazyn);
        if (otwarta.IsValid() && otwarta.isLoaded) EditorSceneManager.CloseScene(otwarta, true);
        otwarta = default;
    }

    // Kopia jak w MapaNpc.Zbuduj: bez skryptów i kolizji starego świata, z Animatorem i grafiką A5.
    GameObject Kopia(string wzor, out Component npc)
    {
        var scena = SceneManager.GetSceneByPath(Ogrod);
        if (!scena.IsValid() || !scena.isLoaded) scena = otwarta = EditorSceneManager.OpenScene(Ogrod, OpenSceneMode.Additive);
        var zrodlo = scena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Animator>(true))
            .Single(a => a.name.StartsWith(wzor, StringComparison.Ordinal) && a.transform.Find("Visuals"));
        magazyn = new GameObject("Kopia NPC do testu gestów");
        magazyn.SetActive(false);
        var wlasciciel = new GameObject("Kontroler kopii"); wlasciciel.transform.SetParent(magazyn.transform, false);
        var kopia = UnityEngine.Object.Instantiate(zrodlo.gameObject, wlasciciel.transform);
        foreach (var m in kopia.GetComponentsInChildren<MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(m);
        foreach (var c in kopia.GetComponentsInChildren<Collider2D>(true)) UnityEngine.Object.DestroyImmediate(c);
        kopia.transform.localPosition = Vector3.zero; kopia.transform.localRotation = Quaternion.identity;
        kopia.transform.localScale = Vector3.one * .2f;
        magazyn.SetActive(true);
        npc = wlasciciel.AddComponent(TypNpc);
        Pole(npc, "wzor", wzor); Pole(npc, "<Postac>k__BackingField", kopia.transform);
        return kopia;
    }

    // Trasa i wysokość z aktualnej sceny mapy (jak MapaNpcRuchTests), żeby Krok mógł ruszyć postać.
    static void NaTrasie(Component npc, string wzor, Transform postac)
    {
        var tekst = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Mapa/MapaOgrodu.unity"));
        var m = Regex.Match(tekst, @"\r?\n  wzor: ""?" + Regex.Escape(wzor) + @"""?\r?\n  trasa:\r?\n(?<trasa>.*?)  postoje:\r?\n(?<postoje>.*?)  wysokosc: (?<h>[-.\d]+)", RegexOptions.Singleline);
        Assert.That(m.Success, Is.True, "trasa NPC musi pochodzić z aktualnej sceny");
        Pole(npc, "trasa", Wektory(m.Groups["trasa"].Value)); Pole(npc, "postoje", Wektory(m.Groups["postoje"].Value));
        Pole(npc, "wysokosc", float.Parse(m.Groups["h"].Value, CultureInfo.InvariantCulture));
        Pole(npc, "skala", postac.localScale);
        Wywolaj(npc, "Wygladz");
        var dlug = Czytaj<float[]>(npc, "dlug");
        Pole(npc, "s", dlug[dlug.Length - 1] * .5f); Pole(npc, "kierunek", 1);
        Pole(npc, "poz", (Vector3)(Vector2)Wywolaj(npc, "Punkt", dlug[dlug.Length - 1] * .5f));
    }

    static Vector2[] Wektory(string tekst) => Regex.Matches(tekst, @"\{x: ([-.\d]+), y: ([-.\d]+)\}")
        .Cast<Match>().Select(m => new Vector2(float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), float.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture))).ToArray();

    static Animator Ozyw(GameObject kopia, Component npc)
    {
        var anim = kopia.GetComponent<Animator>();
        Wywolaj(npc, "PrzygotujAnimator", anim);
        // W EditMode nie ma kamery, więc CullCompletely zatrzymałby Animator. Gra ustawia go przy Zbuduj.
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        anim.Rebind(); anim.Update(0f);
        return anim;
    }

    static SpriteRenderer Obraz(GameObject kopia, string sciezka) =>
        kopia.transform.Find("Visuals/SourceResidentCutout/UpperBody/" + sciezka + "/art").GetComponent<SpriteRenderer>();

    static bool WIdleLubDoIdle(Animator a) => a.IsInTransition(0) ? a.GetNextAnimatorStateInfo(0).shortNameHash == StanIdle
        : a.GetCurrentAnimatorStateInfo(0).shortNameHash == StanIdle;

    static void Klatka(Component npc, Animator anim, float dt)
    {
        Wywolaj(npc, "Krok", dt);
        anim.Update(dt);
    }

    [TestCase("Basia", "ArrangeBouquet", 5.8f)]
    [TestCase("Pan Zdzisław", null, 0f)]
    [TestCase("Pani Halina", null, 0f)]
    public void CzynnoscIPowitanieTrwajaCalyKlip(string wzor, string czynnosc, float klip)
    {
        var kopia = Kopia(wzor, out var npc);
        var anim = kopia.GetComponent<Animator>();
        Wywolaj(npc, "PrzygotujAnimator", anim);
        // Motyl Zdzisława nie porusza kopii (BlendTree bez Visuals/), więc nie jest czynnością postoju.
        Assert.That(Czytaj<string>(npc, "czynnosc"), Is.EqualTo(czynnosc));
        Assert.That(Czytaj<float>(npc, "czasCzynnosci"), Is.GreaterThanOrEqualTo(klip));
        float powitanie = anim.runtimeAnimatorController.animationClips.Where(k => k.name.Contains("Greet")).Max(k => k.length);
        Assert.That(powitanie, Is.GreaterThan(1.5f));
        Assert.That(Czytaj<float>(npc, "czasPowitania"), Is.GreaterThanOrEqualTo(powitanie + .2f));
    }

    [TestCase(30)]
    [TestCase(60)]
    public void BasiaKonczyGestBukietuPrzedRuszeniem(int fps)
    {
        var kopia = Kopia("Basia", out var npc);
        NaTrasie(npc, "Basia", kopia.transform);
        var anim = Ozyw(kopia, npc);
        var prawaReka = Obraz(kopia, "right-arm"); var bukiet = Obraz(kopia, "BouquetActivityArm");
        Assert.That(prawaReka.enabled && !bukiet.enabled, Is.True, "spoczynek: skórowana prawa ręka, bez ręki bukietu");
        // Najkrótszy postój pośrodku trasy (1,5 s) jest krótszy od gestu (5,8 s).
        Pole(npc, "postoj", 1.5f);
        Wywolaj(npc, "ZacznijCzynnosc");
        bool gest = false, ruszyla = false;
        float dt = 1f / fps;
        for (int f = 0; f < fps * 10 && !ruszyla; f++)
        {
            Klatka(npc, anim, dt);
            if (anim.GetCurrentAnimatorStateInfo(0).shortNameHash == Animator.StringToHash("ArrangeBouquet")) gest = true;
            if (!(bool)TypNpc.GetProperty("Idzie").GetValue(npc)) continue;
            ruszyla = true;
            Assert.That(WIdleLubDoIdle(anim), Is.True, "Basia rusza dopiero po geście, w Idle (klatka " + f + ")");
            Assert.That(prawaReka.enabled, Is.True, "w chodzie widać skórowaną prawą rękę z wymachem");
            Assert.That(bukiet.enabled, Is.False, "w chodzie nie ma sztywnej ręki bukietu");
        }
        Assert.That(gest, Is.True, "Animator rzeczywiście zagrał gest bukietu");
        Assert.That(ruszyla, Is.True, "po geście Basia wraca na trasę");
    }

    [Test]
    public void PowitanieWTrakcieBukietuNieZostawiaUkrytejReki()
    {
        var kopia = Kopia("Basia", out var npc);
        NaTrasie(npc, "Basia", kopia.transform);
        var anim = Ozyw(kopia, npc);
        var prawaReka = Obraz(kopia, "right-arm"); var bukiet = Obraz(kopia, "BouquetActivityArm");
        Pole(npc, "postoj", 1.5f);
        Wywolaj(npc, "ZacznijCzynnosc");
        for (int f = 0; f < 120; f++) Klatka(npc, anim, 1f / 60f);
        Assert.That(!prawaReka.enabled && bukiet.enabled, Is.True, "po 2 s trwa gest: ręka bukietu zamiast skórowanej");
        // Greet z AnyState przerywa bukiet. Kontroler ma WriteDefaults=0, więc widoczność rąk zależy od tego,
        // czy Greeting i Idle same kluczują m_Enabled.
        TypNpc.GetMethod("Przywitaj", new[] { typeof(Vector2) }).Invoke(npc, new object[] { Vector2.zero });
        for (int f = 0; f < 240; f++) Klatka(npc, anim, 1f / 60f);
        Assert.That(WIdleLubDoIdle(anim), Is.True);
        Assert.That(prawaReka.enabled, Is.True, "po przerwanym geście wraca skórowana prawa ręka");
        Assert.That(bukiet.enabled, Is.False, "po przerwanym geście znika ręka bukietu");
    }

    [Test]
    public void KoniecPostojuPrzerywaGestPrzejsciemDoIdle()
    {
        var kopia = Kopia("Basia", out var npc);
        NaTrasie(npc, "Basia", kopia.transform);
        var anim = Ozyw(kopia, npc);
        var prawaReka = Obraz(kopia, "right-arm"); var bukiet = Obraz(kopia, "BouquetActivityArm");
        Pole(npc, "postoj", 1.5f);
        Wywolaj(npc, "ZacznijCzynnosc");
        for (int f = 0; f < 120; f++) Klatka(npc, anim, 1f / 60f);
        // Np. kopia była wygaszona (CullCompletely) i gest nie zdążył się skończyć: ruszenie wymusza Idle.
        Pole(npc, "postoj", .001f);
        for (int f = 0; f < 60; f++) Klatka(npc, anim, 1f / 60f);
        Assert.That(anim.GetCurrentAnimatorStateInfo(0).shortNameHash, Is.EqualTo(StanIdle));
        Assert.That(prawaReka.enabled && !bukiet.enabled, Is.True, "po wymuszonym Idle widoczność spoczynkowa");
    }

    [Test]
    public void SpoczynekWizualuZerujeZamrozonyOddech()
    {
        var kopia = Kopia("Basia", out _);
        var wizual = kopia.transform.Find("Visuals");
        // Stan, w jakim CozyProceduralAnimator mógł zostawić źródło w chwili kopiowania.
        wizual.localPosition = new Vector3(0f, .011f, 0f); wizual.localRotation = Quaternion.Euler(0f, 0f, 1.3f);
        wizual.localScale = new Vector3(1f, 1.008f, 1f);
        TypNpc.GetMethod("UstawSpoczynekWizualu").Invoke(null, new object[] { kopia.transform });
        Assert.That(wizual.localPosition, Is.EqualTo(Vector3.zero));
        Assert.That(wizual.localRotation, Is.EqualTo(Quaternion.identity));
        Assert.That(wizual.localScale, Is.EqualTo(Vector3.one));
    }

    // Każdy klip kontrolera, w kilku chwilach: kości odtwarzają źródło bez ścinania (próg 1e-5 bez zmian).
    [TestCase("Basia")]
    [TestCase("Pani Halina")]
    [TestCase("Pan Zdzisław")]
    public void KlipyNpcNieScinajaKosci(string wzor)
    {
        var kopia = Kopia(wzor, out var npc);
        Pole(npc, "wysokosc", .25f);
        var anim = kopia.GetComponent<Animator>(); anim.enabled = false;
        var szkielet = ((Component)npc).gameObject.AddComponent(Typ("Ember.Mapa.MapaNpcSzkielet"));
        Assert.That(Wywolaj(szkielet, "Podlacz", npc), Is.True);
        int probki = 0;
        foreach (var klip in anim.runtimeAnimatorController.animationClips.Distinct())
            for (int i = 0; i <= 8; i++)
            {
                float t = klip.length * i / 8f;
                klip.SampleAnimation(kopia, t);
                Wywolaj(szkielet, "Krok", 1f / 60f, Vector2.zero, false, false);
                Assert.That((float)Wywolaj(szkielet, "BladPozyZrodlowej"), Is.LessThan(.00001f), klip.name + " t=" + t);
                probki++;
            }
        Assert.That(probki, Is.GreaterThanOrEqualTo(18));
    }

    // Głowa i barki kołyszą się z tułowiem jak jedna bryła także u Haliny (Head/Shoulder pod Pelvis).
    [TestCase("Basia")]
    [TestCase("Pani Halina")]
    [TestCase("Pan Zdzisław")]
    public void GlowaIBarkiKolyszaSieZTulowiem(string wzor)
    {
        var kopia = Kopia(wzor, out var npc);
        Pole(npc, "wysokosc", .25f);
        kopia.GetComponent<Animator>().enabled = false;
        var szkielet = ((Component)npc).gameObject.AddComponent(Typ("Ember.Mapa.MapaNpcSzkielet"));
        Assert.That(Wywolaj(szkielet, "Podlacz", npc), Is.True);
        Transform Kosc(string n) => kopia.GetComponentsInChildren<Transform>(true).Single(t => t.name == n);
        Transform spine = Kosc("Spine"), head = Kosc("Head"), barkL = Kosc("ShoulderL"), barkR = Kosc("ShoulderR");
        float dGlowy = Vector3.Distance(head.position, spine.position), dL = Vector3.Distance(barkL.position, spine.position);
        float dR = Vector3.Distance(barkR.position, spine.position);
        Vector3 glowaSpoczynek = head.position - spine.position;
        float maxKat = 0f;
        for (int f = 1; f <= 120; f++)
        {
            var p = new Vector2(f * .22f / 60f, 0f); kopia.transform.position = p;
            Wywolaj(szkielet, "Krok", 1f / 60f, p, true, false);
            Assert.That(Vector3.Distance(head.position, spine.position), Is.EqualTo(dGlowy).Within(.000002f));
            Assert.That(Vector3.Distance(barkL.position, spine.position), Is.EqualTo(dL).Within(.000002f));
            Assert.That(Vector3.Distance(barkR.position, spine.position), Is.EqualTo(dR).Within(.000002f));
            maxKat = Mathf.Max(maxKat, Vector2.Angle(glowaSpoczynek, head.position - spine.position));
        }
        Assert.That(maxKat, Is.GreaterThan(.1f), "głowa rzeczywiście kołysze się z tułowiem");
        Assert.That(maxKat, Is.LessThan(2f));
    }
}
