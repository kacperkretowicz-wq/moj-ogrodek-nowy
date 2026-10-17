"""Las, skraje polan i brzegi strumienia W2 r17.

Las wypełnia wszystko poza polanami, ścieżkami i wodą (jak na zdjęciu właściciela):
gęsto, mieszanie iglastych i liściastych w kępach, korony mogą lekko zachodzić
na skraj polany/ścieżki, ale nie zasłaniają ich wnętrza. Skraje obsadzone
krzewami i kwiatami, brzegi kamieniami i trzciną.
"""
import math
import random

import numpy as np

import design as D
from geo import blob, catmull, resample
from layout17 import (MX0, MX1, MY0, MY1, at, box_hits, dilate, erode)

TREES = [('conifer', 3), ('deciduous', 3), ('goldtree', 3)]


def noise2(x, y, seed=0):
    """Gładki szum (suma sinusów) do skupisk gatunków."""
    return (.5 + .25 * math.sin(x * .23 + seed) * math.cos(y * .19 - seed * .7) +
            .15 * math.sin((x + y) * .41 + seed * 1.3) + .1 * math.cos((x - 2 * y) * .17 + seed))


def forest(L):
    rng = random.Random('r17-las')
    clear = L.m_clear | L.m_core
    # Pień nie stoi w polanie/ścieżce; korona może zajść 0,55 u na skraj.
    no_trunk = dilate(clear, .55) | L.m_bank
    canopy_block = erode(clear, .55) | erode(L.m_water, .3)
    # Tabliczki, drogowskazy i budynki stref nie mogą znikać za koronami drzew z przodu.
    from layout17 import rasterize_poly
    import numpy as _np
    keep = _np.zeros_like(canopy_block)
    for o in L.objects:
        if o.get('rola_slotu') in ('tabliczka_lock_sign', 'tabliczka_targu', 'tabliczka_pary', 'tabliczka_budynku',
                                   'drogowskaz') or o.get('typ') == 'budynek':
            from geo import project as _p
            x, y = _p((o['x'] + o['w'] / 2, o['y'] + o['h'] / 2))
            w, h = L.visible(o['rejestr']) if o.get('rejestr') in L.registry else (1.5, 1.5)
            keep = rasterize_poly(keep, [(x - w * .6, y - .2), (x + w * .6, y - .2), (x + w * .6, y + h + .2),
                                         (x - w * .6, y + h + .2)])
    canopy_block |= keep
    placed = []
    dx, dy = 1.06, .78
    y = MY1 + .5
    row = 0
    cand = []
    while y > MY0 - 3.0:
        x = MX0 - .5 + (dx / 2 if row % 2 else 0)
        while x < MX1 + .5:
            cand.append((x + rng.uniform(-.34, .34), y + rng.uniform(-.26, .26)))
            x += dx
        y -= dy
        row += 1
    rng.shuffle(cand)
    count = 0
    for (x, y) in cand:
        if at(no_trunk, x, y):
            continue
        n = noise2(x, y, 3.1)
        species = 'conifer' if rng.random() < .18 + .62 * n else rng.choice(['deciduous', 'goldtree'])
        tier = rng.choices([0, 1, 2], weights=[2, 4, 3])[0]
        rid = f'r17-{species}-{tier}'
        w, h = L.visible(rid)
        # Korona (rdzeń) — prostokąt wokół środka ciężkości korony.
        if box_hits(canopy_block, x - w * .33, y + h * .3, x + w * .33, y + h * .86):
            # Spróbuj mniejszego drzewa, zanim zrezygnujesz.
            rid = f'r17-{species}-0'
            w, h = L.visible(rid)
            if box_hits(canopy_block, x - w * .3, y + h * .32, x + w * .3, y + h * .84):
                continue
        if not L.grid.free(x, y, w * .27):
            continue
        L.add(f'R17-LAS-{count:04}', rid, (x, y), role='las', deco='krajobraz', radius=w * .27, check=False)
        placed.append((x, y, rid))
        count += 1
    return count


def edges(L):
    """Krzewy i kwiaty wzdłuż skrajów polan i ścieżek (od strony lasu) oraz kępy w trawie."""
    rng = random.Random('r17-skraje')
    clear = L.m_clear | L.m_core
    outside = ~clear
    n = 0
    shrubs = ['r17-goldbush-1', 'r17-round-1', 'r17-flowering-1', 'r17-long-1', 'r17-wildrose-1',
              'r17-quince-1', 'r17-flshrub-1', 'r17-flowering-2', 'r17-wildrose-2', 'r17-flshrub-2']
    flowers = ['r17-daisy-1', 'r17-tulip-1', 'r17-marigold-1', 'r17-bell-1', 'r17-meadowcool-2',
               'r17-meadowwarm-2', 'r17-meadowcool-1', 'r17-meadowwarm-1', 'r17-daisy-2', 'r17-bell-2']
    lines = []
    for z in D.ZONES:
        poly = L.zone_poly[z['id']]
        lines.append((z['id'], poly + [poly[0]]))
    for pv in L.paths_visual:
        line = pv['line']
        lines.append((pv['id'] + '-L', line))
    for zid, line in lines:
        pts = resample(line, .62)
        for i, p in enumerate(pts):
            q = pts[min(i + 1, len(pts) - 1)]
            r = pts[max(i - 1, 0)]
            tx, ty = q[0] - r[0], q[1] - r[1]
            ln = math.hypot(tx, ty) or 1
            nx, ny = -ty / ln, tx / ln
            for side in (1, -1):
                d = rng.uniform(.25, 1.0)
                cand = (p[0] + nx * d * side, p[1] + ny * d * side)
                if not at(outside, *cand) or at(L.m_bank, *cand) or at(L.m_water, *cand):
                    continue
                roll = rng.random()
                rid = rng.choice(shrubs) if roll < .42 else rng.choice(flowers)
                w, _ = L.visible(rid)
                o = L.add(f'R17-SKRAJ-{n:04}', rid, cand, role='skraj', deco='krajobraz', radius=w * .3)
                if o:
                    n += 1
    # Rzadkie kwiaty w trawie polan (od skraju do środka maleje).
    m = 0
    for z in D.ZONES:
        poly = L.zone_poly[z['id']]
        cx, cy = z['c']
        for k in range(int(z['rx'] * z['ry'] * .45)):
            a = rng.uniform(0, 2 * math.pi)
            d = math.sqrt(rng.uniform(.35, 1.0)) * .93
            p = (cx + math.cos(a) * z['rx'] * d, cy + math.sin(a) * z['ry'] * d)
            if at(L.m_paths, *p) or at(L.m_water, *p) or at(L.m_core, *p):
                continue
            from geo import point_in_poly
            if not point_in_poly(p, poly):
                continue
            rid = rng.choice(['r17-smallwhite-0', 'r17-smallblue-0', 'r17-tuft-0', 'r17-daisy-0',
                              'r17-tuft-1', 'r17-smallwhite-1'])
            o = L.add(f'R17-TRAWA-{m:04}', rid, p, role='kwiaty_w_trawie', deco='krajobraz', radius=.3)
            if o:
                m += 1
    return n, m


def banks(L):
    """Kamienie i trzciny na brzegach strumienia i stawu."""
    rng = random.Random('r17-brzegi')
    river = catmull(D.RIVER, samples=14)
    n = 0
    for side in (1, -1):
        pts = resample(river, .85)
        for i, p in enumerate(pts):
            q = pts[min(i + 1, len(pts) - 1)]
            r = pts[max(i - 1, 0)]
            tx, ty = q[0] - r[0], q[1] - r[1]
            ln = math.hypot(tx, ty) or 1
            nx, ny = -ty / ln, tx / ln
            d = D.RIVER_W / 2 + rng.uniform(.05, .45)
            cand = (p[0] + nx * d * side, p[1] + ny * d * side)
            if at(L.m_paths, *cand) or at(L.m_bridge, *cand) or at(L.m_zones, *cand) and rng.random() < .5:
                continue
            if at(L.m_water, *cand) and rng.random() < .7:
                continue
            roll = rng.random()
            if roll < .45:
                rid = rng.choice(['r17-stone-0', 'r17-stonesage-0', 'r17-stone-1'])
            elif roll < .75:
                rid = rng.choice(['r17-reeds-0', 'r17-reeds-1'])
            else:
                continue
            w, _ = L.visible(rid)
            o = L.add(f'R17-BRZEG-{n:04}', rid, cand, role='brzeg', deco='krajobraz', radius=w * .3)
            if o:
                n += 1
    for k, p in enumerate(resample(L.pond_poly + [L.pond_poly[0]], .9)):
        if p[0] < 9.6 and -36.6 < p[1] < -34.4:
            continue   # pomost przystani
        if rng.random() < .55:
            rid = rng.choice(['r17-reeds-0', 'r17-stone-0', 'r17-stonesage-0', 'r17-reeds-1'])
            cx, cy = D.POND['c']
            vx, vy = p[0] - cx, p[1] - cy
            ln = math.hypot(vx, vy) or 1
            cand = (p[0] + vx / ln * .25, p[1] + vy / ln * .25)
            w, _ = L.visible(rid)
            o = L.add(f'R17-STAW-{k:03}', rid, cand, role='brzeg', deco='krajobraz', radius=w * .3)
            if o:
                n += 1
    return n
