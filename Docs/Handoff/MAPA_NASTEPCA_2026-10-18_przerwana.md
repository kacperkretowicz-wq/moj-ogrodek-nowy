# Przekazanie 18.10.2026 — prace przerwane na prośbę właściciela

Właściciel poprosił o opis stanu i prompt dla następnego agenta. Zatrzymano implementację.
Worktree: `C:/Users/Zdalny/Desktop/Nowy folder (4)/wt-mapa`, gałąź `claude/mapa-wg-zdjecia`.
HEAD nadal `108c8de`. W tej rundzie nie utworzono commita, nie było pushu.

## Najważniejsze: stopień weryfikacji

- **Sprawdzone w Unity:** wyłącznie bazowe QA PRZED nowymi poprawkami: 19 PNG 1080×2340 w
  `Docs/Evidence/Mapa/qa/przed/` (Ogród, Mapa, 10 miejsc, dom-max, wiatr 10/10,3 s i różnica x4, ton 15/25/35).
  Log: `Logs/UnityBatch/qa-before.log`, zakończony kodem 0. W logu są asercje `ShouldRunBehaviour()`
  od `SendMessage("Awake")` w EditMode. Zastąpiono je bezpośrednim wywołaniem przez refleksję,
  lecz tej korekty i późniejszych zmian C# nie uruchomiono ponownie w Unity.
- **Tylko offline:** 8 testów kęp, 9 testów QA wycięć, 7 testów maski AI — 24/24 PASS po zatrzymaniu prac.
- **NIE wykonano:** pipeline po zmianach, kompilacji bieżącego C#/shaderów, nowych EditMode/PlayMode,
  renderów po poprawkach, nowego pomiaru wydajności ani telefonu. Stare 11/11 i 35 kontroli PASS
  z 17.10 dotyczą poprzedniego stanu, a nie obecnego kodu.
- Na końcu nie działała żadna instancja Unity Editor/batch; widoczny proces `Unity Hub/resources/unity.exe`
  to Hub — nie zatrzymywać. Agenci pomocniczy są przerwani; żaden nie kontynuuje edycji.

## Zapisane zmiany, jeszcze nieodebrane w Unity

1. **QA:** `Assets/Editor/Mapa/MapaNarzedzia.cs` ma `RenderujQa()` i wywołanie z `Wszystko()`.
   Parametr `-qaDir` pozwala zapisać nowe rendery do `Docs/Evidence/Mapa/qa/po` bez nadpisywania `przed`.
   Jawny czas shadera to globalne `_MapaCzasQA=(1,t,0,0)`; zerować po diagnostyce.
   `Tools/Mapa/qa_wyciecia.py` czyta rzeczywiste atlas PNG + meta, pivot, PPU i mapa_uklad.
   Raport bazowy: `qa/wyciecia/raport.json`, `indeks.html`, montaże i CSV (766 obiektów, 29 podejrzanych,
   w tym 22 pominięcia; brak niezgodności atlasu z ówczesnym cache). Ten raport wymaga odtworzenia po pipeline.
2. **Spójny wiatr:** `kepy.py`, `test_kepy.py`, `buduj.py`, `unity.py`, `MapaObiekt.cs`, `MapaWiatr.cs`,
   `MapaWiatr.shader`. Sąsiedztwo segmentów + Lab + union-find; na starym cache 677 segmentów → 412 kęp,
   123 wieloczęściowe. Liczby zmienią się po czyszczeniu masek. Wspólna podstawa, wysokość, amplituda i faza.
   Deformacja musi pozostać AFINICZNA w worldY, bez k²/clamp i sin(worldX), bo osobne quady inaczej
   interpolują brzeg korony. R/G kodują podstawę i wysokość, A fazę i amplitudę, B wyłącznie jasność.
3. **Dotyk kęp:** `MapaDotyk.cs` przesuwa wszystkie segmenty kępy identycznie w X, jeden cache/stany na kępę,
   bez zmiany Y podstawy shadera; reset na końcu i OnDisable. Single/konstrukcje zachowują bujnięcie.
   Diagnostyka: `OstatniaDotknietaKepa`, `OstatniaLiczbaSegmentow`. Podświetlenie budynków jeszcze nie dodane.
4. **Wycięcia:** `obiekty.json`, `wyciecia.py`, `test_qa_wyciecia.py`: jawne reguły z kontrolą ID ORAZ boxu.
   10 jednoznacznych płatów podłoża przenoszonych w całości do tła; 10 jasnych koron celowo zachowanych;
   2 mieszane (109/123) mają ręczne kontury zachowujące liście/kwiaty i oddające trawę. Globalne progi bez zmian.
   Dom Haliny: ostrożny mały polygon + lokalny kolor placu, offline usunięto 1651 texeli (0,915%), ściany/nogi zostają.
   Dowody: `qa/wyciecia/decyzje-qa-przed-po.png`, `mieszane-kontury-przed-po.png`, `ganek-przed-po.png`.
5. **Atlas:** naprawiono wybór `s['strona']` dla tabliczki 13 w `unity.py` oraz `compose_ze_lasem` w `podglad.py`.
   Stary PNG tabliczki 13 zawiera fragment straganu — naprawa jest w skrypcie, asset jeszcze nie odtworzony.
   **NADAL DO NAPRAWY:** `unity.py:export_library()` używa sztywno strony 0 (okolice 302/326).
   Także tam wybierać stronę per sprite i wyliczać wysokość strony, inaczej biblioteka z drugiej strony jest błędna.
6. **AI:** `wyostrz.py` ma bezpieczne mieszanie istniejących obrazów przez `--base --alternate --mask --output`.
   Nie nadpisano REF/REF_AI/cache. Lokalny v3 porównano na dwóch małych cropach; był miększy, więc zachowano
   x4plus-anime. Fiolet korony istnieje już w oryginalnym zdjęciu. Dowody/testy/hashy: `qa/ai/`.
7. **Filtrowanie:** `unity.py:texture_meta` ustawia trilinear/aniso 2 dla mipmap, mipBias 0; import nieprzebudowany.
   Domyślny ton nadal 0,25. Warianty 0,15/0,25/0,35 są wyłącznie do decyzji właściciela.
8. **Rabaty:** `MapaRabata.cs`: delikatny sway, słabszy w suszy; pop sadzenia/zmiany fazy; reset po zbiorze,
   wyłączeniu, bez początkowego phantom pop. Animuje rodziców `miejscaRoslin`, nie skale dzieci z `Przypnij`.
   API `KatRosliny(i)`, `SkalaPopuRosliny(i)`, `PopRoslinTrwa`, `LiczbaPopowRoslin`.
9. **Kamera:** `MapaKamera.cs`: inertia, gumka wewnątrz wypełnionych granic (bez pustki), pinch z kotwicą i ruchem
   środka, doubletap zoom. API `RozpocznijGest`, `PrzeciagnijGest`, `ZakonczGest`, `Szczyp`, `PodwojneStukniecie`;
   `PredkoscBezwladnosci`, `WychylenieGumki`.
10. **NPC:** `MapaNpc.cs`: cache nóg i subtelny ruch grafiki pod kością w LateUpdate, separacja/ustępowanie,
    zwrot po powitaniu. Oryginały mają osobne nogi — nowych sprite'ów do tego kroku nie trzeba.
    API `MaRuchNog`, `KatLewejNogi`, `KatPrawejNogi`, `PozycjaPodstawy`, `KierunekPatrzenia`, `Przywitaj(Vector2)`.
    MapaDotyk nadal woła bezargumentowe `Przywitaj()`; można przekazać `p`.
11. **Gra i prowadzenie:** `MapaGra.cs`: krótki guard akcji (0,18 s), licznik tylko realnej przyjętej akcji,
    kontrola wymagań miejsc przy bezpośrednim zakupie, pula ikon stanu rabat w oddaleniu i strzałka Kroniki
    (czyta istniejący GardenStory, po zbiorze wskazuje m01). `WskazanyCel`, `WidoczneIkonyStanu`, `IkonaStanu(i)`.
    `NativeGarden.cs` dostał `LoadedProfile`, a MapaGra przygotowuje 6 pustych rabat tylko przy nowym profilu;
    zapisane ogrody i scena T02 nie są edytowane. To zmiana wymagająca szczególnej walidacji save/reload.
12. **Scenariusz:** rozszerzono `MapaScenariusz.cs` o część kontroli wiatru/filtrowania, pustego startu, wskazania,
    sway/pop, szybkich tapów, gestów/UI oraz rzeczywistego reloadu 14 rabat/mapUnlocks i 2 min offline.
    Scenariusz jest NIEURUCHOMIONY. Nie zakładać, że asercje/timing i reload przejdą.

## Czego nie zapisano / nie wykonano

Prace agentów nad poniższymi punktami były przerwane w przygotowaniu; `git diff` ich plików był pusty:
- 2b: dodatkowy wiatr górnej części pola/tabliczek;
- 2c: cienie chmur i błysk szkła;
- 2d: ryba, ptak na płocie, powiązanie dymu z wiatrem;
- 3c: animowane wejście/wyjście panelu i lot monet przy zakupie;
- 3d: dźwięki materiałów i haptyka Android z wyłącznikami oraz uprawnieniem VIBRATE;
- 3a: podświetlenie konstrukcji; pełne kontrole NPC/dotyku kęp/nowych efektów w scenariuszu.

Nie przedstawiać ich jako zaimplementowanych. `MapaRoot.cs`, `GardenAudioFeedback.cs`, `MapaZycie.cs`,
`MapaTon.shader`, `MapaStrumien.shader`, `MapaBuildAndroid.cs` nie mają zmian z tej rundy.

## Kolejność następnego agenta

1. Przeczytaj AGENTS, poprzednie handoffy 17.10, ten plik i diff. Nie cofaj niezacommitowanej pracy.
2. Najpierw popraw `unity.py:export_library()` (właściwa strona atlasu). Przeszukaj inne sztywne `_0.png`.
3. Uruchom 24 testy offline:
   `python -m unittest discover -s Tools/Mapa -p test_kepy.py`
   `python -m unittest discover -s Tools/Mapa -p test_qa_wyciecia.py`
   `python Docs/Evidence/Mapa/qa/ai/test_maska.py`
4. Pipeline od `buduj.py`: biblioteka, las, rabaty, zycie, unity, podglad (+telefon), ui_podglad, sprawdz_unity.
   Nie potrzeba ponownej segmentacji. Sprawdź usunięcie 10 pustych obiektów, max różnicy pikseli 0,
   poprawną tabliczkę13/bibliotekę i zasłony tras nie gorsze od Halina4/Basia5/Zdzisław0.
5. Unity: kompilacja → EditMode `MapaOgroduTests;T02ProtectedGardenTests` → PlayMode `MapaGraTests`.
   Napraw rzeczywiste błędy i testy scenariusza, nie rozluźniaj kryteriów aby uzyskać PASS.
6. `MapaNarzedzia.Wszystko -qaDir Docs/Evidence/Mapa/qa/po`, obejrzyj przed/po i różnicę wiatru.
   Dodaj brakujące kontrole kęp po dotyku i nóg NPC. Zmierz budżet: historycznie Ogród69 draw/15ms,
   Mapa121 draw/21ms, 1649 SpriteRendererów; maksimum regresji15%. Telefonu nie używaj.
7. Dopiero po ustabilizowaniu powyższego kończ pozostałe punkty 2–4, małymi krokami z dowodami.
   Bez nowych pakietów/pobrań, jeden właściciel ekonomii, pule i brak alokacji w Update.
8. Uporządkuj wyłącznie znany szum importu, odtwórz .meta/scenę pipeline'em, aktualizuj docs i commit na gałęzi,
   bez pushu. Nie kasuj ośmiu nieśledzonych W2 shadow*.meta, które istniały PRZED tą rundą.

## Unity/CLI/MCP na tym komputerze

Unity6000.6.6f1: `C:/Program Files/Unity/Hub/Editor/6000.6.6f1/Editor/Unity.exe`.
CLI1.0.0-beta.13; istnieją pakiety `com.unity.pipeline` i `com.unity.ai.assistant`.
W tej sesji nie było wystawionych narzędzi Unity MCP. `unity status` nie wykrywał instancji;
próba CLI `eval` w trakcie startu batch zwróciła `EDITOR_NOT_READY`, więc połączenia MCP NIE potwierdzono.
Lokalne źródła pakietu i skill CLI potwierdzają obsługę rezydentnego batch bez `-quit` oraz
`unity mcp --project-path <worktree>`; można próbować na osobnym batch, nigdy na Edytorze właściciela.
Sandbox blokował usługę licencyjną; uruchomienie CLI batch z `require_escalated` zadziałało.

Przykład renderu po pipeline:
`unity run <worktree> --editor-version 6000.6.6f1 --timeout 600 --log-file <worktree>/Logs/UnityBatch/qa-after.log --no-tail -- -executeMethod Ember.Mapa.Edytor.MapaNarzedzia.Wszystko -qaDir Docs/Evidence/Mapa/qa/po`

Unity przy imporcie zmienił liczne .meta mapy/W2 i ProjectVersion.txt. To nie są ręcznie wykonane poprawki;
odróżnij ten szum od zmian źródeł i nie commituj go bez przeglądu. Zachowuj CRLF, PowerShell ASCII.
