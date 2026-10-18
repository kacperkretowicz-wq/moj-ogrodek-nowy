# Instrukcja dla następnego agenta AI — Mój Ogródek (Unity), stan 18.10.2026

Najpierw przeczytaj [`RAPORT_STANU_2026-10-18.md`](RAPORT_STANU_2026-10-18.md) (co działa, braki, decyzje), potem
`Docs/STAN_PROJEKTU.md` (dziennik, najnowsze na górze) i `AGENTS.md`. Dowody wyglądu UI: `Docs/Evidence/UI-R04/README.md`.

## 1. Z kim pracujesz

Właściciel: **Kacper** — pisze po polsku, krótko, z literówkami. Daje szerokie zgody i oczekuje **gotowego,
sprawdzonego efektu**, a nie planu. Ocenia głównie wygląd na obrazach wzorcowych, więc zawsze pokazuj mu
`compare-*.png` (gra po lewej, wzorzec po prawej). Odpowiadaj po polsku, prosto, bez żargonu.

## 2. Gdzie co jest

| Co | Gdzie |
|---|---|
| Repozytorium | GitHub `kacperkretowicz-wq/moj-ogrodek-nowy` (prywatne), gałąź `main`. Stare repo `ember-isles-unity` — bez zmian |
| Kopia robocza na PC właściciela | `C:/Users/Zdalny/Desktop/Nowy folder (4)/wt-mapa` (worktree repo `ember-isles-unity`, gałąź `claude/mapa-wg-zdjecia`, zdalne `nowe` = nowe repo) |
| Unity | 6000.6.6f1: `C:/Program Files/Unity/Hub/Editor/6000.6.6f1/Editor/Unity.exe`; projekt zapisany w 6000.6.5f1 |
| Ekran gry | `Assets/Scenes/Mapa/MapaOgrodu.unity` (+ silnik `Assets/Scenes/MojOgrodekSprite.unity`, chroniony T02) |
| Kod mapy i UI | `Assets/Scripts/Mapa/` (MapaGra, MapaRoot, MapaStragan, MapaWyglad, MapaScenariusz…) |
| Pipeline mapy i UI | `Tools/Mapa/` (`wszystko.py`, `ui.py`, `unity.py`, `sprawdz_unity.py`; opis w `Tools/Mapa/README.md`) |
| Wzorce wyglądu | `Docs/Plan/WZORCE_INDEX.md`; R01/R04/R07 w `ArtDirection/References/`; wyostrzone panele w `ArtDirection/References/UI_2026-10-18/` |
| Plan i karty zadań | `Docs/Plan/PLAN_PRODUKCJI/03_PLAN_WYKONAWCZY.md` (T00–T53) |
| Narzędzia poza repo | `Desktop/Nowy folder (4)/narzedzia/realesrgan` (wyostrzanie 4×), `builds-android/` (APK) |

Pliki LFS (PNG, JPG, audio): przed klonem `git lfs install`. Katalogi `Library/`, `Logs/`, `Temp/` są generowane i ignorowane.

## 2a. Przeniesienie na inny komputer (sprawdzone 18.10.2026)

W repo jest wszystko, czego Unity potrzebuje: `Assets/`, `Packages/` (pakiety tylko z rejestru Unity — pobiorą się
same), `ProjectSettings/`, grafiki w LFS (1,96 GB). Lokalne foldery `Library/`, `Logs/`, `Temp/`, `UserSettings/`
(na PC właściciela ok. 24 GB) to pamięć podręczna i wyniki testów — Unity tworzy je sam przy pierwszym otwarciu.

1. Zainstaluj Git i Git LFS, potem `git lfs install` i
   `git clone https://github.com/kacperkretowicz-wq/moj-ogrodek-nowy.git` (repo prywatne — konto właściciela).
2. Unity Hub → Edytor **6000.6.6f1** (projekt zapisany w 6000.6.5f1; oba działają). Do buildu na telefon moduł
   **Android Build Support** (z OpenJDK i SDK/NDK).
3. Otwórz folder projektu w Hubie. **Pierwszy import trwa długo** (atlasy 4096², kompresja tekstur — liczyć od
   kilkudziesięciu minut); kolejne otwarcia są szybkie. Pierwsza scena: `Assets/Scenes/Mapa/MapaOgrodu.unity`.
4. Pipeline mapy i UI (tylko gdy zmieniasz grafikę): Python 3.12 i
   `python -m pip install -r Tools/Mapa/requirements.txt`. Dane robocze pipeline'u są w repo
   (`Tools/Mapa/praca/`, m.in. podział zdjęcia z `segmentuj.py`); przy braku `Library/MapaWork` `common.py` sam je
   odtwarza — sprawdzone: `unity.py` daje wtedy identyczne pliki Unity (zero zmian w `Assets/`). **Nie uruchamiaj
   `segmentuj.py`** (zamrożone maski i sylwetki zależą od obecnego podziału). Po zmianach pipeline'u, które
   commitujesz: `PYTHONUTF8=1 python Tools/Mapa/zapisz_prace.py`.
5. Poza repo zostają tylko narzędzia opcjonalne: Real-ESRGAN (`narzedzia/realesrgan`, potrzebny wyłącznie do
   ponownego wyostrzania wzorców — wyostrzone pliki są w repo; oficjalne wydanie xinntao „realesrgan-ncnn-vulkan”
   v0.2.5.0, model `realesrgan-x4plus-anime`) i stare APK (`builds-android/`, odtwarzalne buildem).

## 3. Zasady pracy (obowiązkowe)

- Unity **wyłącznie w batchmode** na worktree; nigdy nie ruszaj żywego Edytora właściciela, nie klikaj okien.
- Nie edytuj pliku sceny `MojOgrodekSprite.unity` (T02). Wygląd HUD zmieniaj w czasie gry przez `MapaWyglad`.
- Mapę i zestaw UI zmieniaj przez `Tools/Mapa` (`ui.py` → `unity.py` → `sprawdz_unity.py`), nie ręcznie w scenie.
- Grafiki UI mają pochodzić z wzorców (R04/R07/R01), **bez cieni** i bez rysowania w kodzie (decyzja z 18.10).
- Nie stage'uj zastanych zmian: `Assets/Scenes/W2/Generated/*.meta`, `ProjectSettings/ProjectVersion.txt`.
  Commituj tylko własne ścieżki (`git add <ścieżki>`, nigdy `-A`). Po każdej karcie aktualizuj `Docs/STAN_PROJEKTU.md`.
- Push i działania na zewnątrz — tylko na wyraźną prośbę właściciela.

## 4. Komendy (Git Bash)

```bash
cd "/c/Users/Zdalny/Desktop/Nowy folder (4)/wt-mapa"
PYTHONUTF8=1 python Tools/Mapa/ui.py                         # zestaw UI -> atlas
cd Tools/Mapa && PYTHONUTF8=1 python unity.py && PYTHONUTF8=1 python sprawdz_unity.py && cd ../..
PYTHONUTF8=1 python -m unittest discover -s Tools/Mapa -p "test_*.py"          # 41 testów
PYTHONUTF8=1 python -m unittest discover -s Docs/Evidence/Mapa/qa/ai -p "test_maska.py"   # 7 testów
U="/c/Program Files/Unity/Hub/Editor/6000.6.6f1/Editor/Unity.exe"; P='C:\Users\Zdalny\Desktop\Nowy folder (4)\wt-mapa'
"$U" -batchmode -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\em.log" -runTests -testPlatform EditMode -testFilter "MapaOgroduTests;MapaStraganTests;T02ProtectedGardenTests;MapaAndroidPermissionsTests;MapaAudioPreferencesTests" -testResults "$P\\Logs\\UnityBatch\\em.xml"
"$U" -batchmode -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\pm.log" -runTests -testPlatform PlayMode -testFilter MapaGraTests -testResults "$P\\Logs\\UnityBatch\\pm.xml" -mapaFilmDir "Logs/<NOWY-katalog>" -mapaPlayDir "Docs/Evidence/<katalog>"
git checkout HEAD -- Assets/Resources/ && (cd Tools/Mapa && python unity.py)   # zawsze po Unity
```

Czasy na tym PC: EditMode ~5 min (z kompilacją), PlayMode ~10 min. Oczekiwane wyniki: offline 48/48, EditMode 23/23,
PlayMode 221 kontroli PASS. Porównania: `python Docs/Evidence/UI-R04/porownaj.py <kadry> <wyjście>`.

## 5. Pułapki (każda kosztowała już czas)

- **Dysk C: jest prawie pełny.** PlayMode z `-mapaFilmDir` zapisuje ~1,1 GB klatek; katalog filmu musi być nowy i pusty.
  Po przebiegu usuwaj własny film. Błąd `Win32 IO returned 112` = brak miejsca.
- PlayMode usuwa `Assets/Resources/GDKEditionAutoGen*`, a Unity przeserializowuje `.meta` mapy — po każdym Unity
  przywróć z HEAD i uruchom `unity.py`.
- Bramki czasu klatki (+15%) są wrażliwe na obciążenie PC (równolegle działają inne aplikacje AI). FAIL czasu przy
  niezmienionych draw calls → powtórz przebieg, zanim zaczniesz optymalizować.
- Osobne tekstury UI rozbijają batching — nowe elementy UI dodawaj do atlasu w `ui.py`.
- Pola tekstu niższe niż ~1,8 × rozmiar czcionki przy `Truncate` w ogóle nie rysują napisu (Baloo 2). Nowe etykiety
  buduj z `VerticalWrapMode.Overflow`.
- `GetComponent<T>() ?? AddComponent<T>()` w Edytorze potrafi zwrócić „fałszywy null” — używaj `TryGetComponent`.
- `GardenDrawerTouchLayout` szuka ikony karty po `Image.sprite` (tło karty jest pomijane od rundy 2) — dodając sprite
  innemu obrazowi w karcie sprawdź, czy layout go nie przestawi.
- W tym środowisku heredoc Bash psuje ukośniki (`\\u` → `\u`) i bywa z polskimi cudzysłowami „” — dłuższe łatki
  zapisuj do pliku i uruchamiaj `python plik.py`.
- `FindObjectsByType(..., SortMode.None)` nie ma stałej kolejności — w testach sortuj (np. jabłonie po nazwie).

## 6. Na czym się skupić (kolejność)

1. **Decyzje właściciela** (raport, sekcja 4) — zapytaj, zanim zaczniesz T23; bez nich nie ruszaj doku 5 wejść
   ani ujednolicenia nasion.
2. **Telefon (T17):** build Android i oględziny UI z tej sesji na HUAWEI P30 Pro (ASTC, 60 FPS, czytelność napisów,
   strefy dotyku ≥ 48 dp). Moduł Android jest zainstalowany; adb w `PlaybackEngines/AndroidPlayer/SDK/platform-tools`
   (w Git Bash `MSYS_NO_PATHCONV=1` dla ścieżek `/sdcard`). Build restartuje adb — telefon może prosić o zgodę.
3. **Dopracowanie UI do poziomu R01/R07:** nagłówki arkuszy jak banery R01 („Kronika ogrodu” ze wstęgami) lub zakładki
   R07; paczki nasion bez ramki; etykieta samouczka, która nie zasłania przycisków; większe ikony i podpisy doku;
   jednolite karty w Koszyku/Sklepie/Pracowni (ten sam kafel i odstępy).
4. **Grafika mapy:** pas przy 074 i duchy obrysu 050/052/086 (`buduj.odsloniecie()`, `sylwetki.py`), potem liściaste 051/053.
5. **T15** (bezpieczeństwo zapisu i przerwania), potem **T23** po decyzjach.

Każdą kartę wizualną kończ: Unity EditMode + PlayMode, kadry 1:1 obok wzorców, `compare-*.png`, wpis w
`Docs/STAN_PROJEKTU.md`, lokalny commit tylko własnych ścieżek; push dopiero na prośbę właściciela.

---

Podpisano: **Claude (model Opus 5.5, Anthropic)** — agent AI, sesja z 18.10.2026, na zlecenie właściciela gry, Kacpra.
Instrukcja opisuje stan repozytorium `moj-ogrodek-nowy` w chwili jego założenia.
