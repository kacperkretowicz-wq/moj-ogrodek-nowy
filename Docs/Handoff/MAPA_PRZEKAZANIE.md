# Przekazanie: mapa wg zdjęcia jako ekran gry (stan 17.10.2026, wieczór)

> Dla następnego agenta. Czytaj razem z `Tools/Mapa/README.md` i wpisami z 17.10 w `Docs/STAN_PROJEKTU.md`.
> **Zapis sesji, plan, lista „do zrobienia” i wytyczne pracy z Unity (CLI, batchmode, MCP): `Docs/Handoff/MAPA_SESJA_2026-10-17.md`.**

## Zlecenie właściciela (Kacper, 17.10.2026)

1. Ekran gracza i mapa wyglądają **1:1 jak zdjęcie** `ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy.png`;
   wszystko ze zdjęcia jest assetem Unity (zrobione w rundzie 1, commit `2cafc2e`).
2. Ta sama gra co wcześniej (NativeGarden) działa **na nowej mapie**: rabaty, rośliny, czas, ekonomia, zapis;
   wszystko reaguje na dotyk i upływ czasu, z animacjami silnika. Telefon, 60 FPS.

## Gdzie jest praca

- Worktree `C:\Users\Zdalny\Desktop\Nowy folder (4)\wt-mapa`, gałąź **`claude/mapa-wg-zdjecia`** (baza `codex/w2-budowa`).
  Nic nie jest wypchnięte ani scalone.
- **Unity jest na tym PC:** `C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Unity.exe` (projekt zapisany w 6000.6.5f1,
  otwiera się bez zmian; `ProjectSettings/ProjectVersion.txt` przywracaj przed commitem). Licencja działa.
  Pracuj w batchmode na worktree; żywego Edytora właściciela nie ruszaj (AGENTS.md). Pierwszy import trwał ~35 min
  (8 GB RAM, 4 rdzenie), kolejne uruchomienia 2–4 min.

```bash
U="/c/Program Files/Unity/Hub/Editor/6000.6.6f1/Editor/Unity.exe"; P="C:\\Users\\Zdalny\\Desktop\\Nowy folder (4)\\wt-mapa"
"$U" -batchmode -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\em.log" -runTests -testPlatform EditMode -testFilter "MapaOgroduTests;T02ProtectedGardenTests" -testResults "$P\\Logs\\UnityBatch\\em.xml"
"$U" -batchmode -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\pm.log" -runTests -testPlatform PlayMode -testFilter MapaGraTests -testResults "$P\\Logs\\UnityBatch\\pm.xml"
"$U" -batchmode -quit -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\r.log" -executeMethod Ember.Mapa.Edytor.MapaNarzedzia.Wszystko -outDir Docs/Evidence/Mapa/unity
```

`Tools/UnityBatch/run-unity.sh` jest napisany pod Linux (flock, /proc) — na Windows wołaj Unity.exe bezpośrednio jak wyżej.
Unity przy imporcie normalizuje część `.meta` (Biblioteka, Las, Podłoże, `Assets/Scenes/W2/Generated`) i usuwa
`Assets/Resources/GDKEditionAutoGen` — tych zmian nie commituj (`git checkout --` przed commitem).

## Architektura (decyzja: mapa przejmuje rolę sceny ogrodu)

- `MapaOgrodu` jest pierwszą sceną. `MapaGra` (na korzeniu mapy) wczytuje `MojOgrodekSprite` **addytywnie**:
  NativeGarden zostaje jedynym właścicielem logiki, ekonomii, zapisu i HUD. Stary świat ogrodu idzie na warstwę 31
  (kamera mapy jej nie rysuje), jego kolizje są wyłączone, stara kamera wyłączona, HUD przełączony na nakładkę ekranu.
  Plik sceny ogrodu się nie zmienia (T02: 6 rabat, 36 kwiatów, stół Basi — testy PASS).
- `NativeGarden.beds[i]` są przepinane na rabaty mapy (`MapaRabata`: root = środek wnętrza, soil = ziemia mapy,
  flowers = 6 roślin mapy). Rozbudowa (`GardenExpansion.Expand`) klonuje rabatę-wzór starego świata, dlatego
  `MapaGra.Kup` na czas zakupu przywraca stare rabaty, a potem przepina wszystko z powrotem.
- Indeksy rabat (= zapis gracza): 0–5 ogród (rabata-1…6), 6–7 tabliczka 1, 8–9 tabliczka 4, 10–11 tabliczka 10
  (rabata-10a/b), **12–13 leśna polana pod zdjęciem** (rabata-13/14, tabliczka 13, miejsce `m13`), 14–15 tabliczka 15.
  Mapowanie: `Tools/Mapa/rabaty.py` (`KOLEJNOSC`); polana: `Tools/Mapa/polana.py` i pole `polana` w `obiekty.json`.
- Wspólne skrypty dostały tylko pola `skala` (domyślnie 1 → stara scena działa identycznie): GardenCareEffects,
  GardenWaterSplash, GardenActionReactions, GardenButterfly; `GardenAudioFeedback.Touch()`; `UnityGardenSave.mapUnlocks`.

### Skrypty mapy (`Assets/Scripts/Mapa`, namespace `Ember.Mapa`)

| Plik | Rola |
|---|---|
| `MapaGra` | most do NativeGarden, przepinanie rabat, dymek akcji, zakupy (`Kup`, `Kupione`), sprite'y suszy |
| `MapaRabata` | rama/ziemia/rośliny rabaty, kolor ziemi z wilgotności, susza, bujnięcie, obrys wyboru |
| `MapaRoot` | UI mapy (przełącznik Mapa/Ogród, panel miejsca z „Kup”), stan miejsc, dotyk → panel |
| `MapaMiejsce` | miejsce + oferty katalogu r8, stan (Zablokowane/DoKupienia/Odblokowane/Wkrótce), kropka, znak „odblokowane” |
| `MapaDotyk` | dotyk drzew (potrząśnięcie, jabłko), postaci, królika; bujnięcie obiektów |
| `MapaWiatr` + `Assets/Shaders/MapaWiatr.shader` | wiatr od pivota, jasność (przygaszenie), pogoda |
| `MapaZycie` | dym, pszczoły, motyle nad polem, ptaki, łódka, deszcz, królik, iskry odblokowania |
| `MapaNpc` | Halina, Basia, Zdzisław: kopie oryginalnych postaci, trasy po ścieżkach, chód proceduralny |
| `Assets/Shaders/MapaStrumien.shader` | płynąca woda (maska i nurt `Assets/Art/Mapa/Zycie/strumien.png`) |
| `MapaScenariusz` (tylko Edytor/development) + `Assets/Tests/PlayMode/MapaGraTests.cs` | scenariusz gracza i kadry dowodowe |
| `Assets/Editor/Mapa/MapaNarzedzia.cs` | batchmode: sprawdzenie assetów, zrzut parametrów ogrodu, rendery kadrów |
| `Assets/Editor/Mapa/MapaBudowniczy.cs` | „Sprawdź assety mapy” (też obiekty polany) i „Przebuduj scenę (Tools/Mapa)” = uruchomienie pipeline'u Pythona |

Wiatr: batching sprite'ów przelicza wierzchołki do świata, więc „object space” nie przeżywa łączenia. Shader dostaje
Y podstawy obiektu (R,G = 16 bit), jasność (B) i fazę (A, 0 = nie kołysze) w kolorze wierzchołka (`MapaWiatr.Koduj`).
Wszystkie wycinki mają jeden materiał — paczki rysowania jak przed zmianą. Kolor obiektów mapy zmieniaj tylko
przez `MapaWiatr.UstawJasnosc`.

## Grafika od 17.10 (noc, 3)

- Źródło pikseli: `ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy_ai_x4.png` (AI 4×), skala assetów 3× (PPU 300).
- `Tools/Mapa/wyciecia.py`: trawa/droga z wycinków roślin i płotów → podłoże. `zycie.py`: trasy postaci omijają zasłony.
- Ton: `_MapaOdbarwienie` (shadery `Mapa Wiatr`, `Mapa Ton`, `Mapa Strumien`), suwak `MapaWiatr.odbarwienie`.
- Telefony: tekstury mapy ASTC 4×4; atlas 2 strony według wiersza rysowania (paczki sprite'ów jak przy 1 stronie).

## Pipeline (Tools/Mapa) — nowe kroki

`wszystko.py`: segmentuj → buduj → biblioteka → las → **rabaty** → **zycie** → unity → podgląd → sprawdz_unity.
- `rabaty.py`: wnętrza rabat (wykrycie + ręczne `wnetrze` w `obiekty.json` dla 10a/10b), ramy bez wnętrza
  (`Assets/Art/Mapa/Rabaty`), afiniczne dopasowanie ziemi, miejsca roślin → `WORK/rabaty.json`, podgląd `rabaty-wnetrza.png`.
- `zycie.py`: kominy (`kominy` w `obiekty.json`), trasy NPC (`npc` w `obiekty.json`, A* po masce ścieżek),
  jabłko wycięte ze zdjęcia, maska i nurt wody → `WORK/zycie.json`, `Assets/Art/Mapa/Zycie`, podgląd `trasy-npc.png`.
- `unity.py`: dokłada komponenty gry (MapaGra, MapaWiatr, MapaDotyk, MapaZycie, NPC, rabaty z dziećmi, strumień),
  materiały `Assets/Art/Mapa/MapaWiatr.mat`, `MapaStrumien.mat`, oferty miejsc z katalogu r8, sprite'y `-weak`.
  **Scenę zmieniaj wyłącznie przez `unity.py`.** Menu Edytora „Przebuduj scenę MapaOgrodu (Tools/Mapa)” uruchamia
  ten sam pipeline (`unity.py`, bez `Library/MapaWork` — `wszystko.py`); dawna odbudowa natywnym API usunięta.
- `polana.py` (moduł): leśna polana z Rabatami 13–14 i tabliczką „13” pod zdjęciem — runo i brak drzew w `las.py`,
  wnętrza w `rabaty.py`, obiekty/miejsce `m13`/tekstura tabliczki w `unity.py`, podgląd w `podglad.py telefon`.

## Wyniki (stan tego commitu)

- Unity (batchmode, 17.10 noc): kompilacja 0 błędów; Sprawdź assety PASS (766 obiektów: 763 ze zdjęcia + 3 polany,
  14 miejsc); EditMode 11/11; PlayMode `MapaGraTests` PASS — 35 kontroli (`Docs/Evidence/Mapa/play/wynik.txt`, kadry 01–13).
- Offline: `sprawdz_unity.py` PASS; złożenie zdjęcia bez zmian (`roznica.json` max 0 — atlas i pozycje nietknięte).

## Co dalej (kolejność wg wartości)

1. **Telefon:** zmierzone 17.10 — HUAWEI P30 Pro 60 FPS stałe (720p przez Huawei APS); build: `MapaBuildAndroid`,
   pomiar: `MapaPomiarFps`, instrukcja w `MAPA_SESJA_2026-10-17.md`. Otwarte: pełna rozdzielczość, słabszy telefon, zapas CPU.
2. **Materiały katalogu** (deski, kamienie, sznurki): na mapie tylko `parcela-2` i `pasieka`; gra nie ma ich źródła —
   decyzja właściciela przed kodem.
3. Poprawki `obiekty.json` (pole `poly`) dla dziwnie pociętych drzew/płotów; większa rozdzielczość zdjęcia, gdy właściciel ją prześle.

Zrobione 17.10 (noc): Rabaty 13–14 na leśnej polanie (`polana.py`), górny pas lasu (render w Unity PASS),
`MapaBudowniczy` → przebudowa przez pipeline.
