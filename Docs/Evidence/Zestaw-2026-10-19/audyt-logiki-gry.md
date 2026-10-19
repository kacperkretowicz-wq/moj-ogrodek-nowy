# Audyt logiki gry „Mój Ogródek” (Unity 6, gałąź claude/project-thread-2o3ezr)

> Stan po poprawkach (19.10, wieczór): naprawione B3 (nowy profil bez 72 h), B9 (postać gracza wyłączona na mapie), B10.2 (mokra ziemia wg reguły), B10.4 (odmiana „rabatek”), B10.6 w większości (nazwa „Spiżarnia” w doku, nagłówku i podpowiedziach; rzadki komunikat „Koszyk tego gatunku jest pełny” zostaje, bo dzieli go scena T02) i niewidoczna etykieta „Sprzedaj plony”. Reszta czeka na decyzję: zob. README.md obok.


Data: 19.10.2026. Repo czytane tylko do odczytu (bez edycji, commitów, checkoutów i LFS). Unity i `dotnet` są niedostępne,
więc wzory z C# przeniosłem 1:1 do Pythona (`silnik.py`), a port RNG sprawdziłem w Node (`rng_check.js`,
zgodny z kanonicznym mulberry32). Odwołania `plik:linia` dotyczą kopii roboczej z dnia audytu. Uwaga: inna sesja w trakcie audytu dopisała
niezacommitowane zmiany (czcionki, atlas UI). `MapaGra.cs` ma +2 linie przy L43, więc w HEAD numery w `MapaGra.cs`
powyżej 43 są o 2 mniejsze. Logiki to nie zmienia. Wszystko poniżej
sprawdziłem w kodzie, scenach albo danych. To, co jest wnioskiem, a nie odczytem, ma dopisek **(wniosek)**.

Ścieżka gry, którą sprawdzałem: scena `MapaOgrodu` doładowuje `MojOgrodekSprite` jako silnik
(`MapaGra.cs:172–214`). Stary świat jest ukryty, wszystkie `Collider2D` wyłączone (`MapaGra.cs:246`), a jedynym
właścicielem ekonomii i zapisu jest `NativeGarden`.

---

## 1. Co działa i ma sens

- **Brak soft-locka na starcie i później.** Stokrotka ma nasiona za 0 monet: stragan pokazuje „Weź · gratis”
  (`MapaStragan.cs:586`), a sadzenie bez nasion pobiera `seedPrice`, czyli 0 (`NativeGarden.cs:252`). Nawet
  z 0 monet zawsze da się posadzić i zebrać stokrotki. Pierwsza stokrotka nowego profilu jest prezentem: rośnie
  25 s zamiast 15 min, a flaga zapisuje się od razu (`NativeGarden.cs:254–255`), więc drugiego prezentu nie ma.
- **Rośliny nie umierają.** Stres obniża jakość plonu (powyżej `tolerance/2` zawsze „plain”, `GardenCultivationRules.cs:146–190`)
  i spowalnia wzrost (0,5 w pasie ±10, potem 0,15, `GardenCultivationRules.cs:82`). Rośliny nie giną, co pasuje do gry „cozy”.
- **Zbiór wymaga pełnego wzrostu** (`NativeGarden.cs:258`). Bylina odrasta od 0,45, a roślina jednoroczna zwalnia rabatę.
  Ceny są spójne: katalog `GardenSpeciesCatalog.asset` i `GardenRulesSource.json` mają 52 pozycje i 0 różnic (`katalog.py`).
  Cena sztuki to `max(1, floor(base×mnożnik+0,5))`. Nie ma arbitrażu nasion, bo nasion nie da się sprzedać.
- **Zegar uprawy jest deterministyczny.** Kroki trwają 5 s zarówno w grze, jak i offline. Nadrabianie ma limit 72 h
  i pogodę zastępczą 18°C bez deszczu (`GardenCultivationClock.cs:45`, `GardenCultivationRules.cs:197–211`).
  Gra zapisuje się przy pauzie i wyjściu (`NativeGarden.cs:482–488`). Gdy zegar urządzenia jest przestawiony
  o więcej niż 7 dni w przód, gra go naprawia (`GardenCultivationRules.cs:18, 200–203`).
- **Zapis jest atomowy.** Gra pisze do `.tmp`, potem robi `File.Replace` z `.bak`, a przy wczytaniu próbuje kopii
  zapasowej (`GardenSaveRepository.cs:41–66`). Zapis z nowszej wersji gry nie zostaje nadpisany starszą
  (`NotSupportedException`, `GardenSaveRepository.cs:73`). Migracja schematów <4 i <5 (partie plonów, progresja)
  jest wykonywana przed walidacją, a nagrody z progresji legacy nie są wypłacane podwójnie (`GardenProgressionRules.Ensure`).
- **Stragan jest porządny.** Wycena przed potwierdzeniem, zabezpieczenie `seq` przed podwójnym tapnięciem i blokada
  czasowa (`MapaStragan.cs:627–640`, `GardenStall.cs`) mają pokrycie w testach `MapaStraganTests`.
- **Rozbudowa zgadza się z mapą i README.** `ExpansionPrice = 40 + (n−6)×20`, czyli 40/80/120/160/200 dla par
  m01/m04/m10/m13/m15. Stopnie i ceny w scenie `MapaOgrodu` zgadzają się z tabelą `Tools/Mapa/README.md:75–88`.
  Kup pary na mapie idzie przez `GardenExpansion.Expand` i sprawdza stopień oraz kolejność (`MapaGra.cs:367–397`).
  Przycisk „+2 rabatki” omijający bramki jest ukryty (`MapaGra.cs:193–195`).
- **Kronika: rozdziały 1 i 2 są wykonalne**, w symulacji w 16. i 62. minucie. Zadania licznikowe zliczają się
  tylko w bieżącym rozdziale (`GardenStory.cs:58–70`), a zadania stanu czytają prawdziwy stan
  (`GardenStory.cs:85`, np. „Miej 8 rabatek” to `beds.Length`).
- **Progresja Mądrości ma sens na pierwsze godziny.** Awans daje premię L×5 monet, a co drugi stopień
  (2–10) daje nasiona gatunku, który da się posadzić (bazylia, cynia, dzwonek, goździk, szałwia).
  Gatunki odblokowują się zbiorami albo stopniem (`GardenProgressionRules.cs:54, 73–91`).
- **Strzałki samouczka i podpowiedzi po bezczynności** prowadzą kolejno: rabata → koszyk → „Na stragan” →
  karta → „Sprzedaj” → tabliczka m01 (`MapaGra.cs:584–592, 838–926`).
- **Dymek akcji nie zapętla „Podlej ↔ Odsącz”**, bo używa tej samej reguły `NeedsWater` co punkty (`MapaGra.cs:520–531`).

---

## 2. Błędy i niespójności (od najważniejszych)

### B1. Kronika staje na zawsze na 3. rozdziale („Ogród pełen gości”), około 62. minuty gry
- **Dowód:** zadanie `decor 2` ma `stateCheck: true` (`Assets/Data/GardenStorySource.json`, rozdział o indeksie 2,
  identycznie w `GardenStoryBook.asset`). `GardenStory.TaskProgress` mapuje tylko `plots`, `dew`, `wisdom`
  i `species`, a dla innych rodzajów zwraca 0 (`GardenStory.cs:85`). „Urządź” otwiera okno „wkrótce”
  (`MapaWyglad.cs:174–180`). Dalsze rozdziały też są niewykonalne:
  - Rodzaje bez żadnego `Record` ani mapowania: animals, feed, cook, cellar, trip, market, journal, house,
    greenhouse, orchard, land, extension, exhibition. Kod nagrywa tylko: plant, water, harvest, sell, serve,
    observe, order, plots, bouquet, gift, drain.
  - Rozdział 11 wymaga `plots 28`, a limit to 24 rabaty (`GardenSaveRepository.cs:69`), a na mapie jest ich 16.
  - Rozdziały 13 i 14 wymagają 45 i 64 gatunków, a w gruncie jest 30 (w 1.0 ma być 22, D07/D24).
- **Wpływ:** od około 62. minuty (symulacja „samouczek”) pasek u góry na stałe pokazuje
  „Kronika: Postaw 2 ozdoby w ogrodzie · 0/2” (`GardenJournalView.cs:31`). Przepada nagroda 120 monet,
  30 Mądrości i 1 Rosa, a gracz nie ma już celu fabularnego. RAPORT_STANU zna „Kronikę od rozdz. 3” jako otwartą
  decyzję, ale skutek widoczny w HUD od pierwszej godziny warto podkreślić.
- **Poprawka:**
  - **Bezpieczna mała poprawka:** w `GardenStory` dodać listę rodzajów obsługiwanych w tej wersji. Gdy bieżący
    rozdział ma zadanie spoza listy, `progressHint` ma pokazać „Kronika: ciąg dalszy wkrótce” zamiast zadania
    niemożliwego do wykonania.
  - **Wymaga decyzji właściciela:** przestawić rozdziały 3+ na 1.0 tak, by używały wyłącznie rodzajów, które
    już są nagrywane. Przykłady: `order` (Halina), `bouquet`, `serve`, `species` do 22. Albo dopisać mapowanie
    `decor` przy T26.

### B2. Nieudany odczyt zapisu = nowa gra i nadpisanie obu plików w ciągu około 5 s
- **Dowód:**
  - `Load` zwraca `null`, gdy oba pliki nie przejdą `Validate` (`GardenSaveRepository.cs:41–58`). Odrzucenie
    następuje m.in. przy nieznanym gatunku na rabacie (`GardenSaveRepository.cs:102`), złej liczbie rabat (`:69–70`)
    i każdym polu spoza zakresu.
  - Wtedy `state` zostaje stanem autorskim ze sceny, a `ResetState` się nie wykonuje, bo `plants != null`
    (`NativeGarden.cs:92–97`).
  - `Awake` od razu zapisuje (`NativeGarden.cs:113`): `File.Replace(tmp, path, path+".bak")`. Do `.bak` trafia
    stary, odrzucony plik główny.
  - Po 5 s następny zapis (`NativeGarden.cs:144`) przenosi do `.bak` już nową grę (`GardenSaveRepository.cs:65`).
- **Wpływ:** zmiana katalogu gatunków, np. przycięcie z 30 do 22 gatunków na 1.0 (D07/D24), albo jedna zła
  wartość w pliku kasuje cały postęp testera lub gracza bez ostrzeżenia. Po około 5–10 s nie ma już czego
  odzyskać ręcznie. **(wniosek)** Wyjątki spoza złapanych typów (`ArgumentException`, `IOException`,
  `FormatException`) wylatują z `Awake` i ogród się nie uruchamia.
- **Poprawka:**
  - **Bezpieczna mała poprawka:** w `Load` zapamiętać, że jakiś plik istniał, ale był nieczytelny. Przed pierwszym
    `Write` skopiować `path` i `path.bak` do `path + ".nieczytelny-<unixMs>"` (raz) i nie podmieniać `.bak`
    do końca sesji. Ewentualnie pokazać komunikat „Nie udało się wczytać ogrodu — kopia zachowana”.
  - **Wymaga decyzji właściciela:** nieznany gatunek na rabacie zamieniać na pustą rabatę stokrotki (migracja)
    zamiast odrzucać cały zapis. To ważne przed przycięciem gatunków na 1.0.

### B3. Nowy profil na mapie startuje z „Ogród spokojnie na Ciebie czekał…” i nadrabia 72 h (51 840 kroków)
- **Dowód:**
  - Stan autorski w scenie ma `clock: lastSimAtMs: 0, lastSeenAtMs: 0` (`MojOgrodekSprite.unity:4302–4303`,
    `schema: 2`).
  - Unity serializuje klasę jako obiekt, nie `null`, więc `Ensure` nie uznaje stanu za migrację
    (`GardenCultivationClock.cs:52`), a `ValidTimestamp(0)` jest prawdziwe (`:193`).
  - `PlanAdvance(0, teraz)` daje `skipped ≈ 56 lat` i 51 840 kroków (`GardenCultivationRules.cs:206–210`).
  - `Awake` pokazuje wtedy komunikat powrotu (`NativeGarden.cs:116`).
- **Wpływ:** pierwszy komunikat nowego gracza mówi „czekał na Ciebie”. Start liczy 72 h pogody zastępczej
  (6 pustych rabat, więc koszt jest niewielki). **(wniosek)** Nie sprawdziłem w Unity, czy samouczek mapy od razu
  nadpisuje ten status.
- **Poprawka (bezpieczna mała poprawka):** w `NativeGarden.Awake` zaraz po `if(!LoadedProfile && MapaGra.Instancja)`
  ustawić `state.clock = null;` przed pierwszym `SettleCultivation`. Albo w `Ensure` traktować
  `lastSimAtMs <= 0 && lastSeenAtMs <= 0` jak brak zegara.

### B4. Halina: darmowa wymiana prośby to farma Mądrości (+15 punktów za 2–3 darmowe stokrotki)
- **Dowód:**
  - `Swap` nie ma kosztu, limitu ani czasu odnowienia („Możesz ją wymienić bez kosztu i kary”,
    `GardenNeighborOrders.cs:108–118`).
  - `Fulfill` daje +15 punktów opieki i monety (`GardenNeighborOrders.cs:133–153`).
  - Pula: daisy, pansy, sunflower, tulip, lavender, rose. Stokrotka (0 monet, 15 min) wypada średnio co 6,2 wymiany
    (`rentownosc.py`). Nagroda to 8 albo 12 monet za 2 albo 3 sztuki (`round(cena×n×1,6)+2`).
- **Wpływ (symulacja 8 h):** strategia „stokrotki + Halina do skutku” daje 111 próśb i 591 wymian.
  | Strategia | Stopień po 8 h | Punkty | Stopień 10 | Stopień 15 |
  |---|---|---|---|---|
  | stokrotki + Halina | 22 | 5190 | 108 min | 231 min |
  | samouczek | 14 | 1801 | 277 min | — |
  | sprytny | 15 | 2333 | 208 min | 438 min |

  Klikanie wymiany niszczy tempo progresji i odblokowań.
- **Poprawka (wymaga decyzji właściciela):** jedna darmowa wymiana na okno, np. co 30 min, zapisana
  w `neighborOrders`. Albo losować prośby z gatunków, których gracz *nie* ma w koszyku. Albo skalować +15
  do wartości prośby, np. `max(4, reward/2)`.

### B5. Płatne miejsca na mapie nic nie dają, a podpowiedź „wymaga szklarni” obiecuje coś, czego zakup nie spełnia
- **Dowód:**
  - Zakup budynku tylko dopisuje id do `mapUnlocks` (`MapaGra.cs:401–405`). Nic poza `Kupione` nie czyta
    `mapUnlocks` (grep).
  - Dotyczy to: m05 „Tunel foliowy”/szklarnia-1 (420), m08 parcela-2 (900), m09 szklarnia-2 (950),
    m12 pasieka (800) i szklarnia-3 (2400), razem 5470 monet.
  - `CanGrowSpecies` wymaga `supportedGround` (`NativeGarden.cs:450`), a `SpeciesUnlockHint` mówi
    „Ta roślina wymaga szklarni. Nasiona pozostają w koszyku.” (`NativeGarden.cs:459`).
  - Prezenty za stopień 12 i 14 to nasiona szklarniowe (lucky_bamboo, fig), a za 16/18/20 nasiona wymagające
    Rosy. Wszystkie są dodawane bezwarunkowo i nie da się ich posadzić (`GardenProgressionRules.cs:56, 83–89`).
- **Wpływ:** w symulacji „samouczek” gracz ma 420 monet w 169. minucie. Kupuje „Tunel foliowy”, wraca do straganu
  i dalej widzi „wymaga szklarni”. Od stopnia 12 (około 6 h gry) prezenty są martwe. To wygląda na błąd,
  nie na „wkrótce”.
- **Poprawka:**
  - **Bezpieczna mała poprawka:** oferty bez funkcji oznaczyć jako `Wkrotce` (stopień −1 w scenie) albo zablokować
    „Kup”. W `SpeciesUnlockHint` dla `greenhouse` pisać „Szklarnia będzie w kolejnej wersji”. Prezent za stopień
    zamieniać na gatunek z `supportedGround`, gdy ten z listy jest niedostępny.
  - **Wymaga decyzji właściciela:** co realnie daje każde miejsce, np. szklarnia = rabaty pod gatunki
    `greenhouse`, parcela = kolejne pary.

### B6. Gatunki startowe są ekonomicznie odwrócone: samouczek zamraża 101 ze 120 monet w wolnych roślinach
- **Dowód:**
  - 6 rabat sceny to rose, daisy, sunflower, lavender, pansy, tulip. Te same gatunki są w `unlockedSpecies`
    na start (`NativeGarden.cs:390`).
  - Dymek „Posadź” sadzi gatunek rabaty i płaci za nasiona: 35+18+30+10+8+0 = 101 monet.
  - Zysk na rabatę na godzinę w jednym cyklu przy dobrej opiece (`cykl.py`):
    | Gatunek | Zysk/h | Uwagi |
    |---|---|---|
    | róża | 5,6 | 300 min wzrostu |
    | słonecznik | 6,3 | |
    | lawenda | 4,1 | 480 min wzrostu |
    | bratek | 8,9 | |
    | tulipan | 25,4 | |
    | ogórek | 37,0 | odblokowany po 5 zbiorach |
    | rzodkiewka | 34,0 | od 0 zbiorów |
    | szczypiorek | 35,9 → 107,7 | bylina, po 4 zbiorach |

    W oknie 8 h (`rentownosc.py`) róża i lawenda wychodzą na minus (−2,0 i −3,8/h), bo nie zdążą oddać nasion.
- **Wpływ:** w symulacji „samouczek” monety stoją na 32 od 5. do 20. minuty. Zbiór jest jeden (prezent),
  a Kronika czeka 15 minut na „Zbierz 2 plony”. To martwa strefa pierwszej sesji. Gracz, który zmieni gatunki
  na szybkie („sprytny”), ma po 2 h 1876 monet zamiast 300.
- **Poprawka (wymaga decyzji właściciela):** start z szybkimi gatunkami na rabatach 3–6, np. tulipan, rzodkiewka,
  bratek, stokrotka. Wolne gatunki niech zostaną celem na noc/offline z jasnym opisem („zakwitnie za 5 h —
  dobra na noc”). Albo obniżyć ceny nasion róży i lawendy.

### B7. Kupione na straganie nasiona nie trafiają do sadzenia: dymek „Posadź” kupuje gatunek rabaty
- **Dowód:**
  - Stragan „Kup” tylko dodaje nasiona do koszyka (`NativeGarden.cs:245`, `MapaStragan.cs:627–640`).
  - Dymek sadzi `p.species` rabaty (`MapaGra.cs:549, 762`). Gdy nie ma nasion tego gatunku, płaci `seedPrice`
    (`NativeGarden.cs:252`).
  - Jedyna droga do zmiany gatunku to przycisk HUD „Wybór gatunku w rabatce” (`NativeGarden.cs:109`,
    `ShowTab(5)` → `GardenWorkshopView.ChooseSpecies`). Stragan nic o nim nie mówi (`MapaStragan.cs:584–588`).
- **Wpływ:** gracz kupuje rzodkiewkę za 4, dotyka pustej rabaty róży i „Posadź” sadzi różę za 35. Rzodkiewka
  leży w koszyku. Łatwo stracić monety i nie zrozumieć, po co jest „Kup”.
- **Poprawka:**
  - **Bezpieczna mała poprawka:** po zakupie pokazać status „Nasiona w koszyku — dotknij pustej rabatki
    i «Zmień gatunek»”. Na dymku pokazywać koszt „Posadź · 35”, gdy brak nasion gatunku.
  - **Wymaga decyzji właściciela:** jeśli w koszyku są nasiona innego dozwolonego gatunku, a gatunku rabaty nie,
    to „Posadź” sadzi kupione nasiona (wywołać `ChangeSelectedSpecies` przed `HarvestSelected`).

### B8. Stały seed RNG dla wszystkich graczy
- **Dowód:** `public uint seed=31051987` (`NativeGarden.cs:12`) i to samo w scenie. Nigdzie nie jest losowany (grep).
  Plon i jakość zależą od `seed:cycleId:harvest` (`NativeGarden.cs:264`), a prośby Haliny od `seed:order:seq`
  (`GardenNeighborOrders.cs:77`).
- **Wpływ:** każdy gracz dostaje identyczną sekwencję plonów, jakości i próśb (pierwsze prośby da się wypisać
  w poradniku). Nie psuje to gry, ale jest niezamierzone.
- **Poprawka (bezpieczna mała poprawka, sprawdzić testy):** przy nowym profilu (`!LoadedProfile`) ustawić
  `state.seed = (uint)UnityEngine.Random.Range(1, int.MaxValue)`. Testy `*Evidence`/`MapaScenariusz` mogą
  zakładać 31051987; wtedy seed ustawiać tylko poza walidacją.

### B9. Awatar (D02) wciąż działa w produkcji
- **Dowód:** w `MojOgrodekSprite.unity` obiekt „Dziewczynka · referencja Garderoby” jest aktywny z włączonymi
  `CozyPlayerRoutine`, `CozyPlayerWork` i `CozyLayeredCharacter`. Mapa tylko zeruje referencję
  `ogrod.cozyPlayerWork = null` (`MapaGra.cs:192`) i chowa stary świat na warstwę 31. `CozyPlayerRoutine.Update`,
  `ChooseStop` i `FindPath` liczą się dalej co klatkę.
- **Wpływ:** niewidoczny koszt CPU i baterii na telefonie, grafika awatara w buildzie. Narusza D02
  („dziewczynka usunięta z produkcji”).
- **Poprawka (bezpieczna mała poprawka):** w `MapaGra` po `UkryjStarySwiat` wykonać
  `foreach (var r in FindObjectsByType<CozyPlayerRoutine>(FindObjectsInactive.Include, FindObjectsSortMode.None)) r.gameObject.SetActive(false);`.
  Docelowo usunąć obiekt ze sceny, co wymaga sprawdzenia testów `*Evidence`, które mogą go szukać.

### B10. Niespójności UI ↔ logika (drobne, każda to bezpieczna mała poprawka)
1. **Podlewanie dojrzałej rośliny.** `waterButton.interactable = !busy && p.planted` (`NativeGarden.cs:385`),
   a przycisk HUD istnieje na mapie (`MapaScenariusz.cs:425`). Woda +30 przelewa dojrzałą roślinę,
   a `Record("water")` zalicza się zawsze (`NativeGarden.cs:233`). Poprawka: `p.planted && p.growth < 1`.
2. **Próg mokrej ziemi 85 na sztywno** (`NativeGarden.cs:383`), a dymek „Odsącz” używa `rule.moistureMax`
   (`MapaGra.cs:527`). Ziemia wygląda normalnie, a dymek mówi „Odsącz” (lub odwrotnie). Poprawka:
   `p.moisture > beds[i].rule.moistureMax ? wetSoil`.
3. **Dymek „Posadź” jest aktywny bez monet i przy zablokowanym gatunku** (`MapaGra.cs:987`: tylko
   `rodzaj != Rosnie`). Dopiero po dotknięciu gracz widzi „Brakuje monet na nasiona.” Poprawka: użyć warunku
   `stac` z `CzasDoZbioru` (`MapaGra.cs:576`) i pokazać „Brak monet · 35”.
4. **Odmiana „rabatek”.** „Do zbioru dojrzało 1 rabatek / 2 rabatek” (`NativeGarden.cs:115, 486`). Poprawka:
   helper odmiany 1 rabatka / 2–4 rabatki / 5+ rabatek, jak już robi `SpeciesUnlockHint` dla zbiorów (`:462`).
5. **Para rabat „Do kupienia” przed poprzednią parą.** `MapaMiejsce.Ustaw` nie sprawdza kolejności par
   (`MapaMiejsce.cs:71–79`). Gracz na stopniu 10 z 8 rabatami widzi strzałkę na m10, a `Kup` odpowiada
   „Najpierw kup poprzednią parę rabat.” (`MapaGra.cs:385`). Poprawka: w `Ustaw` dla `rodzaj=="para"`
   ustawiać `Zablokowane`, z powodem „Najpierw: Rabaty 9–10”, gdy `beds.Length != rabatyPoZakupie−2`.
6. **„Spiżarnia” w doku, „Koszyk” w panelu i podpowiedziach.** Dok to `MapaWyglad.cs:172`. Panel to
   `NativeGarden.cs:375` („Koszyk”). Podpowiedzi to `MapaGra.cs:586` („Plony czekają w Koszyku”). Obiekt sceny
   to „Koszyk ogrodu”. Poprawka: jedna nazwa, zgodnie z REKOMENDACJE_2026-10-19.
7. **HUD `waterLabel` pokazuje stopień Mądrości** (`NativeGarden.cs:385`). Nazwa pola myli, a pole
   `state.water=24` nie jest używane (zob. B12).

### B11. Czas i drobne exploity
- **Królik z deszczu:**
  - Przycisk „Deszcz” jest darmowym przełącznikiem (`NativeGarden.cs:370`, zostaje w HUD, `MapaWyglad.cs:80`).
  - Okno nagrody to `UTC/2 h` w sztywnej siatce (`NativeGarden.cs:369`). Da się odebrać 12 monet o 11:59 i znowu
    o 12:00, a przestawienie zegara w przód daje nowe okno.
  - Deszcz podlewa wszystkie rabaty za darmo (+18/h), więc gracz traci punkty za potrzebne podlewanie.
  - Ocena: **wymaga decyzji właściciela**, czy „Deszcz” to przełącznik gracza, czy prawdziwa pogoda.
    Bezpieczna mała poprawka: okno liczone od ostatniego odbioru (`lastGuestAtMs + 2 h`), a nie z siatki.
- **Cofnięcie zegara po przestawieniu w przód o mniej niż 7 dni zamraża ogród.** `PlanAdvance` przy
  `now < lastSim` zwraca 0 kroków (`GardenCultivationRules.cs:204`), aż czas dogoni `lastSim`. Uczciwy gracz
  z chwilowo złą datą może mieć ogród stojący do 7 dni. Poprawka (bezpieczna mała): przy cofnięciu o ponad
  np. 10 min traktować je jak naprawę (`repairFutureClock`), tak jak przy ponad 7 dniach.
- **Przestawienie zegara w przód o 72 h** daje pełne nadrabianie. To typowe w grach offline, niski priorytet.
- **Jabłka:** 1 moneta, 6 na sesję, licznik `jablekDzis` nie jest zapisywany (`MapaDotyk.cs:13–21`). Restart
  aplikacji daje kolejne 6. Grosze, ale stoi to w sprzeczności z D15 (bez automatycznych przychodów).
  **(wniosek: to tap-bonus, nie dochód pasywny)**
- **„Obsłuż klientów” (`serve`) da się nabić,** bo każda transakcja liczy się jako 1 (`NativeGarden.cs:314`).
  Sprzedaż po jednej sztuce szybko kończy zadania „serve 3/20” (rozdziały 5 i 11). Dziś to bez znaczenia (B1),
  ale warto liczyć klienta raz na wizytę Basi.

### B12. Martwa lub zdublowana logika (sprzątanie, bezpieczne małe poprawki)
- `halinaRoseWatered` nigdy nie jest ustawiane (grep). Dialog „Czy możesz podlać róże?” (`NativeGarden.cs:374`,
  `GardenChronicle.cs:18–21`) i tak jest ukryty przez `GardenJournalView.cs:21–22`.
- **Studnia:** `TryDrawWell` (+7 punktów co 60 s, `NativeGarden.cs:353–360`) nie ma wejścia na mapie (kolidery
  wyłączone). To samo dotyczy tapów Physics2D w `Update` (`NativeGarden.cs:145–156`): na mapie nic nie trafiają.
- `state.water` (24) nie jest używane. `SellInventory` (`NativeGarden.cs:304`) nie jest osiągalne, bo przycisk
  ma podpięty stragan (`MapaGra.cs:423–428`).
- `GardenSeedShop` nie ma wejścia, a `seedShop?.Refresh()` wykonuje się przy każdym `UpdateHud`
  (`NativeGarden.cs:385`).
- **Bukiety:**
  - Ekspozycja `displayPending` jest rysowana w ukrytym starym świecie (`GardenResidentActivity.cs:103`).
  - `halinaBond` (`GardenBouquets.cs:221`) i `giftIds` (`GardenNeighborOrders.cs:148–149`) są zapisywane,
    ale nikt ich nie czyta.
  - `Record("bouquet"/"gift"/"drain")` nie ma żadnego zadania w Kronice.
- `MapaOferta.wymaga`, czyli materiały z katalogu r8 (deski, kamienie, sznurki), nie jest czytane nigdzie.
  Katalog r8 ma też miejsca, których nie ma na mapie: dom-2/3/4, parcela-3/4, herbaciarnia, polana, przystań,
  młyn, wzgórze, oranżeria, w2-X7-*.
- **Luka w parach rabat:** stopnie 1 → 4 → **10** → 13 → 15. Od 10 rabat (około 61 min) do 12 rabat
  (około 277 min) nie ma nowych rabat przez około 3,5 h. Ocena: **wymaga decyzji właściciela** (np. para na
  stopniu 7 zamiast 10).
- **README mapy:**
  - `Tools/Mapa/README.md:64` („stopień gracza czytany z zapisu Unity … tylko odczyt”) jest nieaktualne, bo dziś
    mapa jest silnikiem gry.
  - Przy m15 kolejność ofert w README różni się od sceny (w scenie pierwsza jest para-16).

---

## 3. Krzywa postępu (symulacja)

**Model** (`symulacja.py`, `kamienie.py`): nowy profil na mapie, start o 10:00, pogoda zastępcza
(18°C, bez deszczu), bez królika i jabłek. Co `reakcja` sekund gracz:
1. zbiera dojrzałe rośliny,
2. sprzedaje wszystko na straganie,
3. odbiera rozdział Kroniki,
4. kupuje parę rabat (dopiero po pierwszym zbiorze, gdy stopień i monety pozwalają),
5. sadzi puste rabaty,
6. podlewa, gdy `NeedsWater`.

Strategie:
- **samouczek:** gatunki rabat ze sceny, nowe rabaty to stokrotki.
- **sprytny:** pustej rabacie zmienia gatunek na najlepszy odblokowany przez „Wybór gatunku”.
- **stokrotki+Halina:** same stokrotki i prośby Haliny z wymianą do skutku.

**(wniosek)** Gracz modelowy jest wzorowy, więc prawdziwy będzie wolniejszy.

### Kamienie milowe (minuty gry)

| Kamień | samouczek, co 20 s | samouczek, co 120 s | sprytny, co 20 s | stokrotki+Halina, co 20 s | samouczek, co 3 h (72 h) |
|---|---|---|---|---|---|
| stopień 2 | 0,7 | 2 | 12,3 | 0,7 | 180 |
| rozdział 1 odebrany / 8 rabat | 16,0 | 18 | 12,3 | 15,3 / 0,7 | 180 |
| stopień 3 | 30,3 | 32 | 12,3 | 15,3 | 180 |
| stopień 4 / 10 rabat | 60,7 | 64 | 30,3 | 16,0 | 360 |
| rozdział 2 odebrany | 62,0 | 66 | 30,3 | 46,7 | 360 |
| stopień 5 | 76,0 | 80 | 50,3 | 30,7 | 540 |
| 420 monet (Tunel foliowy) | 169 | 178 | 40 | 47 | 720 |
| stopień 8 | 182 | 192 | 128 | 77 | 1260 |
| 900 monet | 337 | 352 | 68 | 154 | 1440 |
| stopień 10 / 12 rabat | 277 | 290 | 208 | 108 | 1980 / 2160 |
| stopień 13 / 14 rabat | 430 | 450 | 336 | 184 | 3240 / 3420 |
| stopień 15 | — | — | 438 | 231 | 4320 |
| **po 8 h** (72 h dla ostatniej kolumny) | 1429 monet, st. 14, 202 zbiory | 1296 monet, st. 13 | 9759 monet, st. 15, 538 zbiorów | 3125 monet, **st. 22**, 111 próśb, 591 wymian | 2833 monety, st. 15 |

Rozdział 3 Kroniki nie jest osiągany w żadnej strategii (B1).

### Pierwsza godzina, strategia „samouczek”

| Minuta | Monety | Punkty | Stopień | Zbiory | Rabaty | Kronika |
|---|---|---|---|---|---|---|
| 5 | 32 | 32 | 2 | 1 | 6 | Zbierz 2 plony 1/2 |
| 10–15 | 32 | 32 | 2 | 1 | 6 | bez zmian (martwa strefa, B6) |
| 20 | 58 | 68 | 2 | 2 | 8 | rozdz. 2: 0/4, 0/60, 8/8 |
| 45 | 94 | 104 | 3 | 6 | 8 | 4/4, 29/60 |
| 60 | 108 | 130 | 3 | 9 | 8 | 4/4, 43/60 |
| 90 | 207 | 239 | 5 | 18 | 10 | **„Ogród pełen gości”, ozdoby 0/2 na zawsze** |
| 120 | 300 | 343 | 6 | 30 | 10 | jw. |
| 240 | 676 | 731 | 9 | 76 | 10 | jw. |

Dla porównania „sprytny” po 60/120/240 min: 745/1876/4210 monet, stopień 5/7/10.

### Ekonomia gatunków (jedna rabata, dobra opieka)

Pełna tabela jest w `cykl.json` i `rentownosc.json`. Wybrane wartości:

| Gatunek | Wzrost (min) | Nasiona | Odblokowanie | Zysk/h (cykl) | Monety/h (okno 8 h) | Punkty/h (8 h) | Bez podlewania dojrzewa po |
|---|---|---|---|---|---|---|---|
| szczypiorek (bylina) | 18 | 7 | 4 zbiory | 35,9 → 107,7 | 112,1 | 24,5 | 120 min |
| ogórek | 25 | 8 | 5 zbiorów | 37,0 | 47,4 | 23,2 | 167 min |
| rzodkiewka | 12 | 4 | od startu | 34,0 | 37,5 | **38,5** | 80 min |
| tulipan (start) | 30 | 8 | start | 25,4 | 32,8 | 23,0 | 200 min |
| stokrotka (start) | 15 | 0 | start | 16,2 | 17,9 | 31,5 | 30 min |
| bratek (start) | 90 | 10 | start | 8,9 | 9,0 | 6,8 | 600 min |
| słonecznik (start) | 240 | 18 | start | 6,3 | 0,1 | 2,0 | 1600 min |
| róża (start) | 300 | 35 | start | 5,6 | −2,0 | 2,5 | 2000 min |
| lawenda (start, bylina) | 480 | 30 | start | 4,1 → 14,4 | −3,8 | 0,8 | 2376 min |

### Halina

| Gatunek | Nagroda za 2 / 3 szt. (monety) |
|---|---|
| stokrotki | 8 / 12 |
| bratki | 15 / 21 |
| słoneczniki | 72 / 108 |
| tulipany | 18 / 26 |
| lawenda | 40 / 60 |
| róże | 53 / 79 |

Każda prośba daje do tego +15 punktów. Stokrotki wypadają średnio co 6,2 wymiany.

### Wnioski z krzywej
1. Pierwsze 60 minut ma rytm: prezent stokrotki w 25 s, rozdział 1 w 16. minucie, para rabat, rozdział 2
   w około 62. minucie. Między 5. a 20. minutą przy domyślnych gatunkach nic się nie dzieje (B6).
2. Po około 62. minucie Kronika staje (B1), następna para rabat przychodzi dopiero na stopniu 10 (około 4,5 h).
   Pierwszy duży cel za 420 monet (około 2,8 h) nic nie daje (B5). Po pierwszej godzinie gracz nie ma
   sensownego celu.
3. Halina z darmową wymianą rozwala tempo Mądrości (B4), szczypiorek i rzodkiewka zostawiają gatunki startowe
   daleko w tyle (B6).
4. Gracz offline (wizyta co 3 h, limit 72 h) dochodzi do stopnia 10 po około 33 h i do stopnia 15 po około 72 h.
   Tempo jest rozsądne dla gry „cozy”, ale tylko jeśli płatne miejsca i Kronika dadzą cel.

---

## Pliki audytu (obok raportu)
Katalog: `/tmp/claude-0/-home-claude/5fd2e4b4-5a37-5f95-b1e5-4cdabef6da21/scratchpad/audyt-logika/`
- `katalog.py`: parsuje `GardenSpeciesCatalog.asset` i porównuje go z `GardenRulesSource.json` (52 pozycje, 0 różnic).
- `silnik.py`: port 1:1 wzorów:
  - uprawa, wilgotność i stres,
  - RNG Mulberry32 + FNV-1a,
  - progresja, prośby Haliny, rozbudowa,
  - Kronika z `GardenStorySource.json`.
- `rng_check.js`: kontrola portu RNG w Node.
- `symulacja.py`: model gracza i strategii, wynik w `wynik_symulacja.txt` i `wyniki_symulacji.json`.
- `kamienie.py`: kamienie milowe dla 5 konfiguracji, wynik w `kamienie.json`.
- `rentownosc.py`: rentowność w oknie 8 h, czas bez podlewania, statystyka próśb Haliny (`rentownosc.json`).
- `cykl.py`: zysk na godzinę w jednym cyklu, bez obcinania oknem 8 h (`cykl.json`).

Uruchomienie: `python3 -I symulacja.py`, `python3 -I kamienie.py` i tak dalej, z tego katalogu. Każdy plik
dopisuje swój katalog do `sys.path`.
