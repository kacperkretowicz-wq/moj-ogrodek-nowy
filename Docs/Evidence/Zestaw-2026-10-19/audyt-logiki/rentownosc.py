# -*- coding: utf-8 -*-
"""Rentowność gatunków na jednej rabacie przy idealnej opiece (podlewanie wg NeedsWater, zbiór od razu,
sprzedaż na straganie), 8 godzin, pogoda zastępcza, dzień 10:00-18:00. Monety netto/godz. i punkty Mądrości/godz.
Plus: pomiar "wymiany prośby Haliny do skutku" na samych stokrotkach (darmowe nasiona)."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from silnik import *

SEED = 31051987

def one_bed(sp, hours=8, react=20, start_hour=10):
    r = RULES[sp]
    b = dict(planted=False, growth=0., moisture=24., stress=0., st=0., kind=None, cycle=100)
    coins = 0; pts = 0; harvests = 0; waters = 0; t = 0.; nxt = 0; cycle = 100
    while t < hours * 3600:
        if t >= nxt:
            nxt = t + react
            if b['planted'] and b['growth'] >= 1:
                n, q = roll_harvest(SEED, b['cycle'], r['yieldMin'], r['yieldMax'], r['tolerance'], b['st'])
                coins += unit_price(r['productPrice'], q) * n; pts += harvest_points(r['rarity']); harvests += 1
                cycle += 1
                if r['family'] == 'perennial': b.update(growth=.45, stress=0., st=0., cycle=cycle)
                else: b['planted'] = False
            if not b['planted']:
                coins -= r['seedPrice']; cycle += 1
                b.update(planted=True, growth=0., moisture=DEFAULT_MOIST, stress=0., st=0., cycle=cycle); pts += 2
            if b['growth'] < 1 and needs_water(b['moisture'], r):
                if needs_water(b['moisture'], r): pts += 2
                b['moisture'] = min(100, b['moisture'] + 30); waters += 1
        dt = STEP_MS / 3600000.0; hour = start_hour + t / 3600
        if b['planted']:
            b['moisture'] = step_moisture(b['moisture'], r['dryRate'], FALLBACK, hour, dt)
            b['stress'], b['st'], b['kind'] = step_stress(b['stress'], b['st'], b['kind'], b['moisture'], r['moistureMin'], r['moistureMax'], dt)
            rate = growth_rate(b['moisture'], r['moistureMin'], r['moistureMax'], r['sun'], FALLBACK)
            if b['growth'] < 1: b['growth'] = min(1, b['growth'] + dt * 60 * rate / r['growMinutes'])
        t += 5
    return dict(sp=sp, coins_h=coins / hours, pts_h=pts / hours, harvests=harvests, waters=waters)

def no_water(sp):
    """Ile minut rośnie roślina posadzona i NIGDY nie podlana (wilgotność startowa 20)."""
    r = RULES[sp]; m = DEFAULT_MOIST; g = 0.; t = 0
    while g < 1 and t < 72 * 3600:
        dt = STEP_MS / 3600000.0
        m = step_moisture(m, r['dryRate'], FALLBACK, 12, dt)
        g = min(1, g + dt * 60 * growth_rate(m, r['moistureMin'], r['moistureMax'], r['sun'], FALLBACK) / r['growMinutes'])
        t += 5
    return t / 60

if __name__ == '__main__':
    rows = []
    for sp in RULES:
        s = SPECIES_D.get(sp)
        if not s or not s['supported']: continue
        res = one_bed(sp)
        res.update(grow=RULES[sp]['growMinutes'], seed=RULES[sp]['seedPrice'], unlock=f"{s['harvests']} zb." + (f" / st. {s['level']}" if s['level'] > 1 else ''),
                   start=sp in ["rose", "daisy", "sunflower", "lavender", "pansy", "tulip"], nowater=no_water(sp))
        rows.append(res)
    rows.sort(key=lambda x: -x['coins_h'])
    print(f"{'gatunek':16} {'wzrost':>6} {'nasion':>6} {'odblok.':>14} {'start':>5} {'monety/h':>9} {'pkt/h':>6} {'zbiory/8h':>9} {'bez wody min':>12}")
    for r in rows:
        print(f"{r['sp']:16} {r['grow']:>6} {r['seed']:>6} {r['unlock']:>14} {'TAK' if r['start'] else '':>5} {r['coins_h']:>9.1f} {r['pts_h']:>6.1f} {r['harvests']:>9} {r['nowater']:>12.0f}")
    json.dump(rows, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'rentownosc.json'), 'w'), indent=1)

    # Halina: losowanie prośby do skutku — ile wymian średnio, by trafić stokrotki (pula 6 kwiatów)?
    pool = SOURCE_FLOWER_ORDER
    hits = 0; swaps = 0; daisy_orders = []
    for seq in range(1, 2001):
        o = new_order(SEED, seq, pool)
        if o['item'] == 'daisy': daisy_orders.append(o)
    print('\nProśby Haliny (pierwsze 2000 numerów, pula 6 kwiatów): stokrotki =', len(daisy_orders), 'razy; średnio co', round(2000 / max(1, len(daisy_orders)), 1), 'wymian')
    from collections import Counter
    c = Counter(new_order(SEED, s, pool)['item'] for s in range(1, 2001))
    print('rozkład pozycji:', dict(c))
    print('przykładowe nagrody:', {sp: [order_reward(RULES[sp]['productPrice'], n) for n in (2, 3)] for sp in pool})
    print('pierwsze 10 próśb nowego profilu:', [(o['item'], o['count'], o['reward']) for o in (new_order(SEED, s, pool) for s in range(1, 11))])
