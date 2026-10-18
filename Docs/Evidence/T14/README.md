# T14 — pierwsza sprzedaż i stragan (18.10.2026)

Gałąź `claude/mapa-wg-zdjecia` (po commicie V8 `47590e0`), Unity 6000.6.6f1 batchmode na worktree,
bez telefonu, Edytora właściciela, pakietów, pobrań i kredytów. Karta: `Docs/Plan/PLAN_PRODUKCJI/03_PLAN_WYKONAWCZY.md`
(T14), dokumenty: koncepcja §2/§3/§12, biblia r.2 (Stragan), r.6 (pierwsza sesja), r.9.2 (ekrany), D11.
Przejrzane wzorce: R04 panel 4, `storybook-stall-house-2026-10-06/after-stragan*.png`,
`storybook-estate-2026-10-06/after-stragan*.png`, plansza A03, sprite'y Inbox.

> **Wygląd v2 (18.10.2026, wieczór) zastępuje opisany niżej wygląd v1.** Właściciel odrzucił scenę
> „Stragan przy furtce” z oryginałów A03 i cienie. Teraz stragan wygląda jak R04 panel 4 (Pan Jan w okienku),
> ma zakładki **Kup** (nasiona z katalogu gry, `BuySeedsForSpecies`) i **Sprzedaj** (ta sama transakcja T14
> z Basią), a wszystkie tła, karty, przyciski, kapsuły i ikony pochodzą z wzorców R04/R07 (jeden atlas UI,
> bez cieni). Dowody, testy i checklista: `Docs/Evidence/UI-R04/README.md`. Logika ekonomii, zapisu
> i samouczka z tej karty działa bez zmian; zakładka Sprzedaj jest wskazywana w samouczku, gdy stragan
> otwarto na Kup. Kadry `play-final/` i `compare/` w tym katalogu pokazują wersję v1.

## Co działa (v1, logika aktualna)

- **Panel straganu na mapie** (`Assets/Scripts/Mapa/MapaStragan.cs`): u góry scena „Stragan przy furtce”
  z oryginałów A03/Inbox (stragan L1 „deska na dwóch beczkach” `w7-stall-l1`, Basia `a5-basia-whole`,
  drzewo, płot, krzewy, kępy trawy, koniczyna; cienie kontaktowe alfa 0,22), towar wybranej partii na blacie,
  dymek Basi. W dolnym arkuszu karty partii z Koszyka (gatunek, jakość, ×liczba, cena/szt.), −/+/Wszystkie,
  kwota przed potwierdzeniem („Basia zapłaci: 4 × 16 = 64 monety”), Anuluj, Sprzedaj · kwota, koralowe X.
- **Wejścia:** w Koszyku na mapie przycisk „Sprzedaj plony” stał się „Na stragan” (biblia r.6: pierwsza
  sprzedaż w panelu straganu, nie „sprzedaj wszystko”); dotyk Basi na mapie otwiera jej stragan.
  Stara scena `MojOgrodekSprite` (T02) zachowuje własne zachowanie.
- **Ekonomia** (`Assets/Scripts/GardenStall.cs`, `NativeGarden.StallOffer/SellAtStall`,
  `GardenCropInventory.Take`): cena = cena katalogowa × jakość (ta sama reguła co koszyk, bez cen z makiet);
  przyjęta oferta zużywa dokładnie wybraną partię i płaci raz. Oferta ma numer (`stall.seq`) — podwójne
  dotknięcie, ponowne potwierdzenie i oferta sprzed przeładowania są odrzucane; zmieniona cena wymaga nowej
  wyceny. Pierwsza sprzedaż to jednorazowe zadanie (`stall.firstSale`); Kronika dostaje `sell` (kwota) i
  `serve` (1) raz na transakcję. Zapis: nowe pole `UnityGardenSave.stall` (addytywne, stary profil dostaje
  pusty stan). NativeGarden pozostaje jedynym właścicielem monet i zapisu.
- **Samouczek T13 → T14:** po pierwszym zbiorze wskazanie prowadzi Koszyk → „Na stragan” → pulsuje
  „Sprzedaj” (bez etykiety zasłaniającej kwotę); po pierwszej sprzedaży podpowiedź pierwszej rozbudowy
  („Następny krok: Rabaty 7–8 za 40 monet”) i strzałka do tabliczki m01, gdy stać.

## Testy (wynik finalny na końcowym kodzie)

| Zakres | Wynik | Plik |
|---|---|---|
| Offline `Tools/Mapa` | 41/41 PASS; `sprawdz_unity.py` PASS (dopuszcza sprite'y Inbox straganu/tła) | konsola |
| EditMode | **23/23 PASS**, 59,18 s (19 dotychczasowych + 4 `MapaStraganTests`); log: 0 MissingReference/NullReference/error CS | `testy/t14-em-final.xml`, `Logs/UnityBatch/t14-em-final.log` |
| PlayMode | **1/1 PASS**, 199,79 s; scenariusz 190,41 s, **215 PASS / 0 FAIL**; log jw. | `testy/t14-pm-final.xml`, `play-final/wynik.txt` |
| Wydajność PC (180 klatek) | Ogród 9,623 ms, draw mean 64,68 / min 64 / max 65 (≤ 79,35); Mapa 15,668 ms, draw mean 129,08 / min 129 / max 130 (≤ 139,15) — PASS bez zmiany limitów | `play-final/wynik.txt` w. 173–180 |

`MapaStraganTests` (EditMode, typy gry przez refleksję): sprzedaż wybranej partii co do monety, inne partie
nietknięte, podwójne dotknięcie i oferta ponad stan odrzucone, druga sprzedaż bez drugiej „pierwszej”;
zmieniona cena i limit monet nie sprzedają; JSON zapis/odczyt i oferta sprzed reloadu; profil sprzed T14;
**LayoutValidator** w 3 proporcjach (1080×2340, 1080×1920, 720×1600) × 0/1/4 karty.

Scenariusz PlayMode (prawdziwa mapa, izolowany profil): sadzenie stokrotki prawdziwymi tapami, podlewanie
i zbiór róży (rabata 0 przygotowana przez scenariusz, zebrana prawdziwą akcją), wskazanie Koszyka,
„Na stragan” otwiera panel bez sprzedaży, kwota przed sprzedażą, Anuluj bez zmian, −/Wszystkie,
podwójne dotknięcie: **10 → 74 monety raz** (Róża Angielska ×4 × 16), zapis na dysku (monety, `stall`),
nieaktualna oferta odrzucona, monety lecą do licznika, podpowiedź Rabat 7–8, strzałka m01, dotyk Basi
otwiera stragan, walidator układu w 4 konfiguracjach (w tym safe area), **reload zachowuje stragan**
(pierwsza sprzedaż, 1 obsłużona, 64 monety) i monety.

Historia przebiegów (zachowana, także nieudane): `t14-em-1.xml` FAIL — walidator wykrył X zamykania
45–46 dp przy 16:9 i 720 px (poprawione na 150 jednostek); `t14-pm-1.xml` FAIL 4 — test sprawdzał podpowiedź
po próbie nieaktualnej oferty (nadpisała status), a otwarcie straganu kasowało wybraną rabatę (kaskada 2
kontroli); `t14-em-2…5`, `t14-pm-2…5` PASS przed kolejnymi poprawkami (scena A03, cienie, tokeny kolorów,
odmiana „monety” w podpowiedzi). `play-1…5/` zawierają
raporty i kadry straganu; pozostałe (powtarzalne) kadry tych przebiegów są w `Logs/T14-iteracje/`.

## Checklista wzorców (samokontrola, maks. 4 iteracje)

| Kryterium karty | Wynik | Dowód |
|---|---|---|
| Transakcja wybranej partii, klient Basia | PASS | EM + PM, `play-final/06d…06f` |
| Jawna cena i liczba przed potwierdzeniem | PASS | karta „cena/szt.” i „×liczba”, „Basia zapłaci: n × cena = kwota”, „Sprzedaj · kwota” |
| Quest/reward raz | PASS (zadanie) | `stall.firstSale` raz, druga sprzedaż bez „pierwszej”; bez dodatkowej premii — decyzja niżej |
| Bez cen 150/300 z planszy (D11) | PASS | ceny z katalogu × jakość |
| Podstawowy stragan, bez bazaru | PASS | brak rynku/popytu (T30) |
| posadź → podlej → zbierz → sprzedaj → reload, co do monety | PASS | PM w. 87–105, 217 |
| Cancel i double-tap nie sprzedają ponownie | PASS | PM + EM |
| Sprite straganu z A03/Inbox, bez nowego sprite'a | PASS | `compare/compare-stragan-a03.png` |
| Karta ≥ 52 px | PASS (≥ 52 dp) | LayoutValidator EM + PM 4 konfiguracje |
| Arkusz nie zasłania straganu | PASS | LayoutValidator |
| Po pierwszej sprzedaży wskazówka pierwszej rozbudowy (40 + 40·k) | PASS | PM w. 100, 103 |
| Kontur nowych grafik `#5c3d2e`, światło lewa-góra | nie dotyczy | brak nowych grafik; tekst `#5c3d2e` |
| Cień kontaktowy alfa ≤ 0,28 | PASS | 0,22, przypięty do dolnej krawędzi alfy oryginałów |
| Kolory UI z tokenów STYLE_BIBLE | CZĘŚCIOWO | X `#e4513a`, miękki tekst `#7b5a3c`; krem `#faf2de` i złoty przycisk `#ffd973` to istniejąca paleta paneli mapy (tokeny: papier `#fcf0d8`, złoto `#eca63e`) |
| LayoutValidator (EditMode) | PASS | `MapaStraganTests.UkladStraganuSpelniaWalidator` |
| `compare-*.png` (gra lewa, wzorzec prawa) | PASS | `compare/` (R04, JS, pusty, 720 px, A03) |
| Ocena Gemini ≥ 8/10 | NIE WYKONANO | robi koordynator |

## Ograniczenia i decyzje właściciela

- Wygląd vs R04 (v1): R04 pokazuje stragan z markizą i sprzedawcę w okienku. Wdrożono poziom L1 z JS
  („deska na dwóch beczkach”) z Basią jako klientką przy ladzie. **Zastąpione przez wygląd v2 wg R04/R07**
  (`Docs/Evidence/UI-R04/`).
- **Decyzja:** czy pierwsze zakupy Basi mają premię (JS: „premia +70%”) lub prezent — bez źródła
  `stall.js` nie wprowadzono żadnej liczby; „nagroda raz” to zaliczenie zadania i zwykła zapłata.
- Jedna klientka (Basia); brak kolejki klientów, typów klientów, „Odpraw”, slotów straganu wg poziomu domu,
  popytu i bazaru (biblia r.2, T30). Brak trybu dużego tekstu i ciemnego (JS je ma).
- Licznik monet w kadrach testu pokazuje stan ustawiony przez scenariusz (10 monet) — to fixture testu.
- Draw calls między przebiegami T14 wahają się: Ogród max 65–77, Mapa max 129–132 w 6 przebiegach (V8 final: 76 i 128);
  zamknięty stragan nie ma aktywnych grafik, więc rozrzut przypisujemy stanowi gry/NPC w kadrze. W limitach +15%.
- Telefon, odsłuch, haptyka fizyczna — nie testowane.

## Pliki

`Assets/Scripts/GardenStall.cs` (nowy), `GardenCropInventory.cs` (`Take`), `NativeGarden.cs` (`stall`,
`StallOffer`, `SellAtStall`, `Sold`), `Assets/Scripts/Mapa/MapaStragan.cs` (nowy), `MapaGra.cs`, `MapaNpc.cs`,
`MapaDotyk.cs`, `MapaScenariusz.cs`, `Assets/Tests/EditMode/MapaStraganTests.cs` (nowy),
`Tools/Mapa/unity.py` (sprite'y straganu/Basi/tła na `MapaGra`, `otwieraStragan` Basi), `Tools/Mapa/sprawdz_unity.py`,
scena `Assets/Scenes/Mapa/MapaOgrodu.unity` (z generatora). Porównania: `compare/porownaj.py`.
