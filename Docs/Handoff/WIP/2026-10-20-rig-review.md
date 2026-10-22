# Niezależny przegląd szkieletu NPC — 20.10.2026

## Zakres i granice dowodu

Przegląd wyłącznie do odczytu: `work/moj-ogrodek`, gałąź `codex/p1-2026-10-20`. Start `d7d2192`; w czasie przeglądu doszły poprawka lifecycle `c90620c` i rootowy odbiór `64124f7`. Analizowane: `MapaNpc.cs`, `MapaNpcSkora.cs`, `MapaNpcSzkielet.cs`, `MapaNpcSzkieletTests.cs`, rzeczywista chroniona scena, jej oryginalne PNG A5/importery i klipy Animatorów.

Nie uruchamiano Unity, kompilatora, modeli CPU ani testów. Obejrzano oryginalne obrazy A5. Syntetyczne testy nie są dowodem poprawnego wyglądu, kontaktu stóp ani naturalnej anatomii rzeczywistych trzech postaci.

T02 zachowała SHA256 `a8d5597e5ae990a94c66ad2f3083ee182b2f64e3306d1950dd9f9950af8dfc50`. Treść metody `UnikajSasiadow` jest identyczna jak w sprawdzonym P0 `eaacda5`; poprawka 19 linii pozostała bez zmian.

## 1. P1 — barki Basi i Zdzisława są przy głowie

**Miejsce:** `Assets/Scripts/Mapa/MapaNpcSzkielet.cs`, `KonczynaDla` około 194 oraz `Powiaz`/`Kopiuj` około 163/212.

Nowy `Shoulder` dostaje pozycję historycznego `left-arm`/`right-arm`. Dla Basi i Zdzisława te stare pivoty nie odpowiadają barkom na aktualnym A5. Nowy neutralny bind może dokładnie odtworzyć źródło, a ruch nadal zginać niewłaściwy odcinek od punktu przy głowie.

Współrzędne pochodzą z rzeczywistych Transformów sceny; x od lewej, y od góry pełnego oryginału 160×160:

| Postać | Barki źródłowe L / R w pikselach | Łokcie nowego riga L / R | Skutek |
|---|---|---|---|
| Basia | (57,21; 36,28) / (102,79; 36,28) | (64; 83) / (105; 82) | Górny segment ok. 47 px, dolny ok. 16 px. Punkt barku znajduje się na wysokości głowy. |
| Zdzisław | (53,95; 29,77) / (106,05; 29,77) | (51; 78) / (100; 81) | Górny segment ok. 48–52 px, dolny 14–16 px; analogicznie zbyt wysoko. |
| Halina | ok. (66; 68) / (94; 68) | (61; 85) / (102; 83) | Jej `art.localScale=1,627907` i przesunięcie początku grafiki prawidłowo uwzględniają stare pivoty. Nie ma dużej wady barków jak u dwóch pozostałych. |

Na obejrzanych A5 anatomiczne barki Basi/Zdzisława są w pobliżu y65–75. Nie należy zgadywać końcowej wartości z tabeli — trzeba ją wskazać na oryginale i zatwierdzić rzeczywistym kadrem.

**Naprawa:** jawny piksel barku dla każdego profilu. Przeliczyć go tą samą metodą co łokieć/kostkę: `art.TransformPoint((px-pivotX)/PPU, (rectHeight-py-pivotY)/PPU)`. Zapamiętać `bindOffset = source.InverseTransformPoint(anchorWorld)`; w `Kopiuj` używać `source.TransformPoint(bindOffset)` oraz dotychczasowego kopiowania rotacji/skali. Zachować źródłowego Animatora jako właściciela gestu. Wtedy ruch źródła pozostaje zachowany, a nowa rotacja proceduralna zachodzi wokół rzeczywistego stawu.

**Luka testu:** syntetyczna Basia ma bark na wysokości `.6+.32=.92`, czyli y68 przy PPU100. Jest anatomicznie bliższa oryginałowi niż realna hierarchia Basi, gdzie bark ma y1,237209 = piksel36,28. Obecny fixture nie może wykryć tej rozbieżności. Potrzebna kontrola rzeczywistych anchorów trzech profili i obraz A/B.

Przyczyna, liczby i metoda zostały przekazane bezpośrednio autorowi `skeletal_animation` i rootowi.

### Sprawdzenie bioder i środka miednicy

| Postać | HipL px | HipR px | Pelvis px | Pierwszy wiersz alfa nóg |
|---|---|---|---|---|
| Basia | (66,977; 107,907) | (93,023; 107,907) | (80; 107,907) | y110 |
| Halina | (74; 118) | (86; 118) | (80; 118) | y117 |
| Zdzisław | (66,977; 101,395) | (93,023; 101,395) | (80; 101,395) | y104 |

Nie stwierdzono podobnej dużej pionowej rozbieżności bioder. Basi lewy pivot x66,977 jest nieco z boku: w górnym nieprzezroczystym pasie nogi y110 piksele zajmują x71–80. To konkretna różnica do oględzin, ale sam fakt położenia pivotu poza maską alfa nie dowodzi złej anatomii ukrytego stawu pod tułowiem. Nie zalecam przesuwania bioder wyłącznie na tej podstawie.

## 2. P2 — niezgodne podziały wspólnej krawędzi mogą rozszczelnić skórę

**Miejsce:** `Assets/Scripts/Mapa/MapaNpcSkora.cs`, `Zagesc`, około 162–167 w przeglądanym checkpointcie.

`n` jest wybierane niezależnie z najdłuższego boku każdego źródłowego trójkąta. Sąsiadujące trójkąty o różnych najdłuższych bokach mogą zatem mieć inne próbki wspólnej krawędzi. Powstają połączenia typu T. Funkcja `Waga` jest nieliniowa w pasach stawów, więc dodatkowy punkt jednej strony po skinningu nie musi leżeć na zdeformowanym odcinku drugiej strony. Neutralne UV i zgodna suma pola tego nie sprawdzają.

Importery A5 mają `spriteMeshType: 1` (Tight); nie wolno zakładać tylko dwóch równych trójkątów FullRect. Nie oglądano jeszcze runtime topologii ani kadru dowodzącego szczeliny na aktualnych A5 — potwierdzona jest przyczyna w algorytmie, nie jej widoczność w tej konkretnej klatce.

**Naprawa i regresja:** zgodny podział wspólnych krawędzi, np. jedno wspólne n na Sprite. Test dwóch sąsiednich trójkątów o różnych najdłuższych bokach musi porównać wszystkie próbki wspólnej krawędzi, UV i wagi również przy odwróconym porządku końców. Autor potwierdził mechanizm i przygotowuje wspólne n zaokrąglone do potęgi 2. Przy odbiorze zapisać liczbę rzeczywistych wierzchołków i zmierzyć budżet CPU/draw po zagęszczeniu.

## Wykryty i już poprawiony lifecycle

`MapaNpc.enabled=false` nie zatrzymywało osobnego komponentu szkieletu: stary `Idzie=true` podtrzymywał udział chodu i zamrażał kości w obciążonej pozie. Poprawione w `c90620c`: reset kontrolera, `Wstrzymaj`, guard `npc.isActiveAndEnabled` i regresja. Wymaga wykonania tej regresji przez operatora; ten przegląd jej nie uruchamiał.

## Metryka podpory zamiast przeciwnego znaku rotacji bioder

Dla `Szkielet.Gotowy` znak/suma dwóch kątów bioder nie opisuje fizycznej koordynacji IK. Stary warunek sinusów zachować jedynie dla starego fallbacku.

W tym samym oknie 12 s, bez wydłużania timeoutu:

1. Zachować co najmniej 10 klatek rzeczywistego chodu każdego NPC i wymóg faktycznego postępu podstawy. Nie zaliczać samej flagi `Idzie` albo niezmiennej pozy kości.
2. Stabilną podporę oceniać przy `UdzialChodu>.98`, bez zwrotu i w kolejnych poprawnych próbkach. Dla podpartej stopy rzeczywisty światowy `Kontakt` pozostaje nieruchomy: delta oraz błąd kotwicy < `max(0,0001, wysokość*0,002)`.
3. Każda noga musi przejść przez podporę i swing. Wymagać co najmniej 2 naprzemiennych przeniesień L-podparta/R-swing → R-podparta/L-swing, a nie tylko dwóch stale prawdziwych flag.
4. W swing pomiędzy podporami rzeczywisty kontakt musi przesunąć się co najmniej `wysokość*0,04`; kolano musi wykazać zakres co najmniej 8°. Długości obu segmentów zachowane z tolerancją 0,001. To wyklucza zliczanie samej animacji rodzica lub deklarowanego stanu.
5. Zwrot i fazy rozruchu/zatrzymania nie są dowodem nieruchomej podpory; nadal muszą być obejrzane w realnym nagraniu. Nie wyciągać z filtracji tych faz wniosku, że naturalność została przyjęta.

Root dostał te warunki i integruje pomiar w osobnym PM oraz dotychczasowym scenariuszu.

## Pozostałe sprawdzone zależności

- Basia/Zdzisław: `Visuals/SourceResidentCutout/UpperBody`; Halina: `Visuals/torso`. Wszystkie mają rzeczywiste `left/right-leg`, `left/right-arm`, `head` i ich `art`. Fallback `UpperBody`→`torso` pasuje do źródła.
- Animator nadal zapisuje wyłącznie stare stawy; nowe kości są kopiowane po jego ewaluacji i otrzymują ruch proceduralny. Jawny bindpose tłumaczy brak podwójnej delty przy kopiowaniu źródła; wygląd neutralnego riga nadal wymaga rootowego GPU A/B.
- UV/zagęszczenie korzystają teraz wyłącznie z oryginalnych trójkątów. Wcześniejsza ekstrapolacja narożników atlasu została usunięta; nie zgłaszam jej ponownie.
- Po IK nie ma już bezpośredniego ustawiania pozycji kostki; długości lokalne segmentów pozostają stałe. Testy lokalnych długości nie zastępują pomiaru stopy i wyglądu na rzeczywistym profilu.
- Nie znaleziono nowej alokacji w zwykłej pętli `Krok`/`StopaWKroku`. `LiczbaKosci` alokuje tablicę na żądanie diagnostyki; nie jest używana w gorącej pętli. Siatki/listy/NativeArray tworzą się przy podłączeniu, kopie Sprite i SpriteSkin są zwalniane przy zniszczeniu.
- Po 6 skór na NPC daje 18 komponentów SpriteSkin. `alwaysUpdate=true` utrzymuje deformację także poza kadrem. Sam brak nowych Rendererów nie dowodzi zachowania draw calls; potrzebne rzeczywiste pomiary operatora, szczególnie po wspólnym zagęszczeniu. Built-in nie używa gałęzi GPU skinningu pakietu 16.0.1, więc nie stwierdzono tu podwójnego CPU/GPU przebiegu od `forceCpuDeformation`.
