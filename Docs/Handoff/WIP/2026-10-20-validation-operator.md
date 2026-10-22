# Przekazanie operatora Unity — 20.10.2026

**STOP rozwoju na prośbę właściciela: zapis / push / handoff. Nie uruchamiać kolejnych prób w tej sesji.** Ostatni przebieg dokończony i zamknięty; poniższe komendy są dla następnego wznowienia pracy.

## Stan końcowy

- Warm projekt: `C:\Users\kretowicz_k\Documents\Codex\2026-10-20\pol-2\work\moj-ogrodek-baseline`, detached HEAD **ebdb82eea0c37c2ad46921df7f18c0d1da5b3c1c**. Nie jest to późniejszy finalny commit publikacji.
- Ostatni targeted EditMode: **63 total, 57 PASS, 6 FAIL, 0 SKIP; Unity exit 2**, 12:29:48–12:30:55 czasu Warszawy. Kod kompiluje się w Unity, testy zostały rzeczywiście wykonane.
- O 12:34:58 potwierdzone **0 Unity Editorów**. PID 7632 zakończył normalny shutdown. Siedem pozostałych `AppData/Local/Unity/bin/unity.exe mcp` to stare klienty CLI innego projektu, nie Edytory; nie dotykano ich. Dokładne PID/ścieżki: `work/unity-validation/p1-ebdb82e-editmode/processes-after.json`.
- Lokalny slot jest zwolniony dla jednej koordynowanej kompilacji offline ustalonego final HEAD. Operator nie uruchamia jej sam i nie uruchamia PM.
- Importy: `work/unity-validation/p1-ebdb82e-final-import-backup` — patch, kopie, manifest SHA256; **327 tracked / 8 untracked**. Nie przenosić tych .meta do głównego worktree.

## Dokładne sześć FAIL

1. `MapaNpcSzkieletTests.PozaAnimatoraJestKopiowanaRazBezPodwojnegoZgiecia`: expected `< 9.99999975E-06f`, actual `2.321381E-05f`, linia 117. Asercja dokładności kopiowania pozy/transformacji; nie rozstrzygnięto, czy wymaga korekty implementacji czy analizy błędu numerycznego. Nie podnoszono tolerancji.
2. `MapaWzrostTests.BlikWygasaIOddajeTeSameRendereryBezZmianyKoloru`.
3. `MapaWzrostTests.RzeczywistyRenderProbkujeAtlasoweRectIPlynnieMieszaFazy`.
4. `MapaWzrostTests.SiatkaZachowujePivotyObrotyOdbiciaIKolejnoscKwiatow`.
5. `MapaWzrostTests.WszystkieRzeczywisteFazyKataloguPrzenikajaBezFallbacku`.
6. `MapaWzrostTests.WygaszenieZbiorINowaFazaPrzywracajaWidocznoscZrodel`.

Wszystkie pięć przypadków 2–6: `TargetInvocationException → ObjectDisposedException: The UNKNOWN_OBJECT_TYPE has been deallocated, it is not allowed to access it`. Wspólna ścieżka: `NativeSlice.get_Item → MapaPrzenikanie.Odczytaj`, **Assets/Scripts/Mapa/MapaPrzenikanie.cs:95**. To wyjątek wykonywanej ścieżki runtime odczytu danych Sprite, a nie błąd kompilacji czy poprzedni brak lifecycle fixture. Kod pobiera kolejno natywne widoki Position i TexCoord0; dokładnej poprawki nie wdrażano.

Pełne XML, summary, unity.log, failures.json i processes-after.json: **`work/unity-validation/p1-ebdb82e-editmode/`**. Szkielet PreviewScene wszystkich trzech NPC przeszedł; cały zestaw szkieletu nie ma PASS z powodu punktu 1. Dedykowany `MapaGraTests.SzkieletIChodMieszkancow` **nie został uruchomiony**. Brak odbioru ruchu, GPU A/B i filmu nowego riga.

## Wcześniejsze potwierdzone wyniki / otwarte bramki

- P0 NPC: identyczny fixture RED 7ab6858 = 6 FAIL / 2 PASS, GREEN eaacda5 = 8/8 PASS; pełne EM 233 PASS / 83 SKIP i PM 2/2, 284 kontroli PASS. **CI 39404139758 na dbc7d44 SUCCESS**: EM 233 PASS / 83 SKIP, PM 2/2 i 284 kontroli, Android skipped. Artefakty `work/ci-39404139758/`. Historyczny CI 39399886456 pozostaje FAIL.
- P1 089e5d3: 20 EM = 18 PASS / 2 FAIL (lifecycle fixture); PM = 1 PASS / 1 FAIL, scenariusz 317 PASS / 5 FAIL, 62 kadry. Dwa pomiary sadzenia używały światowych pozycji UI zamiast pikseli; dwa okna aktywnego benchmarku miały 0 klatek odżycia; rzeczywisty aktywny Ogród przekroczył budżet: **80 draw > 79,35**.
- P1 87d650f: poprawione fixture **20/20 EM + 2/2 rzeczywiste lifecycle PM PASS**, bez zmian runtime. b81c742 poprawia współrzędne diagnostyki i przygotowanie wilgotności; pełnego PM tego refu nie wykonano.
- Offline compile czystego 64124f7: **0 błędów / 88 ostrzeżeń, exit 0**, prawdziwe Unity6/2D DLL; `work/p1-64124f7-compile.log`. To nie odbiór finalnego późniejszego HEAD ani deformacji riga.
- Budżet aktywnych efektów, późniejsze optymalizacje wody/doku i nowe A3/A6/A7/A8 wymagają wyniku na konkretnym finalnym commicie. Nie zastępować tego wcześniejszym P0 PASS. Telefon/T17 i odsłuch niepotwierdzone.

## Attribution: gdzie są dane i co wolno z nich wnioskować

- `work/unity-validation/p1-b81c742-attribution-v2/frames/attribution-summary.csv` oraz `attribution-frames.csv`; obok XML/log/summary. 18 aktywnych i 18 settled okien po 180 próbek. Woda dawała największe zanotowane szczyty: Ogród sama 85 vs settled 76; z sadzeniem 87 vs 72. Mapa odpowiednio 140/135 i 144/136. NPC pozostawały w ruchu, więc różnic nie traktować jako ścisłego kosztu pojedynczego renderera.
- Surowa wcześniejsza wersja w `work/unity-validation/p1-b81c742-attribution/` miała inny stan pozostałych rabat. Nie używać jej jako bazowego budżetu pełnego scenariusza.
- Tymczasowy fixture: `work/p1-attribution/P1EfektyAtrybucjaTests.cs` (v2), `P1EfektyAtrybucjaTests-v1.cs`. Działał wyłącznie w isolated baseline, bez commita produkcji. Usunięty z baseline przed przełączeniem na ebdb82e. Kopia importów/fixture: `work/unity-validation/p1-b81c742-attribution-import-backup`.
- Szerszy raport: `work/unity-validation/p1-first-stage-report.md`. Rzeczywiste kadry 089 pokazują także pustą aktywną kapsułę Ogród po zmianie ekranu; root przejął poprawkę kolejności podkładu.

## Warunki i komendy następnego wznowienia

Tylko jeden operator Unity. CI runner `bok016-ogrodek` jest **tym samym PC**; podczas jego Unity nie uruchamiać lokalnego Editora, kompilatora ani modeli CPU. Używać wyłącznie commitów, nie dirty P1. Unity 6000.6.5f1, hidden batchmode **z GPU**, bez `-nographics`; LFS musi być materializowane. Nie dotykać desktop checkoutu ani żywego Editora. Root i nowy agent muszą najpierw ustalić finalny SHA oraz stan CI.

Poniżej szablony; nie wykonano ich po STOP. CWD `C:\Users\kretowicz_k\Documents\Codex\2026-10-20\pol-2\work`. Do istniejącej warm kopii:

```powershell
python .\switch-validation-snapshot.py <TARGET_SHA> p1-ebdb82e-final-import-backup
$taskFilter = 'GardenAudioP1AssetTests;GardenAudioP1PreferencesTests;SadzenieIOdzycieTests;MapaWzrostTests;MapaNagrodyTests;MapaNpcSzkieletTests;MapaNpcSzkieletScenaTests;MapaNpcRuchTests'
powershell -NoProfile -ExecutionPolicy Bypass -File .\run-unity-validation.ps1 -ProjectPath .\moj-ogrodek-baseline -Mode EditMode -OutDir .\unity-validation\resume-<SHA>-editmode -TestFilter $taskFilter
# Po wyjaśnieniu FAIL i ponownym pozwoleniu na dalszą pracę:
powershell -NoProfile -ExecutionPolicy Bypass -File .\run-unity-validation.ps1 -ProjectPath .\moj-ogrodek-baseline -Mode PlayMode -OutDir .\unity-validation\resume-<SHA>-npc-playmode -TestFilter 'MapaGraTests.SzkieletIChodMieszkancow'
```

Potem osobno audyt nowych przypisań sortowania, pełne EM/PM z niezmienionymi progami, rzeczywiste GPU A/B/film i odbiór. Nie aktualizować baseline sortowania bez raportu i oględzin.

Szablon jednej kompilacji offline po ustaleniu clean final HEAD (bez uruchamiania Unity):

```powershell
$taskRepo = '<CZYSTY_CHECKOUT_FINAL_SHA>'
& powershell -NoProfile -ExecutionPolicy Bypass -File "$taskRepo\Tools\KompilacjaOffline\kompiluj.ps1" -Repo $taskRepo -Cache '.\offline-cache\final-<SHA>' -UnityProjectAssemblies '.\moj-ogrodek-baseline\Library\ScriptAssemblies'
```

W innym środowisku trzeba najpierw odtworzyć zaimportowaną kopię dla prawdziwych `Unity.2D.Animation.Runtime.dll` i `Unity.Collections.dll`; nie zastępować ich atrapami. Nowe katalogi wyników/backupów muszą mieć unikalne nazwy.
