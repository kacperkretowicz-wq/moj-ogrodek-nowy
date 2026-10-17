using System;
using System.Collections.Generic;
using System.Linq;
using Ember.Mapa;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ember.Mapa.Edytor
{
    // Scena MapaOgrodu powstaje skryptem Tools/Mapa/scena.py (YAML). To narzędzie odbudowuje
    // ją natywnym API Unity z tego samego układu (Assets/Art/Mapa/mapa_uklad.json) i sprawdza assety.
    public static class MapaBudowniczy
    {
        public const string UkladPath = "Assets/Art/Mapa/mapa_uklad.json";
        public const string ScenaPath = "Assets/Scenes/Mapa/MapaOgrodu.unity";
        const string CzcionkaPath = "Assets/Fonts/Baloo2-Bold.ttf";

        [Serializable] public class Prost { public float x, y, w, h; public Rect R => new Rect(x, y, w, h); }
        [Serializable] public class Punkt { public float x, y; }
        [Serializable] public class Miejsce { public string id, nazwa, opis, tabliczka; public int stopien, monety; public string[] katalog; public Prost obszar; public bool rdzen; }
        [Serializable] public class Obiekt { public string id, typ, kategoria, miejsce; public int strona, kolejnosc; public float x, y; public bool chroniony, przod; }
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
                if (o.strona < 0 || o.strona >= atlasy.Length || !atlasy[o.strona].ContainsKey(o.id)) { brak++; Debug.LogError("Mapa: brak sprite'a " + o.id); }
            var podloze = AssetDatabase.LoadAssetAtPath<Sprite>(u.podloze);
            if (!podloze) { brak++; Debug.LogError("Mapa: brak podłoża " + u.podloze); }
            foreach (var m in u.miejsca)
                if (!string.IsNullOrEmpty(m.tabliczka) && !u.obiekty.Any(o => o.id == m.tabliczka)) { brak++; Debug.LogError("Mapa: miejsce " + m.id + " bez tabliczki " + m.tabliczka); }
            var scena = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenaPath);
            if (!scena) { brak++; Debug.LogError("Mapa: brak sceny " + ScenaPath); }
            string wynik = $"Mapa: obiekty {u.obiekty.Length}, miejsca {u.miejsca.Length}, punkty wody {u.woda.Length}, błędy {brak}";
            if (brak == 0) Debug.Log(wynik + " — PASS"); else Debug.LogError(wynik + " — FAIL");
        }

        [MenuItem("Tools/Ember/Mapa/Przebuduj scenę MapaOgrodu")]
        public static void Przebuduj()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var u = Wczytaj();
            var atlasy = Atlasy(u);
            var scena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Kamera mapy", typeof(Camera), typeof(AudioListener), typeof(MapaKamera));
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(u.ogrod.R.center.x, u.ogrod.R.center.y, -10);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 3.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.47f, 0.66f, 0.29f, 1f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            var kam = camGo.GetComponent<MapaKamera>();
            kam.granice = u.granice.R;
            kam.ogrod = u.ogrod.R;
            kam.najblizej = 3.2f;

            var root = new GameObject("MapaOgrodu", typeof(MapaRoot));
            var mr = root.GetComponent<MapaRoot>();
            mr.kamera = kam;
            mr.czcionka = AssetDatabase.LoadAssetAtPath<Font>(CzcionkaPath);

            var pod = new GameObject("Podłoże", typeof(SpriteRenderer));
            pod.transform.SetParent(root.transform, false);
            var psr = pod.GetComponent<SpriteRenderer>();
            psr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(u.podloze);
            psr.sortingOrder = -1000;

            var grupy = new Dictionary<string, MapaMiejsce>();
            var miejscaRoot = new GameObject("Miejsca").transform;
            miejscaRoot.SetParent(root.transform, false);
            foreach (var m in u.miejsca)
            {
                var go = new GameObject(m.nazwa, typeof(MapaMiejsce));
                go.transform.SetParent(miejscaRoot, false);
                var mm = go.GetComponent<MapaMiejsce>();
                mm.id = m.id; mm.nazwa = m.nazwa; mm.opis = m.opis; mm.stopien = m.stopien; mm.monety = m.monety;
                mm.katalog = m.katalog ?? new string[0]; mm.obszar = m.obszar.R; mm.rdzen = m.rdzen;
                grupy[m.id] = mm;
            }
            var obiekty = new Dictionary<string, SpriteRenderer>();
            foreach (var o in u.obiekty)
            {
                var go = new GameObject(o.id, typeof(SpriteRenderer), typeof(MapaObiekt));
                go.transform.SetParent(grupy.TryGetValue(o.miejsce, out var g) ? g.transform : miejscaRoot, false);
                go.transform.position = new Vector3(o.x, o.y, 0);
                var sr = go.GetComponent<SpriteRenderer>();
                atlasy[o.strona].TryGetValue(o.id, out var sp);
                sr.sprite = sp;
                sr.sortingOrder = o.kolejnosc;
                var mo = go.GetComponent<MapaObiekt>();
                mo.id = o.id; mo.typ = o.typ; mo.kategoria = o.kategoria; mo.miejsce = o.miejsce;
                mo.chroniony = o.chroniony; mo.przod = o.przod; mo.obraz = sr;
                obiekty[o.id] = sr;
            }
            foreach (var m in u.miejsca)
                if (!string.IsNullOrEmpty(m.tabliczka) && obiekty.TryGetValue(m.tabliczka, out var t)) grupy[m.id].tabliczka = t;

            if (u.las != null)
            {
                var lasRoot = new GameObject("Las poza zdjęciem").transform;
                lasRoot.SetParent(root.transform, false);
                foreach (var pas in u.las.pasy)
                {
                    var go = new GameObject("Runo " + pas.nazwa, typeof(SpriteRenderer));
                    go.transform.SetParent(lasRoot, false);
                    go.transform.position = new Vector3(pas.x, pas.y, 0);
                    var sr = go.GetComponent<SpriteRenderer>();
                    sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(pas.tekstura);
                    sr.sortingOrder = -1000;
                }
                var drzewa = AssetDatabase.LoadAllAssetsAtPath(u.las.arkusz).OfType<Sprite>().ToDictionary(s => s.name);
                for (int i = 0; i < u.las.drzewa.Length; i++)
                {
                    var d = u.las.drzewa[i];
                    var go = new GameObject($"{d.sprite} {i:000}", typeof(SpriteRenderer));
                    go.transform.SetParent(lasRoot, false);
                    go.transform.position = new Vector3(d.x, d.y, 0);
                    go.transform.localScale = new Vector3(d.odbicie ? -d.skala : d.skala, d.skala, 1);
                    var sr = go.GetComponent<SpriteRenderer>();
                    drzewa.TryGetValue(d.sprite, out var sp);
                    sr.sprite = sp;
                    sr.sortingOrder = d.kolejnosc;
                    sr.color = new Color(d.ton, d.ton, d.ton, 1);
                }
            }

            var woda = new GameObject("Woda", typeof(MapaWoda));
            woda.transform.SetParent(root.transform, false);
            woda.GetComponent<MapaWoda>().punkty = u.woda.Select(p => new Vector2(p.x, p.y)).ToArray();

            EditorSceneManager.SaveScene(scena, ScenaPath);
            DodajDoBuildu();
            Debug.Log($"Mapa: zbudowano {ScenaPath} ({u.obiekty.Length} obiektów).");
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
