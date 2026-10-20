# Mój Ogródek — przekazanie Codex, 20.10.2026, P1 w toku

**To najnowsze przekazanie tej sesji.** Użytkownik przerwał rozwój poleceniem: zapisać wykonaną pracę, wypchnąć na GitHub i dokładnie opisać dalsze kroki. To checkpoint, nie zakończenie P1. Najważniejsze nowe wymaganie właściciela: **postacie mają mieć rzeczywisty szkielet i poruszać się naturalnie**. Kod riga już istnieje, ale brak jeszcze odbioru ruchu na nagraniu.

**Publikacja potwierdzona:** [DRAFT PR #5](https://github.com/kacperkretowicz-wq/moj-ogrodek-nowy/pull/5), gałąź `codex/p1-2026-10-20`. Kod i6obiektówLFS wypchnięto; checkpoint raportu/kompilacji `9bff676`. Później wyłącznie domknięcie dokumentacji. **Gotowy tekst do nowej rozmowy:** [PROMPT_DLA_NASTEPNEGO_AGENTA_2026-10-20.md](PROMPT_DLA_NASTEPNEGO_AGENTA_2026-10-20.md).

## 1. Właściwe repo i gałęzie

- Repo: **https://github.com/kacperkretowicz-wq/moj-ogrodek-nowy.git**. To osobna gra Unity, nie webowe Ember Isles/Three.js i nie REA.
- Kontynuacja P1: **`codex/p1-2026-10-20`**. Pobierz aktualny HEAD tej gałęzi. Szkic PR P1 ma bazę `codex/continue-2026-10-20`, ponieważ zawiera P0 z PR #4. Nie scalaj szkicu P1.
- P0: **PR #4**, https://github.com/kacperkretowicz-wq/moj-ogrodek-nowy/pull/4, gałąź `codex/continue-2026-10-20`, sprawdzony HEAD **`dbc7d44a0e2bcd425bbe9bf0081079ab1b8b2993`**. PR jest gotowy, CI zielone; nie został scalony.
- PR #3 `claude/project-thread-572om5` jest wcześniejszym szkicem. Nie jest najnowszym stanem. Nie zaczynaj P0 grup 2–4 od nowa.
- Główna kopia źródłowa: `C:/Users/kretowicz_k/Documents/Codex/2026-10-20/pol-2/work/moj-ogrodek`.
- Kopia walidacyjna z rozgrzanym Library: `.../work/moj-ogrodek-baseline`. Jej importy i pliki tymczasowe nie są zmianami gry.
- Izolowana gałąź napraw bazowego P1: `codex/p1-initial-fixes`, katalog `.../work/p1-initial-fix`. Poprawki `87d650f`, `b81c742` i `fde400f` są już scalone do P1. Dalsze zmiany w tym katalogu sprawdź przed użyciem.
- Osobna kopia P0: `.../work/npc-fix`, gałąź `codex/p0-npc-fix`, HEAD `dbc7d44`.
- Stary katalog `C:/Users/kretowicz_k/Desktop/moj ogrodek nowy` ma zastany, mocno zmieniony indeks i stary HEAD `8789672`. Został nietknięty. **Nie resetuj go ani nie traktuj jako źródła najnowszego kodu.**

Przed edycją sprawdź `git rev-parse --show-toplevel`, `git remote -v`, `git status --short`, `git branch --show-current` i `git log -5 --oneline`. Stare ścieżki w AGENTS.md dotyczą poprzedniej historii projektu; aktualne repo i kopie podano wyżej.

## 2. Zgody i ograniczenia właściciela

- Zlecenie pierwotne: kontynuować cały plan po kolei, P0 → P1 → P2 → test telefonu.
- Zgoda na publikację: „Tak, opublikuj po testach”; ostatnie polecenie dodatkowo nakazuje wypchnięcie bieżącego checkpointu, mimo nieukończonego P1. Dlatego P1 publikujemy jako **DRAFT z jawnymi błędami**.
- **Nie ma zgody na merge** ani bezpośredni push do main. P0 ma zielone CI, ale nadal czeka na decyzję właściciela. P1 wymaga napraw i nowego CI.
- Telefonu teraz nie ma („Teraz nie mam telefonu”). **T17 pozostaje oczekujący**, nie pytaj o niego ponownie na starcie. Editor/build nie są odbiorem urządzenia.
- Nie uruchamiaj kolejnego rozwoju tylko po przeczytaniu tego przekazania, jeżeli właściciel zlecił wyłącznie zapis. Dalszy agent kontynuuje po kolejnym zleceniu.

## 3. Co zakończono: P0

Grupa 1 była odziedziczona z `ffb82c4`: Kronika 3–14 na wykonalnych zadaniach, kopia uszkodzonego zapisu, migracja nieznanego gatunku, losowy seed. Ta sesja zakończyła grupy 2–4, trzy niezależne recenzje i poprawki:

- Cofnięcie zegara o >10 minut naprawia kotwicę, nie daje wzrostu; terminy studni/królika i Haliny zachowują pozostały czas.
- Królik daje nagrodę co pełne 2 godziny od odbioru, z migracją dawnego zapisu bez podwójnej nagrody.
- Dojrzałej rośliny nie można podlewać/odsączać ani naliczać za to opieki/zadania.
- Obsłużony klient liczy się raz na otwartą wizytę straganu; każda prawidłowa sprzedaż nadal płaci.
- Miejsca bez funkcji są „Wkrótce”, bez pobierania monet. Pary rabat w tych miejscach dalej działają.
- Rabaty 11–12 od stopnia 7: dane sceny, generatora, tabliczka i odznaka spójne; obejrzano prawdziwe kadry.
- Prezenty za awans są do posadzenia albo zastępowane dostępnym gatunkiem; kontrola przepełnienia całej nagrody.
- Nowy profil ma sześć pustych rabat z szybkimi gatunkami `[tulip, daisy, tulip, radish, pansy, daisy]` oraz pierwszy prezent stokrotki. Stare profile i scena T02 nie są przepisywane.
- „Posadź” zużywa własny zapas przed zakupem; podgląd i wykonanie używają tej samej reguły.
- Darmowa wymiana prośby Haliny raz na 30 minut, z terminem w zapisie.
- Przy nakładaniu się NPC dotyk wybiera najbliższą postać.
- Późniejsze CI wykryło blokowanie Basi/Haliny. Poprawka `eaacda5` wybiera kierunek odejścia od najbliższego sąsiada; zachowano limity odsunięcia, trasy, postoje i timeout. Test RED `7ab6858`: 6 FAIL / 2 PASS; GREEN: 8/8 PASS. Nie wracaj do odrzuconych modeli cofania ze scratch.

**Rzeczywiste CI P0 `39404139758`, HEAD `dbc7d44`: SUCCESS.** EditMode: 233 PASS, 0 FAIL, 83 SKIP (316 przypadków). PlayMode: 2/2 PASS, 284/284 kontrole scenariusza, 78,57 s. Ogród max 71 draw / 6,451 ms, mapa max 133 draw / 9,679 ms. Android pominięty przez konfigurację, T17 nie wykonano.

Dowody w repo: `Docs/Evidence/P0-2026-10-20/`, `Docs/Evidence/P0-NPC-2026-10-20/`, model ekonomii i recenzje w `Docs/Evidence/Zestaw-2026-10-19/audyt-logiki/P0_2026-10-20.md`. Lokalne pobrane artefakty CI: `.../work/ci-39404139758/`.

## 4. Co zaimplementowano w P1 — stan źródeł, nie pełny odbiór

### A1 i audio

- 60 FPS normalnie / 30 w oszczędzaniu baterii, zapamiętywanie preferencji.
- Osobne suwaki muzyki i tła, SFX i haptyka. Profil QA oddzielony od ustawień gracza; testy przywracają poprzednie wartości.
- Trzy prawdziwe pętle CC0: muzyka 130,234 s, ogród 83,782 s, deszcz 37,5 s. Streaming, łagodne przejścia pogody i pause/resume.
- Podmienione prawie nieme plant/harvest/unlock na Kenney CC0, istniejące GUID zachowane; woda bez podmiany. Są analizy sygnału i źródła/licencje, nie ma potwierdzonego odsłuchu na telefonie.
- Główne pliki: `GardenAudioFeedback`, `GardenAudioSignal`, `GardenBackgroundAudio`, `GardenPresentationSettings`, `MapaUstawienia`, `Assets/Resources/GardenBackground/`. Opis `Docs/Evidence/P1-Audio-2026-10-20.md`.

### A2, A4, A5: sadzenie, odżycie, plon

- `MapaSadzenie`: dwie ogrzane grafiki uGUI z istniejącego atlasu (łopatka/nasiono), kontakt przed pokazaniem kiełka, anulowanie po zbiorze/zmianie cyklu/disable. Wywołanie po zaakceptowanym sadzeniu.
- `MapaRabata`: odżycie wyłącznie po znanym przejściu z suszy do zdrowia podczas rzeczywistego podlewania, bez fałszywej animacji po reload/deszczu/pierwszym odczycie.
- `GardenHarvestPresentation`: jedna reprezentatywna grafika plonu, łączenie szybkich zbiorów w +n, rzeczywisty cel ikony Spiżarni z safe area; bez drugiego naliczania plonu.
- `MapaDokAktywny`: puls i +n po dotarciu plonu, bez wiszącego callbacku po disable. Ostatnia poprawka `fde400f`: tło aktywnego doku trafia zawsze przed ikonę w hierarchii. Na wcześniejszym prawdziwym kadrze zakrywało Ogród po powrocie. Dodano 4 przypadki regresji; **tej ostatniej poprawki nie uruchomiono jeszcze w Unity**.
- Fixture EditMode naprawiono w `87d650f`: zwykły MonoBehaviour nie ma automatycznego Awake/OnDisable w EditMode. Osobne prawdziwe testy PlayMode sprawdziły lifecycle, zamiast udawać wynik runtime ręczną refleksją.
- `b81c742`: diagnostyki łopatki/nasiona liczą współrzędne ekranu właściwej kamery; wcześniej porównywały world UI do progów pikselowych. Aktywna próba odżycia startuje `moistureMin - 10`, aby rzeczywiście przekroczyć próg zdrowia.

### A3: przenikanie faz i gotowość — POTWIERDZONY BŁĄD

- Commit `a6f7a95`, adapter scenariusza `5144848`.
- `MapaPrzenikanie` + shader w Resources: jedna ogrzana siatka 6 quadów na rabatę, dwie tekstury w jednym przebiegu, 0,34 s przenikania, wzrost do 4%, delikatny skłon/blik dojrzałej rośliny.
- **Ostatni rzeczywisty EditMode: wszystkie 5 testów A3 FAIL przez `ObjectDisposedException`**, `MapaPrzenikanie.Odczytaj` linia 95, dostęp do NativeSlice z danych Sprite. Sprawdź żywotność widoków po kolejnych wywołaniach SpriteDataAccessExtensions — to kierunek diagnozy, nie potwierdzona naprawa.
- Nie ogłaszaj A3 gotowym. Nie wyciszaj wyjątku i nie zastępuj testów samymi licznikami. Trzeba naprawić odczyt danych, sprawdzić render GPU/pivot/UV/flip/katalog/przerwania i realny budżet.
- Notatki techniczne: `Docs/Handoff/WIP/2026-10-20-growth-technical-notes.md` (historyczne „nie testowano” zastępuje wynik powyżej).

### A6/A7: awans i zakończenie rozdziału

- Commit `1e14c96`: `MapaNagrodaDane`, `MapaNagroda`, `MapaScenariuszNagrody`, adaptery NativeGarden/GardenStory/MapaGra/GardenHudFocus.
- UI dostaje kopię faktycznie zaksięgowanej nagrody, ma kolejkę i deduplikację. `GardenStory.Claimed` po transakcji/zapisie, bez ponownego przyznawania przez UI.
- CTA „Posadź teraz” wywołuje `NativeGarden.PlantOwnedSeed` po ponownym sprawdzeniu zapasu; bez zastępczego zakupu. Pełne rabaty prowadzą do ogrodu.
- Modal blokuje świat/HUD/kamerę, pilnuje safe area i przywraca stan po przerwaniach. Nie wyłącza dzieci HUD potrzebnych NativeGarden.UpdateHud; używa CanvasGroup i GardenHudFocus.
- **15/15 EditMode PASS na `ebdb82e`**. Dedykowany PlayMode `NagrodyIPowrotDoGryNaOsobnymProfilu` jest przygotowany, **nieuruchomiony**. Nie ma odbioru wizualnego ani aktualnego pełnego budżetu.
- Dwa przypisania sortowania nowej kanwy wymagają DepthRule i rzeczywistych oględzin; nie dopisano jeszcze baseline. Opis: `Docs/Evidence/P1-Nagrody-2026-10-20.md`.

### Szkielety i naturalny ruch NPC — priorytet właściciela

- Checkpointy: `dd00793` → `d8b02bb` (siatka/IK) → `0c6fab3` (C#) → `c90620c` (disable) → `64124f7` (odbiór PM/GPU) → **`ebdb82e` (anatomia i wspólne krawędzie)**.
- `MapaNpcSkora` tworzy kopię sprite'a z tą samą teksturą/pivotem/PPU, zagęszcza wyłącznie oryginalne trójkąty, ustawia wagi/bindpose i prawdziwy SpriteSkin. Wspólny podział krawędzi potęgą 2 usuwa T-junction.
- `MapaNpcSzkielet`: **15 kości i 6 SpriteSkin na istniejących głównych rendererach każdego z Basi/Haliny/Zdzisława**; kolana, kostki, barki, łokcie, dłonie, miednica, tułów i głowa. Bez nowych rendererów/materialów/tekstur dla riga.
- Faza chodu z rzeczywistej drogi, IK dwóch odcinków o stałej długości, kotwica podpartej stopy, ograniczenie kolana 115°, ruch ramion w przeciwfazie, stabilizacja tułowia/głowy. Stary bob/squash całej wycinanki pomijany przy gotowym rigu. Stary Animator jest tylko odczytywany, nowe kości zapisuje jeden helper.
- Review wykryło, że stare pivoty ramion Basi/Zdzisława są przy głowie. `ebdb82e` ustawia anatomiczne punkty z pikseli A5 i bindOffset; delta Animatora zachowana raz. Source art i chroniona scena nie zmienione.
- **Rzeczywiste EditMode `ebdb82e`: testy sceny 3/3 PASS, synthetic 11/12 PASS.** FAIL `PozaAnimatoraJestKopiowanaRazBezPodwojnegoZgiecia`: oczekiwano błędu <0,00001, otrzymano 0,00002321381. Ustal przyczynę, nie podnoś tolerancji bez dowodu.
- Dedykowany PlayMode `SzkieletIChodMieszkancow` ma pomiary fizycznej podpory/długości/kolan i neutralny GPU A/B źródło–skóra. **Nie został uruchomiony.** Główny scenariusz mierzy naprzemienne podpory zamiast starego warunku dwóch sinusów; nadal 12 s i co najmniej 10 próbek ruchu.
- **Brak nagrań rzeczywistego chodu/zwrotu i brak wizualnego odbioru naturalności.** Trzeba obejrzeć poziom/ukośny/pionowy ruch, podparcie bez ślizgu, buty/kolana/szwy, normalny rozmiar i zbliżenie. Sama liczba kości ani kompilacja tego nie dowodzą.
- Techniczne notatki i niezależny review są w `Docs/Handoff/WIP/2026-10-20-rig-*.md`. Zawierają historyczne statusy; aktualny wynik jest powyżej.

## 5. Dokładne wyniki i znane blokady

Surowe XML/summary, wcześniejszy pełny scenariusz FAIL i kompilacja skopiowane do **`Docs/Evidence/P1-Checkpoint-2026-10-20/`**. Nie myl liczby przypadków NUnit z wewnętrznymi kontrolami scenariusza.

| Checkpoint i rodzaj próby | Wynik | Znaczenie |
|---|---|---|
| `dbc7d44`, CI P0 `39404139758` | EM 233/0/83, PM 2/2 + 284 kontroli PASS | P0 odebrane, nie Android |
| `089e5d3`, pełny PM P1 | NUnit 1 PASS / 1 FAIL; scenariusz 317 PASS / 5 FAIL | historyczny pełny P1, jeszcze bez A3/nagród/riga |
| `87d650f`, target EM | 20/20 PASS | audio, preferencje, sadzenie/odżycie |
| `87d650f`, prawdziwy lifecycle PM | 2/2 PASS | rzeczywisty Awake/disable/recreation |
| `64124f7`, offline runtime + wszystkie testy | 0 błędów / 88 ostrzeżeń | kontrola typów z prawdziwymi DLL, nie test ruchu |
| **`0f49f4a`, końcowy checkpoint źródeł, offline runtime + wszystkie testy** | **0 błędów / 88 ostrzeżeń, exit0,11,67s** | obejmuje merge poprawki doku i zapis WIP; później tylko dokumentacja/log |
| `ebdb82e`, target EM | **57 PASS / 6 FAIL / 0 SKIP**, 63 razem | 5 A3 ObjectDisposed + 1 błąd pozy riga |
| `fde400f`, warstwy doku | dodano 4 testy, nie uruchomiono | odbiór dopiero do wykonania |

W `ebdb82e` osobno PASS: audio 7, preferencje 8, sadzenie/odżycie 5, nagrody 15, mijanie NPC 8, rzeczywista scena szkieletu 3. Syntetyczny szkielet 11 PASS / 1 FAIL, wzrost 0 PASS / 5 FAIL.

**Druga rzeczywista blokada: draw calls aktywnej wody.** Pełny PM `089e5d3`: spoczynek ogród 75 / mapa 133 PASS; aktywne efekty ogród **80 >79,35 FAIL**, mapa 138 PASS. Dwa błędy pomiaru pozycji i dwa błędy pokrycia odżycia mają poprawki źródłowe `b81c742`, ale pełnego PM po nich jeszcze nie było.

Późniejsza osobna diagnostyka `b81c742-attribution-v2` mierzy 180 aktywnych + 180 ustabilizowanych klatek tego samego stanu po akcji, z rzeczywistym dodatnim pokryciem efektów. Woda: ogród max85 vs settled76, mapa140 vs135; sadzenie+woda87 vs72 i144 vs136. NPC nadal chodzą, więc różnic nie traktuj jako dokładnej liczby batchy jednego efektu. To diagnostyka, **jej NUnit PASS nie oznacza spełnienia budżetu**.

Hipoteza źródłowa: `GardenWaterImpact` ma pulę12 `GardenWaterSplash`, każdy osobny LineRenderer pierścienia i krople. `GardenCareEffects` emituje je podczas strumienia. Potrzebna rzeczywista redukcja batchy z zachowaniem wyglądu/liczby kropli/pierścieni, sortu i czasu życia. Nie podnoś progów 79/139, nie wyłączaj efektów/NPC i nie usuwaj kwiatów na czas pomiaru.

## 6. Co było robione w momencie przerwania

1. Operator zakończył target EM `ebdb82e` wynikiem 57/6. Planował dedykowany PM szkieletu, ale **na polecenie zapisu zatrzymał dalsze uruchomienia**.
2. Trwała diagnoza kosztu wody. Nie rozpoczęto edycji kodu optymalizacji; nie ma jej commita ani wyniku. Dokładne parametry/warstwy i kandydat agregacji do dwóch ogrzanych siatek: `WIP/2026-10-20-water-draw-analysis.md`. Nie zaliczać jako naprawy wydajności.
3. Root zaczął uogólniać stare nagrywanie z 90 klatek na 180–270 do dłuższego chodu NPC. **Nieukończony fragment zachowano jako `Docs/Handoff/WIP/2026-10-20-npc-capture-incomplete.patch`, a źródłowy MapaScenariusz przywrócono do spójnego HEAD.** Patch zmienia strukturę danych i nie jest kompletny: nie stosuj go samodzielnie jako gotowej poprawki. Domyślne działające nagrywanie nadal ma 90 klatek/3 s.
4. A8 miało dopiero przygotowanie odczytu rzeczywistego widocznego motyla i analizę kontekstu; pełnych nowych czynności/rekwizytów nie wdrożono. Query zabezpieczono w commicie `b462309` jako **`WIP/A8-motyl-query-2026-10-20.patch`**; MapaZycie przywrócono do spójnego HEAD. Kod query nie jest aktywny, patch przechodzi apply--check, bez kompilacji/testów. Szczegóły: `WIP/2026-10-20-rig-final-report.md`. Raport operatora: `WIP/2026-10-20-validation-operator.md`. Archiwalne helpery i diagnostyczny fixture są w `WIP/LocalValidation/`.

## 7. Co robić dalej — kolejność po wznowieniu

1. Pobierz aktualną gałąź P1, sprawdź czysty stan/remote/HEAD. Przeczytaj ten plik, STAN, oryginalny plan, AGENTS i wymagane dokumenty/referencje konkretnej karty. Nie wracaj do stanu z pulpitu lub PR #3.
2. Napraw **5 testów A3** (żywotność danych Sprite) i **1 test pozy riga**. Powtórz te same testy bez osłabiania asercji; potem nowe4testy doku.
3. Uruchom dedykowany prawdziwy PM szkieletu, obejrzyj neutralny GPU A/B i właściwą mapę. Napraw potwierdzone deformacje; zachowaj oryginalny art/T02.
4. Dokończ prawdziwe nagrania Basi, Haliny i Zdzisława. Przy rozszerzaniu capture zmień wszystkie limity90/95: tablice, pętle, warunki LateUpdate/onPostRender, podsumowania, pomiar tempa. Jedna ogrzana pula RGBA, np. 180klatek720x1280 ~633MiB, limit pamięci przed alokacją. Normalny render → AsyncGPUReadback; bez sztucznego renderu/ReadPixels w trakcie rejestracji. PNG koduj po nagraniu. Zapisuj HEAD, dirty, hash sceny, indeksy klatek i rzeczywiste delta. Klip musi pokazać pełny chód, skręt, zatrzymanie i powrót; nie generuj wideo udające gameplay.
5. Napraw realny koszt wody i wykonaj pełne EM/PM, aktywne budżety oraz audyty renderowania na dokładnie tym samym HEAD. Odbierz A2/A3/A4/A5 i dźwięk wizualnie/odsłuchowo. To samo dla safe area/przerwań/modalu A6/A7 i nowego sortowania DepthRule. Baseline sortowania dopisuj dopiero po faktycznym audycie/oględzinach.
6. **A8 pełne czynności:** Halina podlewa przy realnej widocznej roślinie z widoczną konewką, Basia pełna pętla układania bukietu przy straganie, Zdzisław śledzi rzeczywistego widocznego motyla. Brak celu = idle. Maksymalnie dwie mocne czynności naraz; uzgodniono najwyżej2dodatkowe renderery rekwizytów z istniejącymi materiałami/atlasem, wymagają pomiaru. Gesty nie naliczają wody/plonu/monet. 3pełne cykle każdej czynności + przerwania przygotowanie/kontakt/powrót/disable. **Halina_Water i Halina_Walk są puste (brak krzywych), nie są gotowymi animacjami.** BlendTree CozyDirector Zdzisława ma ścieżki bez Visuals, builder retargetuje tylko AnimationClip. Sprawdź/dostosuj, nie uznawaj istniejącego klipu za działający.
7. **A9 Pan Jan** za ladą: zaakceptowana postać/styl, oddech/skinienie/podanie paczki. Obecny portret straganu ma nazwę Jan, ale faktyczny obraz wymaga weryfikacji; nie zaliczaj zmiany nazwy jako wdrożenia. Brak nowego zlecenia na kredyty/generowanie.
8. **P2:** stragan22gatunki v1, jedno wejście Spiżarni w doku (również tutorial), kontury ikon #5c3d2e, prawdziwe Wkrótce, ASTC6x6/mipmap/crop portretu, powiadomienie o najbliższym zbiorze z wyłącznikiem. Pakiet notifications jeszcze niezainstalowany; stosować decyzjęD23: opt-in, cisza22–9, max2/dzień i wspólna kolejka. Usuwanie starego świata/awatara dopiero bez uszkodzenia źródeł T02/NPC; źródła chronione. A10pora dnia toP2opcjonalne.
9. Kanon22: grunt `daisy,radish,lettuce,pansy,carrot,sunflower,cucumber,marigold,chamomile,mint,chives,basil,tulip,daffodil,strawberry,tomato,lavender,wildstrawberry,rose,hydrangea`; szklarnia `orchid,lemon` (na razie Wkrótce). Zachowaj stare ID/save. Aktualnie kod obsługuje30gruntowych, paczek w sklepie tylko7. Nie usuwaj10gatunków w ciemno: to wpływa na prezenty, Kronikę i stare profile, wymaga ponownej symulacji ekonomii. Źródła paczek: `Docs/Evidence/Zestaw-2026-10-19/audyt-assetow/pokrycie_gatunkow.csv`, `Tools/Mapa/ui.py`, Inbox. `MapaWyglad.PaczkiBezRamki` pomija nullseedPacket — nowy atlas musi również uzupełniać braki, nie tylko podmieniać istniejące.
10. Pełny odbiór/recenzje, zielone CI aktualnego P1, dopiero wtedy gotowy PR i ewentualna decyzja właściciela o scaleniu. Android build osobno; fizyczny T17 po udostępnieniu telefonu.

## 8. Bezpieczne wznowienie walidacji lokalnej

- Unity **6000.6.5f1**, Built-in, uGUI. Pakiet2DAnimation16.0.1 już istnieje. Nie instaluj URP.
- Jeden operator Unity. Tylko ukryty batchmode w osobnej kopii. Żadnego przejmowania ekranu/klikania/żywego Editor Play. **GPU włączone, bez `-nographics`.**
- CI runner `bok016-ogrodek` działa na **tym samym fizycznym PC BOK-016**. Przed ciężkim uruchomieniem sprawdź `gh run list` i lokalne procesy. Nie uruchamiaj równocześnie CI, lokalnego Unity, kompilatora i innych pomiarów wydajności.
- Chroniona scena `Assets/Scenes/MojOgrodekSprite.unity` ma SHA256 **`a8d5597e5ae990a94c66ad2f3083ee182b2f64e3306d1950dd9f9950af8dfc50`**. 6rabat/36kwiatów/stół Basi. Bez masowego zmieniania skali/pivotów/PPU/parentów, bez awatara i twarzy roślin. Przy checkpointcie hash ponownie potwierdzono.
- Kopia walidacyjna po imporcie bywa brudna (metadane/W2). Najpierw backup z manifestem/hashami, potem weryfikowany restore tylko tych plików. Nie kopiuj jej zmian importowych do źródła i nie używaj reset --hard.
- Lokalne helpery z tej sesji: `.../work/run-unity-validation.ps1`, `backup-baseline.py`, `switch-validation-snapshot.py`. Przejrzyj ich warunki/manifesty przed użyciem; snapshot helper celowo odmawia, jeśli zmienił się HEAD/lista/hash.
- Kompilacja bez Unity: `Tools/KompilacjaOffline/kompiluj.ps1 -Repo <source> -Cache <osobny-cache> -UnityProjectAssemblies <warm-copy>/Library/ScriptAssemblies`. Musi korzystać z prawdziwych `Unity.Collections.dll` i `Unity.2D.Animation.Runtime.dll`, bez atrap.
- Target EM: `GardenAudioP1AssetTests;GardenAudioP1PreferencesTests;SadzenieIOdzycieTests;MapaWzrostTests;MapaNagrodyTests;MapaNpcSzkieletTests;MapaNpcSzkieletScenaTests;MapaNpcRuchTests;MapaDokWarstwyTests`.
- PM najpierw `MapaGraTests.SzkieletIChodMieszkancow`, potem `MapaGraTests.NagrodyIPowrotDoGryNaOsobnymProfilu`, potem pełny komplet (w tym T01/lifecycle). `-mapaPlayDir <nowy-katalog>` zapisuje kadry; `-mapaFilmDir <nowy-katalog>` włącza obecny capture. Używaj nowego katalogu dowodów, bez nadpisywania poprzedniego.

## 9. Co jest zapisane, a czego nie należy deklarować

Źródła gry, testy, surowe ważne wyniki i to przekazanie są w gałęzi P1 na GitHub. Końcowa kontrola typów checkpointu `0f49f4a` dała 0błędów/88ostrzeżeń, nie zmienia to6FAIL ostatniego silnikowego EM. Log `Docs/Evidence/P1-Checkpoint-2026-10-20/p1-final-0f49f4a-compile.log`. Lokalne pełne logi/importbackup/scratch pozostają pod `.../work/`; duplikaty wszystkich kadrów nie są wymagane do odtworzenia kodu. Istotne niedokończone fragmenty zachowano w WIP.

**Nie deklarować:** ukończonego P1, naturalnego ruchu, odebranych czynności A8, Pana Jana A9, pełnego P2, poprawionego aktywnego budżetu, nowego zielonego CI P1, odsłuchu/60FPS/dotyku na fizycznym Androidzie. Użytkownik zlecił zapis i przekazanie tego stanu, nie ukrywanie braków ani wymuszanie zielonych testów.
