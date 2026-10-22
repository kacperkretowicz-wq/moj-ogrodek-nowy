# Przekazanie 22.10.2026 — postacie pod cieniami (PR #15) i co dalej

Wątek „Postacie pod cieniami obiektów”. Właściciel (seras) 22.10 ok. 14:34 poprosił o zatrzymanie pracy,
zapis stanu i instrukcję dla następnego agenta. Nie chce podejmować decyzji ani zatwierdzać okienek:
„na wszystko masz pozwolenie i nie może się to zaciąć”.

## 1. Zrobione: PR #15

- Gałąź `claude/project-thread-ei3ffx` → baza `claude/project-thread-l2bohk` (PR #14). CI EditMode zielone na
  `b210189`, bez konfliktów. Plan scalania z wątku „Kolejność scalania PR-ów”: #15 → #14 → #13 (merge commit do `main`).
- Przyczyna: segmentacja zdjęcia przypisała obiektom (głównie „drzewom”) płaty cienia i trawy przy ścieżkach.
  Obiekt sortuje się po najniższym wierszu segmentu, więc postać za nim była przykryta pikselami cienia.
- `Tools/Mapa/obiekty.json` → `wyciecia_qa`: 5 płatów do podłoża (drzewo-lisciaste 121, 125, 135, 153, 192)
  i 5 konturów z polem `podstawa` (108, 146, 154, 175, 236). `wyciecia.metadane` podmienia stopę sortowania,
  wywołane w `buduj.py`, `zycie.py`, `zaslony_tras.py`.
- `zycie.SYLWETKA = (17, 43)`: planer tras liczy zasłonę dla postaci 0,42 j. (było 0,26 j.).
- Grafika przebudowana `wszystko.py` na PC (chmura nie może wypchnąć LFS). `zaslony_tras.py`: Halina 4 → 0,
  Basia 5 → 0, Zdzisław 0. `roznica.json` max 0. Testy: `MapaOgroduTests` 748 obiektów, `MapaNpcRuchTests`
  łuk Haliny 8,496880 → 8,447488 (ten sam styk z CI), `test_qa_wyciecia.py` +2. Opis: `Tools/Mapa/README.md`,
  rozdział „Cienie przy trasach NPC (22.10.2026)”.
- W tym commicie poprawka: `Assets/Art/Mapa/mapa_uklad.json` m10 `stopien` 10 → 7. Decyzja P0 („Rabaty 11–12 od
  stopnia 7”, `f9ac58e`) zmieniła `obiekty.json` i scenę, ale nie ten plik. Przy przebudowie trzymałem 10 z repo,
  a poprawne było 7, które zapisał `unity.py`. Teraz scena, `obiekty.json` i `mapa_uklad.json` mają 7.

## 2. Otwarte sprawy po PR #15

1. **Doniczka straganu** (część obiektu `stragan-9`, stopa 504) zasłania Basię ok. 33%, gdy przechodzi tuż przed nią.
   To jeden segment z jedną stopą. Trzeba go rozdzielić na dwa sprite'y z osobnymi stopami (stragan i doniczka).
   Reguła `kontur` zostawia jeden sprite, więc potrzebny jest nowy tryb albo osobny id w segmentacji.
   Sprawdzaj `python Tools/Mapa/zaslony_tras.py`.
2. Tytuł commita `6c8a46b` zaczyna się znakiem BOM (PowerShell na PC). To tylko kosmetyka w historii.
3. Obraz dowodowy `cienie-tras.png` nie jest w repo, bo z chmury nie da się wypchnąć LFS. Kopia leży w plikach
   projektu: `/mnt/project-files/cienie-tras/cienie-tras.png`.

## 3. ~~Przerwane~~ Zrobione 23.10: pierwsze 5 minut gry (prośba właściciela z 22.10, 12:00)

> **23.10.2026:** zrobione na gałęzi `claude/pierwsze-5-minut` (od tej gałęzi): bot według wskazówek w prawdziwym czasie,
> raport `Docs/Analiza/PIERWSZE_5_MINUT_2026-10-23.md`, 5 poprawek samouczka z testami. Zostaje decyzja o krótkim
> gatunku startowym i „rytm dnia” (pkt 4).

> „przeanalizuj pierwsze 5 min gry, czy jest samouczek, na ile i jak go ulepszyć i czy wszystko działa,
> wyłapiesz wtedy co do poprawki i działasz z dalszymi działaniami”

**Nic z tego nie jest zrobione.** Analiza wystartowała dwa razy i za każdym razem stanęła na limicie sesji.
Proponowany zakres (sześć niezależnych kątów, potem weryfikacja każdego podejrzanego błędu):

1. Oś czasu nowego gracza 0:00–5:00. Profil mapy: `GardenPlantingRules.PrepareMapStart` (tulipan, stokrotka,
   tulipan, rzodkiewka, bratek, stokrotka, puste rabaty), 120 monet, stokrotka-prezent 25 s
   (`NativeGarden.cs:288`, `MapaGra.cs:622`). Pokaż każdy dotyk, tekst i nagrodę.
2. Audyt samouczka: `MapaWskazowka.cs` (żółta wskazówka ze strzałką), „Wskazowka Kroniki” (`MapaGra.cs:936`),
   pasek zadania `MapaPasekZadania.cs`, Kronika rozdz. 1–2, pierwsza prośba Haliny, dymki `MapaKomunikat.cs`.
   Sprawdź, czego gra nie uczy (stragan, Spiżarnia, przesuwanie i przybliżanie kamery) i czy da się utknąć.
3. Ekonomia pierwszych 30 min: `Docs/Evidence/Zestaw-2026-10-19/audyt-logiki/symulacja.py` i `kronika.py`.
   Policz pierwszy zbiór, pierwszą sprzedaż, pierwszy awans, martwy czas i możliwy softlock.
4. Szukanie błędów w ścieżkach pierwszej sesji: dotyk rabaty, dymek, Posadź/Podlej/Zbierz, stragan, Spiżarnia,
   Kronika, Halina, `MapaNagroda`, zapis nowego profilu. Każdy podejrzany błąd potwierdź w kodzie przed poprawką.
5. Kadry: najnowsze zrzuty w `Docs/Evidence/` (Zestaw-2026-10-19, Banery-2026-10-19, P0-2026-10-20). Oceń
   czytelność pierwszego ekranu dla graczy 30–65+.
6. Porównanie z Hay Day, Township i FarmVille 3: prowadzone pierwsze akcje i rytm nagród. Gatunek opisuje
   `Docs/Analiza/ANALIZA_GATUNKU_2026-10-20.md`.

Wynik: raport z listą poprawek, poprawki z testami EditMode i kontrolami w `MapaScenariusz`, potem PR.

## 4. Następne w kolejce: „rytm dnia” (ANALIZA_GATUNKU, rozdz. 7, P1)

Kod nie jest ruszony. Rozpoznanie zapisu, zegara i zbioru jest w `Docs/Handoff/LOGIKA_ROZPOZNANIE_2026-10-22.md`
(notatki trzech czytelników kodu z numerami linii). Najważniejsze wnioski:

- **Zapis:** nowe pola dodaje się addytywnie, bez podnoszenia `schema` (5). Wartość domyślna C# znaczy
  „brak”. `Ensure` nie może rzucać wyjątku. Każdy nowy znacznik czasu trafia do bloku naprawy zegara
  w `GardenCultivationClock.Advance`. Testy symulują stary profil przez usunięcie klucza z JSON
  (wzór: `MapaStraganTests.StanStraganuPrzetrwaZapisIStaryProfil`).
- **Poranny prezent raz dziennie, bez serii:** okno kroczące, a nie północ. Prezent jest dostępny, gdy
  `lastMorningGiftAtMs == 0 || now - lastMorningGiftAtMs >= 20 h`, tak jak `GuestAvailable` u królika.
  Przesunięcie przy naprawie zegara działa jak dla `lastGuestAtMs`. Klucz dnia lokalnego lub UTC da się
  oszukać cofnięciem zegara przez północ albo zmianą strefy. „Poranny” niech będzie tylko w tekście.
- **Świeży plon (+1 stopień jakości do 2 h po dojrzeniu):** chwila dojrzenia nie jest nigdzie zapisana.
  Trzeba dodać `GardenPlantState.maturedAtMs`, ustawiane w pętli kroków `Advance`
  (`if (before < 1 && plant.growth >= 1)`), przesuwane przy naprawie zegara i czyszczone w
  `GardenHarvestState.Begin`. Premię nalicza `GardenCultivationRules.RollHarvest` (po stopniu „hardened”),
  a moment zbioru zna `NativeGarden.HarvestSelected`. Uwaga: dojrzała roślina już dziś traci jakość, gdy
  czeka (schnie i zbiera stres, a podlewanie dojrzałej jest zablokowane). To kara, którą trzeba przemyśleć
  razem z premią.
- **Tablica 3 próśb (Halina, Basia, Zdzisław):** do rozpoznania od nowa (`GardenNeighborOrders.cs`, Kronika liczy
  prośby, `MapaScenariusz.SprawdzWymianeHaliny`). Ten czytelnik nie skończył.
- Każda zmiana ekonomii wymaga przebiegu symulacji przed i po (`audyt-logiki/symulacja.py`).

## 5. Instrukcja dla następnego agenta

- **Nie dubluj innych wątków.** „Wygląd i animacje NPC” prowadzi PR #14 (chód, poślizg stóp). „Wykorzystanie
  kredytów Unity AI” generuje dźwięki, muzykę, gesty, ikony i dekoracje na gałęzi `claude/unity-ai-assety` i sam
  je podepnie. „Kolejność scalania PR-ów” scala stos. Pana Jana (A9) i portrety właściciel odpuścił.
- **Gałąź:** pracuj na wierzchu stosu (`claude/project-thread-ei3ffx`, a po scaleniu stosu na `main`)
  w nowej gałęzi z PR do tej bazy.
- **Kompilacja w chmurze:** `bash Tools/KompilacjaOffline/przygotuj.sh` (ok. 5 min), potem
  `bash Tools/KompilacjaOffline/kompiluj.sh`. Punkt odniesienia na `b210189`: 4 stare błędy brakującego
  pakietu 2D Animation (`MapaNpcSkora.cs`, `MapaNpcSzkielet.cs`). Porównuj listę błędów przed i po zmianie.
- **Testy EditMode** (`Assets/Tests/EditMode`) mają asmdef bez referencji, więc do typów gry sięgają przez
  refleksję (pomocnicze `Typ`, `Pole`). Pełne EditMode i PlayMode uruchamia CI na runnerze BOK-016.
  PlayMode tylko z etykietą `playmode` na PR, szkice PR pomijają Unity.
- **LFS:** chmura nie wypchnie `*.png` (blokada `lfs.github.com`). Przebudowę grafiki mapy (`Tools/Mapa/wszystko.py`,
  ok. 10 min) i commit PNG rób na PC przez Remote Control. Na PC działają już inne sesje Unity, więc nie otwieraj
  żywego projektu (CI odmawia, gdy projekt jest otwarty).
- **Pipeline mapy:** `Tools/Mapa/README.md`. Reguły `wyciecia_qa` są zamrożone per id i muszą pasować do pudełka
  obiektu. `Tools/Mapa/praca` to kopia `Library/MapaWork` (`zapisz_prace.py`). Po przebudowie odrzuć szum
  (GUID-y `.cs.meta`, `ui.json`, podglądy UI, `praca/rabaty.json`, polana).
- Odpowiadaj właścicielowi po polsku, krótko. Nie proś o decyzje: wybierz sam i opisz wybór w PR.
