#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;

namespace Ember.Mapa
{
    // Scenariusz gracza na mapie (test PlayMode MapaGraTests i podgląd w Edytorze).
    // Wykonuje akcje przez te same ścieżki co dotyk (MapaGra.ObsluzDotyk / Akcja / Kup),
    // zapisuje kadry z HUD i wynik JSON. Nie dotyka zapisu gracza: test ustawia profil walidacyjny.
    [DefaultExecutionOrder(1000)]
    public sealed partial class MapaScenariusz : MonoBehaviour
    {
        public string katalog = "Docs/Evidence/Mapa/play";
        public int szerokosc = 1080, wysokosc = 2340;

        public bool Gotowe { get; private set; }
        public bool TylkoNagrody { get; set; }
        public bool TylkoNpc { get; set; }
        public bool Sukces { get; private set; }
        public string Raport => raport.ToString();
        readonly StringBuilder raport = new StringBuilder();
        readonly List<string> bledy = new List<string>();
        float czasStartu;
        Vector2 punktKepyFilmu;
        bool maPunktKepyFilmu;
        string idKepyFilmu;

        [System.Serializable]
        sealed class FilmDane
        {
            public string zadanie = "Mapa - grafika i reakcje";
            public string klip, editor, tryb = "Editor batchmode", czasUtc, blad;
            public string commit, scena = "Assets/Scenes/Mapa/MapaOgrodu.unity", scenaSha256;
            public bool niecommitowaneZmiany;
            public string[] akcje;
            public int szerokosc, wysokosc, fps = 30, klatki, pierwszaKlatka, ostatniaKlatka;
            public bool kolejneKlatki = true;
            public float czasRzeczywisty, czasGry, unscaledDeltaMin = float.MaxValue, unscaledDeltaMax;
            public double unscaledDeltaSuma, unscaledDeltaMean;
            public float czasRejestracji, czasKodowaniaPng;
            public int rozgrzewka = 5, liczbaProbekDelta, spoznieniaPacera;
            public int callbackiRenderu, powtorzoneCallbacki;
            public int zleconeReadbacki, zakonczoneReadbacki, gotoweKlatki, pendingReadbacki, peakPendingReadbacki, bledyReadbacku;
            public string formatReadbacku = "RGBA32";
            public bool supportsAsyncGPUReadback, graphicsUVStartsAtTop;
            public double[] czasyZlecenRealtime = new double[90];
            public int[] indeksyKlatekUnity = new int[90];
            public float[] unscaledDeltaKlatek = new float[90];
            public bool tempoZgodne;
            public string ocenaTempa;
        }
        bool filmuje, zmienionoCzasFilmu;
        int poprzednieCaptureFps;
        int poprzedniLimitFilmu, poprzedniVsyncFilmu, rozgrzewkaFilmu;
        Vector4 poprzedniCzasShadera;
        Vector4 poprzedniCzasEfektowShadera;
        float poprzedniCzasSzkla;
        Camera kameraFilmu;
        Texture2D teksturaFilmu;
        System.Action<int> akcjaFilmu;
        FilmDane film;
        string commitFilmu, shaScenyFilmu;
        bool dirtyFilmu;
        byte[][] buforFilmu;
        double terminFilmu;
        float poczatekRejestracji;
        float ostatniCallbackFilmu;
        int ostatniaKlatkaCallbacku = -1, przygotowanaKlatkaFilmu = -1;
        bool sluchaRenderuFilmu;
        sealed class OdczytyFilmu
        {
            public readonly FilmDane dane;
            public readonly byte[][] bufor;
            public readonly UnityEngine.Rendering.AsyncGPUReadbackRequest[] zadania = new UnityEngine.Rendering.AsyncGPUReadbackRequest[95];
            public readonly bool[] obsluzone = new bool[95];
            public readonly int[] indeksy = new int[95];
            public OdczytyFilmu(FilmDane dane, byte[][] bufor) { this.dane = dane; this.bufor = bufor; }
        }
        OdczytyFilmu odczytyFilmu;

        void Sprawdz(bool warunek, string opis)
        {
            raport.AppendLine((warunek ? "PASS " : "FAIL ") + opis);
            if (!warunek) bledy.Add(opis);
        }

        IEnumerator Start()
        {
            czasStartu = Time.realtimeSinceStartup;
            // -mapaPlayDir: nowy katalog kadrów, bez nadpisywania wcześniejszych dowodów.
            var argumentyKatalogu = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < argumentyKatalogu.Length; i++) if (argumentyKatalogu[i] == "-mapaPlayDir") katalog = argumentyKatalogu[i + 1];
            if (TylkoNagrody) katalog = Path.Combine(katalog, "nagrody");
            if (TylkoNpc) katalog = Path.Combine(katalog, "szkielety-npc");
            Directory.CreateDirectory(katalog);
            float limit = Time.realtimeSinceStartup + 40f;
            while ((!MapaGra.Instancja || !MapaGra.Instancja.Gotowa) && Time.realtimeSinceStartup < limit) yield return null;
            var gra = MapaGra.Instancja;
            Sprawdz(gra && gra.Gotowa, "MapaGra podłączyła NativeGarden ze sceny ogrodu");
            if (!gra || !gra.Gotowa) { Koniec(); yield break; }
            var g = gra.Ogrod;
            var root = FindAnyObjectByType<MapaRoot>();
            var kam = FindAnyObjectByType<MapaKamera>();
            var cam = kam.GetComponent<Camera>();
            // Ekran telefonu: kamera renderuje do tekstury 1080x2340, UI na tę samą kamerę.
            ekran = new RenderTexture(szerokosc, wysokosc, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = ekran;
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = 1f;
                c.sortingOrder = 32000 + Mathf.Clamp(c.sortingOrder, 0, 700);
            }
            kam.UstawOgrod(true);
            if (TylkoNpc)
            {
                yield return SprawdzSzkieletyNpc(kam, cam);
                Koniec();
                yield break;
            }
            if (TylkoNagrody)
            {
                yield return SprawdzNagrodyP1(gra, g, cam);
                Koniec();
                yield break;
            }
            raport.AppendLine($"skala {gra.Skala:F3}, rabaty {g.beds.Length}, monety {g.state.coins}, stopień {g.WisdomLevel}");
            Sprawdz(gra.Wyglad && gra.Wyglad.Podmienione >= 12 && gra.Ui("stragan") && gra.Ui("arkusz"),
                "Wyglad R04/R01: zestaw UI podpiety, podmienione grafiki HUD i paneli: " + (gra.Wyglad ? gra.Wyglad.Podmienione : 0)
                + (gra.Wyglad ? " (" + string.Join("; ", gra.Wyglad.Dziennik) + ")" : ""));
            Sprawdz(g.beds.Length >= 6 && gra.Rabata(0) && g.beds[0].soil == gra.Rabata(0).ziemia, "6 rabat NativeGarden podpiętych pod rabaty mapy");
            Sprawdz(g.gardenCamera == cam, "Kamera mapy jest kamerą gry");
            Sprawdz(g.cozyPlayerWork == null, "Bez awatara (konewka jako narzędzie dotyku)");
            for (int i = 0; i < 6; i++) Sprawdz(gra.Rabata(i).ziemia.enabled && gra.Rabata(i).ziemia.sprite, $"rabata {i}: ziemia z assetów gry ({gra.Rabata(i).ziemia.sprite?.name})");
            yield return new WaitForSeconds(1.5f);
            Kadr(cam, "01-start");
            SprawdzSkaleSwiata();
            ZapiszHierarchieHud(g);
            // -mapaSzybkiUi: krótki przebieg do pracy nad wyglądem (kadry arkuszy i audyt proporcji), bez reszty scenariusza.
            if (System.Array.IndexOf(argumentyKatalogu, "-mapaSzybkiUi") >= 0)
            {
                yield return SzybkiPrzegladUi(gra, g, root, kam, cam);
                Koniec();
                yield break;
            }
            bool pustyStart = g.beds.Length == 6;
            for (int i = 0; i < 6; i++) pustyStart &= !g.state.plants[i].planted;
            Sprawdz(pustyStart, "Nowy profil mapy zaczyna z szescioma pustymi rabatami");
            Sprawdz(!g.LoadedProfile, "Pierwszy start uzywa nowego, izolowanego profilu");
            string[] szybkiStart = { "tulip", "daisy", "tulip", "radish", "pansy", "daisy" };
            for (int i = 0; i < szybkiStart.Length; i++)
                Sprawdz(g.state.plants[i].species == szybkiStart[i] && g.CanGrowSpecies(szybkiStart[i]),
                    "Start mapy: pusta rabatka " + i + " ma dozwolony szybki gatunek " + szybkiStart[i]);
            // B8: nowy profil gracza losuje seed plonów i próśb; profil walidacyjny testu zostaje przy stałym.
            Sprawdz(GardenSaveRepository.ValidationRun && g.state.seed == 31051987u,
                "Profil walidacyjny zachowuje stały seed 31051987 (nowy profil gracza losuje własny): " + g.state.seed);
            var pierwszyZapis = new GardenSaveRepository(g.SaveProfilePath).Load();
            bool pustyZapis = pierwszyZapis != null && pierwszyZapis.plants.Length == 6;
            if (pustyZapis) foreach (var roslina in pierwszyZapis.plants) pustyZapis &= !roslina.planted && roslina.growth == 0f;
            Sprawdz(pustyZapis, "Pierwszy zapis na dysku zawiera szesc pustych rabat");
            for (int i = 0; i < 6; i++)
                Sprawdz(gra.Rabata(i).LiczbaPopowRoslin == 0 && !gra.Rabata(i).PopRoslinTrwa,
                    "Pusta rabata " + i + " nie odtwarza pozornego sadzenia przy starcie");
            Sprawdz(g.state.plants[1].species == NativeGarden.TutorialGiftSpecies && gra.WskazanyCel == "rabata-1",
                "Kronika wskazuje najpierw stokrotke (prezent 25 s), nie roze 5 h: " + gra.WskazanyCel);
            SprawdzRegulePodlewania(g);
            SprawdzNapraweCzasuIKrolika(g);

            // Sprawdzamy dane faktycznie wyslane do GPU, takze po przygaszeniu miejsc.
            var koloryKep = new Dictionary<string, Color32>();
            int segmentyKep = 0;
            bool spojneKepy = true;
            Texture atlas = null;
            foreach (var ob in FindObjectsByType<MapaObiekt>(FindObjectsSortMode.None))
            {
                if (!MapaWiatr.Kolysze(ob) || string.IsNullOrEmpty(ob.kepaWiatru) || !ob.obraz) continue;
                Color32 kolor = ob.obraz.color;
                if (koloryKep.TryGetValue(ob.kepaWiatru, out var pierwszy))
                {
                    segmentyKep++;
                    spojneKepy &= kolor.r == pierwszy.r && kolor.g == pierwszy.g && kolor.a == pierwszy.a;
                }
                else koloryKep.Add(ob.kepaWiatru, kolor);
                if (ob.obraz.sprite) atlas = ob.obraz.sprite.texture;
            }
            Sprawdz(segmentyKep > 30 && spojneKepy, $"Wiatr: {segmentyKep} dodatkowych segmentow dzieli parametry GPU z kepa ({koloryKep.Count} kep)");
            Sprawdz(atlas && atlas.filterMode == FilterMode.Trilinear && atlas.anisoLevel == 2,
                "Atlas ma filtrowanie trilinear i anizo 2 (mipBias 0 w pipeline)");
            Kadr(cam, "01c-spojne-kepy");
            yield return SprawdzDotykKepy(gra, cam);
            yield return SprawdzNoweEfekty(gra, cam);
            yield return SprawdzPodswietlenie(gra);

            // Ruch bez dotyku: wiatr w koronach i nurt wody zmieniają piksele między klatkami.
            var a = Piksele(cam);
            yield return new WaitForSeconds(0.45f);
            var b = Piksele(cam);
            float ruch = Zmiana(a, b, 0, szerokosc, (int)(wysokosc * 0.22f), (int)(wysokosc * 0.78f));
            Sprawdz(ruch > 0.002f && ruch < 0.35f, $"Mapa żyje bez dotyku: {ruch * 100f:F1}% pikseli kadru zmienia się w 0,45 s (wiatr, woda, motyle, NPC)");
            kam.PokazPunkt(new Vector2(3.6f, -1.6f), 1.4f);
            yield return new WaitForSeconds(0.6f);
            a = Piksele(cam);
            yield return new WaitForSeconds(0.45f);
            b = Piksele(cam);
            float woda = Zmiana(a, b, 0, szerokosc, (int)(wysokosc * 0.22f), (int)(wysokosc * 0.78f));
            Sprawdz(woda > 0.002f, $"Strumień płynie: {woda * 100f:F1}% pikseli zmienia się nad wodą w 0,45 s");
            Kadr(cam, "01b-strumien-i-lodka");
            kam.UstawOgrod(true);
            yield return new WaitForSeconds(0.3f);

            // Dwa rzeczywiste tapy kamery wybieraja i sadza, zanim minie okno double-tap.
            // Kolejne tapy w tej samej klatce nie moga powielic akcji ani uruchomic zoomu.
            var r1 = gra.Rabata(1);
            Vector2 ekranRabaty = cam.WorldToScreenPoint(r1.Srodek);
            float zoomPrzedSadzeniem = cam.orthographicSize;
            int akcjePrzedSadzeniem = gra.WykonaneAkcje;
            var audio = gra.Dzwieki;
            if (audio) audio.SetHapticsEnabled(true);
            int impulsyPrzedSadzeniem = audio ? audio.HapticRequests : 0;
            var sadzenie = gra.GetComponent<MapaSadzenie>();
            int sadzeniaPrzed = sadzenie ? sadzenie.LiczbaSadzen : -1;
            Stuknij(kam, ekranRabaty);
            Stuknij(kam, ekranRabaty);
            int monetyPoSadzeniu = g.state.coins;
            float wilgotnoscPoSadzeniu = g.state.plants[1].moisture;
            for (int i = 0; i < 10; i++) Stuknij(kam, ekranRabaty);
            Sprawdz(g.SelectedBed == 1 && g.state.plants[1].planted && g.state.plants[1].growth == 0f
                && gra.WykonaneAkcje == akcjePrzedSadzeniem + 1 && !g.IsWorking
                && g.state.coins == monetyPoSadzeniu && g.state.plants[1].moisture == wilgotnoscPoSadzeniu,
                "Dwa tapy kamery sadza, a 10 szybkich tapow przyjmuje tylko jedna akcje");
            var zapisPrezentu = new GardenSaveRepository(g.SaveProfilePath).Load();
            Sprawdz(g.state.plants[1].gift && g.state.tutorialGift && zapisPrezentu != null && zapisPrezentu.tutorialGift && zapisPrezentu.plants[1].gift,
                "Pierwsza stokrotka nowego profilu jest prezentem samouczka (25 s) zapisanym od razu na dysku");
            czasPrezentu = Time.time;
            yield return SprawdzAnimacjeSadzenia(sadzenie, r1, sadzeniaPrzed, cam);
            Sprawdz(Mathf.Abs(cam.orthographicSize - zoomPrzedSadzeniem) < 0.001f,
                "Szybkie tapy rabaty nie przechwytuja akcji do zoomu kamery");
            Sprawdz(!r1.PopRoslinTrwa && Mathf.Abs(r1.SkalaPopuRosliny(0) - 1f) < 0.001f,
                "Pop sadzenia wraca do skali bazowej");
            Sprawdz(audio && audio.HapticRequests == impulsyPrzedSadzeniem + 1 && audio.LastHapticDurationMs == 12
                && !audio.HapticsSupported && audio.PerformedHaptics == 0,
                "Jedno sadzenie po szybkich tapach zglasza jeden impuls 12 ms w adapterze Editor (bez fizycznej wibracji)");

            // Dotyk rabaty 0: wybór, bujnięcie, dymek akcji.
            var r0 = gra.Rabata(0);
            var p = g.state.plants[0];
            p.planted = true; p.growth = 0.5f; p.moisture = 8f;
            g.RefreshBedVisual(0);
            gra.ObsluzDotyk(r0.Srodek);
            Sprawdz(g.SelectedBed == 0, "Dotyk rabaty wybiera ją w NativeGarden");
            yield return new WaitForSeconds(0.8f);
            Sprawdz(r0.rosliny[0].sprite && r0.rosliny[0].sprite.name.EndsWith("-weak"), "Sucha roślina pokazuje sprite -weak gatunku (" + r0.rosliny[0].sprite?.name + ")");
            Sprawdz(r0.WysokoscRosliny(0) < 0.96f, "Susza obniża rzeczywistą wysokość rośliny");
            int odzyciaPrzed = r0.LiczbaOdzycRoslin, popyPrzedWoda = r0.LiczbaPopowRoslin;
            Kadr(cam, "02-sucha-rabata-i-dymek");

            // Drugi dotyk: podlewanie (konewka z animacją, krople, rozbryzg).
            float przed = p.moisture;
            int akcjePrzedPodlaniem = gra.WykonaneAkcje;
            gra.ObsluzDotyk(r0.Srodek);
            for (int i = 0; i < 10; i++) gra.Akcja();
            float maxWysokoscOdzycia = 0f, koniecProbekOdzycia = Time.time + 0.55f;
            while (Time.time < koniecProbekOdzycia) { maxWysokoscOdzycia = Mathf.Max(maxWysokoscOdzycia, r0.WysokoscRosliny(0)); yield return null; }
            Sprawdz(r0.LiczbaOdzycRoslin == odzyciaPrzed + 1 && maxWysokoscOdzycia > 1.008f,
                $"Jedno rzeczywiste podlanie odżywia roślinę ze sprężyną (impulsy {r0.LiczbaOdzycRoslin - odzyciaPrzed}, max wysokości {maxWysokoscOdzycia:F4})");
            Kadr(cam, "03-podlewanie");
            limit = Time.realtimeSinceStartup + 6f;
            while (g.IsWorking && Time.realtimeSinceStartup < limit) yield return null;
            Sprawdz(g.state.plants[0].moisture > przed + 20f, $"Podlewanie: wilgotność {przed:F0} → {g.state.plants[0].moisture:F0}");
            Sprawdz(!g.IsWorking && gra.WykonaneAkcje == akcjePrzedPodlaniem + 1 && g.state.plants[0].watered == 1,
                "Szybkie tapy podczas podlewania nie powielaja akcji ani przyrostu wody");
            yield return new WaitForSeconds(0.6f);
            Sprawdz(r0.rosliny[0].sprite && !r0.rosliny[0].sprite.name.EndsWith("-weak"), "Po podlaniu roślina wraca do fazy wzrostu");
            Sprawdz(!r0.OdzycieRoslinTrwa && Mathf.Abs(r0.WysokoscRosliny(0) - 1f) < .001f && r0.LiczbaPopowRoslin == popyPrzedWoda,
                "Odżycie kończy się w bazie; powrót z -weak nie udaje kolejnego wzrostu");
            Kadr(cam, "04-po-podlaniu");

            float katPrzed = r0.KatRosliny(0);
            yield return new WaitForSeconds(0.3f);
            float katPo = r0.KatRosliny(0);
            Sprawdz(Mathf.Abs(Mathf.DeltaAngle(katPrzed, katPo)) > 0.02f,
                $"Rosliny kolysza sie: kat {katPrzed:F2} -> {katPo:F2} stopni");
            Kadr(cam, "04b-kolysanie-roslin");

            // Przelanie → „Odsącz”.
            var rule = g.beds[0].rule;
            g.state.plants[0].moisture = Mathf.Min(100, rule.moistureMax + 5);
            g.RefreshBedVisual(0);
            yield return null;
            gra.ObsluzDotyk(r0.Srodek);
            yield return null;
            Sprawdz(g.state.plants[0].moisture <= rule.moistureMax, $"Odsączanie po przelaniu: wilgotność {g.state.plants[0].moisture:F0} ≤ {rule.moistureMax}");

            // Dojrzała roślina → „Zbierz” (lot plonu i monet przez NativeGarden).
            int przenikaniaPrzed = r0.LiczbaPrzenikanFaz, odmowyPrzed = r0.LiczbaPominietychPrzenikan;
            g.state.plants[0].growth = 1f; g.state.plants[0].moisture = 8f;
            g.SelectBed(0);
            int podlaniaGotowej = g.state.plants[0].watered, punktyGotowej = g.TotalWisdomPoints, akcjeGotowej = g.CompletedActions;
            int kronikaWoda = g.story.TaskProgress(1);
            Sprawdz(!g.waterButton.interactable && g.harvestButton.interactable && gra.NapisNadRabata(0) == "Zbierz",
                "Dojrzala sucha roslina: HUD blokuje Podlej, dymek proponuje Zbierz");
            g.WaterSelected();
            g.waterButton.onClick.Invoke();
            Sprawdz(!g.IsWorking && g.state.plants[0].watered == podlaniaGotowej && g.TotalWisdomPoints == punktyGotowej
                && g.CompletedActions == akcjeGotowej && g.story.TaskProgress(1) == kronikaWoda
                && g.statusLabel.text.Contains("Roślina jest gotowa do zbioru"),
                "Zablokowane podlewanie dojrzalej rosliny nie zmienia punktow, Kroniki ani licznika akcji");
            g.state.plants[0].moisture = 100f;
            Sprawdz(gra.NapisNadRabata(0) == "Zbierz", "Zbierz ma priorytet rowniez przed Odsacz na dojrzalej mokrej rabacie");
            g.state.plants[0].moisture = 50f;
            g.RefreshBedVisual(0);
            yield return new WaitForSeconds(0.1f);
            bool ukryteFazy = true;
            foreach (var obrazFazy in r0.rosliny) if (obrazFazy && !obrazFazy.forceRenderingOff) ukryteFazy = false;
            Sprawdz(r0.PrzenikanieFazTrwa && r0.PostepPrzenikania > 0f && r0.PostepPrzenikania < 1f
                && r0.ObrazPrzenikania && r0.ObrazPrzenikania.enabled && ukryteFazy
                && r0.LiczbaPrzenikanFaz == przenikaniaPrzed + 1 && r0.LiczbaPominietychPrzenikan == odmowyPrzed,
                "Zmiana fazy używa faktycznego przenikania bez fallbacku: " + r0.PowodPominieciaPrzenikania);
            Sprawdz(r0.SkalaPopuRosliny(0) > 1.02f && r0.SkalaPopuRosliny(0) <= 1.041f, "Przenikaniu towarzyszy lekki wzrost do 4 procent");
            Kadr(cam, "05a-pop-fazy");
            yield return new WaitForSeconds(0.5f);
            Sprawdz(!r0.PrzenikanieFazTrwa && Mathf.Abs(r0.SkalaPopuRosliny(0) - 1f) < 0.001f, "Przenikanie kończy się poniżej sekundy i wraca do skali bazowej");
            Kadr(cam, "05-dojrzala");
            float gotowoscDo = Time.time + 6.2f, sklonMaks = 0f, blikMaks = 0f;
            bool neutralnaGotowosc = false;
            while (Time.time < gotowoscDo)
            {
                sklonMaks = Mathf.Max(sklonMaks, Mathf.Abs(r0.SklonGotowosci));
                blikMaks = Mathf.Max(blikMaks, r0.SilaBlikuGotowosci);
                if (!r0.PrzenikanieFazTrwa && r0.SilaBlikuGotowosci == 0f)
                {
                    bool widoczne = true;
                    foreach (var roslinaGotowa in r0.rosliny) if (roslinaGotowa && roslinaGotowa.forceRenderingOff) widoczne = false;
                    neutralnaGotowosc |= widoczne;
                }
                yield return null;
            }
            Sprawdz(sklonMaks > .8f && sklonMaks <= 1.201f && blikMaks > .6f && blikMaks <= 1f && neutralnaGotowosc,
                "Dojrzała roślina delikatnie kiwa i błyska, a między sygnałami przywraca źródłowe renderery");
            int zbiory = g.state.harvests;
            int akcjePrzedZbiorem = gra.WykonaneAkcje;
            var lotPlonu = g.HarvestPresentation;
            int dostawyPrzed = lotPlonu ? lotPlonu.Arrivals : -1;
            long plonyDostarczonePrzed = lotPlonu ? lotPlonu.ArrivedAmount : -1;
            gra.ObsluzDotyk(r0.Srodek);
            for (int i = 0; i < 10; i++) gra.Akcja();
            yield return new WaitForSeconds(0.35f);
            Sprawdz(lotPlonu && lotPlonu.ActiveCount == 1 && lotPlonu.Capacity == 1 && lotPlonu.Flight.gameObject.activeInHierarchy,
                "Zbiór używa jednej ogrzanej reprezentatywnej ikony plonu");
            Kadr(cam, "06-zbior");
            Sprawdz(g.state.harvests == zbiory + 1, "Zbiór liczy się w stanie gry");
            Sprawdz(!g.state.plants[0].planted, "Seria 10 szybkich stukniec nie sadzi automatycznie po zbiorze");
            Sprawdz(gra.WykonaneAkcje == akcjePrzedZbiorem + 1 && !r0.PopRoslinTrwa
                && Mathf.Abs(r0.SkalaPopuRosliny(0) - 1f) < 0.001f, "Zbior jest jedna akcja i resetuje skale ukrytych roslin");
            Sprawdz(gra.WskazanyCel == "koszyk", "Po pierwszym zbiorze, przed pierwsza sprzedaza, wskazanie prowadzi przez Koszyk na stragan: " + gra.WskazanyCel);
            yield return new WaitForSeconds(1.2f);
            var dokPlonow = gra.Wyglad ? gra.Wyglad.DokAktywny : null;
            var celPlonow = dokPlonow ? dokPlonow.CelPlonow : null;
            var kanwaCelu = celPlonow ? celPlonow.GetComponentInParent<Canvas>().rootCanvas : null;
            var ekranCelu = celPlonow ? RectTransformUtility.WorldToScreenPoint(kanwaCelu.renderMode == RenderMode.ScreenSpaceOverlay ? null : kanwaCelu.worldCamera, celPlonow.position) : Vector2.zero;
            Sprawdz(lotPlonu && dokPlonow && celPlonow && lotPlonu.Target == celPlonow && lotPlonu.Arrivals == dostawyPrzed + 1
                && lotPlonu.ArrivedAmount == plonyDostarczonePrzed + g.LastHarvest.count && Vector2.Distance(lotPlonu.LastArrivalScreen, ekranCelu) < 2f
                && dokPlonow.OstatniePlony == g.LastHarvest.count && lotPlonu.ActiveCount == 0,
                "Plon trafia w rzeczywistą ikonę Spiżarni w doku, suma +n zgadza się z paragonem zbioru");
            yield return SprawdzStragan(gra, g, cam);
            SprawdzSadzenieZapasu(gra, g);
            yield return SprawdzSeriePlonow(gra, g);
            yield return SprawdzWylaczenieDoku(gra, g);

            // Pusta rabata → „Posadź” (nasiona/monety jak w NativeGarden).
            if (!g.state.plants[0].planted)
            {
                // B10.3: dymek pokazuje cenę paczki, którą kupi sadzenie, a bez monet powód zamiast „Posadź”.
                string gat0 = g.PlantingSpecies(0), nazwa0 = g.RuleForSpecies(gat0)?.name;
                int cena0 = g.PlantingCost(0), zapasMonet = g.state.coins;
                g.state.coins = Mathf.Max(0, cena0 - 1);
                string bezMonet = gra.NapisNadRabata(0);
                g.state.coins = Mathf.Max(zapasMonet, 200);
                string zMonetami = gra.NapisNadRabata(0);
                Sprawdz(cena0 < 0 ? bezMonet == "Niedostępne" && zMonetami == "Niedostępne" : (cena0 > 0 ? bezMonet == "Brak monet · " + cena0 && zMonetami == "Posadź: " + nazwa0 + " · " + cena0
                        : bezMonet == "Posadź: " + nazwa0 && zMonetami == "Posadź: " + nazwa0),
                    $"Dymek nad pustą rabatą: cena paczki albo powód ({bezMonet} / {zMonetami})");
                gra.ObsluzDotyk(r0.Srodek);
                Sprawdz(g.state.plants[0].planted && g.state.plants[0].growth == 0f, "Sadzenie na pustej rabacie");
                yield return null;
            }

            // Zakup miejsca 1 (Rabaty 7–8): monety ze stanu gry, rozbudowa przez GardenExpansion.
            MapaMiejsce m01 = null;
            foreach (var m in FindObjectsByType<MapaMiejsce>(FindObjectsSortMode.None)) if (m.id == "m01") m01 = m;
            g.state.coins = Mathf.Max(g.state.coins, 300);
            root.OdswiezMiejsca();
            Sprawdz(m01 && m01.Stan == MapaStan.DoKupienia, "Miejsce 1 do kupienia (" + (m01 ? m01.Etykieta() : "brak") + ")");
            int monety = g.state.coins;
            int akcjePrzedZakupem = gra.WykonaneAkcje;
            root.Pokaz(m01);
            yield return new WaitForSeconds(0.3f);
            var kupStany = root.PrzyciskKupna.spriteState;
            Sprawdz(root.PrzyciskKupna.transition == UnityEngine.UI.Selectable.Transition.SpriteSwap
                && kupStany.pressedSprite && kupStany.pressedSprite == gra.Ui("przycisk_zloty_wcisniety")
                && kupStany.disabledSprite == gra.Ui("przycisk_nieaktywny"),
                "Zloty przycisk Kup ma sprite wcisniety i nieaktywny z zestawu UI");
            root.PrzyciskKupna.onClick.Invoke();
            bool kupiono = g.beds.Length == 8;
            for (int i = 0; i < 10; i++) root.PrzyciskKupna.onClick.Invoke();
            root.OdswiezMiejsca();
            Sprawdz(kupiono && g.beds.Length == 8 && g.state.coins == monety - 40, $"Zakup Rabat 7–8: rabaty {g.beds.Length}, monety {monety} → {g.state.coins}");
            Sprawdz(gra.WykonaneAkcje == akcjePrzedZakupem + 1 && root.AktywneMonetyZakupu == 6 && root.OstatniaPrezentowanaCena == 40,
                "Prawdziwy przycisk Kup pobiera cene raz i uruchamia szesc prezentacyjnych monet mimo serii klikniec");
            Sprawdz(gra.Rabata(6) && gra.Rabata(6).Aktywna && g.beds[6].soil == gra.Rabata(6).ziemia, "Nowe rabaty działają na mapie");
            kam.PokazPunkt(new Vector2(-2.6f, -3.2f), 2.6f);
            yield return new WaitForSeconds(0.7f);
            Kadr(cam, "07-zakup-rabat-7-8");
            yield return new WaitForSeconds(0.25f);
            Sprawdz(root.AktywneMonetyZakupu == 0 && g.state.coins == monety - 40, "Monety zakupu wracaja do puli bez drugiego pobrania ani nagrody");
            root.Pokaz(null);

            // Jabłoń: potrząśnięcie i jabłko (mały bonus). Jabłonie po kolei nazw (FindObjectsByType nie ma stałej
            // kolejności): pomijamy drzewo w 180 s odnowienia po wcześniejszym dotyku i dotyk przejęty przez NPC.
            var jablonie = new List<MapaObiekt>();
            foreach (var o in FindObjectsByType<MapaObiekt>(FindObjectsSortMode.None)) if (o.kategoria == "jablon") jablonie.Add(o);
            jablonie.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            monety = g.state.coins;
            var dotyk = gra.GetComponent<MapaDotyk>();
            bool trafione = false;
            foreach (var jablon in jablonie)
            {
                int zrzucone = dotyk.ZrzuconeJablka;
                trafione = dotyk.Obsluz(jablon.obraz.bounds.center);
                if (dotyk.ZrzuconeJablka > zrzucone) break;
                trafione = false;
            }
            yield return new WaitForSeconds(1.6f);
            Sprawdz(trafione && g.state.coins == monety + dotyk.monetyZaJablko, $"Jabłoń: potrząśnięcie i jabłko (+{g.state.coins - monety} monet)");

            // Postacie.
            MapaNpc halina = null;
            foreach (var n in FindObjectsByType<MapaNpc>(FindObjectsSortMode.None))
            {
                Sprawdz(n.Postac, "Postać na mapie: " + n.wzor);
                if (n.otwieraRozmowe) halina = n;
            }
            yield return SprawdzNogiNpc(cam);
            // Panel miejsca (tabliczka 4: od stopnia 4).
            MapaMiejsce m04 = null;
            foreach (var m in FindObjectsByType<MapaMiejsce>(FindObjectsSortMode.None)) if (m.id == "m04") m04 = m;
            kam.PokazPunkt(new Vector2(-0.1f, -3.8f), 2.6f);
            yield return new WaitForSeconds(0.6f);
            root.Pokaz(m04);
            Sprawdz(m04 && m04.Stan == MapaStan.Zablokowane, "Miejsce 4 zamknięte do stopnia 4: " + (m04 ? m04.Etykieta() : ""));
            Sprawdz(root.PanelAnimuje && Mathf.Abs(root.SkalaPanelu - 0.9f) < 0.001f && root.AlfaPanelu == 0f,
                "Panel zaczyna wejscie od skali 0.9 i zerowej alfy");
            yield return new WaitForSeconds(0.1f);
            float alfaPrzed = root.AlfaPanelu, skalaPrzed = root.SkalaPanelu;
            root.Pokaz(m04);
            Sprawdz(alfaPrzed > 0f && root.AlfaPanelu == alfaPrzed && root.SkalaPanelu == skalaPrzed,
                "Odswiezenie tego samego panelu nie restartuje animacji");
            root.Pokaz(null);
            Sprawdz(root.PanelAnimuje && !root.PanelMiejsca.GetComponent<CanvasGroup>().blocksRaycasts,
                "Zamkniecie przerywa wejscie i od razu zwalnia dotyk");
            root.Pokaz(m04);
            yield return new WaitForSeconds(0.32f);
            Sprawdz(!root.PanelAnimuje && Mathf.Abs(root.SkalaPanelu - 1f) < 0.001f && root.AlfaPanelu == 1f,
                "Ponowne otwarcie osiada bez dryfu skali i alfy");
            Kadr(cam, "10-panel-miejsca");
            root.Pokaz(null);
            yield return new WaitForSeconds(0.2f);
            Sprawdz(!root.PanelMiejsca.gameObject.activeSelf && !root.PanelAnimuje && root.AlfaPanelu == 0f,
                "Panel po wyjsciu jest ukryty i nie przechwytuje gestow");
            yield return SprawdzAudioIHaptyke(gra, root, cam);
            // Rozmowa z Haliną: dotyk postaci otwiera jej panel w HUD ogrodu.
            if (halina && halina.Postac)
            {
                kam.PokazPunkt(halina.Postac.position, 1.6f);
                yield return new WaitForSeconds(0.6f);
                bool rozmowa = dotyk.Obsluz((Vector2)halina.Postac.position + Vector2.up * 0.1f);
                yield return new WaitForSeconds(0.3f);
                Sprawdz(rozmowa && g.sheet.activeSelf, "Dotyk Haliny: powitanie i rozmowa w HUD");
                Kadr(cam, "11-halina");
                g.CloseSheet();
                var prosba = g.neighborOrders ? g.neighborOrders.Current : null;
                Sprawdz(prosba != null && prosba.count > 0 && !string.IsNullOrWhiteSpace(prosba.itemId),
                    "Rozmowa Haliny pokazuje prawidlowa prosbe z niepustym gatunkiem");
                SprawdzWymianeHaliny(g);
                bool poprawneIdZasobow = true;
                foreach (var zasob in g.state.stock) poprawneIdZasobow &= zasob != null && !string.IsNullOrWhiteSpace(zasob.species);
                Sprawdz(poprawneIdZasobow, "Odczyt prosby Haliny nie dopisuje pustego gatunku do zasobow");
                g.RefreshState();
                Sprawdz(new GardenSaveRepository(g.SaveProfilePath).Load() != null,
                    "Zapis po rozmowie Haliny pozostaje poprawny dla rzeczywistego reloadu");
            }

            // Deszcz z systemu pogody.
            kam.UstawOgrod(true);
            g.ToggleWeather();
            yield return new WaitForSeconds(2.2f);
            Sprawdz(g.IsRaining, "Deszcz włączony z HUD");
            Kadr(cam, "08-deszcz");
            var zycie = gra.GetComponent<MapaZycie>();
            if (g.visitor && g.visitor.gameObject.activeSelf)
            {
                monety = g.state.coins;
                bool krolik = zycie && zycie.Krolik && zycie.Krolik.gameObject.activeSelf && gra.ObsluzDotyk(zycie.Krolik.position + Vector3.up * 0.06f);
                yield return new WaitForSeconds(1.2f);
                Sprawdz(krolik && g.state.coins == monety + 12, $"Królik z deszczu na mapie: dotyk daje prezent (+{g.state.coins - monety})");
                double odebrano = g.state.lastGuestAtMs;
                int obserwacje = g.CompletedActions;
                g.ClaimGuest();
                g.ToggleWeather(); g.ToggleWeather();
                Sprawdz(g.state.coins == monety + 12 && g.CompletedActions == obserwacje && !g.visitor.gameObject.activeSelf,
                    "Powtorny dotyk i przelaczanie deszczu nie daja drugiego prezentu krolika");
                var zapisKrolika = new GardenSaveRepository(g.SaveProfilePath).Load();
                Sprawdz(odebrano > 0 && zapisKrolika != null && zapisKrolika.lastGuestAtMs == odebrano,
                    "Czas odebrania krolika zostaje w zapisie zamiast siatki UTC");
                // Przesuwamy tylko kontrolowany czas odbioru; deszcz trwa bez przelaczania.
                g.state.lastGuestAtMs = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - GardenCultivationRules.GuestCooldownMs;
                yield return new WaitForSeconds(5.2f);
                Sprawdz(g.IsRaining && g.visitor.gameObject.activeSelf && zycie.Krolik.gameObject.activeSelf,
                    "Krolik wraca po pelnych dwoch godzinach odbioru podczas trwajacego deszczu");
                // Dalszy scenariusz zachowuje prawdziwy czas pierwszego odbioru.
                g.state.lastGuestAtMs = odebrano;
            }
            g.ToggleWeather();

            // Cała mapa.
            kam.UstawMape(true);
            yield return new WaitForSeconds(0.5f);
            Kadr(cam, "09-mapa");
            Sprawdz(gra.WidoczneIkonyStanu > 0 && gra.IkonaStanu(0), "W widoku Mapa widoczne sa ikony stanu zasadzonych rabat");

            // Gesty korzystaja z tych samych metod co rzeczywisty Input. UI: realny raycast HUD.
            var trafieniaUi = new List<UnityEngine.EventSystems.RaycastResult>();
            Canvas.ForceUpdateCanvases();
            Vector2 punktUi = RectTransformUtility.WorldToScreenPoint(cam, g.waterButton.transform.position);
            var wskaznikUi = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = punktUi };
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(wskaznikUi, trafieniaUi);
            Vector3 pozycjaPrzedUi = cam.transform.position;
            int akcjePrzedUi = gra.WykonaneAkcje;
            int tapySwiata = 0;
            System.Action<Vector2> policzTap = _ => tapySwiata++;
            kam.Dotknieto += policzTap;
            kam.RozpocznijGest(punktUi, trafieniaUi.Count > 0);
            kam.PrzeciagnijGest(punktUi + Vector2.right * 200, 0.02f);
            kam.ZakonczGest(punktUi + Vector2.right * 200, trafieniaUi.Count > 0);
            Stuknij(kam, punktUi, trafieniaUi.Count > 0);
            Sprawdz(trafieniaUi.Count > 0 && cam.transform.position == pozycjaPrzedUi && gra.WykonaneAkcje == akcjePrzedUi && tapySwiata == 0,
                "HUD blokuje gest i dotyk mapy przez rzeczywisty EventSystem");
            kam.UstawOgrod(true);
            Vector2 srodekEkranu = new Vector2(szerokosc * 0.5f, wysokosc * 0.5f);
            kam.RozpocznijGest(srodekEkranu);
            kam.PrzeciagnijGest(srodekEkranu + Vector2.up * 150, 0.05f);
            kam.ZakonczGest(srodekEkranu + Vector2.up * 150);
            Vector3 pozycjaPoGest = cam.transform.position;
            yield return new WaitForSeconds(0.08f);
            Sprawdz(kam.PredkoscBezwladnosci.sqrMagnitude > 0.001f && Vector3.Distance(pozycjaPoGest, cam.transform.position) > 0.001f,
                "Kamera kontynuuje ruch po puszczeniu palca");
            Sprawdz(tapySwiata == 0, "Przeciagniecie nie emituje dotyku swiata");
            kam.UstawOgrod(true);
            Vector3 kotwica = cam.ScreenToWorldPoint(new Vector3(srodekEkranu.x, srodekEkranu.y, 10));
            kam.Szczyp(srodekEkranu - Vector2.right * 100, srodekEkranu + Vector2.right * 100,
                srodekEkranu - Vector2.right * 135, srodekEkranu + Vector2.right * 135);
            Vector3 kotwicaPo = cam.ScreenToWorldPoint(new Vector3(srodekEkranu.x, srodekEkranu.y, 10));
            Sprawdz(Vector3.Distance(kotwica, kotwicaPo) < 0.001f, "Pinch zachowuje punkt swiata pod palcami");
            kotwica = kotwicaPo;
            Vector2 przesuniecieSrodka = new Vector2(35f, 55f);
            kam.Szczyp(srodekEkranu - Vector2.right * 135, srodekEkranu + Vector2.right * 135,
                srodekEkranu + przesuniecieSrodka - Vector2.right * 150, srodekEkranu + przesuniecieSrodka + Vector2.right * 150);
            kotwicaPo = cam.ScreenToWorldPoint(new Vector3(srodekEkranu.x + przesuniecieSrodka.x, srodekEkranu.y + przesuniecieSrodka.y, 10));
            Sprawdz(Vector3.Distance(kotwica, kotwicaPo) < 0.001f && tapySwiata == 0,
                "Pinch z ruchem srodka zachowuje kotwice bez tapu swiata");
            kam.Dotknieto -= policzTap;
            kam.Przesun(Vector2.up * 100000);
            Sprawdz(kam.WychylenieGumki.magnitude > 0.005f && cam.transform.position.y - cam.orthographicSize >= kam.granice.yMin - 0.001f,
                "Gumka na krawedzi nie odslania pustki poza lasem");
            yield return new WaitForSeconds(0.8f);
            Sprawdz(kam.WychylenieGumki.magnitude < 0.01f, "Kamera lagodnie wraca z krawedzi");
            kam.UstawMape(true);
            float oczekiwanyZoom = Mathf.Max(kam.najblizej, Mathf.Min(2.6f, cam.orthographicSize * 0.65f));
            kam.PodwojneStukniecie(m01.obszar.center);
            yield return new WaitForSeconds(0.6f);
            Sprawdz(Mathf.Abs(cam.orthographicSize - oczekiwanyZoom) < 0.01f, "Podwojne stukniecie przybliza miejsce o jeden stopien");
            for (int i = 0; i < 3 && cam.orthographicSize > kam.najblizej + 0.01f; i++)
            {
                kam.PodwojneStukniecie(m01.obszar.center);
                yield return new WaitForSeconds(0.6f);
            }
            Sprawdz(Mathf.Abs(cam.orthographicSize - kam.najblizej) < 0.01f, "Kolejne podwojne stukniecia dochodza do maksymalnego zblizenia");
            Kadr(cam, "14-kamera-zoom");
            kam.UstawOgrod();
            yield return new WaitForSeconds(0.6f);
            Sprawdz(kam.WOgrodzie, "Plynny powrot do kadru Ogrod");
            // Wydajność (Edytor na tym PC, nie telefon): czas klatki bez limitu 60 FPS i statystyki renderu.
            // Odtwarzamy obsade historycznego pomiaru: rabata 0 po ponownym sadzeniu,
            // pozostale piec z autorskiej sceny. Pusty nowy profil nie jest rownowaznym obciazeniem.
            for (int i = 0; i < 6; i++)
            {
                var roslina = g.state.plants[i];
                roslina.planted = true; roslina.species = g.beds[i].rule.id;
                roslina.growth = i == 0 ? 0f : i < 3 ? 1f : 0.68f;
                roslina.moisture = i % 2 == 0 ? 24f : 42f;
                raport.AppendLine($"pomiar rabata {i}: {roslina.species}, wzrost {roslina.growth:F2}, wilgotnosc {roslina.moisture:F0}");
            }
            g.RefreshState();
            yield return new WaitForSeconds(0.6f);
            int sr = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Length;
            int limitFps = Application.targetFrameRate, vsync = QualitySettings.vSyncCount;
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            foreach (bool ogrodKadr in new[] { true, false })
            {
                if (ogrodKadr) kam.UstawOgrod(true); else kam.UstawMape(true);
                var batche = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
                var setpass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
                var draw = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
                for (int i = 0; i < 10; i++) yield return null;
                int klatki = 0; float t0 = Time.realtimeSinceStartup;
                long drawMin = long.MaxValue, drawMax = 0, drawSuma = 0;
                while (klatki < 180)
                {
                    yield return null;
                    long liczbaDraw = draw.LastValue;
                    drawMin = System.Math.Min(drawMin, liczbaDraw); drawMax = System.Math.Max(drawMax, liczbaDraw); drawSuma += liczbaDraw;
                    klatki++;
                }
                float ms = (Time.realtimeSinceStartup - t0) * 1000f / klatki;
                raport.AppendLine($"{(ogrodKadr ? "kadr Ogród" : "kadr Mapa")}: {ms:F2} ms/klatkę bez limitu (Edytor), batche {batche.LastValue}, setPass {setpass.LastValue}, draw calls {draw.LastValue}, SpriteRenderer {sr}");
                raport.AppendLine($"draw calls z tych samych {klatki} klatek: mean {drawSuma / (double)klatki:F2}, min {drawMin}, max {drawMax}");
                // Budzet dotyczy dokladnie tej samej proby 180 klatek i historycznej obsady rabat.
                double limitDraw = (ogrodKadr ? 69d : 121d) * 1.15d;
                float limitMs = (ogrodKadr ? 15.04f : 20.99f) * 1.15f;
                string nazwaKadru = ogrodKadr ? "Ogrod" : "Mapa";
                Sprawdz(drawMin > 0 && drawMax <= limitDraw,
                    $"Budzet {nazwaKadru}: max draw calls {drawMax} <= {limitDraw:F2} (+15%); wszystkie 180 prob ma poprawny licznik");
                Sprawdz(ms > 0f && ms <= limitMs,
                    $"Budzet {nazwaKadru}: {ms:F3} ms/klatke <= {limitMs:F3} ms (+15%)");
                batche.Dispose(); setpass.Dispose(); draw.Dispose();
            }
            Application.targetFrameRate = limitFps;
            QualitySettings.vSyncCount = vsync;
            yield return SprawdzBudzetAktywnychEfektow(gra, g, kam);
            yield return AudytProporcji(gra, g, root, kam, cam);

            // Leśna polana pod zdjęciem (tabliczka 13, Rabaty 13–14). Pary kupowane po kolei tą samą ścieżką
            // co dotyk „Kup” (MapaGra.Kup); stopień 13 i monety ustawione w profilu walidacyjnym.
            var miejsca = new Dictionary<string, MapaMiejsce>();
            foreach (var m in FindObjectsByType<MapaMiejsce>(FindObjectsSortMode.None)) miejsca[m.id] = m;
            foreach (string id in new[] { "m05", "m08", "m09", "m12" })
            {
                miejsca.TryGetValue(id, out var nieczynne);
                int monetyMiejsca = g.state.coins, akcjeMiejsca = gra.WykonaneAkcje;
                if (nieczynne) root.Pokaz(nieczynne);
                Sprawdz(nieczynne && nieczynne.Stan == MapaStan.Wkrotce && nieczynne.Nastepna == null
                    && !root.PrzyciskKupna.gameObject.activeSelf && !gra.Kup(nieczynne, out _)
                    && g.state.coins == monetyMiejsca && gra.WykonaneAkcje == akcjeMiejsca,
                    id + ": Wkrótce bez przycisku Kup i bez pobierania monet");
                root.Pokaz(null);
            }
            miejsca.TryGetValue("m10", out var poleBukietow);
            var liczba7 = poleBukietow && poleBukietow.tabliczka ? poleBukietow.tabliczka.GetComponentInChildren<TextMesh>(true) : null;
            Sprawdz(poleBukietow && poleBukietow.stopien == 7 && poleBukietow.Nastepna != null && poleBukietow.Nastepna.stopien == 7
                && poleBukietow.tabliczka.sprite == poleBukietow.tabliczkaBezLiczby && liczba7 && liczba7.text == "7" && liczba7.gameObject.activeSelf,
                "Rabaty 11–12: bramka 7, własna pusta tabliczka i widoczny napis 7 zamiast rastra 10");
            if (poleBukietow && poleBukietow.tabliczka)
            {
                kam.PokazPunkt(poleBukietow.tabliczka.bounds.center, 1.6f);
                yield return new WaitForSeconds(0.6f);
                var obraz7 = liczba7 ? liczba7.GetComponent<Renderer>() : null;
                Sprawdz(obraz7 && obraz7.enabled && obraz7.bounds.size.y > 0f
                    && obraz7.bounds.size.y < poleBukietow.tabliczka.bounds.size.y,
                    "Cyfra 7 ma rzeczywistą geometrię mniejszą od tabliczki i włączony renderer");
                Kadr(cam, "12a-tabliczka-stopien-7");
            }
            miejsca.TryGetValue("m15", out var oranzeria);
            Sprawdz(oranzeria && oranzeria.Nastepna != null && oranzeria.Nastepna.id == "para-16" && oranzeria.Stan != MapaStan.Wkrotce,
                "Oranżeria zachowuje działającą ofertę Rabat 15–16 bez kupowanych szklarni");
            miejsca.TryGetValue("m13", out var m13);
            Sprawdz(m13 && m13.tabliczka && gra.Rabata(12) && gra.Rabata(13) && !gra.Rabata(12).Aktywna,
                "Leśna polana: tabliczka 13 i Rabaty 13–14 na mapie (" + (m13 ? m13.Etykieta() : "brak") + ")");
            if (m13 && gra.Rabata(12) && gra.Rabata(13))
            {
                kam.PokazPunkt(m13.obszar.center, 2.6f);
                yield return new WaitForSeconds(0.6f);
                root.Pokaz(m13);
                yield return null;
                Kadr(cam, "12-polana-panel");
                root.Pokaz(null);
                g.state.wisdom = Mathf.Max(g.state.wisdom, 1500);
                g.state.coins = Mathf.Max(g.state.coins, 1000);
                root.OdswiezMiejsca();
                // B10.5: pary rabat idą po kolei. Przy 8 rabatach m10 i polana są zamknięte (bez kropki i „Kup”)
                // i wskazują Rabaty 9–10, choć stopień już wystarcza.
                miejsca.TryGetValue("m10", out var m10);
                bool bezKupna = false;
                if (m10) { root.Pokaz(m10); bezKupna = root.PrzyciskKupna && !root.PrzyciskKupna.gameObject.activeSelf; root.Pokaz(null); }
                Sprawdz(m10 && m10.Stan == MapaStan.Zablokowane && m10.Powod == "Najpierw: Rabaty 9–10"
                    && m13.Stan == MapaStan.Zablokowane && m13.Powod == m10.Powod && bezKupna,
                    "Pary po kolei przy 8 rabatach (panel bez „Kup”): " + (m10 ? m10.Etykieta() : "brak m10") + " / " + m13.Etykieta());
                foreach (var id in new[] { "m04", "m10", "m13" })
                {
                    string wynikZakupu = "brak miejsca";
                    if (miejsca.TryGetValue(id, out var m))
                    {
                        Sprawdz(m.Stan == MapaStan.DoKupienia, $"Pary po kolei: {id} do kupienia po poprzedniej parze ({m.Etykieta()})");
                        gra.Kup(m, out wynikZakupu); root.OdswiezMiejsca(); gra.Odblokowano(m);
                    }
                    raport.AppendLine($"zakup {id}: {wynikZakupu}");
                    yield return null;
                }
                var r12 = gra.Rabata(12);
                Sprawdz(g.beds.Length == 14 && r12.Aktywna && gra.Rabata(13).Aktywna && g.beds[12].soil == r12.ziemia && g.beds[13].soil == gra.Rabata(13).ziemia,
                    $"Zakup Rabat 13–14: rabaty {g.beds.Length}, ziemia gry na polanie");
                Sprawdz(m13.Stan == MapaStan.Odblokowane, "Polana po zakupie: " + m13.Etykieta());
                Sprawdz(poleBukietow && poleBukietow.Stan == MapaStan.Odblokowane && liczba7 && !liczba7.gameObject.activeSelf
                    && poleBukietow.tabliczka.sprite == poleBukietow.tabliczkaBezLiczby && poleBukietow.tabliczka.transform.Find("Odblokowane"),
                    "Zakup Rabat 11–12 zastępuje napis 7 odznaką Odblokowane");
                if (poleBukietow && poleBukietow.tabliczka)
                {
                    kam.PokazPunkt(poleBukietow.tabliczka.bounds.center, 1.6f);
                    yield return new WaitForSeconds(0.6f);
                    Kadr(cam, "12b-tabliczka-odblokowana");
                }
                // Kropka (już ukryta) i znak „Odblokowane” z atlasu UI, w świecie tej wielkości co dawne tekstury 48 px.
                var kropkaM13 = m13.transform.Find("Znacznik dostępności");
                var znakM13 = m13.tabliczka.transform.Find("Odblokowane");
                Sprite kropkaSprite = kropkaM13 ? kropkaM13.GetComponent<SpriteRenderer>().sprite : null;
                Sprite znakSprite = znakM13 ? znakM13.GetComponent<SpriteRenderer>().sprite : null;
                Sprawdz(kropkaSprite && znakSprite && gra.Ui("kropka") && gra.Ui("znak_odblokowane")
                    && kropkaSprite.texture == gra.Ui("kropka").texture && znakSprite.texture == gra.Ui("znak_odblokowane").texture
                    && Mathf.Abs(kropkaSprite.bounds.size.x - 0.4f) < 0.001f && Mathf.Abs(znakSprite.bounds.size.x - 0.3f) < 0.001f,
                    "Kropka i znak „Odblokowane” z atlasu UI, 0,4 j. i 0,3 j. jak dawne tekstury 48 px");
                gra.ObsluzDotyk(r12.Srodek);
                yield return null;
                gra.ObsluzDotyk(r12.Srodek);
                yield return null;
                Sprawdz(g.SelectedBed == 12 && g.state.plants[12].planted, "Sadzenie na rabacie 13 (polana)");
                Sprawdz(!g.state.plants[12].gift && g.state.tutorialGift,
                    "Kolejne sadzenie po pierwszym zbiorze nie daje drugiego prezentu (" + g.state.plants[12].species + ")");
                kam.PokazPunkt(m13.obszar.center, 2.6f);
                yield return new WaitForSeconds(1.2f);
                Kadr(cam, "13-polana-kupiona");
            }
            // Prawdziwy zapis i ponowne wczytanie calej mapy na izolowanym profilu testu.
            g.state.coins = Mathf.Max(g.state.coins, 2000);
            root.OdswiezMiejsca();
            miejsca.TryGetValue("m09", out var m09);
            int monetyPrzedBlokada = g.state.coins, akcjePrzedBlokada = gra.WykonaneAkcje;
            Sprawdz(m09 && !gra.Kup(m09, out _) && g.state.coins == monetyPrzedBlokada && gra.WykonaneAkcje == akcjePrzedBlokada,
                "Bezposredni zakup m09 bez calego m05 odrzuca wymagania bez zmiany ekonomii");
            miejsca.TryGetValue("m05", out var m05);
            var oferta05 = m05 && m05.oferty.Length > 0 ? m05.oferty[0] : null;
            Sprawdz(m05 && m05.Stan == MapaStan.Wkrotce && m05.Nastepna == null && !gra.Kup(m05, out _)
                && g.state.coins == monetyPrzedBlokada && gra.WykonaneAkcje == akcjePrzedBlokada,
                "Tunel bez funkcji: Wkrótce i odrzucony zakup bez zmiany monet ani liczby akcji");
            // Dawny zapis mógł kupić tunel. Zachowujemy jego wpis przy wczytaniu, bez nowej płatności.
            if (oferta05 != null)
            {
                var dawneMiejsca = new List<string>(g.state.mapUnlocks ?? System.Array.Empty<string>());
                if (!dawneMiejsca.Contains(oferta05.id)) dawneMiejsca.Add(oferta05.id);
                g.state.mapUnlocks = dawneMiejsca.ToArray();
            }
            g.RefreshState();
            float wiekPrezentu = czasPrezentu >= 0f ? Time.time - czasPrezentu : -1f;
            Sprawdz(wiekPrezentu > 0f && wiekPrezentu < 120f && (g.state.plants[1].growth >= 1f || g.state.plants[1].cycles > 0),
                $"Prezentowa stokrotka dojrzala zywym zegarem w {wiekPrezentu:F0} s od posadzenia (wzrost {g.state.plants[1].growth:F2}; zwykla: 15 min)");
            // Po budżetach klatek: czekanie na kartę prezentu (ok. 2 s) przesuwa NPC, a postać w kadrze ogrodu zmienia
            // liczbę draw calls pomiaru aktywnych efektów (75–83 przy limicie 79 na tym samym kodzie).
            yield return SprawdzRytmDnia(gra, g, cam);
            yield return SprawdzTabliceProsb(gra, g, cam);
            string sciezkaZapisu = g.SaveProfilePath;
            int zachowaneMonety = g.state.coins, zachowaneZbiory = g.state.harvests;
            int zachowaneSprzedaze = g.state.stall != null ? g.state.stall.served : -1, zachowaneZarobki = g.state.stall != null ? g.state.stall.coinsEarned : -1;
            g.enabled = false;
            var repo = new GardenSaveRepository(sciezkaZapisu);
            var zapis = repo.Load();
            Sprawdz(zapis != null && zapis.plants.Length == 14 && zapis.plants[12].planted,
                "Zapis na dysku przed reloadem zawiera 14 rabat i posadzona polane");
            if (zapis == null || zapis.plants.Length != 14 || !zapis.plants[12].planted) { Koniec(); yield break; }
            double teraz = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            zapis.clock.lastSimAtMs = zapis.clock.lastSeenAtMs = teraz - 120000;
            zapis.weatherHistory = new GardenWeatherHistory();
            zapis.plants[12].growth = 0.2f;
            zapis.plants[12].moisture = 80f;
            zapis.plants[12].plantedAtMs = teraz - 120000;
            repo.Write(zapis);
            var oczekiwany = JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(zapis));
            var staryOgrod = g;
            cam.targetTexture = null;
            DontDestroyOnLoad(gameObject);
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(MapaRoot.ScenaMapy);
            limit = Time.realtimeSinceStartup + 40f;
            while ((!MapaGra.Instancja || !MapaGra.Instancja.Gotowa) && Time.realtimeSinceStartup < limit) yield return null;
            gra = MapaGra.Instancja;
            Sprawdz(gra && gra.Gotowa, "Mapa ponownie uruchamia silnik z zapisu");
            if (gra && gra.Gotowa)
            {
                g = gra.Ogrod;
                Sprawdz(!staryOgrod && !ReferenceEquals(g, staryOgrod) && g.LoadedProfile && g.SaveProfilePath == sciezkaZapisu,
                    "Reload tworzy nowy NativeGarden z tego samego profilu, zamiast uzyc starej instancji");
                kam = FindAnyObjectByType<MapaKamera>(); cam = kam.GetComponent<Camera>();
                cam.targetTexture = ekran;
                foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                    c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f;
                    c.sortingOrder = 32000 + Mathf.Clamp(c.sortingOrder, 0, 700);
                }
                Sprawdz(g.beds.Length == 14 && gra.Rabata(12).Aktywna && gra.Rabata(13).Aktywna && g.state.plants[12].planted,
                    "Reload zachowuje zakup Rabat 13-14 i rosliny na polanie");
                Sprawdz(oferta05 != null && gra.Kupione(oferta05) && g.state.coins == zachowaneMonety,
                    "Reload zachowuje mapUnlocks oraz monety");
                Sprawdz(g.state.stall != null && g.state.stall.firstSale && g.state.stall.served == zachowaneSprzedaze && zachowaneSprzedaze >= 1
                    && g.state.stall.coinsEarned == zachowaneZarobki && gra.PierwszaSprzedaz,
                    $"Reload zachowuje stragan: pierwsza sprzedaz zaliczona, {zachowaneSprzedaze} obsluzonych, {zachowaneZarobki} monet ze straganu");
                Sprawdz(g.state.plants[12].growth > 0.2f && g.state.harvests == zachowaneZbiory,
                    "Dwie minuty offline zwiekszaja wzrost bez automatycznego zbioru");
                GardenCultivationClock.Advance(oczekiwany, g.RuleForSpecies, g.state.clock.lastSimAtMs);
                bool zgodnyProfil = g.state.plants.Length == oczekiwany.plants.Length
                    && string.Join("|", g.state.mapUnlocks) == string.Join("|", oczekiwany.mapUnlocks);
                for (int i = 0; i < Mathf.Min(g.state.plants.Length, oczekiwany.plants.Length); i++)
                {
                    var obecna = g.state.plants[i]; var przedReloadem = oczekiwany.plants[i];
                    zgodnyProfil &= obecna.planted == przedReloadem.planted && obecna.species == przedReloadem.species
                        && obecna.cycleId == przedReloadem.cycleId && obecna.watered == przedReloadem.watered
                        && Mathf.Abs(obecna.growth - przedReloadem.growth) < 0.000001f
                        && Mathf.Abs(obecna.moisture - przedReloadem.moisture) < 0.0001f;
                }
                Sprawdz(zgodnyProfil, "Reload zachowuje wszystkie 14 rabat, cykle i mapUnlocks oraz stosuje ten sam zegar offline");
                raport.AppendLine($"offline: {teraz - zapis.clock.lastSimAtMs:F0} ms, wzrost polany {zapis.plants[12].growth:F6} -> {g.state.plants[12].growth:F6}, wilgotnosc {g.state.plants[12].moisture:F4}");
                kam.PokazPunkt(gra.Rabata(12).Srodek, 2.6f);
                yield return new WaitForSeconds(0.6f);
                Kadr(cam, "15-polana-po-wczytaniu");
                kam.UstawOgrod(true);
            }
            if (gra && gra.Gotowa) yield return NagrajFilmy(gra, kam, cam);
            Koniec();
        }

        static void Stuknij(MapaKamera kamera, Vector2 punkt, bool nadUi = false)
        {
            kamera.RozpocznijGest(punkt, nadUi);
            kamera.ZakonczGest(punkt, nadUi);
        }

        IEnumerator SprawdzNoweEfekty(MapaGra gra, Camera cam)
        {
            var wiatr = gra.GetComponent<MapaWiatr>();
            var zycie = gra.GetComponent<MapaZycie>();
            var kam = cam.GetComponent<MapaKamera>();
            Sprawdz(wiatr && wiatr.LiczbaSzklanychBudowli == 3 && wiatr.LiczbaGornychAnimacji == 11,
                "Mapa ma trzy szklane budowle oraz wiatr dziesieciu tabliczek i pola");
            if (!wiatr || !zycie) yield break;
            var staryWiatr = Shader.GetGlobalVector("_MapaCzasQA");
            var stareEfekty = Shader.GetGlobalVector("_MapaEfektyCzasQA");
            float staryCzasSzkla = Shader.GetGlobalFloat("_MapaSzkloCzas");
            float stareChmury = wiatr.silaChmur;
            try
            {
                wiatr.UstawChmury(0f);
                Shader.SetGlobalVector("_MapaCzasQA", new Vector4(1, 10, 0, 0));
                for (int i = 0; i < 3; i++)
                {
                    var material = wiatr.MaterialSzkla(i); var obraz = wiatr.ObrazSzkla(i);
                    Sprawdz(material && obraz && material != wiatr.material && material.shader == wiatr.material.shader,
                        "Osobny cache materialu szyby " + i);
                    if (!material || !obraz) continue;
                    Vector4 r = material.GetVector("_MapaSzkloRect"), o = material.GetVector("_MapaSzkloOkno"), c = material.GetVector("_MapaSzkloCykl");
                    Sprawdz(r.x >= 0f && r.y >= 0f && r.z > 0f && r.w > 0f && r.x + 1f / r.z <= 1.00001f && r.y + 1f / r.w <= 1.00001f
                        && o.z > 0f && o.w > 0f && o.x - 1f / o.z > 0f && o.x + 1f / o.z < 1f && o.y - 1f / o.w > 0f && o.y + 1f / o.w < 1f
                        && Mathf.Abs(c.x - (14f + i * 2f)) < 0.001f && Mathf.Abs(c.z - 0.85f) < 0.001f,
                        "Maska szyby " + i + " miesci sie we wlasnym sprite i ma rozny cykl blysku");
                    kam.PokazPunkt(obraz.bounds.center, 1.2f);
                    yield return new WaitForSeconds(0.6f);
                    Shader.SetGlobalVector("_MapaEfektyCzasQA", new Vector4(1, 10, 0, 0));
                    var przed = Piksele(cam);
                    Sprawdz(obraz.sharedMaterial == wiatr.material && wiatr.LiczbaAktywnychWariantowSzkla == 0,
                        "Szyba " + i + ": poza blyskiem rzeczywisty render przywraca wspolny material i zero wariantow");
                    float szczyt = (14f + i * 2f) * 0.5f - i * 4.1f;
                    Shader.SetGlobalVector("_MapaEfektyCzasQA", new Vector4(1, szczyt, 0, 0));
                    float roznica = Zmiana(przed, Piksele(cam), 0, szerokosc, 0, wysokosc);
                    Sprawdz(obraz.sharedMaterial == material && wiatr.LiczbaAktywnychWariantowSzkla == 1,
                        "Szyba " + i + ": w szczycie render wybiera tylko jeden wariant materialu");
                    Sprawdz(roznica > 0f, $"Szyba {i}: prawdziwy render blysku zmienia piksele przy stalym wietrze ({roznica * 100f:F4}%)");
                    Kadr(cam, "01e-blysk-szyby-" + i);
                    Shader.SetGlobalVector("_MapaEfektyCzasQA", new Vector4(1, 10, 0, 0));
                    Piksele(cam);
                    Sprawdz(obraz.sharedMaterial == wiatr.material && wiatr.LiczbaAktywnychWariantowSzkla == 0,
                        "Szyba " + i + ": po blysku render ponownie laczy material i zeruje warianty");
                }
                kam.UstawMape(true);
                wiatr.UstawChmury(1f);
                Sprawdz(wiatr.silaChmur == 0.08f && Shader.GetGlobalFloat("_MapaChmurySila") == 0.08f, "Cienie chmur maja limit sily 0.08");
                wiatr.UstawChmury(stareChmury);
                Shader.SetGlobalVector("_MapaEfektyCzasQA", new Vector4(1, 0, 0, 0));
                var a = Piksele(cam);
                Shader.SetGlobalVector("_MapaEfektyCzasQA", new Vector4(1, 80, 0, 0));
                var b = Piksele(cam);
                long suma = 0;
                for (int i = 0; i < a.Length; i += 16) suma += Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b);
                Sprawdz(suma > 0, "Cienie chmur przesuwaja sie na rzeczywistym renderze calej mapy");
            }
            finally
            {
                wiatr.UstawChmury(stareChmury);
                Shader.SetGlobalVector("_MapaCzasQA", staryWiatr);
                Shader.SetGlobalVector("_MapaEfektyCzasQA", stareEfekty);
                Shader.SetGlobalFloat("_MapaSzkloCzas", staryCzasSzkla);
            }
            Sprawdz(zycie.Ryba && zycie.PtakNaPlocie, "Ryba i ptak na plocie maja sprite w stalej puli");
            if (!zycie.Ryba || !zycie.PtakNaPlocie) yield break;
            float limit = Time.realtimeSinceStartup + 5f;
            while ((zycie.RybaWidoczna || !zycie.PtakSiedzi) && Time.realtimeSinceStartup < limit) yield return null;
            var ryba = zycie.Ryba; var ptak = zycie.PtakNaPlocie;
            var zerdz = ptak.transform.position;
            int pojawienia = zycie.LiczbaPojawienRyby, przeplyniecia = zycie.LiczbaPrzeplyniecRyby, przeloty = zycie.LiczbaPrzelotowPtaka;
            kam.PokazPunkt(new Vector2(3.85f, -4.1f), 1.2f);
            yield return new WaitForSeconds(0.6f);
            zycie.PokazRybe(); zycie.PokazRybe(); zycie.PrzestraszPtaka();
            float podmuchPrzed = wiatr.PodmuchDymu;
            yield return new WaitForSeconds(0.4f);
            Sprawdz(zycie.RybaWidoczna && ryba.color.a > 0f && zycie.LiczbaPojawienRyby == pojawienia + 1,
                "Powtorne wywolanie ryby nie tworzy drugiego przeplyniecia ani obiektu");
            Sprawdz(!zycie.PtakSiedzi && Vector3.Distance(zerdz, ptak.transform.position) > 0.01f && zycie.LiczbaPrzelotowPtaka == przeloty + 1,
                "Ptak odlatuje od zerdzi po dotyku");
            Sprawdz(Mathf.Abs(wiatr.PodmuchDymu - podmuchPrzed) > 0.00001f && wiatr.PodmuchDymu > 0f && wiatr.PodmuchDymu < 0.08f,
                "Dym korzysta ze zmiennego lagodnego podmuchu wiatru");
            Kadr(cam, "01f-ryba-w-stawie");
            yield return new WaitForSeconds(2.6f);
            Sprawdz(!zycie.RybaWidoczna && zycie.LiczbaPrzeplyniecRyby == przeplyniecia + 1 && ReferenceEquals(zycie.Ryba, ryba),
                "Ryba po 2.8 s wraca do tej samej puli");
            yield return new WaitForSeconds(1.4f);
            Sprawdz(zycie.PtakSiedzi && ReferenceEquals(zycie.PtakNaPlocie, ptak) && Vector3.Distance(zerdz, ptak.transform.position) < 0.00001f,
                "Ptak wraca dokladnie na swoja zerdz po odlocie");
            zycie.PokazRybe();
            Vector3 poczatekRyby = ryba.transform.position;
            Sprawdz(zycie.RybaWidoczna && ryba.color.a == 0f && poczatekRyby.x >= 3.79f && poczatekRyby.x <= 3.88f
                && poczatekRyby.y >= -4.29f && poczatekRyby.y <= -4.07f,
                "Pierwsza klatka aktywnej ryby ma od razu pozycje w stawie i zerowa alfe, bez bialego blysku w punkcie 0,0");
            zycie.PrzestraszPtaka(); zycie.enabled = false;
            Sprawdz(!ryba.gameObject.activeSelf && !ptak.gameObject.activeSelf, "OnDisable ukrywa rybe i ptaka z pul");
            zycie.enabled = true;
            Sprawdz(!zycie.RybaWidoczna && zycie.PtakSiedzi && ptak.gameObject.activeSelf, "OnEnable przywraca ptaka na zerdzi bez pozornego przeplyniecia ryby");
            kam.UstawOgrod(true);
        }

        IEnumerator SprawdzPodswietlenie(MapaGra gra)
        {
            var dotyk = gra.GetComponent<MapaDotyk>();
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var konstrukcjaW = typeof(MapaDotyk).GetMethod("TrafionaKonstrukcja", flags);
            var roslinaW = typeof(MapaDotyk).GetMethod("Trafiony", flags);
            var postacie = FindObjectsByType<MapaNpc>(FindObjectsSortMode.None);
            var cele = new List<MapaObiekt>(); var punkty = new List<Vector2>();
            foreach (var o in FindObjectsByType<MapaObiekt>(FindObjectsSortMode.None))
            {
                if (!o.obraz || !(o.typ == "dom" || o.typ == "szopa" || o.typ == "stodola")) continue;
                Vector2 p = o.obraz.bounds.center;
                bool npc = false; foreach (var n in postacie) npc |= n.Zawiera(p);
                if (npc || roslinaW.Invoke(dotyk, new object[] { p }) != null || !ReferenceEquals(konstrukcjaW.Invoke(dotyk, new object[] { p }), o)) continue;
                cele.Add(o); punkty.Add(p);
                if (cele.Count == 2) break;
            }
            Sprawdz(cele.Count == 2, "Dwie konstrukcje sa dostepne dla rzeczywistego dotyku");
            if (cele.Count != 2) yield break;
            var m0 = cele[0].obraz.sharedMaterial; var m1 = cele[1].obraz.sharedMaterial;
            dotyk.Obsluz(punkty[0]); var blask = cele[0].obraz.sharedMaterial;
            Sprawdz(dotyk.PodswietlonyObiekt == cele[0].id && dotyk.SilaPodswietlenia > 0f && blask != m0,
                "Dotyk konstrukcji rozpoczyna cieply puls materialu");
            dotyk.Obsluz(punkty[1]);
            Sprawdz(cele[0].obraz.sharedMaterial == m0 && cele[1].obraz.sharedMaterial == blask && dotyk.PodswietlonyObiekt == cele[1].id,
                "Kolejny dotyk przywraca pierwszy material i wykorzystuje ten sam material pulsu");
            dotyk.enabled = false;
            Sprawdz(cele[1].obraz.sharedMaterial == m1 && dotyk.PodswietlonyObiekt == null && dotyk.SilaPodswietlenia == 0f,
                "OnDisable przywraca material konstrukcji i zeruje podswietlenie");
            dotyk.enabled = true; dotyk.Obsluz(punkty[0]);
            yield return new WaitForSeconds(0.7f);
            Sprawdz(cele[0].obraz.sharedMaterial == m0 && dotyk.PodswietlonyObiekt == null && dotyk.SilaPodswietlenia == 0f,
                "Puls konstrukcji konczy sie powrotem do wspolnego materialu");
        }

        IEnumerator SprawdzAudioIHaptyke(MapaGra gra, MapaRoot root, Camera cam)
        {
            var audio = gra.Dzwieki; var g = gra.Ogrod;
            Sprawdz(audio && audio.voices != null && audio.voices.Length == 4, "Audio korzysta z czterech istniejacych glosow");
            if (!audio) yield break;
            foreach (var clip in new[] { audio.plantClip, audio.harvestClip, audio.unlockClip })
            {
                bool pcmOk = GardenAudioSignal.ShortEffect(clip, out string pcmEvidence);
                Sprawdz(pcmOk, "Pełny sygnał nowych SFX: " + pcmEvidence);
            }
            yield return SprawdzTloDzwiekowe(audio, g);
            bool dzwiekPrzed = audio.SoundEnabled, haptykaPrzed = audio.HapticsEnabled;
            int monetyPrzed = g.state.coins;
            try
            {
                foreach (var material in new[] { GardenAudioMaterial.Wood, GardenAudioMaterial.Foliage, GardenAudioMaterial.Water })
                {
                    audio.SetSoundEnabled(false); audio.SetSoundEnabled(true);
                    int efekty = audio.PlayedEffects;
                    audio.TouchMaterial(material);
                    for (int i = 0; i < 10; i++) audio.TouchMaterial(material);
                    string nazwa = material == GardenAudioMaterial.Wood ? "touch-wood" : material == GardenAudioMaterial.Foliage ? "touch-foliage" : "touch-water";
                    float pitch = material == GardenAudioMaterial.Wood ? 0.78f : material == GardenAudioMaterial.Foliage ? 1.35f : 1.08f;
                    AudioClip clip = material == GardenAudioMaterial.Wood ? audio.plantClip : material == GardenAudioMaterial.Foliage ? audio.harvestClip : audio.waterClip;
                    bool skonfigurowano = false;
                    foreach (var v in audio.voices) skonfigurowano |= v && v.clip == clip && Mathf.Abs(v.pitch - pitch) < 0.001f;
                    Sprawdz(audio.PlayedEffects == efekty + 1 && audio.LastEffect == nazwa && skonfigurowano,
                        "Material " + material + ": istniejacy clip i pitch, jeden dzwiek mimo szybkich tapow (bez deklaracji odsluchu)");
                }
                audio.SetSoundEnabled(false); audio.SetHapticsEnabled(true);
                yield return new WaitForSeconds(0.1f);
                int played = audio.PlayedEffects, requests = audio.HapticRequests;
                audio.TouchMaterial(GardenAudioMaterial.Wood);
                for (int i = 0; i < 10; i++) audio.ConfirmAction();
                Sprawdz(audio.PlayedEffects == played && audio.HapticRequests == requests + 1 && audio.LastHapticDurationMs == 12,
                    "Mute blokuje audio, a guard przyjmuje jeden niezalezny impuls haptyczny");
                audio.SetHapticsEnabled(false); audio.SetSoundEnabled(true);
                yield return new WaitForSeconds(0.1f);
                played = audio.PlayedEffects; requests = audio.HapticRequests;
                audio.TouchMaterial(GardenAudioMaterial.Water); audio.ConfirmAction();
                Sprawdz(audio.PlayedEffects == played + 1 && audio.HapticRequests == requests,
                    "Wylaczenie haptyki nie blokuje dzwieku materialu");

                g.ShowTab(0);
                yield return new WaitForSeconds(0.3f);
                var przycisk = root.PrzyciskHaptyki;
                Sprawdz(przycisk && przycisk.isActiveAndEnabled && przycisk.gameObject.activeInHierarchy,
                    "Przelacznik Wibracje jest widoczny w otwartym sklepie");
                if (przycisk)
                {
                    Canvas.ForceUpdateCanvases();
                    var canvas = przycisk.GetComponentInParent<Canvas>();
                    Vector2 punkt = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, przycisk.transform.position);
                    var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) {
                        position = punkt, button = UnityEngine.EventSystems.PointerEventData.InputButton.Left };
                    var hits = new List<UnityEngine.EventSystems.RaycastResult>();
                    UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer, hits);
                    bool trafiony = hits.Count > 0 && hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>() == przycisk;
                    Sprawdz(trafiony && punkt.x > 0 && punkt.x < szerokosc && punkt.y > 0 && punkt.y < wysokosc,
                        "Rzeczywisty raycast sklepu trafia widoczny przycisk Wibracje");
                    bool przed = audio.HapticsEnabled;
                    UnityEngine.EventSystems.ExecuteEvents.Execute(przycisk.gameObject, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                    Sprawdz(audio.HapticsEnabled != przed && audio.SoundEnabled,
                        "Prawdziwy klik Wibracje zmienia tylko preferencje haptyki");
                    Kadr(cam, "10b-ustawienia-dzwiek-wibracje");
                }
                g.CloseSheet();
                audio.SetSoundEnabled(false); audio.SetSoundEnabled(true); audio.SetHapticsEnabled(true);
                yield return SprawdzUstawienia(gra, cam, audio);
                g.SelectBed(0);
                var rule = g.beds[0].rule;
                g.state.plants[0].moisture = Mathf.Min(100f, rule.moistureMax + 5f);
                g.RefreshBedVisual(0);
                yield return new WaitForSeconds(0.2f);
                requests = audio.HapticRequests; played = audio.PlayedEffects;
                int akcjePrzed = g.CompletedActions;
                int podlaniaPrzed = g.state.plants[0].watered;
                g.waterButton.onClick.Invoke();
                for (int i = 0; i < 10; i++) g.waterButton.onClick.Invoke();
                for (int i = 0; i < 10; i++) g.DrainSelected();
                Sprawdz(g.state.plants[0].moisture <= rule.moistureMax && g.CompletedActions == akcjePrzed + 1
                    && !g.IsWorking && g.state.plants[0].watered == podlaniaPrzed && audio.PlayedEffects == played + 1
                    && audio.LastEffect == "drain" && audio.HapticRequests == requests + 1,
                    "Seria rzeczywistych klikniec HUD odprowadza wode raz, nie podlewa automatycznie i emituje jeden Drained/impuls");
                Sprawdz(g.state.coins == monetyPrzed && !audio.HapticsSupported && audio.PerformedHaptics == 0,
                    "Ustawienia i prezentacja audio/haptyki nie zmieniaja monet; Editor nie deklaruje fizycznych wibracji");
            }
            finally
            {
                g.CloseSheet();
                audio.SetSoundEnabled(dzwiekPrzed); audio.SetHapticsEnabled(haptykaPrzed);
            }
        }

        IEnumerator NagrajFilmy(MapaGra gra, MapaKamera kam, Camera cam)
        {
            var argumenty = System.Environment.GetCommandLineArgs();
            string katalogFilmu = null;
            for (int i = 0; i + 1 < argumenty.Length; i++) if (argumenty[i] == "-mapaFilmDir") katalogFilmu = argumenty[i + 1];
            if (string.IsNullOrWhiteSpace(katalogFilmu)) yield break;
            Sprawdz(SystemInfo.supportsAsyncGPUReadback, "Capture wymaga AsyncGPUReadback, bez synchronicznego fallbacku");
            if (!SystemInfo.supportsAsyncGPUReadback) yield break;
            // Jeden bufor 867.6 MiB RGBA32, ponownie uzywany dla wszystkich czterech klipow.
            // Kodowanie PNG odbywa sie dopiero po zarejestrowaniu 90 klatek.
            buforFilmu = new byte[90][];
            for (int i = 0; i < buforFilmu.Length; i++) buforFilmu[i] = new byte[szerokosc * wysokosc * 4];
            try
            {
                string projekt = Path.GetDirectoryName(Application.dataPath);
                var startGit = new System.Diagnostics.ProcessStartInfo("git", "rev-parse HEAD") {
                    WorkingDirectory = projekt, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
                using (var proces = System.Diagnostics.Process.Start(startGit))
                {
                    commitFilmu = proces.StandardOutput.ReadToEnd().Trim();
                    proces.WaitForExit();
                    if (proces.ExitCode != 0) throw new System.InvalidOperationException("Nie mozna odczytac HEAD filmu.");
                }
                startGit.Arguments = "status --porcelain --untracked-files=no";
                using (var proces = System.Diagnostics.Process.Start(startGit))
                {
                    dirtyFilmu = !string.IsNullOrWhiteSpace(proces.StandardOutput.ReadToEnd());
                    proces.WaitForExit();
                }
                using (var sha = System.Security.Cryptography.SHA256.Create())
                using (var plik = File.OpenRead(Path.Combine(projekt, "Assets/Scenes/Mapa/MapaOgrodu.unity")))
                    shaScenyFilmu = System.BitConverter.ToString(sha.ComputeHash(plik)).Replace("-", "").ToLowerInvariant();
                var g = gra.Ogrod;
                var root = FindAnyObjectByType<MapaRoot>();
                g.CloseSheet(); root.Pokaz(null);
                if (maPunktKepyFilmu)
                {
                    kam.PokazPunkt(punktKepyFilmu, 1.2f);
                    yield return new WaitForSeconds(0.6f);
                    yield return Nagraj(cam, katalogFilmu, "01-kepy-wiatr", new[] { "0-11: spokojny wiatr", "12: dotyk calej kepy " + idKepyFilmu, "13-89: reakcja i powrot" },
                        klatka =>
                        {
                            if (klatka != 12) return;
                            bool trafiono = gra.ObsluzDotyk(punktKepyFilmu);
                            Sprawdz(trafiono && gra.GetComponent<MapaDotyk>().OstatniaDotknietaKepa == idKepyFilmu,
                                "Film dotyka tej samej rzeczywistej kepy po reloadzie: " + idKepyFilmu);
                        });
                }
                else Sprawdz(false, "Film kepy ma punkt rzeczywistego dotyku z walidacji");

                MapaNpc npc = null;
                foreach (var n in FindObjectsByType<MapaNpc>(FindObjectsSortMode.None)) if (n.Postac && n.MaRuchNog) { npc = n; break; }
                Sprawdz(npc, "Film nog ma postac z rzeczywistym rigiem");
                if (npc)
                {
                    float limit = Time.realtimeSinceStartup + 9f;
                    while (!npc.Idzie && Time.realtimeSinceStartup < limit) yield return null;
                    Sprawdz(npc.Idzie, "Film nog zaczyna sie podczas autonomicznego chodu");
                    kam.PokazPunkt(npc.PozycjaPodstawy + Vector2.up * npc.wysokosc * 0.5f, kam.najblizej);
                    yield return new WaitForSeconds(0.6f);
                    yield return Nagraj(cam, katalogFilmu, "02-npc-nogi-powitanie", new[] { "0-54: autonomiczny chod", "55: powitanie w prawo", "56-89: zatrzymanie nog i zwrot" },
                        klatka => { if (klatka == 55) npc.Przywitaj(npc.PozycjaPodstawy + Vector2.right); });
                }

                var rabata = gra.Rabata(0);
                g.state.plants[0].planted = false; g.state.plants[0].growth = 0f;
                g.state.coins = Mathf.Max(g.state.coins, 4000);
                g.RefreshState();
                kam.PokazPunkt(rabata.Srodek, 1.2f);
                yield return new WaitForSeconds(0.6f);
                int popyPrzed = rabata.LiczbaPopowRoslin;
                yield return Nagraj(cam, katalogFilmu, "03-sadzenie-pop", new[] { "0-11: pusta rabata", "12: dwa tapy kamery - wybor i sadzenie", "13-89: pop, uspokojenie i wiatr roslin" },
                    klatka =>
                    {
                        if (klatka != 12) return;
                        Vector2 punkt = cam.WorldToScreenPoint(rabata.Srodek);
                        Stuknij(kam, punkt); Stuknij(kam, punkt);
                    });
                Sprawdz(g.state.plants[0].planted && rabata.LiczbaPopowRoslin == popyPrzed + 1,
                    "Film sadzenia zawiera jedna realna akcje i jeden pop rabaty");

                MapaMiejsce miejsce = null;
                // Realna działająca oferta: Rabaty 15–16 w m15, przy kupionych 14 rabatach.
                // Budynki/parcelę pokazujemy jako Wkrótce, więc film nie kupuje już pustej obietnicy m08.
                g.state.wisdom = Mathf.Max(g.state.wisdom, 2070);
                g.state.coins = Mathf.Max(g.state.coins, 1000);
                g.RefreshState();
                foreach (var m in FindObjectsByType<MapaMiejsce>(FindObjectsSortMode.None)) if (m.id == "m15") miejsce = m;
                root.OdswiezMiejsca();
                var przyciskKup = root.PrzyciskKupna;
                bool platnaOferta = miejsce && miejsce.Stan == MapaStan.DoKupienia && miejsce.Nastepna != null
                    && miejsce.Nastepna.monety > 0 && przyciskKup;
                Sprawdz(platnaOferta, "Film panelu ma dostępną prawdziwą ofertę Rabat 15–16 i przycisk Kup");
                if (platnaOferta)
                {
                    int monetyPrzed = g.state.coins, koszt = miejsce.Nastepna.monety;
                    int akcjePrzed = gra.WykonaneAkcje;
                    kam.PokazPunkt(miejsce.obszar.center, 2.6f);
                    yield return new WaitForSeconds(0.6f);
                    // CPU world bounds nie uwzgledniaja deformacji shadera; kamera ich nie zmienia.
                    // Pobierz baze po uspokojeniu poprzednich animacji, przed zakupem.
                    Bounds tabliczkaPrzedZakupem = miejsce.tabliczka.bounds;
                    yield return Nagraj(cam, katalogFilmu, "04-panel-zakup", new[] { "0-9: mapa bez panelu", "10: wejście panelu m15, Rabaty 15–16", "36: rzeczywisty przycisk Kup, cena " + koszt + ", lot 6 monet", "75: wyjscie panelu", "76-89: koniec animacji" },
                        klatka =>
                        {
                            if (klatka == 10) root.Pokaz(miejsce);
                            else if (klatka == 36)
                            {
                                przyciskKup.onClick.Invoke();
                                Sprawdz(root.AktywneMonetyZakupu == 6 && root.OstatniaPrezentowanaCena == koszt
                                    && g.state.coins == monetyPrzed - koszt && gra.WykonaneAkcje == akcjePrzed + 1,
                                    "Film platnego zakupu: jeden rzeczywisty zakup, jedna oplata i 6 aktywnych monet prezentacyjnych");
                                Sprawdz(g.beds.Length == 16 && miejsce.Stan == MapaStan.Wkrotce && miejsce.Nastepna == null
                                    && !przyciskKup.gameObject.activeSelf,
                                    "Zakup pary działa; sama oranżeria zostaje Wkrótce bez kolejnego Kup");
                            }
                            else if (klatka == 75) root.Pokaz(null);
                        });
                    Sprawdz(g.state.coins == monetyPrzed - koszt && root.AktywneMonetyZakupu == 0,
                        "Film panelu kupuje rzeczywista platna oferte, a monety wracaja do puli bez drugiej oplaty lub nagrody");
                    var tabliczkaPoZakupie = miejsce.tabliczka.bounds;
                    Sprawdz((tabliczkaPoZakupie.center - tabliczkaPrzedZakupem.center).sqrMagnitude < 0.00000001f
                        && (tabliczkaPoZakupie.size - tabliczkaPrzedZakupem.size).sqrMagnitude < 0.00000001f,
                        "Po animacji zakupu m15 tabliczka zachowuje world bounds oryginału");
                }
                root.Pokaz(null); kam.UstawOgrod(true);
            }
            finally { buforFilmu = null; }
        }

        IEnumerator Nagraj(Camera cam, string katalogBazowy, string nazwa, string[] akcje, System.Action<int> krok)
        {
            string dir = Path.Combine(katalogBazowy, nazwa);
            Directory.CreateDirectory(dir);
            if (Directory.GetFiles(dir, "frame_*.png").Length != 0)
            {
                Sprawdz(false, "Katalog filmu musi byc pusty: " + dir);
                yield break;
            }
            var dane = new FilmDane { klip = nazwa, editor = Application.unityVersion, czasUtc = System.DateTime.UtcNow.ToString("O"),
                szerokosc = szerokosc, wysokosc = wysokosc, akcje = akcje, commit = commitFilmu,
                scenaSha256 = shaScenyFilmu, niecommitowaneZmiany = dirtyFilmu,
                supportsAsyncGPUReadback = SystemInfo.supportsAsyncGPUReadback, graphicsUVStartsAtTop = SystemInfo.graphicsUVStartsAtTop };
            float startReal = Time.realtimeSinceStartup, startGry = Time.time;
            try
            {
                poprzednieCaptureFps = Time.captureFramerate;
                poprzedniLimitFilmu = Application.targetFrameRate;
                poprzedniVsyncFilmu = QualitySettings.vSyncCount;
                poprzedniCzasShadera = Shader.GetGlobalVector("_MapaCzasQA");
                poprzedniCzasEfektowShadera = Shader.GetGlobalVector("_MapaEfektyCzasQA");
                poprzedniCzasSzkla = Shader.GetGlobalFloat("_MapaSzkloCzas");
                zmienionoCzasFilmu = true;
                Time.captureFramerate = 30;
                Application.targetFrameRate = -1;
                QualitySettings.vSyncCount = 0;
                Shader.SetGlobalVector("_MapaCzasQA", Vector4.zero);
                Shader.SetGlobalVector("_MapaEfektyCzasQA", Vector4.zero);
                kameraFilmu = cam; akcjaFilmu = krok; film = dane;
                odczytyFilmu = new OdczytyFilmu(dane, buforFilmu);
                rozgrzewkaFilmu = dane.rozgrzewka;
                ostatniaKlatkaCallbacku = przygotowanaKlatkaFilmu = -1;
                ostatniCallbackFilmu = Time.realtimeSinceStartup;
                terminFilmu = CzasPacera() + 1d / 30d;
                Camera.onPostRender += ZapiszRenderFilmu;
                sluchaRenderuFilmu = true;
                filmuje = true;
                while (filmuje && (rozgrzewkaFilmu > 0 || dane.klatki < 90))
                {
                    if (dane.bledyReadbacku > 0) { filmuje = false; break; }
                    if (Time.realtimeSinceStartup - ostatniCallbackFilmu > 5f)
                    {
                        dane.blad = "Brak Camera.onPostRender kamery filmu przez 5 s; bez zastepczego renderowania.";
                        filmuje = false;
                        break;
                    }
                    yield return null;
                }
                filmuje = false;
                OdlaczRenderFilmu();
                float limitOdczytow = Time.realtimeSinceStartup + 10f;
                while (dane.pendingReadbacki > 0 && Time.realtimeSinceStartup < limitOdczytow) yield return null;
                if (dane.pendingReadbacki > 0)
                {
                    dane.blad = "GPU nie zakonczyl readbackow przez 10 s; awaryjne oczekiwanie przed zwolnieniem zasobow.";
                    DokonczOdczyty(odczytyFilmu);
                }
                float kodowanieStart = Time.realtimeSinceStartup;
                teksturaFilmu = new Texture2D(szerokosc, wysokosc, TextureFormat.RGBA32, false);
                // Nie zapisujemy dawnych danych bufora w miejscu nieudanego odczytu GPU.
                int doZapisu = dane.bledyReadbacku == 0 && dane.gotoweKlatki == dane.klatki ? dane.klatki : 0;
                for (int i = 0; i < doZapisu; i++)
                {
                    teksturaFilmu.LoadRawTextureData(buforFilmu[i]);
                    File.WriteAllBytes(Path.Combine(dir, "frame_" + i.ToString("D4") + ".png"), teksturaFilmu.EncodeToPNG());
                }
                dane.czasKodowaniaPng = Time.realtimeSinceStartup - kodowanieStart;
            }
            finally
            {
                dane.czasRzeczywisty = Time.realtimeSinceStartup - startReal;
                dane.czasGry = Time.time - startGry;
                dane.unscaledDeltaMean = dane.liczbaProbekDelta > 0 ? dane.unscaledDeltaSuma / dane.liczbaProbekDelta : 0d;
                dane.tempoZgodne = dane.liczbaProbekDelta == 90 && System.Math.Abs(dane.unscaledDeltaMean - 1d / 30d) <= 0.002d
                    && dane.unscaledDeltaMin >= 1f / 30f - 0.006f && dane.unscaledDeltaMax <= 1f / 30f + 0.006f;
                dane.ocenaTempa = dane.tempoZgodne ? "30 fps w tolerancji: mean +/-2 ms, kazda klatka +/-6 ms"
                    : "ODCHYLENIE tempa: rzeczywiste unscaledDelta poza tolerancja; film wymaga osobnej oceny i nie dowodzi idealnych 30 fps";
                PrzywrocFilm();
                File.WriteAllText(Path.Combine(dir, "capture.json"), JsonUtility.ToJson(dane, true));
            }
            Sprawdz(dane.klatki == 90 && dane.kolejneKlatki && string.IsNullOrEmpty(dane.blad)
                && dane.gotoweKlatki == 90 && dane.pendingReadbacki == 0 && dane.bledyReadbacku == 0,
                $"Film {nazwa}: {dane.klatki}/90 kolejnych klatek Unity, 1080x2340, docelowe odtwarzanie 30 fps; pomiar tempa ponizej ({dane.czasRzeczywisty:F2} s zapisu)");
            raport.AppendLine($"TEMPO {nazwa}: {dane.ocenaTempa}; unscaledDelta mean {dane.unscaledDeltaMean * 1000d:F2} ms, min {dane.unscaledDeltaMin * 1000f:F2}, max {dane.unscaledDeltaMax * 1000f:F2}; rejestracja {dane.czasRejestracji:F2} s, kodowanie PNG {dane.czasKodowaniaPng:F2} s");
        }

        void LateUpdate()
        {
            if (!filmuje || film == null || rozgrzewkaFilmu > 0 || film.klatki >= 90 || przygotowanaKlatkaFilmu == film.klatki) return;
            if (film.bledyReadbacku > 0) { filmuje = false; return; }
            try
            {
                // Akcje przed jedynym zwyklym renderem; opozniony callback nie powtarza akcji.
                akcjaFilmu?.Invoke(film.klatki);
                przygotowanaKlatkaFilmu = film.klatki;
            }
            catch (System.Exception e) { film.blad = e.ToString(); filmuje = false; }
        }

        void ZapiszRenderFilmu(Camera kamera)
        {
            if (!filmuje || film == null || kamera != kameraFilmu || film.klatki >= 90) return;
            if (film.bledyReadbacku > 0) { filmuje = false; return; }
            try
            {
                film.callbackiRenderu++;
                ostatniCallbackFilmu = Time.realtimeSinceStartup;
                if (ostatniaKlatkaCallbacku == Time.frameCount)
                {
                    film.powtorzoneCallbacki++;
                    film.kolejneKlatki = false;
                    film.blad = "Powtorzony Camera.onPostRender kamery filmu w tej samej klatce Unity.";
                    filmuje = false;
                    return;
                }
                ostatniaKlatkaCallbacku = Time.frameCount;
                if (rozgrzewkaFilmu > 0)
                {
                    ZlecOdczytFilmu(-1);
                    PaceFilm();
                    rozgrzewkaFilmu--;
                    return;
                }
                if (film.klatki == 0 && film.zakonczoneReadbacki < film.rozgrzewka) { PaceFilm(); return; }
                int numer = film.klatki;
                if (przygotowanaKlatkaFilmu != numer)
                {
                    film.blad = "Camera.onPostRender poprzedzil LateUpdate z akcja klatki filmu.";
                    filmuje = false;
                    return;
                }
                if (numer == 0) { film.pierwszaKlatka = Time.frameCount; poczatekRejestracji = Time.realtimeSinceStartup; }
                else film.kolejneKlatki &= Time.frameCount == film.ostatniaKlatka + 1;
                film.ostatniaKlatka = Time.frameCount;
                film.unscaledDeltaMin = Mathf.Min(film.unscaledDeltaMin, Time.unscaledDeltaTime);
                film.unscaledDeltaMax = Mathf.Max(film.unscaledDeltaMax, Time.unscaledDeltaTime);
                film.unscaledDeltaSuma += Time.unscaledDeltaTime;
                film.liczbaProbekDelta++;
                // Znaczniki odnosza sie do zlecenia po renderze, a nie opoznionego callbacku GPU.
                film.czasyZlecenRealtime[numer] = Time.realtimeSinceStartupAsDouble;
                film.indeksyKlatekUnity[numer] = Time.frameCount;
                film.unscaledDeltaKlatek[numer] = Time.unscaledDeltaTime;
                ZlecOdczytFilmu(numer);
                film.klatki++;
                PaceFilm();
                if (film.klatki == 90) film.czasRejestracji = Time.realtimeSinceStartup - poczatekRejestracji;
            }
            catch (System.Exception e)
            {
                film.blad = e.ToString();
                filmuje = false;
            }
        }

        void ZlecOdczytFilmu(int indeks)
        {
            var kontekst = odczytyFilmu;
            if (kontekst.dane.zleconeReadbacki >= kontekst.zadania.Length)
                throw new System.InvalidOperationException("Przekroczono 5 odczytow rozgrzewki i 90 odczytow filmu.");
            int id = kontekst.dane.zleconeReadbacki++;
            kontekst.indeksy[id] = indeks;
            kontekst.dane.pendingReadbacki++;
            kontekst.dane.peakPendingReadbacki = Mathf.Max(kontekst.dane.peakPendingReadbacki, kontekst.dane.pendingReadbacki);
            try
            {
                // GPU kolejkuje kopie tego renderu przed kolejnym nadpisaniem RT.
                // Bez Camera.Render, ReadPixels, ForceUpdateCanvases i Apply.
                kontekst.zadania[id] = UnityEngine.Rendering.AsyncGPUReadback.Request(ekran, 0, TextureFormat.RGBA32,
                    request => ZakonczOdczyt(kontekst, id, request));
            }
            catch
            {
                kontekst.obsluzone[id] = true;
                kontekst.dane.pendingReadbacki--;
                kontekst.dane.bledyReadbacku++;
                throw;
            }
        }

        static void ZakonczOdczyt(OdczytyFilmu kontekst, int id, UnityEngine.Rendering.AsyncGPUReadbackRequest request)
        {
            if (kontekst.obsluzone[id]) return;
            kontekst.obsluzone[id] = true;
            try
            {
                if (request.hasError) throw new System.InvalidOperationException("AsyncGPUReadback hasError dla zadania " + id);
                var data = request.GetData<byte>();
                if (data.Length != kontekst.dane.szerokosc * kontekst.dane.wysokosc * 4)
                    throw new System.InvalidOperationException("Niepoprawny rozmiar RGBA32 readbacku " + id);
                int indeks = kontekst.indeksy[id];
                if (indeks >= 0)
                {
                    data.CopyTo(kontekst.bufor[indeks]);
                    kontekst.dane.gotoweKlatki++;
                }
            }
            catch (System.Exception e)
            {
                kontekst.dane.bledyReadbacku++;
                kontekst.dane.blad = e.ToString();
            }
            finally
            {
                kontekst.dane.pendingReadbacki--;
                kontekst.dane.zakonczoneReadbacki++;
            }
        }

        static void DokonczOdczyty(OdczytyFilmu kontekst)
        {
            if (kontekst == null || kontekst.dane.pendingReadbacki == 0) return;
            // Awaryjna sciezka cleanup; normalna rejestracja czeka asynchronicznie.
            UnityEngine.Rendering.AsyncGPUReadback.WaitAllRequests();
            for (int i = 0; i < kontekst.dane.zleconeReadbacki; i++)
            {
                if (kontekst.obsluzone[i]) continue;
                var request = kontekst.zadania[i];
                if (!request.done) request.WaitForCompletion();
                ZakonczOdczyt(kontekst, i, request);
            }
        }

        void OdlaczRenderFilmu()
        {
            if (!sluchaRenderuFilmu) return;
            Camera.onPostRender -= ZapiszRenderFilmu;
            sluchaRenderuFilmu = false;
        }

        static double CzasPacera() => System.Diagnostics.Stopwatch.GetTimestamp() / (double)System.Diagnostics.Stopwatch.Frequency;

        void PaceFilm()
        {
            if (!Application.isBatchMode) return;
            double teraz = CzasPacera();
            if (teraz > terminFilmu) film.spoznieniaPacera++;
            while (teraz < terminFilmu)
            {
                int ms = (int)((terminFilmu - teraz) * 1000d);
                System.Threading.Thread.Sleep(ms > 1 ? ms - 1 : 1);
                teraz = CzasPacera();
            }
            terminFilmu += 1d / 30d;
            // Po rzeczywistym przeciazeniu nie przyspieszamy kolejnych klatek w ramach nadrabiania.
            if (teraz > terminFilmu) terminFilmu = teraz + 1d / 30d;
        }

        void PrzywrocFilm()
        {
            OdlaczRenderFilmu();
            filmuje = false; akcjaFilmu = null; kameraFilmu = null;
            DokonczOdczyty(odczytyFilmu);
            odczytyFilmu = null;
            if (zmienionoCzasFilmu)
            {
                Time.captureFramerate = poprzednieCaptureFps;
                Application.targetFrameRate = poprzedniLimitFilmu;
                QualitySettings.vSyncCount = poprzedniVsyncFilmu;
                Shader.SetGlobalVector("_MapaCzasQA", poprzedniCzasShadera);
                Shader.SetGlobalVector("_MapaEfektyCzasQA", poprzedniCzasEfektowShadera);
                Shader.SetGlobalFloat("_MapaSzkloCzas", poprzedniCzasSzkla);
                zmienionoCzasFilmu = false;
            }
            if (teksturaFilmu) Destroy(teksturaFilmu);
            teksturaFilmu = null;
        }

        IEnumerator SprawdzDotykKepy(MapaGra gra, Camera cam)
        {
            var dotyk = gra.GetComponent<MapaDotyk>();
            var obiekty = FindObjectsByType<MapaObiekt>(FindObjectsSortMode.None);
            var postacie = FindObjectsByType<MapaNpc>(FindObjectsSortMode.None);
            var grupy = new Dictionary<string, List<MapaObiekt>>();
            foreach (var o in obiekty)
            {
                if (!MapaWiatr.Kolysze(o) || !o.obraz || string.IsNullOrEmpty(o.kepaWiatru)) continue;
                if (!grupy.TryGetValue(o.kepaWiatru, out var grupa)) grupy[o.kepaWiatru] = grupa = new List<MapaObiekt>();
                grupa.Add(o);
            }
            List<MapaObiekt> wybrana = null;
            Vector2 punkt = Vector2.zero;
            // Najpierw drzewo z poprawionym podlozem; FindObjects nie gwarantuje kolejnosci.
            grupy.TryGetValue("drzewo-iglaste-074", out var preferowana);
            var kolejka = new List<List<MapaObiekt>>(grupy.Count);
            if (preferowana != null) kolejka.Add(preferowana);
            foreach (var grupa in grupy.Values) if (!ReferenceEquals(grupa, preferowana)) kolejka.Add(grupa);
            foreach (var grupa in kolejka)
            {
                if (grupa.Count < 2) continue;
                foreach (var o in grupa)
                {
                    if (!o.obraz.enabled || o.kategoria == "jablon") continue;
                    Vector2 p = o.obraz.bounds.center;
                    bool zajete = false;
                    foreach (var n in postacie) zajete |= n.Zawiera(p);
                    var rabata = gra.RabataW(p);
                    if (zajete || rabata && rabata.indeks < gra.Ogrod.beds.Length) continue;
                    MapaObiekt przod = null;
                    foreach (var inny in obiekty)
                    {
                        var sr = inny.obraz;
                        if (!sr || !sr.enabled || !MapaWiatr.Kolysze(inny)) continue;
                        var b = sr.bounds;
                        var d = p - (Vector2)b.center;
                        float x = d.x / Mathf.Max(0.01f, b.extents.x * 0.92f), y = d.y / Mathf.Max(0.01f, b.extents.y * 0.92f);
                        if (b.Contains(new Vector3(p.x, p.y, b.center.z)) && x * x + y * y <= 1f && (!przod || sr.sortingOrder > przod.obraz.sortingOrder)) przod = inny;
                    }
                    if (przod && przod.kepaWiatru == o.kepaWiatru) { wybrana = grupa; punkt = p; break; }
                }
                if (wybrana != null) break;
            }
            Sprawdz(dotyk && wybrana != null, "Istnieje wieloczesciowa kepa osiagalna rzeczywistym dotykiem");
            if (preferowana != null && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mapaFilmDir") >= 0)
                Sprawdz(ReferenceEquals(wybrana, preferowana), "Film wybiera naprawione drzewo-iglaste-074, gdy grupa istnieje");
            if (!dotyk || wybrana == null) yield break;
            int nseg = wybrana.Count;
            var pozycje = new Vector3[nseg]; var skale = new Vector3[nseg]; var rotacje = new Quaternion[nseg]; var kolory = new Color32[nseg];
            for (int i = 0; i < nseg; i++)
            {
                pozycje[i] = wybrana[i].transform.position; skale[i] = wybrana[i].transform.localScale;
                rotacje[i] = wybrana[i].transform.localRotation; kolory[i] = wybrana[i].obraz.color;
            }
            bool trafiono = gra.ObsluzDotyk(punkt);
            punktKepyFilmu = punkt;
            maPunktKepyFilmu = trafiono;
            idKepyFilmu = wybrana[0].kepaWiatru;
            Sprawdz(trafiono && dotyk.OstatniaDotknietaKepa == wybrana[0].kepaWiatru && dotyk.OstatniaLiczbaSegmentow == nseg,
                "Dotyk wybral cala kepe " + wybrana[0].kepaWiatru + " (" + nseg + " segmentow)");
            for (int etap = 0; etap < 2; etap++)
            {
                Vector3 delta = wybrana[0].transform.position - pozycje[0];
                bool spojne = Mathf.Abs(delta.x) > 0.0001f && Mathf.Abs(delta.y) < 0.000001f && Mathf.Abs(delta.z) < 0.000001f;
                for (int i = 0; i < nseg; i++)
                {
                    Color32 c = wybrana[i].obraz.color;
                    spojne &= Vector3.Distance(wybrana[i].transform.position - pozycje[i], delta) < 0.000001f
                        && wybrana[i].transform.localScale == skale[i] && Quaternion.Angle(wybrana[i].transform.localRotation, rotacje[i]) < 0.0001f
                        && c.r == kolory[i].r && c.g == kolory[i].g && c.a == kolory[i].a;
                }
                Sprawdz(spojne, "Kepa po dotyku ma identyczna translacje X bez zmiany podstawy, skali, obrotu i kodu GPU (etap " + etap + ")");
                if (etap == 0) { Kadr(cam, "01d-dotyk-calej-kepy"); yield return new WaitForSeconds(0.19f); }
            }
            yield return new WaitForSeconds(0.8f);
            bool zresetowane = true;
            for (int i = 0; i < nseg; i++) zresetowane &= Vector3.Distance(wybrana[i].transform.position, pozycje[i]) < 0.000001f;
            Sprawdz(zresetowane, "Wszystkie segmenty kepy wracaja do pozycji bazowej po dotyku");
            dotyk.Bujnij(wybrana[0].transform);
            dotyk.enabled = false;
            zresetowane = true;
            for (int i = 0; i < nseg; i++) zresetowane &= Vector3.Distance(wybrana[i].transform.position, pozycje[i]) < 0.000001f;
            Sprawdz(zresetowane, "Wylaczenie reakcji dotyku resetuje cala kepe w tej samej klatce");
            dotyk.enabled = true;
        }

        IEnumerator SprawdzAnimacjeSadzenia(MapaSadzenie sadzenie, MapaRabata rabata, int przed, Camera cam)
        {
            int poprzedniFps = Time.captureFramerate;
            try
            {
                // Stały krok tylko na czas sampli: zapis PNG nie przesuwa fazy następnej próbki.
                Time.captureFramerate = 60;
                for (int i = 0; i < 6; i++) yield return null;
                Vector2 lopatkaPrzed = sadzenie ? sadzenie.PozycjaLopatki : Vector2.zero;
                Sprawdz(sadzenie && sadzenie.Trwa && sadzenie.LopatkaWidoczna && sadzenie.LiczbaSadzen == przed + 1
                    && rabata.KielekUkryty && rabata.rosliny[0].enabled && rabata.rosliny[0].color.a < .001f && rabata.LiczbaPopowRoslin == 0,
                    "Sadzenie: jedna łopatka, kiełek ukryty do kontaktu nasiona, bez przedwczesnego popu");
                Kadr(cam, "01g-sadzenie-lopatka");
                for (int i = 0; i < 15; i++) yield return null;
                Vector2 nasionoPrzed = sadzenie ? sadzenie.PozycjaNasiona : Vector2.zero;
                Sprawdz(sadzenie && sadzenie.NasionoWidoczne && Vector2.Distance(lopatkaPrzed, sadzenie.PozycjaLopatki) > 1f
                    && rabata.rosliny[0].color.a < .001f, "Sadzenie: rzeczywista łopatka zmienia pozycję, nasiono spada przed kiełkiem"
                    + (sadzenie ? " (łopatka " + lopatkaPrzed + " -> " + sadzenie.PozycjaLopatki + ", nasiono widoczne " + sadzenie.NasionoWidoczne
                    + ", wiek " + sadzenie.Wiek.ToString("0.000") + ", dt " + Time.deltaTime.ToString("0.0000") + ", alfa kiełka " + rabata.rosliny[0].color.a.ToString("0.000") + ")" : ""));
                for (int i = 0; i < 5; i++) yield return null;
                Sprawdz(sadzenie && sadzenie.NasionoWidoczne && sadzenie.PozycjaNasiona.y < nasionoPrzed.y - 1f,
                    "Sadzenie: rzeczywista grafika nasiona opada do ziemi"
                    + (sadzenie ? " (nasiono " + nasionoPrzed + " -> " + sadzenie.PozycjaNasiona + ", widoczne " + sadzenie.NasionoWidoczne + ", wiek " + sadzenie.Wiek.ToString("0.000") + ")" : ""));
                Kadr(cam, "01h-sadzenie-nasiono");
                for (int i = 0; i < 9; i++) yield return null;
                Sprawdz(!rabata.KielekUkryty && rabata.rosliny[0].color.a > .99f && rabata.LiczbaPopowRoslin == 1 && rabata.SkalaPopuRosliny(0) > 1.02f,
                    "Po kontakcie nasiona pojawia się jeden sprężysty kiełek");
                Kadr(cam, "01i-sadzenie-kielek");
                for (int i = 0; i < 28; i++) yield return null;
                Sprawdz(sadzenie && !sadzenie.Trwa && !sadzenie.LopatkaWidoczna && !sadzenie.NasionoWidoczne
                    && !rabata.PopRoslinTrwa && Mathf.Abs(rabata.SkalaPopuRosliny(0) - 1f) < .001f,
                    "Po sekundzie sadzenie kończy narzędzie i pop, bez pozostawionej grafiki");
            }
            finally { Time.captureFramerate = poprzedniFps; }
        }

        // Skala świata (MapaSkala): postacie w skali drzwi i płotów zdjęcia, motyle ok. 1/3 wzrostu postaci.
        // Wcześniej kopie motyla miały skalę rabat ogrodu T02 (~0,26 j., tyle co człowiek), a postacie 0,25–0,28 j.
        void SprawdzSkaleSwiata()
        {
            float najnizsza = float.MaxValue;
            foreach (var n in FindObjectsByType<MapaNpc>(FindObjectsSortMode.None))
            {
                if (!n.Postac) continue;
                float h = n.ZmierzonaWysokosc;
                najnizsza = Mathf.Min(najnizsza, h);
                raport.AppendLine($"Skala: {n.wzor} wysokość {h:F3} j. ({h * MapaSkala.MetrowNaJednostke:F2} m), docelowo {n.wysokosc:F2}"
                    + (n.Postac3D && n.Postac3D.Obraz ? $", 3D bryła y {n.Postac3D.GraniceBryly().min.y:F3}…{n.Postac3D.GraniceBryly().max.y:F3}, x {n.Postac3D.GraniceBryly().size.x:F3}, stopy {n.PozycjaPodstawy.y:F3} (pudełka kości Unity {n.Postac3D.Obraz.bounds.size.y:F3})" : ""));
                Sprawdz(Mathf.Abs(h - n.wysokosc) <= n.wysokosc * 0.12f && n.wysokosc >= MapaSkala.WzrostPostaciWGrze * 0.85f && n.wysokosc <= MapaSkala.WzrostPostaciWGrze * 1.15f,
                    $"Skala: {n.wzor} ma wzrost postaci w grze ({h:F3} j., wzorzec {MapaSkala.WzrostPostaciWGrze:F3} ±15%)");
                if (n.Postac3D)
                {
                    // Postać 3D (Tools/Postacie3D): bryła z 17 kośćmi, shader postaci z tonem mapy.
                    var r3d = n.Postac3D.Obraz;
                    Sprawdz(n.Postac3D.LiczbaKosci == 17 && r3d && r3d.sharedMaterial && r3d.sharedMaterial.shader.name == "MojOgrodek/Mapa Postac3D",
                        $"Styl: {n.wzor} jest postacią 3D z konceptu (kości {n.Postac3D.LiczbaKosci}, shader {(r3d && r3d.sharedMaterial ? r3d.sharedMaterial.shader.name : "-")})");
                    continue;
                }
                // Styl mapy: 6 części ciała i powieki z arkusza MapaPostacieMapy (kontur i stawy jak na mapie).
                int zArkusza = 0, wszystkie = 0;
                foreach (var r in n.Postac.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (!r.sprite || !r.sprite.name.StartsWith("a5-")) continue;
                    wszystkie++;
                    if (r.sprite.texture && r.sprite.texture.name == "postacie_mapy") zArkusza++;
                }
                Sprawdz(n.GrafikMapy >= 7 && zArkusza == wszystkie,
                    $"Styl: {n.wzor} ma grafiki postaci w stylu mapy ({n.GrafikMapy} podmienionych, {zArkusza}/{wszystkie} z arkusza)");
            }
            var motyle = new List<(string nazwa, Transform t, SpriteRenderer[] czesci)>();
            foreach (var m in FindObjectsByType<GardenButterfly>(FindObjectsSortMode.None)) motyle.Add(("motyl ogrodu", m.transform, m.parts));
            var zycie = FindAnyObjectByType<MapaZycie>();
            for (int i = 0; zycie && i < zycie.LiczbaMotyli; i++)
            {
                var t = zycie.MotylNaPolu(i);
                if (t) motyle.Add(("motyl nad polem " + i, t, t.GetComponentsInChildren<SpriteRenderer>(true)));
            }
            Sprawdz(motyle.Count > 0, "Skala: na mapie są motyle do pomiaru (" + motyle.Count + ")");
            foreach (var (nazwa, t, czesci) in motyle)
            {
                float w = MapaSkala.SzerokoscSpoczynku(t, czesci);
                raport.AppendLine($"Skala: {nazwa} rozpiętość {w:F3} j. ({w * MapaSkala.MetrowNaJednostke:F2} m)");
                Sprawdz(Mathf.Abs(w - MapaSkala.RozpietoscMotyla) <= MapaSkala.RozpietoscMotyla * 0.05f && w <= najnizsza * 0.4f,
                    $"Skala: {nazwa} ma rozpiętość {w:F3} j. (wzorzec {MapaSkala.RozpietoscMotyla:F2} ±5%, najwyżej 0,4 wzrostu najniższej postaci {najnizsza:F3})");
            }
        }

        IEnumerator SprawdzNogiNpc(Camera cam)
        {
            var npc = FindObjectsByType<MapaNpc>(FindObjectsSortMode.None);
            Sprawdz(npc.Length == 3, "Mapa ma trzy autonomiczne postacie");
            var kroki = new int[npc.Length];
            var klatkiChodu = new int[npc.Length];
            var poczatek = new Vector2[npc.Length];
            for (int i = 0; i < npc.Length; i++) { poczatek[i] = npc[i].PozycjaPodstawy; raport.AppendLine("NPC przed chodem: " + npc[i].DiagnostykaRuchu()); }
            var minL = new float[npc.Length]; var maxL = new float[npc.Length];
            var minP = new float[npc.Length]; var maxP = new float[npc.Length];
            var podpora = new int[npc.Length]; var zmianyPodpory = new int[npc.Length];
            bool przeciwne = true;
            float poczatekGry = Time.time, poczatekRzeczywisty = Time.realtimeSinceStartup, sumaDelta = 0f;
            while (Time.realtimeSinceStartup - poczatekRzeczywisty < 12f)
            {
                // Odczytujemy Transform po poprzednim LateUpdate; WaitForEndOfFrame
                // nie jest obslugiwane przez uruchomienia Edytora w batchmode.
                yield return null;
                sumaDelta += Time.deltaTime;
                bool gotowe = true;
                for (int i = 0; i < npc.Length; i++)
                {
                    var n = npc[i];
                    if (n.Idzie) klatkiChodu[i]++;
                    if (n.Idzie && n.MaRuchNog)
                    {
                        float l = n.KatLewejNogi, p = n.KatPrawejNogi;
                        minL[i] = Mathf.Min(minL[i], l); maxL[i] = Mathf.Max(maxL[i], l);
                        minP[i] = Mathf.Min(minP[i], p); maxP[i] = Mathf.Max(maxP[i], p);
                        if (n.Szkielet && n.Szkielet.Gotowy)
                        {
                            var s = n.Szkielet;
                            int teraz = s.UdzialChodu > .98f && !n.Obraca
                                ? s.LewaStopaPodparta && !s.PrawaStopaPodparta ? 1 : s.PrawaStopaPodparta && !s.LewaStopaPodparta ? -1 : 0 : 0;
                            if (teraz != 0)
                            {
                                if (podpora[i] != 0 && podpora[i] != teraz) zmianyPodpory[i]++;
                                podpora[i] = teraz;
                            }
                        }
                        else if (!n.Postac3D) przeciwne &= Mathf.Abs(l + p) < 0.05f;   // 3D: MapaScenariuszPostacie3D (korelacja)
                        kroki[i]++;
                    }
                    gotowe &= kroki[i] >= 10 && maxL[i] - minL[i] > 1f && maxP[i] - minP[i] > 1f;
                    if (n.Szkielet && n.Szkielet.Gotowy) gotowe &= zmianyPodpory[i] >= 2;
                }
                if (gotowe) break;
            }
            raport.AppendLine($"Czas obserwacji nóg NPC: gra={Time.time - poczatekGry:F3} s, delta={sumaDelta:F3} s, rzeczywisty={Time.realtimeSinceStartup - poczatekRzeczywisty:F3} s, timeScale={Time.timeScale:F3}");
            for (int i = 0; i < npc.Length; i++)
            {
                var n = npc[i];
                raport.AppendLine($"NPC po chodzie: {n.DiagnostykaRuchu()}, klatki Idzie={klatkiChodu[i]}, przesunięcie={Vector2.Distance(poczatek[i], n.PozycjaPodstawy):F5}");
                Sprawdz(n.Postac && n.MaRuchNog && kroki[i] >= 10 && maxL[i] - minL[i] > 1f && maxP[i] - minP[i] > 1f,
                    $"{n.wzor}: obie nogi pracuja podczas chodu ({kroki[i]} klatek, zakresy {maxL[i] - minL[i]:F2}/{maxP[i] - minP[i]:F2} stopni)");
                if (n.Szkielet && n.Szkielet.Gotowy)
                    Sprawdz(zmianyPodpory[i] >= 2, n.wzor + ": szkielet co najmniej dwukrotnie naprzemiennie przenosi podparcie między stopami");
                n.Przywitaj(n.PozycjaPodstawy + Vector2.left);
            }
            Sprawdz(przeciwne, "Stare rigi bez SpriteSkin zachowują przeciwfazę kątów nóg");
            yield return new WaitForSeconds(0.3f);
            // Szkielet nie ściąga stóp do pozy w 0,3 s (to był poślizg): kończy krok i dostawia stopy,
            // a podparte stoją. Czekamy na pozę spoczynkową najwyżej 1,5 s; próg kątów bez zmian.
            float dostawianie = Time.realtimeSinceStartup + 1.5f;
            // Postać 3D stoi tam, gdzie postawiła stopy (bez ściągania do pozy): spoczynek = obie stopy stoją, bez kroku i obrotu.
            while (Time.realtimeSinceStartup < dostawianie
                && System.Array.Exists(npc, n => n.Szkielet && n.Szkielet.NogiAktywne || n.Postac3D && n.Postac3D.NogiAktywne)) yield return null;
            foreach (var n in npc)
            {
                bool nogiStoja = n.Postac3D ? !n.Postac3D.NogiAktywne : Mathf.Abs(n.KatLewejNogi) < 0.01f && Mathf.Abs(n.KatPrawejNogi) < 0.01f;
                Sprawdz(!n.Idzie && n.KierunekPatrzenia == -1 && nogiStoja,
                    n.wzor + ": powitanie zatrzymuje nogi i obraca postac do gracza");
                n.enabled = false;
                Sprawdz(Mathf.Abs(n.KatLewejNogi) < 0.001f && Mathf.Abs(n.KatPrawejNogi) < 0.001f, n.wzor + ": OnDisable resetuje grafike nog");
                n.enabled = true;
            }
            Kadr(cam, "07b-npc-po-powitaniu");
            yield return SprawdzObrotNpc(npc);
        }

        // Zwrot postaci: znak zmienia się w połowie, szerokość granic nie spada do „kreski”,
        // stopy zostają na ziemi, a po obrocie postać patrzy w nową stronę (w obie strony).
        IEnumerator SprawdzObrotNpc(MapaNpc[] npc)
        {
            foreach (var kierunek in new[] { 1, -1 })
            {
                // Zapis kadru PNG daje jedną długą klatkę: bez odstępu cały zwrot mieści się w jej deltaTime.
                yield return null;
                yield return null;
                int n0 = npc.Length;
                var szer0 = new float[n0]; var stopa0 = new float[n0];
                var minSzer = new float[n0]; var maxStopa = new float[n0]; var minParam = new float[n0];
                var obracal = new bool[n0];
                for (int i = 0; i < n0; i++)
                {
                    var b = GranicePostaci(npc[i]);
                    szer0[i] = b.size.x; stopa0[i] = b.min.y; minSzer[i] = float.MaxValue; minParam[i] = 1f;
                    npc[i].Przywitaj(npc[i].PozycjaPodstawy + Vector2.right * kierunek);
                }
                float koniec = Time.time + 0.45f;
                while (Time.time < koniec)
                {
                    yield return null;
                    for (int i = 0; i < n0; i++)
                    {
                        var b = GranicePostaci(npc[i]);
                        obracal[i] |= npc[i].Obraca;
                        minSzer[i] = Mathf.Min(minSzer[i], b.size.x / Mathf.Max(0.0001f, szer0[i]));
                        maxStopa[i] = Mathf.Max(maxStopa[i], Mathf.Abs(b.min.y - stopa0[i]));
                        minParam[i] = Mathf.Min(minParam[i], npc[i].SzerokoscObrotu);
                    }
                }
                for (int i = 0; i < n0; i++)
                {
                    var n = npc[i];
                    // Bryła 3D obraca się w pełnym kole: szerokość zmienia się naturalnie, ale postać nie znika w „kreskę”.
                    float progSzer = n.Postac3D ? 0.35f : 0.5f;
                    // Bryła 3D na pochylonym gruncie: najniższy punkt (pięta/palce) zmienia się przy obrocie o kilka % wzrostu.
                    float progStopy = n.Postac3D ? n.wysokosc * 0.05f : 0.004f;
                    Sprawdz((obracal[i] || n.Postac3D) && n.KierunekPatrzenia == kierunek && !n.Obraca && minParam[i] >= MapaNpc.SzerokoscMinObrotu - 0.001f
                            && minSzer[i] > progSzer && maxStopa[i] < progStopy,
                        $"{n.wzor}: zwrot {(kierunek > 0 ? "w prawo" : "w lewo")} bez wąskiej pozy (min szerokość {minSzer[i]:F2}, parametr {minParam[i]:F2}, stopy ±{maxStopa[i] * 300f:F2} tekseli)");
                }
            }
        }

        // Granice tego, co widać: wierzchołki bryły 3D w bieżącej pozie albo sprite'y płaskiej postaci.
        static Bounds GranicePostaci(MapaNpc n) => n.Postac3D && n.Postac3D.Obraz ? n.Postac3D.GraniceBryly() : GraniceSprite(n.Postac);

        static Bounds GraniceSprite(Transform t)
        {
            var r = t.GetComponentsInChildren<SpriteRenderer>();
            var b = new Bounds(t.position, Vector3.zero);
            bool pierwszy = true;
            foreach (var x in r)
            {
                if (!x.sprite || !x.enabled) continue;
                if (pierwszy) { b = x.bounds; pierwszy = false; } else b.Encapsulate(x.bounds);
            }
            return b;
        }

        float czasPrezentu = -1f;

        // Audyt responsywności (PC, nie telefon): kadry Ogród / Mapa / maks. zbliżenie w kilku proporcjach
        // i z symulowaną safe area; przyciski w ekranie i w safe area, rozmiary celów dotyku i tekstu w dp.
        IEnumerator AudytProporcji(MapaGra gra, NativeGarden g, MapaRoot root, MapaKamera kam, Camera cam)
        {
            var konfig = new[] {
                (w: 1080, h: 2340, nazwa: "1080x2340", bezp: (Rect?)null, dp: 2.625f),
                (w: 1080, h: 1920, nazwa: "1080x1920", bezp: (Rect?)null, dp: 2.625f),
                (w: 720, h: 1600, nazwa: "720x1600", bezp: (Rect?)null, dp: 2f),
                (w: 1080, h: 2340, nazwa: "1080x2340-safe", bezp: (Rect?)new Rect(0f, 66f / 2340f, 1f, 1f - (66f + 132f) / 2340f), dp: 2.625f),
            };
            var stareEkran = ekran; int stareW = szerokosc, stareH = wysokosc;
            var opis = new StringBuilder();
            // Kadr straganu z kartami: jesli koszyk jest pusty, testowe 3 ladne stokrotki (zabierane po audycie).
            bool dodanePlony = g.InventoryValue() == 0 && g.AddProducts("daisy", 3, "fine");
            var rogi = new Vector3[4];
            try
            {
                foreach (var k in konfig)
                {
                    var rt = new RenderTexture(k.w, k.h, 24, RenderTextureFormat.ARGB32);
                    ekran = rt; szerokosc = k.w; wysokosc = k.h;
                    cam.targetTexture = rt;
                    NativeGarden.SafeAreaOverride = k.bezp;
                    root.UstawBezpiecznyObszar(k.bezp);
                    var safePx = k.bezp is Rect b ? new Rect(b.x * k.w, b.y * k.h, b.width * k.w, b.height * k.h) : new Rect(0, 0, k.w, k.h);
                    kam.UstawOgrod(true);
                    yield return new WaitForSeconds(0.5f);
                    Canvas.ForceUpdateCanvases();
                    int przyciski = 0, poza = 0; float minDp = float.MaxValue, minMapaDp = float.MaxValue; string najmniejszy = "";
                    var male = new List<string>();
                    foreach (var s in UnityEngine.UI.Selectable.allSelectablesArray)
                    {
                        if (!s || !s.isActiveAndEnabled || !s.interactable) continue;
                        var grupa = s.GetComponentInParent<CanvasGroup>();
                        if (grupa && grupa.alpha < 0.05f) continue;
                        var kanwa = s.GetComponentInParent<Canvas>();
                        if (!kanwa) continue;
                        // Obszar trafienia: przycisk albo jego przezroczysta „Strefa dotyku”, jeśli większa.
                        var strefa = s.transform.Find("Strefa dotyku") as RectTransform;
                        (strefa ? strefa : (RectTransform)s.transform).GetWorldCorners(rogi);
                        var kamK = kanwa.renderMode == RenderMode.ScreenSpaceOverlay ? null : kanwa.worldCamera;
                        Vector2 a = RectTransformUtility.WorldToScreenPoint(kamK, rogi[0]), c = RectTransformUtility.WorldToScreenPoint(kamK, rogi[2]);
                        var r = Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y));
                        if (r.width < 1f || r.height < 1f) continue;
                        przyciski++;
                        bool wSafe = r.xMin >= safePx.xMin - 1f && r.yMin >= safePx.yMin - 1f && r.xMax <= safePx.xMax + 1f && r.yMax <= safePx.yMax + 1f;
                        if (!wSafe) { poza++; male.Add(s.name + " poza safe area " + r); }
                        float dpBok = Mathf.Min(r.width, r.height) / k.dp;
                        if (dpBok < minDp) { minDp = dpBok; najmniejszy = s.name; }
                        if (s.name == "Dymek" || s.name == "Przełącz kadr") minMapaDp = Mathf.Min(minMapaDp, dpBok);
                        if (dpBok < 44f) male.Add($"{s.name} {dpBok:F0} dp");
                    }
                    float minTekst = float.MaxValue; string tekstMin = ""; int teksty = 0;
                    foreach (var t in FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None))
                    {
                        if (!t.isActiveAndEnabled || string.IsNullOrWhiteSpace(t.text) || !t.canvas || t.color.a < 0.1f) continue;
                        var grupa = t.GetComponentInParent<CanvasGroup>();
                        if (grupa && grupa.alpha < 0.05f) continue;
                        int rozmiar = t.resizeTextForBestFit ? t.cachedTextGenerator.fontSizeUsedForBestFit : t.fontSize;
                        float dpT = rozmiar * t.canvas.scaleFactor / k.dp;
                        if (dpT <= 0f) continue;
                        teksty++;
                        if (dpT < minTekst) { minTekst = dpT; tekstMin = t.name + ": " + t.text.Split('\n')[0]; }
                    }
                    Kadr(cam, "proporcje-" + k.nazwa + "-ogrod");
                    kam.UstawMape(true);
                    yield return new WaitForSeconds(0.4f);
                    float hh = cam.orthographicSize, ww = hh * cam.aspect;
                    var widok = new Rect(cam.transform.position.x - ww, cam.transform.position.y - hh, 2f * ww, 2f * hh);
                    bool wGranicach = widok.xMin >= kam.granice.xMin - 0.01f && widok.xMax <= kam.granice.xMax + 0.01f
                        && widok.yMin >= kam.granice.yMin - 0.01f && widok.yMax <= kam.granice.yMax + 0.01f;
                    Kadr(cam, "proporcje-" + k.nazwa + "-mapa");
                    kam.PokazPunkt(new Vector2(kam.ogrod.center.x, kam.ogrod.center.y), kam.najblizej);
                    yield return new WaitForSeconds(0.6f);
                    Kadr(cam, "proporcje-" + k.nazwa + "-zblizenie");
                    // T14 LayoutValidator na prawdziwym ekranie: karty >= 52 dp, przyciski >= 48 dp, arkusz nie zaslania straganu.
                    gra.OtworzStragan();
                    yield return new WaitForSeconds(0.3f);
                    Canvas.ForceUpdateCanvases();
                    var st = gra.Stragan;
                    if (st && st.Otwarty)
                    {
                        var bledyStraganu = st.SprawdzUklad(k.dp / Mathf.Max(0.0001f, st.Kanwa.scaleFactor));
                        Sprawdz(bledyStraganu.Length == 0, $"Proporcje {k.nazwa}: stragan ({st.LiczbaKart} kart) - karty >= 52 dp, przyciski >= 48 dp, tekst >= 11 dp, arkusz nie zaslania straganu"
                            + (bledyStraganu.Length > 0 ? ": " + string.Join("; ", bledyStraganu) : ""));
                        Kadr(cam, "proporcje-" + k.nazwa + "-stragan");
                        st.Zamknij();
                    }
                    else Sprawdz(false, $"Proporcje {k.nazwa}: stragan sie nie otworzyl");
                    yield return SprawdzCelPlonow(gra, g, k.nazwa);
                    string linia = $"{k.nazwa}: przyciski {przyciski}, poza ekranem/safe {poza}, najmniejszy cel {minDp:F0} dp ({najmniejszy}), "
                        + $"tekstow {teksty}, najmniejszy tekst {minTekst:F1} dp ({tekstMin}), mapa {widok.width:F2}x{widok.height:F2} w granicach: {wGranicach}";
                    opis.AppendLine(linia);
                    foreach (var m in male) opis.AppendLine("   " + m);
                    raport.AppendLine("proporcje " + linia);
                    Sprawdz(przyciski > 0 && poza == 0, $"Proporcje {k.nazwa}: {przyciski} aktywnych przyciskow w ekranie i w safe area");
                    Sprawdz(wGranicach, $"Proporcje {k.nazwa}: maksymalne oddalenie nie wychodzi poza pokryte tlo mapy");
                    Sprawdz(minMapaDp >= 47.5f && minMapaDp < float.MaxValue, $"Proporcje {k.nazwa}: cele dotyku UI mapy (dymek, Mapa/Ogrod) maja >= 48 dp ({minMapaDp:F0} dp)");
                    // Od 19.10 także HUD (pigułki, dok, etykieta Kroniki) i każdy ekran, w tym 720x1600.
                    Sprawdz(minDp >= 47.5f, $"Proporcje {k.nazwa}: kazdy aktywny cel dotyku ma >= 48 dp (najmniejszy {minDp:F0} dp: {najmniejszy})");
                    cam.targetTexture = stareEkran;
                    rt.Release(); Destroy(rt);
                }
            }
            finally
            {
                if (dodanePlony) g.ConsumeProducts("daisy", 3);
                ekran = stareEkran; szerokosc = stareW; wysokosc = stareH;
                cam.targetTexture = stareEkran;
                NativeGarden.SafeAreaOverride = null;
                root.UstawBezpiecznyObszar(null);
                File.WriteAllText(Path.Combine(katalog, "proporcje.txt"), opis.ToString());
            }
            kam.UstawOgrod(true);
            yield return new WaitForSeconds(0.4f);
        }

        IEnumerator SprawdzBudzetAktywnychEfektow(MapaGra gra, NativeGarden g, MapaKamera kam)
        {
            string zapis = JsonUtility.ToJson(g.state);
            int wybrana = g.SelectedBed, fps = Application.targetFrameRate, vsync = QualitySettings.vSyncCount;
            var sadzenie = gra.GetComponent<MapaSadzenie>();
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            try
            {
                foreach (bool ogrod in new[] { true, false })
                {
                    g.state = JsonUtility.FromJson<UnityGardenSave>(zapis);
                    g.state.coins = Mathf.Max(1000, g.state.coins);
                    for (int i = 0; i < 3; i++)
                    {
                        g.state.plants[i].planted = i != 1;
                        g.state.plants[i].gift = false;
                        g.state.plants[i].growth = i == 2 ? 1f : .3f;
                        g.state.plants[i].moisture = i == 0 ? Mathf.Max(0f, g.beds[i].rule.moistureMin - 10f) : 50f;
                    }
                    g.RefreshState();
                    if (ogrod) kam.UstawOgrod(true); else kam.UstawMape(true);
                    for (int i = 0; i < 10; i++) yield return null;
                    using (var draw = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"))
                    {
                        g.SelectBed(0); g.WaterSelected();
                        g.SelectBed(2); g.HarvestSelected();
                        g.SelectBed(1); g.HarvestSelected();
                        long maks = 0, min = long.MaxValue;
                        int narzedzie = 0, plon = 0, odzycie = 0;
                        float start = Time.realtimeSinceStartup;
                        for (int i = 0; i < 180; i++)
                        {
                            yield return null;
                            maks = System.Math.Max(maks, draw.LastValue);
                            min = System.Math.Min(min, draw.LastValue);
                            if (sadzenie && sadzenie.Trwa) narzedzie++;
                            if (g.ActiveHarvestFlights > 0) plon++;
                            if (gra.Rabata(0).OdzycieRoslinTrwa) odzycie++;
                        }
                        float ms = (Time.realtimeSinceStartup - start) * 1000f / 180f;
                        string kadr = ogrod ? "Ogród" : "Mapa";
                        Sprawdz(narzedzie > 0 && plon > 0 && odzycie > 0,
                            $"Pomiar aktywnych efektów {kadr}: sadzenie {narzedzie}, lot {plon}, odżycie {odzycie} klatek");
                        Sprawdz(min > 0 && maks <= (ogrod ? 69d : 121d) * 1.15d,
                            $"Budżet aktywnych efektów {kadr}: max {maks} draw calls; te same progi +15%");
                        Sprawdz(ms > 0f && ms <= (ogrod ? 15.04f : 20.99f) * 1.15f,
                            $"Budżet aktywnych efektów {kadr}: {ms:F3} ms/klatkę, 180 próbek bez limitu FPS");
                    }
                    while (g.IsWorking) yield return null;
                }
            }
            finally
            {
                if (g.HarvestPresentation) g.HarvestPresentation.Cancel();
                g.state = JsonUtility.FromJson<UnityGardenSave>(zapis); g.RefreshState(); g.SelectBed(wybrana);
                Application.targetFrameRate = fps; QualitySettings.vSyncCount = vsync;
                kam.UstawOgrod(true);
            }
        }

        IEnumerator SprawdzCelPlonow(MapaGra gra, NativeGarden g, string proporcje)
        {
            var lot = g.HarvestPresentation;
            if (!lot) { Sprawdz(false, "Brak lotu plonu dla " + proporcje); yield break; }
            string zapis = JsonUtility.ToJson(g.state); int wybrana = g.SelectedBed;
            try
            {
                lot.Cancel();
                g.state.plants[2].planted = true; g.state.plants[2].growth = 1f; g.state.plants[2].moisture = 50f; g.state.plants[2].gift = false;
                g.RefreshState();
                int dostawy = lot.Arrivals;
                g.SelectBed(2); g.HarvestSelected();
                yield return new WaitForSecondsRealtime(1.05f);
                var cel = gra.Wyglad.DokAktywny.CelPlonow;
                var kanwa = cel.GetComponentInParent<Canvas>().rootCanvas;
                Vector2 punkt = RectTransformUtility.WorldToScreenPoint(kanwa.renderMode == RenderMode.ScreenSpaceOverlay ? null : kanwa.worldCamera, cel.position);
                Sprawdz(lot.Arrivals == dostawy + 1 && Vector2.Distance(lot.LastArrivalScreen, punkt) < 2f,
                    $"Proporcje {proporcje}: plon kończy lot na ikonie Spiżarni z błędem poniżej 2 px");
            }
            finally { lot.Cancel(); g.state = JsonUtility.FromJson<UnityGardenSave>(zapis); g.RefreshState(); g.SelectBed(wybrana); }
        }

        IEnumerator SprawdzSeriePlonow(MapaGra gra, NativeGarden g)
        {
            var lot = g.HarvestPresentation;
            if (!lot) { Sprawdz(false, "Pula lotu plonów istnieje"); yield break; }
            string poprzedni = JsonUtility.ToJson(g.state);
            int wybrana = g.SelectedBed;
            bool wlaczony = lot.enabled;
            lot.Cancel();
            try
            {
                foreach (int i in new[] { 0, 2, 4 }) { g.state.plants[i].planted = true; g.state.plants[i].growth = 1f; g.state.plants[i].moisture = 50f; g.state.plants[i].gift = false; }
                g.RefreshState();
                long dostarczone = lot.ArrivedAmount;
                int dostawy = lot.Arrivals;
                g.SelectBed(0); g.HarvestSelected(); int pierwsze = g.LastHarvest.count;
                g.SelectBed(2); g.HarvestSelected(); int drugie = g.LastHarvest.count;
                int monety = g.state.coins;
                string zapas = JsonUtility.ToJson(new UnityGardenSave { stock = g.state.stock });
                Sprawdz(lot.ActiveCount == 1 && lot.Capacity == 1, "Dwa rzeczywiste zbiory współdzielą jedną ikonę bez powiększenia puli");
                yield return new WaitForSeconds(1.1f);
                var dok = gra.Wyglad ? gra.Wyglad.DokAktywny : null;
                Sprawdz(lot.Arrivals == dostawy + 1 && lot.ArrivedAmount == dostarczone + pierwsze + drugie && dok && dok.OstatniePlony == pierwsze + drugie
                    && g.state.coins == monety && JsonUtility.ToJson(new UnityGardenSave { stock = g.state.stock }) == zapas,
                    "Lot sumuje prawdziwe plony obu rabat w +n i nie zmienia monet ani zapasów");
                g.SelectBed(4); g.HarvestSelected();
                zapas = JsonUtility.ToJson(new UnityGardenSave { stock = g.state.stock }); monety = g.state.coins;
                Sprawdz(lot.ActiveCount == 1, "Kolejny zbiór ponownie wykorzystuje tę samą ikonę");
                lot.enabled = false;
                yield return null;
                Sprawdz(lot.ActiveCount == 0 && !lot.Flight.gameObject.activeSelf && g.state.coins == monety
                    && JsonUtility.ToJson(new UnityGardenSave { stock = g.state.stock }) == zapas,
                    "Wyłączenie lotu ukrywa prezentację bez utraty zebranego plonu lub ponownej wypłaty");
            }
            finally { lot.Cancel(); lot.enabled = wlaczony; g.state = JsonUtility.FromJson<UnityGardenSave>(poprzedni); g.RefreshState(); g.SelectBed(wybrana); }
        }

        IEnumerator SprawdzWylaczenieDoku(MapaGra gra, NativeGarden g)
        {
            var lot = g.HarvestPresentation;
            var dok = gra.Wyglad ? gra.Wyglad.DokAktywny : null;
            if (!lot || !dok) { Sprawdz(false, "Lot i dok istnieją dla próby wyłączenia celu"); yield break; }
            string zapis = JsonUtility.ToJson(g.state); int wybrana = g.SelectedBed; bool wlaczony = dok.enabled;
            try
            {
                lot.Cancel();
                g.state.plants[2].planted = true; g.state.plants[2].growth = 1f; g.state.plants[2].moisture = 50f;
                g.RefreshState(); g.SelectBed(2); g.HarvestSelected();
                int dostawy = dok.PrzyjeciaPlonow, monety = g.state.coins;
                string zapas = JsonUtility.ToJson(new UnityGardenSave { stock = g.state.stock });
                dok.enabled = false;
                yield return new WaitForSecondsRealtime(1.05f);
                Sprawdz(!lot.Target && lot.ActiveCount == 0 && dok.PrzyjeciaPlonow == dostawy && !dok.PulsPlonowTrwa
                    && g.state.coins == monety && JsonUtility.ToJson(new UnityGardenSave { stock = g.state.stock }) == zapas,
                    "Wyłączenie doku odłącza callback; nie zostawia +n ani nie zmienia zebranego zapasu");
                dok.enabled = true;
                Sprawdz(lot.Target == dok.CelPlonow, "Włączenie doku ponownie podpina rzeczywistą ikonę jako cel");
                g.state.plants[2].planted = true; g.state.plants[2].growth = 1f; g.state.plants[2].moisture = 50f;
                g.RefreshState(); g.HarvestSelected();
                yield return new WaitForSecondsRealtime(1.05f);
                Sprawdz(dok.PrzyjeciaPlonow == dostawy + 1, "Po włączeniu doku kolejny zbiór znów otrzymuje jedno +n");
            }
            finally { lot.Cancel(); dok.enabled = wlaczony; g.state = JsonUtility.FromJson<UnityGardenSave>(zapis); g.RefreshState(); g.SelectBed(wybrana); }
        }

        void SprawdzSadzenieZapasu(MapaGra gra, NativeGarden g)
        {
            string poprzedni = JsonUtility.ToJson(g.state);
            int wybrana = g.SelectedBed;
            try
            {
                foreach (var zapas in g.state.stock) zapas.seeds = 0;
                g.state.plants[0].planted = false; g.state.plants[0].growth = 0;
                g.state.coins = 0; g.RefreshState(); g.SelectBed(0);
                Sprawdz(g.ChangeSelectedSpecies("tulip"), "Test zapasu wybiera tulipan na pustej rabacie");
                g.AddSeeds("tulip", 1); g.AddSeeds("radish", 1); g.RefreshState();
                Sprawdz(g.PlantingSpecies(0) == "tulip" && g.PlantingCost(0) == 0 && gra.NapisNadRabata(0).Contains(g.RuleForSpecies("tulip").name),
                    "Posadz zapowiada gatunek rabaty z zapasu bez zakupu i bez monet");
                g.HarvestSelected();
                Sprawdz(g.state.plants[0].planted && g.state.plants[0].species == "tulip" && g.SeedCount("tulip") == 0 && g.SeedCount("radish") == 1 && g.state.coins == 0,
                    "Posadz zuzywa najpierw tulipan rabaty i zachowuje inne kupione nasiona");
                g.state.plants[0].planted = false; g.state.plants[0].growth = 0; g.RefreshState();
                Sprawdz(g.PlantingSpecies(0) == "radish" && g.PlantingCost(0) == 0 && gra.NapisNadRabata(0).Contains(g.RuleForSpecies("radish").name),
                    "Bez zapasu tulipana dymek zapowiada kupiona rzodkiewke");
                g.HarvestSelected();
                var zapis = new GardenSaveRepository(g.SaveProfilePath).Load();
                Sprawdz(g.state.plants[0].planted && g.state.plants[0].species == "radish" && g.SeedCount("radish") == 0 && g.state.coins == 0
                    && zapis != null && zapis.plants[0].planted && zapis.plants[0].species == "radish" && zapis.coins == 0,
                    "Posadz sadzi inny zapas bez dodatkowej oplaty i zapisuje prawdziwy gatunek");
            }
            finally { g.state = JsonUtility.FromJson<UnityGardenSave>(poprzedni); g.RefreshState(); g.SelectBed(wybrana); }
        }

        void SprawdzWymianeHaliny(NativeGarden g)
        {
            var prosby = g.neighborOrders;
            string poprzednie = JsonUtility.ToJson(prosby.Orders);
            int monety = g.state.coins, punkty = g.TotalWisdomPoints;
            try
            {
                g.state.neighborOrders.nextSwapAtMs = 0;
                double teraz = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                var nowa = prosby.Swap(teraz);
                double termin = g.state.neighborOrders.nextSwapAtMs;
                int seq = g.state.neighborOrders.seq;
                Sprawdz(nowa != null && termin == teraz + GardenNeighborOrders.SwapCooldownMs && g.state.coins == monety && g.TotalWisdomPoints == punkty,
                    "Pierwsza wymiana Haliny jest bezplatna i zapisuje 30 minut oczekiwania");
                Sprawdz(prosby.Swap(teraz + 1) == null && prosby.Swap(termin - 1) == null && g.state.neighborOrders.seq == seq && prosby.Current.id == nowa.id,
                    "Bezposrednie ponowienie wymiany przed terminem nie losuje nowej prosby");
                g.ShowTab(4); g.journal.Refresh();
                Sprawdz(!g.journal.swapButton.interactable && g.journal.swapButton.GetComponentInChildren<UnityEngine.UI.Text>().text.Contains("Wymiana za"),
                    "Panel Haliny pokazuje czas do nastepnej bezplatnej wymiany i blokuje przycisk");
                var zapis = new GardenSaveRepository(g.SaveProfilePath).Load();
                Sprawdz(zapis != null && zapis.neighborOrders.nextSwapAtMs == termin && zapis.neighborOrders.seq == seq,
                    "Oczekiwanie na wymiane prosby Haliny przetrwa odczyt zapisu");
                var kolejna = prosby.Swap(termin);
                Sprawdz(kolejna != null && kolejna.id == seq + 1 && g.state.neighborOrders.nextSwapAtMs == termin + GardenNeighborOrders.SwapCooldownMs
                    && g.state.coins == monety && g.TotalWisdomPoints == punkty,
                    "Dokladnie po 30 minutach mozna wymienic jedna prosbe bez oplaty ani dodatkowych punktow");
            }
            finally { g.state.neighborOrders = JsonUtility.FromJson<GardenNeighborOrderState>(poprzednie); g.RefreshState(); g.CloseSheet(); }
        }

        // Rytm dnia (23.10.2026): prezent dnia (raz na 20 h, od rozdziału 1, zapis i karta MapaNagroda) i świeży plon
        // długiej uprawy (róża 5 h: zbiór minutę po dojrzeniu o stopień lepszy, po 3 h zwykły). Na kopii stanu: monety,
        // nasiona, Kronika i rabata wracają po kontroli, a karty nie zostają w kolejce.
        IEnumerator SprawdzRytmDnia(MapaGra gra, NativeGarden g, Camera cam)
        {
            string poprzedni = JsonUtility.ToJson(g.state);
            int wybrana = g.SelectedBed;
            try
            {
                double teraz = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                g.state.story.chapter = Mathf.Max(1, g.state.story.chapter);
                g.state.lastDailyGiftAtMs = 0;
                int monety = g.state.coins, karty = gra.Nagroda ? gra.Nagroda.Oczekujace : 0;
                var prezent = g.TryClaimDailyGift(teraz);
                Sprawdz(prezent != null && g.state.coins == monety + prezent.coins && prezent.coins == GardenDailyGift.Coins(g.WisdomLevel)
                    && (prezent.seeds == 0 || g.OwnedSeedCount(prezent.species) >= prezent.seeds) && g.state.lastDailyGiftAtMs == teraz,
                    $"Prezent dnia: +{prezent?.coins} monet, nasiona {prezent?.species} x{prezent?.seeds}, czas odbioru w zapisie");
                Sprawdz(g.TryClaimDailyGift(teraz + 60000) == null && g.TryClaimDailyGift(teraz + GardenDailyGift.CooldownMs - 1) == null,
                    "Drugi prezent dnia dopiero po 20 h od odbioru");
                var zapis = new GardenSaveRepository(g.SaveProfilePath).Load();
                Sprawdz(zapis != null && zapis.lastDailyGiftAtMs == teraz && zapis.dailyGifts == g.state.dailyGifts,
                    "Odbior prezentu dnia przetrwa odczyt zapisu");
                Sprawdz(gra.Nagroda && gra.Nagroda.Oczekujace + (gra.Nagroda.Widoczna ? 1 : 0) > karty,
                    "Prezent dnia czeka na swoja karte w MapaNagroda");
                // Karta po locie monet i chwili spokoju; wcześniejsze karty z kolejki zamykamy.
                float limit = Time.realtimeSinceStartup + 12f;
                while (gra.Nagroda && !gra.Nagroda.PokazujePrezent && Time.realtimeSinceStartup < limit)
                {
                    if (gra.Nagroda.Widoczna && gra.Nagroda.WiekPokazu > 0.7f) gra.Nagroda.Zamknij();
                    yield return null;
                }
                yield return new WaitForSecondsRealtime(0.9f);
                Sprawdz(gra.Nagroda && gra.Nagroda.PokazujePrezent && gra.Nagroda.PaczkiWidoczne == Mathf.Min(3, prezent?.seeds ?? 0),
                    $"Karta „Prezent na dzis” z paczkami nasion ({gra.Nagroda?.PaczkiWidoczne})");
                Kadr(cam, "12-prezent-dnia");

                int i = -1;
                for (int k = 0; k < g.beds.Length && k < g.state.plants.Length; k++)
                    if (gra.Rabata(k) && gra.Rabata(k).Aktywna && k != g.WorkingBed) { i = k; break; }
                Sprawdz(i >= 0, "Rabata do kontroli swiezego plonu");
                if (i < 0) yield break;
                var rule = g.RuleForSpecies("rose");
                string Zbierz(double dojrzala, out bool swiezy, out double zostalo, out string bazowa)
                {
                    var p = g.state.plants[i];
                    p.planted = false; g.SelectBed(i);
                    bool zmiana = g.ChangeSelectedSpecies("rose");
                    p.planted = true; p.growth = 1f; p.gift = p.weak = p.nibbled = p.hardened = false; p.careTracked = true; p.stressTotal = 0;
                    // Cykl z jakością bazową poniżej „wyborny”, żeby podbicie stopnia było widać (grand zostaje grand).
                    p.cycleId = 900001;
                    while (GardenCultivationRules.RollHarvest(g.state.seed, p.cycleId, rule.yieldMin, rule.yieldMax, rule.tolerance, 0).quality == "grand") p.cycleId++;
                    p.readyAtMs = dojrzala;
                    bazowa = GardenCultivationRules.RollHarvest(g.state.seed, p.cycleId, rule.yieldMin, rule.yieldMax, rule.tolerance, 0).quality;
                    zostalo = g.FreshHarvestRemainingMs(i);
                    g.HarvestSelected();
                    swiezy = g.LastHarvestFresh;
                    return zmiana && g.LastHarvest.species == "rose" ? g.LastHarvest.quality : null;
                }
                double teraz2 = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                string jakosc = Zbierz(teraz2 - 60000, out bool swiezy1, out double zostalo1, out string bazowa1);
                Sprawdz(swiezy1 && bazowa1 != "grand" && jakosc == GardenCultivationRules.HigherQuality(bazowa1) && zostalo1 > GardenCultivationRules.FreshWindowMs - 180000,
                    $"Swiezy plon: roza zebrana minute po dojrzeniu {bazowa1} -> {jakosc}, karta: {zostalo1 / 60000:0} min");
                jakosc = Zbierz(teraz2 - 3 * 3600000.0, out bool swiezy2, out double zostalo2, out string bazowa2);
                Sprawdz(!swiezy2 && jakosc == bazowa2 && zostalo2 < 0, $"Po 3 h od dojrzenia zwykly plon bez kary: {bazowa2} -> {jakosc}");
            }
            finally
            {
                if (gra.Nagroda) gra.Nagroda.Przerwij();
                JsonUtility.FromJsonOverwrite(poprzedni, g.state);
                g.RefreshState(); g.SelectBed(wybrana); g.CloseSheet();
            }
        }

        // Tablica 3 próśb (23.10.2026): od rozdziału 3 Basia (4–6 kwiatów) i Zdzisław (1–2 z najdłuższych upraw) obok
        // Haliny, której prośba i kolejność losowania się nie zmieniają. Wymiana co 30 min osobno, oddanie płaci raz,
        // zakładki w „Okolicy” przełączają kartę. Na kopii stanu, jak SprawdzWymianeHaliny.
        IEnumerator SprawdzTabliceProsb(MapaGra gra, NativeGarden g, Camera cam)
        {
            string poprzedni = JsonUtility.ToJson(g.state);
            var prosby = g.neighborOrders;
            try
            {
                double teraz = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                g.state.story.chapter = Mathf.Min(2, g.state.story.chapter);
                g.state.neighborOrders.others = System.Array.Empty<GardenNeighborOrder>();
                g.RefreshState();
                Sprawdz(!prosby.BoardOpen && prosby.SlotOrder(1) == null && g.state.neighborOrders.others.Length == 0,
                    "Tablica prosb zamknieta przed rozdzialem 3: tylko Halina");
                var halina = JsonUtility.ToJson(g.state.neighborOrders.current);
                int seq = g.state.neighborOrders.seq;
                g.state.story.chapter = GardenNeighborOrders.BoardChapter;
                g.RefreshState();
                var basia = prosby.SlotOrder(1); var zdzislaw = prosby.SlotOrder(2);
                var kwiaty = new List<PlantRule>();
                foreach (string id in new[] { "daisy", "pansy", "sunflower", "tulip", "lavender", "rose" })
                    if (g.CanGrowSpecies(id) && g.RuleForSpecies(id) != null) kwiaty.Add(g.RuleForSpecies(id));
                kwiaty.Sort((a, b) => b.growMinutes.CompareTo(a.growMinutes));
                bool dlugi = zdzislaw != null && kwiaty.FindIndex(r => r.id == zdzislaw.itemId) is int miejsce && miejsce >= 0 && miejsce < 3;
                Sprawdz(basia != null && basia.resident == "basia" && basia.count >= 4 && basia.count <= 6
                    && basia.reward == (int)System.Math.Floor(System.Math.Max(1, g.RuleForSpecies(basia.itemId).productPrice) * basia.count * GardenNeighborOrders.BasiaRate + .5) + 2,
                    $"Basia prosi o {basia?.count} x {basia?.itemId} za {basia?.reward} monet (cena x1,8)");
                Sprawdz(zdzislaw != null && zdzislaw.resident == "zdzislaw" && zdzislaw.count >= 1 && zdzislaw.count <= 2 && dlugi
                    && zdzislaw.reward == (int)System.Math.Floor(System.Math.Max(1, g.RuleForSpecies(zdzislaw.itemId).productPrice) * zdzislaw.count * GardenNeighborOrders.ZdzislawRate + .5) + 5,
                    $"Zdzislaw prosi o {zdzislaw?.count} x {zdzislaw?.itemId} (jedna z 3 najdluzszych upraw) za {zdzislaw?.reward} monet");
                Sprawdz(JsonUtility.ToJson(g.state.neighborOrders.current) == halina && g.state.neighborOrders.seq == seq,
                    "Prosba Haliny i kolejnosc jej losowania bez zmian po otwarciu tablicy");

                int idBasi = basia.id;
                var wymiana = prosby.SwapSlot(1, teraz);
                Sprawdz(wymiana != null && wymiana.id != idBasi && wymiana.nextSwapAtMs == teraz + GardenNeighborOrders.SwapCooldownMs
                    && prosby.SwapSlot(1, teraz + 1) == null && JsonUtility.ToJson(g.state.neighborOrders.current) == halina,
                    "Wymiana prosby Basi: bezplatna raz na 30 min, osobno od Haliny");
                basia = prosby.SlotOrder(1);
                int monety = g.state.coins, wykonane = g.state.neighborOrders.othersDone;
                var postep = g.LastProgression;
                g.AddProducts(basia.itemId, basia.count);
                bool oddane = prosby.FulfillSlot(1, teraz);
                // +15 Mądrości może dać awans z premią L×5: liczymy ją osobno.
                int premia = !ReferenceEquals(g.LastProgression, postep) && g.LastProgression != null ? g.LastProgression.coins : 0;
                Sprawdz(oddane && g.state.coins == monety + basia.reward + premia && g.state.neighborOrders.othersDone == wykonane + 1
                    && prosby.SlotOrder(1) != null && prosby.SlotOrder(1).id != basia.id && !prosby.FulfillSlot(1, teraz)
                    && prosby.SlotOrder(1).nextSwapAtMs == teraz + GardenNeighborOrders.SwapCooldownMs,
                    $"Oddanie kwiatow Basi placi raz {basia.reward} monet, nowa prosba zachowuje termin wymiany");
                var zapis = new GardenSaveRepository(g.SaveProfilePath).Load();
                Sprawdz(zapis != null && zapis.neighborOrders.others.Length == 2 && zapis.neighborOrders.othersDone == wykonane + 1,
                    "Prosby Basi i Zdzislawa przetrwaja odczyt zapisu");

                g.ShowTab(4);
                yield return null;
                var tablica = gra.Tablica;
                Sprawdz(tablica && tablica.Widoczne && tablica.Zakladka(2), "Okolica: zakladki Halina, Basia, Zdzislaw od rozdzialu 3");
                if (tablica && tablica.Zakladka(2)) tablica.Zakladka(2).onClick.Invoke();
                yield return null;
                Sprawdz(g.journal.heading.text == GardenNeighborOrders.Heading(2) && g.journal.orderTitle.text.Contains(prosby.ItemNameFor(2))
                    && g.journal.orderReward.text.Contains(prosby.SlotOrder(2).reward.ToString()),
                    $"Zakladka Zdzislawa pokazuje jego prosbe: {g.journal.orderTitle.text}");
                Kadr(cam, "13-tablica-prosb");
                if (tablica && tablica.Zakladka(0)) tablica.Zakladka(0).onClick.Invoke();
                yield return null;
                Sprawdz(g.journal.heading.text == GardenNeighborOrders.Heading(0) && prosby.Selected == 0, "Zakladka Haliny wraca do jej prosby");
            }
            finally
            {
                prosby.Selected = 0;
                if (gra.Nagroda) gra.Nagroda.Przerwij();
                JsonUtility.FromJsonOverwrite(poprzedni, g.state);
                g.RefreshState(); g.CloseSheet();
            }
        }

        // B1/B2: dla każdego gatunku podpowiedź „Podlej” od świeżego sadzenia nie przelewa ponad maksimum
        // (chyba że ziemia jest sucha), a po odsączeniu nie wraca w pętli Podlej↔Odsącz.
        void SprawdzRegulePodlewania(NativeGarden g)
        {
            int gatunki = 0;
            var zle = new List<string>();
            foreach (var wpis in g.speciesCatalog ? g.speciesCatalog.entries : new GardenSpeciesVisual[0])
            {
                var rule = wpis?.rule;
                if (rule == null || rule.moistureMax <= 0f) continue;
                gatunki++;
                float m = (float)GardenCultivationRules.DefaultPlantMoisture;
                for (int k = 0; k < 6; k++)
                {
                    if (!NativeGarden.NeedsWater(m, rule)) break;
                    bool sucha = m < rule.moistureMin;
                    m = Mathf.Min(100f, m + (float)GardenCultivationRules.WaterDose);
                    if (m > rule.moistureMax && !sucha) zle.Add(rule.id + " przelanie z podpowiedzi");
                }
                if (NativeGarden.NeedsWater((float)GardenCultivationRules.DrainTarget(rule.moistureMax), rule)
                    && GardenCultivationRules.DrainTarget(rule.moistureMax) + GardenCultivationRules.WaterDose > rule.moistureMax)
                    zle.Add(rule.id + " petla Podlej-Odsacz");
            }
            Sprawdz(gatunki >= 20 && zle.Count == 0, $"Regula podlewania: {gatunki} gatunkow bez przelania z podpowiedzi i bez petli ({string.Join(", ", zle)})");
        }

        void SprawdzNapraweCzasuIKrolika(NativeGarden g)
        {
            double teraz = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var maly = GardenCultivationRules.PlanAdvance(teraz + 600000, teraz);
            var duzy = GardenCultivationRules.PlanAdvance(teraz + 600001, teraz);
            Sprawdz(!maly.repairFutureClock && maly.steps == 0 && duzy.repairFutureClock && duzy.steps == 0,
                "Zegar: dokladnie 10 minut czeka, ponad 10 minut naprawia bez nagrody wzrostu");
            var proba = JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(g.state));
            double przyszlosc = teraz + 660000;
            proba.clock.lastSimAtMs = proba.clock.lastSeenAtMs = przyszlosc;
            proba.wellReadyAtMs = przyszlosc + 60000;
            proba.lastGuestAtMs = przyszlosc - 60000;
            proba.weatherHistory = new GardenWeatherHistory();
            proba.plants[0].planted = true; proba.plants[0].growth = .4f; proba.plants[0].moisture = 40f;
            proba.plants[0].plantedAtMs = przyszlosc;
            GardenCultivationClock.Observe(proba, przyszlosc, przyszlosc + 10000, GardenCultivationClock.FallbackWeather);
            var naprawa = GardenCultivationClock.Advance(proba, g.RuleForSpecies, teraz);
            Sprawdz(naprawa.clockRepaired && naprawa.steps == 0 && proba.clock.lastSimAtMs == teraz
                && proba.plants[0].growth == .4f && proba.plants[0].moisture == 40f && proba.plants[0].plantedAtMs == teraz
                && proba.wellReadyAtMs == teraz + 60000 && proba.lastGuestAtMs == teraz - 60000
                && proba.weatherHistory.intervals.Length == 0,
                "Naprawa zegara przesuwa studnie, odbior krolika i date sadzenia bez wzrostu ani przyszlej pogody");
            var dalej = GardenCultivationClock.Advance(proba, g.RuleForSpecies, teraz + 5000);
            Sprawdz(dalej.steps == 1 && proba.plants[0].growth > .4f, "Po naprawie ogrod rosnie od nastepnego kroku 5 s");
            double granica = System.Math.Floor(teraz / GardenCultivationRules.GuestCooldownMs) * GardenCultivationRules.GuestCooldownMs;
            double odbior = granica - 60000;
            Sprawdz(GardenCultivationRules.GuestAvailable(0, teraz) && !GardenCultivationRules.GuestAvailable(odbior, granica)
                && !GardenCultivationRules.GuestAvailable(odbior, odbior + GardenCultivationRules.GuestCooldownMs - 1)
                && GardenCultivationRules.GuestAvailable(odbior, odbior + GardenCultivationRules.GuestCooldownMs),
                "Krolik: nowy profil od razu, kolejne nagrody po pelnych 2 h (11:59/12:00 zablokowane)");
            proba.lastGuestAtMs = 0; proba.rainRewardWindow = (long)(granica / GardenCultivationRules.GuestCooldownMs) - 1;
            GardenCultivationClock.Ensure(proba, granica + 60000);
            GardenCultivationClock.Ensure(proba, granica + 120000);
            var odczyt = JsonUtility.FromJson<UnityGardenSave>(JsonUtility.ToJson(proba));
            Sprawdz(odczyt.lastGuestAtMs == granica && odczyt.rainRewardWindow == -1
                && !GardenCultivationRules.GuestAvailable(odczyt.lastGuestAtMs, granica + 60000),
                "Stary zapis okna krolika migruje raz konserwatywnie i zachowuje nowy czas w JSON");
        }

        // Etap 4 T13 + T14: pierwsza sprzedaz odbywa sie na straganie Basi, nie bezimiennym „sprzedaj wszystko”.
        // Koszyk -> „Na stragan” -> wybrana partia, liczba i kwota przed potwierdzeniem -> Sprzedaj (NativeGarden.SellAtStall:
        // jedna oplata, zapis). Anuluj nic nie sprzedaje, podwojne dotkniecie i nieaktualna oferta nie placa drugi raz.
        IEnumerator SprawdzStragan(MapaGra gra, NativeGarden g, Camera cam)
        {
            int monetyZapas = g.state.coins;
            long wartosc = g.InventoryValue();
            Sprawdz(wartosc > 0, "Po pierwszym zbiorze koszyk ma plony do sprzedazy (" + wartosc + " monet)");
            if (wartosc <= 0) yield break;
            g.state.coins = 10;
            g.RefreshState();   // licznik HUD zgodny z ustawionym stanem testu
            yield return null;
            yield return null;
            Sprawdz(gra.WskazanyCel == "koszyk" && gra.WskaznikUiWidoczny && gra.CelWskaznikaUi == (RectTransform)g.journal.basketButton.transform,
                "Przed pierwsza sprzedaza wskazanie prowadzi do prawdziwego przycisku Koszyka: " + gra.WskazanyCel);
            Sprawdz(gra.WskaznikWKadrze(), "Etykieta „Sprzedaj plony” stoi w kadrze (pod plecakiem w górnym pasku, nie nad krawędzią ekranu)");
            Kadr(cam, "06b-wskazanie-koszyka");
            g.journal.basketButton.onClick.Invoke();
            yield return null;
            yield return null;
            var napis = g.sellButton.GetComponentInChildren<UnityEngine.UI.Text>(true);
            Sprawdz(g.sheet.activeSelf && g.sellButton.gameObject.activeInHierarchy && gra.WskazanyCel == "sprzedaj"
                && gra.CelWskaznikaUi == (RectTransform)g.sellButton.transform && napis && napis.text == "Na stragan",
                "W Koszyku przycisk sprzedazy prowadzi „Na stragan” i ma wskazanie: " + gra.WskazanyCel);
            Sprawdz(gra.WskaznikUiWidoczny && !gra.WskaznikZaslaniaPrzycisk(),
                "Etykieta wskazania w Koszyku nie zaslania innego przycisku (np. „Ułóż bukiet”)");
            Kadr(cam, "06c-wskazanie-straganu");
            int monety0 = g.state.coins, akcje0 = g.CompletedActions;
            g.sellButton.onClick.Invoke();
            yield return null;
            var st = gra.Stragan;
            Sprawdz(st && st.Otwarty && !g.sheet.activeSelf && g.state.coins == monety0 && g.InventoryValue() == wartosc && g.CompletedActions == akcje0,
                "„Na stragan” otwiera panel straganu Basi i niczego nie sprzedaje bez potwierdzenia");
            if (!st || !st.Otwarty) yield break;
            yield return new WaitForSeconds(0.45f);
            var oferta = st.Oferta;
            Sprawdz(oferta.Valid && oferta.count == oferta.available && st.LiczbaKart >= 1
                && st.TekstOferty.Contains(oferta.count + " × " + oferta.unitPrice + " = " + oferta.total),
                $"Stragan pokazuje wybrana partie, liczbe i kwote przed sprzedaza ({st.LiczbaKart} kart): {st.TekstOferty}");
            Sprawdz(gra.WskazanyCel == "stragan-sprzedaj" && gra.CelWskaznikaUi == (RectTransform)st.PrzyciskSprzedaj.transform,
                "Wskazanie samouczka stoi nad „Sprzedaj” w straganie: " + gra.WskazanyCel);
            var bledyUkladu = st.SprawdzUklad(2.625f / Mathf.Max(0.0001f, st.Kanwa.scaleFactor));
            Sprawdz(bledyUkladu.Length == 0, "Uklad straganu 1080x2340: karty >= 52 dp, przyciski >= 48 dp, arkusz nie zaslania straganu i Basi"
                + (bledyUkladu.Length > 0 ? ": " + string.Join("; ", bledyUkladu) : ""));
            Kadr(cam, "06d-stragan-oferta");

            st.PrzyciskAnuluj.onClick.Invoke();
            yield return null;
            Sprawdz(!st.Otwarty && g.state.coins == monety0 && g.InventoryValue() == wartosc && g.CompletedActions == akcje0,
                "Anuluj zamyka stragan bez sprzedazy (monety i koszyk bez zmian)");
            gra.OtworzStragan();
            yield return null;
            oferta = st.Oferta;
            if (oferta.count > 1)
            {
                st.PrzyciskMniej.onClick.Invoke();
                Sprawdz(st.Oferta.count == oferta.count - 1 && st.Oferta.total == (long)(oferta.count - 1) * oferta.unitPrice,
                    $"Przycisk − zmniejsza liczbe i kwote ({st.Oferta.count} szt., {st.Oferta.total} monet)");
                st.PrzyciskWszystkie.onClick.Invoke();
            }
            oferta = st.Oferta;
            int sztukPrzed = g.ProductCount(oferta.selection), akcje = g.CompletedActions, wykonane = gra.WykonaneAkcje;
            long oczekiwane = monety0 + oferta.total;
            st.PrzyciskSprzedaj.onClick.Invoke();
            st.PrzyciskSprzedaj.onClick.Invoke();
            yield return null;
            var zapis = new GardenSaveRepository(g.SaveProfilePath).Load();
            Sprawdz(g.state.coins == oczekiwane && g.ProductCount(oferta.selection) == sztukPrzed - oferta.count
                && g.CompletedActions == akcje + 1 && gra.WykonaneAkcje == wykonane + 1 && st.OstatniaUdana && st.OstatniaPierwsza,
                $"Sprzedaz Basi: {monety0} → {g.state.coins} monet (oczekiwane {oczekiwane}) raz mimo podwojnego dotkniecia");
            Sprawdz(zapis != null && zapis.coins == g.state.coins && zapis.stall != null && zapis.stall.firstSale && zapis.stall.served == 1
                && zapis.stall.coinsEarned == oferta.total,
                "Zapis na dysku po sprzedazy: monety i stragan (pierwsza sprzedaz, 1 klientka, zarobek)");
            Sprawdz(st.AktywneMonety > 0, "Monety sprzedazy leca do licznika HUD (" + st.AktywneMonety + ")");
            Sprawdz(g.statusLabel && g.statusLabel.text.Contains(MapaGra.CenaPierwszejPary + " monet"),
                "Po pierwszej sprzedazy podpowiedz pierwszej rozbudowy (Rabaty 7-8, 40 monet): " + (g.statusLabel ? g.statusLabel.text : ""));
            Sprawdz(!g.SellAtStall(oferta, null, out _) && g.state.coins == oczekiwane,
                "Nieaktualna oferta (ponowne potwierdzenie tej samej) nie placi drugi raz");
            Sprawdz(!st.MaWybor, "Po sprzedazy wybor partii znika - kolejna sprzedaz wymaga nowego wyboru");
            yield return new WaitForSeconds(0.25f);
            // Bot pierwszych minut (22.10.2026): po sprzedaży wszystkiego stragan „Spiżarnia jest pusta” milczał, a dalszy
            // krok (Rabaty 7–8) czekał pod nim. Teraz wskazanie prowadzi do ×.
            Sprawdz(g.InventoryValue() > 0 || g.state.coins < MapaGra.CenaPierwszejPary
                || gra.WskazanyCel == "stragan-zamknij" && st.CelWskazowki == (RectTransform)st.PrzyciskZamknij.transform,
                "Po sprzedazy wszystkich plonow wskazanie prowadzi do × straganu (dalej Rabaty 7-8): " + gra.WskazanyCel
                + " (plony za " + g.InventoryValue() + " monet)");
            Kadr(cam, "06e-stragan-po-sprzedazy");
            // Kontrolowany dodatkowy plon zapewnia druga transakcje takze po minimalnym zbiorze.
            g.AddProducts(oferta.selection.species, 2);
            gra.OtworzStragan(); // to samo otwarte okno nie rozpoczyna nowej wizyty
            st.PokazZakladke(false);
            st.PokazZakladke(true);
            Sprawdz(g.state.stall.served == 1, "Samo otwarcie i przelaczanie Kup/Sprzedaj nie nalicza klientow");
            if (st.LiczbaKart > 0)
            {
                yield return new WaitForSeconds(0.3f);
                st.Karta(0).onClick.Invoke();
                var druga = st.Oferta;
                int m2 = g.state.coins;
                st.PrzyciskSprzedaj.onClick.Invoke();
                yield return null;
                Sprawdz(druga.Valid && g.state.coins == m2 + druga.total && st.OstatniaUdana && !st.OstatniaPierwsza && g.state.stall.served == 1,
                    $"Druga sprzedaz w tej samej wizycie: +{druga.total} monet, jedna klientka i jedna pierwsza sprzedaz");
            }
            else Sprawdz(false, "Druga partia jest dostepna w tej samej wizycie");
            st.Zamknij();
            g.AddProducts(oferta.selection.species, 1);
            gra.OtworzStragan();
            // Strażnik podwójnego dotyku straganu trwa 0,45 s także po zamknięciu okna.
            yield return new WaitForSeconds(0.5f);
            if (st.LiczbaKart > 0) st.Karta(0).onClick.Invoke();
            var trzecia = st.Oferta;
            int monetyTrzeciej = g.state.coins;
            st.PrzyciskSprzedaj.onClick.Invoke();
            Sprawdz(trzecia.Valid && st.OstatniaUdana && g.state.coins == monetyTrzeciej + trzecia.total && g.state.stall.served == 2 && !st.OstatniaPierwsza,
                $"Zamkniecie i nowe otwarcie straganu: kolejna udana sprzedaz liczy nowa klientke i placi pelna kwote (oferta={trzecia.Valid}, sprzedaż={st.OstatniaUdana}, monety={g.state.coins}/{monetyTrzeciej + trzecia.total}, klienci={g.state.stall.served})");
            st.Zamknij();
            yield return null;
            yield return null;
            Sprawdz(g.state.coins < MapaGra.CenaPierwszejPary ? gra.WskazanyCel != "stragan-sprzedaj" : gra.WskazanyCel == "m01",
                "Po pierwszej sprzedazy wskazanie prowadzi do pierwszej rozbudowy (gdy stac): " + gra.WskazanyCel);
            Sprawdz(!gra.WskaznikUiWidoczny || gra.WskazanyCel == "koszyk" || gra.WskazanyCel == "kronika",
                "Etykieta straganu znika po zamknieciu (zostaje tylko Koszyk albo odbiór rozdziału Kroniki): " + gra.WskazanyCel);

            // Basia zza plotu: dotyk postaci na mapie otwiera stragan.
            MapaNpc basia = null;
            foreach (var n in FindObjectsByType<MapaNpc>(FindObjectsSortMode.None)) if (n.otwieraStragan) basia = n;
            var dotyk = gra.GetComponent<MapaDotyk>();
            if (basia && basia.Postac && dotyk)
            {
                var kam = FindAnyObjectByType<MapaKamera>();
                kam.PokazPunkt(basia.Postac.position, 1.6f);
                yield return new WaitForSeconds(0.5f);
                var punktBasi = (Vector2)basia.Postac.position + Vector2.up * 0.1f;
                foreach (var n in FindObjectsByType<MapaNpc>(FindObjectsSortMode.None))
                    raport.AppendLine($"NPC przy dotyku Basi: {n.DiagnostykaRuchu()}, trafienie={n.Zawiera(punktBasi)}, punkt={punktBasi.ToString("F5")}");
                Sprawdz(dotyk.TrafionaPostac(punktBasi) == basia, "Nakładający się dotyk wybiera Basię przy jej środku, niezależnie od kolejności NPC");
                bool trafiona = dotyk.Obsluz(punktBasi);
                yield return new WaitForSeconds(0.3f);
                Sprawdz(trafiona && st.Otwarty && st.Klient == GardenStall.FirstCustomer, "Dotyk Basi na mapie otwiera jej stragan");
                Kadr(cam, "06f-stragan-z-mapy");
                st.Zamknij();
                kam.UstawOgrod(true);
                yield return new WaitForSeconds(0.3f);
            }
            else Sprawdz(false, "Basia z flaga otwieraStragan jest na mapie");

            // Zakladka „Kup” (Pan Jan, wyglad R04): prawdziwy zakup nasion z katalogu gry, raz mimo podwojnego dotkniecia.
            g.state.coins = Mathf.Max(g.state.coins, 500);
            g.RefreshState();
            gra.OtworzStragan(GardenStall.FirstCustomer, false);
            yield return null;
            Sprawdz(st.Otwarty && !st.Sprzedaz && st.LiczbaKart > 0 && st.WybranyGatunek != null,
                $"Zakladka Kup pokazuje nasiona z katalogu ({st.LiczbaKart} kart), wybrane na start: {st.WybranyGatunek}");
            // Pierwsze płatne nasiona (stokrotka jest gratis): dotyk karty wybiera towar.
            for (int i = 0; i < st.LiczbaKart; i++)
            {
                st.Karta(i).onClick.Invoke();
                var r = st.WybranyGatunek != null ? g.RuleForSpecies(st.WybranyGatunek) : null;
                if (r != null && r.seedPrice > 0) break;
            }
            yield return null;
            string gat = st.WybranyGatunek;
            var regula = gat != null ? g.RuleForSpecies(gat) : null;
            Sprawdz(regula != null && regula.seedPrice > 0, $"Dotyk karty wybiera płatne nasiona: {regula?.name} za {regula?.seedPrice}");
            if (regula != null)
            {
                int monetyKup = g.state.coins, nasiona = g.SeedCount(gat), akcjeKup = gra.WykonaneAkcje;
                st.PrzyciskGlowny.onClick.Invoke();
                st.PrzyciskGlowny.onClick.Invoke();
                yield return null;
                Sprawdz(g.state.coins == monetyKup - regula.seedPrice && g.SeedCount(gat) == nasiona + 1 && gra.WykonaneAkcje == akcjeKup + 1,
                    $"Kup u Pana Jana: {regula.name} za {regula.seedPrice} monet, jedna paczka mimo podwojnego dotkniecia");
                var zapisKup = new GardenSaveRepository(g.SaveProfilePath).Load();
                Sprawdz(zapisKup != null && zapisKup.coins == g.state.coins, "Zakup nasion na straganie zapisany na dysku");
                yield return new WaitForSeconds(0.3f);
                Kadr(cam, "06g-stragan-kup");
            }
            st.PrzyciskZamknij.onClick.Invoke();
            yield return null;
            Sprawdz(!st.Otwarty, "Koralowe X zamyka stragan");
            // B7: nasiona innego gatunku niż wybrana rabata — „Posadź” użyje dozwolonego zapasu.
            if (regula != null && gat != g.state.plants[g.SelectedBed].species)
                Sprawdz(g.statusLabel.text.Contains("Spiżarni") && g.statusLabel.text.Contains("Posadź"),
                    "Po zakupie nasion innego gatunku podpowiedz, jak ich uzyc: " + g.statusLabel.text);
            g.state.coins = Mathf.Max(g.state.coins, monetyZapas);
            gra.ZglosAktywnosc();
        }

        void Koniec()
        {
            Sukces = bledy.Count == 0;
            raport.AppendLine($"Czas scenariusza: {Time.realtimeSinceStartup - czasStartu:F2} s");
            raport.AppendLine(Sukces ? "WYNIK: PASS" : $"WYNIK: FAIL ({bledy.Count})");
            File.WriteAllText(Path.Combine(katalog, "wynik.txt"), raport.ToString());
            Gotowe = true;
        }

        RenderTexture ekran;

        // Spis HUD (ścieżka, aktywność, kotwice, pozycja, rozmiar, komponenty) — do przeglądu układu bez Edytora.
        void ZapiszHierarchieHud(NativeGarden g)
        {
            if (!g || !g.hud) return;
            var sb = new StringBuilder();
            void Wypisz(Transform t, string sciezka)
            {
                string p = sciezka.Length > 0 ? sciezka + "/" + t.name : t.name;
                if (t is RectTransform rt)
                {
                    var typy = new List<string>();
                    foreach (var c in t.GetComponents<Component>()) if (c && !(c is RectTransform) && !(c is CanvasRenderer)) typy.Add(c.GetType().Name);
                    var tekst = t.GetComponent<UnityEngine.UI.Text>();
                    sb.AppendLine($"{(t.gameObject.activeInHierarchy ? "+" : "-")} {p} | a {rt.anchorMin}-{rt.anchorMax} pos {rt.anchoredPosition} size {rt.sizeDelta} rect {rt.rect.size} | {string.Join(",", typy)}"
                        + (tekst ? " | \"" + tekst.text.Replace("\n", "\\n") + "\" " + tekst.fontSize : ""));
                }
                foreach (Transform c in t) Wypisz(c, p);
            }
            Wypisz(g.hud.transform, "");
            File.WriteAllText(Path.Combine(katalog, "hud.txt"), sb.ToString());
        }

        // Dok 5 wejść (19.10): Ogród, Sklep (stragan Kup), Spiżarnia (Koszyk), Urządź (okienko + rozbudowa), Okolica;
        // Kronika ze skrótu przy pasku. Każde wejście otwiera właściwy ekran, a kolejność od lewej jest zgodna z decyzją.
        IEnumerator SprawdzDok(MapaGra gra, Camera cam)
        {
            var ogrod = gra.Ogrod;
            var wejscia = new Dictionary<string, UnityEngine.UI.Button>();
            foreach (var b in ogrod.hud.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                if (b.transform.parent && b.transform.parent.name.StartsWith("Nawigacja") && b.gameObject.activeInHierarchy) wejscia[b.name] = b;
            var oczekiwane = new[] { "Ogród", "Sklep", "Spiżarnia", "Urządź", "Okolica" };
            var x = new List<float>();
            foreach (var n in oczekiwane) if (wejscia.TryGetValue(n, out var b)) x.Add(((RectTransform)b.transform).anchoredPosition.x);
            bool rosnie = x.Count == 5;
            for (int i = 1; i < x.Count; i++) rosnie &= x[i] > x[i - 1];
            Sprawdz(wejscia.Count == 5 && rosnie, "Dok ma 5 aktywnych wejsc w kolejnosci Ogrod, Sklep, Spizarnia, Urzadz, Okolica: " + string.Join(", ", wejscia.Keys));
            Kadr(cam, "16-dok-5-wejsc");
            if (wejscia.TryGetValue("Sklep", out var sklep))
            {
                sklep.onClick.Invoke();
                yield return new WaitForSeconds(0.4f);
                var st = gra.Stragan;
                Sprawdz(st && st.Otwarty && !st.Sprzedaz && !(ogrod.sheet && ogrod.sheet.activeSelf),
                    "Dok „Sklep” otwiera stragan na zakladce Kup (stary arkusz nasion wygaszony)");
                if (st) st.Zamknij();
                yield return new WaitForSeconds(0.35f);
            }
            if (wejscia.TryGetValue("Spiżarnia", out var spiz))
            {
                spiz.onClick.Invoke();
                yield return new WaitForSeconds(0.4f);
                Sprawdz(ogrod.sheet.activeSelf && ogrod.dialogue.text.StartsWith("Koszyk"), "Dok „Spizarnia” otwiera Koszyk (plony, nasiona, bukiety)");
                Kadr(cam, "16b-spizarnia");
                ogrod.CloseSheet();
                yield return new WaitForSeconds(0.3f);
            }
            if (wejscia.TryGetValue("Urządź", out var urz))
            {
                urz.onClick.Invoke();
                yield return new WaitForSeconds(0.4f);
                var okno = gra.Wyglad.OknoUrzadz;
                Sprawdz(okno && okno.Otwarte, "Dok „Urzadz” otwiera okienko R04 (dekoracje wkrotce, przejscie do rozbudowy)");
                Kadr(cam, "16c-urzadz");
                if (okno && okno.PrzyciskAkcji) okno.PrzyciskAkcji.onClick.Invoke();
                yield return new WaitForSeconds(0.9f);
                var kam = FindAnyObjectByType<MapaKamera>();
                Sprawdz(okno && !okno.Otwarte && kam && !kam.WOgrodzie, "„Rozbuduj ogrod” zamyka okienko i pokazuje mape z tabliczkami");
                if (kam) kam.UstawOgrod(true);
                yield return new WaitForSeconds(0.4f);
            }
            if (wejscia.TryGetValue("Okolica", out var okol))
            {
                okol.onClick.Invoke();
                yield return new WaitForSeconds(0.4f);
                Sprawdz(ogrod.sheet.activeSelf && ogrod.dialogue.text.Contains("sąsiad"), "Dok „Okolica” otwiera sasiadke: " + ogrod.dialogue.text.Split((char)10)[0]);
                ogrod.CloseSheet();
                yield return new WaitForSeconds(0.3f);
            }
            var skrot = gra.Wyglad.SkrotKronikiPrzycisk;
            Sprawdz(skrot && skrot.isActiveAndEnabled, "Kronika ma okragly skrot przy gornym pasku");
            if (skrot)
            {
                skrot.onClick.Invoke();
                yield return new WaitForSeconds(0.4f);
                Sprawdz(ogrod.sheet.activeSelf && ogrod.dialogue.text.StartsWith("Kronika"), "Skrot Kroniki otwiera Kronike ogrodu");
                Kadr(cam, "16d-kronika-ze-skrotu");
                ogrod.CloseSheet();
                yield return new WaitForSeconds(0.3f);
            }
        }

        // Polecany zestaw (decyzja właściciela 19.10): A1 pasek zadania z rozetą, B1 karta rabatki, C wstęgi i jedno
        // ciepłe tło pod oknami, D1/D2 komunikat z ikoną albo dymek Haliny, dok pokazuje otwarty ekran.
        IEnumerator SprawdzZestaw(MapaGra gra, Camera cam)
        {
            var w = gra.Wyglad;
            var g = gra.Ogrod;
            if (!w) { Sprawdz(false, "Zestaw: brak MapaWyglad"); yield break; }
            var a1 = w.PasekZadania;
            Sprawdz(a1 && a1.Naglowek.StartsWith("KRONIKA") && !string.IsNullOrEmpty(a1.Tresc) && a1.Rozeta && a1.Rozeta.sprite,
                "A1: pasek zadania z rozetą: " + (a1 ? a1.Naglowek + " | " + a1.Tresc + " | " + a1.Licznik : "brak"));
            yield return SprawdzKronikeWkrotce(g, a1);
            var b1 = w.KartaRabatki;
            Sprawdz(b1 && b1.Nazwa == g.beds[g.SelectedBed].rule.name && !string.IsNullOrEmpty(b1.Stan),
                "B1: karta rabatki: " + (b1 ? b1.Nazwa + " | " + b1.Stan + $" | wilgotność {b1.Wilgotnosc:F2}" : "brak"));
            var dok = w.DokAktywny;
            Sprawdz(dok && dok.Aktywne == "Ogród", "Dok: w kadrze ogrodu aktywny „Ogród” (" + (dok ? dok.Aktywne : "brak") + ")");
            var d = w.Komunikat;
            if (d)
            {
                string poprzedni = g.statusLabel.text;
                g.Status("Zebrano 2 kwiaty. Plony czekają w Spiżarni.");
                yield return null;
                Sprawdz(!d.Halina && d.Sprawa == MapaSprawa.Plony, "D1: komunikat ogrodu z ikoną sprawy (" + d.Sprawa + ")");
                g.Status("Pani Halina: dziękuję za kwiaty, sąsiedzie!");
                yield return null;
                Sprawdz(d.Halina && g.statusLabel.font == gra.czcionkaHalina, "D2: słowa Haliny w dymku jej pismem");
                Kadr(cam, "17-komunikat-halina");
                g.statusLabel.text = poprzedni;   // dalsze kroki czytają komunikat gry, nie próbny
                yield return null;
            }
            else Sprawdz(false, "D1/D2: brak komunikatu");
            g.ShowTab(1);
            yield return new WaitForSeconds(0.4f);
            Sprawdz(dok && dok.Aktywne == "Spiżarnia", "Dok: przy otwartej Spiżarni aktywna „Spiżarnia” (" + (dok ? dok.Aktywne : "brak") + ")");
            Sprawdz(w.Wstegi.Count >= 5, $"C: nagłówki okien jako wstęgi: {w.Wstegi.Count}");
            Sprawdz(w.TloOkna && w.TloOkna.Rozmyte, "C: pod oknem rozmyty, ciepło przyciemniony ogród");
            Kadr(cam, "17b-spizarnia-wstega");
            g.CloseSheet();
            yield return new WaitForSeconds(0.3f);
        }

        // B1: rozdział z zadaniem, którego ta wersja nie liczy (tu ozdoby z T26), pokazuje „ciąg dalszy wkrótce”
        // w HUD i na karcie zadania, bez wyjątku i bez nagrody. Próba na kopii księgi; stan Kroniki wraca z kopii.
        IEnumerator SprawdzKronikeWkrotce(NativeGarden g, MapaPasekZadania a1)
        {
            var ksiega = g.story ? g.story.book : null;
            var rozdzial = g.story ? g.story.Current : null;
            Sprawdz(rozdzial != null && !g.story.Waiting && System.Array.TrueForAll(ksiega.chapters, r => System.Array.TrueForAll(r.tasks, GardenStory.Supported)),
                "B1: Kronika 1.0 liczy każde zadanie (" + (rozdzial != null ? rozdzial.title : "brak rozdziału") + ")");
            if (rozdzial == null || !a1 || !g.journal || !g.journal.progressHint) yield break;
            string stan = JsonUtility.ToJson(g.state.story);
            int monety = g.state.coins;
            // Nowe obiekty tylko dla bieżącego rozdziału: prawdziwa księga (asset) zostaje nietknięta.
            var proba = ScriptableObject.CreateInstance<GardenStoryBook>();
            proba.chapters = (GardenStoryChapter[])ksiega.chapters.Clone();
            var zadania = (GardenStoryTask[])rozdzial.tasks.Clone();
            zadania[0] = new GardenStoryTask { kind = "decor", icon = "decor", count = 2, stateCheck = true, text = "Postaw 2 ozdoby w ogrodzie" };
            proba.chapters[g.state.story.chapter] = new GardenStoryChapter { id = rozdzial.id, title = rozdzial.title, teller = rozdzial.teller,
                letter = rozdzial.letter, tasks = zadania, reward = rozdzial.reward };
            g.story.book = proba;
            g.story.Record("decor", 5);
            g.journal.Refresh();
            yield return null;
            Sprawdz(g.story.Waiting && !g.story.CanClaim && !g.story.Claim() && g.state.coins == monety
                && g.journal.progressHint.text == GardenStory.ComingSoonHint && a1.Tresc == "Ciąg dalszy wkrótce" && a1.Licznik == "",
                "B1: zadanie spoza tej wersji → „" + g.journal.progressHint.text + "”, karta: " + a1.Tresc);
            g.story.book = ksiega;
            g.state.story = JsonUtility.FromJson<GardenStoryState>(stan);
            Destroy(proba);
            g.journal.Refresh();
            yield return null;
            Sprawdz(!g.story.Waiting && g.journal.progressHint.text != GardenStory.ComingSoonHint && a1.Tresc != "Ciąg dalszy wkrótce"
                && JsonUtility.ToJson(g.state.story) == stan, "B1: po próbie wraca prawdziwa Kronika: " + a1.Tresc);
        }

        // Kapsuła Ustawień w pasku (19.10): otwiera okienko, przełączniki zmieniają i zapisują preferencje, X zamyka.
        bool PrzesunSuwak(UnityEngine.UI.Slider suwak, float wartosc)
        {
            if (!suwak || !suwak.handleRect || !UnityEngine.EventSystems.EventSystem.current) return false;
            Canvas.ForceUpdateCanvases();
            var zakres = suwak.handleRect.parent as RectTransform;
            var canvas = suwak.GetComponentInParent<Canvas>().rootCanvas;
            var punkt = zakres.TransformPoint(new Vector3(Mathf.Lerp(zakres.rect.xMin, zakres.rect.xMax, wartosc), zakres.rect.center.y));
            Vector2 ekranowy = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, punkt);
            var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = ekranowy, pressPosition = ekranowy, button = UnityEngine.EventSystems.PointerEventData.InputButton.Left };
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer, hits);
            if (hits.Count == 0 || hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Slider>() != suwak) return false;
            pointer.pointerPressRaycast = pointer.pointerCurrentRaycast = hits[0];
            UnityEngine.EventSystems.ExecuteEvents.Execute(suwak.gameObject, pointer, UnityEngine.EventSystems.ExecuteEvents.initializePotentialDrag);
            UnityEngine.EventSystems.ExecuteEvents.Execute(suwak.gameObject, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
            UnityEngine.EventSystems.ExecuteEvents.Execute(suwak.gameObject, pointer, UnityEngine.EventSystems.ExecuteEvents.dragHandler);
            UnityEngine.EventSystems.ExecuteEvents.Execute(suwak.gameObject, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
            return Mathf.Abs(suwak.value - wartosc) < .04f;
        }

        IEnumerator SprawdzTloDzwiekowe(GardenAudioFeedback audio, NativeGarden g)
        {
            float muzyka = audio.MusicVolume, ogrod = audio.AmbientVolume;
            bool deszcz = g.IsRaining;
            var tlo = audio.Background;
            Sprawdz(tlo && tlo.VoiceCount == 3 && tlo.Music && tlo.Garden && tlo.Rain && tlo.Music.clip && tlo.Garden.clip && tlo.Rain.clip
                && tlo.Music.loop && tlo.Garden.loop && tlo.Rain.loop, "Tło ma trzy rzeczywiste zapętlone klipy poza czterema głosami efektów");
            if (!tlo) yield break;
            var muzykaZrodlo = tlo.Music; var ogrodZrodlo = tlo.Garden; var deszczZrodlo = tlo.Rain;
            try
            {
                audio.SetMusicVolume(.5f); audio.SetAmbientVolume(.5f);
                yield return new WaitForSeconds(.2f);
                tlo.SetSuspended(true); yield return null;
                Sprawdz(tlo.PlayingVoices == 0, "Pauza zatrzymuje wszystkie pętle tła");
                tlo.SetSuspended(false);
                yield return new WaitForSeconds(.2f);
                Sprawdz(tlo.PlayingVoices > 0 && tlo.Music == muzykaZrodlo && tlo.Garden == ogrodZrodlo && tlo.Rain == deszczZrodlo,
                    "Powrót wznawia istniejące źródła bez powiększenia puli");
                audio.SetMusicVolume(0f);
                Sprawdz(!tlo.Music.isPlaying && audio.AmbientVolume == .5f, "Zero muzyki zatrzymuje tylko jej źródło");
                audio.SetAmbientVolume(0f);
                Sprawdz(!tlo.Garden.isPlaying && !tlo.Rain.isPlaying, "Zero ogrodu zatrzymuje ptaki i deszcz");
                audio.SetMusicVolume(.5f); audio.SetAmbientVolume(.5f);
                g.ToggleWeather();
                yield return new WaitForSeconds(.3f);
                Sprawdz(tlo.RainBlend > .01f && tlo.RainBlend < .99f, "Zmiana prawdziwej pogody płynnie miesza ptaki z deszczem");
                yield return new WaitForSeconds(2.1f);
                Sprawdz(Mathf.Abs(tlo.RainBlend - (g.IsRaining ? 1f : 0f)) < .001f && tlo.VoiceCount == 3,
                    "Po dwóch sekundach tło osiąga właściwą pogodę w stałej puli");
            }
            finally { tlo.SetSuspended(false); audio.SetMusicVolume(muzyka); audio.SetAmbientVolume(ogrod); if (g.IsRaining != deszcz) g.ToggleWeather(); }
        }

        IEnumerator SprawdzUstawienia(MapaGra gra, Camera cam, GardenAudioFeedback audio)
        {
            yield return SprawdzDok(gra, cam);
            yield return SprawdzZestaw(gra, cam);
            var u = gra.Wyglad ? gra.Wyglad.Ustawienia : null;
            Sprawdz(u && u.Przycisk && u.Przycisk.isActiveAndEnabled, "Pasek R04 ma kapsule Ustawien (kolo zebate)");
            if (!u || !u.Przycisk) yield break;
            u.Przycisk.onClick.Invoke();
            yield return new WaitForSeconds(0.4f);
            Sprawdz(u.Otwarte, "Kapsula Ustawien otwiera okienko Dzwiek/Wibracje");
            Kadr(cam, "10c-ustawienia-okienko");
            bool dzwiek = audio.SoundEnabled, wibracje = audio.HapticsEnabled;
            u.PrzyciskDzwieku.onClick.Invoke();
            Sprawdz(audio.SoundEnabled != dzwiek && audio.HapticsEnabled == wibracje
                && PlayerPrefs.GetInt(audio.PreferenceKey, 1) == (audio.SoundEnabled ? 1 : 0),
                "Przelacznik Dzwiek zmienia i zapisuje tylko dzwiek");
            u.PrzyciskWibracji.onClick.Invoke();
            Sprawdz(audio.HapticsEnabled != wibracje, "Przelacznik Wibracje zmienia haptyke");
            yield return null;
            Kadr(cam, "10d-ustawienia-wylaczone");
            float muzyka = audio.MusicVolume, ogrod = audio.AmbientVolume;
            bool bateria = audio.BatterySaver;
            int fps = Application.targetFrameRate;
            try
            {
                bool efekty = audio.SoundEnabled, haptyka = audio.HapticsEnabled;
                Sprawdz(PrzesunSuwak(u.SuwakMuzyki, .2f) && PrzesunSuwak(u.SuwakOgrodu, .7f)
                    && Mathf.Abs(audio.MusicVolume - .2f) < .04f && Mathf.Abs(audio.AmbientVolume - .7f) < .04f
                    && audio.SoundEnabled == efekty && audio.HapticsEnabled == haptyka,
                    "Rzeczywisty raycast i przeciąganie suwaków zmieniają tylko muzykę i ogród");
                u.PrzyciskBaterii.onClick.Invoke();
                Sprawdz(audio.BatterySaver != bateria && Application.targetFrameRate == (audio.BatterySaver ? 30 : 60)
                    && PlayerPrefs.GetInt(audio.BatteryPreference) == (audio.BatterySaver ? 1 : 0),
                    "Tryb baterii zapisuje żądane 30 lub 60 klatek na sekundę");
                Kadr(cam, "10e-ustawienia-muzyka-ogrod-bateria");
            }
            finally { audio.SetMusicVolume(muzyka); audio.SetAmbientVolume(ogrod); audio.SetBatterySaver(bateria); Application.targetFrameRate = fps; }
            audio.SetSoundEnabled(dzwiek); audio.SetHapticsEnabled(wibracje);
            u.Zamknij();
            yield return new WaitForSeconds(0.35f);
            Sprawdz(!u.Otwarte, "X/oslona zamyka okienko Ustawien");
        }

        IEnumerator SzybkiPrzegladUi(MapaGra gra, NativeGarden g, MapaRoot root, MapaKamera kam, Camera cam)
        {
            bool dodane = g.InventoryValue() == 0 && g.AddProducts("rose", 4, "plain");
            try
            {
                g.journal.basketButton.onClick.Invoke();
                yield return new WaitForSeconds(0.6f);
                Kadr(cam, "ui-koszyk");
                ZapiszHierarchieHud(g);
                if (gra.WskaznikUiWidoczny)
                    Sprawdz(!gra.WskaznikZaslaniaPrzycisk(), "Etykieta wskazania w Koszyku nie zaslania innego przycisku");
                g.CloseSheet();
                yield return new WaitForSeconds(0.4f);
                gra.OtworzStragan(GardenStall.FirstCustomer, false);
                yield return new WaitForSeconds(0.6f);
                Kadr(cam, "ui-stragan-kup");
                if (gra.Stragan) gra.Stragan.Zamknij();
                yield return new WaitForSeconds(0.4f);
                Kadr(cam, "ui-hud");
                if (gra.Dzwieki) yield return SprawdzUstawienia(gra, cam, gra.Dzwieki);
                yield return AudytProporcji(gra, g, root, kam, cam);
            }
            finally { if (dodane) g.ConsumeProducts("rose", 4); }
        }

        void OnDestroy()
        {
            PrzywrocFilm();
            buforFilmu = null;
            if (!ekran) return;
            foreach (var kamera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (kamera.targetTexture == ekran) kamera.targetTexture = null;
            ekran.Release();
            Destroy(ekran);
        }

        Color32[] Piksele(Camera cam)
        {
            cam.Render();
            var akt = RenderTexture.active;
            RenderTexture.active = ekran;
            var tex = new Texture2D(szerokosc, wysokosc, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, szerokosc, wysokosc), 0, 0);
            RenderTexture.active = akt;
            var px = tex.GetPixels32();
            Destroy(tex);
            return px;
        }

        // Udział pikseli (pas y0..y1, bez HUD u góry i u dołu), które zmieniły się wyraźnie.
        float Zmiana(Color32[] a, Color32[] b, int x0, int x1, int y0, int y1)
        {
            int zm = 0, n = 0;
            for (int y = y0; y < y1; y += 2)
            for (int x = x0; x < x1; x += 2)
            {
                int i = y * szerokosc + x;
                int d = Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b);
                if (d > 24) zm++;
                n++;
            }
            return n > 0 ? zm / (float)n : 0f;
        }

        // Kadr ekranu telefonu (świat + HUD) z tekstury, do której renderuje kamera.
        void Kadr(Camera cam, string nazwa)
        {
            var tex = new Texture2D(szerokosc, wysokosc, TextureFormat.RGB24, false);
            try
            {
                OdczytajKadr(cam, tex);
                File.WriteAllBytes(Path.Combine(katalog, nazwa + ".png"), tex.EncodeToPNG());
            }
            finally { Destroy(tex); }
        }

        void OdczytajKadr(Camera cam, Texture2D tex, bool przeslijNaGpu = true)
        {
            var akt = RenderTexture.active;
            try
            {
                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active = ekran;
                tex.ReadPixels(new Rect(0, 0, szerokosc, wysokosc), 0, 0);
                if (przeslijNaGpu) tex.Apply();
            }
            finally { RenderTexture.active = akt; }
        }
    }
}
#endif
