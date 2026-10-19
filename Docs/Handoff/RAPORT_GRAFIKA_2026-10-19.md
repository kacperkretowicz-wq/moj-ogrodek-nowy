# Mój Ogródek — grafika, animacje i responsywność UI, 19.10.2026

Gałąź `claude/project-thread-27v3cy` (od `main` 8789672). Kopia robocza: `C:\Users\kretowicz_k\Projekty\moj-ogrodek-nowy`
(dysk C:; M: to udział sieciowy bez prawa zapisu). Unity 6000.6.5f1, Built-in RP, wyłącznie batchmode.
Scena T02 `MojOgrodekSprite.unity` nietknięta; HUD zmieniany w czasie gry (`MapaWyglad`).

## Decyzje właściciela (19.10)

- **Główny sklep = stragan.** „Sklep” w doku otwiera stragan na zakładce Kup; stary arkusz „Sklep z nasionami” nie ma
  już wejścia (obiekt zostaje w chronionej scenie T02, nieosiągalny z mapy).
- **Dźwięk i Wibracje** — okrągła kapsuła z kołem zębatym w górnym pasku (miejsce zegara z R04), okienko z dwoma
  przełącznikami. Decyzja ostateczna. Moduł `MapaUstawienia` (łatwo przenieść: inny rodzic/pozycja w `Zbuduj`).
- **Album wycofany**, układ doku czeka na potwierdzenie — doku (poza przekierowaniem „Sklep”) nie przebudowano.
- Bez premii pierwszych zakupów Basi.

## Co zmieniłem

### Mapa: pas khaki przy 074 i „duchy” obrysu (Tools/Mapa)
- Przyczyna: (1) podłoże pod brzegiem korony było rozmytą plamą kontekstu, (2) ciemny AA konturu drzewa leżał
  w pikselach **podłoża** i zostawał w miejscu, gdy drzewo się ruszało.
- `buduj.odsloniecie()`: wypełnienie Telea (`cv2.inpaint`, promień 4) zamiast rozmycia — szczeble płotu i brzeg
  ścieżki biegną dalej pod koroną. `buduj.pierscien_aa()`: teksele podłoża ≤ 3 od obiektu należą do najbliższego
  obiektu; jego sprite nosi je z pełną alfą (piksele zdjęcia), a podłoże pod nimi jest domalowane. Tabliczki
  (zamrożona geometria `tabliczki.py`) bez pierścienia. Zamrożone sylwetki 074/086/050/052 (`sylwetka074.cudze`,
  `sylwetki.cudze`): pierścień wraca do drzewa poza jego maską, nigdy w cudzej sylwetce. Maski i ich SHA bez zmian.
- Statyczne złożenie nadal równe zdjęciu: `roznica_max 0`, 753 sprite'y, 407 kęp, `sprawdz_unity.py` PASS.
  Skutek uboczny: bounds i pivoty części sprite'ów (biblioteka, rabaty) przeliczone przez pipeline — pozycje świata te same.
- Rendery Unity póz dotyku (`DiagnostykaKep`), V8 → V9 (`Docs/Evidence/Mapa/qa/unity-v9/`):

| Drzewo / poza | odsłonięte px | wiersze jaśniejsze o > 25 | duchy obrysu px |
|---|---|---|---|
| 074 prawo / lewo | 325 → 227 / 762 → 259 | 15 → 7 / 66 → 16 | — |
| 086 prawo / lewo | 255 → 157 / 310 → 129 | 21 → 11 / 20 → 3 | 82 → 63 / 85 → 10 |
| 051 (050) prawo / lewo | 456 → 279 / 371 → 79 | 27 → 16 / 27 → 10 | 114 → 141 / 24 → 16 |
| 053 (052) prawo / lewo | 307 → 251 / 243 → 82 | 14 → 10 / 22 → 7 | 36 → 52 / 19 → 20 |

  Ocena 1:1: khaki pas przy płocie 074 praktycznie zniknął (płot przechodzi za drzewem). **Zostało:** cienka
  kropkowana kreska w pozie „prawo” przy 051/053 — kontur leży tam w pikselach sąsiedniego krzaka (nie podłoża);
  część wzrostu metryki „duchy” to kontur jadący teraz z drzewem poza zamrożoną maską (artefakt miary).

### UI i animacje (Assets/Scripts/Mapa, Tools/Mapa/ui.py)
- **Pasek HUD w kolejności R04:** gwiazda (Mądrość), monety, kropla, Ustawienia, plecak Koszyka; liczby na środku
  części kapsuły obok ikony.
- **Paczki nasion bez ramki** (jak R04): 7 torebek wyciętych z oryginałów (`ui.py: paczka_bez_ramki`, rysunek bez
  zmian) w tym samym atlasie UI 2048×1024; podmiana przez kopię katalogu gatunków w pamięci (asset bez zmian).
- **Koszyk:** wskaźnik samouczka nie zasłania „Ułóż bukiet” (schodzi pod przycisk, gdy nad nim jest inny cel),
  tekst „Sprzedaj Basi”; nazwy gatunków i miniatury wewnątrz kart (`GardenDrawerTouchLayout`).
- **Responsywność:** `MapaStrefaDotyku` — przezroczyste strefy dotyku ≥ 48 dp (dp liczone jak na ekranie 360 dp)
  dla wszystkich przycisków HUD, dymka i Mapa/Ogród, przeliczane co klatkę i przycięte do safe area. Audyt
  proporcji sprawdza teraz każdy cel na każdym ekranie (wcześniej tylko 1080 px): przy 720×1600 najmniejszy cel
  29 dp → ≥ 48 dp.
- **Animacje:** liczby w kapsułach doliczają się (`MapaLicznik`, 0,45 s), przyciski sprężynują po puszczeniu
  (`GardenButtonPress`: tłumiona sprężyna, lekkie odbicie), okienko Ustawień wchodzi z odbiciem i przyciemnieniem.
- **Ikona koła zębatego** — wzorce jej nie mają; narysowana w `ui.py` w stylu ikon wzorca (kontur #5c3d2e, bez cienia).

## Wyniki (19.10)

- Offline: `Tools/Mapa` 42/42 (nowy test pierścienia AA) + `test_maska.py` 7/7; pipeline PASS, rekonstrukcja max 0.
- EditMode 23/23 (`Docs/Evidence/UI-v9/testy/em-final.xml`), 0 błędów w logu.
- PlayMode `MapaGraTests` 1/1 PASS: **219 kontroli PASS, 0 FAIL**, 0 NullReference/MissingReference/error CS w logu
  (`Docs/Evidence/UI-v9/play/wynik.txt`, `testy/pm-final.xml`).
- Budżet PC (180 klatek): Ogród max 74 draw calls / 6,16 ms (limit 79,35 / 17,3), Mapa max 129 / 8,60 ms
  (limit 139,15 / 24,1) — 4 bramki PASS bez zmiany limitów.
- Po pełnym przebiegu: okienko Ustawień w trybie kanwy kamery rysowało się pod mapą (kadr `10c`), choć kontrole
  przechodziły — teraz sortuje się nad najwyższą kanwą w chwili otwarcia. Sprawdzone szybkim przebiegiem UI
  (`-mapaSzybkiUi`: PASS, `Docs/Evidence/UI-v9/szybki-ui/`); kadry `10c`/`10d` w `play/` pochodzą z niego.
- Dowody: `Docs/Evidence/UI-v9/compare/` (przed 18.10 | po 19.10 | wzorzec), `Docs/Evidence/UI-v9/play/`,
  `Docs/Evidence/Mapa/qa/unity-v9/` (porównania i zbliżenia kęp, `metryki.json`, `porownaj_v9.py`).

## Do zrobienia dalej

1. Kreska konturu w pikselach sąsiednich obiektów (051/053 „prawo”): przenieść ciemny AA z sąsiada do drzewa
   rysowanego wyżej i domalować sąsiada (tylko gdzie drzewo przykrywa go w statyce).
2. Dok: układ po potwierdzeniu właściciela (bez Albumu).
3. Telefon (T17) — nie testowany w tej sesji (zgodnie ze zleceniem).

Podpisano: Claude (agent AI), 19.10.2026, na zlecenie właściciela gry.
