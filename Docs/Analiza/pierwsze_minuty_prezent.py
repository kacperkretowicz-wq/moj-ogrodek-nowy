# -*- coding: utf-8 -*-
"""Pierwsze minuty: jeden czy dwa prezenty samouczka (stokrotka 25 s przed pierwszym zbiorem), 23.10.2026.

Bot pierwszych minut w Unity (MapaPierwszeMinuty, 300 s): po pierwszej sprzedaży i zakupie Rabat 7–8 75% czasu bez nic
do zrobienia, bo rozdział 1 Kroniki chce 2 zbiorów, a drugi plon jest najwcześniej po 12 min (rzodkiewka). Na starcie
mapy są dwie stokrotki (rabaty 1 i 5); propozycja: obie prezentowe, póki nie było zbioru.
Porównanie na porcie silnika (symulacja.py, seed 31051987, gracz co 20 s; 'samouczek' i 'sprytny'):

    PYTHONUTF8=1 python Docs/Analiza/pierwsze_minuty_prezent.py
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Evidence', 'Zestaw-2026-10-19', 'audyt-logiki'))
import symulacja as S


class Gra(S.Gra):
    def __init__(s, strategia, reakcja=20, prezenty=1):
        super().__init__(strategia, reakcja)
        s.prezenty, s.uzyte = prezenty, 0

    def plant(s, b):
        # S.Gra.plant daje prezent, gdy not tutorial_gift (i nie było zbioru): tu „jeszcze są prezenty”, jak C#
        # NativeGarden.NextPlantIsGift. Przy prezenty=1 dokładnie jak symulacja.py.
        s.tutorial_gift = s.uzyte >= s.prezenty
        ok = super().plant(b)
        if ok and b.get('gift'): s.uzyte += 1
        s.tutorial_gift = s.uzyte > 0
        return ok


def run(strategia, prezenty, minuty, reakcja=20):
    g = Gra(strategia, reakcja, prezenty)
    punkty = (1, 2, 3, 5, 10, 15, 30, 60, 120, 240)
    out, next_act, total = [], 0, minuty * 60
    while g.t <= total:
        if g.t >= next_act: g.act(); next_act = g.t + reakcja
        if any(abs(g.t - p * 60) < 2.5 for p in punkty if p <= minuty) and (not out or out[-1]['min'] != round(g.t / 60)): out.append(g.snapshot())
        g.step()
    return g, out


if __name__ == '__main__':
    for strat in ('samouczek', 'sprytny'):
        for prezenty in (1, 2):
            g, snaps = run(strat, prezenty, 240)
            print('=' * 110); print(f'{strat}, prezenty samouczka: {prezenty}')
            for s in snaps:
                print(f"{s['min']:>4} min | monety {s['monety']:>5} | pkt {s['pkt']:>5} st. {s['stopien']:>2} | zbiory {s['zbiory']:>4} | rabaty {s['rabaty']:>2} | {s['rozdzial']}: {s['zadania']}")
            print('  Kronika i rabaty:')
            for t, e in g.events:
                if 'Kronika' in e or 'kupiono' in e or 'awans' in e: print(f'    {t / 60:>6.1f} min  {e}')
