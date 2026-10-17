"""Zgodność r17 z C# PlanLogicValidator (L3, L4, L8, L9) — port geometrii i naprawa danych.

Geometria 1:1 z PlanCore.Parse (podział odcinków w węzłach T i skrzyżowaniach),
PlanLogicValidator.BuildBodies/BuildRibbons/U/UToRect oraz progów JoinU/EndU/ReachU.
Naprawa: usuwa ozdoby (las, krzewy, kwiaty, kamienie) kolidujące ze ścieżką lub
podstawą innego obiektu, dodaje krótkie odnogi do budynków bez dojścia i ustawia
punkty podejścia na końcach ścieżek. Obiekty ważne (budynki, tabliczki, rdzeń W1)
nigdy nie są usuwane — ich konflikt zostaje w raporcie jako FAIL.
"""
import math

JOIN_U, END_U, REACH_U = .08, .18, .30
REMOVABLE = {'las', 'skraj', 'kwiaty_w_trawie', 'brzeg', 'kwiaty', 'krzew', 'laka_kwiatowa', 'kwiaty_pola',
             'trzciny', 'polana', 'snop_zboza', 'wyposazenie_zagrody', 'skrzynia', 'skrzynia_zbiorow', 'kosz',
             'donica', 'lawka', 'latarnia', 'kwietnik', 'luk_rozany', 'zegar_sloneczny', 'skrzynka', 'stol',
             'drzewo_ogrodu', 'plot_ogrodka'}
ACCESS_TYPES = ('grzadka', 'budynek', 'mebel', 'odblokowanie', 'obrys', 'brama')


def U(x1, y1, x2, y2):
    dx = ((x1 - y1) - (x2 - y2)) * .5
    dy = ((x1 + y1) - (x2 + y2)) * .25
    return math.hypot(dx, dy)


def u_to_rect(x, y, r):
    cx = max(r[0], min(x, r[2]))
    cy = max(r[1], min(y, r[3]))
    return U(x, y, cx, cy)


def overlaps(a, b, eps):
    return a[0] < b[2] - eps and a[2] > b[0] + eps and a[1] < b[3] - eps and a[3] > b[1] + eps


class Geo:
    def __init__(self, objects, paths, registry):
        self.reg = registry
        self.objects = objects
        self.paths = paths
        self.segments = self._segments()
        self.degree = {}
        for (pid, a, b, w) in self.segments:
            self.degree[a] = self.degree.get(a, 0) + 1
            self.degree[b] = self.degree.get(b, 0) + 1
        self.ribbons = [self._ribbon(s) for s in self.segments]

    def _segments(self):
        raw = []
        for p in self.paths:
            pts = [tuple(q) for q in p['punkty']]
            for i in range(1, len(pts)):
                raw.append((p['id'], pts[i - 1], pts[i], p['szerokosc_kafelki']))
        verts = set()
        for (_, a, b, _) in raw:
            verts.add(a)
            verts.add(b)
        # Skrzyżowania (jak PlanCore): punkt przecięcia dwóch odcinków staje się węzłem.
        for (_, a1, b1, _) in raw:
            for (_, a2, b2, _) in raw:
                dx, dy = b1[0] - a1[0], b1[1] - a1[1]
                ex, ey = b2[0] - a2[0], b2[1] - a2[1]
                cross = dx * ey - dy * ex
                if abs(cross) < 1e-9:
                    continue
                qx, qy = a2[0] - a1[0], a2[1] - a1[1]
                t = (qx * ey - qy * ex) / cross
                u = (qx * dy - qy * dx) / cross
                if 0 <= t <= 1 and 0 <= u <= 1:
                    verts.add((a1[0] + dx * t, a1[1] + dy * t))
        out = []
        # C# Point.Equals ma tolerancję 1e-7: scal bliźniacze węzły z błędu zmiennoprzecinkowego.
        merged = []
        for v in sorted(verts):
            if not any(abs(v[0] - m[0]) < 1e-7 and abs(v[1] - m[1]) < 1e-7 for m in merged[-8:]):
                merged.append(v)
        verts = merged
        canon = lambda p: next((m for m in verts if abs(p[0] - m[0]) < 1e-7 and abs(p[1] - m[1]) < 1e-7), p)
        raw = [(pid, canon(a), canon(b), w) for (pid, a, b, w) in raw]
        for (pid, a, b, w) in raw:
            length = math.dist(a, b)
            cuts = sorted((v for v in verts if abs(math.dist(a, v) + math.dist(v, b) - length) < 1e-7),
                          key=lambda v: math.dist(a, v))
            for i in range(1, len(cuts)):
                if math.dist(cuts[i - 1], cuts[i]) > 1e-9:
                    out.append((pid, cuts[i - 1], cuts[i], w))
        return out

    def _ribbon(self, s):
        pid, A, B, w = s
        hw = w / 2
        ea = hw if self.degree.get(A, 0) > 1 else 0
        eb = hw if self.degree.get(B, 0) > 1 else 0
        dx, dy = B[0] - A[0], B[1] - A[1]
        ln = math.hypot(dx, dy)
        ux, uy = dx / ln, dy / ln
        a = (A[0] - ux * ea, A[1] - uy * ea)
        b = (B[0] + ux * eb, B[1] + uy * eb)
        return (pid, (min(a[0], b[0]) - abs(uy) * hw, min(a[1], b[1]) - abs(ux) * hw,
                      max(a[0], b[0]) + abs(uy) * hw, max(a[1], b[1]) + abs(ux) * hw), s)

    def to_paths(self, x, y):
        return min((u_to_rect(x, y, r[1]) for r in self.ribbons), default=math.inf)


def draw_flag(o):
    return (o.get('rysuj') is not False and o.get('osobny_sprite') is not False and o['typ'] != 'granica'
            and o.get('stan') != 'zamkniete')


def closed_spot(o, ids_drawn):
    if draw_flag(o) or o.get('stan') != 'zamkniete' or o['typ'] not in ('odblokowanie', 'obrys'):
        return False
    slots = o.get('sloty')
    if not slots:
        return True
    return not all(s in ids_drawn for s in slots)


def bodies(objects, reg):
    drawn = {o['id'] for o in objects if draw_flag(o)}
    out = []
    for o in objects:
        if o['typ'] in ('granica', 'rezerwa', 'podobszar'):
            continue
        cs = closed_spot(o, drawn)
        if not draw_flag(o) and not cs:
            continue
        e = reg.get(o.get('rejestr')) if draw_flag(o) else None
        if e and e.get('sprite') and (e.get('podstawa') or [0])[0] > 0:
            bw, bh = e['podstawa']
            if e.get('kotwica') == 'stopy':
                fx, fy = o.get('stopy') or o.get('prog') or (o['x'] + o['w'] / 2, o['y'] + o['h'])
            else:
                fx, fy = o['x'] + o['w'] / 2, o['y'] + o['h'] / 2
            rect = (fx - bw / 2, fy - bh / 2, fx + bw / 2, fy + bh / 2)
        else:
            rect = (o['x'], o['y'], o['x'] + o['w'], o['y'] + o['h'])
        out.append(dict(o=o, rect=rect, blocks=o['typ'] not in ('npc', 'brama')))
    return out


def reserved(child, parent):
    c, p = child['o'], parent['o']
    r, q = child['rect'], parent['rect']
    return (c['typ'] == 'dekoracja' and c.get('w_rezerwacji') == p['id'] and p.get('stan') == 'zamkniete'
            and p['typ'] in ('odblokowanie', 'obrys') and r[0] >= q[0] - 1e-6 and r[1] >= q[1] - 1e-6
            and r[2] <= q[2] + 1e-6 and r[3] <= q[3] + 1e-6)


def removable(o):
    return o.get('w2_r17') is True and o.get('rola_slotu') in REMOVABLE


def clean(objects, paths, reg, log):
    """Usuń ozdoby pod ścieżkami i nachodzące na inne podstawy (L4 kolizja, L3)."""
    g = Geo(objects, paths, reg)
    B = bodies(objects, reg)
    drop = set()
    for b in B:
        if not b['blocks'] or not removable(b['o']):
            continue
        for (pid, rect, s) in g.ribbons:
            if overlaps(b['rect'], rect, .02):
                drop.add(b['o']['id'])
                break
    solid = [b for b in B if (b['blocks'] or b['o']['typ'] == 'npc') and b['o']['id'] not in drop]
    for i in range(len(solid)):
        a = solid[i]
        if a['o']['id'] in drop:
            continue
        for j in range(i + 1, len(solid)):
            b = solid[j]
            if b['o']['id'] in drop:
                continue
            if reserved(a, b) or reserved(b, a):
                continue
            if overlaps(a['rect'], b['rect'], .02):
                if removable(b['o']):
                    drop.add(b['o']['id'])
                elif removable(a['o']):
                    drop.add(a['o']['id'])
                    break
    if drop:
        log.append(f'usunięte ozdoby kolidujące: {len(drop)}')
    return [o for o in objects if o['id'] not in drop], drop


def report(objects, paths, reg):
    """Lista FAIL zgodnych z C# (L3, L4 kolizja/koniec/przerwa/skos/graf, L8)."""
    fails = []
    g = Geo(objects, paths, reg)
    B = bodies(objects, reg)
    for (pid, a, b, w) in g.segments:
        if abs(b[0] - a[0]) > 1e-9 and abs(b[1] - a[1]) > 1e-9:
            fails.append(('L4', pid, 'odcinek po skosie', a))
    # graf
    parent = {}

    def find(p):
        while parent.setdefault(p, p) != p:
            p = parent[p]
        return p
    for (pid, a, b, w) in g.segments:
        ra, rb = find(a), find(b)
        if ra != rb:
            parent[ra] = rb
    groups = {find(p) for p in g.degree}
    if len(groups) != 1:
        fails.append(('L4', 'graf', f'{len(groups)} części grafu', None))
    # cele (Targets): klucze punktów obiektów rysowanych i zamkniętych miejsc
    drawn = {o['id'] for o in objects if draw_flag(o)}
    targets = []
    for o in objects:
        if not (draw_flag(o) or closed_spot(o, drawn)):
            continue
        for key in ('wejscie', 'podejscie', 'prog', 'stopy', 'klient'):
            v = o.get(key)
            if isinstance(v, list) and len(v) == 2:
                targets.append((o['id'], tuple(v), key))
    boundary = next((o for o in objects if o['typ'] == 'granica'), None)
    gates = [o for o in objects if o['typ'] == 'brama']
    for p, d in g.degree.items():
        if d != 1:
            continue
        best = min(targets, key=lambda t: U(p[0], p[1], t[1][0], t[1][1]), default=None)
        dist = U(p[0], p[1], best[1][0], best[1][1]) if best else math.inf
        at_boundary = boundary is not None and (abs(p[0] - boundary['x']) < 1e-6 or abs(p[1] - boundary['y']) < 1e-6 or
                                                abs(p[0] - (boundary['x'] + boundary['w'])) < 1e-6 or
                                                abs(p[1] - (boundary['y'] + boundary['h'])) < 1e-6)
        gate = at_boundary and any(math.dist(feet(o), p) < .5 for o in gates)
        ok = dist <= END_U
        if not ok and not gate:
            fails.append(('L4', 'koniec', f'koniec {p} bez celu (najbliżej {best[0] if best else None} {dist:.2f} u)', p))
            for (pid, rect, s) in g.ribbons:
                if s[1] == p or s[2] == p:
                    continue
                dd = u_to_rect(p[0], p[1], rect)
                if JOIN_U < dd < .45:
                    fails.append(('L4', 'przerwa', f'koniec {p} {dd:.2f} u od {pid}', p))
                    break
    for (pid, rect, s) in g.ribbons:
        for b in B:
            if not b['blocks'] or not overlaps(b['rect'], rect, .02):
                continue
            A, Bp = s[1], s[2]
            r = b['rect']
            goal = ((g.degree[A] == 1 and contains(r, A, .05)) or (g.degree[Bp] == 1 and contains(r, Bp, .05)))
            ox = min(rect[2], r[2]) - max(rect[0], r[0])
            oy = min(rect[3], r[3]) - max(rect[1], r[1])
            if goal and min(ox, oy) <= .55:
                continue
            fails.append(('L4', 'kolizja', f'{pid} pod {b["o"]["id"]} {min(ox, oy):.2f}', None))
    for b in B:
        o = b['o']
        if o['typ'] not in ACCESS_TYPES:
            continue
        pts = [(tuple(o[k]), k) for k in ('podejscie', 'wejscie', 'klient', 'prog') if isinstance(o.get(k), list)]
        if not pts:
            fails.append(('L8', o['id'], 'brak punktu podejścia', None))
            continue
        best = None
        for p, k in pts:
            path = g.to_paths(*p)
            near = u_to_rect(p[0], p[1], b['rect'])
            inside = next((x for x in B if x is not b and x['blocks'] and contains(x['rect'], p, -.02)), None)
            cand = (path, near, inside, p, k)
            if best is None or path < best[0]:
                best = cand
        path, near, inside, p, k = best
        if not (path <= REACH_U and near <= .55 and inside is None):
            why = f'w {inside["o"]["id"]}' if inside else f'ścieżka {path:.2f} u, obiekt {near:.2f} u'
            fails.append(('L8', o['id'], why, p))
    solid = [b for b in B if b['blocks'] or b['o']['typ'] == 'npc']
    for i in range(len(solid)):
        for j in range(i + 1, len(solid)):
            a, b = solid[i], solid[j]
            if reserved(a, b) or reserved(b, a):
                continue
            if overlaps(a['rect'], b['rect'], .02):
                fails.append(('L3', a['o']['id'] + '/' + b['o']['id'], 'podstawy nachodzą', None))
    return fails


def contains(r, p, m=0):
    return r[0] - m < p[0] < r[2] + m and r[1] - m < p[1] < r[3] + m


def feet(o):
    if isinstance(o.get('stopy'), list):
        return tuple(o['stopy'])
    if isinstance(o.get('prog'), list):
        return tuple(o['prog'])
    return (o['x'] + o['w'] / 2, o['y'] + o['h'])


def approach_for(o, rect, g, B, extra_paths_vertices):
    """Punkt podejścia: na brzegu ścieżki, ≤0,55 u od podstawy, poza innymi obiektami."""
    best = None
    x0, y0, x1, y1 = rect
    steps = 14
    cands = []
    for i in range(steps + 1):
        t = i / steps
        for (px, py) in ((x0 + (x1 - x0) * t, y0 - .25), (x0 + (x1 - x0) * t, y1 + .25),
                         (x0 - .25, y0 + (y1 - y0) * t), (x1 + .25, y0 + (y1 - y0) * t),
                         (x0 + (x1 - x0) * t, y0 - .5), (x0 + (x1 - x0) * t, y1 + .5),
                         (x0 - .5, y0 + (y1 - y0) * t), (x1 + .5, y0 + (y1 - y0) * t)):
            cands.append((px, py))
    for p in cands:
        path = g.to_paths(*p)
        near = u_to_rect(p[0], p[1], rect)
        if near > .5 or path > .26:
            continue
        if any(x['o']['id'] != o['id'] and x['blocks'] and contains(x['rect'], p, .02) for x in B):
            continue
        key = (path, near)
        if best is None or key < best[0]:
            best = (key, p)
    return best[1] if best else None


def fix_access(objects, paths, reg, log, new_path, min_end=None):
    """Ustaw podejścia budynków/mebli; gdy brak — dobuduj odnogę od najbliższego węzła ścieżki."""
    spurred = set()
    for _ in range(3):
        g = Geo(objects, paths, reg)
        B = bodies(objects, reg)
        changed = False
        for b in B:
            o = b['o']
            if o['typ'] not in ACCESS_TYPES or not o.get('w2_r17_access') or o['id'] in spurred:
                continue
            p = approach_for(o, b['rect'], g, B, None)
            if p is not None:
                o['podejscie'] = [round(p[0], 5), round(p[1], 5)]
                continue
            # odnoga: z najbliższego węzła istniejącej ścieżki do punktu przy podstawie
            x0, y0, x1, y1 = b['rect']
            sides = [((x0 + x1) / 2, y1 + .35), ((x0 + x1) / 2, y0 - .35), (x0 - .35, (y0 + y1) / 2), (x1 + .35, (y0 + y1) / 2)]
            verts = list(g.degree)
            best = None
            for sp in sides:
                if any(x['o']['id'] != o['id'] and x['blocks'] and contains(x['rect'], sp, .05) for x in B):
                    continue
                v = min(verts, key=lambda q: U(q[0], q[1], sp[0], sp[1]))
                d = U(v[0], v[1], sp[0], sp[1])
                if best is None or d < best[0]:
                    best = (d, v, sp)
            if best is None:
                log.append(f'brak dojścia: {o["id"]}')
                continue
            d, v, sp = best
            sp = (round(sp[0] * 8) / 8, round(sp[1] * 8) / 8)
            pts = [list(v), [v[0], sp[1]], list(sp)] if abs(v[0] - sp[0]) > 1e-9 and abs(v[1] - sp[1]) > 1e-9 \
                else [list(v), list(sp)]
            pts = [q for i, q in enumerate(pts) if i == 0 or q != pts[i - 1]]
            if len(pts) < 2:
                continue
            new_path(o['id'], pts)
            o['podejscie'] = list(sp)
            spurred.add(o['id'])
            log.append(f'odnoga do {o["id"]} ({d:.1f} u)')
            changed = True
        if not changed:
            break
