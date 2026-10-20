using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Jedna żółta wskazówka samouczka ze strzałką do celu (przegląd zrzutów 19.10): miodowa pigułka z ciemnym
    // napisem zamiast złotego przycisku (nie udaje przycisku), strzałka zawsze w stronę wskazanego przycisku —
    // w dół, gdy etykieta stoi nad celem, w górę, gdy MapaGra postawiła ją pod nim (pivot u góry) — i nad jego
    // środkiem także wtedy, gdy etykieta jest dosunięta do brzegu ekranu (np. plecak na końcu paska).
    [DefaultExecutionOrder(2001)]
    public sealed class MapaWskazowka : MonoBehaviour
    {
        MapaGra gra;
        RectTransform etykieta, strzalka, ostatniCel;
        Camera kamCelu, kamEtykiety;
        readonly Vector3[] rogi = new Vector3[4];
        float gora = -1f;

        public static void Zastosuj(MapaGra gra, RectTransform wskaznik)
        {
            if (!wskaznik || !gra.Ui("chip")) return;
            var tlo = wskaznik.GetComponent<Image>();
            if (tlo)
            {
                tlo.sprite = gra.Ui("chip");
                tlo.type = Image.Type.Sliced;
                tlo.color = MapaPaleta.Wskazowka;
                tlo.pixelsPerUnitMultiplier = 1f;
                if (!tlo.TryGetComponent(out MapaSkalaObramowania s)) s = tlo.gameObject.AddComponent<MapaSkalaObramowania>();
                s.Ustaw(false);
                if (tlo is RoundedGardenPanel panel) panel.border = 0;
            }
            foreach (var t in wskaznik.GetComponentsInChildren<Text>(true))
            {
                t.color = MapaPaleta.WskazowkaTekst;
                t.font = MapaCzcionki.Tytul(gra) ? MapaCzcionki.Tytul(gra) : t.font;
                if (t.TryGetComponent(out Outline o)) o.enabled = false;
            }
            var w = wskaznik.TryGetComponent(out MapaWskazowka jest) ? jest : wskaznik.gameObject.AddComponent<MapaWskazowka>();
            w.gra = gra;
            w.etykieta = wskaznik;
            if (!w.strzalka)
            {
                var img = MapaUi.Obraz("Strzałka", wskaznik, gra.Ui("strzalka"), MapaPaleta.Wskazowka);
                w.strzalka = img.rectTransform;
                w.strzalka.sizeDelta = new Vector2(52f, 36f);   // etykieta 300×74 na kanwie 1080
            }
            w.gora = -1f;
            w.LateUpdate();
        }

        void LateUpdate()
        {
            if (!etykieta || !strzalka) return;
            float p = etykieta.pivot.y;
            if (p != gora) Strona(p);
            var cel = gra ? gra.CelWskaznikaUi : null;
            if (!cel) return;
            if (cel != ostatniCel)
            {
                ostatniCel = cel;
                kamCelu = Kamera(cel);
                kamEtykiety = Kamera(etykieta);
            }
            cel.GetWorldCorners(rogi);
            var srodek = RectTransformUtility.WorldToScreenPoint(kamCelu, (rogi[0] + rogi[2]) * 0.5f);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(etykieta, srodek, kamEtykiety, out var lok)) return;
            float szer = etykieta.rect.width, pol = Mathf.Max(0f, szer * 0.5f - 34f);
            float x = Mathf.Clamp(lok.x + szer * (etykieta.pivot.x - 0.5f), -pol, pol);
            if (Mathf.Abs(strzalka.anchoredPosition.x - x) > 0.5f) strzalka.anchoredPosition = new Vector2(x, strzalka.anchoredPosition.y);
        }

        static Camera Kamera(Component c)
        {
            var k = c.GetComponentInParent<Canvas>();
            return k && k.renderMode != RenderMode.ScreenSpaceOverlay ? k.worldCamera : null;
        }

        void Strona(float p)
        {
            gora = p;
            bool wGore = p > 0.5f;   // etykieta pod celem: strzałka u góry, czubkiem w górę
            strzalka.anchorMin = strzalka.anchorMax = new Vector2(0.5f, wGore ? 1f : 0f);
            strzalka.pivot = new Vector2(0.5f, 1f);
            // Otwarta podstawa strzałki zachodzi 6 px na etykietę i przykrywa jej kontur (ogonek dymka); obrót wokół pivotu.
            strzalka.anchoredPosition = new Vector2(strzalka.anchoredPosition.x, wGore ? -6f : 6f);
            strzalka.localRotation = Quaternion.Euler(0f, 0f, wGore ? 180f : 0f);
        }
    }
}
