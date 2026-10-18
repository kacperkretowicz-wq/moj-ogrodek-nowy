# Mój Ogródek — kontynuacja mapy 18.10.2026

## Zakres i zasady przekazania

Worktree: `C:/Users/Zdalny/Desktop/Nowy folder (4)/wt-mapa`, gałąź `claude/mapa-wg-zdjecia`, HEAD wejściowy `108c8de`. Unity 6000.6.6f1, Built-in RP, portret 1080×2340. Przejęto niezacommitowane zmiany; snapshot wejścia `Logs/MapaContinuation20261018/dirty-entry-snapshot.zip` i `entry-sha256.json` obejmują 472 pliki.

To przekazanie techniczne, bez deklaracji odbioru właściciela ani jakości na telefonie. Unity obsługiwał wyłącznie główny operator przez osobne batchmode na worktree. Nie sterowano otwartym Edytorem właściciela, nie używano telefonu, nie instalowano pakietów ani nie pobierano nowych assetów. Scenę mapy oraz jej .meta generuje wyłącznie Tools/Mapa; chronione T02 pozostaje nietykalne. Kod/dokumentacja mają CRLF, PowerShell ASCII. Źródła AI niezmienione, domyślny ton 0,25.

Wyniki V7 dotyczą finalnego kodu i assetów. Wcześniejsze przebiegi zachowano oddzielnie jako historię.

## Finalny zestaw dowodów V7

| Zakres | Wynik finalny / lokalizacja |
|---|---|
| Pipeline, testy offline, rekonstrukcja i alfa tabliczek | 38/38 PASS; pełny pipeline, max rekonstrukcji 0; atlas tabliczek 9/9 PASS — `qa/pipeline-po.json`, `qa/tabliczki-bez-liczb/generated-check.json` |
| Kompilacja i EditMode, 19 testów | 19/19 PASS, 60,0574368 s — `qa/testy/final-em-5.xml` |
| PlayMode z prawdziwym zakupem m08 i reloadem | 1/1 NUnit PASS, 171 kontroli, 181,3891786 s NUnit / 174,88 s scenariusza — `qa/testy/efekty-film-7.xml`, `efekty-film-7-wynik.txt` |
| Ogród: czas i draw calls z 180 klatek | 8.887 ms; draw last/mean/min/max 75/75.13/73/77; PASS +15% |
| Mapa: czas i draw calls z 180 klatek | 14.865 ms; draw last/mean/min/max 126/125.75/125/126; PASS +15% |
| QA obrazów, wyjątki i przegląd operatora | 27/27 PNG, 0 MissingReferenceException/ShouldRunBehaviour/CS/shader errors; przegląd kadrów i porównań wykonany — `qa/po-efekty/`, `qa/porownania-efekty/`, `qa/PRZEGLAD_2026-10-18.md` |
| Film, komplet klatek i jawne metryki tempa | 4 × 90 kolejnych klatek; 4 zweryfikowane WebM VP8 1080×2340; odtwarzanie nominalne 30 fps; tempo capture ocenione osobno — `qa/filmy/`, `qa/filmy-podglad/`, `qa/filmy/podsumowanie.json` |
| Android offline/IL2CPP, APK i SHA256 | Succeeded, 0 błędów; IL2CPP ARM64 offline; 100466563 B — `Logs/Builds/MojOgrodek-final-v7-offline.apk` — `bb5ed8b478e44fce1a54c504ea578694166b8f301ee44c8d0c9d6b37a494f2ef` |
| VIBRATE w finalnym manifeście i gotowym APK | PASS: scalony manifest oraz aapt dump permissions gotowego APK |
| Hash źródeł AI/T02, zachowanie wejścia/importu | PASS: 19 PNG przed + qa.txt, 3 źródła AI, scena T02, 199 .meta W2 i ProjectVersion zgodne z wejściem/HEAD według odpowiednich manifestów |
| Commit na tej gałęzi, bez pushu | Dokument jest częścią lokalnego commitu tej gałęzi (identyfikator: `git log -1 --oneline`). Bez pushu. |

## Wyniki wcześniejszych etapów — zachowana historia

| Etap | Potwierdzony wynik i znaczenie |
|---|---|
| Historia 17.10 | 11 EditMode / 35 kontroli PlayMode; dotyczy starego kodu |
| Baza kontynuacji | 11 EditMode PASS; PlayMode 1/1 i 98 kontroli PASS; pełny reload/offline |
| Pierwsze efekty | 17 EditMode PASS; PlayMode 1/1 i 143 kontrole PASS, 55,65 s testu |
| Film 1–3 | Timeout 150 s; następnie timeout NUnit 180 s mimo tekstowego WYNIK PASS; potem NUnit PASS/152, lecz synchroniczne ReadPixels zaburzało tempo |
| Film 4 | NUnit 1/1, 162 kontrole PASS, 186,93 s testu; 360 PNG async; później film ujawnił wady kępy |
| Film 5 | NUnit 1/1, 169 kontroli PASS, 208,639 s; płatny zakup m08; pozostały defekty obrysu/podmalowania |
| QA z callbackiem | 27 PNG i exit 0, ale 27 MissingReferenceException; przebieg NIEZALICZONY |
| EM3 po poprawce lifecycle | 17/18 PASS; jedyny błąd testowej sceny Additive/untitled, bez CS/MissingRef |
| EM4 po poprawce fixture | 18/18 PASS, 55,758 s; NewPreviewScene/ClosePreviewScene i prawdziwe Camera.Render |
| Powtórzone QA2 | 27 PNG, MissingReferenceException=0, ShouldRunBehaviour=0, Shader error=0, error CS=0 |
| Film 6 / PMv6 | NUnit 1/1 PASS, 169 kontroli, 187,991 s testu / 182,63 s scenariusza; przed poprawką własnych tabliczek |
| Android V6 | Succeeded, 0 błędów, 4,1 min; build pośredni sprzed własnych pustych tabliczek |

Dowody etapów: `Docs/Evidence/Mapa/qa/testy/` — `kontynuacja-*`, `efekty-*`, `final-em-3.xml`, `final-em-4.xml`, `efekty-film-6.xml`, `qa-callback-niezaliczony.json`, `final-qa-wynik.json`, `android-v6-posredni.json`. Nie nadpisywać nieudanych XML ani usuwać ich na podstawie późniejszego PASS.

## Pipeline, fizyczna sylwetka i ograniczenia grafiki

- `unity.py:export_library()` wybiera stronę `strona` i wysokość danej strony, zamiast strony 0. Kontrola 95 wycinków: 60 ze strony 0, 35 ze strony 1, brak niezgodności; tabliczka 13 ma właściwą deskę ze strony 1. Test atlasów obejmuje różne wysokości stron.
- Dziesięć potwierdzonych płatów trawy/drogi należy w całości do podłoża; nie pozostają ruchomymi sprite’ami. Rekonstrukcja po V5: 14 160 168 pikseli, średnia/p99/max=0, 753 sprite’y zdjęcia. To dowód złożenia nieruchomego obrazu, nie idealnego tła odsłanianego ruchem.
- Film ujawnił rzeczywiste rozdzielenie fizycznego iglaka 074/075: dziury korony należały do plot-8, pień do liściaste 179 / innej kępy, a known/over/halo zachowywały nieruchomy obrys. Sama wspólna transformacja nie naprawiała ownership.
- Lokalna reguła V5: 25 522 texele 3x, box `[430,484,501,578]`, guard sześciu źródłowych ID/boxów i SHA256 kolorów ROI; stopa `[465.67,572]`, sortowanie 572. Oba segmenty mają wspólną kępę, podstawę 2,64 i wysokość 0,84. Nie zmieniono source RGB ani AI.
- Kontrola faktycznych atlasów V5: 0 brakujących texeli, 0 alfy poza konturem i 0 kopii wewnątrz sąsiadów plot-8 / 165 / 174 / 179. V4 poprawił trawiasty klin przy pniu i lewy AA; V5 dodał 151 wybranych texeli prawego/dolnego AA. Kandydat 152 miał jeden odrzucony teksel trawy `(1472,1589)`.
- Pozostaje cienka kremowa obwódka proceduralnego podmalowania przy odsłonięciu. W rzeczywistych kadrach 895/895 pikseli prawej pozy i 772/866 lewej odpowiadało toned ground z tolerancją 3 RGB; to nie kopia source ani powód dalszego przejmowania trawy. Nie ukrywano ograniczenia zerowaniem amplitudy.
- Przywrócono lokalne jasne liście liściastych 018/024/026 oraz 66 texeli konturu iglaste 086: raw liściaste 198 = 6, liściaste 207 = 60, z kontrolą oryginalnego właściciela/boxu/skali 3. Odrzucono samodzielne łuki liściastych 051/053 jako oderwane fragmenty.
- Iglaste 086 nadal zawiera obce elementy; rzeczywiste iglaste 051/053 są grupami 050/052 z niepełnym ownership SLIC. Nie mylić ich z liściastymi051/053. Nie tworzono nowych ręcznych sylwetek tych drzew i nie deklaruje się odbioru wszystkich kęp.
- Las produkcyjny: tylko pełne `swierk_01/04/07`, wagi 3/3/2, 447 drzew, atlas 1024×512. Pozostałe 12 PNG są zachowanymi referencjami, bez akceptacji do klonowania. Biblioteczny swierk_01 używa tej samej maski/stopy co 074.
- Etap po V5 i liściach/086: pełny pipeline PASS, 36 testów offline PASS, zasłony Halina 4 / Basia 5 / Zdzisław 0; QA wycięć 756 obiektów, 8 flag koloru, 0 niezgodności atlasu. Flagi wymagają oględzin, nie są oceną jakości.

Dowody: `qa/sylwetka074/{README.md,raport.json,actual-alpha-check.json,source-maska-ground-v5.png,library-check.json}`, `qa/sylwetka074/ograniczenie-podmalowania/`, `qa/wyciecia-po/`, `Docs/Evidence/Mapa/roznica.json`. V3/V4 i odrzucone kandydaty pozostają w Logs. Segmentacji nie powtarzano.

## Runtime, zapis i reakcje

- Wiatr jest afiniczny w worldY, z identycznymi parametrami całej kępy kodowanymi w kolorze; dotyk daje wszystkim segmentom tę samą translację X. Reset przy końcu i OnDisable zachowuje bazowe pozycje, skale i rotacje. Rośliny rabat mają sway/pop bez początkowego pozornego sadzenia.
- Kamera: priorytet rabat/NPC/obiektów przed doubletapem tła, stopniowy zoom do minimum, pinch z kotwicą, inercja i gumka wewnątrz pokrytego tła, UI raycast. Nogi NPC animują grafikę pod istniejącymi kośćmi, z przeciwfazą, powitaniem i resetem.
- Nowy profil: NativeGarden.Awake przygotowuje sześć pustych rabat przed pierwszym Save; MapaGra nie czyści wczytanego ogrodu. NativeGarden pozostaje właścicielem ekonomii i zapisu; prezentacja nie nagradza monetami.
- Prawdziwy reload używa nowej instancji NativeGarden, tego samego izolowanego pliku i 120 000 ms offline. Sprawdza 14 rabat, rośliny/cykle, mapUnlocks i monety. W PMv6 wzrost polany 0,200000→0,266667, wilgotność 79,8121; bez automatycznego zbioru.
- Naprawiono realny placeholder prośby Haliny: Unity serializowało pusty inline DTO jako obiekt z id 0 / count 0 / itemId pustym. Have() mogło dopisać pusty stock i unieważnić zapis. Ensure() rozpoznaje ten wąski placeholder, Have() nie odpytuje pustego gatunku; prawdziwe prośby zostają.
- Guardy szybkich akcji działają również na prawdziwym HUD. Udane odsączanie emituje Drained po zapisie; mapa i HUD używają jednego zdarzenia audio/haptyki. Zakup weryfikuje poprzednie miejsca i odrzuca duplikaty.
- Efekty: jeden czas cieni chmur w trzech shaderach, słabszy górny wiatr pól/tabliczek, trzy szyby, pojedyncza ryba/ptak i istniejący dym ze wspólnym podmuchem, animacja panelu i pula sześciu monet wyłącznie prezentacji wydatku. Materiały/pule są tworzone poza normalnym Update; reset czyści aktywne efekty.

## Regresje szkła i callbacka — przyczyny oraz naprawy

Stałe trzy warianty szkła dały rzeczywistą regresję Ogrodu: max 81 / last 80 draw calls przy limicie 79,35. Naprawa utrzymuje trzy klony, ale przypina je wyłącznie przy `|faza|<0,32 s`; poza pulsem wraca wspólny materiał. Camera.onPreCull i shader używają wspólnego `_MapaSzkloCzas`, cykli 14/16/18 i offsetów 0/4,1/8,2. Highlight zachowuje własny materiał i kopiuje parametry szkła także poza pulsem. Test renderuje OFF 10 → peak → OFF 10.

Ręczny Awake w EditMode nie gwarantował OnDestroy. Renderuj→RenderujQa otwierało scenę ponownie, a statyczny onPreCull trzymał zniszczony MapaWiatr: 27 MissingReferenceException mimo exit 0. Dodano idempotentne ZwolnijZasoby, jawne finally w Renderuj/RenderujQa/DiagnostykaKep i guard `!this` przed isActiveAndEnabled. Sprzątanie usuwa własny delegat, przywraca bazę, zwalnia klony i nie czyści cache tonu lasu ani nowej instancji. Nowy test obejmuje Awake×2, cleanup×2, reinit i zamknięcie podglądu bez cleanup, potem rzeczywiste Camera.Render; fixture NewPreviewScene naprawiono po EM3, EM4 = 18/18 PASS.

## Tabliczki po zakupie — nowa poprawka V7

PMv6 ujawnił ślady po zakupie m08: MapaMiejsce.Ustaw podmieniało tab8 na generyczną pustą tabliczkę z tab1 o innej geometrii/alfie. Dodano `public Sprite tabliczkaBezLiczby`; Ustaw wybiera własny wariant przed dotychczasowym fallback argumentem, bez zmiany transformacji/skali.

Kontrakt generatora: dziewięć pustych wariantów z dokładną alfą całego oryginalnego runtime rect z halo, identycznymi width/height, pivot i PPU 300; tab 13 ma osobne źródło. Wspólny atlas i per-place binding: PASS: atlas 1024×1024, dziewięć sprite’ów i dziewięć bindingów; 0 zmian alfy i RGB poza maską glifu. Finalny wygląd/inpainting: Obejrzano źródło/wariant 1:1 oraz rzeczywisty zakup m08 w filmie V7; geometria zachowana. Istniejące ubytki papieru pozostają, co opisuje dowód tabliczek.

Nowy EditMode wymaga dokładnie dziewięciu ownblank, różnych od cyfrowych oryginałów, i zgodnej geometrii. Dwie kontrole PM po prawdziwym kliknięciu Kup m08 sprawdzają wybór własnego sprite’a i world bounds po podskoku 0,42 s. Bazowe bounds są pobierane przed rejestracją; końcowe po klipie, kamera/GPU wiatr nie zmieniają CPU Renderer.bounds. Kontrole m08 wymagają `-mapaFilmDir`; wcześniejsze EM4/PMv6 nie zawierały tej poprawki. Ich finalne wyniki są w tabeli V7 powyżej; alfa jest weryfikowana offline bez dublowania readbacku EM.

## Budżet PC i znaczenie filmu

Historia: Ogród 15,04 ms / 69 draw, Mapa 20,99 ms / 121 draw. Limity +15%: 17,296 ms / 79,35 i 24,1385 ms / 139,15. Pomiar ma RT 1080×2340, kontrolowaną obsadę sześciu rabat, 10 klatek rozgrzewki i 180 próbek przed capture, bez limitu FPS/vSync. Batches Count=0 nie jest użyteczną metryką.

PMv6 przed zmianą tabliczek: Ogród 11,663 ms, draw mean 70,09 / min 68 / max 71 / last 70; Mapa 15,489 ms, mean/min/max/last 128; 1574 SpriteRenderer. Wszystkie cztery bramki +15% PASS tego etapu. Końcowy pomiar V7 po nowym atlasie znajduje się w tabeli powyżej i `qa/wydajnosc-efekty.json`.

Film V7: 4 × 90 kolejnych klatek, 95/95 AsyncGPUReadback na klip, błędy 0. Nominalne odtwarzanie 30 fps; wszystkie tempoZgodne=false. Średnie unscaledDelta 33.33–41.37 ms, maksimum 125.03 ms. Pliki dokumentują pozy/reakcje i kolejność, a nie stałe tempo urządzenia; metryki i źródła zachowano w qa/filmy/podsumowanie.json.

## Audio, haptyka i Android offline

GardenAudioFeedback jest jednym właścicielem czterech głosów. Drewno/liście/woda to warianty pitch/gain istniejących klipów, nie nowe nagrania. Guard materiałów 80 ms, pula nie ucina zajętego głosu. Dźwięk i wibracje mają osobne przełączniki; przyjęta akcja daje żądanie 12 ms z guardem 80 ms. JNI ma cache obiektów/metod/jvalue[], bez pętli Update. Zwykły tap/gest nie wibruje.

HapticRequests liczy przyjęte żądania także w Edytorze; PerformedHaptics oznacza JNI bez wyjątku, nie zmierzony ruch silnika; HapticsSupported w Editor = false. Odsłuch, fizyczna siła/długość wibracji, ASTC i FPS telefonu nie były testowane.

Hook dodaje VIBRATE idempotentnie do wygenerowanego manifestu. Dokładny argument `-mapaOfflineBuild` dopisuje offline = true na końcu settings.gradle, pozostawiając pluginManagement pierwszy. Używano zainstalowanego Unity/JDK/SDK/NDK/Gradle i istniejącego cache, bez pobrań. Pierwszy build 7,5 min potwierdził IL2CPP/ARM64 oraz VIBRATE w scalonym manifeście i APK; był sprzed masek. V6 zakończył się sukcesem i ma APK 99 985 329 B, lecz jest sprzed tabliczek; metadane/hasha przechowuje android-v6-posredni.json. ProjectSettings po obu buildach przywrócono bajtowo z bezpośrednich kopii sprzed buildu. Końcowy build V7 oraz manifest sprawdzono oddzielnie; dane znajdują się w tabeli i `qa/android-build.json`. ProjectSettings V7 również przywrócono z bezpośredniej kopii.

## Zachowanie wejścia, staging i domknięcie

191 śledzonych .meta W2 i ProjectSettings/ProjectVersion.txt różniły się od HEAD już na wejściu; audit potwierdził zgodność z snapshotem. Zachować ich wejściowe bajty i pozostawić poza stagingiem mapy, bez resetowania do HEAD. Osiem nieśledzonych shadow*.meta W2 też istniało przed rundą: zachować, nie stage’ować. Listy: `import-noise-w2-tracked-paths.txt`, `preserve-eight-shadow-meta.txt`, `import-noise-audit.json` w Logs/MapaContinuation20261018.

Nowe/właściwe .meta mapy i scena powstają przez generator Tools/Mapa, nie ręczne YAML. Źródła AI i chroniona scena T02 mają dowód hashy `qa/zrodla-i-t02.json`; domyślny ton pozostaje 0,25. `qa/przed/` (19 PNG) zachowano; `qa/po/` (19 PNG) i późniejsze 27 PNG mają oddzielne katalogi; nie nadpisywać dowodów wcześniejszych niepowodzeń.

Finalne testy, pomiar, build, hashe i staging sprawdzono. Dokumentacja i dowody wchodzą w lokalny commit na podanej gałęzi, bez pushu. Następny etap jakości grafiki: podmalowanie odsłaniane ruchem i pełne przypisanie fizycznych sylwetek pozostałych koron. Cienki ślad074 oraz pozostałe potwierdzone defekty pozostają jawne; brak deklaracji odbioru wszystkich wycięć.

Znane ostrzeżenia ładowania V7: EventSystem ×2 (start/reload), AudioListener ×1 (reload). To przejściowy overlap addytywnego silnika; MapaGra.Podlacz wyłącza stary listener/kamerę i usuwa mapowy EventSystem. Ostrzeżenia nie powtarzają się podczas capture; ten sam wzorzec występował w PM4–6. Pozostałe ostrzeżenia kompilatora dotyczą istniejących obsolete API/UAC, bez błędów CS.

Dalsze ograniczenie prezentacji NPC: istniejący już w HEAD108c8de zwrot przez skalę X trwa0,18s czasu gry. Przez1–2 nominalne klatki30fps postać może być bardzo wąska (filmV7,klatka12). Nowe nogi nie zmieniają skali rodzica; nie dodawano kierunkowych zestawów sprite’ów. Obecna animacja obrotu pozostaje do dalszego dopracowania.
