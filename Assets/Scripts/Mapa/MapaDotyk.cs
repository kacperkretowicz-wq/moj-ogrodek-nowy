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

        struct Anim { public Transform t; public float wiek; public bool potrzasanie; public float sila; }
        readonly Anim[] anim = new Anim[12];

        sealed class Jablko { public GameObject go; public SpriteRenderer sr; public Vector3 start, cel; public float wiek; public bool aktywne; }
        readonly Jablko[] jablka = new Jablko[4];

        void Start()
        {
            obiekty = GetComponentsInChildren<MapaObiekt>(true);
        }

        public bool Obsluz(Vector2 p)
        {
            // Królik z deszczu: prezent przez NativeGarden.ClaimGuest (ta sama nagroda co w ogrodzie).
            zycie ??= GetComponent<MapaZycie>();
            if (zycie && zycie.KrolikTrafiony(p)) { MapaGra.Instancja?.Dzwieki?.Touch(); return true; }
            // Postacie: przywitanie (animacja Greet) i rozmowa z istniejącego HUD ogrodu.
            npc ??= GetComponentsInChildren<MapaNpc>(true);
            foreach (var n in npc)
            {
                if (!n.Zawiera(p)) continue;
                n.Przywitaj();
                var g = MapaGra.Instancja;
                g?.Dzwieki?.Touch();
                if (g && g.Gotowa && g.Ogrod)
                {
                    if (n.otwieraRozmowe) g.Ogrod.ShowTab(4);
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
                    var br = b.obraz.bounds;
                    if (zycie && b.typ != "lodka") zycie.Kurz(new Vector3(br.center.x, b.transform.position.y, 0), br.size.x, b.obraz.sortingOrder);
                    MapaGra.Instancja?.Dzwieki?.Touch();
                }
                // Woda: kręgi pod palcem.
                if (zycie && NaWodzie(p)) zycie.Fala(p);
                return false;
            }
            var gra = MapaGra.Instancja;
            gra?.Dzwieki?.Touch();
            bool drzewo = o.kategoria == "drzewo_lisciaste" || o.kategoria == "drzewo_iglaste" || o.kategoria == "jablon";
            Animuj(o.transform, drzewo, 1f);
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

        public void Bujnij(Transform t) => Animuj(t, false, 0.8f);

        void Animuj(Transform t, bool potrzasanie, float sila)
        {
            int wolny = -1;
            for (int i = 0; i < anim.Length; i++)
            {
                if (anim[i].t == t) { wolny = i; break; }
                if (wolny < 0 && (anim[i].t == null || anim[i].wiek >= 1f)) wolny = i;
            }
            if (wolny < 0) wolny = 0;
            if (anim[wolny].t && anim[wolny].t != t) Zeruj(anim[wolny].t);
            anim[wolny] = new Anim { t = t, wiek = 0f, potrzasanie = potrzasanie, sila = sila };
        }

        static void Zeruj(Transform t)
        {
            if (!t) return;
            t.localRotation = Quaternion.identity;
            t.localScale = new Vector3(Mathf.Sign(t.localScale.x) * Mathf.Abs(t.localScale.y), t.localScale.y, 1f);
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
            for (int i = 0; i < anim.Length; i++)
            {
                ref var a = ref anim[i];
                if (!a.t || a.wiek >= 1f) continue;
                a.wiek = Mathf.Min(1f, a.wiek + dt / (a.potrzasanie ? 0.7f : 0.42f));
                float wyg = 1f - a.wiek;
                if (a.potrzasanie)
                {
                    // Potrząśnięcie od pnia: szybkie wahnięcia gasnące w czasie.
                    a.t.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(a.wiek * Mathf.PI * 7f) * 4.5f * a.sila * wyg);
                }
                else
                {
                    float e = Mathf.Sin(a.wiek * Mathf.PI * 2.5f) * wyg * 0.07f * a.sila;
                    float sx = Mathf.Sign(a.t.localScale.x == 0 ? 1 : a.t.localScale.x);
                    a.t.localScale = new Vector3(sx * (1f + e), 1f - e * 0.7f, 1f);
                }
                if (a.wiek >= 1f) Zeruj(a.t);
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
