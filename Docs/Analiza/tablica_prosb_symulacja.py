# -*- coding: utf-8 -*-
"""Tablica 3 próśb (23.10.2026): sama Halina (dziś) vs Halina + Basia + Zdzisław od rozdziału 3 — symulacja przed/po.

Model i reguły: rytm_dnia_symulacja.py (świeży plon, dojrzała roślina bez kary, prezent dnia — stan gry po PR #18).
Gracz „z prośbami”: przy każdej wizycie oddaje kwiaty na otwarte prośby (zanim sprzeda resztę), a na puste rabaty
sadzi kwiat, którego brakuje do prośby (Halina, potem Basia, potem Zdzisław), inaczej swój zwykły wybór.
Wymiana prośby, której gatunku nie uprawia, najwyżej raz na 30 min każda. Wariant „bez gonienia”: gracz oddaje tylko
to, co i tak zebrał, i sadzi jak zwykle. Królik w deszczu (zadanie rozdz. 3) raz na 2 h w obu wariantach. Reguły jak GardenNeighborOrders.NewOther:
  Basia    : 4–6 sztuk dowolnego znanego kwiatu, nagroda floor(cena·n·1,8 + 0,5) + 2 (sprawdzane też 1,4);
  Zdzisław : 1–2 sztuki jednego z 3 najdłużej rosnących znanych kwiatów, nagroda floor(cena·n·2,5 + 0,5) + 5 (i 2,0);
  każda prośba +15 Mądrości i +1 do zadań „order” Kroniki.

Uruchom: python -X utf8 Docs/Analiza/tablica_prosb_symulacja.py   (pisze tablica_prosb_symulacja.json obok)
"""
import json
import math
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parents[0] / 'Evidence' / 'Zestaw-2026-10-19' / 'audyt-logiki'))
sys.path.insert(0, str(HERE))
import symulacja as S  # noqa: E402
from silnik import RULES, Rng, hash_string, SOURCE_FLOWER_ORDER, needs_water  # noqa: E402
from krzywa_cen_symulacja import Wizyty  # noqa: E402
from rytm_dnia_symulacja import rytm, przebieg  # noqa: E402

KOLEJNOSC = ['halina', 'basia', 'zdzislaw']
ROZDZIAL_TABLICY = 3
WYMIANA_S = 1800
MNOZNIK = {'basia': (1.4, 2), 'zdzislaw': (2.0, 5)}


def prosby(klasa):
    Baza = rytm(klasa)

    class Prosby(Baza):
        def tablica(self, wlaczona, goni=True):
            self.tablica_on = wlaczona
            self.goni = goni
            self.inne = {}
            self.inne_seq = 0
            self.wymiana = {'halina': 0, 'basia': 0, 'zdzislaw': 0}
            self.zrobione = {'halina': 0, 'basia': 0, 'zdzislaw': 0}
            self.zarobek_prosby = 0
            return self

        def kwiaty(self):
            return [f for f in SOURCE_FLOWER_ORDER if self.can_grow(f)]

        def nowa_inna(self, kto):
            pula = self.kwiaty()
            if not pula:
                return None
            if kto == 'zdzislaw':
                pula = sorted(pula, key=lambda f: -RULES[f]['growMinutes'])[:3]
            self.inne_seq += 1
            rng = Rng(hash_string(f"{S.SEED}:order:{kto}:{self.inne_seq}"))
            item = pula[min(len(pula) - 1, int(rng.next() * len(pula)))]
            n = rng.int(4, 6) if kto == 'basia' else rng.int(1, 2)
            cena = max(1, RULES[item]['productPrice'])
            m, plus = MNOZNIK[kto]
            nagroda = int(math.floor(cena * n * m + .5)) + plus
            self.inne[kto] = dict(item=item, count=n, reward=nagroda)

        def otwarte(self):
            wynik = [('halina', self.order)] if self.order else []
            if self.tablica_on and self.chapter >= ROZDZIAL_TABLICY:
                for kto in ('basia', 'zdzislaw'):
                    if kto not in self.inne:
                        self.nowa_inna(kto)
                    if self.inne.get(kto):
                        wynik.append((kto, self.inne[kto]))
            return wynik

        def oddaj(self):
            for kto, p in self.otwarte():
                if self.inventory(p['item']) < p['count']:
                    # gatunek, którego nie uprawia i nie ma zapasu: bezpłatna wymiana co 30 min
                    if self.t >= self.wymiana[kto] and not any(b['species'] == p['item'] and b['planted'] for b in self.beds):
                        self.wymiana[kto] = self.t + WYMIANA_S
                        if kto == 'halina':
                            self.new_order()
                        else:
                            self.nowa_inna(kto)
                    continue
                left = p['count']
                for q in ['weak', 'plain', 'fine', 'grand']:
                    k = (p['item'], q)
                    take = min(left, self.lots.get(k, 0))
                    self.lots[k] = self.lots.get(k, 0) - take
                    left -= take
                self.coins += p['reward']
                self.zarobek_prosby += p['reward']
                self.zrobione[kto] += 1
                self.add_care(15)
                self.record('order')
                if kto == 'halina':
                    self.orders_done += 1
                    self.new_order()
                else:
                    self.nowa_inna(kto)

        def potrzebne(self):
            for kto, p in self.otwarte():
                rosnie = sum(1 for b in self.beds if b['planted'] and b['species'] == p['item'])
                if self.inventory(p['item']) + rosnie * 2 < p['count'] and self.can_grow(p['item']):
                    return p['item']
            return None

        def sell_all(self):
            zostaw = {p['item'] for _, p in self.otwarte()}
            served = False
            for (sp, q), c in list(self.lots.items()):
                if c <= 0 or sp in zostaw:
                    continue
                total = S.unit_price(RULES[sp]['productPrice'], q) * c
                self.coins += total
                self.lots[(sp, q)] = 0
                self.sold += total
                served = True
                self.record('sell', total)
            if served:
                self.served += 1
                self.record('serve', 1)

        def krolik(self):
            # symulacja.py nie przełącza deszczu i stała na „Wypatrz królika” (rozdz. 3), a tablica otwiera się po nim.
            # Gracz włącza deszcz, gdy zadanie Kroniki tego chce: królik raz na 2 h, +12 monet (oba warianty jednakowo).
            if self.chapter >= len(S.STORY) or self.t < getattr(self, 'krolik_t', -1e9) + 7200:
                return
            if any(t['kind'] == 'observe' for t in S.STORY[self.chapter]['tasks']):
                self.krolik_t = self.t
                self.coins += 12
                self.record('observe')

        def act(self):
            self.prezent()
            self.krolik()
            for b in self.beds:
                if b['planted'] and b['growth'] >= 1:
                    self.harvest(b)
            self.oddaj()
            self.sell_all()
            if self.can_claim():
                self.claim()
            while self.buy_pair():
                pass
            for b in self.beds:
                if not b['planted']:
                    chce = self.potrzebne() if self.goni else None
                    if chce:
                        b['species'] = chce
                    else:
                        best = self.best_species() if hasattr(self, 'okno') else None
                        if best:
                            b['species'] = best
                    self.plant(b)
            for b in self.beds:
                if b['planted'] and b['growth'] < 1 and needs_water(b['moisture'], RULES[b['species']]):
                    self.water(b)
    return Prosby


WARIANTY = [
    ('tylko Halina', False, True, {}),
    ('tablica 1,4/2,0', True, True, {'basia': (1.4, 2), 'zdzislaw': (2.0, 5)}),
    ('tablica 1,8/2,5', True, True, {'basia': (1.8, 2), 'zdzislaw': (2.5, 5)}),
    ('Halina, bez gonienia', False, False, {}),
    ('tablica 1,8/2,5, bez gonienia', True, False, {'basia': (1.8, 2), 'zdzislaw': (2.5, 5)}),
]


def scenariusze():
    G, W = prosby(S.Gra), prosby(Wizyty)
    return [
        ('samouczek, reakcja 60 s, 4 h', lambda: G('samouczek', 60), 240),
        ('wizyty co 1 h, 24 h', lambda: W(1), 24 * 60),
        ('wizyty co 3 h, 72 h', lambda: W(3), 72 * 60),
        ('wizyty co 8 h, 7 dni', lambda: W(8), 7 * 24 * 60),
    ]


def main():
    wynik = {}
    for nazwa, gra, minuty in scenariusze():
        wynik[nazwa] = {}
        print(nazwa)
        baza = None
        for wariant, wlaczona, goni, mn in WARIANTY:
            MNOZNIK.update(mn)
            g = gra().ustaw('świeży≥60 + prezent').tablica(wlaczona, goni)
            r = przebieg(g, minuty)
            r.update(prosby=dict(g.zrobione), z_prosb=g.zarobek_prosby, rozdzial_nr=g.chapter + 1)
            wynik[nazwa][wariant] = r
            if wariant.startswith('Halina, bez'):
                baza = r
            baza = baza or r
            zmiana = (r['monety'] - baza['monety']) / max(1, baza['monety']) * 100
            print(f"  {wariant:<30} monety {r['monety']:>6} ({zmiana:+5.1f}%) | z próśb {r['z_prosb']:>5} | prośby H/B/Z "
                  f"{r['prosby']['halina']}/{r['prosby']['basia']}/{r['prosby']['zdzislaw']} | stopień {r['stopien']:>2} | "
                  f"rozdział {r['rozdzial_nr']:>2} {r['rozdzial']}")
    (HERE / 'tablica_prosb_symulacja.json').write_text(json.dumps(wynik, ensure_ascii=False, indent=1), encoding='utf-8')


if __name__ == '__main__':
    main()
