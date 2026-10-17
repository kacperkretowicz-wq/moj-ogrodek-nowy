"""Układ W2 r17: mapa wg zdjęcia właściciela, na istniejących sprite'ach gry.

Wejście: bieżący plan i rejestr W2 (rdzeń W1, targ, katalog odblokowań).
Wyjście: obiekty planu w tym samym schemacie co W2 (kratki, rejestr, sortowanie)
oraz geometria do wypalenia powierzchni (ścieżki, strumień, staw, plac, pole).
Losowość wyłącznie z lokalnych generatorów z ziarnem — wynik deterministyczny.
"""
import copy
import math
import random

import numpy as np

import design as D
from assets17 import all_entries
from geo import (Grid, blob, catmull, inverse, point_in_poly, poly_dist, project,
                 resample)

SEED = 1710
HOUSE_W = 4.4

# Siatka masek świata (0,2 u) obejmuje kadr z zapasem na korony przy krawędziach.
CELL = .2
MX0, MY0, MX1, MY1 = D.FRAME[0] - 3, D.FRAME[1] - 4, D.FRAME[2] + 3, D.FRAME[3] + 3
NX, NY = int((MX1 - MX0) / CELL) + 1, int((MY1 - MY0) / CELL) + 1


def cell_of(x, y):
    return int((x - MX0) / CELL), int((MY1 - y) / CELL)


def world_of(i, j):
    return MX0 + i * CELL, MY1 - j * CELL


def rasterize_poly(mask, poly):
    from PIL import Image, ImageDraw
    im = Image.fromarray(mask.astype(np.uint8) * 255)
    ImageDraw.Draw(im).polygon([cell_of(*p) for p in poly], fill=255)
    return np.array(im) > 0


def rasterize_line(mask, line, width):
    from PIL import Image, ImageDraw
    im = Image.fromarray(mask.astype(np.uint8) * 255)
    d = ImageDraw.Draw(im)
    w = max(1, int(round(width / CELL)))
    pts = [cell_of(*p) for p in line]
    d.line(pts, fill=255, width=w)
    r = w / 2
    for p in pts[::3] + [pts[-1]]:
        d.ellipse((p[0] - r, p[1] - r, p[0] + r, p[1] + r), fill=255)
    return np.array(im) > 0


def dilate(mask, units):
    from scipy.ndimage import binary_dilation
    n = max(1, int(round(units / CELL)))
    yy, xx = np.ogrid[-n:n + 1, -n:n + 1]
    return binary_dilation(mask, structure=(xx * xx + yy * yy) <= n * n)


def erode(mask, units):
    from scipy.ndimage import binary_erosion
    n = max(1, int(round(units / CELL)))
    yy, xx = np.ogrid[-n:n + 1, -n:n + 1]
    return binary_erosion(mask, structure=(xx * xx + yy * yy) <= n * n)


def box_hits(mask, x0, y0, x1, y1):
    i0, j0 = cell_of(x0, y1)
    i1, j1 = cell_of(x1, y0)
    i0, j0 = max(0, i0), max(0, j0)
    i1, j1 = min(NX - 1, i1), min(NY - 1, j1)
    if i1 < i0 or j1 < j0:
        return False
    return bool(mask[j0:j1 + 1, i0:i1 + 1].any())


def at(mask, x, y):
    i, j = cell_of(x, y)
    if 0 <= i < NX and 0 <= j < NY:
        return bool(mask[j, i])
    return False


class Layout:
    def __init__(self, base_plan, base_registry):
        self.base = base_plan
        self.registry = {e['id']: e for e in base_registry['assety']}
        self.r17 = all_entries()
        self.registry.update(self.r17)
        self.objects = []
        self.ids = set()
        self.grid = Grid(1.0)          # podstawy obiektów (świat) — odstępy i kolizje
        self.rng = random.Random(SEED)
        self.surfaces = {'plaza': [], 'field_rows': [], 'meadow_tint': [], 'shore': [],
                         'docks': [], 'boats': [], 'lilies': []}
        self.lots = {}
        self.paths_visual = []
        self.build_masks()

    # ---------- maski świata ----------
    def build_masks(self):
        empty = np.zeros((NY, NX), bool)
        zones = empty.copy()
        self.zone_poly = {}
        for z in D.ZONES:
            poly = D.zone_outline(z)
            self.zone_poly[z['id']] = poly
            zones = rasterize_poly(zones, poly)
        paths = empty.copy()
        for p in D.PATHS:
            line = D.path_curve(p)
            self.paths_visual.append(dict(id=p['id'], w=p['w'], line=line))
            paths = rasterize_line(paths, line, p['w'])
        water = rasterize_line(empty.copy(), D.river_curve(), D.RIVER_W)
        pond = blob(D.POND['c'], D.POND['rx'], D.POND['ry'], 'r17:staw', wobble=.06, n=48)
        self.pond_poly = pond
        water = rasterize_poly(water, pond)
        bridge = rasterize_line(empty.copy(), [D.BRIDGE['a'], D.BRIDGE['b']], D.BRIDGE['width'] + .3)
        exits = empty.copy()
        for e in D.EXITS:
            exits = rasterize_poly(exits, blob(e['at'], 1.6, 1.0, 'r17:' + e['id'], wobble=.05, n=24))
        self.m_zones, self.m_paths, self.m_water, self.m_bridge, self.m_exits = zones, paths, water, bridge, exits
        self.m_clear = zones | paths | water | bridge | exits
        # Pas brzegu: tylko kamienie/trzciny, bez pni drzew.
        self.m_bank = dilate(water, .9) & ~water

    # ---------- obiekty planu ----------
    def entry(self, rid):
        return self.registry[rid]

    def visible(self, rid):
        e = self.entry(rid)
        x0, y0, x1, y1 = e['alfa_px']
        w = e['skala']['wzgledem_domu'] * HOUSE_W
        return w, w * (y1 - y0 + 1) / (x1 - x0 + 1)

    def add(self, oid, rid, world, typ='dekoracja', role=None, deco='krajobraz', radius=None,
            extra=None, check=True, base=None):
        """Obiekt z kotwicą w punkcie świata `world` (środek podstawy)."""
        if oid in self.ids:
            raise ValueError('duplikat ' + oid)
        e = self.entry(rid)
        bw, bh = base or e.get('podstawa') or [.3, .3]
        cx, cy = inverse(world)
        w, _ = self.visible(rid)
        r = radius if radius is not None else max(.18, w * .22)
        if check and not self.grid.free(world[0], world[1], r):
            return None
        o = {'id': oid, 'nazwa': (extra or {}).get('nazwa', role or rid), 'typ': typ,
             'x': round(cx - bw / 2, 5), 'y': round(cy - bh / 2, 5), 'w': bw, 'h': bh,
             'asset': e['sprite'], 'rejestr': rid, 'stan': 'start',
             'szerokosc_D': e['skala']['wzgledem_domu'], 'rola_dekoracji': deco,
             'rola_slotu': role, 'warstwa': 'World',
             'sortowanie': {'po': 'Y_podstawy', 'kotwica': [round(cx, 5), round(cy, 5)], 'tie_break': oid},
             'w2_r17': True}
        if extra:
            o.update({k: v for k, v in extra.items() if k != 'nazwa'})
        self.objects.append(o)
        self.ids.add(oid)
        self.grid.add(world[0], world[1], r, oid)
        return o

    # ---------- rdzeń i targ z planu W2 ----------
    def keep_core(self):
        moved = {'K', 'KR', 'OW'}
        hidden_pairs = set()   # 24 miejsca rabat jak w W1 (siatki bloków i dojścia ścieżek W1)
        self.archived = []
        for o in self.base['layout_ogrodu']['obiekty']:
            inside = -1 <= o['x'] <= 21 and -1 <= o['y'] <= 21 and o['typ'] != 'odblokowanie'
            if not inside or o['id'].startswith(('TARG', 'R16-', 'R14-', 'R13-', 'R15-', 'W2-Z', 'O8-')):
                continue
            if o['id'] in moved:
                self.archived.append(copy.deepcopy(o))
                continue
            o = copy.deepcopy(o)
            if o['id'] in hidden_pairs:
                # Rezerwa zostaje w danych (kolejne pary), ale nie rysuje pustej ramy.
                o['rysuj'] = False
                o['w2_r17'] = 'rezerwa ukryta do zakupu poprzedniej pary'
            self.objects.append(o)
            self.ids.add(o['id'])
            if o['typ'] != 'roslina' and o.get('rysuj', True) and o['typ'] != 'granica':
                wx, wy = project((o['x'] + o['w'] / 2, o['y'] + o['h'] / 2))
                self.grid.add(wx, wy, max(o['w'], o['h']) * .3, o['id'])
        # Rdzeń jako przeszkoda: bez lasu i dosadzeń w romb i jego otoczenie.
        core = [(0, .4), (10.8, -5), (0, -10.4), (-10.8, -5)]
        self.m_core = rasterize_poly(np.zeros((NY, NX), bool), core)

    # ---------- pomocnicze ----------
    def lot(self, z, lid, katalog, poziom, wpis):
        """Działka (odblokowanie) jako prostokąt kratek wewnątrz polany."""
        poly = self.zone_poly[z['id']]
        tiles = [inverse(p) for p in poly]
        xs = sorted(t[0] for t in tiles)
        ys = sorted(t[1] for t in tiles)
        cx, cy = inverse(z['c'])
        hx = (xs[-1] - xs[0]) / 2 * .62
        hy = (ys[-1] - ys[0]) / 2 * .62
        x0, y0, x1, y1 = cx - hx, cy - hy, cx + hx, cy + hy
        o = {'id': lid, 'nazwa': z['nazwa'], 'typ': 'odblokowanie',
             'x': round(x0, 5), 'y': round(y0, 5), 'w': round(x1 - x0, 5), 'h': round(y1 - y0, 5),
             'wielokat': [[round(x0, 5), round(y0, 5)], [round(x1, 5), round(y0, 5)], [round(x1, 5), round(y1, 5)],
                          [round(x0, 5), round(y1, 5)], [round(x0, 5), round(y0, 5)]],
             'stan': 'zamkniete', 'zablokowany': True, 'dostepny_w_starcie': False,
             'rysuj': False, 'renderowanie': 'polana_r17_bez_wypelnienia',
             'poziom_propozycja_W7': poziom, 'poziom_zatwierdzony': False,
             'cena': {'monety': (wpis or {}).get('monety', 0), 'status': 'katalog odblokowań'},
             'sortowanie': {'po': 'Y_podstawy', 'kotwica': [round(cx, 5), round(cy, 5)]},
             'warstwa': 'World',
             'aktywnosc_przed_odblokowaniem': {'produkcja': False, 'zbiory': False, 'ruch_npc': False},
             'stan_odblokowania': 'Soon', 'zakup_dozwolony': False, 'system_gotowy': False,
             'katalog_id': katalog, 'strefa_r17': z['id'],
             'w2_obrys': {'ciagly': True, 'wypelnienie': None, 'krawedz': None, 'grubosc_u': 0,
                          'r17': 'polana w lesie zamiast wypełnionego rombu'},
             'w2_r17': True}
        self.objects.append(o)
        self.ids.add(lid)
        self.lots[z['id']] = o
        return o

    def lot_from_place(self, P, lid):
        """Działka logiczna miejsca z katalogu: kwadrat kratek wpisany w prostokąt świata (romb na ekranie)."""
        s = min(P['hw'], 2 * P['hh']) * .95
        cx, cy = inverse(P['c'])
        x0, y0, x1, y1 = cx - s, cy - s, cx + s, cy + s
        wpis = self.catalog(P['katalog'])
        o = {'id': lid, 'nazwa': P['nazwa'], 'typ': 'odblokowanie',
             'x': round(x0, 5), 'y': round(y0, 5), 'w': round(2 * s, 5), 'h': round(2 * s, 5),
             'wielokat': [[round(x0, 5), round(y0, 5)], [round(x1, 5), round(y0, 5)], [round(x1, 5), round(y1, 5)],
                          [round(x0, 5), round(y1, 5)], [round(x0, 5), round(y0, 5)]],
             'stan': 'zamkniete', 'zablokowany': True, 'dostepny_w_starcie': False,
             'rysuj': False, 'renderowanie': 'polana_r17_bez_wypelnienia',
             'poziom_propozycja_W7': P['poziom'], 'poziom_zatwierdzony': False,
             'cena': {'monety': (wpis or {}).get('monety', 0), 'status': 'katalog odblokowań'},
             'sortowanie': {'po': 'Y_podstawy', 'kotwica': [round(cx, 5), round(cy, 5)]},
             'warstwa': 'World',
             'aktywnosc_przed_odblokowaniem': {'produkcja': False, 'zbiory': False, 'ruch_npc': False},
             'stan_odblokowania': 'Soon', 'zakup_dozwolony': False, 'system_gotowy': False,
             'katalog_id': P['katalog'], 'strefa_r17': P['zone'], 'miejsce_r17': P['id'],
             'w2_obrys': {'ciagly': True, 'wypelnienie': None, 'krawedz': None, 'grubosc_u': 0,
                          'r17': 'polana w lesie zamiast wypełnionego rombu'},
             'w2_r17': True}
        self.objects.append(o)
        self.ids.add(lid)
        self.lots[P['id']] = o
        return o

    def bind_sign(self, lot, sid, poziom, tekst=None):
        o = next(x for x in self.objects if x['id'] == sid)
        lot['tabliczka'] = {'id': sid, 'poziom': poziom, 'stan': 'Soon',
                            'asset': 'Assets/ImportedEmber/Inbox/Props/lock-sign.png',
                            'tekst': tekst or str(poziom)}
        lot['znacznik'] = sid
        lot['podejscie'] = [round(v, 5) for v in (o['x'] + o['w'] / 2, o['y'] + o['h'] / 2)]

    def lot_contains(self, lot, world):
        x, y = inverse(world)
        return lot['x'] <= x <= lot['x'] + lot['w'] and lot['y'] <= y <= lot['y'] + lot['h']

    def sign(self, sid, world, parent, poziom, role='tabliczka_lock_sign', tekst=None):
        o = self.add(sid, 'r7-asset-30', world, role=role, deco='dzialka', radius=.35, check=False,
                     extra={'parent': parent, 'zablokowany': True, 'nazwa': 'tabliczka lock sign',
                            'poziom_tabliczki': poziom, 'tekst_tabliczki': tekst})
        if parent in self.ids and role == 'tabliczka_lock_sign':
            lot = next(x for x in self.objects if x['id'] == parent)
            lot['tabliczka'] = {'id': sid, 'poziom': poziom, 'stan': 'Soon',
                                'asset': 'Assets/ImportedEmber/Inbox/Props/lock-sign.png',
                                'tekst': tekst or str(poziom)}
            lot['znacznik'] = sid
            lot['podejscie'] = list(inverse(world))
        return o

    def fence_rect(self, prefix, parent, tx0, ty0, tx1, ty1, gaps=(), sides='nesw'):
        """Płot z przęseł wzdłuż osi kratek; `gaps` = punkty świata, przy których zostaje przejście."""
        made = []
        step = 1.4
        runs = []
        if 'n' in sides:
            runs.append(('x', ty0, tx0, tx1))
        if 's' in sides:
            runs.append(('x', ty1, tx0, tx1))
        if 'w' in sides:
            runs.append(('y', tx0, ty0, ty1))
        if 'e' in sides:
            runs.append(('y', tx1, ty0, ty1))
        k = 0
        for axis, fixed, a, b in runs:
            # Przęsła 1,4 kratki bez nachodzenia (L3): odstęp ≥ 1,4, 0,05 luzu w narożnikach.
            usable = b - a - .1
            n = max(1, int(usable // step))
            gap = (usable - step) / (n - 1) if n > 1 else 0
            for i in range(n):
                mid = a + .05 + step / 2 + gap * i
                tile = (mid, fixed) if axis == 'x' else (fixed, mid)
                world = project(tile)
                if any(math.dist(world, g) < 1.05 for g in gaps):
                    continue
                rid = 'r17-fencex-0' if axis == 'x' else 'r17-fencey-0'
                o = self.add(f'{prefix}-plot-{k:02}', rid, world, role='plot_dzialki', deco='dzialka',
                             radius=.2, check=False, extra={'parent': parent} if parent else None)
                made.append(o)
                k += 1
        return made

    def scatter(self, prefix, rids, center, rx, ry, count, rng, role='krajobraz', parent=None,
                min_r=None, avoid=None, inside=None, deco='krajobraz', tries=60):
        out = []
        if avoid is None:
            if not hasattr(self, '_scatter_avoid'):
                self._scatter_avoid = dilate(self.m_paths | self.m_water | self.m_bridge, .45) | ~self.m_zones
            avoid = self._scatter_avoid
        for n in range(count):
            for _ in range(tries):
                a = rng.uniform(0, 2 * math.pi)
                d = math.sqrt(rng.random())
                p = (center[0] + math.cos(a) * rx * d, center[1] + math.sin(a) * ry * d)
                if avoid is not None and at(avoid, *p):
                    continue
                if inside is not None and not point_in_poly(p, inside):
                    continue
                rid = rng.choice(rids)
                extra = {'parent': parent} if parent else None
                o = self.add(f'{prefix}-{n:02}', rid, p, role=role, deco=deco, extra=extra,
                             radius=min_r)
                if o:
                    out.append(o)
                    break
        return out

    def catalog(self, kid):
        for w in self.base['katalog_odblokowan']['wpisy']:
            if w['id'] == kid:
                return w
        return None
