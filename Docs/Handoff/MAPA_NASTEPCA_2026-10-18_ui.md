# Mój Ogródek — przekazanie po wyglądzie UI wg R04/R07 (18.10.2026, wieczór)

Worktree `C:/Users/Zdalny/Desktop/Nowy folder (4)/wt-mapa`, gałąź `claude/mapa-wg-zdjecia`, lokalny commit
bez pushu (po T14 `b777ec5`). Unity 6000.6.6f1 wyłącznie batchmode. Zastane i nie nasze (nie stage'ować,
nie resetować): `.meta` W2 (`Assets/Scenes/W2/Generated/*.meta`, zmodyfikowane i 8 nieśledzonych `shadow-*`)
oraz `ProjectSettings/ProjectVersion.txt`. Po każdym Unity: `git checkout HEAD -- Assets/Resources/`
(PlayMode usuwa `GDKEditionAutoGen*`) i `python Tools/Mapa/unity.py`.

## Stan

- Stragan „Kup/Sprzedaj” i HUD w wyglądzie R04/R07 — opis, testy, checklista i ograniczenia:
  `Docs/Evidence/UI-R04/README.md`; porównania `Docs/Evidence/UI-R04/compare/`.
- Zestaw UI: `Tools/Mapa/ui.py` → `Assets/Art/Mapa/UI/ui_atlas.png` + `Assets/Art/Mapa/ui.json`; źródła
  wyostrzone w `ArtDirection/References/UI_2026-10-18/` (LFS). Kolejność: `ui.py` → `unity.py` →
  `sprawdz_unity.py` (jest też w `wszystko.py`). Opis elementów: `Tools/Mapa/README.md` („Wygląd UI wg R04/R07”).
- Kod: `MapaStragan.cs` (stragan), `MapaWyglad.cs` (podmiana HUD w grze), `MapaSkalaObramowania.cs`
  (obramowania 9-slice), `MapaStanPrzycisku.cs` (napis wyłączonej pigułki, ikona wg napisu),
  `MapaOdznakaCeny.cs` (ceny w Sklepie), `GardenDrawerTouchLayout.cs` (tło karty nie jest ikoną), `MapaGra.cs` (`wyglad`, `Ui()`, `OtworzStragan(klient, sprzedaz)`).
  Scenariusz: `MapaScenariusz.SprawdzStragan` (Kup) i kontrola wyglądu na starcie; jabłoń wybierana
  deterministycznie (wcześniej losowy FAIL przez 180 s odnowienia drzewa).

## Pułapki

- **Dysk C: tego PC jest prawie pełny** (po sesji ok. 5 GB wolne; w trakcie PlayMode padł zapis klatek: Win32 IO 112).
  Każdy PlayMode z `-mapaFilmDir` zapisuje ok. 1,1 GB do `Logs/<katalog>` — katalog musi być nowy i pusty, a po
  przebiegu warto go usunąć. W `Logs/` leży ok. 14 GB starszych filmów z poprzednich sesji (decyzja właściciela).
- Bramki czasu klatki (+15%) są wrażliwe na obciążenie PC (równolegle działają ChatGPT/Codex/Claude): przy FAIL
  czasu z niezmienionymi draw calls powtórz przebieg, zanim zaczniesz optymalizować.
- Napisy w heredoc Bash (`<<'EOF'`) z polskimi cudzysłowami „” potrafią rozbić parser — łatki pisz do pliku
  w scratchpadzie i uruchamiaj `python plik.py`.
- `GardenDrawerTouchLayout` rozpoznaje ikonę karty po tym, że `Image` ma sprite — tło karty ze sprite'em
  zostaje przestawione jak ikona. Dlatego `MapaWyglad` nie rusza przycisków w `ScrollRect`.
- `GetComponent<T>() ?? AddComponent<T>()` w Edytorze może zwrócić „fałszywy null” — używaj `TryGetComponent`.
- Pola tekstu niższe niż ~1,8 × rozmiar czcionki z `Truncate` w ogóle nie rysują napisu (Baloo 2) —
  `MapaWyglad` przełącza je na `Overflow`; nowe etykiety buduj z `VerticalWrapMode.Overflow`.
- Osobne tekstury UI rozbijają batching: budżet scenariusza (Ogród ≤ 79,35, Mapa ≤ 139,15 draw calls) pilnuje
  tego — nowe elementy UI dodawaj do atlasu w `ui.py`.

## Decyzje właściciela (otwarte)

1. Dok: 4 wejścia dziś vs 5 z decyzji 15.10 (Sklep, Spiżarnia, Urządź, Okolica, Album) — Urządź/Album bez ekranów.
2. Nasiona w dwóch miejscach (arkusz „Sklep z nasionami” i stragan „Kup”) — ujednolicić (np. dok Sklep → stragan).
3. Premia pierwszych zakupów Basi (JS: „+70%”) — T14.
4. Przed T23: Kronika od rozdziału 3 i płatne miejsca bez funkcji; potem T15.
5. Grafika mapy: pas przy 074 i krótkie duchy obrysu 050/052/086 (karta sesji „Mapa: duchy obrysu i pas 074”).
