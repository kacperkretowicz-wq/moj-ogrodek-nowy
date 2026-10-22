using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Naturalny chód na kopiach prawdziwych NPC ze sceny ogrodu (krok 3 planu szkieletu, 20.10.2026):
// kadencja spaceru, nigdy obie stopy w powietrzu, postój i zwrot bez poślizgu podpartej stopy.
// Model i parametry: Tools/AnalizaSzkieletu/gait_v2.py. Scena ogrodu jest tylko czytana.
public class MapaNpcChodTests
{
    const string Ogrod = "Assets/Scenes/MojOgrodekSprite.unity";
    const BindingFlags Pola = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static Type Typ(string nazwa) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(nazwa)).First(t => t != null);
    static void Pole(object o, string n, object v) => o.GetType().GetField(n, Pola).SetValue(o, v);
    static object Wywolaj(object o, string n, params object[] args) => o.GetType().GetMethod(n).Invoke(o, args);
    static T Czytaj<T>(object o, string n) => (T)o.GetType().GetProperty(n).GetValue(o);
    // Ten sam próg co w odbiorze PlayMode (MapaScenariusz.PoslizgStopyMax), w wysokościach postaci.
    const float PoslizgMax = .001f;
    const float Wysokosc = .25f;

    Scene otwarta;
    GameObject magazyn;
    Transform aktor;
    Component szkielet;

    [TearDown]
    public void Posprzataj()
    {
        if (magazyn) UnityEngine.Object.DestroyImmediate(magazyn);
        if (otwarta.IsValid() && otwarta.isLoaded) EditorSceneManager.CloseScene(otwarta, true);
        otwarta = default;
    }

    void Przygotuj(string wzor)
    {
        var scena = SceneManager.GetSceneByPath(Ogrod);
        if (!scena.IsValid() || !scena.isLoaded) scena = otwarta = EditorSceneManager.OpenScene(Ogrod, OpenSceneMode.Additive);
        var zrodlo = scena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Animator>(true))
            .Single(a => a.name.StartsWith(wzor, StringComparison.Ordinal) && a.transform.Find("Visuals"));
        magazyn = new GameObject("Kopia NPC do testu chodu");
        magazyn.SetActive(false);
        var wlasciciel = new GameObject("Kontroler kopii"); wlasciciel.transform.SetParent(magazyn.transform, false);
        var kopia = UnityEngine.Object.Instantiate(zrodlo.gameObject, wlasciciel.transform);
        foreach (var m in kopia.GetComponentsInChildren<MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(m);
        foreach (var c in kopia.GetComponentsInChildren<Collider2D>(true)) UnityEngine.Object.DestroyImmediate(c);
        kopia.GetComponent<Animator>().enabled = false;
        aktor = kopia.transform;
        aktor.localPosition = Vector3.zero; aktor.localRotation = Quaternion.identity; aktor.localScale = Vector3.one * .2f;
        magazyn.SetActive(true);
        var npc = wlasciciel.AddComponent(Typ("Ember.Mapa.MapaNpc"));
        Pole(npc, "wzor", wzor); Pole(npc, "wysokosc", Wysokosc); Pole(npc, "<Postac>k__BackingField", aktor);
        szkielet = wlasciciel.AddComponent(Typ("Ember.Mapa.MapaNpcSzkielet"));
        Assert.That(Wywolaj(szkielet, "Podlacz", npc), Is.True);
    }

    // Jak MapaNpc.Krok: punkt stóp w podstawie, szerokość i znak zwrotu w skali X, potem LateUpdate szkieletu.
    void Klatka(float dt, Vector2 podstawa, bool idzie, float skalaX = 1f)
    {
        aktor.localScale = new Vector3(.2f * skalaX, .2f, .2f);
        aktor.position = (Vector3)podstawa - Czytaj<Vector3>(szkielet, "OdsuniecieStop");
        Wywolaj(szkielet, "Krok", dt, podstawa, idzie, Mathf.Abs(skalaX) < .999f);
    }

    float Predkosc => Czytaj<float>(szkielet, "PredkoscNaturalna");
    float Poslizg => Czytaj<float>(szkielet, "PoslizgStop");
    bool ObieWPowietrzu => Czytaj<bool>(szkielet, "ObieStopyWPowietrzu");

    [TestCase("Basia", 30)]
    [TestCase("Basia", 60)]
    [TestCase("Pani Halina", 60)]
    [TestCase("Pan Zdzisław", 60)]
    public void RownyChodMaKadencjeSpaceruIStoiNaPodpartejStopie(string wzor, int fps)
    {
        Przygotuj(wzor);
        float dt = 1f / fps, v = Predkosc;
        Assert.That(v, Is.InRange(.04f, .16f), "prędkość naturalna z długości prawdziwej nogi");
        Vector2 p = Vector2.zero;
        int klatki = 0, podparcieL = 0, kroki0 = 0;
        float maxKolanoWymach = 0f, minOpad = 0f, maxOpad = float.NegativeInfinity;
        for (int f = 0; f < fps * 7; f++)
        {
            p += Vector2.right * v * dt;
            Klatka(dt, p, true);
            if (f == fps) kroki0 = Czytaj<int>(szkielet, "Przyziemienia");
            if (f <= fps) continue;
            klatki++;
            Assert.That(ObieWPowietrzu, Is.False, "nigdy obie stopy w powietrzu (klatka " + f + ")");
            Assert.That(Poslizg, Is.LessThan(.00001f), "podparta stopa stoi (klatka " + f + ")");
            bool lewa = Czytaj<bool>(szkielet, "LewaStopaPodparta");
            if (lewa) { podparcieL++; Assert.That(Czytaj<float>(szkielet, "BladLewejKotwicy"), Is.LessThan(.0001f)); }
            else maxKolanoWymach = Mathf.Max(maxKolanoWymach, Czytaj<float>(szkielet, "ZgiecieLewegoKolana"));
            float opad = Czytaj<float>(szkielet, "OpadMiednicy");
            minOpad = Mathf.Min(minOpad, opad); maxOpad = Mathf.Max(maxOpad, opad);
        }
        float kadencja = (Czytaj<int>(szkielet, "Przyziemienia") - kroki0) / (klatki * dt);
        Assert.That(kadencja, Is.InRange(1.8f, 2.2f), "kadencja spaceru, kroków/s");
        Assert.That(podparcieL / (float)klatki, Is.InRange(.55f, .62f), "udział podparcia w cyklu");
        Assert.That(Czytaj<int>(szkielet, "WczesneOderwania"), Is.EqualTo(0), "bez odrywania przy granicy zasięgu");
        Assert.That(maxKolanoWymach, Is.LessThanOrEqualTo(60f), "kolano w wymachu");
        Assert.That(maxOpad - minOpad, Is.LessThan(.03f * Wysokosc), "kołysanie miednicy bez podskoku");
    }

    [TestCase("Basia")]
    [TestCase("Pani Halina")]
    [TestCase("Pan Zdzisław")]
    public void ZatrzymanieKonczyKrokIDostawiaStopyBezPoslizgu(string wzor)
    {
        // Kilka chwil zatrzymania, czyli różne fazy kroku: w wymachu, w podwójnym podparciu i po przyziemieniu.
        foreach (float postoj in new[] { 2f, 2.11f, 2.23f, 2.36f, 2.48f })
        {
            Przygotuj(wzor);
            const float dt = 1f / 60f;
            float v = Predkosc;
            Vector2 p = Vector2.zero;
            for (float t = 0f; t < postoj; t += dt) { p += Vector2.right * v * dt; Klatka(dt, p, true); }
            float czas = 0f;
            while (Czytaj<bool>(szkielet, "NogiAktywne") && czas < 1.5f)
            {
                Klatka(dt, p, false); czas += dt;
                Assert.That(ObieWPowietrzu, Is.False, "postój " + postoj + ": nigdy obie stopy w powietrzu");
                Assert.That(Poslizg, Is.LessThanOrEqualTo(PoslizgMax * Wysokosc), "postój " + postoj + ": podparta stopa nie jedzie do pozy");
            }
            Assert.That(Czytaj<bool>(szkielet, "NogiAktywne"), Is.False, "postój " + postoj + ": stopy dostawione w 1,5 s");
            Assert.That(Mathf.Abs(Czytaj<float>(szkielet, "KatLewejNogi")), Is.LessThan(.01f));
            Assert.That(Mathf.Abs(Czytaj<float>(szkielet, "KatPrawejNogi")), Is.LessThan(.01f));
            Assert.That((float)Wywolaj(szkielet, "BladPozyZrodlowej"), Is.LessThan(.00001f), "postój " + postoj + ": dokładnie poza Animatora");
            Posprzataj();
        }
    }

    [TestCase("Basia")]
    [TestCase("Pani Halina")]
    [TestCase("Pan Zdzisław")]
    public void RuszenieZMiejscaBezPrzysiaduIPoslizgu(string wzor)
    {
        Przygotuj(wzor);
        const float dt = 1f / 60f;
        float v = 0f, vMax = Predkosc;
        Vector2 p = Vector2.zero;
        for (int f = 0; f < 20; f++) Klatka(dt, p, false);
        for (int f = 0; f < 150; f++)
        {
            // Rozpęd jak w MapaNpc: ~0,35 s do pełnej prędkości.
            v = Mathf.MoveTowards(v, vMax, vMax / .35f * dt);
            p += Vector2.right * v * dt;
            Klatka(dt, p, v > .01f);
            Assert.That(ObieWPowietrzu, Is.False, "klatka " + f);
            Assert.That(Poslizg, Is.LessThanOrEqualTo(PoslizgMax * Wysokosc), "klatka " + f);
            Assert.That(Czytaj<float>(szkielet, "OpadMiednicy"), Is.GreaterThan(-.03f * Wysokosc), "bez przysiadu (klatka " + f + ")");
        }
        Assert.That(Czytaj<int>(szkielet, "Przyziemienia"), Is.GreaterThanOrEqualTo(3));
        Assert.That(Czytaj<int>(szkielet, "WczesneOderwania"), Is.EqualTo(0));
    }

    // Zawrót po łuku jak na trasie mapy: kierunek obraca się o 180°, odbicie obrazu przy |kierunek.x| > 0,2.
    [TestCase("Basia")]
    [TestCase("Pani Halina")]
    [TestCase("Pan Zdzisław")]
    public void ZwrotWChodzieOdbijaKotwiceBezZerowaniaIPoslizgu(string wzor)
    {
        Przygotuj(wzor);
        const float dt = 1f / 60f, czasObrotu = .18f;
        float v = Predkosc, zwrot = 1f, zwrotCel = 1f, minUdzial = 1f;
        Vector2 p = Vector2.zero;
        bool odbite = false;
        for (int f = 0; f < 60 * 4; f++)
        {
            float t = f * dt;
            float kat = Mathf.Clamp01((t - 1.5f) / 1.2f) * Mathf.PI;
            var kier = new Vector2(Mathf.Cos(kat), Mathf.Sin(kat));
            p += kier * v * dt;
            if (Mathf.Abs(kier.x) > .2f) zwrotCel = Mathf.Sign(kier.x);
            float przed = zwrot;
            zwrot = Mathf.MoveTowards(zwrot, zwrotCel, dt * 2f / czasObrotu);
            float u = Mathf.Abs(zwrot), gladko = u * u * (3f - 2f * u);
            float znak = zwrot < 0f || (zwrot == 0f && zwrotCel < 0f) ? -1f : 1f;
            Klatka(dt, p, true, znak * Mathf.Lerp(.9f, 1f, gladko));
            odbite |= przed > 0f && znak < 0f;
            if (t > 1f) minUdzial = Mathf.Min(minUdzial, Czytaj<float>(szkielet, "UdzialChodu"));
            Assert.That(ObieWPowietrzu, Is.False, "klatka " + f);
            Assert.That(Poslizg, Is.LessThanOrEqualTo(PoslizgMax * Wysokosc), "klatka " + f + (odbite ? " (po odbiciu)" : ""));
        }
        Assert.That(odbite, Is.True, "obraz rzeczywiście się odbił");
        Assert.That(minUdzial, Is.GreaterThan(.99f), "zwrot nie zeruje chodu");
    }

    [TestCase("Basia")]
    [TestCase("Pani Halina")]
    public void ChodWGoreEkranuKroczyBezRozciaganiaNog(string wzor)
    {
        Przygotuj(wzor);
        const float dt = 1f / 60f;
        float v = Predkosc;
        Vector2 p = Vector2.zero;
        for (int f = 0; f < 180; f++)
        {
            p += Vector2.up * v * dt;
            Klatka(dt, p, true);
            Assert.That(ObieWPowietrzu, Is.False, "klatka " + f);
            Assert.That(Poslizg, Is.LessThanOrEqualTo(PoslizgMax * Wysokosc), "klatka " + f);
            // W widoku z przodu ruch w górę ekranu to głębia: noga nie rozciąga się do tyłu, miednica nie kuca.
            Assert.That(Czytaj<float>(szkielet, "OpadMiednicy"), Is.GreaterThan(-.01f * Wysokosc), "klatka " + f);
        }
        Assert.That(Czytaj<int>(szkielet, "Przyziemienia"), Is.GreaterThanOrEqualTo(4), "nogi kroczą także w pionie");
    }
}
