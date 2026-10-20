# Mój Ogródek — co jeszcze dopracować (przegląd 20.10.2026)

Cel: grywalna, logicznie spójna gra z animacjami. Przegląd kodu gałęzi `claude/project-thread-2o3ezr` (PR #2,
najnowszy stan) i `main`, bez Unity (chmura). Nie powtarzam tego, co naprawiono 19.10; sprawy z audytów, które
mają już decyzję w `Docs/Handoff/PRZEKAZANIE_2026-10-19_wieczor.md`, podaję skrótem z numerem (B*, „assety n”).

## 0. Stan wyjściowy (rano 20.10; stan po pracy 20.10 — `PRZEKAZANIE_2026-10-20.md`)

- Na początku 20.10 żadna z decyzji z przekazania 19.10 (kroki 1–3) nie była wdrożona.
- PR #2 czekał na CI w biurze; 20.10 06:34 scalony do `main` na prośbę właściciela.
- Gra nigdy nie była uruchomiona na telefonie (karta T17), więc płynności i dotyku na Androidzie nie znamy.

## P0 — bez tego gra nie jest grywalna ani logiczna

Kolejność wg przekazania (najpierw bezpieczne, potem ekonomia z symulacją). Wszystko ma już decyzję.

| # | Sprawa | Dlaczego blokuje |
|---|---|---|
| 1 | **Kronika staje na rozdz. 3 (B1)**: najpierw łatka „ciąg dalszy wkrótce”, potem rozdziały 3+ na rodzaje, które gra liczy | po ok. 62 min gracz traci cel i nagrody |
| 2 | **Utrata zapisu przy błędzie odczytu (B2)**: kopia pliku + migracja nieznanego gatunku | jedna awaria = cała gra od nowa |
| 3 | **Gatunki startowe (B6)**: tulipan, rzodkiewka, bratek, stokrotka na rabatach 3–6 | samouczek zamraża 101 ze 120 monet, róża i lawenda na minus |
| 4 | **„Posadź” sadzi z zapasu (B7)** | kupione na straganie nasiona dziś „nie działają” |
| 5 | **Płatne miejsca bez funkcji (B5)**: „Wkrótce” bez „Kup” | gracz płaci i nic nie dostaje |
| 6 | **Luka w parach rabat (B12)**: „Rabaty 11–12” od stopnia 7 | 3,5 h bez nowej rzeczy do kupienia |
| 7 | Halina: 1 darmowa wymiana co 30 min (B4); klient liczony na wizytę (B11) | farma Mądrości / zadania nie do nabicia |
| 8 | Podlewanie dojrzałej rośliny zablokowane (B10.1), losowy seed nowego profilu (B8), cofnięty zegar (B11), królik co 2 h (B11) | drobne exploity i dziwne zachowania |

Każda zmiana ekonomii: przebieg `Docs/Evidence/Zestaw-2026-10-19/audyt-logiki/symulacja.py` przed i po.

## P1 — animacje i „czucie” gry (nowe z tego przeglądu)

Co już jest: konewka z animacją i kroplami, rozbryzgi, „pop” rośliny przy zmianie fazy, bujnięcie rabaty po dotyku,
lot plonu i monet, napisy „+n” z iskrami, chód NPC po ścieżkach z powitaniem, życie mapy (dym, pszczoły, motyle,
ptaki, łódka, ryba, deszcz, liście z potrząśniętego drzewa, kurz, kręgi na wodzie), sprężyste przyciski i
doliczające się liczniki. Braki, od najważniejszych:

| # | Brak | Co zrobić | Gdzie |
|---|---|---|---|
| A1 | **Brak ustawionej liczby klatek.** Nikt nie ustawia `Application.targetFrameRate`, a Android domyślnie gra w 30 fps — wszystkie animacje będą szarpane na telefonie | 60 fps w grze (30 w oszczędzaniu baterii, opcja w Ustawieniach) | start `MapaRoot`/`NativeGarden.Awake` |
| A2 | **Sadzenie bez animacji** — tylko napis „Posadzone” z iskrami; podlewanie ma konewkę, sadzenie nic | łopatka (ikona już w atlasie) robi dołek, nasionko wpada, grudka ziemi się wygładza, potem kiełek „wyskakuje” | `GardenActionReactions.Planted`, `MapaRabata` |
| A3 | **Wzrost skokami** — faza rośliny zmienia się podmianą sprite'a + pop 0,44 s | krótkie przenikanie starej i nowej fazy z lekkim wzrostem skali; dojrzała roślina co kilka sekund delikatnie „kiwa” i błyszczy, żeby było widać, że czeka na zbiór | `MapaRabata` (pop już jest) |
| A4 | **Susza tylko kolorem** — sucha roślina zmienia barwę | lekkie opadnięcie łodygi przy suszy i „odżycie” (wyprostowanie ze sprężyną) po podlaniu | `MapaRabata` (pole `silnaSusza` już jest) |
| A5 | **Plon nie trafia w doku do Spiżarni** — leci, ale nie ma momentu „wpadło do koszyka” | lot kończy się na ikonie Spiżarni w doku, ikona pulsuje i pokazuje „+n” | `NativeGarden.HarvestFlight`, `MapaDokAktywny` |
| A6 | **Awans stopnia, odkrycie gatunku i prezent to tylko tekst** w komunikacie | mała scena nagrody: rozeta stopnia rośnie, konfetti z płatków, odsłonięcie paczki nasion nowego gatunku, przycisk „Posadź teraz” | nowy `MapaNagroda`, wywołanie z `progressionNotice` |
| A7 | **Rozdział Kroniki bez zakończenia** | pieczątka/odwrócenie strony przy ukończonym rozdziale + nagroda (po naprawie B1) | Kronika |
| A8 | **NPC na mapie tylko chodzą i witają się.** Gotowe klipy czynności leżą nieużyte na mapie: `Halina_Water`, `Basia_ArrangeBouquet`, `Zdzislaw_ObserveButterfly_*` | na postojach odtwarzać czynności: Halina podlewa różę, Basia układa bukiet przy straganie, Zdzisław patrzy na motyla; przy prośbie Haliny — gest/podejście do gracza | `MapaNpc` (postoje), klipy w `Assets/Animations` |
| A9 | **Za ladą straganu nikogo nie ma** (decyzja: Pan Jan) | postać Pana Jana w stylu gry: oddech/idle, skinienie przy zakupie, podanie paczki | `MapaStragan` |
| A10 | Brak cyklu pory dnia | P2: lekkie ocieplenie światła wieczorem i świetliki nocą wg zegara urządzenia (bez wpływu na ekonomię) | `MapaZycie` |

Zasada dla wszystkich: ruch kodem (tween/sprężyna) na istniejących grafikach, bez nowych pivotów i skal, w pulach
bez alokacji; każdą animację sprawdza `MapaScenariusz` (jest i trwa krócej niż X s) i bramka draw calls.

## P1 — dźwięk (część „czucia”)

- 3 z 4 dźwięków prawie nieme (assety 1) — decyzja jest: Kenney CC0, wyrównana głośność.
- **Nowe: brak muzyki i tła.** Dodać cichą pętlę muzyki i tło ogrodu (ptaki, wiatr, deszcz przy pogodzie), osobny
  suwak w Ustawieniach. Dźwięki do nowych animacji: łopatka, wpadające nasiono, „pop” wzrostu, awans.

## P2 — spójność treści i porządek

- Stragan 7/30 gatunków → 22 gatunki wersji 1.0 (assety 2).
- Dwa wejścia do Spiżarni → tylko dok (decyzja).
- Kontury ikon HUD #5c3d2e, koło zębate jako asset (assety 9).
- „Urządź” i miejsca „Wkrótce” (zwierzęta) to puste obietnice — zostają oznaczone „wkrótce”, prawdziwa treść
  dopiero w T26/T31; nie dokładać nowych pustych wejść.
- **Nowe: brak powiadomień** „Gotowe do zbioru” na telefonie (gra czasu rzeczywistego). Pakiet
  `com.unity.mobile.notifications`, jedno powiadomienie na najbliższy zbiór, wyłącznik w Ustawieniach.
- Pamięć Androida: ASTC, mipmapy, usunięcie starego świata i awatara (assety 6, 8).

## Proponowana kolejność

1. Gdy runner w biurze ruszy: zielone CI na PR #2 → scalenie do `main`.
2. Etap 1 (P0, kroki 1–2 przekazania) — jedna gałąź, symulacja ekonomii, nowe kontrole w `MapaScenariusz`.
3. Etap 2 (animacje A1–A6 + dźwięki) — podglądy przed/po jako krótkie filmy/klatki dla Kacpra.
4. Etap 3 (A7–A9, P2) i pierwszy test na telefonie (T17): płynność 60 fps, dotyk, dźwięk, haptyka.
