# W2 r17 — mapa wg zdjęcia właściciela (17.10.2026)

Zlecenie Kacpra (17.10): „dopracuj grafikę i assety gry, żeby gra wyglądała jak to zdjęcie,
biorąc pod uwagę to, co już mamy; popraw to, co na zdjęciu nie jest logiczne”.
Wzorzec: mapa z polanami w lesie, strumieniem, mostem, krętymi ścieżkami i numerowanymi
tabliczkami poziomów.

## Co powstało

- **Układ** (`design.py`): rdzeń W1 (20×20, dom, 6 rabat, 36 kwiatów, stół Basi) bez zmian w środku;
  wokół gęsty las z polanami, strumień po prawej z mostem (droga do wsi), staw z przystanią,
  kręte ścieżki od czterech bram. Kierunki jak na zatwierdzonej makiecie v3.
- **Miejsca z katalogu odblokowań** (poziom na tabliczce = `stopien` z katalogu):
  plac targowy 1, pary rabat 1 i 4 (w rdzeniu), tunel foliowy 5 (w rdzeniu), Łowisko 5,
  Łąka sąsiadki 8, Bukiety 10, Pasieka 12, Pole przy strumieniu 13, Sad 15, Herbaciarnia 16,
  Zagajnik 19, Leśna Polana 20, Przystań 24, Stary Młyn 30 i Wzgórze 35 (za krawędzią, drogowskaz),
  Oranżeria i Motylarnia 45, zagroda zwierząt „Wkrótce” (T31).
- **Poprawki logiki względem zdjęcia**:
  - szklarnie 5/9/15 to w katalogu kolejne ulepszenia **jednego** budynku (GH) — tunel stoi w rdzeniu,
    a oranżeria wiktoriańska to osobne miejsce z katalogu (45);
  - plac targowy przy drodze ze wsi (za mostem), z dala od domu (decyzje 16.10), a nie w lesie;
  - Pasieka i Herbaciarnia stoją na Łące sąsiadki (wymagają parceli 2), obok domu Haliny (sąsiadka);
    Oranżeria w Zagajniku (wymaga parceli 4); Przystań i Łowisko przy Polu nad strumieniem (parcela 3);
  - zagroda zwierząt poza rdzeniem, jako „Wkrótce” (zwierzęta dopiero w T31);
  - kolejne pary rabat w rdzeniu pokazane tabliczkami 1 i 4 (pary 7–8 i 9–10).
- **Assety**: wyłącznie istniejące oryginały projektu (drzewa, krzewy, kwiaty, budynki, stragany,
  szklarnie, zagrody, płoty, tabliczka, drogowskaz). Różne skale = bajtowe kopie
  (`Assets/Scenes/W2/Generated/r17-*.png`), bo rejestr nie pozwala na ten sam sprite w dwóch wpisach;
  kopie mają mipmapy (w widoku całej mapy drzewa są zmniejszane kilkukrotnie).
  Nowe są tylko powierzchnie: łąka (tekstury `grass-a/b`), runo leśne, strumień i staw z brzegami,
  ścieżki (tekstura `gravel`), bruk placu, bruzdy pola, most, pomosty i łódki — dorysowane kodem
  w stylu assetów (kontur `#5c3d2e`), wypalone w `ground-r17.png` i `roads-r17.png`.

## Uruchomienie

```bash
PYTHONUTF8=1 python Tools/SceneLoop/W2/r17/build17.py KATALOG_PODGLADU   # dane + powierzchnie + cienie + podgląd PIL
PYTHONUTF8=1 python Tools/SceneLoop/W2/r17/verify17.py                     # kontrola jak w generatorze Unity
PYTHONUTF8=1 python Tools/SceneLogicLint/scene_logic_lint.py --plan Tools/SceneLoop/W2/Composition/w2.plan.json \
    --rejestr Tools/SceneLoop/W2/Composition/w2.registry.json --etap 0
```

Wejście r16 (do powtarzalnej przebudowy) leży w `Composition/r16-zrodlo/`. Wynik:
`Composition/w2.plan.json`, `w2.registry.json`, `build.json`, `level-numbers.json`.
Scena Unity: menu **Tools/Ember/W2/Build separate scene and prefab** (albo `review-w2.sh`).

## Zgodność z Unity (bez uruchamiania Unity)

- `access17.py` — port geometrii `PlanCore`/`PlanLogicValidator` (węzły T i skrzyżowania, wstęgi,
  podstawy z rejestru, progi 0,08/0,18/0,30 u): usuwa ozdoby kolidujące ze ścieżką/podstawą,
  dobudowuje odnogi do budynków, ustawia podejścia na końcach ścieżek. Wynik: **0 FAIL** L3/L4/L8.
- `scene_logic_lint` (reguły zgodne z C#): zostają tylko stare reguły straganu W1 „przy domu”;
  dla r17 C# używa nowej gałęzi `VillageMarket` (plac ≥ 2 D od domu, klient na ścieżce, przy drodze do wsi).
- `verify17.py` — odwzorowuje `AssetRegistry.Parse` i `W2FarmGenerator.Build`: **0 błędów**
  (unikalne sprite'y, GUID z `.meta`, cień dla każdego wpisu, pliki numerów tabliczek, hashe).
- C#: `W2R17Contract` (kontrakt danych i walidator sceny r17), gałęzie r17 w `W2PlanContract`,
  `W2LayoutValidator`, `W2FarmGenerator` (bez wypełnionych rombów działek i proceduralnego płotu —
  płot rdzenia z przęseł; numery tabliczek z `poziom_tabliczki`), `W2ReviewRunner`
  (pokrycie trawy tylko raportowane; liczba numerów z planu). Testy: `W2R17Tests`;
  `W2FarmGeneratorTests` (r16) oznaczone `[Ignore]`.

**Unity nie było uruchamiane** (PC z Unity wyłączony). Kod C# nie był kompilowany; scena
`W2Farma.unity`/prefab są jeszcze ze stanu r16 i zostaną przebudowane przy pierwszym uruchomieniu
generatora. Obrazy w `Docs/Evidence/W2-r17/` to podgląd PIL z tych samych danych i sprite'ów,
nie render Unity.
