# Przekazanie dla następnego agenta — mapa „Mój Ogródek” jako ekran gry (stan 17.10.2026, noc)

> Czytaj w tej kolejności: `AGENTS.md` → ten plik → `Docs/Handoff/MAPA_SESJA_2026-10-17.md` (komendy, zasady pracy
> z Unity na tym PC) → `Docs/Handoff/MAPA_PRZEKAZANIE.md` (architektura, pliki) → `Tools/Mapa/README.md` (pipeline)
> → najnowsze wpisy 17.10 w `Docs/STAN_PROJEKTU.md`. Obejrzyj obrazy: `ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy.png`,
> `Docs/Evidence/Mapa/play/01-start.png`, `09-mapa.png`, `13-polana-kupiona.png`, `Docs/Evidence/Mapa/telefon/p30pro-wynik.png`.

## 0. Najważniejsze w 10 zdaniach

1. Gra startuje na scenie `Assets/Scenes/Mapa/MapaOgrodu.unity`: mapa = zdjęcie właściciela rozłożone na 763 obiekty Unity
   + las dorysowany nad/pod zdjęciem; logika gry (NativeGarden) jest wczytywana addytywnie ze sceny `MojOgrodekSprite`.
2. Scenę i `.meta` mapy generuje **wyłącznie** pipeline Pythona `Tools/Mapa` (`wszystko.py`, ~5 min). Nie edytuj sceny ręcznie.
3. Od tej sesji źródłem pikseli jest **zdjęcie wyostrzone AI 4×** (`wzorzec_mapy_ai_x4.png`, Real-ESRGAN), assety w **skali 3×** (PPU 300).
4. Obiekty mają **czyste wycięcia** (`Tools/Mapa/wyciecia.py`) — trawa/droga doklejone do roślin wracają do podłoża.
5. Kolory mapy są **stonowane o 25%** w shaderach (`_MapaOdbarwienie`, suwak `MapaWiatr.odbarwienie`) — prośba właściciela (20–30%).
6. Postacie (Halina, Basia, Zdzisław) chodzą po **wygładzonych trasach omijających zasłony**, z cieniem i płynnym ruchem.
7. Rabaty 13–14 stoją na **leśnej polanie pod zdjęciem** (tabliczka 13, miejsce `m13`) — zdjęcie nie miało na nie miejsca.
8. Unity 6000.6.6f1 jest na tym PC (moduły Web + **Android**). Wszystko sprawdzane w **batchmode na worktree**; EditMode 11/11, PlayMode 35/35 PASS.
9. Telefon właściciela: **HUAWEI P30 Pro** — stara grafika (2×) chodziła **stałe 60 FPS**; **nowej grafiki (3×) na telefonie jeszcze nie zmierzono**.
10. Nic nie jest wypchnięte ani scalone. Gałąź `claude/mapa-wg-zdjecia`, worktree `C:\Users\Zdalny\Desktop\Nowy folder (4)\wt-mapa`.

## 1. Właściciel i zasady (nie łam ich)

- Kacper — pisze po polsku, krótko; daje szerokie zgody, oczekuje **gotowego, sprawdzonego efektu**, ocenia głównie **wygląd**
  (porównuje z obrazami). Chce grafiki „jak topowe gry” (w dokumentacji projektu wzorce to Hay Day i Township): ostro, z detalami,
  responsywnie (wszystko reaguje na dotyk), kolory spokojniejsze niż na zdjęciu.
- `AGENTS.md`: nie przejmuj żywego Edytora właściciela (bez `editor_focus`, klikania okien, UAC); testy/buildy tylko w batchmode na
  worktree; bez pushu na `main`, bez merge; PR do `main` dopiero z zielonym CI; **nie instaluj pakietów i nie wydawaj kredytów bez
  wyraźnej zgody** (moduł Android i Real-ESRGAN miały zgodę właściciela 17.10); rośliny/owoce bez twarzy, kontur #5c3d2e;
  chronione T02: 6 rabat, 36 kwiatów, stół Basi w `MojOgrodekSprite` (testy `T02ProtectedGardenTests`); Built-in RP, bez URP.
- Zawsze pisz, co **sprawdzone w Unity**, co **na telefonie**, a co **tylko offline**. Po każdym kroku docs + commit na gałęzi.

## 2. Co zrobiono w tej sesji (17.10, wieczór–noc) — commity

| Commit | Zakres |
|---|---|
| `389aa28` | Rabaty 13–14 na leśnej polanie (`Tools/Mapa/polana.py`, pole `polana` i miejsce `m13` w `obiekty.json`, tabliczka „13” z tabliczki 4 + czcionka Baloo 2); `MapaBudowniczy` → menu „Przebuduj scenę (Tools/Mapa)” uruchamia pipeline Pythona (usunięta natywna odbudowa, która nadpisywała scenę bez logiki gry); render w Unity potwierdził poprawki górnego pasa lasu i panelu miejsca |
| `14ca880` | Build Android do pomiaru FPS: `Assets/Editor/Mapa/MapaBuildAndroid.cs` (IL2CPP, ARM64, release, define `MAPA_POMIAR_FPS`, pakiet `com.emberisles.mojogrodek`), `Assets/Scripts/Mapa/MapaPomiarFps.cs` (fazy Ogród / Mapa / deszcz / przesuwanie; FPS, p50/p95/p99, klatki > 20 ms; logcat `MAPA_FPS`, plik `pomiar-fps.txt`, tekst na ekranie) |
| `b5c636b` | Pomiar na P30 Pro (stara grafika 2×): 60,5 FPS we wszystkich fazach, p99 16,5–17 ms, klatki > 20 ms ≤ 0,1% (`Docs/Evidence/Mapa/telefon/`) |
| `e5efe54` | **Grafika:** AI 4× + skala 3×, czyste wycięcia, atlas 2×4096² ułożony według wiersza rysowania, ASTC 4×4 na telefonach, ton −25% (nowy shader `Mapa Ton`), nowy chód i trasy postaci, reakcje na dotyk, rośliny rabat −15% |
| (ten commit) | to przekazanie + `Tools/Mapa/telefon_pomiar.sh` (automat pomiaru na telefonie) + `Tools/Mapa/zaslony_tras.py` (raport zasłonięć postaci) |

### Szczegóły grafiki (commit `e5efe54`)

- **Ostrość.** Zdjęcie 941×1672 powiększane klasycznie było miękkie. Real-ESRGAN `realesrgan-x4plus-anime` (oficjalne wydanie
  xinntao/Real-ESRGAN v0.2.5.0, `realesrgan-ncnn-vulkan-20220424-windows.zip`, SHA-256 `abc02804…802d`, BSD-3, ~45 MB) rozpakowane
  **poza repo**: `C:\Users\Zdalny\Desktop\Nowy folder (4)\narzedzia\realesrgan\rozpakowane`. Wynik 3764×6688 w repo (LFS):
  `ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy_ai_x4.png`; odtworzenie: `Tools/Mapa/wyostrz.py` (env `MAPA_REALESRGAN`).
  Porównanie modeli: `animevideov3` miękki, `x4plus-anime` najostrzejszy (wybrany); drobne kwiaty wychodzą „malarskie”.
- **Skala 3×.** `common.py`: `SCALE = 3`, `PPU = 100 * SCALE`, `OBRAZ = WORK / 'wzorzec_3x.png'`, `upscale()` czyta źródło AI.
  Poprawione miejsca z zaszytym 2× w `rabaty.py`, `zycie.py`, `podglad.py`, `biblioteka.py`, `las.py`. Test EditMode sprawdza PPU 300.
- **Atlas** 2 strony 4096²; strony przydzielane według wiersza rysowania (`buduj.py`), bo przemieszane strony dawały 447 draw calls
  na całej mapie (po poprawce 121; kadr Ogród 69 — jak przed zmianą). Podłoże 2823×5016 (`maxTextureSize 8192`).
- **Kompresja**: `unity.py → platform()` — Android/iOS ASTC 4×4 (`textureFormat 48`, `overridden 1`); wcześniej RGBA32 bez kompresji.
- **Czyste wycięcia** `wyciecia.py`: histogramy Lab (widoczna trawa/droga vs wnętrza obiektów ≥ 3 px od brzegu), próg log-ilorazu
  `PROG = 1.2`, kandydaci połączeni z brzegiem obiektu wracają do podłoża; limit utraty `MAKS_UDZIAL` 0,92 (roślinność) / 0,6
  (konstrukcje). Wynik: 677 obiektów, ~17% pikseli obiektów oddane podłożu, 22 pominięte. Typy: segmentacja + `plot, tabliczka,
  drogowskaz, ul, lawka, kamien, doniczka, beczki, skrzynie, wiadro`; nie ruszane: rabaty, pole kwiatów, szkło, woda, budynki.
  Złożenie warstw nadal = obraz co do piksela (`Docs/Evidence/Mapa/roznica.json` max 0). `buduj.py` zapisuje też `WORK/etykiety_czyste.npy`.
- **Ton**: globalne `_MapaOdbarwienie` w `Assets/Shaders/MapaWiatr.shader`, `MapaStrumien.shader` i nowym `MapaTon.shader`
  (podłoże, runo lasu, ziemia i rośliny rabat, kopie postaci, efekty życia — `MapaWiatr.Tonuj(go)`). Nieustawione = bez zmian.
  `unity.py → ODBARWIENIE = 0.25`. Tekstury trzymają kolory zdjęcia → ton stroi się suwakiem bez przebudowy.
- **Postacie** (`MapaNpc.cs`): Chaikin ×3 na trasie A*, ruch po długości łuku, ruszanie/hamowanie ~0,35 s, obrót z histerezą
  (patrzy 6 cm przed siebie, próg 1,2 cm), krok ~1,7/s z lekkim rozciągnięciem, miękki cień (osobny obiekt, nie podskakuje).
  **Znikanie** miało przyczynę w trawie/drodze wewnątrz sprite'ów drzew; po wycięciach + koszcie zasłonięcia w A* (`zycie.py → zaslony`)
  punkty tras z > 25% zasłoniętej sylwetki: 132 → 9 (zostały ~27% przy prawdziwym krzaku przy szopie). Raport: `zaslony_tras.py`.
- **Dotyk** (`MapaDotyk.cs`, `MapaZycie.cs`): drzewo — potrząśnięcie + liście (iglaste ciemne, liściaste zielone, kwitnące płatki);
  budynki/skrzynie/ule/łódka/szklarnie — sprężyste bujnięcie + kurz (panel miejsca otwiera się jak dotąd); woda — dwa kręgi.
  Pule obiektów, bez alokacji w `Update`.
- Rośliny gry na rabatach mapy ×0,85 (`unity.py`, `skala ... * 0.85`) — mieściły się źle w skrzyniach.

### Wyniki (sprawdzone w Unity, batchmode, platforma Android)

- EditMode `MapaOgroduTests` 5/5 + `T02ProtectedGardenTests` 6/6; „Sprawdź assety” PASS (766 obiektów: 763 + 3 polany, 14 miejsc).
- PlayMode `MapaGraTests` PASS — 35 kontroli (`Docs/Evidence/Mapa/play/wynik.txt`, kadry 01–13).
- Edytor (nie telefon): kadr Ogród 15,0 ms / 69 draw calls, mapa 21,0 ms / 121 draw calls, 1649 SpriteRendererów.
- APK pomiarowy z nową grafiką zbudowany (`C:\Users\Zdalny\Desktop\Nowy folder (4)\builds-android\MojOgrodek-pomiar-fps.apk`,
  build 6,9 min) i **zainstalowany** na P30 Pro, ale **pomiar się nie odbył** — telefon po instalacji przełączył USB w tryb HiSuite
  (bez ADB i bez pamięci MTP). Właściciel zdecydował: telefon później.

## 3. Jak pracować na tym PC (sprawdzone komendy i pułapki)

```bash
U="/c/Program Files/Unity/Hub/Editor/6000.6.6f1/Editor/Unity.exe"; P="C:\\Users\\Zdalny\\Desktop\\Nowy folder (4)\\wt-mapa"
# pipeline (z Tools/Mapa): całość albo kroki od buduj.py (segmentacja się nie zmienia)
cd Tools/Mapa && PYTHONUTF8=1 python wszystko.py
for s in buduj.py biblioteka.py las.py rabaty.py zycie.py unity.py podglad.py "podglad.py telefon" ui_podglad.py sprawdz_unity.py; do PYTHONUTF8=1 python $s; done
# Unity (w tle, z run_in_background; jeden Unity naraz na projekt)
"$U" -batchmode -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\em.log" -runTests -testPlatform EditMode -testFilter "MapaOgroduTests;T02ProtectedGardenTests" -testResults "$P\\Logs\\UnityBatch\\em.xml"
"$U" -batchmode -quit -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\r.log" -executeMethod Ember.Mapa.Edytor.MapaNarzedzia.Wszystko -outDir Docs/Evidence/Mapa/unity -outFile Logs/ogrod-inspekcja.txt
"$U" -batchmode -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\pm.log" -runTests -testPlatform PlayMode -testFilter MapaGraTests -testResults "$P\\Logs\\UnityBatch\\pm.xml"
"$U" -batchmode -quit -buildTarget Android -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\android.log" -executeMethod Ember.Mapa.Edytor.MapaBuildAndroid.PomiarFps
# telefon (Git Bash): automat — czeka na adb, instaluje, mierzy, robi zrzuty
bash Tools/Mapa/telefon_pomiar.sh
ADB="/c/Program Files/Unity/Hub/Editor/6000.6.6f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe"
MSYS_NO_PATHCONV=1 "$ADB" pull /sdcard/Android/data/com.emberisles.mojogrodek/files/pomiar-fps.txt .
"$ADB" exec-out screencap -p > zrzut.png
```

Pułapki (każda kosztowała czas):
- **Git Bash psuje heredoc** z polskimi cudzysłowami „” i backslashami — łatki pisz narzędziem Write do pliku `.py` w scratchpadzie
  i uruchamiaj (`chr(92)` zamiast `'\\'`). Pliki z CRLF łataj z zachowaniem końców linii (wzór: wczytaj bajty, `replace('\r\n','\n')`, łatka, z powrotem).
- **PowerShell 5.1** czyta `.ps1` bez BOM jako ANSI — skrypty `.ps1` pisz w samym ASCII.
- **Unity normalizuje `.meta`** przy imporcie i podbija `ProjectVersion.txt`, usuwa `Assets/Resources/GDKEditionAutoGen`, zmienia
  `Assets/Scenes/W2/Generated/*.meta`; build Android zapisuje do `ProjectSettings.asset` jawne wartości domyślne. Przed commitem:
  `git checkout -- ProjectSettings Assets/Scenes/W2/Generated Assets/Resources/GDKEditionAutoGen.meta Assets/Resources/GDKEditionAutoGen`
  i `cd Tools/Mapa && python unity.py` (przywraca postać `.meta` z pipeline'u), potem `sprawdz_unity.py`.
- `Library` worktree jest teraz na platformie **Android** (testy działają; przełączenie platformy = reimport kilkanaście minut).
  Pierwszy build IL2CPP trwał 34 min, kolejne 4–7 min. Build Unity **restartuje serwer adb** → telefon może znów prosić o zgodę.
- **Huawei P30 Pro**: po instalacji przez USB wraca do trybu HiSuite (napęd D: „HiSuite”, brak ADB i pamięci). Naprawa po stronie
  telefonu: Opcje programisty → wyłącz/włącz „Debugowanie USB” (+ „Zezwalaj na debugowanie ADB w trybie tylko ładowania”),
  Zabezpieczenia → wyłącz „Zezwalaj HiSuite na używanie HDB”, kabel od nowa, „Przesyłanie plików”, zatwierdź okno RSA.
  Huawei APS renderuje grę w **720×1560** (rozpoznaje ją jako grę: `sys.aps.game.pkgname`) — tak widzi ją gracz na Huawei.
- Zatrzymując przebieg w tle (TaskStop) sprawdź `Get-CimInstance Win32_Process -Filter "Name='Unity.exe'"` — zabijaj tylko procesy
  z `wt-mapa` i `-batchmode` w linii poleceń (proces `unity.exe serve` to Hub, nie ruszaj).
- Sesje Claude nie mają serwera **Unity MCP**; pracuje się przez Unity CLI (`C:\Users\Zdalny\AppData\Local\Unity\bin\unity.exe`) i batchmode.
  Jeśli potrzebny żywy Edytor — osobny na worktree (`unity open`), nigdy Edytor właściciela.

## 4. Stan, ryzyka i rzeczy niesprawdzone

1. **Nowa grafika nie była na telefonie** — nie wiadomo: FPS (tekstury 3× ASTC; w Edytorze kadr Ogród wolniejszy 9,8 → 15 ms),
   pamięć (2×4096² + 2823×5016 ASTC 4×4 ≈ 60–70 MB z mipmapami), czas wczytania, artefakty ASTC na krawędziach.
2. **Pocięte drzewa**: roślinność to ~650 segmentów SLIC — duże drzewo bywa kilkoma obiektami. Każdy kołysze się od **własnego** pivota
   z **losową** fazą (`MapaWiatr.Faza` = hash pozycji) → możliwe „rozrywanie” korony na wietrze. Nie zweryfikowane wizualnie (to było
   następne zadanie, przerwane). To prawdopodobnie część „źle wyciętych” rzeczy, o których mówił właściciel.
3. Artefakty AI: drobne kwiaty „malarskie”, pojedyncze dziwne plamy (np. fiolet w koronie przy domu gracza). Tabliczki z cyframi ostre.
4. 22 obiekty pominięte przez wycięcia (za duża strata) i budynki nieczyszczone — mogą mieć kawałki podłoża (np. ganki).
5. Postacie nie mają klatek chodu (oryginalne Animatory mają tylko „Greet” i czynności) — chód jest proceduralny.
6. Ekonomia materiałów (deski/kamienie/sznurki): z miejsc mapy potrzebują ich tylko `parcela-2` (Łąka sąsiadki: 3 deski, 2 kamienie,
   1 sznurek) i `pasieka` (po premierze). W grze nie ma źródła materiałów — **decyzja właściciela** przed kodem.
7. Plik 35 MB w LFS (`wzorzec_mapy_ai_x4.png`) — przed PR sprawdź limity LFS i CI (CI: Linux, Unity 6000.6.5f1).

## 5. Co ja bym zrobił dalej — kolejność i jak

### A. Telefon (pierwsze, 30 min)
`bash Tools/Mapa/telefon_pomiar.sh` przy podłączonym, odblokowanym telefonie (bateria > 50%). Porównaj `pomiar-fps-p30pro-v2.txt`
ze starym (60,5 FPS). Dodatkowo: `"$ADB" shell dumpsys meminfo com.emberisles.mojogrodek` (pamięć), zrzuty w kadrze Ogród, Mapa
i przy maksymalnym przybliżeniu; obejrzyj krawędzie (ASTC). Jeśli < 60 FPS: (1) ASTC 5×5/6×6 dla podłoża, (2) las w kilku dużych
pre-renderowanych pasach zamiast 447 sprite'ów (las i tak tylko się kołysze), (3) mniej kropli deszczu, (4) podłoże w 2 kafelkach ≤ 4096.
Dopisz do `MapaPomiarFps` czasy pracy wątków (`FrameTiming.cpuMainThreadFrameTime`, `cpuRenderThreadFrameTime`) — dziś CPU zawiera
czekanie na vsync, a Mali/Vulkan nie podaje GPU.

### B. Spójne kołysanie drzew (największy zysk na „wycięciach”, 2–3 h)
1. W `buduj.py`/`segmentuj.py` zgrupuj segmenty roślinności w drzewa: graf sąsiedztwa obiektów `zrodlo == 'segmentacja'`
   (długość wspólnej granicy / obwód > ~0,15 i podobny odcień w Lab) → union-find → „kępa”. Dla kępy: podstawa = najniższy punkt
   (pień), faza = wspólna.
2. Zapisz w `uklad.json` pola `podstawa_wiatru` (y świata pnia kępy) i `faza_kepy`; `unity.py` przekazuje je do `MapaObiekt`
   (nowe pola), `MapaWiatr.Koduj` koduje **podstawę kępy** zamiast własnego pivota i fazę kępy → kawałki jednej korony kołyszą się razem.
3. Faza dodatkowo jako gładka funkcja położenia (fala wiatru przechodząca przez mapę, np. `sin(0.6x + 0.25y + t)`), a nie hash —
   sąsiednie drzewa ruszają się podobnie, jak w porywie wiatru.
4. Sprawdź wizualnie: dwa kadry w odstępie 0,3 s, różnica pikseli — „rozdarcia” widać jako ostre krawędzie w obrazie różnicy.

### C. Przegląd wycięć region po regionie (2 h)
Narzędzie QA (skrypt jak `wyciecia.py` + podgląd): obiekty na magencie dla każdego miejsca (ogród, 1, 4, 5, 8, 9, 10, 12, 15, polana).
Poprawiaj przez `obiekty.json` (`poly`, `box`, `wnetrze`) i parametry `wyciecia.py` (`PROG`, typy). Rozważ czyszczenie budynków
tylko z koloru drogi (ganek/plac) z ostrzejszym progiem. Po każdej zmianie: `podglad.py` (roznica max 0), `zaslony_tras.py`.

### D. Kolory i światło z właścicielem (1 h + decyzja)
Pokaż trzy rendery: `odbarwienie` 0,15 / 0,25 / 0,35 (suwak w `MapaWiatr`, globalne `_MapaOdbarwienie`; render przez
`MapaNarzedzia.Renderuj`). Rozważ lekką korektę tonów w tym samym miejscu shadera: +3–5% jasności cieni, odrobinę cieplejsze
światło — jedna funkcja w trzech shaderach. HUD (żółte/kremowe panele) dopasuj do stonowanej mapy dopiero po decyzji.

### E. Detale „jak w topowych grach” (tanie, po kolei)
- Rośliny na rabatach: delikatne kołysanie (w `MapaRabata.Update` obrót ±2° z fazą na roślinę, mniej dla suchych — już się pochylają).
- Cienie chmur: wolno płynąca miękka plama 6–8% ciemniejsza (szum w `MapaTon`/`MapaWiatr` z `_Time`, w świecie, 2 oktawy) —
  ożywia mapę; sprawdź koszt na telefonie (overdraw 2–3 warstwy).
- Błysk na szkle szklarni/oranżerii co kilkanaście sekund (pasek światła po masce obiektu; osobny materiał tylko dla 3 obiektów).
- Pole kwiatów i trzciny: kołysanie (pole to jeden obiekt — tylko górna część, mała amplituda).
- Okazjonalne zdarzenia: ryba wyskakująca w stawie, ptak siadający na płocie, motyle przy rabatach gracza.

### F. Responsywność dotyku
- Krótkie wibracje (Android `Vibrator` 10–15 ms przez `AndroidJavaObject`) przy akcji na rabacie i zakupie.
- Dźwięki zależne od materiału (drewno, liście, woda) — najpierw sprawdź istniejące klipy (`GardenAudioFeedback`); bez nowych pakietów.
- Kamera: bezwładność po przeciągnięciu, „gumka” na krawędziach, płynny pinch, podwójne stuknięcie = przybliżenie do miejsca.
- Podświetlenie (obrys/puls) dotkniętego budynku i animacja wejścia panelu (skala 0,9 → 1 z odbiciem).

### G. Postacie
- Klatki chodu: zapytaj właściciela o sprite'y (2–4 klatki nóg) albo, jeśli postacie mają części (ręce/nogi jako osobne
  SpriteRenderery), prosty rig w `MapaNpc`. Do tego czasu chód proceduralny.
- Postacie nie powinny nachodzić na siebie (prosta odpychająca odległość na wspólnych odcinkach), krótkie czynności na postojach,
  dymek z powitaniem po dotyku (Zdzisław, Basia mają teksty w `unity.py → NPC`).

### H. Gra i PR
- Decyzja właściciela o materiałach (skąd deski/kamienie/sznurki — np. nagrody z zamówień sąsiadów albo zakup za monety);
  ekonomia tylko w NativeGarden (jeden właściciel zapisu).
- Kury w zagrodzie po odblokowaniu (zagroda „Wkrótce” — T31).
- PR `claude/mapa-wg-zdjecia` → `main` dopiero z zielonym CI; opisz zmiany, dołącz kadry przed/po.

## 6. Gotowy prompt dla następnego agenta

```
Kontynuujesz grę mobilną „Mój Ogródek” (Unity 6000.6.6f1, Built-in RP) dla właściciela Kacpra. Mapa wg jego zdjęcia jest
ekranem gry (scena MapaOgrodu, logika NativeGarden wczytywana addytywnie). Worktree: C:\Users\Zdalny\Desktop\Nowy folder (4)\wt-mapa,
gałąź claude/mapa-wg-zdjecia (nic nie wypchnięte). Najpierw przeczytaj: AGENTS.md, Docs/Handoff/MAPA_NASTEPCA_2026-10-17_noc.md
(ten plan), Docs/Handoff/MAPA_SESJA_2026-10-17.md (komendy i zasady pracy z Unity na tym PC), Docs/Handoff/MAPA_PRZEKAZANIE.md,
Tools/Mapa/README.md i wpisy 17.10 w Docs/STAN_PROJEKTU.md. Obejrzyj wzorzec_mapy.png i kadry Docs/Evidence/Mapa/play/*.png.

Zasady: scenę i .meta mapy zmieniaj tylko pipeline'em Tools/Mapa (unity.py); Unity tylko w batchmode na worktree (nie ruszaj
Edytora właściciela); bez pushu na main; bez nowych pakietów/kredytów/pobrań bez zgody właściciela; T02 (6 rabat, 36 kwiatów,
stół Basi) nietykalne; rośliny bez twarzy; zawsze rozróżniaj „sprawdzone w Unity / na telefonie / offline”; po każdym kroku
docs + commit. Przed commitem przywróć szum Unity (ProjectSettings, W2/Generated, GDKEditionAutoGen) i uruchom unity.py + sprawdz_unity.py.

Cel właściciela: grafika „jak topowe gry” (Hay Day, Township) — ostra, z detalami, wszystko reaguje na dotyk, kolory stonowane
(dziś −25%), postacie chodzą naturalnie i nie znikają. Zrób po kolei, małymi krokami (kod → pipeline → test w Unity → kadry → docs → commit):
1) Pomiar nowej grafiki na telefonie HUAWEI P30 Pro (bash Tools/Mapa/telefon_pomiar.sh; FPS, pamięć, zrzuty Ogród/Mapa/zbliżenie).
2) Spójne kołysanie drzew: grupuj segmenty SLIC w kępy (wspólna podstawa i faza), faza jako gładka fala wiatru (plan w sekcji 5B).
3) Przegląd wycięć region po regionie i poprawki (obiekty.json, wyciecia.py); pilnuj roznica.json max 0 i zaslony_tras.py.
4) Trzy warianty tonu (odbarwienie 0,15/0,25/0,35) do decyzji właściciela.
5) Detale i responsywność z sekcji 5E–5G (kołysanie roślin na rabatach, cienie chmur, błysk szkła, wibracje, bezwładność kamery).
Na koniec rundy: kadry przed/po, wynik testów (EditMode MapaOgroduTests;T02ProtectedGardenTests, PlayMode MapaGraTests),
pomiar z telefonu, co działa, co nie, co dalej — w Docs/STAN_PROJEKTU.md i w nowym pliku przekazania.
```
