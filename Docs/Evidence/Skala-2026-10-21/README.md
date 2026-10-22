# Skala assetów na mapie — 21.10.2026 (Claude, gałąź `claude/logika-skala`)

## Pomiar zdjęcia (`pomiary-zdjecia.jpg`)

Wzorzec x4 (`ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy_ai_x4.png`), 1 px zdjęcia = 0,01 j. świata.
Narzędzie: `.claude/skills/ogrodek-skala-assetow/linijka.py`.

| Obiekt na zdjęciu | j. świata | m w naturze | m/j. |
|---|---:|---:|---:|
| łukowe drzwi domu Haliny | 0,40 | 2,05 | 5,1 |
| drzwi domu gracza (spod daszku) | 0,30 | 2,0 | 6,7 |
| drzwi domku rybaka (m5) | 0,275 | 2,0 | 7,3 |
| ganek domu m12 | 0,54 | 2,5 | 4,6 |
| okno domu m12 | 0,30 | 1,3 | 4,3 |
| słupek płotu przy domu | 0,21 | 1,0 | 4,8 |
| lada straganu (m9), rekwizyt powiększony | 0,31 | 0,9 | 2,9 |

Mediana obiektów w skali człowieka (bez rekwizytów): **4,95 m/j.**, więc dorosły 1,65 m ≈ **0,33 j.**
(`MapaSkala.WzrostDoroslego`). Zdjęcie jest wygenerowane i nie trzyma jednej skali: budynki są ściśnięte, rekwizyty
powiększone, a słupki zagrody przy m8 mają ok. 0,35 j. Dlatego postać mierzymy drzwiami i płotem, przy których chodzi.

## Co było nie tak

- Postacie miały 0,25–0,28 j. Komentarz `MapaNpc` zakładał „drzwi ~0,2 j.”, a drzwi mają 0,28–0,40 j.
  Postać sięgała ok. 65% drzwi i mniej niż 1,5 płotu.
- Motyle (motyl ogrodu i 4 kopie nad polem kwiatów) dostawały skalę rabat ogrodu T02 (`MapaGra.Skala`) i nie były
  skalowane do mapy jak postacie i królik: ~0,26 j. rozpiętości, tyle co człowiek i więcej niż komin.
- Pasy lasu `las_dol`/`las_gora` (2823 px) importowały się z `maxTextureSize` 2048, czyli o 27% mniejsze
  (polana z Rabatami 13–14 leży na `las_dol`).

## Co zmieniono

- `Assets/Scripts/Mapa/MapaSkala.cs`: stałe pomiaru i `DopasujSzerokosc` (szerokość sprite'ów bez animowanej skali skrzydeł).
- Postacie ×1,25 z zachowaniem różnic wzrostu: Halina 0,34, Basia 0,31, Zdzisław 0,35 (`MapaOgrodu.unity` i `Tools/Mapa/unity.py`, słownik `NPC`).
  Chód skaluje się z długością nóg, więc postacie idą proporcjonalnie szybciej w j./s (0,054–0,095 zamiast 0,043–0,076).
- Motyl 0,11 j. rozpiętości (1/3 wzrostu postaci) w `MapaGra.DopasujEfekty` i `MapaZycie.DodajMotyle`. Trasa lotu
  zostaje w skali rabat. Najpierw było 0,09 j., ale na kadrze motyl ginął (ok. 12 px).
- Las importowany w 4096 (`Tools/Mapa/unity.py` i `.meta` obu pasów); ASTC 4×4 na Androidzie bez zmian.
- Kontrola w grze: `MapaScenariusz.SprawdzSkaleSwiata` (linie `Skala:` w `wynik.txt`) i offline `Tools/Mapa/audyt_skali.py`.

## Wyniki (lokalnie, Unity 6000.6.6f1 batchmode)

- EditMode: 409 / 326 PASS / 0 FAIL / 83 SKIP (jak przed zmianą).
- PlayMode pełny: 6/6 PASS (z motylem 0,09 j.). Po zmianie na 0,11 j. powtórzono `MapaGraTests` (3 przypadki): scenariusz mapy
  PASS (336 kontroli), nagrody FAIL tylko na progu czasu klatki Ogrodu (20,6 ms przy limicie 17,3 ms), gdy obok liczyły się
  moje skrypty Pythona. Powtórzony sam bez obciążenia: PASS (13,6 ms, w pierwszym przebiegu 15,0 ms). Limitów nie zmieniano.
- Pomiary w grze: Zdzisław 0,350 j., Basia 0,312, Halina 0,340, każdy z 5 motyli 0,110 j. (±0,5% od wzorca).
- Budżety bez zmiany limitów: Ogród max 69–73 draw calls (≤ 79), Mapa max 136–137 (≤ 139).
- `audyt_skali.py Assets/Art/Mapa`: 141 tekstur, 0 uwag (było: 2 przycięte pasy lasu).
- `przed-po.jpg`: kadry z tego samego scenariusza przed i po.

## Nie zrobione / do oceny

- Ocena wyglądu przez właściciela (czy postacie i motyl „siedzą” w kadrze). Dźwignie: `NPC` w `unity.py` + scena, `MapaSkala.RozpietoscMotyla`.
- Trasy NPC: `Tools/Mapa/zycie.py` liczy zasłonięcia dla sylwetki 0,26 j. (`SYLWETKA`). Trasy zostały, a wyższe postacie
  mogą częściej chować głowę za koroną drzewa. Przeliczyć przy najbliższej przebudowie tras.
- Telefon (T17) niedostępny; las 4096 zwiększa pamięć o ok. 2,2 MB (dwa pasy, ASTC 4×4).
