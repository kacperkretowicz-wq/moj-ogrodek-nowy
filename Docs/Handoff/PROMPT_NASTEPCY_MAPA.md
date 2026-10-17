Kontynuujesz pracę nad mapą i ekranem gracza w grze „Mój Ogródek” (Unity 6000.6.5f1, Built-in RP).
Worktree: `wt-mapa`, gałąź `claude/mapa-wg-zdjecia`. Zacznij od przeczytania `AGENTS.md`, `Docs/Handoff/MAPA_PRZEKAZANIE.md`
i `Tools/Mapa/README.md`, a potem otwórz obrazy `ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy.png`
i `Docs/Evidence/Mapa/porownanie.png`.

CEL: gra ma wyglądać jak zdjęcie właściciela i naprawdę działać na telefonie. Mapa ma żyć: elementy
mają się ruszać, a miejsca dać się kupić i odwiedzić. Nie robimy samego obrazka. Pracuj samodzielnie,
małymi krokami, aż do działającego efektu. Właściciel ma ocenić wynik w Play, a nie czytać plan.

KOLEJNOŚĆ:

1. Uruchomienie w Unity (najpierw to, nic nie było jeszcze otwierane w Edytorze).
   - Skompiluj projekt w batchmode (`Tools/UnityBatch`, zasady w `AGENTS.md`: nie przejmuj żywego Edytora).
   - Napraw błędy C# w `Assets/Scripts/Mapa` i `Assets/Editor/Mapa`.
   - Uruchom `Tools/Ember/Mapa/Sprawdź assety mapy` oraz EditMode `MapaOgroduTests`.
   - Zrób render kadrów Ogród i Mapa w 1080×2340 i 1080×1920.
   - Porównaj je z `Docs/Evidence/Mapa/ekran-gracza-ui.png` i `mapa-telefon-ui.png`, zapisz `compare-*.png`.
   - Szukaj: brakujących sprite'ów, szczelin i obwódek między obiektami przy oddaleniu, złej kolejności rysowania.
   - Gdy na tym PC nie ma Unity, powiedz to wprost. Przygotuj wtedy wszystko pod odbiór i nie udawaj wyników.

2. Animacje (assety mapy mają żyć).
   - Kołysanie drzew i krzewów: istnieje shader `Assets/Shaders/PaintedPlant.shader`, ale przypina wiatr
     do `texcoord.y`, a to w atlasie NIE działa. Zrób wariant liczony z pozycji wierzchołka względem
     pivota (object space).
   - Stosuj mały wiatr (krawędzie obiektów zachodzą tylko 2 px; pod spodem jest wypełnione podłoże).
     Faza ma zależeć od pozycji obiektu. Ustaw materiał kategoriom drzewo_*, jablon, krzew_kwitnacy, trzcina.
   - Woda: ruch strumienia/stawu (przesuw UV lub falowanie maską wody z `Library/MapaWork/podloze.npz`)
     plus istniejące odblaski `MapaWoda`.
   - Drobne życie:
     - unoszący się dym z komina domu gracza i domu Haliny;
     - kołysząca się łódka przy pomoście;
     - pszczoły przy ulach (nr 12) i motyle nad polem kwiatów (nr 10) — sprawdź `GardenButterfly`;
     - ptaki lub liście przelatujące nad lasem;
     - kury w zagrodzie po odblokowaniu.
   - Tabliczki: lekkie „bujnięcie” po dotknięciu. Złota kropka pulsuje już teraz.
   - Wszystko lekko, z pulą obiektów, bez spadku FPS na telefonie (~1250 SpriteRendererów).

3. Działanie miejsc.
   - Panel miejsca dostaje przycisk „Kup” wg katalogu r8 (`Tools/SceneLoop/W2/Source/r8/katalog-odblokowan-r8.json`).
   - Monety i zapis bierz z istniejącego kodu (`NativeGarden`, `GardenSaveRepository`, `GardenExpansion`).
     Jeden właściciel ekonomii — nie twórz drugiej.
   - Po zakupie: animacja odblokowania, tabliczka znika albo dostaje „odblokowane”, a miejsce zmienia wygląd.
     Zamknięte miejsca mogą być lekko przygaszone; użyj sprite'ów z `Assets/Art/Mapa/Biblioteka`.
   - Kadr Ogród: dotknięcie rabaty prowadzi do sadzenia i podlewania (połącz z `MojOgrodekSprite`/`NativeGarden`
     albo przenieś interakcję). Chronione 6 rabat, 36 kwiatów i stół Basi zostają nietknięte (T02).
   - Halina chodzi przy swoim domu (12), NPC autonomiczni. Gracz nie ma awatara.

4. Jakość.
   - Jeśli właściciel da zdjęcie w większej rozdzielczości, podmień wzorzec i przebuduj przez `Tools/Mapa/wszystko.py`.
   - Popraw dziwnie pocięte drzewa i płoty w `Tools/Mapa/obiekty.json` (pole `poly`).

ZASADY:
- Scenę, `.meta` i atlas zmieniaj przez skrypty `Tools/Mapa` (`wszystko.py`), nie ręcznie.
  Po przebudowie złożenie musi równać się zdjęciu (`roznica.json`: max 0), a `sprawdz_unity.py` musi dać PASS.
- Rośliny nie mają twarzy. Kontur `#5c3d2e`. Bez URP, bez płatnych pakietów i kredytów.
- Mała zmiana, commit na gałęzi, `Docs/STAN_PROJEKTU.md` i `MAPA_PRZEKAZANIE.md` aktualne po każdym kroku.
  Bez pushu na main; PR dopiero z zielonym CI.
- Rozróżniaj „sprawdzone w Unity” od „sprawdzone offline”.
- Na koniec każdej rundy: render przed/po, lista co działa, co nie działa i co dalej.
