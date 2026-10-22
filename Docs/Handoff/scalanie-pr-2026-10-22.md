# Scalanie otwartych PR-ów — stan i instrukcja (22.10.2026)

Kacper przerwał prace 22.10 ok. 14:33. Niczego nie scalono do `main`. Ten plik opisuje stan i kolejne kroki dla następnego agenta.

## Stan na 22.10, 14:35

`main` = `b2e6072` (scalone tylko #1 i #2).

Otwarte PR-y tworzą jeden liniowy stos, każdy zawiera poprzedni:

```
main ← #3 ⊂ #4 ⊂ #5 ⊂ #7 ⊂ #9 ⊂ #10 ⊂ #12 ⊂ #13 ← #14 ← #15
```

| PR | Gałąź | Baza | Stan |
|----|-------|------|------|
| #3 | claude/project-thread-572om5 | main | draft, zawarty w #4 |
| #4 | codex/continue-2026-10-20 | main | CI zielone (EditMode + PlayMode) |
| #5 | codex/p1-2026-10-20 | **main** (przestawione) | draft |
| #7 | claude/project-thread-jdj9rd | **main** (przestawione) | draft |
| #9 | claude/szkielet-poprawki | **main** (przestawione) | |
| #10 | claude/szkielet-chod | **main** (przestawione) | |
| #12 | claude/logika-skala | **main** (przestawione) | zawiera analizę gatunku z #11 |
| #13 | claude/postacie-styl (`74e38ec`) | **main** (przestawione) | mergeable clean, CI EditMode zielone; PlayMode na `74e38ec` miał 1 FAIL skali postaci 3D (naprawiany w #14) |
| #14 | claude/project-thread-l2bohk (`224e93c`) | claude/postacie-styl | wygląd i chód NPC 3D; poprawka poślizgu stopy przy spotkaniu tras wypchnięta w `224e93c`, CI z etykietą `playmode` jeszcze nie przeszło |
| #15 | (NPC pod cieniami mapy) | gałąź #14 | CI zielone |
| #8 | cursor/cloud-agent-env-3204 | main | draft, 2 pliki dokumentacji; konflikt tylko w `Docs/STAN_PROJEKTU.md` ze stosem |

Zrobione:
- **#11 zamknięty bez scalania** (kod dublował #4, analiza przeniesiona do #12).
- Bazy #5, #7, #9, #10, #12, #13 przestawione na `main`, żeby scalenie szczytu stosu oznaczyło je jako scalone.

## Do zrobienia, w tej kolejności

1. **Potwierdzić #14**: poprawka poślizgu stopy (`224e93c`) jest wypchnięta; poczekać na zielone CI z etykietą `playmode`. Szczegóły NPC: `Docs/Handoff/postacie3d-chod-2026-10-22.md` na gałęzi `claude/project-thread-l2bohk`.
2. **#15 → gałąź #14** (merge commit), potem **#14 → `claude/postacie-styl`** (merge commit), po zielonym CI na wspólnym HEAD.
3. **#13 → `main` zwykłym merge commitem (nie squash, nie rebase).** Dzięki temu GitHub sam oznaczy #3, #4, #5, #7, #9, #10, #12 jako scalone. Sprawdzić, że tak się stało; jeśli któryś został otwarty, zamknąć z komentarzem „zawarty w #13”.
4. **#8**: zrobić merge `main` do gałęzi (lub przenieść commit na nową gałąź od `main`), rozwiązać konflikt w `Docs/STAN_PROJEKTU.md` (zachować obie sekcje), scalić.
5. Usunąć stare gałęzie bez PR-ów, już zawarte w `main`: `claude/project-thread-2o3ezr`, `claude/project-thread-27v3cy` (z sesji w chmurze push `--delete` był odrzucany). Po kroku 3 można też usunąć gałęzie scalonego stosu.

## Uwagi

- Kacper zgodził się na ten plan (scalanie i zamykanie) i nie chce okienek z pytaniami — przy wznowieniu można działać bez dodatkowej zgody, chyba że powie inaczej.
- CI bez etykiety `playmode` uruchamia tylko EditMode; przed scaleniem zmian w NPC dodać etykietę.
- Runner `bok016-ogrodek` bywa offline — anulowane `plan` to brak runnera, nie błąd kodu.
- Atlasy `Postacie3D` są poza LFS (`.gitattributes` w #14), bo chmura nie wysyła do lfs.github.com.
