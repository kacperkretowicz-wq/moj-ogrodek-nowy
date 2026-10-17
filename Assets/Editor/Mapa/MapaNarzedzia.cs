using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ember.Mapa.Edytor
{
    // Narzędzia batchmode dla mapy: render kadrów (Ogród/Mapa) w rozdzielczościach telefonu
    // i zrzut parametrów sceny ogrodu (MojOgrodekSprite) potrzebnych do przeniesienia logiki.
    // Uruchamianie: Unity -batchmode -executeMethod Ember.Mapa.Edytor.MapaNarzedzia.Renderuj -outDir <katalog>
    public static class MapaNarzedzia
    {
        static string Arg(string nazwa, string domyslnie)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == nazwa) return a[i + 1];
            return domyslnie;
        }

        static readonly Vector2Int[] Rozdzielczosci = { new Vector2Int(1080, 2340), new Vector2Int(1080, 1920) };

        // Batchmode: sprawdzenie assetów, zrzut parametrów ogrodu i render kadrów naraz.
        public static void Wszystko()
        {
            MapaBudowniczy.Sprawdz();
            ZrzutOgrodu();
            Renderuj();
        }

        [MenuItem("Tools/Ember/Mapa/Renderuj kadry (Ogród i Mapa)")]
        public static void Renderuj()
        {
            string outDir = Arg("-outDir", "Docs/Evidence/Mapa/unity");
            Directory.CreateDirectory(outDir);
            var scena = EditorSceneManager.OpenScene(MapaBudowniczy.ScenaPath, OpenSceneMode.Single);
            var kamera = UnityEngine.Object.FindAnyObjectByType<MapaKamera>();
            var cam = kamera.GetComponent<Camera>();
            var raport = new StringBuilder();
            foreach (var r in Rozdzielczosci)
            {
                foreach (bool ogrod in new[] { true, false })
                {
                    float aspekt = r.x / (float)r.y;
                    Rect cel = ogrod ? kamera.ogrod : kamera.granice;
                    float rozmiar = ogrod
                        ? Mathf.Max(cel.height / 2f, cel.width / (2f * aspekt))
                        : Mathf.Min(kamera.granice.height / 2f, kamera.granice.width / (2f * aspekt));
                    rozmiar = Mathf.Max(rozmiar, kamera.najblizej);
                    Vector3 p = new Vector3(cel.center.x, cel.center.y, -10);
                    float h = rozmiar, w = h * aspekt;
                    var g = kamera.granice;
                    p.x = g.width > 2 * w ? Mathf.Clamp(p.x, g.xMin + w, g.xMax - w) : g.center.x;
                    p.y = g.height > 2 * h ? Mathf.Clamp(p.y, g.yMin + h, g.yMax - h) : g.center.y;
                    cam.transform.position = p;
                    cam.orthographicSize = rozmiar;
                    string nazwa = $"unity-{(ogrod ? "ogrod" : "mapa")}-{r.x}x{r.y}.jpg";
                    Zapisz(cam, r.x, r.y, Path.Combine(outDir, nazwa));
                    raport.AppendLine($"{nazwa}: pozycja {p.x:F3},{p.y:F3} rozmiar {rozmiar:F3}");
                }
            }
            File.WriteAllText(Path.Combine(outDir, "render.txt"), raport.ToString());
            Debug.Log("Mapa: render zakończony\n" + raport);
        }

        public static void Zapisz(Camera cam, int w, int h, string sciezka)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            var stary = cam.targetTexture;
            float staryAspekt = cam.aspect;
            cam.targetTexture = rt;
            cam.aspect = w / (float)h;
            cam.Render();
            var aktywny = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = aktywny;
            cam.targetTexture = stary;
            cam.ResetAspect();
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(sciezka, sciezka.EndsWith(".jpg") ? tex.EncodeToJPG(92) : tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        static string Sciezka(Transform t)
        {
            string s = t.name;
            while (t.parent) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }

        static string Sprite(Sprite s)
        {
            if (!s) return "null";
            return $"{s.name} [{AssetDatabase.GetAssetPath(s)}] rect {s.rect} ppu {s.pixelsPerUnit} pivot {s.pivot} bounds {s.bounds.size}";
        }

        [MenuItem("Tools/Ember/Mapa/Zrzut parametrów ogrodu")]
        public static void ZrzutOgrodu()
        {
            string outPath = Arg("-outFile", "Logs/ogrod-inspekcja.txt");
            var scena = EditorSceneManager.OpenScene("Assets/Scenes/MojOgrodekSprite.unity", OpenSceneMode.Single);
            var sb = new StringBuilder();
            var g = UnityEngine.Object.FindAnyObjectByType<NativeGarden>(FindObjectsInactive.Include);
            sb.AppendLine("NativeGarden: " + Sciezka(g.transform));
            sb.AppendLine("camera: " + Sciezka(g.gardenCamera.transform) + " ortho " + g.gardenCamera.orthographicSize + " pos " + g.gardenCamera.transform.position);
            sb.AppendLine("hud: " + Sciezka(g.hud.transform) + " mode " + g.hud.renderMode + " order " + g.hud.sortingOrder + " planeDist " + g.hud.planeDistance);
            sb.AppendLine("drySoil: " + Sprite(g.drySoil));
            sb.AppendLine("normalSoil: " + Sprite(g.normalSoil));
            sb.AppendLine("wetSoil: " + Sprite(g.wetSoil));
            sb.AppendLine("coin: " + Sprite(g.coinSprite) + " drop: " + Sprite(g.dropSprite));
            sb.AppendLine("halina: " + Sciezka(g.halina) + " pos " + g.halina.position + " lossy " + g.halina.lossyScale);
            sb.AppendLine("visitor: " + Sciezka(g.visitor) + " well: " + (g.well ? Sciezka(g.well) : "null"));
            sb.AppendLine("cozyPlayerWork: " + (g.cozyPlayerWork ? Sciezka(g.cozyPlayerWork.transform) : "null"));
            sb.AppendLine("careEffects: " + (g.careEffects ? Sciezka(g.careEffects.transform) : "null"));
            if (g.careEffects)
            {
                sb.AppendLine("  rig " + Sciezka(g.careEffects.rig) + " lossy " + g.careEffects.rig.lossyScale + " tool " + Sprite(g.careEffects.tool.sprite) + " toolLossy " + g.careEffects.tool.transform.lossyScale);
            }
            sb.AppendLine("speciesCatalog: " + (g.speciesCatalog ? AssetDatabase.GetAssetPath(g.speciesCatalog) + " entries " + g.speciesCatalog.entries.Length : "null"));
            for (int i = 0; i < g.beds.Length; i++)
            {
                var b = g.beds[i];
                sb.AppendLine($"bed {i}: {Sciezka(b.root)} pos {b.root.position} lossy {b.root.lossyScale} rule {b.rule.id}");
                sb.AppendLine($"  soil {b.soil.name} local {b.soil.transform.localPosition} lossy {b.soil.transform.lossyScale} order {b.soil.sortingOrder} sprite {Sprite(b.soil.sprite)} bounds {b.soil.bounds}");
                foreach (var f in b.flowers)
                    sb.AppendLine($"  flower {f.name} local {f.transform.localPosition} lossy {f.transform.lossyScale} order {f.sortingOrder} sprite {(f.sprite ? f.sprite.name : "null")} bounds {f.bounds.size}");
                foreach (Transform c in b.root)
                {
                    var sr = c.GetComponent<SpriteRenderer>();
                    sb.AppendLine($"  child {c.name} local {c.localPosition} scale {c.localScale} sr {(sr ? Sprite(sr.sprite) + " order " + sr.sortingOrder : "-")}");
                }
                if (b.phases != null) sb.AppendLine("  phases: " + string.Join(", ", b.phases.Select(Sprite)));
            }
            sb.AppendLine("--- korzenie sceny");
            foreach (var r in scena.GetRootGameObjects())
            {
                sb.AppendLine(r.name + " active " + r.activeSelf);
                foreach (Transform c in r.transform) sb.AppendLine("  " + c.name + " active " + c.gameObject.activeSelf + " comps " + string.Join(",", c.GetComponents<Component>().Select(x => x ? x.GetType().Name : "null")));
            }
            sb.AppendLine("--- animatory");
            foreach (var a in UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                sb.AppendLine(Sciezka(a.transform) + " ctrl " + (a.runtimeAnimatorController ? AssetDatabase.GetAssetPath(a.runtimeAnimatorController) : "null") + " pos " + a.transform.position + " lossy " + a.transform.lossyScale);
            sb.AppendLine("--- motyle");
            foreach (var m in UnityEngine.Object.FindObjectsByType<GardenButterfly>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                sb.AppendLine(Sciezka(m.transform) + " lossy " + m.transform.lossyScale);
            sb.AppendLine("--- audio");
            foreach (var m in UnityEngine.Object.FindObjectsByType<GardenAudioFeedback>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                sb.AppendLine(Sciezka(m.transform));
            sb.AppendLine("--- kanwy");
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                sb.AppendLine(Sciezka(c.transform) + " mode " + c.renderMode + " order " + c.sortingOrder + " root " + c.isRootCanvas);
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllText(outPath, sb.ToString());
            Debug.Log("Mapa: zrzut ogrodu → " + outPath);
        }
    }
}
