# Analiza szkieletu NPC offline (20.10.2026)

Skrypty bez Unity, tylko do odczytu. Czytają chronioną scenę `Assets/Scenes/MojOgrodekSprite.unity`, ale nigdy jej nie zapisują. Domyślna ścieżka repo to `/home/claude/moj-ogrodek-nowy`; jeśli masz inną, zmień ją w skrypcie albo podaj `--repo`. PNG postaci są w LFS, więc najpierw wykonaj `git lfs pull --include="Assets/ImportedEmber/a5-*.png,Assets/Art/ResidentActivities/BasiaArmSegments.png"` (pobieranie LFS w chmurze działa, blokowany jest tylko push).

| Skrypt | Co robi |
|---|---|
| `rig_data.py [--lfs]` | Hierarchia, transformy, renderery i sprite'y trzech NPC ze sceny, punkty anatomiczne z `MapaNpcSzkielet` przeliczone wzorem `Punkt()` i sprawdzone na alfie. Wynik: `dane/rig-data.json`. |
| `overlay.py`, `parts_tint.py`, `legs_zoom.py` | Nakładki punktów riga na kompozycję A5 (wynik w `overlay/`, kopie w `Docs/Evidence/Szkielet-2026-10-20/`). |
| `gait_sim.py` | Port 2D **dawnej** logiki nóg z `MapaNpcSzkielet` (Krok/StopaWKroku/Kolano, przed krokiem 3) na prawdziwych punktach. Wynik: `dane/gait-sim.json`. To przybliżenie (prosty chód poziomy, 60 FPS, poza spoczynkowa Animatora), nie dowód z Unity. |
| `gait_v2.py [Param=wartość ...]` | Model chodu z kroku 3 (odwrócone wahadło, faza z drogi, cykl z zasięgu nogi), którym dobrano stałe `MapaNpcSzkielet` (Kadencja, UdzialPodparcia, Wysieg, Zasieg, Uniesienie…). Wynik: `dane/gait-v2.json`; z parametrami tylko wypisuje. Też przybliżenie 2D; liczby z Unity daje `MapaNpcChodTests`. Wymaga tylko `dane/rig-data.json` (bez LFS). |
| `scene_npc.py`, `controllers.py`, `anim_dump.py`, `clips.py`, `unityyaml.py` | Zrzut NPC ze sceny, kontrolerów Animatora i krzywych klipów (`dane/scene_npc.txt`, `dane/controllers.txt`, `dane/clips.txt`). |
| `cozy_proc.py`, `alfa.py`, `render_bouquet.py` | Pomocnicze: parametry CozyProceduralAnimator, alfa w punkcie, klatki bukietu Basi. |

Uruchamiaj z `python3 -I Tools/AnalizaSzkieletu/<skrypt>` z katalogu repo. Potrzebne pakiety Pythona: Pillow, numpy, PyYAML.
