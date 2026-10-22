# Hay Day, FarmVille, Township a „Mój Ogródek” — rozbiór gatunku i plan ulepszeń

20.10.2026 · metoda REA Workbench (reguła → źródło → eksperyment → własna decyzja) · gałąź `claude/project-thread-28y3z2`

> **Stan na 21.10.2026 (linia P1, gałąź `claude/logika-skala`).** Analizę napisano na `main`. Na linii P0/P1
> (PR #4 → #5) część braków jest już zrobiona: odstęp wymiany prośby Haliny (`nextSwapAtMs`), Kronika bez
> niewykonalnych zadań (`GardenStory.Supported/Waiting`), **rozdziały 3–14 przepisane** na rodzaje, które gra liczy,
> gatunki startowe (B6), „Posadź” z zapasu (B7), miejsca bez funkcji „Wkrótce” (B5) i Rabaty 11–12 od stopnia 7 (B12).
> Kod PR #11 (B4/B1 na `main`) dubluje tamte zmiany innymi nazwami pól i zderzy się z PR #4, dlatego na P1
> przeniesiono tylko analizę i krzywą cen. Zdania o „Kronice po 62 minutach” opisują `main`. Skala postaci i motyli
> oraz import lasu: rozdz. 6 (poprawione 21.10). **Krzywa cen z rozdz. 5 wdrożona 21.10 (decyzja właściciela)**:
> `krzywa_cen_wdroz.py` → `productPrice` 29 gatunków w `GardenRulesSource.json` (25 w katalogu gry) i ceny kwiatów bukietów.

## 0. Najważniejsze

1. Rdzeń gatunku to **cztery zegary naraz**: akcja (sekundy), uprawa (minuty–godziny), dzień (prezent, prośby), tydzień (wydarzenie). „Mój Ogródek” ma dwa pierwsze; dnia i tygodnia jeszcze nie ma, a Kronika staje po ok. 62 minutach.
2. Hay Day trzyma gracza **zawsze widocznymi celami do wyboru** (tablica do 9 zamówień, łódź, sąsiedzi). U nas jest jedna prośba Haliny i jedna linia Kroniki.
3. **Dłuższa uprawa musi dawać więcej na jedną wizytę.** U nas w 14 z 34 przypadków dłuższy gatunek daje mniej zysku z cyklu niż krótszy (hortensja 6 h: 5 monet, ogórek 25 min: 10). Przez to nie ma powodu sadzić „na noc”, a to podstawa rytmu powrotów.
4. Gatunek „cozy” odchodzi od kar (FarmVille: więdnięcie) na rzecz **nagrody za powrót**. Hay Day: „uprawy nigdy nie umierają”. Nasze rośliny też nie umierają, i tak ma zostać.
5. Najbardziej rozpoznawalne „czucie” Hay Day to **akcja przeciągnięciem po wielu polach** i nagrody lecące do licznika. Nagrody już mamy, gestu jeszcze nie.

W tym PR: limit wymiany prośby Haliny (raz na 30 min) i Kronika, która nie pokazuje zadania niemożliwego do zrobienia. Szczegóły w rozdz. 8.

## 1. Jak badaliśmy (REA)

- REA Workbench służy do zbierania reguł z dowodami. Do bazy startowej REA dopisano 13 źródeł, 7 nowych reguł, projekt „FarmVille / FarmVille 2” i 14 własnych decyzji „Mój Ogródek”. Specyfikacje są w `REA/reports/*-spec.md`, a generator w `REA/tools/moj_ogrodek_decisions.py`.
- Nie dekompilowaliśmy cudzych gier i nie kopiujemy grafik ani kodu. Opieramy się na publicznych opisach wydawców, wiki, prasie i analizach projektowych.
- Dostęp sieciowy w środowisku był ograniczony: strony wiki były niedostępne do pobrania, działała tylko wyszukiwarka. Dlatego liczby oznaczamy poziomem pewności:
  **[O]** opis wydawcy, **[W]** wiki lub społeczność, **[A]** analiza projektowa, **[Z]** znajomość gatunku, do sprawdzenia w grze.
- Liczby naszej gry pochodzą z kodu i z audytu 19.10 (`Docs/Evidence/Zestaw-2026-10-19/`). Krzywą cen policzył `Docs/Analiza/krzywa_cen.py`.

## 2. Anatomia pętli: cztery zegary

| Zegar | Hay Day | FarmVille (1/2/3) | Township | Mój Ogródek dziś |
|---|---|---|---|---|
| **Akcja (1–3 s)** | dotknij narzędzia, przeciągnij po polach [A: prasa 2012]; plon leci do stodoły | klik na pole (FV1), później gesty | dotknięcie pola lub fabryki | dotknij rabaty → dymek → Posadź / Podlej / Zbierz; latające monety ✓ |
| **Sesja (2–10 min)** | pszenica 2 min [W], kukurydza 5 min [W]; szybkie cykle na start; sianie, karmienie, kolejki produkcji | krótkie uprawy na sesję | szybkie pola i fabryki | stokrotka-prezent 25 s, rzodkiewka 12 min, stokrotka 15 min ✓ |
| **Powrót (1–8 h)** | długie uprawy i produkty, łódź, kolejki do pełna przed wyjściem [Z] | więdnięcie wymusza powrót w oknie [A] | pociągi, samolot, kolejki | długie gatunki są **nieopłacalne** (rozdz. 5), więc „na noc” nic się nie opłaca |
| **Dzień** | darmowy obrót koła [W], odnawiane zamówienia, skrzynki | dzienne limity darów i akcji u sąsiadów [W: Wikipedia] | zadania dnia | **brak** (w planie: 3 cele dnia, D23) |
| **Tydzień** | derby sąsiedztwa [W], wydarzenia | co-opy, wydarzenia sezonowe | regaty, wydarzenia | **brak** (w planie: Wystawa co 7 dni) |
| **Miesiące** | poziomy do 100+, rozbudowa terenu rzadkimi materiałami [W] | kolekcje, mistrzostwo upraw [Z] | poziom + populacja jako dwie bramki [O] | Mądrość do 100, pary rabat, miejsca na mapie (część bez funkcji, B5) |

**Wniosek:** gra musi mieć w każdej chwili *coś na teraz, coś na później i coś na jutro*. Mamy tylko „teraz”.

## 3. Dlaczego to wciąga: 10 mechanizmów i wersja „cozy” dla nas

| # | Mechanizm | Jak robią to inni | Wersja bez presji dla „Mój Ogródek” | Mamy? |
|---|---|---|---|---|
| 1 | **Umówiony powrót** (appointment) | FV: więdnięcie, nagroda i kara [A]; HD: długie uprawy i łódź | premia „świeży plon” przez 2 h po dojrzeniu (+1 stopień jakości), nigdy kara | nie |
| 2 | **Zawsze widoczny wybór celów** | HD: tablica do 9 zamówień; odrzucenie = 6–30 min czekania [W] | tablica 3 próśb od mieszkańców (Halina, Basia, Pan Zdzisław), wymiana co 30 min | 1 prośba; limit wymiany ✓ (ten PR) |
| 3 | **Nagroda zmienna** | HD: rzadkie materiały ze zbioru, skrzynki [W] | „Skarby ogrodu” (sznurek, gwoździe, deska) z gwarancją co N zbiorów | nie |
| 4 | **Postęp na oczach** | paski XP, liczniki, odblokowania co poziom | Mądrość, karta rabatki z pierścieniem wzrostu i karta zadania (zestaw z 19.10) | ✓ |
| 5 | **Kolekcja i komplet** | FV: kolekcje, mistrzostwo upraw [Z] | Zielnik: gwiazdka mistrzostwa gatunku po 10/50/150 zbiorach (ozdobna plakietka) | nie |
| 6 | **Wyrażanie siebie** | dekoracje, układ farmy | Urządź (T26), prezenty Haliny już są zapisane | prezenty ✓, stawianie nie |
| 7 | **Wzajemność i obowiązek** | FV: 5 akcji u sąsiada dziennie, dary [W]; HD: pomoc przy łodzi | mieszkańcy proszą, dziękują, odwzajemniają się prezentem (bez innych graczy) | Halina ✓ |
| 8 | **Rytm dnia** | HD: koło raz dziennie [W] | poranny prezent raz na dzień ogrodu, **bez serii do stracenia** | nie |
| 9 | **Rytm tygodnia** | HD: derby [W] | Wystawa ogrodu co 7 dni (już w biblii, r.2.2) | nie |
| 10 | **Przyjemność dotyku** („juice”) | HD: przeciąganie po polach [A], plon leci do magazynu | malowanie akcji palcem (P02A), sprężyste przyciski ✓, liczniki ✓ | częściowo |

**Czego świadomie nie bierzemy:** więdnięcia, energii, płatnego przyspieszania jako głównej monetyzacji, handlu i rankingów z innymi graczami oraz presji pełnego magazynu. Odbiorczynie 30–65+ lat (biblia r.1) mają grać bez wyścigu.

## 4. Systemy i zasady: porównanie

| System | Zasada u innych | U nas | Luka / decyzja |
|---|---|---|---|
| Uprawa | zbiór daje 2 za 1 nasiono, uprawy nie umierają [O/W] | plon 1–7 szt., jakość 4 stopnie, stres zamiast śmierci ✓ | ok; dodać premię „świeży plon” |
| Zamówienia | tablica, mieszanka łatwych i trudnych, nagroda monety + XP, odrzucenie z odstępem [W] | 1 prośba Haliny, nagroda `round(cena×n×1,6)+2`, +15 Mądrości | **tablica 3 próśb**, odstęp wymiany ✓ |
| Sprzedaż | HD: przydrożny sklep, gra proponuje cenę ±; gazeta z ofertami [W] | stragan: wycena przed potwierdzeniem, jedna klientka ✓ | popyt i typy klientów (T30) |
| Produkcja | jeden aktywny produkt w budynku, kolejka slotów, gotowe czeka na odbiór [O] | bukiety z Pracowni ✓; kuchnia/piwniczka po 1.0 | kolejka 2 slotów, atomowe składniki (decyzje r001–r003) |
| Magazyn | stodoła i silos ulepszane rzadkimi materiałami (+25 miejsc do 1000) [W]; nadmiar po bonusie zostaje [O] | Spiżarnia bez limitu | **zostaje bez limitu** w 1.0 (nie dla tej grupy odbiorczyń) |
| Rozbudowa | HD: działki za akty, młotki, paliki; przeszkody usuwane narzędziami [W] | pary rabat za monety + stopień ✓; płatne miejsca bez funkcji (B5) | druga bramka: Skarby ogrodu; przeszkody (krzak, kamień) za nagrodę |
| Postęp | HD: XP i poziom; Township: poziom + populacja [O] | Mądrość 100 stopni, premia L×5, nasiona co 2 stopnie ✓ | luka par rabat stopień 4 → 10 (B12) |
| Fabuła i cele | HD: osiągnięcia; Township: zadania | Kronika: rozdz. 1–2 działają, 3+ wymagają nieistniejących systemów (B1) | patch ✓; przepisanie 3+ na liczone rodzaje (Krok 2) |
| Czas offline | postęp liczony według czasu (serwer) | zegar 5 s, nadrabianie do 72 h, naprawa zegara ✓ | ok (B11: cofnięcie zegara) |
| Społeczność | FV: sąsiedzi, co-opy do 50 [prasa]; HD: sąsiedztwa | NPC: Halina, Basia, Zdzisław | NPC zamiast sieci, do 1.0 bez backendu |

## 5. Ekonomia: liczby i drabina czasów

**Zasada gatunku [A, Z]:** krótka uprawa = więcej monet na godzinę gry, długa = więcej monet na jedną wizytę. Pod nieobecność nikt nie sadzi ponownie, więc gracz wychodzący na 8 h wybiera najdłuższą uprawę, jaka się zmieści, *jeśli* daje najwięcej z cyklu. To robi z czasu uprawy decyzję gracza, a nie pułapkę.

**U nas (z `GardenRulesSource.json`, średni plon, cena plain):** 34 gatunki gruntowe do 10 h, **14 spadków** zysku z cyklu przy dłuższym wzroście. Przykłady zysku na cykl: ogórek 25 min **10**, irys 260 min **6**, piwonia 340 min **7**, hortensja 360 min **5**, róża 300 min **13**, lawenda 480 min **18**. Audyt 19.10 policzył w oknie 8 h: róża −2,0 monety/h, lawenda −3,8 monety/h.

**Propozycja:** zysk z cyklu `P(T) = 1,2 · T^0,62` (T w minutach). Daje to rzodkiewkę 4, tulipan 10, bratek 21, różę 40, lawendę 54 i poziomkę 63. Godzinowo: 20–24 monety/h dla krótkich, 6–8 monet/h dla długich. Krótka gra nadal płaci najlepiej, a wieczorne sadzenie przestaje być stratą. Pełna tabela z ceną dziś i ceną proponowaną: `Docs/Analiza/krzywa_cen.csv`, a generator to `krzywa_cen.py`.

Zastrzeżenia, które trzeba sprawdzić przed wdrożeniem:
- byliny odrastają bez nasion, więc ich realny zysk jest wyższy;
- nagroda Haliny skaluje się z ceną, więc wzrośnie razem z nią;
- zmiana wymaga przebiegu `audyt-logiki/symulacja.py` (zasada z przekazania 19.10).

**Źródła i ujścia monet:**
- dziś monety przychodzą ze straganu, od Haliny, z Kroniki, z premii za stopień oraz z królika i jabłek;
- monety wychodzą na nasiona, pary rabat i miejsca (te ostatnie bez funkcji);
- brakuje stałego ujścia na późniejszy etap: Urządź, remonty, Skarby.

Hay Day i Township mają **dwie bramki** rozbudowy: pieniądz + rzadki materiał albo poziom + populacja [O]. Dzięki temu gromadzenie monet nie przeskakuje treści.

## 6. Skala assetów i konwencje grafiki

Dla skali układu mamy już research Hay Day w `Docs/Plan/Architektura_mapy_v3/skala-v3.md` (rabata 2×2 kratki, dom 4×4 ≈ 2,2 rabaty, postać ≈ 0,38 domu, piekarnia 3×3, mleczarnia 4×4 [W]). Te proporcje zostają. Uzupełnienie:

| Konwencja | W gatunku | U nas | Do zrobienia |
|---|---|---|---|
| Przesadzona skala obiektów | budynki i zwierzęta większe niż w realnej skali względem pól [W/Z] | dom 1,74× powiększony (v3) ✓ | — |
| Strefy dotyku | min. 44 pt (Apple HIG) i 48 dp (Material) | ≥ 48 dp na każdym ekranie ✓ | — |
| Stan gotowości z daleka | dojrzałe pole wyraźnie zmienia kolor lub sylwetkę; ikonka nad budynkiem z gotowym produktem [Z] | pierścień wzrostu na karcie rabatki, dymki | **znaczek „gotowe” nad rabatą** widoczny przy oddaleniu ≤ 0,6 |
| Gruby, ciepły kontur | czytelne sylwetki na małym ekranie [Z] | kontur #5c3d2e ✓; ikony R04 z ciemnym konturem | przekolorować ikony HUD (Krok 3 z 19.10) |
| Nagroda leci do licznika | plon i monety lecą do HUD, licznik dolicza [Z] | ✓ (loty monet, doliczanie) | lot plonu do Spiżarni w doku |
| Jedna sprawa = jeden kolor | kolory walut i budynków | `MapaPaleta` ✓ (19.10) | — |
| Rozdzielczość tekstur | ostre przy przybliżeniu ok. 1,4–1,6× [Z] | ✓ 21.10: las importowany w 4096 (było 2048, −27%); `Tools/Mapa/audyt_skali.py` pilnuje przycięcia | ASTC 6×6 dla faz roślin (po teście na telefonie) |
| Skala postaci i zwierząt | postać ≈ wysokość drzwi, zwierzęta i owady czytelne, ale mniejsze od ludzi [Z] | ✓ 21.10: postacie 0,31–0,35 j. (drzwi 0,28–0,40 j., płot 0,21 j.; było 0,25–0,28), motyl 0,11 j. (był ~0,26 j., tyle co człowiek) — `MapaSkala`, kontrola w `MapaScenariusz` | trasy NPC liczone dla sylwetki 0,26 (`zycie.SYLWETKA`) — przeliczyć przy następnej przebudowie tras |
| Animacja „sprężysta” | squash & stretch przy sadzeniu i zbiorze, kołysanie upraw [Z] | wiatr, sprężyste przyciski ✓ | podskok rośliny przy zbiorze, „pop” nasiona |

## 7. Braki, które trzeba zrobić (priorytety)

Koszt: S (do 1 dnia), M (2–4 dni), L (tydzień+). „Krok n” odsyła do przekazania z 19.10.

### P0 — pierwsza godzina i powód powrotu
| Co | Dlaczego (gatunek) | Koszt |
|---|---|---|
| ✓ Kronika rozdz. 3+ przepisana na rodzaje, które gra liczy (prośby, bukiety, klienci, gatunki do 22, rabaty do 16) | na `main` cel znika po ok. 62 min; w HD zawsze jest następny cel | **zrobione na P0/P1 (Codex, PR #4)** |
| Krzywa cen długich upraw (rozdz. 5) | bez niej nie ma umówionego powrotu „na noc” | S + symulacja |
| ✓ Gatunki startowe (B6) i „Posadź” z zapasu (B7) | pierwsza sesja nie może zamrażać 101 ze 120 monet | **zrobione na P0/P1** |
| ✓ Płatne miejsca z funkcją albo „Wkrótce” (B5) | każdy zakup w HD daje coś od razu | **zrobione na P0/P1** („Wkrótce”) |
| ✓ Odstęp wymiany prośby (B4) | HD: odrzucenie zamówienia kosztuje czas oczekiwania | PR #11 na `main`; na P1 już od PR #4 |
| ✓ Kronika bez niewykonalnego zadania (B1, łatka) | cel w HUD musi być wykonalny | PR #11 na `main`; na P1 już od PR #4 |

### P1 — rytm dnia i głębia
| Co | Wzór | Koszt |
|---|---|---|
| Tablica 3 próśb mieszkańców (różne długości, nagroda z wartości) | ciężarówka HD | M |
| Malowanie akcji palcem po wielu rabatach (P02A) | przeciąganie HD | M |
| Poranny prezent raz dziennie, bez serii | koło HD, bez kary | S |
| „Świeży plon”: premia za zbiór w 2 h po dojrzeniu | supercompensation zamiast więdnięcia | S |
| Skarby ogrodu z gwarancją (druga bramka miejsc i remontów) | materiały HD | M |
| Mistrzostwo gatunku w Zielniku (gwiazdki, plakietki) | kolekcje i mistrzostwo FV | M |
| Przeszkody na mapie do usunięcia sekatorem lub grabiami za Skarb | przeszkody HD | M |
| Popyt i typy klientów na straganie (T30) | gazeta i sklep HD | M |

### P2 — po premierze
- Wystawa co 7 dni.
- Kuchnia i piwniczka z kolejką.
- Zwierzęta z etapami (FV3, bez śmierci).
- Łowienie (T45), sezony, opt-in powiadomienia „Róże zakwitły” (maks. 2 dziennie).

## 8. Wdrożone w PR #11 (na `main`; na P1 te zmiany już istnieją, zob. nota na górze)

- `GardenNeighborOrders`: jedna darmowa wymiana prośby na 30 min (`lastSwapAtMs` w zapisie, pole addytywne). Licznik minut widać w liście Haliny, a przycisk wymiany jest wyłączony do końca odstępu. Zegar cofnięty przed wymianę traktujemy jak naprawę zegara.
- `GardenStory.IsSupported` / `AwaitsContent`: gdy rozdział ma niedokończone zadanie, którego gra nie liczy (np. ozdoby), pasek zadania pokazuje „Ciąg dalszy Kroniki wkrótce”. Nie ma wtedy paska postępu ani obietnicy nagrody, a lista zadań pokazuje „wkrótce” zamiast 0/2.
- Testy EditMode `HalinaKronikaTests` (odstęp, minuty, zegar, rodzaje zadań, wykonalność rozdz. 1–2 ze źródła JSON). Dowód `GardenConceptEvidence` uwzględnia odstęp.
- REA: źródła, reguły i decyzje opisane w rozdz. 1.

## 9. Źródła

- Supercell — Product Making (oficjalne, w bazie REA od 18.10)
- Hay Day — App Store: https://apps.apple.com/app/506627515
- TUAW/AOL (2012) — Hay Day brings gesture based farming: https://www.aol.com/2012/06/22/hay-day-iphone-ipad/
- TUAW/AOL (2013) — Hay Day developer interview: https://www.aol.com/news/2013-03-18-hay-day-interview.html
- Hay Day Wiki — Silo: https://hayday.fandom.com/wiki/Silo ; Daily Dirt: https://hayday.fandom.com/wiki/Daily_Dirt
- SuperCheats — Increasing storage / Roadside shop: https://www.supercheats.com/hay-day/walkthrough/increasing-storage , https://www.supercheats.com/hay-day/walkthrough/roadside-shop
- Sportskeeda — Hay Day Derby: https://www.sportskeeda.com/esports/5-tips-completing-hayday-s-derby-event
- Pocket Gamer — free diamonds (koło, skrzynki): https://www.pocketgamer.com/hay-day/hay-day-all-the-ways-to-get-free-diamonds
- Wikipedia — FarmVille: https://en.wikipedia.org/wiki/FarmVille
- Adrian Crook — FarmVille wither: https://adriancrook.com/should-farmvilles-famous-wither-mechanic-be-left-to-rot/
- Game Developer — Beyond wither: https://www.gamedeveloper.com/design/beyond-wither-supercompensation-in-games
- PocketGamer.biz — FarmVille 2 clans: https://www.pocketgamer.biz/crops-with-clans-how-zynga-rethought-farmville-2-for-the-post-facebook-generation
- Playrix (Township) i Zynga (FarmVille 3) — artykuły pomocy w bazie REA od 18.10
- Własne: `Docs/Evidence/Zestaw-2026-10-19/audyt-logiki-gry.md`, `Docs/Plan/Architektura_mapy_v3/skala-v3.md`, biblia gry r.1–2
