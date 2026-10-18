# Mój Ogródek — przekazanie po T14 (18.10.2026)

Worktree `C:/Users/Zdalny/Desktop/Nowy folder (4)/wt-mapa`, gałąź `claude/mapa-wg-zdjecia`. Dwa lokalne
commity tej sesji (bez pushu): walidacja V8 (`47590e0`) i T14 (kolejny commit; `git log -2 --oneline`).
Unity 6000.6.6f1, Built-in RP, wyłącznie batchmode na worktree. Zastane i nie nasze (nie stage'ować,
nie resetować): 191 `.meta` W2 + `ProjectSettings/ProjectVersion.txt` (zmodyfikowane), 8 nieśledzonych
`Assets/Scenes/W2/Generated/shadow-*.meta`. Po każdym Unity: przywróć z HEAD `Assets/Resources/GDKEditionAutoGen*`
(PlayMode je usuwa) i uruchom `python Tools/Mapa/unity.py` (odtwarza `.meta` mapy).

## Stan

- **V8** zwalidowany i zacommitowany — wyniki: `Docs/Handoff/MAPA_NASTEPCA_2026-10-18_v8.md`, sekcja 5.
  Pas odsłonięcia 074 i krótkie duchy obrysu 050/052/086 pozostają widoczne (brak odbioru grafiki).
- **T14** (stragan z Basią, sprzedaż partii) wykonany: `Docs/Evidence/T14/README.md` (checklista, testy,
  ograniczenia). Final: EditMode 23/23, PlayMode 215 PASS / 0 FAIL, budżet PC w limitach +15%.

## Decyzje właściciela (blokują kolejne karty)

1. **T14 — premia pierwszych zakupów Basi** (JS pokazywał „premia +70%”): wprowadzić premię/prezent czy
   zostać przy zwykłej zapłacie? Bez źródła `stall.js` nie dodano liczby.
2. **T23** (fabuła, sąsiedzi, cele; zależy też od T18): czym zastąpić zadania Kroniki od rozdziału 3
   (`decor`/`animals` nie mają źródła postępu) i czy miejsca płatne bez funkcji (m05, m08, m09, m12,
   szklarnia-3) mają dostać „Wkrótce” bez zakupu, czy funkcję (T21/T22/T29). Oba punkty z sekcji 3 V8.
3. **T15** (bezpieczeństwo zapisu): karta nie wymaga decyzji gry; blokada `NativeGarden` po T13/T14 jest
   wolna. Do potwierdzenia: start T15 przed T23 i zakres testów kill/uszkodzenia (karta T15).
4. Pozostałe z sekcji 3 V8: pary 17–24, HUD (chip Kroniki 34 dp, tekst 9 dp → T10).

## Następne kroki

- Po decyzjach: T15 (zapis), potem T23. Grafika mapy: pierścień wykluczeń/AA w `buduj.odsloniecie()`
  dla brzegów 074/050/052/086, potem liściaste 051/053.
- Opcjonalnie: build Android offline (kopia ProjectSettings przed i bajtowe przywrócenie po), test na telefonie.

## Komendy (Git Bash)

```bash
U="/c/Program Files/Unity/Hub/Editor/6000.6.6f1/Editor/Unity.exe"
P='C:\Users\Zdalny\Desktop\Nowy folder (4)\wt-mapa'
"$U" -batchmode -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\em.log" -runTests -testPlatform EditMode -testFilter "MapaOgroduTests;MapaStraganTests;T02ProtectedGardenTests;MapaAndroidPermissionsTests;MapaAudioPreferencesTests" -testResults "$P\\Docs\\Evidence\\<katalog>\\em.xml"
"$U" -batchmode -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\pm.log" -runTests -testPlatform PlayMode -testFilter MapaGraTests -testResults "$P\\Docs\\Evidence\\<katalog>\\pm.xml" -mapaFilmDir "Logs/<nowy>" -mapaPlayDir "Docs/Evidence/<nowy>"
```
