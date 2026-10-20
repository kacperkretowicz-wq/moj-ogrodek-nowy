---
name: ogrodek-unity-batch
description: Uruchamia testy i scenariusze Unity projektu „Mój Ogródek” w batchmode (EditMode, PlayMode MapaGraTests, rendery) na worktree, czyta wyniki XML i sprząta skutki uboczne. Użyj przed każdym commitem zmian w Assets/, gdy trzeba sprawdzić kompilację, testy, budżet draw calls albo kadry z gry, i gdy PR ma „CI nie uruchomione”.
---

# Unity w batchmode dla „Mój Ogródek”

Gra to projekt Unity 6 w korzeniu repo (`Assets/`, `ProjectSettings/`). Testy uruchamiamy **tylko w batchmode na
własnym worktree**. Nigdy w żywym Edytorze właściciela: bez `editor_play`, bez `editor_focus`, bez klikania okien
(AGENTS.md, „Praca bez przeszkadzania właścicielowi”).

## 0. Przed startem

1. Sprawdź, że na tym projekcie nie działa Unity, bo blokada projektu przerywa batchmode:
   `tasklist //FI "IMAGENAME eq Unity.exe"` oraz brak `Temp/UnityLockfile`.
2. Wersja edytora: `ProjectSettings/ProjectVersion.txt` mówi 6000.6.5f1, ale na PC DESKTOP-OHQ9D7S jest
   **6000.6.6f1**, co działa: `"/c/Program Files/Unity/Hub/Editor/6000.6.6f1/Editor/Unity.exe"`.
   Unity podbija przy tym `ProjectVersion.txt`, więc tej zmiany nie commituj.
3. Miejsce na dysku C: zwykle kończy się szybko. Sprawdź `df -h /c`. Przebieg z `-mapaFilmDir` zapisuje ok. 1 GB
   klatek do `Logs/`; usuń je po obejrzeniu.
4. LFS: gałęzie P1 mają obiekty LFS tylko w zdalnym `nowe` (`moj-ogrodek-nowy`). Przed `switch` uruchom
   `git -c remote.lfsdefault=nowe lfs fetch nowe <ref>`, inaczej dostaniesz 404 z `origin`.

## 1. Komendy (Git Bash)

```bash
U="/c/Program Files/Unity/Hub/Editor/6000.6.6f1/Editor/Unity.exe"
P='C:\Users\Zdalny\Desktop\Nowy folder (4)\wt-mapa'      # ścieżka Windows z backslashami
# EditMode, pełny (z kompilacją), ~2,5 min:
"$U" -batchmode -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\em.log" -runTests -testPlatform EditMode -testResults "$P\\Logs\\UnityBatch\\em.xml"
# PlayMode, pełny (6 testów: scenariusz mapy, nagrody, szkielety NPC, T01...), ~5 min.
# -mapaPlayDir kieruje kadry poza Docs/, żeby nie nadpisać zatwierdzonych dowodów:
"$U" -batchmode -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\pm.log" -runTests -testPlatform PlayMode -testResults "$P\\Logs\\UnityBatch\\pm.xml" -mapaPlayDir "Logs/<NOWY-katalog>/play"
# Wybrane testy: -testFilter "MapaOgroduTests;MapaStraganTests" (nazwy klas rozdzielone średnikiem).
```

Długie przebiegi uruchamiaj w tle (`run_in_background`) i pracuj dalej. Nie odpytuj pliku wyjścia w pętli.

## 2. Wyniki

```bash
python .claude/skills/ogrodek-unity-batch/wyniki.py Logs/UnityBatch/em.xml   # PASS/FAIL/SKIP + treść błędów
grep -n "error CS" Logs/UnityBatch/em.log                                     # błędy kompilacji
```

- Linia bazowa 21.10.2026 na `claude/logika-skala`: EditMode **409 / 326 PASS / 0 FAIL / 83 SKIP**. 83 pominięte
  są zamierzone (81 wycofanych r16 i 2 smoke innego runnera). PlayMode **6/6 PASS**.
- Raport scenariusza mapy: `<mapaPlayDir>/wynik.txt`. Linie `PASS`/`FAIL` z opisem, a w nich `Skala:`
  (wzrost postaci, motyle), budżety „draw calls” (ogród ≤ 79, mapa ≤ 139) i czasy klatek.
  **Nie podnoś limitów ani tolerancji**, żeby test przeszedł. Bramki czasu klatki są wrażliwe na obciążenie PC,
  więc jeden FAIL czasu przy równoległej pracy innych agentów powtórz, zanim zaczniesz szukać przyczyny w kodzie.
- Kadry PNG obejrzyj (Read). To jedyny dowód wyglądu, który ocenia właściciel.

## 3. Sprzątanie po przebiegu (obowiązkowe przed commitem)

```bash
git status --short | grep -v '^??' | head
```

- **Szum `.meta`**: import Unity przeserializowuje ok. 300 `.meta` mapy (`Assets/Art/Mapa/**`, `internalIDToNameTable`).
  Cofnij: `git restore --worktree -- Assets/Art ProjectSettings/ProjectVersion.txt`, ale nie te `.meta`, które sam zmieniasz.
- **PlayMode usuwa `Assets/Resources/GDKEditionAutoGen*`**: przywróć z HEAD (`git restore -- 'Assets/Resources/GDKEditionAutoGen*'`).
- **Kadry w `Docs/Evidence/Mapa/play/`** nadpisuje przebieg bez `-mapaPlayDir`: przywróć z HEAD, chyba że świadomie
  aktualizujesz dowody.
- Nie uruchamiaj pełnego `python Tools/Mapa/unity.py`, żeby „odświeżyć” scenę. Od 20.10 nie odtwarza stanu repo:
  daje ok. 550 linii różnic w `MapaOgrodu.unity`, przepisuje `.meta` skryptów i PNG biblioteki. Zmieniaj pojedyncze
  wartości jednocześnie w `unity.py` i w scenie (patrz skill `ogrodek-skala-assetow`). `--tylko-ui` jest dla atlasu UI.
- Commituj tylko własne ścieżki.

## 4. Gdy coś nie działa

- Batchmode kończy się od razu z kodem ≠ 0: przeczytaj koniec `*.log`. Najczęściej jest to blokada projektu
  (otwarty Edytor) albo błąd kompilacji.
- Edytor w Safe Mode / błędy kompilacji: `grep "error CS"` w logu, napraw kod, uruchom ponownie.
- CI (runner `bok016-ogrodek` w biurze) bywa offline, a ten PC nie jest runnerem. Wynik lokalny opisz w PR jako lokalny.
