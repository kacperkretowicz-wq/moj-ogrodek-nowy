# Szkielet NPC — końcowe przekazanie, 2026-10-20

## Zatrzymanie i zabezpieczenie

Na ostatnie polecenie użytkownika zatrzymano rozwój. Nie uruchamiałem Unity ani kompilatora przy zamykaniu. Nie wypychałem gałęzi; push i główne przekazanie wykonuje root.

- Repo: `C:\Users\kretowicz_k\Documents\Codex\2026-10-20\pol-2\work\moj-ogrodek`
- Remote: `https://github.com/kacperkretowicz-wq/moj-ogrodek-nowy.git`
- Gałąź: `codex/p1-2026-10-20`
- HEAD po zabezpieczeniu mojej ostatniej pracy: **`b4623091501a4163e95fde967120447f66f84645`**.
- Moja jedyna niezatwierdzona zmiana, odczyt kontekstu motyla w `Assets/Scripts/Mapa/MapaZycie.cs`, została zapisana jako **`Docs/Handoff/WIP/A8-motyl-query-2026-10-20.patch`** i zatwierdzona w tym commicie. Następnie przywróciłem wyłącznie ten plik źródłowy do HEAD. Kod zapytania nie jest obecnie aktywny.
- Sprawdziłem `git apply --reverse --check` przed przywróceniem i `git apply --check` po przywróceniu; patch daje się zastosować do obecnego źródła. Nie uruchomiono jego kompilacji ani testów.
- Patch zawiera wymagane przez format diff wiersze kontekstu ze spacją. Zwykły `git diff --cached --check` zgłasza trzy takie wiersze; sprawdzenie z lokalnym `core.whitespace=-blank-at-eol` przechodzi. Nie zmieniałem konfiguracji repo.
- Innych plików WIP/evidence nie dodawałem do swojego commita.

## Zatwierdzona implementacja

Własne pliki produkcyjne i testy:

1. `Assets/Scripts/Mapa/MapaNpcSkora.cs` + `.meta`
2. `Assets/Scripts/Mapa/MapaNpcSzkielet.cs` + `.meta`
3. Minimalny adapter `Assets/Scripts/Mapa/MapaNpc.cs`
4. `Assets/Tests/EditMode/MapaNpcSzkieletTests.cs` + `.meta`
5. `Assets/Tests/EditMode/MapaNpcSzkieletScenaTests.cs` + `.meta`

Moje checkpointy w historii:

- `dd00793bd6e4c549beccd792a894e533f7869d9e`: rzeczywisty SpriteSkin i pierwsza wersja chodu.
- `d8b02bbc8afaa0f4f2849e25f5bc2647666be977`: tessellacja ograniczona do oryginalnych trójkątów/UV, długości kończyn, testy.
- `0c6fab3f19485ae0eae71ee4d534dcbe6a561823`: poprawne jawne typy wielokrotnych deklaracji C#.
- `c90620c16871706815991de494b994b6b436db28`: wyłączenie samego MapaNpc resetuje chód, stan Walking i kotwice.
- `ebdb82eea0c37c2ad46921df7f18c0d1da5b3c1c`: jawne punkty anatomiczne z A5, offset źródło→kość, jednolity podział wspólnych krawędzi, testy prawdziwej sceny.
- `b4623091501a4163e95fde967120447f66f84645`: wyłącznie zachowany patch odczytu motyla.

### Co jest rzeczywiste w kodzie

- 15 kości na NPC: miednica/tułów/głowa oraz dwa łańcuchy bark–łokieć–dłoń i biodro–kolano–stopa. Sześć głównych warstw jest odkształcanych przez SpriteSkin na istniejących SpriteRendererach.
- Runtime kopia Sprite zachowuje texture/atlas, PPU i pivot; bindpose jest jawny. Siatka i barycentryczne UV pozostają wewnątrz geometrii źródłowej. Wspólny poziom podziału trójkątów usuwa T-junction na wspólnej krawędzi. Wagi są normalizowane.
- Animator zapisuje stare kanały, nowy helper czyta je z offsetem anatomicznym i sam zapisuje nowe kości. Kolejność LateUpdate riga 5, SpriteSkin 10. Brak dwóch zapisujących tę samą nową kość.
- Chód bierze fazę z przebytej drogi: dwuczłonowe IK, stałe długości, kontakt stopy, wcześniejszy koniec podpory przy braku zasięgu, maksymalne zgięcie kolana 115°, unoszenie stopy, przeciwne ramiona, niewielki ruch miednicy/tułowia/głowy.
- Stary bounce/squash jest pomijany po poprawnym podłączeniu riga; fallback starego ruchu pozostaje przy niepowodzeniu.
- `MaRuchNog`, `KatLewejNogi`, `KatPrawejNogi` w MapaNpc czytają faktyczne nowe kości, jeśli rig jest gotowy.
- Zachowana wcześniejsza 19-wierszowa poprawka P0 unikania NPC.
- Szkielet nie dodaje rendererów, materiałów ani tekstur. Basia ma wcześniejsze dodatkowe renderery rąk do czynności/powiek/whole; nie wolno zakładać łącznie sześciu rendererów na postać.

### Publiczne odczyty przydatne do odbioru

`MapaNpc.Szkielet` oraz w MapaNpcSzkielet: `Gotowy`, `LiczbaSkor`, `LiczbaKosci`, `FazaKroku`, `UdzialChodu`, `OdsuniecieStop`, kąty ud/kolan, `ZgiecieLewegoKolana`/prawego, `LewaStopaPodparta`/prawa, pozycje stóp, błędy kotwic, współczynniki rzeczywistego rozciągnięcia obu segmentów obu nóg, przesunięcie stopy na klatkę.

`BladPozyZrodlowej()` porównuje wszystkie zdeformowane wierzchołki ze źródłem. `Krok(dt, punktPodloza, idzie, obraca)` pozwala testować rzeczywiste kości przy 30/60 Hz. `Wstrzymaj()` czyści obciążenie chodu. Editor-only `WidokZrodlowyDoOdbioru(bool)` przełącza te same renderery na source/skin do GPU A/B.

## Faktyczne wyniki walidacji

Operator: `/root/validation_setup`; pracuje na `work\moj-ogrodek-baseline`, jedyny operator Unity na wspólnym PC. Odczytałem istniejący XML, nie uruchamiałem nowego przebiegu.

Artefakty: `C:\Users\kretowicz_k\Documents\Codex\2026-10-20\pol-2\work\unity-validation\p1-ebdb82e-editmode\results.xml`, `summary.json`, `unity.log`.

- Ref badanego szkieletu: `ebdb82e`.
- `MapaNpcSzkieletScenaTests`: **3/3 PASS** na rzeczywistych hierarchiach źródłowej sceny.
- `MapaNpcSzkieletTests`: **11/12 PASS**.
- FAIL: **`PozaAnimatoraJestKopiowanaRazBezPodwojnegoZgiecia`**, oczekiwano błędu `< 9.99999975E-06`, otrzymano **`2.321381E-05`**. Przyczyna nie jest jeszcze potwierdzona. Hipoteza do sprawdzenia: rozkład skali/rotacji przy niejednorodnej skali rodzica. Nie zmieniać progu bez ustalenia przyczyny i obrazu GPU.
- Cały wybrany przebieg: **57 PASS / 6 FAIL / 63**, exitCode2. Pozostałe pięć FAIL jest w `MapaWzrostTests` z `ObjectDisposedException`; to osobny zakres, opisany przez pozostałych agentów.
- Kompilacja do uruchomienia tych testów rzeczywiście nastąpiła w Unity. To nie jest jeszcze pełny PASS projektu.
- Nadal brak potwierdzonego pełnego PlayMode dla nowego riga, neutralnego GPU A/B, pomiaru draw/batches po SpriteSkin i nagrań faktycznej naturalności.
- Brak telefonu: T17 urządzenie pozostaje niewykonane.

## Scena chroniona

`Assets/Scenes/MojOgrodekSprite.unity` nie była edytowana. Ostatni odczyt SHA256 po zapisaniu WIP:

`a8d5597e5ae990a94c66ad2f3083ee182b2f64e3306d1950dd9f9950af8dfc50`

Nie zmieniałem źródłowych A5, pivotów, PPU, sześciu rabat ani 36 kwiatów.

## A8 — pozostałe zadania i znane pułapki

A8 nie jest wdrożone: brak nowych rekwizytów, kompletnej fazowej czynności i wyboru celu. Zachowany patch dodaje jedynie cache rendererów istniejących motyli oraz odczyty `NajblizszyWidocznyMotyl(Vector2,float)` i `CzyMotylWidoczny(Transform,Vector2,float)`. Sprawdza faktyczną pulę, aktywność, kamerę/cullingMask, alfa i viewport. Nie tworzy ani nie przesuwa motyla. Można wrócić do niego przez `git apply Docs/Handoff/WIP/A8-motyl-query-2026-10-20.patch` po przeczytaniu i sprawdzeniu aktualnego źródła.

- **Halina_Water.anim i Halina_Walk.anim są puste**. Trigger pustego klipu nie tworzy podlewania. Potrzebna nowa poza na nowych kościach.
- Zdzisław ma błędnie powiązany BlendTree obserwacji motyla: oryginalne klipy mają `SourceResidentCutout/...`, rzeczywista kopia `Visuals/SourceResidentCutout/...`; retargeter obsługuje tylko AnimationClip, pomija BlendTree. Bezpiecznie odtworzyć poprawny gest własną warstwą prezentacji.
- Basia ma poprawny natywny klip bukietu długości5,8s, a dawne losowe postoje1,5–4s mogą go urwać. Potrzebny pełny cykl i powrót przed ruszeniem.
- Basia ma dodatkowe dawne segmenty upperarm/forearm. Czynność musi wykluczyć podwójne obrysy i nakładanie starych/nowszych warstw.
- Obecne maski A5 mają ostre szwy i część rękawa w tułowiu. Przy większych gestach może ujawnić się szczelina; nie ma jeszcze nagrania potwierdzającego ani wykluczającego ten problem. Neutralny test nie potwierdza zgiętej pozy.
- Podlewanie: widoczna konewka i strumień/krople, rzeczywisty widoczny kwiat w zasięgu; bez celu idle, bez naliczania wody. Bukiet: prawdziwa stacja/stragan i dłoń związana z łodygą. Motyl: prawdziwy widoczny cel.
- Root zatwierdził maksymalnie2 dodatkowe renderery lub ogrzane UI Images z istniejących atlasów/katalogu dla rekwizytów, maksymalnie2 mocne czynności naraz, po pomiarze budżetu. Pomysł konewka+krople w jednym SpriteSkin i kwiat w drugim rendererze nie został zaimplementowany.
- Brak zmian wilgotności, monet, zapasów, historii ani save z gestów prezentacyjnych.
- Budżet nadal: ogród≤79, mapa≤139. Ostatnia wcześniejsza mapa137. Ta sama liczba rendererów nie potwierdza tego samego batchingu po SpriteSkin.

## Kolejność wznowienia

1. Zweryfikować remote/branch/HEAD i przeczytać główne przekazanie root. Nie uruchamiać drugiego Unity równolegle do operatora/CI.
2. Zdiagnozować jeden FAIL Animatora na tym samym ref, zachowując dokładne progi; oddzielny checkpoint.
3. Dokończyć rzeczywisty PlayMode i GPU source/skin A/B z izolacją aktora oraz pomiarami maksymalnego błędu podpory, długości kończyn i przeskoku stopy. Progi i ruch muszą dotyczyć nowych kości.
4. Nagrać prawdziwy chód i zwrot wszystkich3 postaci; ocenić szwy, zginanie stawów, stopy i naturalność. Pomierzyć rendering. Nie przedstawiać samych liczników jako dowodu naturalności.
5. Dopiero potem osobny checkpoint A8: kontekst, pełne fazy, rekwizyty, anulowanie i bezpieczny powrót. Sprawdzić faktyczną grę, nie sztucznie ustawiony cel capture.
6. Nagrać pełną czynność każdej postaci. Bazowy capture3s jest za krótki na klip Basi5,8s; zaplanować6–9s w ograniczonej rozdzielczości i poprawne metadane czasu. Root ma oddzielną integrację capture w MapaScenariusz.
7. Po pełnych testach/odbiorze root publikuje uzgodniony PR. Telefon/T17 pozostaje osobnym odbiorem, gdy użytkownik będzie miał urządzenie.

## Pozostałe materiały robocze

`work\skeletal-prep\README.md`, `hierarchy.txt`, `inspect_scene.py` oraz `MapaScenariusz-adapter.cs` to materiały pomocnicze. Adapter jest scratch, nie w Assets. Nie stosować go w ciemno: root rozwinął własny wariant w oddzielnych commitach/patchu.

Stan źródeł po moim ostatnim commicie był czysty. Pozostały tylko nieśledzone materiały pozostałych agentów w `Docs/Evidence/P1-Checkpoint-2026-10-20/` oraz cztery dokumenty/patch root w `Docs/Handoff/WIP/`; root ma je zabezpieczyć i opublikować wraz z głównym przekazaniem.
