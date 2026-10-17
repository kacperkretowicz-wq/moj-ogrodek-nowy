using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        // 763 wycinki zdjęcia + leśna polana pod zdjęciem (Rabaty 13–14 i tabliczka 13, miejsce m13).
        var polana = obiekty.Where(o => (string)o.GetType().GetField("miejsce").GetValue(o) == "m13").ToArray();
        Assert.That(obiekty.Length - polana.Length, Is.EqualTo(763), "Liczba obiektów wyciętych ze zdjęcia");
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
            {"m01", 1}, {"m04", 4}, {"m05", 5}, {"m08", 8}, {"m09", 9}, {"m10", 10}, {"m12", 12}, {"m13", 13}, {"m15", 15}, {"zagroda", -1}, {"rdzen", 0},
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
}
