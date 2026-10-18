> Analiza pomocnicza (agent, tylko odczyt, 18.10.2026) — szczegółowe odwołania file:line do weryfikacji. Stan PRZED poprawkami V8; zestawienie po V8: AUDYT_GRY_2026-10-18.md.

# Audyt „Mój Ogródek”: kod gry a plan (18.10.2026)

**Zakres:** worktree `wt-mapa`. Pierwsza scena w buildzie to `Assets/Scenes/Mapa/MapaOgrodu.unity`, a silnik `MojOgrodekSprite` jest doładowywany addytywnie. Audyt był wyłącznie do odczytu: nie uruchamiałem Unity, kod i dane czytałem bezpośrednio. Plany z 14–15.10 traktuję jako intencję projektu. O tym, co jest wdrożone, rozstrzyga kod.

**Najważniejsze ustalenie:** stary HUD `MojOgrodekSprite` **jest widoczny na mapie**. `MapaGra.Podlacz` przełącza jego płótna na Screen Space Overlay (`MapaGra.cs:142-149`, sortingOrder 10). Dymek mapy ma 5, a UI mapy 40. Ukryty jest tylko stary świat: warstwa 31 i wyłączone kolizje (`MapaGra.cs:189-224`). Sklep, Koszyk, Kronika, Okolica/Halina, bukiety i przyciski Podlej/Zbierz pochodzą więc ze starego HUD.

**Statusy kart:** tabela w `Docs/STAN_PROJEKTU.md:515-571` (T07–T53 „do zrobienia”) myli się w obie strony. Część mechanik z portu JS działa, choć jej karty nie prowadzono. Z kolei część „gotowych” miejsc na mapie to tylko prezentacja.

**Legenda:**
- **działa** – logika, zapis i dostęp dotykiem na mapie;
- **prezentacja** – tylko obraz, panel lub tekst;
- **brak** – nie ma w kodzie;
- **decyzja** – plan jest sprzeczny albo otwarty i potrzebna jest decyzja właściciela.

## 1. Pierwsza sesja i prowadzenie

| Element | Status | Dowód w kodzie | Plan | Uwaga |
|---|---|---|---|---|
| Start: 6 pustych rabat, 120 monet | działa | `NativeGarden.cs:92-97` (opróżnienie, gdy działa MapaGra), stan sceny coins=120; test `MapaScenariusz.cs:123-128` | decyzja 15.10 11:12, T13 | Gatunki rabat 0–5 są stałe: róża, stokrotka, słonecznik, lawenda, bratek, tulipan. |
| Strzałka Kroniki nad celem | działa | `MapaGra.cs:627-656`; m01 po 1. zbiorze `:630` | T13, P06A | Celuje w pierwszą pustą rabatę według indeksu, czyli w różę (35 monet, 5 h). Test to utrwala (`MapaScenariusz.cs:132`). |
| Dymek akcji nad rabatą | działa | `MapaGra.cs:408-470`, `:694-729` | T03/T13 | Posadź/Podlej/Odsącz/Zbierz/Rośnie działa, ale próg „Podlej” jest błędny (B1, B2). |
| Chip zadania „Kronika: … x/y” | działa | `GardenJournalView.cs:32`, `GardenHudFocus.cs:89` | P09A | Pokazuje tylko tekst, bez wskazania, gdzie sprzedać. |
| Tutorial w 4 etapach (posadź→podlej→zbierz→sprzedaj) | brak | Rozdział 1 Kroniki ma tylko plant/water/harvest (`GardenStoryBook.asset:19-43`) | T13, biblia r.6 | Nie ma etapu „sprzedaj”. Rozdział 1 tylko częściowo zastępuje tutorial. |
| Prezentowa stokrotka (25 s) | brak | `GiftGrowMinutes` i `GrowMinutes()` są nieużywane (`GardenCultivationRules.cs:15,102`); wzrost liczy `rule.growMinutes` (`GardenCultivationClock.cs:124`) | T13, r.6 | Pierwszy zbiór jest możliwy najwcześniej po ok. 15 min. |
| Powitanie Haliny, list startowy | brak | Panel Haliny otwiera się tylko po jej dotknięciu (`MapaDotyk.cs:113-124`) | r.6 (0–30 s) | – |
| Pomoc po bezczynności | brak | – | P06A | – |
| Basia jako pierwsza klientka | brak | Basia tylko pozdrawia (`MapaOgrodu.unity:148447-148448`, otwieraRozmowe=0) | T13/T14 | – |

## 2. Uprawa i magazyn

| Element | Status | Dowód w kodzie | Plan | Uwaga |
|---|---|---|---|---|
| Sadzenie (nasiono z koszyka albo zakup w locie) | działa | `NativeGarden.cs:243-249`; mapa `MapaGra.cs:460` | r.2.2 | Gdy brak nasion, pobiera cenę nasiona od razu. |
| Zmiana gatunku pustej rabaty | działa | Przycisk „Zmień” → `ShowTab(5)` (`NativeGarden.cs:109,389-396`; `GardenWorkshopView.cs:114`) | T13 | Tylko przez stary HUD. |
| Podlewanie +30, przelanie, darmowe odsączenie | działa | `NativeGarden.cs:195-196,221-232` | T03, decyzja 14.10 | Woda nie zużywa zasobu, zgodnie ze źródłem. |
| Przesychanie i mokra ziemia w czasie | działa | `GardenCultivationRules.cs:107-122`; `GardenCultivationClock.cs:104-128`; wygląd: `MapaRabata.cs:119-125`, `NativeGarden.cs:361` | decyzja 14.10 | Krok 5 s, działa też offline. |
| Tempo wzrostu zależne od wilgotności i pogody | działa | `GardenCultivationRules.cs:82-105` | r.2.2 | – |
| Fazy 0–3 (nasiono, kiełek, rośnie, gotowa) | działa | `NativeGarden.cs:361` (progi 0,25/0,62/1) | D10 | – |
| Faza „pąk” (bud) | brak | Są tylko 4 sprite'y faz (`GardenSpeciesCatalog`, phases[4]) | D10 (6 stanów) | – |
| Stan „weak” | prezentacja | Sprite `-weak` przy suszy (`MapaGra.cs:673-689`); `plant.weak` nigdy nie jest ustawiane (`GardenCropInventory.cs:224` tylko je zeruje) | D10, r.2.2 „Uśpiona” | Brak ostrzeżeń i ratunku. |
| Stres → jakość plonu (plain/fine/grand) | działa | `GardenCultivationClock.cs:116-121`; `NativeGarden.cs:255-256`; `GardenCultivationRules.cs:146-162` | r.2.2 | Jakość „weak” jest nieosiągalna (`ResolveEpisode` nieużywany). |
| Zbiór (tylko gotowa roślina, partia jakości, bylina odrasta) | działa | `NativeGarden.cs:250-265` | r.2.2, D15 | Brak auto-zbioru, zgodnie z D15. |
| Magazyn plonów w partiach jakości („Spiżarnia”) | działa | `GardenCropInventory.cs:37-201`; widok `GardenWorkshopView.cs:79-85` | r.9.2, dok „Spiżarnia” | Nazywa się „Koszyk” i siedzi w górnym rzędzie walut, nie w doku. |
| Katalog gatunków na 1.0 | decyzja | Sklep ma 30 gatunków (`MojOgrodekSprite.unity:20997-21027`), szklarniowe mają supportedGround=false (`GardenProgressionSourceData.cs:144-158`) | r.10/D07: 20 gruntowych + 2 szklarniowe | Kod aktywuje 30 gruntowych i 0 szklarniowych. |

## 3. Progresja i odblokowania

| Element | Status | Dowód w kodzie | Plan | Uwaga |
|---|---|---|---|---|
| Mądrość: 100 progów, awans daje level×5 monet i prezentowe sadzonki | działa | `GardenProgressionRules.cs:46-91`; `NativeGarden.cs:65-72` | r.3, D08 | 1.0 miało aktywne stopnie 1–25; limitu nie ma. Punkty da się wyklikać (B3). |
| Odkrywanie gatunków po zbiorach lub stopniu | działa | `GardenProgressionRules.cs:54,77`; `NativeGarden.cs:428,433-441` | r.3 | Rzodkiewka jest odblokowana od startu. |
| Pary rabat 7–16 z mapy (m01/m04/m10/m13/m15) | działa | `MapaGra.cs:318-359`; `GardenExpansion.cs:21-25,50-73` | T21, r.3.3 (40…200) | Ceny zgodne z r.3.3. Testy: `MapaScenariusz.cs:285-297,507-536`. |
| Bramki stopnia na tabliczkach | działa | `MapaMiejsce.cs:58-81`; `MapaGra.cs:340` | r.5 | Koszyk je omija (B7). |
| Pary 17–24 | decyzja | `NativeGarden.cs:419,444` (limit 24); mapa ma 16 `MapaRabata` (`MapaOgroduTests.cs:79-93`) | Limit 24 (14.10), v3: 24 na działce 1 | Mapa ze zdjęcia nie ma miejsc na rabaty 17–24. |
| Szklarnie 1/2/3 | prezentacja | Zakup tylko dopisuje id do `mapUnlocks` (`MapaGra.cs:360-366`); żaden system tego nie czyta | T22 (420/950/2400) | Gracz płaci, a nic nie dostaje (B9). |
| Parcela 2 „Łąka sąsiadki” | prezentacja | m08, `MapaOgrodu.unity:24170-24183` | T21 (900 + deski, kamienie, lina) | Brak materiałów w kodzie i brak nowych rabat. |
| Rosa (dew) | prezentacja | Licznik rośnie z Kroniki (`GardenStory.cs:120`), wydatków brak (`NativeGarden.cs:438`) | r.3.1 | – |

## 4. Źródła monet i domknięcie ekonomii

| Źródło | Status | Dowód w kodzie | Plan | Uwaga |
|---|---|---|---|---|
| Sprzedaż plonów („sprzedaj wszystko” w Koszyku) | działa | `NativeGarden.cs:296`; przycisk widoczny tylko w zakładce 1 (`GardenJournalView.cs:24`) | T14: panel straganu z ilością i ceną | Jedyna bieżąca droga z plonu do monet. |
| Prośby Haliny | działa | `GardenNeighborOrders.cs:70-94`; nagroda = cena×ilość×1,6+2 (`:88`); `:133-161` | T23 | Najlepszy kurs: 3 róże dają 79 monet zamiast 48, plus 15 Mądrości. |
| Nagrody za rozdziały Kroniki | działa | `GardenStory.cs:106-126` | T23 | Tylko 60 + 90 monet, bo rozdział 3 się blokuje (B8). |
| Awanse stopnia | działa | `GardenProgressionRules.cs:80-90` | r.3 | Do stopnia 8 łącznie 175 monet. |
| Sprzedaż bukietów | działa | `GardenBouquets.cs:194-209`; UI `GardenWorkshopView.cs:120-122` | r.9.2 | Wartość ×1,3, styl ×1,15 / ×1,1. |
| Królik w deszczu | działa | `NativeGarden.cs:347-349`; `MapaZycie.cs:187` | r.4 | 12 monet na 2 h. Deszcz włącza sam gracz przyciskiem „Deszcz”. |
| Jabłka z jabłoni | działa | `MapaDotyk.cs:345-374,412-421` | – | 1 moneta, 6 na sesję. |
| Stragan, rynek, bazar | brak | Brak kodu stall/market | T14, T30 | – |

**Czy pętla się domyka?**
- **Koszty startu:** 120 monet na start, a obsadzenie 6 rabat kosztuje 101 (35+0+18+30+10+8).
- **Zysk na cykl** (jakość plain, średni plon):
  - stokrotka ok. 3 monety na 15 min;
  - rzodkiewka ok. 4 na 12 min;
  - tulipan ok. 7 na 30 min;
  - słonecznik ok. 15 na 4 h;
  - róża ok. 13 na 5 h;
  - lawenda: pierwszy cykl 18 na 8 h, potem ok. 48 na 4,4 h.
- **Pary 7–16 (łącznie 600 monet):** osiągalne w 1–3 dni gry.
- **m08 (900 monet, stopień 8 = 540 pkt):** przy uczciwej grze to ok. 50–60 cykli pielęgnacji i prośby Haliny, czyli ok. 3–5 dni.
- **Wniosek:** pętla monet działa dla par rabat. Powyżej ok. 600 monet jedynym ujściem są płatne miejsca bez funkcji. Bramki stopnia da się obejść wyklikiwaniem punktów (B3).

## 5. Budynki i miejsca na mapie

| Miejsce | Status | Dowód (`MapaOgrodu.unity`) | Plan | Uwaga |
|---|---|---|---|---|
| m01, m04, m10, m13 (pary 7–14) oraz para 15–16 w m15 | działa | `:10348`, `:15184`, `:30271`, `:41022`, `:43422` | T21 | Nowe rabaty działają na mapie. |
| m15 szklarnia-3 (2400 monet) | prezentacja | `:43422` | T22 | – |
| m05 Tunel foliowy + łowisko (420 + 0) | prezentacja | `:20832-20855` | T22, T45 | Łowienia nie ma. |
| m08 Łąka sąsiadki (900) | prezentacja | `:24170` | T21 | – |
| m09 Drewniana szklarnia ze straganem (950, wymaga m05) | prezentacja | `:26015-26032` | T22, T14 | Stragan na mapie jest dekoracją. |
| m12 Pasieka (800, wymaga m08) | prezentacja | `:33856-33873` | T29, po premierze (r.5) | Sprzedawana już teraz, choć w planie jest treścią po premierze. |
| Zagroda („Wkrótce”) | prezentacja | `:49649`; `MapaMiejsce.cs:64` | T31 | – |
| Wieś, szlak na zachód, szlak na południe („Wkrótce”) | prezentacja | `:52277`, `:53392`, `:54742` | T27 | – |
| Stół Basi z bukietami („Na stole”) | prezentacja | `GardenWorkshopView.cs:125` → `GardenBouquetDisplay` w ukrytym starym świecie | T07 | Na mapie efektu w ogóle nie widać. |
| Studnia (+7 Mądrości) | brak na mapie | `NativeGarden.cs:330-338`; kolizje wyłączone (`MapaGra.cs:205-206`) | v3: studnię usunięto | Zgodne z architekturą v3. |

## 6. Sąsiedzi, Kronika, nagrody

| Element | Status | Dowód w kodzie | Plan | Uwaga |
|---|---|---|---|---|
| Prośby Haliny (bez terminu, wymiana, prezent co 3.) | działa | `GardenNeighborOrders.cs`; panel `GardenJournalView.cs:47-62`; dotyk Haliny `MapaDotyk.cs:121` | T23 | Prezenty trafiają tylko do `giftIds` (`GardenNeighborOrders.cs:145-150`) i nie da się ich postawić. |
| Prośby Basi i Zdzisława | brak | Mają tylko powitania (`MapaOgrodu.unity:148447`, `:148509`) | T07, T08, T23 | – |
| Kronika, rozdziały 1–2 (claim i nagrody) | działa | `GardenStory.cs:58-126`; zakładka i chip | T23 | – |
| Kronika, rozdziały 3–6 (zakres 1.0) | brak | Zadania stateCheck `decor` i `animals` zawsze dają 0 (`GardenStory.cs:85`; `GardenStoryBook.asset:74,99,104`) | T23 (1.0 = 6 rozdziałów) | Fabuła trwale stoi po 2. rozdziale (B8). |
| Jednokrotność nagród | działa | claim: `GardenStory.cs:100,111-115`; awans: `GardenProgressionRules.cs:79,90`; prośba: `GardenNeighborOrders.cs:151-156`; królik: `NativeGarden.cs:349`; zakup: `MapaGra.cs:332,363` | r.2.1 | Nie ma `operationId`, ale efekt jest jednokrotny. Wyjątek: jabłka (B11). |

## 7. Zapis, migracje, czas

| Element | Status | Dowód w kodzie | Plan | Uwaga |
|---|---|---|---|---|
| Jeden plik + .tmp + .bak, zapis co 5 s i po akcji | działa | `GardenSaveRepository.cs:41-66`; `NativeGarden.cs:144,456` | T15, r.17 | Brak hasha i walidacji .tmp (T15). |
| Migracje starych profili (schema 1–4 → 5: partie plonów, progresja, zegar) | działa | `GardenSaveRepository.cs:49-53`; `GardenCultivationClock.cs:47-66`; `GardenCropInventory.cs:60-80` | T15 | `mapUnlocks` dopisano bez podbicia schematu (`NativeGarden.cs:12`). Pole jest addytywne, więc to bezpieczne. |
| Zapis z nowszego schematu | brak | `NotSupportedException` nie jest łapany (`GardenSaveRepository.cs:55,73`), wylatuje w `NativeGarden.Awake` (`:92`) | T15 | Zapis nie zostaje skasowany, ale start się wywraca bez komunikatu (B10). |
| Pauza i wyjście z aplikacji | działa | `NativeGarden.cs:458-464` | T15 | Brak `OnApplicationFocus` i deduplikacji pause/focus. |
| Długa nieobecność (limit 72 h, bez auto-zbioru) | działa | `GardenCultivationRules.cs:197-211`; komunikaty `NativeGarden.cs:113-116,462` | D15, T19 | Test reloadu z 120 s offline: `MapaScenariusz.cs:575-606`. Nadrabianie nie jest porcjowane (T19): 72 h to 51 840 kroków liczonych synchronicznie w `Awake`. |
| Zegar cofnięty albo ponad 7 dni w przyszłości | działa | `GardenCultivationRules.cs:200-204`; `GardenCultivationClock.cs:77-91`; `NativeGarden.cs:114` | r.17 | – |
| Przerwana akcja (zabicie aplikacji w trakcie animacji) | działa | Stan i zapis są robione przed animacją (`NativeGarden.cs:225-227,248,262-265`) | P02B, T15 | Brak testów zabicia aplikacji w 6 chwilach. |
| Podwójny zakup i podwójny tap | działa | `MapaGra.cs:332,344,449-453`; `NativeGarden.cs:192` | r.2.1 | Testy: `MapaScenariusz.cs:226,265,546`. |

## 8. Dok i HUD na mapie

Faktyczny układ na mapie:
- dolny pasek: Ogród · Kronika · Okolica · Sklep (`MojOgrodekSprite.unity:4140-4144`, `NativeGarden.cs:359`);
- „Koszyk” w górnym rzędzie walut;
- przyciski Podlej/Zbierz i „Deszcz”;
- przełącznik Mapa/Ogród (`MapaRoot.cs:287`).

| Wejście z planu | Status | Dowód w kodzie | Uwaga |
|---|---|---|---|
| Dok z 5 wejść (Sklep, Spiżarnia, Urządź, Okolica, Album) | brak | Są 4 zakładki ze starej sceny | T10. Pliku `MojOgrodekSprite.unity` nie wolno ruszać (T02), więc dok trzeba zbudować w kodzie. |
| Sklep | działa | `GardenSeedShop.Buy` → `NativeGarden.cs:239` | Karta nie pokazuje czasu wzrostu (r.9.2). |
| Spiżarnia | działa | Koszyk → `ShowTab(1)`; `GardenWorkshopView.cs:73-85` | Nazywa się „Koszyk”: sprzedaż, bukiety i rozbudowa są w jednym panelu. |
| Urządź | brak | Brak systemu dekoracji | T26 |
| Okolica | działa | `ShowTab(4)` = prośba Haliny (`GardenJournalView.cs:47-57`) | Planowane mapa, sąsiedzi i wyprawy (T27) nie istnieją. |
| Album | brak | Dane zielnika są (`GardenProgressionRules.cs:68-72`), UI nie ma | T28 |
| Kronika jako stała zakładka | decyzja | Zakładka i chip | r.9.1 mówi „bez stałej belki Kroniki”. Do ustalenia w T10. |

## 9. Inne braki zakresu 1.0 (biblia r.10/27)

- **Pogoda:** brakuje fallbacku, cache i kryzysów (T20). Pogodą steruje gracz przyciskiem „Deszcz” (`NativeGarden.cs:348`), co jest raczej kontrolką demo — **decyzja**, czy ją zostawić.
- **Brakujące systemy:** dom L1–L2 i 4 pola szklarniowe (T22), kuchnia, piwniczka i warsztat (T25), łowienie (T45), wystawa i bazar (T30), Album 22 gatunków (T28).
- **Ustawienia:** brak dużego tekstu i ustawień dostępności. Są tylko dźwięk i wibracje (`MapaRoot.cs:323-345`).
- **Pozostałe braki:** powiadomienia (T32), nawóz, IAP i reklamy (F4). Pies jest świadomie odłożony do T31.

## 10. Pierwsze 10 minut: czy jest jasny cel?

**Przebieg na mapie:**
- **0:00:** 6 pustych rabat, 120 monet. Chip pokazuje „Posadź 3 rośliny”, a strzałka wskazuje różę.
- **Sadzenie i podlewanie:** posadzenie (+2 Mądrości), potem podlanie z 20 do 50.
- **Przelanie:** dymek nadal każe podlewać, więc ziemia dochodzi do 80. Wtedy pojawia się „Odsącz”.
- **Oczekiwanie:** stokrotka dojrzewa ok. 15 min, tulipan 30 min, róża 5 h.
- **Co dalej:** zbiór trafia do Koszyka. Monety pojawiają się dopiero po samodzielnym znalezieniu „Sprzedaj plony” w Koszyku. Strzałka na m01 (40 monet) pokazuje się po zbiorze, jeśli gracz ma co najmniej 40 monet.

**Ocena:** „co teraz” na rabacie jest czytelne (dymek i strzałka). W 10 minut **nie da się zamknąć pętli** posadź→zbierz→sprzedaj→kup. Nie ma też odpowiedzi na „po co?”: brakuje powitania, celu i pierwszej wypłaty.

**Znalezione błędy i luki:**
- **B1 – podpowiedź prowadzi do przelania.** `MapaGra.cs:441`: próg „Podlej” = max(min+10, 55) nie uwzględnia moistureMax. Dla wszystkich 6 gatunków startowych drugie podlanie (50→80) przekracza maksimum. Ten sam próg zasila ikony (`:616`) i strzałkę (`:646-648`).
- **B2 – lawenda i szałwia w nieskończonej pętli Podlej↔Odsącz.** Po odsączeniu wilgotność wynosi max−5 (45 lub 50), czyli mniej niż 55, więc dymek nigdy nie pokazuje „Rośnie”. Gracz, który słucha podpowiedzi, trzyma roślinę na 75 > max+10: tempo wzrostu spada do 0,15, rośnie stres „wet”, a jakość plonu jest gorsza.
- **B3 – nieograniczone punkty Mądrości.** Każde podlanie i odsączenie daje +2 pkt bez limitu (`NativeGarden.cs:196,227`). Pętla podlej+odsącz to +4 pkt na ok. 1,5 s, więc stopień 8 da się osiągnąć w kilka minut. Bonusy za awanse do stopnia 100 dają łącznie 25 245 monet (`GardenProgressionRules.cs:80`). To łamie bramki tabliczek.
- **B4 – strzałka na najdroższą i najwolniejszą rabatę.** Pierwsza wskazana jest róża (indeks 0), a nie darmowa 15-minutowa stokrotka (`MapaGra.cs:643-652`).
- **B5 – brak prowadzenia do sprzedaży.** Strzałka obsługuje tylko plant/water/harvest (`MapaGra.cs:648`). Zadanie „Zarób 60 monet” nie wskazuje Koszyka, a przycisk sprzedaży jest ukryty w jego zakładce (`GardenJournalView.cs:24`).
- **B6 – pierwsza wypłata za późno.** Świeża roślina ma 20% wilgotności (`GardenCultivationRules.cs:16`), czyli poniżej minimum stokrotki (25), więc rośnie w tempie 0,5 do podlania. Prezentowej stokrotki nie ma.
- **B7 – „+2 rabatki” w Koszyku omija bramki mapy.** `GardenWorkshopView.cs:77,121` → `GardenExpansion.cs:29-39` nie sprawdza stopnia, więc da się kupić m04 na stopniu 1. Da się też kupić rabaty 17–24, których mapa nie ma: zostają w ukrytym świecie (`MapaGra.cs:263,301-313`).
- **B8 – Kronika stoi na rozdziale 3.** Zadanie „decor” zawsze zwraca 0 (`GardenStory.cs:85`; `GardenStoryBook.asset:74`). Rozdział 4 wymaga zwierząt i karmienia (T31).
- **B9 – płatne miejsca bez funkcji.** m05 (420), m08 (900), m09 (950), m12 (800) i szklarnia-3 (2400): monety znikają w zamian za zmianę tabliczki (`MapaGra.cs:360-366`).
- **B10 – nowszy schemat zapisu wywraca start** zamiast pokazać komunikat (`GardenSaveRepository.cs:55,73`; `NativeGarden.cs:92`).
- **B11 – licznik jabłek tylko w pamięci** (`MapaDotyk.cs:21,348`). Restart daje kolejne 6 monet; to drobiazg.
- **B12 – testy wymuszają stan.** `MapaScenariusz.cs:208,241,249,274,283,517-518` ustawiają stan ręcznie. Na mapie nie są sprawdzane: realny upływ czasu, sprzedaż w Koszyku, claim Kroniki ani oddanie prośby Haliny.

## 11. Rekomendacje: 3 następne karty

Kolejność wynika z zależności planu (T13 → T14 → T23) i z tego, co gracz poczuje od razu. Żadna z kart nie wymaga generowania grafiki, nowych pakietów ani kredytów.

### 1) T13: tutorial i pierwsze minuty na mapie (razem z poprawkami B1, B2, B4–B6)

**Dlaczego:** największy wpływ na grywalność. Gracz zobaczy pierwszą wypłatę w 2–3 minuty i dostanie logiczne podpowiedzi, a nie polecenia prowadzące do przelania.

**Zakres:**
- Jedna czysta funkcja „czy podlać”: wilgotność < moistureMin albo wilgotność + 30 ≤ moistureMax (ewentualnie `GardenCultivationRules.SafeDryWaterDose`). Używają jej dymek, ikony i strzałka.
- Strzałka „plant” wskazuje najpierw stokrotkę.
- Prezentowa stokrotka 25 s z flagą w zapisie: `UnityGardenSave.tutorialGift` oraz `GardenPlantState.gift`, a `Advance` używa `GrowMinutes(rule, gift)`.
- Krok „sprzedaj”: wskazanie Koszyka i przycisku „Sprzedaj plony”.
- Jedno zdanie powitania Haliny.
- P06A: pomoc po 20 s bezczynności.

**Pliki:** `Assets/Scripts/Mapa/MapaGra.cs`, `NativeGarden.cs` (gałąź sadzenia w `HarvestSelected`), `GardenCultivationClock.cs`, `GardenCultivationRules.cs`, `GardenSaveRepository.cs` (`Validate` nowych pól), ewentualnie `GardenJournalView.cs`.

**Ryzyka:**
- Każda mutacja stanu musi zostać w `NativeGarden`.
- Flagę prezentu trzeba zapisać przed wzrostem, żeby reset ani zmiana zegara nie dały drugiej stokrotki.
- Nowe pola muszą być addytywne: schema 5 albo 6 z migracją i testem starego profilu.
- Nie edytować `MojOgrodekSprite.unity` (T02). Nowe UI budować w kodzie, tak jak `MapaRoot`.

**Testy:**
- `MapaScenariusz` (PlayMode przez `MapaGraTests`): świeży profil → strzałka na stokrotce → `Simulate(30 s)` → „Zbierz” → strzałka na Koszyk → po sprzedaży strzałka na m01.
- Po reloadzie prezent się nie powtarza.
- EditMode (refleksja): dla wszystkich 30 gatunków podpowiedź „Podlej” nigdy nie przekracza moistureMax, a lawenda i szałwia osiągają „Rośnie”.

### 2) T14: pierwsza sprzedaż i stragan z Basią

**Dlaczego:** domyka pętlę zbiór → monety jawną transakcją (partia, ilość, cena) zamiast ukrytego „sprzedaj wszystko”. Basia jest już na mapie i dziś tylko pozdrawia. Bez tej karty plan T13 też nie jest kompletny.

**Pliki:**
- `NativeGarden.cs`: nowe `SellLot(GardenCropSelection, count)`, cena z `GardenCropInventory.UnitPrice`, monety przez `Reward`, `story.Record("sell")`.
- `GardenCropInventory.cs` (`TrySelect` już istnieje).
- Panel straganu budowany w kodzie, np. `Assets/Scripts/Mapa/MapaStragan.cs`.
- `MapaDotyk.cs` lub `MapaNpc`: Basia otwiera stragan.
- `MapaGra.cs`: strzałka dla zadania „sell”.

**Ryzyka:**
- Podwójny tap: potrzebna blokada jak `AcceptHudCare`.
- Jeden kalkulator ceny (`ItemUnitPrice`), bez cen z plansz (D11).
- Monety zmienia wyłącznie `NativeGarden`.
- Decyzja właściciela: czy zostawić „sprzedaj wszystko” jako skrót.

**Testy:**
- Posadź→podlej→zbierz→sprzedaj 2 sztuki wybranej jakości→reload: monety zgadzają się co do sztuki.
- 10 tapnięć = jedna sprzedaż; anulowanie nie zmienia stanu.
- Zadanie Kroniki „sell” liczy kwotę raz.

### 3) T23 (etap 1.0): Kronika bez martwych zadań i uczciwa progresja (B3, B7–B9)

**Dlaczego:** dziś cel średnioterminowy się rozpada:
- fabuła stoi po 2. rozdziale;
- stopień da się wyklikać;
- Koszyk omija mapę;
- miejsca bez funkcji zabierają do 2400 monet.

To niszczy zaufanie gracza bardziej niż brak nowej treści.

**Zakres:**
- Mapowanie zadań rozdziałów 1–6 na istniejące systemy. Wymaga decyzji właściciela: np. „decor” → „postaw bukiet”, a zadania zwierząt dopiero po T31 albo oznaczone jako „wkrótce”, bez sztucznego postępu.
- Punkty Mądrości tylko za podlanie potrzebne (wilgotność < min + margines) i 0 za odsączenie, albo dzienny limit (T24).
- Jedna reguła rozbudowy: `GardenExpansion` sprawdza stopień z katalogu mapy. Na mapie przycisk w Koszyku jest ukryty albo kieruje do tabliczki. Limit 16 rabat do czasu decyzji o 17–24.
- Oferty bez mechaniki dostają etykietę „Wkrótce” i nieaktywny przycisk „Kup”, dopóki T21/T22/T29 nie dadzą im funkcji.

**Pliki:** `GardenStory.cs`, `Assets/Data/GardenStoryBook.asset` (albo mapowanie w kodzie), `NativeGarden.cs` (punkty w Water/Drain), `GardenExpansion.cs`, `GardenWorkshopView.cs`, `MapaGra.cs`, `MapaMiejsce.cs`, `Tools/Mapa/unity.py` (flaga oferty np. `funkcjonalne`).

**Ryzyka:**
- Profile, które już kupiły miejsca w `mapUnlocks`: nie odbierać. Ewentualny zwrot to decyzja właściciela.
- Profile w trakcie rozdziału 3: `Ensure` musi przenieść postęp.
- Zmiana tekstów Kroniki wymaga polskiego review.

**Testy:**
- EditMode: każdy `task.kind` z rozdziałów 1–6 ma źródło postępu.
- PlayMode: 50 cykli podlej/odsącz nie podnosi stopnia ponad limit.
- Koszyk na stopniu 1 nie kupi pary 9–10.
- m08 bez funkcji nie pobiera monet.
- Reload zachowuje stan.

**Następne w kolejce:**
- T15: testy zabicia aplikacji i obsługa nowszego schematu (B10).
- T10: dok z 5 wejść, po decyzji o przypisaniu funkcji do Spiżarni, Okolicy i Urządź.
- T21/T22: dopiero wtedy włączyć sprzedaż parceli i szklarni.
