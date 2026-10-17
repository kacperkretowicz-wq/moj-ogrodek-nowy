using System.Collections.Generic;
using UnityEngine;

namespace Ember.Mapa
{
    // Wiatr i światło obiektów mapy (shader MojOgrodek/Mapa Wiatr).
    // Wszystkie wycinki zdjęcia dostają jeden materiał (te same paczki rysowania), a kolor
    // wierzchołka niesie dane obiektu: Y podstawy (R,G), jasność (B) i fazę wiatru (A).
    // Drzewa, krzewy i trzciny kołyszą się od pivota; domy, płoty i tabliczki stoją (faza 0).
    [DefaultExecutionOrder(-20)]
    public sealed class MapaWiatr : MonoBehaviour
    {
        public Material material;
        // Przesunięcie czubka korony na wysokości odniesienia (świat; 0,01 = 1 px zdjęcia).
        public float sila = 0.011f;
        public float wysokosc = 0.9f;
        public Transform las;

        static readonly HashSet<string> Kolyszace = new HashSet<string>
        { "drzewo_lisciaste", "drzewo_iglaste", "krzew_kwitnacy", "trzcina", "jablon" };

        public static MapaWiatr Instancja { get; private set; }
        readonly Dictionary<SpriteRenderer, float> faza = new Dictionary<SpriteRenderer, float>();
        readonly Dictionary<SpriteRenderer, float> ton = new Dictionary<SpriteRenderer, float>();
        Color pogoda = Color.white, pogodaCel = Color.white;

        public static bool Kolysze(MapaObiekt o) => o && Kolyszace.Contains(o.kategoria);

        void Awake()
        {
            Instancja = this;
            Shader.SetGlobalVector("_MapaPogoda", Vector4.one);
            Shader.SetGlobalFloat("_MapaWiatrSila", sila);
            Shader.SetGlobalFloat("_MapaWiatrWysokosc", wysokosc);
            if (!material || !material.shader || !material.shader.isSupported) return;
            foreach (var o in GetComponentsInChildren<MapaObiekt>(true))
            {
                if (!o.obraz) continue;
                Dodaj(o.obraz, 1f, Kolysze(o) ? Faza(o.transform.position) : 0f);
            }
            if (las)
                foreach (var sr in las.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (!sr.sprite || sr.sortingOrder <= -1000) continue;
                    // Las poza zdjęciem: ton drzewa zapisany w kolorze sceny.
                    Dodaj(sr, sr.color.r, Faza(sr.transform.position));
                }
        }

        void OnDestroy()
        {
            if (Instancja == this) Instancja = null;
        }

        static float Faza(Vector3 p)
        {
            float h = Mathf.Abs(Mathf.Sin(p.x * 12.9898f + p.y * 78.233f) * 43758.5453f) % 1f;
            return Mathf.Lerp(0.04f, 1f, h);
        }

        void Dodaj(SpriteRenderer sr, float jasnosc, float f)
        {
            faza[sr] = f;
            ton[sr] = jasnosc;
            sr.sharedMaterial = material;
            Koduj(sr, jasnosc, f);
        }

        static void Koduj(SpriteRenderer sr, float jasnosc, float f)
        {
            float y = Mathf.Clamp((sr.transform.position.y + 20f) / 40f, 0f, 1f);
            int v = Mathf.RoundToInt(y * 65535f);
            sr.color = new Color32((byte)(v >> 8), (byte)(v & 255), (byte)Mathf.RoundToInt(Mathf.Clamp01(jasnosc) * 255f), (byte)Mathf.RoundToInt(Mathf.Clamp01(f) * 255f));
        }

        // Jasność obiektu (np. przygaszone miejsca do odblokowania) bez psucia danych wiatru.
        public void UstawJasnosc(SpriteRenderer sr, float mnoznik)
        {
            if (!sr) return;
            if (!faza.TryGetValue(sr, out var f))
            {
                var c = sr.color;
                sr.color = new Color(mnoznik, mnoznik, mnoznik, c.a);
                return;
            }
            Koduj(sr, ton[sr] * mnoznik, f);
        }

        // Deszcz: lekkie przyciemnienie i chłodniejszy ton całej mapy.
        public void Pogoda(bool deszcz) => pogodaCel = deszcz ? new Color(0.8f, 0.85f, 0.93f, 1f) : Color.white;
        public Color KolorPogody => pogoda;

        void Update()
        {
            if (pogoda != pogodaCel)
            {
                pogoda = Color.Lerp(pogoda, pogodaCel, Time.deltaTime * 1.2f);
                if (Mathf.Abs(pogoda.r - pogodaCel.r) < 0.002f) pogoda = pogodaCel;
                Shader.SetGlobalVector("_MapaPogoda", pogoda);
            }
        }
    }
}
