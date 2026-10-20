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
    GameObject scenariusz;
    const string AudioPref = "MojOgrodek.Validation.AudioEnabled", HapticPref = "MojOgrodek.Validation.HapticsEnabled";
    bool byloAudio, bylaHaptyka;
    int stareAudio, staraHaptyka;
    const string MusicPref = "MojOgrodek.Validation.MusicVolume", AmbientPref = "MojOgrodek.Validation.AmbientVolume", BatteryPref = "MojOgrodek.Validation.BatterySaver";
    bool bylaMuzyka, byloTlo, bylaBateria;
    float staraMuzyka, stareTlo;
    int staraBateria, staryFrameRate;

    [SetUp]
    public void SetUp()
    {
#if UNITY_EDITOR
        poprzedni = UnityEditor.SessionState.GetString(Klucz, "");
        byloAudio = PlayerPrefs.HasKey(AudioPref); bylaHaptyka = PlayerPrefs.HasKey(HapticPref);
        stareAudio = PlayerPrefs.GetInt(AudioPref); staraHaptyka = PlayerPrefs.GetInt(HapticPref);
        bylaMuzyka = PlayerPrefs.HasKey(MusicPref); byloTlo = PlayerPrefs.HasKey(AmbientPref); bylaBateria = PlayerPrefs.HasKey(BatteryPref);
        staraMuzyka = PlayerPrefs.GetFloat(MusicPref); stareTlo = PlayerPrefs.GetFloat(AmbientPref); staraBateria = PlayerPrefs.GetInt(BatteryPref); staryFrameRate = Application.targetFrameRate;
        PlayerPrefs.DeleteKey(MusicPref); PlayerPrefs.DeleteKey(AmbientPref); PlayerPrefs.DeleteKey(BatteryPref);
        katalog = Path.Combine(Path.GetTempPath(), "Ogrodek-Mapa-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(katalog);
        UnityEditor.SessionState.SetString(Klucz, Path.Combine(katalog, "save.json"));
#endif
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (scenariusz) UnityEngine.Object.Destroy(scenariusz);
        yield return null;
        // Mapa wczytuje ogród addytywnie (MapaGra.Start). Bez sprzątania kolejny test widzi drugą scenę
        // MojOgrodekSprite z rabatami kupionymi w scenariuszu (T01: GetSceneByName zwraca ją, 14 zamiast 6).
        var pusta = SceneManager.CreateScene("Po scenariuszu mapy");
        SceneManager.SetActiveScene(pusta);
        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            var s = SceneManager.GetSceneAt(i);
            if (s != pusta && s.isLoaded) yield return SceneManager.UnloadSceneAsync(s);
        }
#if UNITY_EDITOR
        UnityEditor.SessionState.SetString(Klucz, poprzedni ?? "");
        if (byloAudio) PlayerPrefs.SetInt(AudioPref, stareAudio); else PlayerPrefs.DeleteKey(AudioPref);
        if (bylaHaptyka) PlayerPrefs.SetInt(HapticPref, staraHaptyka); else PlayerPrefs.DeleteKey(HapticPref);
        if (bylaMuzyka) PlayerPrefs.SetFloat(MusicPref, staraMuzyka); else PlayerPrefs.DeleteKey(MusicPref);
        if (byloTlo) PlayerPrefs.SetFloat(AmbientPref, stareTlo); else PlayerPrefs.DeleteKey(AmbientPref);
        if (bylaBateria) PlayerPrefs.SetInt(BatteryPref, staraBateria); else PlayerPrefs.DeleteKey(BatteryPref);
        Application.targetFrameRate = staryFrameRate;
        PlayerPrefs.Save();
#endif
    }

    [UnityTest]
    // Zewnetrzne 180 s NUnit przerwalo ukonczony capture (172.78 s + load).
    // Techniczny limit runnera obejmuje load/teardown; wewnetrzne limity nadal wynosza 150/300 s.
    [Timeout(360000)]
    public IEnumerator ScenariuszGraczaNaMapie()
    {
        var load = SceneManager.LoadSceneAsync("MapaOgrodu", LoadSceneMode.Single);
        yield return load;
        var typ = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Ember.Mapa.MapaScenariusz")).First(t => t != null);
        scenariusz = new GameObject("Scenariusz testu");
        var sc = (MonoBehaviour)scenariusz.AddComponent(typ);
        var gotowe = typ.GetProperty("Gotowe");
        var argumenty = Environment.GetCommandLineArgs();
        int filmArg = Array.IndexOf(argumenty, "-mapaFilmDir");
        // Zmierzony zapis 360 PNG przekroczyl 150 s; dodatkowy czas dotyczy tylko dowodow filmowych.
        float limit = Time.realtimeSinceStartup + (filmArg >= 0 && filmArg + 1 < argumenty.Length ? 300f : 150f);
        while (!(bool)gotowe.GetValue(sc) && Time.realtimeSinceStartup < limit) yield return null;
        string raport = (string)typ.GetProperty("Raport").GetValue(sc);
        Debug.Log("Mapa: scenariusz\n" + raport);
        Assert.That((bool)gotowe.GetValue(sc), Is.True, "Scenariusz nie skończył się w czasie\n" + raport);
        Assert.That((bool)typ.GetProperty("Sukces").GetValue(sc), Is.True, raport);
    }

    [UnityTest]
    [Timeout(180000)]
    public IEnumerator NagrodyIPowrotDoGryNaOsobnymProfilu()
    {
        yield return SceneManager.LoadSceneAsync("MapaOgrodu", LoadSceneMode.Single);
        var typ = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Ember.Mapa.MapaScenariusz")).First(t => t != null);
        scenariusz = new GameObject("Scenariusz nagród");
        var sc = (MonoBehaviour)scenariusz.AddComponent(typ);
        typ.GetProperty("TylkoNagrody").SetValue(sc, true);
        var gotowe = typ.GetProperty("Gotowe");
        float limit = Time.realtimeSinceStartup + 150f;
        while (!(bool)gotowe.GetValue(sc) && Time.realtimeSinceStartup < limit) yield return null;
        string raport = (string)typ.GetProperty("Raport").GetValue(sc);
        Debug.Log("Mapa: nagrody\n" + raport);
        Assert.That((bool)gotowe.GetValue(sc), Is.True, "Nagrody nie skończyły się w czasie\n" + raport);
        Assert.That((bool)typ.GetProperty("Sukces").GetValue(sc), Is.True, raport);
    }

    [UnityTest]
    [Timeout(180000)]
    public IEnumerator SzkieletIChodMieszkancow()
    {
        yield return SceneManager.LoadSceneAsync("MapaOgrodu", LoadSceneMode.Single);
        var typ=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("Ember.Mapa.MapaScenariusz")).First(t=>t!=null);
        scenariusz=new GameObject("Scenariusz szkieletów NPC");
        var sc=(MonoBehaviour)scenariusz.AddComponent(typ);
        typ.GetProperty("TylkoNpc").SetValue(sc,true);
        var gotowe=typ.GetProperty("Gotowe");float limit=Time.realtimeSinceStartup+150f;
        while(!(bool)gotowe.GetValue(sc)&&Time.realtimeSinceStartup<limit)yield return null;
        string raport=(string)typ.GetProperty("Raport").GetValue(sc);Debug.Log("Mapa: szkielety\n"+raport);
        Assert.That((bool)gotowe.GetValue(sc),Is.True,"Odbiór szkieletów nie skończył się w czasie\n"+raport);
        Assert.That((bool)typ.GetProperty("Sukces").GetValue(sc),Is.True,raport);
    }
}
