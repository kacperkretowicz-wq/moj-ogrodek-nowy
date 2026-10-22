using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Dok pokazuje, który ekran jest otwarty (przegląd zrzutów 19.10): pod aktywnym wejściem jasny kafel w kolorze
    // jego sprawy z kreską u dołu, ikona lekko uniesiona. Ogród — kadr ogrodu bez okna; Sklep — stragan; Spiżarnia —
    // plony, nasiona i bukiety; Urządź — okienko Urządź; Okolica — prośba sąsiadki. Zmiana tylko przy zmianie ekranu.
    [DefaultExecutionOrder(2002)]
    public sealed class MapaDokAktywny : MonoBehaviour
    {
        public string Aktywne => aktywny >= 0 ? wejscia[aktywny].name : "";

        MapaGra gra;
        NativeGarden g;
        MapaKamera kamera;
        RectTransform[] wejscia;
        MapaSprawa[] sprawy;
        RectTransform[] ikony;
        Vector3[] skale;
        Image podklad, kreska;
        int aktywny = -2;
        Text plonyTekst;
        int spizarnia = -1, sumaPlonow;
        float pulsWiek = 1f;
        public RectTransform CelPlonow => spizarnia >= 0 ? ikony[spizarnia] : null;
        public bool PulsPlonowTrwa => pulsWiek < 1f;
        public int PrzyjeciaPlonow { get; private set; }
        public int OstatniePlony { get; private set; }

        public void Zbuduj(MapaGra gra, NativeGarden g, RectTransform dok, (RectTransform wejscie, MapaSprawa sprawa)[] lista)
        {
            this.gra = gra;
            this.g = g;
            kamera = gra.kamera;
            wejscia = new RectTransform[lista.Length];
            sprawy = new MapaSprawa[lista.Length];
            ikony = new RectTransform[lista.Length];
            skale = new Vector3[lista.Length];
            for (int i = 0; i < lista.Length; i++)
            {
                wejscia[i] = lista[i].wejscie;
                sprawy[i] = lista[i].sprawa;
                var ik = wejscia[i] ? wejscia[i].Find("Ikona źródłowa") as RectTransform : null;
                ikony[i] = ik;
                skale[i] = ik ? ik.localScale : Vector3.one;
            }
            podklad = MapaUi.Obraz("Dok · aktywne", dok, gra.Ui("kafel"), Color.white);
            kreska = MapaUi.Obraz("Kreska", podklad.rectTransform, gra.Ui("pasek"), Color.white, false);
            MapaUi.Miejsce(kreska.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 3f), new Vector2(24f, 5f));
            podklad.gameObject.SetActive(false);
            spizarnia = Indeks("Spiżarnia");
            if (CelPlonow)
            {
                plonyTekst = MapaUi.Napis("Spiżarnia · otrzymane plony", wejscia[spizarnia], gra.czcionka, 24, MapaPaleta.Tekst, TextAnchor.MiddleCenter);
                MapaUi.Miejsce(plonyTekst.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(100f, 36f));
                plonyTekst.gameObject.SetActive(false);
                PodlaczPlony();
            }
        }

        void PrzyjmijPlony(int liczba)
        {
            if (!this || !isActiveAndEnabled || !CelPlonow || !plonyTekst || liczba <= 0) return;
            sumaPlonow = pulsWiek < 1f ? (int)System.Math.Min(int.MaxValue, (long)sumaPlonow + liczba) : liczba;
            OstatniePlony = sumaPlonow; PrzyjeciaPlonow++; pulsWiek = 0f;
            plonyTekst.text = "+" + sumaPlonow; plonyTekst.gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            if (!g || wejscia == null) return;
            int teraz = Wybierz();
            if (teraz == aktywny) { AnimujPlony(); return; }
            if (aktywny >= 0 && ikony[aktywny]) { ikony[aktywny].localScale = skale[aktywny]; ikony[aktywny].anchoredPosition -= new Vector2(0f, 4f); }
            aktywny = teraz;
            podklad.gameObject.SetActive(aktywny >= 0);
            if (aktywny < 0) { AnimujPlony(); return; }
            var w = wejscia[aktywny];
            var rt = podklad.rectTransform;
            UmiescPod(rt, w);
            MapaUi.Miejsce(rt, w.anchorMin, w.pivot, w.anchoredPosition + new Vector2(0f, 3f), w.sizeDelta + new Vector2(-4f, 6f));
            podklad.color = MapaPaleta.Jasny(sprawy[aktywny]);
            kreska.color = MapaPaleta.Glowny(sprawy[aktywny]);
            if (ikony[aktywny]) { ikony[aktywny].localScale = skale[aktywny] * 1.08f; ikony[aktywny].anchoredPosition += new Vector2(0f, 4f); }
            AnimujPlony();
        }

        static void UmiescPod(Transform podklad, Transform wejscie)
        {
            podklad.SetParent(wejscie.parent, false);
            int indeks = wejscie.GetSiblingIndex();
            // Przesunięcie wcześniejszego elementu usuwa go najpierw z listy.
            // Bez korekty tło trafia nad ikonę przy powrocie do poprzedniej karty.
            if (podklad.GetSiblingIndex() < indeks) indeks--;
            podklad.SetSiblingIndex(indeks);
        }

        void AnimujPlony()
        {
            if (!CelPlonow) return;
            float bazowa = aktywny == spizarnia ? 1.08f : 1f;
            if (pulsWiek >= 1f) { CelPlonow.localScale = skale[spizarnia] * bazowa; return; }
            pulsWiek = Mathf.Min(1f, pulsWiek + Time.unscaledDeltaTime / .7f);
            float k = 1f + .18f * Mathf.Sin(pulsWiek * Mathf.PI * 2f) * (1f - pulsWiek);
            CelPlonow.localScale = skale[spizarnia] * bazowa * k;
            if (plonyTekst)
            {
                plonyTekst.color = new Color(MapaPaleta.Tekst.r, MapaPaleta.Tekst.g, MapaPaleta.Tekst.b, 1f - Mathf.Clamp01((pulsWiek - .55f) / .45f));
                plonyTekst.rectTransform.anchoredPosition = new Vector2(0f, 18f * pulsWiek);
                if (pulsWiek >= 1f) plonyTekst.gameObject.SetActive(false);
            }
        }

        void PodlaczPlony()
        {
            if (isActiveAndEnabled && g && g.HarvestPresentation && CelPlonow)
                g.HarvestPresentation.SetTarget(CelPlonow, PrzyjmijPlony);
        }

        void OnEnable() => PodlaczPlony();

        void OnDisable()
        {
            if (g && g.HarvestPresentation && g.HarvestPresentation.Target == CelPlonow)
                g.HarvestPresentation.SetTarget(null, null);
            pulsWiek = 1f;
            if (CelPlonow) CelPlonow.localScale = skale[spizarnia] * (aktywny == spizarnia ? 1.08f : 1f);
            if (plonyTekst) plonyTekst.gameObject.SetActive(false);
        }

        int Wybierz()
        {
            if (gra.StraganOtwarty) return Indeks("Sklep");
            var okno = gra.Wyglad ? gra.Wyglad.OknoUrzadz : null;
            if (okno && okno.Otwarte) return Indeks("Urządź");
            if (g.sheet && g.sheet.activeInHierarchy)
            {
                int tab = g.journal ? g.journal.ActiveTab : -1;
                int pracownia = g.workshop ? g.workshop.ActiveTab : -1;
                if (tab == 4) return Indeks("Okolica");
                if (tab == 1 || pracownia == 1 || pracownia == 6 || pracownia == 7) return Indeks("Spiżarnia");
                if (tab == 5) return Indeks("Ogród");
                return -1;   // Kronika (skrót przy pasku) i stary sklep nasion nie mają wejścia w doku
            }
            return !kamera || kamera.WOgrodzie ? Indeks("Ogród") : -1;
        }

        int Indeks(string nazwa)
        {
            for (int i = 0; i < wejscia.Length; i++) if (wejscia[i] && wejscia[i].name == nazwa) return i;
            return -1;
        }
    }
}
