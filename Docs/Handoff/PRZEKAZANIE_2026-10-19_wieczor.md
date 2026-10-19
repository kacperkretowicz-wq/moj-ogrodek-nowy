# Mój Ogródek — przekazanie 19.10.2026 (wieczór): co zrobione, jak jutro zacząć, co dalej

Gałąź: `claude/project-thread-2o3ezr` (PR #2 do `main`). PR #1 (`claude/project-thread-27v3cy`, CI zielone) jest
scalony do `main` 19.10 wieczorem; PR #2 ma resztę pracy z 19.10 i zostanie scalony do `main`, gdy CI na runnerze
w biurze będzie zielone (zgoda właściciela). Właściciel 19.10 o 22:17: „na wszystko masz zgodę, nie chcę podejmować żadnej
decyzji” — dlatego sprawy, które wcześniej czekały na decyzję, mają niżej **decyzję podjętą przez Claude**
z uzasadnieniem. Kolejny agent wdraża je w podanej kolejności i nie pyta o nie ponownie.

## 1. Jak zacząć jutro na innym komputerze

1. Raz na komputerze: `git lfs install`.
2. `git clone https://github.com/kacperkretowicz-wq/moj-ogrodek-nowy.git`, potem w folderze
   `git checkout claude/project-thread-2o3ezr` (jeśli PR #2 jest już scalony, wystarczy `main`).
   Grafiki idą przez LFS (ok. 2 GB). Gdy klon powstał bez LFS: `git lfs pull`.
   Gdy repo jest już na tym komputerze: `git fetch origin` i `git checkout claude/project-thread-2o3ezr`
   (albo `git pull`, jeśli ta gałąź jest już wybrana).
3. Unity **6000.6.5f1** (wersja z `ProjectSettings/ProjectVersion.txt`), otwórz folder projektu (pierwszy import
   ok. 30 min), scena `Assets/Scenes/Mapa/MapaOgrodu.unity`, Play.
4. Testy u siebie: Window > General > Test Runner, zakładki EditMode i PlayMode (PlayMode `MapaGraTests`
   przechodzi cały scenariusz mapy i zapisuje kadry w `Docs/Evidence/Mapa/play/`).
5. CI działa tylko na komputerze BOK-016 w biurze (runner `bok016-ogrodek`). Gdy jest wyłączony, testy po pushu
   czekają w kolejce (do 24 h). PR #2 ma etykietę `playmode`, więc po włączeniu biura poleci pełny EditMode
   i PlayMode.
6. Atlas UI i scena po zmianie `Tools/Mapa/ui.py`: `python Tools/Mapa/ui.py`, potem
   `python Tools/Mapa/unity.py --tylko-ui` i kontrola `python Tools/Mapa/sprawdz_unity.py` (ma dać PASS).

## 2. Co zrobione 19.10 (PR #2)

Podgląd przed/po: `Docs/Evidence/Zestaw-2026-10-19/` (`podglad-ekranu.png`, `podglad-zblizenie.png`,
`dopracowanie-przed-po.png`). Podglądy są złożone z prawdziwych grafik i czcionek gry (w chmurze nie ma Unity);
prawdziwe kadry z gry zrobi scenariusz PlayMode.

**Polecany zestaw w grze** (decyzja właściciela: A1 + B1 + C + D1 i D2, czcionki „Polecana”, cieplej):
karta zadania z rozetą (A1), karta rabatki z pierścieniem wzrostu (B1), nagłówki okien jako wstęgi i jedno ciepłe,
rozmyte tło pod oknem (C), komunikaty z ikoną sprawy i kreską czasu (D1), słowa Pani Haliny w dymku z portretem
(D2), dok pokazuje otwarty ekran, jedna żółta wskazówka ze strzałką, jedna nazwa „Spiżarnia”, czcionki Baloo 2
ExtraBold / Nunito Bold / Playpen Sans (OFL), ocieplona paleta.

**Naprawione z audytów:** etykieta „Sprzedaj plony” stała nad krawędzią ekranu; zwiędłe rośliny 2× za duże;
paczka rzodkiewki z dziurą; nowy profil „czekał 72 h”; mokra ziemia wg reguły gatunku; liczebniki „rabatek”;
dawna postać gracza liczyła trasę w ukrytym świecie; ostrzeżenie Unity o zwalnianiu aktywnej RenderTexture
przy zamykaniu okna.

**Dopracowanie (ostatni commit):**
- dymek nad pustą rabatą pokazuje cenę paczki („Posadź · 18” z monetą), bez monet „Brak monet · 18” na szarym
  tle, przy zamkniętym gatunku „Niedostępne”;
- po kupnie na straganie nasion innego gatunku podpowiedź: nasiona są w Spiżarni, posadzisz je przez „Zmień”;
- dalsze pary rabat na mapie są zamknięte z powodem „Najpierw: Rabaty 9–10” (wcześniej „Kup” odmawiał dopiero
  po dotknięciu);
- złote pigułki (np. „Kup” w panelu miejsca) mają sprite wciśnięty i nieaktywny jak Podlej i Zbierz;
- cień pod postaciami alfa 0,28 (limit biblii stylu);
- złota kropka i znak „Odblokowane” z atlasu UI zamiast rysunku 48 px w kodzie (ostre przy przybliżeniu).

Audyty (pełne raporty, dowody i skrypty symulacji): `Docs/Evidence/Zestaw-2026-10-19/audyt-logiki-gry.md`,
`audyt-assetow.md`, katalogi `audyt-logiki/` (symulacja ekonomii: `python symulacja.py`, `rentownosc.py`,
`kamienie.py`, `cykl.py`) i `audyt-assetow/` (listy znalezisk).

## 3. Stan sprawdzeń

- Offline: `sprawdz_unity.py` PASS (59 sprite'ów atlasu UI, scena spójna), nawiasy i odwołania w C# sprawdzone,
  przegląd zmian przez osobnych recenzentów (kompilacja, zachowanie gry, zasady projektu).
- **Nie uruchomione:** testy Unity (EditMode, PlayMode) — w chmurze nie ma Unity, a runner w biurze był wyłączony.
  Pierwsze, co trzeba zobaczyć jutro: wynik CI na PR #2 albo Test Runner u siebie.
- Ryzyko do obejrzenia w wyniku PlayMode: bramka draw calls (Ogród ≤ 79, ostatnio 72; zestaw dodaje kilka).
  Jeśli przekroczy, najpierw sprawdzić osobne materiały czcionek (Nunito, Playpen) w HUD.

## 4. Decyzje podjęte przez Claude (zamiast właściciela) i kolejność wdrożenia

Kolejność: najpierw rzeczy bezpieczne i mechaniczne, potem ekonomia (ze scenariuszem i symulacją), na końcu
grafika wymagająca odsłuchu lub telefonu. Numery B* i punkty assetów — jak w raportach audytu.

### Krok 1 — bezpieczne poprawki (bez zmian zasad gry)

| Sprawa | Decyzja | Jak |
|---|---|---|
| Kronika staje na rozdz. 3 (B1) | od razu łatka: zadanie, którego gra nie liczy, pokazuje „Kronika: ciąg dalszy wkrótce” | lista obsługiwanych rodzajów w `GardenStory` |
| Utrata zapisu przy błędzie odczytu (B2) | kopia nieczytelnego zapisu przed pierwszym nadpisaniem i komunikat; nieznany gatunek na rabacie → pusta rabata stokrotki (migracja zamiast odrzucenia) | `GardenSaveRepository`, `NativeGarden.Awake` |
| Stały seed RNG (B8) | losowy seed dla nowego profilu, stały tylko w testach | `!LoadedProfile` |
| Zegar cofnięty o mniej niż 7 dni zamraża ogród (B11) | cofnięcie o ponad 10 min traktować jak naprawę zegara | `GardenCultivationRules.PlanAdvance` |
| Królik z deszczu (B11) | „Deszcz” zostaje przełącznikiem gracza; nagroda królika co 2 h od ostatniego odbioru, nie z siatki zegara | `lastGuestAtMs + 2 h` |
| Podlewanie dojrzałej rośliny (B10.1) | blokada po dojrzeniu (`p.growth < 1`); zaktualizować testy T02, które to zakładają | `NativeGarden`, testy |
| Płatne miejsca bez funkcji (B5) | do czasu funkcji oznaczyć „Wkrótce” bez „Kup”; podpowiedź szklarni „w kolejnej wersji”; prezent za stopień zamieniać na gatunek, który da się posadzić | scena mapy (stopień −1), `SpeciesUnlockHint`, prezenty |
| Pasy lasu zmniejszone o 27% (assety 5) | import 4096 zamiast 2048 | `Tools/Mapa/unity.py:963` `size=4096` i `.meta` lasu |
| Halo na tabliczce 13 (assety 7) | erozja alfy 1–2 px w pipeline | `Tools/Mapa` |

### Krok 2 — ekonomia i postęp (każda zmiana z przebiegiem `audyt-logiki/symulacja.py`)

| Sprawa | Decyzja | Uzasadnienie |
|---|---|---|
| Gatunki startowe (B6) | nowy profil mapy: rabaty 3–6 to tulipan, rzodkiewka, bratek, stokrotka; róża i lawenda zostają na straganie z opisem „dobra na noc” | dziś samouczek zamraża 101 ze 120 monet, a róża i lawenda wychodzą na minus; ustawić w starcie profilu mapy, nie w chronionej scenie T02 |
| „Posadź” a kupione nasiona (B7) | „Posadź” najpierw sadzi z zapasu: gatunek rabaty, a gdy go brak — kupione nasiona innego dozwolonego gatunku; dopiero bez zapasu kupuje paczkę; dymek pokazuje, co posadzi | gracz kupuje na straganie po to, żeby to posadzić |
| Halina: wymiana prośby (B4) | jedna darmowa wymiana co 30 min, zapisana w `neighborOrders`; punkty za prośbę bez zmian | darmowa wymiana do skutku daje stopień 22 po 8 h zamiast 14 |
| Luka w parach rabat (B12) | para „Rabaty 11–12” od stopnia 7 zamiast 10 | dziś 3,5 h bez nowych rabat |
| Kronika rozdz. 3+ (B1) | przepisać rozdziały 3+ na rodzaje, które gra już liczy (prośby Haliny, bukiety, obsługa klientów, gatunki do 22, rabaty do 16); „Urządź”/dekoracje dopiero przy T26 | dziś nagroda i cel fabularny przepadają po ok. 62. minucie |
| Obsługa klientów (B11) | liczyć jednego klienta na wizytę, nie na transakcję | zadania „serve” nie do nabicia |

### Krok 3 — grafika, dźwięk, porządek

| Sprawa | Decyzja |
|---|---|
| Dźwięki (3 z 4 prawie nieme) | podmienić plant/harvest/unlock na nagrania CC0 (Kenney Interface/RPG Audio), głośność wyrównana do czwartego dźwięku |
| Stragan 7/30 gatunków | stragan sprzedaje 22 gatunki wersji 1.0; paczki z Inbox (`seed-*`) do atlasu UI (druga strona atlasu, jeśli się nie zmieszczą); 14 gatunków spoza katalogu nie wchodzi w 1.0 |
| Dwa wejścia do Spiżarni | zostaje Spiżarnia w doku; plecak znika z górnego paska, a wskazówka „Sprzedaj plony” prowadzi do Spiżarni w doku |
| Kto stoi za ladą | za ladą Pan Jan (jak w dokumentacji i straganie „Kup u Pana Jana”); Basia zostaje klientką kupującą plony; obecną grafikę babci na straganie wymienić na Pana Jana w stylu gry |
| Kontury ikon HUD | przekolorować ciemne kontury ikon R04 do #5c3d2e w `ui.py`; koło zębate jako narysowany asset zamiast rysunku w kodzie |
| Pamięć na Androidzie | ASTC 6×6 i mipmapy dla faz roślin, motyla i portretów; portret Haliny wycięty do małej tekstury; potem test ostrości na telefonie |
| Zwiędłe rośliny we wczesnej fazie | zostaje obecna poprawka w kodzie (bez zmian `.meta`) |
| Ikony produktów | zostają `original-product-*`; przetworów nie ma w 1.0 |
| Stary świat i awatar | usunąć przy T03/T04 (dziś ok. 6,4 MB pamięci i zakazane assety w buildzie) |
| Higiena repo | `Assets/Scenes/W2` i `Assets/_Recovery` przenieść poza `Assets/` po T03/T04 |

## 5. Zasady, których dalej pilnować

- Scena `Assets/Scenes/MojOgrodekSprite.unity` (T02) jest chroniona: zmiany HUD robi `MapaWyglad` w grze.
- Grafiki UI tylko z wzorców w `Tools/Mapa/ui.py` (atlas), bez cieni, bez rysowania UI w C#.
- Bez masowych zmian skali, pivotów, PPU i parentów.
- Unity tylko w batchmode na CI; nigdy nie ruszać żywego edytora właściciela.
- Po pracy wpis w `Docs/STAN_PROJEKTU.md`. Commitować tylko własne ścieżki.
- Środowisko chmurowe agenta nie ma dostępu do lfs.github.com: nowe pliki binarne, które agent zmienia, dostają
  wyjątek `-filter binary` w `.gitattributes` (tak jest z atlasem UI, trzema czcionkami i podglądami 19.10).
