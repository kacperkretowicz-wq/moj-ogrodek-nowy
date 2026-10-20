---
name: ogrodek-skala-assetow
description: Sprawdza i poprawia skalę i jakość assetów gry „Mój Ogródek” — rozmiar postaci, zwierząt, owadów, narzędzi i roślin na mapie wg zdjęcia, rozdzielczość importu tekstur (przycięcie przez maxTextureSize, PPU rodzin sprite'ów) oraz grafikę postaci w stylu mapy (kontur, szwy, stawy). Użyj, gdy coś na mapie wygląda za duże lub za małe albo „z innej bajki”, przy dodawaniu nowego obiektu, postaci lub zwierzęcia na mapę, przy zmianie .meta tekstur oraz przy pytaniach o „skalę”, „proporcje” albo „rozmycie” grafik.
---

# Skala assetów na mapie (MapaOgrodu)

## Skąd bierze się skala

- Mapa to zdjęcie właściciela 1:1 (`ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy.png`, 941×1672).
  **1 piksel zdjęcia = 0,01 j. świata.** Tekstury mapy są w skali 3× (PPU 300), pipeline jest w `Tools/Mapa`.
- Zdjęcie nie ma ludzi ani zwierząt. Ich rozmiar wynika z obiektów w skali człowieka, zmierzonych na wzorcu x4
  (`wzorzec_mapy_ai_x4.png`, 1 j. = 400 px). Stałe są w `Assets/Scripts/Mapa/MapaSkala.cs`:
  - drzwi domów 0,28–0,40 j., ganek 0,54 j., okna 0,30 j., słupki płotu 0,21 j. → **4,95 m/j.** (mediana);
  - **dorosły 0,33 j.** (`WzrostDoroslego`). Postacie w scenie: Halina 0,34, Basia 0,31, Zdzisław 0,35;
  - **motyl 0,11 j. rozpiętości** (`RozpietoscMotyla`, 1/3 wzrostu postaci);
  - budynki na zdjęciu są ściśnięte, a rekwizyty (lada straganu 0,31 j., beczki) powiększone. Postać mierz drzwiami
    i płotem, po których chodzi, a nie ladą.
- Obiekty z ogrodu T02 (`MojOgrodekSprite`), np. konewka, krople, rośliny i motyl, przechodzą na mapę ze skalą rabat
  `MapaGra.Skala` (szerokość ziemi rabaty mapy / rabaty T02). To jest poprawne dla rzeczy związanych z rabatą
  (rośliny, konewka jako narzędzie gestu). Nie pasuje do fauny i postaci, które trzeba skalować osobno:
  `MapaNpc` do `wysokosc`, królik do 0,15 j. w `MapaZycie.DodajKrolika`, motyl przez `MapaSkala.DopasujSzerokosc`.

## Jak sprawdzić

1. **Import tekstur (offline, sekundy):**
   ```bash
   PYTHONUTF8=1 python Tools/Mapa/audyt_skali.py                  # mapa + ImportedEmber + Cozy + Characters
   PYTHONUTF8=1 python Tools/Mapa/audyt_skali.py Assets/Art/Mapa   # kod 1, gdy import przycina teksturę mapy
   ```
   `PRZYCIETA` oznacza dłuższy bok > `maxTextureSize`, więc Unity zmniejsza teksturę i sprite traci ostrość.
   Naprawa: rozmiar w `Tools/Mapa/unity.py` (`texture_meta(..., size=4096)`) **i** w `.meta` (wszystkie bloki
   `maxTextureSize`). `PPU_OBCE` oznacza PPU inne niż w rodzinie faz roślin. Znany przypadek: `*-weak` ma PPU 49
   przy fazach 100, a kompensuje to kod w `MapaGra` (bez masowej zmiany `.meta`).
2. **Rozmiar w świecie (Unity, PlayMode):** `MapaScenariusz.SprawdzSkaleSwiata` po kadrze `01-start` mierzy z granic
   sprite'ów wzrost każdej postaci i rozpiętość każdego motyla (ogrodu i kopii nad polem). Wynik jest w
   `<mapaPlayDir>/wynik.txt`, w liniach `Skala:`. Jak uruchomić: skill `ogrodek-unity-batch`.
3. **Na oko, na kadrze z gry:** porównaj na tym samym kadrze postać z drzwiami (~0,85–1,0 wysokości drzwi)
   i z płotem (~1,6×). Zwierzęta i owady mają być wyraźnie mniejsze od postaci, a motyl mniejszy od dojrzałej róży.
4. **Nowy pomiar na zdjęciu:**
   `python .claude/skills/ogrodek-skala-assetow/linijka.py <katalog_wyjscia> nazwa.png:x0,y0,x1,y1`
   (współrzędne w pikselach zdjęcia 1×). Tnie wzorzec x4 i rysuje kreski co 0,05 j. (dłuższe co 0,1 j.).
   Obejrzyj wynik (Read) i odczytaj wysokość obiektu.

## Jak poprawiać (zasady projektu)

- **Bez masowej zmiany skali, pivotów, PPU i parentów** (AGENTS.md). Skalę obiektu runtime ustawiaj w kodzie, który
  go tworzy (jak `MapaNpc.Zbuduj`, `MapaZycie.DodajMotyle`), względem stałych `MapaSkala`. Nie zmieniaj PPU plików.
- Wartości ze sceny (`wysokosc` NPC i podobne) zmieniaj **jednocześnie** w `Tools/Mapa/unity.py` (słownik `NPC`)
  i w `Assets/Scenes/Mapa/MapaOgrodu.unity` (te same linie). Pełna regeneracja `unity.py` nie odtwarza dziś repo.
- Chroniona scena `Assets/Scenes/MojOgrodekSprite.unity` (T02, SHA256 `a8d5597e…dfc50`) zostaje bez zmian. Skalę
  obiektów T02 na mapie zmieniaj po stronie mapy (`MapaGra.DopasujEfekty`).
- Po zmianie wzrostu postaci pamiętaj o trasach NPC: `Tools/Mapa/zycie.py` liczy zasłonięcia dla sylwetki
  `SYLWETKA = (15, 27)` px zdjęcia, czyli 0,26 j. Przy przebudowie tras ustaw ją na nowy wzrost.
- Każdą poprawkę skali potwierdź kadrem z gry obok zdjęcia i zapisz w `Docs/STAN_PROJEKTU.md`.
  Pomiary trzymaj w `Docs/Evidence/Skala-<data>/`.

## Grafika postaci w stylu mapy (od 21.10.2026)

- Źródła A5 (`Assets/ImportedEmber/a5-{basia,halina,zdzislaw}-*.png`, 160×160, PPU 100) zostają nietknięte. Używa ich
  chroniona scena T02. Na mapie `MapaNpc.Zbuduj` podmienia je na kopii postaci na sprite'y z arkusza
  `Assets/Resources/MapaPostacie/postacie_mapy.png` (te same nazwy, płótno 2×, PPU 200; `MapaPostacieMapy`).
- Arkusz robi `Tools/Mapa/postacie.py` (potrzebny `MAPA_REALESRGAN`, ok. 30 s). Robi ESRGAN x4plus-anime jak mapa,
  pogrubia kontur #5c3d2e do środka (kształt i szczeliny bez zmian), ociepla biele i dodaje światło z lewej u góry.
  Części mają zakładkę na stawach i dopełnienie pod częściami z przodu (kolejność T02: nogi < tułów < ręce < głowa).
  Części A5 dzielą postać bez zakładki, więc stare grafiki mają jasne szwy w spoczynku i dziury w ruchu.
- Dźwignie: `OBWODKA`, `NA_ZEWNATRZ`, `ZAKLADKA`, `DOMKNIECIE`, `DOPELNIENIE`, `KREM`, światło w `styl()`.
  Pierścień konturu na zewnątrz robi z postaci „naklejkę” i zalewa szczeliny przy rękach (wersja 1 odrzucona).
- Stawy w `MapaNpcSzkielet` są w pikselach płótna 160 (`Punkt` skaluje je przez `rect.width / 160`), a progi siatki
  w `MapaNpcSkora` liczy `MapaPostacieMapy.PikselA5`. Nowa grafika musi mieć to samo płótno (dowolne N×160) i pivot dół-środek.
- Kontrola w grze: linie `Styl:` w `wynik.txt` (części z arkusza), A/B źródło/skóra w scenariuszu szkieletów.
