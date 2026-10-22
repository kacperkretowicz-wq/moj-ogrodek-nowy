# Mój Ogródek — kontekst kontynuacji Codex, 20.10.2026

> **Stan końcowy tej sesji:** źródła na `codex/p1-2026-10-20`; P0/PR #4 mają zielone CI, P1 jest niedokończone. Pełne aktualne przekazanie, błędy i kolejność: [PRZEKAZANIE_CODEX_2026-10-20_P1_W_TOKU.md](PRZEKAZANIE_CODEX_2026-10-20_P1_W_TOKU.md). Starsze akapity poniżej to historia przejęcia.

## Punkt startowy i kolejność

- Repozytorium: `kacperkretowicz-wq/moj-ogrodek-nowy`.
- Baza kontynuacji: `ffb82c431077505737e003b64ec1098494cf8d24`, gałąź PR #3 `claude/project-thread-572om5`.
- Osobny worktree: `C:/Users/kretowicz_k/Documents/Codex/2026-10-20/pol-2/work/moj-ogrodek`, gałąź `codex/continue-2026-10-20`.
- Kopia na pulpicie miała stary HEAD `8789672` i zastany zmieniony indeks; została zachowana. Nie jest bazą nowych zmian.
- Czytać `PRZEKAZANIE_2026-10-20.md`, `PLAN_DOPRACOWANIA_2026-10-20.md` i decyzje w sekcji 4 przekazania 19.10.
- Kolejność: reszta P0 (grupy 2, 3, 4), niezależne recenzje i walidacja, potem P1 i P2. Nie powtarzać grupy 1.

## Potwierdzone środowisko i architektura

- Unity `6000.6.5f1` (ProjectVersion), Built-in RP (`GraphicsSettings.m_CustomRenderPipeline = 0`), legacy Input Manager (`activeInputHandler = 0`), uGUI `2.6.0`.
- Build Settings: najpierw `Assets/Scenes/Mapa/MapaOgrodu.unity`, potem chroniona `Assets/Scenes/MojOgrodekSprite.unity`. Mapa ładuje silnik ogrodu addytywnie.
- `NativeGarden` jest właścicielem monet, zapasu, akcji uprawy i zapisu. `GardenCultivationClock` rozlicza czas; `GardenSaveRepository` odczytuje i zapisuje JSON. Reguły postępu, plonów i straganu są w klasach `Garden*`.
- `Assets/Scripts/Mapa` pokazuje stan i kieruje polecenia do silnika. Główna gra jest w `Assembly-CSharp`; osobne asmdef obejmują narzędzia SceneBuild/W2/TintMask i testy.
- Główne testy EditMode używają refleksji do typów gry z `Assembly-CSharp`. PlayMode: `MapaGraTests` uruchamia `MapaScenariusz`; `T01SceneIntegrityTests` pilnuje oryginalnych 6 rabat i 36 kwiatów.
- Pipeline mapy: `Tools/Mapa`, katalog ofert `Tools/SceneLoop/W2/Source/r8/katalog-odblokowan-r8.json`. Zmiany danych zachować także w źródle generatora.

## Ograniczenia i dowody

- Unity wyłącznie batchmode w osobnej kopii; testy z GPU, bez `-nographics` (historyczny crash `Camera.Render`). Nie przełączać okien użytkownika.
- Chroniona scena T02, GUID/pivot/PPU i zaakceptowane grafiki pozostają podstawą ochrony; bez awatara i bez twarzy roślin.
- Lokalna instalacja Unity, licencja Personal i moduły Android są dostępne. Stan bibliotek MCP nie był podstawą walidacji.
- `Application.targetFrameRate = 60` już istnieje w `NativeGarden.Awake`; plan P1 A1 wymaga sprawdzenia aktualnego kodu przed zmianą.
- W narzędziu kompilacji offline wykryto brak śledzonego projektu `.csproj` oraz możliwość fałszywego sukcesu po błędzie procesu. Naprawa i jej test negatywny są częścią tej kontynuacji.
- Baseline ekonomii: trzy strategie po 240 minut, plik roboczy `work/p0-economy-before.json`. Model jest symulacją, nie pomiarem telefonu.
- Testy i kadry baseline powstają w osobnym worktree `work/moj-ogrodek-baseline`, na niezmienionym `ffb82c4`; ich wyniki należy odróżniać od walidacji zmian.
- Użytkownik potwierdził 20.10, że obecnie nie ma telefonu. Odbiór T17 na fizycznym Androidzie pozostaje oczekujący; lokalny build i Editor go nie zastępują.

Wyniki zakończonych grup i testów dopisywać w `Docs/STAN_PROJEKTU.md` i dowodach danej grupy.

## Checkpoint po P0

- Grupy 2–4 i trzy recenzje zakończone; kod `2e45b6d` ma rzeczywisty EditMode 225 PASS / 0 FAIL / 83 SKIP oraz PlayMode 2/2 PASS. Zapisane wyniki i kadry: `Docs/Evidence/P0-2026-10-20/`.
- Naprawiono wybór NPC przy overlap. Późniejsze CI `39399886456` powtórzyło blokowanie Haliny/Basi przy mijaniu: lokalny PASS nie dowodził stabilności. Fixture `7ab6858` odtwarza błąd (6 FAIL / 2 PASS), poprawka `eaacda5` daje 8/8 PASS. Pełny odbiór i następne CI wymagają osobnych wyników. Nie wdrażać odrzuconych modeli cofania/odwracania ze scratch.
- Użytkownik zgodził się na publikację PR po testach, bez zgody na scalenie. Runner `bok016-ogrodek` to ten sam komputer BOK-016: nie mierzyć równocześnie lokalnego PlayMode i CI.
- Kolejno P1 A1–A6, A7–A9 i P2. Wstępne materiały audio i kod prezentacji w `work/` to przygotowanie; nie uznawać ich za wdrożenie ani wynik Unity.
- Właściciel doprecyzował wymaganie szkieletu i naturalnego ruchu NPC. Bieżące mapowe postacie są wycinankami z ruchem całych nóg; samo podpięcie pustych klipów Haliny nie spełnia tego wymagania. P1 ma obejmować realne kości z deformacją i oględziny rzeczywistych nagrań chodu/zwrotu/czynności.
