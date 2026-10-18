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
            RenderujQa();
        }

        // Kadry porównawcze bez uruchamiania NativeGarden i bez zapisu sceny/profilu gracza.
        // Wiatr ma jawny czas: dwa obrazy różnią się tylko fazą shadera, nie kamerą ani NPC.
        [MenuItem("Tools/Ember/Mapa/QA wycięć, wiatru i tonu")]
        public static void RenderujQa()
        {
            string dir = Arg("-qaDir", "Docs/Evidence/Mapa/qa");
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(MapaBudowniczy.ScenaPath, OpenSceneMode.Single);
            var kamera = UnityEngine.Object.FindAnyObjectByType<MapaKamera>();
            var cam = kamera.GetComponent<Camera>();
            var wiatr = UnityEngine.Object.FindAnyObjectByType<MapaWiatr>();
            var raport = new StringBuilder();
            var czas = Shader.GetGlobalVector("_MapaCzasQA");
            var czasEfektow = Shader.GetGlobalVector("_MapaEfektyCzasQA");
            float chmury = Shader.GetGlobalFloat("_MapaChmurySila");
            float czasSzkla = Shader.GetGlobalFloat("_MapaSzkloCzas");
            float ton = Shader.GetGlobalFloat("_MapaOdbarwienie");
            float sila = Shader.GetGlobalFloat("_MapaWiatrSila");
            float wysokosc = Shader.GetGlobalFloat("_MapaWiatrWysokosc");
            var pogoda = Shader.GetGlobalVector("_MapaPogoda");
            try
            {
                // SendMessage odrzuca lifecycle w EditMode. Wywołujemy wyłącznie inicjalizację
                // materiałów; nie włączamy ExecuteAlways ani logiki gry.
                if (wiatr) typeof(MapaWiatr).GetMethod("Awake", System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic).Invoke(wiatr, null);
                Shader.SetGlobalVector("_MapaCzasQA", new Vector4(1, 10, 0, 0));
                Shader.SetGlobalVector("_MapaEfektyCzasQA", new Vector4(1, 10, 0, 0));
                float aspekt = 1080f / 2340f;
                float ogrod = Mathf.Max(kamera.ogrod.height / 2, kamera.ogrod.width / (2 * aspekt));
                KadrQa(cam, kamera, kamera.ogrod.center, ogrod, dir, "ogrod", raport);
                KadrQa(cam, kamera, kamera.granice.center,
                    Mathf.Min(kamera.granice.height / 2, kamera.granice.width / (2 * aspekt)), dir, "mapa", raport);
                var miejsca = UnityEngine.Object.FindObjectsByType<MapaMiejsce>(FindObjectsSortMode.None);
                foreach (string id in new[] { "m01", "m04", "m05", "m08", "m09", "m10", "m12", "m13", "m15", "zagroda" })
                {
                    var m = miejsca.FirstOrDefault(x => x.id == id);
                    if (!m) throw new InvalidOperationException("QA: brak miejsca " + id);
                    KadrQa(cam, kamera, m.obszar.center, 2.6f, dir, id, raport);
                }
                var dom = UnityEngine.Object.FindObjectsByType<MapaObiekt>(FindObjectsSortMode.None)
                    .FirstOrDefault(x => x.id == "dom-gracza");
                if (!dom || !dom.obraz) throw new InvalidOperationException("QA: brak domu gracza");
                KadrQa(cam, kamera, dom.obraz.bounds.center, kamera.najblizej, dir, "dom-max", raport);
                KadrQa(cam, kamera, kamera.ogrod.center, ogrod, dir, "wiatr-00", raport);
                using (var a = new TeksturaQa(cam))
                {
                    Shader.SetGlobalVector("_MapaCzasQA", new Vector4(1, 10.3f, 0, 0));
                    using (var b = new TeksturaQa(cam))
                    {
                        File.WriteAllBytes(Path.Combine(dir, "wiatr-03.png"), b.tekstura.EncodeToPNG());
                        var pa = a.tekstura.GetPixels32();
                        var pb = b.tekstura.GetPixels32();
                        int zmienione = 0;
                        for (int i = 0; i < pa.Length; i++)
                        {
                            int r = Mathf.Abs(pa[i].r - pb[i].r), g = Mathf.Abs(pa[i].g - pb[i].g), bl = Mathf.Abs(pa[i].b - pb[i].b);
                            if (r + g + bl > 24) zmienione++;
                            pa[i] = new Color32((byte)Mathf.Min(255, r * 4), (byte)Mathf.Min(255, g * 4), (byte)Mathf.Min(255, bl * 4), 255);
                        }
                        a.tekstura.SetPixels32(pa); a.tekstura.Apply();
                        File.WriteAllBytes(Path.Combine(dir, "wiatr-roznica-x4.png"), a.tekstura.EncodeToPNG());
                        raport.AppendLine($"wiatr: t=10 / 10,3 s, różnica x4, zmiana >24 RGB: {zmienione * 100f / pa.Length:F3}% pikseli");
                    }
                }
                Shader.SetGlobalVector("_MapaCzasQA", new Vector4(1, 10, 0, 0));
                foreach (float odbarwienie in new[] { 0.15f, 0.25f, 0.35f })
                {
                    Shader.SetGlobalFloat("_MapaOdbarwienie", odbarwienie);
                    KadrQa(cam, kamera, kamera.ogrod.center, ogrod, dir,
                        "ton-" + Mathf.RoundToInt(odbarwienie * 100), raport);
                }
                Shader.SetGlobalFloat("_MapaOdbarwienie", wiatr ? wiatr.odbarwienie : .25f);
                if (wiatr)
                {
                    // Stały wiatr i osobny zegar efektów: każde porównanie izoluje jedną zmianę.
                    Shader.SetGlobalFloat("_MapaChmurySila", 0f);
                    float[] szczyt = { 7f, 3.9f, .8f };
                    for (int i = 0; i < wiatr.LiczbaSzklanychBudowli; i++)
                    {
                        var obraz = wiatr.ObrazSzkla(i);
                        Shader.SetGlobalVector("_MapaEfektyCzasQA", new Vector4(1, 10, 0, 0));
                        KadrQa(cam, kamera, obraz.bounds.center, kamera.najblizej, dir, "szklo-" + i + "-bez-blysku", raport);
                        Shader.SetGlobalVector("_MapaEfektyCzasQA", new Vector4(1, szczyt[i], 0, 0));
                        KadrQa(cam, kamera, obraz.bounds.center, kamera.najblizej, dir, "szklo-" + i + "-blysk", raport);
                    }
                    Shader.SetGlobalVector("_MapaEfektyCzasQA", new Vector4(1, 10, 0, 0));
                    Shader.SetGlobalFloat("_MapaChmurySila", 0);
                    KadrQa(cam, kamera, kamera.granice.center,
                        Mathf.Min(kamera.granice.height / 2, kamera.granice.width / (2 * aspekt)), dir, "chmury-bez", raport);
                    Shader.SetGlobalFloat("_MapaChmurySila", .07f);
                    KadrQa(cam, kamera, kamera.granice.center,
                        Mathf.Min(kamera.granice.height / 2, kamera.granice.width / (2 * aspekt)), dir, "chmury-cien", raport);
                }
                raport.AppendLine("Domyślny ton sceny: " + (wiatr ? wiatr.odbarwienie : 0));
                File.WriteAllText(Path.Combine(dir, "qa.txt"), raport.ToString());
                Debug.Log("Mapa QA: " + dir + "\n" + raport);
            }
            finally
            {
                if (!ReferenceEquals(wiatr, null)) wiatr.ZwolnijZasoby();
                Shader.SetGlobalVector("_MapaCzasQA", czas);
                Shader.SetGlobalVector("_MapaEfektyCzasQA", czasEfektow);
                Shader.SetGlobalFloat("_MapaChmurySila", chmury);
                Shader.SetGlobalFloat("_MapaSzkloCzas", czasSzkla);
                Shader.SetGlobalFloat("_MapaOdbarwienie", ton);
                Shader.SetGlobalFloat("_MapaWiatrSila", sila);
                Shader.SetGlobalFloat("_MapaWiatrWysokosc", wysokosc);
                Shader.SetGlobalVector("_MapaPogoda", pogoda);
            }
        }

        // Osobny batch bez uruchamiania gry: jeden texel atlasu na jeden piksel PNG.
        // Nie jest czescia Wszystko; pozycje pochodza z rzeczywistej reakcji MapaDotyk.
        public static void DiagnostykaKep()
        {
            string dir = Arg("-qaDir", "Logs/MapaDiagnostykaKep");
            Directory.CreateDirectory(dir);
            if (Directory.GetFiles(dir, "*.png").Length != 0 || File.Exists(Path.Combine(dir, "kepy.txt")))
                throw new InvalidOperationException("Diagnostyka kep wymaga pustego katalogu: " + dir);
            var raport = new StringBuilder("Diagnostyka kep: prawdziwy MapaDotyk, bez Update i bez retuszu.\n");
            var czas = Shader.GetGlobalVector("_MapaCzasQA");
            var efekty = Shader.GetGlobalVector("_MapaEfektyCzasQA");
            var pogoda = Shader.GetGlobalVector("_MapaPogoda");
            float chmury = Shader.GetGlobalFloat("_MapaChmurySila"), szklo = Shader.GetGlobalFloat("_MapaSzkloCzas");
            float ton = Shader.GetGlobalFloat("_MapaOdbarwienie"), sila = Shader.GetGlobalFloat("_MapaWiatrSila");
            float wysokosc = Shader.GetGlobalFloat("_MapaWiatrWysokosc");
            Camera cam = null;
            MapaWiatr wiatr = null;
            Vector3 pozycjaKamery = default;
            float rozmiarKamery = 0, aspektKamery = 0;
            bool orthoKamery = false;
            MapaObiekt[] obiekty = null;
            Vector3[] pozycje = null;
            try
            {
                EditorSceneManager.OpenScene(MapaBudowniczy.ScenaPath, OpenSceneMode.Single);
                var kamera = UnityEngine.Object.FindAnyObjectByType<MapaKamera>();
                wiatr = UnityEngine.Object.FindAnyObjectByType<MapaWiatr>();
                var dotyk = UnityEngine.Object.FindAnyObjectByType<MapaDotyk>();
                if (!kamera || !wiatr || !dotyk || !dotyk.isActiveAndEnabled)
                    throw new InvalidOperationException("Brak aktywnej kamery, wiatru lub dotyku mapy.");
                cam = kamera.GetComponent<Camera>();
                pozycjaKamery = cam.transform.position; rozmiarKamery = cam.orthographicSize;
                aspektKamery = cam.aspect; orthoKamery = cam.orthographic;
                obiekty = UnityEngine.Object.FindObjectsByType<MapaObiekt>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                pozycje = obiekty.Select(o => o.transform.position).ToArray();
                const System.Reflection.BindingFlags inst = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                const System.Reflection.BindingFlags stat = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
                typeof(MapaWiatr).GetMethod("Awake", inst).Invoke(wiatr, null);
                typeof(MapaDotyk).GetMethod("Przygotuj", inst).Invoke(dotyk, null);
                var kepy = (Array)typeof(MapaDotyk).GetField("kepy", inst).GetValue(dotyk);
                var typKepy = typeof(MapaDotyk).GetNestedType("Kepa", System.Reflection.BindingFlags.NonPublic);
                var idKepy = typKepy.GetField("id");
                var wiekKepy = typKepy.GetField("wiek");
                var przesun = typeof(MapaDotyk).GetMethod("PrzesunKepe", stat);
                var zeruj = typeof(MapaDotyk).GetMethod("ZerujKepe", stat);
                Shader.SetGlobalVector("_MapaCzasQA", new Vector4(1, 10, 0, 0));
                Shader.SetGlobalVector("_MapaEfektyCzasQA", new Vector4(1, 10, 0, 0));
                Shader.SetGlobalVector("_MapaPogoda", Vector4.one);
                Shader.SetGlobalFloat("_MapaChmurySila", 0);
                Shader.SetGlobalFloat("_MapaOdbarwienie", 0.25f);
                raport.AppendLine("Ton 0.25, wiatr zamrozony t=10, efekty t=10, chmury=0; scena nie jest zapisywana.");
                raport.AppendLine("Brzegi kadru sa na siatce bounds.min pierwszego sprite. Ulamkowe dx nadal podlega rzeczywistemu filtrowaniu bilinear.");
                foreach (string id in new[] { "drzewo-iglaste-074", "drzewo-iglaste-086", "drzewo-iglaste-018", "drzewo-iglaste-051", "drzewo-iglaste-053",
                    "drzewo-lisciaste-018", "drzewo-lisciaste-024", "drzewo-lisciaste-026", "drzewo-lisciaste-051", "drzewo-lisciaste-053" })
                {
                    var alias = obiekty.FirstOrDefault(o => o.id == id);
                    if (!alias) { raport.AppendLine("BRAK obiektu " + id); continue; }
                    string grupaId = alias.kepaWiatru;
                    var grupa = obiekty.Where(o => o.obraz && MapaWiatr.Kolysze(o) && !string.IsNullOrEmpty(grupaId) && o.kepaWiatru == grupaId).ToArray();
                    object kepa = kepy.Cast<object>().FirstOrDefault(k => (string)idKepy.GetValue(k) == grupaId);
                    if (grupa.Length < 2 || kepa == null)
                    {
                        raport.AppendLine($"BRAK RUNTIME {id} -> {grupaId}: {grupa.Length} fragmentow; MapaDotyk nie ma wspolnej kepy. Bez zastepczego przesuwania.");
                        continue;
                    }
                    var bounds = grupa[0].obraz.bounds;
                    foreach (var o in grupa.Skip(1)) bounds.Encapsulate(o.obraz.bounds);
                    float ppu = grupa[0].obraz.sprite.pixelsPerUnit / Mathf.Abs(grupa[0].transform.lossyScale.x);
                    foreach (var o in grupa)
                    {
                        var skala = o.transform.lossyScale;
                        if (!Mathf.Approximately(Mathf.Abs(skala.x), Mathf.Abs(skala.y)) ||
                            !Mathf.Approximately(o.obraz.sprite.pixelsPerUnit / Mathf.Abs(skala.x), ppu))
                            throw new InvalidOperationException("Niejednolita gestosc texeli w kepie " + grupaId);
                    }
                    // Kazdy brzeg ma calkowity indeks texela wzgledem rzeczywistej kotwicy sprite.
                    // Samo bounds.center przy parzystym RT mogloby przesunac siatke o pol texela.
                    // Margines 0.08 obejmuje runtime +/-0.025 world oraz obrys i cien.
                    Vector3 kotwica = grupa[0].obraz.bounds.min;
                    int x0 = Mathf.FloorToInt((bounds.min.x - 0.08f - kotwica.x) * ppu);
                    int y0 = Mathf.FloorToInt((bounds.min.y - 0.08f - kotwica.y) * ppu);
                    int x1 = Mathf.CeilToInt((bounds.max.x + 0.08f - kotwica.x) * ppu);
                    int y1 = Mathf.CeilToInt((bounds.max.y + 0.08f - kotwica.y) * ppu);
                    if (x1 - x0 < 128) { int brak = 128 - (x1 - x0); x0 -= brak / 2; x1 = x0 + 128; }
                    if (y1 - y0 < 128) { int brak = 128 - (y1 - y0); y0 -= brak / 2; y1 = y0 + 128; }
                    int w = x1 - x0, h = y1 - y0;
                    if ((w & 1) != 0) w++;
                    if ((h & 1) != 0) h++;
                    cam.orthographic = true; cam.orthographicSize = h / (2f * ppu); cam.aspect = w / (float)h;
                    cam.transform.position = new Vector3(kotwica.x + (x0 + w * 0.5f) / ppu, kotwica.y + (y0 + h * 0.5f) / ppu, -10);
                    float fazaX = 0f, fazaY = 0f;
                    foreach (var o in grupa)
                    {
                        Vector3 rel = (o.obraz.bounds.min - kotwica) * ppu;
                        fazaX = Mathf.Max(fazaX, Mathf.Abs(rel.x - Mathf.Round(rel.x)));
                        fazaY = Mathf.Max(fazaY, Mathf.Abs(rel.y - Mathf.Round(rel.y)));
                    }
                    raport.AppendLine($"{id} -> {grupaId}: {grupa.Length} fragmentow [{string.Join(",", grupa.Select(o => o.id))}], {w}x{h}, PPU {ppu:F3}, srodek {cam.transform.position}");
                    raport.AppendLine($"  Kotwica bounds.min ({kotwica.x:F7},{kotwica.y:F7}), brzeg kadru=kotwica+({x0},{y0})/PPU; maks. rozbieznosc faz siatek fragmentow ({fazaX:F6},{fazaY:F6}) texela.");
                    string[] fazy = { "base", "prawo", "lewo" };
                    float[] wiek = { 0f, 0.069f, 0.211f };
                    for (int i = 0; i < fazy.Length; i++)
                    {
                        Vector3 baza = grupa[0].transform.position;
                        try
                        {
                            dotyk.Bujnij(alias.transform);
                            if (dotyk.OstatniaDotknietaKepa != grupaId || dotyk.OstatniaLiczbaSegmentow != grupa.Length)
                                throw new InvalidOperationException("Bujnij nie wybralo rzeczywistej kepy " + grupaId);
                            wiekKepy.SetValue(kepa, wiek[i]);
                            przesun.Invoke(null, new[] { kepa });
                            float dx = grupa[0].transform.position.x - baza.x;
                            string plik = id + "-" + fazy[i] + ".png";
                            ZapiszDiagnostykeKepy(cam, w, h, Path.Combine(dir, plik));
                            raport.AppendLine($"  {plik}: wiek={wiek[i]:F3}, rzeczywiste dx={dx:F7} world, {dx * ppu:F3} px");
                        }
                        finally { zeruj.Invoke(null, new[] { kepa }); }
                    }
                }
            }
            catch (Exception e)
            {
                raport.AppendLine("BLAD: " + e);
                throw;
            }
            finally
            {
                if (!ReferenceEquals(wiatr, null)) wiatr.ZwolnijZasoby();
                if (obiekty != null && pozycje != null)
                    for (int i = 0; i < obiekty.Length; i++) if (obiekty[i]) obiekty[i].transform.position = pozycje[i];
                if (cam)
                {
                    cam.transform.position = pozycjaKamery; cam.orthographicSize = rozmiarKamery;
                    cam.aspect = aspektKamery; cam.orthographic = orthoKamery;
                }
                Shader.SetGlobalVector("_MapaCzasQA", czas); Shader.SetGlobalVector("_MapaEfektyCzasQA", efekty);
                Shader.SetGlobalVector("_MapaPogoda", pogoda); Shader.SetGlobalFloat("_MapaChmurySila", chmury);
                Shader.SetGlobalFloat("_MapaSzkloCzas", szklo); Shader.SetGlobalFloat("_MapaOdbarwienie", ton);
                Shader.SetGlobalFloat("_MapaWiatrSila", sila); Shader.SetGlobalFloat("_MapaWiatrWysokosc", wysokosc);
                File.WriteAllText(Path.Combine(dir, "kepy.txt"), raport.ToString());
                Debug.Log("Mapa diagnostyka kep: " + dir + "\n" + raport);
            }
        }

        static void ZapiszDiagnostykeKepy(Camera cam, int w, int h, string sciezka)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            var target = cam.targetTexture; var active = RenderTexture.active;
            Texture2D tex = null;
            try
            {
                cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                File.WriteAllBytes(sciezka, tex.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = target; RenderTexture.active = active;
                if (tex) UnityEngine.Object.DestroyImmediate(tex);
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        static void KadrQa(Camera cam, MapaKamera kamera, Vector2 punkt, float rozmiar, string dir, string nazwa, StringBuilder raport)
        {
            cam.aspect = 1080f / 2340f;
            cam.orthographicSize = Mathf.Max(kamera.najblizej, rozmiar);
            var g = kamera.granice;
            float h = cam.orthographicSize, w = h * cam.aspect;
            cam.transform.position = new Vector3(g.width > w * 2 ? Mathf.Clamp(punkt.x, g.xMin + w, g.xMax - w) : g.center.x,
                g.height > h * 2 ? Mathf.Clamp(punkt.y, g.yMin + h, g.yMax - h) : g.center.y, -10);
            Zapisz(cam, 1080, 2340, Path.Combine(dir, nazwa + ".png"));
            raport.AppendLine($"{nazwa}.png: 1080x2340, środek {cam.transform.position}, rozmiar {cam.orthographicSize:F4}");
        }

        sealed class TeksturaQa : IDisposable
        {
            public readonly Texture2D tekstura;
            public TeksturaQa(Camera cam)
            {
                var rt = RenderTexture.GetTemporary(1080, 2340, 24, RenderTextureFormat.ARGB32);
                var target = cam.targetTexture;
                var active = RenderTexture.active;
                float aspekt = cam.aspect;
                tekstura = new Texture2D(1080, 2340, TextureFormat.RGB24, false);
                try
                {
                    cam.targetTexture = rt; cam.aspect = 1080f / 2340f; cam.Render();
                    RenderTexture.active = rt;
                    tekstura.ReadPixels(new Rect(0, 0, 1080, 2340), 0, 0); tekstura.Apply();
                }
                finally
                {
                    cam.targetTexture = target; cam.aspect = aspekt;
                    RenderTexture.active = active; RenderTexture.ReleaseTemporary(rt);
                }
            }
            public void Dispose() => UnityEngine.Object.DestroyImmediate(tekstura);
        }

        [MenuItem("Tools/Ember/Mapa/Renderuj kadry (Ogród i Mapa)")]
        public static void Renderuj()
        {
            string outDir = Arg("-outDir", "Docs/Evidence/Mapa/unity");
            Directory.CreateDirectory(outDir);
            var scena = EditorSceneManager.OpenScene(MapaBudowniczy.ScenaPath, OpenSceneMode.Single);
            var kamera = UnityEngine.Object.FindAnyObjectByType<MapaKamera>();
            var cam = kamera.GetComponent<Camera>();
            // EditMode does not call Awake: normal exports need the same GPU data as QA.
            var wiatr = UnityEngine.Object.FindAnyObjectByType<MapaWiatr>();
            try
            {
                if (wiatr) typeof(MapaWiatr).GetMethod("Awake", System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic).Invoke(wiatr, null);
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
            finally
            {
                if (!ReferenceEquals(wiatr, null)) wiatr.ZwolnijZasoby();
            }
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
            cam.aspect = staryAspekt;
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
