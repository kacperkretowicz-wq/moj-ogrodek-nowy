using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Ember.Mapa
{
    // Kamera mapy: dotknięcie wybiera, przeciąganie przesuwa, szczypanie/kółko przybliża.
    // Dwa kadry: „Ogród” (ekran gracza — środek mapy z domem i 6 rabatami) i „Mapa” (całość).
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-40)]
    public sealed class MapaKamera : MonoBehaviour
    {
        // Granice calego wypelnionego tla (zdjecie i pasy lasu), nigdy pustki.
        public Rect granice = new Rect(-4.705f, -8.36f, 9.41f, 16.72f);
        // Kadr ekranu gracza (ogród przy domu).
        public Rect ogrod = new Rect(-2.0f, -1.6f, 4.2f, 4.3f);
        public float najblizej = 1.2f;
        public float czasPrzejscia = 0.45f;
        public bool startWOgrodzie = true;

        public event Action<Vector2> Dotknieto;
        public bool WOgrodzie { get; private set; }

        Camera cam;
        Vector2 start, ostatni;
        float czasDotyku;
        bool przeciaganie, zablokowane;
        bool gestAktywny;
        float aspekt;
        Vector2 predkosc;
        Vector3 predkoscPowrotu;
        float ostatniRuchCzas, ostatniTapCzas = -10f;
        Vector2 ostatniTap;
        MapaMiejsce[] miejsca = new MapaMiejsce[0];
        public Vector2 PredkoscBezwladnosci => predkosc;
        public Vector2 WychylenieGumki => (Vector2)(transform.position - OgraniczonaPozycja(transform.position, true));
        // Animacja przejścia.
        bool animuje;
        float t0, rozmiar0, rozmiar1;
        Vector3 poz0, poz1;

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            aspekt = cam.aspect;
            if (startWOgrodzie) UstawOgrod(true); else UstawMape(true);
        }

        void Start() => miejsca = FindObjectsByType<MapaMiejsce>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        void OnDisable()
        {
            predkosc = Vector2.zero;
            predkoscPowrotu = Vector3.zero;
            gestAktywny = przeciaganie = false;
            ostatniTapCzas = -10f;
        }

        float Najdalej => Mathf.Min(granice.height / 2f, granice.width / (2f * Mathf.Max(0.1f, cam.aspect)));

        public void UstawMape(bool natychmiast = false)
        {
            WOgrodzie = false;
            Przejdz(new Vector3(granice.center.x, granice.center.y, transform.position.z), Najdalej, natychmiast);
        }

        public void UstawOgrod(bool natychmiast = false)
        {
            WOgrodzie = true;
            float r = Mathf.Max(ogrod.height / 2f, ogrod.width / (2f * Mathf.Max(0.1f, cam.aspect)));
            Przejdz(new Vector3(ogrod.center.x, ogrod.center.y, transform.position.z), r, natychmiast);
        }

        public void PokazPunkt(Vector2 punkt, float rozmiar)
        {
            Przejdz(new Vector3(punkt.x, punkt.y, transform.position.z), rozmiar, false);
        }

        void Przejdz(Vector3 cel, float rozmiar, bool natychmiast)
        {
            predkosc = Vector2.zero;
            predkoscPowrotu = Vector3.zero;
            gestAktywny = false;
            rozmiar = Mathf.Clamp(rozmiar, najblizej, Najdalej);
            if (natychmiast)
            {
                animuje = false;
                cam.orthographicSize = rozmiar;
                transform.position = cel;
                Ogranicz();
                return;
            }
            animuje = true;
            t0 = Time.unscaledTime;
            rozmiar0 = cam.orthographicSize;
            rozmiar1 = rozmiar;
            poz0 = transform.position;
            poz1 = cel;
        }

        static bool NadUi(int palec = -1)
        {
            return EventSystem.current && EventSystem.current.IsPointerOverGameObject(palec);
        }

        void Update()
        {
            if (!Mathf.Approximately(aspekt, cam.aspect))
            {
                aspekt = cam.aspect;
                cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, najblizej, Najdalej);
                Ogranicz();
            }
            if (animuje)
            {
                float u = Mathf.Clamp01((Time.unscaledTime - t0) / Mathf.Max(0.01f, czasPrzejscia));
                float e = u * u * (3f - 2f * u);
                cam.orthographicSize = Mathf.Lerp(rozmiar0, rozmiar1, e);
                transform.position = Vector3.Lerp(poz0, poz1, e);
                Ogranicz();
                if (u >= 1f) animuje = false;
            }

            if (Input.touchCount > 1)
            {
                var a = Input.GetTouch(0);
                var b = Input.GetTouch(1);
                if (!NadUi(a.fingerId) && !NadUi(b.fingerId))
                {
                    Szczyp(a.position - a.deltaPosition, b.position - b.deltaPosition, a.position, b.position);
                }
                gestAktywny = false;
                zablokowane = przeciaganie = true;
                predkosc = Vector2.zero;
                return;
            }
            if (Input.GetMouseButtonDown(0))
            {
                RozpocznijGest(Input.mousePosition, NadUi(Input.touchCount > 0 ? Input.GetTouch(0).fingerId : -1));
            }
            if (Input.GetMouseButton(0)) PrzeciagnijGest(Input.mousePosition, Time.unscaledDeltaTime);
            if (Input.GetMouseButtonUp(0))
            {
                ZakonczGest(Input.mousePosition, NadUi(Input.touchCount > 0 ? Input.GetTouch(0).fingerId : -1));
            }
            float kolko = Input.mouseScrollDelta.y;
            if (!NadUi() && Mathf.Abs(kolko) > 0.01f) Przybliz(Mathf.Exp(kolko * 0.12f), Input.mousePosition);
            if (!gestAktywny && !animuje) PlynPoPuszczeniu(Time.unscaledDeltaTime);
        }

        // Te same sciezki sluza dotykowi i scenariuszom QA, bez symulowania Input.
        public void RozpocznijGest(Vector2 punktEkranu, bool nadUi = false)
        {
            start = ostatni = punktEkranu;
            czasDotyku = ostatniRuchCzas = Time.unscaledTime;
            gestAktywny = true;
            zablokowane = nadUi;
            przeciaganie = false;
            predkosc = Vector2.zero;
            predkoscPowrotu = Vector3.zero;
            if (!nadUi) animuje = false;
            else ostatniTapCzas = -10f;
        }

        public void PrzeciagnijGest(Vector2 punktEkranu, float dt)
        {
            if (!gestAktywny || zablokowane) return;
            if ((punktEkranu - start).sqrMagnitude > Mathf.Pow(Screen.dpi * 0.06f + 8f, 2f)) przeciaganie = true;
            if (przeciaganie)
            {
                Vector3 przed = transform.position;
                Przesun(punktEkranu - ostatni);
                if ((punktEkranu - ostatni).sqrMagnitude > 0.01f)
                {
                    var v = (Vector2)(transform.position - przed) / Mathf.Max(0.001f, dt);
                    predkosc = Vector2.Lerp(predkosc, Vector2.ClampMagnitude(v, 12f), 0.65f);
                    ostatniRuchCzas = Time.unscaledTime;
                }
                else predkosc *= Mathf.Exp(-12f * Mathf.Max(0f, dt));
            }
            ostatni = punktEkranu;
        }

        public void ZakonczGest(Vector2 punktEkranu, bool nadUi = false)
        {
            if (!gestAktywny) return;
            gestAktywny = false;
            if (zablokowane || nadUi) { predkosc = Vector2.zero; return; }
            if (przeciaganie)
            {
                ostatniTapCzas = -10f;
                if (Time.unscaledTime - ostatniRuchCzas > 0.12f) predkosc = Vector2.zero;
                return;
            }
            if (Time.unscaledTime - czasDotyku >= 0.5f) return;
            Vector3 w = cam.ScreenToWorldPoint(new Vector3(punktEkranu.x, punktEkranu.y, -transform.position.z));
            float promien = Mathf.Max(24f, Mathf.Min(cam.pixelWidth, cam.pixelHeight) * 0.04f);
            bool pierwszenstwo = MapaGra.Instancja && MapaGra.Instancja.CzyPriorytetDotyku(w);
            if (!pierwszenstwo && Time.unscaledTime - ostatniTapCzas < 0.3f && (punktEkranu - ostatniTap).sqrMagnitude < promien * promien)
            {
                ostatniTapCzas = -10f;
                PodwojneStukniecie(w);
            }
            else
            {
                ostatniTapCzas = Time.unscaledTime;
                ostatniTap = punktEkranu;
                Dotknieto?.Invoke(w);
            }
        }

        public void PodwojneStukniecie(Vector2 punktSwiata)
        {
            MapaMiejsce najblizsze = null;
            float odleglosc = float.MaxValue;
            foreach (var m in miejsca)
            {
                if (!m || m.Stan == MapaStan.Las) continue;
                float d = (m.obszar.center - punktSwiata).sqrMagnitude;
                if (m.obszar.Contains(punktSwiata)) d *= 0.1f;
                if (d < odleglosc) { odleglosc = d; najblizsze = m; }
            }
            float zasieg = Mathf.Max(0.6f, cam.orthographicSize * 0.35f);
            Vector2 cel = najblizsze && odleglosc < zasieg * zasieg ? najblizsze.obszar.center : punktSwiata;
            WOgrodzie = false;
            PokazPunkt(cel, Mathf.Max(najblizej, Mathf.Min(2.6f, cam.orthographicSize * 0.65f)));
        }

        public void Przesun(Vector2 deltaEkranu)
        {
            animuje = false;
            float jednostka = 2f * cam.orthographicSize / Mathf.Max(1, cam.pixelHeight);
            var p = transform.position - new Vector3(deltaEkranu.x * jednostka, deltaEkranu.y * jednostka, 0);
            var twarde = GraniceSrodka(false);
            var miekkie = GraniceSrodka(true);
            p.x = Gumka(p.x, miekkie.xMin, miekkie.xMax, twarde.xMin, twarde.xMax);
            p.y = Gumka(p.y, miekkie.yMin, miekkie.yMax, twarde.yMin, twarde.yMax);
            transform.position = p;
        }

        public void Przybliz(float wspolczynnik, Vector2 punktEkranu)
        {
            PrzyblizPomiedzy(wspolczynnik, punktEkranu, punktEkranu);
        }

        public void Szczyp(Vector2 poprzedniA, Vector2 poprzedniB, Vector2 a, Vector2 b)
        {
            float przed = Vector2.Distance(poprzedniA, poprzedniB);
            float teraz = Vector2.Distance(a, b);
            if (przed <= 1f || teraz <= 1f) return;
            gestAktywny = false;
            przeciaganie = true;
            ostatniTapCzas = -10f;
            PrzyblizPomiedzy(teraz / przed, (poprzedniA + poprzedniB) * 0.5f, (a + b) * 0.5f);
        }

        void PrzyblizPomiedzy(float wspolczynnik, Vector2 przedEkran, Vector2 poEkran)
        {
            if (float.IsNaN(wspolczynnik) || float.IsInfinity(wspolczynnik) || wspolczynnik <= 0) return;
            animuje = false;
            predkosc = Vector2.zero;
            predkoscPowrotu = Vector3.zero;
            Vector3 przed = cam.ScreenToWorldPoint(new Vector3(przedEkran.x, przedEkran.y, -transform.position.z));
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize / wspolczynnik, najblizej, Najdalej);
            Vector3 po = cam.ScreenToWorldPoint(new Vector3(poEkran.x, poEkran.y, -transform.position.z));
            transform.position += new Vector3(przed.x - po.x, przed.y - po.y, 0);
            Ogranicz();
        }

        void PlynPoPuszczeniu(float dt)
        {
            dt = Mathf.Min(0.05f, dt);
            Vector3 p = transform.position;
            Vector3 cel = OgraniczonaPozycja(p, true);
            if ((cel - p).sqrMagnitude > 0.000001f)
            {
                transform.position = Vector3.SmoothDamp(p, cel, ref predkoscPowrotu, 0.16f, Mathf.Infinity, dt);
                predkosc *= Mathf.Exp(-12f * dt);
            }
            else
            {
                predkoscPowrotu = Vector3.zero;
                transform.position += new Vector3(predkosc.x, predkosc.y, 0) * dt;
                predkosc *= Mathf.Exp(-5f * dt);
                if (predkosc.sqrMagnitude < 0.00001f) predkosc = Vector2.zero;
            }
            Ogranicz();
        }

        // Miekki pas lezy WEWNATRZ tekstur: na pelnej szerokosci nie ma bocznego
        // overscrollu, bo pipeline ma wypelniony las tylko nad/pod zdjeciem.
        Rect GraniceSrodka(bool miekkie)
        {
            float h = cam.orthographicSize, w = h * cam.aspect;
            float dx = Mathf.Max(0f, granice.width * 0.5f - w), dy = Mathf.Max(0f, granice.height * 0.5f - h);
            if (miekkie) { dx -= Mathf.Min(0.28f, dx * 0.2f); dy -= Mathf.Min(0.28f, dy * 0.2f); }
            return Rect.MinMaxRect(granice.center.x - dx, granice.center.y - dy, granice.center.x + dx, granice.center.y + dy);
        }

        Vector3 OgraniczonaPozycja(Vector3 p, bool miekkie)
        {
            var r = GraniceSrodka(miekkie);
            return new Vector3(Mathf.Clamp(p.x, r.xMin, r.xMax), Mathf.Clamp(p.y, r.yMin, r.yMax), p.z);
        }

        static float Gumka(float v, float min, float max, float twardyMin, float twardyMax)
        {
            if (v < min)
            {
                float pas = min - twardyMin;
                return pas > 0.0001f ? min - pas * (1f - Mathf.Exp(-(min - v) / pas)) : min;
            }
            if (v > max)
            {
                float pas = twardyMax - max;
                return pas > 0.0001f ? max + pas * (1f - Mathf.Exp(-(v - max) / pas)) : max;
            }
            return v;
        }

        void Ogranicz() => transform.position = OgraniczonaPozycja(transform.position, false);
    }
}
