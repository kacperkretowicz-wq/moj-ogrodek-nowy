using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // T14: podstawowy stragan przy furtce (bez bazaru). U góry rysunek straganu L1 z Inbox
    // (w7-stall-l1, „deska na dwóch beczkach”) z towarem na blacie i klientką Basią; w dolnym arkuszu
    // partie z Koszyka (gatunek, jakość, liczba, cena za sztukę). Gracz wybiera partię i liczbę, kwota
    // jest widoczna przed „Sprzedaj”. Monety, plony, Kronika i zapis: wyłącznie NativeGarden.SellAtStall.
    // Anuluj/X/tło zamykają bez sprzedaży; po sprzedaży wybór znika, więc podwójne dotknięcie nie sprzeda
    // kolejnej partii, a nieaktualna oferta jest odrzucana w GardenStall (numer oferty).
    public sealed class MapaStragan : MonoBehaviour
    {
        // Miary walidatora: dp liczone jak w audycie proporcji (1080 px = 2,625 px/dp).
        public const float MinKartaDp = 52f, MinDotykDp = 48f, MinTekstDp = 11f;
        public const float ArkuszWysokosc = 1060f;
        const float CzasBlokady = 0.45f;

        public bool Otwarty => panel && panel.gameObject.activeSelf;
        public Canvas Kanwa => kanwa;
        public RectTransform ObrazStraganu => obrazStraganu ? (RectTransform)obrazStraganu.transform : null;
        public RectTransform ObrazKlientki => obrazKlientki ? (RectTransform)obrazKlientki.transform : null;
        public RectTransform Arkusz => arkusz;
        public Button PrzyciskSprzedaj => sprzedaj;
        public Button PrzyciskAnuluj => anuluj;
        public Button PrzyciskZamknij => zamknij;
        public Button PrzyciskMniej => mniej;
        public Button PrzyciskWiecej => wiecej;
        public Button PrzyciskWszystkie => wszystkie;
        public int LiczbaKart { get { int n = 0; foreach (var k in karty) if (k.go.activeSelf) n++; return n; } }
        public Button Karta(int i) => i >= 0 && i < karty.Count && karty[i].go.activeSelf ? karty[i].przycisk : null;
        public bool MaWybor => wybrana != null;
        public GardenStallOffer Oferta { get; private set; }
        public string Klient { get; private set; } = GardenStall.FirstCustomer;
        public string TekstOferty => opisOferty ? opisOferty.text : "";
        public string TekstKlientki => dymekTekst ? dymekTekst.text : "";
        public int AktywneMonety { get; private set; }
        public bool OstatniaUdana { get; private set; }
        public bool OstatniaPierwsza { get; private set; }
        public long OstatniaKwota { get; private set; }

        static readonly Color Krem = new Color(0.98f, 0.95f, 0.87f, 0.98f);
        static readonly Color Braz = new Color(0.36f, 0.24f, 0.18f, 1f);      // #5c3d2e
        static readonly Color BrazJasny = new Color(0.482f, 0.353f, 0.235f, 1f);   // #7b5a3c (STYLE_BIBLE: miękki tekst)
        static readonly Color Zloty = new Color(1f, 0.85f, 0.45f, 1f);
        static readonly Color ZlotyWybor = new Color(1f, 0.93f, 0.68f, 1f);
        static readonly Color Koral = new Color(0.894f, 0.318f, 0.227f, 1f);   // #e4513a (STYLE_BIBLE: czerwień)
        static readonly Color Niebo = new Color(0.84f, 0.92f, 0.93f, 1f);
        static readonly Color Trawa = new Color(0.74f, 0.85f, 0.55f, 1f);

        sealed class KartaUi
        {
            public GameObject go;
            public Button przycisk;
            public RoundedGardenPanel tlo;
            public Image ikona;
            public Text nazwa, ilosc, cena;
            public GardenCropSelection wybor;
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
        Sprite rysunekStraganu, rysunekKlientki;
        Canvas kanwa;
        RectTransform korzen, tlo, blokadaGory, bezpieczny, panel, scena, arkusz, siatka, dymek;
        Image obrazStraganu, obrazKlientki;
        readonly Image[] towar = new Image[3];
        Text dymekTekst, opisOferty, liczbaTekst, sprzedajTekst, pustyTekst, anulujTekst;
        Button sprzedaj, anuluj, zamknij, mniej, wiecej, wszystkie;
        readonly List<KartaUi> karty = new List<KartaUi>();
        readonly Moneta[] monety = new Moneta[6];
        GardenCropSelection wybrana;
        int liczba;
        float blokadaDo, odswiezenie, dymekWiek, wskazowkaCzas;
        RectTransform celWskazowki;
        bool zbudowany;

        // --- Budowa ---

        // dekoracje: oryginały A03 z Inbox w kolejności drzewo, płot, krzew kwitnący, krzew okrągły, kępa trawy, koniczyna.
        public void Zbuduj(MapaGra gra, Font czcionka, Sprite stragan, Sprite klientka, Sprite[] dekoracje)
        {
            this.gra = gra;
            ZbudujUi(czcionka, stragan, klientka, dekoracje, RenderMode.ScreenSpaceOverlay, Vector2.zero);
        }

        void ZbudujUi(Font font, Sprite stragan, Sprite klientka, Sprite[] dekoracje, RenderMode tryb, Vector2 rozmiarTestowy)
        {
            if (zbudowany) return;
            zbudowany = true;
            czcionka = font ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            rysunekStraganu = stragan;
            rysunekKlientki = klientka;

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

            // Przyciemnienie świata pod panelem; górny pasek HUD (monety) zostaje widoczny, ale nieklikalny.
            tlo = Prostokat("Tlo", korzen);
            var tloObraz = tlo.gameObject.AddComponent<Image>();
            tloObraz.color = new Color(0.16f, 0.11f, 0.08f, 0.42f);
            var tloPrzycisk = tlo.gameObject.AddComponent<Button>();
            tloPrzycisk.transition = Selectable.Transition.None;
            tloPrzycisk.onClick.AddListener(Zamknij);
            blokadaGory = Prostokat("Blokada gornego paska", korzen);
            blokadaGory.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0);

            bezpieczny = Prostokat("Bezpieczny obszar", korzen);
            panel = Prostokat("Panel", bezpieczny);

            // Scena „przy furtce” z oryginałów A03: niebo, trawa, drzewo, krzewy i płot w tle, stragan L1 z towarem
            // na blacie, Basia przy ladzie, cienie kontaktowe (alfa 0,22 ≤ 0,28), kępy trawy z przodu; szyld i dymek.
            scena = Prostokat("Scena straganu", panel);
            scena.offsetMin = new Vector2(24, ArkuszWysokosc + 16);
            scena.offsetMax = new Vector2(-24, -8);
            var niebo = scena.gameObject.AddComponent<RoundedGardenPanel>();
            niebo.color = Niebo; niebo.radius = 36; niebo.border = 4; niebo.raycastTarget = true;
            var trawa = Prostokat("Trawa", scena);
            trawa.anchorMax = new Vector2(1, 0.36f);
            trawa.offsetMin = new Vector2(4, 4); trawa.offsetMax = new Vector2(-4, 0);
            var trawaObraz = trawa.gameObject.AddComponent<RoundedGardenPanel>();
            trawaObraz.color = Trawa; trawaObraz.radius = 32; trawaObraz.border = 0; trawaObraz.raycastTarget = false;
            Sprite D(int i) => dekoracje != null && i < dekoracje.Length ? dekoracje[i] : null;
            Dekoracja("Drzewo", D(0), new Vector2(-0.02f, 0.25f), new Vector2(0.3f, 0.95f), false, new Vector4(0.3f, -0.01f, 0.7f, 0.035f));
            Dekoracja("Krzew okragly", D(3), new Vector2(0.2f, 0.27f), new Vector2(0.4f, 0.47f), false);
            Dekoracja("Plot", D(1), new Vector2(0.36f, 0.3f), new Vector2(0.62f, 0.52f), false);
            Dekoracja("Krzew kwitnacy", D(2), new Vector2(0.74f, 0.27f), new Vector2(1.0f, 0.5f), false);
            // Cienie kontaktowe przypięte do dopasowanej ramy sprite'a: dolna krawędź alfy beczek L1 jest 17,7%,
            // a stóp Basi 9,4% nad dołem obrazu (zmierzone na oryginałach), więc cień trzyma się przy każdej proporcji.
            obrazStraganu = Dekoracja("Stragan · rysunek", stragan, new Vector2(0.08f, 0.08f), new Vector2(0.58f, 0.68f), false,
                new Vector4(0.17f, 0.13f, 0.8f, 0.235f));
            // Towar na blacie (deska L1: górna płaszczyzna ok. 55–85% wysokości rysunku).
            for (int i = 0; i < towar.Length; i++)
            {
                var t = new GameObject("Towar " + i, typeof(RectTransform), typeof(Image));
                t.transform.SetParent(obrazStraganu.transform, false);
                var rt = (RectTransform)t.transform;
                float x = 0.36f + i * 0.14f;
                rt.anchorMin = new Vector2(x - 0.09f, 0.56f + (i % 2) * 0.05f);
                rt.anchorMax = new Vector2(x + 0.09f, 0.86f + (i % 2) * 0.05f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                towar[i] = t.GetComponent<Image>();
                towar[i].preserveAspect = true; towar[i].raycastTarget = false; towar[i].enabled = false;
            }
            // Basia stoi przy prawym końcu lady (wzrost ok. 1,7 wysokości blatu z beczkami).
            obrazKlientki = Dekoracja("Basia · klientka", klientka, new Vector2(0.46f, 0.05f), new Vector2(1.02f, 0.76f), false,
                new Vector4(0.37f, 0.065f, 0.73f, 0.125f));
            Dekoracja("Trawa przod L", D(4), new Vector2(0.0f, 0.0f), new Vector2(0.1f, 0.12f), false);
            Dekoracja("Trawa przod P", D(4), new Vector2(0.9f, 0.0f), new Vector2(1.0f, 0.12f), true);
            Dekoracja("Koniczyna", D(5), new Vector2(0.33f, 0.01f), new Vector2(0.43f, 0.09f), false);

            var tytul = Panel("Szyld", scena, new Vector2(0.02f, 0.8f), new Vector2(0.47f, 0.97f), Krem);
            var tytulTekst = Napis("Tekst", tytul, "Stragan przy furtce", 42, Braz, TextAnchor.MiddleCenter);
            tytulTekst.resizeTextForBestFit = true; tytulTekst.resizeTextMinSize = 34; tytulTekst.resizeTextMaxSize = 42;
            dymek = Panel("Dymek Basi", scena, new Vector2(0.5f, 0.78f), new Vector2(0.98f, 0.97f), Krem);
            dymekTekst = Napis("Tekst", dymek, "", 34, Braz, TextAnchor.MiddleCenter);

            // Dolny arkusz: partie, liczba, kwota przed potwierdzeniem.
            arkusz = Panel("Arkusz", panel, Vector2.zero, new Vector2(1, 0), Krem);
            arkusz.pivot = new Vector2(0.5f, 0f);
            arkusz.offsetMin = new Vector2(0, 0); arkusz.offsetMax = new Vector2(0, ArkuszWysokosc);
            arkusz.GetComponent<RoundedGardenPanel>().radius = 40;
            var naglowek = Napis("Naglowek", arkusz, "Twoje plony z Koszyka", 44, Braz, TextAnchor.MiddleLeft);
            Gora(naglowek.rectTransform, 30, 24, 150, 100);
            zamknij = Przycisk("Zamknij", arkusz, "×", 70, Koral, Color.white);
            var zr = (RectTransform)zamknij.transform;
            zr.anchorMin = zr.anchorMax = zr.pivot = new Vector2(1, 1);
            zr.anchoredPosition = new Vector2(-20, -16); zr.sizeDelta = new Vector2(150, 150);
            zamknij.GetComponent<RoundedGardenPanel>().radius = 75;
            zamknij.onClick.AddListener(Zamknij);

            var okno = new GameObject("Partie", typeof(RectTransform), typeof(RectMask2D), typeof(ScrollRect));
            okno.transform.SetParent(arkusz, false);
            var oknoRt = (RectTransform)okno.transform;
            Gora(oknoRt, 24, 178, 24, 362);
            var tresc = new GameObject("Siatka", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            tresc.transform.SetParent(oknoRt, false);
            siatka = (RectTransform)tresc.transform;
            siatka.anchorMin = new Vector2(0, 1); siatka.anchorMax = new Vector2(1, 1); siatka.pivot = new Vector2(0.5f, 1);
            siatka.offsetMin = siatka.offsetMax = Vector2.zero;
            var grid = tresc.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(300, 350); grid.spacing = new Vector2(24, 20);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 3;
            tresc.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var przewijanie = okno.GetComponent<ScrollRect>();
            przewijanie.content = siatka; przewijanie.horizontal = false; przewijanie.vertical = true;
            przewijanie.movementType = ScrollRect.MovementType.Clamped;
            pustyTekst = Napis("Pusty koszyk", oknoRt, "Koszyk jest pusty.\nZbierz dojrzałe kwiaty z rabatek.", 40, BrazJasny, TextAnchor.MiddleCenter);

            mniej = Przycisk("Mniej", arkusz, "−", 72, Krem, Braz);
            UstawDol((RectTransform)mniej.transform, new Vector2(0, 0), new Vector2(30, 352), new Vector2(150, 150));
            mniej.onClick.AddListener(() => ZmienLiczbe(-1));
            liczbaTekst = Napis("Liczba", arkusz, "", 46, Braz, TextAnchor.MiddleCenter);
            UstawDol(liczbaTekst.rectTransform, new Vector2(0, 0), new Vector2(190, 352), new Vector2(250, 150));
            wiecej = Przycisk("Wiecej", arkusz, "+", 64, Krem, Braz);
            UstawDol((RectTransform)wiecej.transform, new Vector2(0, 0), new Vector2(450, 352), new Vector2(150, 150));
            wiecej.onClick.AddListener(() => ZmienLiczbe(1));
            wszystkie = Przycisk("Wszystkie", arkusz, "Wszystkie", 38, Krem, Braz);
            UstawDol((RectTransform)wszystkie.transform, new Vector2(1, 0), new Vector2(-30, 352), new Vector2(330, 150));
            wszystkie.onClick.AddListener(Wszystkie);

            opisOferty = Napis("Kwota", arkusz, "", 40, Braz, TextAnchor.MiddleCenter);
            UstawDol(opisOferty.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 236), new Vector2(1000, 104));

            anuluj = Przycisk("Anuluj", arkusz, "Anuluj", 42, Krem, Braz);
            UstawDol((RectTransform)anuluj.transform, new Vector2(0, 0), new Vector2(30, 60), new Vector2(400, 150));
            anuluj.onClick.AddListener(Zamknij);
            anulujTekst = anuluj.GetComponentInChildren<Text>();
            sprzedaj = Przycisk("Sprzedaj", arkusz, "Sprzedaj", 44, Zloty, Braz);
            UstawDol((RectTransform)sprzedaj.transform, new Vector2(1, 0), new Vector2(-30, 60), new Vector2(560, 150));
            sprzedajTekst = sprzedaj.GetComponentInChildren<Text>();
            sprzedaj.onClick.AddListener(Sprzedaj);

            panel.gameObject.SetActive(false);
            tlo.gameObject.SetActive(false);
            blokadaGory.gameObject.SetActive(false);
        }

        // --- Otwieranie i dane ---

        public void Otworz(string klient = GardenStall.FirstCustomer)
        {
            var g = gra ? gra.Ogrod : null;
            if (!zbudowany || !g) return;
            if (g.sheet && g.sheet.activeSelf) g.CloseSheet();
            var mapaUi = gra.GetComponent<MapaRoot>();
            if (mapaUi) mapaUi.Pokaz(null);
            Klient = klient;
            wybrana = null;
            OstatniaUdana = OstatniaPierwsza = false; OstatniaKwota = 0;
            UstawObszary();
            panel.gameObject.SetActive(true);
            tlo.gameObject.SetActive(true);
            blokadaGory.gameObject.SetActive(true);
            Odswiez(true);
            Dymek(PowitanieKlientki());
            gra.Dzwieki?.TouchMaterial(GardenAudioMaterial.Wood);
        }

        public void Zamknij()
        {
            if (!zbudowany || !panel.gameObject.activeSelf) return;
            panel.gameObject.SetActive(false);
            tlo.gameObject.SetActive(false);
            blokadaGory.gameObject.SetActive(false);
            Wskaz(null, null);
            wybrana = null;
            gra?.ZglosAktywnosc();
        }

        // Safe area (jak HUD) i górny pasek HUD poza panelem: monety pozostają widoczne przy sprzedaży.
        void UstawObszary()
        {
            Rect n = NativeGarden.SafeAreaOverride ?? new Rect(Screen.safeArea.xMin / Mathf.Max(1, Screen.width), Screen.safeArea.yMin / Mathf.Max(1, Screen.height),
                Screen.safeArea.width / Mathf.Max(1, Screen.width), Screen.safeArea.height / Mathf.Max(1, Screen.height));
            bezpieczny.anchorMin = n.min; bezpieczny.anchorMax = n.max;
            bezpieczny.offsetMin = bezpieczny.offsetMax = Vector2.zero;
            float gora = 230f;
            var g = gra ? gra.Ogrod : null;
            if (g && g.coinDestination)
            {
                Canvas.ForceUpdateCanvases();
                var rogi = new Vector3[4];
                g.coinDestination.GetWorldCorners(rogi);
                var hud = g.coinDestination.GetComponentInParent<Canvas>();
                var lok = DoLokalnych(bezpieczny, rogi[0], hud ? hud.rootCanvas : null);
                float odGory = bezpieczny.rect.yMax - lok.y + 34f;
                if (odGory > 80f && odGory < 520f) gora = odGory;
            }
            panel.offsetMax = new Vector2(0, -gora);
            // Tło i blokada w układzie całej kanwy (poza safe area też przyciemnione).
            float goraKanwy = korzen.rect.yMax - DoLokalnych(korzen, panel.TransformPoint(new Vector3(0, panel.rect.yMax, 0)), kanwa).y;
            tlo.offsetMax = new Vector2(0, -Mathf.Max(0f, goraKanwy));
            blokadaGory.anchorMin = new Vector2(0, 1); blokadaGory.anchorMax = Vector2.one;
            blokadaGory.offsetMin = new Vector2(0, -Mathf.Max(0f, goraKanwy)); blokadaGory.offsetMax = Vector2.zero;
        }

        Vector2 DoLokalnych(RectTransform cel, Vector3 swiat, Canvas zrodlo)
        {
            var kamZ = zrodlo && zrodlo.renderMode != RenderMode.ScreenSpaceOverlay ? zrodlo.worldCamera : null;
            Vector2 ekran = RectTransformUtility.WorldToScreenPoint(kamZ, swiat);
            var kamM = kanwa.renderMode != RenderMode.ScreenSpaceOverlay ? kanwa.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(cel, ekran, kamM, out var lok);
            return lok;
        }

        string PowitanieKlientki()
        {
            var g = gra.Ogrod;
            bool pierwsza = g.state.stall == null || !g.state.stall.firstSale;
            if (LiczbaKart == 0) return "„Wpadnę, kiedy zbierzesz plony!”";
            return pierwsza ? "„Dzień dobry! Chętnie zrobię u Ciebie pierwsze zakupy.”" : "„Dzień dobry! Co dziś masz?”";
        }

        void Dymek(string tekst)
        {
            if (dymekTekst.text == tekst) return;
            dymekTekst.text = tekst;
            dymekWiek = 0f;
        }

        public void Odswiez(bool nowe = false)
        {
            var g = gra ? gra.Ogrod : null;
            if (!g || g.state?.stock == null) return;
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
                    k.wybor = wybor;
                    var wizual = g.speciesCatalog ? g.speciesCatalog.Find(stock.species) : null;
                    k.ikona.sprite = wizual != null && wizual.phases != null && wizual.phases.Length > 3 ? wizual.phases[3] : null;
                    k.ikona.enabled = k.ikona.sprite;
                    k.nazwa.text = rule.name;
                    k.ilosc.text = GardenCropInventory.QualityPlural(wybor.quality) + " · ×" + ile;
                    k.cena.text = oferta.unitPrice + " " + GardenStall.Monety(oferta.unitPrice) + "/szt.";
                }
            }
            for (int i = indeks; i < karty.Count; i++) { karty[i].go.SetActive(false); karty[i].wybor = null; }
            pustyTekst.gameObject.SetActive(indeks == 0);
            // Bez wyboru po sprzedaży: jedna przyjęta oferta = jedna sprzedaż. Przy otwarciu
            // straganu pierwsza partia jest wstępnie wybrana w całości (jedno dotknięcie „Sprzedaj”).
            if (wybrana != null && g.ProductCount(wybrana) <= 0) wybrana = null;
            if (nowe && wybrana == null && indeks > 0) { wybrana = karty[0].wybor; liczba = g.ProductCount(wybrana); }
            if (wybrana != null) liczba = Mathf.Clamp(liczba, 1, Mathf.Max(1, g.ProductCount(wybrana)));
            AktualizujOferte();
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
            var rt = Panel("Karta " + i, siatka, Vector2.zero, Vector2.one, Krem);
            var k = new KartaUi { go = rt.gameObject, tlo = rt.GetComponent<RoundedGardenPanel>() };
            k.tlo.radius = 30;
            k.przycisk = rt.gameObject.AddComponent<Button>();
            k.przycisk.targetGraphic = k.tlo;
            rt.gameObject.AddComponent<GardenButtonPress>();
            k.przycisk.onClick.AddListener(() => Wybierz(k));
            var ik = new GameObject("Ikona", typeof(RectTransform), typeof(Image));
            ik.transform.SetParent(rt, false);
            var irt = (RectTransform)ik.transform;
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 1); irt.pivot = new Vector2(0.5f, 1);
            irt.anchoredPosition = new Vector2(0, -16); irt.sizeDelta = new Vector2(150, 150);
            k.ikona = ik.GetComponent<Image>(); k.ikona.preserveAspect = true; k.ikona.raycastTarget = false;
            k.nazwa = Napis("Nazwa", rt, "", 36, Braz, TextAnchor.MiddleCenter);
            Gora(k.nazwa.rectTransform, 8, 166, 8, 56);
            k.nazwa.resizeTextForBestFit = true; k.nazwa.resizeTextMinSize = 34; k.nazwa.resizeTextMaxSize = 36;
            k.ilosc = Napis("Ilosc", rt, "", 34, BrazJasny, TextAnchor.MiddleCenter);
            Gora(k.ilosc.rectTransform, 8, 222, 8, 50);
            k.cena = Napis("Cena", rt, "", 34, new Color(0.55f, 0.36f, 0.08f), TextAnchor.MiddleCenter);
            Gora(k.cena.rectTransform, 8, 274, 8, 52);
            return k;
        }

        void Wybierz(KartaUi k)
        {
            if (k.wybor == null || !gra || !gra.Ogrod) return;
            gra.ZglosAktywnosc();
            gra.Dzwieki?.Touch();
            wybrana = k.wybor;
            liczba = gra.Ogrod.ProductCount(wybrana);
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

        void AktualizujOferte()
        {
            var g = gra ? gra.Ogrod : null;
            if (!g) return;
            foreach (var k in karty)
            {
                bool ta = k.go.activeSelf && k.wybor != null && wybrana != null && k.wybor.species == wybrana.species
                          && k.wybor.quality == wybrana.quality && GardenCropSelection.EmptyColor(k.wybor.color) == GardenCropSelection.EmptyColor(wybrana.color);
                k.tlo.color = ta ? ZlotyWybor : Krem;
                k.tlo.border = ta ? 7 : 4;
                k.tlo.SetVerticesDirty();
            }
            Oferta = wybrana != null ? g.StallOffer(wybrana, liczba, Klient) : default;
            bool dobra = Oferta.Valid;
            string kto = GardenStall.CustomerName(Klient).Split(' ')[0];
            liczbaTekst.text = wybrana != null ? liczba + " szt." : "–";
            if (dobra)
            {
                var rule = g.RuleForSpecies(wybrana.species);
                opisOferty.text = kto + " zapłaci: " + Oferta.count + " × " + Oferta.unitPrice + " = " + Oferta.total + " " + GardenStall.Monety(Oferta.total);
                sprzedajTekst.text = "Sprzedaj · " + Oferta.total;
                Dymek("„Poproszę: " + (rule != null ? rule.name : wybrana.species) + " ×" + Oferta.count + ".”");
            }
            else if (LiczbaKart > 0) { opisOferty.text = "Wybierz partię plonów."; sprzedajTekst.text = "Sprzedaj"; }
            else { opisOferty.text = ""; sprzedajTekst.text = "Sprzedaj"; }
            bool sa = LiczbaKart > 0;
            foreach (var go in new[] { mniej.gameObject, wiecej.gameObject, wszystkie.gameObject, liczbaTekst.gameObject, sprzedaj.gameObject })
                if (go.activeSelf != sa) go.SetActive(sa);
            anulujTekst.text = sa ? "Anuluj" : "Wróć";
            sprzedaj.interactable = dobra;
            mniej.interactable = dobra && liczba > 1;
            wiecej.interactable = dobra && liczba < Oferta.available;
            wszystkie.interactable = dobra && liczba < Oferta.available;
            // Towar na blacie: wybrana partia (do trzech sztuk), inaczej pierwsze partie z koszyka.
            for (int i = 0; i < towar.Length; i++)
            {
                Sprite s = null;
                if (wybrana != null) { if (i < Mathf.Min(3, Mathf.Max(1, liczba))) s = IkonaGatunku(wybrana.species); }
                else if (i < karty.Count && karty[i].go.activeSelf) s = karty[i].ikona.sprite;
                towar[i].sprite = s; towar[i].enabled = s;
            }
        }

        Sprite IkonaGatunku(string gatunek)
        {
            var g = gra.Ogrod;
            var w = g.speciesCatalog ? g.speciesCatalog.Find(gatunek) : null;
            return w != null && w.phases != null && w.phases.Length > 3 ? w.phases[3] : null;
        }

        // --- Sprzedaż ---

        public void Sprzedaj()
        {
            var g = gra ? gra.Ogrod : null;
            if (!g || !Otwarty || Time.unscaledTime < blokadaDo) return;
            blokadaDo = Time.unscaledTime + CzasBlokady;
            var oferta = Oferta;
            if (!oferta.Valid) return;
            gra.ZglosAktywnosc();
            string nazwa = g.RuleForSpecies(oferta.selection.species)?.name ?? oferta.selection.species;
            if (!g.SellAtStall(oferta, null, out var paragon))
            {
                OstatniaUdana = false;
                opisOferty.text = paragon.message;
                Odswiez();
                return;
            }
            OstatniaUdana = true; OstatniaPierwsza = paragon.firstSale; OstatniaKwota = paragon.total;
            gra.ZaliczSprzedaz(paragon);
            gra.Dzwieki?.PurchaseConfirmed();
            LotMonet((RectTransform)sprzedaj.transform);
            wybrana = null;
            Odswiez();
            string kto = GardenStall.CustomerName(Klient).Split(' ')[0];
            opisOferty.text = kto + " kupiła: " + nazwa + " ×" + paragon.offer.count + " za " + paragon.total + " " + GardenStall.Monety(paragon.total) + ".";
            Dymek(paragon.firstSale ? "„Dziękuję! To moje pierwsze zakupy u Ciebie.”" : "„Dziękuję! Do zobaczenia.”");
        }

        void LotMonet(RectTransform zrodlo)
        {
            var g = gra.Ogrod;
            if (!g.coinSprite || !g.coinDestination) return;
            if (monety[0] == null)
                for (int i = 0; i < monety.Length; i++)
                {
                    var go = new GameObject("Moneta sprzedazy " + i, typeof(RectTransform), typeof(Image));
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
            Vector2 start = DoLokalnych(korzen, zrodlo.position, kanwa);
            Vector2 koniec = DoLokalnych(korzen, g.coinDestination.position, hud ? hud.rootCanvas : null);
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

        // --- Wskazówka samouczka ---

        // Wskazówka samouczka (T13/T14) nie zasłania kwoty: wskazany przycisk lub karta delikatnie pulsuje.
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
            // Dymek Basi: krótki „pop” przy nowej kwestii; Basia lekko podryguje jak przy powitaniu na mapie.
            dymekWiek += dt;
            float t = Mathf.Clamp01(dymekWiek / 0.3f);
            dymek.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, 1f - (1f - t) * (1f - t));
            if (obrazKlientki) obrazKlientki.rectTransform.localScale = new Vector3(1f, 1f + 0.012f * Mathf.Sin(Time.unscaledTime * 2.2f), 1f);
            if (celWskazowki)
            {
                wskazowkaCzas += dt;
                celWskazowki.localScale = Vector3.one * (1f + 0.05f * (0.5f - 0.5f * Mathf.Cos(wskazowkaCzas * 5f)));
            }
            // Zmiana koszyka poza panelem (np. zbiór w tle) odświeża karty i kwotę (bez cichej innej ceny).
            odswiezenie += dt;
            if (odswiezenie >= 0.5f) { odswiezenie = 0f; Odswiez(); }
        }

        // --- Walidator układu (EditMode i audyt proporcji) ---

        // Test EditMode: ten sam układ na kanwie WorldSpace o podanym rozmiarze, z n kartami zastępczymi.
        public string[] UkladTestowy(Font font, Sprite stragan, Sprite klientka, Sprite[] dekoracje, Vector2 rozmiarKanwy, int kart, float jednostekNaDp)
        {
            ZbudujUi(font, stragan, klientka, dekoracje, RenderMode.WorldSpace, rozmiarKanwy);
            bezpieczny.anchorMin = Vector2.zero; bezpieczny.anchorMax = Vector2.one;
            panel.offsetMax = new Vector2(0, -230f);
            panel.gameObject.SetActive(true);
            for (int i = 0; i < kart; i++)
            {
                var k = KartaNr(i);
                k.nazwa.text = "Stokrotka"; k.ilosc.text = "Zwykłe · ×4"; k.cena.text = "4 monety/szt.";
            }
            pustyTekst.gameObject.SetActive(kart == 0);
            opisOferty.text = "Basia zapłaci: 4 × 4 = 16 monet";
            liczbaTekst.text = "4 szt.";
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
            Rect panelR = W(panel), arkuszR = W(arkusz), straganR = W(obrazStraganu.rectTransform), klientkaR = W(obrazKlientki.rectTransform);
            if (straganR.width < 120f * jednostekNaDp) bledy.Add($"rysunek straganu za mały: {straganR.width / jednostekNaDp:F0} dp szerokości");
            if (straganR.Overlaps(arkuszR)) bledy.Add("arkusz zasłania stragan");
            if (klientkaR.Overlaps(arkuszR)) bledy.Add("arkusz zasłania Basię");
            if (!Wewnatrz(panelR, straganR) || !Wewnatrz(panelR, klientkaR) || !Wewnatrz(panelR, arkuszR)) bledy.Add("element straganu poza panelem/safe area");
            var oknoR = W((RectTransform)siatka.parent);
            int widoczne = 0;
            foreach (var k in karty)
            {
                if (!k.go.activeSelf) continue;
                var r = W((RectTransform)k.go.transform);
                if (Mathf.Min(r.width, r.height) < MinKartaDp * jednostekNaDp) bledy.Add($"{k.go.name} {Mathf.Min(r.width, r.height) / jednostekNaDp:F0} dp < {MinKartaDp}");
                if (r.Overlaps(oknoR) && r.yMin >= oknoR.yMin - 1f) { widoczne++; if (!Wewnatrz(arkuszR, r)) bledy.Add(k.go.name + " poza arkuszem"); }
            }
            if (LiczbaKart > 0 && widoczne == 0) bledy.Add("żadna karta partii nie jest w pełni widoczna");
            foreach (var b in new[] { sprzedaj, anuluj, zamknij, mniej, wiecej, wszystkie })
            {
                if (!b.gameObject.activeInHierarchy) continue;
                var r = W((RectTransform)b.transform);
                if (Mathf.Min(r.width, r.height) < MinDotykDp * jednostekNaDp) bledy.Add($"przycisk {b.name} {Mathf.Min(r.width, r.height) / jednostekNaDp:F0} dp < {MinDotykDp}");
                if (!Wewnatrz(arkuszR, r)) bledy.Add($"przycisk {b.name} poza arkuszem");
            }
            var przyciski = new[] { sprzedaj, anuluj, mniej, wiecej, wszystkie };
            for (int i = 0; i < przyciski.Length; i++)
                for (int j = i + 1; j < przyciski.Length; j++)
                    if (przyciski[i].gameObject.activeInHierarchy && przyciski[j].gameObject.activeInHierarchy && W((RectTransform)przyciski[i].transform).Overlaps(W((RectTransform)przyciski[j].transform))) bledy.Add($"przyciski {przyciski[i].name} i {przyciski[j].name} nachodzą");
            if (W(opisOferty.rectTransform).Overlaps(W((RectTransform)sprzedaj.transform))) bledy.Add("kwota nachodzi na przycisk Sprzedaj");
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

        // --- Pomocnicze UI (styl paneli mapy: RoundedGardenPanel, Baloo 2, kontur #5c3d2e) ---

        // Sprite w ramie sceny: proporcje oryginału (rama dopasowana AspectRatioFitter), stopa na dolnej krawędzi
        // ramy. Opcjonalny cień kontaktowy (xMin, yMin, xMax, yMax względem obrazu) leży pod obrazem.
        Image Dekoracja(string nazwa, Sprite sprite, Vector2 min, Vector2 max, bool lustro, Vector4? cien = null)
        {
            var rama = Prostokat(nazwa + " · rama", scena);
            rama.anchorMin = min; rama.anchorMax = max;
            var obiekt = new GameObject(nazwa + " · obiekt", typeof(RectTransform), typeof(AspectRatioFitter));
            obiekt.transform.SetParent(rama, false);
            var ort = (RectTransform)obiekt.transform;
            ort.pivot = new Vector2(0.5f, 0f);
            var fit = obiekt.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = sprite ? sprite.rect.width / sprite.rect.height : 1f;
            if (cien is Vector4 c && sprite)
            {
                var crt = Prostokat("Cien", ort);
                crt.anchorMin = new Vector2(c.x, c.y); crt.anchorMax = new Vector2(c.z, c.w);
                var panelCienia = crt.gameObject.AddComponent<RoundedGardenPanel>();
                panelCienia.color = new Color(0.22f, 0.16f, 0.1f, 0.22f); panelCienia.radius = 400; panelCienia.border = 0; panelCienia.raycastTarget = false;
            }
            var rt = Prostokat(nazwa, ort);
            rt.pivot = new Vector2(0.5f, 0f);
            if (lustro) rt.localScale = new Vector3(-1f, 1f, 1f);
            var obraz = rt.gameObject.AddComponent<Image>();
            obraz.sprite = sprite; obraz.raycastTarget = false; obraz.enabled = sprite;
            return obraz;
        }

        static RectTransform Prostokat(string nazwa, Transform rodzic)
        {
            var go = new GameObject(nazwa, typeof(RectTransform));
            go.transform.SetParent(rodzic, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static RectTransform Panel(string nazwa, Transform rodzic, Vector2 min, Vector2 max, Color kolor)
        {
            var go = new GameObject(nazwa, typeof(RectTransform), typeof(RoundedGardenPanel));
            go.transform.SetParent(rodzic, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<RoundedGardenPanel>();
            img.color = kolor; img.radius = 28; img.border = 4;
            return rt;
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

        Button Przycisk(string nazwa, Transform rodzic, string tekst, int rozmiar, Color tloKolor, Color tekstKolor)
        {
            var rt = Panel(nazwa, rodzic, Vector2.zero, Vector2.zero, tloKolor);
            rt.GetComponent<RoundedGardenPanel>().radius = 34;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = rt.GetComponent<RoundedGardenPanel>();
            var kolory = b.colors; kolory.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.6f); b.colors = kolory;
            rt.gameObject.AddComponent<GardenButtonPress>();
            Napis("Tekst", rt, tekst, rozmiar, tekstKolor, TextAnchor.MiddleCenter);
            return b;
        }

        // Pas od góry rodzica: lewy, górny, prawy margines i wysokość.
        static void Gora(RectTransform rt, float lewy, float gora, float prawy, float wysokosc)
        {
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(lewy, -gora - wysokosc);
            rt.offsetMax = new Vector2(-prawy, -gora);
        }

        static void UstawDol(RectTransform rt, Vector2 kotwica, Vector2 pozycja, Vector2 rozmiar)
        {
            rt.anchorMin = rt.anchorMax = kotwica;
            rt.pivot = new Vector2(kotwica.x, 0f);
            rt.anchoredPosition = pozycja;
            rt.sizeDelta = rozmiar;
        }
    }
}
