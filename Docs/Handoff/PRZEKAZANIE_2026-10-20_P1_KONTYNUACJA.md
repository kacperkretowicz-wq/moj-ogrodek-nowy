# P1 — kontynuacja 20.10.2026 (Claude, chmura, bez Unity)

Kontynuacja `PRZEKAZANIE_CODEX_2026-10-20_P1_W_TOKU.md`, punkty 1 i 4 (6 FAIL EditMode i budżet aktywnej wody).
Gałąź `claude/project-thread-jdj9rd` wychodzi z HEAD PR #5 (`001565a`) i jest proponowana do PR #5 osobnym PR.
W chmurze nie ma Unity ani LFS: wykonano wyłącznie kontrolę typów offline (referencje 2021.3, tymczasowy
lokalny stub `SpriteSkin` tylko do kontroli, niezacommitowany). Jedyne błędy to trzy znane z README
(`FindObjectsByType()`, `initializePotentialDrag`). **Wyniki Unity: oczekują na CI tego PR.**

## 1. Pięć `MapaWzrostTests` — `ObjectDisposedException` w `MapaPrzenikanie.Odczytaj`

Przyczyna: `Odczytaj` pobierał `GetVertexAttribute(Position)`, potem `GetVertexAttribute(TexCoord0)` z tego
samego Sprite i dopiero wtedy czytał `punkty[0]` (linia 95). Drugie wywołanie zwalnia uchwyt bezpieczeństwa
pierwszego widoku (`Length` nie sprawdza uchwytu, indeksator tak — stąd wyjątek dokładnie przy pierwszym odczycie
elementu). Poprawka: pozycje są w całości odczytane (min/max, indeksy j/k, p0/p1/p2) przed pobraniem UV; po nim
czytane są tylko `uv[0]`, `uv[j]`, `uv[k]`. Bez alokacji, bez zmiany asercji i bez łapania wyjątku.

## 2. `MapaNpcSzkieletTests.PozaAnimatoraJestKopiowanaRazBezPodwojnegoZgiecia` — 2,32e-5 > 1e-5

Przyczyna: `Kopiuj` ustawiał kość przez światową rotację źródła i iloraz `lossyScale`. W teście `head` jest obrócony
(-7°) pod niejednorodnie skalowanym `UpperBody` (1; 1,006) — macierz świata źródła ma ścinanie, którego
`lossyScale` nie odtwarza. Poprawka: lokalna macierz kości = `rodzic⁻¹ · zrodlo · T(offset)`, rozłożona na TRS.
Gdy rodzic kości odpowiada rodzicowi źródła (Spine↔UpperBody, Head↔head, Shoulder↔arm) wynik jest dokładny także
przy ścinaniu. Tolerancja 1e-5 bez zmian.

## 3. Woda — draw calls aktywnych kręgów

`GardenWaterRingBatch` (nowy) składa w `GardenWaterImpact.LateUpdate` geometrię aktywnych kręgów o tym samym
sorting layer/order/materiale w jedną ogrzaną siatkę (max 4 grupy order; deszcz na różnych rabatach dostaje osobne
grupy). Kręgi źródłowe mają tylko `forceRenderingOff`; pula 12, czas 0,42 s, promień, kolor/alfa, szerokość
(z `widthMultiplier`, więc i skala mapy), 16 punktów oraz krople na order+1 pozostają w `GardenWaterSplash`
bez zmian. Grupa kopiuje warstwę GameObject widocznego kręgu (mapa ukrywa stary świat przez warstwę).
Geometria odtwarza LineRenderer: loop, alignment View, bez narożników — dwa wierzchołki ±szerokość/2 prostopadle
do (p[i+1]−p[i−1]). Oczekiwany zysk: ~8 kręgów → 1 draw call (pomiar attribution v2: ogród 85 vs 76, limit 79).
**To hipoteza do pomiaru**: wymaga pełnego PM z budżetami (ogród/mapa, woda i sadzenie+woda) oraz oględzin
kadru A/B. Krople (SpriteRenderer) nie zmienione.

Nowe testy EditMode: `GardenWaterRingBatchTests` (4): jedna siatka dla 8 kręgów, geometria/szerokość/kolor,
osobne ordery deszczu, oddanie rysowania po wygaszeniu i `Przywroc`.

## Dalej (bez zmian względem raportu Codex)

Po zielonym EM: 4 testy `MapaDokWarstwyTests`, PM `SzkieletIChodMieszkancow`, nagrania ruchu postaci, pełny PM
z budżetami, potem A8/A9/P2. PR #3 jest historyczny (zastąpiony przez PR #4/#5).
