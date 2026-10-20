# Przekazanie: szybkie poprawki szkieletu NPC (20.10.2026, wieczór)

Kontynuacja `PRZEKAZANIE_2026-10-20_SZKIELET_PLAN.md`, krok 2 planu („szybkie poprawki z testami EditMode”, punkty 1, 2, 5, 6 i 7).
Gałąź `claude/szkielet-poprawki` wychodzi z `claude/project-thread-jdj9rd` (PR #7: plan i skrypty analizy) i idzie PR-em do `codex/p1-2026-10-20`.
Praca lokalna na PC z Unity 6000.6.6f1 (batchmode na worktree, bez żywego Edytora i bez nagrań).

## Co zmieniono

| Pkt planu | Zmiana | Plik |
|---|---|---|
| 1. Basia rusza w trakcie bukietu | Czynność wydłuża postój do długości klipu + 0,25 s przejść (`ZacznijCzynnosc`). Gdy postój mimo to się kończy (np. Animator wygaszony przez `CullCompletely`), `WrocDoIdle` kasuje wyzwalacze i robi `CrossFadeInFixedTime("Idle", .22f)` jak `GardenResidentActivity`. Powitanie trwa co najmniej długość klipu Greeting (Zdzisław 2,65 s > dawne 2,5 s). | `MapaNpc.cs` |
| 2. Motyl Zdzisława nic nie rusza | `ObserveButterfly` nie jest czynnością postoju na mapie (`CzynnosciBezRuchu`). Kopie klipów z prefiksem `Visuals/` + `AnimatorOverrideController` zostają na A8. | `MapaNpc.cs` |
| 5. Zamrożony oddech `Visuals` | Zaraz po `Instantiate` kopia dostaje spoczynek `Visuals` ze sceny (pozycja 0, brak obrotu, skala 1; zgodne ze zrzutem sceny dla wszystkich trzech postaci). | `MapaNpc.UstawSpoczynekWizualu` |
| 6. Ścinanie głowy i ramion Haliny | Gdy w źródle głowa nie jest dzieckiem tułowia (Halina), kości Head i Shoulder są dziećmi Pelvis, a nie Spine z animowaną skalą Y. Wymach tułowia dostają obrotem wokół Spine w przestrzeni miednicy (`ObrocZTulowiem`). Basia i Zdzisław bez zmian (głowa pod UpperBody → Spine). Nadal 15 kości i 6 SpriteSkin. | `MapaNpcSzkielet.cs` |
| 7. A/B GPU w dowolnym stanie | Przed kadrem A/B: `ResetTrigger` wszystkich wyzwalaczy, `Play("Idle",0,0)`, `Update(0)`, `Wstrzymaj` (kopia pozy do kości). Po kadrze powrót do zapisanego stanu i czasu. | `MapaScenariuszNpc.cs` |

Ustalenie przy okazji: klipy Idle i Greeting Basi same kluczują `m_Enabled` prawej ręki i ręki bukietu, więc przerwany gest (Greet z AnyState albo wymuszone Idle) nie zostawia ukrytej ręki mimo `WriteDefaults=0`. Nie trzeba osobnego przywracania widoczności.

## Testy

Nowa klasa EditMode `MapaNpcGestyTests` (14 przypadków) na kopiach prawdziwych NPC z `MojOgrodekSprite.unity` (scena otwierana addytywnie i zamykana bez zapisu, jak w `MapaNpcSzkieletScenaTests`):

- `BasiaKonczyGestBukietuPrzedRuszeniem(30/60)`: Animator gra gest, a Basia rusza dopiero w Idle, ze skórowaną prawą ręką i bez ręki bukietu.
- `PowitanieWTrakcieBukietuNieZostawiaUkrytejReki`, `KoniecPostojuPrzerywaGestPrzejsciemDoIdle`: przerwany gest kończy się w Idle z widocznością spoczynkową.
- `CzynnoscIPowitanieTrwajaCalyKlip` (3 postacie): Basia ArrangeBouquet ≥ 5,8 s, Zdzisław i Halina bez czynności postoju, powitanie ≥ klip Greeting + 0,2 s.
- `KlipyNpcNieScinajaKosci` (3 postacie): każdy klip kontrolera w 9 chwilach, `BladPozyZrodlowej` < 1e-5 (próg bez zmian).
- `GlowaIBarkiKolyszaSieZTulowiem` (3 postacie): w chodzie Head/Shoulder trzymają stałą odległość od Spine (± 2e-6) i kołyszą się z tułowiem.
- `SpoczynekWizualuZerujeZamrozonyOddech`.

### Dowód RED (te same testy na starej logice)

Mutacja: stary `MapaNpcSzkielet.cs` z HEAD i wyłączone wydłużenie postoju. Wynik (`Logs/UnityBatch/em-red.xml`, lokalnie): 14 testów, 10 PASS, 4 FAIL:

- `BasiaKonczyGestBukietuPrzedRuszeniem(30)` i `(60)`: „w chodzie nie ma sztywnej ręki bukietu” — Basia szła z ręką bukietu.
- `KlipyNpcNieScinajaKosci("Pani Halina")`: Greeting t=0,225 s, błąd **4,28e-5** przy progu 1e-5 (plan szacował ~2e-5).
- `PowitanieWTrakcieBukietuNieZostawiaUkrytejReki`: przesłanka testu (gest trwa po 2 s) nie zachodzi bez wydłużenia postoju.

### Wyniki GREEN

Lokalnie, Unity 6000.6.6f1 batchmode na tym PC (CI na `bok016-ogrodek` było w tym czasie offline):

- **EditMode pełny: 394 testy, 311 PASS, 0 FAIL, 83 pominięte** (ostatnie CI P1: 380/297/0/83; doszło 14 nowych). Wszystkie 14 `MapaNpcGestyTests` PASS.
- **PlayMode pełny: 6/6 PASS** (`ScenariuszGraczaNaMapie` 96 s, `NagrodyIPowrotDoGryNaOsobnymProfilu` 57 s, `SzkieletIChodMieszkancow` 17 s, 2× `GardenP1LifecycleTests`, `T01SceneIntegrityTests`).
- `SzkieletIChodMieszkancow`, A/B GPU teraz w Idle: Basia 132 090 pikseli / 0 różnic, Halina 820 875 / 0, Zdzisław 141 472 / 0; bindpose < 1e-5 u wszystkich. Kontakt podpartej stopy: błąd 2,4e-7 (Basia, Halina), 1,1e-6 (Zdzisław).
- Budżety scenariusza mapy (progi bez zmian): aktywne efekty Ogród max 77 draw calls (limit 79,35), Mapa 134 (limit 139,15); nagrody Ogród 51, Mapa 87.
- Uwaga: zakres zgięcia kolana w chodzie ~110° (Basia 109,9; Halina 109,8; Zdzisław 109,8) — to zgodne z dzisiejszym limitem 115°, ale daleko od celu ~60° z kroku 3 planu.

## Czego nie zrobiono (dalsze kroki planu bez zmian)

- Krok 3: naturalny chód (kadencja ~4,7 kroku/s, oba-w-powietrzu 30–37%), postój bez poślizgu i zwrot bez przeskoku. Dobór parametrów zacząć od `Tools/AnalizaSzkieletu/gait_sim.py`.
- Krok 4: punkty kontaktu stóp z alfy (3–5 px poza butem) i test na alfie > 16.
- Krok 5: wydajność skór (liczba wierzchołków, `alwaysUpdate`).
- Pkt 8 (orientacja stopy z biodra klipu) — dziś nieszkodliwy, do zrobienia razem z krokiem 3.
- A8: kopie klipów motyla z `Visuals/` i `AnimatorOverrideController` tylko dla kopii na mapie; wtedy usunąć `ObserveButterfly` z `CzynnosciBezRuchu`.

## Pułapki tego PC

- LFS gałęzi P1 jest tylko w repo `moj-ogrodek-nowy`: `git -c remote.lfsdefault=nowe lfs fetch nowe <ref>` przed `switch` (domyślne `origin` to stare repo i daje 404).
- Unity przeserializowuje `.meta` w `Assets/Art/Mapa/**` i `Assets/Scenes/W2/Generated/**` oraz podbija `ProjectVersion.txt` do 6000.6.6f1 — nie commitować, dodawać pliki po nazwie.
- Szum z poprzedniej sesji worktree `wt-mapa` zachowano lokalnie na gałęzi `backup/wt-mapa-szum-2026-10-20` (bez pushu).
