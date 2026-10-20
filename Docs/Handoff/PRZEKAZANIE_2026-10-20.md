# Mój Ogródek — przekazanie 20.10.2026: konspekt projektu, co zrobione 19–20.10, co dokończyć

> **Aktualizacja po pracy Codex:** P0 zakończone i zielone CI PR #4; P1 w toku. Najpierw czytaj [najnowsze przekazanie checkpointu](PRZEKAZANIE_CODEX_2026-10-20_P1_W_TOKU.md). Poniżej zachowano wcześniejszy raport, którego lista „niezaczęte” nie opisuje już bieżącego stanu.

Dla następnego agenta (albo człowieka). Czytaj w tej kolejności: ten plik → `PLAN_DOPRACOWANIA_2026-10-20.md`
(lista braków z priorytetami) → `PRZEKAZANIE_2026-10-19_wieczor.md` sekcja 4 (decyzje, które wdrażamy) →
`Docs/STAN_PROJEKTU.md` (dziennik) → `AGENTS.md` i `INSTRUKCJA_DLA_NASTEPNEGO_AGENTA.md` (zasady).

## 1. Konspekt: co to za projekt

- **Gra:** „Mój Ogródek”, przytulna gra ogrodnicza na telefon (Android), Unity **6000.6.5f1**, Built-in RP, UI uGUI.
  Ekran gry to mapa wsi wg zdjęcia (`Assets/Scenes/Mapa/MapaOgrodu.unity`); silnik ogrodu (`NativeGarden`) siedzi
  w chronionej scenie T02 `Assets/Scenes/MojOgrodekSprite.unity`, którą mapa wczytuje addytywnie. `NativeGarden` jest
  jedynym właścicielem monet, zapasów i zapisu; warstwa mapy (`Assets/Scripts/Mapa/*`, `MapaGra`) tylko pokazuje
  i przekazuje akcje.
- **Pętla gry:** sadzenie na rabatkach → podlewanie → zbiór → sprzedaż na straganie (Basia) → monety → zakup
  kolejnych par rabat i nasion; punkty opieki dają stopnie Mądrości (odblokowania, prezenty); Kronika (14 rozdziałów)
  daje cele i nagrody; Pani Halina składa prośby o kwiaty.
- **Właściciel:** Kacper, pisze po polsku, nie chce podejmować drobnych decyzji (19.10: „na wszystko masz zgodę”),
  ocenia wygląd po obrazkach przed/po. Cel na teraz (20.10): **grywalna, logicznie spójna gra z animacjami**.
- **Repo:** `kacperkretowicz-wq/moj-ogrodek-nowy` (`main`). Drugie repo w projekcie (`REA`) to osobne narzędzie
  badawcze, z grą niezwiązane.
- **CI:** tylko self-hosted runner `bok016-ogrodek` na komputerze BOK-016 w biurze. Gdy jest wyłączony, joby czekają
  w kolejce do 24 h. Szkice (draft) PR nie uruchamiają Unity; PlayMode tylko z etykietą `playmode` na PR albo ręcznie.

## 2. Co zrobiono 19.10 (skrót)

- PR #1 (grafika mapy i UI wg R04, dok 5 wejść, strefy dotyku) scalony do `main`.
- PR #2 „Polecany zestaw w grze” (karta zadania A1, karta rabatki B1, wstęgi okien i tło C, komunikaty D1, dymek
  Haliny D2, czcionki, ocieplona paleta) + poprawki z audytów + dopracowanie (cena na dymku „Posadź”, pary rabat po
  kolei, wciśnięte złote przyciski, znaki z atlasu).
- Audyty logiki gry i assetów z symulacją ekonomii: `Docs/Evidence/Zestaw-2026-10-19/` (`audyt-logiki-gry.md`,
  `audyt-assetow.md`, skrypty w `audyt-logiki/`).
- Decyzje (Claude za właściciela) i kolejność wdrożenia: `PRZEKAZANIE_2026-10-19_wieczor.md`, sekcja 4.

## 3. Co zrobiono 20.10

1. **Przegląd i plan:** `PLAN_DOPRACOWANIA_2026-10-20.md` — P0 (logika i grywalność, decyzje już są), P1 (animacje
   i dźwięk: m.in. brak `targetFrameRate` = 30 fps na Androidzie, sadzenie bez animacji, skokowy wzrost, plon nie
   trafia do Spiżarni w doku, awans tylko tekstem, NPC bez czynności, brak Pana Jana, brak muzyki), P2 (treść).
2. **PR #2 scalony do `main`** (squash `b2e6072`, 20.10 06:34) na wyraźną prośbę właściciela („no to scal”), bez
   czekania na zielone CI. Pierwszy w historii przebieg PlayMode na CI (run 39357875554, próba 2) dał 1 PASS
   (`MapaGraTests`) i 1 FAIL (`T01SceneIntegrityTests`: „Protected bed count changed, 6 → 14”). Przyczyna to
   wyciek sceny między testami, nie zmiany z PR #2 — naprawione niżej (pkt 4). W próbie 1 Unity padło przy starcie
   PlayMode (exit −1 po ok. 5 s) — wyglądało na jednorazowe.
3. **P0, grupa 1 — commit `9a53e9b`** „Kronika bez niewykonalnych zadań, bezpieczny zapis i losowy seed”:
   - B1: `GardenStory` zna rodzaje zadań liczone w tej wersji; rozdział z innym zadaniem pokazuje „Kronika: ciąg
     dalszy wkrótce” (dziennik, pasek zadania na mapie), bez wyjątku i bez utraty nagrody. Rozdziały 3–14
     przepisane (JSON `Assets/Data/GardenStorySource.json` i asset `GardenStoryBook.asset` spójne) na zamówienia
     Haliny, bukiety, prezenty, obsługę straganu, sprzedaż, zbiory, obserwacje, rabatki ≤ 16, gatunki ≤ 20; bez
     dekoracji; id rozdziałów i skala nagród bez zmian (stare zapisy działają).
   - B2: nieczytelny zapis (i `.bak`) kopiowany raz do `<plik>.nieczytelny-<unixMs>` przed pierwszym zapisem, zły
     plik nigdy nie trafia do `.bak`, szerszy `catch` w `Awake`, polskie komunikaty; nieznany gatunek na rabacie →
     pusta rabatka stokrotek (migracja), zamiast odrzucać cały zapis.
   - B8: nowy profil dostaje losowy niezerowy seed; walidacja, scenariusz CI i dowody zostają przy 31051987
     (`GardenSaveRepository.ValidationRun`).
   - Testy: nowe EditMode `Assets/Tests/EditMode/KronikaIZapisTests.cs`, kontrole w `MapaScenariusz`
     (`SprawdzKronikeWkrotce`, seed walidacji), poprawione `GardenPersistenceEvidence`, `GardenClockEvidence`.
     Symulacja Kroniki: `Docs/Evidence/Zestaw-2026-10-19/audyt-logiki/kronika.py` (gracz „kolekcjoner” kończy
     14 rozdziałów w ok. 48 h; „samouczek” bez nowych gatunków staje na rozdz. 6 „8 gatunków” — tak ma być).
   - Do potwierdzenia w Unity: odświeżenie karty Kroniki po podmianie książki w scenariuszu; `File.Replace` bez
     `.bak` i kopie `.nieczytelny-*` na Androidzie (`persistentDataPath`); osiągalność bukietów/prezentów z mapy
     (rozdz. 4, 9, 10, 13); tempo zadań `serve 20/40` po zmianie liczenia klientów (grupa 2).
4. **Commit `773e257`** — test PlayMode `MapaGraTests.TearDown` wyładowuje sceny ogrodu i mapy po scenariuszu
   (poprawka z wątku CI PR #2), więc `T01SceneIntegrityTests` znów widzi 6 rabat.
5. **Commit `c3602e0`** — `Tools/KompilacjaOffline/`: sprawdzanie kompilacji C# gry **bez Unity** (runtime + testy
   PlayMode/EditMode). Raz `Tools/KompilacjaOffline/przygotuj.sh`, potem `Tools/KompilacjaOffline/kompiluj.sh`
   → „KOMPILACJA OK”. Po każdej zmianie C# uruchamiać; wychwytuje literówki, złe typy i brakujące metody.
6. Gałąź `claude/project-thread-572om5` wypchnięta; szkic PR do `main` (patrz sekcja 5).

## 4. Co dokończyć (kolejność)

### Etap 1 — reszta P0 (decyzje są, nie pytać właściciela)

Grupy 2–4 nie zostały rozpoczęte (praca przerwana na prośbę właściciela przed pierwszą edycją grupy 2).
Szczegółowe polecenia dla każdej grupy (po angielsku, gotowe dla agentów) są w `P0_workflow_pozostale.js`;
można je wykonać ręcznie po kolei albo uruchomić ten skrypt narzędziem Workflow (popraw `REPO`).

| Grupa | Zakres | Najważniejsze pliki |
|---|---|---|
| 2. Czas, królik, podlewanie, klienci | B11: cofnięcie zegara > 10 min = naprawa zegara (bez nagrody wzrostu); królik z deszczu co 2 h od ostatniego odbioru (nowe pole zapisu, bez siatki UTC/2 h); B10.1: blokada podlewania dojrzałej rośliny wszędzie (dymek, HUD, `Record("water")`), polski komunikat; B11: jeden klient na wizytę straganu, nie na transakcję | `GardenCultivationRules.PlanAdvance`, `GardenCultivationClock`, `NativeGarden` (Water*, ClaimGuest, SellAtStall), `MapaGra` (dymek), `MapaStragan`, `MapaZycie` |
| 3. Płatne miejsca, prezenty, pary | B5: miejsca bez funkcji (tunel/szklarnie, parcela-2, pasieka) jako „Wkrótce” bez „Kup”, ale pary rabat w tych miejscach (np. para-16 w m15) dalej do kupienia; podpowiedź szklarni „w kolejnej wersji”; prezenty za stopień niemożliwe do posadzenia → zamiana na gatunek do posadzenia; B12: para „Rabaty 11–12” od stopnia 7 (scena `MapaOgrodu.unity` ma `para-12 stopien: 10` i miejsce m10 ze stopniem 10 — zmiana spójnie ze źródłem w `Tools/`, a liczba na tabliczce musi się zgadzać) | `MapaMiejsce`, `MapaGra.Kup`, `NativeGarden.SpeciesUnlockHint`, `GardenProgressionRules`, scena + `Tools/SceneLoop/W2/Source/r8/katalog-odblokowan-r8.json` |
| 4. Start, „Posadź”, Halina | B6: nowy profil mapy startuje z szybkimi gatunkami (tulipan, rzodkiewka, bratek, stokrotka; stokrotka-prezent zostaje), róża i lawenda nie na startowych rabatach, na straganie z opisem „dobra na noc” — tylko w ścieżce startu profilu mapy, nie w scenie T02; B7: „Posadź” sadzi najpierw z zapasu (gatunek rabaty, potem kupione nasiona innego dozwolonego gatunku), kupuje dopiero bez zapasu, dymek mówi co posadzi; B4: jedna darmowa wymiana prośby Haliny co 30 min (pole w `neighborOrders`) | `NativeGarden.Awake`/`HarvestSelected`, `MapaGra` (dymek), `MapaStragan`, `GardenNeighborOrders` + symulacja (`symulacja.py` przed/po, notatka `audyt-logiki/P0_2026-10-20.md`) |

Po grupach: trzy niezależne recenzje (poprawność i Unity; logika gry vs decyzje; testy, scenariusz i ekonomia),
naprawa potwierdzonych uwag, `kompiluj.sh` = OK, wpis w `Docs/STAN_PROJEKTU.md`, PR z szkicu na gotowy i etykieta
`playmode` (wtedy CI w biurze puści EditMode + PlayMode). Scalić dopiero przy zielonym CI.

### Etap 2 — animacje i dźwięk (P1 z planu, A1–A6)

60 fps (`Application.targetFrameRate`), animacja sadzenia, płynne przejścia faz wzrostu i „gotowe do zbioru”,
opadanie i odżycie przy suszy, lot plonu do Spiżarni w doku, scena nagrody za awans; dźwięki (decyzja: Kenney CC0
zamiast prawie niemych plant/harvest/unlock), muzyka i tło. Każda animacja z kontrolą w `MapaScenariusz` i bez
przekroczenia bramki draw calls (Ogród ≤ 79, Mapa ≤ 139). Właścicielowi pokazywać podglądy przed/po.

### Etap 3 — A7–A9 i P2, potem pierwszy test na telefonie (T17)

Zakończenie rozdziału Kroniki, czynności NPC z gotowych klipów (`Halina_Water`, `Basia_ArrangeBouquet`,
`Zdzislaw_ObserveButterfly_*`), Pan Jan za ladą; stragan 22 gatunki, jedna Spiżarnia, kontury ikon, ASTC,
powiadomienia o zbiorze.

## 5. Jak pracować w chmurze (sprawdzone 20.10)

- Brak Unity i brak dostępu do `lfs.github.com` (nowe pliki binarne → wyjątek `-filter binary` w `.gitattributes`).
- Kompilacja: `Tools/KompilacjaOffline/` (wyżej). Symulacja ekonomii: `python3` w
  `Docs/Evidence/Zestaw-2026-10-19/audyt-logiki/` (`symulacja.py`, `kamienie.py`, `rentownosc.py`, `kronika.py`).
- `Tools/Mapa/unity.py` w chmurze tylko z `--tylko-ui`; `Tools/Mapa/sprawdz_unity.py` działa offline.
- Testy, które naprawdę lecą na CI: EditMode z `Assets/Tests/EditMode/**` i PlayMode `MapaGraTests` (scenariusz
  `MapaScenariusz`) + `T01SceneIntegrityTests`. Skrypty `*Evidence.cs` nie są uruchamiane przez CI (brak odwołań w `ci.yml` i testach), ale trzymamy je w zgodzie z regułami gry.
- Gałąź robocza: `claude/project-thread-572om5`; szkic PR do `main` z opisem stanu.
