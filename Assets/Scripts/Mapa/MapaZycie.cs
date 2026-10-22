using UnityEngine;

namespace Ember.Mapa
{
    // Życie mapy: dym z kominów, pszczoły przy ulach, motyle nad polem kwiatów, ptaki nad lasem,
    // kołysząca się łódka, deszcz z pogody NativeGarden i iskry odblokowania miejsca.
    // Odpowiedzi na dotyk (17.10.2026): liście/płatki z potrząśniętego drzewa, kurz spod bujniętego
    // budynku, kręgi na wodzie.
    // Wszystko w stałych pulach (bez alokacji w Update), sprite'y miękkie generowane raz.
    public sealed class MapaZycie : MonoBehaviour
    {
        public Vector2[] kominy = new Vector2[0];
        public Camera kamera;
        public int pszczolNaUl = 3;
        public int motyli = 4;

        const int Dymy = 36, Ptaki = 5, Krople = 140, Iskry = 24, Drobinki = 48, Fale = 6;

        Sprite miekki, kropla, iskra, ptak, pszczola, pierscien;

        struct Czastka { public Transform t; public SpriteRenderer sr; public Vector3 p, v; public float wiek, zycie, rozmiar; }
        readonly Czastka[] dym = new Czastka[Dymy];
        readonly Czastka[] iskry = new Czastka[Iskry];
        float[] dymCzas;
        int dymNast, iskraNast;
        // Liście, płatki i kurz (rodzaj 0 = liść/płatek opada i wiruje, 1 = kurz rośnie i znika).
        struct Drobinka { public Transform t; public SpriteRenderer sr; public Vector3 p, v; public float wiek, zycie, rozmiar, faza; public int rodzaj; public Color kolor; }
        readonly Drobinka[] drobinki = new Drobinka[Drobinki];
        readonly Czastka[] fale = new Czastka[Fale];
        int drobNast, falaNast;

        struct Owad { public Transform t; public SpriteRenderer sr; public Vector3 srodek; public float faza, promien, tempo; }
        Owad[] pszczoly = new Owad[0];

        struct Motyl { public Transform t; public Vector3 p, cel; public float czas, odpoczynek; public Animator anim; }
        Motyl[] motyle = new Motyl[0];
        Rect pole;

        Transform[] ptaki;
        Vector3 ptakiStart, ptakiKierunek;
        float ptakiWiek = 99f, ptakiZa = 6f;

        Transform lodka;
        Vector3 lodkaPoz;

        // Dwie stale pozycje dekoracyjne; czas i ruch nie zmieniaja ekonomii gry.
        SpriteRenderer ryba, ptakNaPlocie;
        Sprite rybaSprite, ptakSiedzacySprite;
        Vector3 ptakZerdz;
        float rybaWiek = -1f, rybaZa = 4.5f, ptakCykl;
        bool ptakLeci;
        public SpriteRenderer Ryba => ryba;
        public SpriteRenderer PtakNaPlocie => ptakNaPlocie;
        public bool RybaWidoczna => ryba && ryba.gameObject.activeSelf;
        public bool PtakSiedzi => ptakNaPlocie && !ptakLeci;
        public int LiczbaPojawienRyby { get; private set; }
        public int LiczbaPrzeplyniecRyby { get; private set; }
        public int LiczbaPrzelotowPtaka { get; private set; }

        // Królik z deszczu (gość NativeGarden): kopia sprite'a na mapie, dotyk = ClaimGuest.
        public Vector2 krolikMiejsce = new Vector2(-1.7f, -1.25f);
        Transform krolik;
        public Transform Krolik => krolik;
        public int LiczbaMotyli => motyle.Length;
        public Transform MotylNaPolu(int i) => motyle[i].t;
        float krolikWiek, krolikOdejscie = -1f;

        Transform[] krople;
        Vector3[] kroplePoz;
        float deszcz;

        void Start()
        {
            if (!kamera) kamera = Camera.main;
            miekki = Okrag(32, 0.5f);
            iskra = Gwiazdka(24);
            kropla = Kreska();
            ptak = Ptak();
            pszczola = Pszczola();
            var korzen = new GameObject("Życie mapy").transform;
            korzen.SetParent(transform, false);

            dymCzas = new float[kominy.Length];
            for (int i = 0; i < Dymy; i++) dym[i] = Nowa(korzen, "Dym", miekki, 5200);
            for (int i = 0; i < Iskry; i++) iskry[i] = Nowa(korzen, "Iskra", iskra, 6100);
            pierscien = Pierscien(64);
            for (int i = 0; i < Drobinki; i++)
            {
                var c = Nowa(korzen, "Drobinka", miekki, 5000);
                drobinki[i] = new Drobinka { t = c.t, sr = c.sr, zycie = 1f, wiek = 1f };
            }
            for (int i = 0; i < Fale; i++) fale[i] = Nowa(korzen, "Krąg na wodzie", pierscien, -998);

            var obiekty = GetComponentsInChildren<MapaObiekt>(true);
            int ule = 0;
            foreach (var o in obiekty) if (o.typ == "ul") ule++;
            pszczoly = new Owad[ule * pszczolNaUl];
            int k = 0;
            foreach (var o in obiekty)
            {
                if (o.typ == "ul" && o.obraz)
                {
                    var b = o.obraz.bounds;
                    for (int j = 0; j < pszczolNaUl; j++)
                    {
                        var c = Nowa(korzen, "Pszczoła", pszczola, o.obraz.sortingOrder + 3);
                        c.t.localScale = Vector3.one * 0.6f;
                        pszczoly[k++] = new Owad { t = c.t, sr = c.sr, srodek = new Vector3(b.center.x, b.max.y + 0.02f, 0), faza = Random.value * 10f, promien = Random.Range(0.07f, 0.16f), tempo = Random.Range(2.2f, 3.6f) };
                    }
                }
                if (o.typ == "lodka") { lodka = o.transform; lodkaPoz = lodka.localPosition; }
                if (o.id == "plot-rdzen" && o.obraz)
                {
                    var b = o.obraz.bounds;
                    // Wierzch istniejacego slupka: wycinek ze zdjecia, bez przesuwania plotu.
                    ptakZerdz = new Vector3(b.min.x + 0.11f, b.max.y - 0.10f, 0);
                    ptakSiedzacySprite = PtakSiedzacy();
                    var c = Nowa(korzen, "Ptak na plocie", ptakSiedzacySprite, o.obraz.sortingOrder + 2);
                    ptakNaPlocie = c.sr;
                    c.t.position = ptakZerdz;
                    c.t.localScale = Vector3.one * 0.85f;
                    c.t.gameObject.SetActive(true);
                }
                if (o.typ == "pole_kwiatow" && o.obraz)
                {
                    var b = o.obraz.bounds;
                    pole = new Rect(b.min.x + 0.15f, b.min.y + 0.25f, b.size.x - 0.3f, b.size.y * 0.7f);
                }
            }

            ptaki = new Transform[Ptaki];
            for (int i = 0; i < Ptaki; i++)
            {
                var c = Nowa(korzen, "Ptak", ptak, 6000);
                ptaki[i] = c.t;
                c.sr.color = new Color(0.25f, 0.2f, 0.18f, 0.9f);
                c.t.gameObject.SetActive(false);
            }

            krople = new Transform[Krople];
            kroplePoz = new Vector3[Krople];
            for (int i = 0; i < Krople; i++)
            {
                var c = Nowa(korzen, "Kropla deszczu", kropla, 7000);
                c.sr.color = new Color(0.8f, 0.9f, 1f, 0.55f);
                krople[i] = c.t;
                c.t.gameObject.SetActive(false);
            }
            rybaSprite = RybiCien();
            ryba = Nowa(korzen, "Ryba pod powierzchnia", rybaSprite, -997).sr;
            ryba.transform.localScale = Vector3.one * 0.7f;
            if (MapaWiatr.Instancja) MapaWiatr.Instancja.Tonuj(korzen.gameObject);
            var gra = MapaGra.Instancja;
            if (gra) { gra.Podlaczono += DodajMotyle; gra.Podlaczono += DodajKrolika; }
            if (gra && gra.Gotowa) { DodajMotyle(); DodajKrolika(); }
        }

        void DodajKrolika()
        {
            var gra = MapaGra.Instancja;
            if (krolik || !gra || !gra.Ogrod || !gra.Ogrod.visitor) return;
            var magazyn = new GameObject("Magazyn królika");
            magazyn.SetActive(false);
            var kopia = Instantiate(gra.Ogrod.visitor.gameObject, magazyn.transform);
            foreach (var mb in kopia.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(mb);
            foreach (var c in kopia.GetComponentsInChildren<Collider2D>(true)) DestroyImmediate(c);
            kopia.name = "Królik z deszczu (na mapie)";
            if (MapaWiatr.Instancja) MapaWiatr.Instancja.Tonuj(kopia);
            kopia.SetActive(false);
            kopia.transform.SetParent(transform, false);
            Destroy(magazyn);
            SetLayer(kopia.transform, 0);
            krolik = kopia.transform;
            krolik.localRotation = Quaternion.identity;
            krolik.localScale = Vector3.one;
            var r = krolik.GetComponentsInChildren<SpriteRenderer>(true);
            float h = 0.3f;
            if (r.Length > 0) { var b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds); h = Mathf.Max(0.01f, b.size.y); }
            krolik.localScale = Vector3.one * (0.15f / h);
            foreach (var x in r) x.sortingOrder = MapaObiekt.Kolejnosc(krolikMiejsce.y, 8.36f) + (x.sortingOrder % 10);
        }

        public bool KrolikTrafiony(Vector2 p)
        {
            if (!krolik || !krolik.gameObject.activeSelf || krolikOdejscie >= 0f) return false;
            var c = (Vector2)krolik.position + Vector2.up * 0.08f;
            if ((p - c).sqrMagnitude > 0.16f * 0.16f) return false;
            var g = MapaGra.Instancja ? MapaGra.Instancja.Ogrod : null;
            if (g) g.ClaimGuest();
            krolikOdejscie = 0f;
            return true;
        }

        void OnDestroy()
        {
            var gra = MapaGra.Instancja;
            if (gra) { gra.Podlaczono -= DodajMotyle; gra.Podlaczono -= DodajKrolika; }
            ZwolnijGrafike(rybaSprite);
            ZwolnijGrafike(ptakSiedzacySprite);
        }

        // Motyle nad polem kwiatów: kopie oryginalnego motyla ogrodu (animacja skrzydeł),
        // własna trasa po polu (GardenButterfly lata nad rabatami gracza).
        void DodajMotyle()
        {
            if (motyle.Length > 0 || pole.width <= 0) return;
            var wzor = FindAnyObjectByType<GardenButterfly>();
            if (!wzor) return;
            motyle = new Motyl[motyli];
            for (int i = 0; i < motyli; i++)
            {
                var kopia = Instantiate(wzor.gameObject, transform);
                kopia.name = "Motyl nad polem kwiatów";
                Destroy(kopia.GetComponent<GardenButterfly>());
                // Kopia nie dziedziczy skali rodzica wzoru w ogrodzie, więc dopasowujemy ją osobno (MapaSkala).
                MapaSkala.DopasujSzerokosc(kopia.transform, kopia.GetComponentsInChildren<SpriteRenderer>(true), MapaSkala.RozpietoscMotyla);
                if (MapaWiatr.Instancja) MapaWiatr.Instancja.Tonuj(kopia);
                SetLayer(kopia.transform, 0);
                var p = new Vector3(Random.Range(pole.xMin, pole.xMax), Random.Range(pole.yMin, pole.yMax), 0);
                kopia.transform.position = p;
                var anim = kopia.GetComponent<Animator>();
                if (anim) anim.SetBool("Flying", true);
                motyle[i] = new Motyl { t = kopia.transform, p = p, cel = p, czas = 1f, anim = anim };
            }
        }

        static void SetLayer(Transform t, int warstwa)
        {
            t.gameObject.layer = warstwa;
            foreach (Transform c in t) SetLayer(c, warstwa);
        }

        static Czastka Nowa(Transform rodzic, string nazwa, Sprite s, int kolejnosc)
        {
            var go = new GameObject(nazwa);
            go.transform.SetParent(rodzic, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = kolejnosc;
            go.SetActive(nazwa == "Pszczoła");
            return new Czastka { t = go.transform, sr = sr, zycie = 1f, wiek = 1f };
        }

        // Iskry i podskok tabliczki po zakupie miejsca.
        public void Odblokowanie(MapaMiejsce m)
        {
            if (!m) return;
            Vector3 c = m.tabliczka ? m.tabliczka.bounds.center : (Vector3)m.obszar.center;
            for (int i = 0; i < 16; i++)
            {
                ref var s = ref iskry[iskraNast];
                iskraNast = (iskraNast + 1) % Iskry;
                float a = i / 16f * Mathf.PI * 2f;
                s.p = c;
                s.v = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.8f + 0.4f, 0) * Random.Range(0.5f, 0.9f);
                s.wiek = 0f;
                s.zycie = Random.Range(0.6f, 0.9f);
                s.rozmiar = Random.Range(0.05f, 0.09f);
                s.sr.color = new Color(1f, 0.9f, 0.45f, 1f);
                s.t.gameObject.SetActive(true);
            }
            if (m.tabliczka)
            {
                var dotyk = GetComponent<MapaDotyk>();
                if (dotyk) dotyk.Bujnij(m.tabliczka.transform);
            }
        }

        // Potrząśnięte drzewo: kilka liści (albo płatków kwitnącego) z korony, opadają wirując.
        public void Liscie(Bounds korona, Color kolor, int ile, int kolejnosc)
        {
            for (int i = 0; i < ile; i++)
            {
                ref var d = ref drobinki[drobNast];
                drobNast = (drobNast + 1) % Drobinki;
                d.p = new Vector3(korona.center.x + Random.Range(-0.7f, 0.7f) * korona.extents.x,
                                  korona.center.y + Random.Range(-0.1f, 0.6f) * korona.extents.y, 0);
                d.v = new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(0.02f, 0.12f), 0);
                d.wiek = 0f;
                d.zycie = Random.Range(1.0f, 1.6f);
                d.rozmiar = Random.Range(0.022f, 0.032f);
                d.faza = Random.value * 6.28f;
                d.rodzaj = 0;
                float j = Random.Range(0.85f, 1.15f);
                d.kolor = new Color(kolor.r * j, kolor.g * j, kolor.b * j, 1f);
                d.sr.sortingOrder = kolejnosc + 5;
                d.t.gameObject.SetActive(true);
            }
        }

        // Bujnięty budynek albo skrzynia: obłoczek kurzu u podstawy.
        public void Kurz(Vector3 podstawa, float szerokosc, int kolejnosc)
        {
            for (int i = 0; i < 5; i++)
            {
                ref var d = ref drobinki[drobNast];
                drobNast = (drobNast + 1) % Drobinki;
                d.p = podstawa + new Vector3(Random.Range(-0.45f, 0.45f) * szerokosc, Random.Range(0f, 0.02f), 0);
                d.v = new Vector3(Mathf.Sign(d.p.x - podstawa.x) * Random.Range(0.04f, 0.1f), Random.Range(0.02f, 0.06f), 0);
                d.wiek = 0f;
                d.zycie = Random.Range(0.45f, 0.7f);
                d.rozmiar = Random.Range(0.03f, 0.05f);
                d.rodzaj = 1;
                d.kolor = new Color(0.93f, 0.85f, 0.7f, 0.55f);
                d.sr.sortingOrder = kolejnosc + 1;
                d.t.gameObject.SetActive(true);
            }
        }

        // Dotknięta woda: dwa rozchodzące się kręgi.
        public void Fala(Vector3 p)
        {
            for (int i = 0; i < 2; i++)
            {
                ref var f = ref fale[falaNast];
                falaNast = (falaNast + 1) % Fale;
                f.p = p;
                f.wiek = -i * 0.18f;
                f.zycie = 0.95f;
                f.rozmiar = 0.15f + i * 0.04f;
                f.t.position = p;
                f.t.localScale = Vector3.zero;
                f.t.gameObject.SetActive(true);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime, t = Time.time;
            for (int i = 0; i < Drobinki; i++)
            {
                ref var d = ref drobinki[i];
                if (d.wiek >= d.zycie) continue;
                d.wiek += dt;
                float k = d.wiek / d.zycie;
                if (d.rodzaj == 0)
                {
                    d.v.y = Mathf.Max(-0.22f, d.v.y - 0.45f * dt);
                    d.p += d.v * dt;
                    d.t.position = d.p + new Vector3(Mathf.Sin(d.wiek * 5f + d.faza) * 0.025f, 0, 0);
                    d.t.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(d.wiek * 4f + d.faza) * 70f);
                    d.t.localScale = new Vector3(d.rozmiar, d.rozmiar * 0.55f, 1f) / 0.32f;
                    var c = d.kolor; c.a = k < 0.7f ? 1f : (1f - k) / 0.3f; d.sr.color = c;
                }
                else
                {
                    d.p += d.v * dt;
                    d.v *= 1f - 3f * dt;
                    d.t.position = d.p;
                    d.t.localRotation = Quaternion.identity;
                    d.t.localScale = Vector3.one * (d.rozmiar * (0.6f + k * 1.4f)) / 0.32f;
                    var c = d.kolor; c.a *= 1f - k; d.sr.color = c;
                }
                if (d.wiek >= d.zycie) d.t.gameObject.SetActive(false);
            }
            for (int i = 0; i < Fale; i++)
            {
                ref var f = ref fale[i];
                if (!f.t.gameObject.activeSelf) continue;
                f.wiek += dt;
                if (f.wiek < 0f) continue;
                float k = f.wiek / f.zycie;
                f.t.localScale = new Vector3(1f, 0.55f, 1f) * (0.02f + k * f.rozmiar) / 0.64f;
                f.sr.color = new Color(1f, 1f, 1f, 0.7f * (1f - k));
                if (k >= 1f) f.t.gameObject.SetActive(false);
            }
            // Dym bierze jeden wspolny podmuch na klatke, ten sam lagodny wzor co shader.
            var wiatrDymu = MapaWiatr.Instancja;
            float dryfDymu = wiatrDymu ? wiatrDymu.PodmuchDymu : 0.035f;
            float dymUstep = 1f - Mathf.Exp(-dt * 1.6f);
            // Dym: co ~0,55 s nowy kłąb z każdego komina, unosi się i rozwiewa z wiatrem.
            for (int i = 0; i < kominy.Length; i++)
            {
                dymCzas[i] -= dt;
                if (dymCzas[i] > 0f) continue;
                dymCzas[i] = Random.Range(0.45f, 0.7f);
                ref var d = ref dym[dymNast];
                dymNast = (dymNast + 1) % Dymy;
                d.p = new Vector3(kominy[i].x + Random.Range(-0.01f, 0.01f), kominy[i].y, 0);
                d.v = new Vector3(Random.Range(0.02f, 0.05f), Random.Range(0.11f, 0.16f), 0);
                d.wiek = 0f;
                d.zycie = Random.Range(2.6f, 3.4f);
                d.rozmiar = Random.Range(0.05f, 0.07f);
                d.t.gameObject.SetActive(true);
            }
            for (int i = 0; i < Dymy; i++)
            {
                ref var d = ref dym[i];
                if (d.wiek >= d.zycie) continue;
                d.wiek += dt;
                float k = d.wiek / d.zycie;
                d.p += d.v * dt;
                d.v.x = Mathf.Lerp(d.v.x, dryfDymu + 0.014f * k, dymUstep);
                d.t.position = d.p;
                d.t.localScale = Vector3.one * (d.rozmiar + k * 0.16f) / 0.32f;
                d.sr.color = new Color(0.97f, 0.96f, 0.94f, 0.55f * Mathf.Sin(Mathf.Min(1f, k * 3f) * Mathf.PI * 0.5f) * (1f - k));
                if (d.wiek >= d.zycie) d.t.gameObject.SetActive(false);
            }
            for (int i = 0; i < Iskry; i++)
            {
                ref var s = ref iskry[i];
                if (s.wiek >= s.zycie) continue;
                s.wiek += dt;
                s.v.y -= 1.2f * dt;
                s.p += s.v * dt;
                s.t.position = s.p;
                float k = s.wiek / s.zycie;
                s.t.localScale = Vector3.one * s.rozmiar * (1f - k * 0.5f) / 0.24f;
                s.t.localRotation = Quaternion.Euler(0, 0, s.wiek * 360f);
                var c = s.sr.color; c.a = 1f - k; s.sr.color = c;
                if (s.wiek >= s.zycie) s.t.gameObject.SetActive(false);
            }
            // Pszczoły: ósemki wokół ula z drganiem skrzydeł.
            for (int i = 0; i < pszczoly.Length; i++)
            {
                ref var b = ref pszczoly[i];
                float f = t * b.tempo + b.faza;
                b.t.position = b.srodek + new Vector3(Mathf.Sin(f) * b.promien, Mathf.Sin(f * 2f) * b.promien * 0.45f + 0.05f + Mathf.Sin(t * 13f + b.faza) * 0.006f, 0);
                b.t.localScale = new Vector3(Mathf.Cos(f) > 0 ? 0.6f : -0.6f, 0.6f, 1f);
            }
            // Motyle: krótkie przeloty między kwiatami pola, czasem przysiadają.
            for (int i = 0; i < motyle.Length; i++)
            {
                ref var m = ref motyle[i];
                if (!m.t) continue;
                if (m.odpoczynek > 0f) { m.odpoczynek -= dt; if (m.odpoczynek <= 0f && m.anim) m.anim.SetBool("Flying", true); continue; }
                m.czas += dt / 1.6f;
                if (m.czas >= 1f)
                {
                    m.p = m.t.position;
                    m.cel = new Vector3(Random.Range(pole.xMin, pole.xMax), Random.Range(pole.yMin, pole.yMax), 0);
                    m.czas = 0f;
                    if (Random.value < 0.35f) { m.odpoczynek = Random.Range(1f, 2.5f); if (m.anim) m.anim.SetBool("Flying", false); }
                }
                float e = m.czas * m.czas * (3f - 2f * m.czas);
                m.t.position = Vector3.Lerp(m.p, m.cel, e) + Vector3.up * Mathf.Sin(m.czas * Mathf.PI) * 0.12f;
            }
            // Ptaki: klucz przelatuje nad lasem co kilkanaście sekund.
            ptakiWiek += dt;
            if (ptakiWiek > ptakiZa && kamera)
            {
                ptakiWiek = 0f;
                ptakiZa = Random.Range(14f, 26f);
                float h = kamera.orthographicSize, w = h * kamera.aspect;
                var c = kamera.transform.position;
                bool wPrawo = Random.value < 0.5f;
                ptakiStart = new Vector3(c.x + (wPrawo ? -w - 0.4f : w + 0.4f), c.y + Random.Range(0.35f, 0.85f) * h, 0);
                ptakiKierunek = new Vector3(wPrawo ? 1f : -1f, Random.Range(-0.15f, 0.15f), 0).normalized * (2f * w + 0.8f) / 9f;
                for (int i = 0; i < ptaki.Length; i++) ptaki[i].gameObject.SetActive(true);
            }
            if (ptaki != null && ptakiWiek < 9.5f)
            {
                for (int i = 0; i < ptaki.Length; i++)
                {
                    float rzad = (i + 1) / 2;
                    float bok = i == 0 ? 0 : (i % 2 == 0 ? 1 : -1);
                    var off = new Vector3(-Mathf.Sign(ptakiKierunek.x) * rzad * 0.13f, bok * rzad * 0.09f, 0);
                    ptaki[i].position = ptakiStart + ptakiKierunek * ptakiWiek + off;
                    float skrzydla = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 9f + i));
                    ptaki[i].localScale = new Vector3(0.5f, 0.5f * skrzydla, 1f);
                }
            }
            else if (ptaki != null && ptaki.Length > 0 && ptaki[0].gameObject.activeSelf)
                for (int i = 0; i < ptaki.Length; i++) ptaki[i].gameObject.SetActive(false);
            // Łódka kołysze się na wodzie.
            if (lodka)
            {
                lodka.localPosition = lodkaPoz + new Vector3(0, Mathf.Sin(t * 1.3f) * 0.008f, 0);
                lodka.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.9f) * 1.4f);
            }
            DrobneZycie(dt, t);
            AktualizujKrolika(dt);
            Deszcz(dt);
        }

        // Publiczne wejscia prezentacyjne pozwalaja sprawdzic caly cykl bez losowego czekania.
        public void PokazRybe()
        {
            if (!ryba || rybaWiek >= 0f || !isActiveAndEnabled) return;
            rybaWiek = 0f;
            LiczbaPojawienRyby++;
            // Prepare before activation: no white one-frame flash at the origin.
            ryba.transform.position = (LiczbaPojawienRyby & 1) == 0
                ? new Vector3(3.875f, -4.28f, 0) : new Vector3(3.795f, -4.08f, 0);
            ryba.color = new Color(.22f, .43f, .49f, 0f);
            ryba.gameObject.SetActive(true);
        }

        public void PrzestraszPtaka()
        {
            if (!ptakNaPlocie || !isActiveAndEnabled) return;
            ptakCykl = 12f;
            if (!ptakLeci) LiczbaPrzelotowPtaka++;
            ptakLeci = true;
        }

        void DrobneZycie(float dt, float czas)
        {
            if (ryba)
            {
                if (rybaWiek < 0f)
                {
                    rybaZa -= dt;
                    if (rybaZa <= 0f) PokazRybe();
                }
                else
                {
                    rybaWiek += dt;
                    float k = Mathf.Clamp01(rybaWiek / 2.8f);
                    // Oba konce i lagodny luk leza w masce stawu (850,1244)->(858,1264).
                    var a = new Vector3(3.795f, -4.08f, 0);
                    var b = new Vector3(3.875f, -4.28f, 0);
                    if ((LiczbaPojawienRyby & 1) == 0) { var tmp = a; a = b; b = tmp; }
                    ryba.transform.position = Vector3.Lerp(a, b, k) + Vector3.left * Mathf.Sin(k * Mathf.PI) * 0.015f;
                    var kierunek = b - a;
                    ryba.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(kierunek.y, kierunek.x) * Mathf.Rad2Deg);
                    ryba.color = new Color(0.22f, 0.43f, 0.49f, Mathf.Sin(k * Mathf.PI) * 0.4f);
                    if (k >= 1f)
                    {
                        Fala(ryba.transform.position);
                        ryba.gameObject.SetActive(false);
                        rybaWiek = -1f;
                        rybaZa = 13f;
                        LiczbaPrzeplyniecRyby++;
                    }
                }
            }
            if (!ptakNaPlocie) return;
            float poprzedni = ptakCykl;
            ptakCykl = Mathf.Repeat(ptakCykl + dt, 20f);
            bool lot = ptakCykl >= 12f && ptakCykl < 16.2f;
            if (poprzedni < 12f && ptakCykl >= 12f) LiczbaPrzelotowPtaka++;
            ptakLeci = lot;
            if (lot)
            {
                ptakNaPlocie.sprite = ptak;
                ptakNaPlocie.color = new Color(0.28f, 0.24f, 0.20f, 0.94f);
                float k = (ptakCykl - 12f) / 4.2f;
                // Lagodny luk wraca dokladnie na to samo miejsce na slupku.
                ptakNaPlocie.transform.position = ptakZerdz + new Vector3(-Mathf.Sin(k * Mathf.PI) * 0.7f,
                    Mathf.Sin(k * Mathf.PI) * 0.5f + Mathf.Sin(k * Mathf.PI * 2f) * 0.05f, 0);
                ptakNaPlocie.transform.localScale = new Vector3(k < 0.5f ? -0.85f : 0.85f,
                    0.45f + Mathf.Abs(Mathf.Sin(czas * 12f)) * 0.4f, 1);
                ptakNaPlocie.transform.localRotation = Quaternion.identity;
            }
            else
            {
                ptakNaPlocie.sprite = ptakSiedzacySprite;
                ptakNaPlocie.color = Color.white;
                ptakNaPlocie.transform.position = ptakZerdz;
                ptakNaPlocie.transform.localScale = Vector3.one * 0.85f;
                ptakNaPlocie.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(czas * 2.4f) * 1.5f);
            }
        }

        void OnDisable()
        {
            if (ryba) ryba.gameObject.SetActive(false);
            if (ptakNaPlocie) ptakNaPlocie.gameObject.SetActive(false);
            rybaWiek = -1f;
            rybaZa = 4.5f;
            ptakCykl = 0f;
            ptakLeci = false;
        }

        void OnEnable()
        {
            if (ptakNaPlocie) ptakNaPlocie.gameObject.SetActive(true);
        }

        static void ZwolnijGrafike(Sprite sprite)
        {
            if (!sprite) return;
            var tekstura = sprite.texture;
            Destroy(sprite);
            if (tekstura) Destroy(tekstura);
        }

        void AktualizujKrolika(float dt)
        {
            if (!krolik) return;
            var gra = MapaGra.Instancja;
            bool jest = gra && gra.Gotowa && gra.Ogrod && gra.Ogrod.visitor && gra.Ogrod.visitor.gameObject.activeSelf;
            if (krolikOdejscie >= 0f)
            {
                // Po prezencie królik odskakuje w krzaki.
                krolikOdejscie += dt;
                float k = krolikOdejscie / 0.7f;
                krolik.position = (Vector3)krolikMiejsce + new Vector3(k * 0.5f, Mathf.Sin(k * Mathf.PI) * 0.12f, 0);
                if (k >= 1f) { krolik.gameObject.SetActive(false); krolikOdejscie = -1f; }
                return;
            }
            if (krolik.gameObject.activeSelf != jest) { krolik.gameObject.SetActive(jest); krolikWiek = 0f; }
            if (!jest) return;
            krolikWiek += dt;
            float cykl = krolikWiek % 2.8f;
            float skok = cykl < 0.75f ? Mathf.Sin(cykl / 0.75f * Mathf.PI) : 0f;
            krolik.position = (Vector3)krolikMiejsce + Vector3.up * skok * 0.08f;
        }

        // Deszcz z systemu pogody NativeGarden (przycisk „Deszcz” w HUD).
        void Deszcz(float dt)
        {
            var gra = MapaGra.Instancja;
            bool pada = gra && gra.Gotowa && gra.Ogrod && gra.Ogrod.IsRaining;
            var wiatr = MapaWiatr.Instancja;
            if (wiatr) wiatr.Pogoda(pada);
            deszcz = Mathf.MoveTowards(deszcz, pada ? 1f : 0f, dt * 0.8f);
            if (!kamera || krople == null) return;
            int ile = Mathf.RoundToInt(deszcz * Krople);
            float h = kamera.orthographicSize, w = h * kamera.aspect;
            var c = kamera.transform.position;
            float skala = h / 4.3f;
            for (int i = 0; i < Krople; i++)
            {
                bool akt = i < ile;
                if (krople[i].gameObject.activeSelf != akt)
                {
                    krople[i].gameObject.SetActive(akt);
                    if (akt) kroplePoz[i] = new Vector3(Random.Range(-w, w), Random.Range(-h, h), 0);
                }
                if (!akt) continue;
                var p = kroplePoz[i];
                p += new Vector3(-0.6f, -7.5f, 0) * dt * skala;
                if (p.y < -h) p = new Vector3(Random.Range(-w, w + 1f), h + Random.Range(0f, 0.5f), 0);
                if (p.x < -w - 0.2f) p.x += 2f * w + 0.3f;
                kroplePoz[i] = p;
                krople[i].position = new Vector3(c.x + p.x, c.y + p.y, 0);
                krople[i].localScale = Vector3.one * skala;
            }
        }

        // --- Sprite'y generowane raz (miękkie, bez twarzy, kontur #5c3d2e gdzie widać) ---

        static Sprite Okrag(int n, float miekkosc)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = Mathf.Clamp01((1f - d) / miekkosc);
                px[y * n + x] = new Color(1, 1, 1, a * a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        // Cienki pierścień z miękkimi brzegami (krąg na wodzie).
        static Sprite Pierscien(int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.85f) / 0.12f);
                px[y * n + x] = new Color(1, 1, 1, a * a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite Gwiazdka(int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Abs(x - c) / c, dy = Mathf.Abs(y - c) / c;
                float krzyz = Mathf.Max(Mathf.Clamp01(1 - dx * 5) * Mathf.Clamp01(1 - dy), Mathf.Clamp01(1 - dy * 5) * Mathf.Clamp01(1 - dx));
                float srodek = Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy) * 2f);
                px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(krzyz + srodek));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite Kreska()
        {
            const int w = 3, h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color(1, 1, 1, (x == 1 ? 1f : 0.35f) * (y / (float)h));
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite Ptak()
        {
            const int w = 16, h = 8;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int x = 0; x < w; x++)
            {
                // Sylwetka „v”: dwa skrzydła z lekkim łukiem.
                float u = Mathf.Abs(x - 7.5f) / 7.5f;
                int y = Mathf.RoundToInt(2 + u * 4.5f - u * u * 1.5f);
                for (int dy = 0; dy < 2; dy++)
                {
                    int yy = Mathf.Clamp(y + dy, 0, h - 1);
                    px[yy * w + x] = new Color32(255, 255, 255, 255);
                }
            }
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite RybiCien()
        {
            const int w = 32, h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x - 18f) / 11f, dy = (y - 7.5f) / 5f;
                float body = Mathf.Clamp01((1f - dx * dx - dy * dy) * 3f);
                float tail = x >= 2 && x <= 10 ? Mathf.Clamp01(1f - Mathf.Abs(y - 7.5f) / (6f - x * 0.45f)) : 0f;
                px[y * w + x] = new Color(1, 1, 1, Mathf.Max(body, tail));
            }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 200f);
        }

        static Sprite PtakSiedzacy()
        {
            const int w = 64, h = 48;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            var kontur = new Color32(92, 61, 46, 255);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float xx = x * 0.5f, yy = y * 0.5f;
                float dx = (xx - 14f) / 8f, dy = (yy - 11f) / 6f;
                float hx = (xx - 21f) / 4.3f, hy = (yy - 16f) / 4.3f;
                float body = dx * dx + dy * dy, head = hx * hx + hy * hy;
                Color32 c = new Color32(0, 0, 0, 0);
                if (body <= 1.08f || head <= 1.12f) c = kontur;
                if (body < 0.84f || head < 0.78f) c = new Color32(127, 151, 159, 255);
                if (body < 0.8f && xx > 15 && yy < 13) c = new Color32(218, 145, 77, 255);
                if (xx > 23.5f && xx < 28f && Mathf.Abs(yy - 16f) < (28f - xx) * 0.35f) c = kontur;
                if (xx > 2 && xx < 9 && Mathf.Abs(yy - 10) < (9f - xx) * 0.43f) c = kontur;
                if (yy > 1.2f && yy < 6 && (Mathf.Abs(xx - 13) < 0.6f || Mathf.Abs(xx - 18) < 0.6f)) c = kontur;
                if ((xx - 22f) * (xx - 22f) + (yy - 17f) * (yy - 17f) < 0.5f) c = kontur;
                px[y * w + x] = c;
            }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.45f, 0.04f), 400f);
        }

        static Sprite Pszczola()
        {
            const int n = 12;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            var braz = new Color32(92, 61, 46, 255);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x - 5.5f) / 4.2f, dy = (y - 4.5f) / 3f;
                float body = dx * dx + dy * dy;
                Color32 c = new Color32(0, 0, 0, 0);
                if (body <= 1f) c = (x % 3 == 0) ? braz : new Color32(250, 200, 60, 255);
                if (body > 0.8f && body <= 1.15f) c = braz;
                // Skrzydła nad tułowiem (jasne, półprzezroczyste).
                float wx = (x - 5.5f) / 3f, wy = (y - 8.5f) / 2.2f;
                if (c.a == 0 && wx * wx + wy * wy <= 1f) c = new Color32(235, 245, 255, 190);
                px[y * n + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 200f);
        }
    }
}
