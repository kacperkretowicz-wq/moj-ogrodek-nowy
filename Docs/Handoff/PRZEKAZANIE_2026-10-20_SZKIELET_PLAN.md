# Przekazanie: szkielet i naturalny chód NPC, plan dla następnego agenta (20.10.2026, popołudnie)

To jest najnowsze przekazanie w wątku szkieletu. Kacper przerwał analizę i poprosił o wypchnięcie planu. **Kod gry nie został zmieniony w tym kroku.** Wypchnięte są tylko ten plik, skrypty analizy w `Tools/AnalizaSzkieletu/` i nakładki punktów riga w `Docs/Evidence/Szkielet-2026-10-20/`.

## Stan wyjściowy

- Gałąź P1: `codex/p1-2026-10-20` (szkic PR #5). Commit `3e649c7` zawiera scalony PR #6, czyli poprawki 6 błędów EditMode, kopiowanie pozy kości bez ścinania, siatkę kręgów i kropel wody oraz poprawkę startu sadzenia (szczegóły: `Docs/Handoff/PRZEKAZANIE_2026-10-20_P1_KONTYNUACJA.md`).
- Ostatnie CI (runner na PC Kacpra, commit `308364f`/`9ed0c19`): EditMode 380 testów, 297 PASS, 0 FAIL, 83 pominięte; PlayMode 6/6. W PlayMode przeszedł `MapaGraTests.SzkieletIChodMieszkancow` (`Assets/Scripts/Mapa/MapaScenariuszNpc.cs`). Sprawdza on: 15 kości i 6 SpriteSkin na każdym NPC, zakres kolana powyżej 4°, błąd kotwicy podpartej stopy poniżej 1e-4, stałe długości segmentów, kolano do 115° oraz neutralny render GPU źródło/skóra z różnicą do 0,2%.
- Zasady właściciela, nadal obowiązujące: bez merge bez wyraźnej pisemnej zgody Kacpra (samo „działaj” nie wystarcza), bez pushu na main, bez podnoszenia tolerancji, budżetów 79/139 i bez wyciszania wyjątków. Scena `Assets/Scenes/MojOgrodekSprite.unity` jest chroniona (SHA256 `a8d5597e…dfc50`). Nie wolno masowo zmieniać skali, pivotów ani PPU.
- **Kacper na razie nie chce nagrań.** Nie rozbudowuj capture i nie nagrywaj. Kadry kontrolne z istniejącego PM są w porządku.
- CI działa tylko na PR, który nie jest szkicem. Etykieta `playmode` dodaje PlayMode. Runner `bok016-ogrodek` to komputer roboczy Kacpra: nie odpalaj ciężkich równoległych zadań i nie klikaj okien Unity.

## Ustalenia z analizy (zweryfikowane w danych i kodzie, chyba że napisano inaczej)

1. **Basia rusza w trakcie gestu bukietu.** `MapaNpc.cs:429-431` odpala czynność przy 60% postojów. Postój trwa 1,5–4 s, a klip `Basia_Basia_ArrangeBouquet_SingleOutlineCandidate.anim` trwa 5,8 s (wyjście około 5,85 s). Klip wyłącza skórowaną `right-arm/art` w 0,52–4,70 s i pokazuje nieskórowane `BouquetActivityArm`/`Forearm` pod starym `UpperBody`. W efekcie Basia idzie bez wymachu prawej ręki, ze sztywną ręką bukietu, która nie podąża za miednicą i tułowiem. **Naprawa:** gdy czynność startuje, `postoj = max(postoj, długość klipu + przejście)`; przed ruszeniem, jeśli Animator nie jest w Idle, wykonaj `CrossFadeInFixedTime("Idle", .22f)` i `ResetTrigger` (wzór w `GardenResidentActivity.cs:111-112`).
2. **ObserveButterfly Zdzisława nic nie rusza na mapie.** BlendTree w `Pan_Zdzisław.controller:226-256` wskazuje ścieżki `SourceResidentCutout/...`, a prawdziwe to `Visuals/SourceResidentCutout/...`. `CozyRigAndAnimationBuilder.cs:63` pomija BlendTree. Przy 60% postojów Zdzisław zamiera na około 4,6 s. **Naprawa:** krótko, nie odpalać tego triggera na mapie; docelowo zrobić kopie klipów z prefiksem `Visuals/` i `AnimatorOverrideController` tylko dla kopii na mapie (w `MapaNpc.Zbuduj`), bez edycji kontrolera ogrodu.
3. W żadnym z trzech kontrolerów nie ma parametru `Walking`, więc `SetBool("Walking")` nic nie robi (`MapaNpc.cs:328, 451, 514`). Idle zapętla się podczas chodu: drgania ramion do 1,25° plus proceduralny wymach ±5,5°, bez podwójnego wymachu. `Halina_Walk.anim`/`Halina_Water.anim` są puste, ale mapa ich nie używa: używa ich tylko `Imported/Halina.controller` ze sceny `_Recovery`. Halina na mapie nie ma czynności. Wcześniejsze dokumenty sugerowały trigger Water, a takiego nie ma.
4. **Postój i zwrot (wniosek z kodu, nie z obrazu).** `udzial` zmienia się o 7/s (około 0,14 s). Przy postoju prędkość spada od razu do 0, więc podparta stopa zjeżdża do pozy spoczynkowej (poślizg). Przy zmianie zwrotu `MapaNpcSzkielet.cs:310` od razu zeruje `udzial` i stopy, czyli około 37% pozy kroku przeskakuje w jednej klatce. CI tego nie widzi, bo próbkuje tylko `Idzie && !Obraca && UdzialChodu>=.99` (`MapaScenariuszNpc.cs:36`).
5. Kopia NPC zamraża skalę „oddechu” `Visuals` (do 0,8%, inna w każdej sesji; `CozyProceduralAnimator.cs:41-42`, `MapaNpc.cs:146-151`). Ta skala trafia do kości Hip/Spine, więc długości w świecie wahają się do 0,8%, a test długości lokalnych tego nie wykryje. **Naprawa:** zaraz po `Instantiate` w `MapaNpc.Zbuduj` ustawić `Visuals` kopii na wartości spoczynkowe sceny (pozycja 0, rotacja identity, skala 1).
6. U Haliny `head` i ramiona są rodzeństwem `torso`, a kości Head/Shoulder są dziećmi Spine, która kopiuje animowaną skalę y tułowia. Rozkład na TRS gubi ścinanie: w Greeting błąd sięga około 2e-5 świata, czyli powyżej progu 1e-5 `BladPozyZrodlowej`. **Naprawa:** Spine bez skali albo osobny węzeł bez skali pod Pelvis dla głowy i ramion Haliny.
7. Neutralne A/B GPU zamraża Animator w dowolnym stanie (`MapaScenariuszNpc.cs:71-90`). Jeśli Basia jest w bukiecie, jej prawa ręka w ogóle nie jest porównywana. **Naprawa:** przed kadrem `ResetTrigger`, `Play("Idle",0,0)` i `anim.Update(0)`; po kadrze przywrócić stan.
8. Orientacja stopy dziedziczy rotację biodra z klipu (`MapaNpcSzkielet.cs:345, 391`). Dziś to nieszkodliwe, bo krzywe nóg są stałe lub zerowe. **Naprawa:** chód ma jawnie przejmować nogi: `gora.localRotation = Slerp(skopiowana, bind, udzial)` i rotacja stopy z bindu w przestrzeni Pelvis.
9. **Punkty riga na alfie** (`Tools/AnalizaSzkieletu/dane/rig-data.json`, nakładki w `Docs/Evidence/Szkielet-2026-10-20/`):
   - Punkty kontaktu stopy są 3–5 px poza nieprzezroczystym butem: Halina R (92,143) 5,1 px, Basia R (96,143) 5,0 px, Zdzisław L (60,142) 3,2 px.
   - Bark L Basi (65,68) jest 4 px poza alfą. Punkty Head są 1 px nad szyją, co jest w porządku.
   - Kontakt wyznacza kotwicę stopy i `OdsuniecieStop`, czyli dosunięcie postaci do cienia. Postać może więc lekko wisieć lub zapadać się, a stopy mogą mieć różną „podłogę”. **Naprawa:** liczyć kontakt z najniższego nieprzezroczystego wiersza każdego buta (albo poprawić piksele) i dodać test, że kontakt leży na alfie > 16.
10. **Symulacja chodu** (`Tools/AnalizaSzkieletu/gait_sim.py`, `dane/gait-sim.json`; to przybliżenie 2D, nie wynik z Unity):
    - Postacie są chibi: biodro–kostka ma 19–31 px przy wysokości 124 px. Prędkość na mapie to około 0,8 wysokości/s (`predkosc` 0,22 w `MapaOgrodu.unity`), a cykl `dlugoscKroku` ma 43–62 px.
    - Wychodzi około 2,4 cyklu/s, czyli około 4,7 kroku/s. Naturalny spacer to około 2 kroki/s.
    - Przy pełnej prędkości **obie stopy są w powietrzu przez 30–37% czasu**, co czyta się jak podskok lub trucht. Podparcie kończy się na granicy zasięgu nogi około 4 razy/s (`wczesnyLot`), a kolano zgina się do 64–83°.
    - Przy połowie prędkości oba-w-powietrzu spada do 2–22%.
    - Wniosek: główny problem naturalności to rozjazd krótkich nóg z prędkością i długością kroku, a nie sam szkielet.

## Czego nie dokończono (analizy przerwane na prośbę Kacpra)

- Pełny przegląd biomechaniki: znak fazy ramię–przeciwna noga także po odbiciu, chód w górę i w dół ekranu u postaci rysowanej przodem, rozruch.
- Wydajność skóry: liczba wierzchołków po zagęszczeniu (globalne n do 16 na siatkach Tight), `alwaysUpdate=true`, koszt CPU na telefonie.
- Pokrycie testów i skrypt kompilacji offline ze stubem SpriteSkin (`Tools/KompilacjaOffline`, stub tylko poza repo).

## Plan dla następnego agenta (po kolei)

1. **Przygotowanie.** Pracuj na swojej gałęzi od `origin/codex/p1-2026-10-20`. Zmiany idą przez PR do tej gałęzi, nie na main. Przeczytaj ten plik i `Tools/AnalizaSzkieletu/README.md`; skrypty działają offline (`git lfs pull` działa).
2. **Szybkie poprawki z testami EditMode** (punkty 1, 2, 5, 7 i 6 powyżej): pełny gest Basi przed ruszeniem, wyłączony lub poprawiony motyl Zdzisława, reset `Visuals` kopii, A/B w Idle, Halina bez ścinania.
3. **Naturalny chód.** Najpierw dobierz parametry w `gait_sim.py`, potem przenieś je do `MapaNpcSzkielet`. Cele:
   - zero klatek z obiema stopami w powietrzu;
   - kadencja około 1,8–2,2 kroku/s;
   - podparcie około 55–62% cyklu, bez ciągłych `wczesnyLot`;
   - kolano w wymachu do około 60°.
   Możliwe dźwignie, od najprostszej:
   - wolniejszy chód na mapie (`predkosc` NPC; nie wymaga ruszania chronionej sceny, bo wartość jest w `MapaOgrodu.unity` lub w kodzie, sprawdź);
   - `dlugoscKroku` liczona z zasięgu podpartej nogi, a nie stała 2,25×noga;
   - kontrolowany, mały poślizg stopy zamiast wczesnego oderwania przy granicy zasięgu (przy tej skali na telefonie czyta się lepiej niż podskok);
   - niższe unoszenie stopy.
   Dodatkowo:
   - **postój**: dokończ krok, trzymaj kotwice podpartych stóp i wygaszaj tylko nogę w wymachu;
   - **zwrot**: lustrzane odbicie fazy i kotwic zamiast zerowania `udzial`.
   Rozszerz PM o metryki przejść: największy dryf kontaktu przy `0<udzial<1` i w klatce zwrotu, udział klatek z obiema stopami w powietrzu, kadencję. Nie luzuj obecnych progów.
4. **Punkty kontaktu z alfy** (punkt 9) i test, że kontakt i stawy leżą na nieprzezroczystych pikselach.
5. **Wydajność:**
   - zaloguj w `Podlacz` liczbę wierzchołków każdej skóry;
   - rozważ limit n do 8 i `alwaysUpdate=false`;
   - zmierz w PM przy budżecie ogród ≤79, mapa ≤139 (bez podnoszenia progów).
6. **Weryfikacja i publikacja.** Najpierw kompilacja offline (`Tools/KompilacjaOffline`, stub SpriteSkin tylko w katalogu tymczasowym; znane 3 błędy to FindObjectsByType() i 2× initializePotentialDrag). Potem PR do `codex/p1-2026-10-20` jako nie-szkic z etykietą `playmode`, napraw CI do zielonego i zapytaj Kacpra o merge.
7. **Później**, gdy Kacper poprosi: nagrania chodu, zwrotu, zatrzymania i czynności; czynności A8 (podlewanie, bukiet, motyl; patch `Docs/Handoff/WIP/A8-motyl-query-2026-10-20.patch`); test na telefonie T17.
