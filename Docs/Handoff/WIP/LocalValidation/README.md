# Pomocnicze narzędzia sesji — archiwum

To kopie lokalnych skryptów użytych w tej sesji. Nie uruchomiono ich z tego katalogu. Oryginały są w `C:/Users/kretowicz_k/Documents/Codex/2026-10-20/pol-2/work/`.

- `run-unity-validation.ps1`: ukryty batchmode z GPU; pilnuje, aby projekt i wyniki znajdowały się pod jego własnym `work/`. Po skopiowaniu w inne miejsce przeczytaj i dostosuj ograniczenia, nie obchodź ich przypadkowo.
- `backup-baseline.py`, `switch-validation-snapshot.py`: backup i weryfikowany restore importów przed zmianą refu w warm kopii. Wymagają zgodnego manifestu/listy/hashów/HEAD. Nie odtwarzaj zmian w produkcyjnej kopii na podstawie obcego backupu.
- `P1EfektyAtrybucjaTests.cs.txt`: tymczasowy diagnostyczny fixture v2, użyty na `b81c742` wyłącznie w kopii walidacyjnej. Rozszerzenie txt celowo zapobiega kompilacji. To diagnostyka przyczyny draw cost, nie test zaliczający budżet; patrz CSV/XML i przekazanie.

Kolejne uruchomienie wymaga osobnego źródłowego SHA, wolnego slotu komputera (również CI) i nowego katalogu wyników. Nie wklejać wszystkich scratch plików do Assets.
