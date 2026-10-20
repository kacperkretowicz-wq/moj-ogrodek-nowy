# P0 NPC — RED / GREEN i pełna walidacja Unity

20.10.2026. Rzeczywisty Unity 6000.6.5f1, Windows, ukryty batchmode z GPU (D3D12 / Intel HD Graphics 530). Oddzielny rozgrzany worktree i izolowany profil zapisu. Nie zmieniano progów ani limitu obserwacji PlayMode.

## Identyczny fixture przed i po poprawce

| Próba | Ref | Wynik |
|---|---|---|
| RED — stary runtime, rozszerzony fixture | `7ab6858e49d73846ba4d05aba78b15a7f966200b` | 8 przypadków: 2 PASS / 6 FAIL, Unity exit 2 |
| GREEN — poprawka runtime | `eaacda54973fa04155f58d7702cca961561e391b` | 8 PASS / 0 FAIL, Unity exit 0 |

Fixture jest identyczny w obu refach. Różnica między nimi obejmuje wyłącznie 19 dodanych linii `MapaNpc.cs`. Trzy przypadki stanu kontaktu z CI w RED mają maksymalny postęp Haliny 0,0 zamiast > 0,2. Trzy patrole 300 s mają 0 wizyt końca zamiast co najmniej 2. Dwa spotkania współliniowe 30/60 FPS przechodzą już w RED. Nie wystąpiły wyjątki przygotowania fixture. GREEN przechodzi wszystkie osiem, zachowując kontrole odstępu, ograniczenia odsunięcia, ciągłego kroku, postojów i zawracania tylko na końcach tras.

## Pełne testy na eaacda5

| Kontrola | Wynik |
|---|---|
| EditMode | exit 0; 316 total = 233 PASS, 0 FAIL, 83 SKIP; 119,468 s |
| Historyczne pominięcia | 81 wycofanych W2 r16 i 2 smoke dla innego runnera |
| PlayMode | exit 0; 2/2 PASS, 0 pominiętych |
| Scenariusz mapy | 284/284 kontroli PASS; 72,76 s; 58 rzeczywistych kadrów zachowanych lokalnie |
| Chód Basi | 21 klatek, zakres obu nóg 8,28°, przesunięcie 0,07671 |
| Chód Haliny | 21 klatek, zakres obu nóg 3,99°, przesunięcie 0,04762 |
| Chód Zdzisława | 10 klatek, zakres obu nóg 1,39°, przesunięcie 0,00961 |
| Okno obserwacji chodu | 0,350 s gry / 0,350 s delta / 0,347 s rzeczywistego, timeScale 1 |
| Ogród | max 73 draw calls ≤ 79,35; 10,913 ms ≤ 17,296 ms |
| Mapa | max 136 draw calls ≤ 139,15; 9,449 ms ≤ 24,139 ms |
| Próbki wydajności | po 180 klatek na kadr; wszystkie liczniki poprawne |
| T02 | T01SceneIntegrityTests PASS, 6 rabat / 36 kwiatów |

SHA256 chronionej sceny `Assets/Scenes/MojOgrodekSprite.unity`, ponownie odczytany po pełnym PlayMode:

`a8d5597e5ae990a94c66ad2f3083ee182b2f64e3306d1950dd9f9950af8dfc50`

## Pliki dowodowe i ograniczenia

- `red-editmode.xml` — rzeczywisty RED ośmiu przypadków na 7ab6858.
- `green-editmode.xml` — identyczne osiem przypadków na eaacda5.
- `editmode.xml` — pełne EditMode na eaacda5.
- `playmode.xml` — pełne PlayMode na eaacda5.
- `scenariusz.txt` — pełne 284 kontrole, telemetria NPC, bramki wydajności i wynik scenariusza.

Lokalne źródłowe logi i kadry: `work/unity-validation/npc-{red-7ab6858,green-eaacda5,final-eaacda5}-*`. Importy zabezpieczono patchem, kopią i manifestem hashów; nie przeniesiono generowanych .meta do głównego worktree. Editor zakończył pracę po próbie. Kolejne lokalne Unity i kompilacje są wstrzymane na czas CI na tym samym PC.

Historyczny CI `39399886456` na `a97ca18` pozostaje FAIL (EditMode PASS; PlayMode 1 PASS / 1 FAIL — zastój Basi). Ten lokalny wynik sprawdza poprawkę; nowe CI jest oddzielnym wymaganiem przed scaleniem. To pomiar PC, nie telefonu. T17 oczekuje. Wymaganie właściciela dotyczące szkieletu i naturalnego skoordynowanego ruchu jest osobnym zakresem P1; licznik nóg nie jest odbiorem naturalności.
