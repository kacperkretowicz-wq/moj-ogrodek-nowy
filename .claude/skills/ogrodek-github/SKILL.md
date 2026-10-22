---
name: ogrodek-github
description: Publikuje pracę nad „Mój Ogródek” na GitHubie bez gh CLI — push do właściwego zdalnego, PR, lista PR-ów, komentarz, odczyt CI przez API z tokenem z Git Credential Manager — i pilnuje zasad repo (bez merge bez zgody Kacpra, bez pushu na main, układ gałęzi P0/P1). Użyj przy „zrób PR”, „wypchnij”, „jaki jest najnowszy PR/commit” i gdy trzeba ustalić, na której gałęzi kontynuować.
---

# GitHub dla „Mój Ogródek” (bez `gh`)

## Zdalne i gałęzie

- `nowe` = `kacperkretowicz-wq/moj-ogrodek-nowy` (prywatne, **tu toczy się praca**). `origin` = stare
  `ember-isles-unity` (nie pushować tam pracy z nowego repo).
- Linia gałęzi na 21.10.2026: `main` ← PR #4 `codex/continue-2026-10-20` (P0) ← PR #5 `codex/p1-2026-10-20` (P1)
  ← PR #9/#10 szkielet NPC ← kolejne gałęzie Claude. Nowe gałęzie z pracą na grze opieraj na **najnowszym czubku
  linii P1**, a PR kieruj do `codex/p1-2026-10-20` z opisem „zawiera #…”.
- PR-y otwierane od `main` (np. #11) nie mają zmian z P0/P1. Zanim zaczniesz je kontynuować, sprawdź, czy ich
  kod nie dubluje P1: `git diff nowe/main...nowe/codex/p1-2026-10-20 -- <pliki>`.
- LFS gałęzi P1 jest tylko w `nowe`: `git -c remote.lfsdefault=nowe lfs fetch nowe <ref>` przed `switch`.

## Najnowsza aktywność

```bash
git fetch nowe --prune
git for-each-ref --sort=-committerdate refs/remotes/nowe --format='%(committerdate:iso) %(refname:short) %(subject)' | head
python .claude/skills/ogrodek-github/gh.py lista            # PR-y: numer, stan, gałęzie, tytuł
python .claude/skills/ogrodek-github/gh.py pr 11            # opis i liczby PR #11
```

## Publikacja

```bash
git push -u nowe <gałąź>
python .claude/skills/ogrodek-github/gh.py utworz <gałąź> codex/p1-2026-10-20 "Tytuł" opis.md
python .claude/skills/ogrodek-github/gh.py komentarz 11 komentarz.md
python .claude/skills/ogrodek-github/gh.py ci <gałąź>       # ostatnie przebiegi Actions dla gałęzi
```

`gh.py` pobiera token z `git credential fill` (Git Credential Manager) i **nigdy go nie wypisuje**. Nie wklejaj
tokenu do komend, plików ani URL-i.

## Zasady (od właściciela, obowiązują zawsze)

- **Bez merge** bez wyraźnej pisemnej zgody Kacpra. Samo „działaj” nie wystarcza. Bez pushu na `main`,
  bez przepisywania historii.
- Opis PR po polsku: co zmieniono, liczby z testów (lokalne czy CI), co nie zostało sprawdzone, decyzje tak/nie
  dla właściciela. Na końcu: `🤖 Generated with [Claude Code](https://claude.com/claude-code)`.
- CI: runner `bok016-ogrodek` jest na innym PC (biuro) i bywa offline. Ten PC (DESKTOP-OHQ9D7S) nie jest runnerem.
  Wynik lokalny opisz jako lokalny.
- Narzędzie `ccd_pr bind_pr` nie widzi repo `nowe` (origin worktree to stare repo). Status PR sprawdzaj przez `gh.py`.
- Commituj tylko własne ścieżki. Szum `.meta` z importu Unity cofnij (skill `ogrodek-unity-batch`).
