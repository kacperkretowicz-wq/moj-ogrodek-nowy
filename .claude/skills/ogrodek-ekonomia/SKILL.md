---
name: ogrodek-ekonomia
description: Prowadzi każdą zmianę ekonomii i postępu gry „Mój Ogródek” (ceny nasion i plonów, plony, czasy wzrostu, nagrody Haliny i Kroniki, ceny rabat, stopnie Mądrości, odblokowania) z symulacją przed i po oraz listą testów zgodności ze źródłem JS do aktualizacji. Użyj przed zmianą GardenRulesSource.json, GardenSpeciesCatalog.asset, GardenStorySource.json, nagród lub cen w kodzie i przy pytaniach „czy to się opłaca”, „jak szybko gracz dochodzi do X”.
---

# Ekonomia i postęp — zmiana zawsze z symulacją

Zasada z przekazania 19.10: **każda zmiana ekonomii ma przebieg symulacji przed i po**, z wynikiem zapisanym w repo.

## Gdzie są liczby

| Co | Plik (źródło) | W grze |
|---|---|---|
| Reguły gatunków: `seedPrice`, `productPrice`, plony, `growMinutes`, wilgotność | `Assets/Data/GardenRulesSource.json` | `Assets/Data/GardenSpeciesCatalog.asset` (pole `rule` każdego wpisu). Zmieniaj oba. Menu Edytora „Mój Ogródek/Odśwież źródłowe reguły pielęgnacji” (`GardenCatalogCareMigration`) przepisuje JSON do katalogu |
| Kronika: rozdziały, zadania, nagrody | `Assets/Data/GardenStorySource.json` | `GardenStoryBook.asset`; liczone rodzaje: `GardenStory.RecordedKinds/StateKinds` |
| Prośby Haliny: nagroda `floor(cena×n×1,6+0,5)+2`, wymiana co 30 min | `GardenNeighborOrders.cs` | — |
| Stopnie, premia L×5, prezenty, odblokowania | `GardenProgressionRules.cs`, `GardenProgressionSourceData.cs` | — |
| Pary rabat (cena, stopień) | `GardenExpansion.cs`, `Tools/Mapa/obiekty.json` + 2 skalary w `MapaOgrodu.unity` | — |
| Jakość i cena jednostkowa | `GardenCultivationRules.ItemUnitPrice` | — |

Spójność katalogu z JSON: `python Docs/Evidence/Zestaw-2026-10-19/audyt-logiki/katalog.py` (musi wypisać `diffs 0`).

## Symulacje (port 1:1 z C#, seed 31051987)

Katalog `Docs/Evidence/Zestaw-2026-10-19/audyt-logiki/`:
- `symulacja.py`: pierwsze 4 h, strategie `samouczek`, `sprytny`, `sprytny+halina`. Model nie przełącza deszczu,
  więc zatrzymuje się na zadaniu „Wypatrz królika” (rozdz. 3). To ograniczenie modelu, nie gry;
  Kronikę liczy `kronika.py`.
- `kamienie.py`: czas do 12/14/16 rabat i monety po 8 h. `kronika.py`: czas rozdziałów. `rentownosc.py`: monety/h
  w oknach. `cykl.py`: pojedynczy cykl.
- `Docs/Analiza/krzywa_cen.py`: zysk z cyklu wg czasu wzrostu (propozycja `P(T)=1,2·T^0,62`), wynik w `krzywa_cen.csv`.
- `Docs/Analiza/krzywa_cen_symulacja.py`: ceny dziś i po zmianie, łącznie z graczem „z wizytami” co 1/3/8 h.
  Ten wzór kopiuj dla innych zmian cen: podmień wartości w `RULES` i porównaj scenariusze.

Uruchamiaj `PYTHONUTF8=1 python <skrypt>`. Wynik „przed → po” wpisz do raportu (`Docs/Evidence/...` albo
`Docs/Analiza/...`) i do `Docs/STAN_PROJEKTU.md`.

## Testy, które pilnują dzisiejszych liczb (zaktualizuj świadomie, nie wyciszaj)

Wiele kontroli `*Evidence` potwierdza zgodność portu ze źródłem JS. Po zmianie cen przestaną się zgadzać.
Zmień je na nowe wartości z komentarzem, skąd pochodzą:
- `GardenConceptEvidence.cs`: trzecia prośba „rose ×2” (`floor(cena×2×1,6+0,5)+2`; od 21.10 = 82, w JS 53);
- `GardenProgressionRuntimeEvidence.cs`: realizacja ręcznie ustawionej prośby za 53 (nie zależy od cen);
- `GardenQualityEvidence.cs`: cena róży w katalogu (od 21.10 = 25, w JS 16), tolerancja 14, rzadkość `rare`;
- `GardenWorkshopEvidence.cs`: wartość bukietu z dwóch róż (od 21.10 = 82, w JS 53); ceny kwiatów bukietów są w `GardenBouquetFlowerCatalog` i muszą być równe `productPrice`;
- `MapaScenariusz.cs`: salda po sprzedaży i zakupach (np. „saldo 45/45”), cena paczki w dymku („Posadź · 18”);
- chroniona scena T02 korzysta z tego samego katalogu. Jej SHA256 się nie zmienia, ale zmienia się rozgrywka.

Potem pełny EditMode i PlayMode (skill `ogrodek-unity-batch`).

## Historia decyzji

- **21.10.2026: krzywa cen długich upraw wdrożona** (zgoda właściciela). `Docs/Analiza/krzywa_cen_wdroz.py` wpisuje
  `cena_propozycja` z `krzywa_cen.csv` do JSON i katalogu (idempotentnie). Kwiaty bukietów
  (`GardenBouquetFlowerCatalog`) mają te same ceny. Kontrole: prośba Haliny „róża ×2” = 82, bukiet z dwóch róż = 82,
  cena róży = 25 (było 53/53/16 ze źródła JS). Symulacja przed wdrożeniem: aktywny gracz ten sam stopień i tyle samo
  rabat, monety +1…+36%; wizyty co 3 h +30%, co 8 h +72%. Kronika (`kronika.py`) bez zmiany tempa: ok. 40 h na 14 rozdziałów.
  Cofnięcie: przywrócić `productPrice` z `cena_dzis` w `krzywa_cen.csv` (oba pliki danych) i ceny kwiatów.
