# Podłoże odsłaniane ruchem kęp — przyczyna i poprawka (18.10.2026, V8)

## Przyczyna (potwierdzona pomiarem)

`buduj.ground_layer()` wypełniała piksele pod obiektami mieszanką `push_pull` (do 10 tekseli
od widocznego podłoża) i **globalnej mediany koloru klasy** (trawa/ścieżka/woda z całej mapy).
Przy ruchu (wiatr + dotyk do ~7 tekseli 3x) odsłania się właśnie ten pas. Gdzie drzewo
sąsiaduje z ciemnym kontekstem (płot, cień, krzew), globalny ton jasnej trawy dawał kremowy
pas obwiedziony ciemnym AA obrysu — ślad z `sylwetka074/ograniczenie-podmalowania/`.

Pomiar na prawdziwym ROI 074 (pas korony ≤ 6 tekseli od płotu plot-8; luminancja):

| Wariant | Pas przy płocie | Kontekst płotu | Pas przy trawie | Kontekst trawy |
|---|---|---|---|---|
| HEAD V7 (`b5c0d80`) | 135,3 | 75,2 | 181,2 | 182,5 |
| V8 (ta poprawka) | 107,7 | 75,2 | 172,2 | 182,5 |

## Poprawka (lokalna, deterministyczna)

`buduj.odsloniecie()` — dla każdej kępy wiatru (wszystkie jej segmenty razem, `grupy_etykiet`)
pas pod brzegiem kontynuuje widoczne piksele **wokół tej kępy**: podłoże i inne obiekty, z
pominięciem własnych segmentów kępy, 2-tekselowego pierścienia AA kępy i granicznych tekseli
innych obiektów. Kontekst jest wygładzony (σ 1,5). Do 6 tekseli od kontekstu tylko on,
dalej 10-tekselowe przejście do dotychczasowego wypełnienia klas. Zmieniane są wyłącznie
piksele pod obiektami, więc statyczne złożenie dalej jest równe zdjęciu (max 0).

Górny/dolny pas zdjęcia (≤ 36 tekseli od krawędzi) zostaje przy wypełnieniu klas: `las.py`
przedłuża ostatni wiersz podłoża w las i pierwsza wersja poprawki wciągała tam turkusowy
obrys sąsiada (różnica do 150 RGB w `las_dol.png`). Po osłonie `las_dol.png` jest bajtowo
zgodny z HEAD.

Bez zmian: amplituda reakcji, maski/kontur V5 074 (bez przejmowania trawy), źródła AI, ton 0,25.

## Testy

`python -m unittest discover -s Tools/Mapa -p test_podloze.py` (4): niezmienione piksele
widocznego podłoża i determinizm, pas przy płocie bliżej kontekstu niż w V7 (próg z pomiaru),
segment tej samej kępy nie jest kontekstem dla sąsiedniego segmentu, osłona szwu lasu.
Fixture: `Tools/Mapa/Fixtures/podloze074.npz` (prawdziwe ROI, `fixture.py` w tym katalogu).

## Dowody wizualne

Rendery Unity obu skrajnych póz dotyku (DiagnostykaKep) — sekcja „Unity V8” poniżej.

## Unity V8 (finalny przebieg 18.10.2026)

Źródło: `MapaNarzedzia.DiagnostykaKep -qaDir Logs/MapaKepy-v8-final` (prawdziwy `MapaDotyk`,
wiatr zamrożony t=10, ton 0,25, dx prawo +6,973 px / lewo −5,902 px), log
`Logs/UnityBatch/v8-kepy-final.log`: 0 MissingReference/NullReference/error CS/ShouldRunBehaviour.
Porównanie z `Logs/MapaKepy-v5` (V5 wyrównane do kadru V8, mediana różnicy póz base 0).
Skrypt: `../sylwetki/unity-v8/porownaj.py`. Pliki w `unity-v8/`:

- `porownanie-074.png` — V5 i V8: base, prawo, lewo, odsłonięte piksele (magenta), skala 2x;
- `zblizenie-074.png` — brzeg przy płocie plot-8, 4x nearest (V5 górny wiersz, V8 dolny);
- `metryki.json` — pasy odsłonięcia: w każdym wierszu pas vs 6 px tła za pasem (ΔL luminancji).

| 074 | Pas / kontekst L | Średnie ΔL | Wiersze jaśniejsze o > 25 |
|---|---|---|---|
| prawo V5 → V8 | 159,6 / 133,4 → 142,7 / 138,5 | 26,2 → 4,2 | 54 → 15 |
| lewo V5 → V8 | 157,6 / 119,2 → 135,5 / 120,4 | 38,5 → 15,1 | 144 → 66 |

Ocena operatora 1:1: jasnozielono-kremowy pas V5 przy płocie zniknął, a pas jest teraz bliżej
tonu płotu i cienia. **Nadal jednak widać pas**: w pozie „lewo” wąski, gładki pas khaki przecina
szczeble płotu, bo wypełnienie jest rozmytą kontynuacją kontekstu, a nie rysunkiem płotu. Przy
ścieżce u góry pozostaje kropkowany szary ślad obrysu (był też w V5). Kryterium „brak kremowego
pasa” — **częściowo**: kolor poprawiony, ślad odsłonięcia widoczny. Film `qa/filmy-v8/01-kepy-wiatr.webm`
(klatka 16 w `qa/filmy-podglad-v8/01-kepa-szczyty-1to1.png`) pokazuje ten sam pas w ruchu.
