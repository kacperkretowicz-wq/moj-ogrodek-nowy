# Gotowy prompt dla następnego agenta

Skopiuj treść poniżej do nowej rozmowy. Raport i dowody są już w repo; nie zaczynaj od starej kopii z pulpitu.

---

Kontynuuj projekt **Mój Ogródek**, repo **https://github.com/kacperkretowicz-wq/moj-ogrodek-nowy.git**, gałąź **`codex/p1-2026-10-20`**. Pobierz jej aktualny HEAD, a nie main ani starszy PR #3. Najnowsze źródła są w szkicu **PR #5**: https://github.com/kacperkretowicz-wq/moj-ogrodek-nowy/pull/5. Jego bazą jest gałąź P0 `codex/continue-2026-10-20` z PR #4. Nie scalaj PR i nie wypychaj bezpośrednio do main.

**Najpierw przeczytaj:**

1. `Docs/Handoff/PRZEKAZANIE_CODEX_2026-10-20_P1_W_TOKU.md` — szczegółowy aktualny raport: co wykonano, co przerwano, błędy, pliki/commity i kolejność dalszych prac.
2. `Docs/STAN_PROJEKTU.md`, `AGENTS.md`, dokumenty i obrazy wymagane przez aktualną kartę.
3. `Docs/Handoff/PLAN_DOPRACOWANIA_2026-10-20.md` i decyzje w sekcji4 `PRZEKAZANIE_2026-10-19_wieczor.md`. Stare stwierdzenia „P0 niezaczęte” są historyczne — nie powtarzaj zakończonej pracy.
4. `Docs/Evidence/P1-Checkpoint-2026-10-20/README.md` i surowe XML; techniczne raporty oraz zachowane patche w `Docs/Handoff/WIP/`.

## Cel i wymaganie właściciela

Kontynuuj po kolei niedokończony plan P1, potem P2. **Bardzo zależy mi, żeby postacie miały prawdziwy szkielet i poruszały się naturalnie.** Nie wystarczy przesuwanie sztywnej wycinanki ani same liczniki/testy. Wymagane rzeczywiste nagrania chodu, zwrotów, zatrzymania i czynności oraz ocena stóp, kolan, łokci i szwów w grze.

## Co poprzedni agent zrobił

- P0 grupy2–4, recenzje, testy i naprawa blokowania NPC są zakończone. PR #4 ma zielone CI39404139758 na `dbc7d44`: EM233PASS/0FAIL/83SKIP, PM2/2PASS i284kontrole. PR nie scalono.
- W P1 zapisano A1/60–30FPS/ustawienia/audioCC0, animację sadzenia A2, odżycie A4, lot plonu do Spiżarni A5, źródła przenikania faz A3, nagrody A6/A7, poprawkę warstw tła doku oraz rozszerzone testy/scenariusze.
- Basia, Halina i Zdzisław mają kod prawdziwego riga:15kości/6SpriteSkin na istniejących głównych rendererach, wagi/bindpose, anatomiczne punkty A5, IK kolan i podparte stopy. Nie zmieniono oryginalnych grafik/pivotów/PPU ani chronionej sceny.
- Końcowa kompilacja całego runtime i testów checkpointu `0f49f4a`:0błędów/88ostrzeżeń, prawdziwe DLL Unity6/2DAnimation/Collections. Późniejsze commity zawierają tylko zapis raportów/logów/promptu.
- Cały stan zapisano i wypchnięto jako DRAFT PR #5. Niedokończone query motyla i rozszerzenie capture zachowano jako patche poza aktywnymi źródłami. Optymalizacji wody nie wdrożono.

## Zacznij od tych otwartych problemów

1. Ostatni rzeczywisty target EM `ebdb82e`: **57PASS/6FAIL** z63przypadków. Pięć `MapaWzrostTests` ma `ObjectDisposedException` w `MapaPrzenikanie.Odczytaj:95` przy NativeSlice. Jeden `MapaNpcSzkieletTests.PozaAnimatoraJestKopiowanaRazBezPodwojnegoZgiecia`: błąd2,321381e-5 wobec progu1e-5. Zdiagnozuj i napraw; nie podnoś tolerancji ani nie wyciszaj wyjątków bez dowodu. Rzeczywiste scenowe rigi3/3PASS, nagrody15/15PASS, ale nie oznacza to pełnego odbioru.
2. Uruchom też4nowe testy warstw doku `MapaDokWarstwyTests`, których jeszcze nie wykonano. Wcześniejsze audio/presentationEM20/20 i prawdziwy lifecyclePM2/2PASS są historycznymi wynikami, nie aktualnym pełnym P1.
3. Dedykowany PM `MapaGraTests.SzkieletIChodMieszkancow` i neutralny renderGPUA/B źródło–skóra **nieuruchomione**. Wykonaj po naprawie testów, obejrzyj obraz i nagraj rzeczywisty ruch wszystkich3postaci. Domyślny capture ma tylko90klatek/3s; zachowany patch generalizacji jest niekompletny. Dokończ wszystkie tablice/limity/pętle/podsumowania, z ogrzanym ograniczonym buforem i AsyncGPUReadback, bez udawanego gameplay.
4. Aktywna woda przekracza budżet: historyczny pełny PM ogród80draw>79,35; diagnostyka wskazała wodę85 vs settled76 oraz sadzenie+woda87/72, mapa140/135 i144/136. Zachowaj progi79/139 i wygląd/liczbę/czas efektów. Raport waterdraw opisuje pulę12×(LineRenderer+2krople) i kandydat agregacji według order/materialu. To analiza, nie gotowa poprawka.
5. Pełny aktualny EM/PM, budżety i odbiór A2–A7, safearea/przerwania oraz DepthRule po nowych przypisaniach sortowania. Dedykowany PM nagród `NagrodyIPowrotDoGryNaOsobnymProfilu` też nieuruchomiony. Nie aktualizuj baseline bez audytu i oględzin.
6. Dopiero potem A8 pełne czynności z kontekstem/rekwizytem, A9PanJan i P2 według raportu. Halina_Water/Walk są puste; Zdzisław ma błędne ścieżki BlendTree; klip Basi5,8s wymaga pełnego postoju/powrotu. Nie deklaruj tych czynności jako gotowych. Prezentacja nie nalicza wody/monet/plonu.

## Środowisko i zasady

Pracuj w `C:/Users/kretowicz_k/Documents/Codex/2026-10-20/pol-2/work/moj-ogrodek` lub nowej poprawnie zweryfikowanej kopii tej gałęzi. Dirtycheckout `C:/Users/kretowicz_k/Desktop/moj ogrodek nowy` pozostaw nietknięty. Unity6000.6.5f1/Built-in/uGUI; testy tylko ukryty batchmode zGPU w osobnej kopii, bez -nographics i bez klikania żywego Editora. Jeden operator. RunnerCI `bok016-ogrodek` to ten sam fizyczny PC: nie uruchamiaj równocześnie lokalnegoUnity/kompilatora i CI/pomiarów.

Warmcopy `.../work/moj-ogrodek-baseline` ma zaimportowane DLL i backup importów; sprawdź HEAD/status/manifest przed zmianą refu. Importowych327tracked/8untracked nie przenoś do źródeł. Helpery/komendy odtworzenia opisano w raporcie operatora i `WIP/LocalValidation/`; nie stosuj scratch ani patchy w ciemno.

Chroniona T02 `Assets/Scenes/MojOgrodekSprite.unity` SHA256 **a8d5597e5ae990a94c66ad2f3083ee182b2f64e3306d1950dd9f9950af8dfc50**:6rabat/36kwiatów/stół Basi. Bez awatara, twarzy roślin, masowej zmiany skali/pivotów/PPU/parentów. `NativeGarden` pozostaje właścicielem ekonomii/save.

Telefonu teraz nie mam — T17 czeka, lokalnyEditor/build go nie zastępuje. Zgodziłem się na publikację testowanej pracy i zapis bieżącego szkicu, **nie na merge**. Zachowuj różnicę między kodem, kompilacją, wykonanym testem, odbiorem obrazu i testem urządzenia. Aktualizuj raporty i pokazuj konkretne wyniki. Nie rozpoczynaj planu od nowa i nie nazywaj P1 skończonym, dopóki otwarte bramki nie przejdą.
