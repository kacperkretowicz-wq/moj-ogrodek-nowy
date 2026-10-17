using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Ember.Mapa;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Ember.Mapa.Edytor
{
    // Scena MapaOgrodu powstaje wyłącznie z pipeline'u Tools/Mapa (unity.py zapisuje YAML sceny razem
    // z logiką gry: rabaty NativeGarden, wiatr, życie, NPC, leśna polana). To narzędzie sprawdza assety
    // z układu Assets/Art/Mapa/mapa_uklad.json i uruchamia ten sam pipeline z menu Edytora.
    public static class MapaBudowniczy
    {
        public const string UkladPath = "Assets/Art/Mapa/mapa_uklad.json";
        public const string ScenaPath = "Assets/Scenes/Mapa/MapaOgrodu.unity";
        const string CzcionkaPath = "Assets/Fonts/Baloo2-Bold.ttf";

        [Serializable] public class Prost { public float x, y, w, h; public Rect R => new Rect(x, y, w, h); }
        [Serializable] public class Punkt { public float x, y; }
        [Serializable] public class Miejsce { public string id, nazwa, opis, tabliczka; public int stopien, monety; public string[] katalog; public Prost obszar; public bool rdzen; }
        // sprite: nazwa w atlasie, gdy inna niż id (kopie na leśnej polanie); tekstura: osobny plik (strona -1).
        [Serializable] public class Obiekt { public string id, typ, kategoria, miejsce, sprite, tekstura; public int strona, kolejnosc; public float x, y; public bool chroniony, przod; }
        [Serializable] public class Pas { public string nazwa, tekstura; public float x, y; }
        [Serializable] public class Drzewo { public string sprite; public float x, y, skala, ton; public bool odbicie; public int kolejnosc; }
        [Serializable] public class Las { public string arkusz; public Pas[] pasy; public Drzewo[] drzewa; }
        [Serializable] public class Uklad
        {
            public int wersja;
            public string podloze;
            public string[] atlasy;
            public Prost granice, ogrod;
            public Miejsce[] miejsca;
            public Obiekt[] obiekty;
            public Punkt[] woda;
            public Las las;
        }

        public static Uklad Wczytaj()
        {
            var txt = AssetDatabase.LoadAssetAtPath<TextAsset>(UkladPath);
            if (!txt) throw new InvalidOperationException("Brak " + UkladPath);
            return JsonUtility.FromJson<Uklad>(txt.text);
        }

        static Dictionary<string, Sprite>[] Atlasy(Uklad u)
        {
            return u.atlasy.Select(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>()
                .GroupBy(s => s.name).ToDictionary(g => g.Key, g => g.First())).ToArray();
        }

        [MenuItem("Tools/Ember/Mapa/Sprawdź assety mapy")]
        public static void Sprawdz()
        {
            var u = Wczytaj();
            var atlasy = Atlasy(u);
            int brak = 0;
            foreach (var o in u.obiekty)
            {
                bool jest = !string.IsNullOrEmpty(o.tekstura)
                    ? AssetDatabase.LoadAssetAtPath<Sprite>(o.tekstura) != null
                    : o.strona >= 0 && o.strona < atlasy.Length && atlasy[o.strona].ContainsKey(string.IsNullOrEmpty(o.sprite) ? o.id : o.sprite);
                if (!jest) { brak++; Debug.LogError("Mapa: brak sprite'a " + o.id); }
            }
            var podloze = AssetDatabase.LoadAssetAtPath<Sprite>(u.podloze);
            if (!podloze) { brak++; Debug.LogError("Mapa: brak podłoża " + u.podloze); }
            foreach (var m in u.miejsca)
                if (!string.IsNullOrEmpty(m.tabliczka) && !u.obiekty.Any(o => o.id == m.tabliczka)) { brak++; Debug.LogError("Mapa: miejsce " + m.id + " bez tabliczki " + m.tabliczka); }
            var scena = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenaPath);
            if (!scena) { brak++; Debug.LogError("Mapa: brak sceny " + ScenaPath); }
            int polana = u.obiekty.Count(o => !string.IsNullOrEmpty(o.sprite) || !string.IsNullOrEmpty(o.tekstura));
            string wynik = $"Mapa: obiekty {u.obiekty.Length} (zdjęcie {u.obiekty.Length - polana}, polana {polana}), miejsca {u.miejsca.Length}, punkty wody {u.woda.Length}, błędy {brak}";
            if (brak == 0) Debug.Log(wynik + " — PASS"); else Debug.LogError(wynik + " — FAIL");
        }

        // Przebudowa = pipeline Tools/Mapa (jedno źródło sceny gry). Dawna odbudowa natywnym API rysowała
        // samą warstwę zdjęcia bez logiki gry i nadpisywała nią scenę — usunięta 17.10.2026 (kopia w historii git).
        // Z gotowymi danymi pośrednimi (Library/MapaWork) wystarczy unity.py; bez nich pełne wszystko.py (~3 min).
        [MenuItem("Tools/Ember/Mapa/Przebuduj scenę MapaOgrodu (Tools/Mapa)")]
        public static void Przebuduj()
        {
            string projekt = Path.GetDirectoryName(Application.dataPath);
            bool praca = File.Exists(Path.Combine(projekt, "Library", "MapaWork", "uklad.json"));
            string skrypt = praca ? "unity.py" : "wszystko.py";
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Mapa",
                    $"Przebudować scenę MapaOgrodu skryptem Tools/Mapa/{skrypt}?" + (praca ? "" : "\nPierwsza przebudowa (segmentacja zdjęcia) trwa ok. 3 min."),
                    "Przebuduj", "Anuluj"))
                return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var psi = new ProcessStartInfo("python", skrypt)
            {
                WorkingDirectory = Path.Combine(projekt, "Tools", "Mapa"),
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
            };
            psi.EnvironmentVariables["PYTHONUTF8"] = "1";
            var log = new StringBuilder();
            int kod;
            try
            {
                using var proc = Process.Start(psi);
                proc.OutputDataReceived += (_, e) => { if (e.Data != null) lock (log) log.AppendLine(e.Data); };
                proc.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (log) log.AppendLine(e.Data); };
                proc.BeginOutputReadLine();
                proc.BeginErrorReadLine();
                float t0 = (float)EditorApplication.timeSinceStartup;
                while (!proc.WaitForExit(250))
                    if (!Application.isBatchMode)
                        EditorUtility.DisplayProgressBar("Mapa", $"Tools/Mapa/{skrypt} … {(float)EditorApplication.timeSinceStartup - t0:F0} s", 0.5f);
                proc.WaitForExit();
                kod = proc.ExitCode;
            }
            catch (Exception e)
            {
                Debug.LogError("Mapa: nie udało się uruchomić Pythona (python w PATH, pakiety z Tools/Mapa/README.md): " + e.Message);
                return;
            }
            finally { EditorUtility.ClearProgressBar(); }
            if (kod != 0) { Debug.LogError($"Mapa: Tools/Mapa/{skrypt} zakończony kodem {kod}\n{log}"); return; }
            Debug.Log($"Mapa: Tools/Mapa/{skrypt} — scena przebudowana.\n{log}");
            AssetDatabase.Refresh();
            if (!Application.isBatchMode && SceneManager.GetActiveScene().path == ScenaPath) EditorSceneManager.OpenScene(ScenaPath);
            Sprawdz();
        }

        [MenuItem("Tools/Ember/Mapa/Ustaw mapę jako pierwszą scenę")]
        public static void DodajDoBuildu()
        {
            var list = EditorBuildSettings.scenes.Where(s => s.path != ScenaPath).ToList();
            list.Insert(0, new EditorBuildSettingsScene(ScenaPath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
