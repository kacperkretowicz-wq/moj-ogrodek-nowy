using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Ustawienia Dźwięk/Wibracje poza starym arkuszem „Sklep z nasionami” (decyzja 19.10: główny sklep = stragan).
    // Samodzielny moduł: przycisk (koło zębate w okrągłej kapsule R04) wstawia się w podane miejsce, a okienko
    // otwiera się nad HUD. Przeniesienie przycisku w inne miejsce = inny rodzic/pozycja w Zbuduj().
    // Stan i zapis preferencji: GardenAudioFeedback (te same klucze PlayerPrefs co dotąd).
    public sealed class MapaUstawienia : MonoBehaviour
    {
        public Button Przycisk { get; private set; }
        public bool Otwarte => oslona && oslona.gameObject.activeSelf;
        public Button PrzyciskDzwieku { get; private set; }
        public Button PrzyciskWibracji { get; private set; }
        public Image Oslona { get; private set; }

        MapaGra gra;
        RectTransform okno, oslona;
        Canvas kanwaOkna;
        CanvasGroup grupa;
        MapaTloOkna tloOkna;
        Text napisDzwieku, napisWibracji;
        float postep;
        bool otwarte;

        static readonly Color Braz = new Color(0.36f, 0.24f, 0.18f, 1f);

        public void Zbuduj(MapaGra gra, RectTransform rodzicPrzycisku, Vector2 pozycja, Vector2 rozmiar, RectTransform warstwaOkna)
        {
            this.gra = gra;
            // Przycisk: okrągła kapsuła i koło zębate (jak plecak Koszyka obok).
            var go = new GameObject("Ustawienia", typeof(RectTransform), typeof(Image), typeof(Button), typeof(GardenButtonPress));
            go.transform.SetParent(rodzicPrzycisku, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pozycja;
            rt.sizeDelta = rozmiar;
            var tlo = go.GetComponent<Image>();
            tlo.sprite = gra.Ui("kapsula_okragla");
            tlo.preserveAspect = false;
            Przycisk = go.GetComponent<Button>();
            Przycisk.targetGraphic = tlo;
            Przycisk.onClick.AddListener(Przelacz);
            Obraz("Ikona", rt, gra.Ui("ikona_ustawienia"), Vector2.zero, rozmiar * 0.66f);
            MapaStrefaDotyku.Dodaj(rt);

            // Okienko: przyciemnienie (dotyk zamyka), arkusz R04, nagłówek-kafel, dwie pigułki stanu, koralowe X.
            oslona = new GameObject("Ustawienia · osłona", typeof(RectTransform), typeof(Image), typeof(Button)).transform as RectTransform;
            oslona.SetParent(warstwaOkna, false);
            oslona.anchorMin = Vector2.zero; oslona.anchorMax = Vector2.one;
            oslona.offsetMin = oslona.offsetMax = Vector2.zero;
            Oslona = oslona.GetComponent<Image>();
            Oslona.color = new Color(0.16f, 0.11f, 0.08f, 0.35f);
            oslona.GetComponent<Button>().transition = Selectable.Transition.None;
            oslona.GetComponent<Button>().onClick.AddListener(Zamknij);
            // Nad wszystkimi kanwami mapy (przycisk Mapa/Ogród, dymek), z własnym raycasterem.
            kanwaOkna = oslona.gameObject.AddComponent<Canvas>();
            kanwaOkna.overrideSorting = true;
            oslona.gameObject.AddComponent<GraphicRaycaster>();
            tloOkna = MapaTloOkna.Dodaj(Oslona, gra.kamera ? gra.kamera.GetComponent<Camera>() : null);

            okno = Obraz("Ustawienia · okno", oslona, gra.Ui("arkusz"), new Vector2(0, 40), new Vector2(420, 300)).rectTransform;
            okno.GetComponent<Image>().type = Image.Type.Sliced;
            okno.gameObject.AddComponent<MapaSkalaObramowania>().Ustaw(true);
            okno.GetComponent<Image>().raycastTarget = true;   // dotyk w okno nie zamyka
            grupa = okno.gameObject.AddComponent<CanvasGroup>();

            var naglowek = Obraz("Nagłówek", okno, gra.Ui("kafel"), new Vector2(0, 98), new Vector2(260, 64));
            naglowek.type = Image.Type.Sliced;
            naglowek.gameObject.AddComponent<MapaSkalaObramowania>().Ustaw(true);
            Napis("Tytuł", naglowek.rectTransform, "Ustawienia", 30);

            PrzyciskDzwieku = Pigulka("Dźwięk", okno, new Vector2(0, 14), out napisDzwieku);
            PrzyciskDzwieku.onClick.AddListener(() => { gra.Dzwieki?.ToggleSound(); Odswiez(); });
            PrzyciskWibracji = Pigulka("Wibracje", okno, new Vector2(0, -72), out napisWibracji);
            PrzyciskWibracji.onClick.AddListener(() => { gra.Dzwieki?.ToggleHaptics(); Odswiez(); });

            var x = Obraz("Zamknij", okno, gra.Ui("zamknij"), new Vector2(196, 136), new Vector2(72, 72));
            x.preserveAspect = true;
            var bx = x.gameObject.AddComponent<Button>();
            bx.targetGraphic = x;
            x.gameObject.AddComponent<GardenButtonPress>();
            bx.onClick.AddListener(Zamknij);
            MapaStrefaDotyku.Dodaj(x.rectTransform);

            oslona.gameObject.SetActive(false);
        }

        Button Pigulka(string nazwa, RectTransform rodzic, Vector2 pozycja, out Text napis)
        {
            var img = Obraz(nazwa, rodzic, gra.Ui("przycisk_zielony"), pozycja, new Vector2(320, 70));
            img.type = Image.Type.Sliced;
            img.gameObject.AddComponent<MapaSkalaObramowania>().Ustaw(false);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            img.gameObject.AddComponent<GardenButtonPress>();
            napis = Napis("Napis", img.rectTransform, nazwa, 26);
            napis.color = Color.white;
            var obwodka = napis.gameObject.AddComponent<Outline>();
            obwodka.effectColor = MapaWyglad.ObwodkaZielona;
            obwodka.effectDistance = new Vector2(1.5f, -1.5f);
            return b;
        }

        Image Obraz(string nazwa, RectTransform rodzic, Sprite s, Vector2 pozycja, Vector2 rozmiar)
        {
            var go = new GameObject(nazwa, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(rodzic, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pozycja;
            rt.sizeDelta = rozmiar;
            var img = go.GetComponent<Image>();
            img.sprite = s;
            img.raycastTarget = false;
            return img;
        }

        Text Napis(string nazwa, RectTransform rodzic, string tekst, int rozmiar)
        {
            var go = new GameObject(nazwa, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(rodzic, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(8, 2); rt.offsetMax = new Vector2(-8, -2);
            var t = go.GetComponent<Text>();
            t.font = gra.czcionka ? gra.czcionka : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = rozmiar;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Braz;
            t.verticalOverflow = VerticalWrapMode.Overflow;   // Baloo 2: niskie pole z Truncate nie rysuje wiersza
            t.raycastTarget = false;
            t.text = tekst;
            return t;
        }

        void Odswiez()
        {
            var a = gra ? gra.Dzwieki : null;
            bool dzwiek = !a || a.SoundEnabled, wibracje = !a || a.HapticsEnabled;
            Stan(PrzyciskDzwieku, napisDzwieku, "Dźwięk", dzwiek ? "włączony" : "wyłączony", dzwiek);
            Stan(PrzyciskWibracji, napisWibracji, "Wibracje", wibracje ? "włączone" : "wyłączone", wibracje);
        }

        void Stan(Button b, Text napis, string co, string stan, bool wl)
        {
            if (!b) return;
            // Wyłączone = kremowy kafel z brązowym napisem (stan do zmiany), nie szara pigułka „nieaktywny przycisk”.
            ((Image)b.targetGraphic).sprite = gra.Ui(wl ? "przycisk_zielony" : "kafel");
            napis.text = co + ": " + stan;
            napis.color = wl ? Color.white : Braz;
            if (napis.TryGetComponent(out Outline o)) o.enabled = wl;
        }

        public void Przelacz() { if (otwarte) Zamknij(); else Otworz(); }

        public void Otworz()
        {
            if (!oslona) return;
            otwarte = true;
            Odswiez();
            oslona.SetAsLastSibling();
            oslona.gameObject.SetActive(true);
            // Nad najwyżej sortowaną kanwą mapy w chwili otwarcia (nakładka albo kanwa kamery, ta sama warstwa).
            int najwyzej = 0;
            var korzen = kanwaOkna.transform.parent ? kanwaOkna.transform.parent.GetComponentInParent<Canvas>()?.rootCanvas : null;
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.isActiveAndEnabled && (!korzen || c.renderMode == korzen.renderMode)) najwyzej = Mathf.Max(najwyzej, c.sortingOrder);
            if (korzen) kanwaOkna.sortingLayerID = korzen.sortingLayerID;
            kanwaOkna.sortingOrder = najwyzej + 1;
            gra.Dzwieki?.Touch();
        }

        public void Zamknij()
        {
            otwarte = false;
        }

        void Update()
        {
            if (!oslona || !oslona.gameObject.activeSelf) return;
            // Pop jak panel miejsca: szybkie wejście z lekkim odbiciem, krótsze wyjście.
            postep = Mathf.MoveTowards(postep, otwarte ? 1f : 0f, Time.unscaledDeltaTime / (otwarte ? 0.24f : 0.14f));
            float u = postep - 1f;
            float odbicie = 1f + 2.70158f * u * u * u + 1.70158f * u * u;
            okno.localScale = Vector3.one * Mathf.LerpUnclamped(0.9f, 1f, otwarte ? odbicie : postep);
            grupa.alpha = Mathf.SmoothStep(0f, 1f, postep);
            if (tloOkna) tloOkna.Postep = postep;
            if (!otwarte && postep <= 0f) oslona.gameObject.SetActive(false);
        }
    }
}
