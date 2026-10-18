# Fizyczne sylwetki iglaków 086, 050/051, 052/053 (18.10.2026, V8)

Wzorem `sylwetka074`: najpierw faktyczne drzewo, korona, pień i właściciele pikseli, potem
ograniczona maska z guardami. Źródła AI i kolory nietknięte; etykiety nadal są partycją zdjęcia.

## Ustaleni właściciele (przed poprawką, etykiety po wycięciach, teksele 3x w masce)

| Drzewo | Segmenty drzewa | Obce elementy w kępie / dawcy | Skutek w ruchu (V7) |
|---|---|---|---|
| iglak 086 | 086 (prawa połowa), 089 (lewa), liściaste 198 (czubek) | liściaste 207: dolne piętro i pień **oraz** liście drzewa z przodu; 086 sięgał na kamienie przy rzece i półprzezroczysty brzeg | liście drzewa z przodu, kamienie i brzeg kołysały się z iglakiem |
| iglak 050/051 | 050, 051 | czubek = liściaste 082 (osobna kępa), brzegi 090, pień w krzewach 107/115 | czubek i pień ruszały się osobno od korony |
| iglak 052/053 | 052, 053 | brzegi 048/090/104, pień w krzewach 104/107/114 | pień ruszał się z krzewem |

Liczby: `przeglad.json`; obrazy przeglądu `*-przeglad.png` (źródło | maska na magencie |
kontur | zmiany: zielone = przejęte przez drzewo, czerwone = oddane podłożu).

## Maski i reguła

`przeglad.py` (ten katalog) odtwarza maski: GrabCut z seedem 17 na nasionach z segmentów i
ręcznego rdzenia pnia; ręczne wielokąty tła tylko dla kamieni i brzegu rzeki przy 086;
kontrolowane zewnętrzne AA (≤ 2 teksele, ciemniejsze od lokalnego tła o > 10); dla 086 suma
z 66 zatwierdzonymi texelami brzegu (`chronione_texele3`). Wynik: `Tools/Mapa/Sylwetki/*.png`
i `Tools/Mapa/sylwetki.json` (086: 25 395, 050: 30 191, 052: 13 902 teksele).

`Tools/Mapa/sylwetki.py`, wywoływany w `wyciecia.dopracuj` po regule 074:
- guardy: id i box każdego segmentu i dawcy, skala 3, SHA256 źródła ROI i pliku maski,
  liczba tekseli, dozwoleni właściciele surowych pikseli w masce, segmenty w obrębie ROI;
- w masce: piksel dostaje najbliższy segment drzewa; segmenty poza maską → podłoże;
  dawcy zachowują resztę (207 = liście drzewa z przodu, 082 = fragment krzewu);
- `przytnij_alfe`: segment nie wychodzi poza maskę (bez over/halo), sąsiedzi nie noszą kopii
  drzewa w masce (koniec nieruchomych „duchów” obrysu);
- `metadane`: wspólna stopa pnia (sortowanie całego drzewa);
- `zamkniete` → `kepy.grupuj(..., zamkniete=...)`: drzewo jest jedną kępą wiatru, do której nie
  dołącza żaden sąsiad (207 przestał kołysać się z iglakiem; 407 kęp zamiast 406).

Las: trzy sylwetki dołączyły do kompletnych wzorców lasu (`swierk_086/050/052`, wagi 2/2/2 obok
`swierk_01/04/07` 3/3/2); pozycje i skale 447 drzew bez zmian (ta sama sekwencja losowań).

## Testy

`python -m unittest discover -s Tools/Mapa -p test_sylwetki.py` (6) na prawdziwych ROI
(`Tools/Mapa/Fixtures/sylwetki086_050.npz`, `fixture.py`): własność 086 (pień, kamienie,
brzeg, liście z przodu), czubek i pień 050 przy zachowaniu reszty dawców, guardy (źródło, box,
właściciel, skala, brak reguły), alfa sąsiadów przy nachodzących ROI 050/052, stopa i zamknięta
kępa, spójność plików masek.

## Unity V8 (finalny przebieg 18.10.2026)

Źródło: `MapaNarzedzia.DiagnostykaKep -qaDir Logs/MapaKepy-v8-final` (prawdziwy `MapaDotyk`,
wiatr zamrożony t=10, ton 0,25; dx prawo +6,973 px, lewo −5,902 px), porównanie z
`Logs/MapaKepy-v5`. Skrypt `unity-v8/porownaj.py` (bez zmian w assetach): wyrównanie V5 do kadru
V8, rzut zamrożonej maski 3x na kadr (ułamek rzutu 0,000 px), metryki w `unity-v8/metryki.json`.
Kępy w Unity: 086 = [198, 086, 089] (V5: + liściaste 207), 050 = [051, 050] z czubkiem w masce,
052 = [052, 053].

Pliki: `porownanie-086.png`, `porownanie-051.png` (→ 050), `porownanie-053.png` (→ 052) — wiersze
V5/V8: base, prawo, odsłonięte, lewo, odsłonięte; trzeci wiersz V8: kontur maski (cyjan), obcy ruch
(czerwony), kandydaci na duchy obrysu (żółty) i ta sama poza bez znaczników. `zblizenie-*.png` —
brzegi odsłaniane, 4x nearest. 074: `../podloze-odsloniecie/unity-v8/`.

| Kryterium | 086 | 050/051 | 052/053 |
|---|---|---|---|
| Obcy ruch: zmienione piksele poza maską ∪ maską po dx (+2 px), prawo / lewo | 0 / 0 | 0 / 0 | 0 / 0 |
| Czubek (górne 15% maski) — błąd dopasowania z przesunięciem vs bez, prawo | 0,52 vs 66,95 | 0,35 vs 41,13 | 0,98 vs 58,29 |
| Pień (dolne 15% maski) — jw., prawo / lewo | 3,08 vs 33,89 / 12,34 vs 27,15 | 0,20 vs 26,24 / 3,35 vs 29,47 | 8,82 vs 29,71 / 3,53 vs 30,61 |
| Kandydaci na duchy obrysu, px (najdłuższa kreska) V5 → V8, prawo | 160 (53) → 82 (16) | 482 (82) → 114 (25) | 192 (50) → 36 (10) |
| jw., lewo | 79 (35) → 85 (34) | 148 (56) → 24 (10) | 152 (64) → 19 (12) |

Kandydat na ducha = piksel poza drzewem po ruchu, ≤ 4 px od maski bazowej lub w pasie
odsłonięcia, ciemniejszy od mediany 9x9 o > 30 (heurystyka; może objąć prawdziwy kontur sąsiada).

Ocena operatora 1:1 (pozy i zbliżenia):
- **086** — liście drzewa z przodu (207), kamienie i brzeg rzeki nie ruszają się z iglakiem (PASS).
  Zostały krótkie nieruchome kreski obrysu: lewy brzeg korony w pozie „prawo” i brzeg przy rzece
  w pozie „lewo”, gdzie odsłonięty pas jest jaśniejszy (beżowy) niż woda/kamienie obok.
- **050/051** — czubek (dawniej liściaste 082) i pień (dawniej krzewy 107/115) jadą z koroną (PASS).
  Lewy dolny brzeg korony w pozie „prawo” ma cienką przerywaną kreskę dawnego obrysu (≤ 25 px).
- **052/053** — czubek i pień jadą z koroną (PASS). W pozie „prawo” między 048 a 052 odsłania się
  oliwkowy pas z cienkimi kreskami obrysu; to najbardziej widoczny ślad tej trójki.
- Kryterium „brak nieruchomych duchów obrysu” — **niespełnione w pełni**: duchy są krótsze i
  rzadsze niż w V5, ale widoczne w 1:1. Dalsza praca: zewnętrzne AA maski / pierścień wykluczeń
  w `buduj.odsloniecie()` dla tych brzegów.

## Ograniczenia

Maski są wynikiem przeglądu operatora na źródle 3x i renderach; liściaste 051/053 oraz inne
kępy mapy nie zostały poprawione. Brak flagi koloru nie oznacza odbioru wycięć.
