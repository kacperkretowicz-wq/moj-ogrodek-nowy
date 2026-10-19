# Makiety banerów i okien: źródła HTML (19.10.2026)

Tu są źródła obrazków z [`../wizualizacje/`](../wizualizacje/): propozycji nowych banerów, okien i czcionek.
To makiety, nie kod gry. W grze nic się nie zmienia, dopóki właściciel nie wybierze wariantów
(zob. [`Docs/Handoff/REKOMENDACJE_2026-10-19.md`](../../../Handoff/REKOMENDACJE_2026-10-19.md)).

## Jak obejrzeć

Otwórz w przeglądarce dowolny plik z `proto/` (wystarczy dwuklik, działa bez internetu).

| Plik | Co pokazuje |
|---|---|
| `proto/ogrod.html` | ekran ogrodu: teraz i propozycja |
| `proto/okno-kronika.html` | okno Kroniki: teraz i propozycja |
| `proto/okno-spizarnia.html` | Spiżarnia (dziś „Koszyk ogrodu”): teraz i propozycja |
| `proto/okno-urzadz.html` | Urządź: teraz i propozycja |
| `proto/okno-halina.html` | prośba Pani Haliny: teraz i propozycja |
| `proto/paski.html` | warianty: A pasek zadania, B karta rabatki, D komunikaty, drobiazgi w tym samym stylu |
| `proto/styl.html` | kolory spraw, trzy zestawy czcionek, zasady i inspiracje |

Ta sama propozycja jest na tablicy projektu „Banery i okna Ogródka” (przybliżanie, opisy wariantów na karteczkach;
otwiera się po zalogowaniu na koncie właściciela): https://claude.ai/artifact/Mh2YoVeuNooXgkor67xcNV

## Co jest w folderze

- `proto/ui.css`: wspólny styl makiet. Kolory spraw to klasy `k-ogrod`, `k-woda`, `k-plony`, `k-handel`,
  `k-kronika`, `k-urzadz` (wartości w tabeli kolorów w raporcie rekomendacji).
- `proto/img/`: grafiki z gry (ikony, kapsuły paska, paczki nasion, portret Haliny, tło ogrodu) i zrzuty stanu
  „teraz” (`przed-*.jpg`).
- `kit.py`: klocki makiet (ikony SVG, wstęga, pasek, karta, przyciski). `build.py`: ekran ogrodu, okna i warianty
  pasków. `build_styl.py`: kolory, czcionki i zasady. Python 3 bez dodatkowych bibliotek.
- `render.js`: zapis strony do PNG (Node.js + Playwright).
- `allfonts.css`, `fonts/`, `fonts2/`: czcionki Baloo 2, Nunito, Playpen Sans i Sour Gummy z Google Fonts
  (licencja SIL Open Font License 1.1), przycięte do łaciny z polskimi znakami.

## Jak zmienić i odświeżyć

1. Popraw `kit.py`, `build.py` albo `build_styl.py`.
2. W tym folderze uruchom `python3 build.py && python3 build_styl.py`. Strony w `proto/` zostaną nadpisane.
3. Obrazek PNG (opcjonalnie): raz `npm install playwright` i `npx playwright install chromium`, potem np.
   `node render.js proto/paski.html paski.png 1320 1570 1.25` (szerokość i wysokość okna, skala; zapisuje całą stronę).
