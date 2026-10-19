# Mój Ogródek — co zrobione 19.10.2026 i co dalej (rekomendacje)

Gałąź `claude/project-thread-27v3cy` (PR #1 do `main`, CI na runnerze `bok016-ogrodek` w biurze).
Pełny raport techniczny: [`RAPORT_GRAFIKA_2026-10-19.md`](RAPORT_GRAFIKA_2026-10-19.md).

## Jak zacząć na innym komputerze

1. `git lfs install` (raz na komputerze), potem
   `git clone https://github.com/kacperkretowicz-wq/moj-ogrodek-nowy.git` i `git checkout claude/project-thread-27v3cy`
   (grafiki w LFS, ok. 2 GB; jeśli klon powstał bez LFS, pomoże `git lfs pull`).
2. Unity 6000.6.5f1, otwórz folder projektu (pierwszy import ok. 30 min), scena `Assets/Scenes/Mapa/MapaOgrodu.unity`.
3. Pipeline mapy (tylko przy zmianach grafiki): Python 3.12 + `pip install -r Tools/Mapa/requirements.txt`,
   potem `python Tools/Mapa/wszystko.py`. Szczegóły: `INSTRUKCJA_DLA_NASTEPNEGO_AGENTA.md` (sekcja 2a).
4. Propozycje banerów obejrzysz bez Unity: obrazki w `Docs/Evidence/Banery-2026-10-19/wizualizacje/`, strony HTML
   w `Docs/Evidence/Banery-2026-10-19/prototyp-html/proto/` (dwuklik w przeglądarce).
5. CI (wymagany status `ci`) działa tylko na komputerze BOK-016 w biurze. Gdy jest wyłączony, testy po pushu czekają
   w kolejce, aż się włączy (najwyżej 24 godziny, potem trzeba je uruchomić ponownie), a PR-a nie da się scalić.
   U siebie testy puścisz ręcznie w Unity: Window > General > Test Runner (EditMode i PlayMode).

## Co zrobione (skrót)

- Mapa: pas khaki przy drzewie 074 i „duchy” konturu przy 086/050/052 mocno zmniejszone (podłoże domalowane, kontur
  jedzie z drzewem); obraz w spoczynku bez zmian.
- HUD: pasek w kolejności R04, koło zębate z okienkiem Dźwięk/Wibracje, dok 5 wejść (Ogród, Sklep = stragan,
  Spiżarnia = Koszyk, Urządź = okienko „wkrótce” → rozbudowa, Okolica), skrót Kroniki, paczki nasion bez ramki,
  Koszyk bez nachodzących etykiet, strefy dotyku ≥ 48 dp na każdym ekranie, płynne liczniki, sprężyste przyciski.
- CI: runner przepięty na to repo, Unity bez `-nographics`, poprawione 2 stare testy, relay Asystenta AI wyłączony
  w batchmode — pełny EditMode zielony.

Zrzuty przed/po: `Docs/Evidence/Banery-2026-10-19/przed-po/` (ekran główny, Koszyk, stragan, Ustawienia, nowe
wejścia doku, mały telefon, drzewa 074/086 w ruchu).

## Propozycje banerów i okien (do wyboru właściciela)

W grze jeszcze nic się nie zmieniło. Polecany zestaw: **A1 + B1 + C + D1 i D2, czcionki „Polecana”**.

### Wizualizacje z wątku

Obrazki: `Docs/Evidence/Banery-2026-10-19/wizualizacje/`. Źródła HTML: `prototyp-html/` (README w środku). Ta sama
propozycja do przybliżania jest na tablicy projektu „Banery i okna Ogródka”:
https://claude.ai/artifact/Mh2YoVeuNooXgkor67xcNV (otwiera się po zalogowaniu na koncie właściciela).

| Plik | Co pokazuje |
|---|---|
| `1-ogrod-teraz-i-propozycja.png` | ekran ogrodu: teraz i propozycja (A1, D1, B1, przyciski akcji, dok z zaznaczonym Ogrodem) |
| `2-okna-teraz-i-propozycja.png` | okna Kronika, Spiżarnia, Urządź i prośba Haliny: teraz i propozycja (C) |
| `3-paski-warianty.png` | warianty A1–A3, B1–B2, D1–D2 i drobiazgi: przycisk pogody, wskazówka samouczka, przyciski akcji |
| `4-kolory-czcionki-zasady.png` | kolory spraw, trzy zestawy czcionek, sześć zasad i źródła pomysłów (wzorzec przy wdrażaniu) |

Warianty:

- **A, pasek zadania Kroniki.** A1 karta z medalem Kroniki: medal otwiera Kronikę, tytuł do lewej, sloty wypełniają
  się ikoną zadania. A2 wstęga jak w R01: najozdobniejsza, zajmuje więcej miejsca u góry. A3 kolorowa pigułka:
  najoszczędniejsza, ale ginie informacja, że to Kronika.
- **B, karta wybranej rabatki.** B1: paczka nasion, etykieta stanu na krawędzi (pusta, rośnie, sucho, do zbioru),
  pierścień wzrostu wokół paczki i pasek wilgotności z zakresem „w sam raz”. B2: wersja zwarta w jednym rzędzie
  z okrągłym wskaźnikiem wody.
- **C, okna.** Wstęga w kolorze sprawy z ikoną, pod oknem przyciemniony i lekko rozmyty ogród, zamknięcie zawsze
  koralowym X w prawym górnym rogu.
- **D, komunikaty.** D1: komunikat ogrodu z ikoną w kolorze sprawy i kreską czasu do zniknięcia. D2: dymek postaci
  z portretem i imieniem na tabliczce (Pani Halina).
- **Czcionki.** „Obecna”: wszystko Baloo 2 Bold. „Polecana”: tytuły i liczby Baloo 2 ExtraBold, opisy Nunito, słowa
  Haliny Playpen Sans. „Bajkowa”: tytuły Sour Gummy, opisy Nunito, Halina Playpen Sans. Fredoka i Lilita One odpadły,
  bo nie mają ą, ę, ś, ź, ż.

### Kolory: jeden kolor na jedną sprawę

Ten sam kolor w pasku, w oknie i na przycisku.

| Sprawa | Kolor | Przykłady |
|---|---|---|
| ogród | zieleń `#74b04a` | Posadź, wzrost, komunikaty ogrodu, Ogród w doku |
| woda | błękit `#4ea6dd` | Podlej, wilgotność, deszcz |
| plony | miód `#f0a83a` | Zbierz, Spiżarnia, nagrody, monety |
| sklep | koral `#ec7b5d` | stragan, sprzedaż Basi |
| Kronika i sąsiedzi | lawenda `#9883d5` | rozdziały, prośby, Ułóż bukiet |
| Urządź | mięta `#45b3a1` | dekoracje, rozbudowa |

Wspólne: kontur `#5c3d2e`, tekst `#4a3123`, papier `#fff8e9`, jednolita dolna krawędź `#d9bc8f` zamiast rozmytego
cienia. Jasne i ciemne odcienie każdego koloru są w `prototyp-html/proto/ui.css`.

### Makiety na grafikach z repo

`Docs/Evidence/Banery-2026-10-19/makiety/` (skrypt `banery.py` je odtwarza): te same pomysły na prawdziwych kadrach
gry, zrobione z rozet, wstęg i dymka z `Assets/ImportedEmber/Inbox/UI`. Uwaga na nazwy: tu „D1” to dymek postaci,
czyli D2 z wizualizacji. Kolory są tu podzielone inaczej (sprzedaż złota, Koszyk brzoskwiniowy); przy wdrożeniu
obowiązuje tabela wyżej.

| Plik | Co pokazuje |
|---|---|
| `E-teraz-vs-propozycja.png` | cały ekran: teraz vs nowy pasek zadania, dymek komunikatu i karta rabatki |
| `E-calosc-wariant-A1-B1-D1.png` | cały ekran z kartą zadania (rozeta), dymkiem Haliny i kartą rabatki |
| `A-pasek-zadania.png` | A1 karta zadania (rozeta w kolorze rodzaju, rozdział, pasek postępu, nagroda), A2 wstęga z kropkami, A3 kolorowa pigułka |
| `B-karta-rabatki.png` | B1 karta z miniaturą rośliny i „chipami” stanu, B2 wersja kompaktowa |
| `C-naglowki-okien.png` | nagłówki okien jako wstęga z liśćmi (jak R01), kolor wg okna |
| `D-dymek-komunikatu.png` | komunikat w dymku z portretem mówiącej postaci |

## Rekomendacje — kolejność

1. **Wybrać warianty banerów i okien** (polecam A1 + B1 + C + D1 i D2, czcionki „Polecana”) i wdrożyć: elementy do
   atlasu UI (`Tools/Mapa/ui.py`), układ w `MapaWyglad` (scena T02 bez zmian), kolor zadania z typu celu Kroniki;
   kontrole w scenariuszu PlayMode i `compare-*.png`. Przy okazji poprawki z przeglądu zrzutów przed/po:
   - dok pokazuje, który ekran jest otwarty (jak „Ogród” w `wizualizacje/1-ogrod-teraz-i-propozycja.png`);
   - jedna żółta wskazówka samouczka ze strzałką do celu; dziś „Sprzedaj Basi” wygląda jak przycisk i wystaje z okna;
   - jedno przyciemnienie za każdym oknem i jedna nazwa: „Spiżarnia” w doku i w nagłówku (dziś okno to „Koszyk ogrodu”);
   - wyłączone przełączniki Dźwięk i Wibracje nie mogą wyglądać jak szare, nieaktywne przyciski.
2. **Scalić PR #1 do `main`** po przejrzeniu zrzutów, gdy CI jest zielone (runner w biurze musi być włączony).
3. **Telefon (T17), na razie odłożony decyzją właściciela z 17.10:** build Android i sprawdzenie na HUAWEI P30 Pro —
   FPS, ostrość (ASTC), czytelność, dotyk, haptyka, dźwięk. Nic z dzisiejszych zmian nie było sprawdzane na urządzeniu.
4. **Urządź (T26):** prawdziwy tryb dekoracji (szuflada nad dokiem, podgląd, kolizje, zatwierdź/cofnij) zamiast okienka.
5. **Mapa — dokończenie konturów:** cienka kreska przy 051/053 (pozycja „prawo”) leży w pikselach sąsiedniego krzaka;
   przenieść ciemny AA do drzewa i domalować sąsiada tam, gdzie drzewo go przykrywa w spoczynku.
6. **Czcionki do tekstu:** w grze jest tylko `Assets/Fonts/Baloo2-Bold.ttf`. Dla zestawu „Polecana” dodać Baloo 2
   ExtraBold, Nunito (opisy; zamiennik: Atkinson Hyperlegible) i Playpen Sans (słowa Haliny), każdą z plikiem licencji
   OFL jak `OFL-Baloo2.txt`, i sprawdzić polskie znaki oraz czytelność drobnych napisów na małym ekranie.
7. **Dług techniczny:** baseline `DepthRule` obejmuje teraz mapę (świadoma akceptacja) — docelowo porządek rysowania
   przez `DepthRule.Order`; pakiet `com.unity.ai.assistant` jest w wersji „pre” — rozważyć usunięcie z gry, jeśli
   nie jest potrzebny w projekcie.
8. **Treść gry:** decyzje z raportu 18.10 nadal otwarte — Kronika od rozdziału 3, płatne miejsca bez funkcji
   (m05, m08, m09, m12, szklarnia-3), potem T15 (bezpieczeństwo zapisu).

Podpisano: Claude (agent AI), 19.10.2026, na zlecenie właściciela gry.
