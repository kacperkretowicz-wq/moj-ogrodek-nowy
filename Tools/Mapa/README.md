# Mapa ogrodu 1:1 wg zdjęcia właściciela (17.10.2026)

Wzorzec: `ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy.png` (941×1672, kopia oryginału `.webp`).
Cel: ekran gracza i mapa wyglądają **dokładnie** jak zdjęcie, a każdy element (dom, rabata, drzewo,
tabliczka, płot, most…) jest osobnym obiektem Unity z własnym sprite'em.

## Jak to działa

1. `segmentuj.py` rozkłada zdjęcie na **podłoże** (trawa, ścieżki, woda) i **obiekty**.
   Konstrukcje opisuje `obiekty.json` (ramki, kontury budynków, przypisanie do miejsc katalogu);
   roślinność (≈650 drzew, krzewów, trzcin) dzieli się automatycznie (SLIC + klasyfikacja koloru).
   Maski tworzą **rozbicie** pikseli, więc złożone warstwy dają zdjęcie co do piksela.
2. `buduj.py` — piksele z **zdjęcia wyostrzonego AI 4×** (`wzorzec_mapy_ai_x4.png`, `wyostrz.py`, Real-ESRGAN
   x4plus-anime) zmniejszonego do skali **3×** (`common.SCALE`, PPU 300 — kadr Ogród ≈ 1 teksel na piksel telefonu),
   **czyste wycięcia** (`wyciecia.py`: trawa i droga doklejone do drzew, krzewów i płotów wracają do podłoża —
   obiekt kołysze się i przygasa bez „ramki” trawy, nie zasłania postaci pikselami ścieżki), warstwa podłoża
   (pod obiektami gładko uzupełniona), atlas obiektów 2×4096² (strony według wiersza rysowania — paczki sprite'ów
   przerywa tylko granica stron), 2 px zakładki między sąsiadami (bez szczelin przy mipmapach).
3. `biblioteka.py` — czyste drzewa do ponownego użycia (świerki, liściaste, jabłonie, kwitnące).
4. `las.py` — las nad i pod zdjęciem (463 drzewa z biblioteki, drogi przedłużone w las), żeby
   na wysokich telefonach nie było pustki.
5. `unity.py` — `.meta` (deterministyczne GUID), `Assets/Art/Mapa/mapa_uklad.json`, biblioteka
   pojedynczych sprite'ów, scena `Assets/Scenes/Mapa/MapaOgrodu.unity` (YAML Unity 6) i wpis
   w Build Settings (mapa = pierwsza scena, ogród `MojOgrodekSprite` zostaje w buildzie).
5a. `rabaty.py` — działające rabaty: wnętrze każdej z 14 rabat (ręczna poprawka: pole `wnetrze` w `obiekty.json`),
   rama bez wnętrza (`Assets/Art/Mapa/Rabaty`), dopasowanie ziemi gry i miejsca 6 roślin (`WORK/rabaty.json`).
5b. `zycie.py` — kominy (`kominy`), trasy NPC po ścieżkach (`npc`), jabłko ze zdjęcia, maska i nurt wody
   (`Assets/Art/Mapa/Zycie`, `WORK/zycie.json`). `unity.py` dokłada z tych danych logikę gry do sceny.
5c. `polana.py` (moduł, nie krok) — **leśna polana pod zdjęciem** z Rabatami 13–14 (para-14) i tabliczką „13”
   (pole `polana` w `obiekty.json`, miejsce `m13`). Zdjęcie nie ma miejsca na tę parę, więc stoi ona w lesie
   dorysowanym pod zdjęciem, na końcu drogi na południe; kadr zdjęcia zostaje 1:1. Używają go `las.py`
   (jasna trawa, plac, droga do placu, bez drzew, płynne przejście runa ze zdjęcia), `rabaty.py` (kopie
   wnętrz rabat 15–16), `unity.py` (obiekty, tekstura `Assets/Art/Mapa/Polana/tabliczka_13.png` z tabliczki 4
   i czcionki gry Baloo 2) i `podglad.py`.
6. `podglad.py`, `ui_podglad.py` — złożenie jak w Unity i porównanie ze zdjęciem
   (`Docs/Evidence/Mapa/`), kadry telefonu 1080×2340 i 1080×1920.
7. `sprawdz_unity.py` — kontrola offline: YAML, fileID, hierarchia, sprite'y w atlasie, pola skryptów.

```bash
PYTHONUTF8=1 python Tools/Mapa/wszystko.py      # całość od zera, ~5 min w 3x
```

Kolory: stonowane o 25% w shaderach mapy (`MapaWiatr.odbarwienie`, globalne `_MapaOdbarwienie` w `Mapa Wiatr`,
`Mapa Ton`, `Mapa Strumien`; `unity.py` → `ODBARWIENIE`). Tekstury trzymają kolory zdjęcia, więc ton stroi się
jednym suwakiem w Inspektorze bez przebudowy. Na telefonach tekstury mapy idą w ASTC 4×4 (`unity.py` → `platform`).

Wyniki pośrednie: `Library/MapaWork/` (poza repo). Zależności: numpy, opencv, scikit-image, scipy,
Pillow, PyYAML (bez pobierania modeli, bez kredytów).

## Unity

- Scena **MapaOgrodu**: kamera startuje w kadrze „Ogród” (dom + 6 rabat — ekran gracza),
  przycisk „Mapa” pokazuje całość; przeciąganie przesuwa, szczypanie/kółko przybliża.
- Dotknięcie miejsca otwiera panel: nazwa, stan (Twój ogród / od stopnia N · cena / Do kupienia /
  Wkrótce), opis; z ogrodu — „Wejdź do ogrodu” (scena `MojOgrodekSprite`, a w niej przycisk
  „Mapa” powrotu — dodawany w kodzie tylko po wejściu z mapy).
- Stopień gracza czytany z zapisu Unity (`GardenSaveRepository`, tylko odczyt). Dostępne miejsca
  dostają złotą kropkę nad tabliczką. Odblaski na wodzie (`MapaWoda`).
- Menu Edytora: **Tools/Ember/Mapa/Sprawdź assety mapy**, **Przebuduj scenę MapaOgrodu (Tools/Mapa)**
  (uruchamia ten pipeline: `unity.py`, a bez `Library/MapaWork` pełne `wszystko.py`; wymaga Pythona
  z pakietami jak wyżej), **Ustaw mapę jako pierwszą scenę**. Dawna odbudowa natywnym API rysowała samą
  warstwę zdjęcia bez logiki gry i została usunięta (17.10.2026).
- Test EditMode: `Assets/Tests/EditMode/MapaOgroduTests.cs`.

## Logika miejsc (liczba na tabliczce = stopień z katalogu odblokowań r8)

| Tabliczka | Miejsce | Wpisy katalogu |
|---|---|---|
| — | Ogród gracza (dom, przybudówka, szopa, 6 rabat) | rdzeń |
| 1 | Rabaty 7–8 | `para-08` (40) |
| 4 | Rabaty 9–10 | `para-10` (80) |
| 5 | Łowisko z tunelem foliowym (domek rybaka, pomost, łódka) | `szklarnia-1` (420), `lowisko` |
| 8 | Łąka sąsiadki (ogrodzona działka) | `parcela-2` (900) |
| 9 | Drewniana szklarnia ze straganem | `szklarnia-2` (950) |
| 10 | Pole kwiatów na bukiety + Rabaty 11–12 | `para-12` (120) |
| 12 | Pasieka w sadzie Haliny (dom sąsiadki, ule, jabłonie) | `pasieka` (800) |
| 13 | Leśna polana pod zdjęciem + Rabaty 13–14 (poza kadrem zdjęcia, `polana.py`) | `para-14` (160) |
| 15 | Oranżeria wiktoriańska + Rabaty 15–16 | `szklarnia-3` (2400), `para-16` (200) |
| Wkrótce | Zagroda zwierząt (kurnik, klatka, wiata) | `w2-K`, `w2-KR`, `w2-OW` (T31) |
| ⇄ | Droga do wsi (most), leśne szlaki W i S | wyprawy — wkrótce |

Liczby ze zdjęcia zgadzają się z progami katalogu, więc układ zdjęcia zostaje bez zmian.
Jedyny brakujący próg rabat (para-14, stopień 13) ma tabliczkę „13” na polanie pod zdjęciem.
Kolejność szklarni (5 → 9 → 15) odpowiada kolejnym ulepszeniom z katalogu; pasieka stoi przy
domu sąsiadki Haliny, zgodnie z zasadą „Halina = sąsiadka i mentorka”.

## Ograniczenia (stan 17.10.2026)

- (Stan 17.10 wieczór) Sprawdzone w Unity 6000.6.6f1 w batchmode: kompilacja, Sprawdź assety, EditMode
  `MapaOgroduTests`, PlayMode `MapaGraTests` — PASS. Offline nadal `sprawdz_unity.py` PASS i złożenie = zdjęcie.
- Grafika pochodzi z obrazu 941×1672 powiększonego 2× — przy największym przybliżeniu jest
  miękka; ostrzejsza wersja wymaga zdjęcia w wyższej rozdzielczości (pipeline przyjmie je bez zmian).
- (Stan 17.10 wieczór) Rabaty działają na mapie: `MapaGra` wczytuje `MojOgrodekSprite` addytywnie jako silnik
  (NativeGarden) i podpina jego rabaty pod rabaty zdjęcia — szczegóły w `Docs/Handoff/MAPA_PRZEKAZANIE.md`.
