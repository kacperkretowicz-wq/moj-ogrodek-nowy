# Dowody — mapa 1:1 wg zdjęcia (17.10.2026)

Obrazy powstały z tych samych assetów i pozycji co scena Unity (`Tools/Mapa/podglad.py`),
nie jest to render Unity (Edytora nie uruchamiano).

- `porownanie.png` — zdjęcie | złożenie z 763 sprite'ów | bez konstrukcji (dowód, że obiekty są osobne).
- `roznica.json` — złożenie vs zdjęcie (2×): średnia różnica 0, maksimum 0 (6,29 mln pikseli).
- `zlozenie.png` — pełne złożenie 1882×3344.
- `ekran-gracza.png`, `ekran-gracza-ui.png` — kadr startowy „Ogród” 1080×2340 (z nakładką UI).
- `mapa-telefon.png`, `mapa-telefon-ui.png` — cała mapa na 1080×2340 (las nad i pod zdjęciem).
- `telefony-mapa.png` — mapa na 1080×2340 i 1080×1920.
- `swiat-z-lasem.png` — cały świat (zdjęcie + pasy lasu).

## Unity (17.10.2026, wieczór) — sprawdzone w Unity 6000.6.6f1, batchmode

- `unity/unity-{ogrod,mapa}-{1080x2340,1080x1920}.jpg` — render kamery mapy w Edytorze (`MapaNarzedzia.Renderuj`),
  `unity/compare-*.png` — ten sam kadr zdjęcia | render Unity, `unity/porownanie.json` — średnia różnica 3,4–6,2/255 (skalowanie).
- `play/01…09-*.png` — kadry z gry (PlayMode `MapaGraTests`, ekran 1080×2340 z HUD, zapisane w połowie rozdzielczości):
  start, sucha rabata i dymek akcji, podlewanie konewką, po podlaniu, dojrzała, zbiór, zakup Rabat 7–8 (tabliczka ze znakiem),
  deszcz, cała mapa. `play/wynik.txt` — 26 kontroli scenariusza gracza.
- `rabaty-wnetrza.png` — wnętrza 14 rabat i miejsca roślin (`Tools/Mapa/rabaty.py`).
- `trasy-npc.png` — trasy Haliny, Basi i Pana Zdzisława po ścieżkach zdjęcia oraz kominy (`Tools/Mapa/zycie.py`).
