# Mój Ogródek (Unity) — raport stanu projektu, 18.10.2026 (noc)

Repozytorium: GitHub `kacperkretowicz-wq/moj-ogrodek-nowy` (prywatne, „Mój Ogródek - nowy”), gałąź `main`
= lokalna gałąź `claude/mapa-wg-zdjecia`. Dotychczasowe repo `kacperkretowicz-wq/ember-isles-unity` zostaje bez zmian.
Instrukcja dla następnego agenta: [`INSTRUKCJA_DLA_NASTEPNEGO_AGENTA.md`](INSTRUKCJA_DLA_NASTEPNEGO_AGENTA.md).

---

## 1. Co zrobiłem w tej sesji (18.10.2026, wieczór i noc)

Zlecenie właściciela: stragan i cały interfejs mają wyglądać jak wzorce R04/R07 (grafiki z wzorców, bez cieni,
bez rysowania w kodzie), a potem „w każdym aspekcie jak profesjonalna gra”.

**Runda 1 — wygląd R04/R07** (commit `4b56a15`)
- `Tools/Mapa/ui.py`: zestaw UI wycięty z wzorców wyostrzonych lokalnie Real-ESRGAN x4 (R04 panel 4, R07 panele 1 i 4)
  — stragan z Panem Janem, karta i kafel, arkusz, koralowe X, kapsuły paska (bez cyfr i bez cienia), ikony doku,
  zielony przycisk „Odbierz wszystko” bez napisu (+ wersje niebieska, złota, wciśnięta, nieaktywna), zakładki
  „Rośliny/Zwierzęta” bez napisów i linia. Wszystko w **jednym atlasie** (osobne tekstury przekraczały budżet
  draw calls: 83 > 79,35).
- Stragan (`MapaStragan.cs`): zakładka **Kup** (nasiona z katalogu gry, płatność raz mimo podwójnego dotknięcia,
  zapis) i **Sprzedaj** (transakcja T14 z Basią), karty R04, „gratis” zamiast „0”, siatka od lewej, zielony przycisk
  z białym napisem.
- HUD na mapie (`MapaWyglad.cs`, w czasie gry; scena T02 nietknięta): kapsuły, dok, pigułki Podlej/Zbierz, kafle,
  arkusze z X. `MapaSkalaObramowania.cs`: obramowania 9-slice bez grubych ram na wysokich kafelkach.
- Scenariusz PlayMode: kontrole zakupu na „Kup”, wyglądu HUD; jabłoń wybierana deterministycznie (był losowy FAIL).

**Runda 2 — ikony i jakość** (commit `9312d32`)
- Ikony z wzorców: konewka, łopatka, torebka nasion, worek (R04 panel 3), domek „Mój Ogród” (R07 panel 2) — w HUD,
  doku, dymku nad rabatą i reakcji „Podlane”. Ikona przycisku zmienia się z napisem („Zbierz” → łopatka,
  „Posadź” → torebka nasion).
- Wyłączone przyciski: szara pigułka i stonowany napis (`MapaStanPrzycisku.cs`).
- 121 napisów, które w ogóle się nie rysowały (za niskie pola dla Baloo 2 przy `Truncate`) — m.in. nazwy gatunków
  w Koszyku. Ukryta zbędna etykieta „pkt opieki”, liczba Mądrości wyśrodkowana.
- Arkusze: nagłówki, wiersze Koszyka i karty Sklepu jako kafle R04, ceny w Sklepie jako pigułki R07
  (`MapaOdznakaCeny.cs`); `GardenDrawerTouchLayout.cs` nie bierze już tła karty za jej ikonę. X panelu miejsca na rogu.

**Wyniki końcowe:** offline 48/48, `sprawdz_unity.py` PASS, EditMode 23/23, PlayMode 1/1 z 221 kontrolami PASS
(0 FAIL, 0 wyjątków), budżet PC: Ogród 69 draw calls / 11,1 ms, Mapa 128 / 17,5 ms (limity 79,35 / 139,15 i 17,3 /
24,1 ms). Dowody: `Docs/Evidence/UI-R04/` (README z checklistą, `compare-*.png` gra vs wzorce, kadry, wyniki testów).

---

## 2. Ogólny stan projektu (co działa)

- **Silnik gry:** `NativeGarden` w scenie `Assets/Scenes/MojOgrodekSprite.unity` — logika, ekonomia, zapis, HUD.
  Scena chroniona (T02: 6 rabat, 36 kwiatów, stół Basi); nie edytować jej pliku.
- **Ekran gry = mapa 1:1 wg zdjęcia właściciela** (`Assets/Scenes/Mapa/MapaOgrodu.unity`, pierwsza w Build Settings):
  wczytuje `MojOgrodekSprite` addytywnie jako silnik i ukrywa jego stary świat. Mapa z pipeline `Tools/Mapa`
  (zdjęcie wyostrzone AI 4×, assety 3×, PPU 300, ASTC 4×4 na telefonach, kolory −25%): podłoże + 753 osobne obiekty,
  las nad i pod zdjęciem, polana z Rabatami 13–14, 14 działających rabat, miejsca do kupienia wg katalogu (tabliczki
  z progami stopnia), życie (wiatr kęp, strumień, ryba, ptaki, dym, chmury, błyski szyb, jabłka), 3 autonomiczne
  postacie (Halina, Basia, Zdzisław) bez awatara gracza, kamera Ogród/Mapa z przybliżaniem, dotyk.
- **Pętla gry na mapie:** posadź → podlej → zbierz → Koszyk → stragan (sprzedaż Basi, kupno nasion) → rozbudowa
  (pary rabat, budynki) → zapis i wczytanie. Samouczek T13 (pierwsze minuty, wskazania, Kronika), Halina i prośby.
- **Wygląd UI** wg R04/R07 (ta sesja).
- **Telefon:** build Android IL2CPP ARM64 działa; HUAWEI P30 Pro 60 FPS na mapie i w Ogrodzie (17.10, przy 720p z Huawei
  APS). Wygląd UI z tej sesji nie był jeszcze sprawdzony na telefonie.

- **Przenośność:** świeży klon na innym komputerze ma wszystko, czego potrzebuje Unity i pipeline mapy (dane
  robocze w `Tools/Mapa/praca/`, sprawdzone: identyczne pliki Unity). Kroki: instrukcja, sekcja 2a.

## 3. Znane braki i ograniczenia

- Grafika mapy: pas odsłonięcia przy obiekcie 074 i krótkie nieruchome „duchy” obrysu 050/052/086.
- Dok ma 4 wejścia (Ogród, Kronika, Okolica, Sklep); plan z 15.10 mówi o 5 (Sklep, Spiżarnia, Urządź, Okolica,
  Album) — Urządź i Album nie mają ekranów (ikony są w atlasie).
- Nasiona można kupić w dwóch miejscach: stary arkusz „Sklep z nasionami” (z ustawieniami dźwięku i wibracji)
  i stragan „Kup”.
- W Koszyku etykieta samouczka „Na stragan” nachodzi na przycisk „Ułóż bukiet”; paczki nasion mają ramkę gry
  (R04 jej nie ma); pasek HUD jest kompaktowy (T10) i ma inną kolejność niż R04.
- Stragan: jedna klientka, bez kolejki i popytu (T30); premia pierwszych zakupów Basi — bez decyzji.
- Nie sprawdzone: telefon po zmianach UI, ASTC na urządzeniu, odsłuch, haptyka fizyczna, ocena Gemini.

## 4. Decyzje, na które czeka właściciel

1. Dok: zostają 4 wejścia czy 5 (i co z Urządź/Album).
2. Ujednolicenie nasion (np. dok „Sklep” otwiera stragan, ustawienia dźwięku osobno).
3. Premia pierwszych zakupów Basi (w wersji JS „+70%”).
4. Przed T23: czym zastąpić zadania Kroniki od rozdziału 3 i co z płatnymi miejscami bez funkcji
   (m05, m08, m09, m12, szklarnia-3). Potem T15 (bezpieczeństwo zapisu).

## 5. Historia commitów tej gałęzi (najnowsze)

`9312d32` UI runda 2 · `4b56a15` UI R04/R07 · `b777ec5` T14 stragan · `47590e0` mapa V8 · `b5c0d80` wycięcia i efekty ·
`108c8de` przekazanie i pomiar na telefonie · `e5efe54` ostra grafika (AI 4×). Pełny dziennik: `Docs/STAN_PROJEKTU.md`.

---

Podpisano: **Claude (model Opus 5.5, Anthropic)** — agent AI pracujący na zlecenie właściciela gry, Kacpra.
Sesja z 18.10.2026 (wieczór i noc), worktree `wt-mapa` na komputerze właściciela. Plik spisuje stan na chwilę
wypchnięcia do repozytorium `moj-ogrodek-nowy`.
