# Kredyty Unity AI — stan na 22.10.2026 i instrukcja dla następnego agenta

Gałąź: `claude/project-thread-bogbwm`. Właściciel 22.10 o 14:33 kazał **zatrzymać pracę** i zapisać stan; dalsze
wydawanie kredytów wymaga nowego zlecenia od właściciela.

## 1. Skąd to zadanie

- Właściciel ma abonament Unity AI (Asystent i generatory w Edytorze) ważny jeszcze ok. tydzień od 22.10, czyli
  mniej więcej do 29.10.2026. Saldo przed tą sesją: 993 z 1000 (zapis z 14.10).
- Polecenie właściciela: kredyty mają być wydane przez agenta na najbardziej potrzebne rzeczy i poprawki, bez jego
  udziału ani decyzji. Zgoda z wątku: „Claude może wydać wszystkie moje kredyty Unity AI na assety do gry (do 60
  kredytów na jedno zadanie)”. Zgodził się też na drugie okno Unity na kopii `wt-unityai` i na uruchamianie Unity Hub.
- Zmiana planu właściciela: **bez Pana Jana, portretów i innych grafik ludzi**. Logika gry i błąd „postacie wchodzą
  pod cienie assetów” mają być poprawione w kodzie, nie kredytami.
- Plan z gotowymi promptami (pierwsza wersja, przed zmianą): dokument „Plan: 1000 kredytów Unity AI dla Ogródka”,
  https://claude.ai/artifact/MYsUNKFrWKnUb5PGmtuxUc (otwiera się na koncie właściciela).

## 2. Co zrobione

| Co | Wynik |
| --- | --- |
| Droga do generatorów bez Edytora właściciela | działa (sekcja 3) |
| Zadanie 1: dźwięk sadzenia | pomyłka: model TTS (`elevenlabs-multilingual-v2`) przeczytał opis na głos, 7,4 s, 5 kredytów; plik nieużywany i nie w repo |
| Zadanie 2: dźwięk sadzenia | `elevenlabs-sound-effects-v2`, 0,52 s, stereo 44,1 kHz, 5 kredytów |
| Saldo po pracy | ok. 983 (993 − 2 × 5); odczyt tuż po drugim zadaniu jeszcze pokazywał 988 (opóźnienie salda) |

**Pliki są tylko na komputerze BOK-016, jeszcze nie w repo** (komputer przeszedł offline 22.10 ok. 14:50, zanim
je wypchnięto). Pierwszy krok następcy na BOK-016: skopiować je na tę gałąź i wypchnąć:

| Źródło na BOK-016 | Cel w repo |
| --- | --- |
| `C:\Users\kretowicz_k\Desktop\wt-unityai\Assets\Editor\UnityAiAgent\UnityAiAgent.cs` (+ `.meta`; kopia także w `Logs\UnityAI-2026-10-22\`) | `Assets/Editor/UnityAiAgent/` |
| `C:\Users\kretowicz_k\Desktop\moj ogrodek nowy\Logs\UnityAI-2026-10-22\sadzenie-nasiona-sfx.wav` | `Assets/AI/2026-10/Dzwieki/` |
| raporty JSON z tego samego folderu `Logs` (bez `sadzenie-nasiona-TTS-pomylka.wav`) | `Docs/Evidence/UnityAI-2026-10-22/` |

Na górze `UnityAiAgent.cs` dopisać komentarz z dokładną linią `unity open` i parametrami partii. Skrypt leży w
`Editor/`, więc nie trafia do buildu; ma działać tylko przez `-executeMethod`. Do gry niczego nie podpięto.

## 3. Jak generować (sprawdzona droga)

1. Na BOK-016 musi działać **Unity Hub** zalogowany na konto właściciela (może być zminimalizowany). Edytor bierze
   konto tylko z Hub przez IPC (`hubIPCService`); bez Hub w logu jest „Account API did not become accessible”.
2. Osobna kopia projektu (git worktree) `C:\Users\kretowicz_k\Desktop\wt-unityai`, nigdy żywy projekt właściciela
   `C:\Users\kretowicz_k\Desktop\moj ogrodek nowy`.
3. Normalne okno Edytora na kopii, uruchomione przez Unity CLI:
   `unity open <ścieżka wt-unityai> --args -executeMethod UnityAiAgent.Run`. Skrypt sam generuje i zamyka okno
   (1–2 min na partię). Prompt, model i limit partii są w samym `UnityAiAgent.cs` (sekcja 2: gdzie leży).
4. **Batchmode nie działa**: Unity AI zostaje „anonymous” (bez tokenu), także przez `unity open` w batchmode.
5. API (wewnętrzne, przez refleksję, pakiet `com.unity.ai.assistant` 2.20.0-pre.2):
   `Unity.AI.Generators.Tools.AssetGenerators.GetAvailableModelsAsync`, darmowa wycena `QuoteAsync`,
   `GenerateAsync` z `SoundSettings` (i odpowiednikami dla sprite'ów i animacji), saldo `Account.pointsBalance`
   (`RefreshPointsBalance()`). Limit 60 kredytów na zadanie jest w `PermissionCheckAsync`.
6. Wcześniejszy kod tego samego typu (13–14.10): `Assets/Editor/CozyAiAssetPipeline.cs` i
   `AgentScripts/GardenUnityAiPilot.cs` w historii git (commit `6975c4e`, „T00”), już nie na `main`.

## 4. Ceny i modele (wyceny z 22.10, 69 modeli)

| Rodzaj | Model | Kredyty za zadanie |
| --- | --- | --- |
| Efekt dźwiękowy, pętla tła | `elevenlabs-sound-effects-v2` | 5 (wycena = pobranie) |
| Muzyka | `google-lyria-3-clip`, `lyria-3-pro`, `meta-musicgen` | 5 |
| Ruch postaci | `unity-text-to-motion` / `uthana-text-to-motion-3` (lepszy) | 5 / 24 |
| Ikony, sprite'y | `gpt-image-1-5`, `flux-2-pro`, `gemini-3.1-flash`, `game-ui-essentials-2`, `colorful-digital-icons`, `rpg-environment` | ok. 5 (`gemini-3.0-pro` 6) |
| Inne | `photoroom-bg-removal`, upscalery, modele 3D (Tripo, Hunyuan) | wg wyceny |

Wyceny sprite'ów i 3D były z krótkiego promptu bez obrazu wzorca; przed każdym zadaniem sprawdzać `QuoteAsync`.
Przy ok. 983 kredytach to ok. 150–190 zadań.

## 5. Co zostało (kolejność, jeśli właściciel każe kontynuować)

Ustawiać model na sztywno (dźwięki tylko `elevenlabs-sound-effects-v2`), kilka zadań na jedno uruchomienie okna,
zestawienie kosztów w `ledger.csv`. Bez grafik ludzi. Zapas ok. 60 kredytów do końca.

1. **Efekty dźwiękowe (ok. 35)**: zbiór, zakup/odblokowanie, monety, dotyk przycisku, otwarcie i zamknięcie okna,
   awans, potrząśnięte drzewo, plusk wody, drewniane stuknięcie, kroki po żwirze, „brak monet”, pszczoła, ptak,
   królik, ryba, furtka, konewka, szelest paczki nasion, papier bukietu; po 2 warianty sadzenia, zbioru, zakupu,
   monet i przycisku; pętle tła: ogród rano 30 s, strumień 20 s, deszcz 20 s. Prompty: plan (sekcja 1).
2. **Muzyka (ok. 8)**: spokojne pętle 60–90 s bez śpiewu (rano, popołudnie, wieczór, stragan) i 2 krótkie
   przerywniki (koniec rozdziału 4 s, nowe rabaty 3 s). W grze nie ma dziś muzyki.
3. **Gesty**: najpierw jeden próbny klip `uthana-text-to-motion-3` „waving hello”; sprawdzić, czy klip Humanoid da się
   przenieść na szkielet 17 kości postaci 3D (PR #14). Tylko wtedy podlewanie, zbieranie, kopanie, wąchanie kwiatu,
   podanie przez ladę, przeciąganie, oklaski. Chód i obrót zostają w kodzie.
4. **Ikony (ok. 20)**: koło zębate Ustawień (dziś rysowane w kodzie), znak „Odblokowane”, konewka, kosz plonów,
   Kronika, „Urządź”, „Okolica”, moneta, sakiewka nasion, słońce/deszcz. Styl: kontur #5c3d2e, przezroczyste tło,
   bez napisów i cienia. Najpierw porównać `game-ui-essentials-2` i `gpt-image-1-5` na jednej ikonie.
5. **Dekoracje do „Urządź”** (reszta): ławka, donice, budka dla ptaków, płyty ścieżki, latarnia, kosz z jabłkami,
   taczka, pergola z różami, płotek, beczka na deszczówkę, poidełko dla ptaków, zegar słoneczny, ul, stół do
   przesadzania, wózek z dyniami, wiszący kosz kwiatów; wycinek `ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy_ai_x4.png` jako wzorzec.

Po wygenerowaniu (bez kredytów): podmienić 3 nieme dźwięki gry (`Assets/Audio/Garden/plant.mp3`, `harvest.mp3`,
`unlock.mp3`, audyt `Docs/Evidence/Zestaw-2026-10-19/audyt-assetow.md` pkt 1) z zachowaniem GUID-ów (nowy plik pod
starym `.meta`), potem PR i CI.

## 6. Pułapki

- Na BOK-016 jest runner CI (`C:\actions-runner`) i Unity innych wątków (`wt-postacie3d`). Przed każdym
  uruchomieniem Unity sprawdzić linie poleceń `Unity.exe`; gdy trwa test (`-testPlatform`) lub Unity z
  `wt-postacie3d`, czekać. Import kopii 22.10 nałożył się na PlayMode CI i oblał kontrole czasu klatki.
- Zabezpieczenie trybu auto w Claude Code na BOK-016 blokuje wydawanie kredytów, okno Unity i start Hub, dopóki
  właściciel nie napisze zgody własnymi słowami w wątku (zgody z 22.10 są w sekcji 1).
- Sesja zdalna na BOK-016 zatrzymuje się po bezczynności; trzeba ją wznawiać, inaczej praca stoi.
- Saldo odczytane tuż po zadaniu bywa nieaktualne; sprawdzać przy kolejnym uruchomieniu.

## 7. Błąd „postacie wchodzą pod cienie assetów” (bez kredytów, nie zaczęty)

Zgłoszony przez właściciela 22.10 i przekazany do osobnej pracy. Obiekty mapy i postacie sortują się po Y podstawy
(`MapaObiekt.Kolejnosc`, `MapaNpc` ~l. 611, `SortingGroup` postaci). Hipoteza (niesprawdzona, wymaga grafik z LFS):
cień rzucony ze zdjęcia został w sprite'ach obiektów (`wyciecia.py` oddaje podłożu tylko trawę i drogę), więc postać
stojąca na cieniu tuż za linią pnia jest nim przykryta. Pomiar zasłonięć tras: `Tools/Mapa/zaslony_tras.py`.
