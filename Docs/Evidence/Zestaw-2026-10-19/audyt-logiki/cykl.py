# -*- coding: utf-8 -*-
"""Ekonomia jednego cyklu (bez obcinania oknem 8 h): średni przychód z jednego zbioru przy dobrej opiece
(rozkład jakości bez stresu: 25% grand, 45% fine, 30% plain; liczba sztuk = średnia yieldMin..yieldMax),
minus cena nasion, na godzinę wzrostu (growMinutes). Bylina (perennial) odrasta od 0.45, więc kolejne cykle
trwają 55% czasu i nie kosztują nasion."""
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from silnik import RULES, SPECIES_D, unit_price
START = ["rose", "daisy", "sunflower", "lavender", "pansy", "tulip"]
rows = []
for sp, r in RULES.items():
    s = SPECIES_D.get(sp)
    if not s or not s['supported']: continue
    n = (r['yieldMin'] + r['yieldMax']) / 2
    rev = n * (.25 * unit_price(r['productPrice'], 'grand') + .45 * unit_price(r['productPrice'], 'fine') + .30 * unit_price(r['productPrice'], 'plain'))
    first = (rev - r['seedPrice']) / (r['growMinutes'] / 60)
    per = r['family'] == 'perennial'
    nxt = rev / (r['growMinutes'] * .55 / 60) if per else first
    rows.append(dict(sp=sp, start=sp in START, grow=r['growMinutes'], seed=r['seedPrice'], price=r['productPrice'], yield_=f"{r['yieldMin']}-{r['yieldMax']}",
                     family=r['family'], rev=round(rev, 1), first_h=round(first, 1), next_h=round(nxt, 1)))
rows.sort(key=lambda x: -x['first_h'])
print(f"{'gatunek':15}{'start':>6}{'wzrost':>7}{'nasiona':>8}{'cena':>5}{'sztuk':>6}{'rodzina':>11}{'przychód':>9}{'zysk/h 1. cykl':>15}{'zysk/h kolejne':>15}")
for x in rows:
    print(f"{x['sp']:15}{'TAK' if x['start'] else '':>6}{x['grow']:>7}{x['seed']:>8}{x['price']:>5}{x['yield_']:>6}{x['family']:>11}{x['rev']:>9}{x['first_h']:>15}{x['next_h']:>15}")
json.dump(rows, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'cykl.json'), 'w'), indent=1)
