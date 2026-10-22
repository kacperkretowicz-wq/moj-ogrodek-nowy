# P1 — surowe wyniki checkpointu, 20.10.2026

Główne przekazanie: `Docs/Handoff/PRZEKAZANIE_CODEX_2026-10-20_P1_W_TOKU.md`.

Pliki są kopiami konkretnych historycznych uruchomień, nie wynikiem całego końcowego commita publikacji:

- `p1-089e5d3-playmode-*`: pełny wcześniejszy PM, 1/2 NUnit PASS; scenariusz317PASS/5FAIL. Jeszcze przed A3/nagrodami/nowym szkieletem.
- `p1-87d650f-editmode-*`: 20/20PASS po naprawie fixture lifecycle.
- `p1-87d650f-lifecycle-playmode-*`: 2/2PASS rzeczywistego lifecycle Unity.
- `p1-64124f7-compile.log`: kontrola typów runtime+testów na prawdziwych DLL, 0błędów/88ostrzeżeń. Nie uruchamia testów ani Unity.
- `p1-final-0f49f4a-compile.log`: końcowa kontrola wszystkich źródeł runtime+testów z merge doku i zapisanym WIP, **0błędów/88ostrzeżeń,11,67s,exit0**. Dalsze zmiany tylko dokumentacji/logu. Nie zastępuje6FAIL ostatniego uruchomienia silnika.
- `p1-ebdb82e-editmode-*`, `ebdb82e-failures.json`: **63przypadki,57PASS/6FAIL**. Pięć wyjątków A3 ObjectDisposed, jedna asercja pozy szkieletu. To ostatni wynik silnika przed przerwaniem.
- `p1-b81c742-attribution-v2-*` i `attribution-*-v2.csv`: diagnostyka18aktywnych+18settled okien po180klatek. Jej NUnitPASS nie dowodzi spełnienia progów. Największe szczyty przy wodzie; nie pomijać rzeczywistego przekroczenia draw calls.

Surowe XML zachowano bez zmiany bajtów. W summary zostały oryginalne absolutne ścieżki operatora. Pełne logi/importbackup/kadry są nadal lokalnie w `.../work/unity-validation/`; kluczowe dane do kontynuacji zapisano tutaj i w archiwum handoff.

P0 ma osobne dowody i zielone CI39404139758 na dbc7d44. Nie przenosić tego PASS na P1. Brak testu telefonu/T17 oraz nagrania i wizualnego odbioru nowych szkieletów.
