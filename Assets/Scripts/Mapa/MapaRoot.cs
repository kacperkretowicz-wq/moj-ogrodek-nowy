using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Mapa ogrodu 1:1 wg zdjęcia właściciela (ArtDirection/References/Mapa_2026-10-17).
    // Ekran gracza = kadr „Ogród” (dom + 6 działających rabat), mapa = całość.
    // Gdy MapaGra podłączy NativeGarden, stopień, monety i zakupy pochodzą z jego stanu;
    // bez niego (np. test sceny) stopień czytamy z zapisu, tylko do odczytu.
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
        // Tabliczka bez liczby (Biblioteka zdjęcia) dla kupionych miejsc.
        public Sprite tabliczkaPusta;

        // Ustawiane, gdy gracz wchodzi z mapy do starej sceny ogrodu (tryb zgodności).
        public static bool WejscieZMapy;

        public int PoziomGracza { get; private set; } = 1;
        public MapaMiejsce Wybrane { get; private set; }
        public string OstatniKomunikat { get; private set; } = "";

        MapaMiejsce[] miejsca;
        readonly Dictionary<string, MapaMiejsce> poId = new Dictionary<string, MapaMiejsce>();
        RectTransform panel, naglowek, bezpieczny;
        Text tytulPanelu, stanPanelu, opisPanelu, kupTekst, naglowekTekst;
        Button wejdz, przelacz, kup, zamknij;
        Text przelaczTekst;
        Sprite kropka, znak;
        MapaGra gra;
        CanvasGroup panelGrupa;
        bool panelOtwarty;
        float panelPostep;
        UnityEngine.UI.Button przyciskHaptyki;
        Canvas monetyCanvas;
        sealed class MonetaZakupu
        {
            public RectTransform rt;
            public UnityEngine.UI.Image obraz;
            public Vector2 start;
            public Vector3 cel;
            public float wiek;
            public bool aktywna;
        }
        readonly MonetaZakupu[] monetyZakupu = new MonetaZakupu[6];
        public RectTransform PanelMiejsca => panel;
        public float SkalaPanelu => panel ? panel.localScale.x : 0f;
        public float AlfaPanelu => panelGrupa ? panelGrupa.alpha : 0f;
        public bool PanelAnimuje => panel && panel.gameObject.activeSelf && (panelOtwarty ? panelPostep < 1f : panelPostep > 0f);
        public UnityEngine.UI.Button PrzyciskKupna => kup;
        // Test proporcji: znormalizowana symulowana safe area (null = Screen.safeArea urządzenia).
        public void UstawBezpiecznyObszar(Rect? znormalizowany)
        {
            if (!bezpieczny) return;
            var sa = Screen.safeArea;
            var n = znormalizowany ?? new Rect(sa.xMin / Mathf.Max(1, Screen.width), sa.yMin / Mathf.Max(1, Screen.height),
                sa.width / Mathf.Max(1, Screen.width), sa.height / Mathf.Max(1, Screen.height));
            bezpieczny.anchorMin = n.min;
            bezpieczny.anchorMax = n.max;
            bezpieczny.offsetMin = bezpieczny.offsetMax = Vector2.zero;
        }
        public UnityEngine.UI.Button PrzyciskHaptyki => przyciskHaptyki;
        public int AktywneMonetyZakupu { get; private set; }
        public int OstatniaPrezentowanaCena { get; private set; }

        static readonly Color Krem = new Color(0.98f, 0.95f, 0.87f, 0.97f);
        static readonly Color Braz = new Color(0.36f, 0.24f, 0.18f, 1f);   // #5c3d2e
        static readonly Color ZielonyTekst = new Color(0.27f, 0.5f, 0.16f);

        void Start()
        {
            gra = GetComponent<MapaGra>();
            miejsca = GetComponentsInChildren<MapaMiejsce>(true);
            foreach (var m in miejsca) poId[m.id] = m;
            // Kropka i znak „Odblokowane” z atlasu UI (ui.py); rysunek 48 px w kodzie zostaje tylko bez zestawu UI.
            kropka = ZeZestawu("kropka", 120f);
            znak = ZeZestawu("znak_odblokowane", 160f);
            if (!kropka) kropka = ZrobKropke();
            if (!znak) znak = ZrobZnak();
            PoziomGracza = poziomPodgladu > 0 ? poziomPodgladu : CzytajPoziom();
            if (!czcionka) czcionka = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ZbudujUi();
            OdswiezMiejsca();
            if (kamera)
            {
                kamera.Dotknieto += Dotkniecie;
                OdswiezPrzelacznik();
            }
            if (gra)
            {
                gra.Podlaczono += PoPodlaczeniu;
                gra.ZmianaStanu += OdswiezMiejsca;
                if (gra.Gotowa) PoPodlaczeniu();
            }
        }

        void Update()
        {
            // Panele HUD ogrodu (sklep, kronika, rozmowa) mają pierwszeństwo przed przyciskami mapy.
            bool arkusz = gra && gra.Gotowa && gra.Ogrod && gra.Ogrod.sheet && gra.Ogrod.sheet.activeSelf;
            if (przelacz && przelacz.gameObject.activeSelf == arkusz) przelacz.gameObject.SetActive(!arkusz);
            if (arkusz && panel && panel.gameObject.activeSelf) Pokaz(null);
            AnimujPanel(Time.unscaledDeltaTime);
            AnimujMonety(Time.unscaledDeltaTime);
        }

        void OnDisable()
        {
            panelOtwarty = false; panelPostep = 0f; Wybrane = null;
            if (panel) { panel.localScale = Vector3.one; panel.gameObject.SetActive(false); }
            if (panelGrupa) { panelGrupa.alpha = 0f; panelGrupa.blocksRaycasts = panelGrupa.interactable = false; }
            AktywneMonetyZakupu = 0;
            foreach (var j in monetyZakupu)
                if (j != null) { j.aktywna = false; if (j.rt) j.rt.gameObject.SetActive(false); }
        }

        void OnDestroy()
        {
            if (przyciskHaptyki) Destroy(przyciskHaptyki.gameObject);
            if (kamera) kamera.Dotknieto -= Dotkniecie;
            if (gra)
            {
                gra.Podlaczono -= PoPodlaczeniu;
                gra.ZmianaStanu -= OdswiezMiejsca;
            }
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

        // HUD ogrodu ma już monety i stopień — nagłówek mapy chowa się, a przyciski mapy
        // stają tam, gdzie nie zasłaniają HUD.
        void PoPodlaczeniu()
        {
            if (naglowek) naglowek.gameObject.SetActive(false);
            ZbudujPreferencjeDotyku();
            ZbudujMonety();
            OdswiezMiejsca();
        }

        public void OdswiezMiejsca()
        {
            var g = gra && gra.Gotowa ? gra.Ogrod : null;
            if (g) PoziomGracza = Mathf.Max(1, g.WisdomLevel);
            if (naglowekTekst) naglowekTekst.text = $"Mój Ogródek · stopień {PoziomGracza}";
            if (miejsca == null) return;
            // Dwa przebiegi: wymagania miejsc zależą od stanu innych miejsc.
            // Liczba rabat z NativeGarden: pary rabat kupuje się po kolei (B10.5).
            int rabaty = g ? g.beds.Length : -1;
            for (int i = 0; i < 2; i++)
                foreach (var m in miejsca) m.Ustaw(PoziomGracza, Kupione, MiejsceKupione, kropka, tabliczkaPusta, znak, rabaty);
            if (Wybrane) Pokaz(Wybrane);
        }

        bool Kupione(MapaOferta o)
        {
            if (gra && gra.Gotowa) return gra.Kupione(o);
            return false;
        }

        bool MiejsceKupione(string id) => poId.TryGetValue(id, out var m) && (m.Stan == MapaStan.Odblokowane || m.Stan == MapaStan.Ogrod);

        void Dotkniecie(Vector2 punkt)
        {
            if (!isActiveAndEnabled) return;
            if (gra && gra.ObsluzDotyk(punkt)) { Pokaz(null); return; }
            MapaMiejsce najlepsze = null;
            float pole = float.MaxValue;
            foreach (var m in miejsca)
            {
                if (m.Stan == MapaStan.Las || !m.obszar.Contains(punkt)) continue;
                float a = m.obszar.width * m.obszar.height;
                if (a < pole) { pole = a; najlepsze = m; }
            }
            if (najlepsze && najlepsze.tabliczka) gra?.Bujnij(najlepsze.tabliczka.transform);
            Pokaz(najlepsze);
        }

        public void Pokaz(MapaMiejsce m)
        {
            if (m && !isActiveAndEnabled) return;
            bool noweOtwarcie = m && (!Wybrane || !panelOtwarty);
            Wybrane = m;
            if (!panel) return;
            panelOtwarty = m != null;
            if (panelGrupa) panelGrupa.interactable = panelGrupa.blocksRaycasts = panelOtwarty;
            if (m == null) return;
            if (noweOtwarcie)
            {
                panelPostep = 0f;
                panel.localScale = Vector3.one * 0.9f;
                if (panelGrupa) panelGrupa.alpha = 0f;
            }
            panel.gameObject.SetActive(true);
            tytulPanelu.text = m.nazwa;
            stanPanelu.text = m.Etykieta();
            stanPanelu.color = m.Stan == MapaStan.DoKupienia || m.Stan == MapaStan.Ogrod || m.Stan == MapaStan.Odblokowane ? ZielonyTekst : Braz;
            opisPanelu.text = string.IsNullOrEmpty(OstatniKomunikat) ? (m.Stan == MapaStan.Wkrotce ? "Będzie w kolejnej wersji." : m.opis) : OstatniKomunikat;
            OstatniKomunikat = "";
            // Rdzeń: ogród jest tutaj — przycisk przybliża kadr ogrodu.
            wejdz.gameObject.SetActive(m.rdzen && kamera && !kamera.WOgrodzie);
            bool mozna = m.Stan == MapaStan.DoKupienia && m.Nastepna != null && gra && gra.Gotowa;
            kup.gameObject.SetActive(mozna);
            if (mozna)
            {
                int monety = gra.Ogrod.state.coins;
                kupTekst.text = m.Nastepna.monety > 0 ? $"Kup · {m.Nastepna.monety}" : "Odblokuj";
                kup.interactable = monety >= m.Nastepna.monety;
            }
        }

        void Kup()
        {
            var m = Wybrane;
            if (!m || !gra) return;
            int cena = m.Nastepna != null ? m.Nastepna.monety : 0;
            bool ok = gra.Kup(m, out var komunikat);
            OstatniKomunikat = komunikat;
            OdswiezMiejsca();
            Pokaz(m);
            if (ok) { gra.Odblokowano(m); PokazLotZakupu(m, cena); }
        }

        void WejdzDoOgrodu()
        {
            if (kamera) kamera.UstawOgrod();
            Pokaz(null);
            OdswiezPrzelacznik();
        }

        // Tryb zgodności: stara scena ogrodu (np. gdy mapa działa bez MapaGra).
        public void OtworzStaryOgrod()
        {
            if (SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/" + ScenaOgrodu + ".unity") < 0) return;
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
            canvas.sortingOrder = 40;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 2340);
            scaler.matchWidthOrHeight = 0.5f;
            if (!EventSystem.current && !FindAnyObjectByType<EventSystem>()) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var safe = bezpieczny = Prostokat("Bezpieczny obszar", root.transform);
            var sa = Screen.safeArea;
            safe.anchorMin = new Vector2(sa.xMin / Mathf.Max(1, Screen.width), sa.yMin / Mathf.Max(1, Screen.height));
            safe.anchorMax = new Vector2(sa.xMax / Mathf.Max(1, Screen.width), sa.yMax / Mathf.Max(1, Screen.height));
            safe.offsetMin = safe.offsetMax = Vector2.zero;

            // Nagłówek (tylko bez HUD ogrodu): stopień gracza.
            naglowek = Panel("Stopień", safe, new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(560, 104), Krem);
            naglowekTekst = Napis("Tekst", naglowek, $"Mój Ogródek · stopień {PoziomGracza}", 42, Braz, TextAnchor.MiddleCenter);

            // Przełącznik kadru: prawa krawędź, nad dolnym paskiem HUD ogrodu.
            przelacz = Przycisk("Przełącz kadr", safe, new Vector2(1, 0.5f), new Vector2(-24, 120), new Vector2(190, 110), "Mapa", out przelaczTekst);
            // Cel dotyku ≥ 48 dp także przy 16:9 (audyt proporcji 18.10: 110 px ≈ 42 dp), bez zmiany wyglądu.
            MapaStrefaDotyku.Dodaj((RectTransform)przelacz.transform);
            przelacz.onClick.AddListener(Przelacz);

            // Panel miejsca: pod górnymi kapsułami i dymkiem statusu HUD.
            panel = Panel("Informacja", safe, new Vector2(0.5f, 1), new Vector2(0, -430), new Vector2(980, 380), Krem);
            panelGrupa = panel.gameObject.AddComponent<CanvasGroup>();
            panelGrupa.alpha = 0f;
            panelGrupa.blocksRaycasts = panelGrupa.interactable = false;
            tytulPanelu = Napis("Nazwa", panel, "", 46, Braz, TextAnchor.UpperLeft);
            Ustaw(tytulPanelu.rectTransform, new Vector2(34, -24), new Vector2(-110, -84));
            stanPanelu = Napis("Stan", panel, "", 34, Braz, TextAnchor.UpperLeft);
            Ustaw(stanPanelu.rectTransform, new Vector2(34, -90), new Vector2(-34, -176));
            opisPanelu = Napis("Opis", panel, "", 30, new Color(0.45f, 0.34f, 0.26f), TextAnchor.UpperLeft);
            Ustaw(opisPanelu.rectTransform, new Vector2(34, -178), new Vector2(-34, -270));
            wejdz = Przycisk("Pokaż ogród", panel, new Vector2(1, 0), new Vector2(-24, 20), new Vector2(330, 80), "Pokaż ogród", out _);
            wejdz.GetComponent<RoundedGardenPanel>().color = new Color(0.86f, 0.95f, 0.76f, 1f);
            wejdz.onClick.AddListener(WejdzDoOgrodu);
            kup = Przycisk("Kup", panel, new Vector2(1, 0), new Vector2(-24, 20), new Vector2(330, 80), "Kup", out kupTekst);
            kup.GetComponent<RoundedGardenPanel>().color = new Color(1f, 0.87f, 0.45f, 1f);
            kup.onClick.AddListener(Kup);
            // Koralowe X na rogu panelu (jak R04): 104 px, częściowo poza panelem.
            zamknij = Przycisk("Zamknij", panel, new Vector2(1, 1), new Vector2(28, 28), new Vector2(104, 104), "×", out _);
            zamknij.onClick.AddListener(() => Pokaz(null));
            panel.gameObject.SetActive(false);
        }

        void AnimujPanel(float dt)
        {
            if (!panel || !panel.gameObject.activeSelf) return;
            panelPostep = Mathf.MoveTowards(panelPostep, panelOtwarty ? 1f : 0f, dt / (panelOtwarty ? 0.24f : 0.14f));
            float u = panelPostep - 1f;
            float odbicie = 1f + 2.70158f * u * u * u + 1.70158f * u * u;
            panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.9f, 1f, panelOtwarty ? odbicie : panelPostep);
            panelGrupa.alpha = Mathf.SmoothStep(0f, 1f, panelPostep);
            if (!panelOtwarty && panelPostep <= 0f) panel.gameObject.SetActive(false);
        }

        void ZbudujPreferencjeDotyku()
        {
            if (przyciskHaptyki || !gra || !gra.Ogrod || !gra.Dzwieki || !gra.Dzwieki.soundLabel) return;
            var audio = gra.Dzwieki;
            var layout = gra.Ogrod.GetComponent<GardenDrawerTouchLayout>();
            if (!layout || !layout.soundButton) return;
            przyciskHaptyki = Przycisk("Wibracje - ustawienie", layout.soundButton.parent,
                Vector2.one * 0.5f, Vector2.zero, new Vector2(212, 64), "", out var podpis);
            podpis.fontSize = 18;
            podpis.rectTransform.offsetMin = new Vector2(4, 2);
            podpis.rectTransform.offsetMax = new Vector2(-4, -2);
            podpis.text = "Wibracje: " + (audio.HapticsEnabled ? "włączone" : "wyłączone");
            audio.hapticsLabel = podpis;
            przyciskHaptyki.onClick.AddListener(audio.ToggleHaptics);
            var grafika = przyciskHaptyki.GetComponent<RoundedGardenPanel>();
            grafika.radius = 18; grafika.border = 2;
            layout.hapticsButton = (RectTransform)przyciskHaptyki.transform;
            var staryPodpis = audio.soundLabel.rectTransform;
            staryPodpis.anchorMin = Vector2.zero; staryPodpis.anchorMax = Vector2.one;
            staryPodpis.offsetMin = new Vector2(4, 2); staryPodpis.offsetMax = new Vector2(-4, -2);
            audio.soundLabel.fontSize = 18;
            layout.LayoutNow();
        }

        void ZbudujMonety()
        {
            if (!panel || monetyZakupu[0] != null) return;
            monetyCanvas = panel.GetComponentInParent<Canvas>();
            for (int i = 0; i < monetyZakupu.Length; i++)
            {
                var go = new GameObject("Moneta zakupu " + i, typeof(RectTransform), typeof(UnityEngine.UI.Image));
                go.transform.SetParent(monetyCanvas.transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = Vector2.one * 0.5f;
                rt.sizeDelta = new Vector2(48, 48);
                var obraz = go.GetComponent<UnityEngine.UI.Image>();
                obraz.raycastTarget = false;
                monetyZakupu[i] = new MonetaZakupu { rt = rt, obraz = obraz };
                go.SetActive(false);
            }
        }

        void PokazLotZakupu(MapaMiejsce m, int cena)
        {
            if (!m || cena <= 0 || !gra || !gra.Ogrod || !monetyCanvas) return;
            var g = gra.Ogrod;
            if (!g.coinSprite || !g.coinDestination) return;
            Camera hudCam = g.hud.renderMode == RenderMode.ScreenSpaceOverlay ? null : g.hud.worldCamera;
            Vector2 ekran = RectTransformUtility.WorldToScreenPoint(hudCam, g.coinDestination.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)monetyCanvas.transform, ekran,
                monetyCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : monetyCanvas.worldCamera, out var start);
            OstatniaPrezentowanaCena = cena;
            AktywneMonetyZakupu = monetyZakupu.Length;
            for (int i = 0; i < monetyZakupu.Length; i++)
            {
                var j = monetyZakupu[i];
                j.start = start; j.cel = m.tabliczka ? m.tabliczka.bounds.center : (Vector3)m.obszar.center;
                j.wiek = -i * 0.035f; j.aktywna = true;
                j.obraz.sprite = g.coinSprite; j.obraz.color = Color.clear;
                j.rt.anchoredPosition = start; j.rt.localScale = Vector3.one * 0.7f;
                j.rt.gameObject.SetActive(true);
            }
        }

        void AnimujMonety(float dt)
        {
            AktywneMonetyZakupu = 0;
            if (!gra || !gra.Ogrod || !monetyCanvas) return;
            foreach (var j in monetyZakupu)
            {
                if (j == null || !j.aktywna) continue;
                j.wiek += dt;
                if (j.wiek >= 0.68f) { j.aktywna = false; j.rt.gameObject.SetActive(false); continue; }
                AktywneMonetyZakupu++;
                if (j.wiek < 0f) continue;
                float u = j.wiek / 0.68f;
                float e = u * u * (3f - 2f * u);
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)monetyCanvas.transform,
                    gra.Ogrod.gardenCamera.WorldToScreenPoint(j.cel),
                    monetyCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : monetyCanvas.worldCamera, out var koniec);
                Vector2 ster = (j.start + koniec) * 0.5f + new Vector2(90, 150);
                j.rt.anchoredPosition = (1f - e) * (1f - e) * j.start + 2f * (1f - e) * e * ster + e * e * koniec;
                j.rt.localScale = Vector3.one * Mathf.Lerp(0.7f, 0.42f, e);
                j.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(u * Mathf.PI) * 28f);
                j.obraz.color = new Color(1, 1, 1, Mathf.Min(1f, (1f - u) * 8f));
            }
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
            // Overflow: wysoka czcionka (Baloo 2) nie znika w niskim polu jednowierszowym.
            t.verticalOverflow = VerticalWrapMode.Overflow;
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

        // Przezroczysty, większy obszar trafienia pod przyciskiem (raycast trafia dziecko → klik przycisku).
        public static RectTransform StrefaDotyku(RectTransform przycisk, Vector2 zapas)
        {
            var go = new GameObject("Strefa dotyku", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(przycisk, false);
            go.transform.SetAsFirstSibling();
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = -zapas;
            rt.offsetMax = zapas;
            var img = go.GetComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0f);
            img.raycastTarget = true;
            return rt;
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

        // Znak mapy z atlasu UI (Tools/Mapa/ui.py, rysunek w 3x). Atlas ma PPU 100 jak kanwa, a kropka i znak stoją
        // w świecie (SpriteRenderer), więc kopia wycinka dostaje PPU dawnej tekstury 48 px przeliczone na szerokość
        // wycinka: rozmiar w świecie zostaje 48/ppu48 j. (kropka 48/120 = 0,4 j., znak 48/160 = 0,3 j.).
        Sprite ZeZestawu(string nazwa, float ppu48)
        {
            var s = gra ? gra.Ui(nazwa) : null;
            if (!s || s.packed) return null;
            var kopia = Sprite.Create(s.texture, s.rect, new Vector2(0.5f, 0.5f), ppu48 * s.rect.width / 48f, 0, SpriteMeshType.FullRect);
            kopia.name = s.name;
            return kopia;
        }

        // Zapas bez zestawu UI (np. scena bez MapaGra): zielony znak odblokowania w kremowym kółku z brązowym konturem.
        static Sprite ZrobZnak()
        {
            const int n = 48;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            Vector2 c = new Vector2(n / 2f - 0.5f, n / 2f - 0.5f);
            float r = n / 2f - 1;
            Vector2 a = new Vector2(13, 24), b = new Vector2(21, 15), e = new Vector2(36, 33);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2(x, y);
                float d = Vector2.Distance(p, c);
                Color col = d > r - 3.5f ? (Color)Braz : new Color(0.98f, 0.95f, 0.87f);
                float dk = Mathf.Min(OdOdcinka(p, a, b), OdOdcinka(p, b, e));
                if (dk < 4.2f) col = Color.Lerp(new Color(0.36f, 0.62f, 0.2f), col, Mathf.Clamp01(dk - 3.2f));
                col.a = Mathf.Clamp01(r - d);
                px[y * n + x] = col;
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 160f);
        }

        static float OdOdcinka(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        // Zapas bez zestawu UI: złota kropka z brązowym konturem.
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
