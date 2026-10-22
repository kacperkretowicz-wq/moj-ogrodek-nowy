using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Stragan Pana Jana w układzie wzorca R04 (decyzja właściciela 18.10): u góry obraz straganu wycięty
    // z R04 i wyostrzony (Tools/Mapa/ui.py), pod nim kremowy arkusz z zakładkami „Kup” i „Sprzedaj” (jak
    // „Rośliny”/„Zwierzęta” w R07, z linią pod spodem), siatką kart z paskiem ceny (moneta + liczba),
    // zielonym przyciskiem R07 i koralowym X. „Kup”: nasiona z katalogu gry
    // (NativeGarden.BuySeedsForSpecies). „Sprzedaj”: partie z Koszyka, liczba i kwota przed potwierdzeniem,
    // klientka Basia (T14: NativeGarden.SellAtStall — jedna płatność, numer oferty, zapis).
    // Bez grafik i cieni rysowanych w kodzie: tła, karty i przyciski to sprite'y zestawu UI.
    public sealed class MapaStragan : MonoBehaviour
    {
        public const float MinKartaDp = 52f, MinDotykDp = 48f, MinTekstDp = 11f;
        const float CzasBlokady = 0.45f;
        const float Pasek = 94f;           // wysokość paska ceny karty (px sprite'a karta)
        const float ZakladkaY = -36f, ZakladkaH = 150f;   // zakładki od góry arkusza; aktywna nachodzi na linię

        public bool Otwarty => panel && panel.gameObject.activeSelf;
        public Canvas Kanwa => kanwa;
        public RectTransform ObrazStraganu => obraz ? obraz.rectTransform : null;
        public RectTransform Arkusz => arkusz;
        public Button PrzyciskSprzedaj => glowny;
        public Button PrzyciskGlowny => glowny;
        public Button PrzyciskAnuluj => zamknij;
        public Button PrzyciskZamknij => zamknij;
        public Button PrzyciskMniej => mniej;
        public Button PrzyciskWiecej => wiecej;
        public Button PrzyciskWszystkie => wszystkie;
        public Button ZakladkaKup => zakladkaKup;
        public Button ZakladkaSprzedaj => zakladkaSprzedaj;
        public bool Sprzedaz { get; private set; } = true;
        public int LiczbaKart { get { int n = 0; foreach (var k in karty) if (k.go.activeSelf) n++; return n; } }
        public Button Karta(int i) => i >= 0 && i < karty.Count && karty[i].go.activeSelf ? karty[i].przycisk : null;
        public bool MaWybor => Sprzedaz ? wybrana != null : wybranyGatunek != null;
        public GardenStallOffer Oferta { get; private set; }
        public string Klient { get; private set; } = GardenStall.FirstCustomer;
        public string TekstOferty => opis ? opis.text : "";
        public int AktywneMonety { get; private set; }
        public bool OstatniaUdana { get; private set; }
        public bool OstatniaPierwsza { get; private set; }
        public long OstatniaKwota { get; private set; }
        public string WybranyGatunek => wybranyGatunek;
        public int OstatnioKupione { get; private set; }

        static readonly Color Braz = new Color(0.36f, 0.24f, 0.18f, 1f);      // #5c3d2e
        static readonly Color BrazMiekki = new Color(0.482f, 0.353f, 0.235f, 1f);   // #7b5a3c
        static readonly Color Biel = Color.white;
        static readonly Color ObwodkaZielona = new Color(0.19f, 0.33f, 0.13f);

        sealed class KartaUi
        {
            public GameObject go;
            public Button przycisk;
            public Image tlo, ikona, moneta;
            public Text nazwa, cena, licznik;
            public GardenCropSelection partia;
            public string gatunek;
            public bool zablokowana;
        }

        sealed class Moneta
        {
            public RectTransform rt;
            public Image obraz;
            public Vector2 start, koniec;
            public float wiek;
            public bool aktywna;
        }

        MapaGra gra;
        Font czcionka;
        System.Func<string, Sprite> ui;
        Canvas kanwa;
        RectTransform korzen, tlo, blokadaGory, bezpieczny, panel, arkusz, siatka, okno, rzadIlosci;
        Image obraz, linia;
        Text opis, liczbaTekst, glownyTekst, pustyTekst;
        Button glowny, zamknij, mniej, wiecej, wszystkie, zakladkaKup, zakladkaSprzedaj;
        readonly List<KartaUi> karty = new List<KartaUi>();
        readonly Moneta[] monety = new Moneta[6];
        GardenCropSelection wybrana;
        string wybranyGatunek;
        int liczba;
        float blokadaDo, odswiezenie, wskazowkaCzas;
        RectTransform celWskazowki;
        bool zbudowany;

        // --- Budowa ---

        public void Zbuduj(MapaGra gra, Font czcionka)
        {
            this.gra = gra;
            ZbudujUi(czcionka, gra.Ui, RenderMode.ScreenSpaceOverlay, Vector2.zero);
        }

        void ZbudujUi(Font font, System.Func<string, Sprite> sprite, RenderMode tryb, Vector2 rozmiarTestowy)
        {
            if (zbudowany) return;
            zbudowany = true;
            czcionka = font ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ui = sprite ?? (_ => null);

            var root = new GameObject("Stragan", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            korzen = (RectTransform)root.transform;
            kanwa = root.GetComponent<Canvas>();
            kanwa.renderMode = tryb;
            kanwa.sortingOrder = 45;   // nad UI mapy (40) i HUD ogrodu (10)
            var scaler = root.GetComponent<CanvasScaler>();
            if (tryb == RenderMode.WorldSpace) { korzen.sizeDelta = rozmiarTestowy; scaler.enabled = false; }
            else
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080, 2340);
                scaler.matchWidthOrHeight = 0.5f;
            }

            // Pod stragan: mapa przyciemniona; górny pasek HUD (monety) zostaje widoczny, ale nieklikalny.
            tlo = Prostokat("Tlo", korzen);
            var tloObraz = tlo.gameObject.AddComponent<Image>();
            tloObraz.color = new Color(0.16f, 0.11f, 0.08f, 0.45f);
            var tloPrzycisk = tlo.gameObject.AddComponent<Button>();
            tloPrzycisk.transition = Selectable.Transition.None;
            tloPrzycisk.onClick.AddListener(Zamknij);
            blokadaGory = Prostokat("Blokada gornego paska", korzen);
            blokadaGory.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0);

            bezpieczny = Prostokat("Bezpieczny obszar", korzen);
            panel = Prostokat("Panel", bezpieczny);

            // Stragan z wzorca: pełna szerokość, proporcje oryginału, przyklejony do góry panelu.
            var go = new GameObject("Stragan Pana Jana", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            go.transform.SetParent(panel, false);
            obraz = go.GetComponent<Image>();
            obraz.sprite = ui("stragan");
            obraz.raycastTarget = true;
            var ort = obraz.rectTransform;
            ort.anchorMin = new Vector2(0, 1); ort.anchorMax = new Vector2(1, 1); ort.pivot = new Vector2(0.5f, 1);
            ort.offsetMin = ort.offsetMax = Vector2.zero;
            var fit = go.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fit.aspectRatio = obraz.sprite ? obraz.sprite.rect.width / obraz.sprite.rect.height : 1080f / 584f;

            // Kremowy arkusz od dolnej krawędzi straganu do dołu ekranu.
            arkusz = Prostokat("Arkusz", panel);
            var ark = arkusz.gameObject.AddComponent<Image>();
            ark.sprite = ui("arkusz"); ark.type = Image.Type.Sliced;
            if (!ark.sprite) ark.color = new Color(0.99f, 0.96f, 0.89f);
            arkusz.offsetMin = new Vector2(14, 0);

            // Linia pod zakładkami (R07): od marginesu do marginesu arkusza; aktywna zakładka ją przerywa.
            linia = Obrazek("Linia pod zakladkami", arkusz, ui("linia"));
            linia.type = Image.Type.Sliced;
            if (!linia.sprite) { linia.enabled = true; linia.color = new Color(0.78f, 0.64f, 0.5f); }
            float grubosc = linia.sprite ? linia.sprite.rect.height : 5f;
            var lrt = linia.rectTransform;
            lrt.anchorMin = new Vector2(0, 1); lrt.anchorMax = new Vector2(1, 1); lrt.pivot = new Vector2(0.5f, 0);
            lrt.offsetMin = new Vector2(30, ZakladkaY - ZakladkaH); lrt.offsetMax = new Vector2(-30, ZakladkaY - ZakladkaH + grubosc);
            zakladkaKup = Zakladka("Kup", new Vector2(40, ZakladkaY));
            zakladkaKup.onClick.AddListener(() => PokazZakladke(false));
            zakladkaSprzedaj = Zakladka("Sprzedaj", new Vector2(380, ZakladkaY));
            zakladkaSprzedaj.onClick.AddListener(() => PokazZakladke(true));

            zamknij = Przycisk("Zamknij", korzen, ui("zamknij"), "", 70, Biel, false);
            var zr = (RectTransform)zamknij.transform;
            zr.anchorMin = zr.anchorMax = zr.pivot = new Vector2(0.5f, 0.5f);
            zr.sizeDelta = new Vector2(150, 150);
            if (!ui("zamknij")) zamknij.GetComponentInChildren<Text>().text = "×";
            zamknij.onClick.AddListener(Zamknij);

            // Siatka kart (3 kolumny) w przewijanym oknie.
            var okienko = new GameObject("Oferty", typeof(RectTransform), typeof(RectMask2D), typeof(ScrollRect));
            okienko.transform.SetParent(arkusz, false);
            okno = (RectTransform)okienko.transform;
            okno.anchorMin = Vector2.zero; okno.anchorMax = Vector2.one;
            okno.offsetMin = new Vector2(24, 486); okno.offsetMax = new Vector2(-24, -196);
            var tresc = new GameObject("Siatka", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            tresc.transform.SetParent(okno, false);
            siatka = (RectTransform)tresc.transform;
            siatka.anchorMin = new Vector2(0, 1); siatka.anchorMax = new Vector2(1, 1); siatka.pivot = new Vector2(0.5f, 1);
            siatka.offsetMin = siatka.offsetMax = Vector2.zero;
            var grid = tresc.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(290, 327); grid.spacing = new Vector2(26, 22);
            grid.childAlignment = TextAnchor.UpperLeft;          // jak R04: karty od lewej, wyśrodkowane w UstawUklad
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 3;
            grid.padding = new RectOffset(0, 0, 4, 12);
            tresc.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var przewijanie = okienko.GetComponent<ScrollRect>();
            przewijanie.content = siatka; przewijanie.horizontal = false; przewijanie.vertical = true;
            przewijanie.movementType = ScrollRect.MovementType.Clamped;
            pustyTekst = Napis("Pusto", okno, "", 40, BrazMiekki, TextAnchor.MiddleCenter);

            // Opis oferty, liczba sztuk (tylko sprzedaż) i przycisk główny.
            opis = Napis("Opis", arkusz, "", 40, Braz, TextAnchor.MiddleCenter);
            Dol(opis.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 386), new Vector2(1000, 96));
            var rzad = new GameObject("Liczba sztuk", typeof(RectTransform));
            rzad.transform.SetParent(arkusz, false);
            rzadIlosci = (RectTransform)rzad.transform;
            rzadIlosci.anchorMin = new Vector2(0, 0); rzadIlosci.anchorMax = new Vector2(1, 0);
            rzadIlosci.pivot = new Vector2(0.5f, 0); rzadIlosci.offsetMin = new Vector2(0, 226); rzadIlosci.offsetMax = new Vector2(0, 376);
            mniej = Przycisk("Mniej", rzadIlosci, ui("kafel"), "−", 72, Braz, false);
            Dol((RectTransform)mniej.transform, new Vector2(0, 0), new Vector2(40, 0), new Vector2(150, 150));
            mniej.onClick.AddListener(() => ZmienLiczbe(-1));
            liczbaTekst = Napis("Liczba", rzadIlosci, "", 46, Braz, TextAnchor.MiddleCenter);
            Dol(liczbaTekst.rectTransform, new Vector2(0, 0), new Vector2(200, 0), new Vector2(250, 150));
            wiecej = Przycisk("Wiecej", rzadIlosci, ui("kafel"), "+", 64, Braz, false);
            Dol((RectTransform)wiecej.transform, new Vector2(0, 0), new Vector2(460, 0), new Vector2(150, 150));
            wiecej.onClick.AddListener(() => ZmienLiczbe(1));
            wszystkie = Przycisk("Wszystkie", rzadIlosci, ui("kafel"), "Wszystkie", 38, Braz, false);
            Dol((RectTransform)wszystkie.transform, new Vector2(1, 0), new Vector2(-40, 0), new Vector2(330, 150));
            wszystkie.onClick.AddListener(Wszystkie);

            // Przycisk główny jak „Odbierz wszystko” (R07): zielona pigułka, biały napis z ciemną obwódką.
            glowny = Przycisk("Glowny", arkusz, ui("przycisk_zielony"), "", 54, Biel, true);
            Dol((RectTransform)glowny.transform, new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(760, 150));
            glownyTekst = glowny.GetComponentInChildren<Text>();
            glowny.gameObject.AddComponent<MapaStanPrzycisku>().Ustaw(ObwodkaZielona);   // stonowany napis, gdy wyłączony
            var stany = glowny.spriteState;
            stany.pressedSprite = ui("przycisk_zielony_wcisniety"); stany.disabledSprite = ui("przycisk_nieaktywny");
            glowny.spriteState = stany;
            if (stany.pressedSprite) glowny.transition = Selectable.Transition.SpriteSwap;
            glowny.onClick.AddListener(Akcja);

            panel.gameObject.SetActive(false);
            tlo.gameObject.SetActive(false);
            blokadaGory.gameObject.SetActive(false);
            zamknij.gameObject.SetActive(false);
        }

        Button Zakladka(string tekst, Vector2 pozycja)
        {
            var b = Przycisk("Zakladka " + tekst, arkusz, ui("zakladka"), tekst, 46, Braz, false);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pozycja; rt.sizeDelta = new Vector2(320, ZakladkaH);
            b.transition = Selectable.Transition.None;
            return b;
        }

        // --- Otwieranie, zakładki, dane ---

        public void Otworz(string klient = GardenStall.FirstCustomer, bool sprzedaz = true)
        {
            var g = gra ? gra.Ogrod : null;
            if (!zbudowany || !g) return;
            // The same visible panel/customer remains one visit even if an entry point
            // opens it again. Switching Buy/Sell tabs cannot create another customer.
            if (!Otwarty || Klient != klient) g.EndStallVisit();
            if (g.sheet && g.sheet.activeSelf) g.CloseSheet();
            var mapaUi = gra.GetComponent<MapaRoot>();
            if (mapaUi) mapaUi.Pokaz(null);
            Klient = klient;
            OstatniaUdana = OstatniaPierwsza = false; OstatniaKwota = 0; OstatnioKupione = 0;
            panel.gameObject.SetActive(true);
            tlo.gameObject.SetActive(true);
            blokadaGory.gameObject.SetActive(true);
            zamknij.gameObject.SetActive(true);
            UstawObszary();
            PokazZakladke(sprzedaz, true);
            gra.Dzwieki?.TouchMaterial(GardenAudioMaterial.Wood);
        }

        public void PokazZakladke(bool sprzedaz) => PokazZakladke(sprzedaz, false);

        void PokazZakladke(bool sprzedaz, bool otwarcie)
        {
            if (!otwarcie && sprzedaz == Sprzedaz) return;
            Sprzedaz = sprzedaz;
            if (sprzedaz && gra && gra.Ogrod) gra.Ogrod.BeginStallVisit(Klient);
            wybrana = null; wybranyGatunek = null;
            Ustaw(zakladkaKup, !sprzedaz);
            Ustaw(zakladkaSprzedaj, sprzedaz);
            rzadIlosci.gameObject.SetActive(sprzedaz);
            okno.offsetMin = new Vector2(24, sprzedaz ? 486 : 330);
            if (opis) Dol(opis.rectTransform, new Vector2(0.5f, 0), new Vector2(0, sprzedaz ? 386 : 226), new Vector2(1000, 96));
            Odswiez(true);
            gra?.ZglosAktywnosc();
        }

        // Aktywna zakładka (kremowa, otwarta od dołu) sięga przez linię; nieaktywna (beżowa) stoi na linii.
        void Ustaw(Button zakladka, bool aktywna)
        {
            var img = zakladka.targetGraphic as Image;
            var s = ui(aktywna ? "zakladka_aktywna" : "zakladka");
            if (img && s) img.sprite = s;
            float grubosc = linia && linia.sprite ? linia.sprite.rect.height : 0f;
            var rt = (RectTransform)zakladka.transform;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, aktywna ? ZakladkaH : ZakladkaH - grubosc);
            if (aktywna) rt.SetAsLastSibling();
            var t = zakladka.GetComponentInChildren<Text>();
            if (t)
            {
                t.color = aktywna ? Braz : BrazMiekki;
                t.rectTransform.offsetMin = new Vector2(14, aktywna ? 6 + grubosc : 6);
            }
        }

        public void Zamknij()
        {
            if (!zbudowany || !panel.gameObject.activeSelf) return;
            if (gra && gra.Ogrod) gra.Ogrod.EndStallVisit();
            panel.gameObject.SetActive(false);
            tlo.gameObject.SetActive(false);
            blokadaGory.gameObject.SetActive(false);
            zamknij.gameObject.SetActive(false);
            Wskaz(null, null);
            wybrana = null; wybranyGatunek = null;
            gra?.ZglosAktywnosc();
        }

        // Safe area (jak HUD); górny pasek HUD poza panelem — monety widoczne przy kupnie i sprzedaży.
        void UstawObszary()
        {
            Rect n = NativeGarden.SafeAreaOverride ?? new Rect(Screen.safeArea.xMin / Mathf.Max(1, Screen.width), Screen.safeArea.yMin / Mathf.Max(1, Screen.height),
                Screen.safeArea.width / Mathf.Max(1, Screen.width), Screen.safeArea.height / Mathf.Max(1, Screen.height));
            bezpieczny.anchorMin = n.min; bezpieczny.anchorMax = n.max;
            bezpieczny.offsetMin = bezpieczny.offsetMax = Vector2.zero;
            float gora = 210f;
            var g = gra ? gra.Ogrod : null;
            if (g && g.coinDestination)
            {
                Canvas.ForceUpdateCanvases();
                var rogi = new Vector3[4];
                g.coinDestination.GetWorldCorners(rogi);
                var hud = g.coinDestination.GetComponentInParent<Canvas>();
                var lok = DoLokalnych(bezpieczny, rogi[0], hud ? hud.rootCanvas : null);
                float odGory = bezpieczny.rect.yMax - lok.y + 26f;
                if (odGory > 80f && odGory < 520f) gora = odGory;
            }
            UstawUklad(gora);
        }

        void UstawUklad(float gora)
        {
            panel.offsetMax = new Vector2(0, -gora);
            Canvas.ForceUpdateCanvases();
            float wysStraganu = panel.rect.width / (obraz.sprite ? obraz.sprite.rect.width / obraz.sprite.rect.height : 1080f / 584f);
            arkusz.offsetMax = new Vector2(-14, -wysStraganu);
            arkusz.offsetMin = new Vector2(14, 0);
            float goraKanwy = korzen.rect.yMax - DoLokalnych(korzen, panel.TransformPoint(new Vector3(0, panel.rect.yMax, 0)), kanwa).y;
            tlo.offsetMax = new Vector2(0, -Mathf.Max(0f, goraKanwy));
            blokadaGory.anchorMin = new Vector2(0, 1); blokadaGory.anchorMax = Vector2.one;
            blokadaGory.offsetMin = new Vector2(0, -Mathf.Max(0f, goraKanwy)); blokadaGory.offsetMax = Vector2.zero;
            // Siatka 3 kolumn wyśrodkowana w oknie; niepełny wiersz zaczyna się od lewej (jak R04).
            Canvas.ForceUpdateCanvases();
            var grid = siatka.GetComponent<GridLayoutGroup>();
            float szerSiatki = 3 * grid.cellSize.x + 2 * grid.spacing.x;
            grid.padding.left = Mathf.Max(0, Mathf.FloorToInt((okno.rect.width - szerSiatki) * 0.5f));
            // X na prawym górnym rogu arkusza (jak R04).
            Canvas.ForceUpdateCanvases();
            var rogi = new Vector3[4];
            arkusz.GetWorldCorners(rogi);
            Vector2 rog = korzen.InverseTransformPoint(rogi[2]);
            ((RectTransform)zamknij.transform).anchoredPosition = rog + new Vector2(-30f, 4f) - korzen.rect.center;
        }

        Vector2 DoLokalnych(RectTransform cel, Vector3 swiat, Canvas zrodlo)
        {
            var kamZ = zrodlo && zrodlo.renderMode != RenderMode.ScreenSpaceOverlay ? zrodlo.worldCamera : null;
            Vector2 ekran = RectTransformUtility.WorldToScreenPoint(kamZ, swiat);
            var kamM = kanwa.renderMode != RenderMode.ScreenSpaceOverlay ? kanwa.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(cel, ekran, kamM, out var lok);
            return lok;
        }

        public void Odswiez(bool nowe = false)
        {
            var g = gra ? gra.Ogrod : null;
            if (!g || g.state?.stock == null) return;
            int n = Sprzedaz ? KartySprzedazy(g) : KartyZakupu(g);
            for (int i = n; i < karty.Count; i++) { karty[i].go.SetActive(false); karty[i].partia = null; karty[i].gatunek = null; }
            pustyTekst.text = Sprzedaz ? "Spiżarnia jest pusta.\nZbierz dojrzałe kwiaty z rabatek." : "Brak nasion do kupienia.";
            pustyTekst.gameObject.SetActive(n == 0);
            if (Sprzedaz)
            {
                // Przy otwarciu pierwsza partia wybrana w całości (jedno dotknięcie „Sprzedaj”);
                // po sprzedaży wybór znika — jedna przyjęta oferta = jedna sprzedaż.
                if (wybrana != null && g.ProductCount(wybrana) <= 0) wybrana = null;
                if (nowe && wybrana == null && n > 0) { wybrana = karty[0].partia; liczba = g.ProductCount(wybrana); }
                if (wybrana != null) liczba = Mathf.Clamp(liczba, 1, Mathf.Max(1, g.ProductCount(wybrana)));
            }
            else if (nowe && wybranyGatunek == null && n > 0 && !karty[0].zablokowana) wybranyGatunek = karty[0].gatunek;
            AktualizujOferte();
        }

        int KartySprzedazy(NativeGarden g)
        {
            int indeks = 0;
            foreach (var stock in g.state.stock)
            {
                if (stock == null || stock.inventory <= 0) continue;
                var rule = g.RuleForSpecies(stock.species);
                if (rule == null) continue;
                foreach (var wybor in g.ProductChoices(stock.species))
                {
                    int ile = g.ProductCount(wybor);
                    if (ile <= 0) continue;
                    var oferta = g.StallOffer(wybor, 1, Klient);
                    var k = KartaNr(indeks++);
                    k.partia = wybor; k.gatunek = stock.species; k.zablokowana = false;
                    k.ikona.sprite = IkonaPlonu(stock.species); k.ikona.enabled = k.ikona.sprite; k.ikona.color = Color.white;
                    k.nazwa.text = rule.name + " · " + GardenCropInventory.QualityName(wybor.quality);
                    k.licznik.text = "×" + ile; k.licznik.transform.parent.gameObject.SetActive(true);
                    Cena(k, oferta.unitPrice.ToString(), true);
                }
            }
            return indeks;
        }

        int KartyZakupu(NativeGarden g)
        {
            var lista = new List<(GardenSpeciesVisual w, bool otwarty)>();
            foreach (var w in g.SupportedGroundSpecies())
                if (w?.rule != null && w.seedPacket) lista.Add((w, g.CanGrowSpecies(w.rule.id)));
            lista.Sort((a, b) => a.otwarty != b.otwarty ? (a.otwarty ? -1 : 1) : a.w.rule.seedPrice.CompareTo(b.w.rule.seedPrice));
            int indeks = 0;
            foreach (var (w, otwarty) in lista)
            {
                var k = KartaNr(indeks++);
                k.partia = null; k.gatunek = w.rule.id; k.zablokowana = !otwarty;
                k.ikona.sprite = w.seedPacket; k.ikona.enabled = true; k.ikona.color = otwarty ? Color.white : new Color(1, 1, 1, 0.45f);
                k.nazwa.text = w.rule.name;
                int masz = g.SeedCount(w.rule.id);
                k.licznik.text = "×" + masz; k.licznik.transform.parent.gameObject.SetActive(masz > 0);
                Cena(k, !otwarty ? "zamknięte" : w.rule.seedPrice > 0 ? w.rule.seedPrice.ToString() : "gratis", otwarty && w.rule.seedPrice > 0);
            }
            return indeks;
        }

        // Pasek ceny: moneta + liczba (jak R04) albo sam napis na środku (gratis, zamknięte).
        static void Cena(KartaUi k, string tekst, bool zMoneta)
        {
            k.cena.text = tekst;
            k.moneta.enabled = zMoneta && k.moneta.sprite;
            var crt = k.cena.rectTransform;
            crt.pivot = new Vector2(zMoneta ? 0f : 0.5f, 0.5f);
            crt.anchoredPosition = new Vector2(zMoneta ? -8f : 0f, Pasek * 0.5f + 4);
            crt.sizeDelta = new Vector2(zMoneta ? 150f : 250f, 70f);
            k.cena.alignment = zMoneta ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            k.cena.fontSize = zMoneta ? 46 : 38;
        }

        Sprite IkonaPlonu(string gatunek)
        {
            var g = gra.Ogrod;
            var w = g.speciesCatalog ? g.speciesCatalog.Find(gatunek) : null;
            return w != null && w.phases != null && w.phases.Length > 3 ? w.phases[3] : null;
        }

        KartaUi KartaNr(int i)
        {
            while (karty.Count <= i) karty.Add(NowaKarta(karty.Count));
            var k = karty[i];
            k.go.SetActive(true);
            return k;
        }

        KartaUi NowaKarta(int i)
        {
            var go = new GameObject("Karta " + i, typeof(RectTransform), typeof(Image), typeof(Button), typeof(GardenButtonPress));
            go.transform.SetParent(siatka, false);
            var k = new KartaUi { go = go, tlo = go.GetComponent<Image>(), przycisk = go.GetComponent<Button>() };
            k.tlo.sprite = ui("karta"); k.tlo.type = Image.Type.Sliced;
            if (k.tlo.sprite) go.AddComponent<MapaSkalaObramowania>().Ustaw(true);
            if (!k.tlo.sprite) k.tlo.color = new Color(0.99f, 0.95f, 0.87f);
            k.przycisk.targetGraphic = k.tlo;
            k.przycisk.onClick.AddListener(() => Wybierz(k));
            var rt = (RectTransform)go.transform;
            k.ikona = Obrazek("Ikona", rt, null);
            var irt = k.ikona.rectTransform;
            irt.anchorMin = new Vector2(0.18f, 0); irt.anchorMax = new Vector2(0.82f, 1);
            irt.offsetMin = new Vector2(0, Pasek + 62); irt.offsetMax = new Vector2(0, -18);
            k.ikona.preserveAspect = true;
            k.nazwa = Napis("Nazwa", rt, "", 34, Braz, TextAnchor.MiddleCenter);
            k.nazwa.resizeTextForBestFit = true; k.nazwa.resizeTextMinSize = 34; k.nazwa.resizeTextMaxSize = 34;
            k.nazwa.horizontalOverflow = HorizontalWrapMode.Overflow;
            var nrt = k.nazwa.rectTransform;
            nrt.anchorMin = new Vector2(0, 0); nrt.anchorMax = new Vector2(1, 0);
            nrt.offsetMin = new Vector2(10, Pasek + 6); nrt.offsetMax = new Vector2(-10, Pasek + 58);
            // Pasek ceny: moneta + liczba (jak R04).
            k.moneta = Obrazek("Moneta", rt, gra && gra.Ogrod ? gra.Ogrod.coinSprite : null);
            var mrt = k.moneta.rectTransform;
            mrt.anchorMin = mrt.anchorMax = new Vector2(0.5f, 0); mrt.pivot = new Vector2(1, 0.5f);
            mrt.anchoredPosition = new Vector2(-14, Pasek * 0.5f + 4); mrt.sizeDelta = new Vector2(58, 58);
            k.moneta.preserveAspect = true;
            k.cena = Napis("Cena", rt, "", 46, Braz, TextAnchor.MiddleLeft);
            var crt = k.cena.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0); crt.pivot = new Vector2(0, 0.5f);
            crt.anchoredPosition = new Vector2(-8, Pasek * 0.5f + 4); crt.sizeDelta = new Vector2(150, 70);
            // Licznik w rogu (masz / w koszyku).
            var odznaka = Obrazek("Odznaka", rt, ui("kafel"));
            odznaka.type = Image.Type.Sliced;
            var ort = odznaka.rectTransform;
            ort.anchorMin = ort.anchorMax = ort.pivot = new Vector2(1, 1);
            ort.anchoredPosition = new Vector2(-14, -14); ort.sizeDelta = new Vector2(104, 64);
            if (odznaka.sprite) odznaka.gameObject.AddComponent<MapaSkalaObramowania>().Ustaw(true);
            k.licznik = Napis("Licznik", ort, "", 34, Braz, TextAnchor.MiddleCenter);
            k.licznik.rectTransform.offsetMin = k.licznik.rectTransform.offsetMax = Vector2.zero;
            return k;
        }

        void Wybierz(KartaUi k)
        {
            var g = gra ? gra.Ogrod : null;
            if (!g) return;
            gra.ZglosAktywnosc();
            gra.Dzwieki?.Touch();
            if (Sprzedaz)
            {
                if (k.partia == null) return;
                wybrana = k.partia; liczba = g.ProductCount(wybrana);
            }
            else
            {
                if (k.zablokowana) { opis.text = g.SpeciesUnlockHint(k.gatunek); wybranyGatunek = null; AktualizujWybor(); glowny.interactable = false; return; }
                wybranyGatunek = k.gatunek;
            }
            AktualizujOferte();
        }

        void ZmienLiczbe(int o)
        {
            if (wybrana == null || !gra || !gra.Ogrod) return;
            gra.ZglosAktywnosc();
            liczba = Mathf.Clamp(liczba + o, 1, Mathf.Max(1, gra.Ogrod.ProductCount(wybrana)));
            AktualizujOferte();
        }

        void Wszystkie()
        {
            if (wybrana == null || !gra || !gra.Ogrod) return;
            gra.ZglosAktywnosc();
            liczba = gra.Ogrod.ProductCount(wybrana);
            AktualizujOferte();
        }

        public void UstawWybor(GardenCropSelection wybor, int ile)
        {
            wybrana = wybor; liczba = ile;
            AktualizujOferte();
        }

        void AktualizujWybor()
        {
            foreach (var k in karty)
            {
                bool ta = k.go.activeSelf && (Sprzedaz
                    ? k.partia != null && wybrana != null && k.partia.species == wybrana.species && k.partia.quality == wybrana.quality
                      && GardenCropSelection.EmptyColor(k.partia.color) == GardenCropSelection.EmptyColor(wybrana.color)
                    : k.gatunek != null && k.gatunek == wybranyGatunek);
                var s = ui(ta ? "karta_wybrana" : "karta");
                if (s) k.tlo.sprite = s; else k.tlo.color = ta ? new Color(1f, 0.93f, 0.68f) : new Color(0.99f, 0.95f, 0.87f);
            }
        }

        void AktualizujOferte()
        {
            var g = gra ? gra.Ogrod : null;
            if (!g) return;
            AktualizujWybor();
            if (Sprzedaz)
            {
                Oferta = wybrana != null ? g.StallOffer(wybrana, liczba, Klient) : default;
                bool dobra = Oferta.Valid;
                string kto = GardenStall.CustomerName(Klient).Split(' ')[0];
                liczbaTekst.text = wybrana != null ? liczba + " szt." : "–";
                if (dobra)
                {
                    opis.text = kto + " zapłaci: " + Oferta.count + " × " + Oferta.unitPrice + " = " + Oferta.total + " " + GardenStall.Monety(Oferta.total);
                    glownyTekst.text = "Sprzedaj · " + Oferta.total;
                }
                else { opis.text = LiczbaKart > 0 ? "Wybierz partię plonów." : ""; glownyTekst.text = "Sprzedaj"; }
                glowny.interactable = dobra;
                mniej.interactable = dobra && liczba > 1;
                wiecej.interactable = dobra && liczba < Oferta.available;
                wszystkie.interactable = dobra && liczba < Oferta.available;
                glowny.gameObject.SetActive(LiczbaKart > 0);
                rzadIlosci.gameObject.SetActive(LiczbaKart > 0);
            }
            else
            {
                Oferta = default;
                var rule = wybranyGatunek != null ? g.RuleForSpecies(wybranyGatunek) : null;
                bool stac = rule != null && g.state.coins >= rule.seedPrice && g.CanGrowSpecies(wybranyGatunek);
                if (rule != null)
                {
                    opis.text = rule.name + " · paczka nasion · w koszyku " + g.SeedCount(wybranyGatunek)
                        + (rule.id == "rose" || rule.id == "lavender" ? " · dobra na noc" : "")
                        + (g.state.coins < rule.seedPrice ? " · brakuje " + (rule.seedPrice - g.state.coins) + " " + GardenStall.Monety(rule.seedPrice - g.state.coins) : "");
                    glownyTekst.text = rule.seedPrice > 0 ? "Kup · " + rule.seedPrice : "Weź · gratis";
                }
                else if (LiczbaKart > 0 && glowny.interactable) { opis.text = "Wybierz nasiona."; glownyTekst.text = "Kup"; }
                glowny.interactable = stac;
                glowny.gameObject.SetActive(LiczbaKart > 0);
            }
        }

        // --- Akcja: kup albo sprzedaj ---

        void Akcja()
        {
            if (Sprzedaz) Sprzedaj(); else Kup();
        }

        public void Sprzedaj()
        {
            var g = gra ? gra.Ogrod : null;
            if (!g || !Otwarty || !Sprzedaz || Time.unscaledTime < blokadaDo) return;
            blokadaDo = Time.unscaledTime + CzasBlokady;
            var oferta = Oferta;
            if (!oferta.Valid) return;
            gra.ZglosAktywnosc();
            string nazwa = g.RuleForSpecies(oferta.selection.species)?.name ?? oferta.selection.species;
            if (!g.SellAtStall(oferta, null, out var paragon))
            {
                OstatniaUdana = false;
                opis.text = paragon.message;
                Odswiez();
                return;
            }
            OstatniaUdana = true; OstatniaPierwsza = paragon.firstSale; OstatniaKwota = paragon.total;
            gra.ZaliczSprzedaz(paragon);
            gra.Dzwieki?.PurchaseConfirmed();
            LotMonet((RectTransform)glowny.transform, true);
            wybrana = null;
            Odswiez();
            string kto = GardenStall.CustomerName(Klient).Split(' ')[0];
            opis.text = kto + " kupiła: " + nazwa + " ×" + paragon.offer.count + " za " + paragon.total + " " + GardenStall.Monety(paragon.total) + ".";
        }

        public void Kup()
        {
            var g = gra ? gra.Ogrod : null;
            if (!g || !Otwarty || Sprzedaz || wybranyGatunek == null || Time.unscaledTime < blokadaDo) return;
            blokadaDo = Time.unscaledTime + CzasBlokady;
            gra.ZglosAktywnosc();
            var rule = g.RuleForSpecies(wybranyGatunek);
            int przed = g.SeedCount(wybranyGatunek);
            if (!g.BuySeedsForSpecies(wybranyGatunek)) { opis.text = rule != null && g.state.coins < rule.seedPrice ? "Brakuje monet na te nasiona." : "Tych nasion nie można teraz kupić."; return; }
            OstatnioKupione = g.SeedCount(wybranyGatunek) - przed;
            gra.ZaliczZakupNasion(wybranyGatunek);
            gra.Dzwieki?.PurchaseConfirmed();
            LotMonet((RectTransform)glowny.transform, false);
            Odswiez();
        }

        void LotMonet(RectTransform punkt, bool doLicznika)
        {
            var g = gra.Ogrod;
            if (!g.coinSprite || !g.coinDestination) return;
            if (monety[0] == null)
                for (int i = 0; i < monety.Length; i++)
                {
                    var go = new GameObject("Moneta straganu " + i, typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(korzen, false);
                    var rt = (RectTransform)go.transform;
                    rt.anchorMin = rt.anchorMax = Vector2.one * 0.5f;
                    rt.sizeDelta = new Vector2(56, 56);
                    var img = go.GetComponent<Image>();
                    img.raycastTarget = false;
                    monety[i] = new Moneta { rt = rt, obraz = img };
                    go.SetActive(false);
                }
            var hud = g.coinDestination.GetComponentInParent<Canvas>();
            Vector2 przycisk = DoLokalnych(korzen, punkt.position, kanwa);
            Vector2 licznik = DoLokalnych(korzen, g.coinDestination.position, hud ? hud.rootCanvas : null);
            // Sprzedaż: monety lecą do licznika; zakup: z licznika do straganu.
            Vector2 start = doLicznika ? przycisk : licznik, koniec = doLicznika ? licznik : DoLokalnych(korzen, obraz.rectTransform.position, kanwa);
            for (int i = 0; i < monety.Length; i++)
            {
                var m = monety[i];
                m.start = start + new Vector2((i - 2.5f) * 26f, 0); m.koniec = koniec;
                m.wiek = -i * 0.04f; m.aktywna = true;
                m.obraz.sprite = g.coinSprite; m.obraz.color = Color.clear;
                m.rt.anchoredPosition = m.start; m.rt.localScale = Vector3.one;
                m.rt.SetAsLastSibling();
                m.rt.gameObject.SetActive(true);
            }
        }

        // --- Wskazówka samouczka: wskazany przycisk lub karta delikatnie pulsuje ---

        public string TekstWskazowki { get; private set; }
        public RectTransform CelWskazowki => celWskazowki;
        public void Wskaz(RectTransform cel, string tekst)
        {
            var nowy = cel && cel.gameObject.activeInHierarchy && Otwarty ? cel : null;
            if (celWskazowki && celWskazowki != nowy) celWskazowki.localScale = Vector3.one;
            if (nowy != celWskazowki) wskazowkaCzas = 0f;
            celWskazowki = nowy;
            TekstWskazowki = nowy ? tekst : null;
        }

        void Update()
        {
            if (!zbudowany) return;
            float dt = Time.unscaledDeltaTime;
            AktywneMonety = 0;
            foreach (var m in monety)
            {
                if (m == null || !m.aktywna) continue;
                m.wiek += dt;
                if (m.wiek >= 0.7f) { m.aktywna = false; m.rt.gameObject.SetActive(false); continue; }
                AktywneMonety++;
                if (m.wiek < 0f) continue;
                float u = m.wiek / 0.7f, e = u * u * (3f - 2f * u);
                Vector2 ster = (m.start + m.koniec) * 0.5f + new Vector2(-120f, 160f);
                m.rt.anchoredPosition = (1f - e) * (1f - e) * m.start + 2f * (1f - e) * e * ster + e * e * m.koniec;
                m.rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, e);
                m.obraz.color = new Color(1, 1, 1, Mathf.Min(1f, (1f - u) * 6f));
            }
            if (!Otwarty) return;
            if (celWskazowki)
            {
                wskazowkaCzas += dt;
                celWskazowki.localScale = Vector3.one * (1f + 0.05f * (0.5f - 0.5f * Mathf.Cos(wskazowkaCzas * 5f)));
            }
            // Zmiana koszyka lub monet poza panelem odświeża karty i kwotę (bez cichej innej ceny).
            odswiezenie += dt;
            if (odswiezenie >= 0.5f) { odswiezenie = 0f; Odswiez(); }
        }

        // --- Walidator układu (EditMode i audyt proporcji) ---

        // Test EditMode: ten sam układ na kanwie WorldSpace o podanym rozmiarze, z n kartami zastępczymi.
        public string[] UkladTestowy(Font font, MapaUiSprite[] zestaw, Vector2 rozmiarKanwy, int kart, float jednostekNaDp, bool sprzedaz)
        {
            ZbudujUi(font, n => { foreach (var w in zestaw ?? new MapaUiSprite[0]) if (w != null && w.nazwa == n) return w.sprite; return null; },
                RenderMode.WorldSpace, rozmiarKanwy);
            bezpieczny.anchorMin = Vector2.zero; bezpieczny.anchorMax = Vector2.one;
            panel.gameObject.SetActive(true);
            zamknij.gameObject.SetActive(true);
            Sprzedaz = sprzedaz;
            rzadIlosci.gameObject.SetActive(sprzedaz && kart > 0);
            okno.offsetMin = new Vector2(24, sprzedaz ? 486 : 330);
            Dol(opis.rectTransform, new Vector2(0.5f, 0), new Vector2(0, sprzedaz ? 386 : 226), new Vector2(1000, 96));
            UstawUklad(210f);
            for (int i = 0; i < kart; i++)
            {
                var k = KartaNr(i);
                k.nazwa.text = "Róża Angielska · zwykły"; k.licznik.text = "×4"; k.cena.text = "16";
            }
            pustyTekst.text = kart == 0 ? "Spiżarnia jest pusta." : "";
            pustyTekst.gameObject.SetActive(kart == 0);
            glowny.gameObject.SetActive(kart > 0);
            opis.text = "Basia zapłaci: 4 × 16 = 64 monety";
            liczbaTekst.text = "4 szt.";
            glownyTekst.text = "Sprzedaj · 64";
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(siatka);
            Canvas.ForceUpdateCanvases();
            return SprawdzUklad(jednostekNaDp);
        }

        // Prostokąty w jednostkach kanwy straganu; jednostekNaDp przelicza progi dp.
        public string[] SprawdzUklad(float jednostekNaDp)
        {
            var bledy = new List<string>();
            if (!zbudowany || !panel.gameObject.activeInHierarchy) { bledy.Add("panel straganu nie jest otwarty"); return bledy.ToArray(); }
            Rect panelR = W(panel), arkuszR = W(arkusz), straganR = W(obraz.rectTransform);
            if (straganR.height < 150f * jednostekNaDp) bledy.Add($"obraz straganu za niski: {straganR.height / jednostekNaDp:F0} dp");
            if (arkuszR.yMax > straganR.yMin + 1f) bledy.Add("arkusz zasłania stragan");
            if (!Wewnatrz(panelR, straganR) || !Wewnatrz(panelR, arkuszR)) bledy.Add("stragan lub arkusz poza panelem/safe area");
            var oknoR = W(okno);
            int widoczne = 0;
            foreach (var k in karty)
            {
                if (!k.go.activeSelf) continue;
                var r = W((RectTransform)k.go.transform);
                if (Mathf.Min(r.width, r.height) < MinKartaDp * jednostekNaDp) bledy.Add($"{k.go.name} {Mathf.Min(r.width, r.height) / jednostekNaDp:F0} dp < {MinKartaDp}");
                if (r.yMin >= oknoR.yMin - 1f && r.yMax <= oknoR.yMax + 1f) { widoczne++; if (!Wewnatrz(arkuszR, r)) bledy.Add(k.go.name + " poza arkuszem"); }
            }
            if (LiczbaKart > 0 && widoczne == 0) bledy.Add("żadna karta nie jest w pełni widoczna");
            foreach (var b in new[] { glowny, zamknij, mniej, wiecej, wszystkie, zakladkaKup, zakladkaSprzedaj })
            {
                if (!b.gameObject.activeInHierarchy) continue;
                var r = W((RectTransform)b.transform);
                if (Mathf.Min(r.width, r.height) < MinDotykDp * jednostekNaDp) bledy.Add($"przycisk {b.name} {Mathf.Min(r.width, r.height) / jednostekNaDp:F0} dp < {MinDotykDp}");
                if (b != zamknij && !Wewnatrz(arkuszR, r)) bledy.Add($"przycisk {b.name} poza arkuszem");
            }
            var przyciski = new[] { glowny, mniej, wiecej, wszystkie, zakladkaKup, zakladkaSprzedaj };
            for (int i = 0; i < przyciski.Length; i++)
                for (int j = i + 1; j < przyciski.Length; j++)
                    if (przyciski[i].gameObject.activeInHierarchy && przyciski[j].gameObject.activeInHierarchy
                        && W((RectTransform)przyciski[i].transform).Overlaps(W((RectTransform)przyciski[j].transform)))
                        bledy.Add($"przyciski {przyciski[i].name} i {przyciski[j].name} nachodzą");
            foreach (var b in przyciski)
                if (b.gameObject.activeInHierarchy && W((RectTransform)b.transform).Overlaps(oknoR) && b != zakladkaKup && b != zakladkaSprzedaj)
                    bledy.Add($"przycisk {b.name} nachodzi na karty");
            if (W(opis.rectTransform).Overlaps(W((RectTransform)glowny.transform))) bledy.Add("opis nachodzi na przycisk główny");
            foreach (var t in korzen.GetComponentsInChildren<Text>(false))
            {
                if (string.IsNullOrEmpty(t.text)) continue;
                int rozmiar = t.resizeTextForBestFit ? t.resizeTextMinSize : t.fontSize;
                if (rozmiar < MinTekstDp * jednostekNaDp) bledy.Add($"tekst {t.name} {rozmiar / jednostekNaDp:F1} dp < {MinTekstDp}");
            }
            return bledy.ToArray();
        }

        Rect W(RectTransform rt)
        {
            var rogi = new Vector3[4];
            rt.GetWorldCorners(rogi);
            Vector2 a = korzen.InverseTransformPoint(rogi[0]), c = korzen.InverseTransformPoint(rogi[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y));
        }

        static bool Wewnatrz(Rect zew, Rect wew) => wew.xMin >= zew.xMin - 1f && wew.xMax <= zew.xMax + 1f && wew.yMin >= zew.yMin - 1f && wew.yMax <= zew.yMax + 1f;

        // --- Pomocnicze UI (sprite'y zestawu R04/R01, Baloo 2, tekst #5c3d2e) ---

        static RectTransform Prostokat(string nazwa, Transform rodzic)
        {
            var go = new GameObject(nazwa, typeof(RectTransform));
            go.transform.SetParent(rodzic, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static Image Obrazek(string nazwa, Transform rodzic, Sprite sprite)
        {
            var go = new GameObject(nazwa, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(rodzic, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite; img.raycastTarget = false; img.enabled = sprite;
            return img;
        }

        Text Napis(string nazwa, Transform rodzic, string tekst, int rozmiar, Color kolor, TextAnchor wyrownanie)
        {
            var go = new GameObject(nazwa, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(rodzic, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(14, 6); rt.offsetMax = new Vector2(-14, -6);
            var t = go.GetComponent<Text>();
            t.font = czcionka; t.fontSize = rozmiar; t.color = kolor; t.alignment = wyrownanie;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.text = tekst;
            return t;
        }

        // Przycisk ze sprite'em 9-slice; skalaWysokosci: obramowanie skaluje się do wysokości przycisku.
        Button Przycisk(string nazwa, Transform rodzic, Sprite sprite, string tekst, int rozmiar, Color kolorTekstu, bool skalaWysokosci)
        {
            var go = new GameObject(nazwa, typeof(RectTransform), typeof(Image), typeof(Button), typeof(GardenButtonPress));
            go.transform.SetParent(rodzic, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = sprite && sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
            img.preserveAspect = img.type == Image.Type.Simple;
            if (!sprite) img.color = new Color(0.99f, 0.95f, 0.87f);
            var b = go.GetComponent<Button>();
            b.targetGraphic = img;
            var kolory = b.colors; kolory.disabledColor = new Color(0.82f, 0.82f, 0.82f, 0.75f); b.colors = kolory;
            if (sprite && img.type == Image.Type.Sliced) go.AddComponent<MapaSkalaObramowania>().Ustaw(!skalaWysokosci);
            Napis("Tekst", go.transform, tekst, rozmiar, kolorTekstu, TextAnchor.MiddleCenter);
            return b;
        }

        static void Dol(RectTransform rt, Vector2 kotwica, Vector2 pozycja, Vector2 rozmiar)
        {
            rt.anchorMin = rt.anchorMax = kotwica;
            rt.pivot = new Vector2(kotwica.x, 0f);
            rt.anchoredPosition = pozycja;
            rt.sizeDelta = rozmiar;
        }
    }
}
