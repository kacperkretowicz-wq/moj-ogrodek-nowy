using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Wygląd interfejsu na mapie w stylu wzorców R04/R07 (decyzja właściciela 18.10): podmienia w czasie gry
    // tła i ikony HUD ogrodu, paneli mapy i dymka na sprite'y zestawu UI (Tools/Mapa/ui.py, jeden atlas).
    // Scena MojOgrodekSprite (T02) zostaje bez zmian; logika, układ i treść HUD też — zmienia się grafika,
    // ikony i kolor napisów na kolorowych przyciskach (biały z obwódką jak „Odbierz wszystko” w R07,
    // stonowany, gdy przycisk jest wyłączony).
    public sealed class MapaWyglad : MonoBehaviour
    {
        public int Podmienione { get; private set; }
        public readonly List<string> Dziennik = new List<string>();

        MapaGra gra;
        readonly HashSet<Graphic> zrobione = new HashSet<Graphic>();

        public void Zastosuj(MapaGra gra, NativeGarden g)
        {
            this.gra = gra;
            if (!g || !g.hud || gra.Ui("arkusz") == null) { Dziennik.Add("brak zestawu UI — wygląd bez zmian"); return; }
            var hud = g.hud.transform;

            // Ikona podlewania gry (dymek nad rabatą, reakcja „Podlane”, panele): konewka z R04 panel 3.
            if (gra.Ui("ikona_konewka")) g.waterIcon = gra.Ui("ikona_konewka");
            PaczkiBezRamki(g);
            // Liczby w kapsułach doliczają się do nowej wartości (monety, Mądrość, Krople Rosy).
            foreach (var licznik in new[] { g.coinsLabel, g.waterLabel, g.dewLabel })
                if (licznik) Komponent<MapaLicznik>(licznik.gameObject);

            // Górny pasek: kapsuły z ikonami wzorca (osobne stare ikony ukryte), liczby na środku kapsuł.
            Kapsula(hud, "Monety · kapsuła", "kapsula_moneta", "coin");
            Kapsula(hud, "Mądrość · kapsuła", "kapsula_gwiazda", "drop");
            Kapsula(hud, "Krople Rosy · kapsuła", "kapsula_kropla", "Rosa · oryginalna kropla");
            if (g.journal && g.journal.basketButton)
            {
                Tlo(g.journal.basketButton.targetGraphic, "kapsula_okragla", false);
                var ikona = Znajdz(g.journal.basketButton.transform, "Ikona źródłowa")?.GetComponent<Image>();
                Ikona(ikona, "ikona_plecak", 1.15f);
            }
            UkladPaskaR04(g, hud);

            // Dolny dok: tło jak arkusz wzorca; ikony R04 (Sklep, Sąsiedzi), domek „Mój Ogród” z R07, notatnik Kroniki.
            var dok = Znajdz(hud, "Nawigacja z oryginalnymi ikonami");
            if (dok)
            {
                Tlo(dok.GetComponent<Graphic>(), "arkusz", true);
                foreach (var (nazwa, sprite) in new[] { ("Sklep", "ikona_sklep"), ("Okolica", "ikona_sasiedzi"), ("Kronika", "ikona_kronika"), ("Ogród", "ikona_ogrod") })
                {
                    var p = Znajdz(dok, nazwa);
                    if (!p) continue;
                    var tlo = p.GetComponent<Graphic>();
                    if (tlo && tlo != dok.GetComponent<Graphic>()) { tlo.color = new Color(1, 1, 1, 0); zrobione.Add(tlo); }
                    Ikona(Znajdz(p, "Ikona źródłowa")?.GetComponent<Image>(), sprite, 1.3f);
                }
                // Decyzja właściciela 19.10: główny sklep = stragan. „Sklep” w doku otwiera stragan na zakładce Kup;
                // stary arkusz „Sklep z nasionami” nie ma już wejścia (Dźwięk/Wibracje: kapsuła Ustawień w pasku).
                var sklep = Znajdz(dok, "Sklep")?.GetComponent<Button>();
                if (sklep)
                {
                    sklep.onClick = new Button.ButtonClickedEvent();   // także trwałe wywołania ze sceny T02
                    sklep.onClick.AddListener(() => gra.OtworzStragan(GardenStall.FirstCustomer, false));
                    Dziennik.Add("dok: Sklep -> stragan (Kup)");
                }
                DokPiecWejsc(g, dok);
                DokPodswietlenie(g, dok);
            }

            // Przyciski akcji: pigułki R07 i narzędzia R04 (konewka; łopatka przy „Zbierz”, torebka nasion przy „Posadź”).
            var podlej = Znajdz(hud, "Podlej");
            Przycisk(podlej, "przycisk_niebieski", "przycisk_niebieski_wcisniety");
            Ikona(Znajdz(podlej, "Ikona źródłowa")?.GetComponent<Image>(), "ikona_konewka", 1.35f);
            var zbierz = Znajdz(hud, "Zbierz");
            Przycisk(zbierz, "przycisk_zielony", "przycisk_zielony_wcisniety");
            var ikonaZbierz = Znajdz(zbierz, "Ikona źródłowa")?.GetComponent<Image>();
            Ikona(ikonaZbierz, "ikona_lopatka", 1.35f);
            if (zbierz && ikonaZbierz && zbierz.TryGetComponent(out MapaStanPrzycisku stanZbierz))
                stanZbierz.IkonaWedlugNapisu(ikonaZbierz, new[] { "Zbierz", "Posadź" }, new[] { gra.Ui("ikona_lopatka"), gra.Ui("ikona_nasiona") });
            Przycisk(Znajdz(hud, "Deszcz"), "kafel", null);
            var etykieta = Znajdz(hud, "Śledzone zadanie · etykieta");
            Tlo(etykieta?.GetComponent<Graphic>(), "kafel", false);
            SkrotKroniki(g, etykieta);
            if (etykieta && SkrotKronikiPrzycisk && gra.Ui("rozeta_zielona"))
            {
                PasekZadania = Komponent<MapaPasekZadania>(gameObject);
                PasekZadania.Zbuduj(gra, g, (RectTransform)etykieta, SkrotKronikiPrzycisk, Uklad);
                Dziennik.Add("A1: pasek zadania z rozetą (" + PasekZadania.Tresc + ")");
            }
            Tlo(Znajdz(hud, "Wiadomość")?.GetComponent<Graphic>(), "arkusz", true);
            var fokus = FindAnyObjectByType<GardenHudFocus>(FindObjectsInactive.Include);
            if (fokus && fokus.statusCard && g.statusLabel && gra.Ui("dymek"))
            {
                Komunikat = Komponent<MapaKomunikat>(gameObject);
                Komunikat.Zbuduj(gra, g, fokus);
                Dziennik.Add("D1/D2: komunikat z ikoną sprawy, słowa Haliny w dymku");
            }
            var wybrana = Znajdz(hud, "Wybrana rabatka") as RectTransform;
            Tlo(wybrana?.GetComponent<Graphic>(), "arkusz", true);
            if (wybrana && gra.Ui("pierscien"))
            {
                KartaRabatki = Komponent<MapaKartaRabatki>(gameObject);
                KartaRabatki.Zbuduj(gra, g, wybrana, Uklad);
                Dziennik.Add("B1: karta rabatki (" + KartaRabatki.Nazwa + " · " + KartaRabatki.Stan + ")");
            }

            // Arkusz HUD (Kronika, Koszyk, Sklep, Halina): tło R04, nagłówki jako wstęgi (C), wiersze Koszyka jak karty, X.
            var tresc = Znajdz(hud, "Kronika · treść");
            if (tresc)
            {
                Tlo(tresc.GetComponent<Graphic>(), "arkusz", true);
                foreach (var t in tresc.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.StartsWith("Zasoby · ")) Tlo(t.GetComponent<Graphic>(), "kafel", true);
                    // Dawne wstążki po bokach kafla nagłówka Kroniki — teraz jedna wstęga z liśćmi.
                    else if (t.name == "Lewa wstęga" || t.name == "Prawa wstęga") t.gameObject.SetActive(false);
                }
                var x = Znajdz(tresc, "Zamknij");
                if (x) Zamknij(x);
            }
            NaglowkiJakoWstegi(g, tresc);
            // C: pod każdym oknem ten sam ciepły, przyciemniony, rozmyty ogród (arkusz Kroniki, Spiżarni i sklepu).
            var kronika = g.sheet ? g.sheet.GetComponent<GardenChronicle>() : null;
            var oslona = kronika && kronika.backdrop ? kronika.backdrop.GetComponent<Graphic>() : null;
            if (oslona)
            {
                TloOkna = MapaTloOkna.Dodaj(oslona, KameraMapy);
                zrobione.Add(oslona);
                Dziennik.Add("C: tło arkusza — rozmyty ogród i ciepłe przyciemnienie");
            }

            // Niskie pola jednowierszowe (np. nazwa gatunku w wierszu Koszyka): Baloo 2 ma wysoką linię, a Unity przy
            // VerticalWrapMode.Truncate nie rysuje wiersza, który się nie mieści — napis znikał zupełnie.
            int odkryte = 0;
            foreach (var t in hud.GetComponentsInChildren<Text>(true))
                if (t.verticalOverflow == VerticalWrapMode.Truncate && t.rectTransform.rect.height < t.fontSize * 1.8f)
                {
                    t.verticalOverflow = VerticalWrapMode.Overflow;
                    odkryte++;
                }
            Dziennik.Add($"niskie pola tekstu bez przycinania: {odkryte}");

            // Odznaki cen w kartach nasion: pigułka R07 (kolor „stać / nie stać” nadal ustawia GardenSeedShop).
            foreach (var sklep in FindObjectsByType<GardenSeedShop>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                for (int i = 0; sklep.priceBadges != null && i < sklep.priceBadges.Length; i++)
                {
                    var odznaka = sklep.priceBadges[i];
                    if (!odznaka || zrobione.Contains(odznaka) || !gra.Ui("przycisk_zielony")) continue;
                    var napis = sklep.priceLabels != null && i < sklep.priceLabels.Length ? sklep.priceLabels[i] : null;
                    Komponent<MapaOdznakaCeny>(odznaka.gameObject).Ustaw(napis, gra.Ui("przycisk_zielony"), gra.Ui("przycisk_nieaktywny"), ObwodkaZielona);
                    zrobione.Add(odznaka);
                    Podmienione++;
                }

            // Pozostałe przyciski HUD i paneli mapy: sprite wg dotychczasowego koloru tła.
            Wszystkie(hud);
            var mapaUi = gra.GetComponent<MapaRoot>();
            if (mapaUi)
            {
                foreach (var c in mapaUi.GetComponentsInChildren<Canvas>(true))
                    if (c.isRootCanvas)
                    {
                        var info = Znajdz(c.transform, "Informacja");
                        if (info) { Tlo(info.GetComponent<Graphic>(), "arkusz", true); var x = Znajdz(info, "Zamknij"); if (x) Zamknij(x); }
                        Wszystkie(c.transform);
                    }
            }
            // Dymek akcji nad rabatą i etykieta wskaźnika samouczka.
            foreach (var c in gra.GetComponentsInChildren<Canvas>(true))
            {
                if (!c.isRootCanvas || c.transform.parent != gra.transform) continue;
                var dymek = Znajdz(c.transform, "Dymek");
                if (dymek) Tlo(dymek.GetComponent<Graphic>(), "arkusz", true);
                var wskaznik = Znajdz(c.transform, "Wskaznik");
                if (wskaznik && gra.Ui("strzalka")) { MapaWskazowka.Zastosuj(gra, (RectTransform)wskaznik); if (wskaznik.TryGetComponent(out Graphic w)) zrobione.Add(w); }
                else if (wskaznik) Tlo(wskaznik.GetComponent<Graphic>(), "przycisk_zloty", false);
            }
            var reakcjeNagrody = g.GetComponent<GardenActionReactions>();
            gra.Nagroda = Komponent<MapaNagroda>(gameObject);
            gra.Nagroda.Zbuduj(gra, g, () =>
                (reakcjeNagrody && reakcjeNagrody.ActiveCount > 0)
                // MapaGra attaches the planting presenter after Zastosuj. Resolve it lazily.
                || (gra.TryGetComponent<MapaSadzenie>(out var sadzenieNagrody) && sadzenieNagrody.Trwa) || g.ActiveHarvestFlights > 0
                || (Ustawienia && Ustawienia.Otwarte) || (OknoUrzadz && OknoUrzadz.Otwarte));
            Czcionki();
            // Cele dotyku HUD >= 48 dp także na wąskich ekranach (przezroczyste strefy, wygląd bez zmian).
            int strefy = 0;
            foreach (var b in hud.GetComponentsInChildren<Button>(true))
                if (MapaStrefaDotyku.Dodaj((RectTransform)b.transform)) strefy++;
            Dziennik.Add($"strefy dotyku HUD: {strefy}");
            Dziennik.Add($"podmienione grafiki: {Podmienione}");
        }

        // --- reguły ---

        public MapaUstawienia Ustawienia { get; private set; }
        public MapaOknoInfo OknoUrzadz { get; private set; }
        // Polecany zestaw (decyzja właściciela 19.10): A1, B1, C, D1/D2, dok z aktywnym ekranem.
        public MapaPasekZadania PasekZadania { get; private set; }
        public MapaKartaRabatki KartaRabatki { get; private set; }
        public MapaKomunikat Komunikat { get; private set; }
        public MapaDokAktywny DokAktywny { get; private set; }
        public MapaTloOkna TloOkna { get; private set; }
        public readonly List<MapaWstega> Wstegi = new List<MapaWstega>();
        Camera KameraMapy => gra.kamera ? gra.kamera.GetComponent<Camera>() : Camera.main;
        MapaUkladStaly Uklad => uklad ? uklad : (uklad = Komponent<MapaUkladStaly>(gameObject));
        MapaUkladStaly uklad;
        public Button SkrotKronikiPrzycisk { get; private set; }

        // Dok 5 wejść (decyzja właściciela 19.10): Ogród, Sklep (stragan Kup), Spiżarnia (Koszyk: plony, nasiona,
        // bukiety), Urządź (do T26 okienko „wkrótce” z przejściem do rozbudowy na mapie), Okolica. Kronika — okrągły
        // skrót przy górnym pasku (SkrotKroniki). Nowe wejścia to kopie przycisku doku (ten sam wygląd i układ).
        void DokPiecWejsc(NativeGarden g, Transform dok)
        {
            var ogrod = Znajdz(dok, "Ogród") as RectTransform;
            var sklep = Znajdz(dok, "Sklep") as RectTransform;
            var okolica = Znajdz(dok, "Okolica") as RectTransform;
            var kronika = Znajdz(dok, "Kronika") as RectTransform;
            if (!ogrod || !sklep || !okolica) { Dziennik.Add("dok 5: brak przycisków"); return; }
            var spizarnia = KopiaWejscia(okolica, "Spiżarnia", "ikona_plecak");
            spizarnia.GetComponent<Button>().onClick.AddListener(() => { gra.ZglosAktywnosc(); g.ShowTab(1); });
            var urzadz = KopiaWejscia(okolica, "Urządź", "ikona_urzadz");
            OknoUrzadz = Komponent<MapaOknoInfo>(gameObject);
            OknoUrzadz.Zbuduj(gra, (RectTransform)dok.parent, "Urządź ogród",
                "Ustawianie dekoracji będzie wkrótce.\nTeraz rozbuduj ogród: na mapie dotknij tabliczki ze strzałką.",
                "Rozbuduj ogród", () => { var kam = FindAnyObjectByType<MapaKamera>(); if (kam) kam.UstawMape(); });
            zrobione.Add(OknoUrzadz.Oslona);
            urzadz.GetComponent<Button>().onClick.AddListener(() => { gra.ZglosAktywnosc(); if (g.sheet && g.sheet.activeSelf) g.CloseSheet(); OknoUrzadz.Otworz(); });
            if (kronika) kronika.gameObject.SetActive(false);
            var kolejnosc = new[] { ogrod, sklep, spizarnia, urzadz, okolica };
            float szer = ((RectTransform)dok).rect.width, slot = szer / kolejnosc.Length;
            for (int i = 0; i < kolejnosc.Length; i++)
            {
                var rt = kolejnosc[i];
                rt.anchoredPosition = new Vector2(-szer * 0.5f + slot * (i + 0.5f), rt.anchoredPosition.y);
                rt.sizeDelta = new Vector2(slot - 2f, rt.sizeDelta.y);
                foreach (var t in rt.GetComponentsInChildren<Text>(true))
                    if (t.transform.parent == rt) { t.rectTransform.sizeDelta = new Vector2(slot - 4f, t.rectTransform.sizeDelta.y); Uklad.Zapamietaj(t.rectTransform); }
                Uklad.Zapamietaj(rt);   // GardenHudFocus.LayoutNow układa dawne 4 wejścia od nowa przy zmianie safe area
            }
            Dziennik.Add("dok 5: Ogród, Sklep, Spiżarnia, Urządź, Okolica");
        }

        // Dok pokazuje otwarty ekran: jasny kafel i kreska w kolorze sprawy pod aktywnym wejściem.
        void DokPodswietlenie(NativeGarden g, Transform dok)
        {
            var lista = new List<(RectTransform, MapaSprawa)>();
            foreach (var (nazwa, sprawa) in new[] { ("Ogród", MapaSprawa.Ogrod), ("Sklep", MapaSprawa.Handel), ("Spiżarnia", MapaSprawa.Plony),
                ("Urządź", MapaSprawa.Urzadz), ("Okolica", MapaSprawa.Kronika) })
                if (dok.Find(nazwa) is RectTransform w && w.gameObject.activeSelf) lista.Add((w, sprawa));
            if (lista.Count == 0 || !gra.Ui("pasek")) return;
            DokAktywny = Komponent<MapaDokAktywny>(gameObject);
            DokAktywny.Zbuduj(gra, g, (RectTransform)dok, lista.ToArray());
            Dziennik.Add($"dok: podświetlenie aktywnego ekranu ({lista.Count} wejść)");
        }

        // C: nagłówki okien jako wstęga z liśćmi w kolorze sprawy okna, z jej ikoną. Arkusz HUD: Spiżarnia (koszyk,
        // układanie, bukiety), sadzenie, stary sklep nasion; tytuł rozdziału Kroniki dostaje wstęgę pod napisem.
        // Okienka Ustawień i Urządź: wstęga trochę szersza od dawnego kafla i wyżej, na krawędzi okna.
        void NaglowkiJakoWstegi(NativeGarden g, Transform tresc)
        {
            if (!gra.Ui("wstega")) return;
            if (tresc) foreach (var img in tresc.GetComponentsInChildren<Image>(true))
            {
                string n = img.name.ToLowerInvariant();
                if (!n.Contains("nagłówek") || img.GetComponent<MapaWstega>()) continue;
                MapaSprawa sprawa = MapaSprawa.Kronika;
                string ikona = "ikona_kronika";
                if (n.StartsWith("koszyk") || n.StartsWith("układanie") || n.StartsWith("bukiety")) { sprawa = MapaSprawa.Plony; ikona = "ikona_plecak"; }
                else if (n.StartsWith("sadzenie")) { sprawa = MapaSprawa.Ogrod; ikona = "ikona_nasiona"; }
                else if (n.Contains("sklep")) { sprawa = MapaSprawa.Handel; ikona = "ikona_sklep"; }
                Wstega(img, sprawa, ikona, img.rectTransform.sizeDelta.x);
            }
            // Tytuł rozdziału Kroniki i strony Haliny to sam napis — dostaje wstęgę jako rodzica w tym samym miejscu.
            var tytul = g.journal ? g.journal.heading : null;
            if (tytul && !tytul.transform.parent.GetComponent<MapaWstega>())
            {
                var trt = tytul.rectTransform;
                var img = MapaUi.Obraz("Nagłówek rozdziału · wstęga", trt.parent, gra.Ui("wstega"), Color.white);
                MapaUi.Miejsce(img.rectTransform, trt.anchorMin, new Vector2(0.5f, 0.5f), trt.anchoredPosition, trt.sizeDelta);
                img.rectTransform.SetSiblingIndex(trt.GetSiblingIndex());
                trt.SetParent(img.rectTransform, false);
                Wstega(img, MapaSprawa.Kronika, "ikona_kronika", 362f);
            }
            if (g.journal && g.journal.letter && MapaCzcionki.Halina(gra)) g.journal.letter.font = MapaCzcionki.Halina(gra);   // list Haliny jej pismem
            var naglowekUstawien = Ustawienia && Ustawienia.Oslona ? Znajdz(Ustawienia.Oslona.transform, "Nagłówek") : null;
            if (naglowekUstawien && naglowekUstawien.TryGetComponent(out Image u))
            {
                ((RectTransform)naglowekUstawien).anchoredPosition = new Vector2(0f, 110f);
                Wstega(u, null, "ikona_ustawienia", 340f);
            }
            var naglowekUrzadz = OknoUrzadz && OknoUrzadz.Oslona ? Znajdz(OknoUrzadz.Oslona.transform, "Nagłówek") : null;
            if (naglowekUrzadz && naglowekUrzadz.TryGetComponent(out Image z))
            {
                ((RectTransform)naglowekUrzadz).anchoredPosition = new Vector2(0f, 128f);
                Wstega(z, MapaSprawa.Urzadz, "ikona_urzadz", 360f);
            }
            Dziennik.Add($"C: nagłówki jako wstęgi: {Wstegi.Count}");
        }

        void Wstega(Image img, MapaSprawa? sprawa, string ikona, float szerokosc)
        {
            var w = MapaWstega.Zamien(gra, img, sprawa, ikona, szerokosc);
            if (!w) return;
            zrobione.Add(img);
            Wstegi.Add(w);
            Podmienione++;
        }

        // Czcionki „Polecana”: wszystkie napisy Baloo 2 Bold -> ExtraBold (jedna tekstura czcionki), komunikaty
        // i opisy Nunito (MapaKomunikat, MapaOknoInfo), słowa Haliny Playpen Sans (dymek, list).
        void Czcionki()
        {
            if (!gra.czcionkaTytul) { Dziennik.Add("czcionki: brak Baloo 2 ExtraBold — bez zmian"); return; }
            Dziennik.Add($"czcionki: {MapaCzcionki.PodmienBaloo(gra)} napisów Baloo 2 Bold -> ExtraBold");
        }

        RectTransform KopiaWejscia(RectTransform wzor, string nazwa, string ikona)
        {
            var kopia = (RectTransform)Instantiate(wzor.gameObject, wzor.parent, false).transform;
            kopia.name = nazwa;
            if (kopia.TryGetComponent(out Graphic tloKopii)) zrobione.Add(tloKopii);   // przezroczyste jak oryginał, bez kafla z Wszystkie()
            var b = kopia.GetComponent<Button>();
            b.onClick = new Button.ButtonClickedEvent();
            foreach (var t in kopia.GetComponentsInChildren<Text>(true)) if (t.transform.parent == kopia) { t.text = nazwa; t.name = nazwa; }
            var obraz = Znajdz(kopia, "Ikona źródłowa")?.GetComponent<Image>();
            if (obraz && gra.Ui(ikona)) { obraz.sprite = gra.Ui(ikona); obraz.preserveAspect = true; }
            var strefa = kopia.Find("Strefa dotyku");
            if (strefa) DestroyImmediate(strefa.gameObject);   // kopia dostaje własną strefę (MapaStrefaDotyku niżej)
            return kopia;
        }

        // Kronika: okrągła kapsuła z notatnikiem na lewo od etykiety śledzonego zadania (jak koło zębate w pasku);
        // etykieta zwęża się o jej szerokość. Otwiera tę samą Kronikę co dawny przycisk doku.
        void SkrotKroniki(NativeGarden g, Transform etykieta)
        {
            var et = etykieta as RectTransform;
            if (!et || !gra.Ui("ikona_kronika")) return;
            float bok = Mathf.Max(52f, et.sizeDelta.y + 12f), odstep = 8f;
            var go = new GameObject("Kronika · skrót", typeof(RectTransform), typeof(Image), typeof(Button), typeof(GardenButtonPress));
            go.transform.SetParent(et.parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = et.anchorMin; rt.anchorMax = et.anchorMax; rt.pivot = new Vector2(0.5f, 0.5f);
            float lewy = et.anchoredPosition.x - et.sizeDelta.x * et.pivot.x;
            rt.anchoredPosition = new Vector2(lewy + bok * 0.5f, et.anchoredPosition.y + et.sizeDelta.y * (0.5f - et.pivot.y));
            rt.sizeDelta = new Vector2(bok, bok);
            var tlo = go.GetComponent<Image>();
            tlo.sprite = gra.Ui("kapsula_okragla");
            zrobione.Add(tlo);
            var b = go.GetComponent<Button>();
            b.targetGraphic = tlo;
            b.onClick.AddListener(() => { gra.ZglosAktywnosc(); g.ShowTab(3); });
            var ik = new GameObject("Ikona", typeof(RectTransform), typeof(Image));
            ik.transform.SetParent(rt, false);
            var irt = (RectTransform)ik.transform;
            irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
            irt.sizeDelta = new Vector2(bok * 0.68f, bok * 0.68f);
            var img = ik.GetComponent<Image>();
            img.sprite = gra.Ui("ikona_kronika"); img.preserveAspect = true; img.raycastTarget = false;
            // Etykieta zadania przesunięta w prawo o kapsułę i odstęp (prawa krawędź bez zmian).
            et.sizeDelta = new Vector2(et.sizeDelta.x - bok - odstep, et.sizeDelta.y);
            et.anchoredPosition = new Vector2(et.anchoredPosition.x + (bok + odstep) * (1f - et.pivot.x), et.anchoredPosition.y);
            foreach (Transform c in et)
            {
                var crt = (RectTransform)c;
                if (c.TryGetComponent(out Text tekst)) crt.sizeDelta = new Vector2(Mathf.Min(crt.sizeDelta.x, et.sizeDelta.x - 16f), crt.sizeDelta.y);
                else if (c.name.StartsWith("Dotyk")) crt.sizeDelta = new Vector2(et.sizeDelta.x, crt.sizeDelta.y);   // obszar dotyku etykiety
                Uklad.Zapamietaj(crt);
            }
            Uklad.Zapamietaj(et);
            SkrotKronikiPrzycisk = b;
            Podmienione++;
        }


        // Kolejność paska jak R04: gwiazda (Mądrość), monety, kropla, a w miejscu zegara wzorca — Ustawienia
        // (Dźwięk/Wibracje), na końcu plecak Koszyka. Każda kapsuła jedzie razem ze swoją liczbą i starą ikoną
        // (rodzeństwo w jej dawnym zakresie x); liczba na środku części kapsuły na prawo od ikony.
        void UkladPaskaR04(NativeGarden g, Transform hud)
        {
            var pasek = Znajdz(hud, "Waluty") as RectTransform;
            var plecak = g.journal && g.journal.basketButton ? g.journal.basketButton.transform as RectTransform : null;
            var gwiazda = Znajdz(pasek, "Mądrość · kapsuła") as RectTransform;
            var monety = Znajdz(pasek, "Monety · kapsuła") as RectTransform;
            var kropla = Znajdz(pasek, "Krople Rosy · kapsuła") as RectTransform;
            if (!pasek || !gwiazda || !monety || !kropla || !plecak || plecak.parent != pasek) { Dziennik.Add("pasek R04: brak elementów"); return; }
            float szer = pasek.rect.width, wys = gwiazda.sizeDelta.y, okragla = Mathf.Min(plecak.sizeDelta.x, wys) - 2f;
            // Szerokości: gwiazda i monety ciaśniej niż dotąd, by zmieścić okrągłą kapsułę Ustawień.
            var elementy = new (RectTransform rt, float w)[] { (gwiazda, 120f), (monety, 152f), (kropla, kropla.sizeDelta.x), (null, okragla), (plecak, okragla) };
            float suma = 0f; foreach (var e in elementy) suma += e.w;
            float odstep = Mathf.Max(4f, (szer - suma) / (elementy.Length - 1)), x = -szer * 0.5f;
            var towarzysze = new Dictionary<RectTransform, List<RectTransform>>();
            foreach (var e in elementy)
            {
                if (!e.rt || e.rt == plecak) continue;
                var lista = new List<RectTransform>();
                float x0 = e.rt.anchoredPosition.x - e.rt.sizeDelta.x * 0.5f, x1 = e.rt.anchoredPosition.x + e.rt.sizeDelta.x * 0.5f;
                foreach (Transform s in pasek)
                    if (s != e.rt && s is RectTransform srt && srt.anchorMin == e.rt.anchorMin && srt.anchoredPosition.x > x0 && srt.anchoredPosition.x < x1
                        && System.Array.FindIndex(elementy, o => o.rt == srt) < 0)
                        lista.Add(srt);
                towarzysze[e.rt] = lista;
            }
            Vector2 miejsceUstawien = Vector2.zero;
            foreach (var e in elementy)
            {
                float srodek = x + e.w * 0.5f;
                x += e.w + odstep;
                if (!e.rt) { miejsceUstawien = new Vector2(srodek, gwiazda.anchoredPosition.y); continue; }
                float stary = e.rt.anchoredPosition.x, staraSzer = e.rt.sizeDelta.x;
                e.rt.anchoredPosition = new Vector2(srodek, e.rt.anchoredPosition.y);
                if (e.rt == plecak) { e.rt.sizeDelta = new Vector2(e.w, e.w); continue; }
                e.rt.sizeDelta = new Vector2(e.w, e.rt.sizeDelta.y);
                if (!towarzysze.TryGetValue(e.rt, out var lista)) continue;
                float ikona = wys * 0.9f, cyfry = srodek - e.w * 0.5f + ikona + (e.w - ikona) * 0.5f;
                foreach (var t in lista)
                {
                    bool liczba = t.GetComponent<Text>();
                    t.anchoredPosition = new Vector2(liczba ? cyfry : srodek + (t.anchoredPosition.x - stary) * e.w / staraSzer, t.anchoredPosition.y);
                    if (liczba) t.sizeDelta = new Vector2(Mathf.Min(t.sizeDelta.x, e.w - ikona - 6f), t.sizeDelta.y);
                }
            }
            // Dzieci kapsuły (np. liczba Kropli Rosy) — wewnątrz kapsuły, bez zmian.
            Ustawienia = Komponent<MapaUstawienia>(gameObject);
            var warstwa = pasek.parent as RectTransform;
            Ustawienia.Zbuduj(gra, pasek, miejsceUstawien, new Vector2(okragla, okragla), warstwa);
            if (Ustawienia.Oslona) zrobione.Add(Ustawienia.Oslona);   // przyciemnienie, nie pigułka (Wszystkie)
            Dziennik.Add($"pasek R04: gwiazda, monety, kropla, ustawienia, plecak (odstęp {odstep:F0})");
        }

        // Paczki nasion jak w R04: sama torebka, bez wpieczonego kafla z ramką (ui.py: paczka_<gatunek>).
        // Katalog gatunków dostaje kopię w pamięci (asset w projekcie bez zmian), więc stragan, dymek „Posadź”
        // i reakcje biorą nowe paczki; obrazy już zbudowanego HUD podmieniamy wg starego sprite'a.
        public readonly Dictionary<Sprite, Sprite> Paczki = new Dictionary<Sprite, Sprite>();

        void PaczkiBezRamki(NativeGarden g)
        {
            if (!g.speciesCatalog || g.speciesCatalog.entries == null) return;
            var kopia = Instantiate(g.speciesCatalog);
            kopia.name = g.speciesCatalog.name + " (mapa)";
            foreach (var w in kopia.entries)
            {
                if (w?.rule == null || !w.seedPacket) continue;
                var nowa = gra.Ui("paczka_" + w.rule.id);
                if (!nowa) continue;
                Paczki[w.seedPacket] = nowa;
                w.seedPacket = nowa;
            }
            g.speciesCatalog = kopia;
            int n = 0;
            foreach (var img in g.hud.GetComponentsInChildren<Image>(true))
                if (img.sprite && Paczki.TryGetValue(img.sprite, out var s)) { img.sprite = s; img.preserveAspect = true; n++; }
            Dziennik.Add($"paczki bez ramki: {Paczki.Count} gatunków, {n} obrazów HUD");
        }

        void Kapsula(Transform hud, string nazwa, string sprite, string staraIkona)
        {
            var t = Znajdz(hud, nazwa);
            if (!t) { Dziennik.Add("brak " + nazwa); return; }
            Tlo(t.GetComponent<Graphic>(), sprite, false);
            if (!t.parent) return;
            var ikona = Znajdz(t.parent, staraIkona);
            if (!ikona) ikona = Znajdz(t, staraIkona);
            var obraz = ikona ? ikona.GetComponent<Image>() : null;
            if (obraz) { obraz.enabled = false; zrobione.Add(obraz); }
            // Liczba na środku wysokości kapsuły (w scenie liczba Mądrości jest przesunięta pod dawną etykietę „pkt opieki”).
            var rt = (RectTransform)t;
            float x0 = rt.anchoredPosition.x - rt.sizeDelta.x * 0.5f, x1 = rt.anchoredPosition.x + rt.sizeDelta.x * 0.5f;
            foreach (Transform s in t.parent)
            {
                if (s == t || !s.TryGetComponent(out Text liczba) || !(s is RectTransform srt)) continue;
                // Dawna etykieta „pkt opieki” nad liczbą: w R04 kapsuła ma tylko ikonę i liczbę.
                if (s.name.StartsWith("Opieka · ")) { liczba.enabled = false; continue; }
                if (srt.anchorMin != rt.anchorMin || srt.anchorMax != rt.anchorMax) continue;
                if (srt.anchoredPosition.x < x0 || srt.anchoredPosition.x > x1) continue;
                srt.anchoredPosition = new Vector2(srt.anchoredPosition.x, rt.anchoredPosition.y);
                liczba.alignment = TextAnchor.MiddleCenter;
            }
        }

        void Przycisk(Transform t, string sprite, string wcisniety)
        {
            if (!t) return;
            var b = t.GetComponent<Button>();
            var tlo = b ? b.targetGraphic : t.GetComponent<Graphic>();
            Tlo(tlo, sprite, false);
            if (b && wcisniety != null) StanyPigulki(b, wcisniety);
        }

        // Pigułka R07: stan wciśnięty i wyłączony to osobne sprite'y zestawu (SpriteSwap zamiast przyciemnienia);
        // GardenButtonPress dalej ją ściska, a MapaStanPrzycisku tonuje napis wyłączonego.
        void StanyPigulki(Button b, string wcisniety)
        {
            if (!gra.Ui(wcisniety)) return;
            var stany = b.spriteState;
            stany.pressedSprite = gra.Ui(wcisniety); stany.disabledSprite = gra.Ui("przycisk_nieaktywny");
            b.spriteState = stany;
            b.transition = Selectable.Transition.SpriteSwap;
        }

        // Notatnik Kroniki (ten sam co w doku) przy etykiecie śledzonego zadania; napis przesunięty w prawo.
        void IkonaKroniki(Transform etykieta)
        {
            var s = gra.Ui("ikona_kronika");
            if (!etykieta || !s || Znajdz(etykieta, "Ikona Kroniki")) return;
            var r = ((RectTransform)etykieta).rect;
            float bok = Mathf.Max(24f, r.height * 0.9f);
            var go = new GameObject("Ikona Kroniki", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(etykieta, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 0.5f);
            rt.anchoredPosition = new Vector2(bok * 0.2f, 0);
            rt.sizeDelta = new Vector2(bok, bok);
            var img = go.GetComponent<Image>();
            img.sprite = s; img.preserveAspect = true; img.raycastTarget = false;
            foreach (Transform c in etykieta)
                if (c.TryGetComponent(out Text tekst))
                {
                    var trt = tekst.rectTransform;
                    trt.anchoredPosition += new Vector2(bok * 0.55f, 0);
                    trt.sizeDelta -= new Vector2(bok * 1.1f, 0);
                }
            Podmienione++;
        }

        // Kolorowa pigułka R07: biały napis z ciemną obwódką w kolorze obręczy (czytelny na zieleni i błękicie).
        public static readonly Color ObwodkaZielona = new Color(0.19f, 0.33f, 0.13f), ObwodkaNiebieska = new Color(0.10f, 0.26f, 0.42f),
            ObwodkaZlota = new Color(0.46f, 0.27f, 0.07f);

        static void Napisy(Image tlo, string sprite)
        {
            if (!tlo || !sprite.StartsWith("przycisk_") || sprite == "przycisk_nieaktywny") return;
            var obwodka = sprite.Contains("niebieski") ? ObwodkaNiebieska : sprite.Contains("zloty") ? ObwodkaZlota : ObwodkaZielona;
            Komponent<MapaStanPrzycisku>(tlo.gameObject).Ustaw(obwodka);
        }

        void Zamknij(Transform x)
        {
            var b = x.GetComponent<Button>();
            var tlo = b ? b.targetGraphic as Image : x.GetComponent<Image>();
            if (!tlo || !gra.Ui("zamknij")) return;
            UstawSprite(tlo, gra.Ui("zamknij"), Image.Type.Simple);
            tlo.preserveAspect = true;
            foreach (var t in x.GetComponentsInChildren<Text>(true)) if (t.text.Trim() == "×" || t.text.Trim() == "x") t.enabled = false;
        }

        // Każdy przycisk ze zwykłym tłem (RoundedGardenPanel bez sprite'a) dostaje sprite wg koloru: krem → kafel R04,
        // zieleń/złoto/błękit → pigułka R07. Karty list przewijanych też (GardenDrawerTouchLayout pomija tło karty,
        // szukając jej ikony).
        void Wszystkie(Transform korzen)
        {
            foreach (var b in korzen.GetComponentsInChildren<Button>(true))
            {
                var img = b.targetGraphic as Image;
                if (!img || zrobione.Contains(img) || img.sprite) continue;
                if (img.rectTransform.rect.height < 40f) continue;
                Color.RGBToHSV(img.color, out float h, out float s, out float v);
                string sprite = s < 0.3f && v > 0.72f ? "kafel"
                    : h >= 0.19f && h <= 0.45f ? "przycisk_zielony"
                    : h >= 0.06f && h < 0.19f && s >= 0.3f ? "przycisk_zloty"
                    : h >= 0.48f && h <= 0.7f ? "przycisk_niebieski" : null;
                if (sprite == null) continue;
                Tlo(img, sprite, false);
                // Złote pigułki (np. „Kup” w panelu miejsca) wciskają się jak Podlej i Zbierz.
                if (sprite == "przycisk_zloty") StanyPigulki(b, "przycisk_zloty_wcisniety");
            }
        }

        // Pigułki (przyciski, kapsuły) skalują obramowanie do wysokości; kafel, arkusz i karta mają stałe
        // narożniki wzorca (bez grubych ram na wysokich kafelkach), zmniejszane tylko, gdy się nie mieszczą.
        void Tlo(Graphic g, string sprite, bool staleObramowanie)
        {
            var img = g as Image;
            var s = gra.Ui(sprite);
            if (!img || !s || zrobione.Contains(img)) return;
            UstawSprite(img, s, s.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple);
            bool pigulka = sprite.StartsWith("przycisk_") || sprite.StartsWith("kapsula_");
            if (img.type == Image.Type.Sliced) Komponent<MapaSkalaObramowania>(img.gameObject).Ustaw(staleObramowanie || !pigulka);
            Napisy(img, sprite);
        }

        void UstawSprite(Image img, Sprite s, Image.Type typ)
        {
            img.sprite = s;
            img.type = typ;
            img.color = Color.white;
            img.pixelsPerUnitMultiplier = 1f;
            img.SetAllDirty();
            zrobione.Add(img);
            Podmienione++;
        }

        void Ikona(Image ikona, string sprite, float skala)
        {
            var s = gra.Ui(sprite);
            if (!ikona || !s) return;
            ikona.sprite = s;
            ikona.preserveAspect = true;
            ikona.color = Color.white;
            ikona.rectTransform.localScale = Vector3.one * skala;
            zrobione.Add(ikona);
            Podmienione++;
        }

        // TryGetComponent zamiast „GetComponent ?? AddComponent” (w Edytorze brak komponentu to „fałszywy null”).
        static T Komponent<T>(GameObject go) where T : Component => go.TryGetComponent(out T c) ? c : go.AddComponent<T>();

        static Transform Znajdz(Transform korzen, string nazwa)
        {
            if (!korzen) return null;
            foreach (var t in korzen.GetComponentsInChildren<Transform>(true)) if (t.name == nazwa) return t;
            return null;
        }
    }
}
