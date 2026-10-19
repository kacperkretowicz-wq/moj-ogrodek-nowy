using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // C (decyzja właściciela 19.10): pod każdym oknem ten sam ciepły, przyciemniony i lekko rozmyty ogród.
    // Przy otwarciu okna kamera mapy rysuje jeden mały kadr (1/6 ekranu, bez HUD) do tekstury; powiększony
    // filtrem dwuliniowym daje miękkie rozmycie bez shadera i bez pracy w kolejnych klatkach. Na nim ciepłe
    // przyciemnienie (MapaPaleta.Przyciemnienie). Własny obraz osłony zostaje przezroczysty, ale dalej łapie dotyk
    // (dotknięcie poza oknem zamyka je jak dotąd). Postęp 0..1 ustawia okno (animacja), a bez okna — sama osłona.
    [DisallowMultipleComponent]
    public sealed class MapaTloOkna : MonoBehaviour
    {
        const int Podzial = 6;
        static readonly Color Cieply = new Color(1f, 0.95f, 0.87f, 1f);

        public bool Rozmyte => obraz && obraz.texture;
        public float Postep { get => postep; set { postep = Mathf.Clamp01(value); sterowane = true; Odswiez(); } }

        Camera kamera;
        RawImage obraz;
        Image przyciemnienie;
        RenderTexture rt;
        readonly Vector3[] rogi = new Vector3[4];
        float postep;
        bool sterowane;

        public static MapaTloOkna Dodaj(Graphic oslona, Camera kamera)
        {
            if (!oslona) return null;
            var t = oslona.TryGetComponent(out MapaTloOkna jest) ? jest : oslona.gameObject.AddComponent<MapaTloOkna>();
            t.kamera = kamera;
            var c = oslona.color; c.a = 0f; oslona.color = c;   // osłona tylko łapie dotyk
            if (!t.obraz)
            {
                t.obraz = MapaUi.Wezel("Rozmyty ogród", oslona.transform).gameObject.AddComponent<RawImage>();
                MapaUi.Wypelnij(t.obraz.rectTransform);
                t.obraz.raycastTarget = false;
                t.obraz.rectTransform.SetAsFirstSibling();
                t.przyciemnienie = MapaUi.Wezel("Przyciemnienie", oslona.transform).gameObject.AddComponent<Image>();
                MapaUi.Wypelnij(t.przyciemnienie.rectTransform);
                t.przyciemnienie.raycastTarget = false;
                t.przyciemnienie.rectTransform.SetSiblingIndex(1);
            }
            if (t.isActiveAndEnabled) t.Zdjecie();
            t.Odswiez();
            return t;
        }

        void OnEnable()
        {
            if (!obraz) return;
            if (!sterowane) postep = 0f;
            Zdjecie();
            Odswiez();
        }

        void OnDisable() => Zwolnij();
        void OnDestroy() => Zwolnij();

        // Bez sterowania z okna (arkusz Kroniki/Spiżarni) osłona sama pojawia się w 0,18 s.
        void Update()
        {
            if (sterowane || postep >= 1f) return;
            postep = Mathf.MoveTowards(postep, 1f, Time.unscaledDeltaTime / 0.18f);
            Odswiez();
        }

        void Odswiez()
        {
            if (!obraz) return;
            var k = Cieply; k.a = postep;
            obraz.color = k;
            obraz.enabled = obraz.texture;
            var p = MapaPaleta.Przyciemnienie; p.a *= postep;
            przyciemnienie.color = p;
        }

        void Zdjecie()
        {
            if (!kamera) kamera = Camera.main;
            if (!kamera || !kamera.isActiveAndEnabled) { if (obraz) obraz.texture = null; return; }
            int w = Mathf.Max(32, Screen.width / Podzial), h = Mathf.Max(32, Screen.height / Podzial);
            var cel = kamera.targetTexture;
            if (cel) { w = Mathf.Max(32, cel.width / Podzial); h = Mathf.Max(32, cel.height / Podzial); }
            if (rt && (rt.width != w || rt.height != h)) Zwolnij();
            if (!rt)
            {
                rt = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32) { name = "Okno · rozmyty ogród", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                rt.Create();
            }
            // Dwa kroki: kadr w 1/3 ekranu, potem zmniejszenie do 1/6 (uśrednienie pikseli zamiast schodków).
            // Blit zostawia rt jako RenderTexture.active; bez przywrócenia Zwolnij (OnDisable) zwalniałby aktywną teksturę.
            var aktywna = RenderTexture.active;
            var posredni = RenderTexture.GetTemporary(w * 2, h * 2, 16, RenderTextureFormat.ARGB32);
            posredni.filterMode = FilterMode.Bilinear;
            kamera.targetTexture = posredni;
            kamera.Render();
            kamera.targetTexture = cel;
            Graphics.Blit(posredni, rt);
            RenderTexture.active = aktywna;
            RenderTexture.ReleaseTemporary(posredni);
            obraz.texture = rt;
            // Osłona leży w safe area, kadr obejmuje cały ekran: bierzemy z niego ten sam wycinek (ogród pod oknem
            // stoi dokładnie tam, gdzie był, tylko rozmyty).
            var kanwa = obraz.canvas;
            var kamUi = kanwa && kanwa.renderMode != RenderMode.ScreenSpaceOverlay ? kanwa.worldCamera : null;
            obraz.rectTransform.GetWorldCorners(rogi);
            Vector2 a = RectTransformUtility.WorldToScreenPoint(kamUi, rogi[0]), b = RectTransformUtility.WorldToScreenPoint(kamUi, rogi[2]);
            float sw = cel ? cel.width : Screen.width, sh = cel ? cel.height : Screen.height;
            obraz.uvRect = b.x - a.x > 1f && b.y - a.y > 1f ? new Rect(a.x / sw, a.y / sh, (b.x - a.x) / sw, (b.y - a.y) / sh) : new Rect(0f, 0f, 1f, 1f);
        }

        void Zwolnij()
        {
            if (obraz) obraz.texture = null;
            if (rt) { rt.Release(); Destroy(rt); rt = null; }
        }
    }
}
