# Polecany zestaw w grze — co zrobione i co czeka na decyzję (19.10.2026)

Gałąź `claude/project-thread-2o3ezr` (PR #2). Podgląd: `podglad-ekranu.png` (przed / po), `podglad-zblizenie.png` (góra i dół ekranu w pełnej rozdzielczości).
Podgląd jest złożony z prawdziwych grafik i czcionek gry na kadrze 01-start, bo w chmurze nie ma Unity. Prawdziwe kadry z gry (17-komunikat-halina, 17b-spizarnia-wstega) zrobi scenariusz PlayMode na runnerze CI.

## Co jest w grze

- **A1 — pasek zadania:** karta z rozetą w kolorze sprawy, linijka „KRONIKA · ROZDZIAŁ n”, treść zadania, pasek postępu z liczbą i nagroda w monetach. Rozeta dalej otwiera Kronikę.
- **B1 — karta rabatki:** miniatura gatunku w pierścieniu, nazwa, stan („Pusta rabatka”, „Rośnie” itd.), wilgotność z zaznaczonym dobrym zakresem i cena nasion. „Zmień” bez zmian.
- **C — okna:** nagłówki jako wstęgi z ikoną sprawy (Spiżarnia, Kronika, Urządź, Ustawienia), a pod każdym oknem ten sam ciepło przyciemniony, lekko rozmyty ogród.
- **D1 — komunikaty:** ikona sprawy w kółku i cienka kreska czasu do zniknięcia.
- **D2 — Pani Halina:** jej słowa w dymku z portretem, imieniem na tabliczce i pismem Playpen Sans.
- **Dok** pokazuje, który ekran jest otwarty (jasny kafel i kreska pod wejściem).
- **Jedna żółta wskazówka** ze strzałką do celu, nie wygląda jak przycisk.
- **Jedna nazwa „Spiżarnia”** w doku, nagłówku i podpowiedziach. Rzadki komunikat „Koszyk tego gatunku jest pełny” zostaje, bo dzieli go chroniona scena T02.
- **Kolory** lekko ocieplone w stronę sprzedawcy ze straganu: krem, ciepłe drewno, szałwia, róż i koral. **Czcionki** z zestawu „Polecana”: Baloo 2 ExtraBold, Nunito Bold i Playpen Sans.

## Naprawione przy okazji (z audytów)

- Etykieta „Sprzedaj plony” stała nad górną krawędzią ekranu, więc gracz jej nie widział (zrzut 06b). Teraz stoi pod plecakiem ze strzałką w górę. Zasłania przy tym na chwilę „Deszcz”, ale dotyk przechodzi przez nią.
- Zwiędłe rośliny rysowały się około 2× za duże i wyglądały na wyrośnięte.
- Paczka rzodkiewki miała dziurę i inny styl. Teraz jest oryginał z Inbox.
- Nowa gra na mapie zaczynała od „Ogród spokojnie na Ciebie czekał” i nadrabiała 72 wymyślone godziny.
- Ziemia pokazuje „mokrą” według reguły gatunku, tak samo jak dymek „Odsącz”.
- Liczebniki są poprawne: 1 rabatka, 2–4 rabatki, 5 rabatek.
- Dawna postać gracza (dziewczynka) nie liczy już trasy w ukrytym świecie.

## Sprawy z audytów (szczegóły w `audyt-logiki-gry.md` i `audyt-assetow.md`)

Właściciel przekazał te decyzje Claude 19.10 wieczorem. Ostateczne decyzje i kolejność wdrożenia: `Docs/Handoff/PRZEKAZANIE_2026-10-19_wieczor.md` (sekcja 4). Tabela niżej to stan z chwili audytu. Punkty „Nasiona ze straganu” (podpowiedź i cena na dymku) i pary rabat po kolei są już częściowo zrobione w dopracowaniu (`dopracowanie-przed-po.png`).

| Sprawa | Co się dzieje | Moja rekomendacja |
|---|---|---|
| Dźwięki | 3 z 4 dźwięków są prawie nieme | podmienić na nagrania CC0 po odsłuchu |
| Kronika | staje na zawsze na 3. rozdziale (około 62. minuty) | odblokować dekoracje albo zmienić zadanie rozdziału 3 |
| Zapis | nieudany odczyt zapisu daje nową grę i nadpisuje oba pliki | kopia zapasowa przed nadpisaniem |
| Halina | darmowa wymiana prośby to farma Mądrości | wymiana raz dziennie albo bez punktów |
| Płatne miejsca | nic nie dają | ukryć do czasu ich funkcji |
| Stragan | sprzedaje 7 z 30 gatunków | dodać paczki z Inbox (większy atlas) |
| Gatunki startowe | samouczek zamraża 101 ze 120 monet w wolnych roślinach | tańsze i szybsze gatunki na start |
| Nasiona ze straganu | dymek „Posadź” kupuje gatunek rabaty, nie te kupione | najpierw sadzić z zapasu |
| Dwa wejścia do Spiżarni | plecak w pasku i Spiżarnia w doku | zostawić jedno (dok) |
| Kto stoi za ladą | grafika, dokumenty i gra mówią co innego (Pan Jan, Basia, babcia) | ustalić jedną postać |
| Podlewanie dojrzałej rośliny | można ją przelać i dostać punkt | blokada po dojrzeniu (zmienia testy T02, czeka na Twoje słowo) |
| Tekstury roślin | bez kompresji i mipmap na Androidzie | ASTC i mipmapy, potem test na telefonie |
