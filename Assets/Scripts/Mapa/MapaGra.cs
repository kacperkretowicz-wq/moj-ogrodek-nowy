using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Sprite zwiędniętej rośliny gatunku (Assets/ImportedEmber/<gatunek>-weak.png).
    [Serializable]
    public sealed class MapaSlaba
    {
        public string gatunek;
        public Sprite sprite;
    }

    // Sprite zestawu UI w stylu R04/R01 (Tools/Mapa/ui.py), wyszukiwany po nazwie.
    [Serializable]
    public sealed class MapaUiSprite
    {
        public string nazwa;
        public Sprite sprite;
    }

    // Jedna gra na jednym ekranie: mapa wg zdjęcia przejmuje rolę sceny ogrodu.
    //
    // Logika, ekonomia, zapis i HUD zostają w NativeGarden (scena MojOgrodekSprite, plik sceny
    // bez zmian — chronione T02). MapaGra wczytuje tę scenę addytywnie jako „silnik” ogrodu,
    // ukrywa jej stary świat (warstwa niewidoczna dla kamery mapy, wyłączone kolizje) i podpina
    // rabaty NativeGarden pod rabaty mapy (MapaRabata). Wszystkie akcje (posadź, podlej, odsącz,
    // zbierz, sprzedaj, rozbudowa) idą przez istniejące metody NativeGarden/GardenExpansion,
    // więc nie ma drugiego systemu ekonomii ani zapisu.
    [DefaultExecutionOrder(-60)]
    public sealed class MapaGra : MonoBehaviour
    {
        public const int WarstwaUkryta = 31;

        public MapaKamera kamera;
        public MapaRabata[] rabaty = new MapaRabata[0];
        public MapaSlaba[] slabe = new MapaSlaba[0];
        public Font czcionka;
        // Zestaw czcionek „Polecana” (19.10): tytuły i liczby, opisy, słowa Pani Haliny (MapaCzcionki).
        public Font czcionkaTytul, czcionkaOpis, czcionkaHalina;
        // Zestaw UI wycięty z wzorców R04/R01 (Tools/Mapa/ui.py): stragan, karty, arkusz, kapsuły, ikony, przyciski.
        public MapaUiSprite[] wyglad = new MapaUiSprite[0];
        public Sprite Ui(string nazwa)
        {
            foreach (var w in wyglad) if (w != null && w.nazwa == nazwa) return w.sprite;
            return null;
        }
        // Wyłącznie do testów/podglądu: nie wczytuj silnika ogrodu.
        public bool bezOgrodu;

        public static MapaGra Instancja { get; private set; }
        public NativeGarden Ogrod { get; private set; }
        public bool Gotowa { get; private set; }
        // Skala świata mapy względem starego ogrodu (rabata mapy / rabata ogrodu).
        public float Skala { get; private set; } = 1f;
        public GardenAudioFeedback Dzwieki { get; private set; }
        public event Action Podlaczono;
        public event Action ZmianaStanu;
        public int WykonaneAkcje { get; private set; }
        public MapaStragan Stragan { get; private set; }
        public MapaWyglad Wyglad { get; private set; }
        public MapaTablicaProsb Tablica { get; private set; }
        public bool PierwszaSprzedaz => Ogrod && Ogrod.state?.stall != null && Ogrod.state.stall.firstSale;
        public bool StraganOtwarty => Stragan && Stragan.Otwarty;
        public MapaNagroda Nagroda { get; set; }
        public bool NagrodaOtwarta => Nagroda && Nagroda.BlokujeDotyk;

        readonly Dictionary<int, MapaRabata> poIndeksie = new Dictionary<int, MapaRabata>();
        readonly Dictionary<string, Sprite> slabaPoGatunku = new Dictionary<string, Sprite>();
        GardenBed[] stareRabaty = new GardenBed[0];
        bool[] suche = new bool[0];
        Camera cam;
        int ostatniaLiczbaRabat = -1, ostatnieMonety = -1, ostatniPoziom = -1;
        MapaDotyk dotyk;

        // Dymek akcji nad wybraną rabatą.
        RectTransform dymek;
        Image dymekIkona, dymekMoneta;
        Text dymekTekst;
        Button dymekPrzycisk;
        float dymekWiek;
        int dymekRabata = -1;
        // Ostatni napis dymka (B10.3): akcja, cena paczki przy sadzeniu, brak monet albo zamknięty gatunek.
        Rodzaj dymekRodzaj = Rodzaj.Brak;
        int dymekCena;
        string dymekGatunek;
        bool dymekBrak;
        ColorBlock dymekKolory, dymekKoloryBrak;
        // B7: gatunek nasion kupionych na straganie — podpowiedź po zamknięciu straganu (Update).
        string kupioneNasiona;
        float kolejnaAkcja;
        SpriteRenderer[] ikonyStanu;
        string[] celeRabat;
        LineRenderer wskazowka;
        Material materialWskazowki;
        MapaMiejsce pierwszaPara;
        readonly Dictionary<string, MapaMiejsce> miejscaPoId = new Dictionary<string, MapaMiejsce>();
        public string WskazanyCel { get; private set; }
        // T13: wskazanie sprzedaży nad prawdziwym przyciskiem HUD (Koszyk → Sprzedaj plony) i pomoc po bezczynności.
        public const float CzasBezczynnosci = 20f;
        public const int CenaPierwszejPary = 40;
        public bool PomocBezczynnosci => bezczynnosc >= CzasBezczynnosci;
        public RectTransform CelWskaznikaUi { get; private set; }
        public bool WskaznikUiWidoczny => wskaznikUi && wskaznikUi.gameObject.activeSelf;
        RectTransform wskaznikUi;
        Text wskaznikTekst;
        readonly Vector3[] rogiCelu = new Vector3[4];
        Selectable[] przyciski = new Selectable[32];
        float bezczynnosc;
        bool pomocPokazana;
        public int WidoczneIkonyStanu { get; private set; }
        public Sprite IkonaStanu(int indeks) => ikonyStanu != null && indeks >= 0 && indeks < ikonyStanu.Length && ikonyStanu[indeks] && ikonyStanu[indeks].enabled ? ikonyStanu[indeks].sprite : null;

        void Awake()
        {
            Instancja = this;
            if (kamera) cam = kamera.GetComponent<Camera>();
            foreach (var r in rabaty) if (r) poIndeksie[r.indeks] = r;
            foreach (var s in slabe) if (s != null && s.sprite && !string.IsNullOrEmpty(s.gatunek)) slabaPoGatunku[s.gatunek] = JakFaza(s.sprite);
            // Zestaw „Polecana”: wszystkie napisy mapy w Baloo 2 ExtraBold (stragan, dymek, wskazówka, panele MapaRoot) —
            // jedna tekstura czcionki zamiast dwóch. MapaRoot (ten sam obiekt) buduje UI w Start, więc po tym Awake.
            if (czcionkaTytul)
            {
                czcionka = czcionkaTytul;
                if (TryGetComponent(out MapaRoot korzen)) korzen.czcionka = czcionkaTytul;
            }
            dotyk = GetComponent<MapaDotyk>();
            foreach (var m in GetComponentsInChildren<MapaMiejsce>(true)) miejscaPoId[m.id] = m;
            miejscaPoId.TryGetValue("m01", out pierwszaPara);
            // Rabaty poza grą (do czasu podpięcia) pokazują obrazek zdjęcia.
            foreach (var r in rabaty) if (r && r.ziemia) r.ziemia.enabled = false;
        }

        // Sprite'y „-weak” mają inny import (PPU 49, pivot 0,125) niż fazy wzrostu (PPU 100, pivot u dołu), więc sucha
        // roślina rysowała się ok. 2× większa i wyglądała na wyrośniętą (audyt 19.10). Kopia w pamięci z importem faz
        // (ten sam wycinek tekstury, ta sama nazwa); pliki .meta bez zmian.
        static Sprite JakFaza(Sprite s)
        {
            if (!s || s.packed || Mathf.Abs(s.pixelsPerUnit - 100f) < 0.5f) return s;
            var kopia = Sprite.Create(s.texture, s.rect, new Vector2(s.pivot.x / s.rect.width, 0f), 100f, 0, SpriteMeshType.FullRect);
            kopia.name = s.name;
            return kopia;
        }

        void OnDestroy()
        {
            if (Instancja == this) Instancja = null;
            if (materialWskazowki) Destroy(materialWskazowki);
        }

        IEnumerator Start()
        {
            if (bezOgrodu || !Application.CanStreamedLevelBeLoaded(MapaRoot.ScenaOgrodu))
            {
                if (!bezOgrodu) Debug.LogWarning("Mapa: brak sceny ogrodu w buildzie — mapa bez logiki rabat.");
                yield break;
            }
            var scena = SceneManager.GetSceneByName(MapaRoot.ScenaOgrodu);
            if (!scena.isLoaded)
            {
                var op = SceneManager.LoadSceneAsync(MapaRoot.ScenaOgrodu, LoadSceneMode.Additive);
                while (!op.isDone) yield return null;
                scena = SceneManager.GetSceneByName(MapaRoot.ScenaOgrodu);
            }
            Podlacz(scena);
        }

        void Podlacz(Scene scena)
        {
            NativeGarden ogrod = null;
            foreach (var root in scena.GetRootGameObjects())
            {
                ogrod = root.GetComponentInChildren<NativeGarden>(true);
                if (ogrod) break;
            }
            if (!ogrod)
            {
                Debug.LogError("Mapa: w scenie ogrodu nie ma NativeGarden.");
                return;
            }
            Ogrod = ogrod;
            SceneManager.SetActiveScene(gameObject.scene);

            // Kamera: mapa rysuje świat, stara kamera ogrodu milknie.
            var stara = ogrod.gardenCamera;
            if (stara && stara != cam)
            {
                var gest = stara.GetComponent<GardenCameraGesture>();
                if (gest) gest.enabled = false;
                var sl = stara.GetComponent<AudioListener>();
                if (sl) sl.enabled = false;
                stara.enabled = false;
            }
            if (cam)
            {
                ogrod.gardenCamera = cam;
                cam.cullingMask &= ~(1 << WarstwaUkryta);
            }

            // HUD ogrodu: nakładka ekranu (bez kamery starego świata).
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (c.gameObject.scene != scena || !c.isRootCanvas || c.renderMode == RenderMode.WorldSpace) continue;
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.worldCamera = null;
                c.sortingOrder = 10;
            }

            // Jeden EventSystem: zostaje ten ze sceny ogrodu (HUD), mapowy znika.
            bool maSwoj = false;
            foreach (var r in scena.GetRootGameObjects()) if (r.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true)) maSwoj = true;
            if (maSwoj)
                foreach (var es in FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (es.gameObject.scene == gameObject.scene) Destroy(es.gameObject);

            // Bez awatara: pielęgnacja to narzędzie dotyku (konewka), nie postać.
            ogrod.cozyPlayerWork = null;
            // Na mapie nowe rabaty kupuje się wyłącznie przy tabliczkach (bramki stopnia, 16 rabat zdjęcia):
            // przycisk „+2 rabatki” w Koszyku omijał bramki i sprzedawał rabaty 17–24 bez miejsca na mapie (B7).
            if (ogrod.workshop && ogrod.workshop.expandButton) ogrod.workshop.expandButton.gameObject.SetActive(false);
            Dzwieki = FindAnyObjectByType<GardenAudioFeedback>();

            Skala = PoliczSkale(ogrod);
            UkryjStarySwiat(scena, ogrod);
            // D02: postać gracza nie istnieje. Dawna dziewczynka sceny ogrodu (CozyPlayerRoutine) liczyła trasę co klatkę
            // w ukrytym świecie — na mapie wyłączona (audyt logiki 19.10, B9); scena T02 bez zmian.
            foreach (var postac in FindObjectsByType<CozyPlayerRoutine>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (postac.gameObject.scene == scena) postac.gameObject.SetActive(false);
            DopasujEfekty(ogrod);
            stareRabaty = new GardenBed[ogrod.beds.Length];
            for (int i = 0; i < stareRabaty.Length; i++) stareRabaty[i] = Kopia(ogrod.beds[i]);
            Przypnij();
            ZbudujDymek();
            ZbudujWskazniki();
            ZbudujWskaznikUi();
            ZbudujStragan(ogrod);
            // Wygląd HUD i paneli w stylu R04/R01 (sprite'y zestawu UI; scena T02 bez zmian).
            Wyglad = gameObject.AddComponent<MapaWyglad>();
            Wyglad.Zastosuj(this, ogrod);
            Tablica = gameObject.AddComponent<MapaTablicaProsb>();
            Tablica.Zbuduj(this, ogrod);
            var sadzenie = GetComponent<MapaSadzenie>();
            if (!sadzenie) sadzenie = gameObject.AddComponent<MapaSadzenie>();
            sadzenie.Podlacz(this);

            Gotowa = true;
            Podlaczono?.Invoke();
            ZmianaStanu?.Invoke();
            sprawdzPrezent = ogrod.LoadedProfile;
        }

        // Rytm dnia: prezent dnia przy powrocie do ogrodu — wczytany profil albo wznowienie aplikacji, nigdy w pierwszej
        // sesji nowego gracza (GardenDailyGift: od rozdziału 1 Kroniki, co 20 h). Odbiór w Update, po OnApplicationPause
        // wszystkich komponentów (MapaNagroda w tle odrzuca pokazy); karta czeka, aż gracz skończy akcję.
        bool sprawdzPrezent;
        void OnApplicationPause(bool pauza) { if (!pauza && Gotowa) sprawdzPrezent = true; }

        static GardenBed Kopia(GardenBed b) => new GardenBed { root = b.root, soil = b.soil, flowers = b.flowers, phases = b.phases, rule = b.rule };

        float PoliczSkale(NativeGarden ogrod)
        {
            // Szerokość ziemi starej rabaty (ten sam sprite rombu) vs szerokość wnętrza rabaty mapy.
            var r0 = Rabata(0);
            if (ogrod.beds.Length == 0 || !ogrod.beds[0].soil || !r0) return 1f;
            var stara = ogrod.beds[0].soil;
            float staraSzer = stara.sprite ? stara.sprite.bounds.size.x * Mathf.Abs(stara.transform.lossyScale.x) : 1f;
            float nowa = Mathf.Abs(r0.wnetrze[2].x - r0.wnetrze[0].x);
            return Mathf.Clamp(nowa / Mathf.Max(0.01f, staraSzer), 0.2f, 2f);
        }

        void UkryjStarySwiat(Scene scena, NativeGarden ogrod)
        {
            // Zostają widoczne: efekty pielęgnacji (konewka, krople, rozbryzgi), motyle.
            var zostaw = new HashSet<Transform>();
            if (ogrod.careEffects)
            {
                if (ogrod.careEffects.rig) zostaw.Add(ogrod.careEffects.rig);
                if (ogrod.careEffects.stream) zostaw.Add(ogrod.careEffects.stream.transform);
            }
            foreach (var s in FindObjectsByType<GardenWaterSplash>(FindObjectsInactive.Include, FindObjectsSortMode.None)) zostaw.Add(s.transform);
            foreach (var m in FindObjectsByType<GardenButterfly>(FindObjectsInactive.Include, FindObjectsSortMode.None)) zostaw.Add(m.transform);
            foreach (var root in scena.GetRootGameObjects())
            {
                if (root.GetComponent<Canvas>() || root.GetComponent<UnityEngine.EventSystems.EventSystem>()) continue;
                Ukryj(root.transform, zostaw);
            }
            foreach (var c in FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.gameObject.scene == scena) c.enabled = false;
            var wybor = ogrod.GetComponent<GardenSelection>();
            if (wybor)
            {
                if (wybor.outline) wybor.outline.enabled = false;
                if (wybor.ink) wybor.ink.enabled = false;
                wybor.enabled = false;
            }
            // Stare dymki zbioru nad rabatami ogrodu: mapa ma własny dymek akcji.
            foreach (var b in FindObjectsByType<WorldBubbleUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (b.gameObject.scene == scena) b.gameObject.SetActive(false);
            foreach (var a in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (a.gameObject.scene == scena) a.spatialBlend = 0f;
            // Ukryte postacie starego świata nie liczą animacji (oszczędność CPU na telefonie);
            // animacja konewki zostaje, bo pielęgnacja czeka na koniec jej klipu.
            var konewka = ogrod.careEffects ? ogrod.careEffects.animator : null;
            foreach (var an in FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (an.gameObject.scene == scena && an != konewka && an.gameObject.layer == WarstwaUkryta) an.cullingMode = AnimatorCullingMode.CullCompletely;
        }

        static void Ukryj(Transform t, HashSet<Transform> zostaw)
        {
            if (zostaw.Contains(t)) return;
            if (t.GetComponent<Canvas>()) return;
            t.gameObject.layer = WarstwaUkryta;
            foreach (Transform c in t) Ukryj(c, zostaw);
        }

        void DopasujEfekty(NativeGarden ogrod)
        {
            if (ogrod.careEffects)
            {
                // Kadr mapy jest ciaśniejszy niż kamera starego ogrodu: konewka wisi niżej nad rabatą.
                ogrod.careEffects.skala = Skala * 0.7f;
                if (ogrod.careEffects.rig) ogrod.careEffects.rig.localScale *= Skala * 0.9f;
            }
            foreach (var s in FindObjectsByType<GardenWaterSplash>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                s.skala = Skala;
                if (s.ring) s.ring.widthMultiplier *= Skala;
            }
            var reakcje = ogrod.GetComponent<GardenActionReactions>();
            if (reakcje) reakcje.skala = Skala;
            foreach (var m in FindObjectsByType<GardenButterfly>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                // Trasa lotu w skali rabat (jak w ogrodzie), a sam motyl w skali postaci mapy (MapaSkala).
                m.skala = Skala;
                m.transform.localScale *= Skala;
                MapaSkala.DopasujSzerokosc(m.transform, m.parts, MapaSkala.RozpietoscMotyla);
                foreach (var p in m.parts) if (p) p.sortingOrder = 5000 + p.sortingOrder % 100;
            }
        }

        // Podpina rabaty NativeGarden pod rabaty mapy (te, które istnieją na mapie).
        void Przypnij()
        {
            var g = Ogrod;
            for (int i = 0; i < g.beds.Length; i++)
            {
                if (!poIndeksie.TryGetValue(i, out var r) || !r) continue;
                var b = g.beds[i];
                var stara = i < stareRabaty.Length ? stareRabaty[i] : b;
                b.root = r.logika ? r.logika : r.transform;
                b.soil = r.ziemia;
                if (r.ziemia && stara.soil) r.ziemia.sprite = stara.soil.sprite;
                // Rośliny: proporcje rośliny do rabaty jak w starym ogrodzie.
                for (int k = 0; k < r.rosliny.Length; k++)
                {
                    var rs = r.rosliny[k];
                    if (!rs) continue;
                    var wzor = stara.flowers != null && stara.flowers.Length > 0 ? stara.flowers[Mathf.Min(k, stara.flowers.Length - 1)] : null;
                    float sk = wzor ? Mathf.Abs(wzor.transform.lossyScale.x) * Skala * r.skalaRosliny : 0.25f;
                    rs.transform.localScale = new Vector3(sk, sk, 1f);
                }
                b.flowers = r.rosliny;
                r.Wlacz();
            }
            foreach (var r in rabaty)
                if (r && r.indeks >= g.beds.Length) r.Wylacz();
            Array.Resize(ref suche, g.beds.Length);
            for (int i = 0; i < g.beds.Length; i++) g.RefreshBedVisual(i);
            g.SelectBed(g.SelectedBed);
            ostatniaLiczbaRabat = g.beds.Length;
        }

        // Przywraca rabaty starego świata (rozbudowa klonuje rabatę-wzór ze starej sceny).
        void Odepnij()
        {
            var g = Ogrod;
            for (int i = 0; i < g.beds.Length && i < stareRabaty.Length; i++)
            {
                g.beds[i].root = stareRabaty[i].root;
                g.beds[i].soil = stareRabaty[i].soil;
                g.beds[i].flowers = stareRabaty[i].flowers;
            }
        }

        void ZapamietajNowe()
        {
            var g = Ogrod;
            var lista = new List<GardenBed>(stareRabaty);
            for (int i = stareRabaty.Length; i < g.beds.Length; i++) lista.Add(Kopia(g.beds[i]));
            if (lista.Count > g.beds.Length) lista.RemoveRange(g.beds.Length, lista.Count - g.beds.Length);
            stareRabaty = lista.ToArray();
            foreach (var b in stareRabaty)
                if (b.root && b.root.gameObject.layer != WarstwaUkryta)
                {
                    Ukryj(b.root, new HashSet<Transform>());
                    foreach (var c in b.root.GetComponentsInChildren<Collider2D>(true)) c.enabled = false;
                }
        }

        // --- Zakupy miejsc (katalog r8): monety i zapis należą do NativeGarden. ---

        public bool Kupione(MapaOferta o)
        {
            var g = Ogrod;
            if (!g || o == null) return false;
            if (o.rodzaj == "para") return g.beds.Length >= o.rabatyPoZakupie;
            return g.state.mapUnlocks != null && Array.IndexOf(g.state.mapUnlocks, o.id) >= 0;
        }

        public bool Kup(MapaMiejsce m, out string komunikat)
        {
            komunikat = "";
            var g = Ogrod;
            var o = m ? m.Nastepna : null;
            if (m && m.Stan == MapaStan.Wkrotce) { komunikat = "Będzie w kolejnej wersji."; return false; }
            if (!g || o == null) { komunikat = "Nie ma czego kupić."; return false; }
            if (!o.Dziala) { komunikat = "Będzie w kolejnej wersji."; return false; }
            if (Kupione(o)) { komunikat = "To miejsce jest już Twoje."; return false; }
            if (o.rodzaj != "para")
                foreach (string id in m.wymagaMiejsc)
                {
                    bool gotowe = miejscaPoId.TryGetValue(id, out var wymagane);
                    if (gotowe) foreach (var oferta in wymagane.oferty) if (!Kupione(oferta)) { gotowe = false; break; }
                    if (!gotowe) { komunikat = "Najpierw odblokuj: " + (wymagane ? wymagane.nazwa : id) + "."; return false; }
                }
            if (Mathf.Max(1, g.WisdomLevel) < o.stopien) { komunikat = "Potrzebny stopień " + o.stopien + "."; return false; }
            if (g.IsWorking) { komunikat = "Poczekaj, aż pielęgnacja się skończy."; return false; }
            if (o.rodzaj == "para")
            {
                if (g.beds.Length != o.rabatyPoZakupie - 2) { komunikat = "Najpierw kup poprzednią parę rabat."; return false; }
                if (!g.expansion) { komunikat = "Rozbudowa niedostępna."; return false; }
                Odepnij();
                bool ok;
                try { ok = g.expansion.Expand(); }
                finally
                {
                    // Nowe rabaty powstały w starym świecie — ukryj je i przepnij wszystko na mapę.
                    ZapamietajNowe();
                    Przypnij();
                }
                komunikat = g.expansion.LastResult;
                if (ok) { WykonaneAkcje++; Dzwieki?.PurchaseConfirmed(); }
                ZmianaStanu?.Invoke();
                return ok;
            }
            if (g.state.coins < o.monety) { komunikat = "Brakuje " + (o.monety - g.state.coins) + " monet."; return false; }
            g.state.coins -= o.monety;
            var lista = new List<string>(g.state.mapUnlocks ?? Array.Empty<string>());
            if (!lista.Contains(o.id)) lista.Add(o.id);
            g.state.mapUnlocks = lista.ToArray();
            // RefreshState zapisuje stan (ten sam zapis co reszta gry) i odświeża HUD.
            g.RefreshState();
            komunikat = "Odblokowano: " + o.nazwa + ".";
            WykonaneAkcje++;
            Dzwieki?.PurchaseConfirmed();
            ZmianaStanu?.Invoke();
            return true;
        }

        // --- Stragan (T14): sprzedaż wybranej partii Basi; ekonomia i zapis w NativeGarden.SellAtStall. ---

        void ZbudujStragan(NativeGarden ogrod)
        {
            Stragan = gameObject.AddComponent<MapaStragan>();
            Stragan.Zbuduj(this, czcionka);
            // Pierwsza sprzedaż odbywa się w panelu straganu, nie bezimiennym „sprzedaj wszystko” (biblia r.6):
            // przycisk Koszyka prowadzi na stragan. Stara scena ogrodu zachowuje własne zachowanie.
            if (ogrod.sellButton)
            {
                ogrod.sellButton.onClick.RemoveAllListeners();
                ogrod.sellButton.onClick.AddListener(() => OtworzStragan());
                var napis = ogrod.sellButton.GetComponentInChildren<Text>(true);
                if (napis) napis.text = "Na stragan";
            }
        }

        public void OtworzStragan(string klient = GardenStall.FirstCustomer, bool sprzedaz = true)
        {
            if (!Gotowa || !Ogrod || !Stragan) return;
            ZglosAktywnosc();
            Stragan.Otworz(klient, sprzedaz);
            ZmianaStanu?.Invoke();
        }

        // Wywołuje MapaStragan po przyjętej sprzedaży (monety już zapisane przez NativeGarden).
        public void ZaliczSprzedaz(GardenStallReceipt paragon)
        {
            if (!paragon.ok) return;
            WykonaneAkcje++;
            // Po pierwszej sprzedaży wskazówka pierwszej rozbudowy (koncepcja §2 p.5: Rabaty 7–8, 40 + 40·k).
            if (paragon.firstSale && pierwszaPara && pierwszaPara.Stan == MapaStan.DoKupienia && pierwszaPara.Nastepna != null)
            {
                int cena = pierwszaPara.Nastepna.monety, brak = cena - Ogrod.state.coins;
                Ogrod.Status("Pierwsza sprzedaż: +" + paragon.total + " " + GardenStall.Monety(paragon.total) + "! Następny krok: " + pierwszaPara.Nastepna.nazwa + " za " + cena + " " + GardenStall.Monety(cena)
                    + (brak > 0 ? " — brakuje jeszcze " + brak + "." : " — dotknij tabliczki ze strzałką."));
                kupioneNasiona = null;   // krok samouczka ważniejszy niż podpowiedź o nasionach (B7) — nie nadpisze go po zamknięciu
            }
            ZmianaStanu?.Invoke();
        }

        // Zakup nasion na straganie (monety i zapis: NativeGarden.BuySeedsForSpecies). Nasiona trafiają do Spiżarni,
        // a dymek sadzi gatunek rabaty — po zamknięciu straganu Update podpowie, jak ich użyć (B7).
        public void ZaliczZakupNasion(string gatunek)
        {
            WykonaneAkcje++;
            kupioneNasiona = gatunek;
            ZmianaStanu?.Invoke();
        }

        // Animacja odblokowania: iskry i podskok tabliczki (MapaZycie, jeśli jest).
        public void Odblokowano(MapaMiejsce m)
        {
            var zycie = GetComponent<MapaZycie>();
            if (zycie) zycie.Odblokowanie(m);
        }

        public void Bujnij(Transform t)
        {
            if (dotyk) dotyk.Bujnij(t);
            Dzwieki?.TouchMaterial(GardenAudioMaterial.Wood);
        }

        // --- Dotyk na mapie ---

        public MapaRabata Rabata(int indeks) => poIndeksie.TryGetValue(indeks, out var r) ? r : null;

        public MapaRabata RabataW(Vector2 p)
        {
            MapaRabata best = null;
            foreach (var r in rabaty)
                if (r && r.Zawiera(p) && (!best || r.Kolejnosc > best.Kolejnosc)) best = r;
            return best;
        }

        // Read-only arbitration: repeated care/object taps take priority over background zoom.
        public bool CzyPriorytetDotyku(Vector2 p)
        {
            if (NagrodaOtwarta) return true;
            var r = RabataW(p);
            return (Gotowa && Ogrod && r && r.Aktywna && r.indeks < Ogrod.beds.Length)
                || (dotyk && dotyk.CzyTrafia(p));
        }

        // true = dotyk obsłużony (rabata, drzewo, postać); false = panel miejsca.
        public bool ObsluzDotyk(Vector2 p)
        {
            if (NagrodaOtwarta) return true;
            var r = RabataW(p);
            var g = Ogrod;
            if (r && Gotowa && r.indeks < g.beds.Length)
            {
                if (g.sheet && g.sheet.activeSelf) g.CloseSheet();
                if (g.SelectedBed == r.indeks && dymekRabata == r.indeks) Akcja();
                else
                {
                    g.SelectBed(r.indeks);
                    r.Bujnij();
                    Dzwieki?.Touch();
                    dymekRabata = r.indeks;
                    dymekWiek = 0f;
                }
                return true;
            }
            if (r) r.Bujnij(0.5f);
            return dotyk && dotyk.Obsluz(p);
        }

        enum Rodzaj { Brak, Posadz, Podlej, Odsacz, Zbierz, Rosnie }

        Rodzaj Nastepna(int i)
        {
            var g = Ogrod;
            if (!g || i < 0 || i >= g.beds.Length || g.state?.plants == null) return Rodzaj.Brak;
            var p = g.state.plants[i];
            var rule = g.beds[i].rule;
            if (!p.planted) return Rodzaj.Posadz;
            if (p.growth >= 1f) return Rodzaj.Zbierz;
            if (rule != null && p.moisture > rule.moistureMax) return Rodzaj.Odsacz;
            // Ta sama reguła co punkty Mądrości: bez podpowiedzi, która przelewa (B1) ani pętli Podlej↔Odsącz (B2).
            if (NativeGarden.NeedsWater(p.moisture, rule)) return Rodzaj.Podlej;
            return Rodzaj.Rosnie;
        }

        // Akcja z dymka (albo drugie dotknięcie rabaty): te same metody co przyciski HUD.
        public void Akcja()
        {
            var g = Ogrod;
            if (!g || g.IsWorking || Time.unscaledTime < kolejnaAkcja) return;
            int i = g.SelectedBed;
            var rodzaj = Nastepna(i);
            if (rodzaj == Rodzaj.Brak) return;
            ZglosAktywnosc();
            kolejnaAkcja = Time.unscaledTime + 0.18f;
            bool posadzona = g.state.plants[i].planted;
            float wilgotnosc = g.state.plants[i].moisture;
            int zbiory = g.state.harvests;
            var r = Rabata(i);
            switch (rodzaj)
            {
                case Rodzaj.Posadz: g.HarvestSelected(); break;
                case Rodzaj.Zbierz: g.HarvestSelected(); break;
                case Rodzaj.Odsacz: g.DrainSelected(); break;
                case Rodzaj.Podlej: g.WaterSelected(); break;
                case Rodzaj.Rosnie: g.Status("Rośnie i ma dość wody. Wróć, gdy zakwitnie."); break;
            }
            if (r) r.Bujnij(rodzaj == Rodzaj.Zbierz ? 1.4f : 1f);
            if (g.IsWorking || posadzona != g.state.plants[i].planted || wilgotnosc != g.state.plants[i].moisture || zbiory != g.state.harvests) WykonaneAkcje++;
            dymekWiek = 0f;
            ZmianaStanu?.Invoke();
        }

        // Dotyk, gest albo akcja gracza zeruje licznik pomocy po bezczynności.
        public void ZglosAktywnosc()
        {
            bezczynnosc = 0f;
            pomocPokazana = false;
        }

        // Minuty od posadzenia do zbioru (prezent samouczka: 25 s); gatunek, na który nie stać = bardzo długo.
        float CzasDoZbioru(int i)
        {
            var g = Ogrod;
            string gatunek = g.PlantingSpecies(i);
            var rule = gatunek != null ? g.RuleForSpecies(gatunek) : null;
            if (rule == null) return float.MaxValue;
            int cena = CenaSadzenia(i);
            if (cena < 0 || g.state.coins < cena) return float.MaxValue;
            bool prezent = GardenPlantingRules.IsTutorialGift(g.state, gatunek);
            return (float)GardenCultivationRules.GrowMinutes(rule.growMinutes, prezent);
        }

        // Sadzenie na rabacie i (te same warunki co NativeGarden.HarvestSelected): -1 — gatunek zamknięty,
        // 0 — nasiona ze Spiżarni albo gratis, > 0 — „Posadź” kupi paczkę za tyle monet.
        int CenaSadzenia(int i)
        {
            return Ogrod ? Ogrod.PlantingCost(i) : -1;
        }

        void PomocPoBezczynnosci()
        {
            if (!PomocBezczynnosci || pomocPokazana || Ogrod.IsWorking) return;
            if (WskazanyCel == null)
            {
                // Nic wskazanego, bo rośliny rosną: kiedy najbliższy zbiór, zamiast ciszy (bot pierwszych minut, 22.10.2026:
                // po pierwszej sprzedaży 85% z 5 minut bez wskazówki i bez akcji, gracz nie wiedział, na co czeka).
                string czekanie = NajblizszyZbior();
                if (czekanie == null) return;
                pomocPokazana = true;
                Ogrod.Status(czekanie);
                return;
            }
            pomocPokazana = true;
            string tekst = WskazanyCel == "koszyk" ? "Plony czekają w Spiżarni — sprzedaj je Basi na straganie."
                : WskazanyCel == "sprzedaj" ? "Dotknij „Na stragan”, aby sprzedać plony Basi."
                : WskazanyCel == "stragan-wybierz" ? "Dotknij karty plonów, które chcesz sprzedać."
                : WskazanyCel == "stragan-sprzedaj" ? "Sprawdź kwotę i dotknij „Sprzedaj”."
                : WskazanyCel == "stragan-zamknij" ? "Plony sprzedane — dotknij ×, aby wrócić do ogrodu."
                : WskazanyCel == "kronika" ? "Rozdział Kroniki ukończony — dotknij rozety Kroniki i odbierz nagrodę."
                : WskazanyCel == "kronika-odbierz" ? "Dotknij „Odbierz”, aby wziąć nagrodę od Haliny."
                : WskazanyCel == "arkusz-zamknij" ? "Dotknij „Do ogrodu”, aby wrócić do rabatek."
                : WskazanyCel == "m01" ? "Masz już monety na Rabaty 7–8 — dotknij tabliczki ze strzałką."
                : "Dotknij rabatki wskazanej strzałką.";
            Ogrod.Status(tekst);
        }

        // „Rośliny rosną. Najbliższy zbiór: Rzodkiewka za ok. 11 min.” (+ pusta rabatka, na którą stać); null, gdy nic nie rośnie.
        // Czas z minut gatunku i postępu wzrostu, bez pogody i zapylaczy — stąd „ok.”.
        public string NajblizszyZbior()
        {
            var g = Ogrod;
            if (!g || g.state?.plants == null) return null;
            double najmniej = double.MaxValue;
            string nazwa = null;
            bool pusta = false;
            for (int i = 0; i < g.beds.Length && i < g.state.plants.Length; i++)
            {
                var r = Rabata(i);
                if (!r || !r.Aktywna) continue;
                var p = g.state.plants[i];
                if (!p.planted) { pusta |= CzasDoZbioru(i) < float.MaxValue; continue; }
                if (p.growth >= 1f) continue;
                var rule = g.RuleForSpecies(p.species) ?? g.beds[i].rule;
                if (rule == null) continue;
                double minuty = (1.0 - p.growth) * GardenCultivationRules.GrowMinutes(rule.growMinutes, p.gift);
                if (minuty < najmniej) { najmniej = minuty; nazwa = rule.name; }
            }
            if (nazwa == null) return null;
            string kiedy = najmniej < 1.0 ? "za chwilę" : "za ok. " + Mathf.CeilToInt((float)najmniej) + " min";
            return $"Rośliny rosną. Najbliższy zbiór: {nazwa} {kiedy}." + (pusta ? " Na pustej rabatce możesz posadzić kolejną roślinę." : "");
        }

        // Rabata dla pierwszego niedokończonego zadania Kroniki (sadzenie: najszybsza roślina, na którą stać). Gdy żadne
        // zadanie nie ma dziś rabaty, a puste są: podlewanie prowadzi przez sadzenie (nowa roślina zawsze potrzebuje wody,
        // DefaultPlantMoisture poniżej progu gatunków), zbiór — gdy rośnie mniej roślin, niż brakuje zbiorów. Bot pierwszych
        // minut (22.10.2026): po trzecim podlaniu „Podlej 4 razy” stało na 3/4, a samouczek milczał do dojrzenia stokrotki.
        string CelKroniki(out Vector2 cel)
        {
            cel = Vector2.zero;
            var g = Ogrod;
            var rozdzial = g.story ? g.story.Current : null;
            if (rozdzial?.tasks == null) return null;
            for (int t = 0; t < rozdzial.tasks.Length; t++)
            {
                if (g.story.TaskProgress(t) >= rozdzial.tasks[t].count) continue;
                string rodzaj = rozdzial.tasks[t].kind;
                var wynik = CelRabaty(rodzaj == "plant" ? Rodzaj.Posadz : rodzaj == "water" ? Rodzaj.Podlej : rodzaj == "harvest" ? Rodzaj.Zbierz : Rodzaj.Brak, out cel);
                if (wynik != null) return wynik;
            }
            for (int t = 0; t < rozdzial.tasks.Length; t++)
            {
                int brakuje = rozdzial.tasks[t].count - g.story.TaskProgress(t);
                string rodzaj = rozdzial.tasks[t].kind;
                if (brakuje <= 0 || !(rodzaj == "water" || rodzaj == "harvest" && Rosnace() < brakuje)) continue;
                var wynik = CelRabaty(Rodzaj.Posadz, out cel);
                if (wynik != null) return wynik;
            }
            return null;
        }

        // Pierwsza rabata z daną akcją; przy sadzeniu ta z najszybszą rośliną, na którą stać (prezentowa stokrotka), nie róża 5 h (B4).
        string CelRabaty(Rodzaj akcja, out Vector2 cel)
        {
            cel = Vector2.zero;
            if (akcja == Rodzaj.Brak) return null;
            string wynik = null;
            float najkrotszy = float.MaxValue;
            for (int i = 0; i < Ogrod.beds.Length; i++)
            {
                var r = Rabata(i);
                if (!r || !r.Aktywna || Nastepna(i) != akcja) continue;
                float czas = akcja == Rodzaj.Posadz ? CzasDoZbioru(i) : 0f;
                if (czas >= najkrotszy) continue;
                najkrotszy = czas;
                wynik = celeRabat[i];
                cel = new Vector2(r.Srodek.x, r.Gora);
                if (akcja != Rodzaj.Posadz) break;
            }
            return wynik;
        }

        // Prawdziwy przycisk pod etykietą wskazania UI.
        Button PrzyciskWskazania(NativeGarden g)
        {
            switch (WskazanyCel)
            {
                case "koszyk": return g.journal ? g.journal.basketButton : null;
                case "kronika": return Wyglad ? Wyglad.SkrotKronikiPrzycisk : null;
                case "kronika-odbierz": return g.journal ? g.journal.claimButton : null;
                case "arkusz-zamknij": return PrzyciskDoOgrodu;
                default: return g.sellButton;
            }
        }

        // „Do ogrodu” arkusza ze sceny ogrodu (T02 bez zmian, więc po napisie, raz).
        Button doOgrodu;
        bool doOgroduSzukany;
        public Button PrzyciskDoOgrodu
        {
            get
            {
                if (doOgroduSzukany || !Ogrod || !Ogrod.sheet) return doOgrodu;
                doOgroduSzukany = true;
                foreach (var b in Ogrod.sheet.GetComponentsInChildren<Button>(true))
                {
                    var t = b.GetComponentInChildren<Text>(true);
                    if (t && t.text.Trim() == "Do ogrodu") { doOgrodu = b; break; }
                }
                return doOgrodu;
            }
        }

        int Rosnace()
        {
            int n = 0;
            for (int i = 0; i < Ogrod.beds.Length && i < Ogrod.state.plants.Length; i++)
            {
                var r = Rabata(i);
                if (r && r.Aktywna && Ogrod.state.plants[i].planted && Ogrod.state.plants[i].growth < 1f) n++;
            }
            return n;
        }

        void ZbudujWskaznikUi()
        {
            var root = new GameObject("Wskaznik HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 11;   // nad przełączonym HUD ogrodu (10), pod UI mapy (40)
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 2340);
            scaler.matchWidthOrHeight = 0.5f;
            var go = new GameObject("Wskaznik", typeof(RectTransform), typeof(RoundedGardenPanel));
            go.transform.SetParent(root.transform, false);
            wskaznikUi = (RectTransform)go.transform;
            wskaznikUi.anchorMin = wskaznikUi.anchorMax = Vector2.zero;
            wskaznikUi.pivot = new Vector2(0.5f, 0f);
            wskaznikUi.sizeDelta = new Vector2(300, 74);
            var tlo = go.GetComponent<RoundedGardenPanel>();
            tlo.color = new Color(1f, 0.9f, 0.55f, 0.97f);
            tlo.radius = 26;
            tlo.border = 4;
            tlo.raycastTarget = false;
            var tx = new GameObject("Tekst", typeof(RectTransform), typeof(Text));
            tx.transform.SetParent(wskaznikUi, false);
            var trt = (RectTransform)tx.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(10, 4);
            trt.offsetMax = new Vector2(-10, -4);
            wskaznikTekst = tx.GetComponent<Text>();
            wskaznikTekst.font = czcionka ? czcionka : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            wskaznikTekst.fontSize = 34;
            wskaznikTekst.alignment = TextAnchor.MiddleCenter;
            wskaznikTekst.color = new Color(0.36f, 0.24f, 0.18f, 1f);
            wskaznikTekst.raycastTarget = false;
            wskaznikUi.gameObject.SetActive(false);
        }

        // Etykieta nad prawdziwym przyciskiem (Koszyk albo Sprzedaj plony) z delikatnym podskokiem; bez nowej grafiki.
        void OdswiezWskaznikUi(Button przycisk)
        {
            CelWskaznikaUi = przycisk && przycisk.isActiveAndEnabled ? przycisk.transform as RectTransform : null;
            bool widac = CelWskaznikaUi && wskaznikUi;
            if (wskaznikUi && wskaznikUi.gameObject.activeSelf != widac) wskaznikUi.gameObject.SetActive(widac);
            if (!widac) return;
            var kanwaCelu = CelWskaznikaUi.GetComponentInParent<Canvas>();
            var kamCelu = kanwaCelu && kanwaCelu.renderMode != RenderMode.ScreenSpaceOverlay ? kanwaCelu.worldCamera : null;
            var cel = EkranowyProstokat(CelWskaznikaUi, kamCelu);
            var kanwa = (RectTransform)wskaznikUi.parent;
            var kanwaWskaznika = kanwa.GetComponent<Canvas>();
            var kamWskaznika = kanwaWskaznika.renderMode != RenderMode.ScreenSpaceOverlay ? kanwaWskaznika.worldCamera : null;
            // Etykieta nad przyciskiem, a gdy tam leży inny przycisk (Koszyk: „Ułóż bukiet” nad „Na stragan”) — pod nim.
            // Nigdy nie zasłania innego celu dotyku; podskok ma zapas w odstępie od przycisku. Nad plecakiem w górnym
            // pasku nie ma miejsca na ekranie (etykieta stała dotąd poza kadrem, zrzut 06b): wtedy zawsze pod nim —
            // widoczna wskazówka nad „Deszcz” jest lepsza niż niewidoczna, a przez etykietę dotyk przechodzi dalej.
            float skala = Mathf.Max(0.01f, kanwaWskaznika.scaleFactor);
            Vector2 rozmiar = wskaznikUi.sizeDelta * skala;
            float zapas = 8f * skala, ruch = 16f * skala;
            var nad = new Rect(cel.center.x - rozmiar.x * 0.5f, cel.yMax + zapas, rozmiar.x, rozmiar.y + ruch);
            var pod = new Rect(cel.center.x - rozmiar.x * 0.5f, cel.yMin - zapas - rozmiar.y - ruch, rozmiar.x, rozmiar.y + ruch);
            // Granice: safe area HUD w tych samych pikselach co cel (w scenariuszu kamera rysuje do tekstury 1080×2340).
            var strefa = Ogrod ? Ogrod.safeArea : null;
            var kanwaStrefy = strefa ? strefa.GetComponentInParent<Canvas>() : null;
            var bezpieczny = strefa
                ? EkranowyProstokat(strefa, kanwaStrefy && kanwaStrefy.renderMode != RenderMode.ScreenSpaceOverlay ? kanwaStrefy.worldCamera : null)
                : kanwaWskaznika.pixelRect;
            bool podNaEkranie = pod.yMin >= Mathf.Max(0f, bezpieczny.yMin);
            bool spod = podNaEkranie && (nad.yMax > bezpieczny.yMax || ZaslaniaPrzycisk(nad, CelWskaznikaUi) && !ZaslaniaPrzycisk(pod, CelWskaznikaUi));
            wskaznikUi.pivot = new Vector2(0.5f, spod ? 1f : 0f);
            Vector2 kotwica = spod ? new Vector2(cel.center.x, cel.yMin) : new Vector2(cel.center.x, cel.yMax);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(kanwa, kotwica, kamWskaznika, out var lok);
            var rect = kanwa.rect;
            // Tekst mówi, co się stanie, a nie powtarza napisu przycisku.
            string napis = WskazanyCel == "koszyk" ? "Sprzedaj plony" : WskazanyCel == "kronika" || WskazanyCel == "kronika-odbierz" ? "Odbierz nagrodę"
                : WskazanyCel == "arkusz-zamknij" ? "Wróć do ogrodu" : "Sprzedaj Basi";
            if (wskaznikTekst.text != napis) wskaznikTekst.text = napis;
            float podskok = (PomocBezczynnosci ? 16f : 9f) * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (PomocBezczynnosci ? 7f : 4f)));
            float y = lok.y - rect.yMin + (spod ? -(8f + podskok) : 8f + podskok);
            wskaznikUi.anchoredPosition = new Vector2(Mathf.Clamp(lok.x - rect.xMin, 160, rect.width - 160), y);
        }

        // Kontrola scenariusza: etykieta (z pełnym podskokiem) nie leży na innym przycisku.
        public bool WskaznikZaslaniaPrzycisk()
        {
            if (!WskaznikUiWidoczny || !CelWskaznikaUi) return false;
            var k = wskaznikUi.GetComponentInParent<Canvas>();
            var r = EkranowyProstokat(wskaznikUi, k.renderMode == RenderMode.ScreenSpaceOverlay ? null : k.worldCamera);
            r.yMin -= 16f * k.scaleFactor; r.yMax += 16f * k.scaleFactor;
            return ZaslaniaPrzycisk(r, CelWskaznikaUi);
        }

        // Kontrola scenariusza: etykieta (z pełnym podskokiem) mieści się w pionie w safe area HUD, a nie poza kadrem.
        public bool WskaznikWKadrze()
        {
            if (!WskaznikUiWidoczny || !Ogrod || !Ogrod.safeArea) return false;
            var k = wskaznikUi.GetComponentInParent<Canvas>();
            var r = EkranowyProstokat(wskaznikUi, k.renderMode == RenderMode.ScreenSpaceOverlay ? null : k.worldCamera);
            var ks = Ogrod.safeArea.GetComponentInParent<Canvas>();
            var s = EkranowyProstokat(Ogrod.safeArea, ks && ks.renderMode != RenderMode.ScreenSpaceOverlay ? ks.worldCamera : null);
            float ruch = 16f * k.scaleFactor;
            return r.yMin - ruch >= s.yMin - 1f && r.yMax + ruch <= s.yMax + 1f;
        }

        Rect EkranowyProstokat(RectTransform rt, Camera kam)
        {
            rt.GetWorldCorners(rogiCelu);
            Vector2 a = RectTransformUtility.WorldToScreenPoint(kam, rogiCelu[0]), c = RectTransformUtility.WorldToScreenPoint(kam, rogiCelu[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y));
        }

        // Czy prostokąt ekranu nachodzi na inny aktywny przycisk (poza celem i jego dziećmi).
        bool ZaslaniaPrzycisk(Rect obszar, RectTransform cel)
        {
            if (przyciski.Length < Selectable.allSelectableCount) przyciski = new Selectable[Selectable.allSelectableCount * 2];
            int n = Selectable.AllSelectablesNoAlloc(przyciski);
            for (int i = 0; i < n; i++)
            {
                var s = przyciski[i];
                if (!s || !s.isActiveAndEnabled || s.transform == cel || s.transform.IsChildOf(cel)) continue;
                var grupa = s.GetComponentInParent<CanvasGroup>();
                if (grupa && grupa.alpha < 0.05f) continue;
                var k = s.GetComponentInParent<Canvas>();
                if (!k) continue;
                var r = EkranowyProstokat((RectTransform)s.transform, k.renderMode == RenderMode.ScreenSpaceOverlay ? null : k.worldCamera);
                if (r.width >= 1f && r.Overlaps(obszar)) return true;
            }
            return false;
        }

        void ZbudujDymek()
        {
            var root = new GameObject("Dymek akcji", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 2340);
            scaler.matchWidthOrHeight = 0.5f;
            var go = new GameObject("Dymek", typeof(RectTransform), typeof(RoundedGardenPanel), typeof(Button), typeof(GardenButtonPress));
            go.transform.SetParent(root.transform, false);
            dymek = (RectTransform)go.transform;
            dymek.anchorMin = dymek.anchorMax = Vector2.zero;
            dymek.pivot = new Vector2(0.5f, 0f);
            dymek.sizeDelta = new Vector2(260, 108);
            var tlo = go.GetComponent<RoundedGardenPanel>();
            tlo.color = new Color(0.98f, 0.95f, 0.87f, 0.97f);
            tlo.radius = 30;
            tlo.border = 4;
            dymekPrzycisk = go.GetComponent<Button>();
            dymekPrzycisk.targetGraphic = tlo;
            dymekPrzycisk.onClick.AddListener(Akcja);
            // Bez monet na nasiona albo przy zamkniętym gatunku tło jak wyłączonego przycisku („Rośnie”), ale dotyk
            // zostaje: Akcja → NativeGarden.HarvestSelected wyjaśnia powód w komunikacie.
            dymekKolory = dymekPrzycisk.colors;
            dymekKoloryBrak = dymekKolory;
            dymekKoloryBrak.normalColor = dymekKoloryBrak.highlightedColor = dymekKoloryBrak.selectedColor = dymekKolory.disabledColor;
            var ik = new GameObject("Ikona", typeof(RectTransform), typeof(Image));
            ik.transform.SetParent(dymek, false);
            var irt = (RectTransform)ik.transform;
            irt.anchorMin = irt.anchorMax = new Vector2(0, 0.5f);
            irt.pivot = new Vector2(0, 0.5f);
            irt.anchoredPosition = new Vector2(14, 0);
            irt.sizeDelta = new Vector2(78, 78);
            dymekIkona = ik.GetComponent<Image>();
            dymekIkona.preserveAspect = true;
            dymekIkona.raycastTarget = false;
            var tx = new GameObject("Tekst", typeof(RectTransform), typeof(Text));
            tx.transform.SetParent(dymek, false);
            var trt = (RectTransform)tx.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(98, 6);
            trt.offsetMax = new Vector2(-14, -6);
            dymekTekst = tx.GetComponent<Text>();
            dymekTekst.font = czcionka ? czcionka : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            dymekTekst.fontSize = 40;
            dymekTekst.alignment = TextAnchor.MiddleLeft;
            dymekTekst.color = new Color(0.36f, 0.24f, 0.18f, 1f);
            dymekTekst.raycastTarget = false;
            dymekTekst.horizontalOverflow = HorizontalWrapMode.Overflow;   // szerokość dymka pod napis liczy OdswiezDymek
            // Cena paczki przy „Posadź”: moneta z atlasu UI za liczbą (jak pigułka ceny na karcie rabatki).
            dymekMoneta = MapaUi.Obraz("Moneta", dymek, Ui("ikona_moneta"), Color.white);
            MapaUi.Miejsce(dymekMoneta.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(98f, 0f), new Vector2(44f, 44f));
            dymekMoneta.enabled = false;
            // Cel dotyku ≥ 48 dp także przy 16:9 (audyt proporcji 18.10: 96 px ≈ 37 dp), bez powiększania dymka.
            MapaStrefaDotyku.Dodaj(dymek);
            dymek.gameObject.SetActive(false);
        }

        Sprite IkonaAkcji(Rodzaj rodzaj, int i)
        {
            var g = Ogrod;
            switch (rodzaj)
            {
                case Rodzaj.Podlej: return g.waterIcon ? g.waterIcon : g.dropSprite;
                case Rodzaj.Odsacz: return g.drainIcon ? g.drainIcon : g.dropSprite;
                case Rodzaj.Zbierz: return g.beds[i].phases != null && g.beds[i].phases.Length > 3 ? g.beds[i].phases[3] : null;
                case Rodzaj.Posadz: return g.speciesCatalog ? g.speciesCatalog.Find(g.PlantingSpecies(i))?.seedPacket : null;
                default: return g.beds[i].phases != null && g.beds[i].phases.Length > 1 ? g.beds[i].phases[1] : null;
            }
        }

        static string NapisAkcji(Rodzaj r)
        {
            switch (r)
            {
                case Rodzaj.Posadz: return "Posadź";
                case Rodzaj.Podlej: return "Podlej";
                case Rodzaj.Odsacz: return "Odsącz";
                case Rodzaj.Zbierz: return "Zbierz";
                case Rodzaj.Rosnie: return "Rośnie";
                default: return "";
            }
        }

        // Napis dymka (B10.3): sadzenie z zakupem nasion pokazuje cenę paczki („Posadź · 35”), a gdy się nie da —
        // powód („Brak monet · 35”, „Niedostępne”), zamiast „Posadź”, które odmówi dopiero po dotknięciu.
        string NapisDymka(Rodzaj r, int cena, bool brak, int indeks)
        {
            if (cena < 0) return "Niedostępne";
            string napis = brak ? "Brak monet" : NapisAkcji(r);
            if (!brak && r == Rodzaj.Posadz)
            {
                string gatunek = Ogrod.PlantingSpecies(indeks);
                napis += ": " + (Ogrod.RuleForSpecies(gatunek)?.name ?? gatunek);
            }
            return napis + (cena > 0 ? " · " + cena : "");
        }

        // Napis dymka nad rabatą i, także gdy dymek jest ukryty (scenariusz).
        public string NapisNadRabata(int i)
        {
            var rodzaj = Nastepna(i);
            int cena = rodzaj == Rodzaj.Posadz ? CenaSadzenia(i) : 0;
            return NapisDymka(rodzaj, cena, cena < 0 || (cena > 0 && Ogrod.state.coins < cena), i);
        }

        void Update()
        {
            if (!Gotowa || !Ogrod) return;
            var g = Ogrod;
            if (Input.touchCount > 0 || Input.GetMouseButton(0) || Input.anyKeyDown || Input.mouseScrollDelta.sqrMagnitude > 0f) ZglosAktywnosc();
            else bezczynnosc += Time.unscaledDeltaTime;
            if (sprawdzPrezent && !g.IsWorking) { sprawdzPrezent = false; if (g.ClaimDailyGift() != null) ZmianaStanu?.Invoke(); }
            // B7: po powrocie ze straganu przypomnij, że „Posadź” używa dozwolonych nasion ze Spiżarni.
            if (kupioneNasiona != null && !StraganOtwarty)
            {
                string gatunek = kupioneNasiona;
                kupioneNasiona = null;
                if (g.state?.plants != null && g.SelectedBed < g.state.plants.Length && g.state.plants[g.SelectedBed].species != gatunek)
                    g.Status("Nasiona w Spiżarni: " + (g.RuleForSpecies(gatunek)?.name ?? gatunek) + ". „Posadź” na pustej rabatce najpierw wykorzysta zapas nasion.");
            }
            if (g.beds.Length != ostatniaLiczbaRabat)
            {
                // Rabaty przybyły poza mapą (np. inny zapis) — ukryj stare i przepnij.
                ZapamietajNowe();
                Przypnij();
                ZmianaStanu?.Invoke();
            }
            if (g.state != null && (g.state.coins != ostatnieMonety || g.WisdomLevel != ostatniPoziom))
            {
                ostatnieMonety = g.state.coins;
                ostatniPoziom = g.WisdomLevel;
                ZmianaStanu?.Invoke();
            }
            int wybrana = g.SelectedBed;
            for (int i = 0; i < rabaty.Length; i++)
            {
                var r = rabaty[i];
                if (!r || !r.Aktywna || r.indeks >= g.beds.Length || g.state?.plants == null || r.indeks >= g.state.plants.Length) continue;
                var p = g.state.plants[r.indeks];
                var rule = g.beds[r.indeks].rule;
                r.UstawStan(p.planted, p.moisture, rule != null ? rule.moistureMin : 30f, g.IsWorking && g.WorkingBed == r.indeks, p.growth >= 1f);
                r.Wybierz(r.indeks == wybrana);
            }
        }

        void ZbudujWskazniki()
        {
            ikonyStanu = new SpriteRenderer[rabaty.Length];
            celeRabat = new string[rabaty.Length];
            for (int i = 0; i < ikonyStanu.Length; i++)
            {
                var go = new GameObject("Stan rabaty " + i);
                go.transform.SetParent(transform, false);
                ikonyStanu[i] = go.AddComponent<SpriteRenderer>();
                ikonyStanu[i].sortingOrder = 5100;
                ikonyStanu[i].enabled = false;
                celeRabat[i] = "rabata-" + i;
            }
            var strzalka = new GameObject("Wskazowka Kroniki", typeof(LineRenderer));
            strzalka.transform.SetParent(transform, false);
            wskazowka = strzalka.GetComponent<LineRenderer>();
            materialWskazowki = new Material(Shader.Find("Sprites/Default"));
            wskazowka.sharedMaterial = materialWskazowki;
            wskazowka.useWorldSpace = true;
            wskazowka.positionCount = 5;
            wskazowka.numCapVertices = 3;
            wskazowka.numCornerVertices = 3;
            wskazowka.sortingOrder = 5200;
            wskazowka.startColor = wskazowka.endColor = new Color(1f, 0.9f, 0.55f);
            wskazowka.enabled = false;
        }

        void OdswiezWskazniki()
        {
            if (!cam || ikonyStanu == null) return;
            var g = Ogrod;
            bool stragan = StraganOtwarty;
            bool arkusz = g.sheet && g.sheet.activeSelf || stragan || NagrodaOtwarta;
            WidoczneIkonyStanu = 0;
            for (int i = 0; i < ikonyStanu.Length; i++)
            {
                var sr = ikonyStanu[i];
                var r = Rabata(i);
                bool widac = !arkusz && cam.orthographicSize >= 6f && r && r.Aktywna && i < g.state.plants.Length && g.state.plants[i].planted;
                var rodzaj = widac ? Nastepna(i) : Rodzaj.Brak;
                Sprite s = rodzaj == Rodzaj.Podlej || rodzaj == Rodzaj.Odsacz ? g.dropSprite : rodzaj == Rodzaj.Zbierz ? g.carePointSprite : widac ? IkonaAkcji(Rodzaj.Rosnie, i) : null;
                sr.enabled = widac && s;
                if (!sr.enabled) continue;
                sr.sprite = s;
                float wys = 60f * cam.orthographicSize * 2f / Mathf.Max(1, cam.pixelHeight);
                sr.transform.localScale = Vector3.one * (wys / Mathf.Max(0.01f, s.bounds.size.y));
                sr.transform.position = new Vector3(r.Srodek.x, r.Gora + wys * 0.65f, 0);
                WidoczneIkonyStanu++;
            }
            WskazanyCel = null;
            Vector2 cel = Vector2.zero;
            // Etap 4 T13/T14: przed pierwszą sprzedażą (albo przy braku monet na Rabaty 7–8) plony prowadzą
            // przez Koszyk na stragan: „Na stragan” → karta partii → „Sprzedaj”. Przy otwartym arkuszu
            // lub straganie tylko ten etap.
            bool sprzedajTeraz = g.state.harvests > 0 && g.beds.Length == 6 && pierwszaPara && pierwszaPara.Stan == MapaStan.DoKupienia
                && g.InventoryValue() > 0 && (!PierwszaSprzedaz || g.state.coins < CenaPierwszejPary);
            bool paraDoKupienia = g.state.harvests > 0 && g.beds.Length == 6 && pierwszaPara && pierwszaPara.Stan == MapaStan.DoKupienia && g.state.coins >= CenaPierwszejPary;
            // Kronika otwarta w arkuszu (widać „Odbierz”). Bot pierwszych minut (23.10.2026): rozdział 1 ukończony w ~1 min,
            // ale nic nie prowadziło do nagrody — pasek zadania mówił „Odbierz nagrodę” bez strzałki.
            bool kronika = arkusz && !stragan && g.journal && g.journal.claimButton && g.journal.claimButton.gameObject.activeInHierarchy;
            if (!g.IsWorking && g.story && (!arkusz || stragan || kronika || g.sellButton && g.sellButton.gameObject.activeInHierarchy))
            {
                if (sprzedajTeraz)
                    WskazanyCel = stragan ? (!Stragan.Sprzedaz ? "stragan-zakladka" : Stragan.MaWybor ? "stragan-sprzedaj" : "stragan-wybierz") : arkusz ? "sprzedaj" : "koszyk";
                // Pierwszy zbior prowadzi do realnej oferty rozbudowy, z tej samej ekonomii.
                else if (!arkusz && paraDoKupienia)
                {
                    WskazanyCel = "m01";
                    cel = pierwszaPara.tabliczka ? (Vector2)pierwszaPara.tabliczka.bounds.max + Vector2.left * pierwszaPara.tabliczka.bounds.extents.x : pierwszaPara.obszar.center;
                }
                else if (g.story.CanClaim && (!arkusz || kronika))
                    WskazanyCel = kronika ? "kronika-odbierz" : Wyglad && Wyglad.SkrotKronikiPrzycisk ? "kronika" : null;
                else if (!arkusz) WskazanyCel = CelKroniki(out cel);
                // Po odbiorze rozdziału Kronika zostaje otwarta: „Wróć do ogrodu”, gdy w ogrodzie czeka następny krok.
                else if (kronika && PrzyciskDoOgrodu && (paraDoKupienia || CelKroniki(out _) != null))
                    WskazanyCel = "arkusz-zamknij";
                // Stragan po sprzedaży bez plonów, a poza nim czeka następny krok (Rabaty 7–8 albo rabata Kroniki): wskazanie na ×.
                // Bot pierwszych minut (22.10.2026): po pierwszej sprzedaży stragan „Spiżarnia jest pusta” zostawał otwarty
                // bez wskazówki, a komunikat kazał dotknąć tabliczki ze strzałką, której pod straganem nie widać.
                else if (stragan && g.InventoryValue() == 0 && (paraDoKupienia || CelKroniki(out _) != null))
                    WskazanyCel = "stragan-zamknij";
            }
            bool naStraganie = WskazanyCel == "stragan-sprzedaj" || WskazanyCel == "stragan-wybierz" || WskazanyCel == "stragan-zakladka" || WskazanyCel == "stragan-zamknij";
            bool naUi = WskazanyCel == "koszyk" || WskazanyCel == "sprzedaj" || naStraganie
                || WskazanyCel == "kronika" || WskazanyCel == "kronika-odbierz" || WskazanyCel == "arkusz-zamknij";
            // „Odbierz nagrodę” w Kronice bez etykiety: przycisk mówi to samo, a etykieta nad nim zasłaniała linię nagrody.
            OdswiezWskaznikUi(naUi && !naStraganie && !NagrodaOtwarta && WskazanyCel != "kronika-odbierz" ? PrzyciskWskazania(g) : null);
            if (Stragan)
            {
                var celStraganu = WskazanyCel == "stragan-sprzedaj" ? Stragan.PrzyciskSprzedaj : WskazanyCel == "stragan-wybierz" ? Stragan.Karta(0)
                    : WskazanyCel == "stragan-zakladka" ? Stragan.ZakladkaSprzedaj : WskazanyCel == "stragan-zamknij" ? Stragan.PrzyciskZamknij : null;
                Stragan.Wskaz(celStraganu ? (RectTransform)celStraganu.transform : null, WskazanyCel == "stragan-sprzedaj" ? "Sprzedaj Basi"
                    : WskazanyCel == "stragan-zamknij" ? "Wróć do ogrodu" : "Wybierz plony");
                if (celStraganu) CelWskaznikaUi = (RectTransform)celStraganu.transform;
            }
            PomocPoBezczynnosci();
            wskazowka.enabled = WskazanyCel != null && !naUi;
            if (!wskazowka.enabled) return;
            // Po bezczynności strzałka jest większa i szybciej pulsuje (pomoc bez blokowania gry).
            float skala = Mathf.Clamp(cam.orthographicSize / 4.3f, 0.7f, 2f) * (PomocBezczynnosci ? 1.35f : 1f);
            cel.y += (0.12f + Mathf.Sin(Time.unscaledTime * (PomocBezczynnosci ? 7f : 4f)) * 0.035f) * skala;
            wskazowka.widthMultiplier = 0.035f * skala;
            wskazowka.SetPosition(0, cel + Vector2.up * 0.32f * skala);
            wskazowka.SetPosition(1, cel);
            wskazowka.SetPosition(2, cel + new Vector2(-0.1f, 0.12f) * skala);
            wskazowka.SetPosition(3, cel);
            wskazowka.SetPosition(4, cel + new Vector2(0.1f, 0.12f) * skala);
        }

        void LateUpdate()
        {
            if (!Gotowa || !Ogrod) return;
            var g = Ogrod;
            // Lekka susza: roślina przygaszona i pochylona (MapaRabata). Silna susza (poniżej połowy
            // progu gatunku): sprite „-weak” gatunku zamiast fazy wzrostu (od fazy 1 wzwyż).
            for (int i = 0; i < g.beds.Length && i < suche.Length; i++)
            {
                if (!poIndeksie.ContainsKey(i) || g.state?.plants == null || i >= g.state.plants.Length) continue;
                var p = g.state.plants[i];
                var rule = g.beds[i].rule;
                bool sucha = p.planted && rule != null && p.moisture < rule.moistureMin * 0.5f && p.growth >= 0.25f
                             && slabaPoGatunku.TryGetValue(p.species, out _);
                if (sucha)
                {
                    var s = slabaPoGatunku[p.species];
                    foreach (var f in g.beds[i].flowers) if (f && f.sprite != s) f.sprite = s;
                }
                else if (suche[i]) g.RefreshBedVisual(i);
                suche[i] = sucha;
            }
            OdswiezDymek();
            OdswiezWskazniki();
        }

        void OdswiezDymek()
        {
            if (!dymek) return;
            var g = Ogrod;
            int i = g.SelectedBed;
            var r = Rabata(i);
            var rodzaj = Nastepna(i);
            bool widac = r && r.Aktywna && dymekRabata == i && rodzaj != Rodzaj.Brak && !(g.sheet && g.sheet.activeSelf) && !StraganOtwarty && !NagrodaOtwarta && !g.IsWorking && cam
                         && cam.orthographicSize < 6f;
            if (widac)
            {
                Vector3 s = cam.WorldToScreenPoint(new Vector3(r.Srodek.x, r.Gora + 0.14f, 0));
                var px = cam.pixelRect;
                widac = s.z >= 0 && s.x > px.xMin && s.x < px.xMax && s.y > px.yMin && s.y < px.yMax;
                if (widac)
                {
                    var canvas = (RectTransform)dymek.parent;
                    var kanwa = canvas.GetComponent<Canvas>();
                    var kamUi = kanwa.renderMode == RenderMode.ScreenSpaceOverlay ? null : kanwa.worldCamera;
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, s, kamUi, out var lok);
                    var rect = canvas.rect;
                    // Margines 10 od brzegu także dla szerszego dymka z ceną (dawne 140 przy szerokości 260).
                    float pol = dymek.sizeDelta.x * 0.5f + 10f;
                    dymek.anchoredPosition = new Vector2(Mathf.Clamp(lok.x - rect.xMin, pol, rect.width - pol), lok.y - rect.yMin);
                }
            }
            if (dymek.gameObject.activeSelf != widac) { dymek.gameObject.SetActive(widac); dymekWiek = 0f; }
            if (!widac) return;
            dymekWiek += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(dymekWiek / 0.35f);
            float pop = 1f - Mathf.Pow(1f - t, 3f) * Mathf.Cos(t * Mathf.PI * 2f);
            dymek.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, pop) * (1f + 0.025f * Mathf.Sin(Time.unscaledTime * 3f));
            // B10.3: przy sadzeniu cena paczki, którą kupi „Posadź”; bez monet albo przy zamkniętym gatunku powód
            // i tło wyłączonego przycisku. Napis i szerokość tylko przy zmianie (bez nowego tekstu co klatkę).
            int cena = rodzaj == Rodzaj.Posadz ? CenaSadzenia(i) : 0;
            bool brak = cena < 0 || (cena > 0 && g.state.coins < cena);
            string gatunekSadzenia = rodzaj == Rodzaj.Posadz ? g.PlantingSpecies(i) : null;
            if (rodzaj != dymekRodzaj || cena != dymekCena || brak != dymekBrak || gatunekSadzenia != dymekGatunek)
            {
                dymekRodzaj = rodzaj; dymekCena = cena; dymekBrak = brak;
                dymekGatunek = gatunekSadzenia;
                dymekTekst.text = NapisDymka(rodzaj, cena, brak, i);
                float szer = dymekTekst.preferredWidth;
                dymekMoneta.enabled = cena > 0 && dymekMoneta.sprite;
                dymekMoneta.rectTransform.anchoredPosition = new Vector2(98f + szer + 6f, 0f);
                dymek.sizeDelta = new Vector2(Mathf.Max(260f, 98f + szer + (dymekMoneta.enabled ? 64f : 14f)), dymek.sizeDelta.y);
                dymekIkona.color = dymekMoneta.color = brak ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
                dymekPrzycisk.colors = brak ? dymekKoloryBrak : dymekKolory;
            }
            var ikona = IkonaAkcji(rodzaj, i);
            if (dymekIkona.sprite != ikona) { dymekIkona.sprite = ikona; dymekIkona.enabled = ikona; }
            dymekPrzycisk.interactable = rodzaj != Rodzaj.Rosnie && Time.unscaledTime >= kolejnaAkcja;
        }
    }
}
