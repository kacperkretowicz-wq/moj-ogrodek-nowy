# Pierwsze 5 minut gry — analiza i poprawki (23.10.2026)

Prośba właściciela z 22.10: „przeanalizuj pierwsze 5 min gry, czy jest samouczek, na ile i jak go ulepszyć i czy
wszystko działa”. Gałąź `claude/pierwsze-5-minut` (od `claude/project-thread-ei3ffx`, PR #15).

## Metoda: bot według wskazówek, w prawdziwym czasie

`MapaPierwszeMinuty` (tylko Edytor i build deweloperski) gra na świeżym, izolowanym profilu mapy tak jak nowy gracz,
który robi wyłącznie to, co pokazuje samouczek: strzałkę Kroniki nad rabatą, żółtą etykietę nad przyciskiem,
pulsujący przycisk straganu i okno nagrody. Czas reakcji wynosi 1,5 s, a między dotykami 0,45 s. Wzrost roślin liczy
zegar gry, więc przebieg trwa naprawdę 5 minut. Gdy nic nie jest wskazane, bot po 4 s robi to, co widać na rabatach
(Zbierz, Odsącz, Podlej), a po 10 s sadzi z ciekawości. Otwarty panel bez wskazówki zamyka i zapisuje to jako
problem. Wynik to oś czasu, kadry i podsumowanie.

    Unity -batchmode -runTests -testPlatform PlayMode -testFilter MapaPierwszeMinutyTests.PierwszeMinutyWedlugWskazowek \
          -pierwszeMinutyDir Logs/pierwsze-minuty -pierwszeMinutyCzas 300

Dowody: `Docs/Evidence/PierwszeMinuty-2026-10-23/` (`przed-*` i `po-*`: oś czasu i podsumowanie, `przed-po.jpg`).

## Wynik: przed i po

| | przed | po |
|---|---|---|
| pierwsze sadzenie (stokrotka-prezent) | 3 s | 3 s |
| pierwszy zbiór | 41 s | 40 s |
| pierwsza sprzedaż Basi | 48 s | 47 s |
| Rabaty 7–8 kupione | **nie w 5 min** | 54 s |
| rozdział 1 Kroniki odebrany | **nie w 5 min** (drugi zbiór najwcześniej po 12 min) | 61 s |
| czekanie bez wskazówki i bez akcji na rabatach | 254 s (85%), najdłużej 208 s | 207 s (69%), najdłużej 155 s |
| panel otwarty bez wskazówki | stragan od 48 s do końca | brak |

Do pierwszej sprzedaży samouczek działał dobrze: strzałka nad prezentową stokrotką już w 1. sekundzie, potem trzy
sadzenia, podlewanie, zbiór, Koszyk, „Na stragan” i „Sprzedaj”. Kroki są krótkie, a etykiety mówią, co się stanie.

## Znalezione problemy i poprawki

1. **Stragan po pierwszej sprzedaży milczał.** Okno „Spiżarnia jest pusta” zostawało otwarte, a komunikat kazał
   „dotknąć tabliczki ze strzałką”, której pod straganem nie widać. Wskazania liczyły się tylko przy zamkniętych
   panelach, więc gracz bez pomysłu na × utykał. Teraz, gdy w Spiżarni nic nie zostało, a w ogrodzie czeka
   następny krok (Rabaty 7–8 albo rabata Kroniki), pulsuje × straganu („stragan-zamknij”). Po bezczynności pojawia
   się komunikat „Plony sprzedane — dotknij ×…”. Kontrola w `MapaScenariusz` (po sprzedaży).
2. **„Podlej 4 razy” bez wskazówki.** Rozdział 1 wskazuje 3 sadzenia i 3 podlania. Czwarte podlanie wymaga nowej
   rośliny, a wskazanie szukało tylko rabat do podlania, więc milczało do dojrzenia stokrotki (19–38 s). Teraz,
   gdy żadne zadanie nie ma rabaty, podlewanie prowadzi przez sadzenie: nowa roślina ma wilgotność 20, poniżej progu
   każdego gatunku. Zbiór też, gdy rośnie mniej roślin, niż brakuje zbiorów (`MapaGra.CelKroniki`).
3. **Rozdział 1 trwał ~12 minut.** Chce 2 zbiorów, a prezentem była tylko pierwsza stokrotka (25 s). Drugi plon to
   rzodkiewka po 12 min albo stokrotka po 15 min. Na starcie mapy są dwie stokrotki (rabaty 1 i 5), więc **obie są
   prezentem, póki nie było zbioru** (`GardenPlantingRules.TutorialGiftCount = 2`, pole `tutorialGifts` dodane
   addytywnie, bez zmiany `schema`; stary zapis z flagą `tutorialGift` liczy się jako jeden prezent).
   Symulacja `Docs/Analiza/pierwsze_minuty_prezent.py` (port silnika, seed 31051987, gracz co 20 s):
   - strategia „samouczek”: rozdział 1 w 0,7 min zamiast 12,3 min; rozdział 2 bez zmian (27 min); po 4 h
     1396 zamiast 1376 monet (+1,4%), stopień 10 w 185 zamiast 199 min;
   - strategia „sprytny” (gracz zmienia gatunki): bez różnic.
   Test EditMode `StartINasionaTests.DwiePierwszeStokrotkiPrzedZbioremSaPrezentemSamouczka`.
4. **Nic nie prowadziło do nagrody rozdziału.** Pasek zadania mówił „Odbierz nagrodę”, ale bez strzałki, a nagrodę
   odbiera się w Kronice. Teraz etykieta „Odbierz nagrodę” prowadzi do rozety Kroniki, w Kronice wskazanie stoi na
   przycisku „Odbierz nagrodę” (bez etykiety, bo przycisk mówi to samo, a etykieta zasłaniała linię nagrody), a po
   odbiorze, gdy w ogrodzie czeka następny krok, etykieta prowadzi do „Do ogrodu”.
5. **Czekanie bez słowa.** Gdy nic nie jest wskazane, bo rośliny rosną, po 20 s bez dotyku pojawia się komunikat
   „Rośliny rosną. Najbliższy zbiór: Rzodkiewka za ok. 10 min.”, a jeśli jest pusta rabatka, na którą stać:
   „Na pustej rabatce możesz posadzić kolejną roślinę” (`MapaGra.NajblizszyZbior`).

Odbiór w CI: `MapaPierwszeMinutyTests.PierwszaMinutaBezPrzerwyWeWskazowkach` (PlayMode, 75 s prawdziwego czasu). Bot
na świeżym profilu musi w pierwszej minucie sprzedać plon, odebrać rozdział 1 i kupić Rabaty 7–8, bez panelu otwartego
bez wskazówki i z czekaniem przed pierwszą sprzedażą najwyżej 15 s.

## Czego samouczek nie uczy (świadomie poza pierwszymi 5 minutami)

Bot nie potrzebował przybliżania i przesuwania kamery, „Zmień” (gatunek rabaty), „Deszcz”, „Okolicy” (prośby
Haliny), „Urządź” ani Zielnika. W pierwszych minutach to dobrze, bo gracz nie dostaje wszystkiego naraz. Prośba Haliny
i królik w deszczu wchodzą w rozdziale 3 Kroniki. Zakładki „Kup” na straganie (nasiona) nic nie wskazuje. Przy 120
monetach na starcie i darmowej stokrotce nie jest to potrzebne w pierwszej godzinie.

## Zostaje: tempo po pierwszej minucie (decyzja właściciela)

Po ok. 70 s pierwsza pętla jest zamknięta: posadzone, sprzedane, kupione, rozdział odebrany. Do najbliższego plonu
zostaje wtedy ok. 10 minut (rzodkiewka 12 min, stokrotka 15 min, tulipan 30 min). Bot zasadził jeszcze pozostałe
rabaty i podlał je, a potem przez 155 s z 300 nie miał nic do zrobienia. Teraz przynajmniej wie, na co czeka.
Gatunek przypisuje podobny start Hay Day: pszenica 2 min, kukurydza 5 min (`ANALIZA_GATUNKU_2026-10-20.md`, tabela
zegarów). Najkrótsza uprawa po prezencie trwa u nas 12 min.

- **Tak/nie:** krótki gatunek startowy (2–5 min) na pierwszą godzinę, np. rzodkiewka szybsza albo nowy „rzeżucha
  2 min”? To zmiana ekonomii: wymaga symulacji przed i po (skill `ogrodek-ekonomia`) i aktualizacji kontroli zgodności
  z JS. Nie wdrożone bez decyzji.
- „Rytm dnia” (prezent poranny, świeży plon, tablica 3 próśb) z `PRZEKAZANIE_2026-10-22_CIENIE_I_DALEJ.md` daje powód
  powrotu po przerwie. To następny krok tego wątku.
