"""Logiczne osie ścieżek W2 r17 (kratki, odcinki wzdłuż osi siatki — reguła L4).

Wizualna ścieżka to gładka krzywa wypalona w teksturze; oś logiczna to schodkowa
łamana w kratkach poprowadzona w jej wnętrzu. Ta sama oś służy grafowi,
kolizjom i dojściom w PlanLogicValidator/W2.
"""
import math

import design as D
from geo import catmull, inverse, project, resample

Q = .125


def snap(v):
    return round(v / Q) * Q


def staircase(world_line):
    pts = [inverse(p) for p in resample(world_line, .32)]
    pts = [(snap(x), snap(y)) for x, y in pts]
    out = [pts[0]]
    flip = False
    for q in pts[1:]:
        p = out[-1]
        if q == p:
            continue
        if q[0] != p[0] and q[1] != p[1]:
            corner = (q[0], p[1]) if flip else (p[0], q[1])
            out.append(corner)
            flip = not flip
        out.append(q)
    clean = []
    for q in out:
        if clean and clean[-1] == q:
            continue
        while len(clean) > 1 and ((clean[-2][0] == clean[-1][0] == q[0]) or (clean[-2][1] == clean[-1][1] == q[1])):
            clean.pop()
        clean.append(q)
    # usuń zawracanie (A→B→A) powstałe przy zaokrągleniu
    final = []
    for q in clean:
        if len(final) >= 2 and final[-2] == q:
            final.pop()
            continue
        final.append(q)
    return [[round(x, 5), round(y, 5)] for x, y in final]


def record(pid, points, width_world, rola, curve, logical=1.0):
    return {
        'id': pid, 'punkty': points, 'szerokosc_kafelki': logical,
        'szerokosc_max_D': round(width_world / 4.4, 5),
        'asset': 'Assets/ImportedEmber/decorations_path_default.png', 'warstwa': 'Paths', 'sortowanie': -200,
        'forma': 'r17: gładka wstęga z tekstury żwiru (ciepły piasek), wypalona w roads-r17.png; '
                 'oś logiczna schodkowa w kratkach, w środku wstęgi.',
        'cien': {'tryb': 'mikrostyk_wlasnego_sprite', 'kontakt': True, 'przyciemnienie': .38,
                 'warstwa': 'GroundEffects'},
        'rola': rola, 'kwant_kafelka': Q,
        'wizualna_krzywa_swiat': [[round(x, 4), round(y, 4)] for x, y in curve[::3] + [curve[-1]]],
        'szerokosc_wizualna_u': width_world, 'w2_r17': True,
    }


def logical_paths(L):
    out = []
    vertices = []   # (tile point) wszystkich ścieżek — do łączenia odgałęzień
    for p in D.PATHS:
        curve = catmull(p['pts'], samples=10)
        pts = staircase(curve)
        # Start w bramie: dokładny próg bramy W1 (bez zaokrąglenia do 1/8 kratki).
        start_world = p['pts'][0]
        gate_tiles = {'G-NW': (10, 0), 'G-NE': (20, 12.7), 'G-SE': (10, 20), 'G-SW': (0, 12.7)}
        for gname, gw in D.GATES.items():
            if math.dist(start_world, gw) < .01:
                pts = staircase_fix([list(gate_tiles[gname])] + pts[1:])
        # Koniec przy innej ścieżce: dołącz do jej węzła (np. skrót sad–pole).
        if p.get('end_join') and vertices:
            end_world = p['pts'][-1]
            best = min(vertices, key=lambda v: math.dist(project(v), end_world))
            pts = staircase_fix(pts[:-1] + [list(best)])
        # Odgałęzienie zaczyna się w istniejącym węźle (spójny graf).
        if not any(math.dist(start_world, g) < .01 for g in D.GATES.values()) and vertices:
            best = min(vertices, key=lambda v: math.dist(project(v), start_world))
            if math.dist(project(best), start_world) < 1.2:
                pts = [list(best)] + [q for q in pts[1:]]
                pts = staircase_fix(pts)
        rola = 'glowna' if p['w'] >= D.MAIN else 'odnoga'
        if p['id'] == 'P-WIES':
            # Most: oś logiczna przechodzi po deskach na drugi brzeg.
            bridge = staircase([D.BRIDGE['a'], D.BRIDGE['b']])
            pts = staircase_fix(pts + bridge[1:])
        out.append(record(p['id'], pts, p['w'], rola, curve))
        vertices += [tuple(v) for v in pts]
    for cp in getattr(L, 'core_paths', []):
        cp['w2_r17'] = 'ścieżka ogrodu W1 bez zmian'
        out.append(cp)
    return out


def staircase_fix(pts):
    """Ponownie wymuś odcinki wzdłuż osi po sklejeniu łamanych."""
    fixed = [tuple(pts[0])]
    for q in pts[1:]:
        q = tuple(q)
        p = fixed[-1]
        if q == p:
            continue
        if q[0] != p[0] and q[1] != p[1]:
            fixed.append((p[0], q[1]))
        fixed.append(q)
    clean = []
    for q in fixed:
        if clean and clean[-1] == q:
            continue
        while len(clean) > 1 and ((clean[-2][0] == clean[-1][0] == q[0]) or (clean[-2][1] == clean[-1][1] == q[1])):
            clean.pop()
        clean.append(q)
    return [[round(x, 5), round(y, 5)] for x, y in clean]
