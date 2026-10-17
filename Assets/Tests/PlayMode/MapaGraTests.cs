using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Mapa wg zdjęcia jako ekran gry: scenariusz gracza (Ember.Mapa.MapaScenariusz, Assembly-CSharp)
// na izolowanym profilu zapisu. Typy mapy leżą w Assembly-CSharp, więc test woła je przez refleksję.
public class MapaGraTests
{
    const string Klucz = "MojOgrodek.ValidationSavePath";
    string poprzedni, katalog;

    [SetUp]
    public void SetUp()
    {
#if UNITY_EDITOR
        poprzedni = UnityEditor.SessionState.GetString(Klucz, "");
        katalog = Path.Combine(Path.GetTempPath(), "Ogrodek-Mapa-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(katalog);
        UnityEditor.SessionState.SetString(Klucz, Path.Combine(katalog, "save.json"));
#endif
    }

    [TearDown]
    public void TearDown()
    {
#if UNITY_EDITOR
        UnityEditor.SessionState.SetString(Klucz, poprzedni ?? "");
#endif
    }

    [UnityTest]
    public IEnumerator ScenariuszGraczaNaMapie()
    {
        var load = SceneManager.LoadSceneAsync("MapaOgrodu", LoadSceneMode.Single);
        yield return load;
        var typ = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Ember.Mapa.MapaScenariusz")).First(t => t != null);
        var go = new GameObject("Scenariusz testu");
        var sc = (MonoBehaviour)go.AddComponent(typ);
        var gotowe = typ.GetProperty("Gotowe");
        float limit = Time.realtimeSinceStartup + 150f;
        while (!(bool)gotowe.GetValue(sc) && Time.realtimeSinceStartup < limit) yield return null;
        string raport = (string)typ.GetProperty("Raport").GetValue(sc);
        Debug.Log("Mapa: scenariusz\n" + raport);
        Assert.That((bool)gotowe.GetValue(sc), Is.True, "Scenariusz nie skończył się w czasie\n" + raport);
        Assert.That((bool)typ.GetProperty("Sukces").GetValue(sc), Is.True, raport);
    }
}
