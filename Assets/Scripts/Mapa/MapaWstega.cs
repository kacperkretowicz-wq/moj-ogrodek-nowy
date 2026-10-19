using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // C (decyzja właściciela 19.10): nagłówek okna jako wstęga Kroniki z liśćmi (oryginał z Inbox, jak R01).
    // Środek wstęgi w jasnym odcieniu sprawy okna, końce w jej kolorze, tytuł Baloo 2 ExtraBold z ikoną sprawy.
    // Zastępuje dawny kafel nagłówka w miejscu (ten sam obiekt i napis, który gra może dalej zmieniać).
    // GardenDrawerTouchLayout przy zmianie rozmiaru arkusza ustawia nagłówkom wysokość 60: wstęga przyjmuje
    // wtedy nową szerokość i wraca do swoich proporcji (po nim, kolejność 2001).
    [DisallowMultipleComponent, DefaultExecutionOrder(2001)]
    public sealed class MapaWstega : MonoBehaviour
    {
        // Proporcje sprite'a wstegi (608x186) i jej pasa na napis (środek, lekko nad połową wysokości).
        const float Proporcja = 608f / 186f, PasSzer = 0.6f, PasWys = 0.34f, PasY = 0.07f;

        public Text Tytul { get; private set; }
        public MapaSprawa? Sprawa { get; private set; }
        Image ikona;
        RectTransform rt;
        string ostatni;
        float szerokosc;
        Vector2 rozmiar;

        public static MapaWstega Zamien(MapaGra gra, Image naglowek, MapaSprawa? sprawa, string nazwaIkony, float szerokosc)
        {
            if (!naglowek || !gra.Ui("wstega")) return null;
            var w = naglowek.TryGetComponent(out MapaWstega jest) ? jest : naglowek.gameObject.AddComponent<MapaWstega>();
            w.Ustaw(gra, naglowek, sprawa, nazwaIkony, szerokosc);
            return w;
        }

        void Ustaw(MapaGra gra, Image naglowek, MapaSprawa? sprawa, string nazwaIkony, float szer)
        {
            Sprawa = sprawa;
            rt = naglowek.rectTransform;
            szerokosc = szer;
            if (naglowek.TryGetComponent(out MapaSkalaObramowania skala)) skala.enabled = false;
            naglowek.sprite = gra.Ui("wstega");
            naglowek.type = Image.Type.Simple;
            naglowek.preserveAspect = false;
            naglowek.pixelsPerUnitMultiplier = 1f;
            naglowek.color = sprawa.HasValue ? Color.Lerp(Color.white, MapaPaleta.Jasny(sprawa.Value), 0.85f) : MapaPaleta.Papier;
            rozmiar = rt.sizeDelta = new Vector2(szer, szer / Proporcja);

            var konce = rt.Find("Końce wstęgi") as RectTransform;
            if (!konce)
            {
                var img = MapaUi.Obraz("Końce wstęgi", rt, gra.Ui("wstega_konce"), Color.white);
                img.preserveAspect = false;
                konce = MapaUi.Wypelnij(img.rectTransform);
                konce.SetAsFirstSibling();
            }
            konce.GetComponent<Image>().color = sprawa.HasValue ? MapaPaleta.Glowny(sprawa.Value) : new Color(0.85f, 0.77f, 0.63f);

            foreach (Transform c in rt)
                if (c.TryGetComponent(out Text t)) { Tytul = t; break; }
            if (Tytul)
            {
                Tytul.font = MapaCzcionki.Tytul(gra);
                Tytul.color = MapaPaleta.Tekst;
                Tytul.alignment = TextAnchor.MiddleCenter;
                Tytul.horizontalOverflow = HorizontalWrapMode.Overflow;
                Tytul.verticalOverflow = VerticalWrapMode.Overflow;
                if (Tytul.TryGetComponent(out Outline o)) o.enabled = false;
                var trt = Tytul.rectTransform;
                trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0.5f, 0.5f);
                // Jedna nazwa okna z plonami i nasionami: „Spiżarnia” jak w doku (dawniej „Koszyk ogrodu”).
                if (Tytul.text == "Koszyk ogrodu") Tytul.text = "Spiżarnia";
            }
            var s = string.IsNullOrEmpty(nazwaIkony) ? null : gra.Ui(nazwaIkony);
            if (s && !ikona)
            {
                ikona = MapaUi.Obraz("Ikona wstęgi", rt, s, Color.white);
                ikona.rectTransform.anchorMin = ikona.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            }
            ostatni = null;
            Uloz();
        }

        void LateUpdate()
        {
            if (!rt) return;
            if (rt.sizeDelta != rozmiar)
            {
                szerokosc = rt.sizeDelta.x;
                rozmiar = rt.sizeDelta = new Vector2(szerokosc, szerokosc / Proporcja);
                Uloz();
            }
            else if (Tytul && !ReferenceEquals(Tytul.text, ostatni)) Uloz();
        }

        // Tytuł (i ikona przed nim) na środku pasa wstęgi; za długi tytuł dostaje mniejszą czcionkę.
        void Uloz()
        {
            if (!Tytul || !rt) return;
            if (Tytul.text == "Koszyk ogrodu") Tytul.text = "Spiżarnia";
            ostatni = Tytul.text;
            float wys = szerokosc / Proporcja, bok = wys * PasWys * 0.95f, odstep = ikona ? bok + 6f : 0f;
            Tytul.rectTransform.sizeDelta = new Vector2(szerokosc * PasSzer - odstep, wys * PasWys);
            int czcionka = Mathf.RoundToInt(Mathf.Min(30f, wys * PasWys * 0.78f));
            MapaUi.Zmiesc(Tytul, Tytul.text, czcionka, 18, szerokosc * PasSzer - odstep);
            float w = Mathf.Min(Tytul.preferredWidth, szerokosc * PasSzer - odstep);
            float y = wys * PasY;
            Tytul.rectTransform.anchoredPosition = new Vector2(odstep * 0.5f, y);
            if (ikona)
            {
                ikona.rectTransform.sizeDelta = new Vector2(bok, bok);
                ikona.rectTransform.anchoredPosition = new Vector2(-w * 0.5f - 6f - bok * 0.5f + odstep * 0.5f, y);
            }
        }
    }
}
