using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Mapa ogrodu 1:1 wg zdjęcia właściciela (ArtDirection/References/Mapa_2026-10-17).
    // Ekran gracza = kadr „Ogród” (dom + 6 rabat), mapa = całość. Zapis gracza tylko czytamy.
    [DefaultExecutionOrder(-30)]
    public sealed class MapaRoot : MonoBehaviour
    {
        public const string ScenaMapy = "MapaOgrodu";
        public const string ScenaOgrodu = "MojOgrodekSprite";
        const string PlikZapisu = "moj-ogrodek-unity-prototype-v1.json";

        public MapaKamera kamera;
        public Font czcionka;
        // Poziom do podglądu w Edytorze, gdy brak zapisu (0 = czytaj zapis / domyślnie 1).
        public int poziomPodgladu;

        // Ustawiane, gdy gracz wchodzi z mapy do ogrodu — ogród pokazuje wtedy powrót na mapę.
        public static bool WejscieZMapy;

        public int PoziomGracza { get; private set; } = 1;
        public MapaMiejsce Wybrane { get; private set; }

        MapaMiejsce[] miejsca;
        RectTransform panel;
        Text tytulPanelu, stanPanelu, opisPanelu;
        Button wejdz, przelacz;
        Text przelaczTekst;

        static readonly Color Krem = new Color(0.98f, 0.95f, 0.87f, 0.97f);
        static readonly Color Braz = new Color(0.36f, 0.24f, 0.18f, 1f);   // #5c3d2e
        static readonly Color Zielen = new Color(0.47f, 0.66f, 0.29f, 1f);

        void Start()
        {
            PoziomGracza = poziomPodgladu > 0 ? poziomPodgladu : CzytajPoziom();
            miejsca = GetComponentsInChildren<MapaMiejsce>(true);
            var kropka = ZrobKropke();
            foreach (var m in miejsca) m.Ustaw(PoziomGracza, kropka);
            if (!czcionka) czcionka = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ZbudujUi();
            if (kamera)
            {
                kamera.Dotknieto += Dotkniecie;
                OdswiezPrzelacznik();
            }
        }

        void OnDestroy()
        {
            if (kamera) kamera.Dotknieto -= Dotkniecie;
        }

        static int CzytajPoziom()
        {
            try
            {
                string path = GardenSaveRepository.ResolvePath(Path.Combine(Application.persistentDataPath, PlikZapisu));
                var save = new GardenSaveRepository(path).Load();
                if (save == null) return 1;
                return Mathf.Max(1, GardenProgressionRules.Wisdom(GardenProgressionRules.TotalPoints(save)).level);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Mapa: nie odczytano stopnia gracza: " + e.Message);
                return 1;
            }
        }

        void Dotkniecie(Vector2 punkt)
        {
            MapaMiejsce najlepsze = null;
            float pole = float.MaxValue;
            foreach (var m in miejsca)
            {
                if (m.Stan == MapaStan.Las || !m.obszar.Contains(punkt)) continue;
                float a = m.obszar.width * m.obszar.height;
                if (a < pole) { pole = a; najlepsze = m; }
            }
            Pokaz(najlepsze);
        }

        public void Pokaz(MapaMiejsce m)
        {
            Wybrane = m;
            if (!panel) return;
            panel.gameObject.SetActive(m != null);
            if (m == null) return;
            tytulPanelu.text = m.nazwa;
            stanPanelu.text = m.Etykieta();
            stanPanelu.color = m.Stan == MapaStan.DoKupienia || m.Stan == MapaStan.Ogrod ? new Color(0.27f, 0.5f, 0.16f) : Braz;
            opisPanelu.text = m.opis;
            wejdz.gameObject.SetActive(m.rdzen && OgrodWBuildzie());
        }

        static bool OgrodWBuildzie()
        {
            return SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/" + ScenaOgrodu + ".unity") >= 0;
        }

        public void WejdzDoOgrodu()
        {
            if (!OgrodWBuildzie()) return;
            WejscieZMapy = true;
            SceneManager.LoadScene(ScenaOgrodu);
        }

        void Przelacz()
        {
            if (!kamera) return;
            if (kamera.WOgrodzie) kamera.UstawMape(); else kamera.UstawOgrod();
            Pokaz(null);
            OdswiezPrzelacznik();
        }

        void OdswiezPrzelacznik()
        {
            if (przelaczTekst && kamera) przelaczTekst.text = kamera.WOgrodzie ? "Mapa" : "Ogród";
        }

        // --- UI budowane w kodzie (bez zależności od prefabów sceny produkcyjnej) ---

        void ZbudujUi()
        {
            var root = new GameObject("MapaUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 2340);
            scaler.matchWidthOrHeight = 0.5f;
            if (!EventSystem.current) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var safe = Prostokat("Bezpieczny obszar", root.transform);
            var sa = Screen.safeArea;
            safe.anchorMin = new Vector2(sa.xMin / Mathf.Max(1, Screen.width), sa.yMin / Mathf.Max(1, Screen.height));
            safe.anchorMax = new Vector2(sa.xMax / Mathf.Max(1, Screen.width), sa.yMax / Mathf.Max(1, Screen.height));
            safe.offsetMin = safe.offsetMax = Vector2.zero;

            // Nagłówek: stopień gracza.
            var top = Panel("Stopień", safe, new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(560, 104), Krem);
            Napis("Tekst", top, $"Mój Ogródek · stopień {PoziomGracza}", 42, Braz, TextAnchor.MiddleCenter);

            // Przełącznik kadru i panel informacji.
            przelacz = Przycisk("Przełącz kadr", safe, new Vector2(1, 0), new Vector2(-36, 40), new Vector2(300, 140), "Mapa", out przelaczTekst);
            przelacz.onClick.AddListener(Przelacz);

            panel = Panel("Informacja", safe, new Vector2(0.5f, 0), new Vector2(-150, 40), new Vector2(660, 330), Krem);
            tytulPanelu = Napis("Nazwa", panel, "", 46, Braz, TextAnchor.UpperLeft);
            Ustaw(tytulPanelu.rectTransform, new Vector2(30, -24), new Vector2(-30, -84));
            stanPanelu = Napis("Stan", panel, "", 36, Braz, TextAnchor.UpperLeft);
            Ustaw(stanPanelu.rectTransform, new Vector2(30, -88), new Vector2(-30, -140));
            opisPanelu = Napis("Opis", panel, "", 30, new Color(0.45f, 0.34f, 0.26f), TextAnchor.UpperLeft);
            Ustaw(opisPanelu.rectTransform, new Vector2(30, -146), new Vector2(-30, -250));
            wejdz = Przycisk("Wejdź do ogrodu", panel, new Vector2(1, 0), new Vector2(-24, 20), new Vector2(320, 76), "Wejdź do ogrodu", out _);
            wejdz.GetComponent<Image>().color = new Color(0.86f, 0.95f, 0.76f, 1f);
            wejdz.onClick.AddListener(WejdzDoOgrodu);
            panel.gameObject.SetActive(false);
        }

        static RectTransform Prostokat(string nazwa, Transform rodzic)
        {
            var go = new GameObject(nazwa, typeof(RectTransform));
            go.transform.SetParent(rodzic, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static RectTransform Panel(string nazwa, Transform rodzic, Vector2 kotwica, Vector2 pozycja, Vector2 rozmiar, Color kolor)
        {
            var go = new GameObject(nazwa, typeof(RectTransform), typeof(RoundedGardenPanel));
            go.transform.SetParent(rodzic, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = kotwica;
            rt.pivot = kotwica;
            rt.anchoredPosition = pozycja;
            rt.sizeDelta = rozmiar;
            var img = go.GetComponent<RoundedGardenPanel>();
            img.color = kolor;
            img.radius = 28;
            img.border = 4;
            return rt;
        }

        Text Napis(string nazwa, Transform rodzic, string tekst, int rozmiar, Color kolor, TextAnchor wyrownanie)
        {
            var go = new GameObject(nazwa, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(rodzic, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(16, 8);
            rt.offsetMax = new Vector2(-16, -8);
            var t = go.GetComponent<Text>();
            t.font = czcionka;
            t.fontSize = rozmiar;
            t.color = kolor;
            t.alignment = wyrownanie;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            t.text = tekst;
            return t;
        }

        static void Ustaw(RectTransform rt, Vector2 lewyGorny, Vector2 prawyDolnyOdGory)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(lewyGorny.x, prawyDolnyOdGory.y);
            rt.offsetMax = new Vector2(prawyDolnyOdGory.x, lewyGorny.y);
        }

        Button Przycisk(string nazwa, Transform rodzic, Vector2 kotwica, Vector2 pozycja, Vector2 rozmiar, string tekst, out Text napis)
        {
            var rt = Panel(nazwa, rodzic, kotwica, pozycja, rozmiar, Krem);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = rt.GetComponent<RoundedGardenPanel>();
            rt.gameObject.AddComponent<GardenButtonPress>();
            napis = Napis("Tekst", rt, tekst, 40, Braz, TextAnchor.MiddleCenter);
            return b;
        }

        static Sprite ZrobKropke()
        {
            const int n = 48;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[n * n];
            Vector2 c = new Vector2(n / 2f - 0.5f, n / 2f - 0.5f);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c);
                float r = n / 2f - 1;
                float a = Mathf.Clamp01(r - d);
                // Złota moneta z brązowym konturem (#5c3d2e) i jasnym środkiem.
                Color col = d > r - 4 ? (Color)Braz : Color.Lerp(new Color(1f, 0.86f, 0.35f), new Color(1f, 0.97f, 0.7f), Mathf.Clamp01(1 - d / r));
                col.a = a;
                px[y * n + x] = col;
            }
            tex.SetPixels32(px);
            tex.Apply();
            // 120 PPU: kropka ma ~0,4 j. (40 px zdjęcia) — czytelna także w widoku całej mapy.
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 120f);
        }
    }
}
