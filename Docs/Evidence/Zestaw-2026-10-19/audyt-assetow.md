# Audyt assetów graficznych i dźwiękowych — Mój Ogródek (Unity 6)

> Stan po poprawkach (19.10, wieczór): naprawione 3 (zwiędłe rośliny 2× za duże, poprawka w kodzie bez zmian .meta) i 4 (paczka rzodkiewki → oryginał z Inbox). Reszta czeka na decyzję: zob. README.md obok.


Stan audytu: commit **HEAD 34b42b7** (gałąź claude/project-thread-2o3ezr). W trakcie audytu inny proces zmieniał drzewo robocze (ui_atlas.png/.meta, ui.json, MapaOgrodu.unity, MapaGra.cs, ui.py, unity.py, sprawdz_unity.py, nowe fonty Baloo2-ExtraBold / Nunito-Bold / PlaypenSans-SemiBold). **Tych zmian raport nie obejmuje**: wszystkie pomiary atlasu, scen i skryptów zrobiono na wersjach z HEAD (md5 atlasu UI w HEAD: 5d535cd2de5179c5b2793f0deb0198f9).
Metody: indeks GUID-ów całego Assets/, domknięcie referencji ze scen w buildzie, odczyt .meta (TextureImporter, AudioImporter), analiza pikseli (Pillow/OpenCV/numpy), dekodowanie MP3 do PCM, porównanie z zrzutami w Docs/Evidence/UI-v9/play/. Repo nie było modyfikowane.

Pliki pomocnicze (w tym samym katalogu): `problemy.json`, `problemy.csv` (zestawienie znalezisk), `pokrycie_gatunkow.csv` (66 gatunków x fazy / paczki / ikony Inbox / bukiet), `nieskompresowane_android.json` (317 tekstur), `missing_guids.json`, `ui_outline_colors.json`, `ui_sprites.json`, `tabliczki_dziury.json` oraz obrazy dowodowe (`weak_vs_normal.png`, `rose_onscreen.png`, `polana_znak_zoom.png`, `tabliczki_po_zakupie.png`, `seeds.png`, `plants_ready.png`, `plants_weak.png`, `las_dol_small.png`, `mont_icons.png`, `npc_compare.png`, `vfx.png`, `products.png`, `inbox_misc.png`).

---

## Co jest dobre

- **Brak zerwanych referencji.** Żadna scena, prefab ani asset w buildzie nie wskazuje na nieistniejący GUID (jedyny „obcy” GUID w EditorBuildSettings to konfiguracja pakietu app-ui — nieszkodliwe). Brak zduplikowanych GUID-ów.
- **Katalog gatunków kompletny graficznie.** Wszystkie 52 gatunki w `Assets/Data/GardenSpeciesCatalog.asset` mają 4 fazy (sprout/growing/bud/ready) i sprite zwiędłej rośliny (`*-weak.png`). Nazwy, ceny i poziomy są spójne między katalogiem, `GardenProgressionSourceData` i `GardenBouquetFlowerCatalog`.
- **Zasada D03 dla roślin dotrzymana.** Na arkuszach wszystkich faz „ready” i „weak” (`plants_ready.png`, `plants_weak.png`) nie ma twarzy na roślinach ani owocach.
- **Atlas UI mapy (`Assets/Art/Mapa/UI/ui_atlas.png`, 2048x1024)** — bez wpieczonego tekstu, cyfr i cieni; jeden atlas, mipmapy wyłączone, ASTC na Androidzie, sensowne ramki 9-slice. Rozdzielczość sprite'ów UI pasuje do rozmiaru na ekranie (ok. 0,9–1,1 px tekstury na px ekranu przy CanvasScaler 1080x2340).
- **Tekstury mapy** (PPU 300, ASTC 4x4) mieszczą się w swoich max size — z wyjątkiem pasów lasu (problem 5).
- **Font Baloo 2** pokrywa wszystkie użyte polskie znaki; licencja OFL dołączona. **Dźwięki Kenney** mają licencję CC0 (pliki licencji w `Assets/Audio/Garden/`).
- **6 oryginalnych paczek nasion** (daisy, pansy, sunflower, tulip, lavender, rose) jest identycznych pikselowo z odpowiednikami w Inbox (różnica 0) — styl paczek jest spójny.
- **Tabliczki po zakupie** (`Assets/Art/Mapa/Polana/tabliczki_bez_liczb.png`): drobne przezroczyste szczeliny w kilku tabliczkach (tab-1: 145 px, reszta poniżej 20 px) są niewidoczne w grze, bo pod spodem leży podłoże z tą samą tabliczką. Złożenie podłoże + tabliczka (`tabliczki_po_zakupie.png`) wygląda czysto dla tab-1/5/8/9/12/15.

---

## Problemy do naprawy (od najważniejszych)

### 1. Trzy z czterech dźwięków gry są praktycznie ciche — KRYTYCZNE
- **Pliki:** `Assets/Audio/Garden/plant.mp3`, `harvest.mp3`, `unlock.mp3` (water.mp3 jest w porządku).
- **Dowód (zdekodowane do PCM):**
  - harvest: szczyt −66,0 dBFS, RMS −97,8 dB;
  - plant: szczyt −43,9 dBFS, RMS −76,4 dB;
  - unlock: szczyt −42,2 dBFS, RMS −67,9 dB;
  - water dla porównania: szczyt +1,0 dBFS, RMS −19,2 dB.
  - Każdy z trzech plików to ok. 3 ms trzasku, potem cyfrowa cisza. Dane zawierają w 79–83% bajty-wypełniacze 0xAA/0x55, czyli to nie są prawdziwe nagrania. `SOURCE.md` mówi, że skopiowano je bajt w bajt z gry webowej, więc wada pochodzi stamtąd.
- **Skutek:** w `Assets/Scripts/GardenAudioFeedback.cs` te klipy grają przy:
  - sadzeniu (`Planted`) i dotyku (`Touch`, `touch-wood`) — plantClip;
  - zbiorze (`Harvested`) i dotyku liści — harvestClip;
  - awansie (`Progressed`) i każdym zakupie (`PurchaseConfirmed`, wywoływanym z MapaGra.cs:397/410 i MapaStragan.cs:619/638) — unlockClip.
  Gracz słyszy dźwięk tylko przy podlewaniu; wibracja (`ConfirmAction`) działa, dźwięk nie. Opcja „normalize” w imporcie Unity tylko wzmocni trzask.
- **Naprawa:** pobrać właściwe źródła Kenney (CC0) wskazane w SOURCE.md: RPG Audio `dropLeather` (plant), `cloth1` (harvest), Interface Sounds `confirmation_004` (unlock), odsłuchać, podmienić 3 pliki z zachowaniem `.meta` (GUID-y zostają, kod bez zmian).
- **Decyzja:** wymaga wyboru i odsłuchu dźwięków (sama podmiana jest mechaniczna).

### 2. 23 z 30 uprawnych gatunków nie ma paczki nasion — stragan sprzedaje tylko 7
- **Dowód:** `pokrycie_gatunkow.csv`.
  - 30 gatunków ma `supportedGround = true`, ale tylko 7 ma `seedPacket` w katalogu (daisy, radish, pansy, sunflower, tulip, lavender, rose).
  - Brakuje paczek dla: lettuce, carrot, cucumber, marigold, chamomile, mint, chives, basil, daffodil, strawberry, tomato, wildstrawberry, hydrangea, pumpkin, peony, iris, sage, dill, zinnia, dahlia, wild_rose, bellflower, carnation.
- **Skutek w logice gry:**
  - `Assets/Scripts/Mapa/MapaStragan.cs:411` (zakładka Kup) dodaje do listy tylko gatunki z paczką (`&& w.seedPacket`), więc 23 gatunki są niekupowalne na straganie, mimo że gra je odblokowuje.
  - `MapaGra.cs:760` (dymek „Posadź”) bierze ikonę z `seedPacket`, więc dla tych gatunków dymek nie ma ikony.
  - Paczki na mapie (`paczka_<id>` w atlasie UI, `Tools/Mapa/ui.py` PACZKI) istnieją tylko dla tych 7 gatunków.
- **Assety są gotowe:** Inbox ma `seed-<id>_2x` dla **wszystkich** 23 brakujących (`Assets/ImportedEmber/Inbox/Icons/`), w tym samym stylu co 6 obecnych paczek.
- **Naprawa:**
  1. Zaimportować 23 paczki (i oryginalną `seed-radish`, punkt 4).
  2. Wpiąć je w `seedPacket` w GardenSpeciesCatalog.
  3. Dopisać je do `PACZKI` w ui.py i przegenerować atlas (może być potrzebny większy atlas lub druga strona).
- **Decyzja:** mechaniczne — pliki, styl i nazwy już są. Do sprawdzenia tylko miejsce w atlasie.

### 3. Zwiędłe rośliny są ok. 2x większe niż rośliny zdrowe
- **Dowód:** 52 pliki `Assets/ImportedEmber/*-weak.png`.
  - 50 z nich ma PPU 49,04 i pivot y = 0,125, a 2 mają PPU 49,09 i y = 0,083. Fazy wzrostu mają PPU 100 i pivot y = 0.
  - Przy tym samym rozmiarze w pikselach (128 lub 192) zwiędła roślina zajmuje 2,04x więcej jednostek świata.
  - `MapaGra.cs:941` podmienia sprite (`f.sprite = slabaPoGatunku[p.species]`) bez korekty skali.
  - Na zrzucie `Docs/Evidence/UI-v9/play/02-sucha-rabata-i-dymek.png` w porównaniu z 04/05 (wycinek `weak_vs_normal.png`) wysuszona rabata róż „wylewa się” poza ramę rabaty, z pełnymi kwiatami. Zdrowa rabata w tej samej fazie ma małe kiełki.
- **Skutek:** suchość wygląda jak wzrost — sygnał wizualny przeczy logice („roślina słabnie”).
- **Naprawa (2 opcje):**
  - (a) bezpieczna, w kodzie: w MapaGra przy podmianie na weak skalować `localScale` o `ppu_weak/ppu_faza` i korygować pivot;
  - (b) zmienić PPU i pivot w 52 plikach `.meta` (PPU 100, pivot dół). Zasady projektu zabraniają masowych zmian PPU/pivot, więc to wymaga zgody.
  - Dodatkowo do decyzji: czy słaba roślina w fazie sprout/growing ma pokazywać pełny zwiędły krzak.
- **Decyzja:** wymaga decyzji — wariant (a) bez ruszania assetów.

### 4. Paczka rzodkiewki z pilota AI ma dziurę i inny styl
- **Dowód:**
  - `paczka_radish` w atlasie UI ma przezroczystą „dziurę” w etykiecie: 2362 px, 11% sprite'a.
  - Źródło `Assets/Art/UnityAiCandidates/RadishSeedPacketPilot.png` (gpt-image-1-5, wg SOURCE.md) ma tę samą dziurę: 61 353 px przy 1024 px.
  - `ui.py:518` używa właśnie tego pilota (z grubszym przycięciem ramki, 0,18).
  - Jest też oryginał w stylu reszty: `Assets/ImportedEmber/Inbox/Icons/seed-radish_2x-7349b5498bee.png` (`seeds.png`).
- **Skutek:** na kremowej karcie dziury nie widać, ale na innym tle prześwituje. Ta paczka jedyna odbiega stylem od pozostałych 6.
- **Naprawa:** w `PACZKI` (ui.py) i w `seedPacket` katalogu wskazać oryginał z Inbox, przegenerować atlas.
- **Decyzja:** mechaniczne.

### 5. Pasy lasu zmniejszone o 27% przy imporcie
- **Dowód:**
  - `Assets/Art/Mapa/Las/las_dol.png` i `las_gora.png` mają 2823x840, a `.meta` ma `maxTextureSize: 2048`, więc Unity skaluje je do 2048x609.
  - Przyczyna: `Tools/Mapa/unity.py:963` — `texture_meta(..., size=2048)`.
  - Na las_dol leży polana z Rabatami 13–14, czyli miejsce, na które gracz patrzy z bliska.
- **Naprawa:** w unity.py:963 ustawić `size=4096` i przegenerować .meta. ASTC zostaje.
- **Decyzja:** bezpieczne i mechaniczne.

### 6. Rośliny: zbyt duże tekstury bez mipmap, ząbkowane krawędzie; 317 tekstur bez kompresji na Androidzie
- **Dowód — jakość:**
  - Fazy roślin (128–192 px, mipmapy wyłączone) są na mapie pomniejszane ok. 2,5x.
  - Bez mipmap krawędzie i ciemny obrys są ząbkowane (`rose_onscreen.png`).
- **Dowód — pamięć:** w buildzie 317 tekstur poza atlasem nie ma kompresji na Androidzie (`compression: 0`, brak nadpisania). To ok. 43,8 MB RGBA32 w pamięci (lista w `nieskompresowane_android.json`). Z tego:
  - 260 faz roślin — 17,9 MB;
  - `Assets/ImportedEmber/golden-butterfly.png` 1536x1024 — 6,29 MB;
  - `Assets/ImportedEmber/HalinaR01.jpg` 768x1376 — 4,23 MB, ładowana cała plansza dla portretu ok. 212 px;
  - 7 warstw starego domu `house-*.png` — 6,4 MB. Stary świat jest tylko ukrywany warstwą (`MapaGra.UkryjStarySwiat`), więc te tekstury i tak są w pamięci.
- **Naprawa:**
  - nadpisanie Android ASTC (np. 6x6 lub 4x4) dla faz roślin, weak, motyla i portretów;
  - mipmapy dla roślin albo zmniejszenie źródeł do rozmiaru ekranowego;
  - wycięcie portretu Haliny do osobnej małej tekstury.
- **Decyzja:** mechaniczne, ale wymaga sprawdzenia na telefonie (ostrość, artefakty ASTC).

### 7. Znacznik „Odblokowane” i złota kropka są rysowane w kodzie i rozpikselowane; halo na tabliczce 13
- **Dowód:**
  - `Assets/Scripts/Mapa/MapaRoot.cs:511` `ZrobZnak()` tworzy proceduralną teksturę 48 px przy PPU 160.
  - `MapaRoot.cs:542` `ZrobKropke()` tworzy teksturę 48 px przy PPU 120.
  - Na tabliczce znak jest powiększony ok. 2–2,6x, więc krawędź okręgu jest schodkowa (`polana_znak_zoom.png` z `13-polana-kupiona.png`).
  - Narusza to zasadę „nie rysujemy UI w kodzie”.
  - Ten sam wycinek pokazuje jasną obwódkę (halo) wzdłuż górnej i prawej krawędzi tabliczki 13.
- **Naprawa:**
  - dodać `znak_odblokowane` i `kropka` do atlasu UI (ui.py) i użyć ich w MapaRoot;
  - halo tabliczki 13 usunąć w źródle (erozja alfy o 1–2 px w pipeline Tools/Mapa).
- **Decyzja:** mechaniczne; grafika znaku może wymagać akceptacji.

### 8. W buildzie zostały assety sprzeczne z decyzjami D02/D03
- **Dowód:**
  - Awatar dziewczynki (D02 — usunięty z gry) dalej wchodzi do buildu: `Assets/Art/Cozy/PlayerLayers/*.png` (10 warstw) i `Assets/Art/Cozy/Player-Exact-Reference.png`.
  - `Assets/Art/Cozy/VFX/HappyDrop.png` ma uśmiechniętą buzię (D03 — zakaz twarzy na kroplach). Używa go `CozyPlayerWork.drop`, ale MapaGra.cs:190 ustawia `cozyPlayerWork = null`, więc na mapie go nie widać.
  - `Heart.png` i `BasketBubble.png` (VFX) nie są używane na mapie.
- **Skutek:** dziś niewidoczne dla gracza, ale zwiększają build. Każde przywrócenie ścieżki awatara pokaże zakazane elementy.
- **Naprawa:** usunąć referencje ze starej sceny i kodu, a w D03 zamiast kropli z buzią użyć Inbox `Weather/weather-rain_2x`.
- **Decyzja:** należy do zadań T03/T04 (scena T02 jest chroniona), nie do wykonania w ramach tego audytu.

### 9. Kolor konturu ikon HUD niezgodny z D27 (#5c3d2e)
- **Dowód (`ui_outline_colors.json`, dominujący ciemny kolor konturu):**
  - ikony R04 (konewka, łopatka, nasiona, ogród, plecak, sąsiedzi, sklep, urządź, worek) mają kontur **#3d140e–#5c2311**, odchylenie do 42 na kanał, poza tolerancją #5b3a22–#6a4126;
  - paczki mają #5d3c24 (OK);
  - kronika ma #693e23 (na granicy);
  - zębatka ma dokładnie #5c3d2e, ale jest **rysowana w kodzie** (`ui.py:568 kolo_zebate`), wbrew zasadzie.
- **Skutek:** ikony dolnego doku są wyraźnie bardziej czerwono-czarne niż reszta UI i kontury roślin.
- **Naprawa:** przekolorować kontur ikon w pipeline (mapowanie ciemnych pikseli na #5c3d2e) albo zamówić poprawione ikony; zębatkę zastąpić narysowaną ikoną.
- **Decyzja:** decyzja artystyczna.

### 10. Drobniejsze niespójności
- **Nieużywane sprite'y w atlasie UI:** `ikona_album`, `ikona_worek`, `kafel_wybrany`, `przycisk_zloty_wcisniety`. Złote przyciski nie mają stanu wciśniętego, mimo że sprite istnieje.
- **Ta sama ikona dwa razy:** plecak w górnym pasku (`basketButton`) i „Spiżarnia” w doku mają tę samą ikonę `ikona_plecak` i otwierają ten sam Koszyk (MapaWyglad.cs). Gracz widzi dwa identyczne przyciski.
- **Ikony produktów:** 6 ikon `original-product-*` pokazuje całą roślinę zamiast nazwanego produktu (`products.png`). 25 ikon `products_*` jest nieużywanych — w grze nie ma funkcji przetworów.
- **Gatunki spoza katalogu:**
  - katalog bukietów ma 4 kwiaty spoza katalogu gatunków (vanilla, bonsai_ficus, eucalyptus, tree_of_life);
  - dane odblokowań mają 14 gatunków spoza katalogu (blueberry, raspberry, redcurrant, gooseberry, vanilla, lemon, passionfruit, bonsai_ficus, coffee, avocado, eucalyptus, fig, golden_apple, tree_of_life), wszystkie z `supportedGround = false`;
  - Inbox ma dla nich ikony nasion, więc jeśli mają wejść do gry, grafika istnieje.
- **Cień kontaktowy NPC:** `MapaNpc.cs:159` ma alfę 0,3, a limit to ≤ 0,28.
- **Powieki:** sprite'y powiek Basi i Haliny są identyczne pikselowo. Do potwierdzenia, czy to zamierzone współdzielenie.
- **Inbox — rzeczy wyglądające na przeznaczone do gry, a nieużyte:**
  - `ui-kronika-banner_2x` (608x186) i `ui-task-ribbon` pasują do planowanych nagłówków „wstęgi jak R01”;
  - `Weather/weather-rain_2x` pasuje do D03;
  - `seed-*` dla 23 gatunków (punkt 2) i oryginał `seed-radish` (punkt 4).

### 11. Higiena repo (poza buildem, bez wpływu na grę)
- `Assets/Scenes/W2` — 88 MB.
- `Assets/_Recovery/0.unity` — plik odzyskiwania Unity.
- `Assets/Art/Mapa/Biblioteka` — 113 PNG, 7,6 MB, źródła pipeline'u, potrzebne.
- 165 nieużywanych plików w `Assets/ImportedEmber` (poza Inbox) — 7,4 MB.
- 412 grup duplikatów (identyczne md5) — 14,2 MB nadmiaru, głównie W2 i Inbox. Zamierzone duplikaty: `rama_rabata` 13 = 15 i 14 = 16.
- **Naprawa:** przenieść W2 i _Recovery poza Assets/ (albo usunąć po decyzji). Nieużywane pliki ImportedEmber przejrzeć po zakończeniu T03/T04.
- **Decyzja:** porządki — do decyzji, niepilne.

---

## Do decyzji właściciela

1. **Dźwięki:** zatwierdzić podmianę plant/harvest/unlock na właściwe nagrania Kenney (lub inne CC0) po odsłuchu. Dziś gra jest prawie niema.
2. **Zwiędłe rośliny:** poprawka w kodzie (skala przy podmianie) czy zmiana PPU/pivot w 52 plikach `.meta`? Czy słaba roślina we wczesnej fazie ma pokazywać pełny zwiędły krzak, czy mniejszą wersję?
3. **Asortyment straganu:** czy wszystkie 30 uprawnych gatunków ma być do kupienia (wtedy wpiąć 23 paczki z Inbox i powiększyć atlas)? Czy 14 gatunków spoza katalogu (owoce krzewów, drzewa) ma wejść do gry?
4. **Kontury ikon HUD:** przekolorować ikony R04 do #5c3d2e czy przyjąć ciemniejszy kontur jako wyjątek dla doku? Zębatkę narysować jako asset.
5. **Postać na straganie:** grafika straganu pokazuje babcię w stroju Haliny, ale w innym, płaskim stylu niż Halina w grze. Dokumentacja nazywa sprzedawcę „Pan Jan”, a w grze klientką straganu jest Basia. Trzeba ustalić, kto stoi za ladą, i dopasować grafikę lub dokumentację.
6. **Duplikat plecak/Spiżarnia** w HUD: zostawić jeden przycisk czy dać Spiżarni własną ikonę i funkcję?
7. **Produkty:** ikony `original-product-*` pokazują roślinę, nie produkt. Czy zostają, czy przechodzimy na `products_*` (i czy planowana jest funkcja przetworów)?
8. **Pamięć na Androidzie:** zgoda na ASTC i mipmapy dla roślin i dużych obrazów oraz test ostrości na telefonie.
9. **Stary świat i awatar:** termin usunięcia (T03/T04) — dziś zajmują ok. 6,4 MB pamięci i trzymają w buildzie zakazane assety (dziewczynka, kropla z buzią).
