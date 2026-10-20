using UnityEngine;

namespace Ember.Mapa
{
    // Jedna ogrzana para grafik na istniejacym HUD. Stan uprawy nalezy do NativeGarden;
    // ta warstwa obserwuje tylko zakonczone sadzenie i nigdy nie zmienia zapisu.
    [DisallowMultipleComponent]
    public sealed class MapaSadzenie : MonoBehaviour
    {
        public const float Czas = 0.76f;
        public const float KontaktNasiona = 0.48f;
        MapaGra gra;
        NativeGarden ogrod;
        RectTransform kanwa, uklad;
        UnityEngine.UI.Image lopatka, nasiono;
        MapaRabata rabata;
        long cykl;
        int klatkaStartu = -1;
        float wiek = Czas;
        bool slucha;

        public int LiczbaSadzen { get; private set; }
        public bool Trwa => rabata && wiek < Czas;
        public float Wiek => wiek;
        public bool LopatkaWidoczna => lopatka && lopatka.enabled && uklad.gameObject.activeInHierarchy;
        public bool NasionoWidoczne => nasiono && nasiono.enabled && uklad.gameObject.activeInHierarchy;
        public Vector2 PozycjaLopatki => NaEkranie(lopatka);
        public Vector2 PozycjaNasiona => NaEkranie(nasiono);

        Vector2 NaEkranie(UnityEngine.UI.Image obraz)
        {
            if (!obraz || !ogrod || !ogrod.hud) return Vector2.zero;
            return RectTransformUtility.WorldToScreenPoint(ogrod.hud.renderMode == RenderMode.ScreenSpaceOverlay ? null : ogrod.hud.worldCamera, obraz.rectTransform.position);
        }

        public void Podlacz(MapaGra mapa)
        {
            Odepnij();
            Anuluj();
            gra = mapa;
            ogrod = gra ? gra.Ogrod : null;
            if (!ogrod || !ogrod.hud) return;
            kanwa = (RectTransform)ogrod.hud.transform;
            if (!uklad)
            {
                var go = new GameObject("Sadzenie - wspolna pula narzedzi", typeof(RectTransform));
                uklad = (RectTransform)go.transform;
                uklad.SetParent(kanwa, false);
                uklad.anchorMin = uklad.anchorMax = uklad.pivot = new Vector2(0.5f, 0.5f);
                uklad.sizeDelta = Vector2.zero;
                // Efekt swiata pozostaje pod normalnymi panelami, dymkami i przyciskami.
                uklad.SetAsFirstSibling();
                lopatka = Obraz("Lopatka", uklad);
                lopatka.preserveAspect = true;
                nasiono = Obraz("Nasiono", uklad);
                uklad.gameObject.SetActive(false);
            }
            if (uklad.parent != kanwa) uklad.SetParent(kanwa, false);
            lopatka.sprite = gra.Ui("ikona_lopatka");
            nasiono.sprite = gra.Ui("kropka");
            // Istniejaca mala kropka z konturem, zgnieciona do ksztaltu ziarna.
            nasiono.color = new Color(0.60f, 0.40f, 0.20f, 1f);
            Sluchaj();
        }

        static UnityEngine.UI.Image Obraz(string nazwa, Transform rodzic)
        {
            var go = new GameObject(nazwa, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(rodzic, false);
            var obraz = go.GetComponent<UnityEngine.UI.Image>();
            obraz.preserveAspect = false;
            obraz.raycastTarget = false;
            obraz.rectTransform.anchorMin = obraz.rectTransform.anchorMax = obraz.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            return obraz;
        }

        void OnEnable() => Sluchaj();
        void Sluchaj()
        {
            if (slucha || !isActiveAndEnabled || !ogrod) return;
            ogrod.Planted += Posadzono;
            slucha = true;
        }
        void Odepnij()
        {
            if (slucha && ogrod) ogrod.Planted -= Posadzono;
            slucha = false;
        }
        void OnDisable() { Odepnij(); Anuluj(); }
        void OnDestroy()
        {
            Odepnij();
            Anuluj();
            if (uklad) Destroy(uklad.gameObject);
        }

        void Posadzono(int indeks)
        {
            if (!isActiveAndEnabled || !gra || !ogrod || !uklad || !lopatka.sprite || !nasiono.sprite
                || ogrod.state?.plants == null || indeks < 0 || indeks >= ogrod.state.plants.Length) return;
            var p = ogrod.state.plants[indeks];
            var nowa = gra.Rabata(indeks);
            if (p == null || !p.planted || !nowa || !nowa.Aktywna) return;
            // Szybkie sadzenie innej rabaty oddaje poprzedni slot bez ukrytych kielkow.
            Anuluj();
            rabata = nowa;
            cykl = p.cycleId;
            wiek = 0f;
            klatkaStartu = Time.frameCount;
            rabata.ZacznijSadzenie(KontaktNasiona);
            uklad.gameObject.SetActive(true);
            LiczbaSadzen++;
            Rysuj();
        }

        void Anuluj()
        {
            if (rabata) rabata.AnulujSadzenie();
            rabata = null;
            wiek = Czas;
            if (uklad) uklad.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (!rabata) return;
            int i = rabata.indeks;
            if (!ogrod || !gra || !gra.isActiveAndEnabled || !rabata.isActiveAndEnabled || !rabata.Aktywna
                || ogrod.state?.plants == null || i < 0 || i >= ogrod.state.plants.Length
                || !ogrod.state.plants[i].planted || ogrod.state.plants[i].cycleId != cykl)
            { Anuluj(); return; }
            // deltaTime klatki startu mierzy klatkę sprzed sadzenia (np. 1/3 s po przycięciu
            // przez maximumDeltaTime). Licznik kiełka w MapaRabata.Update też jej nie liczy,
            // więc narzędzie i nasiono startują od 0 razem z nim.
            if (Time.frameCount != klatkaStartu) wiek = Mathf.Min(Czas, wiek + Time.deltaTime);
            if (wiek >= Czas)
            {
                // Kielek juz widac. Pop jest wlasnoscia rabaty i konczy sie w 0,92 s.
                rabata = null;
                uklad.gameObject.SetActive(false);
                return;
            }
            Rysuj();
        }

        void Rysuj()
        {
            var kamera = ogrod.gardenCamera;
            if (!kamera || !kanwa || !rabata) return;
            Vector3 punkt = rabata.Srodek;
            float m = Mathf.Max(0.1f, Mathf.Abs(rabata.wnetrze[2].x - rabata.wnetrze[0].x)) / 0.94f;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(kanwa, kamera.WorldToScreenPoint(punkt), ogrod.hud.worldCamera, out var lokalny);
            uklad.anchoredPosition = lokalny;
            // Skala wynika z projekcji swiata. Zoom/pan w srodku gestu nie odrywa narzedzia od ziemi.
            var ekranA = kamera.WorldToScreenPoint(punkt);
            var ekranB = kamera.WorldToScreenPoint(punkt + Vector3.up);
            float px = (ekranB - ekranA).magnitude / Mathf.Max(0.001f, ogrod.hud.scaleFactor) * m;
            lopatka.rectTransform.sizeDelta = new Vector2(0.34f, 0.42f) * px;
            nasiono.rectTransform.sizeDelta = new Vector2(0.045f, 0.065f) * px;

            Vector2 ruch;
            float kat;
            if (wiek < 0.18f)
            {
                float k = Mathf.SmoothStep(0f, 1f, wiek / 0.18f);
                ruch = Vector2.Lerp(new Vector2(0.35f, 0.64f), new Vector2(0.13f, 0.23f), k);
                kat = Mathf.Lerp(-25f, -8f, k);
            }
            else if (wiek < 0.30f)
            {
                float k = Mathf.SmoothStep(0f, 1f, (wiek - 0.18f) / 0.12f);
                ruch = Vector2.Lerp(new Vector2(0.13f, 0.23f), new Vector2(0.10f, 0.16f), k);
                kat = Mathf.Lerp(-8f, 15f, k);
            }
            else
            {
                float k = Mathf.SmoothStep(0f, 1f, (wiek - 0.30f) / 0.22f);
                ruch = Vector2.Lerp(new Vector2(0.10f, 0.16f), new Vector2(0.32f, 0.53f), k);
                kat = Mathf.Lerp(15f, -20f, k);
            }
            lopatka.rectTransform.anchoredPosition = ruch * px;
            lopatka.rectTransform.localRotation = Quaternion.Euler(0f, 0f, kat);
            lopatka.enabled = wiek < 0.52f;
            var kolor = Color.white;
            kolor.a = 1f - Mathf.Clamp01((wiek - 0.38f) / 0.14f);
            lopatka.color = kolor;

            float spadanie = Mathf.Clamp01((wiek - 0.32f) / (KontaktNasiona - 0.32f));
            nasiono.rectTransform.anchoredPosition = new Vector2(0.035f, Mathf.Lerp(0.40f, 0.015f, spadanie * spadanie)) * px;
            nasiono.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-25f, 35f, spadanie));
            nasiono.enabled = wiek >= 0.32f && wiek < KontaktNasiona;
        }
    }
}
