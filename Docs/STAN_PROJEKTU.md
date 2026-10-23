# STAN PROJEKTU — Mój Ogródek (Unity)

## 23.10.2026 (przed południem) — tablica 3 próśb: Halina, Basia, Zdzisław (gałąź `claude/pierwsze-5-minut`, PR #18)

- Raport: `Docs/Analiza/TABLICA_PROSB_2026-10-23.md`, symulacja `Docs/Analiza/tablica_prosb_symulacja.py`.
- Od rozdziału 3 Kroniki zakładki Halina · Basia · Zdzisław w „Okolicy” (`MapaTablicaProsb`, karta i przyciski
  `GardenJournalView` bez zmian w scenie T02). Basia 4–6 kwiatów (× 1,8 + 2), Zdzisław 1–2 z trzech najdłuższych upraw
  (× 2,5 + 5); Halina i kolejność jej próśb bez zmian. Osobna wymiana co 30 min, +15 Mądrości, „order” w Kronice.
  Dotyk Zdzisława otwiera jego prośbę. Zapis addytywny (`neighborOrders.others`), schema 5.
- Symulacja: gracz oddający to, co ma: 0…+4% monet; goniący prośby sadzeniem: −4…−15% (jego wybór). Mnożniki
  podniesione z 1,4 / 2,0, bo stragan płaci za wyborny plon 1,7 × ceny.
- Testy (lokalnie, BOK-016): EditMode `RytmDniaTests` +3 (425 / 342 PASS / 0 FAIL / 83 SKIP), PlayMode 7 PASS / 1 SKIP,
  scenariusz `WYNIK: PASS` z `SprawdzTabliceProsb` (10 kontroli). Kadr: `Docs/Evidence/RytmDnia-2026-10-23/tablica-prosb.jpg`.

## 23.10.2026 (rano) — rytm dnia: świeży plon, dojrzała roślina bez kary, prezent dnia (gałąź `claude/pierwsze-5-minut`)

- Raport i liczby: `Docs/Analiza/RYTM_DNIA_2026-10-23.md`, symulacja `Docs/Analiza/rytm_dnia_symulacja.py`.
- **Dojrzała roślina czeka bez schnięcia i stresu** (`GardenCultivationClock.Advance`): podlać jej nie można, więc
  spadek jakości przy czekaniu był karą bez wyjścia. Gracz raz na dobę: +32% monet w 7 dni.
- **Świeży plon**: zbiór do 2 h po dojrzeniu o stopień lepszy, uprawy od 60 min (`GardenCultivationRules.FreshHarvest`,
  pole `GardenPlantState.readyAtMs` z czasu symulacji). Karta rabatki „Świeży plon · 1 h 40 min”. Gracz aktywny
  +0,4–2,5% monet, wizyty co 1 h +18%; wariant dla wszystkich gatunków (+16–20% u aktywnego) odrzucony.
- **Prezent dnia** (`GardenDailyGift`): przy powrocie do ogrodu, od rozdziału 1 Kroniki, co 20 h od odbioru, bez serii:
  20–65 monet (15 + 5 × stopień do 10) i 2 paczki nasion gatunku najczęstszego na rabatach (obcy gatunek zajmował
  rabaty: −14,5%). Karta „Prezent na dziś” w `MapaNagroda`. Pola addytywne `lastDailyGiftAtMs`, `dailyGifts`, schema 5.
- Testy: EditMode `RytmDniaTests` (9), PlayMode `MapaScenariusz.SprawdzRytmDnia` (prezent, zapis, karta, świeża róża
  fine → grand, po 3 h fine → fine). Lokalnie (BOK-016, Unity 6000.6.5f1): EditMode 422 / 339 PASS / 0 FAIL / 83 SKIP
  (przed: 413 / 330 / 0 / 83), PlayMode 7 PASS / 1 SKIP, scenariusz mapy `WYNIK: PASS`. Kadr i linie kontroli:
  `Docs/Evidence/RytmDnia-2026-10-23/`. Kontrola stoi po budżetach klatek: ~2 s czekania na kartę przesuwało NPC,
  a postać w kadrze ogrodu dawała 81–83 draw calls w pomiarze aktywnych efektów (limit 79; baza 76, po przeniesieniu 77).
- Nie zrobione z rytmu dnia: tablica 3 próśb mieszkańców (osobny krok, nowe UI „Okolicy”).

## 23.10.2026 (noc) — pierwsze 5 minut gry: samouczek bez przerw (gałąź `claude/pierwsze-5-minut` → PR do #15)

- Bot `MapaPierwszeMinuty` gra 5 minut na świeżym profilu według wskazówek samouczka (prawdziwy czas, reakcja 1,5 s).
  Raport: `Docs/Analiza/PIERWSZE_5_MINUT_2026-10-23.md`, dowody: `Docs/Evidence/PierwszeMinuty-2026-10-23/`.
- Przed: do pierwszej sprzedaży (48 s) wzorowo, potem stragan otwarty bez wskazówki, Rabaty 7–8 i rozdział 1 Kroniki
  nie w 5 min, 85% czasu bez nic do zrobienia. Po: Rabaty 7–8 w 54 s, rozdział 1 odebrany w 61 s, czekanie 69%
  (rośliny po prezencie rosną 12+ min) z komunikatem, kiedy najbliższy zbiór.
- `MapaGra`: × straganu po sprzedaży wszystkiego, podlewanie i zbiór Kroniki prowadzą przez sadzenie, gdy nie ma czego
  podlać, odbiór rozdziału (rozeta → „Odbierz nagrodę” → „Do ogrodu”), komunikat o najbliższym zbiorze.
- Dwie prezentowe stokrotki (25 s) przed pierwszym zbiorem (`GardenPlantingRules.TutorialGiftCount`, pole zapisu
  `tutorialGifts` addytywnie). Symulacja `Docs/Analiza/pierwsze_minuty_prezent.py`: rozdział 1 w 0,7 zamiast 12,3 min,
  po 4 h +1,4% monet, dalsze rozdziały bez zmian.
- Testy: EditMode `StartINasionaTests.DwiePierwszeStokrotkiPrzedZbioremSaPrezentemSamouczka`, PlayMode
  `MapaPierwszeMinutyTests.PierwszaMinutaBezPrzerwyWeWskazowkach` (75 s), kontrola × straganu w `MapaScenariusz`.
  Lokalnie (DESKTOP-OHQ9D7S, Unity 6000.6.6f1): EditMode 330 PASS / 0 FAIL / 83 SKIP, PlayMode 7 PASS / 1 SKIP
  (bot 5-minutowy jest Explicit).
- Do decyzji właściciela: krótki gatunek startowy (2–5 min) na pierwszą godzinę — zmiana ekonomii, nie wdrożona.

## 22.10.2026 (wieczór) — postacie nie wchodzą pod cienie obiektów (gałąź `claude/project-thread-ei3ffx` → PR #15, do #14)

- 5 płatów cienia i trawy oddanych podłożu, 5 konturów obiektów z poprawioną stopą sortowania (`wyciecia_qa`, pole
  `podstawa`), planer tras liczy zasłonę dla postaci 0,42 j. (`zycie.SYLWETKA`). Zasłony tras: Halina 4 → 0, Basia 5 → 0.
- `mapa_uklad.json` m10 `stopien` 7 (jak scena i `obiekty.json` od decyzji P0). CI EditMode zielone na `b210189`.
- Praca przerwana na prośbę właściciela. Nie zrobione: analiza pierwszych 5 minut gry i „rytm dnia”. Przekazanie i
  instrukcja: `Docs/Handoff/PRZEKAZANIE_2026-10-22_CIENIE_I_DALEJ.md`, rozpoznanie kodu: `LOGIKA_ROZPOZNANIE_2026-10-22.md`.

## 22.10.2026 (po południu) — postacie 3D: stopa stoi w każdym kierunku marszu (gałąź `claude/project-thread-l2bohk` → PR #14)

- Chód (`MapaPostac3D`): stopy w układzie ziemi, więc podparta stoi w kadrze także w marszu w pionie kadru, na zakręcie
  i przy obrocie (lustro offline: 0% drogi w podparciu wszędzie; wcześniej w pionie ~36%, w starym modelu 19–75%).
  Obrót krokami w miejscu (jedna stopa naraz), marsz rusza po obrocie do 40°, przenoszona stopa omija podpartą.
- `MapaNpc`: wolniej w pionie kadru (`SkalaPredkosci`: tempo po gruncie ≤ 1,55× naturalnego) i na ciasnych zakrętach
  drogi (`ZakretDrogi`, obrót ≤ 60°/s); czeka z ruszeniem, aż postać się obróci (`GotowoscDoMarszu`).
- PlayMode: poślizg ≤ 3% w każdym podparciu w marszu, nogi się nie krzyżują; powitanie 3D = stopy stoją; wagi skóry
  normalizowane przy wczytaniu (Halina miała wierzchołki z sumą wag 0,68 → pomiar 1,69 j. wzrostu).
- Długie klatki (zacięcie, obciążony komputer): nogi w podkrokach po najwyżej 1/30 s, więc przy klatce do 0,33 s
  stopa dalej stoi, a biodra zostają w zakresie spaceru (wcześniej PlayMode na obciążonym runnerze: biodro -88…145°).
  Nowy test EditMode `MapaPostac3DChodTests` (30 kl./s z zacięciami, trzy postacie).
- Sprawdzone offline (`Tools/Postacie3D/podglad/poslizg.py`, `kadry.py`), kompilacja offline bez nowych błędów;
  Unity PlayMode — runner CI. Dowody: `Docs/Evidence/Postacie3D-2026-10-22/` (`poslizg-stopy.txt`, `chod-*.jpg`).

## 22.10.2026 — postacie 3D: wygląd przy obrocie, chód bez poślizgu stóp, skala (gałąź `claude/project-thread-l2bohk` → PR #13)

- Wygląd: koniec „podwójnych” twarzy, rąk i nóg przy obrocie 3/4 i białej obwódki — kolor widoków przeliczony
  (`Tools/Postacie3D/model3d.py --tylko-kolor`: sylwetka rysunku dopasowana do bryły, widoczność z-buforem, sektory widoków);
  siatka, kości i wagi skóry bez zmian.
- Chód (`MapaPostac3D`): podparta stopa stoi w miejscu (stopy liczone wprost, IK nóg, biodra jak odwrócone wahadło);
  poślizg w marszu w bok ~10% → 0% drogi w podparciu, w pionie kadru ~63% → ~36% (limit tempa nóg 1,6×; dokończone w PR #14).
- Skala: FAIL PlayMode z 21.10 był błędem pomiaru (`Renderer.bounds` skóry z pudełek kości); `GraniceBryly()` skinuje
  wierzchołki; poprawiona kolejność obrotów przy skalowaniu. Nowe kontrole: korelacja nóg, poślizg podpartej stopy.
- Sprawdzone offline: podgląd i lustro animacji (`Tools/Postacie3D/podglad/`), kompilacja offline bez nowych błędów
  (4 stare: brak pakietu 2D Animation w referencjach offline). Unity EditMode/PlayMode — runner CI (PR z etykietą playmode).
  Dowody: `Docs/Evidence/Postacie3D-2026-10-22/`. Nadal do oceny przez właściciela: wersja A vs B postaci (koncepty B niewdrożone).

## 21.10.2026 (noc) — Claude: postacie w stylu mapy (Basia, Halina, Zdzisław)

- Gałąź `claude/postacie-styl` (od PR #12), PR do `codex/p1-2026-10-20`. Nie scalono, czeka na ocenę Kacpra.
- Diagnoza: A5 160×160, części bez zakładki (szwy w spoczynku, dziury w ruchu), kontur 0,0065 j. przy 0,010–0,015 j. obiektów mapy.
- `Tools/Mapa/postacie.py` → `Assets/Resources/MapaPostacie/postacie_mapy.png`: ESRGAN jak mapa, kontur #5c3d2e do środka,
  ciepłe biele, światło z lewej u góry, zakładka i dopełnienie pod częściami z przodu. `MapaNpc` podmienia sprite'y tylko na
  kopii mapy (`MapaPostacieMapy`), a stawy i siatka skóry liczone są w pikselach płótna A5. A5 i T02 bez zmian.
- Lokalnie: EditMode 409/326/0/83, PlayMode 6/6 (A/B skóry 0 różnic, `Styl:` PASS), budżety Ogród 76 ≤ 79, Mapa 137 ≤ 139.
  Dowody: `Docs/Evidence/Postacie-2026-10-21/`.

## 21.10.2026 — Claude: krzywa cen długich upraw wdrożona (decyzja właściciela)

- `productPrice` 29 gatunków (25 w katalogu gry) wg `Docs/Analiza/krzywa_cen.csv` (zysk z cyklu `1,2·T^0,62`):
  np. róża 16 → 25, lawenda 12 → 21, hortensja 18 → 34, stokrotka 2 → 4. Kwiaty bukietów mają te same ceny.
  Skrypt `Docs/Analiza/krzywa_cen_wdroz.py`; `katalog.py`: diffs 0.
- Symulacja: aktywny gracz ten sam stopień i rabaty (monety +1…+36%), wizyty co 8 h +72%. Kronika ok. 40 h / 14 rozdziałów, jak przed zmianą.
- Lokalnie: EditMode 409/326/0/83, PlayMode 6/6 PASS. Kontrole dowodowe T02 (prośba i bukiet 82, róża 25) zaktualizowane.

## 21.10.2026 (noc) — Claude: skala postaci i motyli, import lasu, analiza gatunku na P1, skille projektu

- Gałąź `claude/logika-skala` (od PR #10, zawiera #9 i #10), PR do `codex/p1-2026-10-20`. Nie scalono.
- **Skala w świecie** (`MapaSkala`, pomiary zdjęcia x4: drzwi 0,28–0,40 j., płot 0,21 j., mediana 4,95 m/j.):
  postacie ×1,25 (Halina 0,34, Basia 0,31, Zdzisław 0,35; było 0,25–0,28 przy błędnym „drzwi ~0,2 j.”), motyle
  0,11 j. rozpiętości (były ~0,26 j., w skali rabat T02, tyle co człowiek). Kontrola w PlayMode `SprawdzSkaleSwiata`.
- **Import:** pasy lasu w 4096 zamiast 2048 (było −27% rozdzielczości). Offline `Tools/Mapa/audyt_skali.py`: mapa 0 uwag.
- **PR #11 (main)** dubluje B4/B1, które P1 ma od PR #4, i zderzy się z nim. Na P1 przeniesiono tylko
  `Docs/Analiza/ANALIZA_GATUNKU_2026-10-20.md` (z notą o stanie P1) i krzywą cen. Nowa symulacja
  `Docs/Analiza/krzywa_cen_symulacja.py`: aktywny gracz ten sam stopień i rabaty, monety +1…+36%; wizyty co 8 h +72%.
  **Ceny w grze bez zmian**: czeka na decyzję właściciela (zmienia źródłowe ceny JS, nagrody Haliny i bukietów).
- **Skille projektu** w `.claude/skills/`: `ogrodek-unity-batch`, `ogrodek-skala-assetow`, `ogrodek-ekonomia`, `ogrodek-github`.
- Lokalnie: EditMode 409/326/0/83, PlayMode 6/6 PASS (powtórka nagród po zmianie motyla PASS), budżety Ogród ≤ 73 z 79, Mapa ≤ 137 z 139. CI offline.
  Szczegóły: `Docs/Evidence/Skala-2026-10-21/README.md`.

## 20.10.2026 (noc) — Claude: naturalny chód NPC (krok 3 planu szkieletu)

- Gałąź `claude/szkielet-chod` (od PR #9), PR do `codex/p1-2026-10-20`. Nie scalono.
- Chód jak odwrócone wahadło na prawdziwych długościach nóg (`MapaNpcSzkielet`, model w `Tools/AnalizaSzkieletu/gait_v2.py`):
  - kadencja ~2,15 kroku/s, podparcie 58%, nigdy obie stopy w powietrzu;
  - kolano w chodzie 34–42° zamiast ~110°;
  - postój kończy krok i dostawia stopy bez poślizgu;
  - zwrot odbija kotwice zamiast zerować chód.
- Postacie idą z prędkością naturalną: 0,043–0,076 j/s zamiast 0,22. To do oceny Kacpra; dźwignia to `Kadencja`.
- Lokalnie: EditMode 409/326 PASS/0 FAIL/83 SKIP, PlayMode 6/6 PASS (nowe kontrole: obie stopy w powietrzu = 0, poślizg ≤ 0,001 wys., kadencja ≤ 2,3). CI offline.
- Szczegóły: `Docs/Handoff/PRZEKAZANIE_2026-10-20_SZKIELET_CHOD.md`.

## 20.10.2026 (wieczór) — Claude: szybkie poprawki szkieletu NPC (krok 2 planu szkieletu)

- Gałąź `claude/szkielet-poprawki` (od PR #7), PR do `codex/p1-2026-10-20`. Nie scalono.
- Basia kończy gest bukietu przed ruszeniem (postój = klip + przejścia, przed ruszeniem powrót do Idle). Motyl Zdzisława pominięty na mapie do czasu kopii klipów (A8). Kopia NPC dostaje spoczynek `Visuals` (bez zamrożonego oddechu). Głowa i barki Haliny pod Pelvis z wymachem wokół Spine (bez ścinania: było 4,28e-5 w Greeting, próg 1e-5 bez zmian). A/B GPU w scenariuszu porównuje pozę Idle.
- Lokalnie (Unity 6000.6.6f1 batchmode): EditMode 394/311 PASS/0 FAIL/83 SKIP, PlayMode 6/6 PASS. Dowód RED nowych testów na starej logice: 4 FAIL. CI czeka na runner `bok016-ogrodek` (offline).
- Szczegóły i dalsze kroki (naturalny chód, kontakt stóp z alfy, wydajność skór): `Docs/Handoff/PRZEKAZANIE_2026-10-20_SZKIELET_POPRAWKI.md`.

## 20.10.2026 — zapis checkpointu i przekazanie na polecenie właściciela

- P0/PR #4: `dbc7d44`, CI `39404139758` SUCCESS, EM233PASS/0FAIL/83SKIP, PM2/2 i284kontrole PASS. Nie scalono.
- P1 pozostaje robocze: szkielet 15kości/6SpriteSkin każdego NPC, A1–A7/audio i testy w źródłach. Target EM `ebdb82e`: **57PASS/6FAIL** — 5testów A3 z ObjectDisposedException w odczycie Sprite oraz1test neutralnej pozy riga (2,321381e-5 wobec progu1e-5). Prawdziwe scenowe rigi3/3 i nagrody15/15 PASS. PMszkieletu/nagród oraz nagrania nieuruchomione.
- Aktywna woda nadal przekracza budżet; nie podnoszono limitów. Naprawa warstw tła doku `fde400f` ma4nowe przypadki regresji, jeszcze bez uruchomienia.
- Nieukończoną generalizację capture zapisano jako patch w Docs/Handoff/WIP i wyłączono z aktywnych źródeł. T17 czeka na telefon. Brak deklaracji naturalnego ruchu lub ukończenia P1/P2.
- Końcowa kompilacja offline całego runtime i testów na `0f49f4a`: 0błędów/88ostrzeżeń,11,67s,exit0; prawdziwe DLL Unity6/2DAnimation/Collections. To nie usuwa6FAIL ostatniego EditMode. Dalej tylko zapis logu i dokumentacji.
- **Najnowsze przekazanie:** `Docs/Handoff/PRZEKAZANIE_CODEX_2026-10-20_P1_W_TOKU.md`; surowe wyniki `Docs/Evidence/P1-Checkpoint-2026-10-20/`. Właściciel poprosił o zapis/push bieżącej pracy, dlatego publikacja P1 jako DRAFT z jawnymi brakami.

## 20.10.2026 — Codex: szkielety NPC i osobny odbiór ruchu przygotowane

- Runtime kopie Basi, Haliny i Zdzisława dostały 15 kości i sześć SpriteSkin na istniejących głównych warstwach, bez zmian PNG/PPU/pivotów/sceny T02. Siatka zagęszcza wyłącznie oryginalne trójkąty; bindpose i znormalizowane wagi zachowują źródło. Animator jest źródłem pozy, nowe kości mają jednego właściciela.
- Chód zależy od przebytej drogi, używa IK kolan, stałych długości nóg, kotwicy podpartej stopy i przeciwnego ruchu ramion/tułowia. Poprawiono wyłączenie samego kontrolera NPC. To źródła bez wyniku Unity; nie ogłaszamy naturalności ruchu.
- Osobny PlayMode `SzkieletIChodMieszkancow`: prawdziwe kości/kolana/kontakt/długości oraz stabilny GPU A/B źródło–skóra każdego NPC. Główny scenariusz zachowuje limit 12 s i mierzy naprzemienne podpory nowego riga zamiast równości dwóch dawnych sinusów.
- Kolejne kroki: rzeczywiste testy, nagranie chodu/zwrotu/czynności wszystkich trzech NPC i ocena obrazu. A8 z rekwizytami jest rozwijane osobno. Ochrona T02 pozostaje aktywna.
- P0: CI `39404139758` na `dbc7d44` SUCCESS; XML potwierdzają EM 233 PASS / 0 FAIL / 83 SKIP, PM 2/2 PASS (284 kontrole). P1 poprawione fixture: EM 20/20 PASS i prawdziwy lifecycle PM 2/2 PASS. Aktywny budżet P1 wymaga naprawy (80 draw przy limicie 79); próg zachowany.

## 20.10.2026 — Codex: robocze nagrody A6/A7

- Jeden pokaz przyznanego awansu/odkrycia/prezentu i zakończenia rozdziału, z kolejką oraz kopią wyniku. `Claimed` pojawia się po transakcji i zapisie; UI nie nalicza nagrody ponownie.
- „Posadź teraz” jest jednym poleceniem `NativeGarden.PlantOwnedSeed`, bez zakupów zastępczych, ze sprawdzeniem zapasu po zamknięciu. Pełne rabaty prowadzą do „Do ogrodu”.
- Osłona blokuje cały ekran, treść reaguje na safe area i rozmiar kanwy, HUD/kamera wracają po przerwaniu. `GardenHudFocus` otrzymuje czasową flagę modalu, zachowując aktywne dzieci potrzebne istniejącym aktualizacjom HUD.
- Przygotowano 15 przypadków EditMode oraz osobny rzeczywisty scenariusz PlayMode nagród, przerwań, safe area i aktywnego budżetu. **Nie uruchamiano jeszcze kompilacji ani tych testów, brak odbioru wizualnego A6/A7.** Dwa zamierzone przypisania kolejności kanwy wymagają rzeczywistego audytu DepthRule; baseline nie zmieniono. Szczegóły: `Docs/Evidence/P1-Nagrody-2026-10-20.md`.
- T02 zachowuje SHA256 `a8d5597e5ae990a94c66ad2f3083ee182b2f64e3306d1950dd9f9950af8dfc50`.

## 20.10.2026 — Codex: A3 przygotowane do walidacji

- Źródła `a6f7a95`: przenikanie faz 0,34 s z wzrostem do 4%, subtelny skłon i blik gotowej rośliny. Jedna rozgrzana siatka na rabatę zastępuje jej źródłowe renderery tylko w czasie efektu; przerwanie przywraca ich stan. Shader korzysta z istniejącego tonu mapy.
- Przygotowano 5 EditMode: cały katalog faz bez fallbacku, UV i pikselowy render przenikania, sort/flip, blik i przerwania. Scenariusz PlayMode ma pomiar rzeczywistego przejścia i pełnego cyklu gotowości. Bez wyniku Unity A3; sortowanie i budżety 79/139 wymagają odbioru.
- Kompilacja offline P1 korzysta też z prawdziwych DLL 2D Animation i Collections zaimportowanej kopii. Brak tych referencji jest błędem, bez zastępczego SpriteSkin. CI P0 i lokalne Unity nie są uruchamiane jednocześnie.

## 20.10.2026 — Codex: roboczy checkpoint P1 A1/A2/A4/A5 i audio

- Dodano trwały wybór 60/30 FPS, osobne suwaki muzyki i tła, trzy pętle CC0 oraz zastąpiono trzy niemal nieme SFX źródłami Kenney CC0 z zachowaniem GUID. Źródła i ustawienia: `Docs/Evidence/P1-Audio-2026-10-20.md`.
- Sadzenie: jedna ogrzana para łopatka/nasiono na HUD, ukrycie kiełka do kontaktu i jeden pop. Podlewanie znanej suchej rośliny prostuje ją ze sprężyną; pierwszy odczyt, deszcz i odrzucona akcja nie uruchamiają odżycia.
- Jeden reprezentatywny plon leci do faktycznej ikony Spiżarni; szybka seria sumuje +n bez ponownego naliczania zapasu. Wyłączenie lotu/doku anuluje prezentację i odłącza callback.
- Rozszerzono kontrolę prawdziwych akcji w PlayMode, przerwań i szybkich serii, celu lotu w czterech proporcjach, aktywnych efektów przy dotychczasowych progach oraz PCM/audio/ustawień. Testy EditMode: 15 audio i 5 sadzenie/odżycie.
- To checkpoint źródeł do walidacji, **bez wyniku Unity i odbioru wizualnego P1**. Kompilator offline ostatniego przebiegu: 0 błędów / 84 ostrzeżenia. A3, nagrody A6/A7 oraz szkielety/czynności A8 są kolejnymi etapami. T02 zachowuje oryginalny SHA256.

## 20.10.2026 — Codex: regresja mijania NPC wykryta w CI

- PR #4 opublikowany za zgodą właściciela. CI `39399886456` na `a97ca18`: EditMode 225 PASS / 0 FAIL / 83 SKIP, PlayMode 1 PASS / 1 FAIL. Lokalny wcześniejszy PASS nie potwierdził stabilności mijania postaci.
- Telemetria ujawniła Halinę i Basię zatrzymane przy granicy minimalnego odstępu. Prostopadłe odsunięcia obu tras nie dawały wolnego kierunku dalszego ruchu.
- Identyczny nowy fixture na `7ab6858`: 6 FAIL / 2 PASS; po poprawce `eaacda5`: 8/8 PASS w Unity. Obejmuje dokładny stan z CI, obie kolejności aktualizacji, 30/60 FPS, pełne patrole 300 s i spotkanie na prostej.
- Poprawka 19 linii wybiera odsunięcie od najbliższego sąsiada. Limity odległości, szybkość odsuwania, trasy i postoje zachowane. Pełne EditMode na `eaacda5`: 233 PASS / 0 FAIL / 83 SKIP; PlayMode: 2/2 PASS i 284/284 kontrole scenariusza. Budżety PC PASS: ogród max 73 draw / 10,913 ms, mapa max 136 draw / 9,449 ms. Dowody: `Docs/Evidence/P0-NPC-2026-10-20/`. Nowe CI nadal wymaga oddzielnego wyniku.
- Nowe wymaganie właściciela: szkielet i naturalny ruch postaci. To kolejny zakres P1; same liczniki nóg nie są odbiorem naturalności. T17 nadal oczekuje na fizyczny telefon.

## 20.10.2026 — Codex: P0 grupy 2–4, recenzje i lokalny odbiór PASS

- Końcowy sprawdzony kod: `2e45b6d`. Rzeczywiste Unity 6000.6.5f1, ukryty batchmode z GPU, osobny worktree i izolowany profil.
- EditMode: 308 przypadków = 225 PASS, 0 FAIL, 83 SKIP (81 wycofanych r16 i 2 smoke innego runnera). PlayMode: oba testy PASS, pełny scenariusz mapy PASS w 71,32 s. Chroniona scena T02 zachowała SHA256 `a8d5597e5ae990a94c66ad2f3083ee182b2f64e3306d1950dd9f9950af8dfc50`.
- Budżet PC: ogród max 73 draw / 6,339 ms, mapa 132 draw / 10,040 ms; wszystkie cztery bramki PASS. Telefon nie był dostępny, więc nie jest to odbiór Androida/T17.
- Trzy niezależne recenzje, poprawiona pusta lista odblokowań, stara podpowiedź w teście i oczekiwanie na istniejący strażnik straganu. Dotyk NPC wybiera najbliższą postać zamiast pierwszej w hierarchii; 5 testów overlap PASS. Nie zmieniano niepotwierdzonego mechanizmu unikania.
- Cyfra 7 i odznaka sprawdzone rzeczywistymi kadrami. Dwa wpisy sortowania podpisu dopisane do baseline po audycie i oględzinach, bez wyłączenia guarda. Dowody: `Docs/Evidence/P0-2026-10-20/`; szczegóły modelu i recenzji w `Docs/Evidence/Zestaw-2026-10-19/audyt-logiki/P0_2026-10-20.md`.
- Użytkownik wyraził zgodę na publikację PR po testach. Scalenie nadal wymaga zielonego aktualnego CI i zgody właściciela. Następny etap lokalny: P1 animacje i dźwięk, potem P2; T17 pozostaje oczekujący.

## 20.10.2026 — Codex: P0 grupa 4, start, własne nasiona i termin wymiany Haliny

- Nowy profil mapy startuje z szybkimi gatunkami i jedną stokrotką-prezentem. Róża i lawenda zostają dostępne, opisane na straganie jako dobre na noc. Stare profile i chroniona scena T02 bez zmian. Uwzględniono pustą listę odblokowań serializowaną w scenie.
- „Posadź” i wszystkie podglądy używają tej samej reguły: nasiona gatunku rabaty, inny dozwolony zapas, następnie zakup. Brak pobrania monet przy użyciu zapasu lub odrzuconej akcji.
- Halina: jedna darmowa wymiana co 30 minut; addytywny termin w zapisie, odliczanie i wyłączony przycisk. Spełnienie prośby nie usuwa limitu; naprawa cofniętego zegara zachowuje pozostały czas.
- Kompilacja 0 błędów / 82 wcześniejsze ostrzeżenia, czyste NUnit 21/21 PASS poza silnikiem, kontrole modelu PASS. Raport przed/po i ograniczenia: `Docs/Evidence/Zestaw-2026-10-19/audyt-logiki/P0_2026-10-20.md`.
- Rzeczywisty baseline Unity: EditMode 187 PASS / 0 FAIL / 83 SKIP; PlayMode T01 PASS, mapa z trzema wcześniejszymi błędami NPC. Budżet baseline w limicie (ogród 73, mapa 130 draw calls). Kontrola grup P0 w silniku i naprawa NPC w toku; brak deklaracji końcowego odbioru. Telefon T17 nadal niedostępny.

## 20.10.2026 — Codex: P0 grupa 3, działające zakupy, prezenty i stopień 7

- Miejsca bez funkcji pokazują „Wkrótce”; także bezpośrednie wywołanie zakupu nie pobiera monet. Pary rabat w tych miejscach nadal działają, również para-16 przy przyszłej szklarni w m15. Starsze `mapUnlocks` pozostają w zapisie.
- Rabaty 11–12 są dostępne od stopnia 7, po poprzedniej parze. Zmieniono oba skalary mapy, `Tools/Mapa/obiekty.json`, katalog r8 i jego tekst tabliczki. Istniejący pusty wariant tabliczki dostaje cyfrę 7 z czcionki gry; nie zmienia geometrii sprite'a. Numer i odznaka po zakupie wymagają oględzin kadru Unity.
- Nowe prezenty za awans są zastępowane gatunkiem odblokowanym i rzeczywiście sadzalnym w bieżącym katalogu. Sprawdzany jest łączny przyrost nasion przy awansie o kilka stopni; przepełniona nagroda czeka na wolne miejsce. Zachowany podpis `Advance(save)` oraz stare zasoby gracza.
- Nowe `MapaPostepTests`, poprawione oczekiwania scenariusza, Evidence i portu ekonomii. Scenariusz kupuje działającą parę zamiast pustego miejsca. Szczegóły i model przed/po: `Docs/Evidence/Zestaw-2026-10-19/audyt-logiki/P0_2026-10-20.md`.
- Kompilacja całego runtime i testów: 0 błędów, 82 wcześniejsze ostrzeżenia; czyste przypadki NUnit dotyczące prezentów i źródeł generatora PASS poza Unity. `git diff --check` PASS. Testy komponentów, PlayMode i wygląd czekają na końcowy przebieg Unity; nie deklarujemy odbioru tabliczki na podstawie kompilacji.

## 20.10.2026 — Codex: P0 grupa 2, czas, podlewanie, królik i wizyty na straganie

- Cofnięcie zegara o ponad 10 minut naprawia kotwicę bez przyznawania wzrostu; terminy studni i królika są przesuwane razem z zegarem. Starszy zapis nagrody z siatki UTC migruje bez możliwości dwóch nagród na granicy okna, także przy jednoczesnym cofnięciu zegara o 1 lub 3 godziny.
- Królik wraca po pełnych 2 godzinach od odbioru; nagroda i zapis należą do `NativeGarden`. Dłuższy deszcz pozwala wrócić królikowi bez ponownego przełączania pogody.
- Dojrzałej rośliny nie można podlewać ani odsączać. Polecenie, coroutine, HUD, karta rabatki i dymek prowadzą do zbioru; zablokowana pielęgnacja nie nalicza punktów ani zadania `water`.
- Kilka sprzedaży w jednym otwartym panelu daje jednego obsłużonego klienta; wszystkie transakcje płacą pełną kwotę. Samo otwarcie lub przełączanie zakładek nie nalicza klienta. Nowa sprzedaż po zamknięciu i otwarciu panelu rozpoczyna nową wizytę.
- Rozszerzone testy `CzasIPodlewanieTests`, `MapaStraganTests`, rzeczywisty `MapaScenariusz`, historyczne Evidence i port ekonomii. Sceny bez zmian.
- Nowe sprawdzenia: pełna kompilacja C# 0 błędów / 82 wcześniejsze ostrzeżenia; 11/11 czystych metod NUnit wykonanych na .NET z prawdziwymi bibliotekami Unity (bez uruchamiania silnika); kontrole portu Python i `git diff --check` PASS. UI, JSON i coroutine czekają na końcowy przebieg Unity po wszystkich grupach P0. Dowody lokalne: `work/p0-group2-compile.log`, `work/pure-tests/results-group2-final.json`.

## 20.10.2026 — Codex: przejęcie dzisiejszego PR #3 i naprawa kompilacji offline

- Aktualna baza: `ffb82c4` z `claude/project-thread-572om5`; kontynuacja w osobnym worktree `codex/continue-2026-10-20`. Stara kopia na pulpicie i jej zmiany zachowane. Kontekst: `Docs/Handoff/KONTEKST_CODEX_2026-10-20.md`.
- W `Tools/KompilacjaOffline` brakowało śledzonego `Testy.csproj`; `kompiluj.sh` filtrował komunikaty i mógł zgłosić sukces po błędzie samego procesu. Projekt został dołączony, a kod wyjścia procesu jest sprawdzany. Wariant Windows `kompiluj.ps1` korzysta z prawdziwych bibliotek z zainstalowanej Unity 6000.6.5f1.
- Nowa walidacja kompilacji baseline `ffb82c4`: 0 błędów, 82 ostrzeżenia. Negatywne przypadki brakującego projektu/referencji zwracają błąd i nie wypisują „KOMPILACJA OK”. To kontrola typów C#, nie wykonanie testów ani potwierdzenie obrazu gry. Starszy wariant referencji chmurowych ma opisane w README ograniczenia API.
- Uruchomiony osobny baseline Unity batchmode z GPU; wynik zostanie dopisany po zakończeniu. Użytkownik potwierdził brak dostępnego telefonu: T17 na fizycznym Androidzie oczekuje.

## 20.10.2026 — plan dopracowania, PR #2 scalony, P0 grupa 1 (Kronika, zapis, seed), kompilacja offline (gałąź `claude/project-thread-572om5`)

- Przegląd i plan braków (P0 logika, P1 animacje i dźwięk, P2 treść): `Docs/Handoff/PLAN_DOPRACOWANIA_2026-10-20.md`.
- PR #2 scalony do `main` 20.10 (squash `b2e6072`) na prośbę właściciela, bez czekania na CI. Pierwszy przebieg PlayMode na CI: `MapaGraTests` PASS, `T01SceneIntegrityTests` FAIL przez wyciek sceny ogrodu z 14 rabatami — naprawione w `MapaGraTests.TearDown`.
- P0 grupa 1: Kronika bez niewykonalnych zadań (łatka „ciąg dalszy wkrótce” + rozdziały 3–14 przepisane na liczone rodzaje), bezpieczny zapis (kopia `.nieczytelny-*`, migracja nieznanego gatunku do pustej rabatki stokrotek), losowy seed nowego profilu (walidacja przy 31051987). Testy EditMode `KronikaIZapisTests`, kontrole w `MapaScenariusz`, symulacja `audyt-logiki/kronika.py`.
- Nowe narzędzie `Tools/KompilacjaOffline/` — sprawdzanie kompilacji C# (runtime + testy) bez Unity: KOMPILACJA OK.
- Nie uruchomione: Unity (EditMode/PlayMode) — czeka na CI w biurze. Pozostałe grupy P0 (2–4), recenzje i dalsze etapy: `Docs/Handoff/PRZEKAZANIE_2026-10-20.md`.

## 19.10.2026 (wieczór) — polecany zestaw w grze, cieplejsze kolory, audyt assetów i logiki (gałąź `claude/project-thread-2o3ezr`)

- Decyzja właściciela: polecany zestaw A1 + B1 + C + D1 i D2, czcionki „Polecana”, odrobinę przytulniej i cieplej (kolory jak sprzedawca na straganie). W grze (HUD T02 przerabiany w `MapaWyglad`, scena T02 bez zmian):
  A1 karta zadania z rozetą (`MapaPasekZadania`), B1 karta rabatki z pierścieniem (`MapaKartaRabatki`), C nagłówki okien jako wstęgi z ikoną sprawy (`MapaWstega`) i jedno ciepłe, rozmyte tło pod każdym oknem (`MapaTloOkna`), D1 komunikat z ikoną sprawy i kreską czasu, D2 słowa Pani Haliny w dymku z portretem (`MapaKomunikat`), dok pokazuje otwarty ekran (`MapaDokAktywny`), jedna żółta wskazówka ze strzałką (`MapaWskazowka`), jedna nazwa „Spiżarnia”. Czcionki Baloo 2 ExtraBold, Nunito Bold, Playpen Sans SemiBold (OFL) w `Assets/Fonts`, kolory spraw w `MapaPaleta`, grafiki w atlasie `ui.py` (57 elementów, ocieplona paleta; po dopracowaniu 59).
- Poprawki z audytu: etykieta „Sprzedaj plony” stała nad górną krawędzią ekranu (zrzut 06b) — teraz pod plecakiem; zwiędłe rośliny rysowane 2× za duże (inny import `-weak`); paczka rzodkiewki z dziurą → oryginał z Inbox; nowy profil mapy nie „czekał 72 h”; mokra ziemia wg reguły gatunku; liczebniki „rabatka/rabatki/rabatek”; dawna postać gracza wyłączona na mapie (D02).
- Dopracowanie (bez decyzji właściciela, bez zmian ekonomii): dymek nad pustą rabatą pokazuje cenę paczki („Posadź · 18” z monetą), bez monet „Brak monet · 18” na szarym tle, przy zamkniętym gatunku „Niedostępne”; po kupnie nasion innego gatunku na straganie podpowiedź o Spiżarni i „Zmień”; dalsze pary rabat na mapie zamknięte z powodem „Najpierw: Rabaty n–m” (ta sama kolejność co w `MapaGra.Kup`); złote pigułki (np. „Kup”) mają sprite wciśnięty i nieaktywny; cień postaci alfa 0,28 (limit biblii); kropka i znak „Odblokowane” z atlasu UI (59 elementów) zamiast rysunku 48 px w kodzie. Nowe kontrole w `MapaScenariusz`.
- Atlas UI i trzy nowe czcionki poza LFS (`.gitattributes`): środowisko chmurowe nie ma dostępu do lfs.github.com.
- CI (20.10): anulowany run zostawiał w kolejce job `ci` (`if: always()`) czekający na wyłączony runner i blokował grupę concurrency, więc nowsze runy PR #2 stały jako „pending” bez jobów. Teraz `if: ${{ !cancelled() }}` i grupa po numerze PR (`ci-<numer>`).
- Sprawdzone: `sprawdz_unity.py` PASS, scena przepięta `unity.py --tylko-ui`; Unity nie było dostępne w chmurze — EditMode/PlayMode (nowe kontrole `SprawdzZestaw`, kadry 17/17b) na runnerze CI. Ryzyko: bramka draw calls (nowe czcionki i tekstury w HUD).
- Audyty logiki i assetów z dowodami i symulacją ekonomii: `Docs/Evidence/Zestaw-2026-10-19/`. Właściciel przekazał decyzje Claude (19.10, 22:17: „na wszystko masz zgodę, nie chcę podejmować żadnej decyzji”) — decyzje, kolejność wdrożenia i jak zacząć na innym komputerze: `Docs/Handoff/PRZEKAZANIE_2026-10-19_wieczor.md`.

## 19.10.2026 (popołudnie) — makiety banerów i rekomendacje

- Propozycje nowych banerów HUD (pasek zadania, karta rabatki, nagłówki okien, dymek) jako makiety na kadrach gry: `Docs/Evidence/Banery-2026-10-19/makiety/` (+ `banery.py`); zrzuty przed/po: `przed-po/`. W grze bez zmian — czeka na wybór wariantów.
- Wizualizacje z wątku (ekran ogrodu, okna Kroniki, Spiżarni, Urządź i Haliny, warianty pasków, kolory i czcionki): `Docs/Evidence/Banery-2026-10-19/wizualizacje/`; ich źródła HTML do otwarcia w przeglądarce: `prototyp-html/` (README w środku). Polecany zestaw: A1 + B1 + C + D1 i D2, czcionki „Polecana” (Baloo 2 ExtraBold, Nunito, Playpen Sans), jeden kolor na jedną sprawę.
- Rekomendacje i kolejność dalszych prac: `Docs/Handoff/REKOMENDACJE_2026-10-19.md`.

## 19.10.2026 — grafika mapy (074, kontury), pasek R04, Ustawienia, paczki bez ramki, strefy dotyku (gałąź `claude/project-thread-27v3cy`)

- Decyzje właściciela: główny sklep = stragan (dok „Sklep” → stragan Kup, stary arkusz nasion bez wejścia); Dźwięk/Wibracje w kapsule z kołem zębatym w pasku (ostateczne); Album wycofany; dok 5 wejść: Ogród, Sklep (stragan Kup), Spiżarnia (Koszyk), Urządź (okienko „wkrótce” → rozbudowa na mapie), Okolica; Kronika jako okrągły skrót przy pasku.
- Mapa: podłoże pod brzegami koron domalowane Telea, pierścień AA konturu jedzie ze sprite'em (także przy zamrożonych sylwetkach 074/086/050/052); rekonstrukcja max 0. Rendery póz: pas 074 762 → 259 px (lewo), duchy 086 lewo 85 → 10 px; została kreska konturu w pikselach sąsiada przy 051/053 („prawo”).
- UI: pasek w kolejności R04, okienko Ustawień, paczki nasion bez ramki (atlas 2048×1024), wskaźnik Koszyka nie zasłania „Ułóż bukiet”, karty Koszyka z odstępem, strefy dotyku ≥ 48 dp na każdym ekranie (720×1600: 29 → 48 dp), doliczające się liczniki i sprężyste przyciski.
- Sprawdzone: offline 42 + 7, pipeline PASS, EditMode 23/23, PlayMode 225 PASS / 0 FAIL (z kontrolami doku), budżet Ogród 72 draw / 6,5 ms, Mapa 128 / 9,8 ms. Raport: `Docs/Handoff/RAPORT_GRAFIKA_2026-10-19.md`.

## 18.10.2026 (noc) — nowe repozytorium `moj-ogrodek-nowy`, raport i instrukcja dla następcy

- Na prośbę właściciela cała praca (gałąź `claude/mapa-wg-zdjecia`) wypchnięta jako `main` do nowego prywatnego repo
  GitHub `kacperkretowicz-wq/moj-ogrodek-nowy` („Mój Ogródek - nowy”); stare `ember-isles-unity` bez zmian.
- Podpisane dokumenty: `Docs/Handoff/RAPORT_STANU_2026-10-18.md` (co zrobione, stan, braki, decyzje) i
  `Docs/Handoff/INSTRUKCJA_DLA_NASTEPNEGO_AGENTA.md` (zasady, komendy, pułapki, priorytety).

## 18.10.2026 (wieczór) — stragan „Kup/Sprzedaj” i HUD w wyglądzie R04/R07 (lokalny commit, bez pushu)

- Decyzja właściciela: stragan v1 (scena A03 rysowana w kodzie, cienie) odrzucony. Teraz stragan jak R04 panel 4 (Pan Jan w okienku) z zakładkami **Kup** (nasiona z katalogu gry, `BuySeedsForSpecies`) i **Sprzedaj** (transakcja T14 z Basią bez zmian); tła, karty, przyciski, kapsuły paska i ikony doku wycięte z wzorców R04/R07 (lokalny Real-ESRGAN x4), bez napisów, cyfr i cieni wzorca, w jednym atlasie UI (`Tools/Mapa/ui.py`). HUD na mapie podmieniany w grze (`MapaWyglad`), scena T02 bez zmian.
- Sprawdzone: offline 48/48, `sprawdz_unity.py` PASS; EditMode 23/23 (walidator straganu: 3 proporcje × Kup/Sprzedaj × 0/1/4 karty, jeden atlas); PlayMode 221 kontroli PASS, 0 FAIL (zakup płatnych nasion raz mimo podwójnego dotknięcia, zapis, X zamyka; budżet PC Ogród max 68, Mapa max 128 draw calls — osobne tekstury UI przekraczały limit, atlas go przywrócił). Naprawiono losowy FAIL jabłoni w scenariuszu (180 s odnowienia drzewa).
- Runda 2 (noc): ikony z wzorców (konewka, łopatka, torebka nasion z R04 p3; domek „Mój Ogród” z R07 p2 w doku), ikona przycisku zmienia się z „Zbierz”/„Posadź”, wyłączone pigułki ze stonowanym napisem, 121 niskich pól tekstu znów widocznych (m.in. nazwy gatunków w Koszyku), nagłówki/wiersze Koszyka/karty Sklepu jako kafle R04, ceny w Sklepie jako pigułki R07, X panelu miejsca na rogu. EditMode 23/23, PlayMode 221 PASS / 0 FAIL, budżet Ogród 69, Mapa 128 draw calls.
- Dowody: `Docs/Evidence/UI-R04/` (README z checklistą, `compare-*.png` gra vs R04/R07/R01, kadry przed/po). Przekazanie: `Docs/Handoff/MAPA_NASTEPCA_2026-10-18_ui.md`.
- Otwarte decyzje właściciela: dok 4 vs 5 wejść (Urządź/Album bez ekranów), nasiona w dwóch miejscach (Sklep i stragan), premia pierwszych zakupów Basi, Kronika od rozdz. 3 i płatne miejsca bez funkcji (przed T23), potem T15. Telefon i ocena Gemini — nie wykonane.

## 18.10.2026 — T14: stragan z Basią i sprzedaż partii na mapie (lokalny commit, bez pushu)

- Pierwsza sprzedaż odbywa się w panelu straganu, nie przyciskiem „sprzedaj wszystko”: w Koszyku na mapie „Na stragan”, dotyk Basi na mapie też otwiera stragan. Scena „Stragan przy furtce” z oryginałów A03/Inbox (stragan L1, Basia, drzewo, płot, krzewy; bez nowych grafik), karty partii (gatunek, jakość, ×liczba, cena/szt.), −/+/Wszystkie, kwota przed potwierdzeniem, Anuluj i koralowe X.
- Ekonomia: `GardenStall` + `NativeGarden.SellAtStall` (jedyny właściciel monet i zapisu): cena katalog × jakość, przyjęta oferta zużywa wybraną partię i płaci raz (numer oferty odrzuca podwójne dotknięcie i nieaktualną ofertę, zmiana ceny wymaga nowej wyceny); jednorazowe zadanie pierwszej sprzedaży; Kronika `sell`/`serve`; nowe addytywne pole zapisu `stall`. Po pierwszej sprzedaży podpowiedź Rabat 7–8 (40 monet) i strzałka do tabliczki.
- Sprawdzone: EditMode 23/23 (w tym 4 `MapaStraganTests`: transakcja co do monety, double-tap, cena, limit, zapis/odczyt, LayoutValidator w 3 proporcjach), PlayMode 215 PASS / 0 FAIL (Koszyk → stragan → anuluj → sprzedaż 10 → 74 raz → zapis → reload), budżet PC w limitach. Dowody i checklista: `Docs/Evidence/T14/` (compare-*.png).
- Ograniczenia: jedna klientka, bez kolejki/typów klientów, popytu i bazaru (T30); stragan L1 bez markizy z R04; panele w palecie mapy (X i miękki tekst wg STYLE_BIBLE); ocena Gemini nie wykonana; telefon nie testowany. Decyzja właściciela: premia pierwszych zakupów Basi. Następnie T15, a T23 po decyzjach — `Docs/Handoff/MAPA_NASTEPCA_2026-10-18_t14.md`.

## 18.10.2026 — mapa V8: walidacja zakończona, lokalny commit (bez pushu)

- Gałąź `claude/mapa-wg-zdjecia` od `b5c0d80`. V8: podłoże odsłaniane ruchem (`buduj.odsloniecie()`), fizyczne sylwetki iglaków 086/050/052 (`sylwetki.py`, zamknięte kępy wiatru), las z 6 wzorców, obrót NPC bez wąskiej pozy, rdzeń T13 na mapie (jedna reguła podlewania, strzałka na stokrotkę-prezent 25 s, wskazanie sprzedaży, pomoc po bezczynności, Mądrość tylko za potrzebne podlanie, ukryte „+2 rabatki” na mapie), audyt proporcji i strefy dotyku ≥ 48 dp. NativeGarden nadal jedynym właścicielem ekonomii i zapisu.
- Sprawdzone: offline 48/48 PASS, zasłony 4/5/0; Unity batchmode: EditMode 19/19, PlayMode 1/1 z 198 kontrolami PASS (0 FAIL), `Wszystko` 27 PNG i `DiagnostykaKep` — 0 MissingReference/NullReference/error CS. Budżet PC: Ogród 10,26 ms / max 76 draw, Mapa 14,69 ms / 128 draw — 4 bramki +15% PASS bez zmiany limitów.
- Oględziny 1:1 póz dotyku vs V5: 086/050/052 bez obcego ruchu (0 px), czubek i pień 050/052 jadą z koroną. Ograniczenia: pas odsłonięcia 074 ciemniejszy, ale nadal widoczny przy płocie; krótkie nieruchome duchy obrysu 050/052/086 zostały. Grafika nie jest odebrana. Filmy 4×90 klatek; zwrot NPC przy powitaniu bez wąskiej pozy.
- Nie testowano: telefon, haptyka, odsłuch, ASTC, build Android (nie powtarzany). Zastane 191 `.meta` W2, `ProjectVersion.txt` i 8 `shadow*.meta` poza commitem. Pełne wyniki: `Docs/Handoff/MAPA_NASTEPCA_2026-10-18_v8.md` (sekcja 5). Następne: T14 (stragan z Basią), po decyzjach właściciela T23 i T15.

## 18.10.2026 — stabilizacja mapy i efekty: walidacja zakończona, lokalny commit

- Gałąź `claude/mapa-wg-zdjecia`, wejście `108c8de`; zabezpieczono 472 pliki wejściowych zmian. Unity6000.6.6f1 wyłącznie batchmode na worktree. Bez telefonu, sterowania Edytorem właściciela, nowych pakietów/pobrań i pushu.
- Pipeline PASS: 38/38 offline; rekonstrukcja 14 160 168 pikseli z max0; biblioteka95/95 z obu stron atlasu; tab13 poprawna; zasłony Halina4/Basia5/Zdzisław0. Dziesięć płatów w całości w podłożu. QA756 obiektów,8 flag koloru,0 niezgodności atlasu.
- Lokalna sylwetka074/075 V5:25 522 texele; przywrócono jasne liście018/024/026 i66 texeli obrysu086. Las447 obiektów z3 kompletnych wzorców. Pozostałe12 referencji zachowane, bez akceptacji do klonowania. Nowy atlas1024² zawiera9 własnych pustych tabliczek z identyczną alfą/rect/pivot/PPU.
- Efekty i reakcje: podświetlenie konstrukcji, wiatr pól/tabliczek, cienie chmur, błyski3 szyb, ryba/ptak/dym, animacje paneli, pula6 monet wydatku, warianty audio oraz haptyka12ms z osobnym wyłącznikiem. NativeGarden nadal jedynym właścicielem ekonomii i zapisu. Naprawiono pusty placeholder prośby Haliny i callback podglądu EditMode.
- Końcowe Unity: EditMode19/19 PASS; PlayMode1/1, 171 kontroli PASS. Świeży profil6 pustych rabat, szybkie tapy/UI, całe kępy/nogiNPC i rzeczywisty reload14 rabat z120s offline. Zakup m08 przez UI: jedna opłata900,6 monet prezentacji,własna tabliczka i niezmienione bounds.
- Pomiar PC1080×2340 przed capture: Ogród8.887ms/max77 draw; Mapa14.865ms/max126 draw; 1569 aktywnych SpriteRenderer w punkcie pomiaru. Cztery bramki budżetu+15% PASS. To wynik Edytora PC.
- Końcowe QA27PNG bez MissingReference/ShouldRunBehaviour/CS/shader errors, przegląd1:1 i4 filmy po90 kolejnych klatek. Filmy mają nominalne30fps; zachowane realne odchylenia capture nie pozwalają uznać ich za pomiar płynności.
- Android V7 offline IL2CPP ARM64 Succeeded,0błędów; VIBRATE w APK i scalonym manifeście. Nie testowano fizycznej haptyki, odsłuchu, ASTC ani FPS telefonu. Źródła AI,T02 i ton0,25 zachowane;191 W2meta+ProjectVersion i8 dawnych shadowmeta pozostawione poza commitem.
- Ograniczenia jakości: cienki kremowy ślad proceduralnego podłoża074 i niepełne fizyczne sylwetki innych koron pozostają. Pełny odbiór grafiki całej mapy nie jest zadeklarowany. Wyniki,dowody i dalsze kroki: `Docs/Handoff/MAPA_KONTYNUACJA_2026-10-18.md`.

## 18.10.2026 — QA i poprawki mapy w toku, przekazanie na prośbę właściciela

- Sprawdzone w Unity: 19 bazowych kadrów QA przed zmianami (`Docs/Evidence/Mapa/qa/przed/`). Tylko offline: 24/24 testy (kępy8, wycięcia9, maskaAI7) PASS. Nowe C#/shadery i pipeline NIE zostały jeszcze uruchomione w Unity.
- Zapisano kod QA, spójnego wiatru/dotyku kęp, ręcznych korekt 22 pominięć wycięć, naprawy strony atlasu tab13/podglądu, filtrowania, sway/pop rabat, kamery, nóg/separacji NPC, ikon/prowadzenia i rozszerzonego scenariusza save/reload. Źródło AI i ton0,25 bez zmian. Brak nowych commitów/pushu.
- Pierwsze zadanie następcy: naprawić również `unity.py:export_library()` (sztywna strona0), potem pipeline, kompilacja, EditMode/PlayMode i kadry po zmianach. Dawne wyniki11/11 i35 kontroli dotyczą starego stanu.
- Pełny, aktualny stan i kolejność: `Docs/Handoff/MAPA_NASTEPCA_2026-10-18_przerwana.md`. Chmury, błyski szkła, nowe drobne życie, panele/audio/haptyka nie zostały zapisane; pozostałe punkty2–4 do dokończenia po walidacji podstaw.

> **Czytaj najpierw ten plik.** Aktualizuj go przy każdej zmianie statusu karty lub nowej decyzji właściciela.
> Ostatnia aktualizacja: 18.10.2026 (wieczór) — stragan Kup/Sprzedaj i HUD wg R04/R07 (48 offline, 23 EditMode, 221 kontroli PlayMode PASS), lokalny commit bez pushu. Wcześniej: T14 stragan z Basią (23 EditMode, 215 kontroli PlayMode PASS), lokalny commit bez pushu. Wcześniej: walidacja mapy V8 (48 offline, 19 EditMode, 198 kontroli PlayMode PASS), lokalny commit bez pushu. Wcześniej: końcowa walidacja mapy V7: 38 offline,19 EditMode i171 kontroli PlayMode PASS; build Android poprawny, bez pushu. Ograniczenia wycięć opisano jawnie.

## 17.10.2026 (noc, 3) — Grafika mapy „jak topowe gry”: ostrość, wycięcia, ton, postacie, dotyk (Claude, `claude/mapa-wg-zdjecia`)

Zlecenie Kacpra: dużo rzeczy niewyraźnych i źle wyciętych, kolory o 20–30% za mocne, ludziki chodzą dziwnie
i wchodzą pod tekstury; grafika ma robić wrażenie jak topowe gry (Hay Day, Township), z detalami i reakcjami.

- **Ostrość (największa zmiana):** zdjęcie 941×1672 było powiększane klasycznie — stąd miękkość. Za zgodą
  właściciela pobrane oficjalne Real-ESRGAN (xinntao, v0.2.5.0, BSD-3, ~45 MB, poza repo: `Desktop/Nowy folder (4)/narzedzia/`),
  model `realesrgan-x4plus-anime`: zdjęcie 4× z czystymi konturami → `ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy_ai_x4.png`
  (LFS; `Tools/Mapa/wyostrz.py` odtwarza). Pipeline w skali **3×** (`common.SCALE = 3`, PPU 300): kadr Ogród ≈ 1 teksel
  na piksel telefonu. Atlas 2×4096² (strony według wiersza rysowania — draw calls jak przed zmianą: Ogród 69, mapa 121),
  podłoże 2823×5016 (max 8192), na telefonach **ASTC 4×4** (wcześniej nieskompresowane RGBA32). Złożenie warstw = obraz
  wyostrzony co do piksela (`roznica.json` max 0).
- **Czyste wycięcia:** `Tools/Mapa/wyciecia.py` — klasyfikator koloru (histogramy Lab: widoczna trawa/droga vs wnętrza
  obiektów) oddaje podłożu trawę i drogę doklejone do 677 drzew, krzewów, płotów i drobnych konstrukcji (~17% pikseli
  obiektów). Obiekty kołyszą się i przygasają bez „ramki” trawy; podłoże pokazuje tam prawdziwe piksele zdjęcia.
- **Kolory −25%:** globalne `_MapaOdbarwienie` w shaderach `Mapa Wiatr`, `Mapa Strumien` i nowym `Mapa Ton` (podłoże,
  runo lasu, ziemia i rośliny rabat, postacie, efekty); suwak `MapaWiatr.odbarwienie` (domyślnie 0,25, `unity.py` → `ODBARWIENIE`).
  Tekstury i oryginały gry bez zmian; stary ogród (T02) bez zmian.
- **Postacie:** przyczyna „znikania” — trawa i droga w sprite'ach drzew rysowały się nad ludzikiem; po wycięciach
  zasłonięcia > 25% sylwetki na trasach spadły z 132 do 9 punktów (zostały 27% przy prawdziwym krzaku). `zycie.py` liczy
  koszt zasłonięcia w A* (trasy omijają miejsca za koronami i straganem). `MapaNpc`: trasa wygładzona Chaikinem, ruch po
  długości łuku z ruszaniem/hamowaniem, obrót z histerezą (bez migotania lewo-prawo), spokojny krok ~1,7/s, miękki cień.
- **Detale i reakcje:** potrząśnięte drzewo sypie liśćmi (kwitnące — płatkami), budynki/skrzynie/ule/łódka sprężyście się
  bujają z obłoczkiem kurzu, dotyk wody — kręgi. Rośliny rabat mapy o 15% mniejsze (mieszczą się w skrzyniach).
- **Sprawdzone w Unity (batchmode, platforma Android):** kompilacja 0 błędów, EditMode 11/11 (PPU 300), PlayMode
  `MapaGraTests` PASS — 35 kontroli; kadry `Docs/Evidence/Mapa/play/`, rendery `Docs/Evidence/Mapa/unity/`.
  Build APK pomiarowy Succeeded (6,9 min). **Na telefonie nie sprawdzone** — P30 Pro odłączył się (bateria 9%).
  Edytor (nie telefon): kadr Ogród 15,0 ms, mapa 21,0 ms bez limitu.

## 17.10.2026 (noc, 2) — Pomiar FPS na telefonie: HUAWEI P30 Pro (Claude, `claude/mapa-wg-zdjecia`)

- Za zgodą właściciela (licencje Unity i Android SDK) zainstalowany moduł Android dla Unity 6000.6.6f1 (Android Build
  Support, OpenJDK 17, SDK/NDK r27c; ~2,5 GB, 6 min). Nowe narzędzia: `Assets/Editor/Mapa/MapaBuildAndroid.cs`
  (menu/batchmode „Build Android (pomiar FPS)”: APK IL2CPP/ARM64, release, pakiet `com.emberisles.mojogrodek`, ustawienia
  gracza tylko na czas buildu) i `Assets/Scripts/Mapa/MapaPomiarFps.cs` (tylko z define `MAPA_POMIAR_FPS`). Pierwszy build
  33,7 min, kolejny 4,3 min; APK 83 MB w `Desktop/Nowy folder (4)/builds-android/` (poza repo).
- **Wynik na urządzeniu** (HUAWEI P30 Pro VOG-L29, Kirin 980, Mali-G76, Vulkan, Android 10, ekran 1080×2340 @ 60 Hz,
  bateria 9% w ładowaniu, nowa gra: 6 rabat, 1534 SpriteRenderery), po 15 s pomiaru na fazę:
  Ogród 60,5 FPS (p99 16,5 ms, klatki > 20 ms 0,1%), cała mapa 60,5 FPS (p99 16,5 ms, 0,1%), Ogród + deszcz 60,5 FPS
  (p99 16,6 ms, 0%), przesuwanie przybliżonej mapy 60,5 FPS (p99 17,0 ms, 0%). Pojedyncze najdłuższe klatki 28–31 ms
  (tuż po zmianie kadru). Dowody: `Docs/Evidence/Mapa/telefon/pomiar-fps-p30pro.txt`, `p30pro-wynik.png`.
- **Zastrzeżenia (nie zgadujemy):** Huawei APS (oszczędzanie energii w grach) rozpoznał aplikację jako grę i renderuje ją
  w 720×1560 skalowanym do ekranu (`sys.aps.game.pkgname`, `mCompatFrame 720x1560`) — tak dostaje ją każdy gracz z tym
  ustawieniem; pełne 1080×2340 nie było mierzone. Zapas ponad 60 FPS nieznany: ekran ma 60 Hz, czas CPU z FrameTiming
  zawiera czekanie na vsync, a Mali/Vulkan nie podaje czasu GPU. Pomiar przy 9% baterii (możliwe dławienie — mimo to 60 FPS).

## 17.10.2026 (noc) — Mapa: leśna polana z Rabatami 13–14, przebudowa przez pipeline (Claude, `claude/mapa-wg-zdjecia`)

- **Poprawki z poprzedniej sesji potwierdzone w Unity:** górny pas lasu bez prostej krawędzi, strumień wypływa spod drzew
  (`Docs/Evidence/Mapa/unity/unity-mapa-1080x2340.jpg`); panel miejsca nie nachodzi na dymek statusu HUD (`play/10-panel-miejsca.png`).
- **Rabaty 13–14 (para-14, stopień 13):** zdjęcie nie ma na nie miejsca (sprawdzone maską wolnej trawy: żaden wolny skrawek
  nie mieści dwóch rabat, podwórko ogrodu i plac oranżerii są pełne). Decyzja: **leśna polana w lesie dorysowanym pod
  zdjęciem**, na końcu drogi na południe, z własną tabliczką „13” (liczba = stopień z katalogu, jak na pozostałych tabliczkach).
  Kadr zdjęcia zostaje 1:1 (`roznica.json` max 0). Nowe miejsce `m13` „Leśna polana” sprzedaje para-14 (160 monet);
  Oranżeria (15) sprzedaje już tylko Rabaty 15–16 i budynek. Rabaty to kopie rabat 15–16 (sprite atlasu + rama), tabliczka
  to tabliczka 4 z liczbą 13 w czcionce gry (Baloo 2). Runo: jasna trawa, piaszczysty plac, droga ze zdjęcia doprowadzona
  do placu, przejście bez szwu. Na telefonie 1080×2340 polana jest widoczna w widoku całej mapy; na 1080×1920 po przesunięciu.
  Pliki: `Tools/Mapa/polana.py` (nowy moduł), pole `polana` i miejsce `m13` w `obiekty.json`, zmiany w `las.py`, `rabaty.py`,
  `unity.py`, `podglad.py`, `sprawdz_unity.py`.
- **`MapaBudowniczy`:** dawna odbudowa sceny natywnym API (sama warstwa zdjęcia, bez logiki gry — mogła nadpisać scenę gry)
  usunięta; menu **Tools/Ember/Mapa/Przebuduj scenę MapaOgrodu (Tools/Mapa)** uruchamia pipeline Pythona (`unity.py`, bez
  `Library/MapaWork` — `wszystko.py`). „Sprawdź assety” obsługuje obiekty polany.
- **Sprawdzone w Unity (batchmode):** EditMode `MapaOgroduTests` 5/5 (nowy test: każda rabata zapisu 0–15 ma rabatę na mapie)
  + `T02ProtectedGardenTests` 6/6; „Sprawdź assety” PASS (766 obiektów = 763 ze zdjęcia + 3 polany, 14 miejsc); PlayMode
  `MapaGraTests` PASS — 35 kontroli, w tym polana: panel „Od stopnia 13 · Rabaty 13–14 · 160 monet”, zakup par 9–10, 11–12
  i 13–14 przez `MapaGra.Kup`, ziemia gry na polanie, tabliczka z zielonym znakiem, sadzenie na rabacie 13
  (`play/12-polana-panel.png`, `play/13-polana-kupiona.png`). Offline: `sprawdz_unity.py` PASS.
- Wydajność w Edytorze (nie telefon): kadr Ogród 8,6 ms / 67 draw calls, cała mapa 17,8 ms / 116 draw calls, 1644 SpriteRenderery.
- **Nie zrobione / blokery:** pomiar FPS na telefonie — na tym PC nie ma modułu Android (Unity 6000.6.6f1 ma tylko Web)
  ani adb/telefonu. Materiały katalogu: z wpisów mapy wymagają ich tylko `parcela-2` (Łąka sąsiadki, stopień 8:
  3 deski, 2 kamienie, 1 sznurek) i `pasieka` (po premierze); w grze nie ma źródła materiałów — decyzja właściciela.
  Sesja Claude nie ma podłączonego serwera Unity MCP (praca przez Unity CLI i batchmode).

## 17.10.2026 (wieczór) — Mapa jako ekran gry: działające rabaty, życie, odblokowania (Claude, `claude/mapa-wg-zdjecia`)

- **Unity jest na tym PC** (Hub, Edytor 6000.6.6f1; projekt zapisany w 6000.6.5f1 — otwiera się bez zmian, `ProjectVersion.txt` nie jest commitowany). Praca w batchmode na worktree `wt-mapa`, żywy Edytor właściciela nietknięty.
- **Sprawdzone w Unity:** pierwszy import (kompilacja 0 błędów), `Tools/Ember/Mapa/Sprawdź assety mapy` PASS (763 obiekty, 13 miejsc), EditMode `MapaOgroduTests` 4/4 i `T02ProtectedGardenTests` 6/6, PlayMode `MapaGraTests` (scenariusz gracza, 26 kontroli) PASS. Rendery Ogród/Mapa 1080×2340 i 1080×1920 + `compare-*.png`: `Docs/Evidence/Mapa/unity/` (średnia różnica do zdjęcia 3,4–6,2/255 — skalowanie). Kadry z gry: `Docs/Evidence/Mapa/play/`.
- **Decyzja (rola ekranów):** mapa przejmuje rolę sceny ogrodu. `MapaOgrodu` wczytuje `MojOgrodekSprite` **addytywnie** jako silnik gry (NativeGarden: logika, ekonomia, zapis, HUD) i ukrywa jego stary świat (warstwa 31, kolizje wyłączone). Plik sceny ogrodu, 6 rabat, 36 kwiatów i stół Basi **bez zmian** (T02 PASS). Jeden właściciel ekonomii i zapisu: NativeGarden/GardenSaveRepository; mapa woła jego metody (WaterSelected, DrainSelected, HarvestSelected, Reward, ClaimGuest, GardenExpansion.Expand).
- **Rabaty:** 14 rabat zdjęcia = `NativeGarden.beds` (0–5 ogród, 6–7 tabliczka 1, 8–9 tabliczka 4, 10–11 tabliczka 10, 14–15 tabliczka 15). Rama ze zdjęcia (wnętrze wycięte, `Tools/Mapa/rabaty.py`), ziemia `bed-soil-dry/ok/wet` dopasowana afinicznie do wnętrza, 6 roślin z `GardenSpeciesCatalog` (fazy 0–3). Ziemia ciemnieje po podlaniu i jaśnieje przy wysychaniu; lekka susza = przygaszenie i pochylenie, silna = sprite `<gatunek>-weak`. Dotyk: wybór + bujnięcie + dymek akcji (Posadź/Podlej/Odsącz/Zbierz), drugi dotyk wykonuje akcję. Konewka, krople, rozbryzgi, odpowiedzi i loty plonu/monet — istniejące systemy (dodane pole `skala`, domyślnie 1 = ogród bez zmian).
- **Życie:** shader `MojOgrodek/Mapa Wiatr` (kołysanie od pivota; dane obiektu w kolorze wierzchołka, bo batching sprite'ów kasuje object space), dotknięte drzewo się potrząsa, z jabłoni spada jabłko (+1 moneta, limit 6/sesję, odnowienie 3 min), płynący strumień (`MojOgrodek/Mapa Strumien` + maska z `zycie.py`), łódka, dym z 4 kominów, pszczoły przy 3 ulach, motyle (GardenButterfly nad rabatami + kopie nad polem kwiatów), ptaki nad lasem, deszcz z przycisku HUD (przyciemnienie mapy), królik z deszczu (ClaimGuest +12). NPC: Halina (od swojego domu do ogrodu gracza, rozmowa z HUD), Basia (ogród ↔ stragan 9), Pan Zdzisław (droga do mostu) — kopie oryginalnych postaci, trasy A* po ścieżkach zdjęcia, chód proceduralny.
- **Zakupy:** panel miejsca ma „Kup” wg katalogu r8 (monety ze stanu gry). Pary rabat przez GardenExpansion (40/80/120/160/200), budynki/miejsca zapisywane w `UnityGardenSave.mapUnlocks`. Po zakupie: iskry, tabliczka bez liczby + zielony znak, nowe rabaty działają. Zamknięte miejsca przygaszone, dostępne ze złotą kropką. Zagroda i szlaki: „Wkrótce”.
- **Druga część sesji:** scenariusz PlayMode rozszerzony do 30 kontroli (ruch bez dotyku 3,8–4,1% pikseli w 0,45 s, płynący strumień, panel miejsca, rozmowa z Haliną, statystyki renderu) — PASS w Unity. Poprawki panelu, przycisku „Mapa”, limitu przybliżenia i animatorów sprawdzone w Unity; rząd lasu zakrywający górną krawędź zdjęcia i niższy panel miejsca — **tylko offline** (render w Unity do zrobienia). Zapis sesji, plan, lista zadań i wytyczne pracy z Unity (batchmode, Unity CLI, MCP): `Docs/Handoff/MAPA_SESJA_2026-10-17.md`.
- **Znane braki (do zrobienia):** rabaty 13–14 (para-14) nie mają miejsca na zdjęciu (sprzedaje je tabliczka 15, ale bez obrazka na mapie); materiały (deski/kamienie/sznurki) z katalogu pominięte; górny pas lasu — poprawka offline, czeka na render w Unity; brak pomiaru FPS na telefonie (Edytor: 16,6 ms przy limicie 60 FPS, 1558 SpriteRendererów); `MapaBudowniczy.Przebuduj` nie odtwarza jeszcze nowych komponentów (źródłem jest `unity.py`).

## 17.10.2026 — Mapa i ekran gracza 1:1 wg zdjęcia (Claude, gałąź `claude/mapa-wg-zdjecia`)

- Zlecenie Kacpra 17.10 (czat): ekran gracza i mapa **1:1 jak zdjęcie**, wszystko jako assety Unity, logika poprawiona tam, gdzie zdjęcie kłóci się z grą; pełna zgoda na zmiany. Wzorzec: `ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy.png`.
- Ocena r17 (poprzednia sesja, wpis niżej): układ odtworzony z **istniejących** assetów projektu i dorysowanych powierzchni, dlatego nie wyglądał jak zdjęcie. Zostaje w historii (commit `8c6d4b7`); nowa mapa go nie używa ani nie usuwa.
- Nowe: pipeline `Tools/Mapa` (README) rozkłada zdjęcie na podłoże + **763 osobne obiekty** (85 konstrukcji z `obiekty.json`, ~680 roślin automatycznie), atlas 4096², las nad/pod zdjęciem (463 drzewa z biblioteki czystych drzew), biblioteka 109 pojedynczych sprite'ów do ponownego użycia. Złożenie = zdjęcie co do piksela (`Docs/Evidence/Mapa/roznica.json`: max 0).
- Unity: scena `Assets/Scenes/Mapa/MapaOgrodu.unity` (pierwsza w Build Settings; `MojOgrodekSprite` zostaje). Skrypty `Assets/Scripts/Mapa` (kamera Ogród/Mapa, miejsca z katalogu r8 z tabliczkami 1/4/5/8/9/10/12/15/Wkrótce, panel, odczyt stopnia z zapisu — tylko odczyt, odblaski wody, powrót z ogrodu na mapę), Editor `Tools/Ember/Mapa/*`, test `MapaOgroduTests`.
- Logika: numery tabliczek zdjęcia = progi katalogu (para-08 1, para-10 4, szklarnia-1/łowisko 5, parcela-2 8, szklarnia-2 9, para-12 10, pasieka 12, szklarnia-3 15), zagroda „Wkrótce” (T31), drogowskazy = wyprawy „Wkrótce”. Chronione 6 rabat / 36 kwiatów / stół Basi w scenie ogrodu **bez zmian**.
- Przekazanie dla następcy: `Docs/Handoff/MAPA_PRZEKAZANIE.md`.
- Kontrole: `sprawdz_unity.py` PASS (YAML, 4511 bloków, fileID, hierarchia, sprite'y w atlasie, pola skryptów, GUID bez kolizji). **Unity nie uruchamiano, C# nie kompilowano** (brak Edytora na tym PC) — odbiór: otworzyć projekt, `Tools/Ember/Mapa/Sprawdź assety mapy`, EditMode `MapaOgroduTests`, Play na `MapaOgrodu`.

## 17.10.2026 — W2 r17: mapa wg zdjęcia właściciela (Claude, gałąź `claude/mapa-wg-zdjecia`)

- Zlecenie Kacpra 17.10 (czat): mapa i sceneria jak na przesłanym zdjęciu, na naszych assetach, z poprawą tego, co na zdjęciu nielogiczne. Baza: `codex/w2-budowa` @`784900d` (WIP 17.10, zawiera W1-r9).
- Nowy układ: rdzeń W1 bez zmian w środku (dom, 24 miejsca rabat, 36 kwiatów, stół Basi, bramy); wokół gęsty las z polanami, strumień po prawej z mostem (droga do wsi), staw z pomostem i łódką, kręte ścieżki. Kierunki jak na makiecie v3. Miejsca z katalogu odblokowań z numerami = `stopien`: plac targowy 1, pary rabat 1 i 4, tunel 5, Łowisko 5, Łąka sąsiadki 8, Bukiety 10, Pasieka 12, Pole 13, Sad 15, Herbaciarnia 16, Zagajnik 19, Polana 20, Przystań 24, Młyn 30, Wzgórze 35, Oranżeria 45; zagroda „Wkrótce” (T31).
- Poprawki logiki zdjęcia: szklarnie 5/9/15 to ulepszenia jednego GH (tunel w rdzeniu); plac targowy przy drodze ze wsi, z dala od domu; Pasieka i Herbaciarnia na Łące sąsiadki (parcela 2) obok domu Haliny; Oranżeria w Zagajniku (parcela 4); Przystań/Łowisko przy Polu (parcela 3); zagroda poza rdzeniem.
- Assety: tylko oryginały projektu (bajtowe kopie dla skal, z mipmapami); dorysowane kodem tylko powierzchnie (łąka, runo, strumień, staw, ścieżki, bruk, bruzdy, most, pomosty, łódki).
- C#: `W2R17Contract` (dane + scena), gałęzie r17 w `W2PlanContract`, `W2LayoutValidator`, `W2FarmGenerator` (bez rombów działek i proceduralnego płotu; numery z `poziom_tabliczki`), `W2ReviewRunner`, `PlanLogicValidator.VillageMarket`. Testy `W2R17Tests`; `W2FarmGeneratorTests` (r16) `[Ignore]`.
- Offline: `verify17.py` 0 błędów; port L3/L4/L8 0 FAIL; `scene_logic_lint` — tylko stare reguły straganu W1 (r17 ma gałąź C#). **Unity nie uruchamiano, C# nie kompilowano**; `W2Farma.unity`/prefab do przebudowy generatorem. Podgląd PIL: `Docs/Evidence/W2-r17/`. Bez merge.

## 17.10.2026 — W2 r16b: przyczyna sześciu FAIL naprawiona offline

- Wejście `odbior-r16b-2/editmode.xml` / `editmode.log`: **75/81**. Wszystkie sześć FAIL dochodzi do tego samego LayoutValidator; R12/R13/R14/R16 przechodzą wcześniejsze asercje. Pełna alfa `R16-LAKA-N-krzew-1`: górny margines **9,42477 → 150,52029 px**, wymóg **24 px**. Sprite istnieje; generator nie sprawdzał kadru nowych krzewów. Sonda rzeczywistych metod C# `W2PlanContract`, `Project` i `AlphaBounds` odtwarza dokładnie jeden błąd na wejściowym planie i zero po poprawce.
- Generator odrzuca pozycje krzewów/podszytu/ula bez pełnego marginesu. Nowa kontrola danych C# dzieli listę wyposażenia z LayoutValidator; niezależna kontrola Python i regresje starej pozycji/czterech krawędzi. **Testy EditMode bez zmian**, liczba 81 i wszystkie progi zachowane. **105 elementów wyposażenia**, minimum marginesu **58,35839 px**.
- Nowe offline: **Python W2 99/99, C# 76/76, geometria 584/584, PlanLogic 5412 PASS / 0 FAIL, asercje danych NUnit 14/14**, kompilacja 6 assemblies; kontakt/strefy/naturalność/krajobraz/lint 0 FAIL, korpus 14/14, zgodność lint↔C# bez rozjazdu, testy upstream 56+9 PASS. Trawa **46,97468% PIL** wobec 46,9672% na wejściu; istniejąca bramka 45–60% bez zmiany, przy orientacyjnym celu 50–60% nie przebudowywano gęstości.
- Zmieniło się **16 rekordów północnej łąki** (krzew + 15 drobnych nasadzeń); 0 dodanych/usuniętych obiektów. **135 pełnych rekordów rdzenia**, 50 przeszkód, 20 działek, targ, sad, grupy kwiatów, pasieka, drogi i kamera identyczne z wejściem. Sceny/prefab, W1/v3, oryginały, importery i rejestr bez zapisu/zmiany. Dowody i backup **4910 SHA256**: `/workspace/koordynacja/review/w2-budowa/fix-r16b-frame/`; porównania PIL 2×/3× i R04 w `preview/`, dopisano nadrzędny `STATUS.md`.
- **Unity nie uruchamiano**, nie ma nowego 81/81 ani renderu/save/reload/prefab. Koordynator musi zregenerować scenę z poprawionego planu i wykonać nowy odbiór. Bez commit/push/merge, instalacji, kredytów i odczytu danych logowania.

## 17.10.2026 — W2 r16b: kontynuacja zakończona offline (bez Unity)

- Kontynuacja częściowego r16b po limicie na `5255ef5`, bez restartu: podejście pasieki wpadało w jej własny kontakt powiększony o margines drogi. Teraz uwzględnia rzeczywistą podstawę; regresja odtwarza stary wyjątek i potwierdza wolną trasę po poprawce. Uzupełniono fixturę bramki 81 EditMode oraz usunięto wyjątek C# przy brakujących strefach (nadal wynik FAIL walidacji).
- Nowe wyniki: `prepare`/`verify`/preview PASS, **584/584 geometria, 5412 PlanLogic PASS / 0 FAIL, Python W2 97/97, C# 67/67, wybrane asercje NUnit offline 14/14**; kompilacja 6 assemblies. Kontakt/strefy/naturalność/krajobraz, lint i korpus PASS. **81 EditMode nie uruchamiano** — brak odbioru Unity.
- Targ od działki 10 **4,637 kratki**, od pełnej alfy jej tabliczki **2,801**; każda łąka ma rzeczywiste grupy **3/4/4/4/5**, drobne kwiaty/trawę i dwa większe krzewy. Kamienne dojścia, oprawa obu brzegów, ławki oraz zamknięty ul L15 zachowane. Trawa **46,9672% PIL**. Kadry porównawcze 2×/3×, samoocena i wzorce repo w `r16-audyt/resume-r16b/preview/`.
- Polerka: 0 realnych nierozwiązanych alarmów według autora offline. Surowe `REVIEW_REQUIRED` zachowane: jeden wspólny kandydat dla 49 krzewów `gold-bush` obejmuje wiszące boczne liście 14–16 px nad stopą. Niezależny pomiar właściwej podstawy: pokrycie 1,0 i 0 luk we wszystkich 49; progi/narzędzie/grafiki bez zmiany. Diagnoza w `POLERKA_TRIAGE.json` i `polish-canopy-probe.json`; nie zastępuje oceny koordynatora.
- Ochrona: **135 pełnych rekordów wewnątrz rdzenia**, **50 pełnych rekordów przeszkód**, geometria/poziomy **20 działek** i kamera bez zmiany względem wejścia r16. W1/v3, sceny/prefab i oryginały bez zapisu; `git diff --check` PASS. Dowody: `/workspace/koordynacja/review/w2-budowa/r16-audyt/resume-r16b/`, `WYNIKI_FINALNE.json`, `protection.json`, `AUDYT.md`; dopisano nadrzędny STATUS.md. Bez Unity, commit/push/merge, pakietów, kredytów i odczytu danych logowania.
- Historyczne wejście `codex/w2-budowa` przed r16: odbiór koordynatora `odbior-r15c/` **75/75**, 0 FAIL, 47,76% trawy. Wygląd nadal NIE dla Kacpra; nowy odbiór obrazu/Unity pozostaje otwarty.
- Zakres: odstęp targ–działka 10 ≥1 kratki, łąki w grupach 3–7, kamienne dojścia i oprawa stawów, 1–2 zamknięte miejsca we wnętrzu. Chronione rdzeń/kamera/W1/v3/50 przeszkód; bez zmian cen i progów istniejących działek.
- Wejście zabezpieczone w `/workspace/koordynacja/review/w2-budowa/r16-audyt/before/`, hashe w `hashes-before.json`. Planowane zmiany wyłącznie generatora/danych W2, lokalnych pochodnych i kontraktów/testów, dokumentacja; bez Unity, commit/push/merge, pakietów, kredytów i danych logowania.


## 17.10.2026 — W2 r15: prefiksy dosadzeń i izolacja fixture sąsiedztwa (offline PASS)

- Wejście: `odbior-r15/editmode.xml`, **73/75**, branch `codex/w2-budowa`, HEAD `431e604`, zastany diff r15 zachowany. To wynik Unity sprzed tej poprawki; nie deklarujemy nowego 75/75.
- `AddedLandscapeKeepsParcelSignsVisibleAndCoreFixed`, linia 738: brak `R15-` na liście prefiksów odrzucał **75 z 1374 dosadzeń**. Dodano jawny prefiks r15 i komunikat z ID; wszystkie asercje rdzenia, straganu, tabliczek i liczby drzew pozostają. Pełna metoda przechodzi offline z rzeczywistymi `Project`/`AlphaBounds`.
- `R14RejectsIdenticalNearestMeadowSources`: warianty r14 łamały skalę r15, a pierwotna para była oddalona o **47,8066 px**, poza progiem 25 px. Fixture wybiera najbliższą parę **R15-LAKA-N-011/014, 24,0716 px**, bez przesuwania obiektów; zmienia tylko rejestry na warianty tego samego źródła o szerokości **26,784 / 39,744 px**. Wymaga dokładnie jednego FAIL: `LAKA-N sasiedzi`; skala i wszystkie inne reguły muszą przejść. Kontrola C# RulesTests odpowiada temu fixture.
- Nowe offline: **6 assemblies skompilowanych, C# rules 61/61**, **9/9 prób NUnit z wyekstrahowanymi pełnymi metodami** (odtworzenie obu starych błędów, poprawione metody i negatywne próby). Kontrola odrzuca też zasłoniętą tabliczkę działki, przesunięty rdzeń, nieznane dosadzenie i zmianę liczby drzew. Adaptery zastępują odczyt JsonUtility/hierarchii, nie silnik ani render.
- Ochrona: **567 hashy**, jedyna zmiana w tym zakresie to `RulesTests.cs`; **566 pozostałych identycznych**, brak utraty plików. Dane, generator, walidatory, scena/prefab i grafiki r15 bez zmiany. Zapis repo wyłącznie w dwóch plikach testów i tym stanie; dopisano nadrzędny `STATUS.md`. Backup/diff/logi: `/workspace/koordynacja/review/w2-budowa/fix-r15-tests/`.
- **Unity nie uruchamiano**, bez commit/push/merge, pakietów, kredytów i odczytu danych logowania. Nowy przebieg 75 EditMode pozostaje do odbioru koordynatora.

## 17.10.2026 — W2 r15: czytelne kępy, wnętrze i targ (offline PASS; bez Unity)

- Dokończono zastany diff po limicie; backup 59 plików w `r15-audyt/resume-before/`, wejście w `before/`. R14 69/69, 0 FAIL i 50,49% to wyłącznie historyczny odbiór. Karta T52, dokumenty i obrazy wzorcowe repo oraz HAYDAY_POMIARY przeczytane/obejrzane.
- Łąki **20+20 czytelnych kęp**, 6 źródeł, szerokość **26,784–60,48 px**; 0 pyłu, CV **0,342/0,326**, gęstsze środki i nieregularne brzegi. Dwa zagajniki **5+12 drzew**, trzy grupy miedz/snopa/skrzyni, solitery i kwietniki. Targ: margines 90 px, narożnik poza pełną alfą tabliczki 10 (+24 px), 2 skrzynki warzyw, 2 kosze, 3 donice, rezerwowe stoisko Locked z połączonym dojściem. Naprawiono donicę na drodze/przed straganem, dolny kwietnik przy brzegu, typ/dojście stoiska i duplikat ścieżki płotka w rejestrze.
- Nowe offline: geometria **538/538**, PlanLogic **5287 PASS / 0 FAIL**, C# **59/59**, Python W2 **87/87**, upstream **56+9**, korpus **14/14**, kontakt/strefy/naturalność/lint **0 FAIL**; 1729/0 ostrzeżeń statusu źródeł, brak rozjazdu C#/lint. Kompilacja **6 assemblies**; **75 EditMode tylko skompilowano**. Trawa **47,426242% PIL**, cały telefon bez cieni, cyfr i tintów.
- Polerka: żądany surowy odczyt zapisanej sceny r14 w `polerka/`; spójny eksport planu/PIL r15 w `polerka-plan/`. Triage **2794** kandydatów, **0 detached shadows / 0 realnych nierozwiązanych**, brak nowych podstaw na drogach. Kadry 10 obszarów 2×/3×, wzorce repo, telefon 360 px i samooceny w `r15-audyt/`; ocena autora **8/10 PIL**, nie odbiór Kacpra.
- Ochrona: **131 pełnych rekordów rdzenia**, 4 bramy, kamera, 20 działek i **50 pełnych rekordów przeszkód** identyczne z r14. Audyt **3813 SHA256**, w tym **3357 chronionych**, 0 nieoczekiwanych zmian/utraty plików. W1/v3, scena/prefab i oryginały nietknięte. Dowody: `/workspace/koordynacja/review/w2-budowa/r15-audyt/`, `AUDYT.md`, `WYNIKI_FINALNE.json`, `POLERKA_TRIAGE.json`.
- **Unity nie uruchamiano.** Nowy LayoutValidator sceny, render/gęstość Unity, XML 75/75, save/reload/prefab i odbiór wyglądu do koordynatora. Bramka odrzuca historyczny XML r14 69/69. Bez commit/push/merge, pakietów, kredytów i odczytu danych logowania. Dopisano nadrzędny STATUS.md.

## 17.10.2026 — W2 r14: naturalny krajobraz i czytelny targ (offline PASS; bez Unity)

- Historyczny odbiór r13 **64/64, 0 FAIL, 48,73% trawy**, nadal NIE dla Kacpra. Po restarcie zabezpieczono częściowe zmiany w `r14-audyt/resume-before/`; pełny backup wejścia w `before/`. Odczytano T52, dokumenty i wszystkie obrazy wzorcowe z repo.
- Generator: nieregularne łąki **125/113 elementów**, 6 źródeł kwiatów, zmienne rozmiary, drobne kwiaty i gęstsze środki; CV odstępów **0,372/0,385**, 0 identycznych najbliższych par. Las: 4 gatunki (liściaste, iglaste i dwa dzikie owocowe), 3 rozmiary, zatoki skraju i podszyt. Targ w pełnym kadrze z marginesem, poza działkami/tabliczką 10: tylne stoisko, towar po bokach, sprzedawca, meble i donice; 2 przy wejściu. Dwa solitery, dwa kamienie, dwa kwietniki i pusty drogowskaz; ścieżki do istniejących ławek.
- Naprawiono realne kontakty: nasiona na dojściu, drzewo przy stole, niskie gałęzie przy drodze, trasa przy nodze ławki, przesłanianie stoiska tabliczką oraz stare punkty obsługi targu. Dolne 18% alfy drzew objęte kontrolą Python/C#, nogi mebli niezależną regresją. Polerka odtwarza zgłoszone **1425/52/50/228**; 1425 to rozjazd r13/r14 i proceduralne ID, 50 to przeszkody w swoich działkach. Pełny triage pozostałych alarmów i próby stóp tabliczek: `POLERKA_TRIAGE.json`; 0 realnych nierozwiązanych kandydatów, 0 detached shadows, 0 nowej zieleni/mebli na drogach.
- Końcowe offline: geometria **492/492**, PlanLogic **5771 PASS / 0 FAIL**, C# **56/56**, Python W2 **81/81**, upstream **56+9**, korpus **14/14**, kontakt/strefy/naturalność/lint **0 FAIL** (1891/0 ostrzeżeń źródłowych); **6 assemblies** skompilowanych. Trawa PIL **50.155785%**. Powtarzalność **350 plików**, ochrona **4565 SHA256**, w tym 4547 bez zmiany i 18 dozwolonych zmian; **131 pełnych rekordów rdzenia**, 4 bramy, kamera, 20 działek i 50 przeszkód bez zmiany. W1/v3, scena/prefab i oryginały nietknięte. Kadry 2×/3× i samoocena 8/10 PIL w `r14-audyt/final/`; nie jest to odbiór właściciela.
- **Unity nie uruchamiano. 69 EditMode tylko skompilowano**; nowy render, LayoutValidator sceny i save/reload/prefab do koordynatora. Bramka odrzuca historyczne 64/64 r13. Bez commit/push/merge, pakietów, kredytów i odczytu danych logowania. Wyniki `r14-audyt/WYNIKI_FINALNE.json`, ocena `AUDYT.md`; dopisano nadrzędny STATUS.md.

## 17.10.2026 — W2 r13: strefy i duży plac targowy (offline PASS; bez Unity)

- Historyczny odbiór r12c: **59/59, 0 FAIL, 56,21% trawy**, nadal NIE dla Kacpra. Przed edycją: własna ocena r12c i kadry 2–3×; po: 9 par kadrów 3× i porównania R04/R01/JS w `/workspace/koordynacja/review/w2-budowa/r13-audyt/`. To nowy podgląd **PIL**, nie render Unity; samoocena układu 5→8/10 nie jest odbiorem.
- Generator: **20 owocowych drzew** w jednym sadzie w dokładnych rzędach, **2 łąki (17+24 kęp)**, las liściasty/iglasty gęstniejący na skrajach, dwie jawne polany. Każdy staw: otwarte otoczenie, dwie kępy trzcin, kamień i ławka. Zbędny rozsyp i stare powiązania zachowane w archiwum planu; w działkach tylko jawne przeszkody z oryginalnej pięćdziesiątki.
- Targ: **127,935 kratek²**, bruk, oryginalny W4 bez beczek, widoczny sprzedawca, dwie skrzynki plonów, nasiona, ławka/stół i donice, kłódka **L2** odsunięta od krawędzi, dojście z zachodniej drogi. Pełna sylwetka sprzedawcy wolna od wyposażenia; kontakt/teren/drogi/płoty objęte walidacją. Bruk liczony do zajętego terenu, nie jako tint trawy. Nowe trzciny z geometrii wektorowej #5c3d2e; pozostałe grafiki istniejące, oryginały/importery bez zapisu.
- Nowe offline: geometria **411/411**, PlanLogic **5222 PASS / 0 FAIL**, C# **44/44**, Python W2 **61/61**, upstream **56+9**, korpus **14/14**, lint etapy 0/1 **0 FAIL** (1708/0 ostrzeżeń źródłowych), kontakt i strefy **0 FAIL**, kompilacja **6 assemblies**. Trawa PIL **48,343186%** w całym 1080×2340. Nowe regresje obejmują strefy, rzędy sadu, gąszcz przy wodzie, losowe drzewa działek, wielkość/wyposażenie/kadr targu i przesłoniętą postać.
- Ochrona: **4718 SHA256** pozostałych plików bez zmiany, w tym **3327 plików chronionych**; **131 pełnych rekordów rdzenia**, kamera, geometria/poziomy/ceny 20 działek i koszty 50 przeszkód bez zmiany. W1/v3, `.unity/.prefab` i oryginały bez zapisu; `git diff --check` PASS.
- **Unity nie uruchamiano. 64 EditMode tylko skompilowano**; nowy LayoutValidator sceny, XML/render/save/reload/prefab i akceptacja wyglądu do koordynatora. Bramka odrzuca historyczne 59/59 jako odbiór r13. Bez commit/push/merge, pakietów, kredytów i odczytu danych logowania. Backup: `r13-audyt/before/`; wyniki `WYNIKI_FINALNE.json`, ocena `AUDYT.md`; dopisano nadrzędny STATUS.md.

## 16.10.2026 — W2 r12b: null Unity w snapshocie referencji (offline PASS)

- Wejście historyczne: `odbior-r12b/editmode.xml`, **58/59 PASS**. Pełny stack identyfikuje **`W2SceneItem.levelNumber`**, `UnassignedReferenceException` podczas snapshotu po reloadzie (linia 409); `is Component` rozpoznaje także pusty wrapper Unity, po czym helper odczytuje jego `transform`. Nie jest to dowód utraty wymaganego cienia/targu/manifestu.
- Snapshot sprawdza null operatorem Unity przed dostępem do komponentu; zwraca `null` tylko dla jawnego kontraktu pól opcjonalnych: numer poza tabliczkami, visual na parcelach/płocie mesh, cień na parcelach, nieużywane oznaczenie kosztu r10. Kamera, cienie sprite'ów/płotu, numery 20 działek i targu pozostają wymagane. Żywe referencje muszą należeć do tej samej sceny i hierarchii. Stringi null/puste mają kanoniczną pustą wartość zgodnie z zapisem Unity.
- Nowy audyt YAML: **1372 obiekty** w scenie i prefabie; wszystkie pola i referencje zgodne, **21 numerów / 1352 cienie / kamera** wymagane i obecne, brak referencji poza rootem. `levelNumber: {fileID: 0}` jest legalne dla **1351** obiektów; pierwszym według kolejności snapshotu jest dekoracja **A02** (XML nie podaje ID obiektu). Manifest ma specyfikacje wszystkich użytych sprite'ów; kontekst walidacji zachowuje poprawkę r12.
- Nowe offline: **6 assemblies PASS**, C# **34/34**, dokładne metody snapshotu na atrapach API **61/61** (stary kod odtwarza błąd `A02.levelNumber`; wymagane numery wszystkich tabliczek, cienie, kamera oraz obce referencje odrzucane). Rozszerzono istniejący test roundtrip o negatywne próby; liczba **59 EditMode bez zmiany, tylko skompilowane**. **4559/4559 SHA256** pozostałych sprawdzanych plików źródłowych bez zmiany; `git diff --check` zakresu PASS.
- **Unity nie uruchamiano; brak nowego XML 59/59 i dowodu pikselowego po reloadzie/prefabie.** Przyczyną jest helper testu dereferencjonujący legalnie pusty wrapper, więc nie dodano sztucznych komponentów ani odbudowy już poprawnych referencji. Generator/runtime/scena/prefab/grafiki i asercje obrazu bez zmiany. Backup i dowody: `/workspace/koordynacja/review/w2-budowa/fix-r12b-snapshot/`; dopisano nadrzędny STATUS. Bez commit/push/merge i odczytu danych logowania.

## 16.10.2026 — W2 r12: sortowanie stóp i kontekst walidacji po reloadzie (offline)

- Wejście historyczne: `/workspace/koordynacja/review/w2-budowa/odbior-r12/editmode.xml`, **57/59 PASS**. Sortowanie korzystało z `shadowContact.y` (offset dolnej alfy), chociaż kontrakt wymaga Y stóp/kotwicy planu. Rangi ponownie wynikają z Y kotwicy i ordinal ID; wszystkie obiekty, również 36 nieaktywnych kwiatów i detale/targ r12, pozostają we wspólnej liście. Bez zmian transformów, grafik, cieni i kadru.
- Przyczyna NRE w `W2LayoutValidator.cs:45`: overload dla odtworzonej hierarchii gubił `Manifest` przy tworzeniu `W2Build`. Przekazuje teraz ten sam manifest co walidacja przed zapisem; nie pomija kontroli cieni. Istniejący YAML sceny i prefabu zawiera pola r12 i rozwiązywalne referencje. Test roundtrip porównuje wszystkie publiczne pola W2 i referencje lokalne (także nieaktywne obiekty), a prefab ma pełną walidację po aktywacji. Asercje obrazu i tolerancja bez zmiany.
- Nowe offline: **6 assemblies**, C# **34/34**, Python **44/44**, geometria **406/406**. Dokładne metody sortowania i odbudowy kontekstu: **9/9** na atrapach API, **1568 rang / 1280 grup**, 100 przetasowań; stary kod odtwarza oba błędy, mutacje bez ID/nieaktywnych obiektów odrzucone. Audyt istniejącego YAML: **1372 obiekty × 23 pola**, scena/prefab zgodne, referencje rozwiązują się. **4220 SHA256** chronionych plików bez zmian. `git diff --check` dla sześciu zmienionych plików PASS; cały zastany diff ma whitespace z zapisanych przez Unity assetów, bez zapisu w tym zadaniu. To nie są testy silnika; końcowy raport w nadrzędnym `STATUS.md`.
- **Unity nie uruchamiano** zgodnie ze zleceniem. Brak nowego XML 59/59 ani potwierdzenia pikseli sceny/prefabu. `.unity/.prefab` bez zapisu; bez commit/push/merge i odczytu plików danych logowania. Backup i dowody: `/workspace/koordynacja/review/w2-budowa/fix-r12-sorting-reload/`.

## 16.10.2026 — W2 r12: jakość z bliska (offline PASS; bez Unity)

- Decyzja Kacpra 22:36–22:39: r11 historycznie 54/54, 0 FAIL, trawa 59,56%, ale wygląd NIE. Nowe r12: 36 kadrów przed i 36 po (3×), lista ID/XY/pikseli, porównania i samoocena w `/workspace/koordynacja/review/w2-budowa/r12-audyt/`. To podgląd PIL, nie nowy render Unity.
- Generator: cień kontaktowy wzdłuż dolnej alfy, krótki rzut dla płaskich elementów, Y po kontakcie; płoty na krawędziach i jeden pivot tylko w pochodnym rejestrze. Mieszane istniejące warianty, oddzielne podstawy, bez nasadzeń na drogach/w płotach i przy brzegu stawów. Subtelna ciepła warstwa gruntu wyłączona z pokrycia. Osobny zachodni plac 8,8×6,4 z W4, meblami/kwiatami, dojściem i kłódką **L2 / Locked od startu**, przed działkami **8–27**. Mechanika tutorialu/sprzedaży pozostaje do odpowiednich warstw.
- Nowe: geometria **406/406**, PlanLogic **3830 PASS / 0 FAIL**, lint kontaktu i etapy 0/1 **0 FAIL** (1244/0 ostrzeżeń źródłowych), regresje C# **34/34**, Python W2 **44/44**, upstream **56+9**, korpus **14/14**, kompilacja **6 assemblies**. **59 EditMode tylko skompilowano**. Trawa PIL **55,778648%**; powtarzalność **160 plików**, ochrona **4204 SHA256** i **131 rekordów rdzenia**, kamera i geometria/poziomy działek bez zmiany. Pełne wyniki: `r12-audyt/WYNIKI_FINALNE.json` i `AUDYT.md`.
- **Unity nie uruchamiano.** Nowy render, LayoutValidator sceny, 59/59, shader i save/reload/prefab nadal do odbioru koordynatora. `.unity/.prefab`, W1/v3 i oryginały bez zapisu; bez commit/push/merge, kredytów, pakietów i odczytu danych logowania. Samoocena PIL 8/10 nie jest akceptacją właściciela. Dopisano nadrzędny STATUS. Aktualizacja: 16.10.2026 23:09 Europe/Warsaw.

## 16.10.2026 — W2 r11: osierocona tabliczka (offline PASS; bez Unity)

- Samodzielnie przejrzano i poprawiono przerwany diff agy; kopia w `/workspace/koordynacja/review/w2-budowa/r11/before/`. `W7-drogowskaz` w PLAN-r8 to dekoracyjny `znacznik_wjazdu`, bez wpisu w katalogu/harmonogramie. Generator odkłada źródłowy rekord do `w2_odlozone`; jego własne dojście `P7-wjazd-zachodni` do `w2_odlozone_sciezki` (zachowanie drogi bez celu powodowało FAIL C#/lintu). Pozostałe **1295 obiektów / 43 drogi**, poziomy 8–27, kamera, katalog i harmonogram identyczne z r10.
- Regresja danych/sceny wymaga numeru i widocznej działki dla każdej kłódki, także nieaktywnego sprite'a bez metadanych. Nowe offline: geometria **405/405**, PlanLogic **3808 PASS / 0 FAIL**, regresje C# **27/27**, lint etapy 0/1 **0 FAIL** (1238/0 zastanych ostrzeżeń), korpus **14/14**, Python W2 **26/26**, upstream **56+9 PASS**. Kompilacja **6 assemblies**, **54 EditMode tylko skompilowane**. Trawa PIL **59,286246%**, powtarzalność **152 plików**, ochrona **4414 SHA256 bez zmiany** względem przejętego wejścia. `__pycache__` przywrócone po kopii; poza diffem.
- **Unity nie uruchamiano.** Historyczne r10c 48/48 nie jest odbiorem r11; nowy render, LayoutValidator sceny i 54/54 wymagają odbioru koordynatora. Dowody, porównanie PIL i decyzja: `r11/` oraz nadrzędny `STATUS.md`. Bez commit/push/merge, odczytu danych logowania, zapisu `.unity/.prefab`, zmian W1/v3 i oryginałów.

## 16.10.2026 — W2 r10: korekta przestarzałej asercji pozycji S (offline PASS)

- Wejście: `odbior-r10/editmode.xml`, historyczne **47/48 PASS**; jedyny FAIL oczekiwał `S.x=4,7` z r8. `AddedLandscapeKeepsParcelSignsVisibleAndCoreFixed` nadal porównuje wszystkie chronione obiekty z r8; S ma osobne asercje pozycji **(-12,75; 0)** udokumentowanej w README r10 oraz niezmienionych wymiarów/assetu. Regresja sceny zachodniej drogi pozostaje bez zmian.
- Nowe kontrole offline: PlanLogic **3812 PASS / 0 FAIL**, geometria **404/404**, lint **0 FAIL** (etapy 0/1, 1239/0 zastanych ostrzeżeń), korpus **14/14**, Python W2 **24/24**, rzeczywiste regresje C# **18/18**, kompilacja **6 assemblies**. Dokładny blok asercji danych z testu: **12/12** przypadków NUnit poza silnikiem (r10 PASS, stary blok kontrolnie odrzuca r10, mutacje rdzenia i S odrzucone). PlanLogic/lint/korpus/geometria/finish_review bez drugiej przestarzałej asercji S; `4,7` zostaje w testach negatywnych. `finish_review` nadal odrzuca historyczny XML 47/48.
- **Unity nie uruchamiano; brak nowego 48/48 EditMode/renderu.** 283 kontrolowane pliki generatora/walidatorów/danych/scen/W1/v3 bez zmian SHA256. Zapis wyłącznie testu, tego stanu oraz dopisku do nadrzędnego STATUS.md i dowodów. Bez commit/push/merge i odczytu plików danych logowania. Backup, logi i audyt: `/workspace/koordynacja/review/w2-budowa/fix-r10-stall-test/`.

## 16.10.2026 — W2 r10: trzy poprawki generatora (offline PASS; Unity nie uruchamiano)

- Wejście historyczne: `odbior-r9/telefon.png`, 41/41 EditMode, 0 FAIL, 59,25% trawy; wygląd **NIE**. R10 usuwa generowanie wszystkich oznaczeń kosztu (50 rekordów oczyszczania i ich koszty zostają), przenosi sam stragan W4 bez beczek z cieniem na zewnętrzne pobocze zachodniej drogi oraz porządkuje poziomy według odległości w kratkach od środka rdzenia `(10,10)`.
- Stragan: podstawa `(-12,75; 0)`, min. 2 D od domu, klient max. 0,25 D od `P7-zachod-laka`, front `+y`; zmienia się tylko jego własna odnoga `P-stall`. Poziomy 8–27, kolejne z zachowaniem minimów r8, cen, harmonogramu i blokady Soon. Pozostałe pozycje, główne drogi, kamera, cienie i rejestr bez zmian.
- Regresje C#/EditMode oraz bramka odbioru obejmują brak etykiet kosztu (także nieaktywnych i bez referencji), odsunięcie straganu od domu/bliskość drogi oraz monotoniczność. Lokalny lint W2 otrzymał jawną poprawkę kontraktu r10; oryginalne hashe upstream zachowane w `Validation/POCHODZENIE.json`, W1 i fixture bez zmiany.
- Nowe wyniki offline: geometria **404/404**, PlanLogicValidator **3812 PASS / 0 FAIL**, regresje C# **18/18**, lint etapy 0/1 **0 FAIL** (1239/0 zastanych ostrzeżeń), korpus **14/14**, testy Python W2 **24/24**, upstream **56+9 PASS**. Kompilacja **6 assemblies**; **48 EditMode tylko skompilowano**. Powtarzalność **142 plików**, ochrona **4543 SHA256 bez zmian**, `git diff --check` PASS. Stragan: **9,989 u od domu** (min. 8,8), klient **0,827 u od osi drogi** (max. 1,1); 0 zasłaniających sprite'ów w konserwatywnej kontroli bounds.
- **Unity nie uruchamiano.** Nowy podgląd/pomiar PIL **58,9583% trawy** nie jest odbiorem Unity. Backup, audyt i wyniki: `/workspace/koordynacja/review/w2-budowa/r10/`; dopisek do nadrzędnego STATUS.md. Zastane `.unity/.prefab`, W1/v3 i oryginały bez zapisu; bez commit/push/merge i odczytu danych logowania. Przebudowa sceny, 48/48 EditMode, LayoutValidator sceny, rzeczywisty render i wygląd pozostają do odbioru koordynatora.

## 16.10.2026 — W2 r9: korekta budowy na danych r8 (offline PASS, Unity nie uruchamiano)

- Wejście: `odbior-r8/` (wygląd **NIE**), przypięte PLAN/katalog/harmonogram/rejestr/STATUS r8 w `Tools/SceneLoop/W2/Source/r8/`. Generator ma 24 miejsca rabat (6 aktywnych/18 ram rezerw), 50 przeszkód r8 z kosztami/cieniami oraz oryginalny stragan W4 bez beczek po zachodniej stronie, od L1. GH (łukowa szklarnia mylona z wozem) odłożona z kopią; brak jej sylwetki w rdzeniu. 10 drzew i 20 krzaków zastąpiono przeszkodami; ich rekordy zachowane.
- Działki mają osobne przesunięcia i nowe połączone dojścia, pełne alfy tabliczek/płotów oraz obrysy w telefonie z marginesem 18 px. 20 poziomów r9 jest unikalnych i rośnie z rzutowaną odległością od domu. R8 zawiera duplikaty: poziomy r9 są minimalnie podniesione względem progów źródłowych, zapisanych osobno; ceny, harmonogram i blokada Soon pozostają. Chroniony rdzeń bez zmiany.
- Nowe wyniki offline: **401/401** geometria/pochodne, **3812 PASS / 0 FAIL** rzeczywisty PlanLogicValidator C#, lint etapy 0/1 **0 FAIL**, korpus **14/14**, upstream **56+9**, regresje rzeczywistego C# **15/15**, bramka dowodów **14/14**; kompilacja **6 assemblies**. Zestaw **41 EditMode tylko skompilowano** (w tym 8 przypadków obcięcia na czterech krawędziach). Pomiar pełnego telefonu PIL ≈ **58,97% trawy**, bez kosztów/liczb/cieni/tintów; to nie render Unity.
- Dowody, backup, końcowy audyt i pomiar: `/workspace/koordynacja/review/w2-budowa/r9/`; dopisek do nadrzędnego STATUS.md. **Unity, rzeczywisty render/gęstość, save/reload/prefab i odbiór wyglądu nadal otwarte.** Zastane `.unity/.prefab` bez edycji. Zmiany w drzewie `codex/w2-budowa`, bez commit/push/merge, zmian W1/v3, pakietów i odczytu danych logowania.

## 16.10.2026 — W2: r7, rozgrzewka i odtworzenie RT/GL (zaimplementowane; offline PASS)

- Wejście `odbior-r7-render/editmode.xml`: **26/28 PASS**. Reload i zimna para bez operacji: ten sam 1 px/1⁄255 w [537,1338]; warm 0 — dowód szumu zimnego renderu silnika. Jedna klatka rozgrzewki nie wystarczyła po reloadzie. Każdy pomiar ma teraz dwie odrzucane klatki, baseline także; test i bramka PNG stosują oba limity **≤2/255 oraz ≤0,01% pikseli (252)** z tym uzasadnieniem. Dokładna równość raportowana osobno.
- Render zwalnia tymczasowy RT przed końcowym przywróceniem RenderTexture.active i GL.sRGBWrite; przywraca kamerę i maski w finally. Regresja sprawdza rzeczywisty stan bezpośrednio przed Render, każdy bool z osobnym komunikatem, oba stany dynamic resolution/sRGB oraz nienaruszenie obcej sceny. XML starej linii 377 nie rozróżnia dwóch asercji bool; potwierdzenie przyczyny/naprawy w silniku pozostaje otwarte.
- **Unity nie uruchamiano; brak nowego XML/renderu.** Nowe offline: PlanLogicValidator 3412 PASS / 0 FAIL, lint 0 FAIL, geometria 156/156, korpus 14/14, regresje C# 8/8, bramka PNG 13/13, dokładny struct pikselowy 13/13; 6 assemblies oraz 3 W2 z bieżących .rsp/analizatorów PASS. Dokładna metoda Render z symulacją efektów RT/GL: 52 przypadki / 432 asercje PASS, stara kolejność cleanupu kontrolnie FAIL (to nie test silnika). **4506 chronionych SHA256 bez zmian**, zero nowych/usuniętych; tylko 6 dozwolonych plików W2/dokumentacji. 28 EditMode tylko skompilowano; ponowny odbiór Unity otwarty. Kompozycja i wymóg 45–60% trawy bez zmian. Bez zmian W1/v3, commit/merge i danych logowania. Backup i dowody: `/workspace/koordynacja/review/w2-budowa/fix-r7-render-state/`; dopisek w nadrzędnym STATUS.md.

## 16.10.2026 — W2: r6, diagnostyka i stabilizacja renderu (zaimplementowane; offline PASS)

- Wejście `odbior-r6-sorting/editmode.xml`: historyczne **27/28 PASS**, nadal FAIL `after explicit group update: exact phone pixels` mimo unikalnych orderów. Log: Unity 6000.6.5f1, OpenGL/llvmpipe. Sam XML nie zawiera miar różnicy; niedeterminizm pierwszego renderu pozostaje hipotezą.
- W2ReviewRunner.Render ma jeden odrzucany render rozgrzewkowy, jawne czyszczenie koloru/głębi przed każdym renderem, SolidColor i ARGB32/sRGB/1 próbkę; wyłącza HDR/MSAA/dynamic resolution i przywraca ustawienia kamery, GL.sRGBWrite oraz RenderTexture.active w finally. Test mierzy osobno zimne i rozgrzane render→render bez update grup/operacji świata; każda asercja obrazu zawiera changed_pixels, max_channel_delta oraz bbox. Baseline po rozgrzewce zastępuje dawny kontrakt pierwszego zimnego kadru.
- **Tolerancja nadal 0**: brak dowodu, że różnice są wyłącznie na krawędziach AA. Ochrona kompozycji, 45–60% trawy i brak etykiet pozostają obowiązkowe. Unity nie uruchamiano; brak nowego XML/renderu. Zakres: runner/test W2 i dokumentacja; bez zmian W1/v3, scen, pakietów, commit/merge i odczytu danych logowania. Backup/dowody: `/workspace/koordynacja/review/w2-budowa/fix-r6-render-determinism/`.
- Nowe kontrole offline: PlanLogicValidator **3412 PASS / 0 FAIL**, lint etapy 0/1 **0 FAIL** (1106/0 dawnych ostrzeżeń), geometria **156/156**, korpus **14/14**, upstream **56+9 PASS**, bramka PNG **10/10**, regresje C# **8/8** (także W1), kernel diagnostyki RGBA/bbox **9/9**. Kompilacja **6 assemblies + końcowe 3 W2 z bieżących .rsp i analizatorów PASS**; **4344 chronione SHA256 bez zmian**, zero nowych plików źródłowych/assetów. Nowe PIL: **59,610913% trawy**, pełne 1080×2340, bez cieni/tintów/tekstu — nie render Unity. **28 EditMode tylko skompilowano**; nowy render i save/reload/prefab wymagają odbioru koordynatora. Raport: dopisek do `/workspace/koordynacja/review/w2-budowa/STATUS.md` i `fix-r6-render-determinism/AUDYT.md`.

## 16.10.2026 — W2: r5, deterministyczne sortowanie (zaimplementowane; offline PASS)

- Doprecyzowanie regresji: baseline `SavedSceneAndPrefabKeepExactPhonePixels` przechwytuje teraz pierwszy `Camera.Render` bez `UpdateAllSortingGroups` z helpera odbioru. Dzięki temu test sprawdza gotowość samego `Build`; kolejne odświeżenia, zapis/reload i prefab nadal wymagają dokładnej zgodności pikseli. Nie uruchomiono Unity. Backup testu i niezależne wyniki offline: `/workspace/koordynacja/review/w2-budowa/fix-r5-deterministic-sorting/`.
- Niezależny przegląd zakończony: PlanLogicValidator **3412 PASS / 0 FAIL**, lint **0 FAIL**, korpus **14/14**, geometria **156/156**, regresje C# **8/8**, bramka **10/10**, kompilacja **6 assemblies + 3 W2 z bieżących .rsp/analizatorów PASS**, **4341 SHA256 bez zmian**. Końcowe **28 EditMode tylko skompilowano**; Unity/render/reload pozostają niezweryfikowane. Asercja pikselowa identyczna z wejściem, tolerancja 0; kompozycja i dotychczasowe PIL 59,610913% bez zmiany. Raport i dopisek do STATUS: `fix-r5-deterministic-sorting/PRZEGLAD.md`.
- Wejście `odbior-r5-reload-labels/editmode.xml`: **24/25 PASS**, `SavedSceneAndPrefabKeepExactPhonePixels` FAIL **przed zapisem**, po jawnym `SortingGroup.UpdateAllSortingGroups()`. Poprzedni raport offline nie jest wynikiem naprawy w Unity. W danych znaleziono 89 remisów orderów / 181 grup, także identyczne Y; Build nie finalizuje rejestru grup. Zakres: wyłącznie generator/walidator/testy W2 i dokumentacja, asercja pikselowa bez luzowania. Backup: `/workspace/koordynacja/review/w2-budowa/fix-r5-sorting/`.
- Wynik tej korekty: 1430 unikalnych rang świata (5000–6429), aktualizacja grup na końcu Build. Dokładny kernel C# zachowuje wynik po 100 przetasowaniach; kontrola bez tie-break ID wykryta. Nowe PIL **59,610913%**, **4348 chronionych SHA256 bez zmian**; upstream **56+9 PASS**. Pozostałe wyniki offline i ograniczenia w dopisku STATUS oraz `fix-r5-sorting/`; równoległy przegląd/FirstPhone zachowany.
- **Unity nie uruchamiano zgodnie ze zleceniem.** Bez zapisu scen/prefabów, zmian W1/v3, commit/merge, pakietów i odczytu danych logowania. Odbiór engine pozostaje otwarty.

## 16.10.2026 — W2: małe liczby zamiast etykiet, stabilizacja sortowania przy reload (offline PASS)

- Wejście `odbior-r4-1710/`: historyczne **19/19 EditMode, LayoutValidator 0 FAIL, 59,872032% trawy, obscured=0; reload FAIL, wygląd NIE**. Analiza: 146870 zmienionych pikseli, 111714 >8/255, max 193 — całe obszary zasłaniania, bez podstaw do tolerancji AA. Camera nie serializuje per-instance trybu/osi sortowania; przy ręcznym renderze po reload/dezaktywacji prefabu brakowało jawnego odświeżenia SortingGroup. W2FarmRoot odtwarza CustomAxis/up/aspect na OnEnable, Render wywołuje UpdateAllSortingGroups. Pełne potwierdzenie związku z engine wymaga nowego odbioru.
- Generator nie tworzy TextMesh nazw ani `L…*`; 20 tabliczek W4 ma tylko małą liczbę poziomu wewnątrz deski, pochodną Baloo2 na tym samym płótnie/pivocie/skali. Oryginały i proponowana ekonomia bez zmian. Liczby są jawnie wykluczone z pomiaru trawy. LayoutValidator odrzuca brak/złą liczbę, zmianę skali/pozycji i dawne etykiety. Runner zachowuje reprodukcję z prefabem i porównuje też obraz po zapisie oraz z samego prefabu; **tolerancja pikselowa nadal 0**. Zestaw **25 EditMode — tylko skompilowany**.
- Nowe wyniki offline: PlanLogicValidator **3412 PASS / 0 FAIL**, lint etapy 0/1 **0 FAIL** (1106 dawnych ostrzeżeń), korpus **14/14**, upstream **56+9 PASS**, geometria/pochodne **156/156**, bramka **8/8**, regresje C# **8/8**; kompilacja **6 assemblies + 3 W2 z bieżących .rsp/analizatorów PASS**. PIL **59,610913% trawy bez tekstu**, 100 plików Composition/Generated identycznych po powtórnym prepare, **4262 pliki chronione bez zmian**. Backup/dowody/audyt/diff: `/workspace/koordynacja/review/w2-budowa/fix-r4-reload-labels/`; dopisek do nadrzędnego STATUS.md.
- **Unity nie uruchamiano. Zastane .unity/.prefab bez tekstowej edycji — do przebudowania w następnym odbiorze. Nowy render, 25/25 EditMode, rzeczywisty pomiar trawy i ścisły reload niezweryfikowane.** Zmiany w drzewie, bez commit/push/merge, zmian W1/v3, pakietów, kredytów, subagentów i odczytu plików logowania.

## 16.10.2026 — W2: korekta OneTimeSetUp EditMode (offline PASS; Unity otwarte)

- Nowe wejście: `review/w2-budowa/odbior-editmode-setup/`, **0 PASS / 16 FAIL w OneTimeSetUp**; poprzednie źródła błędnie używały runtime `SceneManager.CreateScene`. W2 korzysta teraz z `EditorSceneManager.NewScene(EmptyScene, Additive)` i własnych zapisanych pustych scaffoldów, aby ponowny Build nie zapisywał poprzedniej budowy. Testy zaczynają od własnego `EmptyScene, Single`, dalsze sceny są addytywne. Cudze sceny bez ścieżki są odrzucane przed zmianami; zapisane sceny clean/dirty pozostają otwarte i bez zapisu. Puste pliki sesji usuwane dopiero po kopii do temp.
- Przegląd Editor/testów: izolacja renderu maską sceny bez przełączania cudzych rendererów; cleanup render targetów/masek/kamery w `finally`; runner przyjmuje wyłącznie własny pusty startup batch, a Run odmawia poza batchmode. Zapis ograniczony do zasobów W2, blokada nadpisania osobno otwartej sceny wynikowej. Dodano 3 przypadki regresji (łącznie 19) i bramkę pełnego zestawu w odbiorze.
- Tabliczki, zachodni stragan, osiem poprzednich lokalnych przesunięć, dane/kadr i 6/36/stół bez zmiany. Backup, dowody i audyt: `/workspace/koordynacja/review/w2-budowa/fix-editmode-setup/`. Nowe kontrole offline: PlanLogicValidator **3412 PASS / 0 FAIL**, lint etapy 0/1 **0 FAIL** (1106 ostrzeżeń statusów assetów), korpus **14/14**, upstream **56+9 PASS**, geometria **144/144**, regresje C# **8/8**, kompilacja **6 assemblies offline + 3 W2 z bieżących `.rsp` Unity i analizatorami PASS**. Audyt 9 plików C#: 0 zabronionych wywołań, **19 EditMode tylko skompilowanych**. Bramka XML 5/5 offline (metadane syntetyczne). Projekcja PIL **59,610913% trawy**, dwukrotna kompozycja identyczna, **77 plików danych/Generated zgodnych z bazami**, **4243 pliki chronione bez zmian**. **Unity/EditMode/renderu nie uruchamiano; brak nowego wyniku Unity.** Bez zmian W1/v3, merge, pakietów, kredytów i odczytu danych logowania; zmiany w drzewie.

## 16.10.2026 — W2: poprawki po odbiorze EditMode 8/13 (bez uruchamiania Unity)

- Źródło nowego zlecenia: `review/w2-budowa/odbior-editmode-5fail/editmode.xml`, **8 PASS / 5 FAIL**. Kod W2 tworzy teraz osobną nazwaną scenę w pamięci przez `SceneManager.CreateScene`, bez zapisywania/zamykania scen wejściowych; także druga niezapisana scena W2 nie blokuje kolejnego Build. Testy sprawdzają zachowanie sceny startowej, obu stanów dirty zapisanej sceny i odrzucenie tabliczki bez tekstu. Jedynie runner odbioru zapisuje własny czysty bootstrap przed reload.
- `LayoutValidator-W2` weryfikuje dokładnie jedną rzeczywistą podpisaną tabliczkę na każdą z 20 działek według roli i parenta. Drogowskaz wjazdu używa tego samego sprite'a jako 21. obiekt — nadal jest chroniony przed zielenią. Lokalna korekta przenosi sześć nasadzeń, studnię W oraz krzew DB15 zasłaniające zachodni stragan; stragan, wszystkie drogi, kadr, 6/36/stół i pozostałe pozycje pozostają bez zmian.
- Nowe kontrole offline: PlanLogicValidator **3412 PASS / 0 FAIL**, SceneLogicLint **etapy 0/1: 0 FAIL** (1106 ostrzeżeń statusu assetów), korpus **14/14**, upstream **56+9 PASS**, geometria/cienie **144 PASS / 0 FAIL**, regresje rzeczywistego C# **8/8**. Rzeczywiste C# `Project`/`AlphaBounds`/float `Bounds`: przecięcia zieleni z drogowskazem **3→0**, obiektów przed straganem **2→0**. Trawa **59,610913%** w nowej projekcji PIL, stały telefon/zoom. Końcowe **3 assemblies W2 z rzeczywistych `.rsp` Unity PASS** (z analizatorami), **6 assemblies offline PASS**; 16 przypadków EditMode skompilowanych. Determinizm: 77 plików kompozycji/Generated identycznych po ponowieniu (w tym 2 zastane pliki bootstrapu), **3618 plików chronionych bez zmian**. Dowody, backup, diff: `/workspace/koordynacja/review/w2-budowa/fix-editmode-5fail/`; dopisek w nadrzędnym `STATUS.md`. **Unity i EditMode nie uruchamiano; 0 zasłoniętych pikseli i nowy wynik Unity wymagają ponownego odbioru koordynatora.** Zmiany w drzewie, bez merge i zmian W1/v3, pakietów, kredytów ani odczytu danych logowania.

## 16.10.2026 — W2: poprawka CS0246 po przerwanym odbiorze (bez uruchamiania Unity)

- Testowe assembly nie otrzymywało `Newtonsoft.Json.dll`; wpis `Unity.Newtonsoft.Json` w asmdef nie dostarczał tej biblioteki. Usunięto go z testów W2. Odczyt planu używa `JsonUtility`, a pomiary runnera zwracają typowane wyniki bez typów Newtonsoft w publicznym kontrakcie. Skrypt `W2/compile.py` respektuje bezpośrednie referencje asmdef i nie dodaje testom pluginu JSON. Istniejące zależności edytorowe SceneBuild/W2 pozostają dostępne z już rozwiązanego pakietu; manifest i lock bez zmian.
- Nowe wyniki: pierwotny CS0246 odtworzony samym kompilatorem; po poprawce **3 assemblies W2 PASS** z rzeczywistymi `.rsp` Unity (także analizatory/generatory), **6 assemblies offline PASS**, **8/8 regresji czystego C# PASS**, zgodność obu schematów JSON i wszystkich 35 wysokości cieni PASS. **13 przypadków EditMode tylko skompilowano; Unity, EditMode i renderu nie uruchamiano.** Geometria i dane bez zmian; dotychczasowy pomiar PIL **59,57985%** nie jest nowym renderem. Dowody i backup: `/workspace/koordynacja/review/w2-budowa/fix-cs0246/`; dopisek w nadrzędnym `STATUS.md`. Zmiany w drzewie, bez commita/push/merge, nowych pakietów i odczytu danych logowania.

## 16.10.2026 — W2: zagęszczenie (kontrole offline, odbiór Unity otwarty)

- Zlecenie właściciela: zejście z 66,08% pustej trawy do 45–60%, bez uruchamiania Unity. Szersze 14 gajów, 7 niskich kęp podszytu i 238 dodatkowych nasadzeń: 14 drzew, 98 krzewów, 70 kęp kwiatów oraz 56 kwietników. Razem 1163 rekordy, 142 drzewa z sadami. 20 obwodów z kłódkami i ich dojścia zachowane; nasadzenia omijają także rysunek tabliczek. Rdzeń, stragan przy zachodniej drodze i kamera bez ruchu.
- Nowa projekcja PIL (nie render Unity): **59,57985% pustej trawy**, pełne 1080×2340, ten sam zoom, próg alfy 16/255; bez doliczania cieni, tintów, tekstu i proceduralnego płotu rdzenia. PlanLogicValidator **3412 PASS / 0 FAIL**, SceneLogicLint **etapy 0/1: 0 FAIL** (1106 ostrzeżeń statusu assetów w etapie 0), dane/geometria/cienie **140 PASS / 0 FAIL**, korpus **14/14**, upstream **56+9 PASS**. Kompilacja 6 assemblies i 8 regresji C# PASS. Determinizm: 75 plików identycznych po ponownej generacji; 3577 plików chronionych bez zmian. Końcowe dowody: `/workspace/koordynacja/review/w2-budowa/zageszczenie/`, raport nadrzędny `review/w2-budowa/STATUS.md`.
- Dodano testy EditMode ochrony rdzenia/tabliczek oraz pokrycia telefonu, a odbiór batch sprawdzi `gestosc.json` z rzeczywistej alfy Camera.Render. **Unity nie uruchamiano; testy i render czekają na koordynatora.** Wcześniejsze wyniki poniżej dotyczą układu sprzed zagęszczenia. Zmiany pozostają w drzewie, bez commita/push/merge.

## 16.10.2026 — W2: osobny generator/scena/prefab r7; odbiór Unity otwarty

- Zlecenie właściciela: `/workspace/wt-w2-budowa`, `codex/w2-budowa`, HEAD `1beca6e`. Osobny `W2FarmGenerator` + nowe zasoby W2. Natywne `Assets/Scenes/W2/W2Farma.unity/.prefab` powstaną przez Editor API po uruchomieniu odbioru; nie tworzono ich ręcznie. W1, v3 i scena produkcyjna nie są celem generatora.
- Przypięte PLAN/rejestr/STATUS/telefon r7; kopie W4 straganu i tabliczki wraz z cieniami i `.meta` (8/8 zgodnych bajtowo). Wszystkie 925 ID zachowane; 22 rabaty (6 chronionych), 36 nieaktywnych kwiatów i stół Basi. Działki: 20 ciągłych obrysów/wypełnień łąki, jedna tabliczka na działkę, brak aktywności. Zieleń skupiona w 14 gajach z prześwitami. Zachodnia droga ma wygięcia przy zachowanych dojściach; jedna sieć bez cykli. Cienie multiply wg POMIARY §11, bez zmiany oryginałów.
- Rzeczywisty C# na wejściowym r7 wykrył 3 FAIL straganu (kontrakt W1/NE). Dodano jawnie ograniczony `W2-r7-zachod`; reguły/progi W1 bez zmiany. Nowe wyniki: PlanLogicValidator 0 FAIL; SceneLogicLint etapy 0/1 0 FAIL; korpus 14/14; upstream 56+9; 135 kontroli danych/geometrii; kompilacja 6 assemblies i 8 regresji C# (w tym W1) PASS poza Unity.
- `Tools/SceneLoop/review-w2.sh`: przez istniejący review-batch (flock, HOME=/home/box, RAM >4G), EditMode generatora, Camera.Render telefonu i Całości, LayoutValidator, pikselowa widoczność straganu, zapis/reload sceny i prefabu oraz compare-*.png do `/workspace/koordynacja/review/w2-budowa/odbior/`. **Unity nie uruchamiano** na tym sandboxie; brak nowego XML/renderu i odbioru wizualnego.
- Jawna różnica wizualna: projekcja PIL po skupieniu zieleni daje ok. 66,08% pustej trawy wobec 45–60% w r7; tinty łąk/cienie/tekst wykluczone. Do oceny kompozycji; logiczny PASS nie oznacza akceptacji gęstości. Raport: `/workspace/koordynacja/review/w2-budowa/STATUS.md`; reprodukcja i ograniczenia w `Tools/SceneLoop/W2/README.md`, indeks `Docs/Evidence/W2/README.md`.
- Git metadata tylko do odczytu; zmiany zostają w drzewie, bez commita/push/merge. 0 kredytów, 0 pakietów, bez subagentów i odczytu danych logowania.
## 17.10.2026 — W1-r9: polerka po odbiorze r8e (sprawdzone offline)

- Baza `c89acb0`, PR #40; przejęto 15 ścieżek częściowego r9 po przerwaniu poprzedniego konta, zabezpieczone w `r9-audyt/przejecie/`. Historyczny odbiór koordynatora r8e: render 436/0, EditMode 153/0 — to nie wynik r9.
- Zakres: jedna rodzina płotów na granicy pól, niewidoczne znaczniki rezerwacji przy zachowanej logice, ciepła wariacja trawy i kępki w jednej warstwie gruntu, istniejące donice/ławka/kwiaty przy dojściach. Źródła r8 i kopia stanu wejściowego zachowane w `review/w1-r7/r9-audyt/before/`.
- Wznowiona kontrola wykryła FAIL marginesu lewej donicy: 0,01365 kratki przy minimum 0,02. Korekta Y 8,85 → 8,75 daje 0,11365; próg zachowany, dodana regresja. Autoocena 3×: druga nowa kępka `(11,1;16,2) → (11,7;15,4)` cała w kadrze, bez przecięć alfy. Autoocena Całości 2×: wygaszenie wariacji przy brzegu tekstury usuwa prostokątny szew gruntu.
- **Nowe wyniki offline:** PlanLogicValidator **3649/0**, grounding **867/0**, negatywne **17/17**, SceneLogicLint **10 etapów / 0 FAIL** (historyczne ostrzeżenie bloku C w etapie 5), regresje lint **3/3 + 3/3**, Python **18/18**, C# Mono **42/42**; 3 assemblies + szablon QA + 3 helpery skompilowane. Generator deterministyczny; pięć nowych detali całych w kadrze, 0 wspólnych pikseli alfy, min. odstęp do dróg 0,0841 kratki. **3601/3601 chronionych hashy, w tym 8/8 v3, bez zmian**; 94/96 dawnych rekordów identycznych, dwa tylko ukryte przęsła.
- Polish uruchomiono na wskazanym renderze r8e i finalnej projekcji; 119 historycznych + 9 nowych kandydatów sklasyfikowano. Checklista i porównania 2–3×: `r9-audyt/SAMOOCENA.md`, finalne kadry/logi `r9-audyt/final-checks-v3/`, pomiary `r9-audyt/ocena-final-v3/`. **Własna ocena korekt: PASS offline; do pokazania Kacprowi nadal wymagany nowy odbiór Unity/koordynatora.** Unity nie uruchamiano; LayoutValidator tylko skompilowany. Bez commit/push/merge, zmian scen/oryginałów/importerów, kredytów, pakietów i odczytu logowania. Pełny status: `/workspace/koordynacja/review/w1-r7/STATUS-r9.md`.

## 17.10.2026 — W1-r8: rozmieszczenie W419/drzewa po r8d (sprawdzone offline)

- Po restarcie sprawdzono dirty tree (HEAD `6e28602`, `w1-r4-local`, PR #40); zachowano 39 ścieżek wejściowych i patch w `/workspace/koordynacja/review/w1-r7/r8-layout-fix/before/`. Odbiór Unity koordynatora r8d nadal miał **434 PASS / 2 FAIL L2**. Nowa regresja odtwarza przecięcia pełnego sprite'a W419 i korony z geometrią płotu; wcześniejsza korekta r8c tego nie usuwała.
- Zmieniono tylko dwa obiekty pochodnego r8: W419 `(16,14;18,02) → (10,80;13,75)` do pola nasadzeń obok startowych rabat, poza G09 (usunięto jego `w_rezerwacji`, nadal `do_zakupu=1`); R7-gaj-dolny-01 `(20,35;22,25) → (22,35;24,25)`. Pełne obrysy mają konserwatywny odstęp od płotu **3,7606 / 1,4354 kratki** (wymagane ≥0,3); korona nie przecina podstaw żadnego kwietnika. W419 cały w kadrze startu.
- Nowe wyniki: **35/35 kontroli rozmieszczenia**, testy Python **7/7**, grounding **764/0**, negatywne **17/17**; SceneLogicLint **10 etapów / 0 FAIL**, regresje **3/3 + 3/3**; PlanLogicValidator **3538/0**, kompilacja 3 assemblies + QA i helpery PASS, C# Mono **39/39**. 4301/4305 istniejących plików kontrolnych identycznych; zmienione cztery to generator, plan, grounding i wrapper odbioru; dodano dwa pliki regresji. Generator deterministyczny, registry identyczny. Trzy projekcje: **0 zmienionych pikseli poza dwoma obiektami/cieniami**.
- Obrazy i checklista, w tym detal 3×: `r8-layout-fix/`; pełny dopisek w `/workspace/koordynacja/review/w1-r7/STATUS-r8.md`. **Unity nie uruchamiano; brak nowego renderu/EditMode/LayoutValidator.** Regresja płotu obejmuje wskazaną parę względem całego płotu i sąsiednich kwietników/drzew, bez deklaracji globalnego odbioru pozostałych historycznych nasadzeń. Bez commit/push/merge, zmiany skali/pivotów, sceny, oryginałów, pakietów i odczytu logowania.

## 16.10.2026 — W1-r8: korekta W419 po odbiorze r8c (offline)

- Odbiór koordynatora `review/w1-r7/odbior/r8c/final`: plan **0 FAIL**, render **434 PASS / 2 FAIL L2** przy parze `W419` / `R7-gaj-dolny-01`. To nowy wynik Unity koordynatora; wcześniejszy status „Unity nie uruchamiano” dotyczył prac autora offline. Obie kontrole zmierzonego `sortingOrder` w r8c miały PASS.
- Minimalna korekta pochodnego planu/generatora: tylko W419 `(16,30; 18,18) → (16,14; 18,02)`, pionowo w górę ekranu o **18,39 px**, wewnątrz G09. `footOffset` pozostaje −0,520u, `sortingOrder` wynika z nowego Y podstawy: **6857 → 6841**; drzewo nadal **7208**. Drzewo, rejestr, pivoty, skale, PNG, kamera, pozostałe obiekty i ścieżki bez zmian.
- **Nowy wynik offline:** regresja pary/Y/scope **78 PASS / 0 FAIL** (zgodność 66/66 zmierzonych orderów r8c; oryginalny styk alfy odtworzony, po korekcie brak wspólnych pikseli i identyczne obie kolejności rysowania pary). Odstęp pełnych bounds alfy **11,57 px**, cienia od korony **3,03 px** w starcie. PlanLogicValidator **3542/0**, grounding **732/0**, negatywne regresje **11/11**, SceneLogicLint **10 etapów / 0 FAIL**, C# Mono **39/39**, kompilacja 3 assemblies i szablonu QA PASS. Generator odtwarza identyczny plan/rejestr; **4186/4188** kontrolowanych plików bez zmian (zmienił się wyłącznie generator i plan). Trzy projekcje przed/po: **0 zmienionych pikseli poza W419/cieniem**; obejrzano kadry i detal 3×.
- Kopia dirty tree, `sort-regression.json`, `projection-diff.json`, checklista i `compare-*.png`: `/workspace/koordynacja/review/w1-r7/r8-sort-fix/`; dopisek w `STATUS-r8.md`. **Unity nie uruchamiano; brak nowego renderu/EditMode/LayoutValidator.** Mechanizm różnicy L2 w silniku pozostaje niepotwierdzony; korekta usuwa styk w danych bez zmiany walidatora. Bez commita/push/merge i odczytu plików logowania.

## 16.10.2026 — W1-r8: CS0246 naprawiony, kompilacja zgodna z asmdef (offline)

- Odbiór koordynatora `review/w1-r7/odbior/r8/editmode.log` zatrzymał CS0246 w `W1GroundingTests`: test bezpośrednio używał Newtonsoft mimo braku referencji w `Ember.SceneBuild.Tests.asmdef`. Historyczny PASS skryptu Mono był zbyt szeroki (wspólny zestaw DLL dla wszystkich assemblies), nie potwierdzał granic asmdef. Pakiet Newtonsoft 3.2.2 już istnieje; nie zmieniono pakietów ani 21 asmdef.
- Test przekazuje tekst JSON do istniejącego pomocnika `PlanJsonEdit` w assembly Editor z dozwoloną referencją; bez użycia typów Newtonsoft w testach. Poprawiono `verify-r8-managed.py`: rzeczywiste `.rsp/.rsp2` z odbioru, kontrola źródeł/referencji względem asmdef, brak szerokiego fallbacku; zależne assemblies korzystają z nowo skompilowanego Editor. Runner Mono ładuje nową assembly testów.
- **Nowy wynik offline: 3 assemblies / 26 źródeł C# PASS** (całe 14 nowych/zmienionych plików r8 pod Assets), szablon QA i 2 programy pomocnicze PASS; **39/39 testów danych**, PlanLogicValidator **3542 PASS / 0 FAIL**, składnia 6 plików Python PASS. Zachowana wersja testu odtwarza CS0246 przy tych samych referencjach. 3319 plików grafiki/scen/planów/konfiguracji bez zmian względem początku naprawy.
- Dowody: `/workspace/koordynacja/review/w1-r7/r8-compile-fix/`, dopisek w `STATUS-r8.md`. **Unity nie uruchamiano**, brak nowego wyniku EditMode/render/LayoutValidator. Wygląd r8 bez zmian; bez commita/push/merge, subagentów, pakietów i odczytu danych logowania.

## 16.10.2026 — W1-r8: poprawa nasadzeń, kontaktu z gruntem i zamknięty targ

- Decyzje 22:36–22:44 wdrożone przez nowy generator/plan/rejestr r8: różne oryginalne kwietniki/łąki/donice, jabłonie w sadzie, cieplejsza trawa na jednej warstwie gruntu. Pojedynczy profil cienia z rzeczywistej podstawy alfy, sortowanie wg Y podstawy; brak zmiany istniejących importerów/pivotów/skali. G03 jako zamknięty plac 4,2×1,7 z tabliczką W4 i dojściem przy zachodniej drodze; metadane wczesnego samouczka, bez implementacji zakupu T13/T14.
- Nowe wyniki **offline**: PlanLogicValidator **3542 PASS / 0 FAIL**; SceneLogicLint 10 etapów **0 FAIL**; alfa/kontakt/teren/różnorodność/targ **732 PASS / 0 FAIL**, 11/11 negatywnych regresji; C# Mono 39/39; Python 4/4 + 56/56; kompilacja 3 assemblies i 2 programów kontrolnych PASS. 3313 istniejących chronionych plików oraz dane rdzenia bez zmian; generator odtwarza identyczne pliki, GUID bez duplikatów.
- Autoaudyt przed/po i wszystkie trzy kadry w zoomie 2×–3×: `/workspace/koordynacja/review/w1-r7/r8-audyt/`; status i ograniczenia: `/workspace/koordynacja/review/w1-r7/STATUS-r8.md`. Ocena kierunku/projekcji: TAK; pełny odbiór W1 nadal NIE. **Unity/render/EditMode nie uruchamiano na polecenie właściciela** — historyczne 373/0 nie są wynikiem r8. Dodano test LayoutValidator z przesunięciem rzeczywistego cienia, skompilowany, nieuruchomiony w Unity.
- Bez commita/push/merge, subagentów, pakietów, kredytów i odczytu logowania. W4 oraz źródłowe v3/sceny zachowane. Nowe kopie tabliczki/cienia W4 są identyczne bajtowo; niczego nie usunięto.

## 16.10.2026 — W1-r7c: dwa cienie przęseł (kontrole offline)

- Na zachowanym dirty tree W1-r7 poprawiono wyłącznie cień `r7-plot` dla `R7-rabaty-obrzeza-05/-06`: profil uwzględnia projektowaną podstawę i dolny lewy słupek. Plan, kadr, A05, zachodni stragan oraz pozostałe cienie bez zmian. Generator odtwarza identyczne pliki.
- Nowy wynik: **PlanLogicValidator 2765 PASS / 0 FAIL; SceneLogicLint 10/10 etapów 0 FAIL; 30/30 testów planu offline; kompilacja assemblies Editor/testów PASS.** Obliczenie zgodne z bramką `cien-pokrycie`: przed FAIL, po PASS (szerokość 0,741 → 0,903u). 3312 plików kontrolnych bez zmian.
- **Unity nie uruchamiano na polecenie właściciela.** Historyczne 81/81 EditMode oraz render 371 PASS / 2 FAIL nie są nowym odbiorem; render korekty wykona koordynator. Raport: `/workspace/koordynacja/review/w1-r7c/STATUS.md`. Bez commita, push i merge; wcześniejsze niezacommitowane zmiany zachowane.

## 16.10.2026 — W1-r7: korekta kadru i zachodnia zatoka (w toku)

- Baza `1beca6e`, lokalna `w1-r4-local` / PR #40. Zlecenie: A05 całe w bezpiecznym kadrze, stragan W4 L1 przy zachodniej drodze zgodnie z W2 PLAN-r7, zwarte nasadzenia prawego/dolnego obrzeża. Nowe wejścia `w1-r7.plan.json` i registry; r6/v3/oryginały zachowane. 6 rabat i stół bez ruchu.
- Zmieniono pochodną alejkę P01/P04/P07 i dojście P05; testy i render jeszcze nieuruchomione. Dowody oraz raport bieżący: `/workspace/koordynacja/review/w1-r7/`. Wcześniejsze wyniki poniżej są historyczne.

## 16.10.2026 — W1/W4: tolerancja porównania kotwicy w teście

- Na bazie `3872862` poprawiono wyłącznie asercję kotwicy G03 w `W1CompositionTests.LayoutValidator_W1R4_PorchContactAndEveryDecorationHasShadow`: odległość `Vector2.Distance` ≤ `1e-3f` zamiast dokładnej równości. Pozycje, plan, walidator i assety bez zmian.
- Wcześniejsze XML `review/w4-assets/w1/odbior{,2}/editmode.xml`: 79/80, jedyny FAIL w tej asercji. Nowa symulacja float32 poza Unity odtwarza różnicę `4,76837158203125e-7`; tolerancja ją akceptuje, przesunięcie `0,01` odrzuca. `git diff --check` PASS. **Unity nie uruchamiano na polecenie właściciela; brak nowego wyniku EditMode.** Git metadata read-only, bez commita/push. Polski raport: `/workspace/koordynacja/review/w4-assets/FIX.md`.

## 16.10.2026 — W4 assety gotowe; integracja W1 czeka na odbiór Unity

- Nowe autorskie PNG RGBA 512×512 i `.meta`: `Inbox/Buildings/w4-stall-l1` oraz `Inbox/Props/lock-sign`, każdy z osobnym `_shadow`. Odtwarzalny Python/Pillow + manifest w `Tools/W4Assets` (gałąź `codex/w4-assets`); paleta kurnika/domu W1, kontur #5c3d2e, rzut 2:1. 4/4 kontroli assetów, identyczne SHA256 po ponownej generacji, unikalne GUID; alfa cieni 69/255 i 70/255. Podglądy obok oryginałów obejrzane. 0 kredytów, nowych pakietów i subagentów.
- W1 (`/workspace/wt-w1-r4`, `w1-r4-local`, PR #40): kopia straganu i cienia, nowa pochodna kompozycja r6: G03 (10,08; 2,40), P05 do klienta (11,08; 4,20), zatoka W1 (12,5; 3,7). P09 i pozostałe obiekty jak r5. Pełny raster zamiast historycznej maski, cień jeden raz; kadr z marginesem 0,06u. Obliczony dom 764,54 px / 0,983 makiety, w dotychczasowej tolerancji 0,98–1,02. Dodano test rzeczywistej widoczności i negatywny przypadek starej pozycji; ich obecność nie oznacza PASS.
- Nowe wyniki: **PlanLogicValidator 2045 PASS / 0 FAIL; SceneLogicLint 10/10 etapów 0 FAIL; Python 4/4; kompilacja 3 assemblies C# PASS poza Unity.** Hashy 3308 istniejących plików w każdym worktree bez zmian (v3, PlanSceny, oryginały ImportedEmber, ProjectSettings, sceny). Projekcja PIL: 0 wspólnych pikseli alfy domu i straganu — oszacowanie, nie render Unity.
- **Render i EditMode ZABLOKOWANE:** Unity przez `review-batch.sh`, HOME=/home/box, wspólny flock; starty przy 7/6 GB available kończą się brakiem klienta licencji i X display :3, przed wykonaniem testów. Xvfb nie może tworzyć gniazd. Bez odczytu plików logowania. Odbiór do uruchomienia przez `Tools/SceneLoop/review-w4.sh` w środowisku z działającym Unity. Właściciel nie odebrał jeszcze obrazu.
- **Oba commity zablokowane:** Git nie może utworzyć `index.lock` worktree (read-only filesystem). Zmiany zostają w obu drzewach; bez obchodzenia blokady, push i merge. Pełny polski raport, logi, podglądy i pakiety źródeł: `/workspace/koordynacja/review/w4-assets/STATUS.md`. Bieżące dowody W1 w `Docs/Evidence/W1-r6/`; starsze wyniki r5 poniżej są historyczne.

## 16.10.2026 — W1-r5: stragan przy drodze klientów (Codex, batchmode)

- Decyzje Kacpra 13:14/13:21: G03 poza frontem i osią domu, w zatoczce przy P09 od NE/Okolicy; rezerwacja W4 2×1,2, front +y. Nowe P05, zatoka W1 i trasy sprzedaży. Jedyny inny ruch: krzew W431 o 0,8 kratki, aby zwolnić footprint; reszta obiektów i dróg r4 bez zmian. Dom nadal 778 px; kadr X +0,55u, Y/zoom bez zmiany.
- **2045 PASS / 0 FAIL C#; SceneLogicLint 10/10 etapów 0 FAIL; render + etykiety 291 PASS / 0 FAIL; EditMode/LayoutValidator 62/62; Python 4/4.** Reguła usytuowania zgodna z decyzją 13:14; cztery negatywne przypadki wykrywane przez C# i Python. Etykiety pozostają przy swoich miejscach po przesunięciu kadru.
- Własna ocena zleconej korekty: **TAK**; pełny odbiór W1: **NIE** do wymiany straganu w W4 i decyzji właściciela. Obecny sprite pozostaje tymczasowy, dom częściowo przesłania lewy bok markizy. Brak zewnętrznej oceny Gemini/Antigravity. Dowody: [W1-r5](Evidence/W1-r5/README.md), pełne PNG/logi/status `/workspace/koordynacja/review/w1-r5/`. Mapa v3/PlanSceny/ImportedEmber/ProjectSettings/scena produkcyjna: 3308 plików, 0 zmian. Bez stodoły, beczek, generacji, subagentów i wydatków.
- **Commit/push zablokowane:** `git add` nie może utworzyć `index.lock` worktree (Read-only file system). HEAD nadal `6b3c8bb`, lokalny alias `w1-r4-local`; zmiany w drzewie i pakiet `review/w1-r5/source-changes.tar.gz`. Cel po przywróceniu zapisu: zwykły push HEAD do `claude/w1-petla` / PR #40. Bez obejścia blokady, force push i merge.

## 16.10.2026 — W1-r4: grafika działki (Codex, sprawdzone batchmode)

- Nowa pochodna kompozycja W1: kamienne ścieżki z `stone.png` stykają się z gankiem; zachodnie pola oraz G08/G09 mają kwietniki, drzewa, krzewy i głazy z pełnych oryginałów. 6 startowych rabat pozostaje widoczne, bez zmiany ich skali/pozycji r3. Cienie wszystkich sprite'ów i słupków: miękkie, prawo/dół; mediana przyciemnienia 38,33%.
- C# sprawdza footprint/podstawę, pełne metadane rejestru na beczki i wszystkie 10 etapów. Oryginalny korpus A z PR #49 wykrywa oba błędy; dekoracje zwalniają kupowane sloty, rezerwacje pozostają blokujące.
- **2015 PASS / 0 FAIL C#**, **10/10 etapów SceneLogicLint 0 FAIL**, **289 PASS / 0 FAIL render + etykiety**, **59/59 EditMode**, **3/3 Python**. Jawne ostrzeżenia: warunkowy status straganu; niepełny blok C po piątym zakupie. Testy nie oznaczają odbioru właściciela ani produkcyjnego UI.
- Własna ocena wyglądu w zakresie W1-r4: **TAK**. Dwie ukończone rundy; w drugiej przeniesiono drzewo zasłaniające rabatę. Dowody: [`Docs/Evidence/W1-r4/README.md`](Evidence/W1-r4/README.md), PNG/logi/checklista w `/workspace/koordynacja/review/w1-r4/`. V3/PlanSceny/ImportedEmber/ProjectSettings/scena produkcyjna: 0 zmian (3307 plików kontrolnych). 0 kredytów, 0 pakietów, bez subagentów.
- **Commit/push zablokowane:** Git nie może utworzyć `index.lock` w `/workspace/ember-unity/.git/worktrees/wt-w1-r4` (Read-only file system). Bez obejścia blokady. Zmiany zostają w `/workspace/wt-w1-r4`, gałąź lokalna `w1-r4-local`, HEAD `fdd24a8`; celem pozostaje `origin/claude/w1-petla` / draft PR #40. Pakiet źródeł i błąd w zewnętrznym STATUS.md; bez merge.

## 16.10.2026 — W1-r3: dokończenie (Antigravity)

- Dokończenie rundy 3 draft PR #40 po przerwaniu agenta. Poprawiono wszystkie 4 punkty kompozycji:
  1. P02: przesunięto zakończenie ścieżki na `[8.95, 9.82]` przy drzwiach domu G01 (0,26 kratki poza obrysem) — 0 kolizji pod domem.
  2. Zatoka NPC W1: przeniesiono na `[6.7, 10.05]` obok ścieżki i straganu, poza bryłą G01.
  3. Trasy Basi: wyeliminowano nieistniejącą P13, trasy 'wejscie' i 'sprzedaz' przekierowano na istniejące ścieżki (P01/P09/P04/P05).
  4. Ścieżki w dolnej działce: P08 połączono z P04 w punkcie `[13.5, 18.5]` (brak ślepego końca po zakupie 9 par, brak luki 0,14 u).
- Walidator planu (LayoutValidator / PlanLogicValidator): **0 FAIL**.
- SceneLogicLint (10/10 etapów): **0 błędów, 0 ostrzeżeń (0 FAIL)**.
- Render check W1: **197 PASS, 0 FAIL**.
- Testy EditMode Unity: **67/67 PASS** (w tym W1CompositionTests 51/51).
- Zgodność zasad: mapa v3, PlanSceny, oryginały ImportedEmber, ProjectSettings i scena produkcyjna pozostają nietknięte.

## 16.10.2026 — W1-r2: poprawki draft PR #40 (Codex)

- Nowy wynik po werdykcie 8:30 NIE: dom **643 → 778 px (0,827 → 1,000× makiety)**, trawa **44,6% → 30,1295%**, etykieta pary w kadrze `(40,1360,317,64)`. Stragan przy ganku, szerokość **0,410 domu**, cień **0,27**; **ShadowContact PASS: 100% styku, 0% wycieku, ΔL*=8,568**.
- Jedna implementacja i jedna ukończona seria renderów; pierwszy start SIGKILL przed obrazem, ponowienie bez zmiany kompozycji. Plan przed implementacją i dowody: [`Docs/Evidence/W1-r2/README.md`](Evidence/W1-r2/README.md); pełne logi `/workspace/koordynacja/review/w1-r2/`. EditMode **51/51 PASS** (LayoutValidator_W1R2, identyczne poligony ścieżek), Python **3/3 PASS**, kontrole W1 **195/195 PASS**, oryginalny plan **175/175 PASS**.
- **Pełny odbiór wizualny/UI nadal NIE:** ZoomSheet 3 FAIL (A06 i LABEL_GH pod HUD w cropie SE; stragan 29,8659% detalu przy 25%, próg 30%). Ogólny RenderCheck 74 PASS /123 FAIL pełnego planu na częściowym kadrze i porównania do kolażu. DepthRule 7 wcześniejszych wpisów poza baseline, **0 nowych przez r2**; progów/baseline nie zmieniano.
- **Znany brak: ścieżki pozostają geometrią W1**, w tym stara odnoga do logicznego miejsca straganu; docelowa oprawa i integracja podejść otwarte. Zmiana kotwicy G03 dotyczy wyłącznie rysunku podglądu. Mapa v3, PlanSceny, scena produkcyjna, importery i chronione oryginały nietknięte; Apply false. Narzędzia QA użyte przez git show, bez merge; 0 kredytów, 0 pakietów, bez subagentów. Kod i dowody wypchnięte na tę samą gałąź `claude/w1-petla`: **`bb8c6d19a37e8593df9338f661f193019c6347bf`**, draft PR #40, bez merge.

## 16.10.2026 — W1: pętla zakończona po handoff Claude (Codex)

- Codex przejął `claude/w1-petla` z `f6ca711` i trzema niezacommitowanymi plikami po session limit Claude Opus ok. 00:53 Europe/Warsaw. Oryginalny diff zabezpieczony w `/workspace/koordynacja/noc/claude-w1/dirty-przed-codex.patch`.
- Etapy 1–2 wykonane przez Claude; nowy wynik: 19/19 testów walidatora planu PASS (bez Unity). Etap 3 trwa: dokończona synchronizacja SortingGroup przed Camera.Render, diagnostyka ścieżek bez słupków/belek, cienie słupków i wybór pionowego kadru. JSON i lista błędów obejmują też układ etykiet; wrapper sprawdza RAM/proces Unity wewnątrz wspólnej blokady.
- Nowy obrót 2: Unity 6000.6.5f1 / OpenGL, kompilacja i Camera.Render zakończone rc=0: 129 PASS / 13 FAIL, dom 0,827× makiety, pusta trawa 44,6%. Obraz Basi poprawiony; pozostałe wskazania rozpoznane jako pomiar prześwitujących krawędzi oraz słupków Gate post i rasteryzacji. Dalsza poprawka pomiarów ma test celowo odwróconego sortowania, 2/2 testów raportu PASS i kompilację źródeł C# PASS; ponowiony test Unity EditMode 50/50 PASS (01:09); pierwsza próba przerwana SIGKILL przed testami, log zachowany. Następny krok: obrót 3/3.
- Historyczny obrót 1: 88 PASS / 42 FAIL. Poprawki nie są jeszcze potwierdzone renderem; następny krok to obrót 2 w osobnym worktree, bez zapisu sceny produkcyjnej i bez zmiany mapy v3.

- **Wynik końcowy pętli (01:10):** 3/3 obroty, plan 175 PASS / 0 FAIL, render 212 PASS / 0 FAIL; Unity EditMode 50/50, Python 2/2. Dowody: [`Docs/Evidence/W1/README.md`](Evidence/W1/README.md). Podgląd 1080×2340, dom 0,827× makiety, trawa 44,6%. **Odbiór wizualny NIE:** kadr odbiega od v3, stragan warunkowy, L8 na działającym UI/telefonie niezweryfikowane; Antigravity odmówiło read_file w trybie bezobsługowym (brak oceny). Scena produkcyjna nietknięta, Apply nadal false, 0 kredytów. Publikacja: [draft PR #40](https://github.com/kacperkretowicz-wq/ember-isles-unity/pull/40), kod i dowody wypchnięte; bez merge. Następny krok: odbiór kadru/straganu oraz integracja i weryfikacja UI na telefonach.
## 16.10.2026 — AutoFixLoop (implementacja narzędzia)

- Gałąź `grok/autofix-loop`, baza SceneLogicLint `6eab26b` (#45); zakres: orkiestracja maks. 3 rund i testy z mockami, bez zmian mapy v3 i sceny produkcyjnej.
- Zaimplementowano `python3 -m Tools.AutoFixLoop`: maks. 3 oceny / 2 poprawki przez izolowane `codex exec`, raport PL, strażnik hash i rollback regresji. Adapter C# buduje wyłącznie niezapisywaną scenę testową i wywołuje API #38/#39/#44/#42. Unity uruchamiane tylko przez `flock`, z kontrolą RAM i jednego procesu, HOME=/home/box.
- Nowe wyniki: AutoFixLoop 78/78, SceneLogicLint 14/14 PASS; statyczna kompilacja C# PASS. Hash v3/sceny 9/9 zgodny. Unity/renderu nie uruchomiono: rejestr i zależności #39/#44/#42 nie są obecne w bazie; brak odbioru wizualnego. Dowód: `Docs/Evidence/AutoFix/2026-10-16-implementacja/weryfikacja.md`.
- Bieżący raport i publikacja draft PR do `grok/scene-logic-lint`: `/workspace/koordynacja/review/autofix/STATUS.md`. Wspólne `.git` jest tylko do odczytu; commit/push przez niezależne metadane Git, bez zmian cudzych gałęzi ani scen.

## Bieżąca faza
**M0 - zabezpieczony start.** T01 (#1), T06 (#2), T02 (#5) i T49-logika (#4) scalone do main. Import Inbox lokalny (1063 PNG) bez zmian. W toku: T03 (Grok Build, wznowione) i T49-Editor (Codex 1). Następne: T04/T05. Baseline T02 (authored-before.png) na listę tak/nie 19:30.
Kredyty Unity AI w M0: 0 wydanych (saldo 997).
**15.10 rano:** grupa A (#8, #12, #14, #15, #10) czeka na akceptację właściciela; stos B (#17–#24) jest HOLD do przebazowania (F1). Szczegóły w sekcji niżej.

## 15.10.2026 15:12 — architektura mapy v3 ZATWIERDZONA (właściciel)

- Właściciel 15:12: „w końcu układ jest git, brawo”. Pliki i liczby: [`Docs/Plan/Architektura_mapy_v3/README.md`](Plan/Architektura_mapy_v3/README.md) (makieta startu, mapa oddalona, plan z legendą, `skala-v3.md`, szkic właściciela 14:47).
- Kluczowe: ogrodzona działka 20×20 kratek; dom 4×4 kratki (~1,74×); 6 pustych grządek 2×2 w siatce 2×3 jak makieta v1; zoom 1,0 start / 1,4 maks. / 0,25 Całość, kamera trzyma się działki przy zoomie ≥ 0,45; 4 bramy do miejsc z planu (Okolica/Łąka, Zagajnik, łowisko/Pole/Młyn, Leśna Polana); Hay Day = układ i skala, styl i kolory = nasze referencje, animacje jak Cats & Soup; bez przypadkowych obiektów; propozycje spoza planu oznaczone.
- v1 i v2 odrzucone (v1: mała mapa, mały dom, przypadkowe obiekty; v2: własny rozkład stref zamiast koncepcji właściciela).
- Wpięte jako nadrzędny wzorzec: `WZORCE_INDEX.md` (MAPA-v3), karty **T52** i **T21** w sekcji „Wzorce (obowiązkowe)” (v3 ma pierwszeństwo nad sprzecznymi kryteriami OWN/07 co do układu).
- **Następny krok:** przebudowa **T52 (#12)** według v3 — zleca **następny koordynator (nowy Grok Bot)** po przejęciu pracy (Codex, Editor, `-Visual`, effort xhigh, po merge main do `codex/t52-uklad-ogrodu`); obecny koordynator nie startuje budowy (prośba właściciela: przekazanie pracy). Potem grupa A → F1 → T53 → T07… wg planu.

## 15.10.2026 15:10 — stan bieżący i przekazanie koordynacji (Grok Bot)

- **main = `ddf452e`** (#34). Scalone 15.10: #25, #27–#34 (docs, AgentAutomation, CI self-hosted, generator A/B).
- **Grupa A czeka na właściciela:** #8 T03 (brak 3 zrzutów ziemi), #12 T52 v2 r3 (`ca8a432`, MERGEABLE, CI zielone, Gemini 7–8/10), #14 T04 (7/10), #15 T05 (7/10), #10 T49 (5/10 — wraca do poprawki). Kolejność scalania #8 → #12 → #14 → #15 (→ #10).
- **Stos B #17–#26 HOLD do F1** (stara baza bez T52/T04; rebase i nowe dowody po grupie A).
- **T52 wstrzymane:** właściciel odrzucił architekturę mapy v1 i v2 i podał własną koncepcję (szkic 14:47): duża mapa przesuwana palcem, w środku ogrodzona działka z **większym domem** i 6 grządkami w siatce, dużo miejsca na rozwój, długie kręte ścieżki do miejsc do odblokowania, lasy na obrzeżach odkrywane później; zoom: przybliżenie = działka, oddalenie = cała mapa. **Hay Day = wzór układu i skali**, styl i kolory nasze (referencje), animacje jak w Cats & Soup. Trzymamy się planu (24 grządki w 1.0, ceny i poziomy z kart). Architektura v3 w przygotowaniu; budowa dopiero po akceptacji właściciela i wpisaniu do planu.
- **Grafiki z Inbox (~1000+) używamy bez przeróbek** (decyzja właściciela 15.10). Porównania zrzutów układu ekranu (Tools/EvidenceCompare) — tak. Inspiracje Gemini: wybrane 1, 6, 8 (układ ogrodu, strefy odblokowania, targ) — tylko pomysły, nie 1:1.
- **Przekazanie:** pełny pakiet dla następnego koordynatora (zasady pracy z właścicielem, decyzje, dostępy bez sekretów, rutyny, ryzyka, pierwsze kroki) poza repo: `Desktop\Mój ogródek\HANDOFF_GROK_BOT.md` na BOK-016 oraz `/workspace/plan/HANDOFF_GROK_BOT.md` na boxie.
- **Ryzyko:** dysk C na BOK-016 ma ok. 7,7 GB wolnego (rano ~13 GB) — do sprzątnięcia kopii tymczasowych / decyzji właściciela.

## 15.10.2026 — Codex 2: generator porównań evidence A/B

- Zlecenie dodatkowe zatwierdzone o 12:25 według promptu koordynatora z ok. 12:50. Osobny worktree `ember-wt-abcompare`, gałąź `codex/evidence-ab-compare`, baza `7cbc77a`. Zakres zapisu: `Tools/EvidenceCompare/` i ten wpis; bez komend Unity, zmian Assets/ProjectSettings/.github ani zapisu w żywym projekcie.
- Implementacja: Python 3.12 + istniejący Pillow; pasek wzorzec | kandydat | diff, metadane, siatka tercji/kolumn, manifest/katalog batch i JSON z hashami, wymiarami, procentem i obszarami zmian. Z prev: heatmapa i ramki; bez prev: krawędzie wzorca, jawnie bez oceny 1:1 i bez punktacji jakości. Istniejące pliki nie są nadpisywane.
- Weryfikacja lokalna: 22/22 unittest PASS (syntetyczne obrazy w tmp), w tym niezależny flood-fill, metryki, batch, EXIF/alfa, Unicode i ochrona plików. Otwarto wzorce T52: OWN, R01 (oryginał i kopia), R04 panel 2, JS i wycinek R05 z płotem. To narzędzie pomocnicze, nie wykonanie/odbiór T52 ani LayoutValidator.
- Demo z kopii plików T52 w tmp, poza repo: `%USERPROFILE%\ember-agent-logs\ab-compare-demo\`; oba tryby i puste rabaty. `after.png` 540×960 vs `after-v1.png` 1000×1000 wymaga jawnego `--prev-fit contain`: metryka tylko wspólnej części, zapisane dopasowanie i ostrzeżenie. Obejrzano wszystkie trzy paski; bez nowego renderu/testów Unity i bez Gemini. Koszt: 0 kredytów, 0 nowych pakietów.
- Instrukcja i ślad zgody 12:25: `Tools/EvidenceCompare/README.md`. Publikacja: jeden commit i zwykły push gałęzi, osobny PR do main do oceny koordynatora; bez merge. URL/HEAD, końcowe PNG i akapit do ręcznego doklejenia w `PROMPT_VISUAL_LOOP` trafiają do `%USERPROFILE%\ember-agent-logs\codex-ab-compare-wynik.txt`; plików zasad nie edytowano.

## 15.10.2026 11:10 — CI na self-hosted runnerze BOK-016 (decyzja właściciela 11:03)
- Pierwszy zielony run: PR #32, 15.10 11:08–11:29 (EditMode 16/16, licencja Unity OK obok otwartego Editora). Minuty GitHub-hosted wyczerpane / blokada płatności do 1.11, więc CI działa na **darmowym self-hosted runnerze na PC BOK-016**: nazwa `bok016-ember`, etykiety `self-hosted,windows,unity,bok016`, katalog `C:\actions-runner\ember`, checkout w `C:\actions-runner\ember\_work` (**nigdy** żywy `ember-unity`).
- Uruchamianie: zadanie Harmonogramu `EmberActionsRunner` (przy logowaniu użytkownika `kretowicz_k`, ukryte przez `start-hidden.vbs`, log `runner-console.log`). Konto użytkownika (licencja Unity). Nie jest usługą Windows (brak hasła domenowego) - **działa tylko po zalogowaniu i przy włączonym PC**.
- Workflow `ci.yml`: plan/test/ci na `[self-hosted, windows, unity]`, Unity 6000.6.5f1 bezpośrednio (`-batchmode -nographics -runTests`, ukryte okno, `EMBER_AGENT_MODE=1`), `Library/` zostaje między runami. Reguły bez zmian: concurrency, pomijanie Docs/*.md/draftów, PlayMode tylko z etykietą `playmode` / ręcznie, wymagany check `ci`. Android ręcznie, nadal GitHub-hosted (do 1.11 nie ruszy).
- Jeden runner = jeden job naraz (kolejka). Batch Unity runnera działa równolegle z otwartym Editorem na innym projekcie (ta sama licencja).
- Health check co 30 min: `Get-Process Runner.Listener` + status runnera w `gh api repos/kacperkretowicz-wq/ember-isles-unity/actions/runners` (`online`); gdy nie działa: `Start-ScheduledTask EmberActionsRunner`.

## 15.10.2026 11:12 — decyzje właściciela: dok, start, zwierzęta

- **Dok = 5 wejść: Sklep, Spiżarnia, Urządź, Okolica, Album** (biblia r.9.1 i T10 poprawione).
- **Start = 6 pustych rabat**, graczka sadzi w samouczku (T13; T52 ma dowód z pustymi rabatami; chronione obiekty T02 zostają w scenie). Pytanie F7 zamknięte.
- **Zwierzęta, w tym pies, na razie pomijamy** — robi je T31 na swoim miejscu w planie. Wymóg psa usunięty z T04/T52 i z zadania F4 oceny koordynatora; brak psa w #14 nie jest błędem.
- Szczegóły: `Docs/Plan/PLAN_PRODUKCJI/01_DECYZJE_I_AKTUALIZACJE.md` (decyzje 15.10 11:12), `Docs/Plan/WZORCE_INDEX.md`.

## 15.10.2026 ~12:00 — wzorce przypięte do kart, audyt folderu „Mój ogródek” (Grok Bot)

- Przyczyna: wzorce z planu nie były przypięte do kart, więc modele pracowały bez celu (m.in. odrzucony T52 #12). Właściciel 10:45–10:47: pełny audyt folderu, repo jako jedno źródło prawdy.
- Zrobione (PR docs): sekcja **„Wzorce (obowiązkowe)”** w 43 kartach z warstwą wizualną i linia **„Dokumenty”** w 54 kartach (`Docs/Plan/PLAN_PRODUKCJI/03_PLAN_WYKONAWCZY.md`), karta T53 wpisana po T52, mapa `Docs/Plan/WZORCE_INDEX.md`, audyt `Docs/Plan/AUDYT_MOJ_OGRODEK_15-10.md`.
- Do repo dodane brakujące materiały: plansze A01–A05 (`Docs/Plan/ikony-i-assety-do-uzycia/`), R02 + manifest storybook, wybrane zrzuty gry JS (`Docs/Plan/Referencje/js-top1/`), STYLE_BIBLE_v1, layout R01, kierunek oprawy, wycinki R05/R07, `ZRODLO_prompt_dla_Astry.md`, `gemini-code-*.md`. Referencje R01/R04–R07 bez duplikatów: `ArtDirection/References/` (README z mapą).
- Zasada dla wszystkich agentów (AGENTS.md, Docs/Plan/AGENTS.md, `ember-agent-logs\AGENT_RULES_UNITY.txt` doklejany przez start-codex/start-grok): przed kartą przeczytaj kartę, jej „Dokumenty” i „Wzorce”, otwórz każdy obraz.
- Kandydaci do poprawki (szczegóły w audycie): T03 #8 (brak zrzutów ziemi), T05 #15 (skala dowodu), T49 #10 (szklarnia bez zmiany), T07–T14 #17–#24 (stara baza / brak porównań).
- Do decyzji właściciela (19:30): propozycje [P] (dok, start i pies rozstrzygnięte 11:12 — sekcja wyżej).

## 15.10.2026 — incydent, stara baza stosu B, plan F1 (Grok Bot)

### Incydent 15.10 rano
- PC BOK-016 był offline ok. **08:28–09:10** (Europe/Warsaw). Koordynator **nie wysłał alertu**, właściciel sam to zauważył. W tym czasie modele na PC nie pracowały i nie dało się pobrać zrzutów.
- Przyczyna braku alertu: nie było cyklicznego health checku z natychmiastowym powiadomieniem.

### Stos B na starej bazie
- Stos B: **#17 T07 → #18 T08 → #19 T09 → #20 T10 → #21 T11 → #22 T12 → #23 T13 → #24 T14** oraz cloud agent **T15 (bc-40854cb0)** wyrosły ze **starego main bez T52 (#12) i T04 (#14)**.
- Skutek: ich zrzuty/filmy pokazują stary, nieuporządkowany ogród z dziewczynką; po scaleniu grupy A będą konflikty (`MojOgrodekSprite.unity`, `CozyPlayerWork.cs`/`CozyWorkInstaller.cs` usuwane w T04, `NativeGarden.cs`, `GardenActionCommit.cs`).
- Pełna ocena: `ocena-15-10.md` (koordynator), zadania F1–F7.

### Plan naprawy F1
1. Akceptacja właściciela grupy A: **#8 T03, #12 T52 (po przebudowie — pierwsza wersja odrzucona 15.10 09:32), #14 T04, #15 T05** (+ #10 T49 po obejrzeniu par).
2. Scalenie w kolejności #8 → #12 → #14 → #15 (→ #10), każdy po zielonym `ci`.
3. Przebazowanie #17…#24 (i T15) na nowy main: konflikty rozwiązuje Codex 1, sekwencyjnie, jeden operator Editora.
4. Ponowne nagranie dowodów T07–T14 na nowym ogrodzie bez dziewczynki; kadr T10 liczony od nowa na układzie T52.
- Do tego czasu (bez decyzji właściciela): F2 (usunięcie `AgentScripts/T10*.cs` z #20) i F3 (jeden klip animacji na akcję w #17/#18) — Codex 1 od 09:20.

### Nowe zasady (od 15.10)
- **Sprawdź bazę przed każdą kartą:** nowa karta startuje z aktualnego `origin/main` albo z gałęzi, która zawiera wszystkie wcześniejsze karty z planu (T52/T04 itd.). Koordynator weryfikuje `git merge-base` przed zleceniem; stackowanie na gałęzi bez wymaganych kart jest zabronione.
- **Health check co 30 min:** PC online, procesy modeli żyją, logi rosną, limity. Przy awarii (PC offline, agent zawieszony, limit) **natychmiastowy alert do właściciela**, bez czekania na pytanie.
- Dowody wizualne kart oceniane przez Gemini, zanim trafią do właściciela.

### Stan PR (15.10, 09:35)
| PR | Karta | Gałąź | Stan |
|---|---|---|---|
| #8 | T03 podlewanie/zbiór | grok/t03-akcje-bez-awatara | grupa A, czeka na akceptację; brak zrzutu ziemi (F6) |
| #10 | T49 maski (Editor) | codex/t49-editor | grupa A, czeka na obejrzenie par |
| #12 | T52 układ ogrodu | codex/t52-uklad-ogrodu | **ODRZUCONY przez właściciela 15.10 09:32** („układ jest zły”); przebudowa wg referencji zatwierdzona 09:38 (karta T52 w 03_PLAN_WYKONAWCZY, Docs/Plan/Referencje/T52) |
| #14 | T04 bez dziewczynki | codex/t04-bez-awatara | grupa A, po #8 i #12 |
| #15 | T05 krople bez twarzy | codex/t05-krople-bez-twarzy | grupa A, po #14 |
| #13 | STAN 23:32 (docs) | coord/stan-2130 | otwarty, nie scalać (zastąpiony tym wpisem) |
| #17 | T07 Basia | codex/t07-basia-czynnosci | stos B, HOLD; F3 w toku (Codex 1) |
| #18 | T08 Zdzisław | codex/t08-zdzislaw | stos B, HOLD; F3 w toku (Codex 1) |
| #19 | T09 życie NPC | codex/t09-zycie-npc | stos B, HOLD do F1 |
| #20 | T10 HUD i kadr | codex/t10-hud-kadr | stos B, HOLD; F2 w toku (Codex 1) |
| #21 | T11 dotyk/grupa | grok/t11-dotyk-grupowy | stos B, HOLD do F1 |
| #22 | T12 dźwięki | codex/t12-audio-reakcje | stos B, HOLD do F1 |
| #23 | T13 samouczek | grok/t13-tutorial | stos B, HOLD do F1 (+ pytanie F7) |
| #24 | T14 stragan | grok/t14-sprzedaz | stos B, HOLD do F1 |
| — | T15 zapis (cloud agent bc-40854cb0) | — | na starej bazie, do przebazowania w F1 |

### Stan modeli (15.10, 09:35)
- **Codex 1:** F2 + F3 (od 09:20) w żywym Editorze; jedyny operator Editora. Rano limit tygodniowy ~86% — pilnować.
- **Codex 2:** wolny (zapas).
- **Grok Build:** T14 skończony (#24); wstrzymany do F1 (nowe karty dopiero na nowej bazie).
- **Cursor 2/3, cloud agents:** T15 (bc-40854cb0) na starej bazie; nowych zleceń brak do F1.
- **Gemini:** ocena wizualna grupy A (wtedy fallback `gemini-3-flash-preview`, 3.8-flash dawał 503; od 10:18 główny `gemini-3.8-flash` z backoff).
- **Claude:** logowanie właściciela po południu 15.10.

### Modele i moc (od 15.10 10:18, decyzja właściciela; testy OK 10:20–10:30)
| Agent | Model (dokładne id) | Moc | Gdzie ustawione |
|---|---|---|---|
| Codex 1 / Codex 2 (PC BOK-016, box) | `gpt-6.1-sol` | per zadanie: `high`/`xhigh` karty Edytora/scen i złożony kod, `medium` proste poprawki i docs (domyślnie `medium`) | `config.toml` w `.codex` i `.codex2` (PC i box); PC launcher `%USERPROFILE%\ember-agent-logs\start-codex.ps1 -Account 1\|2 -Effort ...` (`-c model_reasoning_effort=...`) |
| Grok Build CLI (PC) | `grok-4.7` (backend: `grok-4.7-build`), nie `-build-fast` | `xhigh` (Extra High), okno sesji 500k | `%USERPROFILE%\.grok\config.toml`: `[models] default="grok-4.7"`, `default_reasoning_effort="xhigh"`, `[model."grok-4.7"] context_window=500000`; launcher `start-grok.ps1` |
| Cursor (cursor-agent, box: HOME, ~/cursor2, ~/cursor3) | `auto` | — | `~/.cursor/cli-config.json` każdego konta; wywołanie `--model auto`. ~/cursor3: limit do 08.11.2026 |
| Gemini (ocena zrzutów) | `gemini-3.8-flash` | backoff 5/10/20/40/60 s przy 429/5xx | `/workspace/review/gemini_review.py` (box); `gemini-3-flash-preview` tylko w ostateczności, logowany (`gemini_fallback.log`, pole `fallback`) |

Sesja Codex 1 na T52 (start 10:08) dokończy pracę na `gpt-6.1-sol`/`low` (stare ustawienie); nowa moc obowiązuje od następnego uruchomienia.

## Status kart
| Karta | Nazwa | Status |
|---|---|---|
| T00 | prywatne repo GitHub, LFS i CI dla Unity | **zrobione** (bez ochrony gałęzi — brak GitHub Pro; testy w CI działają; build Android odłożony) |
| T01 | zabezpieczenie pracy i aktualne reguły | **zrobione** – PR #1 scalony (squash) 14.10 |
| T02 | ochrona 6 rabat, 36 kwiatów i stołu | **zrobione** – PR #5 scalony (squash) 14.10; CI zielone; baseline authored do potwierdzenia właściciela ; **baseline zaakceptowany 14.10 tylko jako ochrona techniczna** - uklad sceny do poprawy w T52 |
| T03 | akcje bez zależności od postaci | w toku – PR #8, CI PlayMode ponowione; wizual na tak/nie |
| T04 | usunięcie pozostałości awatara z produkcji | do zrobienia |
| T05 | krople i rośliny bez twarzy | do zrobienia |
| T06 | masowy import wszystkich zatwierdzonych assetów 2D do Inbox | narzędzie + paczka Inbox w main (PR #2, #9); integracja w grze → T53 |
| T49 | konwersja masek i shader przebarwiania | logika w main; Editor w PR #10 (A/B właściciela); CI swap-fix 473d40a |
| T52 | układ ogrodu według referencji właściciela | **pierwsza wersja (#12) odrzucona 15.10 09:32**; przebudowa wg 07-owner-ref/R01/R04/JS (Codex 1), Gemini ≥8/10 przed pokazaniem właścicielowi |
| T53 | integracja 1063 assetow z Inbox w calej grze (katalog, mapowanie do roslin/dekoracji/UI, prefaby) | do zrobienia - po LFS PR i T52; Grok Build: katalog/dane i testy, Codex 1: prefaby/scena |
| T07 | Basia, pełna czynność i powrót dłoni | do zrobienia |
| T08 | Zdzisław i drugie pełne zachowanie | do zrobienia |
| T09 | autonomiczne życie NPC i obsada stacji | do zrobienia |
| T10 | kompaktowy HUD i kadr | do zrobienia |
| T11 | wygodny dotyk i działania grupowe | do zrobienia |
| T12 | dźwięki i reakcje oparte na zdarzeniach | do zrobienia |
| T13 | tutorial i pierwsze trzy minuty | do zrobienia |
| T14 | pierwsza sprzedaż i stragan | do zrobienia |
| T15 | bezpieczeństwo zapisu i przerwania | do zrobienia |
| T50 | przeniesienie banku testów JS do Unity Test Framework | do zrobienia |
| T16 | pełny odbiór wycinka w Editorze | do zrobienia |
| T17 | pierwszy aktualny Android i telefon | do zrobienia |
| T18 | pełny katalog i brakujące pola | do zrobienia |
| T19 | szybki i deterministyczny czas offline | do zrobienia |
| T20 | pogoda zastępcza, cache i bezpieczniki | do zrobienia |
| T21 | parcele i kamera większego ogrodu | do zrobienia |
| T22 | dom, szklarnia i realne koszty | do zrobienia |
| T23 | fabuła, sąsiedzi i cele | do zrobienia |
| T24 | pełna symulacja i strojenie ekonomii | do zrobienia |
| T25 | kuchnia, piwniczka, warsztat | do zrobienia |
| T26 | urządzenie i dekoracje | do zrobienia |
| T27 | mapa, wyprawy i las bez awatara | do zrobienia |
| T28 | album, kolekcje i dostępność treści | do zrobienia |
| T51 | polska lokalizacja i odmiana plural.js | do zrobienia |
| T45 | łowienie przy strumieniu przed premierą | do zrobienia |
| T29 | pasieka i łąka zapylaczy | do zrobienia |
| T30 | tygodniowy rytm i wystawy | do zrobienia |
| T31 | zwierzęta i spokojne minigry | do zrobienia |
| T32 | ogród po długiej przerwie | do zrobienia |
| T33 | mistrzostwo i ujścia monet D90+ | do zrobienia |
| T34 | optymalizacja Built-in i atlasów | do zrobienia |
| T35 | backend i warunki prawdziwej pogody | do zrobienia |
| T36 | wspólne IAP i weryfikacja | do zrobienia |
| T37 | dobrowolne reklamy, zgody i Koło | do zrobienia |
| T38 | opcjonalna chmura i odzyskiwanie | do zrobienia |
| T39 | prywatność, licencje i usuwanie danych | do zrobienia |
| T40 | playtest docelowych odbiorczyń | do zrobienia |
| T41 | iOS, podpisy i urządzenie | do zrobienia |
| T42 | release candidate i komplet materiałów | do zrobienia |
| T43 | obsługa awarii i pierwszej aktualizacji | do zrobienia |
| T44 | herbaciarnia i współpraca z sąsiadami | do zrobienia |
| T46 | leśna polana i Kajtek | do zrobienia |
| T47 | młyn i wzgórze pogody | do zrobienia |
| T48 | oranżeria, motylarnia i sezonowe paczki | do zrobienia |


## Ustalenia z właścicielem (kuballo / kacperkretowicz-wq)
1. **Wymaganie: całkowity brak dziewczynki** (ani postać gracza, ani mieszkanka). Gracz działa dotykiem, bez awatara. T01 wykazał pozostałość w starej scenie; usunięcie runtime pozostaje T04.
2. **Wszystkie ~700 assetów 2D zatwierdzone** do importu (`Docs/Plan/brakujace-assety.md`), masowo narzędziem z menu „Ogrodek AI” (T06).
3. **Grok Bot koordynuje** kolejkę i **scala PR-y do main tylko po zielonym CI**.
4. **Decyzje tak/nie właściciela**: dni robocze 9:10 i 17:10, 5–8 pytań, miniatury przy rzeczach wizualnych.
5. **Codex 1** — jedyny operator edytora Unity. **Codex 2/3** — zapas na limity, nigdy równolegle w edytorze.
6. **Grok Build** — port logiki JS→C#, testy, polskie teksty. Nie dotyka sceny.
7. **Cursor** — zastępstwo/pomoc (właściciel będzie miał 3 stanowiska Cursor, jedno z Grokiem przez Cursor — do eksperymentów).
8. **Recenzja kodu**: Codex do czwartku 15.10, od piątku 16.10 Claude.
9. **Gemini = „oczy”**: ocena zrzutów i nagrań.
10. **Unity AI** — tylko sprite'y i dźwięki (bez kodu i animacji).
11. **Bez twarzy na roślinach.** Kontur `#5c3d2e`.
12. **Bez reklam pełnoekranowych (interstitial)** — *do potwierdzenia*.
13. Na PC BOK-016: **autoweryfikacja wyłączona, „zawsze zezwalaj” włączone** — agenci pracują tylko w folderach projektu, bez usuwania bez kopii.
14. **Praca nocna dozwolona**; jeśli PC jest wyłączony → logika/testy/buildy na komputerze Grok Bota i w GitHub Actions; zadania edytorowe czekają.
15. **GitHub Pro nie kupiony** → brak ochrony gałęzi main (dyscyplina: merge tylko po zielonym CI).
16. Gatunki spoza 22 z wersji 1.0 zostają w danych, ukryte flagą, odblokowywane w aktualizacjach.

17. **(14.10, lista 19:30)** Baseline T02 zaakceptowany wylacznie jako ochrona techniczna. Wlasciciel: scena wyglada jak rano - losowe ustawienie, rozne skale, zbedne obiekty. Porzadek ukladu = karta T52 (Codex 1, przed/po do akceptacji).
18. **Podlewanie:** ziemia po podlaniu widocznie ciemnieje (mokra) i przesycha z czasem; **mozna przelac** rabate - widoczny efekt i konsekwencja dla rosliny (T03, Grok Build).
19. **Reklamy:** tylko dobrowolne za nagrode, bez pelnoekranowych.
20. **Pies z czerwona obroza zostaje** w wersji 1.0.
21. **Limit rabat w 1.0 = 24.**
22. **Karnet sezonowy i Klub Ogrodniczki poza 1.0**, ukryte flaga do czasu testow.
23. **1063 zaimportowane grafiki** commitujemy do repo przez Git LFS (osobny PR) i integrujemy w calej grze (T53). Wlasciciel ma licencje na wszystkie assety; Codex 1 moze tworzyc wlasne narzedzia edytora.

## Kluczowe ścieżki (PC BOK-016)
- **Kopia repo z T00 (historyczna kopia startowa):** `C:\Users\kretowicz_k\Documents\ember-isles-unity-clean` → https://github.com/kacperkretowicz-wq/ember-isles-unity (prywatne, `main`).
- **Żywy projekt otwarty w edytorze:** `C:\Users\kretowicz_k\Documents\Codex\2026-10-12\new-chat\work\ember-unity` (od T01: `origin`=ember-isles-unity; dawny origin zachowany jako `web-archive`; praca na gałęziach codex/t01-stan-lokalny i codex/t06-import-assetow). To jest aktywny folder roboczy, bez przenoszenia Editora na kopię T00.
- **Kopia zapasowa:** `C:\Users\kretowicz_k\Documents\ember-unity-backup-14-10.zip` (bez Library/Temp/Logs/obj/Builds/source-snapshot).
- **Plan:** `Docs/Plan/` w repo (oryginał: `Desktop\Mój ogródek`). Stara gra webowa: repo `ember-isles` (ostatni commit `ef5bec0`).
- CI: `.github/workflows/ci.yml` (GameCI, Unity 6000.6.5f1).

## Zasada CI - oszczedzanie minut GitHub Actions (od 14.10.2026)

- Limit darmowy: 2000 min/miesiac dla prywatnego repo. Minuty sa prawie zuzyte.
- **Przed kazdym pushem agent uruchamia testy Unity lokalnie na PC** (Unity 6000.6.5f1, batchmode) na zywym projekcie lub w kopii `C:\Users\kretowicz_k\Documents\ember-isles-unity-clean`:
  `Unity.exe -batchmode -nographics -projectPath <projekt> -runTests -testPlatform EditMode -testResults <plik>.xml`  (PlayMode analogicznie, `-testPlatform PlayMode`). Wynik (liczba testow / bledow) wpisz w opis PR.
- Na zywym projekcie, gdy edytor jest otwarty, uzyj kopii clean (Unity nie otworzy dwa razy tego samego projektu).
- CI: brak przebiegu na push do main; PR tylko z Docs/** lub *.md nie odpala Unity; drafty nie odpalaja Unity; na PR tylko EditMode. PlayMode: etykieta `playmode` na PR albo reczny workflow_dispatch.
- Pracuj na drafcie PR, oznacz jako ready dopiero gdy lokalne testy przeszly. Nie pushuj co commit - grupuj zmiany.

## Otwarte pytania
- Rozstrzygnięte zleceniem właściciela T01: pracujemy w żywym folderze, origin wskazuje ember-isles-unity.
- Build Android w CI — odłożony (wymaga pliku .ulf / UNITY_LICENSE dla unity-builder).
- Rozstrzygniete 14.10: brak reklam interstitial, tylko rewarded.
- GitHub Pro (ochrona gałęzi) — na razie nie.
- Codemagic / Mac do iOS — później (T41).

### 14.10.2026 — Codex 1, T02
**Aktualny status T02: PR #5 do main, implementacja i lokalne EditMode 7/7 PASS; podpis baseline'u i CI oczekują.** Tabela koordynatora opisuje rozpoczęcie T02; szczegółowy aktualny wynik zapisano w tym wpisie.
- Fetch origin i gałąź codex/t02-ochrona-ogrodu od origin/main f27de85 (T01 scalony). Koordynator scalił T06 PR #2 do main 1f1495a w trakcie pracy T02; lokalna baza kodu T02 nadal f27de85, bez merge/rebase. Nieśledzone Inbox/Inbox.meta oraz Docs/AssetImport/t06-*.json nie są usuwane ani commitowane. Dodatkowe pliki usług Unity poza T02 pozostają lokalnie.
- Zakres własności: Assets/Editor/SceneAutoFixer.cs, CozyAssetPostprocessor.cs, Assets/AgentScripts/ProtectedGarden, Assets/Tests/EditMode/T02ProtectedGardenTests.cs, AgentScripts/T02*, Docs/Evidence/T02 i ten wpis. Operator otwartego Unity: tylko Codex 1, Unity CLI/Pipeline, PID 17636, 6000.6.5f1. Model sesji bez zmiany konfiguracji; 0 kredytów i pakietów.
- Manifest z zapisanej sceny Edit Mode: 43 korzenie (6 rabat, 36 kwiatów, stół), potomne renderery i wszystkie parenty; GlobalObjectId/GUID/path, sprite, local/world transforms, PPU/pivot i hashe meta 215 współdzielonych tekstur/faz. Guard obejmuje parenty i nieaktywne fazy katalogu. Brak/uszkodzenie manifestu blokuje normalizację importów.
- Menu Ogrodek AI/Ochrona ogrodu/dry-run i Apply weryfikuje baseline, raportuje pominięcia i nie zapisuje sceny. Stary masowy SceneAutoFixer.Apply pozostaje zablokowany do podpisu właściciela/odbioru T02. Nie wykonano opaque rig installera ani rollbacku sceny.
- Nowe dowody: Docs/Evidence/T02/README.md, manifest, dry-run/apply i lokalne EditMode. Proponowany baseline: authored-before.png, obecna zapisana scena SHA256 a8d5597e5ae990a94c66ad2f3083ee182b2f64e3306d1950dd9f9950af8dfc50. Authored-before/after po dwukrotnym Apply identyczne bajtowo (SHA256 4ecc0f32850c80278582d8f50905996285af5993da4b6674aa4bc6b0546e6530). Kompilacja completed/failed=false, Edit Mode/dirty=false. Historyczny T01 kadr obejrzano; fazy Play Mode nie zastępują authored baseline'u.
- Odbiór właściciela baseline'u OCZEKUJE; review i CI na końcowym PR także. Obecność wycofanej postaci w zapisanej scenie pozostaje T03/T04, twarze kropli T05. Nie deklarujemy odbioru telefonu, produkcyjnych licencji ani pełnego ukończenia M0.
- Finalne lokalne EditMode 7/7 PASS (T01 1 + T02 6), 38.91 s: 0 chronionych zmian po dry-run/Apply/ponownym Apply, ochrona parentów/potomków/215 importerów, reimport stołu, uszkodzony manifest, raport i odrzucenie driftu bez rollbacku. Raport: 394 pozycje sceny + 2149 importów/kompensacji. Wyniki w editmode-tests-final.json; compilation.json i scenes-final.json potwierdzają kompilację i dirty=false.
- PR #5: https://github.com/kacperkretowicz-wq/ember-isles-unity/pull/5 do main. Commit implementacji 7528d3f, gałąź wypchnięta; baseline wskazany w PR do podpisu. CI nie wystartowało przy konflikcie dokumentacji z T06; ten commit uzgadnia dokument bez merge, wynik końcowego HEAD do sprawdzenia. Nie scalono PR ani nie wypchnięto main.

## Dziennik

### 14.10.2026 20:40 - Grok Bot (koordynator)
- Scalone squash: PR #9 Inbox LFS (d04044d, CI zielone, bez sceny) oraz PR #7 STAN docs (
5a4bb7, CI zielone).
- Otwarte: PR #8 T03 (EditMode 25/25; PlayMode CI ponowione po fail; zmiana widoczna — ziemia/podlewanie — na listę tak/nie); PR #10 T49-Editor (A/B właściciela; CI wcześniej PlayMode PASS na d70a062; Codex dopchnął 473d40a zachowanie swap runnera, nowy CI w toku).
- PC BOK-016 online: Unity PID 17636; Codex 1 na codex/t52-uklad-ogrodu (T52 cleanup layout, scena lokalnie brudna); Grok Build idle po fixie T03 (grok-t03-fix.log).
- Nie zlecono T04/T05 — czekamy na zielone CI #8 i decyzję wizualną.
- Kredyty Unity AI: bez zmian w tej rundzie.

### 14.10.2026
- Plan Astry oceniony (7,5 → 8,5), poprawki wprowadzone; plan przechodzi 36 kontroli spójności.
- T00: kopia zapasowa zip; czysta kopia; nowe prywatne repo `ember-isles-unity` z nową historią (commit `6975c4e`), LFS (537 obiektów, ~40 MB), .gitignore/.gitattributes (UnityYAMLMerge), szablon PR, plan w `Docs/Plan`.
- CI dodane (`14356fa`) po nadaniu zakresu `workflow`; poprawka miejsca na dysku (`2bc0b89`).
- Ochrona gałęzi niemożliwa (prywatne repo bez Pro).
- Sekrety `UNITY_EMAIL`, `UNITY_PASSWORD` ustawione przez właściciela; `UNITY_LICENSE` brak (brak pliku .ulf).

- **Decyzja właściciela:** build Android w CI odłożony — job tylko ręcznie (workflow_dispatch). Testy EditMode/PlayMode w CI działają i aktywują licencję Personal samym `UNITY_EMAIL`+`UNITY_PASSWORD` (bez .ulf). Na razie projekt ma 0 testów. Nie zajmujemy się teraz `UNITY_LICENSE`.
- CI: `permissions: checks: write` (raport testów), `free-disk-space` przed obrazem Unity.
- CI zielone na `7d131de` (run 38566151558, po ponowieniu): pierwsza próba padła na kodzie 137 (brak pamięci na runnerze) — przy powtórce ponowić joby (`gh run rerun --failed`).

## Jak przejąć pracę (dla nowego agenta)
1. Przeczytaj ten plik, potem `Docs/Plan/PLAN_PRODUKCJI/04_INSTRUKCJE_DLA_AGENTOW.md` i kartę, którą bierzesz z `03_PLAN_WYKONAWCZY.md`.
2. Sprawdź `gh run list` (CI) i otwarte PR-y. Nie pracuj na `main` — gałąź `t<NN>-krotki-opis`, PR z szablonem.
3. Edytor Unity: tylko Codex 1. Inni — kod/dane na gałęziach, bez sceny i prefabów.
4. Nic nie usuwaj bez kopii; nie przepisuj historii; nie wysyłaj wiadomości w imieniu właściciela.
5. Po skończeniu: zaktualizuj status karty i Dziennik w tym pliku w tym samym PR.
### 14.10.2026 — Codex 1, T01
- Operator: wyłącznie Codex 1, model sesji bez zmiany konfiguracji. Blokady: AGENTS.md, UNITY_RULES.md, SceneAutoFixer.cs, Assets/Tests, Docs/STAN_PROJEKTU.md, Docs/Evidence/t01-*, Docs/Handoff/t01-*; T06 osobno Assets/Editor/importer, Inbox i jego testy. Nie blokujemy całego repo.
- Root i otwarty Editor potwierdzone: żywy ember-unity, Unity 6000.6.5f1, PID 17636. Start HEAD ef6423f, branch unity/port-2026-10-13; 489 plików w commicie bezpieczeństwa b41b91b. Ten commit przechowuje lokalną pracę i nowe pliki, nie został wysłany do starego repo.
- Kopia odtwarzalna: C:/Users/kretowicz_k/Documents/ember-unity-t01-backup-20261014/source-complete.zip (1617 istniejących plików, SHA256 792c0c1f2fafd056d4d4b0ee6cd2807a74a707527c2a87a4c318baaefdb8ba0e); history.bundle zachowuje całą lokalną historię. Branch backup/t01-before-sync. Odtworzenie: rozpakować zip do nowego folderu; historię sklonować z bundle. Nie nadpisywać otwartego projektu.
- Remote unity przemianowany na origin; dawny origin zachowany jako web-archive. Fetch wykonany. Nowa gałąź codex/t01-stan-lokalny oparta na origin/main; historia webowa nie jest scalana. Porównanie bajtów po normalizacji LFS: repo T00 zawierało już prawie cały bieżący kod i grafikę; odzyskano brakujące dokumenty planu/CI z main. W PR trafiają aktualne reguły, zabezpieczenie i dowody, bez bezpośredniego push main.
- Stare sprzeczne AGENTS/UNITY_RULES zachowane w Docs/Handoff/t01-history; aktualne zasady: bez awatara, bez twarzy roślin/owoców/kropel. SceneAutoFixer.Apply blokuje przed mutacją do odbioru T02. To nie pełne wykonanie T02/T04/T05.
- Editor zastano w Play Mode. Zapisano t01-scene-before.png oraz t01-game-before.png, następnie zatrzymano Play Mode. Nie zapisano runtime do sceny.
- Świeża kompilacja ukończona bez błędów C#. Konsola zawiera osobne problemy usług UnityConnect/AI Assistant (Token Exchange / odświeżanie rozmów), więc nie deklarujemy konsoli wolnej od wszystkich błędów usług. Nie wydano kredytów.
- Dodano test blokady starego auto-fix oraz test ładowania sceny 6/36 na osobnym profilu; wyniki poniżej po wykonaniu. Pełny odbiór wizualny i brak dziewczynki w runtime pozostają T02–T05.
- Nowe wyniki T01: EditMode 1/1 PASS (blokada Apply), PlayMode 1/1 PASS (6 rabat/36 kwiatów, izolowany zapis), recompile completed/failed=false. Zrzut wykazał istniejącą dziewczynkę w historycznej scenie: do usunięcia w T04, nie udajemy wdrożenia. CI oczekuje na PR.

- CI próba 38568880343: Linux Unity przerwany sygnałem Killed/exit 137 przed testami i bez XML. Zmiana ogranicza job workers do 2, wyłącza niezamówione code coverage i grafikę w testach. coverageEnabled=false jest wspieraną opcją GameCI v4 (action.yml); testy nadal obowiązkowe, Android nadal odłożony. Następny run weryfikuje hipotezę, nie deklarujemy PASS przed wynikiem.

- Próba CI 38570130929 wykazała błąd GameCI CLI v0.1.72: Unknown argument noCoverageEnabled mimo udokumentowanego inputu akcji. Wycofano ten input; zachowano -nographics i -job-worker-count 2. Testy nie zostały pominięte.

### 14.10.2026 — Codex 1, T06
- Menu Ogrodek AI > Import assetów (+ alias Import Ember 2D do Inbox). Editor-only importer: pinned source catalog, dry-run, weryfikacja hash oryginału/PNG, import po jednym pliku, zatrzymanie/wznowienie, idempotentne aliasy z zachowaniem GUID/meta. Sprite Single/Bilinear/Uncompressed, brak mipmap i NPOT rescale, jawne metadane pivotu. Nie zapisuje scen ani nie instaluje postaci.
- Tools/prepare_ember_inbox.py odzyskuje konkretne bloby z read-only repo webowego. Wszystkie 16 pinów z raportu dostępne lokalnie, bez fetch/merge/generacji. Pierwsza kontrola REGISTRY: 12103 wpisów, statusy present=12102/missing=1, ścieżki 0 faktycznych braków w przypiętym drzewie; status historyczny nie jest dowodem bieżącego braku.
- Aktualna lista po usunięciu nieprodukcyjnych prób/referencji Haliny: 1644 wiersze, 1141 kandydatów Sprite (1063 różne PNG po hashu) i 503 maski/tinty deferred-T49. To nie 1644 braki gry ani historyczne 700 potwierdzone bez pomiaru. Katalog obejmuje oryginały/eksporty oraz warianty commitów z gałęzi. Golden pozostaje archiwalne.
- PNG zachowuje piksele zdekodowanego oryginału; nie deklarujemy odzyskania informacji utraconej w źródłowym WebP. Licencje do weryfikacji przed wydaniem. Wszystko w Inbox-only, bez podpięcia do gry; dziewczynka/garderoba i 3D/RTS nie są importowane.
- EditMode T01+T06 5/5 PASS: auto-fix blokada, ponowny import GUID/piksele/meta/kompresja, uszkodzony hash, traversal oraz brak źródła. Sprawdzenie stop/wznowienie wykonane na rzeczywistym katalogu. Nowe raporty lokalnie Docs/AssetImport; kopie w Library/T06Sources, Sprite w Assets/ImportedEmber/Inbox. Pełne katalogi i paczka binarna zostaną zabezpieczone osobnym lokalnym snapshotem; mały PR narzędzia obejmuje kod, testy, instrukcję i podsumowanie, nie tysiące plików kandydatów.
- T02 pełne zabezpieczenie transytywne nie jest wykonane; bezpieczny zakres obecnego zlecenia T06 ograniczono do nowego Inbox. Zero zmian zaakceptowanej sceny, katalogu i importerów grafik 6/36/stołu. Nie wydano kredytów.
### T01/T06 — końcowa walidacja 14.10.2026
- PR #1: https://github.com/kacperkretowicz-wq/ember-isles-unity/pull/1 do main. CI 38570874887 na a95db68: XML potwierdza EditMode 1/1 oraz PlayMode 1/1 PASS, zbiorczy ci zielony.
- PR #2: https://github.com/kacperkretowicz-wq/ember-isles-unity/pull/2, baza gałęzi T01 (osobny mały diff; po merge T01 retarget do main). CI 38571804043 na b549fcb: XML potwierdza EditMode 5/5, PlayMode 1/1 PASS, ci zielony. Android pozostał odłożony. Dokumentacyjne domknięcie powoduje jeszcze run CI na nowym HEAD.
- Import zakończony: 1141 pozycji Sprite → 1063 różne PNG, 78 aliasów zawartości. Pełny raport 1644 wiersze: wszystkie mają wynik, maski/tinty 503 deferred-T49, błędy źródeł/konwersji 0. Liczby nie oznaczają produkcyjnego odbioru tych assetów.
- Ponowny pełny import: imported=0, duplicate=1141. Porównano 2126 PNG/meta: added=0, changed=0, removed=0. 1141 zdekodowanych oryginałów i kopii PNG: identyczne piksele/alpha/wymiary, hashe poprawne. Po imporcie ponownie EditMode 5/5 i PlayMode 1/1 PASS.
- Brak zmian śledzonych plików sceny, katalogu danych i dotychczasowego ImportedEmber. SHA256 sceny a8d5597e5ae990a94c66ad2f3083ee182b2f64e3306d1950dd9f9950af8dfc50, Editor Edit Mode/dirty=false. Na końcowym odczycie po wyczyszczeniu historycznych logów: compiling=false, compilationFailed=false, consoleErrors=0. Poprzednie problemy usług Unity pozostają udokumentowane, nie są błędami C#.
- Pełne kandydaty/raporty zachowane w lokalnej gałęzi backup/t06-inbox-local, commit 00189e6660c804e5c875bf0c9c8e01d0804bb798 (bez push). ZIP C:/Users/kretowicz_k/Documents/ember-unity-t01-backup-20261014/t06-inbox-and-sources.zip: 4958 plików, CRC wszystkich poprawne, SHA256 36bf5cba2cf8fc53281a735cc4ee3efd308498995fb2ac4dc6f1e4147c9a7d89. Zawiera Inbox, pełne raporty i cache oryginałów/PNG; można odtworzyć do osobnego folderu, bez nadpisywania żywego projektu. Pozostają w żywym folderze jako zabezpieczone pliki poza małym PR kodu.
- Pakiet GDK sam usuwał śledzone pliki GeneratedAutoGen po Play Mode; przywrócono kopie z HEAD, niczego celowo nie usunięto. Obecny snapshot obejmuje tę samą konfigurację co baza.
- Reguły awatara i twarzy są zaktualizowane; nie deklarujemy ukończenia T02/T04/T05, odbioru wizualnego ani licencji. Bez kredytów, merge, bezpośredniego push main i zmian webowego repo.

### 14.10.2026 19:20 - Grok Bot (koordynator)
- PR #4 (T49-logika, tylko kod, asmdef bez silnika) i PR #6 (STAN) zielone w CI na bazie a91940e; scalone squash do main (9d9d7ce, a263ebd).
- T03: poprzednia sesja Grok Build zakończyła się o 17:45 w trakcie lokalnego testu Unity, bez commita (zmiany w CozyPlayerWork/GardenCareEffects/NativeGarden + GardenActionCommit i T03ActionCommitTests na dysku). Wznowiono 19:15 z poleceniem rebase na main, bez lokalnego Unity; testy weryfikuje CI na PR.
- Codex 1 bezczynny od 16:26 (po T02) - zlecono 19:15 T49-Editor w żywym projekcie (menu konwersji masek, import 503 masek do Inbox/Masks, shader Built-in, dowody wizualne do odbioru właściciela). Logi: %USERPROFILE%\ember-agent-logs (codex1-t49-editor.log, grok-t03-resume.log).
- Box Grok Bota chwilowo nie odpowiadał (Shell timeout); koordynacja przez GitHub i PC BOK-016.

### 14.10.2026 17:20 - Grok Bot (koordynator)
- PR #5 (T02) CI zielone (EditMode 11/11, PlayMode 1/1): scalony squash do main `a91940e`. Brak zmian wizualnych sceny (rendery przed/po identyczne); podpis baseline authored-before.png zostaje na listę tak/nie 19:30.
- PR #4 (T49-logika): konflikt tylko w Docs/STAN_PROJEKTU.md względem main — rozwiązany zwykłym merge z main; push gałęzi, CI do ponownego odczytu. Bez sceny/prefabów.
- PC BOK-016 online: Unity PID 17636, Codex 1 zakończył T02 (~202k tokenów), Grok Build zakończył T49-logikę. Box Shell/Read niedostępne w tej rundzie — praca przez GitHub + PC.
- Zlecenie: Grok Build → T03 (akcje bez zależności od postaci) w worktree ember-grok-t49 po domknięciu PR #4 lub równolegle w nowej gałęzi od main. Codex 1 czeka na zielone CI #4, potem T49-Editor; T04/T05 po T03.
### 14.10.2026 16:25 - Grok Bot (koordynator)
- Review PR #1 i #2: brak usuniętych assetów (zmiany AGENTS/UNITY_RULES mają kopię w Docs/Handoff/t01-history), brak sekretów, zgodne z kartami. PR #1 scalony squash; PR #2 przebazowany na main (był oparty na gałęzi T01), PlayMode raz padł na OOM (exit 137) w GitHub Actions, ponowienie zielone, scalony squash.
- Start: Codex 1 → T02 headless (codex exec) w żywym projekcie, gałąź codex/t02-ochrona-ogrodu. Grok Build → T49 część logiczna (port tint-mask JS→C# + testy EditMode) w worktree C:\Users\kretowicz_k\Documents\ember-grok-t49, gałąź grok/t49-tint-mask-logic. Logi: %USERPROFILE%\ember-agent-logs.

## 15.10.2026 10:30–10:45 — praca bez okien i fokusu na PC właściciela (Grok Bot)

Prośba właściciela: Unity nie może wyskakiwać na główny ekran, a okna (zapis, „modified externally”, zgody) odpowiadamy my.
- **Przyczyny:** agenci wołali `unity command editor_focus` i `unity recompile --focus` (aktywuje okno Unity); `editor_play` i PlayMode `run_tests` w żywym Editorze; git checkout pod otwartą sceną dawał modal „The open scene(s) have been modified externally” (10:02 zablokował Codex 1). Poranne UAC: Codex 2 (`.codex2`) nie miał ukończonego setupu sandboxa „elevated”, więc każde polecenie odpalało `codex-windows-sandbox-setup.exe` (to też przyczyna „zawieszeń” codex2 o 04:10 i 05:15).
- **Zasady (obowiązują):** `%USERPROFILE%\ember-agent-logs\AGENT_RULES_UNITY.txt`, doklejane automatycznie przez `start-codex.ps1` i `start-grok.ps1`; skrót w AGENTS.md (PR #29). Testy, buildy i nagrania tylko `run-unity-batch.ps1` (batchmode, ukryte okno, odmawia uruchomienia na żywym ember-unity). Launchery uruchamiać przez `run-hidden.ps1`.
- **PR #29:** `Assets/Editor/AgentAutomation` (aktywne przy `agent-mode.on` / `EMBER_AGENT_MODE=1`): zapis scen przed Play, Game view „Play Unfocused”, `PrepareForExternalChange()` / `RestoreAfterExternalChange()` wokół operacji git, `AgentDialogs`.
- **Na PC:** watchdog okien `unity-dialog-watchdog.ps1` (Reload tylko przy czystej scenie, Save przy pytaniu o zapis, reszta → `dialog-alert.txt`); HKCU `ForegroundLockTimeout` = 2147483647 (kopia w `backup-1015`); Codex 2 `[windows] sandbox = "unelevated"` (bez UAC, test 10:34). UAC systemu nie ruszany.
- **MCP Unity (decyzja właściciela 10:33):** lokalny serwer `unity mcp --project-path <ember-unity>` (com.unity.pipeline, bez tokenu chmury) zarejestrowany w Codex 1/2 (`unity_editor`) i Grok (`unity-pipeline`). Test na żywym Editorze odpali się sam po zwolnieniu Editora przez Codex 1 (`ember-agent-logs\mcp-test\mcp-test-report.txt`).

## 15.10.2026 — W0: PlanSceneBuilder / RenderCheck (bieżąca implementacja)

- Osobny worktree `/workspace/wt-w0`, gałąź `codex/w0-narzedzia-sceny`; bez GUI/MCP i bez zastosowania planu do produkcyjnej sceny.
- Dodano narzędzia Editor w `Assets/Editor/SceneBuild`, czysty rdzeń projekcji/grafu, JSON z sekcji 17 oraz syntetyczne testy EditMode. Przykład zachowuje blokadę Apply i wymóg kalibracji. Brak zmian chronionych obiektów, importów i pakietów.
- RenderCheck mierzy podparcie/cień/ścieżki, obszary HUD i wycięć oraz różnicę obrazów w siatce; profile telefonów i detekcja cienia są kalibrowalnymi przybliżeniami, nie odbiorem wizualnym urządzeń.
- Walidacja bieżąca: kompilacja narzędzi i testów kompilatorem Unity PASS; 5/5 przypadków NUnit czystej logiki uruchomionych poza Unity PASS (projekcja, T, przecięcie, przykład/bramy, błędne dane). Pełne EditMode NIEZWERYFIKOWANE: początkowo cache UPM read-only; po przekierowaniu cache do `/tmp` batch utknął na pierwszym odświeżaniu assetów i został przerwany, ostatnia próba zakończona kodem 137 przed testami. Brak XML, brak deklaracji PASS testów sceny/tekstur. Log poza repo: `/workspace/wt-w0-unity.log`. Każdy start po `free -g` (>4 GB available) i kontroli `pgrep`; bez jednoczesnych uruchomień przez tego agenta.
- Publikacja W0: wspólne `.git` worktree w sandboxie tylko do odczytu (`index.lock`); commit/push/draft PR z niezależnej kopii `/tmp/w0-publish`. Oryginalny worktree zachowuje pliki zmian i wcześniejszy HEAD.
- Draft PR W0: https://github.com/kacperkretowicz-wq/ember-isles-unity/pull/38 — gałąź wypchnięta, bez scalania; pełne EditMode pozostaje do weryfikacji.

### W0 — poprawka izolacji testu EditMode (15.10.2026)
- Zgłoszony wyjątek tworzenia sceny addytywnej przy niezapisanej scenie startowej: test buildera rozpoczyna i kończy pracę pustą sceną `NewSceneMode.Single`. Kod produkcyjny i asercje pozostają bez zmian. Wynik nowego batchmode zostanie zapisany po zakończeniu.
- Pierwszy nowy batch: 12/13 PASS; usunięcie błędu sceny ujawniło odmowę dodania komponentu `GeneratedPlanRoot` z assembly Editor. Znacznik przeniesiony do runtime assembly z zachowaniem GUID/meta; ponowna walidacja w toku. Historyczny log/XML zachowane jako `/workspace/w0-unity-first.log` i `/workspace/w0-results-first.xml`.
- Nowy wynik 15.10.2026 18:56:59 UTC: Unity 6000.6.5f1 EditMode, filtr `SceneBuild`: **13/13 PASS**, failed=0, skipped=0. XML `/workspace/w0-results.xml`, log `/workspace/w0-unity.log`. Dwie wcześniejsze próby zakończone SIGKILL przed testami; końcowy przebieg z `-job-worker-count 2`. Każdy start: brak innego Unity batchmode, available=7 GiB. Bez GUI, zmian scen produkcyjnych i pakietów.

### W0 — zaakceptowany dług DepthRule po merge main (16.10.2026, PR #38)
- Do `depth-baseline.json` dopisano wyłącznie trzy rekordy `PlanSceneBuilder.cs:64/74/90` (`sortingOrder=-1/-3990/order`); `codeCount` 35→38. Wszystkie wcześniejsze wpisy i metadane zachowano. Kod buildera i wartości renderowania bez zmian.
- Nowa weryfikacja statyczna poza Unity (odpowiednik skanerów i porównania wielozbiorów w Pythonie): nowe wpisy 3→0; 38 wpisów kodu, 319 YAML. Testu EditMode nie uruchomiono, zgodnie ze zleceniem; historyczne 13/13 powyżej nie weryfikuje tej poprawki. Raport i dowody: `/workspace/koordynacja/noc/codex-c-depth38/WYNIK.md`. Bez commita, zmian mapy v3, scen, sprite'ów i prefabów.

### 19.10.2026 — pierwsze CI w moj-ogrodek-nowy: naprawa EditMode (PR #1)
- `ci.yml`: Unity w batchmode bez `-nographics` (okno nadal ukryte). Bez GPU edytor wywracał się (exit -1073741819) na `W1RenderOrderTests.CaptureRestoresActiveRenderTexture` (`Camera.Render`), więc pełne EditMode nie dawało wyników.
- DepthRule, dług zaakceptowany świadomie: do `depth-baseline.json` dopisano wyłącznie 28 rekordów kodu (`codeCount` 38→66; 22 skrypty `Assets/Scripts/Mapa` z main, 4 z PR #1: `MapaOknoInfo`, `MapaUstawienia`, 2× `W2FarmGenerator` = ranga z DepthRule). Wcześniejsze wpisy i metadane bez zmian, jak przy W0.
- DepthRule: skan YAML pomija wyjście generatorów (`GeneratedYaml` w `DepthAudit.cs`): folder `Assets/Scenes/W2/` (każda przebudowa, także w `W2FarmGeneratorTests`, daje nowe `fileID`) i tylko plik `Assets/Scenes/Mapa/MapaOgrodu.unity` (pisze go `Tools/Mapa/unity.py`; order = wiersz podstawy na zdjęciu). To 9522 z 9550 zgłoszeń. Kolejności zapisanej w scenie mapy nie sprawdza CI, tylko narzędzia offline Tools/Mapa. Nowy test `AuditSkipsOnlyGeneratedMapAndW2ScenesNotTheirCode`; opis w `Docs/Tools/DepthRule.md`.
- `PlanJsonEdit.Format`: koniec linii jawny i taki jak w źródle (Newtonsoft brał `Environment.NewLine`, a końcowe `"\n"` było na sztywno, więc na Windows z autocrlf wynik różnił się o 1 znak i `FormatRoundTripKeepsPlanFileBytes` padał). Test bez zmian.
- Uwaga: lokalny pełny EditMode przepisuje `Assets/Scenes/W2/W2Farma.unity/.prefab` i `Generated/Meshes*.asset` (`W2FarmGeneratorTests` → `W2FarmGenerator.Persist`); tych zmian nie commitować.
- Asystent AI (`com.unity.ai.assistant` 2.20.0-pre.2) w batchmode: `RelayService` startował relay przy starcie edytora, a gdy ten nie przeszedł walidacji szyny, ~30 s później logował błąd i ścisły LogAssert oblewał akurat trwający test (w CI 47aded7: `PlanBuildW1Tests.EveryStandingObjectHasAVisibleContactShadow`). `Assets/Editor/AgentAutomation/AssistantRelayBatchmode.cs` w batchmode woła przewidziane przez pakiet `RelayService.SuppressAutoStart()` (refleksja, typ jest internal); w zwykłym edytorze bez zmian.
