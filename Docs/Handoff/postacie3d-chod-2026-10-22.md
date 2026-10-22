# Handoff: postacie 3D — chód i scalenie PR #14 (22.10.2026)

Gałąź `claude/project-thread-l2bohk` → PR #14 (baza `claude/postacie-styl`). Praca przerwana na prośbę właściciela;
ten plik opisuje stan i kolejne kroki.

## Zrobione
- Wygląd przy obrocie 3/4, skala (wagi skóry normalizowane, `GraniceBryly`), chód w układzie ziemi (podparta stopa
  stoi), obrót krokami w miejscu, omijanie podpartej stopy — opis w PR #14 i `Docs/STAN_PROJEKTU.md`.
- 142bd8d: nogi w podkrokach ≤ 1/30 s przy długich klatkach; test EditMode `MapaPostac3DChodTests` (CI: PASS).
- 7376fee: powitanie z wygładzeniem 0,12 s (zwrot w lewo był na granicy progu `Obraca`); scenariusz mapy w CI PASS.
- Ostatni commit (ten handoff):
  - `MapaNpc.Krok`: postać 3D odsuwa się od sąsiada 0,16 j/s **po gruncie** (`WspolczynnikGruntu`), nie w kadrze.
    Przyczyna FAIL `SzkieletIChodMieszkancow` w CI na 7376fee (poślizg Basi 0,0126 j., Haliny 0,0423 j.): przy mijaniu
    odsunięcie w pionie kadru dawało 0,62 j/s po ziemi, kroki w miejscu nie nadążały, stopa wychodziła poza zasięg nogi.
    Zależy od losowego startu (czy Halina i Basia się spotkają). Lustro offline: bez poprawki 3/60 przebiegów > 3%,
    z poprawką 0/60 (`Tools/Postacie3D/podglad/sasiedzi`, README tam).
  - `MapaPostac3D.OpisPoslizgu`: stan nóg w klatce największego przesuwu (klatka, podkroki, v, marsz/kroki w miejscu,
    stopa od biodra w długościach nogi) — dopisywany do raportu `MapaScenariuszPostacie3D`.
- Przebiegi na PC właściciela (BOK-016, batchmode na `C:\Users\kretowicz_k\Desktop\wt-postacie3d`): 7376fee —
  EditMode 3/3, PlayMode 4/4 PASS, poślizg 0. Kadry: `C:\Users\kretowicz_k\Desktop\moj ogrodek nowy\Logs\Postacie3D-kadry-2026-10-22\`.
  Narzędzie kadrów chodu i listy sprite'ów zasłaniających postać (tymczasowy test PlayMode): gałąź
  `claude/project-thread-t7m6ac`, commit df882b4 na bazie 7376fee — tylko do powtarzania przebiegów, nie do scalania.

## Do zrobienia (kolejność)
1. CI na HEAD tej gałęzi (EditMode + PlayMode, etykieta `playmode` jest na PR). Przebieg 39797392155 na 787a23b
   nie dał wyniku testów: BOK-016 przeszedł offline w trakcie kroku Unity EditMode (krok został „in_progress”, job
   oznaczony failure po 13 min, logi 404, PlayMode w kolejce). To nie jest FAIL testu. Gdy runner wróci, uruchomić
   CI ponownie (re-run albo workflow_dispatch na tej gałęzi). Oczekiwane: zielone. Gdyby
   `SzkieletIChodMieszkancow` znów pokazał poślizg, raport ma teraz `najgorszy przesuw: …` — z niego czytać przyczynę.
   Run 39801083027 na 16cc374 czekał 22.10 wieczorem na runner (pending). **Lokalnie 22.10 wieczorem** (PC
   DESKTOP-OHQ9D7S, Unity 6000.6.6f1, batchmode na worktree `wt-mapa`, HEAD z testem z pkt 2): EditMode 415 /
   332 PASS / 0 FAIL / 83 SKIP (pominięcia zamierzone, jak w linii bazowej), PlayMode 6/6 PASS;
   `SzkieletIChodMieszkancow`: poślizg 0,00000 j. u Basi, Zdzisława i Haliny (33/28/30 podparć), korelacja nóg
   −0,72/−0,71/−0,73. To wynik lokalny, nie CI.
2. ~~Deterministyczny test EditMode spotkania Haliny i Basi~~ — zrobione:
   `MapaNpcRuchTests.SpotkaniePostaci3DBezPoslizguPodpartejStopy` (dwa `MapaNpc` z `Postac3D` z `MapaPostac3D.Zbuduj`,
   trasy i wysokości ze sceny, 30 kl./s, 10 s, trzy starty z `sasiedzi/det.py`). Z poprawką: poślizg 0,0% w każdym
   przypadku. Bez poprawki (lokalnie cofnięta linia `odsuniecie` w `MapaNpc.Krok`): 3/3 FAIL, Halina 27,6%, 32,9%
   i 64,2% podparcia (lustro: 32,9% i 64,1% dla dwóch ostatnich startów).
3. Scalenie (zgoda właściciela w wątku: „na wszystko masz pozwolenie”, wcześniej plan scalania zaakceptowany):
   - PR #15 (cienie/trawa przy trasach, inny wątek) → do `claude/project-thread-l2bohk` (merge commit), potem CI
     z playmode na wspólnym HEAD (#15 skraca trasę Haliny o 0,05 j. — sprawdzić, że chód dalej przechodzi);
   - PR #14 → `claude/postacie-styl` (merge commit) po zielonym CI;
   - dać znać wątkowi scalania, że `postacie-styl` gotowa — on scala #13 do `main`.
4. Zaktualizować opis PR #14 (sekcja Weryfikacja) o wynik CI z punktu 1.

## Uwagi dla właściciela (bez decyzji blokujących)
- Halina: pasma włosów pod rondem kapelusza wyglądają jak szare pasy na oczach; drobne ciemne plamki na tyle sukienki.
- Trzcina-013 ma ten sam `sortingOrder` co Zdzisław w jednym miejscu trasy i cienka kreska przecina mu nogę (remis
  sortowania). Drzewo 236 przed Basią zasłania ją zgodnie z kolejnością; #15 zmienia jego podstawę (817 → 793).

## Zasady pracy na PC właściciela
- Unity tylko w batchmode na osobnym worktree, nigdy żywy projekt ani okna Editora; niczego nie commitować z PC.
- Nie uruchamiać Unity, gdy działa Unity.exe z `-testPlatform` (runner CI `C:\actions-runner` na tym samym PC):
  drugi Unity daje długie klatki i fałszywe FAIL w PlayMode. Inne wątki też tego przestrzegają.
- Binarki poza LFS (`-filter binary`), bo chmura nie wysyła do lfs.github.com.
