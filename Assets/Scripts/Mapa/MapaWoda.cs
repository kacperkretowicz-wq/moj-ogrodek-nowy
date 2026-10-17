using UnityEngine;

namespace Ember.Mapa
{
    // Odblaski na strumieniu i stawie: kilka małych błysków pojawia się i gaśnie
    // w losowych punktach wody (punkty wypalone z maski wody zdjęcia).
    public sealed class MapaWoda : MonoBehaviour
    {
        public Vector2[] punkty = new Vector2[0];
        public int liczba = 14;
        public float czasBlysku = 1.6f;

        SpriteRenderer[] blyski;
        float[] faza;
        float[] tempo;

        void Start()
        {
            if (punkty == null || punkty.Length == 0) return;
            var sprite = ZrobBlysk();
            blyski = new SpriteRenderer[liczba];
            faza = new float[liczba];
            tempo = new float[liczba];
            for (int i = 0; i < liczba; i++)
            {
                var go = new GameObject("Błysk " + i);
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = -999; // tuż nad podłożem: obiekty przed wodą je zasłaniają
                blyski[i] = sr;
                faza[i] = Random.value;
                tempo[i] = 1f / Mathf.Max(0.2f, czasBlysku * Random.Range(0.7f, 1.3f));
                Przenies(i);
            }
        }

        void Przenies(int i)
        {
            var p = punkty[Random.Range(0, punkty.Length)];
            blyski[i].transform.localPosition = new Vector3(p.x, p.y, 0);
            float s = Random.Range(0.6f, 1.1f);
            blyski[i].transform.localScale = new Vector3(s, s, 1);
        }

        void Update()
        {
            if (blyski == null) return;
            for (int i = 0; i < blyski.Length; i++)
            {
                faza[i] += Time.deltaTime * tempo[i];
                if (faza[i] >= 1f)
                {
                    faza[i] -= 1f;
                    Przenies(i);
                }
                float a = Mathf.Sin(faza[i] * Mathf.PI);
                blyski[i].color = new Color(1f, 1f, 1f, a * a * 0.85f);
            }
        }

        static Sprite ZrobBlysk()
        {
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[n * n];
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Abs(x - c) / c, dy = Mathf.Abs(y - c) / c;
                // Czteroramienna gwiazdka z miękkim środkiem.
                float krzyz = Mathf.Max(Mathf.Clamp01(1 - dx * 6) * Mathf.Clamp01(1 - dy), Mathf.Clamp01(1 - dy * 6) * Mathf.Clamp01(1 - dx));
                float srodek = Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy) * 2.2f);
                float a = Mathf.Clamp01(krzyz * 0.9f + srodek);
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 200f);
        }
    }
}
