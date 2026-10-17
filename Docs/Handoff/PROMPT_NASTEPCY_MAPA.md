Kontynuujesz pracę nad grą „Mój Ogródek” (Unity 6000.6.5f1, Built-in RP, gra mobilna 2D sterowana dotykiem, gracz nie ma awatara).
Worktree: `C:\Users\Zdalny\Desktop\Nowy folder (4)\wt-mapa`, gałąź `claude/mapa-wg-zdjecia`.

NAJPIERW PRZECZYTAJ: `AGENTS.md`, `UNITY_RULES.md`, `Docs/Handoff/MAPA_PRZEKAZANIE.md`, `Tools/Mapa/README.md`,
początek `Docs/STAN_PROJEKTU.md`. OTWÓRZ obrazy: `ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy.png` (wzorzec
właściciela), `Docs/Evidence/Mapa/porownanie.png` i `Docs/Evidence/Mapa/ekran-gracza-ui.png`.

SYTUACJA: poprzednia sesja wycięła ze zdjęcia właściciela całą mapę jako assety Unity: scena `Assets/Scenes/Mapa/MapaOgrodu.unity`,
763 osobne obiekty, las i kamera Ogród/Mapa. Wygląd zgadza się ze zdjęciem 1:1, ale to na razie „żywy obrazek”. Rabaty, drzewa
i budynki są statycznymi wycinkami. Wcześniej w scenie `Assets/Scenes/MojOgrodekSprite.unity` (`NativeGarden.cs`) działała pełna
logika ogrodu. Zmieniliśmy mapę i wygląd, więc teraz CAŁA ta logika ma działać na nowej mapie i w nowym wyglądzie.
Unity nie było jeszcze uruchamiane na tych plikach.

CEL: gra wygląda jak zdjęcie i naprawdę działa na telefonie. Wszystko reaguje na działania gracza i na upływ czasu.
Pracuj samodzielnie, małymi krokami, aż do działającego efektu, który właściciel zobaczy w Play.

1. URUCHOM I NAPRAW W UNITY (najpierw)
   - Kompiluj i testuj w batchmode (`Tools/UnityBatch`; zgodnie z `AGENTS.md` nie przejmuj żywego Edytora).
   - Napraw błędy w `Assets/Scripts/Mapa` i `Assets/Editor/Mapa`.
   - Uruchom `Tools/Ember/Mapa/Sprawdź assety mapy` i EditMode `MapaOgroduTests`.
   - Zrób render kadrów Ogród i Mapa w 1080×2340 i 1080×1920 i porównaj ze zdjęciem (`compare-*.png`).
   - Szukaj brakujących sprite'ów, szczelin, złej kolejności rysowania.
   - Jeśli na tym PC nie ma Unity, powiedz to wprost i nie udawaj wyników.

2. GRZĄDKI = PRAWDZIWE RABATY Z LOGIKĄ GRY (najważniejsze)
   - 6 rabat w kadrze Ogród (`rabata-1..6`) i rabaty odblokowywane (`rabata-7..10`, `rabata-10a/b`, `rabata-15/16`) to dziś obrazki.
     Zamień je na działające rabaty jak w `NativeGarden`.
   - Ramę grządki i układ zostaw jak na zdjęciu.
   - Ziemię i rośliny weź z istniejących assetów gry:
     - `GardenSpeciesCatalog` (52 gatunki, każdy ma `phases[0..3]` — fazy wzrostu);
     - sprite'y ziemi `drySoil` / `normalSoil` / `wetSoil`.
   - Ta sama logika co w `NativeGarden.UpdateBed`:
     - faza wzrostu z `growth` (0 / 0,25 / 0,62 / 1);
     - kolor ziemi z wilgotności (sucha < `moistureMin`, mokra > 85);
     - przelanie (> `moistureMax`) zmienia akcję na „Odsącz”.
   - Rośliny mają pasować skalą i kolorem do grafiki zdjęcia. Jeśli oryginalne sprite'y odstają stylem, dopasuj je
     (skala, kontur `#5c3d2e`, cień kontaktowy), bez podmieniania zaakceptowanych oryginałów.
   - Rośliny nie mają twarzy.
   - Akcje dotykiem na rabacie:
     - posadź (nasiona z koszyka / sklep);
     - podlej (konewka z animacją, krople, efekt kontaktu);
     - odsącz po przelaniu;
     - zbierz (lot plonu i monet, licznik).
     Korzystaj z istniejących systemów: `GardenCultivationClock`, `GardenCultivationRules`, `GardenCropInventory`,
     `GardenCareEffects`, `GardenActionReactions`, `GardenWaterSplash`, `GardenProgressionRules`, `GardenSaveRepository`.
   - Jeden właściciel ekonomii i zapisu — nie twórz drugiego systemu.
   - Upływ czasu: rośliny rosną i wysychają także offline (zegar uprawy, do 72 h).
   - Po podlaniu ziemia ciemnieje, a z czasem jasnieje. Sucha roślina wygląda na sucha (lekko przygaszona albo pochylona).
   - Chronione (T02): 6 rabat, 36 kwiatów i stół Basi w scenie ogrodu.
     - Nie psuj ich i nie zmieniaj ich danych ani zapisu gracza.
     - Gdy przenosisz logikę na mapę, zachowaj stan gracza, gatunki i pozycje.
     - Zdecyduj i opisz, czy mapa przejmuje rolę sceny ogrodu, czy kadr Ogród przełącza do `MojOgrodekSprite`
       w tym samym wyglądzie. Właściciel chce jednego spójnego ekranu, który wygląda jak zdjęcie.

3. WSZYSTKO REAGUJE (feedback i animacje)
   - Każdy dotyk daje odpowiedź: lekkie „bujnięcie” i skalę obiektu, dźwięk (`GardenAudioFeedback`), panel albo dymek.
   - Drzewa i krzewy kołyszą się na wietrze. Shader `Assets/Shaders/PaintedPlant.shader` przypina wiatr do `texcoord.y`,
     a to w atlasie NIE działa, więc zrób wariant liczony od pivota w object space. Wiatr ma być mały
     (sąsiednie wycinki zachodzą tylko na 2 px). Faza zależy od pozycji obiektu.
   - Dotknięte drzewo potrząsa się, a z jabłoni może spaść jabłko jako mały bonus. Bez psucia ekonomii; zachowaj umiar.
   - Woda: płynący strumień (maska wody z `Tools/Mapa`, `Library/MapaWork/podloze.npz`), odblaski `MapaWoda`, kołysząca się łódka.
   - Życie:
     - dym z kominów;
     - pszczoły przy ulach (12);
     - motyle nad polem kwiatów (10) i rabatami — `GardenButterfly`;
     - ptaki nad lasem;
     - deszcz z istniejącego systemu pogody;
     - kury w zagrodzie po odblokowaniu.
   - NPC: Halina (sąsiadka i mentorka) przy swoim domu (12) i przy furtce, Basia i Zdzisław z istniejących animacji.
     NPC są autonomiczni.
   - Do sortowania ruchomych obiektów używaj `MapaObiekt.Kolejnosc`, bo sortingOrder obiektu mapy to wiersz jego podstawy.

4. MIEJSCA DO ODBLOKOWANIA
   - Panel miejsca ma przycisk „Kup” wg katalogu r8 (`Tools/SceneLoop/W2/Source/r8/katalog-odblokowan-r8.json`,
     liczby na tabliczkach = stopnie). Monety bierz z istniejącego stanu gry.
   - Po zakupie:
     - animacja odblokowania;
     - tabliczka znika albo dostaje „odblokowane”;
     - nowe rabaty działają jak w punkcie 2.
   - Miejsca zamknięte są lekko przygaszone, a dostępne mają złotą kropkę (już jest).
   - Zagroda i szlaki: „Wkrótce”.

5. JAKOŚĆ I WYDAJNOŚĆ
   - Telefon ma utrzymać płynne 60 FPS (ok. 1250 SpriteRendererów).
   - Pule efektów, batching i bez alokacji w `Update`.
   - Jeśli właściciel prześle zdjęcie w większej rozdzielczości, przebuduj mapę przez `Tools/Mapa/wszystko.py`.
   - Popraw dziwnie pocięte drzewa i płoty w `Tools/Mapa/obiekty.json` (pole `poly`).

ZASADY
- Scenę, `.meta` i atlas mapy zmieniaj skryptami `Tools/Mapa` (`wszystko.py`), nie ręcznie.
  Jeśli dodajesz logikę w scenie, dopisz ją do generatora `unity.py` lub `MapaBudowniczy`, żeby przebudowa jej nie skasowała.
- Po przebudowie: złożenie = zdjęcie (`Docs/Evidence/Mapa/roznica.json`, max 0), a `sprawdz_unity.py` daje PASS.
- Built-in RP, bez URP, bez płatnych pakietów i kredytów. Rośliny bez twarzy, kontur `#5c3d2e`.
- Małe kroki, commit na gałęzi, po każdym kroku aktualne `Docs/STAN_PROJEKTU.md` i `Docs/Handoff/MAPA_PRZEKAZANIE.md`.
  Bez pushu na main; PR dopiero z zielonym CI.
- Zawsze rozróżniaj „sprawdzone w Unity” od „sprawdzone offline”.
- Na koniec każdej rundy podaj: render przed/po, listę co działa, co nie działa i co dalej.
