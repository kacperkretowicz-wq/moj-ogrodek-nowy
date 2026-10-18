> **Repozytorium „Mój Ogródek - nowy” (`moj-ogrodek-nowy`, od 18.10.2026).** Następny agent AI zaczyna od
> [Docs/Handoff/INSTRUKCJA_DLA_NASTEPNEGO_AGENTA.md](Docs/Handoff/INSTRUKCJA_DLA_NASTEPNEGO_AGENTA.md) i
> [Docs/Handoff/RAPORT_STANU_2026-10-18.md](Docs/Handoff/RAPORT_STANU_2026-10-18.md).
>
> **Stan projektu i przekazanie pracy: [Docs/STAN_PROJEKTU.md](Docs/STAN_PROJEKTU.md) — czytaj najpierw.**

# ember-isles-unity — Mój Ogródek (Unity 6000.6.5f1)

> **Repozytorium (T00, 14.10.2026).** Nowa, czysta historia od stanu projektu z 14.10.2026
> (z niezacommitowaną pracą ostatniej sesji Codexa).
> Poprzednia historia: lokalna gałąź `unity/port-2026-10-13` (ostatni commit `ef6423f30a4da3eac452cb7135572af9141052c2`)
> w repo `kacperkretowicz-wq/ember-isles`; ostatni commit webowej gry na domyślnej gałęzi ember-isles:
> `ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff` (12.10.2026). Tamto repo nie było przepisywane.
>
> - Grafiki/audio/fonty przez **Git LFS** (`git lfs install` przed klonem).
> - Serializacja Unity: Force Text. Scalanie YAML: skonfiguruj UnityYAMLMerge lokalnie:
>   `git config merge.unityyamlmerge.driver '"<Unity>/Editor/Data/Tools/UnityYAMLMerge.exe" merge -p %O %B %A %A'`
> - CI: `.github/workflows/ci.yml` (GameCI). Wymaga sekretów `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`.
> - Plan produkcji: `Docs/Plan/` (start: `Docs/Plan/PLAN_PRODUKCJI/04_INSTRUKCJE_DLA_AGENTOW.md`).

---
# Mój Ogródek — eksperyment Unity 6

## Aktualny cel od 14.10.2026

Pełna specyfikacja użytkownika jest zapisana w `AGENTS.md` i `UNITY_RULES.md`.
Obejmuje referencyjne postacie Chibi, pięć narzędzi `Ogrodek AI`, nowe lokacje,
warstwowe stacje, twarze roślin i nowe wejścia HUD. Zastępuje wcześniejsze
ograniczenia kierunku wizualnego opisane poniżej; wcześniejsze wyniki pozostają
historią, nie odbiorem aktualnego celu. Scena dostała pierwszą normalizację skali
i kontenery Visuals/BlobShadow. Kości ze skin weights, pełne czynności i wszystkie
nowe ekrany pozostają w pracy. Źródłowa ekonomia i rzeczywisty profil mają nadal
jednego właściciela; podglądy używają izolowanego zapisu.

## Aktualny stan po korekcie koncepcji, 13.10.2026

Otwórz `Assets/Scenes/MojOgrodekSprite.unity` i włącz Play. Projekt używa oryginalnego świata 2D/2.5D, nie sterowanej postaci. Halina jest sąsiadką i mentorką. Stary opis Haliny wykonującej polecenia gracza jest nieaktualny; historię eksperymentu zachowano w ArtDirection.

### Działające elementy

- Dotyk rabatki, podlewanie narzędziem z oryginalną ikoną, zbieranie, ponowne sadzenie i nasiona w koszyku. Początkowo odblokowanych jest sześć gatunków; katalog zachowuje 52 istniejące wpisy graficzne. Kwiaty zachowują dotychczasowe grafiki, skalę, pozycje i liczbę.
- Zapisany zegar uprawy rozlicza wilgotność i wzrost jednakowymi krokami 5 s podczas gry i po powrocie, do 72 h nieobecności. Zapisana historia obejmuje obserwowaną pogodę demonstracyjną; nieznany okres offline używa źródłowej łagodnej pogody zastępczej. Nowe sadzenie zaczyna od wilgotności 20.
- Rzeczywiste nowe cykle zapisują stres pielęgnacji i stabilne ID. Ilość zbioru, jakość oraz cena sztuki używają oryginalnych reguł RNG i zaokrągleń. Stary koszyk migruje do zwykłych plonów bez utraty ilości i nasion; nieznana opieka dawnych roślin nie udaje doskonałej pielęgnacji.
- Rozbudowa tworzy pary prawdziwych rabatek na źródłowych miejscach, ze źródłowymi cenami, do 24 rabat. Osiem rabat można osiągnąć przez tę rozbudowę, spełniając rzeczywisty warunek drugiego rozdziału Kroniki.
- Pracownia wybiera 2–3 łodygi z rzeczywistych stosów jakości. Szkic, cena i ułożenie korzystają z tych samych wybranych plonów; bukiet można sprzedać, podarować Halinie lub postawić na istniejącym stole. Bukiety zachowują jakość swoich łodyg i jednego właściciela.
- Natywny Animator narzędzia: wejście, przechylenie, nalewanie i wycofanie. Animation Events wyznaczają strumień ParticleSystem. Krople trafiają w ziemię, a pula efektów kontaktu pozostaje ograniczona. Halina pozostaje przy furtce.
- Naprawiony Animator NPC Idle/Greeting z zapisanymi krzywymi tułowia, głowy i ramion. Zapisane wcześniej Water/Walk były puste i nie są używane.
- Basia samodzielnie poprawia rzeczywisty bukiet stojący na stole. Natywny klip ma przygotowanie, pracę segmentowaną ręką, sprawdzenie i powrót; powitanie i zabranie bukietu przerywają czynność. Tylko nowa ręka przechodzi nad blatem, stopy pozostają zakotwiczone. Krótki końcowy crossfade nadal pokazuje różnicę obrysu nowej i starej ręki.
- Zdzisław reaguje na obecnego widocznego motyla krótką kierunkową obserwacją; powitanie przerywa gest, a schowanie motyla blokuje kolejną reakcję. To małe pochylenie głowy i gest, nie pełne animowane śledzenie oczu.
- Udane sadzenie, podlewanie i zbiór uruchamiają ograniczoną pulę sześciu efektów: delikatny krąg, cząsteczki i oryginalną ikonę wyniku. Komunikaty tej samej rabatki zastępują się; efekty nie przyznają zasobów.
- Oryginalna Kronika: pierwszy rozdział wymaga posadzenia 3 roślin, 4 podlewań i 2 zbiorów; jednorazowo daje 60 monet i 20 punktów Mądrości. Zdarzenia rzeczywistych czynności zasilają zapisany postęp. Nie dodano sztucznego ukończenia sezonowych spraw.
- Dobrowolne, bezterminowe zamówienia Haliny: znane kwiaty, ilość 2–3, nagroda zgodna z JS, wymiana bez kary i kosztu. Oddanie najpierw zużywa tańsze stosy plonów, zachowując cenniejsze kwiaty. Co trzecie zamówienie zapisuje oryginalny prezent jako posiadaną dekorację; umieszczanie prezentów w świecie czeka na port urządzania.
- Ogród, Kronika, Okolica i Sklep jako główne wejścia. Koszyk ma osobny przycisk i sprzedaż. Okolica w tym wycinku prowadzi do sąsiedzkiej prośby Haliny; pełna mapa i wyprawy nie są portem ukończonym.
- Oryginalne ikony R01 w spójnym rozmiarze, oddzielne kapsuły walut, czytelne etykiety, przewijanie długich listów. Zwykły komunikat znika po 3,8 s, ostrzeżenie pozostaje; dolna nawigacja i koszyk działają także przy otwartym liście. Nie przywrócono osobnego Albumu odrzuconego wcześniej przez użytkownika.
- Przesuwanie i przybliżanie kamery bez bohatera; Screen.safeArea i podgląd proporcji Android/iPhone.
- Deszcz, ruch roślin, motyl i niezależny gość, loty plonów i monet oraz licznik naliczający przy przylocie. Przełączenie pogody nie resetuje nagrody gościa; okno odbioru 2 h zapisuje się. Ten królik i jego 12 monet pozostają demonstracją interakcji, a nie pełnym portem losowania gości z visitors.js.
- Studnia zachowuje dawkę 100 wody i 60 s odnowienia. Nowa integracja Mądrości daje pełne źródłowe 7 punktów za udaną czynność (core5 i wrapper2). Zapis Unity jest osobny od zapisu Three.js.

### Mądrość i odkrycia — źródło gotowe, weryfikacja integracji trwa

Dodano źródłową tabelę 100 stopni, punkty za rzeczywiste sadzenie/opiekę/zbiory/zamówienia oraz odkrycia dla 30 istniejących upraw gruntowych za monety. Odkrycie następuje po zbiorach lub odpowiednim stopniu. Sześć zaakceptowanych gatunków pozostaje; źródłowo dostępna od początku rzodkiewka również dochodzi do nowych odkryć. Gwiazda HUD pokazuje stopień, a pełna polska nazwa, punkty i postęp mają osobną sekcję UI. Schema5 zachowuje znaczniki jednorazowego odbioru awansów, prezenty nasion i rzeczywiście zebrane gatunki. Stare punkty/plony/nasiona pozostają, historyczne awanse nie są wypłacane ponownie. Prezenty wymagające nieportowanej grafiki/szklarni/Rosy pozostają posiadanymi nasionami.

Katalog nadal zachowuje52 grafiki; brakujące14 nie dostało zastępczych obrazów ani fikcyjnej uprawy. Rejestr zbiorów zasila wymaganie species Kroniki, a wisdom używa stopnia, nie surowych punktów. Rozdział trzeci nadal czeka na prawdziwe ustawianie dekoracji i dalsze mechaniki. Harness potwierdził300 granic stopni i270 stanów odkryć z rzeczywistym JS; wynik Editor/Play nowej integracji musi być odczytany oddzielnie. Szczegóły: `Docs/Evidence/wisdom-progression-2026-10-13.md`.

### Zachowana zawartość a brakujące mechaniki

ScriptableObject GardenStoryBook zachowuje 14 źródłowych rozdziałów i 25 typów zadań. GardenSpeciesCatalog zachowuje 52 wpisy graficzne i sześć wcześniejszych odblokowań. Dane 66 źródłowych gatunków obejmują tolerancję opieki, rzadkość i warunki odkrycia/uprawy. Pełne dane i bitmapy pozostają w ImportedEmber; zachowanie danych nie zastępuje wdrożenia wszystkich mechanik.

Nadal czekają odkrycia/uprawy zależne od Rosy, szklarni i fabuły, brakujące14 grafik, podłoże, sezony, nawozy, odmiany kolorystyczne, epizody pomocy/uśpienia i pozostałe narzędzia pielęgnacji. Do przeniesienia pozostają także pełne relacje, zadania dnia, sezonowe sprawy, wystawy, remonty, zwierzęta, wyprawy, mapa, zdarzenia i zegary tych domen. Postawienie bukietu na istniejącym stole nie ukończyło pełnej mechaniki wystaw. Nie migrowano dotychczasowego zapisu Three.js.

Nie uznajemy prototypu za wizualnie równy Cats & Soup ani za pełną migrację. Test mechaniki nie jest akceptacją jakości animacji. Nagranie dokumentuje aktualny stan rzeczywistej sceny.

### Źródła i narzędzia

Snapshot odpowiada GitHub master ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff, sprawdzonemu 13.10.2026. Istotne otwarte PR odczytano; żadnego nie scalono ani nie zamknięto. Starsze, brudne checkouty Three.js pozostały nietknięte.

Unity 6000.6.5f1, Animator, AnimationClip/Events, ParticleSystem, SpriteRenderer, shader roślin, SortingGroup, uGUI/ScrollRect, ScriptableObject, Physics2D i oficjalny Unity CLI/Pipeline. Nie użyto płatnych assetów, płatnego API ani próby Unity AI. Stary zasób AI konewki pozostał archiwalnie w bibliotece, ale nie jest aktywnym narzędziem ani ikoną.

Projekt jest powiązany z istniejącym Unity Cloud „Mój ogrodek”. Bezpośredni odczyt 13.10.2026 potwierdził 0 kredytów, brak uprawnienia do wydawania i brak darmowego grantu; generatorów Unity AI nie uruchomiono. Nowe segmenty ręki Basi pochodzą z dostępnego narzędzia imagegen; prompt i pochodzenie są w `Assets/Art/ResidentActivities/SOURCE.md`.

`GardenSpriteAtlasPrebuild` buduje atlas V2 40 sprite'ów UI/postaci automatycznie przed buildem. Kwiaty i podłoże z własnymi shaderami pozostają poza atlasem, aby zachować lokalne UV i dotychczasowy ruch. Nie deklarujemy zmierzonego przyspieszenia na telefonie.

### Wejście i latarnia

Przy dolnym końcu ścieżki stoi furtka z tej samej rodziny co płot. Przy ganku stoi latarnia. Obie grafiki mają przezroczyste brzegi. Blask latarni kołysze się i oddycha; słupek zostaje w miejscu. Kwiaty nie zostały wymienione. Odmiany kolorystyczne nadal czekają; obecna jakość plonów zmienia ich dane i wartość, zachowując zaakceptowane grafiki.

### Sesja po paczce z pulpitu

Otwarty projekt Unity to `Documents/Codex/2026-10-12/new-chat/work/ember-unity`, ta sama scena co `MojOgrodek_Unity_Aktualny.zip`. Paczka nie zawiera `source-snapshot`. Do projektu dopisano brakujące `Docs/Evidence`.

Wdrożone teraz:
- Ścieżka od furtki dochodzi do ganku i nie wchodzi w rabatki. Kwiaty, ich skala i pozycje zostały.
- Basia i Pan Zdzisław zachowują oryginalne głowy, stroje i zakotwiczone stopy A5. Powitanie pozostaje w Animatorze. Basia dostała dwa osobne segmenty pracującej ręki; Zdzisław używa istniejących części do krótkiej obserwacji motyla.
- `GardenCultivationClock` jest zegarem uprawy. `NativeGarden.Simulate` pozostał jawnym API podglądu deweloperskiego, a produkcyjna symulacja używa zapisanego czasu UTC. Schema4 zachowuje zegar, obserwowaną pogodę, stres cyklu i stosy jakości; schema5 dodaje Mądrość/odkrycia. Profil Unity pozostaje osobny od Three.js.

### Dowody

Aktualny Play Mode, zrzuty i nagranie: `Powrot_do_koncepcji_Unity.mp4`, `Ogrod.png`, `Kronika.png`, `Prosba_Haliny.png`, `Podlewanie.png`, `validation-concept.txt`. Automatyczny scenariusz używa testowego zapisu i przywraca zapis użytkownika. Dodatkowe testy porównują reguły zamówień i RNG z JS. Podgląd telefonu w edytorze nie jest testem fizycznego urządzenia; nagranie nie mierzy wydajności telefonu.

Nowa warstwa logiki: rzeczywisty Unity Editor skompilował skrypty bez błędów; końcowe sprawdzenia zegara 23/23, jakości 24/24 i zapisu 22/22 PASS. Osobne porównanie objęło 1476 wyników rzeczywistego JavaScript dla ilości, jakości i ceny. Rzeczywiste czynności/UI/jakości i pula efektów: 46/46 PASS po ostatnich poprawkach prezentacji. UI 540×960 oraz 390×844: po 195/195 PASS, osiem realnych rabatek, nienaruszone oryginalne 36 kwiatów i profil gracza. Basia: końcowe 152 klatki, prawdziwy kontakt dłoni, przerwania, zero naruszeń kotwic i zero błędów. Zdzisław: 49/49 PASS, zapis bez zmian. Czysty start i zatrzymanie po naprawie cząsteczek/HUD: zero błędów i ostrzeżeń. Szczegóły i wizualne ograniczenia są w `Docs/Evidence`; to nadal nie jest test fizycznego telefonu ani pełna akceptacja grafiki.
