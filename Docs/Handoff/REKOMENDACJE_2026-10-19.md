# Mój Ogródek — co zrobione 19.10.2026 i co dalej (rekomendacje)

Gałąź `claude/project-thread-27v3cy` (PR #1 do `main`, CI zielone na runnerze `bok016-ogrodek`).
Pełny raport techniczny: [`RAPORT_GRAFIKA_2026-10-19.md`](RAPORT_GRAFIKA_2026-10-19.md).

## Jak zacząć na innym komputerze

1. `git clone https://github.com/kacperkretowicz-wq/moj-ogrodek-nowy.git` i `git checkout claude/project-thread-27v3cy`
   (grafiki w LFS: `git lfs install` przed klonem, ok. 2 GB).
2. Unity 6000.6.5f1, otwórz folder projektu (pierwszy import ok. 30 min), scena `Assets/Scenes/Mapa/MapaOgrodu.unity`.
3. Pipeline mapy (tylko przy zmianach grafiki): Python 3.12 + `pip install -r Tools/Mapa/requirements.txt`,
   potem `python Tools/Mapa/wszystko.py`. Szczegóły: `INSTRUKCJA_DLA_NASTEPNEGO_AGENTA.md` (sekcja 2a).

## Co zrobione (skrót)

- Mapa: pas khaki przy drzewie 074 i „duchy” konturu przy 086/050/052 mocno zmniejszone (podłoże domalowane, kontur
  jedzie z drzewem); obraz w spoczynku bez zmian.
- HUD: pasek w kolejności R04, koło zębate z okienkiem Dźwięk/Wibracje, dok 5 wejść (Ogród, Sklep = stragan,
  Spiżarnia = Koszyk, Urządź = okienko „wkrótce” → rozbudowa, Okolica), skrót Kroniki, paczki nasion bez ramki,
  Koszyk bez nachodzących etykiet, strefy dotyku ≥ 48 dp na każdym ekranie, płynne liczniki, sprężyste przyciski.
- CI: runner przepięty na to repo, Unity bez `-nographics`, poprawione 2 stare testy, relay Asystenta AI wyłączony
  w batchmode — pełny EditMode zielony.

Zrzuty przed/po: `Docs/Evidence/Banery-2026-10-19/przed-po/` (ekran główny, Koszyk, stragan, Ustawienia, nowe
wejścia doku, mały telefon, drzewa 074/086 w ruchu).

## Propozycje banerów (do wyboru właściciela)

Makiety na prawdziwych kadrach gry: `Docs/Evidence/Banery-2026-10-19/makiety/` (skrypt `banery.py` je odtwarza).

| Plik | Co pokazuje |
|---|---|
| `E-teraz-vs-propozycja.png` | cały ekran: teraz vs nowy pasek zadania, dymek komunikatu i karta rabatki |
| `A-pasek-zadania.png` | A1 karta zadania (rozeta w kolorze rodzaju, rozdział, pasek postępu, nagroda), A2 wstęga z kropkami, A3 kolorowa pigułka |
| `B-karta-rabatki.png` | B1 karta z miniaturą rośliny i „chipami” stanu, B2 wersja kompaktowa |
| `C-naglowki-okien.png` | nagłówki okien jako wstęga z liśćmi (jak R01), kolor wg okna |
| `D-dymek-komunikatu.png` | komunikat w dymku z portretem mówiącej postaci |

Zasada: kolor wg rodzaju sprawy — sadzenie zielony, podlewanie niebieski, zbiór/sprzedaż złoty, Kronika fiolet,
Koszyk brzoskwinia; grafiki z repo (rozety, wstęgi, dymek z `Assets/ImportedEmber/Inbox/UI`), bez cieni, kontur #5c3d2e.
Czcionka: Baloo 2 do tytułów i liczb; do drobnego tekstu warto dodać drugą (plan: Atkinson Hyperlegible — brak w repo).

## Rekomendacje — kolejność

1. **Wybrać warianty banerów** (np. A1 + B1 + C + D) i wdrożyć: elementy do atlasu UI (`Tools/Mapa/ui.py`),
   układ w `MapaWyglad` (scena T02 bez zmian), kolor zadania z typu celu Kroniki; kontrole w scenariuszu PlayMode
   i `compare-*.png`. Ok. 1 dzień.
2. **Scalić PR #1 do `main`** po przejrzeniu zrzutów (CI zielone).
3. **Telefon (T17):** build Android i sprawdzenie na HUAWEI P30 Pro — FPS, ostrość (ASTC), czytelność, dotyk,
   haptyka, dźwięk. Nic z dzisiejszych zmian nie było sprawdzane na urządzeniu.
4. **Urządź (T26):** prawdziwy tryb dekoracji (szuflada nad dokiem, podgląd, kolizje, zatwierdź/cofnij) zamiast okienka.
5. **Mapa — dokończenie konturów:** cienka kreska przy 051/053 (pozycja „prawo”) leży w pikselach sąsiedniego krzaka;
   przenieść ciemny AA do drzewa i domalować sąsiada tam, gdzie drzewo go przykrywa w spoczynku.
6. **Druga czcionka** do tekstu (Atkinson Hyperlegible lub Nunito) — czytelność drobnych napisów na małych ekranach.
7. **Dług techniczny:** baseline `DepthRule` obejmuje teraz mapę (świadoma akceptacja) — docelowo porządek rysowania
   przez `DepthRule.Order`; pakiet `com.unity.ai.assistant` jest w wersji „pre” — rozważyć usunięcie z gry, jeśli
   nie jest potrzebny w projekcie.
8. **Treść gry:** decyzje z raportu 18.10 nadal otwarte — Kronika od rozdziału 3, płatne miejsca bez funkcji
   (m05, m08, m09, m12, szklarnia-3), potem T15 (bezpieczeństwo zapisu).

Podpisano: Claude (agent AI), 19.10.2026, na zlecenie właściciela gry.
