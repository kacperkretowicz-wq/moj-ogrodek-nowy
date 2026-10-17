# Zapis sesji i wytyczne dla następcy — mapa wg zdjęcia jako ekran gry (17.10.2026)

> Dla następnego agenta (Claude/Codex) i dla właściciela. Czytaj razem z `Docs/Handoff/MAPA_PRZEKAZANIE.md`
> (architektura, pliki) i najnowszym wpisem w `Docs/STAN_PROJEKTU.md`. Gałąź `claude/mapa-wg-zdjecia`,
> worktree `C:\Users\Zdalny\Desktop\Nowy folder (4)\wt-mapa`. Nic nie jest wypchnięte ani scalone.

## 1. Co zlecił właściciel (Kacper)

Gra ma wyglądać jak zdjęcie `ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy.png` i naprawdę działać na telefonie:
cała logika ogrodu z `MojOgrodekSprite` (NativeGarden) na nowej mapie, wszystko reaguje na dotyk i upływ czasu,
z animacjami silnika. Pięć bloków zadania:

1. uruchomić i naprawić w Unity (batchmode), testy, rendery 1080×2340 i 1080×1920 z porównaniem do zdjęcia;
2. rabaty zdjęcia = prawdziwe rabaty z logiką NativeGarden (sadzenie, podlewanie, odsączanie, zbiór, czas offline);
3. reakcje i animacje: bujnięcie, dźwięk, dymki, wiatr od pivota, potrząsanie drzew, jabłko, woda, łódka, dym,
   pszczoły, motyle, ptaki, deszcz, NPC (Halina, Basia, Zdzisław);
4. zakup miejsc wg katalogu r8 (przycisk „Kup”, animacja, tabliczka „odblokowane”);
5. jakość i wydajność (60 FPS na telefonie, pule, batching, bez alokacji w Update).

Zasady: scenę i `.meta` zmieniać skryptami `Tools/Mapa`, nie ręcznie; złożenie = zdjęcie (max 0);
Built-in RP; rośliny bez twarzy, kontur #5c3d2e; chronione T02 (6 rabat, 36 kwiatów, stół Basi);
jeden właściciel ekonomii i zapisu; małe kroki, commit na gałęzi, docs po każdym kroku; zawsze odróżniać
„sprawdzone w Unity” od „sprawdzone offline”.

## 2. Plan, który przyjąłem

1. Najpierw prawda o środowisku: czy jest Unity, czy projekt się kompiluje, czy scena mapy się otwiera.
2. Decyzja architektoniczna przed kodem: **jak mieć jedną grę na jednym ekranie bez drugiego systemu ekonomii**.
   Wybór: mapa przejmuje rolę sceny ogrodu, a `MojOgrodekSprite` jest wczytywana addytywnie jako „silnik”
   (NativeGarden + HUD), jej stary świat jest ukryty, a rabaty NativeGarden przepięte na rabaty mapy.
   Alternatywy odrzucone: (a) przepisanie logiki na mapę — drugi właściciel ekonomii i zapisu;
   (b) przemalowanie sceny ogrodu — narusza chronione T02 i wygląd zdjęcia.
3. Geometria rabat z pipeline'u (ramy bez wnętrza, ziemia gry dopasowana do ramy zdjęcia), potem C#.
4. Test PlayMode jako scenariusz gracza z kadrami dowodowymi — każda funkcja potwierdzona w Unity, nie „na oko”.
5. Życie mapy, NPC, zakupy, wydajność, polerka; docs i commit po każdym kroku.

## 3. Co zrobiłem (chronologicznie)

### Środowisko
- Unity **jest** na tym PC (wbrew notatce z rundy 1): Hub + Edytor 6000.6.6f1, licencja aktywna. Projekt zapisany
  w 6000.6.5f1 otwiera się bez problemów. Pierwszy import worktree trwał ~35 min (8 GB RAM, 4 rdzenie, pakiety
  `com.unity.ai.assistant` i GDK kompilują długo). Kolejne uruchomienia: 2–5 min.
- Właściciel miał otwarty osobny Edytor (projekt tutorialowy) — nietknięty. Cała praca w batchmode na worktree.

### Sprawdzenie stanu z rundy 1 (sprawdzone w Unity)
- Kompilacja całego projektu: 0 błędów. `Tools/Ember/Mapa/Sprawdź assety mapy`: PASS (763 obiekty, 13 miejsc).
- Rendery Ogród/Mapa 1080×2340 i 1080×1920 + `compare-*.png` (`Docs/Evidence/Mapa/unity/`): wygląd = zdjęcie
  (średnia różnica 3,4–6,2/255 wynika ze skalowania), bez szczelin i obwódek. Wada: prosta krawędź górnego pasa lasu.

### Rabaty z logiką (blok 2)
- `Tools/Mapa/rabaty.py`: wnętrza 14 rabat (wykrycie + ręczne `wnetrze` dla 10a/10b w `obiekty.json`), ramy bez
  wnętrza `Assets/Art/Mapa/Rabaty/rama_*.png`, przekształcenie afiniczne rombu ziemi gry na wnętrze ramy
  (dwa zagnieżdżone Transformy: obrót+skala i obrót), 6 miejsc na rośliny.
- `MapaGra`: wczytuje ogród addytywnie, wyłącza starą kamerę i gesty, HUD → nakładka, stary świat → warstwa 31,
  kolizje wyłączone, awatar odpięty, przepina `beds[i].root/soil/flowers` na mapę. Skala efektów ≈ 0,94.
- `MapaRabata`: kolor ziemi z wilgotności (ciemnieje po podlaniu), susza: pochylenie/przygaszenie, przy silnej
  suszy sprite `<gatunek>-weak` (52 gatunki), bujnięcie, obrys wyboru.
- Dymek akcji nad rabatą (Posadź/Podlej/Odsącz/Zbierz/Rośnie) — drugi dotyk wykonuje akcję tymi samymi metodami co HUD.
- Wspólne skrypty: wyłącznie pola `skala` (domyślnie 1) w GardenCareEffects, GardenWaterSplash,
  GardenActionReactions, GardenButterfly; `GardenAudioFeedback.Touch()`; `UnityGardenSave.mapUnlocks`.

### Życie i reakcje (blok 3)
- Shader `MojOgrodek/Mapa Wiatr`: kołysanie od pivota. Uwaga techniczna: batching sprite'ów przelicza wierzchołki
  do świata, więc „object space” nie istnieje po łączeniu — Y podstawy, jasność i fazę niesie kolor wierzchołka
  (`MapaWiatr.Koduj`). Jeden materiał dla wszystkich wycinków = te same paczki rysowania.
- `MapaDotyk`: potrząsanie drzew, jabłko z jabłoni (+1 moneta przez `NativeGarden.Reward`, limit 6/sesję,
  odnowienie 3 min), bujnięcie obiektów i tabliczek, dotyk NPC i królika.
- `MapaZycie`: dym z 4 kominów, pszczoły przy 3 ulach, motyle nad polem kwiatów (kopie oryginalnego motyla),
  ptaki nad lasem, łódka, deszcz z HUD (przyciemnienie mapy), królik z deszczu (`ClaimGuest`, +12), iskry odblokowania.
- `MojOgrodek/Mapa Strumien` + `Tools/Mapa/zycie.py`: płynąca woda wzdłuż nurtu (maska z segmentacji).
- `MapaNpc` + trasy A* po ścieżkach zdjęcia (`zycie.py`, `npc` w `obiekty.json`): Halina (od domu do ogrodu,
  dotyk otwiera jej rozmowę w HUD), Basia (ogród ↔ stragan 9), Pan Zdzisław (droga do mostu). Oryginalne kontrolery
  mają tylko „Greet” i czynności, więc chód jest proceduralny (podskok + kołysanie); czynności na postojach.

### Zakupy (blok 4)
- `MapaMiejsce` dostał oferty z katalogu r8 (generuje `unity.py`), stany Zablokowane/DoKupienia/Odblokowane/Wkrótce,
  przygaszenie zamkniętych, złotą kropkę dla dostępnych, po zakupie tabliczkę bez liczby + zielony znak.
- `MapaGra.Kup`: pary rabat przez `GardenExpansion.Expand` (ceny 40/80/120/160/200 = katalog), budynki i miejsca
  zapisane w `mapUnlocks` + `RefreshState` (ten sam zapis gracza). Panel miejsca z „Kup” i „×”.

### Testy i dowody (sprawdzone w Unity)
- EditMode: `MapaOgroduTests` 4/4, `T02ProtectedGardenTests` 6/6.
- PlayMode `MapaGraTests` (`MapaScenariusz`): 30 kontroli PASS — podpięcie, ziemia z assetów gry, wybór rabaty,
  sucha roślina, podlewanie (8 → 38), odsączanie, zbiór, sadzenie, zakup Rabat 7–8 (300 → 260 monet), nowe rabaty
  działają, jabłoń (+1), 3 postacie, panel miejsca 4, rozmowa z Haliną, deszcz, królik (+12), ruch bez dotyku
  (4,1% pikseli w 0,45 s), płynący strumień (5,9%). Kadry: `Docs/Evidence/Mapa/play/`.
- Wydajność w Edytorze (nie telefon!): kadr Ogród 68 draw calls, 7,8 ms/klatkę bez limitu; cała mapa 101 draw
  calls, 17 ms; ~1650 SpriteRendererów.
- Offline: `sprawdz_unity.py` PASS, złożenie = zdjęcie (`roznica.json` max 0).
- Commit `3c63cb7` (duży krok). Poprawki po nim (tekst panelu, przycisk „Mapa” chowany przy panelach HUD, limit
  przybliżenia 2,6, wygaszanie animatorów ukrytego świata, szew lasu u góry) — patrz sekcja 4.

### Problemy po drodze i rozwiązania
- `UnityStats.batches` nie istnieje w Unity 6 → statystyki przez `ProfilerRecorder` (Render: Draw Calls/SetPass).
- Materiał z listą `m_Floats` wygenerowany w Pythonie dawał „Tried to get mapping information from scalar node”
  → materiały bez nadpisań, wartości domyślne w shaderze.
- Dwa EventSystemy (mapa + ogród) → mapowy usuwany po podpięciu.
- Część plików `.cs` ma końce linii CRLF — łatki skryptami muszą je zachować (inaczej wzorce się nie dopasują).
- Git Bash na Windows potrafi zepsuć heredoc z polskimi cudzysłowami „” — dłuższe łatki pisz do pliku `.py` i uruchamiaj.
- Unity przy imporcie normalizuje `.meta` (Biblioteka/Las/Podłoże, `Assets/Scenes/W2/Generated`), usuwa
  `Assets/Resources/GDKEditionAutoGen` i podbija `ProjectVersion.txt` → tych zmian nie commituj (`git checkout --`).

## 4. Stan w chwili zapisu i co jeszcze do zrobienia

Drugi commit sesji (po `3c63cb7`) zawiera poprawki:
- **sprawdzone w Unity** (PlayMode `MapaGraTests` 30/30 PASS, render PASS): tytuł i „×” panelu miejsca się rysują
  (tekst Overflow), przycisk „Mapa” chowa się przy panelach HUD (sklep, kronika, rozmowa), limit przybliżenia
  `najblizej` 2,6 (przy większym zoomie zdjęcie było rozmyte), `CullCompletely` dla animatorów ukrytego świata;
- **sprawdzone tylko offline** (podgląd `podglad.py telefon`, `sprawdz_unity.py` PASS — sesja skończyła się przed
  renderem w Unity): rząd drzew przykrywający cięcie górnej krawędzi zdjęcia (`las.py`, `PRZYKRYCIE` = 200)
  i przesunięcie panelu miejsca niżej (y −430), żeby nie nachodził na dymek statusu HUD.
  **Pierwsza rzecz dla następcy: render w Unity i obejrzenie góry `unity-mapa-1080x2340.jpg` oraz kadru `10-panel-miejsca`.**

Wydajność w Edytorze waha się między przebiegami (PC współdzielony z Edytorem właściciela): kadr Ogród 7,8–11,3 ms,
68 draw calls; cała mapa 17–26 ms, 101–115 draw calls; ~1660 SpriteRendererów. To nie jest pomiar telefonu.

**Aktualizacja — druga sesja tego dnia (17.10.2026, noc), szczegóły w `Docs/STAN_PROJEKTU.md`:**
- render w Unity po poprawkach: górny pas lasu i panel miejsca — **PASS w Unity**;
- Rabaty 13–14 — **zrobione**: leśna polana pod zdjęciem z tabliczką 13 (`Tools/Mapa/polana.py`, miejsce `m13`),
  zakup i sadzenie sprawdzone w PlayMode (35 kontroli PASS, kadry `play/12-polana-panel.png`, `play/13-polana-kupiona.png`);
- `MapaBudowniczy` — **zrobione**: menu przebudowy uruchamia pipeline Pythona, natywna odbudowa usunięta;
- EditMode 11/11 (nowy test: rabaty zapisu 0–15 mają rabaty na mapie).

**Aktualizacja — trzecia część (17.10, noc): grafika.** Zdjęcie wyostrzone AI (Real-ESRGAN x4plus-anime) jako źródło,
pipeline w 3× (PPU 300), czyste wycięcia (`wyciecia.py`), kolory −25% w shaderach, nowy chód i trasy postaci
omijające zasłony, reakcje na dotyk (liście, kurz, kręgi). Szczegóły: wpis „noc, 3” w `Docs/STAN_PROJEKTU.md`.
**Pierwsza rzecz dla następcy:** zainstalować świeży APK (`builds-android/MojOgrodek-pomiar-fps.apk`) na telefonie,
pomiar FPS i zrzut ekranu (`adb exec-out screencap -p`) — tej wersji na telefonie nie sprawdzono.

Do zrobienia (kolejność wg wartości):
1. **Telefon — zrobione 17.10 (noc):** HUAWEI P30 Pro, stałe 60 FPS we wszystkich fazach (`Docs/Evidence/Mapa/telefon/`).
   Do dopisania, jeśli potrzebny zapas: czas pracy wątku głównego/renderu (`FrameTiming.cpuMainThreadFrameTime`,
   `cpuRenderThreadFrameTime`) i pomiar w pełnej rozdzielczości (na Huawei wyłączyć dla gry „inteligentną rozdzielczość”/APS),
   najlepiej przy baterii > 50% i na drugim, słabszym telefonie.
2. **Materiały katalogu:** z miejsc mapy wymagają ich tylko `parcela-2` (Łąka sąsiadki, 3 deski, 2 kamienie, 1 sznurek)
   i `pasieka` (po premierze). Gra nie ma źródła materiałów — najpierw decyzja właściciela (np. nagrody z zamówień
   sąsiadów/wypraw albo zakup za monety), potem ekonomia w NativeGarden (jeden właściciel zapisu).
3. Kury w zagrodzie po odblokowaniu (zagroda jest „Wkrótce”, więc świadomie pominięte).
4. Polerka: pole `poly` w `obiekty.json` dla dziwnie pociętych drzew/płotów; ostrzejsze zdjęcie od właściciela →
   `Tools/Mapa/wszystko.py`.
5. PR do `main` dopiero z zielonym CI (CI w repo testuje na Linux/6000.6.5f1 — sprawdź, czy nowe testy przechodzą).

## 5. Wytyczne dla następcy — jak pracować z Unity na tym PC

### Zasady (AGENTS.md, nie łam ich)
- Nie przejmuj żywego Edytora właściciela, nie klikaj okien, nie `editor_focus`. Testy/buildy/PlayMode w batchmode
  na worktree. Bez pushu na `main`, bez kredytów i nowych pakietów. Rośliny bez twarzy, kontur #5c3d2e. T02 nietykalne.
- Scena `MapaOgrodu` i `.meta` mapy powstają z `Tools/Mapa` (`unity.py`). Ręcznie edytujesz tylko `obiekty.json` i skrypty.

### Komendy (Git Bash; ścieżka projektu z backslashami, bo Unity.exe to program Windows)

```bash
U="/c/Program Files/Unity/Hub/Editor/6000.6.6f1/Editor/Unity.exe"
P="C:\\Users\\Zdalny\\Desktop\\Nowy folder (4)\\wt-mapa"
# testy EditMode (mapa + chroniony ogród)
"$U" -batchmode -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\em.log" -runTests -testPlatform EditMode -testFilter "MapaOgroduTests;T02ProtectedGardenTests" -testResults "$P\\Logs\\UnityBatch\\em.xml"
# scenariusz gracza (PlayMode) → Docs/Evidence/Mapa/play/wynik.txt i kadry
"$U" -batchmode -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\pm.log" -runTests -testPlatform PlayMode -testFilter MapaGraTests -testResults "$P\\Logs\\UnityBatch\\pm.xml"
# sprawdzenie assetów + zrzut parametrów ogrodu + rendery kadrów
"$U" -batchmode -quit -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\r.log" -executeMethod Ember.Mapa.Edytor.MapaNarzedzia.Wszystko -outDir Docs/Evidence/Mapa/unity -outFile Logs/ogrod-inspekcja.txt
# pipeline mapy (offline): całość albo kroki
cd Tools/Mapa && PYTHONUTF8=1 python wszystko.py            # ~3 min, od zera
PYTHONUTF8=1 python rabaty.py && PYTHONUTF8=1 python zycie.py && PYTHONUTF8=1 python unity.py && PYTHONUTF8=1 python sprawdz_unity.py
```

- Dwa Unity na tym samym projekcie naraz się nie uruchomią — kolejkuj. Błędy kompilacji: `grep "error CS" log`.
- Dłuższe przebiegi uruchamiaj w tle (Claude Code: `run_in_background`), log czytaj z pliku.
- Kadry z gry: tylko przez `MapaScenariusz` (kamera renderuje do tekstury 1080×2340, HUD na tej samej kamerze).
  Dodając funkcję, dopisz do scenariusza kontrolę `Sprawdz(...)` i kadr `Kadr(cam, "NN-nazwa")`.

### Build Android i pomiar FPS na telefonie (od 17.10.2026)

Moduł Android jest zainstalowany (`unity install-modules -e 6000.6.6f1 -m android android-open-jdk-17.0.18+8
android-sdk-ndk-tools --cm`, zgoda właściciela na licencje). adb: `<Editor>/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe`.

```bash
# APK do pomiaru (IL2CPP, ARM64, release + define MAPA_POMIAR_FPS) → ..\builds-android\MojOgrodek-pomiar-fps.apk
"$U" -batchmode -quit -buildTarget Android -projectPath "$P" -logFile "$P\\Logs\\UnityBatch\\android.log" -executeMethod Ember.Mapa.Edytor.MapaBuildAndroid.PomiarFps
ADB="/c/Program Files/Unity/Hub/Editor/6000.6.6f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe"
"$ADB" install -r "../builds-android/MojOgrodek-pomiar-fps.apk"
"$ADB" logcat -c && "$ADB" shell monkey -p com.emberisles.mojogrodek -c android.intent.category.LAUNCHER 1
"$ADB" logcat -s Unity | grep MAPA_FPS          # wyniki faz; plik: /sdcard/Android/data/com.emberisles.mojogrodek/files/pomiar-fps.txt
```

- `MapaPomiarFps` (kompilowany tylko z `MAPA_POMIAR_FPS`) po starcie przechodzi: Ogród, cała mapa, Ogród + deszcz,
  przesuwanie przybliżonej mapy i (na ekranach > 60 Hz) mapę z wyższym limitem. Każda faza to 3 s rozgrzewki + 15 s
  pomiaru: FPS, p50/p95/p99, klatki > 20 ms, czasy CPU/GPU (FrameTimingManager). Wynik jest też na ekranie telefonu.
- `MapaBuildAndroid` zmienia ustawienia gracza (IL2CPP, ARM64, pakiet `com.emberisles.mojogrodek`, FrameTiming) tylko na czas
  buildu. Pierwszy build na tym PC: import pod Androida ~10 min + IL2CPP/C++ ~40 min. Worktree zostaje potem na platformie
  Android; następne testy batchmode przełączą go z powrotem (`-buildTarget StandaloneWindows64`, jeśli trzeba).

### Unity CLI i MCP (narzędzia „w aplikacji”)
- `C:\Users\Zdalny\AppData\Local\Unity\bin\unity.exe` (Unity CLI 1.0.0-beta.13): `unity status` (połączone Edytory),
  `unity test`, `unity run`, `unity open <projekt>`, `unity command …` / `unity list` (komendy pakietu
  `com.unity.pipeline` w działającym Edytorze), `unity mcp` (konfiguracja serwera MCP; Edytor z `com.unity.ai.assistant`
  uruchamia relay MCP na porcie 9002 — widać w logu batchmode).
- Jeśli potrzebujesz żywego Edytora (np. podgląd sceny, MCP `screenshot`), otwórz **osobny** Edytor na worktree
  (`unity open "<wt-mapa>"`) — nigdy nie steruj Edytorem właściciela. Przed `git checkout/merge` w żywym projekcie:
  `AgentAutomation.PrepareForExternalChange()` / `RestoreAfterExternalChange()` (AGENTS.md).
- W aplikacji Claude (zakładka Code): pokazuj właścicielowi wyniki kadrami (`Docs/Evidence/Mapa/play/*.png`),
  zawsze z podpisem „sprawdzone w Unity” albo „offline”.

### Jak właściciel zobaczy grę w Play
Otwórz projekt (worktree albo po scaleniu) w Unity 6000.6.x → scena `Assets/Scenes/Mapa/MapaOgrodu.unity` → Play
(Game view w pionie, np. 1080×2340). Start w kadrze Ogród: dotknij rabaty (wybór + dymek), dotknij drugi raz (akcja),
„Mapa” przełącza na całość, dotknięcie tabliczki otwiera panel z „Kup”. Zapis gry to ten sam plik co w ogrodzie
(`moj-ogrodek-unity-prototype-v1.json`), więc stan gracza jest zachowany.

## 6. Gotowy prompt dla następnego agenta

```
Kontynuujesz „Mój Ogródek”: mapa wg zdjęcia jest ekranem gry (Unity 6000.6.6f1 na tym PC, Built-in RP).
Worktree C:\Users\Zdalny\Desktop\Nowy folder (4)\wt-mapa, gałąź claude/mapa-wg-zdjecia.
Najpierw przeczytaj: AGENTS.md, Docs/Handoff/MAPA_SESJA_2026-10-17.md (ten plik), Docs/Handoff/MAPA_PRZEKAZANIE.md,
Tools/Mapa/README.md, najnowszy wpis Docs/STAN_PROJEKTU.md; obejrzyj wzorzec_mapy.png i Docs/Evidence/Mapa/play/*.png.
Uruchom w batchmode EditMode (MapaOgroduTests;T02ProtectedGardenTests) i PlayMode (MapaGraTests) — muszą przejść.
Potem zrób listę „Do zrobienia” z sekcji 4 po kolei, małymi krokami: kod → test w Unity → kadry → docs → commit.
Nie ruszaj Edytora właściciela, nie pushuj na main, scenę zmieniaj tylko przez Tools/Mapa/unity.py.
Zawsze pisz, co sprawdzone w Unity, a co offline. Na koniec rundy: render przed/po, co działa, co nie, co dalej.
```
