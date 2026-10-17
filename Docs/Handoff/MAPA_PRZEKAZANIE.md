# Przekazanie: mapa i ekran gracza 1:1 wg zdjęcia (stan 17.10.2026)

> Dla następnego agenta. Czytaj razem z `Tools/Mapa/README.md` i wpisem z 17.10 w `Docs/STAN_PROJEKTU.md`.

## Zlecenie właściciela (Kacper, 17.10.2026)

Ekran gracza i mapa mają wyglądać **1:1 jak zdjęcie** `ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy.png`
(oryginał `.webp` obok). Wszystko, co jest na zdjęciu (drzewa, ogródek, domy, tabliczki…), ma być
w Unity jako assety. Gdzie zdjęcie kłóci się z logiką gry, poprawić logikę. Właściciel dał pełną zgodę na zmiany.

## Gdzie jest praca

- Worktree: `C:\Users\Zdalny\Desktop\Nowy folder (4)\wt-mapa`, gałąź **`claude/mapa-wg-zdjecia`**
  (baza `codex/w2-budowa` @ `784900d`). Nic nie jest wypchnięte ani scalone.
- Commity:
  - `8c6d4b7`: zabezpieczona praca poprzedniej sesji (W2 r17). To było odtwarzanie mapy ze starych
    assetów projektu i wyglądało inaczej niż zdjęcie. **Nie rozwijać**; zostaje jako historia.
  - `2cafc2e`: nowa mapa 1:1 (opis poniżej).
- Na tym PC (użytkownik `Zdalny`) **nie ma Unity Editora ani kompilatora C#**. Wszystko sprawdzono offline.

## Co zrobiono

1. **Pipeline `Tools/Mapa`** (Python: numpy, opencv, scikit-image, scipy, Pillow, PyYAML).
   Całość odtwarza się od zera komendą `PYTHONUTF8=1 python Tools/Mapa/wszystko.py` (~2,5 min).
   Wyniki pośrednie trafiają do `Library/MapaWork/` (poza repo).
   - `obiekty.json`: ręczna adnotacja 85 konstrukcji (ramki, kontury budynków `poly`) i miejsc
     (`miejsca`, przypisanie do katalogu odblokowań r8).
   - `segmentuj.py`: podział zdjęcia na podłoże (ścieżka, woda, trawa) i obiekty. Roślinność dzieli
     się automatycznie (SLIC i klasyfikacja koloru: liściaste, iglaste, jabłoń, krzew kwitnący, trzcina).
   - `buduj.py`: powiększenie 2×, warstwa podłoża (pod obiektami gładko uzupełniona) i atlas 4096²
     z 763 sprite'ami (pivot u podstawy, 2 px zakładki).
   - `biblioteka.py`: 15 czystych drzew do ponownego użycia. `las.py`: 463 drzewa nad i pod zdjęciem.
   - `unity.py`: pliki `.meta` (GUID deterministyczne z MD5 ścieżki), `Assets/Art/Mapa/mapa_uklad.json`,
     scena YAML i wpis w Build Settings.
   - `podglad.py` / `ui_podglad.py`: złożenie jak w Unity, porównanie ze zdjęciem i kadry telefonu.
   - `sprawdz_unity.py`: kontrola YAML, fileID, hierarchii, sprite'ów w atlasie, pól skryptów i kolizji GUID.
   - `viz.py`, `finegrid.py`: pomocnicze podglądy segmentacji i siatki współrzędnych (do poprawiania adnotacji).
2. **Assety:** `Assets/Art/Mapa/` (Podloze, Obiekty, Las, Biblioteka: 109 pojedynczych sprite'ów).
   PPU 200: 1 piksel zdjęcia to 0,01 j. Środek zdjęcia leży w (0,0). Wszystkie PNG są w Git LFS.
3. **Unity:**
   - Scena `Assets/Scenes/Mapa/MapaOgrodu.unity` jest **pierwsza w Build Settings**.
     `MojOgrodekSprite` zostaje w buildzie i chronione 6 rabat / 36 kwiatów / stół Basi są bez zmian.
   - Skrypty `Assets/Scripts/Mapa` (namespace `Ember.Mapa`, Assembly-CSharp):
     - `MapaKamera`: kadry Ogród/Mapa, przesuwanie, przybliżanie, dotknięcie.
     - `MapaRoot`: UI w kodzie, odczyt stopnia z `GardenSaveRepository` (tylko odczyt) i wejście do ogrodu.
     - `MapaMiejsce`: stan miejsca i złota kropka nad tabliczką.
     - `MapaObiekt`, `MapaWoda` (odblaski) i `MapaPowrot` (przycisk „Mapa” w ogrodzie, tylko po wejściu z mapy).
   - Editor `Assets/Editor/Mapa/MapaBudowniczy.cs` dodaje menu **Tools/Ember/Mapa/** (Sprawdź assety,
     Przebuduj scenę natywnym API, Ustaw mapę jako pierwszą scenę).
   - Test `Assets/Tests/EditMode/MapaOgroduTests.cs` sprawdza typy po nazwie, przez refleksję.
4. **Logika miejsc:** tabliczki zdjęcia zgadzają się z progami katalogu, więc układu nie zmieniano.
   Przypisania: 1 → Rabaty 7–8, 4 → Rabaty 9–10, 5 → tunel foliowy i łowisko, 8 → Łąka sąsiadki,
   9 → drewniana szklarnia ze straganem, 10 → pole kwiatów i Rabaty 11–12, 12 → pasieka przy domu
   Haliny, 15 → oranżeria i Rabaty 15–16. Zagroda i drogowskazy (wieś, szlaki) mają stan „Wkrótce”.
5. **Wyniki offline:**
   - Złożenie równa się zdjęciu, maksymalna różnica 0 (`Docs/Evidence/Mapa/roznica.json`).
   - `sprawdz_unity.py`: PASS.
   - Dowody obrazowe są w `Docs/Evidence/Mapa/` (README).
6. REA (`npx rea-agents setup --client claude_code`) jest zainstalowane globalnie dla Claude Code. Nie dotyczy gry.

## Co trzeba sprawdzić w Unity (priorytet 1, nic tego jeszcze nie potwierdziło)

Zgodnie z `AGENTS.md`: Editor obsługuje Codex 1, a testy idą w batchmode na osobnej kopii.

- [ ] Projekt się kompiluje (zero błędów; spodziewane jedynie ostrzeżenia). Jeśli coś pada, najpierw
      sprawdź `MapaRoot.cs` (uGUI tworzone w kodzie) i `MapaBudowniczy.cs`.
- [ ] Import tekstur: atlas `mapa_obiekty_0.png` ma 763 nazwane sprite'y, a sprite'y w scenie nie są
      „Missing”. Jeśli YAML sceny nie wczyta się poprawnie, uruchom **Tools/Ember/Mapa/Przebuduj scenę MapaOgrodu**.
- [ ] **Tools/Ember/Mapa/Sprawdź assety mapy** zwraca PASS. EditMode `MapaOgroduTests` daje 4/4.
- [ ] Play na `MapaOgrodu` w 1080×2340 i 1080×1920:
  - kadr startowy wygląda jak `Docs/Evidence/Mapa/ekran-gracza-ui.png`;
  - przycisk „Mapa” pokazuje całość jak `mapa-telefon-ui.png`;
  - przesuwanie i przybliżanie trzyma się granic;
  - dotknięcie tabliczki otwiera panel;
  - „Wejdź do ogrodu” prowadzi do `MojOgrodekSprite`, a „Mapa” wraca.
- [ ] Brak szczelin i obwódek między sprite'ami przy oddaleniu (mipmapy, kompresja ASTC HQ). Jeśli są,
      zwiększ zakładkę w `buduj.py` (dylatacja `over`, teraz 5×5) albo wyłącz mipmapy w meta atlasu.
- [ ] Wydajność na telefonie: ~1250 SpriteRendererów, 1 atlas obiektów i 1 arkusz lasu.
      Rozważ statyczny batching lub łączenie drzew lasu, jeśli FPS spadnie.
- [ ] Istniejące testy W1/W2/T01/T02 nadal przechodzą (zmiana Build Settings: mapa ma indeks 0).

## Co dalej rozwijać (propozycje, kolejność wg wartości)

1. **Ostrzejsza grafika:** zdjęcie ma tylko 941×1672 px, więc z bliska obraz jest miękki. Najlepiej
   poprosić właściciela o wersję w wyższej rozdzielczości i podmienić `wzorzec_mapy.png`.
   Współrzędne w `obiekty.json` są w pikselach 941×1672, więc trzeba je przeskalować albo
   podmieniony plik zmniejszyć do tego rozmiaru i podnieść `SCALE` w `common.py`.
2. **Zakup miejsc:** panel pokazuje cenę, ale nie ma przycisku „Kup”. Trzeba podpiąć ekonomię
   (monety z `UnityGardenSave`, wpisy `katalog` w `MapaMiejsce`) i stan Unlocked, np. zdjęcie tabliczki
   po zakupie. Jedynym właścicielem ekonomii jest istniejący kod. Nie dublować go.
3. **Połączenie rabat:** 6 rabat na mapie to grafika. Docelowo dotknięcie rabaty w kadrze Ogród powinno
   działać jak w `NativeGarden` (sadzenie, podlewanie) albo płynnie przełączać do sceny ogrodu
   na tę rabatę. Chronione obiekty T02 zostawić nietknięte.
4. **Stany wizualne:** odblokowane rabaty 7–8 itd. mają rosnące rośliny, zamknięte miejsca są lekko
   przyciemnione lub mają kłódkę. Sprite'y wzorcowe są w `Assets/Art/Mapa/Biblioteka/`
   (np. `tabliczka_pusta`, `rabata_warzywna_*`).
5. **Życie na mapie:** kołysanie koron (shader lub animacja skali od pivotu), motyle, NPC (Halina przy
   swoim domu, nr 12). Do sortowania użyj `MapaObiekt.Kolejnosc` (rząd zdjęcia), bo obiekty mapy
   mają sortingOrder równy wierszowi podstawy.
6. **Jakość segmentacji:** kilka drobnych plam roślinności jest dzielonych nienaturalnie, a część płotów
   ma ułamane fragmenty (widać w `viz.py`). Wizualnie to bez znaczenia, bo złożenie jest dokładne,
   ale przy przesuwaniu lub usuwaniu pojedynczych drzew warto dopracować adnotacje w `obiekty.json`
   (pole `poly`) i przebudować.

## Ważne zasady przy zmianach

- Nie edytuj ręcznie sceny, `.meta` ani atlasu. Zmieniaj `obiekty.json` lub skrypty i uruchamiaj `wszystko.py`.
  Wyjątek: zmiany w samym Unity, a wtedy `unity.py` je nadpisze, więc trzeba to uzgodnić.
- Po każdej przebudowie złożenie musi mieć różnicę max 0 (`podglad.py`), a `sprawdz_unity.py` musi dać PASS.
- Po każdym kroku aktualizuj `Docs/STAN_PROJEKTU.md` (wymóg `AGENTS.md`). Merge tylko przez PR z zielonym CI.
