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
        // Granice mapy w świecie — kamera nigdy nie pokazuje pustki poza zdjęciem.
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
        float aspekt;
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
                    float przed = Vector2.Distance(a.position - a.deltaPosition, b.position - b.deltaPosition);
                    float teraz = Vector2.Distance(a.position, b.position);
                    if (przed > 1f) Przybliz(teraz / przed, (a.position + b.position) * 0.5f);
                }
                przeciaganie = true;
                return;
            }
            if (Input.GetMouseButtonDown(0))
            {
                start = ostatni = Input.mousePosition;
                czasDotyku = Time.unscaledTime;
                zablokowane = NadUi(Input.touchCount > 0 ? Input.GetTouch(0).fingerId : -1);
                przeciaganie = false;
            }
            if (Input.GetMouseButton(0) && !zablokowane)
            {
                Vector2 p = Input.mousePosition;
                if (Vector2.Distance(p, start) > Screen.dpi * 0.06f + 8f) przeciaganie = true;
                if (przeciaganie)
                {
                    animuje = false;
                    Przesun(p - ostatni);
                }
                ostatni = p;
            }
            if (Input.GetMouseButtonUp(0) && !zablokowane && !przeciaganie && Time.unscaledTime - czasDotyku < 0.5f)
            {
                Vector3 w = cam.ScreenToWorldPoint(new Vector3(start.x, start.y, -transform.position.z));
                Dotknieto?.Invoke(new Vector2(w.x, w.y));
            }
            float kolko = Input.mouseScrollDelta.y;
            if (!NadUi() && Mathf.Abs(kolko) > 0.01f) Przybliz(Mathf.Exp(kolko * 0.12f), Input.mousePosition);
        }

        public void Przesun(Vector2 deltaEkranu)
        {
            float jednostka = 2f * cam.orthographicSize / Mathf.Max(1, Screen.height);
            transform.position -= new Vector3(deltaEkranu.x * jednostka, deltaEkranu.y * jednostka, 0);
            Ogranicz();
        }

        public void Przybliz(float wspolczynnik, Vector2 punktEkranu)
        {
            if (float.IsNaN(wspolczynnik) || float.IsInfinity(wspolczynnik) || wspolczynnik <= 0) return;
            animuje = false;
            Vector3 przed = cam.ScreenToWorldPoint(new Vector3(punktEkranu.x, punktEkranu.y, -transform.position.z));
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize / wspolczynnik, najblizej, Najdalej);
            Vector3 po = cam.ScreenToWorldPoint(new Vector3(punktEkranu.x, punktEkranu.y, -transform.position.z));
            transform.position += new Vector3(przed.x - po.x, przed.y - po.y, 0);
            Ogranicz();
        }

        void Ogranicz()
        {
            float h = cam.orthographicSize, w = h * cam.aspect;
            Vector3 p = transform.position;
            p.x = granice.width > 2 * w ? Mathf.Clamp(p.x, granice.xMin + w, granice.xMax - w) : granice.center.x;
            p.y = granice.height > 2 * h ? Mathf.Clamp(p.y, granice.yMin + h, granice.yMax - h) : granice.center.y;
            transform.position = p;
        }
    }
}
