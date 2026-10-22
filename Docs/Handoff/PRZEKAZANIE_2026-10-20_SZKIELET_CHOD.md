# Przekazanie: naturalny chód NPC (krok 3 planu szkieletu, 20.10.2026, noc)

Kontynuacja `PRZEKAZANIE_2026-10-20_SZKIELET_POPRAWKI.md` (PR #9). Gałąź `claude/szkielet-chod` wychodzi z `claude/szkielet-poprawki`, więc PR do `codex/p1-2026-10-20` zawiera też commity PR #9 i PR #7.
Praca lokalna na PC z Unity 6000.6.6f1 (batchmode na worktree). Bez żywego Edytora i bez nagrań (Kacper ich na razie nie chce).

## Dlaczego chód był nienaturalny (liczby)

Przy 0,22 j/s postać przechodzi ~0,9 swojej wysokości na sekundę, a noga biodro–kostka ma tylko 19–31 px przy wysokości 124 px. Dawna logika:
- lądowała stopą 0,14 cyklu przed biodrem, a podparcie trwało 0,56 cyklu, więc podparta stopa wyjeżdżała daleko za zasięg;
- przez to ~4 razy na sekundę następowało wcześniejsze oderwanie (`wczesnyLot`), w symulacji obie stopy były w powietrzu przez 30–37% czasu, a kadencja wynosiła ~4,7 kroku/s.

To czytało się jak podskok albo trucht.

## Nowy model (MapaNpcSzkielet, stałe na górze klasy)

Strojenie zrobiono w `Tools/AnalizaSzkieletu/gait_v2.py`. Ten skrypt to port 2D tego samego algorytmu na prawdziwych punktach riga.

- **Faza z przebytej drogi.** Długość cyklu wynika z zasięgu nogi: `S = 2·Wysieg·L / UdzialPodparcia`, przy `Wysieg = 0,38` i `UdzialPodparcia = 0,58`. Prędkość naturalna to `S · Kadencja / 2`, przy `Kadencja = 2,1` kroku/s.
- **Prędkość.** `MapaNpc.PredkoscChodu = min(predkosc, PredkoscNaturalna)`. Postacie chodzą 30–45% dawnej prędkości (dokładne liczby z mapy niżej). Wartości `predkosc` w scenie zostały bez zmian (0,22).
- **Podparcie 58% cyklu.** Zawsze jest chwila podwójnego podparcia, a stopa odrywa się tylko wtedy, gdy druga stoi. Obie stopy nigdy nie są w powietrzu.
- **Lądowanie.** Kostka ląduje `+Wysieg·L` przed biodrem w chwili przyziemienia. Punktem neutralnym jest kostka pod biodrem, a nie spoczynkowe ugięcie grafiki: lewa noga Zdzisława ma w A5 kostkę 4 px za biodrem.
- **Miednica jak odwrócone wahadło.** Opada tylko tyle, by podparte stopy były w zasięgu `0,99·L`. Opadanie jest natychmiastowe, a wznoszenie ograniczone do `1,2·L/s`.
  - Pod koniec wymachu miednica zapowiada lądowanie.
  - Na początku wymachu trzyma odrywaną stopę w zasięgu IK.
  - Kołysanie wynosi ~2% wysokości postaci, bez podskoku. Najniżej miednica schodzi w podwójnym podparciu, a w środku podparcia noga jest prawie prosta.
- **Głębia ekranu.** Podparta stopa stoi w świecie w osi X, a w osi Y idzie z ziemią postaci. W widoku z przodu ruch w górę i w dół ekranu to głębia, więc nie rozciąga nogi i nie wywołuje przysiadu. W pionie nogi nadal kroczą.
- **Wymach.** Unoszenie stopy wynosi `0,06·L`, a kolano w wymachu zgina się do ~40–47° (wcześniej do ~110°). Wymach liczy się od chwili przekroczenia fazy podparcia, więc przy rzadkich klatkach stopa nie nadrabia spóźnienia.
- **IK przez `atan2`.** Kąty IK liczy `atan2` zamiast `Vector2.SignedAngle`. `SignedAngle` używa acos, który przy prawie prostej nodze gubił ~0,02°, czyli ~1e-5 świata.
- **Postój.** Podparte stopy stoją cały czas, a stopa w wymachu kończy lot w czasie i ląduje pod biodrem. Potem, po jednej, dostawiamy stopy do pozy spoczynkowej (0,26 s na krok). Na końcu IK i obniżenie miednicy wygaszają się w 0,4 s do pozy Animatora.
  - Wygaszanie nie może być krótsze: prawe kolano Basi i Haliny jest w grafice lekko ugięte do tyłu, a IK zgina je do przodu. Przy 0,125 s ta różnica przesuwała stopę o ~3e-4 na klatkę.
  - Pełne zatrzymanie trwa ≤ ~1,1 s.
- **Ruszenie.** Faza wynika z bieżącego układu stóp (`Synchronizuj`). Z miejsca pierwszy jest pół kroku: jedna noga zaczyna w połowie wymachu, druga jest w połowie podparcia. Ruszenie w trakcie dostawiania kontynuuje wymach z bieżącego miejsca.
- **Zwrot.** Obraz kopii odbija się wokół punktu stóp (`Postac = poz − OdsuniecieStop`), a kotwice i wymach odbijamy wokół `poz.x`. Poza nóg w przestrzeni postaci trwa dalej, bez zerowania `udzial` i bez przeskoku do pozy spoczynkowej. Chód nie jest już wyłączany na czas zwrotu.
- **Bezpiecznik.** Jeśli podparta stopa wymagałaby opadu miednicy poniżej `−0,3·L`, odrywa się wcześniej (licznik `WczesneOderwania`, w testach 0).

Nowe odczyty: `PredkoscNaturalna`, `DlugoscKroku`, `NogiAktywne`, `ObieStopyWPowietrzu`, `Przyziemienia`, `WczesneOderwania`, `PoslizgStop`, `OpadMiednicy`.

## Testy

**Nowa klasa EditMode `MapaNpcChodTests` (14 przypadków)** na kopiach prawdziwych NPC. Próg poślizgu to `0,001·wysokości` na klatkę, ten sam co w PM.
- `RownyChodMaKadencjeSpaceruIStoiNaPodpartejStopie` (Basia przy 30 i 60 FPS, Halina, Zdzisław) sprawdza w każdej klatce:
  - kadencja 1,8–2,2 kroku/s, podparcie 0,55–0,62;
  - 0 klatek z obiema stopami w powietrzu, 0 wcześniejszych oderwań;
  - kotwica < 1e-4, poślizg < 1e-5;
  - kolano w wymachu ≤ 60°, kołysanie miednicy < 3% wysokości.
- `ZatrzymanieKonczyKrokIDostawiaStopyBezPoslizgu` (3 postacie × 5 chwil zatrzymania, czyli różne fazy kroku):
  - nigdy obie stopy w powietrzu, poślizg ≤ próg;
  - w ≤ 1,5 s poza Animatora (`BladPozyZrodlowej` < 1e-5, kąty nóg < 0,01°).
- `RuszenieZMiejscaBezPrzysiaduIPoslizgu`: rozpęd jak w `MapaNpc`, bez przysiadu (opad > −3% wysokości).
- `ZwrotWChodzieOdbijaKotwiceBezZerowaniaIPoslizgu`: zawrót po łuku 180° z odbiciem obrazu przy `|kierunek.x| > 0,2`. `UdzialChodu` nie spada poniżej 0,99, a poślizg mieści się w progu także w klatce odbicia.
- `ChodWGoreEkranuKroczyBezRozciaganiaNog`: chód pionowy, nogi kroczą, miednica nie kuca (> −1% wysokości).

**Pomiar w Unity** (ten sam układ co w testach, skala kopii 0,2, wysokość 0,25):

| | kadencja | podparcie | kolano w wymachu | kolano w podparciu | kołysanie |
|---|---|---|---|---|---|
| Basia | 2,15 | 0,582 | 39,5° | 35,0° | 1,75% wys. |
| Halina | 2,15 | 0,580 | 39,8° | 38,3° | 2,10% wys. |
| Zdzisław | 2,15 | 0,570 | 46,7° | 42,5° | 2,17% wys. |

Większe zgięcie w podparciu dotyczy nogi z tyłu tuż przed oderwaniem, jak w naturalnym chodzie.

**Zmiany w istniejących testach** (progi bez zmian):
- `MapaNpcSzkieletTests.ProceduraNieZapisujeKosciAnimatoraAPoZatrzymaniuWracaDoIchPozy` czeka 90 klatek zamiast 30 i dodatkowo sprawdza `NogiAktywne == false`. Szkielet nie ściąga już stóp do pozy (to był poślizg), tylko kończy krok i dostawia stopy.
- `MapaScenariusz.SprawdzNogiNpc`: po powitaniu kontrola kątów nóg < 0,01° czeka do 1,5 s na pozę spoczynkową. Wcześniej miała stałe 0,3 s, co odpowiadało dawnemu ślizgowi.
- `SzkieletIChodMieszkancow` ma nowe kontrole:
  - 0 klatek z obiema stopami w powietrzu;
  - poślizg podpartej stopy ≤ `0,001·wysokości` osobno w równym chodzie, w przejściach i w zwrocie;
  - kadencja ≤ 2,3 kroku/s (spacer, nie trucht), gdy było ≥ 1,5 s równego chodu.

  Raport podaje kadencję, prędkość chodu i liczbę wcześniejszych oderwań.

### Wyniki (lokalnie, Unity 6000.6.6f1 batchmode; CI na `bok016-ogrodek` było offline)

- **EditMode pełny: 409 testów, 326 PASS, 0 FAIL, 83 pominięte.** Po PR #9 było 394/311/0/83; doszło 14 `MapaNpcChodTests` i 1 przypadek.
- **PlayMode pełny: 6/6 PASS.** Scenariusz mapy trwał 98 s, nagrody 58 s, `SzkieletIChodMieszkancow` 17 s.

`SzkieletIChodMieszkancow` na prawdziwej mapie:

| | kadencja | prędkość chodu | obie stopy w powietrzu | poślizg (chód/przejścia/zwrot) | błąd kotwicy | zakres kolana w chodzie |
|---|---|---|---|---|---|---|
| Basia | 2,18 kroku/s | 0,056 j/s | 0 klatek | 0 / 0 / 0 | 0 | 34,3° |
| Halina | 2,16 kroku/s | 0,043 j/s | 0 klatek | 6e-8 / 0 / 3e-8 | 6e-8 | 34,7° |
| Zdzisław | 2,15 kroku/s | 0,076 j/s | 0 klatek | 0 / 2,6e-5 / 0 | 0 | 41,5° |

Dla porównania przed zmianą zakres kolana wynosił ~110°. Wcześniejszych oderwań było 0.

Pozostałe kontrole PM:
- A/B GPU w Idle bez różnic.
- Powitanie zatrzymuje nogi; kąty < 0,01° po dostawieniu stóp.
- Zwroty w obie strony bez wąskiej pozy, stopy ±0,00 teksela.
- Budżety aktywnych efektów: Ogród max 74 draw calls (limit 79,35), Mapa 134 (limit 139,15).

Kadry kontrolne PM z tego przebiegu nie są w repo (regenerują się przy każdym PM).

## Ryzyka i do decyzji Kacpra

- **Wolniejsze postacie.** Na mapie Halina idzie 0,043 j/s, Basia 0,056, a Zdzisław 0,076, czyli 20–35% dawnych 0,22 j/s. To naturalny spacer krótkich nóg. Jeśli Kacper woli szybsze postacie, najprostsza dźwignia to `Kadencja` (np. 2,4–2,6 kroku/s dla chibi). Model skaluje się z nią liniowo, nadal bez fazy lotu. Można też podnieść `Wysieg` do 0,42 (+10% prędkości, kołysanie ~2,9% wys.); sprawdzić najpierw w `gait_v2.py`.
- **Niesprawdzone oczami.** Ruch nie był oglądany na nagraniu ani na telefonie: zgodnie z wolą Kacpra nie nagrywaliśmy. Kadry PM są statyczne.
- **Halina R i Basia R.** Mają w grafice kolano ugięte lekko do tyłu, a IK zgina je do przodu. Przy ruszeniu kolano tych nóg przechodzi na drugą stronę w ciągu jednej klatki (~2 px). Stopa nie przesuwa się, bo oba rozwiązania IK trafiają w ten sam punkt.

## Dalej (z planu)

- Krok 4: punkty kontaktu z alfy (3–5 px poza butem) i test kontaktu na alfie > 16. Po nim warto przeliczyć `gait_v2.py`, bo zmieni się `L`.
- Krok 5: wydajność skór (wierzchołki, `alwaysUpdate`) i pomiar budżetów 79/139.
- Pkt 8 planu (orientacja stopy z biodra klipu) jest częściowo zrobiony: podparta stopa ma rotację spoczynkową sprzed kołysania miednicy. Pozostaje `gora.localRotation = Slerp(skopiowana, bind, udzial)`; to no-op, dopóki klipy nie ruszają nóg.
- Gdy Kacper poprosi: nagranie chodu, zatrzymania, zwrotu i czynności (A8).
