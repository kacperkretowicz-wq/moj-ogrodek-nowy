using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Małe okienko R04 (arkusz, nagłówek-kafel, opis, jedna zielona pigułka, koralowe X) nad całym HUD —
    // dla wejść, które nie mają jeszcze własnego ekranu (np. Urządź przed T26), zamiast martwego przycisku.
    public sealed class MapaOknoInfo : MonoBehaviour
    {
        public bool Otwarte => oslona && oslona.gameObject.activeSelf;
        public Button PrzyciskAkcji { get; private set; }
        public Image Oslona { get; private set; }

        MapaGra gra;
        RectTransform okno, oslona;
        CanvasGroup grupa;
        Canvas kanwaOkna;
        MapaTloOkna tloOkna;
        System.Action akcja;
        float postep;
        bool otwarte;

        static readonly Color Braz = new Color(0.36f, 0.24f, 0.18f, 1f);

        public void Zbuduj(MapaGra gra, RectTransform warstwa, string tytul, string opis, string napisAkcji, System.Action akcja)
        {
            this.gra = gra;
            this.akcja = akcja;
            oslona = new GameObject("Okno · " + tytul, typeof(RectTransform), typeof(Image), typeof(Button)).transform as RectTransform;
            oslona.SetParent(warstwa, false);
            oslona.anchorMin = Vector2.zero; oslona.anchorMax = Vector2.one;
            oslona.offsetMin = oslona.offsetMax = Vector2.zero;
            Oslona = oslona.GetComponent<Image>();
            Oslona.color = new Color(0.16f, 0.11f, 0.08f, 0.35f);
            oslona.GetComponent<Button>().transition = Selectable.Transition.None;
            oslona.GetComponent<Button>().onClick.AddListener(Zamknij);
            kanwaOkna = oslona.gameObject.AddComponent<Canvas>();
            kanwaOkna.overrideSorting = true;
            oslona.gameObject.AddComponent<GraphicRaycaster>();
            // Pod oknem ciepło przyciemniony i lekko rozmyty ogród (C), dotyk w osłonę dalej zamyka.
            tloOkna = MapaTloOkna.Dodaj(Oslona, gra.kamera ? gra.kamera.GetComponent<Camera>() : null);

            okno = Obraz("Okno", oslona, gra.Ui("arkusz"), new Vector2(0, 40), new Vector2(440, 340));
            var tlo = okno.GetComponent<Image>();
            tlo.type = Image.Type.Sliced; tlo.raycastTarget = true;
            okno.gameObject.AddComponent<MapaSkalaObramowania>().Ustaw(true);
            grupa = okno.gameObject.AddComponent<CanvasGroup>();

            var naglowek = Obraz("Nagłówek", okno, gra.Ui("kafel"), new Vector2(0, 118), new Vector2(280, 64));
            naglowek.GetComponent<Image>().type = Image.Type.Sliced;
            naglowek.gameObject.AddComponent<MapaSkalaObramowania>().Ustaw(true);
            Napis(naglowek, tytul, 30, Braz);
            var tekst = new GameObject("Opis", typeof(RectTransform)).transform as RectTransform;
            tekst.SetParent(okno, false);
            tekst.anchorMin = tekst.anchorMax = tekst.pivot = new Vector2(0.5f, 0.5f);
            tekst.anchoredPosition = new Vector2(0, 24); tekst.sizeDelta = new Vector2(380, 110);
            var opisTekst = Napis(tekst, opis, 21, Braz);
            opisTekst.alignment = TextAnchor.MiddleCenter;
            MapaCzcionki.JakoOpis(gra, opisTekst);

            var p = Obraz("Akcja", okno, gra.Ui("przycisk_zielony"), new Vector2(0, -98), new Vector2(320, 70));
            p.GetComponent<Image>().type = Image.Type.Sliced;
            p.gameObject.AddComponent<MapaSkalaObramowania>().Ustaw(false);
            PrzyciskAkcji = p.gameObject.AddComponent<Button>();
            PrzyciskAkcji.targetGraphic = p.GetComponent<Image>();
            p.gameObject.AddComponent<GardenButtonPress>();
            var n = Napis(p, napisAkcji, 26, Color.white);
            var o = n.gameObject.AddComponent<Outline>();
            o.effectColor = MapaWyglad.ObwodkaZielona; o.effectDistance = new Vector2(1.5f, -1.5f);
            PrzyciskAkcji.onClick.AddListener(() => { Zamknij(); this.akcja?.Invoke(); });

            var x = Obraz("Zamknij", okno, gra.Ui("zamknij"), new Vector2(206, 156), new Vector2(72, 72));
            x.GetComponent<Image>().preserveAspect = true;
            var bx = x.gameObject.AddComponent<Button>();
            bx.targetGraphic = x.GetComponent<Image>();
            x.gameObject.AddComponent<GardenButtonPress>();
            bx.onClick.AddListener(Zamknij);
            MapaStrefaDotyku.Dodaj(x);
            oslona.gameObject.SetActive(false);
        }

        RectTransform Obraz(string nazwa, RectTransform rodzic, Sprite s, Vector2 pozycja, Vector2 rozmiar)
        {
            var go = new GameObject(nazwa, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(rodzic, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pozycja; rt.sizeDelta = rozmiar;
            var img = go.GetComponent<Image>();
            img.sprite = s; img.raycastTarget = false;
            return rt;
        }

        Text Napis(RectTransform rodzic, string tekst, int rozmiar, Color kolor)
        {
            var go = new GameObject("Napis", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(rodzic, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(8, 2); rt.offsetMax = new Vector2(-8, -2);
            var t = go.GetComponent<Text>();
            t.font = gra.czcionka ? gra.czcionka : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = rozmiar; t.alignment = TextAnchor.MiddleCenter; t.color = kolor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;   // Baloo 2: niskie pole z Truncate nie rysuje wiersza
            t.raycastTarget = false; t.text = tekst;
            return t;
        }

        public void Otworz()
        {
            if (!oslona) return;
            otwarte = true;
            oslona.SetAsLastSibling();
            oslona.gameObject.SetActive(true);
            int najwyzej = 0;
            var korzen = oslona.parent ? oslona.parent.GetComponentInParent<Canvas>() : null;
            if (korzen) korzen = korzen.rootCanvas;
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.isActiveAndEnabled && (!korzen || c.renderMode == korzen.renderMode)) najwyzej = Mathf.Max(najwyzej, c.sortingOrder);
            if (korzen) kanwaOkna.sortingLayerID = korzen.sortingLayerID;
            kanwaOkna.sortingOrder = najwyzej + 1;
            gra.Dzwieki?.Touch();
        }

        public void Zamknij() => otwarte = false;

        void Update()
        {
            if (!oslona || !oslona.gameObject.activeSelf) return;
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
