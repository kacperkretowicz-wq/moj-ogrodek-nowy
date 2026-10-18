# UI wg R04/R07 — stragan „Kup/Sprzedaj” i wygląd HUD (18.10.2026, wieczór)

Gałąź `claude/mapa-wg-zdjecia` (po T14 `b777ec5`), Unity 6000.6.6f1 batchmode na worktree, bez telefonu,
Edytora właściciela, pakietów i kredytów. Wyostrzenie wzorców: lokalny Real-ESRGAN x4plus-anime
(`narzedzia/realesrgan`, jak zdjęcie mapy).

## Decyzja właściciela (18.10) i co zrobiono

Stragan v1 (scena z oryginałów A03 rysowana w kodzie, cienie) odrzucony: „zupełnie odbiega”, „cienie okropne”.
Nowy kierunek: stragan jak **R04 panel 4** (sprzedawca w okienku — Pan Jan z R07), zakładki **Kup** (nasiona)
i **Sprzedaj** (plony dla Basi), wszystkie ikony i tła z wzorców, bez cieni.

- **Zestaw UI z wzorców** (`Tools/Mapa/ui.py` → jeden atlas `Assets/Art/Mapa/UI/ui_atlas.png` 2048×1024,
  27 sprite'ów, 9-slice w `Assets/Art/Mapa/ui.json`): z R04 stragan, karta i kafel (z wariantem wybranym),
  arkusz, koralowe X, kapsuły paska (gwiazda, moneta, kropla, okrągła), ikony doku; z R07 zielony przycisk
  „Odbierz wszystko” (napis usunięty; warianty niebieski/złoty w odcieniu obręczy kropli/monety R04,
  wciśnięty, nieaktywny), zakładki „Rośliny/Zwierzęta” bez napisów i linia pod nimi; z Inbox notatnik Kroniki.
- **Bez cieni wzorca:** maska kształtu bierze tylko obrys i wnętrze — odpada szaroniebieski cień pod
  kapsułami, beżowy cień pod przyciskiem R07 i jasna otoczka kart. Napisy, cyfry i zegar wymazane, wnętrza
  z wygładzonego pionowego profilu koloru wzorca (bez konturów liter).
- **Stragan** (`MapaStragan.cs`): obraz straganu u góry, kremowy arkusz, zakładki R07 z linią (aktywna
  otwarta od dołu), karty R04 z paskiem ceny (moneta + liczba; „gratis” dla stokrotki), siatka 3 kolumn od
  lewej, zielona pigułka z białym napisem z obwódką („Kup · 4”, „Sprzedaj · 64”), kafle −/+/Wszystkie, X.
  „Kup”: `NativeGarden.BuySeedsForSpecies` (monety i zapis w NativeGarden), „Sprzedaj”: T14 bez zmian.
- **HUD na mapie** (`MapaWyglad.cs`, w czasie gry, scena T02 bez zmian): kapsuły paska, plecak, dok z ikonami
  R04, Podlej (niebieska) / Posadź-Zbierz (zielona) z białym napisem, kafel R04 dla Deszcz/Mapa/Zmień/etykiety
  Kroniki, arkusze Kroniki/Koszyka/Sklepu/Haliny i panel miejsca z arkuszem R04 i X. Karty i wiersze list
  przewijanych zostają przy panelach gry (ich układ rozpoznaje ikonę po sprite).
- **Jeden atlas zamiast 25 tekstur:** pierwszy przebieg z osobnymi PNG przekroczył budżet scenariusza
  (draw calls Ogród 83 > 79,35, Mapa 143 > 139,15); po atlasie Ogród 67–72, Mapa 129–130.
- **Obramowania** (`MapaSkalaObramowania.cs`): pigułki skalują obramowanie do wysokości (limit 180 px),
  kafle/arkusze/karty mają stałe narożniki wzorca — wcześniej wysokie kafle Sklepu dostawały grube, rozmyte ramy.

## Runda 2 (18.10.2026, noc): ikony i jakość „jak gra profesjonalna”

Przegląd wszystkich kadrów PlayMode 1:1 i poprawki:

- **Ikony z wzorców:** konewka, łopatka, torebka nasion i worek z paska narzędzi **R04 panel 3**, domek
  „Mój Ogród” z **R07 panel 2** (wycięte po wnętrzu ciemnego obrysu, z prześwitami uchwytu konewki i rączki
  łopatki). Podlej ma konewkę; przycisk „Zbierz/Posadź” zmienia ikonę z napisem (łopatka / torebka nasion);
  dok „Ogród” ma domek; konewka zastępuje też `waterIcon` gry (dymek nad rabatą, reakcja „Podlane”).
- **Stan przycisków** (`MapaStanPrzycisku`): wyłączona pigułka ma szarą pigułkę i stonowany napis bez obwódki
  (wcześniej biały napis z zieloną obwódką na szarym tle udawał aktywny).
- **Napisy, które znikały:** 121 niskich pól jednowierszowych (Baloo 2 ma wysoką linię, a Unity przy
  `Truncate` nie rysuje wiersza, który się nie mieści) — m.in. nazwa gatunku w wierszach Koszyka. Ukryta
  dawna etykieta „pkt opieki” nad liczbą Mądrości; liczba wyśrodkowana w kapsule.
- **Arkusze:** nagłówki (Koszyk, Kronika, Sklep) jako kafle R04, wiersze Koszyka i karty Sklepu jako kafle R04,
  odznaki cen w Sklepie jako pigułki R07 (`MapaOdznakaCeny`: kolor „stać / nie stać” nadal z gry). Dzięki
  temu `GardenDrawerTouchLayout` pomija tło karty, szukając jej ikony (5 pętli, warunek `!= karta`).
- **Etykieta Kroniki** z notatnikiem; **X panelu miejsca** 104 px na rogu panelu (jak R04).

## Testy (końcowy kod i atlas)

| Zestaw | Wynik | Plik |
|---|---|---|
| Offline (`Tools/Mapa` 41 + `test_maska.py` 7), `sprawdz_unity.py` | 48/48 PASS, PASS (atlas UI 27 sprite'ów) | konsola sesji |
| EditMode (Mapa, Stragan, T02, Android, Audio) | 23/23 PASS | `testy/em-final.xml` |
| PlayMode `MapaGraTests` | 1/1, 221 kontroli PASS, 0 FAIL, 0 wyjątków w logu (runda 1 i runda 2) | `testy/pm-final.xml`, kadry `play-final/` |

Nowe kontrole: walidator układu straganu w 3 proporcjach × obie zakładki × 0/1/4 karty; cały zestaw UI w jednym
atlasie; PlayMode: zakładka Kup pokazuje nasiona z katalogu, dotyk karty wybiera płatne nasiona, zakup płaci raz
mimo podwójnego dotknięcia i trafia do zapisu, kadr `06g-stragan-kup`, X zamyka; podmienione grafiki HUD ≥ 12.
Budżet PC (Edytor, ta sama próba 180 klatek): Ogród max 69 draw calls, 11,08 ms; Mapa max 128, 17,53 ms (po rundzie 2; runda 1: 75 / 10,48 ms i 129 / 15,69 ms) (limity 79,35 / 139,15 i 17,30 / 24,14 ms). Wcześniejsze przebiegi na atlasie: 67–75 i 127–130 draw calls. Jeden przebieg przy obciążonym PC (CPU 39% zajęte przez inne aplikacje) przekroczył bramkę czasu Mapy (25,4 ms) przy tych samych draw calls — powtórzony bez zmian kodu: PASS. Poprawka scenariusza: jabłoń wybierana deterministycznie (wcześniej losowy FAIL „+0 monet” przez 180 s odnowienia drzewa).

## Porównania (gra po lewej, wzorce po prawej)

`compare/compare-*.png` (skrypt `porownaj.py <kadry> <wyjście>`): stragan Kup (R04 p4, R07 p4), stragan
Sprzedaj (R04 p4, R07 p1), HUD ogrodu (R01, R04 p3), Podlej + dymek, Koszyk, arkusz Sklepu, Halina, panel
miejsca. `przed/` — te same kadry z pierwszej wersji v2 (przyciski i zakładki z Inbox, cienie kapsuł).

## Checklista (samokontrola)

| Kryterium | Wynik |
|---|---|
| Stragan jak R04 p4: sprzedawca w okienku, arkusz z kartami, X na rogu | PASS (`compare-stragan-kup`) |
| Zakładki Kup / Sprzedaj | PASS (R07 „Rośliny/Zwierzęta”, linia) |
| Grafiki z wzorców, nie rysowane w kodzie | PASS — wyjątek: arkusz 9-slice odtworzony z kolorów zmierzonych na R04 (jak w wersji poprzednika) |
| Bez cieni | PASS — odcięte cienie wzorca; brak cieni w kodzie |
| Pasek monet: liczba nie wchodzi na ikonę | PASS na kadrach (1–3 cyfry); przy lecących monetach licznik chwilowo zasłonięty animacją |
| Ceny z katalogu gry, bez liczb z makiet (D11) | PASS |
| Dotyk ≥ 48 dp, karta ≥ 52 dp, tekst ≥ 11 dp | PASS (walidator EM) |
| Ocena Gemini ≥ 8/10 | NIE WYKONANO (koordynator) |

## Ograniczenia i decyzje właściciela

- Dok ma 4 wejścia (Ogród, Kronika, Okolica, Sklep); decyzja z 15.10 mówi o 5 (Sklep, Spiżarnia, Urządź,
  Okolica, Album). Ikony Urządź i Album są w atlasie, ale te ekrany nie istnieją. Ikona „Ogród” (kwiat) jest
  oryginałem gry — R04 nie ma odpowiednika.
- Nasiona w dwóch miejscach: stary arkusz „Sklep z nasionami” (z dźwiękiem i wibracjami) i stragan „Kup”.
  Do ujednolicenia po decyzji (np. dok „Sklep” → stragan, ustawienia osobno).
- Pasek HUD jest kompaktowy (T10): kolejność moneta–gwiazda–kropla–plecak i rozmiary inne niż R04.
- Paczki nasion na kartach to sprite'y gry z ramką (R04 ma paczki bez ramki); karty mają nazwę (R04 nie).
- Premia pierwszych zakupów Basi — nadal bez decyzji (T14).
- Telefon, ASTC, odsłuch — nie testowane.

## Pliki

`Tools/Mapa/ui.py` (nowy), `unity.py` (`.meta` atlasu z obramowaniami, `MapaGra.wyglad`), `sprawdz_unity.py`,
`wszystko.py`, `Tools/Mapa/README.md`; `Assets/Art/Mapa/UI/ui_atlas.png`, `Assets/Art/Mapa/ui.json`;
`ArtDirection/References/UI_2026-10-18/` (R04 p4, R07 p1 i p4 wyostrzone 4x);
`Assets/Scripts/Mapa/MapaStragan.cs`, `MapaWyglad.cs` (nowy), `MapaSkalaObramowania.cs` (nowy), `MapaGra.cs`,
`MapaScenariusz.cs`, `MapaDotyk.cs` (`ZrzuconeJablka` dla scenariusza), `MapaStanPrzycisku.cs`, `MapaOdznakaCeny.cs`,
`MapaRoot.cs` (X panelu), `Assets/Scripts/GardenDrawerTouchLayout.cs` (tło karty to nie ikona),
`Assets/Tests/EditMode/MapaStraganTests.cs`;
scena `Assets/Scenes/Mapa/MapaOgrodu.unity` (z generatora).
