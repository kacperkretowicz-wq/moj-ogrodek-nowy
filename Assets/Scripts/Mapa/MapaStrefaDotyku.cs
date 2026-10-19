using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Przezroczysta „Strefa dotyku” przycisku HUD, która na każdym ekranie ma co najmniej 48 dp
    // w osi, w której sam przycisk jest mniejszy (wąskie telefony 720 px: pigułki i dok ~43 dp,
    // etykieta Kroniki ~29 dp). Wygląd przycisku się nie zmienia. dp liczymy zachowawczo jak na
    // ekranie szerokim na 360 dp (najwęższe typowe telefony), więc strefa nigdy nie jest za mała.
    [RequireComponent(typeof(RectTransform))]
    public sealed class MapaStrefaDotyku : MonoBehaviour
    {
        public const float MinDp = 48f, SzerokoscDp = 360f, MaksZapas = 32f;

        RectTransform strefa, przycisk;
        Canvas kanwa;

        public static MapaStrefaDotyku Dodaj(RectTransform przycisk)
        {
            if (!przycisk || przycisk.Find("Strefa dotyku")) return null;
            var rt = MapaRoot.StrefaDotyku(przycisk, Vector2.zero);
            rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;   // grupy układu w przycisku jej nie ustawiają
            var s = rt.gameObject.AddComponent<MapaStrefaDotyku>();
            s.Odswiez();
            return s;
        }

        void OnEnable() => Odswiez();

        // Liczone co klatkę (skala kanwy zmienia się po CanvasScaler, a ekran/safe area w trakcie gry);
        // przypisanie tylko przy zmianie, więc bez przebudowy kanwy w każdej klatce.
        void LateUpdate() => Odswiez();

        // Rozmiar obrazu, na który rysuje kanwa (ekran albo tekstura kamery) — nie zawsze Screen.
        Vector2 Piksele()
        {
            if (!kanwa) kanwa = GetComponentInParent<Canvas>();
            var r = kanwa ? kanwa.rootCanvas.pixelRect : new Rect(0, 0, Screen.width, Screen.height);
            return r.width > 0 ? r.size : new Vector2(Screen.width, Screen.height);
        }

        public void Odswiez()
        {
            strefa = (RectTransform)transform;
            przycisk = strefa.parent as RectTransform;
            if (!przycisk) return;
            var px = Piksele();
            float skala = kanwa ? kanwa.rootCanvas.scaleFactor : 1f;
            if (skala <= 0f) return;
            float pxNaDp = Mathf.Min(px.x, px.y) / SzerokoscDp;
            // w jednostkach kanwy; +6% zapasu na skalę animacji (pop dymka) i zaokrąglenia pikseli
            float wymagane = MinDp * 1.06f * pxNaDp / skala;
            Vector3 s = przycisk.lossyScale, k = kanwa ? kanwa.rootCanvas.transform.lossyScale : Vector3.one;
            Vector2 lokalnaSkala = new Vector2(k.x > 0 ? Mathf.Abs(s.x / k.x) : 1f, k.y > 0 ? Mathf.Abs(s.y / k.y) : 1f);
            var r = przycisk.rect;
            Vector2 zapas = new Vector2(
                Mathf.Clamp((wymagane / Mathf.Max(0.01f, lokalnaSkala.x) - r.width) * 0.5f, 0f, MaksZapas),
                Mathf.Clamp((wymagane / Mathf.Max(0.01f, lokalnaSkala.y) - r.height) * 0.5f, 0f, MaksZapas));
            // Strefa nie wychodzi poza bezpieczny obszar (np. dok przy dolnej krawędzi rośnie w górę).
            Vector2 min = r.min - zapas, max = r.max + zapas;
            if (Granica(out var bMin, out var bMax))
            {
                if (min.x < bMin.x) { max.x = Mathf.Min(bMax.x, max.x + bMin.x - min.x); min.x = bMin.x; }
                if (max.x > bMax.x) { min.x = Mathf.Max(bMin.x, min.x - (max.x - bMax.x)); max.x = bMax.x; }
                if (min.y < bMin.y) { max.y = Mathf.Min(bMax.y, max.y + bMin.y - min.y); min.y = bMin.y; }
                if (max.y > bMax.y) { min.y = Mathf.Max(bMin.y, min.y - (max.y - bMax.y)); max.y = bMax.y; }
            }
            Vector2 offMin = min - r.min, offMax = max - r.max;
            if ((strefa.offsetMin - offMin).sqrMagnitude > 0.01f || (strefa.offsetMax - offMax).sqrMagnitude > 0.01f)
            {
                strefa.offsetMin = offMin;
                strefa.offsetMax = offMax;
            }
        }

        // Prostokąt „Safe Area” (albo całej kanwy) w układzie przycisku.
        bool Granica(out Vector2 min, out Vector2 max)
        {
            min = max = Vector2.zero;
            if (!granica)
            {
                for (var t = przycisk.parent; t; t = t.parent)
                    if (t.name == "Safe Area" || t.name == "Bezpieczny obszar") { granica = t as RectTransform; break; }
                if (!granica && kanwa) granica = kanwa.rootCanvas.transform as RectTransform;
            }
            if (!granica) return false;
            granica.GetWorldCorners(rogi);
            Vector2 a = przycisk.InverseTransformPoint(rogi[0]), b = przycisk.InverseTransformPoint(rogi[2]);
            min = Vector2.Min(a, b); max = Vector2.Max(a, b);
            return max.x > min.x && max.y > min.y;
        }

        RectTransform granica;
        readonly Vector3[] rogi = new Vector3[4];
    }
}
