# Mapa ogrodu 1:1 wg zdjęcia właściciela (17.10.2026)

Wzorzec: `ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy.png` (941×1672, kopia oryginału `.webp`).
Cel: ekran gracza i mapa wyglądają **dokładnie** jak zdjęcie, a każdy element (dom, rabata, drzewo,
tabliczka, płot, most…) jest osobnym obiektem Unity z własnym sprite'em.

## Jak to działa

1. `segmentuj.py` rozkłada zdjęcie na **podłoże** (trawa, ścieżki, woda) i **obiekty**.
   Konstrukcje opisuje `obiekty.json` (ramki, kontury budynków, przypisanie do miejsc katalogu);
   roślinność (≈650 drzew, krzewów, trzcin) dzieli się automatycznie (SLIC + klasyfikacja koloru).
   Maski tworzą **rozbicie** pikseli, więc złożone warstwy dają zdjęcie co do piksela.
2. `buduj.py` — piksele z **zdjęcia wyostrzonego AI 4×** (`wzorzec_mapy_ai_x4.png`, `wyostrz.py`, Real-ESRGAN
   x4plus-anime) zmniejszonego do skali **3×** (`common.SCALE`, PPU 300 — kadr Ogród ≈ 1 teksel na piksel telefonu),
   **czyste wycięcia** (`wyciecia.py`: trawa i droga doklejone do drzew, krzewów i płotów wracają do podłoża —
   obiekt kołysze się i przygasa bez „ramki” trawy, nie zasłania postaci pikselami ścieżki), warstwa podłoża
   (pod obiektami gładko uzupełniona), atlas obiektów 2×4096² (strony według wiersza rysowania — paczki sprite'ów
   przerywa tylko granica stron), 2 px zakładki między sąsiadami (bez szczelin przy mipmapach).
3. `biblioteka.py` — czyste drzewa do ponownego użycia (świerki, liściaste, jabłonie, kwitnące).
4. `las.py` — las nad i pod zdjęciem (447 drzew z biblioteki, drogi przedłużone w las), żeby
   na wysokich telefonach nie było pustki.
5. `unity.py` — `.meta` (deterministyczne GUID), `Assets/Art/Mapa/mapa_uklad.json`, biblioteka
   pojedynczych sprite'ów, scena `Assets/Scenes/Mapa/MapaOgrodu.unity` (YAML Unity 6) i wpis
   w Build Settings (mapa = pierwsza scena, ogród `MojOgrodekSprite` zostaje w buildzie).
5a. `rabaty.py` — działające rabaty: wnętrze każdej z 14 rabat (ręczna poprawka: pole `wnetrze` w `obiekty.json`),
   rama bez wnętrza (`Assets/Art/Mapa/Rabaty`), dopasowanie ziemi gry i miejsca 6 roślin (`WORK/rabaty.json`).
5b. `zycie.py` — kominy (`kominy`), trasy NPC po ścieżkach (`npc`), jabłko ze zdjęcia, maska i nurt wody
   (`Assets/Art/Mapa/Zycie`, `WORK/zycie.json`). `unity.py` dokłada z tych danych logikę gry do sceny.
5c. `polana.py` (moduł, nie krok) — **leśna polana pod zdjęciem** z Rabatami 13–14 (para-14) i tabliczką „13”
   (pole `polana` w `obiekty.json`, miejsce `m13`). Zdjęcie nie ma miejsca na tę parę, więc stoi ona w lesie
   dorysowanym pod zdjęciem, na końcu drogi na południe; kadr zdjęcia zostaje 1:1. Używają go `las.py`
   (jasna trawa, plac, droga do placu, bez drzew, płynne przejście runa ze zdjęcia), `rabaty.py` (kopie
   wnętrz rabat 15–16), `unity.py` (obiekty, tekstura `Assets/Art/Mapa/Polana/tabliczka_13.png` z tabliczki 4
   i czcionki gry Baloo 2) i `podglad.py`.
5d. `ui.py` — zestaw UI w stylu wzorców R04/R07 (decyzja właściciela 18.10): wycinki z paneli wzorców
   wyostrzonych lokalnie Real-ESRGAN x4 (`ArtDirection/References/UI_2026-10-18/*_ai_x4.png`), bez napisów,
   cyfr i cieni wzorca, spakowane w **jeden atlas** `Assets/Art/Mapa/UI/ui_atlas.png` (2048×1024, PPU 100,
   prostokąty i obramowania 9-slice w `Assets/Art/Mapa/ui.json`). `unity.py` zapisuje `.meta` atlasu i listę
   `MapaGra.wyglad`; w grze `MapaWyglad` podmienia grafiki HUD, a `MapaStragan` buduje stragan.
6. `podglad.py`, `ui_podglad.py` — złożenie jak w Unity i porównanie ze zdjęciem
   (`Docs/Evidence/Mapa/`), kadry telefonu 1080×2340 i 1080×1920.
7. `sprawdz_unity.py` — kontrola offline: YAML, fileID, hierarchia, sprite'y w atlasie, pola skryptów.

```bash
PYTHONUTF8=1 python Tools/Mapa/wszystko.py      # przebudowa bez segmentacji, ~5 min w 3x (--od-zera: z segmentuj.py)
```

Kolory: stonowane o 25% w shaderach mapy (`MapaWiatr.odbarwienie`, globalne `_MapaOdbarwienie` w `Mapa Wiatr`,
`Mapa Ton`, `Mapa Strumien`; `unity.py` → `ODBARWIENIE`). Tekstury trzymają kolory zdjęcia, więc ton stroi się
jednym suwakiem w Inspektorze bez przebudowy. Na telefonach tekstury mapy idą w ASTC 4×4 (`unity.py` → `platform`).

Wyniki pośrednie: `Library/MapaWork/` (poza repo), kopia w repo: `Tools/Mapa/praca/` — `common.py` odtwarza ją,
gdy `Library/MapaWork` nie istnieje (nowy komputer), a `zapisz_prace.py` aktualizuje kopię po zmianach pipeline'u.
Nie uruchamiaj ponownie `segmentuj.py`: zamrożone maski i sylwetki zależą od obecnego podziału zdjęcia.
Pakiety Pythona: `Tools/Mapa/requirements.txt`. Zależności: numpy, opencv, scikit-image, scipy,
Pillow, PyYAML (bez pobierania modeli, bez kredytów).

## Unity

- Scena **MapaOgrodu**: kamera startuje w kadrze „Ogród” (dom + 6 rabat — ekran gracza),
  przycisk „Mapa” pokazuje całość; przeciąganie przesuwa, szczypanie/kółko przybliża.
- Dotknięcie miejsca otwiera panel: nazwa, stan (Twój ogród / od stopnia N · cena / Do kupienia /
  Wkrótce), opis; z ogrodu — „Wejdź do ogrodu” (scena `MojOgrodekSprite`, a w niej przycisk
  „Mapa” powrotu — dodawany w kodzie tylko po wejściu z mapy).
- Stopień gracza czytany z zapisu Unity (`GardenSaveRepository`, tylko odczyt). Dostępne miejsca
  dostają złotą kropkę nad tabliczką. Odblaski na wodzie (`MapaWoda`).
- Menu Edytora: **Tools/Ember/Mapa/Sprawdź assety mapy**, **Przebuduj scenę MapaOgrodu (Tools/Mapa)**
  (uruchamia ten pipeline: `unity.py`, a bez `Library/MapaWork` pełne `wszystko.py`; wymaga Pythona
  z pakietami jak wyżej), **Ustaw mapę jako pierwszą scenę**. Dawna odbudowa natywnym API rysowała samą
  warstwę zdjęcia bez logiki gry i została usunięta (17.10.2026).
- Test EditMode: `Assets/Tests/EditMode/MapaOgroduTests.cs`.

## Logika miejsc (liczba na tabliczce = stopień z katalogu odblokowań r8)

| Tabliczka | Miejsce | Wpisy katalogu |
|---|---|---|
| — | Ogród gracza (dom, przybudówka, szopa, 6 rabat) | rdzeń |
| 1 | Rabaty 7–8 | `para-08` (40) |
| 4 | Rabaty 9–10 | `para-10` (80) |
| 5 | Łowisko z tunelem foliowym (domek rybaka, pomost, łódka) | `szklarnia-1` (420), `lowisko` |
| 8 | Łąka sąsiadki (ogrodzona działka) | `parcela-2` (900) |
| 9 | Drewniana szklarnia ze straganem | `szklarnia-2` (950) |
| 10 | Pole kwiatów na bukiety + Rabaty 11–12 | `para-12` (120) |
| 12 | Pasieka w sadzie Haliny (dom sąsiadki, ule, jabłonie) | `pasieka` (800) |
| 13 | Leśna polana pod zdjęciem + Rabaty 13–14 (poza kadrem zdjęcia, `polana.py`) | `para-14` (160) |
| 15 | Oranżeria wiktoriańska + Rabaty 15–16 | `szklarnia-3` (2400), `para-16` (200) |
| Wkrótce | Zagroda zwierząt (kurnik, klatka, wiata) | `w2-K`, `w2-KR`, `w2-OW` (T31) |
| ⇄ | Droga do wsi (most), leśne szlaki W i S | wyprawy — wkrótce |

Liczby ze zdjęcia zgadzają się z progami katalogu, więc układ zdjęcia zostaje bez zmian.
Jedyny brakujący próg rabat (para-14, stopień 13) ma tabliczkę „13” na polanie pod zdjęciem.
Kolejność szklarni (5 → 9 → 15) odpowiada kolejnym ulepszeniom z katalogu; pasieka stoi przy
domu sąsiadki Haliny, zgodnie z zasadą „Halina = sąsiadka i mentorka”.

## Ograniczenia (stan 17.10.2026)

- (Stan 17.10 wieczór) Sprawdzone w Unity 6000.6.6f1 w batchmode: kompilacja, Sprawdź assety, EditMode
  `MapaOgroduTests`, PlayMode `MapaGraTests` — PASS. Offline nadal `sprawdz_unity.py` PASS i złożenie = zdjęcie.
- Grafika pochodzi z obrazu 941×1672 powiększonego 2× — przy największym przybliżeniu jest
  miękka; ostrzejsza wersja wymaga zdjęcia w wyższej rozdzielczości (pipeline przyjmie je bez zmian).
- (Stan 17.10 wieczór) Rabaty działają na mapie: `MapaGra` wczytuje `MojOgrodekSprite` addytywnie jako silnik
  (NativeGarden) i podpina jego rabaty pod rabaty zdjęcia — szczegóły w `Docs/Handoff/MAPA_PRZEKAZANIE.md`.

## Walidacja pipeline (18.10.2026, offline)

- `unity.py:export_library` i polana wybieraja strone atlasu wedlug `strona` oraz wysokosc tej strony.
  Kontrola 95 eksportowanych wycinkow biblioteki: 60 ze strony 0, 35 ze strony 1; bez roznic pikseli.
- `polana.tabliczka` wykrywa szeroka deske po liczbie nieprzezroczystych pikseli w wierszu.
  Ciemny slupek nie powieksza obszaru cyfr; tabliczka 13 miesci napis na desce.
- Aktualny pipeline: 753 sprite ze zdjecia (10 swiadomie oddanych w calosci podlozu), 3 obiekty polany,
  406 kep / 667 segmentow wiatru, 16 rabat, 14 miejsc, 447 drzew lasu, biblioteka 111 assetow.
- `roznica.json`: max 0. `zaslony_tras.py`: Halina 4, Basia 5, Zdzislaw 0 (bez regresji).
- QA wyciec: 756 obiektow, 8 flag koloru do przegladu, 0 pominiec, 0 niezgodnosci atlasu.
  Raport po: `Docs/Evidence/Mapa/qa/wyciecia-po/indeks.html`; liczby i kontrola cropow:
  `Docs/Evidence/Mapa/qa/pipeline-po.json`. To kontrola offline, bez shaderow, ruchu i ASTC.
- Testy regresji: `python -m unittest discover -s Tools/Mapa -p test_atlasy.py` (dwie strony roznej
  wysokosci i cyfry nad ciemnym slupkiem). Pozostale zestawy: `test_kepy.py`, `test_qa_wyciecia.py`
  oraz `python Docs/Evidence/Mapa/qa/ai/test_maska.py`.

## Cienie przy trasach NPC (22.10.2026)

Postacie „wchodziły pod cienie”: segmentacja przypisała obiektom (zwykle „drzewom”) płaty cienia i trawy przy
ścieżce, a obiekt sortuje się po najniższym wierszu maski. Postać idąca tuż za takim obiektem była przykryta
pikselami cienia z jego sprite'a. Poprawka w danych, bez zmian kodu gry:

- `obiekty.json` → `wyciecia_qa`: 5 segmentów z samego cienia/trawy w całości do podłoża (`podloze`:
  drzewo-liściaste 121, 125, 135, 153, 192) i 5 konturów tego, co w segmencie jest obiektem (`kontur`: słupki
  płotu 108, 146, 154, mały krzak 175, krzak, wiadro i kij przy szopie 236). Reguła `kontur` może mieć pole
  `podstawa`: `wyciecia.metadane` ustawia wtedy stopę sortowania z konturu, a nie z pasa cienia, który był
  najniższym wierszem segmentu (np. 236: 817 → 793). Podłoże pokazuje te same piksele zdjęcia
  (`roznica.json` max 0), więc cień zostaje na mapie, tylko pod postacią.
- `zycie.py` → `SYLWETKA` (17, 43): planer tras liczył zasłonę dla postaci 0,26 j.; po powiększeniu postaci do
  `MapaSkala.WzrostPostaciWGrze` (≈ 0,42 j.) głowa wchodziła pod front szklarni 9 i stragan. `zaslony_tras.py`
  używa tej samej sylwetki.
- Wynik: 748 sprite'ów ze zdjęcia (15 oddanych podłożu), `zaslony_tras.py`: Halina 0, Basia 0, Zdzisław 0
  (> 25% sylwetki). Zostają tylko zasłony prawdziwymi obiektami bliżej widza (słupek płotu, ściana szopy, krzew).

## Przeglad rzeczywistych kadrów po efektach

Po ukonczeniu eksportu Unity `Docs/Evidence/Mapa/qa/po-efekty` uruchom:
`python Tools/Mapa/qa_kadry.py`. Narzedzie wymaga kompletu 27 PNG i zapisuje w
`Docs/Evidence/Mapa/qa/porownania-efekty` indeks wszystkich kadrów, trzy porownania szyb,
porownanie chmur, wyciete roznice RGB x4 oraz `metryki.json` z hashami wejsc i metrykami.
Crop obejmuje kazdy rzeczywiscie zmieniony piksel i margines 24 px; pary zachowuja rozdzielczosc 1:1.
Obrazy zrodlowe nie sa zmieniane. Istniejacy katalog wynikowy domyslnie powoduje odmowe;
ponowne przeliczenie wymaga innego `--out` albo jawnego `--overwrite`.


## Lokalne korekty masek (18.10.2026, koncowy eksport offline)

`sylwetka074.py` odtwarza zaakceptowany kontur V5 w skali 3x z
`sylwetka074.json`: 25 522 texele korony i pnia, bez drogi, slupka plotu
ani zielonego klina przy szyjce pnia. Regula sprawdza identyfikatory,
boxy szesciu zrodel i hash kolorow ROI; nie zmienia zrodel AI.
074/075 maja wspolna lokalna stope [465.67, 572] i sortowanie 572.
Ich finalna alfa jest zamknieta do V5, a sasiedzi nie kopiuja tej sylwetki
przez over/halo. `swierk_01` korzysta z tej samej maski i stopy.

Po przegladzie jasnych lisci/owocu dodano lokalne `zachowaj` z boxguardem
dla `drzewo-lisciaste-018`, `024`, `026`; model koloru mylil je z podlozem.
Osobna regula `chronione_texele3` po zwyklym cleanup zachowuje dokladnie
66 zrodlowych texeli brzegu iglaste086: 6 w lisciaste198 i 60 w lisciaste207.
Wlasciciele rawID zostaja; strzezone sa skala 3, box, zakres i rawID.
Pozostala czesc masek podlega dotychczasowemu czyszczeniu.

Testy z rzeczywistymi fixtures:

- `python -m unittest discover -s Tools/Mapa -p test_sylwetka074.py` (5),
- `python -m unittest discover -s Tools/Mapa -p test_liscie.py` (2),
- `python -m unittest discover -s Tools/Mapa -p test_chronione_texele.py` (3).

Caly zestaw: `python -m unittest discover -s Tools/Mapa -p "test_*.py"`
(31 testow) oraz `python Docs/Evidence/Mapa/qa/ai/test_maska.py` (7).
Przebieg masek: 36/36 PASS; `sprawdz_unity.py` PASS; rekonstrukcja
14 160 168 pikseli max 0; zaslony Halina 4 / Basia 5 / Zdzislaw 0.
Kontrola 95 wycinkow biblioteki: 60 ze strony 0, 35 ze strony 1,
0 niezgodnosci; tabliczka 13 zgodna. Rzeczywista alfa atlasow 074/075:
25 522 texele, 0 brakujacych, 0 poza konturem, 0 kopii u sasiadow.

Pelny raport `Docs/Evidence/Mapa/qa/wyciecia-po/indeks.html` jest odswiezony:
756 obiektow, 8 flag koloru do przegladu, 0 pominiec, 0 niezgodnosci atlasu,
10 obiektow w calosci oddanych podlozu, 13 zachowanych po przegladzie.
To kontrola offline, bez shaderow, ASTC i ruchu; brak flagi nie oznacza
wizualnego odbioru. Hashe obejmuja takze modul i kontur sylwetka074.

GrabCut ma staly seed 17; pozostale 14 bibliotecznych PNG sa identyczne
z poprzednim deterministycznym eksportem. Las klonuje tylko kompletne
swierk_01/04/07 (wagi 3/3/2): 447 obiektow, jeden atlas 1024x512.
Wszystkie 15 PNG pozostaje jako referencje; 12 innych masek nie
zatwierdzono do samodzielnego klonowania.

Pozostale ograniczenia sa jawne. W probie ruchu 074 V5 zniknely duze
szczeliny i obca wlasnosc pnia, ale nadal widac cienki kremowy footprint
proceduralnego podmalowania ground. Pomiar prawdziwych renderow:
895/895 odslonietych pikseli w dodatniej pozie i 772/866 w ujemnej zgadza
sie z gotowym ground po tonie z bledem <= 3 RGB; probki nie sa zachowanym
source obrysu. Nie poszerzamy maski na trawe i nie zmniejszamy ruchu.
Dowod: `Docs/Evidence/Mapa/qa/sylwetka074/ograniczenie-podmalowania/`.
086 nadal zawiera skaly/czesc lisci; ochrona 66 texeli nie jest odbiorem
calej sylwetki. Odrzuconych lukow lisciaste051/053 nie wdrozono, a iglaste050/052
maja potwierdzone niepelne wlasnosci segmentacji. Lokalna korekta nie
stanowi ogolnego odbioru jakosci wszystkich wyciec. Dowody i szczegoly:
`Docs/Evidence/Mapa/qa/sylwetka074/`, `qa/liscie018-024-026/`, `qa/obrys086/`
i `qa/ograniczenia-innych-kep/`. Finalny ruch/budzet Unity odbiera osobno.

## Puste tabliczki po zakupie (18.10.2026)

Kazde z dziewieciu miejsc liczbowych dostaje w `MapaMiejsce.tabliczkaBezLiczby`
wlasny wariant sprite. Jeden `Polana/tabliczki_bez_liczb.png` 1024x1024
(SpriteMultiple, PPU300, deterministyczne GUID/fileID, limit2048) zachowuje
rozmiar rect, pivot i cala alfe runtime wzorca, lacznie z halo128 i istniejacymi
ubytkami maski. Tab13 pochodzi z osobnego PNG polany. Dotychczasowy globalny
blank tab1 nie odpowiadal geometrii innych tabliczek i usuwal nawet halo tab1.

`tabliczki.py` zmienia wylacznie lokalny glif na papier: atrament, AA/poswiate
i zamkniete oczka cyfry; nie zmienia ramy, gwozdzi ani slupka. ROI i rozmiary
maja jawne guardy. Nie poprawia istniejacych zrodlowych ubytkow wyciecia
papieru ani podloza. Regresje na rzeczywistych roznych tab8/12 przechodza przez
PNG/meta eksportera i sprawdzaja alpha, RGB poza maska, pivot, rect, PPU i IDs:
`python -m unittest discover -s Tools/Mapa -p test_tabliczki.py` (2 PASS).
Pelny zestaw offline po tej korekcie: 38/38 PASS (31 Tools +7 maska AI).
Po imporcie wymagany pozostaje test Unity zakupu i zgodnosci world bounds.

## Koncowa walidacja Unity V7 (18.10.2026)

38/38 offline, EditMode19/19 oraz PlayMode171 kontroli PASS. Zakup m08 przez
prawdziwy przycisk UI wybiera wlasny blank i zachowuje world bounds po animacji.
Pomiar PC przed capture: Ogrod8,887ms/max77 draw,Mapa14,865ms/max126;
budzet+15% PASS. Android offline IL2CPP ARM64 poprawny,VIBRATE w gotowym APK.
Ostatni eksport po Unity jest bajtowo zgodny ze zrodlami runtime,
scena i metadanymi z manifestu383 plikow sprzed importu. Zmieniono tylko
qa_filmy.py (kadrowanie NPC), README (wyniki) i usunieto pusta linie
na koncu tabliczki.py (bez zmiany logiki).
Zmieniono tylko sposob prezentacji dowodu; kod i assety runtime pozostaly te same.
Pelne wyniki i ograniczenia: Docs/Handoff/MAPA_KONTYNUACJA_2026-10-18.md.

## V8 (18.10.2026): podłoże odsłaniane, sylwetki, las 6 wzorców

**Podłoże odsłaniane ruchem** — `buduj.odsloniecie()`: pas pod brzegiem każdej kępy wiatru
kontynuuje widoczny kontekst wokół całej kępy (podłoże i inne obiekty, bez własnych segmentów,
2-tekselowego pierścienia AA i granicznych tekseli obcych obiektów), σ 1,5, 6 tekseli kontekstu
+ 10 tekseli przejścia do wypełnienia klas. Osłona 36 tekseli przy górnej/dolnej krawędzi zdjęcia
(szew `las.py`; `las_dol.png` bajtowo = HEAD). Zmieniane są tylko piksele pod obiektami — złożenie
statyczne dalej = zdjęcie (max 0). Testy `test_podloze.py` (4), fixture `Fixtures/podloze074.npz`.

**Sylwetki iglaków 086, 050/051, 052/053** — `sylwetki.py` + `sylwetki.json` + `Sylwetki/*.png`
(zamrożone maski 3x z przeglądu `Docs/Evidence/Mapa/qa/sylwetki/przeglad.py`), wywoływane w
`wyciecia.dopracuj` po regule 074. Guardy: id/box segmentów i dawców, skala 3, SHA256 źródła ROI
i maski, liczba tekseli, dozwoleni właściciele. W masce najbliższy segment drzewa, segmenty poza
maską → podłoże, przycięta alfa sąsiadów, wspólna stopa i zamknięta kępa wiatru
(`kepy.grupuj(..., zamkniete=...)`; 407 kęp). Testy `test_sylwetki.py` (6),
fixture `Fixtures/sylwetki086_050.npz`.

**Las 6 wzorców** — `swierk_086/050/052` (z zatwierdzonych masek, `sylwetki.biblioteka`) obok
`swierk_01/04/07`, wagi 3/3/2/2/2/2; pozycje i skale 447 drzew bez zmian, biblioteka 114 assetów.

Testy offline: `python -m unittest discover -s Tools/Mapa -p "test_*.py"` (41) +
`python Docs/Evidence/Mapa/qa/ai/test_maska.py` (7) = 48/48 PASS; `zaslony_tras.py` Halina 4 /
Basia 5 / Zdzisław 0; QA wycięć `qa/wyciecia-po-v8`: 756 obiektów, 8 flag, 0 niezgodności atlasu.

Walidacja Unity V8 (finalna, 18.10.2026): EditMode 19/19, PlayMode 1/1 (198 kontroli PASS, 0 FAIL),
`Wszystko` 27 PNG i `DiagnostykaKep` bez MissingReference/NullReference/error CS. Rendery dotyku
(`Docs/Evidence/Mapa/qa/sylwetki/unity-v8/`, `qa/podloze-odsloniecie/unity-v8/`): 0 obcego ruchu
w 086/050/052, czubek i pień 050/052 jadą z koroną; pas 074 ciemniejszy (ΔL 38,5 → 15,1 w pozie
lewo), ale wciąż widoczny przy płocie; krótkie nieruchome kreski obrysu zostały (mniej niż w V5).
To nie jest odbiór grafiki. Pełne wyniki: `Docs/Handoff/MAPA_NASTEPCA_2026-10-18_v8.md`.

## T14 (18.10.2026): stragan na mapie

`unity.py` podpina do `MapaGra` zestaw UI (`wyglad`, z `ui.py`) oraz `otwieraStragan` Basi
(`NPC['basia']['stragan']`). Panel buduje `Assets/Scripts/Mapa/MapaStragan.cs`; ekonomia i zapis:
`GardenStall` + `NativeGarden.SellAtStall` / `BuySeedsForSpecies`. Dowody: `Docs/Evidence/T14/`.

## Wygląd UI wg R04/R07 (18.10.2026, wieczór)

Właściciel odrzucił stragan v1 (scena z oryginałów A03 rysowana w kodzie, cienie). Kierunek: stragan jak
R04 panel 4 (Pan Jan w okienku), zakładki „Kup” (nasiona z katalogu gry) i „Sprzedaj” (plony dla Basi),
wszystkie ikony i tła z wzorców, bez cieni. `ui.py` wycina:

| Element | Źródło | Uwagi |
|---|---|---|
| `stragan` | R04 p4 | bez koralowego X wzorca |
| `karta`, `karta_wybrana`, `kafel`, `kafel_wybrany` | R04 p4 (karta „150”) | wnętrze i pasek z koloru pasów przy obrysie; kafel = karta bez paska; wybrane = obwódka `#eca63e` |
| `arkusz` | R04 p4 | 9-slice z kolorów zmierzonych na arkuszu wzorca |
| `zamknij` | R04 p4 | koralowe X |
| `kapsula_gwiazda/moneta/kropla/okragla` | R04 p4 (pasek) | bez cyfr i zegara; maska odcina cień pod obręczą |
| `ikona_sklep/plecak/urzadz/sasiedzi/album` | R04 p4 (dok) | |
| `ikona_kronika` | Inbox (T06) notatnik | R04 nie ma tej ikony |
| `ikona_konewka`, `ikona_lopatka`, `ikona_nasiona`, `ikona_worek` | R04 p3 (pasek narzędzi) | wnętrze ciemnego obrysu; prześwity z `DZIURY` |
| `ikona_ogrod` | R07 p2 (dymek „Mój Ogród”) | dok: Ogród |
| `przycisk_zielony` (+ `_wcisniety`) | R07 p1 „Odbierz wszystko” | napis wymazany (tło wiersza między literami), bez cienia |
| `przycisk_niebieski`, `przycisk_zloty`, `przycisk_nieaktywny` | ten sam przycisk | odcień obręczy kropli / monety R04, wyblakły |
| `zakladka_aktywna`, `zakladka`, `linia` | R07 p4 „Rośliny”/„Zwierzęta” | aktywna otwarta od dołu przerywa linię |

Jeden atlas zamiast 25 tekstur: obrazy HUD batchują się razem (budżet draw calls scenariusza PlayMode).
`MapaSkalaObramowania`: pigułki skalują obramowanie do wysokości (z limitem 180 px), kafle i arkusze mają
stałe narożniki wzorca (zmniejszane tylko, gdy się nie mieszczą). Dowody: `Docs/Evidence/UI-R04/`.
