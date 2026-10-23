using System.Collections.Generic;
using UnityEngine;

namespace Ember.Mapa
{
    // Odpowiedź mapy na dotyk obiektów: drzewo się potrząsa, krzew i budynek „bujają”,
    // z jabłoni czasem spada jabłko (mały bonus przez NativeGarden.Reward — ta sama ekonomia).
    // Bez alokacji w Update: stała pula animacji i jabłek.
    public sealed class MapaDotyk : MonoBehaviour
    {
        public Sprite jablko;
        // Bonus z jabłka i limity, żeby nie psuć ekonomii (sesja gry).
        public int monetyZaJablko = 1;
        public float odnowienieDrzewa = 180f;
        public int jablekNaSesje = 6;

        MapaObiekt[] obiekty;
        MapaNpc[] npc;
        MapaZycie zycie;
        readonly Dictionary<Transform, float> drzewaCzas = new Dictionary<Transform, float>();
        int jablekDzis;
        Material materialBlasku, poprzedniMaterial;
        SpriteRenderer podswietlony;
        float blaskWiek = 1f;
        static readonly int BlaskId = Shader.PropertyToID("_MapaDotykBlask");
        public string PodswietlonyObiekt { get; private set; }
        public float SilaPodswietlenia { get; private set; }

        struct Anim
        {
            public Transform t;
            public float wiek, sila;
            public bool potrzasanie;
            public Quaternion rotacja;
            public Vector3 skala;
        }
        readonly Anim[] anim = new Anim[12];

        // Osobny stan na całą kępę: liczba fragmentów nie zużywa puli animacji.
        // Pozycje świata pozwalają przesunąć identycznie fragmenty pod różnymi rodzicami miejsc.
        sealed class Kepa
        {
            public string id;
            public Transform[] fragmenty;
            public Vector3[] pozycje;
            public float wiek = 1f;
        }
        Kepa[] kepy;
        readonly Dictionary<Transform, Kepa> kepaObiektu = new Dictionary<Transform, Kepa>();
        public string OstatniaDotknietaKepa { get; private set; }
        public int ZrzuconeJablka => jablekDzis;
        public int OstatniaLiczbaSegmentow { get; private set; }

        sealed class Jablko { public GameObject go; public SpriteRenderer sr; public Vector3 start, cel; public float wiek; public bool aktywne; }
        readonly Jablko[] jablka = new Jablko[4];

        void Start()
        {
            Przygotuj();
            npc = GetComponentsInChildren<MapaNpc>(true);
            zycie = GetComponent<MapaZycie>();
            woda = GetComponentInChildren<MapaWoda>(true);
            var wiatr = GetComponent<MapaWiatr>();
            if (wiatr && wiatr.material) materialBlasku = new Material(wiatr.material) { name = "Mapa dotyk - pula blasku" };
        }

        void Przygotuj()
        {
            if (obiekty != null) return;
            obiekty = GetComponentsInChildren<MapaObiekt>(true);
            var czesci = new Dictionary<string, List<Transform>>();
            foreach (var o in obiekty)
            {
                if (!o.obraz || !MapaWiatr.Kolysze(o) || string.IsNullOrEmpty(o.kepaWiatru)) continue;
                if (!czesci.TryGetValue(o.kepaWiatru, out var lista))
                    czesci[o.kepaWiatru] = lista = new List<Transform>();
                lista.Add(o.transform);
            }
            var grupy = new List<Kepa>();
            foreach (var para in czesci)
            {
                if (para.Value.Count < 2) continue;
                var k = new Kepa { id = para.Key, fragmenty = para.Value.ToArray(), pozycje = new Vector3[para.Value.Count] };
                for (int i = 0; i < k.fragmenty.Length; i++)
                {
                    var t = k.fragmenty[i];
                    k.pozycje[i] = t.position;
                    kepaObiektu[t] = k;
                }
                grupy.Add(k);
            }
            kepy = grupy.ToArray();
        }

        // Nakładające się obszary wybierają najbliższy środek postaci, potem przód.
        // Kolejność obiektów w hierarchii nie rozstrzyga, czy dotyk otworzy Halinę czy Basię.
        public MapaNpc TrafionaPostac(Vector2 p)
        {
            if (!isActiveAndEnabled) return null;
            npc ??= GetComponentsInChildren<MapaNpc>(true);
            MapaNpc najlepsza = null;
            float dystans = float.PositiveInfinity;
            foreach (var n in npc)
            {
                if (!n || !n.Zawiera(p)) continue;
                float d = n.OdlegloscDotyku(p);
                bool remis = najlepsza && Mathf.Abs(d - dystans) <= 0.000001f;
                if (!najlepsza || d < dystans - 0.000001f || remis &&
                    (n.KolejnoscDotyku > najlepsza.KolejnoscDotyku || n.KolejnoscDotyku == najlepsza.KolejnoscDotyku &&
                        (string.CompareOrdinal(n.wzor, najlepsza.wzor) < 0 || n.wzor == najlepsza.wzor && n.transform.GetSiblingIndex() < najlepsza.transform.GetSiblingIndex())))
                {
                    najlepsza = n;
                    dystans = d;
                }
            }
            return najlepsza;
        }

        // Hit query has no animation, reward or dialogue side effects.
        public bool CzyTrafia(Vector2 p)
        {
            if (!isActiveAndEnabled) return false;
            if (TrafionaPostac(p)) return true;
            if (zycie && zycie.Krolik && zycie.Krolik.gameObject.activeSelf &&
                (p - (Vector2)zycie.Krolik.position - Vector2.up * 0.08f).sqrMagnitude <= 0.0256f) return true;
            return Trafiony(p) || TrafionaKonstrukcja(p) || NaWodzie(p);
        }

        public bool Obsluz(Vector2 p)
        {
            if (!isActiveAndEnabled) return false;
            Przygotuj();
            // Królik z deszczu: prezent przez NativeGarden.ClaimGuest (ta sama nagroda co w ogrodzie).
            zycie ??= GetComponent<MapaZycie>();
            if (zycie && zycie.KrolikTrafiony(p)) { MapaGra.Instancja?.Dzwieki?.Touch(); return true; }
            // Postacie: przywitanie (animacja Greet) i rozmowa z istniejącego HUD ogrodu.
            var n = TrafionaPostac(p);
            if (n)
            {
                n.Przywitaj(p);
                var g = MapaGra.Instancja;
                g?.Dzwieki?.Touch();
                if (g && g.Gotowa && g.Ogrod)
                {
                    if (n.otwieraRozmowe) { if (g.Ogrod.neighborOrders) g.Ogrod.neighborOrders.Selected = 0; g.Ogrod.ShowTab(4); }
                    else if (n.otwieraStragan) g.OtworzStragan();
                    // Tablica próśb: Pan Zdzisław od rozdziału 3 otwiera swoją prośbę w „Okolicy”.
                    else if (n.name.Contains("Zdzis") && g.Ogrod.neighborOrders && g.Ogrod.neighborOrders.BoardOpen) { g.Ogrod.neighborOrders.Selected = 2; g.Ogrod.ShowTab(4); }
                    else if (!string.IsNullOrEmpty(n.powitanie)) g.Ogrod.Status(n.powitanie);
                }
                return true;
            }
            var o = Trafiony(p);
            if (!o)
            {
                // Budynki, skrzynie, ule, łódka: sprężyste bujnięcie i kurz; panel miejsca otwiera MapaRoot.
                var b = TrafionaKonstrukcja(p);
                if (b)
                {
                    Animuj(b.transform, false, 0.9f);
                    Podswietl(b);
                    var br = b.obraz.bounds;
                    if (zycie && b.typ != "lodka") zycie.Kurz(new Vector3(br.center.x, b.transform.position.y, 0), br.size.x, b.obraz.sortingOrder);
                    MapaGra.Instancja?.Dzwieki?.TouchMaterial(GardenAudioMaterial.Wood);
                }
                // Woda: kręgi pod palcem, jeden dzwiek najwyzszego trafienia.
                if (zycie && NaWodzie(p))
                {
                    zycie.Fala(p);
                    if (!b) MapaGra.Instancja?.Dzwieki?.TouchMaterial(GardenAudioMaterial.Water);
                }
                return false;
            }
            var gra = MapaGra.Instancja;
            gra?.Dzwieki?.TouchMaterial(GardenAudioMaterial.Foliage);
            bool drzewo = o.kategoria == "drzewo_lisciaste" || o.kategoria == "drzewo_iglaste" || o.kategoria == "jablon";
            OstatniaDotknietaKepa = o.kepaWiatru;
            if (kepaObiektu.TryGetValue(o.transform, out var kepa))
            {
                OstatniaLiczbaSegmentow = kepa.fragmenty.Length;
                kepa.wiek = 0.035f;
                PrzesunKepe(kepa); // Odpowiedź widoczna już w klatce dotyku.
            }
            else
            {
                OstatniaLiczbaSegmentow = 1;
                Animuj(o.transform, drzewo, 1f);
            }
            // Liście (iglaste: ciemna zieleń, liściaste: zieleń, kwitnące: płatki) z potrząśniętej korony.
            if (zycie)
            {
                Color kolor = o.kategoria == "drzewo_iglaste" ? new Color(0.24f, 0.45f, 0.3f)
                            : o.kategoria == "krzew_kwitnacy" ? new Color(0.98f, 0.78f, 0.86f)
                            : o.kategoria == "trzcina" ? new Color(0.62f, 0.68f, 0.36f)
                            : new Color(0.45f, 0.66f, 0.3f);
                zycie.Liscie(o.obraz.bounds, kolor, drzewo ? 5 : 3, o.obraz.sortingOrder);
            }
            if (o.kategoria == "jablon") ProbujJablko(o);
            return true;
        }

        static readonly HashSet<string> Bujane = new HashSet<string>
        { "dom", "szopa", "stodola", "kurnik", "wiata", "altanka", "stragan", "ul", "lawka", "beczki", "skrzynie", "wiadro", "doniczka", "lodka", "drogowskaz", "szklarnia", "oranzeria", "tunel", "klatka" };

        // Konstrukcja pod palcem (najbliższa przodu), dla bujnięcia i kurzu.
        MapaObiekt TrafionaKonstrukcja(Vector2 p)
        {
            if (obiekty == null) return null;
            MapaObiekt best = null;
            int bestOrder = int.MinValue;
            foreach (var o in obiekty)
            {
                var sr = o.obraz;
                if (!sr || !sr.enabled || !Bujane.Contains(o.typ)) continue;
                var b = sr.bounds;
                // Dolne 85% ramki (bez pustego nieba nad dachem) i bez skrajów.
                if (p.x < b.min.x + b.size.x * 0.08f || p.x > b.max.x - b.size.x * 0.08f || p.y < b.min.y || p.y > b.max.y - b.size.y * 0.15f) continue;
                if (sr.sortingOrder > bestOrder) { bestOrder = sr.sortingOrder; best = o; }
            }
            return best;
        }

        MapaWoda woda;
        bool NaWodzie(Vector2 p)
        {
            woda ??= GetComponentInChildren<MapaWoda>(true);
            if (!woda || woda.punkty == null) return false;
            foreach (var w in woda.punkty) if ((w - p).sqrMagnitude < 0.0144f) return true;
            return false;
        }

        // Obiekt rośliny pod palcem: najbliższy przodu (najwyższa kolejność), w elipsie korony.
        MapaObiekt Trafiony(Vector2 p)
        {
            if (obiekty == null) return null;
            MapaObiekt best = null;
            int bestOrder = int.MinValue;
            foreach (var o in obiekty)
            {
                var sr = o.obraz;
                if (!sr || !sr.enabled || !MapaWiatr.Kolysze(o)) continue;
                var b = sr.bounds;
                if (!b.Contains(new Vector3(p.x, p.y, b.center.z))) continue;
                Vector2 c = b.center;
                Vector2 e = b.extents * 0.92f;
                float dx = (p.x - c.x) / Mathf.Max(0.01f, e.x), dy = (p.y - c.y) / Mathf.Max(0.01f, e.y);
                if (dx * dx + dy * dy > 1f) continue;
                if (sr.sortingOrder > bestOrder) { bestOrder = sr.sortingOrder; best = o; }
            }
            return best;
        }

        public void Bujnij(Transform t)
        {
            if (!t || !isActiveAndEnabled) return;
            Przygotuj();
            if (kepaObiektu.TryGetValue(t, out var k))
            {
                OstatniaDotknietaKepa = k.id;
                OstatniaLiczbaSegmentow = k.fragmenty.Length;
                k.wiek = 0.035f;
                PrzesunKepe(k);
            }
            else Animuj(t, false, 0.8f);
        }

        void Animuj(Transform t, bool potrzasanie, float sila)
        {
            if (!t || !isActiveAndEnabled) return;
            int wolny = -1;
            for (int i = 0; i < anim.Length; i++)
            {
                if (anim[i].t == t) { wolny = i; break; }
                if (wolny < 0 && (anim[i].t == null || anim[i].wiek >= 1f)) wolny = i;
            }
            if (wolny < 0) wolny = 0;
            // Także ponowny dotyk tego samego obiektu zaczyna od jego bazowej skali/rotacji.
            if (anim[wolny].t && anim[wolny].wiek < 1f) Zeruj(ref anim[wolny]);
            anim[wolny] = new Anim { t = t, wiek = 0.035f, potrzasanie = potrzasanie, sila = sila,
                rotacja = t.localRotation, skala = t.localScale };
            Naloz(ref anim[wolny]);
        }

        static void Zeruj(ref Anim a)
        {
            if (!a.t) return;
            a.t.localRotation = a.rotacja;
            a.t.localScale = a.skala;
            a.wiek = 1f;
        }

        static void Naloz(ref Anim a)
        {
            float wyg = 1f - a.wiek;
            if (a.potrzasanie)
                a.t.localRotation = a.rotacja * Quaternion.Euler(0, 0, Mathf.Sin(a.wiek * Mathf.PI * 7f) * 4.5f * a.sila * wyg);
            else
            {
                float e = Mathf.Sin(a.wiek * Mathf.PI * 2.5f) * wyg * 0.07f * a.sila;
                a.t.localScale = Vector3.Scale(a.skala, new Vector3(1f + e, 1f - e * 0.7f, 1f));
            }
        }

        static void PrzesunKepe(Kepa k)
        {
            // Tylko wspólna translacja X: bez osobnych pivotów i bez zmiany worldY,
            // od którego shader liczy wysokość nad zakodowaną podstawą kępy.
            float dx = Mathf.Sin(k.wiek * Mathf.PI * 7f) * (1f - k.wiek) * 0.025f;
            for (int i = 0; i < k.fragmenty.Length; i++)
                if (k.fragmenty[i]) k.fragmenty[i].position = k.pozycje[i] + Vector3.right * dx;
        }

        static void ZerujKepe(Kepa k)
        {
            for (int i = 0; i < k.fragmenty.Length; i++)
                if (k.fragmenty[i]) k.fragmenty[i].position = k.pozycje[i];
            k.wiek = 1f;
        }

        void Podswietl(MapaObiekt obiekt)
        {
            if (!materialBlasku || !obiekt || !obiekt.obraz) return;
            ZerujPodswietlenie();
            podswietlony = obiekt.obraz;
            poprzedniMaterial = podswietlony.sharedMaterial;
            // Glass shares the base material between flashes. Copy its cached window
            // parameters so a flash can still run during the warm touch highlight.
            var zrodlo = poprzedniMaterial;
            var wiatr = MapaWiatr.Instancja;
            if (wiatr)
                for (int i = 0; i < wiatr.LiczbaSzklanychBudowli; i++)
                    if (wiatr.ObrazSzkla(i) == podswietlony) { zrodlo = wiatr.MaterialSzkla(i); break; }
            materialBlasku.CopyPropertiesFromMaterial(zrodlo);
            podswietlony.sharedMaterial = materialBlasku;
            PodswietlonyObiekt = obiekt.id;
            blaskWiek = 0.035f;
            AktualizujPodswietlenie(0f);
        }

        void AktualizujPodswietlenie(float dt)
        {
            if (!podswietlony) return;
            blaskWiek = Mathf.Min(1f, blaskWiek + dt / 0.6f);
            if (blaskWiek >= 1f) { ZerujPodswietlenie(); return; }
            SilaPodswietlenia = Mathf.Sin(blaskWiek * Mathf.PI) * 0.16f;
            materialBlasku.SetFloat(BlaskId, SilaPodswietlenia);
        }

        void ZerujPodswietlenie()
        {
            if (podswietlony) podswietlony.sharedMaterial = poprzedniMaterial;
            if (materialBlasku) materialBlasku.SetFloat(BlaskId, 0f);
            podswietlony = null; poprzedniMaterial = null;
            PodswietlonyObiekt = null; SilaPodswietlenia = 0f; blaskWiek = 1f;
        }

        void OnDestroy()
        {
            ZerujPodswietlenie();
            if (materialBlasku) Destroy(materialBlasku);
        }

        void OnDisable()
        {
            ZerujPodswietlenie();
            for (int i = 0; i < anim.Length; i++)
                if (anim[i].t && anim[i].wiek < 1f) Zeruj(ref anim[i]);
            if (kepy != null)
                foreach (var k in kepy) if (k.wiek < 1f) ZerujKepe(k);
        }

        void ProbujJablko(MapaObiekt o)
        {
            var gra = MapaGra.Instancja;
            if (!jablko || !gra || !gra.Gotowa || jablekDzis >= jablekNaSesje) return;
            if (drzewaCzas.TryGetValue(o.transform, out var kiedy) && Time.time < kiedy) return;
            drzewaCzas[o.transform] = Time.time + odnowienieDrzewa;
            Jablko j = null;
            foreach (var x in jablka) if (x == null || !x.aktywne) { j = x; break; }
            if (j == null)
            {
                for (int i = 0; i < jablka.Length; i++)
                    if (jablka[i] == null) { jablka[i] = j = new Jablko(); break; }
                if (j == null) return;
                j.go = new GameObject("Jabłko z jabłoni");
                j.go.transform.SetParent(transform, false);
                j.sr = j.go.AddComponent<SpriteRenderer>();
                j.sr.sprite = jablko;
                if (MapaWiatr.Instancja) MapaWiatr.Instancja.Tonuj(j.go);
            }
            var b = o.obraz.bounds;
            j.start = new Vector3(b.center.x + Random.Range(-0.25f, 0.25f) * b.extents.x, b.center.y + b.extents.y * 0.25f, 0);
            j.cel = new Vector3(j.start.x + Random.Range(-0.12f, 0.12f), o.transform.position.y - 0.04f, 0);
            j.wiek = 0f;
            j.aktywne = true;
            j.go.SetActive(true);
            float wys = jablko.bounds.size.y;
            j.go.transform.localScale = Vector3.one * (0.09f / Mathf.Max(0.01f, wys));
            j.sr.sortingOrder = o.obraz.sortingOrder + 2;
            jablekDzis++;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            AktualizujPodswietlenie(Time.unscaledDeltaTime);
            for (int i = 0; i < anim.Length; i++)
            {
                ref var a = ref anim[i];
                if (!a.t || a.wiek >= 1f) continue;
                a.wiek = Mathf.Min(1f, a.wiek + dt / (a.potrzasanie ? 0.7f : 0.42f));
                if (a.wiek >= 1f) Zeruj(ref a);
                else Naloz(ref a);
            }
            if (kepy != null)
                foreach (var k in kepy)
                {
                    if (k.wiek >= 1f) continue;
                    k.wiek = Mathf.Min(1f, k.wiek + dt / 0.7f);
                    if (k.wiek >= 1f) ZerujKepe(k);
                    else PrzesunKepe(k);
                }
            var gra = MapaGra.Instancja;
            foreach (var j in jablka)
            {
                if (j == null || !j.aktywne) continue;
                j.wiek += dt;
                if (j.wiek < 0.45f)
                {
                    // Spadek z korony z małym odbiciem od ziemi.
                    float k = j.wiek / 0.45f;
                    j.go.transform.position = Vector3.Lerp(j.start, j.cel, k * k);
                }
                else if (j.wiek < 0.65f)
                {
                    float k = (j.wiek - 0.45f) / 0.2f;
                    j.go.transform.position = j.cel + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.03f;
                }
                else if (j.wiek >= 1.1f)
                {
                    // Jabłko trafia do koszyka jako drobna nagroda (lot monety do licznika HUD).
                    j.aktywne = false;
                    j.go.SetActive(false);
                    if (gra && gra.Gotowa && gra.Ogrod)
                    {
                        gra.Ogrod.Reward(j.cel, monetyZaJablko);
                        gra.Ogrod.Status("Jabłko z jabłoni: +" + monetyZaJablko + " moneta.");
                    }
                }
            }
        }
    }
}
