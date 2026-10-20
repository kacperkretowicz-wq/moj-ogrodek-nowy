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

## Wyniki CI PR #6 (run 39414807143, `8102419`)

- **EditMode: nie uruchomiony** — Unity zakończyło się przed importem (`Could not connect to IPC stream "Upm-…"`,
  Package Manager na runnerze). Brak results.xml; ponowiony kolejnym pushem.
- **PlayMode: NUnit 5 PASS / 1 FAIL; scenariusz FAIL (2)**. Budżety (te same progi): spoczynek Ogród max 76 ≤ 79,35,
  Mapa max 138 ≤ 139,15; **aktywne efekty Ogród max 70** (wcześniej 80 na `089e5d3`), Mapa max 137 ≤ 139,15.
  Pomiar aktywnych efektów obejmuje sadzenie/lot/odżycie i nie jest osobnym pomiarem samej wody (attribution v2).
- Dwa FAIL to sadzenie (`MapaSadzenie`, poza tym PR): „rzeczywista łopatka zmienia pozycję, nasiono spada przed
  kiełkiem” i „rzeczywista grafika nasiona opada do ziemi”. Poprawka współrzędnych `b81c742` nie wystarczyła.
  Kolejny push dopisuje do komunikatów pozycje, wiek animacji, deltaTime i alfę kiełka, żeby następny PM pokazał
  przyczynę zamiast samego FAIL.

## Wyniki CI PR #6 (run 39417405824, `b241f5e`)

- **EditMode: 379 / 294 PASS / 2 FAIL / 83 SKIP.** Dawne 6 FAIL oraz 4 `MapaDokWarstwyTests` przechodzą.
  FAIL 1: DepthRule — 6 przypisań spoza baseline (2× `GardenWaterRingBatch`, 2× `MapaPrzenikanie`, 2× `MapaNagroda`).
  Wszystkie kopiują warstwę/order istniejącego renderera albo kładą kanwę modalu nad HUD; dopisane do
  `depth-baseline.json` po przeglądzie kodu (bez oględzin kadru; klucze i klasyfikacja jak w `DepthCodeScanner`).
  FAIL 2: nowy test geometrii kręgów oczekiwał alfy 0,325 z dokładnością 1e-4, a kolor wierzchołka jest 8-bitowy
  (83/255); test porównuje teraz z kolorem kręgu i dokładnością 1/255.
- **PlayMode: budżety PASS** (spoczynek Ogród max 71, Mapa 138). Dwa FAIL sadzenia z wartościami: w chwili kontroli
  `wiek` = 0,660 zamiast ~0,33. Przyczyna: `MapaSadzenie.LateUpdate` w klatce startu dodawał `deltaTime` klatki sprzed
  sadzenia (po długiej klatce 1/3 s przez `maximumDeltaTime`), a licznik kiełka w `MapaRabata.Update` tej klatki
  nie liczył — łopatka i nasiono wyprzedzały kiełek. Poprawka: animacja nie postępuje w klatce startu.

## Wyniki CI PR #6 (run 39420713213, `5ae2c94`)

- **EditMode: zielony** (pierwszy pełny zielony EM P1).
- PlayMode próba 1: scenariusz mapy PASS (sadzenie naprawione); FAIL tylko scenariusz nagród na dwóch kontrolach czasu
  (30,3 ms/klatkę ogród przy limicie 17,3; okno spokoju 1 s liczone `unscaledDeltaTime` vs czas rzeczywisty) —
  zależne od obciążenia stacji roboczej z runnerem. Próba 2 (ponowienie): nagrody PASS, ale scenariusz mapy FAIL
  „Budżet aktywnych efektów Ogród: max 80” (wcześniej 70 i 77). Pomiar obejmuje odżycie po prawdziwym podlewaniu,
  więc ~8 odprysków × 2 krople (osobne SpriteRenderery) jest nadal aktywne, a pełna animacja sadzenia (po poprawce)
  trwa dłużej i nakłada się na nie. Poprawka: `GardenWaterRingBatch` łączy też krople (te same wierzchołki/UV Sprite,
  kolor, order+1, materiał z teksturą sprite'a) — oczekiwany zysk do ~15 draw calls przy podlewaniu; do pomiaru.

## Wynik końcowy PR #6 (run 39423453795, `308364f`) — ZIELONY

- **EditMode: 380 / 297 PASS / 0 FAIL / 83 SKIP.**
- **PlayMode: 6 / 6 PASS** (scenariusz mapy z budżetami aktywnych efektów, sadzenie, nagrody na osobnym profilu).
- To CI z runnera `bok016-ogrodek` (Editor, batchmode z GPU), nie odbiór na telefonie (T17) ani oględziny ruchu postaci.

## Dalej (bez zmian względem raportu Codex)

Po zielonym EM: 4 testy `MapaDokWarstwyTests`, PM `SzkieletIChodMieszkancow`, nagrania ruchu postaci, pełny PM
z budżetami, potem A8/A9/P2. PR #3 jest historyczny (zastąpiony przez PR #4/#5).
