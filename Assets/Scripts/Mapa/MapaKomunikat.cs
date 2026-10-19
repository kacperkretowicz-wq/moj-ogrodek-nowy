using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // D1 i D2 (decyzja właściciela 19.10): komunikat ogrodu z ikoną w kolorze sprawy i kreską czasu do zniknięcia (D1),
    // a słowa i sprawy Pani Haliny w dymku z jej portretem i imieniem na tabliczce (D2, czcionka Playpen Sans).
    // Treść, czas widoczności i znikanie zostają w grze (NativeGarden.Status, GardenHudFocus); tu tylko wygląd karty:
    // GardenHudFocus.StatusInsetLeft robi miejsce na ikonę albo portret, a tekst wybiera czcionkę mówiącego.
    // Przed GardenHudFocus (kolejność 0): przy nowym komunikacie wcięcie i czcionka są gotowe, zanim karta
    // zmierzy wysokość tekstu (FitStatusCard).
    [DefaultExecutionOrder(-10)]
    public sealed class MapaKomunikat : MonoBehaviour
    {
        public const float WciecieIkony = 46f, WciecieDymka = 96f;

        public bool Halina { get; private set; }
        public MapaSprawa Sprawa { get; private set; }
        public float Czas => czas ? czas.rectTransform.anchorMax.x : 0f;

        MapaGra gra;
        NativeGarden g;
        GardenHudFocus fokus;
        RectTransform karta;
        Image tloKarty, kolo, ikona, dymek, portret, tabliczka, torCzasu, czas;
        Text napis;
        string ostatni;
        bool trwaly;
        float ostatniCzas = -1f;

        public void Zbuduj(MapaGra gra, NativeGarden g, GardenHudFocus fokus)
        {
            this.gra = gra;
            this.g = g;
            this.fokus = fokus;
            karta = fokus.statusCard;
            tloKarty = karta.GetComponent<Image>();
            var tytul = MapaCzcionki.Tytul(gra);

            // D1: kółko z ikoną sprawy po lewej i kreska czasu u dołu karty.
            kolo = MapaUi.Obraz("Komunikat · kółko", karta, gra.Ui("kolo"), Color.white);
            MapaUi.Miejsce(kolo.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 1f), new Vector2(38f, 38f));
            ikona = MapaUi.Obraz("Ikona", kolo.rectTransform, null, Color.white);
            MapaUi.Wypelnij(ikona.rectTransform, 7f, 7f, 7f, 7f);
            torCzasu = MapaUi.Obraz("Komunikat · czas", karta, gra.Ui("pasek"), MapaPaleta.Tor, false);
            var tor = torCzasu.rectTransform;
            tor.anchorMin = Vector2.zero; tor.anchorMax = new Vector2(1f, 0f); tor.pivot = new Vector2(0.5f, 0f);
            tor.offsetMin = new Vector2(18f, 6f); tor.offsetMax = new Vector2(-18f, 11f);
            czas = MapaUi.Obraz("Pozostało", tor, gra.Ui("pasek"), Color.white, false);
            czas.rectTransform.pivot = new Vector2(0f, 0.5f);

            // D2: dymek rozmowy (ogonek do portretu), okrągły portret i tabliczka z imieniem.
            dymek = MapaUi.Obraz("Komunikat · dymek", karta, gra.Ui("dymek"), Color.white);
            MapaUi.Wypelnij(dymek.rectTransform, 60f, 0f, 0f, 0f);
            dymek.rectTransform.SetAsFirstSibling();
            portret = MapaUi.Obraz("Portret Haliny", karta, gra.Ui("portret_halina"), Color.white);
            MapaUi.Miejsce(portret.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(58f, 58f));
            tabliczka = MapaUi.Chip("Tabliczka", karta, gra, tytul, 14, MapaPaleta.Glowny(MapaSprawa.Kronika), Color.white, out var imie);
            imie.text = "Pani Halina";
            var obwodka = imie.gameObject.AddComponent<Outline>();
            obwodka.effectColor = MapaPaleta.Ciemny(MapaSprawa.Kronika);
            obwodka.effectDistance = new Vector2(1.2f, -1.2f);
            MapaUi.DopasujChip(tabliczka, imie, 24f, false);
            MapaUi.Miejsce(tabliczka.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(96f, 0f), tabliczka.rectTransform.sizeDelta);
            tabliczka.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 3f);

            napis = g.statusLabel;
            if (!napis) return;
            napis.color = MapaPaleta.Tekst;
            napis.lineSpacing = 1.05f;
            ostatni = napis.text;
            Ustaw(ostatni ?? "");
        }

        void LateUpdate() => Odswiez();

        void Odswiez()
        {
            if (!napis || !fokus) return;
            string tekst = napis.text;
            bool nowy = !string.Equals(tekst, ostatni, System.StringComparison.Ordinal);   // jak GardenHudFocus
            if (nowy)
            {
                ostatni = tekst;
                Ustaw(tekst ?? "");
            }
            if (Halina || trwaly || fokus.StatusOpacity < 0.01f) return;
            // Kreska czasu: ile zostało z czasu widoczności liczonego przez GardenHudFocus (stoi, gdy okno otwarte).
            float widoczny = nowy ? 0f : fokus.MessageVisibleSeconds;
            float zostalo = 1f - Mathf.Clamp01(widoczny / Mathf.Max(0.1f, fokus.messageSeconds));
            zostalo = Mathf.Ceil(zostalo * 40f) / 40f;   // 40 kroków: przebudowa kanwy kilka razy na sekundę, nie co klatkę
            if (zostalo == ostatniCzas) return;
            ostatniCzas = zostalo;
            var rt = czas.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(zostalo, 1f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            czas.enabled = zostalo > 0.01f;
        }

        void Ustaw(string tekst)
        {
            Halina = MowiHalina(tekst);
            trwaly = GardenHudFocus.IsPersistentMessage(tekst);
            Sprawa = Halina ? MapaSprawa.Kronika : SprawaKomunikatu(tekst, trwaly);
            if (tloKarty) tloKarty.enabled = !Halina;
            dymek.gameObject.SetActive(Halina);
            portret.gameObject.SetActive(Halina);
            tabliczka.gameObject.SetActive(Halina);
            kolo.gameObject.SetActive(!Halina);
            torCzasu.gameObject.SetActive(!Halina && !trwaly);
            if (Halina)
            {
                var f = MapaCzcionki.Halina(gra);
                if (f && napis.font != f) napis.font = f;
                napis.fontSize = 17;
                napis.alignment = TextAnchor.MiddleLeft;
                fokus.StatusInsetLeft = WciecieDymka;   // po czcionce: karta mierzy tekst na nowo
                return;
            }
            var opis = MapaCzcionki.Opis(gra);
            if (opis && napis.font != opis) napis.font = opis;
            napis.fontSize = 18;
            napis.alignment = TextAnchor.MiddleLeft;
            fokus.StatusInsetLeft = WciecieIkony;
            kolo.color = trwaly ? MapaPaleta.Jasny(MapaSprawa.Handel) : MapaPaleta.Jasny(Sprawa);
            var s = gra.Ui(IkonaSprawy(Sprawa));
            if (ikona.sprite != s) ikona.sprite = s;
            czas.color = MapaPaleta.Glowny(Sprawa);
            ostatniCzas = -1f;
        }

        // Słowa albo sprawy sąsiadki: jej imię, podziękowanie przy zapłacie, prośba lub bukiet dla niej.
        public static bool MowiHalina(string t) =>
            !string.IsNullOrEmpty(t) && (t.Contains("Halin") || t.Contains("sąsiad") || t.StartsWith("Dziękuję!"));

        public static MapaSprawa SprawaKomunikatu(string t, bool trwaly)
        {
            if (string.IsNullOrEmpty(t)) return MapaSprawa.Ogrod;
            if (Zawiera(t, "rozdział", "Kronik", "Awans", "stopień", "Mądrości", "Prezent", "Odkryto")) return MapaSprawa.Kronika;
            if (Zawiera(t, "Sprzeda", "sprzeda", "Kupiono", "monet")) return MapaSprawa.Handel;
            if (Zawiera(t, "odlew", "odlan", "Wilgotność", "wody", "Odsącz", "Chmury", "Studnia", "studni", "Deszcz")) return MapaSprawa.Woda;
            if (Zawiera(t, "Zebrano", "zbioru", "oszyk", "Spiżarni", "Jabłko", "Królik", "ukiet")) return MapaSprawa.Plony;
            return MapaSprawa.Ogrod;
        }

        static string IkonaSprawy(MapaSprawa s) => s == MapaSprawa.Woda ? "ikona_kropla" : s == MapaSprawa.Plony ? "ikona_plecak"
            : s == MapaSprawa.Handel ? "ikona_moneta" : s == MapaSprawa.Kronika ? "ikona_kronika" : s == MapaSprawa.Urzadz ? "ikona_urzadz" : "ikona_nasiona";

        static bool Zawiera(string t, params string[] fragmenty)
        {
            foreach (var f in fragmenty) if (t.IndexOf(f, System.StringComparison.Ordinal) >= 0) return true;
            return false;
        }
    }
}
