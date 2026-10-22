using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Mapa wg zdjęcia właściciela (Tools/Mapa). Typy Ember.Mapa leżą w Assembly-CSharp,
// więc test sprawdza je po nazwie, jak T02ProtectedGardenTests.
public class MapaOgroduTests
{
    const string ScenaPath = "Assets/Scenes/Mapa/MapaOgrodu.unity";
    Scene previous, opened;
    GameObject[] roots;

    [SetUp]
    public void SetUp()
    {
        previous = SceneManager.GetActiveScene();
        var scene = SceneManager.GetSceneByPath(ScenaPath);
        if (!scene.IsValid() || !scene.isLoaded) scene = opened = EditorSceneManager.OpenScene(ScenaPath, OpenSceneMode.Additive);
        roots = scene.GetRootGameObjects();
    }

    [TearDown]
    public void TearDown()
    {
        if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
        if (opened.IsValid()) EditorSceneManager.CloseScene(opened, true);
    }

    MonoBehaviour[] Komponenty(string typ) =>
        roots.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).Where(m => m && m.GetType().Name == typ).ToArray();

    [Test]
    public void KazdyObiektMapyMaSpriteZAtlasu()
    {
        var obiekty = Komponenty("MapaObiekt");
        // 10 potwierdzonych płatów trawy/drogi i 5 płatów cienia przy trasach NPC (22.10.2026) należy w całości
        // do podłoża, nie do sprite'ów: inaczej zasłaniają postać idącą za obiektem.
        var podloze = new[] { "084", "098", "136", "139", "183", "191", "261", "344", "363", "433",
                              "121", "125", "135", "153", "192" }
            .Select(n => "drzewo-lisciaste-" + n).ToArray();
        var polana = obiekty.Where(o => (string)o.GetType().GetField("miejsce").GetValue(o) == "m13").ToArray();
        Assert.That(obiekty.Length - polana.Length, Is.EqualTo(748), "Liczba obiektów wyciętych ze zdjęcia po oddaniu 15 płatów podłożu");
        var ids = obiekty.Select(o => (string)o.GetType().GetField("id").GetValue(o)).ToArray();
        Assert.That(ids.Intersect(podloze), Is.Empty, "Płaty podłoża nie mogą pozostać jako kołyszące się obiekty");
        Assert.That(polana.Length, Is.EqualTo(3), "Obiekty leśnej polany");
        foreach (var o in obiekty)
        {
            var sr = o.GetComponent<SpriteRenderer>();
            Assert.That(sr && sr.sprite, Is.True, o.name + " bez sprite'a");
            Assert.That(sr.sprite.pixelsPerUnit, Is.EqualTo(300f).Within(0.001f), o.name); // assety 3x (Tools/Mapa/common.py: PPU = 100 * SCALE)
        }
        var drzewaLasu = roots.SelectMany(r => r.GetComponentsInChildren<SpriteRenderer>(true)).Count(s => s.transform.parent && s.transform.parent.name == "Las poza zdjęciem" && s.sprite);
        Assert.That(drzewaLasu, Is.GreaterThan(400), "Las nad i pod zdjęciem");
    }

    [Test]
    public void MiejscaMajaTabliczkiIStopnieZKatalogu()
    {
        var miejsca = Komponenty("MapaMiejsce");
        Assert.That(miejsca.Length, Is.EqualTo(14));
        var oczekiwane = new System.Collections.Generic.Dictionary<string, int>
        {
            {"m01", 1}, {"m04", 4}, {"m05", 5}, {"m08", 8}, {"m09", 9}, {"m10", 7}, {"m12", 12}, {"m13", 13}, {"m15", 15}, {"zagroda", -1}, {"rdzen", 0},
        };
        foreach (var m in miejsca)
        {
            var t = m.GetType();
            string id = (string)t.GetField("id").GetValue(m);
            int stopien = (int)t.GetField("stopien").GetValue(m);
            if (oczekiwane.TryGetValue(id, out var s)) Assert.That(stopien, Is.EqualTo(s), id);
            var tab = (SpriteRenderer)t.GetField("tabliczka").GetValue(m);
            if (id.StartsWith("m") || id == "zagroda") Assert.That(tab, Is.Not.Null, id + " bez tabliczki");
        }
    }

    [Test]
    public void KazdaRabataZapisuMaRabateNaMapie()
    {
        // Indeksy NativeGarden.beds 0–15 (ogród + pary 8, 10, 12, 14, 16); 12–13 stoją na leśnej polanie.
        var rabaty = Komponenty("MapaRabata");
        var indeksy = rabaty.Select(r => (int)r.GetType().GetField("indeks").GetValue(r)).OrderBy(i => i).ToArray();
        Assert.That(indeksy, Is.EqualTo(Enumerable.Range(0, 16).ToArray()));
        foreach (var r in rabaty)
        {
            int i = (int)r.GetType().GetField("indeks").GetValue(r);
            if (i == 12 || i == 13) Assert.That((string)r.GetType().GetField("miejsce").GetValue(r), Is.EqualTo("m13"));
            var rama = (Object)r.GetType().GetField("rama").GetValue(r);
            Assert.That(rama != null, Is.True, "rama rabaty " + i);
        }
    }

    [Test]
    public void MapaJestPierwszaSceną_OgrodZostajeWBuildzie()
    {
        var sceny = EditorBuildSettings.scenes;
        Assert.That(sceny[0].path, Is.EqualTo(ScenaPath));
        Assert.That(sceny.Any(s => s.path == "Assets/Scenes/MojOgrodekSprite.unity" && s.enabled), Is.True);
    }

    [Test]
    public void KameraStartujeWKadrzeOgroduWGranicachMapy()
    {
        var kamera = Komponenty("MapaKamera").Single();
        var t = kamera.GetType();
        var granice = (Rect)t.GetField("granice").GetValue(kamera);
        var ogrod = (Rect)t.GetField("ogrod").GetValue(kamera);
        Assert.That(granice.Contains(ogrod.min) && granice.Contains(ogrod.max), Is.True);
        Assert.That(granice.width, Is.EqualTo(9.41f).Within(0.01f));
    }
    [Test]
    public void PodgladZwalniaSzkloPoZamknieciuIPonownymOtwarciuSceny()
    {
        const System.Reflection.BindingFlags inst = System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic;
        var wzorzecWiatru = Komponenty("MapaWiatr").Single();
        var typ = wzorzecWiatru.GetType();
        var awake = typ.GetMethod("Awake", inst);
        var zwolnij = typ.GetMethod("ZwolnijZasoby");
        var callback = typ.GetField("szkloPrzedRenderem", inst);
        var materialSzkla = typ.GetMethod("MaterialSzkla");
        var instancja = typ.GetField("<Instancja>k__BackingField", System.Reflection.BindingFlags.Static |
            System.Reflection.BindingFlags.NonPublic);
        object poprzedniaInstancja = instancja.GetValue(null);
        var baza = (Material)typ.GetField("material").GetValue(wzorzecWiatru);
        Assert.That(baza && baza.shader && baza.shader.isSupported, Is.True);
        var szklane = Komponenty("MapaObiekt").Where(o => new[] { "szklarnia-drewniana", "tunel-foliowy", "oranzeria" }
            .Contains((string)o.GetType().GetField("id").GetValue(o))).ToArray();
        Assert.That(szklane.Length, Is.EqualTo(3));
        string[] globalne = { "_MapaChmurySila", "_MapaSzkloCzas", "_MapaOdbarwienie", "_MapaWiatrSila", "_MapaWiatrWysokosc" };
        float[] poprzednie = globalne.Select(Shader.GetGlobalFloat).ToArray();
        var pogoda = Shader.GetGlobalVector("_MapaPogoda");
        var efekty = Shader.GetGlobalVector("_MapaEfektyCzasQA");
        var aktywna = SceneManager.GetActiveScene();
        Scene pierwsza = default, druga = default;
        MonoBehaviour wiatr = null, ponownie = null;
        Camera cam = null;
        var rt = RenderTexture.GetTemporary(8, 8, 0, RenderTextureFormat.ARGB32);

        MonoBehaviour OtworzPodglad(out Scene scena, out Camera kamera)
        {
            // Scena podgladu nie wymaga zapisu i nie blokuje kolejnego otwarcia.
            scena = EditorSceneManager.NewPreviewScene();
            var korzen = new GameObject("Podglad lifecycle wiatru");
            SceneManager.MoveGameObjectToScene(korzen, scena);
            var wynik = (MonoBehaviour)korzen.AddComponent(typ);
            typ.GetField("material").SetValue(wynik, baza);
            foreach (var wzorzec in szklane)
            {
                var t = wzorzec.GetType();
                var dziecko = new GameObject((string)t.GetField("id").GetValue(wzorzec));
                dziecko.transform.SetParent(korzen.transform, false);
                var obraz = dziecko.AddComponent<SpriteRenderer>();
                obraz.sprite = ((SpriteRenderer)t.GetField("obraz").GetValue(wzorzec)).sprite;
                obraz.sharedMaterial = baza;
                var obiekt = dziecko.AddComponent(t);
                t.GetField("id").SetValue(obiekt, dziecko.name);
                t.GetField("obraz").SetValue(obiekt, obraz);
            }
            var kameraGo = new GameObject("Kamera podgladu lifecycle");
            SceneManager.MoveGameObjectToScene(kameraGo, scena);
            kamera = kameraGo.AddComponent<Camera>();
            kamera.enabled = false; kamera.scene = scena; kamera.cullingMask = 0; kamera.targetTexture = rt;
            return wynik;
        }

        int Subskrypcje(object cel) => Camera.onPreCull == null ? 0 :
            Camera.onPreCull.GetInvocationList().Count(d => ReferenceEquals(d.Target, cel));
        Material[] Kopie(MonoBehaviour cel) => Enumerable.Range(0, 3)
            .Select(i => (Material)materialSzkla.Invoke(cel, new object[] { i })).ToArray();

        try
        {
            wiatr = OtworzPodglad(out pierwsza, out cam);
            awake.Invoke(wiatr, null);
            var kopie = Kopie(wiatr);
            awake.Invoke(wiatr, null);
            Assert.That(Subskrypcje(wiatr), Is.EqualTo(1), "Powtorny Awake nie powiela callbacka");
            for (int i = 0; i < 3; i++) Assert.That(ReferenceEquals(Kopie(wiatr)[i], kopie[i]), Is.True);
            Shader.SetGlobalVector("_MapaEfektyCzasQA", new Vector4(1, 7, 0, 0));
            cam.Render();
            Assert.That(kopie.All(m => m), Is.True);
            Assert.That(wiatr.GetComponentsInChildren<SpriteRenderer>().Any(sr => sr.sharedMaterial == kopie[0]), Is.True);
            zwolnij.Invoke(wiatr, null);
            zwolnij.Invoke(wiatr, null);
            Assert.That(Subskrypcje(wiatr), Is.Zero);
            Assert.That(kopie.All(m => !m), Is.True, "Kopie materialow musza zostac zwolnione w EditMode");
            Assert.That(Kopie(wiatr).All(m => ReferenceEquals(m, null)), Is.True);
            Assert.That(wiatr.GetComponentsInChildren<SpriteRenderer>().All(sr => sr.sharedMaterial == baza), Is.True);

            awake.Invoke(wiatr, null);
            var porzucone = Kopie(wiatr);
            Assert.That(Subskrypcje(wiatr), Is.EqualTo(1));
            Assert.That(callback.GetValue(wiatr), Is.Not.Null);
            // Rzeczywista regresja: reczny Awake, a potem zamkniecie bez wywolania cleanup.
            // Unity moze pominac OnDestroy takiego komponentu w EditMode.
            EditorSceneManager.ClosePreviewScene(pierwsza);
            ponownie = OtworzPodglad(out druga, out cam);
            awake.Invoke(ponownie, null);
            cam.Render();
            Assert.That(Subskrypcje(wiatr), Is.Zero, "Stary wrapper nie moze zostac w Camera.onPreCull");
            Assert.That(Subskrypcje(ponownie), Is.EqualTo(1));
            Assert.That(porzucone.All(m => !m), Is.True, "Fallback zwalnia tez pozostawione materialy");
            Assert.That(ReferenceEquals(instancja.GetValue(null), ponownie), Is.True,
                "Cleanup starej sceny nie moze wyczyscic instancji nowego podgladu");
            LogAssert.NoUnexpectedReceived();
        }
        finally
        {
            if (!ReferenceEquals(wiatr, null)) zwolnij.Invoke(wiatr, null);
            if (!ReferenceEquals(ponownie, null)) zwolnij.Invoke(ponownie, null);
            if (pierwsza.IsValid() && pierwsza.isLoaded) EditorSceneManager.ClosePreviewScene(pierwsza);
            if (druga.IsValid() && druga.isLoaded) EditorSceneManager.ClosePreviewScene(druga);
            if (aktywna.IsValid() && aktywna.isLoaded) SceneManager.SetActiveScene(aktywna);
            RenderTexture.ReleaseTemporary(rt);
            instancja.SetValue(null, poprzedniaInstancja);
            for (int i = 0; i < globalne.Length; i++) Shader.SetGlobalFloat(globalne[i], poprzednie[i]);
            Shader.SetGlobalVector("_MapaPogoda", pogoda);
            Shader.SetGlobalVector("_MapaEfektyCzasQA", efekty);
        }
    }

    [Test]
    public void TabliczkiBezLiczbZachowujaGeometrieOryginalow()
    {
        var miejsca = Komponenty("MapaMiejsce").Where(m => (int)m.GetType().GetField("stopien").GetValue(m) > 0).ToArray();
        Assert.That(miejsca.Length, Is.EqualTo(9), "Wszystkie liczbowe tabliczki musza miec wlasny pusty wariant");
        foreach (var m in miejsca)
        {
            var t = m.GetType();
            string id = (string)t.GetField("id").GetValue(m);
            var obraz = (SpriteRenderer)t.GetField("tabliczka").GetValue(m);
            var pusta = (Sprite)t.GetField("tabliczkaBezLiczby").GetValue(m);
            Assert.That(obraz && obraz.sprite, Is.True, id + " bez oryginalnej tabliczki");
            Assert.That(pusta, Is.Not.Null, id + " musi miec wlasny pusty wariant");
            var oryginal = obraz.sprite;
            Assert.That(pusta == oryginal, Is.False, id + " pusty wariant nie moze byc oryginalem z cyfra");
            Assert.That(pusta.rect.width, Is.EqualTo(oryginal.rect.width), id + " rect.width");
            Assert.That(pusta.rect.height, Is.EqualTo(oryginal.rect.height), id + " rect.height");
            Assert.That(pusta.pivot.x, Is.EqualTo(oryginal.pivot.x).Within(0.0001f), id + " pivot.x");
            Assert.That(pusta.pivot.y, Is.EqualTo(oryginal.pivot.y).Within(0.0001f), id + " pivot.y");
            Assert.That(pusta.pixelsPerUnit, Is.EqualTo(oryginal.pixelsPerUnit).Within(0.0001f), id + " PPU");
        }
    }

}
