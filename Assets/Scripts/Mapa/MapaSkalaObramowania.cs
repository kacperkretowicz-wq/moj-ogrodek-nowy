using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Skala obramowania sprite'a 9-slice zależna od prostokąta. Działa w Edytorze i w grze.
    // Pigułka (domyślnie): obramowanie rośnie z wysokością (zaokrąglenia jak w oryginale niezależnie od
    // rozmiaru przycisku), ale powyżej MaksWysokosc już nie — wysokie kafle nie dostają grubych ram.
    // Stałe narożniki (kafel, arkusz, karta): rozmiar wzorca, zmniejszony tylko wtedy, gdy narożniki nie
    // mieszczą się w prostokącie.
    [ExecuteAlways]
    [RequireComponent(typeof(Image))]
    public sealed class MapaSkalaObramowania : MonoBehaviour
    {
        public const float MaksWysokosc = 180f;
        public bool stale;
        Image img;
        Vector2 rozmiar = -Vector2.one;

        public void Ustaw(bool staleNarozniki)
        {
            stale = staleNarozniki;
            rozmiar = -Vector2.one;
            Dopasuj();
        }

        void OnEnable() { img = GetComponent<Image>(); rozmiar = -Vector2.one; Dopasuj(); }
        void OnRectTransformDimensionsChange() => Dopasuj();

        void Dopasuj()
        {
            if (!img) img = GetComponent<Image>();
            if (!img || !img.sprite) return;
            var r = ((RectTransform)transform).rect.size;
            if (Mathf.Min(r.x, r.y) <= 1f || r == rozmiar) return;
            rozmiar = r;
            if (stale)
            {
                var b = img.sprite.border;
                float brzeg = Mathf.Max(b.x + b.z, b.y + b.w);
                img.pixelsPerUnitMultiplier = Mathf.Max(1f, brzeg / (0.9f * Mathf.Min(r.x, r.y)));
            }
            else img.pixelsPerUnitMultiplier = img.sprite.rect.height / Mathf.Min(r.y, MaksWysokosc);
        }
    }
}
