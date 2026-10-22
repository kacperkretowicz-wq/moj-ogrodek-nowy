using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Pierwsze minuty nowego gracza (Ember.Mapa.MapaPierwszeMinuty): bot według wskazówek samouczka na świeżym, izolowanym
// profilu, w prawdziwym czasie. Odbiór: pierwsza minuta (75 s) przechodzi bez przerwy we wskazówkach — rozdział 1 Kroniki,
// pierwsza sprzedaż, Rabaty 7–8. Analiza: 300 s, Explicit, z -testFilter MapaPierwszeMinutyTests.PierwszeMinutyWedlugWskazowek
// -pierwszeMinutyDir <katalog> [-pierwszeMinutyCzas <s>] (oś czasu, kadry, podsumowanie).
public class MapaPierwszeMinutyTests
{
    const string Klucz = "MojOgrodek.ValidationSavePath";
    string poprzedni, katalog;
    GameObject bot;
    static Type Typ => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Ember.Mapa.MapaPierwszeMinuty")).First(t => t != null);

    [SetUp]
    public void SetUp()
    {
        katalog = Path.Combine(Path.GetTempPath(), "Ogrodek-PierwszeMinuty-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(katalog);
#if UNITY_EDITOR
        poprzedni = UnityEditor.SessionState.GetString(Klucz, "");
        UnityEditor.SessionState.SetString(Klucz, Path.Combine(katalog, "save.json"));
#endif
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (bot) UnityEngine.Object.Destroy(bot);
        yield return null;
        var pusta = SceneManager.CreateScene("Po pierwszych minutach");
        SceneManager.SetActiveScene(pusta);
        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            var s = SceneManager.GetSceneAt(i);
            if (s != pusta && s.isLoaded) yield return SceneManager.UnloadSceneAsync(s);
        }
#if UNITY_EDITOR
        UnityEditor.SessionState.SetString(Klucz, poprzedni ?? "");
#endif
    }

    IEnumerator Graj(float sekundy, Action<MonoBehaviour> wynik)
    {
        yield return SceneManager.LoadSceneAsync("MapaOgrodu", LoadSceneMode.Single);
        bot = new GameObject("Pierwsze minuty");
        var b = (MonoBehaviour)bot.AddComponent(Typ);
        Typ.GetField("czas").SetValue(b, sekundy);
        Typ.GetField("katalog").SetValue(b, Path.Combine(katalog, "kadry"));
        var gotowe = Typ.GetProperty("Gotowe");
        float limit = Time.realtimeSinceStartup + sekundy + 120f;
        while (!(bool)gotowe.GetValue(b) && Time.realtimeSinceStartup < limit) yield return null;
        Debug.Log("Pierwsze minuty\n" + (string)Typ.GetProperty("Podsumowanie").GetValue(b));
        Assert.That((bool)gotowe.GetValue(b), Is.True);
        wynik(b);
    }

    // Bot pierwszych minut (23.10.2026): przed poprawkami stragan po pierwszej sprzedaży zostawał otwarty bez wskazówki
    // (Rabaty 7–8 nie kupione w 5 min), czwarte podlanie Kroniki nie miało wskazówki, a rozdział 1 kończył się po ~12 min.
    [UnityTest]
    [Timeout(300000)]
    public IEnumerator PierwszaMinutaBezPrzerwyWeWskazowkach()
    {
        MonoBehaviour b = null;
        yield return Graj(75f, x => b = x);
        float Czas(string co) => (float)Typ.GetMethod("CzasDo").Invoke(b, new object[] { co });
        string opis = (string)Typ.GetProperty("Podsumowanie").GetValue(b);
        Assert.That(Czas("pierwsza sprzedaż"), Is.InRange(0f, 75f), opis);
        Assert.That(Czas("rozdział: Bukiet na sprzedaż"), Is.InRange(0f, 75f), "rozdział 1 Kroniki w pierwszej minucie (dwie prezentowe stokrotki)\n" + opis);
        Assert.That(Czas("Rabaty 7–8 kupione"), Is.InRange(0f, 75f), "po sprzedaży wskazanie prowadzi przez × straganu do Rabat 7–8\n" + opis);
        Assert.That((int)Typ.GetProperty("Problemy").GetValue(b), Is.Zero, "panel otwarty bez wskazówki albo wskazanie bez celu\n" + opis);
        Assert.That((float)Typ.GetProperty("CzekaniePrzedSprzedaza").GetValue(b), Is.LessThanOrEqualTo(15f), "czekanie bez wskazówki przed pierwszą sprzedażą\n" + opis);
    }

    [UnityTest]
    [Explicit("Analiza pierwszych minut gry: kilka minut prawdziwego czasu")]
    [Timeout(1800000)]
    public IEnumerator PierwszeMinutyWedlugWskazowek()
    {
        float sekundy = 300f;
        var arg = Environment.GetCommandLineArgs();
        for (int i = 0; i + 1 < arg.Length; i++)
            if (arg[i] == "-pierwszeMinutyCzas") float.TryParse(arg[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out sekundy);
        yield return Graj(sekundy, _ => { });
    }
}
