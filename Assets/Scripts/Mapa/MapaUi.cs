using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Cegiełki banerów i okien (A1, B1, C, D1/D2): węzeł, obraz z atlasu, napis, pigułka z napisem, pasek.
    // Kształty i kolory wyłącznie z atlasu UI (Tools/Mapa/ui.py); kolor sprawy nadaje Image.color.
    public static class MapaUi
    {
        public static RectTransform Wezel(string nazwa, Transform rodzic)
        {
            var go = new GameObject(nazwa, typeof(RectTransform));
            if (rodzic) go.layer = rodzic.gameObject.layer;
            go.transform.SetParent(rodzic, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Miejsce(RectTransform rt, Vector2 kotwica, Vector2 pivot, Vector2 pozycja, Vector2 rozmiar)
        {
            rt.anchorMin = rt.anchorMax = kotwica;
            rt.pivot = pivot;
            rt.anchoredPosition = pozycja;
            rt.sizeDelta = rozmiar;
            return rt;
        }

        public static RectTransform Wypelnij(RectTransform rt, float lewo = 0f, float dol = 0f, float prawo = 0f, float gora = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(lewo, dol);
            rt.offsetMax = new Vector2(-prawo, -gora);
            return rt;
        }

        // Obraz: 9-slice (gdy sprite ma obramowanie) albo z zachowaniem proporcji.
        public static Image Obraz(string nazwa, Transform rodzic, Sprite s, Color kolor, bool staleNarozniki = true)
        {
            var img = Wezel(nazwa, rodzic).gameObject.AddComponent<Image>();
            img.sprite = s;
            img.color = kolor;
            img.raycastTarget = false;
            if (s && s.border.sqrMagnitude > 0f)
            {
                img.type = Image.Type.Sliced;
                img.gameObject.AddComponent<MapaSkalaObramowania>().Ustaw(staleNarozniki);
            }
            else img.preserveAspect = true;
            return img;
        }

        public static Text Napis(string nazwa, Transform rodzic, Font czcionka, int rozmiar, Color kolor, TextAnchor wyrownanie = TextAnchor.MiddleLeft)
        {
            var t = Wezel(nazwa, rodzic).gameObject.AddComponent<Text>();
            t.font = czcionka ? czcionka : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = rozmiar;
            t.color = kolor;
            t.alignment = wyrownanie;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;   // Baloo 2: niskie pole z Truncate nie rysuje wiersza
            t.raycastTarget = false;
            return t;
        }

        // Jednowierszowy napis mieszczący się w szerokości: zmniejsza czcionkę (najwyżej do min), bez wielokropka.
        public static void Zmiesc(Text t, string tekst, int rozmiar, int min, float szerokosc)
        {
            if (!t) return;
            t.text = tekst;
            t.fontSize = rozmiar;
            while (t.fontSize > min && t.preferredWidth > szerokosc) t.fontSize--;
        }

        // Pigułka z napisem (chip): tło w kolorze sprawy z konturem, opcjonalna ikona po lewej.
        public static Image Chip(string nazwa, Transform rodzic, MapaGra gra, Font czcionka, int rozmiar, Color tlo, Color napis, out Text tekst, Sprite ikona = null)
        {
            var img = Obraz(nazwa, rodzic, gra.Ui("chip"), tlo, false);
            var rt = img.rectTransform;
            if (ikona)
            {
                var ik = Obraz("Ikona", rt, ikona, Color.white);
                ik.rectTransform.anchorMin = new Vector2(0f, 0.5f); ik.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                ik.rectTransform.pivot = new Vector2(0f, 0.5f);
                ik.rectTransform.anchoredPosition = new Vector2(4f, 0f);
            }
            tekst = Napis("Napis", rt, czcionka, rozmiar, napis, TextAnchor.MiddleCenter);
            Wypelnij(tekst.rectTransform, ikona ? 4f : 0f, 0f, 0f, 1f);
            return img;
        }

        // Szerokość pigułki pod napis (z miejscem na ikonę).
        public static void DopasujChip(Image chip, Text tekst, float wysokosc, bool ikona)
        {
            if (!chip || !tekst) return;
            float w = tekst.preferredWidth + wysokosc * (ikona ? 1.35f : 0.9f);
            var rt = chip.rectTransform;
            if (Mathf.Abs(rt.sizeDelta.x - w) > 0.5f || Mathf.Abs(rt.sizeDelta.y - wysokosc) > 0.5f) rt.sizeDelta = new Vector2(w, wysokosc);
            var ik = rt.Find("Ikona") as RectTransform;
            if (ik) ik.sizeDelta = new Vector2(wysokosc - 8f, wysokosc - 8f);
            if (ikona) tekst.rectTransform.offsetMin = new Vector2(wysokosc * 0.55f, tekst.rectTransform.offsetMin.y);
        }
    }

    // Pasek postępu: kremowy tor z konturem i pigułka wypełnienia w kolorze sprawy (9-slice, nie Filled —
    // zaokrąglone końce zostają okrągłe). Wartość zmienia tylko kotwicę wypełnienia, gdy się różni.
    public sealed class MapaPasek
    {
        public RectTransform Korzen { get; }
        public float Wartosc { get; private set; } = -1f;
        readonly Image wypelnienie;
        const float Wciecie = 2.5f;

        public MapaPasek(string nazwa, Transform rodzic, MapaGra gra, Color kolor)
        {
            var tor = MapaUi.Obraz(nazwa, rodzic, gra.Ui("pasek_tor"), Color.white, false);
            Korzen = tor.rectTransform;
            wypelnienie = MapaUi.Obraz("Wypełnienie", Korzen, gra.Ui("pasek"), kolor, false);
            Ustaw(0f);
        }

        public Color Kolor { get => wypelnienie.color; set { if (wypelnienie.color != value) wypelnienie.color = value; } }

        public void Ustaw(float wartosc)
        {
            wartosc = Mathf.Clamp01(wartosc);
            if (Mathf.Abs(wartosc - Wartosc) < 0.002f) return;
            Wartosc = wartosc;
            var rt = wypelnienie.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(wartosc, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.offsetMin = new Vector2(Wciecie, Wciecie);
            // Krótkie wypełnienie nie węższe niż wysokie (pigułka 9-slice nie zapada się w romb).
            var r = Korzen.rect;
            float min = r.height - 2f * Wciecie, w = wartosc * r.width - 2f * Wciecie;
            rt.offsetMax = new Vector2(-Wciecie + (r.width > 0f && w < min ? min - w : 0f), -Wciecie);
            wypelnienie.enabled = wartosc > 0.001f;
        }
    }
}
