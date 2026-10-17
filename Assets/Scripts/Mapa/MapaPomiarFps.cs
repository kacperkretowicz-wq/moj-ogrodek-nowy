#if MAPA_POMIAR_FPS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Ember.Mapa
{
    // Pomiar FPS na telefonie: kompilowany tylko w buildzie „pomiar FPS” (define MAPA_POMIAR_FPS,
    // Tools/Ember/Mapa/Build Android (pomiar FPS)). Po starcie gry przechodzi przez typowe widoki
    // (Ogród, cała mapa, deszcz, przesuwanie palcem) i zapisuje czasy klatek: logcat (MAPA_FPS),
    // plik pomiar-fps.txt w Application.persistentDataPath i tekst na ekranie po każdej fazie.
    // Limit klatek zostaje taki, jaki ustawia gra (NativeGarden: 60), osobna faza sprawdza zapas.
    public sealed class MapaPomiarFps : MonoBehaviour
    {
        const float Rozgrzewka = 3f, Pomiar = 15f;
        public const string Plik = "pomiar-fps.txt";

        readonly StringBuilder wynik = new StringBuilder();
        readonly List<float> klatki = new List<float>(4096);
        readonly List<double> cpu = new List<double>(4096), gpu = new List<double>(4096);
        readonly FrameTiming[] ft = new FrameTiming[1];
        string naEkranie = "Pomiar FPS: czekam na grę…";
        bool zbieraj;
        GUIStyle styl;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Utworz()
        {
            var go = new GameObject("Pomiar FPS");
            DontDestroyOnLoad(go);
            go.AddComponent<MapaPomiarFps>();
        }

        IEnumerator Start()
        {
            // Ekran nie gaśnie w czasie pomiaru (domyślne 30 s w telefonie przerwałoby fazy); tylko ten build.
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            float limit = Time.realtimeSinceStartup + 90f;
            while ((!MapaGra.Instancja || !MapaGra.Instancja.Gotowa) && Time.realtimeSinceStartup < limit) yield return null;
            var gra = MapaGra.Instancja;
            var kam = FindAnyObjectByType<MapaKamera>();
            Linia($"urządzenie: {SystemInfo.deviceModel} | {SystemInfo.processorType} x{SystemInfo.processorCount} | RAM {SystemInfo.systemMemorySize} MB | Android: {SystemInfo.operatingSystem}");
            Linia($"grafika: {SystemInfo.graphicsDeviceName} | {SystemInfo.graphicsDeviceType} | ekran {Screen.width}x{Screen.height} @ {Screen.currentResolution.refreshRateRatio.value:F0} Hz");
            Linia($"limit klatek gry: {Application.targetFrameRate} | vSync {QualitySettings.vSyncCount} | FrameTiming CPU/GPU: {(FrameTimingManager.IsFeatureEnabled() ? "tak" : "nie")} | start gry {Time.realtimeSinceStartup:F1} s");
            Linia($"bateria: {SystemInfo.batteryLevel * 100f:F0}% ({SystemInfo.batteryStatus})");
            if (!gra || !gra.Gotowa || !kam)
            {
                Linia("BŁĄD: mapa nie wystartowała w 90 s");
                Zapisz();
                yield break;
            }
            var g = gra.Ogrod;
            Linia($"SpriteRenderer w scenie: {FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Length}, rabaty {g.beds.Length}");

            kam.UstawOgrod(true);
            yield return Faza("Ogród (ekran gracza)");
            kam.UstawMape(true);
            yield return Faza("Mapa (całość)");
            kam.UstawOgrod(true);
            if (!g.IsRaining) g.ToggleWeather();
            yield return Faza("Ogród + deszcz");
            if (g.IsRaining) g.ToggleWeather();
            // Przesuwanie przybliżonej mapy palcem: płynny ruch tam i z powrotem po całej mapie.
            kam.PokazPunkt(Vector2.zero, 3.2f);
            float t0 = Time.realtimeSinceStartup;
            yield return Faza("Mapa: przesuwanie palcem", () =>
            {
                float t = Time.realtimeSinceStartup - t0;
                kam.Przesun(new Vector2(Mathf.Cos(t * 0.9f) * 0.35f, Mathf.Sin(t * 0.6f) * 0.9f) * Screen.height * Time.unscaledDeltaTime);
            });
            int hz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
            if (hz > 61)
            {
                int stary = Application.targetFrameRate;
                Application.targetFrameRate = hz;
                kam.UstawMape(true);
                yield return Faza($"Mapa, limit {hz} FPS (zapas ponad 60)");
                Application.targetFrameRate = stary;
            }
            kam.UstawOgrod(true);
            Linia("KONIEC POMIARU");
            Zapisz();
        }

        IEnumerator Faza(string nazwa, Action naKlatke = null)
        {
            naEkranie = wynik + "\nPomiar: " + nazwa + "…";
            float t = Time.realtimeSinceStartup + Rozgrzewka;
            while (Time.realtimeSinceStartup < t) { naKlatke?.Invoke(); yield return null; }
            klatki.Clear();
            cpu.Clear();
            gpu.Clear();
            zbieraj = true;
            t = Time.realtimeSinceStartup + Pomiar;
            while (Time.realtimeSinceStartup < t) { naKlatke?.Invoke(); yield return null; }
            zbieraj = false;
            if (klatki.Count == 0) { Linia(nazwa + ": brak klatek"); yield break; }
            float suma = 0f;
            int zryw = 0;
            foreach (var k in klatki) { suma += k; if (k > 20f) zryw++; }
            klatki.Sort();
            Linia($"{nazwa}: {klatki.Count * 1000f / suma:F1} FPS (średnio {suma / klatki.Count:F2} ms) | p50 {Percentyl(0.5f):F1} ms, p95 {Percentyl(0.95f):F1} ms, " +
                  $"p99 {Percentyl(0.99f):F1} ms, max {klatki[klatki.Count - 1]:F1} ms | klatki > 20 ms: {zryw * 100f / klatki.Count:F1}% | " +
                  $"CPU {Srednia(cpu)} ms, GPU {Srednia(gpu)} ms | klatek {klatki.Count}");
        }

        float Percentyl(float p) => klatki[Mathf.Clamp(Mathf.CeilToInt(p * klatki.Count) - 1, 0, klatki.Count - 1)];

        static string Srednia(List<double> v)
        {
            if (v.Count == 0) return "–";
            double s = 0;
            foreach (var x in v) s += x;
            return (s / v.Count).ToString("F2");
        }

        void Update()
        {
            FrameTimingManager.CaptureFrameTimings();
            if (!zbieraj) return;
            klatki.Add(Time.unscaledDeltaTime * 1000f);
            if (FrameTimingManager.GetLatestTimings(1, ft) > 0)
            {
                if (ft[0].cpuFrameTime > 0) cpu.Add(ft[0].cpuFrameTime);
                if (ft[0].gpuFrameTime > 0) gpu.Add(ft[0].gpuFrameTime);
            }
        }

        void Linia(string s)
        {
            Debug.Log("MAPA_FPS " + s);
            wynik.AppendLine(s);
            naEkranie = wynik.ToString();
        }

        void Zapisz()
        {
            try { File.WriteAllText(Path.Combine(Application.persistentDataPath, Plik), wynik.ToString()); }
            catch (Exception e) { Debug.LogWarning("MAPA_FPS zapis pliku: " + e.Message); }
        }

        // Tekst tylko między fazami: w czasie pomiaru IMGUI nie dokłada pracy do klatki.
        void OnGUI()
        {
            if (zbieraj) return;
            styl ??= new GUIStyle(GUI.skin.box) { fontSize = Mathf.Max(18, Screen.height / 70), alignment = TextAnchor.UpperLeft, wordWrap = true };
            styl.normal.textColor = Color.white;
            GUI.backgroundColor = new Color(0f, 0f, 0f, 0.85f);
            GUI.Box(new Rect(16, Screen.height * 0.22f, Screen.width - 32, Screen.height * 0.5f), naEkranie, styl);
        }
    }
}
#endif
