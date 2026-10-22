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
    // Zwrot (18.10.2026): znak skali X zmienia się w połowie obrotu, a szerokość nie spada poniżej
    // SzerokoscMinObrotu (bez 1–2 klatek „kreski”); lekkie uniesienie w obrocie, stopy na ziemi.
    public sealed class MapaNpc : MonoBehaviour
    {
        public string wzor;
        public Vector2[] trasa = new Vector2[0];
        public Vector2[] postoje = new Vector2[0];
        // Wysokość postaci w kadrze: ≈ MapaSkala.WzrostPostaciWGrze (wysokość drzwi z kapeluszem, czytelna na telefonie).
        public float wysokosc = 0.42f;
        public float predkosc = 0.22f;
        // Szkielet chodzi z naturalną kadencją: krótkie nogi chibi nie nadążą za 0,22 j/s bez podskoku,
        // więc postać idzie nie szybciej niż długość cyklu × kadencja / 2 (krok 3 planu szkieletu).
        public float PredkoscChodu => Postac3D ? Mathf.Min(predkosc, Postac3D.PredkoscNaturalna)
            : szkielet && szkielet.Gotowy ? Mathf.Min(predkosc, szkielet.PredkoscNaturalna) : predkosc;
        // Czas pełnego zwrotu (s) i najmniejsza szerokość postaci w jego połowie.
        public float czasObrotu = 0.18f;
        public const float SzerokoscMinObrotu = 0.58f;
        [TextArea] public string powitanie = "";
        public bool otwieraRozmowe;
        // T14: Basia zza płotu — pierwsza klientka; dotyk otwiera stragan.
        public bool otwieraStragan;

        public Transform Postac { get; private set; }
        // Postać 3D (MapaPostac3D, Tools/Postacie3D), gdy jest model; wtedy bez kopii płaskiej postaci i szkieletu 2D.
        public MapaPostac3D Postac3D { get; private set; }
        // Liczba rendererów kopii z grafiką w stylu mapy (MapaPostacieMapy); kontrola w MapaScenariusz.
        public int GrafikMapy { get; private set; }
        public bool Idzie { get; private set; }
        Animator anim;
        SortingGroup grupa;
        int kierunek = 1;
        float postoj;
        Vector3 skala, poz;
        bool maChod, maPowitanie;
        string czynnosc;
        // Czas całego gestu (klip + przejścia) i powitania: postój trwa co najmniej tyle, więc postać
        // nie rusza w środku gestu (Basia szła ze sztywną ręką bukietu; plan szkieletu 20.10, pkt 1).
        float czasCzynnosci, czasPowitania;
        const float PrzejsciaGestu = .25f;
        static readonly int StanIdle = Animator.StringToHash("Idle");
        // BlendTree motyla Zdzisława (ZdzislawActivities) wskazuje SourceResidentCutout/… bez Visuals/,
        // więc na kopii nic się nie rusza, a postać zamiera na ~4,6 s (plan szkieletu, pkt 2).
        // Do czasu kopii klipów dla mapy ten wyzwalacz nie jest czynnością postoju.
        static readonly string[] CzynnosciBezRuchu = { "ObserveButterfly" };
        const float GoraMapy = 8.36f;
        // Wygładzona trasa, długości łuku do kolejnych punktów i miejsca postojów (na łuku).
        Vector2[] droga = new Vector2[0];
        float[] dlug = new float[0];
        float[] przystanki = new float[0];
        float s, v, zwrot = 1f, zwrotCel = 1f, fazaKroku;
        float poczatkoweS, poczatkowyPostoj;
        int poczatkowyKierunek;
        bool poczatekZnany;
        MapaNpc[] sasiedzi = new MapaNpc[0];
        int priorytet;
        Vector2 kierunekTrasy = Vector2.right, odsuniecie;
        float witanie;
        Transform lewaGrafika, prawaGrafika;
        MapaNpcSzkielet szkielet;
        Vector3 lewaPoz, prawaPoz;
        Quaternion lewaRot, prawaRot;
        float ruchNog, stopaLokalna, szerokoscObrotu = 1f;
        public MapaNpcSzkielet Szkielet => szkielet;
        public bool MaRuchNog => Postac3D || szkielet && szkielet.Gotowy || lewaGrafika && prawaGrafika;
        public float KatLewejNogi => Postac3D ? Postac3D.KatLewejNogi : szkielet && szkielet.Gotowy ? szkielet.KatLewejNogi
            : lewaGrafika ? Mathf.DeltaAngle(0f, (Quaternion.Inverse(lewaRot) * lewaGrafika.localRotation).eulerAngles.z) : 0f;
        public float KatPrawejNogi => Postac3D ? Postac3D.KatPrawejNogi : szkielet && szkielet.Gotowy ? szkielet.KatPrawejNogi
            : prawaGrafika ? Mathf.DeltaAngle(0f, (Quaternion.Inverse(prawaRot) * prawaGrafika.localRotation).eulerAngles.z) : 0f;
        public Vector2 PozycjaPodstawy => poz;
        public Vector2 SrodekDotyku => (Vector2)poz + Vector2.up * wysokosc * 0.5f;
        public int KolejnoscDotyku => grupa ? grupa.sortingOrder : MapaObiekt.Kolejnosc(poz.y, GoraMapy);
        // Odległość względem wielkości postaci: większy prostokąt nie przejmuje sąsiada.
        public float OdlegloscDotyku(Vector2 punkt) => (punkt - SrodekDotyku).sqrMagnitude / Mathf.Max(0.000001f, wysokosc * wysokosc);
        public int KierunekPatrzenia => Postac3D ? (Mathf.Sin(Postac3D.Kierunek * Mathf.Deg2Rad) > 0f ? -1 : 1)
            : Postac ? (Postac.localScale.x < 0f ? -1 : 1) : 0;
        // Szerokość względem bazowej (1 = bez obrotu) i czy postać jest w trakcie zwrotu.
        public float SzerokoscObrotu => Postac3D ? 1f : szerokoscObrotu;
        public bool Obraca => Postac3D ? Postac3D.Obraca : Mathf.Abs(zwrot) < 0.999f;
        SpriteRenderer cien;
        static Sprite cienSprite;
        // Cień kontaktowy: alfa ≤ 0,28 (biblia r.8; Docs/Plan/PlanSceny/assety.json, cien_standard.alfa_max).
        const float AlfaCienia = 0.28f;

        // Odczyt na żądanie scenariusza, bez zbierania próbek ani alokacji w Update.
        // tempo i bok to bieżąca propozycja UnikajSasiadow, nie historia ostatniej klatki.
        public readonly struct StanDiagnostyczny
        {
            public readonly string wzor, najblizszy;
            public readonly bool aktywny, maPostac, postacAktywna, maNogi, idzie, poczatekZnany;
            public readonly Vector2 poz, srodekDotyku, kierunekTrasy, odsuniecie, proponowanyBok;
            public readonly float s, dlugosc, v, postoj, tempo, dystansSasiada, nastepnyPostoj, poczatkoweS, poczatkowyPostoj;
            public readonly int kierunek, priorytet, kolejnosc, poczatkowyKierunek;

            internal StanDiagnostyczny(MapaNpc n)
            {
                wzor = n.wzor; aktywny = n.isActiveAndEnabled; maPostac = n.Postac;
                postacAktywna = n.Postac && n.Postac.gameObject.activeInHierarchy;
                maNogi = n.MaRuchNog; idzie = n.Idzie;
                poz = n.poz; srodekDotyku = n.SrodekDotyku; kierunekTrasy = n.kierunekTrasy; odsuniecie = n.odsuniecie;
                s = n.s; dlugosc = n.dlug.Length > 0 ? n.dlug[n.dlug.Length - 1] : 0f;
                v = n.v; postoj = n.postoj; kierunek = n.kierunek; priorytet = n.priorytet; kolejnosc = n.KolejnoscDotyku;
                tempo = n.UnikajSasiadow(out var bok); proponowanyBok = bok;
                nastepnyPostoj = n.przystanki.Length > 0 && n.dlug.Length > 0 ? n.NastepnyPostoj() : 0f;
                poczatekZnany = n.poczatekZnany; poczatkoweS = n.poczatkoweS;
                poczatkowyKierunek = n.poczatkowyKierunek; poczatkowyPostoj = n.poczatkowyPostoj;
                najblizszy = null; dystansSasiada = float.PositiveInfinity;
                foreach (var inny in n.sasiedzi)
                {
                    if (!inny || inny == n || !inny.Postac || !inny.isActiveAndEnabled) continue;
                    float d = Vector2.Distance(n.poz, inny.poz);
                    if (d < dystansSasiada) { dystansSasiada = d; najblizszy = inny.wzor; }
                }
            }

            public override string ToString() => System.FormattableString.Invariant($"{wzor}: active={aktywny}, postac={maPostac}/{postacAktywna}, rig={maNogi}, idzie={idzie}, poz=({poz.x:F6},{poz.y:F6}), s={s:F6}/{dlugosc:F6}, v={v:F6}, postoj={postoj:F6}, kierunek={kierunek}, wektor=({kierunekTrasy.x:F6},{kierunekTrasy.y:F6}), bok=({odsuniecie.x:F6},{odsuniecie.y:F6}), tempo={tempo:F6}, propozycjaBoku=({proponowanyBok.x:F6},{proponowanyBok.y:F6}), stop={nastepnyPostoj:F6}, sasiad={najblizszy ?? "brak"}, dystans={dystansSasiada:F6}, priorytet={priorytet}, kolejnosc={kolejnosc}, startZnany={poczatekZnany}, startS={poczatkoweS:F6}, startKierunek={poczatkowyKierunek}, startPostoj={poczatkowyPostoj:F6}");
        }

        public StanDiagnostyczny Diagnoza() => new StanDiagnostyczny(this);
        public string DiagnostykaRuchu() => Diagnoza().ToString();

        void Start()
        {
            sasiedzi = transform.parent ? transform.parent.GetComponentsInChildren<MapaNpc>(true) : new[] { this };
            for (int i = 0; i < sasiedzi.Length; i++) if (sasiedzi[i] == this) priorytet = i;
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
            // Postać 3D z modelu (Tools/Postacie3D), gdy jest: bryła obracana w pełnym kole zamiast kopii płaskiej
            // postaci z ogrodu ze szkieletem 2D (decyzja właściciela 21.10). Trasa, postoje, unikanie i dotyk bez zmian.
            if (MapaPostac3D.Ma(wzor) && (Postac3D = MapaPostac3D.Zbuduj(wzor, transform, wysokosc)))
            {
                Postac = Postac3D.transform;
                grupa = Postac3D.gameObject.AddComponent<SortingGroup>();
                czasPowitania = MapaPostac3D.CzasPowitania;
                ZbudujTrase();
                return;
            }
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
            // Grafiki w stylu mapy (kontur, światło, stawy bez szwów) przed skalą i szkieletem; T02 bez zmian.
            GrafikMapy = MapaPostacieMapy.Podmien(kopia.transform);
            UstawSpoczynekWizualu(kopia.transform);
            foreach (var mb in kopia.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(mb);
            foreach (var c in kopia.GetComponentsInChildren<Collider2D>(true)) DestroyImmediate(c);
            kopia.SetActive(true);
            kopia.transform.SetParent(transform, false);
            if (MapaWiatr.Instancja) MapaWiatr.Instancja.Tonuj(kopia);
            Destroy(magazyn);
            UstawWarstwe(kopia.transform, 0);
            Postac = kopia.transform;
            Postac.localRotation = Quaternion.identity;
            PrzygotujAnimator(kopia.GetComponent<Animator>());
            // Skala do wysokości docelowej (z granic sprite'ów).
            Postac.localScale = Vector3.one;
            var b = Granice(Postac);
            float h = Mathf.Max(0.01f, b.size.y);
            Postac.localScale = Vector3.one * (wysokosc / h);
            skala = Postac.localScale;
            // Stopy względem pivota (świat przy skali lokalnej 1): skalowanie Y nie odrywa ich od ziemi.
            stopaLokalna = b.min.y - Postac.position.y;
            // Animator nadal posiada kosci left/right-leg (Halina ma tam stale krzywe).
            // Ruch dodajemy na ich grafice, zachowujac sciezki i kanal Animatora.
            foreach (var t in Postac.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "left-leg") lewaGrafika = t.Find("art");
                else if (t.name == "right-leg") prawaGrafika = t.Find("art");
            }
            if (lewaGrafika) { lewaPoz = lewaGrafika.localPosition; lewaRot = lewaGrafika.localRotation; }
            if (prawaGrafika) { prawaPoz = prawaGrafika.localPosition; prawaRot = prawaGrafika.localRotation; }
            grupa = kopia.GetComponent<SortingGroup>();
            if (!grupa) grupa = kopia.AddComponent<SortingGroup>();
            ZbudujTrase();
            // Dopiero po usunięciu skryptów starego świata: SpriteSkin też jest MonoBehaviour.
            szkielet = gameObject.AddComponent<MapaNpcSzkielet>();
            szkielet.Podlacz(this);
        }

        // Wspólne dla postaci 3D i płaskiej: start na trasie (bez wchodzenia w sąsiada) i cień pod stopami.
        void ZbudujTrase()
        {
            Wygladz();
            s = Random.Range(0f, dlug[dlug.Length - 1]);
            // Nie zaczynamy sesji wewnatrz juz utworzonej postaci na wspolnej sciezce.
            for (int proba = 0; proba < 12; proba++)
            {
                bool wolne = true;
                foreach (var n in sasiedzi)
                    if (n && n != this && n.Postac && ((Vector2)n.poz - Punkt(s)).sqrMagnitude < Mathf.Pow(Mathf.Max(wysokosc, n.wysokosc) * 0.65f, 2f)) { wolne = false; break; }
                if (wolne) break;
                s = Mathf.Repeat(s + 0.37f, Mathf.Max(0.001f, dlug[dlug.Length - 1]));
            }
            kierunek = Random.value < 0.5f ? 1 : -1;
            poz = Punkt(s);
            kierunekTrasy = KierunekDrogi();
            if (Postac3D) Postac3D.UstawPozycje(poz);
            else Postac.position = poz;
            postoj = Random.Range(0.5f, 2f);
            poczatkoweS = s; poczatkowyKierunek = kierunek; poczatkowyPostoj = postoj; poczatekZnany = true;
            // Miękki cień pod stopami (osobny obiekt: nie podskakuje z postacią).
            var go = new GameObject("Cień postaci");
            go.transform.SetParent(transform, false);
            cien = go.AddComponent<SpriteRenderer>();
            cien.sprite = CienSprite();
            cien.color = new Color(0.12f, 0.09f, 0.05f, AlfaCienia);
            go.transform.localScale = new Vector3(wysokosc * 0.62f, wysokosc * 0.17f, 1f) * 100f / 64f;
            if (MapaWiatr.Instancja) MapaWiatr.Instancja.Tonuj(go);
        }

        // Oddech i podskok CozyProceduralAnimator źródła (skala Visuals do 0,8%) nie mogą zostać zamrożone
        // w kopii: trafiłyby do kości Hip/Spine i zmieniały długości w świecie w każdej sesji (pkt 5).
        // Spoczynek Visuals w scenie ogrodu to pozycja 0, brak obrotu i skala 1 dla wszystkich trzech postaci.
        public static void UstawSpoczynekWizualu(Transform postac)
        {
            var wizual = postac ? postac.Find("Visuals") : null;
            if (!wizual) return;
            wizual.localPosition = Vector3.zero;
            wizual.localRotation = Quaternion.identity;
            wizual.localScale = Vector3.one;
        }

        // Najdłuższy klip kontrolera, którego nazwa zawiera nazwę wyzwalacza (np. Greet → *_Greeting).
        public static float DlugoscKlipu(Animator a, string nazwa)
        {
            float dl = 0f;
            var kontroler = a ? a.runtimeAnimatorController : null;
            if (kontroler)
                foreach (var k in kontroler.animationClips)
                    if (k && k.name.Contains(nazwa)) dl = Mathf.Max(dl, k.length);
            return dl;
        }

        void PrzygotujAnimator(Animator a)
        {
            anim = a;
            if (!anim) return;
            anim.cullingMode = AnimatorCullingMode.CullCompletely;
            // Oryginalne kontrolery mają „Greet” i własne czynności; chód bywa tylko proceduralny.
            foreach (var par in anim.parameters)
            {
                if (par.name == "Walking") maChod = true;
                else if (par.name == "Greet") maPowitanie = true;
                else if (par.type == AnimatorControllerParameterType.Trigger && czynnosc == null
                    && System.Array.IndexOf(CzynnosciBezRuchu, par.name) < 0) czynnosc = par.name;
            }
            czasCzynnosci = czynnosc != null ? DlugoscKlipu(anim, czynnosc) + PrzejsciaGestu : 0f;
            czasPowitania = maPowitanie ? DlugoscKlipu(anim, "Greet") + PrzejsciaGestu : 0f;
        }

        void ZacznijCzynnosc()
        {
            anim.SetTrigger(czynnosc);
            postoj = Mathf.Max(postoj, czasCzynnosci);
        }

        // Przed ruszeniem Animator ma być w Idle (wzór: GardenResidentActivity, zniknięcie bukietu).
        // Idle i Greeting Basi same kluczują m_Enabled rąk, więc przerwany gest nie zostawia ukrytej ręki.
        void WrocDoIdle()
        {
            if (!anim || !anim.isActiveAndEnabled || !anim.HasState(0, StanIdle)) return;
            if (czynnosc != null) anim.ResetTrigger(czynnosc);
            if (maPowitanie) anim.ResetTrigger("Greet");
            bool idle = anim.IsInTransition(0) ? anim.GetNextAnimatorStateInfo(0).shortNameHash == StanIdle
                : anim.GetCurrentAnimatorStateInfo(0).shortNameHash == StanIdle;
            if (!idle) anim.CrossFadeInFixedTime(StanIdle, .22f, 0);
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

        // Wzrost postaci w świecie z granic jej sprite'ów albo wierzchołków bryły 3D (kontrola skali w MapaScenariusz).
        public float ZmierzonaWysokosc => Postac3D && Postac3D.Obraz ? Postac3D.GraniceBryly().size.y : Postac ? Granice(Postac).size.y : 0f;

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
            var c = SrodekDotyku;
            return Mathf.Abs(p.x - c.x) < wysokosc * 0.45f && Mathf.Abs(p.y - c.y) < wysokosc * 0.6f;
        }

        // Dotknięcie: postać zatrzymuje się i wita (animacja Greet).
        public void Przywitaj()
        {
            var gra = MapaGra.Instancja;
            Vector2 gracz = gra && gra.kamera ? (Vector2)gra.kamera.transform.position : (Vector2)poz + Vector2.right;
            Przywitaj(gracz);
        }

        public void Przywitaj(Vector2 punktGracza)
        {
            if (!Postac) return;
            Idzie = false;
            v = 0f;
            postoj = Mathf.Max(2.5f, czasPowitania);
            witanie = postoj;
            float dx = punktGracza.x - poz.x;
            if (Mathf.Abs(dx) > 0.01f) zwrotCel = Mathf.Sign(dx);
            if (anim && maChod) anim.SetBool("Walking", false);
            if (anim && maPowitanie) anim.SetTrigger("Greet");
            if (Postac3D) Postac3D.Przywitaj(punktGracza - (Vector2)poz);
        }

        Vector2 KierunekDrogi()
        {
            Vector2 d = Punkt(s + kierunek * 0.06f) - Punkt(s - kierunek * 0.06f);
            return d.sqrMagnitude > 0.000001f ? d.normalized : kierunekTrasy;
        }

        // Najostrzejszy zakręt drogi do 0,2 j. przed postacią, w stopniach obrotu postaci 3D (w układzie ziemi, KatKierunku)
        // na jednostkę drogi w kadrze. Zakręt w głąb kadru jest na ziemi do 4× ciaśniejszy niż w kadrze.
        float ZakretDrogi()
        {
            float kat = MapaPostac3D.KatKierunku(kierunekTrasy), max = 0f;
            for (int i = 1; i <= 4; i++)
            {
                float d = i * 0.05f;
                Vector2 r = Punkt(s + kierunek * (d + 0.06f)) - Punkt(s + kierunek * (d - 0.06f));
                if (r.sqrMagnitude > 1e-10f) max = Mathf.Max(max, Mathf.Abs(Mathf.DeltaAngle(kat, MapaPostac3D.KatKierunku(r))) / d);
            }
            return max;
        }

        float UnikajSasiadow(out Vector2 bok)
        {
            bok = Vector2.zero;
            float tempo = 1f;
            float bliskiDystans = float.PositiveInfinity, odstepBliskiego = 0f;
            Vector2 odBliskiego = Vector2.zero;
            foreach (var n in sasiedzi)
            {
                if (!n || n == this || !n.Postac || !n.isActiveAndEnabled) continue;
                Vector2 delta = (Vector2)n.poz - (Vector2)poz;
                float d = delta.magnitude;
                float odstep = Mathf.Max(wysokosc, n.wysokosc) * 0.55f;
                if (d >= odstep * 3.2f) continue;
                if (d < odstep * 1.5f && d < bliskiDystans && d > 0.00001f)
                {
                    bliskiDystans = d;
                    odstepBliskiego = odstep;
                    odBliskiego = -delta / d;
                }
                float zgodnosc = Vector2.Dot(kierunekTrasy, n.kierunekTrasy);
                if (zgodnosc < -0.25f)
                {
                    // Mijanie bokiem: przeciwne kierunki wybieraja przeciwne boki,
                    // wiec nie staja bez konca twarza w twarz na tej samej trasie.
                    float sila = Mathf.Clamp01((odstep * 3.2f - d) / (odstep * 1.7f));
                    bok += new Vector2(-kierunekTrasy.y, kierunekTrasy.x) * (odstep * 0.62f * sila);
                }
                else if (Vector2.Dot(delta, kierunekTrasy) > 0f && (zgodnosc > 0.5f || priorytet > n.priorytet))
                {
                    float wBok = Mathf.Abs(delta.x * kierunekTrasy.y - delta.y * kierunekTrasy.x);
                    if (wBok < odstep) tempo = Mathf.Min(tempo, Mathf.Clamp01((d - odstep * 1.1f) / odstep));
                }
            }
            if (bliskiDystans < float.PositiveInfinity)
            {
                // Na zakręcie prostopadłe do tras boki mogą nadal kierować obie postacie
                // w ten sam styk. Obracamy cel w stronę wolną od najbliższego sąsiada,
                // zachowując dotychczasowy limit i szybkość odsuwania oraz strażnik odstępu.
                Vector2 lewo = new Vector2(-kierunekTrasy.y, kierunekTrasy.x);
                // Dokładnie współliniowa para potrzebuje wyboru strony, aby nie cofała się
                // symetrycznie wzdłuż tras. Mały skręt zachowuje stronę zwykłego mijania.
                if (Mathf.Abs(Vector2.Dot(odBliskiego, lewo)) < 0.01f)
                    odBliskiego = (odBliskiego + lewo * 0.25f).normalized;
                // Od 1,5 do 1 odstępu cel przechodzi płynnie z mijania bokiem w odsunięcie od sąsiada. Przełączenie na
                // progu (22.10.2026) przerzucało cel między przeciwnymi stronami, gdy para stała na granicy: postać 3D
                // obracała się krokami w miejscu, jadąc 0,3 j/s po gruncie, i podparta stopa wychodziła poza zasięg nogi.
                float waga = Mathf.Clamp01((odstepBliskiego * 1.5f - bliskiDystans) / (odstepBliskiego * 0.5f));
                bok = Vector2.Lerp(bok, odBliskiego * (wysokosc * 0.36f), waga);
            }
            bok = Vector2.ClampMagnitude(bok, wysokosc * 0.36f);
            return tempo;
        }

        bool ZblizaZaBardzo(Vector2 cel, Vector2 przed)
        {
            foreach (var n in sasiedzi)
            {
                if (!n || n == this || !n.Postac || !n.isActiveAndEnabled) continue;
                float odstep = Mathf.Max(wysokosc, n.wysokosc) * 0.55f;
                float d = (cel - (Vector2)n.poz).sqrMagnitude;
                if (d < odstep * odstep && d < (przed - (Vector2)n.poz).sqrMagnitude - 0.0000001f) return true;
            }
            return false;
        }

        void Update() => Krok(Time.deltaTime);

        // Ten sam krok używany przez Update i deterministyczny test ruchu na prawdziwych trasach.
        void Krok(float dt)
        {
            if (!Postac || droga.Length < 2 || dt <= 0f) return;
            float poprzednieS = s;
            Vector2 poprzednieOdsuniecie = odsuniecie;
            Vector2 poprzedniaPoz = poz;
            kierunekTrasy = KierunekDrogi();
            float tempo = UnikajSasiadow(out var bok);
            // Witająca gracza postać stoi: nie odsuwa się od sąsiada (postać 3D dreptałaby w bok, płaska jechałaby).
            // Postać 3D odsuwa się z prędkością 0,16 j/s po gruncie (w pionie kadru 3,9× wolniej): 0,16 j/s w pionie kadru
            // to 0,62 j/s po ziemi, 2,6× naturalnego tempa — kroki w miejscu nie nadążały i podparta stopa wychodziła poza
            // zasięg nogi (poślizg w PlayMode, gdy trasy Haliny i Basi się spotykają; Tools/Postacie3D/podglad/sasiedzi).
            // Najwyżej połowa tempa, za którym nadążą stopy (MaxOdsunieciaGruntu), a marsz po trasie dostaje resztę.
            float dryf = 0f;
            if (witanie > 0f) witanie -= dt;
            else if (!Postac3D) odsuniecie = Vector2.MoveTowards(odsuniecie, bok, dt * 0.16f);
            else
            {
                odsuniecie = Vector2.MoveTowards(odsuniecie, bok,
                    dt * Mathf.Min(0.16f, Postac3D.MaxOdsunieciaGruntu) / MapaPostac3D.WspolczynnikGruntu(bok - odsuniecie));
                Vector2 przesuw = odsuniecie - poprzednieOdsuniecie;
                dryf = przesuw.magnitude * MapaPostac3D.WspolczynnikGruntu(przesuw) / dt;
            }
            float pred = PredkoscChodu;
            // Postać 3D: w głąb kadru wolniej (stopy nadążają po gruncie, SkalaPredkosci), a po zwrocie trasy rusza
            // dopiero zwrócona w jej stronę (najpierw obrót krokami w miejscu, GotowoscDoMarszu).
            if (Postac3D) pred *= Postac3D.SkalaPredkosci(kierunekTrasy, pred, dryf);
            float przysp = pred / 0.35f;   // ~0,35 s do pełnej prędkości i do zatrzymania
            if (Postac3D)
                pred = Mathf.Min(pred, MapaPostac3D.MaxObrotWMarszu / Mathf.Max(1e-3f, ZakretDrogi())) * Postac3D.GotowoscDoMarszu(kierunekTrasy);
            if (postoj > 0f)
            {
                postoj -= dt;
                v = 0f;
                if (postoj <= 0f) WrocDoIdle();
            }
            else
            {
                float cel = NastepnyPostoj();
                float dist = Mathf.Abs(cel - s);
                // Hamowanie przed postojem: prędkość, z której zdąży się zatrzymać.
                float vMax = Mathf.Min(pred * tempo, Mathf.Sqrt(2f * przysp * dist) + 0.01f);
                v = Mathf.MoveTowards(v, vMax, przysp * dt);
                float krok = v * dt;
                if (dist <= krok + 0.0005f)
                {
                    s = cel;
                    v = 0f;
                    bool koniec = cel <= 0f || cel >= dlug[dlug.Length - 1];
                    postoj = koniec ? Random.Range(3f, 7f) : Random.Range(1.5f, 4f);
                    if (koniec) kierunek = -kierunek;
                    if (anim && czynnosc != null && Random.value < 0.6f) ZacznijCzynnosc();
                    else if (Postac3D && Random.value < 0.6f) postoj = Mathf.Max(postoj, Postac3D.ZacznijCzynnosc());
                }
                else s += kierunek * krok;
            }
            Vector2 proponowana = Punkt(s) + odsuniecie;
            if (ZblizaZaBardzo(proponowana, poprzedniaPoz))
            {
                s = poprzednieS;
                v = 0f;
                proponowana = Punkt(s) + odsuniecie;
                if (ZblizaZaBardzo(proponowana, poprzedniaPoz))
                {
                    odsuniecie = poprzednieOdsuniecie;
                    proponowana = poprzedniaPoz;
                }
            }
            bool idzie = v > 0.01f;
            if (idzie != Idzie)
            {
                Idzie = idzie;
                if (anim && maChod) anim.SetBool("Walking", idzie);
            }
            poz = proponowana;
            float podskok = 0f;
            if (Postac3D)
            {
                // Bryła sama obraca się w kierunku marszu (pełne koło) i animuje kroki; stopy w poz.
                Postac3D.UstawPozycje(poz);
                Postac3D.Animuj(v, (Vector2)poz - poprzedniaPoz, dt, postoj > 0f ? Vector2.zero : kierunekTrasy);
            }
            else
            {
                // Obrót tylko przy wyraźnym ruchu w bok (6 cm przed siebie) — bez migotania na zakrętach.
                float dx = kierunekTrasy.x * 0.06f;
                if (Idzie && Mathf.Abs(dx) > 0.012f) zwrotCel = Mathf.Sign(dx);
                zwrot = Mathf.MoveTowards(zwrot, zwrotCel, dt * 2f / Mathf.Max(0.02f, czasObrotu));
                // |zwrot| 1→0→1: szerokość 1 → min → 1, znak zmienia się w połowie (bez zerowej szerokości).
                float u = Mathf.Abs(zwrot);
                float gladko = u * u * (3f - 2f * u);
                szerokoscObrotu = Mathf.Lerp(SzerokoscMinObrotu, 1f, gladko);
                float znak = zwrot < 0f || (zwrot == 0f && zwrotCel < 0f) ? -1f : 1f;
                float uniesienie = 1f + 0.035f * (1f - gladko);
                float k = pred > 0f ? v / pred : 0f;
                ruchNog = Mathf.MoveTowards(ruchNog, maChod ? 0f : k, dt * 6f);
                fazaKroku += dt * k * Mathf.PI * 2f * 1.7f;   // ~1,7 kroku na sekundę przy pełnej prędkości
                float krokS = Mathf.Abs(Mathf.Sin(fazaKroku));
                podskok = krokS * wysokosc * 0.028f * k;
                float sp = 1f + (krokS - 0.5f) * 0.03f * k;  // lekkie rozciągnięcie w kroku
                float skalaY = skala.y * sp * uniesienie;
                // Stopy zostają w poz (+ krok): kompensujemy przesunięcie od skalowania wokół pivota.
                Postac.position = poz + Vector3.up * (podskok + stopaLokalna * (skala.y - skalaY));
                Postac.localScale = new Vector3(Mathf.Abs(skala.x) * znak * szerokoscObrotu * (2f - sp), skalaY, skala.z);
                Postac.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(fazaKroku) * 1.4f * k);
                if (szkielet && szkielet.Gotowy)
                {
                    // Root jest punktem gruntu. Ruch bioder/kolan/stóp należy do kości, nie całej wycinanki.
                    szerokoscObrotu = Mathf.Lerp(.9f, 1f, gladko);
                    Postac.localScale = new Vector3(Mathf.Abs(skala.x) * znak * szerokoscObrotu, skala.y, skala.z);
                    Postac.localRotation = Quaternion.identity;
                    // A5 ma przezroczysty margines pod butami. Stopy, nie brzeg canvasa, stają przy cieniu.
                    Postac.position = poz - szkielet.OdsuniecieStop;
                    podskok = 0f;
                }
            }
            int kol = MapaObiekt.Kolejnosc(poz.y, GoraMapy);
            if (grupa) grupa.sortingOrder = kol;
            if (cien)
            {
                cien.transform.position = poz + Vector3.up * 0.004f;
                cien.sortingOrder = kol - 1;
                // W podskoku cień trochę jaśnieje (ten sam ułamek co dotąd, ~5% w najwyższym kroku).
                cien.color = new Color(0.12f, 0.09f, 0.05f, AlfaCienia * (1f - podskok * 6.67f));
            }
        }

        void LateUpdate()
        {
            if (Postac3D || szkielet && szkielet.Gotowy) return;
            if (!MaRuchNog) return;
            float kat = Mathf.Sin(fazaKroku) * 4.5f * ruchNog;
            var lewy = Quaternion.Euler(0, 0, kat);
            var prawy = Quaternion.Euler(0, 0, -kat);
            // Obrot grafiki wokol pivota kosci, bez nadpisywania animowanej kosci.
            lewaGrafika.localRotation = lewy * lewaRot;
            lewaGrafika.localPosition = lewy * lewaPoz;
            prawaGrafika.localRotation = prawy * prawaRot;
            prawaGrafika.localPosition = prawy * prawaPoz;
        }

        void OnDisable()
        {
            Idzie = false;
            v = 0f;
            if (Postac3D) Postac3D.Zatrzymaj();
            if (anim && maChod) anim.SetBool("Walking", false);
            if (szkielet) szkielet.Wstrzymaj();
            ruchNog = 0f;
            if (lewaGrafika) { lewaGrafika.localRotation = lewaRot; lewaGrafika.localPosition = lewaPoz; }
            if (prawaGrafika) { prawaGrafika.localRotation = prawaRot; prawaGrafika.localPosition = prawaPoz; }
        }
    }
}
