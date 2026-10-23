# Tablica 3 próśb mieszkańców (23.10.2026)

Ostatnia część „rytmu dnia” (`ANALIZA_GATUNKU_2026-10-20.md`, rozdz. 3 p.2 i rozdz. 7 P1; wzór: ciężarówka Hay Day).
Gałąź `claude/pierwsze-5-minut`, PR #18.

## Co się zmienia w grze

- Od rozdziału 3 Kroniki („Ogród pełen gości”, w którym gracz poznaje prośbę Haliny) w „Okolicy” są trzy zakładki:
  **Halina · Basia · Zdzisław**. Ta sama karta pokazuje prośbę wybranej osoby, z tymi samymi przyciskami „Przekaż
  kwiaty” i „Wymień bezpłatnie”. Zakładka osoby, której można już oddać kwiaty, jest zielona.
- **Halina** bez zmian: 2–3 kwiaty, cena × 1,6 + 2, prezenty co 3 prośby, ta sama kolejność losowania co dotąd.
- **Basia**: większe zamówienie na stragan i bukiety, 4–6 kwiatów, cena × 1,8 + 2.
- **Pan Zdzisław**: 1–2 kwiaty jednej z trzech najdłużej rosnących znanych upraw („dla motyli”), cena × 2,5 + 5.
  Dotyk Zdzisława na mapie otwiera jego prośbę (wcześniej tylko powitanie).
- Każda prośba: +15 Mądrości, +1 do zadań „Spełnij prośby” Kroniki (rozdz. 4: 2, rozdz. 10: 6, rozdz. 12: 12),
  osobna bezpłatna wymiana co 30 min, bez terminu wykonania.
- Portret Haliny jest mniejszy, żeby zmieścić zakładki; Basia i Zdzisław nie mają jeszcze portretów (list na całą
  szerokość).

Zapis: `GardenNeighborOrderState.others` (prośby Basi i Zdzisława), `othersSeq`, `othersDone`, w prośbie `resident`
i `nextSwapAtMs` — addytywnie, `schema` 5. Prośba Haliny zostaje w `current`. Naprawa zegara przesuwa terminy
wymiany, `Validate` je sprawdza.

## Symulacja

`Docs/Analiza/tablica_prosb_symulacja.py` (stan gry z PR #18: świeży plon, prezent dnia; królik raz na 2 h, bo model
nie włącza deszczu i stał na rozdziale 3). Monety na końcu, zmiana wobec samej Haliny przy tej samej strategii:

| gracz | goni prośby, × 1,4 / 2,0 | goni prośby, × 1,8 / 2,5 | oddaje, co ma, × 1,8 / 2,5 |
|---|---|---|---|
| samouczek, 4 h | −8,2% | −6,7% | **+4,0%** |
| wizyty co 1 h, 24 h | +0,1% | +0,2% | 0% |
| wizyty co 3 h, 72 h | −5,4% | −3,6% | 0% |
| wizyty co 8 h, 7 dni | −15,3% | −14,9% | +0,1% |

- Tablica nie jest maszynką do monet: gracz, który oddaje to, co i tak zebrał, jest na zero albo lekko na plusie.
  Kto specjalnie sadzi pod prośby, traci, bo zajmuje rabaty słabszymi gatunkami — to jego wybór, a nagroda jest
  wyraźna. Wartość tablicy to wybór celów i szybsze zadania „Spełnij prośby” w Kronice.
- Mnożniki 1,8 / 2,5 zamiast 1,4 / 2,0: prośba zabiera najtańsze partie, a stragan płaci za wyborny plon 1,7 × ceny,
  więc przy 1,4 oddanie kwiatów bywało gorsze od sprzedaży.
- Model staje na rozdziale 4 (bukiet i prezent nie są w nim liczone), więc tempa Kroniki dalej nie mierzy.

## Kontrole

- EditMode `RytmDniaTests` (+3): stary zapis bez `others` = pusta tablica, naprawa zegara przesuwa termin wymiany
  Basi, ujemny termin = uszkodzony zapis.
- PlayMode `MapaScenariusz.SprawdzTabliceProsb`: przed rozdziałem 3 tylko Halina; od rozdziału 3 Basia i Zdzisław
  według reguł; Halina i jej kolejność bez zmian; wymiana Basi raz na 30 min osobno; oddanie płaci raz; zapis
  przetrwa odczyt; zakładki przełączają kartę (kadr `Docs/Evidence/RytmDnia-2026-10-23/tablica-prosb.jpg`).
