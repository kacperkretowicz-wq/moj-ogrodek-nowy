using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // A1 (decyzja właściciela 19.10): pasek zadania Kroniki jako karta z medalem. Dawny okrągły skrót Kroniki
    // staje się rozetą w kolorze sprawy bieżącego zadania (z jego ikoną) i dalej otwiera Kronikę; etykieta zadania
    // — kartą z linijką „KRONIKA · ROZDZIAŁ n”, treścią zadania, paskiem postępu z liczbą i nagrodą rozdziału.
    // Zadanie wybiera ta sama reguła co GardenJournalView.progressHint (pierwsze niedokończone); odświeżenie,
    // gdy gra zmieni tamten napis (każde UpdateHud), bez pracy w pozostałych klatkach.
    [DefaultExecutionOrder(2001)]
    public sealed class MapaPasekZadania : MonoBehaviour
    {
        public const float WysokoscKarty = 58f, SzerokoscRozety = 54f;

        public MapaSprawa Sprawa { get; private set; } = MapaSprawa.Kronika;
        public string Naglowek => naglowek ? naglowek.text : "";
        public string Tresc => tresc ? tresc.text : "";
        public string Licznik => licznik ? licznik.text : "";
        public float Postep => pasek != null ? Mathf.Max(0f, pasek.Wartosc) : 0f;
        public Image Rozeta => rozeta;

        MapaGra gra;
        NativeGarden g;
        Text zrodlo, naglowek, tresc, licznik, nagroda;
        Image rozeta, ikona, chipNagrody;
        MapaPasek pasek;
        RectTransform karta;
        string ostatni;
        float szerTresci;

        public void Zbuduj(MapaGra gra, NativeGarden g, RectTransform etykieta, Button skrot, MapaUkladStaly uklad)
        {
            this.gra = gra;
            this.g = g;
            karta = etykieta;
            zrodlo = g.journal ? g.journal.progressHint : null;
            var tytul = MapaCzcionki.Tytul(gra);

            // Rozeta: dawny skrót (ten sam przycisk i strefa dotyku), środek koła na wysokości środka karty.
            var rs = (RectTransform)skrot.transform;
            float wysR = SzerokoscRozety * 154f / 124f;
            float lewy = rs.anchoredPosition.x - rs.sizeDelta.x * 0.5f;
            rozeta = (Image)skrot.targetGraphic;
            rozeta.sprite = gra.Ui(MapaPaleta.Rozeta(Sprawa));
            rozeta.type = Image.Type.Simple;
            rozeta.preserveAspect = true;
            rozeta.color = Color.white;
            var staraIkona = rs.Find("Ikona") as RectTransform;
            if (staraIkona)
            {
                ikona = staraIkona.GetComponent<Image>();
                staraIkona.anchoredPosition = new Vector2(0f, 0.13f * wysR);
                staraIkona.sizeDelta = Vector2.one * SzerokoscRozety * 0.5f;
            }

            // Karta: od połowy rozety do dawnej prawej krawędzi etykiety, wyższa o linijkę rozdziału.
            float prawa = etykieta.anchoredPosition.x + etykieta.sizeDelta.x * (1f - etykieta.pivot.x);
            float lewaKarty = lewy + SzerokoscRozety * 0.5f;
            etykieta.sizeDelta = new Vector2(prawa - lewaKarty, WysokoscKarty);
            etykieta.anchoredPosition = new Vector2(lewaKarty + etykieta.sizeDelta.x * etykieta.pivot.x, etykieta.anchoredPosition.y);
            foreach (Transform c in etykieta)
                if (c.name.StartsWith("Dotyk")) { ((RectTransform)c).sizeDelta = new Vector2(etykieta.sizeDelta.x, 64f); uklad.Zapamietaj((RectTransform)c); }
            if (zrodlo) zrodlo.enabled = false;   // gra dalej go wypełnia; karta czyta te same dane z GardenStory
            uklad.Zapamietaj(etykieta);

            // Rozeta jako dziecko karty: znika razem z nią, gdy otwarte jest okno (GardenHudFocus chowa etykietę),
            // rysuje się nad kartą; środek koła rozety (37% wysokości od góry) na środku lewej krawędzi karty.
            rs.SetParent(etykieta, false);
            MapaUi.Miejsce(rs, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-etykieta.sizeDelta.x * 0.5f, -0.13f * wysR),
                new Vector2(SzerokoscRozety, wysR));
            rs.SetAsLastSibling();
            uklad.Zapamietaj(rs);

            var tresci = MapaUi.Wypelnij(MapaUi.Wezel("Pasek zadania · treść", etykieta), SzerokoscRozety * 0.5f + 8f, 6f, 10f, 5f);
            tresci.SetSiblingIndex(rs.GetSiblingIndex());   // treść pod rozetą
            float w = etykieta.sizeDelta.x - SzerokoscRozety * 0.5f - 18f;
            const float wNagrody = 62f;
            szerTresci = w - wNagrody - 8f;

            naglowek = MapaUi.Napis("Rozdział", tresci, tytul, 14, MapaPaleta.Ciemny(MapaSprawa.Kronika));
            MapaUi.Miejsce(naglowek.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 2f), new Vector2(szerTresci, 16f));
            tresc = MapaUi.Napis("Zadanie", tresci, tytul, 19, MapaPaleta.Tekst);
            MapaUi.Miejsce(tresc.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -12f), new Vector2(szerTresci, 22f));

            pasek = new MapaPasek("Postęp", tresci, gra, MapaPaleta.Glowny(Sprawa));
            MapaUi.Miejsce(pasek.Korzen, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(szerTresci - 40f, 12f));
            licznik = MapaUi.Napis("Licznik", tresci, tytul, 15, MapaPaleta.Ciemny(Sprawa), TextAnchor.MiddleRight);
            MapaUi.Miejsce(licznik.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(szerTresci, -3f), new Vector2(38f, 18f));

            // Nagroda rozdziału: miodowa pigułka z monetą (plony = miód), po prawej, na środku wysokości.
            chipNagrody = MapaUi.Chip("Nagroda", tresci, gra, tytul, 15, MapaPaleta.Jasny(MapaSprawa.Plony), MapaPaleta.Ciemny(MapaSprawa.Plony),
                out nagroda, gra.Ui("ikona_moneta"));
            MapaUi.Miejsce(chipNagrody.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(wNagrody, 28f));
            Odswiez(true);
        }

        void LateUpdate() => Odswiez(false);

        void Odswiez(bool zawsze)
        {
            if (!g || !tresc) return;
            string klucz = zrodlo ? zrodlo.text : null;
            if (!zawsze && ReferenceEquals(klucz, ostatni)) return;
            ostatni = klucz;

            var story = g.story;
            var rozdzial = story ? story.Current : null;
            int nr = g.state != null && g.state.story != null ? g.state.story.chapter + 1 : 1;
            int nastepne = -1, ma = 0, ile = 0;
            string rodzaj = null;
            if (rozdzial?.tasks != null)
                for (int i = 0; i < rozdzial.tasks.Length; i++)
                {
                    int p = story.TaskProgress(i);
                    if (p < rozdzial.tasks[i].count) { nastepne = i; ma = p; ile = rozdzial.tasks[i].count; rodzaj = rozdzial.tasks[i].kind; break; }
                }

            string tekst;
            if (rozdzial == null) { tekst = "Wszystkie rozdziały przeczytane"; Sprawa = MapaSprawa.Kronika; }
            else if (nastepne < 0) { tekst = "Odbierz nagrodę"; Sprawa = MapaSprawa.Plony; }
            else if (story.AwaitsContent) { tekst = GardenStory.AwaitsContentText; Sprawa = MapaSprawa.Kronika; nastepne = -1; }
            else { tekst = story.TaskText(nastepne); Sprawa = MapaPaleta.ZadaniaSprawa(rodzaj); }

            naglowek.text = rozdzial == null ? "KRONIKA" : "KRONIKA  ·  ROZDZIAŁ " + nr;
            MapaUi.Zmiesc(tresc, tekst, 19, 14, szerTresci);
            bool zadanie = rozdzial != null && nastepne >= 0;
            // Rozdział czekający na treść (B1): bez paska postępu, licznika i nagrody, ikona Kroniki.
            bool czeka = tekst == GardenStory.AwaitsContentText;
            pasek.Korzen.gameObject.SetActive(rozdzial != null && !czeka);
            pasek.Kolor = MapaPaleta.Glowny(Sprawa);
            pasek.Ustaw(zadanie ? (float)ma / Mathf.Max(1, ile) : 1f);
            licznik.text = zadanie ? ma + "/" + ile : "";
            licznik.color = MapaPaleta.Ciemny(Sprawa);

            int monety = rozdzial?.reward != null && !czeka ? rozdzial.reward.coins : 0;
            chipNagrody.gameObject.SetActive(monety > 0);
            if (monety > 0) { nagroda.text = "+" + monety; MapaUi.DopasujChip(chipNagrody, nagroda, 28f, true); }

            var s = gra.Ui(MapaPaleta.Rozeta(Sprawa));
            if (s && rozeta.sprite != s) rozeta.sprite = s;
            var ik = gra.Ui(zadanie ? MapaPaleta.ZadaniaIkona(rodzaj) : nastepne < 0 && rozdzial != null && !czeka ? "ikona_moneta" : "ikona_kronika");
            if (ikona && ik && ikona.sprite != ik) ikona.sprite = ik;
        }
    }
}
