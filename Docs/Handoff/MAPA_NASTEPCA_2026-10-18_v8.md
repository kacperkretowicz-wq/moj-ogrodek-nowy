# Mój Ogródek — przekazanie V8 (18.10.2026, przerwane na prośbę właściciela)

> **Aktualizacja 18.10.2026 (kontynuacja):** finalna walidacja V8 wykonana (sekcja 5) i zapisana
> lokalnym commitem na `claude/mapa-wg-zdjecia` (bez pushu). Sekcje 1–4 opisują stan przed walidacją.

Worktree `C:/Users/Zdalny/Desktop/Nowy folder (4)/wt-mapa`, gałąź `claude/mapa-wg-zdjecia`,
HEAD `b5c0d80` (bez nowego commitu, bez pushu). Unity 6000.6.6f1, Built-in RP, batchmode.
**Wszystkie zmiany V8 są niezacommitowane** — finalna walidacja Unity po ostatnich zmianach
nie została wykonana. Kopia zmian: `Logs/MapaV8/` (`zmiany-sledzone.patch`, `nowe-pliki.txt`, `nowe-pliki.tgz`). Usunięte przez Unity `Assets/Resources/GDKEditionAutoGen*` przywrócono z HEAD — po każdym przebiegu Unity sprawdź, czy znów nie zniknęły.

Zastane i NIE nasze (nie stage'ować, nie resetować): 191 `.meta` W2 + `ProjectSettings/ProjectVersion.txt`
(zmodyfikowane), 8 nieśledzonych `Assets/Scenes/W2/Generated/shadow-*.meta`.

## 1. Co zrobiono i jak sprawdzono

| # | Zmiana | Pliki | Sprawdzone |
|---|---|---|---|
| 1 | **Podłoże odsłaniane ruchem** — przyczyna: wypełnienie pod obiektami z globalnej mediany klasy (jasna trawa) obok ciemnego kontekstu = kremowy pas 074. Nowe `buduj.odsloniecie()`: pas pod brzegiem kępy kontynuuje widoczny kontekst wokół całej kępy (bez własnych segmentów, pierścienia AA 2 px i granicznych tekseli innych obiektów), σ 1,5, 6 + 10 tekseli przejścia; osłona 36 tekseli przy górnej/dolnej krawędzi zdjęcia (szew `las.py`) | `Tools/Mapa/buduj.py`, `test_podloze.py`, `Fixtures/podloze074.npz`, `Docs/Evidence/Mapa/qa/podloze-odsloniecie/` | offline 4/4; ROI 074: pas przy płocie 135,3 → 107,7 (kontekst 75,2); rekonstrukcja max 0; `las_dol.png` bajtowo = HEAD. **Brak renderów Unity DiagnostykaKep po zmianie** |
| 2 | **Fizyczne sylwetki 086, 050/051, 052/053** — ustaleni właściciele (086: liście drzewa z przodu w 207, kamienie, brzeg rzeki; 050: czubek w liściastym 082, pień w krzewach; 052: pień w krzewach). Zamrożone maski 3x + guardy (id/box/skala/SHA źródła i maski/właściciele), najbliższy segment w masce, segmenty poza maską → podłoże, przycięta alfa sąsiadów, wspólna stopa, zamknięta kępa wiatru (`kepy.grupuj(..., zamkniete)`), integracja z QA wycięć | `Tools/Mapa/sylwetki.py`, `sylwetki.json`, `Sylwetki/*.png`, `wyciecia.py`, `kepy.py`, `buduj.py`, `qa_wyciecia.py`, `zycie.py`, `zaslony_tras.py`, `test_sylwetki.py`, `Fixtures/sylwetki086_050.npz`, `Docs/Evidence/Mapa/qa/sylwetki/` (`przeglad.py`, `fixture.py`, przeglądy PNG) | offline 6/6; pipeline PASS; QA wycięć `qa/wyciecia-po-v8`: 756 obiektów, 8 flag, 0 pominięć, 10 w podłożu, 0 niezgodności atlasu; zasłony Halina 4/Basia 5/Zdzisław 0; 407 kęp. EM 19/19 i PM (191 PASS) na tych assetach. **Brak renderów obu póz dotyku** |
| 3 | **Las 6 wzorców** — dodano `swierk_086/050/052` (z zatwierdzonych masek) do `SKLAD` obok `swierk_01/04/07`; pozycje/skale 447 drzew bez zmian | `sylwetki.biblioteka`, `biblioteka.py`, `las.py` | pipeline 3 PASS (rekonstrukcja max 0, 753 sprite, biblioteka 114, atlas lasu 1024×512); **bez Unity** |
| 4 | **Obrót NPC** — znak skali X zmienia się w połowie zwrotu, szerokość ≥ 0,58 (wcześniej przechodziła przez 0), uniesienie 3,5% z kompensacją stóp; zapis tylko root `Postac` (kości/Animator bez zmian) | `Assets/Scripts/Mapa/MapaNpc.cs`, `MapaScenariusz.SprawdzObrotNpc` | PM: zwrot w lewo PASS (min szer. 0,59, stopy ±0,07 teksela). Zwrot w prawo FAIL **z winy testu** (długa klatka po zapisie PNG → cały zwrot w jednej klatce); test poprawiony (2 klatki odstępu), **nie uruchomiony ponownie** |
| 5 | **T13 rdzeń na mapie** — jedna reguła `NativeGarden.NeedsWater` (dymek/ikony/strzałka/punkty; B1, B2), strzałka sadzenia na najszybszą dostępną roślinę (B4), jednorazowa stokrotka 25 s (`GardenPlantState.gift`, `UnityGardenSave.tutorialGift`, `GardenCultivationClock` → `GrowMinutes`), wskaźnik „Sprzedaj plony” nad prawdziwym Koszykiem/przyciskiem gdy brakuje 40 monet (B5), pomoc po 20 s bezczynności, Mądrość tylko za potrzebne podlanie i 0 za odsączenie (B3), ukryty „+2 rabatki” na mapie (B7) | `NativeGarden.cs`, `GardenCultivationClock.cs`, `Mapa/MapaGra.cs`, `MapaScenariusz.cs` | PM PASS: strzałka na stokrotkę, 52 gatunki bez przelania/pętli, prezent zapisany na dysku, sprzedaż 10→74 monet raz + zapis, wskaźnik znika, brak drugiego prezentu. Kontrola wieku stokrotki FAIL **z winy progu testu** (dojrzała w 39 s, próg wymagał > 60 s); poprawione na „< 120 s”, **nie uruchomione ponownie** |
| 6 | **Audyt responsywności** (PlayMode `AudytProporcji`): 1080×2340, 1080×1920, 720×1600, 1080×2340 z symulowaną safe area (66/132 px) + kadry Ogród/Mapa/zbliżenie; haki `NativeGarden.SafeAreaOverride`, `MapaRoot.UstawBezpiecznyObszar`; argument `-mapaPlayDir` | `MapaScenariusz.cs`, `NativeGarden.cs`, `MapaRoot.cs` | PM: wszystkie przyciski w ekranie i safe area, oddalenie w granicach tła (`qa/play-v8/proporcje*.png`, `proporcje.txt`). Cele dotyku: dymek 37 dp, Mapa/Ogród 42 dp, chip Kroniki 34 dp; tekst min. 9,1 dp. **Dodano przezroczyste strefy dotyku** dymka i Mapa/Ogród (`MapaRoot.StrefaDotyku`) + kontrolę ≥ 48 dp — **nie sprawdzone w Unity** |
| 7 | **Audyt gry** — macierz działa/prezentacja/brak/decyzja | `Docs/Evidence/Mapa/qa/audyt-gry/` | weryfikacja w kodzie |

Wydajność (PM v8-1, przed lasem 6 wzorców i strefami dotyku; PC, 180 klatek po 10 rozgrzewki):
Ogród 10,06 ms, draw mean 74,71 / min 72 / max 78 / last 77 (limit 79,35); Mapa 18,38 ms,
draw mean 128,55 / min 128 / max 129 (limit 139,15); 1572 SpriteRenderer. Limity +15% PASS,
ale Mapa ms wyższe niż V7 (14,865) — zmierzyć ponownie bez obciążenia w tle.

## 2. Co zostało do zrobienia (kolejność)

1. Pipeline 3 (z lasem 6 wzorców) zakończył się PASS 18.10 ok. 14:30 — powtórz go tylko, jeśli coś zmienisz w `Tools/Mapa`:
   `cd Tools/Mapa` i kolejno `buduj.py biblioteka.py las.py rabaty.py zycie.py unity.py podglad.py "podglad.py telefon" ui_podglad.py sprawdz_unity.py`
   (każdy z `PYTHONUTF8=1 python`). Wymagane: `WYNIK: PASS`, `roznica_max 0`, 753 sprite, 407 kęp.
   Bez `segmentuj.py`. Potem testy offline: `python -m unittest discover -s Tools/Mapa -p "test_*.py"` (oczek. 41 w Tools/Mapa + 7 z `Docs/Evidence/Mapa/qa/ai/test_maska.py` = 48; stan 18.10 po pipeline 3: 48/48 PASS) oraz `zaslony_tras.py` (4/5/0).
2. Unity, jeden operator, kolejno (sprawdź wcześniej, że żaden `Unity.exe` nie ma otwartego worktree):
   - EditMode → `Docs/Evidence/Mapa/qa/testy/v8-em-final.xml`,
   - PlayMode z `-mapaFilmDir Logs/MapaFilm-20261018-v8-final -mapaPlayDir Docs/Evidence/Mapa/qa/play-v8-final`,
   - `MapaNarzedzia.Wszystko -outDir Docs/Evidence/Mapa/unity-v8 -outFile Logs/ogrod-inspekcja-v8.txt -qaDir Docs/Evidence/Mapa/qa/po-v8`,
   - `MapaNarzedzia.DiagnostykaKep -qaDir Logs/MapaKepy-v8-final`.
   Komendy w sekcji 4. Analizuj XML i logi (MissingReference, NullReference, error CS, ShouldRunBehaviour), nie sam exit code.
3. Obejrzyj 1:1 pozy `base/prawo/lewo` dla 074, 086, 051(→050), 053(→052) z `Logs/MapaKepy-v8-final` obok V5 (`Logs/MapaKepy-v5`). Kryteria: brak kremowego pasa przy 074, brak liści/kamieni ruszających się z 086, czubek i pień 050/052 ruszają się z koroną, brak nieruchomych duchów obrysu. Skopiuj wybrane kadry/porównania do `Docs/Evidence/Mapa/qa/podloze-odsloniecie/unity-v8/` i `qa/sylwetki/unity-v8/`, uzupełnij README.
4. Filmy: `python Tools/Mapa/encode_video.py --frames Logs/MapaFilm-20261018-v8-final --output <NOWY katalog qa/filmy-v8>` oraz `qa_filmy.py --frames ... --output qa/filmy-podglad-v8 --npc-crop <po oględzinach>`; obejrzyj zwrot NPC klatka po klatce (szczególnie autonomiczne zawracanie i powitanie).
5. Pomiar wydajności z PM final (raport w `play-v8-final/wynik.txt`): Ogród ≤ 17,296 ms i ≤ 79,35 draw; Mapa ≤ 24,1385 ms i ≤ 139,15 draw (nie przesuwać limitów).
6. Porządek: po ostatnim Unity uruchom `python Tools/Mapa/unity.py` (odtwarza `.meta` mapy; Unity przeserializował ~111 `.meta` biblioteki), sprawdź `git status`, że zostały tylko zamierzone zmiany. Nowe pliki z LF → CRLF (sprawdź `file`): `Tools/Mapa/sylwetki.py`, `test_sylwetki.py`, `test_podloze.py`, `Docs/Evidence/Mapa/qa/**/README.md`, `przeglad.py`, `fixture.py`, `audyt-gry/*.md`, ten plik.
7. Dokumentacja: wpis w `Docs/STAN_PROJEKTU.md` (na górze), `Tools/Mapa/README.md` (sekcje: podłoże odsłaniane, sylwetki, las 6 wzorców, testy 34+7), uzupełnij ten plik wynikami final.
8. Commit lokalny na `claude/mapa-wg-zdjecia` (bez pushu), `git add` wyłącznie wskazanych ścieżek (bez `-A`): `Tools/Mapa/`, `Assets/Scripts/`, `Assets/Art/Mapa/`, `Assets/Scenes/Mapa/`, `Docs/` (bez W2 i ProjectVersion). Opcjonalnie build Android offline (kopia ProjectSettings przed i bajtowe przywrócenie po).

## 3. Świadomie pozostawione / decyzje właściciela

- Miejsca płatne bez funkcji (m05, m08, m09, m12, szklarnia-3) nadal pobierają monety — decyzja: „Wkrótce” bez zakupu czy funkcja (T21/T22/T29). Nie zmieniano, by nie odbierać kupionych miejsc.
- Kronika stoi od rozdziału 3 (`decor`/`animals` bez źródła postępu) — decyzja, czym je zastąpić.
- HUD starego ogrodu: chip Kroniki 34 dp, tekst „pkt opieki” 9 dp — do karty doku/HUD (T10), nie zmieniano.
- Pary 17–24 (mapa ma 16 rabat) — decyzja.
- Liściaste 051/053 i inne kępy poza 074/086/050/052 nie są poprawione; brak flagi ≠ odbiór.
- Telefon, haptyka, odsłuch, ASTC — nie testowane.

## 4. Komendy Unity (Git Bash)

```bash
U="/c/Program Files/Unity/Hub/Editor/6000.6.6f1/Editor/Unity.exe"
P='C:\Users\Zdalny\Desktop\Nowy folder (4)\wt-mapa'
"$U" -batchmode -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\v8-em-final.log" -runTests -testPlatform EditMode -testFilter "MapaOgroduTests;T02ProtectedGardenTests;MapaAndroidPermissionsTests;MapaAudioPreferencesTests" -testResults "$P\\Docs\\Evidence\\Mapa\\qa\\testy\\v8-em-final.xml"
"$U" -batchmode -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\v8-pm-final.log" -runTests -testPlatform PlayMode -testFilter MapaGraTests -testResults "$P\\Docs\\Evidence\\Mapa\\qa\\testy\\v8-pm-final.xml" -mapaFilmDir "Logs/MapaFilm-20261018-v8-final" -mapaPlayDir "Docs/Evidence/Mapa/qa/play-v8-final"
"$U" -batchmode -quit -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\v8-qa-final.log" -executeMethod Ember.Mapa.Edytor.MapaNarzedzia.Wszystko -outDir "Docs/Evidence/Mapa/unity-v8" -outFile "Logs/ogrod-inspekcja-v8.txt" -qaDir "Docs/Evidence/Mapa/qa/po-v8"
"$U" -batchmode -quit -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\v8-kepy-final.log" -executeMethod Ember.Mapa.Edytor.MapaNarzedzia.DiagnostykaKep -qaDir "Logs/MapaKepy-v8-final"
```

Dowody pierwszego przebiegu V8 (zachować, także nieudane): `qa/testy/v8-em-1.xml` (19/19),
`qa/testy/v8-pm-1.xml` (FAIL 4 — opis wyżej), `qa/play-v8/` (kadry, `wynik.txt`, `proporcje.txt`),
`Logs/MapaFilm-20261018-v8/`, `qa/wyciecia-po-v8/`.

## 5. Wyniki finalne V8 (18.10.2026, kontynuacja)

Stan wejścia zgodny z sekcją 1: HEAD `b5c0d80`, diff tekstowy bajtowo = `Logs/MapaV8/zmiany-sledzone.patch`
(21 plików; PNG/scena są wyjściem pipeline), te same nowe pliki. Pipeline nie był powtarzany — od PASS
z 14:30 nie zmieniono nic w `Tools/Mapa` ani `Assets/Scripts`. Unity tylko batchmode na worktree, jeden
operator; żaden Edytor nie był otwarty (tylko Hub i `unity.exe serve`).

| Zakres | Wynik | Dowód |
|---|---|---|
| Testy offline | 41/41 (`Tools/Mapa`) + 7/7 (`test_maska.py`) = 48/48 PASS; zasłony Halina 4 / Basia 5 / Zdzisław 0 | konsola sesji |
| EditMode | 19/19 PASS, 58,05 s; log: 0 MissingReference / NullReference / error CS / ShouldRunBehaviour / Shader error | `qa/testy/v8-em-final.xml`, `Logs/UnityBatch/v8-em-final.log` |
| PlayMode | 1/1 PASS, 185,19 s NUnit, scenariusz 180,05 s, **198 PASS / 0 FAIL**; log jw. 0 błędów (jedyne „Exception” to nazwa metody w stosie) | `qa/testy/v8-pm-final.xml`, `qa/play-v8-final/wynik.txt`, `Logs/UnityBatch/v8-pm-final.log` |
| Obrót NPC (poprawiony test) | zwrot w prawo i w lewo PASS dla Zdzisława, Basi i Haliny: min. szerokość 0,59, stopy ±0,00–0,02 teksela | `wynik.txt` w. 115–120 |
| Prezent-stokrotka (poprawiony próg) | dojrzała żywym zegarem w 40 s (< 120 s; zwykła 15 min) PASS | `wynik.txt` w. 195 |
| Strefy dotyku | dymek i Mapa/Ogród ≥ 48 dp: 58 dp (1080×2340), 52 dp (1080×1920), 59 dp (safe area) PASS; 720×1600 poza kontrolą — tam najmniejsze cele HUD 29–43 dp | `wynik.txt`, `play-v8-final/proporcje.txt` |
| Wydajność PC (180 klatek po rozgrzewce) | Ogród 10,260 ms (≤ 17,296), draw mean 74,26 / min 72 / max 76 (≤ 79,35); Mapa 14,689 ms (≤ 24,1385), draw 128/128/128 (≤ 139,15); 1570 SpriteRenderer — 4 bramki PASS bez zmiany limitów. Mapa ms wróciła do poziomu V7 (14,865; V8-1 18,38 było pod obciążeniem) | `wynik.txt` w. 161–168 |
| `MapaNarzedzia.Wszystko` | 27 PNG + `qa.txt` (ton 0,25), 4 JPG; log 0 błędów | `qa/po-v8/`, `unity-v8/`, `Logs/UnityBatch/v8-qa-final.log` |
| `DiagnostykaKep` | 9 kęp × 3 pozy + `kepy.txt`; 086 = [198, 086, 089] (bez 207), 050 = [051, 050], 052 = [052, 053]; liściaste 026 bez wspólnej kępy (jak wcześniej); log 0 błędów | `Logs/MapaKepy-v8-final/` |
| Oględziny 1:1 póz vs V5 | 086/050/052: **0 pikseli obcego ruchu**, czubek i pień 050/052 jadą z koroną (PASS). 074: pas przy płocie ciemniejszy (lewo ΔL 38,5 → 15,1; wiersze jaśniejsze o > 25: 144 → 66), ale **nadal widoczny** jako gładki pas khaki — częściowo. Duchy obrysu krótsze i rzadsze (np. 050 prawo 482 → 114 px), ale **widoczne** (050 lewy dół, 052 między 048 a 052, 086 brzeg rzeki) — niespełnione w pełni | `qa/podloze-odsloniecie/unity-v8/`, `qa/sylwetki/unity-v8/` (+ README obu katalogów) |
| Filmy | 4 × WebM VP8 1080×2340, po 90 zdekodowanych klatek; tempo zgodne tylko w 02 (śr. 33,33 ms, max 35,51); 01/03/04 odchylenia capture (max 74,7–80,1 ms) — nie jest to pomiar płynności | `qa/filmy-v8/*.json` |
| Zwrot NPC klatka po klatce | klip 02 (Halina): chód 0–54 w jednym kierunku (autonomicznego zawracania w tym klipie nie było — potwierdza je tylko kontrola PM), powitanie 55, zmiana strony między kl. 59 a 60 bez wąskiej pozy (V7: bardzo wąska kl. 12). Cienkie jasne szwy części postaci na fartuchu (kl. 52–56) są też w V7 — nie regresja V8 | `qa/filmy-podglad-v8/02-zwrot-52-67-3x.png`, `02-zwrot-v7-50-65-3x.png`, `02-nogi-1to1.png` |
| Porządek | PlayMode znów usunął `Assets/Resources/GDKEditionAutoGen*` → przywrócone z HEAD po ostatnim Unity; `unity.py` odtworzył ~140 `.meta` przeserializowanych przez Unity; scena SHA256 `10026f58…` bez zmian; W2 i `ProjectVersion.txt` nietknięte (mtime sprzed przekazania); nowe md/py na CRLF | `git status` przed commitem |

Ostrzeżenia ładowania jak w V7: EventSystem ×2 i AudioListener ×1 przy addytywnym silniku.

### Ograniczenia po walidacji

- Grafika **nie jest odebrana**: pas odsłonięcia 074 i krótkie duchy obrysu 050/052/086 pozostają
  widoczne w 1:1; kolejna praca to pierścień wykluczeń/AA w `buduj.odsloniecie()` dla tych brzegów
  oraz sylwetki liściastych 051/053 i pozostałych kęp.
- Kontrola 48 dp nie obejmuje 720×1600 (tam HUD 29–43 dp), chip Kroniki 34 dp i tekst „pkt opieki”
  9,1 dp (8,0 dp przy 720 px) — do karty HUD (T10).
- Telefon, haptyka fizyczna, odsłuch, ASTC i FPS urządzenia — nie testowane. Build Android nie był
  powtarzany w tej sesji.
- Decyzje właściciela z sekcji 3 bez zmian.
