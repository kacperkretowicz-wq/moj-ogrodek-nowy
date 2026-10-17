using UnityEngine;
using UnityEngine.Rendering;

namespace Ember.Mapa
{
    // Autonomiczna postać na mapie (Halina, Basia, Pan Zdzisław): kopia oryginalnej postaci
    // ze sceny ogrodu z jej animacjami (Animator: Walking, Greet). Chodzi po trasie wyznaczonej
    // po ścieżkach zdjęcia (Tools/Mapa/zycie.py), zatrzymuje się na postojach.
    // Sortowanie: MapaObiekt.Kolejnosc (wiersz zdjęcia pod stopami), jak obiekty mapy.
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
        int punkt, kierunek = 1;
        float postoj;
        Vector3 skala, poz;
        float czasKroku;
        bool maChod, maPowitanie;
        string czynnosc;
        const float GoraMapy = 8.36f;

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
            punkt = Random.Range(0, trasa.Length);
            poz = trasa[punkt];
            Postac.position = poz;
            postoj = Random.Range(0.5f, 2f);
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
            postoj = 2.5f;
            if (anim && maChod) anim.SetBool("Walking", false);
            if (anim && maPowitanie) anim.SetTrigger("Greet");
        }

        static bool Na(Vector2 a, Vector2[] lista)
        {
            foreach (var p in lista) if ((a - p).sqrMagnitude < 0.0004f) return true;
            return false;
        }

        void Update()
        {
            if (!Postac) return;
            float dt = Time.deltaTime;
            if (postoj > 0f)
            {
                postoj -= dt;
                if (Idzie) { Idzie = false; if (anim && maChod) anim.SetBool("Walking", false); }
            }
            else
            {
                int nast = punkt + kierunek;
                if (nast < 0 || nast >= trasa.Length) { kierunek = -kierunek; nast = punkt + kierunek; }
                if (nast >= 0 && nast < trasa.Length)
                {
                    Vector2 cel = trasa[nast];
                    Vector2 p = poz;
                    Vector2 d = cel - p;
                    float krok = predkosc * dt;
                    if (!Idzie) { Idzie = true; if (anim && maChod) anim.SetBool("Walking", true); }
                    if (Mathf.Abs(d.x) > 0.002f) Postac.localScale = new Vector3(Mathf.Sign(d.x) * Mathf.Abs(skala.x), skala.y, skala.z);
                    if (d.magnitude <= krok)
                    {
                        poz = cel;
                        punkt = nast;
                        // Postój na końcach trasy i w punktach postoju (np. przy furtce, ulach).
                        if (punkt == 0 || punkt == trasa.Length - 1 || Na(cel, postoje))
                        {
                            postoj = Random.Range(3f, 7f);
                            if (anim && czynnosc != null && Random.value < 0.6f) anim.SetTrigger(czynnosc);
                        }
                    }
                    else poz = (Vector3)(p + d / d.magnitude * krok);
                    czasKroku += dt;
                }
            }
            // Chód proceduralny: drobne podskoki kroku i kołysanie, gdy postać idzie.
            float podskok = Idzie ? Mathf.Abs(Mathf.Sin(czasKroku * 9f)) * wysokosc * 0.06f : 0f;
            Postac.position = poz + Vector3.up * podskok;
            Postac.localRotation = Quaternion.Euler(0, 0, Idzie ? Mathf.Sin(czasKroku * 9f) * 3f : 0f);
            if (grupa) grupa.sortingOrder = MapaObiekt.Kolejnosc(poz.y, GoraMapy);
        }
    }
}
