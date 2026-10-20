# -*- coding: utf-8 -*-
"""Czas do kamieni milowych dla kilku strategii gracza (symulacja.py). Wynik: kamienie.json + tabela."""
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from symulacja import Gra, STORY
from silnik import LEVELS

def milestones(strat, reakcja, godziny):
    g = Gra(strat, reakcja); nxt = 0; ms = {}
    def mark(k):
        if k not in ms: ms[k] = round(g.t / 60, 1)
    while g.t <= godziny * 3600:
        if g.t >= nxt: g.act(); nxt = g.t + reakcja
        lvl = g.level()
        for L in (2, 3, 4, 5, 6, 8, 9, 10, 12, 13, 15):
            if lvl >= L: mark(f'stopień {L}')
        for i, cid in enumerate(g.claimed): mark(f'rozdział {i+1} odebrany')
        if g.coins >= 420: mark('420 monet (tunel foliowy)')
        if g.coins >= 900: mark('900 monet (Łąka sąsiadki)')
        if len(g.beds) >= 8: mark('8 rabat')
        if len(g.beds) >= 10: mark('10 rabat')
        if len(g.beds) >= 12: mark('12 rabat')
        if len(g.beds) >= 14: mark('14 rabat')
        g.step()
    return ms, g

if __name__ == '__main__':
    out = {}
    konfig = [('samouczek', 20, 8), ('samouczek', 120, 8), ('sprytny', 20, 8), ('stokrotki+halina', 20, 8), ('samouczek', 3*3600, 72)]
    keys = ['rozdział 1 odebrany', 'rozdział 2 odebrany', '8 rabat', 'stopień 2', 'stopień 3', 'stopień 4', '10 rabat', 'stopień 5', '420 monet (tunel foliowy)', 'stopień 6', 'stopień 8', '900 monet (Łąka sąsiadki)', 'stopień 9', 'stopień 10', '12 rabat', 'stopień 12', 'stopień 13', '14 rabat', 'stopień 15']
    for strat, r, h in konfig:
        ms, g = milestones(strat, r, h)
        name = f'{strat} / co {r}s / {h}h'
        out[name] = dict(ms=ms, koniec=dict(monety=g.coins, pkt=g.wisdom + g.care, stopien=g.level(), zbiory=g.harvests, rabaty=len(g.beds), prosby=g.orders_done, wymiany=g.swaps, rozdzial=g.chapter))
        print('==', name, '| koniec:', out[name]['koniec'])
        print('   ' + ' | '.join(f'{k}: {ms[k]} min' if k in ms else f'{k}: —' for k in keys))
    json.dump(out, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'kamienie.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
