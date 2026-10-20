# -*- coding: utf-8 -*-
"""Krzywa cen (krzywa_cen.csv) w symulacji ekonomii z audytu 19.10 — przed/po, 21.10.2026.

Model gracza i reguły: Docs/Evidence/Zestaw-2026-10-19/audyt-logiki/symulacja.py (port 1:1 C#, seed 31051987).
Dochodzi gracz „z wizytami”: zagląda co N godzin, zbiera, sprzedaje, odbiera Kronikę, kupuje rabaty, a na pustych
rabatach sadzi gatunek dający najwięcej monet do następnej wizyty (bez przesadzania w międzyczasie), podlewa raz.
Ceny „po” podmieniają tylko productPrice w RULES na cena_propozycja; nasiona, plony, jakość i reszta bez zmian.

Uruchom: python Docs/Analiza/krzywa_cen_symulacja.py   (pisze krzywa_cen_symulacja.json obok)
"""
import csv
import json
import os
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parents[0] / 'Evidence' / 'Zestaw-2026-10-19' / 'audyt-logiki'))
import symulacja as S  # noqa: E402
from silnik import RULES  # noqa: E402

PROPOZYCJA = {r['id']: int(r['cena_propozycja']) for r in csv.DictReader((HERE / 'krzywa_cen.csv').open(encoding='utf-8'))}
DZIS = {k: r['productPrice'] for k, r in RULES.items()}


def ceny(nowe):
    for k, r in RULES.items():
        r['productPrice'] = nowe.get(k, DZIS[k])


class Wizyty(S.Gra):
    """Gracz z przerwami: przy każdej wizycie wybiera gatunek o największym zysku do następnej wizyty."""

    def __init__(self, co_godzin):
        super().__init__('wizyty', reakcja=int(co_godzin * 3600))
        self.okno = co_godzin * 60

    def best_species(self):
        best, val = None, -1e9
        for sp in self.unlocked:
            if sp not in RULES or not self.can_grow(sp):
                continue
            r = RULES[sp]
            if r['seedPrice'] > self.coins and self.seeds.get(sp, 0) == 0:
                continue
            if r['growMinutes'] > self.okno:   # nie dojrzeje do następnej wizyty
                continue
            zysk = (r['yieldMin'] + r['yieldMax']) / 2 * r['productPrice'] * 1.31 - (0 if r['family'] == 'perennial' else r['seedPrice'])
            if zysk > val:
                best, val = sp, zysk
        return best

    def act(self):
        for b in self.beds:
            if b['planted'] and b['growth'] >= 1:
                self.harvest(b)
        self.sell_all()
        if self.can_claim():
            self.claim()
        while self.buy_pair():
            pass
        for b in self.beds:
            if not b['planted']:
                best = self.best_species()
                if best:
                    b['species'] = best
                self.plant(b)
        for b in self.beds:
            if b['planted'] and b['growth'] < 1:
                self.water(b)


def przebieg(gra, minuty):
    nastepny = 0
    while gra.t <= minuty * 60:
        if gra.t >= nastepny:
            gra.act()
            nastepny = gra.t + gra.reakcja
        gra.step()
    s = gra.snapshot()
    sadzone = {}
    for t, e in gra.events:
        pass
    return dict(monety=s['monety'], stopien=s['stopien'], zbiory=s['zbiory'], rabaty=s['rabaty'], gatunki=s['gatunki'],
                rozdzial=s['rozdzial'], sprzedane=gra.sold, gatunki_na_rabatach=sorted({b['species'] for b in gra.beds}))


def scenariusze():
    return [
        ('samouczek, reakcja 20 s, 4 h', lambda: S.Gra('samouczek', 20), 240),
        ('sprytny, reakcja 20 s, 4 h', lambda: S.Gra('sprytny', 20), 240),
        ('sprytny+halina, reakcja 120 s, 4 h', lambda: S.Gra('sprytny+halina', 120), 240),
        ('wizyty co 1 h, 24 h', lambda: Wizyty(1), 24 * 60),
        ('wizyty co 3 h, 48 h', lambda: Wizyty(3), 48 * 60),
        ('wizyty co 8 h (noc), 72 h', lambda: Wizyty(8), 72 * 60),
    ]


def main():
    wynik = {}
    for nazwa, gra, minuty in scenariusze():
        ceny(DZIS)
        przed = przebieg(gra(), minuty)
        ceny(PROPOZYCJA)
        po = przebieg(gra(), minuty)
        ceny(DZIS)
        wynik[nazwa] = dict(przed=przed, po=po)
        print(f"{nazwa:<36} monety {przed['monety']:>6} -> {po['monety']:>6} | stopień {przed['stopien']:>2} -> {po['stopien']:>2} | "
              f"zbiory {przed['zbiory']:>4} -> {po['zbiory']:>4} | rabaty {przed['rabaty']:>2} -> {po['rabaty']:>2} | "
              f"rozdział: {przed['rozdzial']} -> {po['rozdzial']}")
        print(f"{'':<36} gatunki na rabatach: {', '.join(przed['gatunki_na_rabatach'])}  ->  {', '.join(po['gatunki_na_rabatach'])}")
    (HERE / 'krzywa_cen_symulacja.json').write_text(json.dumps(wynik, ensure_ascii=False, indent=1), encoding='utf-8')


if __name__ == '__main__':
    main()
