using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ember.Mapa
{
    // Autonomiczna postać na mapie (Halina, Basia, Pan Zdzisław): kopia oryginalnej postaci
    // ze sceny ogrodu z jej animacjami (Animator: Walking, Greet). Chodzi po trasie wyznaczonej
    // po ścieżkach zdjęcia (Tools/Mapa/zycie.py), zatrzymuje się na postojach.
    // Sortowanie: MapaObiekt.Kolejnosc (wiersz zdjęcia pod stopami), jak obiekty mapy.
    // Chód (17.10.2026): trasa A* (schodki po pikselach) wygładzona metodą Chaikina, ruch po długości
    // łuku z płynnym ruszaniem i hamowaniem, obrót tylko przy wyraźnym ruchu w bok (bez migotania
    // lewo-prawo), spokojny krok zależny od prędkości i miękki cień pod stopami.
    public sealed class MapaNpc : MonoBehaviour
    {
        public string wzor;
        public Vector2[] trasa = new Vector2[0];
        public Vector2[] postoje = new Vector2[0];
        // Wysokość postaci w świecie (drzwi domu na zdjęciu mają ~0,2 j.).
        public float wysokosc = 0.26f;
        public float predkosc = 0.22f;
        [TextArea] public string powitanie = "";
        public bool otwieraRozmowe;

        public Transform Postac { get; private set; }
        public bool Idzie { get; private set; }
        Animator anim;
        SortingGroup grupa;
        int kierunek = 1;
        float postoj;
        Vector3 skala, poz;
        bool maChod, maPowitanie;
        string czynnosc;
        const float GoraMapy = 8.36f;
        // Wygładzona trasa, długości łuku do kolejnych punktów i miejsca postojów (na łuku).
        Vector2[] droga = new Vector2[0];
        float[] dlug = new float[0];
        float[] przystanki = new float[0];
        float s, v, zwrot = 1f, zwrotCel = 1f, fazaKroku;
        SpriteRenderer cien;
        static Sprite cienSprite;

        void Start()
        {
            var gra = MapaGra.Instancja;
            if (gra)
            {
                gra.Podlaczono += Zbuduj;
                if (gra.Gotowa) Zbuduj();
            }
        }

        void OnDestroy()
        {
            var gra = MapaGra.Instancja;
            if (gra) gra.Podlaczono -= Zbuduj;
        }

        void Zbuduj()
        {
            if (Postac || trasa.Length == 0) return;
            var gra = MapaGra.Instancja;
            if (!gra || !gra.Ogrod) return;
            Transform zrodlo = null;
            foreach (var t in gra.Ogrod.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith(wzor) && t.GetComponent<Animator>()) { zrodlo = t; break; }
            if (!zrodlo) { Debug.LogWarning("Mapa: brak postaci " + wzor + " w scenie ogrodu."); return; }
            // Kopia pod nieaktywnym rodzicem: skrypty starego świata nie budzą się (Awake),
            // zostaje wygląd i Animator; trasy i zadania postaci zostają w scenie ogrodu.
            var magazyn = new GameObject("Magazyn postaci");
            magazyn.SetActive(false);
            var kopia = Instantiate(zrodlo.gameObject, magazyn.transform);
            kopia.name = wzor + " · na mapie";
            foreach (var mb in kopia.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(mb);
            foreach (var c in kopia.GetComponentsInChildren<Collider2D>(true)) DestroyImmediate(c);
            kopia.SetActive(true);
            kopia.transform.SetParent(transform, false);
            if (MapaWiatr.Instancja) MapaWiatr.Instancja.Tonuj(kopia);
            Destroy(magazyn);
            UstawWarstwe(kopia.transform, 0);
            Postac = kopia.transform;
            Postac.localRotation = Quaternion.identity;
            anim = kopia.GetComponent<Animator>();
            if (anim)
            {
                anim.cullingMode = AnimatorCullingMode.CullCompletely;
                // Oryginalne kontrolery mają „Greet” i własne czynności; chód bywa tylko proceduralny.
                foreach (var par in anim.parameters)
                {
                    if (par.name == "Walking") maChod = true;
                    else if (par.name == "Greet") maPowitanie = true;
                    else if (par.type == AnimatorControllerParameterType.Trigger && czynnosc == null) czynnosc = par.name;
                }
            }
            // Skala do wysokości docelowej (z granic sprite'ów).
            Postac.localScale = Vector3.one;
            var b = Granice(Postac);
            float h = Mathf.Max(0.01f, b.size.y);
            Postac.localScale = Vector3.one * (wysokosc / h);
            skala = Postac.localScale;
            grupa = kopia.GetComponent<SortingGroup>();
            if (!grupa) grupa = kopia.AddComponent<SortingGroup>();
            Wygladz();
            s = Random.Range(0f, dlug[dlug.Length - 1]);
            kierunek = Random.value < 0.5f ? 1 : -1;
            poz = Punkt(s);
            Postac.position = poz;
            postoj = Random.Range(0.5f, 2f);
            // Miękki cień pod stopami (osobny obiekt: nie podskakuje z postacią).
            var go = new GameObject("Cień postaci");
            go.transform.SetParent(transform, false);
            cien = go.AddComponent<SpriteRenderer>();
            cien.sprite = CienSprite();
            cien.color = new Color(0.12f, 0.09f, 0.05f, 0.3f);
            go.transform.localScale = new Vector3(wysokosc * 0.62f, wysokosc * 0.17f, 1f) * 100f / 64f;
            if (MapaWiatr.Instancja) MapaWiatr.Instancja.Tonuj(go);
        }

        // Chaikin x3 na trasie z A* (zachowuje końce), potem długości łuku i postoje rzutowane na trasę.
        void Wygladz()
        {
            var pts = new List<Vector2>(trasa);
            for (int it = 0; it < 3 && pts.Count > 2; it++)
            {
                var n = new List<Vector2>(pts.Count * 2) { pts[0] };
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    n.Add(Vector2.Lerp(pts[i], pts[i + 1], 0.25f));
                    n.Add(Vector2.Lerp(pts[i], pts[i + 1], 0.75f));
                }
                n.Add(pts[pts.Count - 1]);
                pts = n;
            }
            droga = pts.ToArray();
            dlug = new float[droga.Length];
            for (int i = 1; i < droga.Length; i++) dlug[i] = dlug[i - 1] + Vector2.Distance(droga[i - 1], droga[i]);
            var stop = new List<float> { 0f, dlug[dlug.Length - 1] };
            foreach (var p in postoje)
            {
                int best = 0;
                float bd = float.MaxValue;
                for (int i = 0; i < droga.Length; i++)
                {
                    float d = (droga[i] - p).sqrMagnitude;
                    if (d < bd) { bd = d; best = i; }
                }
                if (bd < 0.01f && dlug[best] > 0.05f && dlug[best] < dlug[dlug.Length - 1] - 0.05f) stop.Add(dlug[best]);
            }
            stop.Sort();
            przystanki = stop.ToArray();
        }

        Vector2 Punkt(float l)
        {
            if (droga.Length == 0) return Vector2.zero;
            l = Mathf.Clamp(l, 0f, dlug[dlug.Length - 1]);
            int lo = 0, hi = dlug.Length - 1;
            while (hi - lo > 1) { int m = (lo + hi) / 2; if (dlug[m] <= l) lo = m; else hi = m; }
            float seg = dlug[hi] - dlug[lo];
            return Vector2.Lerp(droga[lo], droga[hi], seg > 1e-5f ? (l - dlug[lo]) / seg : 0f);
        }

        // Najbliższy postój przed postacią w kierunku ruchu.
        float NastepnyPostoj()
        {
            const float eps = 0.004f;
            if (kierunek > 0) { foreach (var p in przystanki) if (p > s + eps) return p; return dlug[dlug.Length - 1]; }
            for (int i = przystanki.Length - 1; i >= 0; i--) if (przystanki[i] < s - eps) return przystanki[i];
            return 0f;
        }

        static Sprite CienSprite()
        {
            if (cienSprite) return cienSprite;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = Mathf.Clamp01(1f - d);
                px[y * n + x] = new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return cienSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        static void UstawWarstwe(Transform t, int w)
        {
            t.gameObject.layer = w;
            foreach (Transform c in t) UstawWarstwe(c, w);
        }

        static Bounds Granice(Transform t)
        {
            var r = t.GetComponentsInChildren<SpriteRenderer>(true);
            if (r.Length == 0) return new Bounds(t.position, Vector3.one * 0.3f);
            var b = r[0].bounds;
            foreach (var x in r) if (x.sprite) b.Encapsulate(x.bounds);
            return b;
        }

        public bool Zawiera(Vector2 p)
        {
            if (!Postac) return false;
            var c = (Vector2)poz + Vector2.up * wysokosc * 0.5f;
            return Mathf.Abs(p.x - c.x) < wysokosc * 0.45f && Mathf.Abs(p.y - c.y) < wysokosc * 0.6f;
        }

        // Dotknięcie: postać zatrzymuje się i wita (animacja Greet).
        public void Przywitaj()
        {
            if (!Postac) return;
            Idzie = false;
            v = 0f;
            postoj = 2.5f;
            if (anim && maChod) anim.SetBool("Walking", false);
            if (anim && maPowitanie) anim.SetTrigger("Greet");
        }

        void Update()
        {
            if (!Postac || droga.Length < 2) return;
            float dt = Time.deltaTime;
            float przysp = predkosc / 0.35f;   // ~0,35 s do pełnej prędkości i do zatrzymania
            if (postoj > 0f)
            {
                postoj -= dt;
                v = 0f;
            }
            else
            {
                float cel = NastepnyPostoj();
                float dist = Mathf.Abs(cel - s);
                // Hamowanie przed postojem: prędkość, z której zdąży się zatrzymać.
                float vMax = Mathf.Min(predkosc, Mathf.Sqrt(2f * przysp * dist) + 0.01f);
                v = Mathf.MoveTowards(v, vMax, przysp * dt);
                float krok = v * dt;
                if (dist <= krok + 0.0005f)
                {
                    s = cel;
                    v = 0f;
                    bool koniec = cel <= 0f || cel >= dlug[dlug.Length - 1];
                    postoj = koniec ? Random.Range(3f, 7f) : Random.Range(1.5f, 4f);
                    if (koniec) kierunek = -kierunek;
                    if (anim && czynnosc != null && Random.value < 0.6f) anim.SetTrigger(czynnosc);
                }
                else s += kierunek * krok;
            }
            bool idzie = v > 0.01f;
            if (idzie != Idzie)
            {
                Idzie = idzie;
                if (anim && maChod) anim.SetBool("Walking", idzie);
            }
            poz = Punkt(s);
            // Obrót tylko przy wyraźnym ruchu w bok (6 cm przed siebie) — bez migotania na zakrętach.
            float dx = Punkt(s + kierunek * 0.06f).x - poz.x;
            if (Idzie && Mathf.Abs(dx) > 0.012f) zwrotCel = Mathf.Sign(dx);
            zwrot = Mathf.MoveTowards(zwrot, zwrotCel, dt / 0.09f);
            float k = predkosc > 0f ? v / predkosc : 0f;
            fazaKroku += dt * k * Mathf.PI * 2f * 1.7f;   // ~1,7 kroku na sekundę przy pełnej prędkości
            float krokS = Mathf.Abs(Mathf.Sin(fazaKroku));
            float podskok = krokS * wysokosc * 0.028f * k;
            float sp = 1f + (krokS - 0.5f) * 0.03f * k;  // lekkie rozciągnięcie w kroku
            Postac.position = poz + Vector3.up * podskok;
            Postac.localScale = new Vector3(Mathf.Abs(skala.x) * zwrot * (2f - sp), skala.y * sp, skala.z);
            Postac.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(fazaKroku) * 1.4f * k);
            int kol = MapaObiekt.Kolejnosc(poz.y, GoraMapy);
            if (grupa) grupa.sortingOrder = kol;
            if (cien)
            {
                cien.transform.position = poz + Vector3.up * 0.004f;
                cien.sortingOrder = kol - 1;
                cien.color = new Color(0.12f, 0.09f, 0.05f, 0.3f - podskok * 2f);
            }
        }
    }
}
