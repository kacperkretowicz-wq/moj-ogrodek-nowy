"""Geometria W2 r17: rzut izometryczny 2:1, krzywe, wielokąty i indeks przestrzenny.

Świat (X w prawo, Y w górę) to te same jednostki co Unity. Kratki planu (x, y)
rzutujemy tak samo jak W2FarmGenerator.Project: X=(x-y)/2, Y=-(x+y)/4.
"""
import math
from collections import defaultdict


def project(p):
    return ((p[0] - p[1]) / 2, -(p[0] + p[1]) / 4)


def inverse(w):
    """Świat -> kratki planu (odwrotność project)."""
    return (w[0] - 2 * w[1], -w[0] - 2 * w[1])


def lerp(a, b, t):
    return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)


def catmull(points, samples=12, closed=False):
    """Gładka krzywa Catmulla-Roma przez punkty kontrolne (świat)."""
    pts = list(points)
    if closed:
        pts = [pts[-1]] + pts + [pts[0], pts[1]]
    else:
        pts = [pts[0]] + pts + [pts[-1]]
    out = []
    for i in range(1, len(pts) - 2):
        p0, p1, p2, p3 = pts[i - 1], pts[i], pts[i + 1], pts[i + 2]
        for s in range(samples):
            t = s / samples
            t2, t3 = t * t, t * t * t
            out.append(tuple(.5 * ((2 * p1[k]) + (-p0[k] + p2[k]) * t +
                                  (2 * p0[k] - 5 * p1[k] + 4 * p2[k] - p3[k]) * t2 +
                                  (-p0[k] + 3 * p1[k] - 3 * p2[k] + p3[k]) * t3) for k in (0, 1)))
    if not closed:
        out.append(tuple(points[-1]))
    return out


def resample(line, step):
    """Punkty co `step` jednostek wzdłuż łamanej."""
    out = [line[0]]
    acc = 0.0
    for a, b in zip(line, line[1:]):
        seg = math.dist(a, b)
        if seg == 0:
            continue
        t = step - acc
        while t <= seg:
            out.append(lerp(a, b, t / seg))
            t += step
        acc = (acc + seg) % step
    if math.dist(out[-1], line[-1]) > step * .3:
        out.append(line[-1])
    return out


def seg_dist(p, a, b):
    vx, vy = b[0] - a[0], b[1] - a[1]
    l2 = vx * vx + vy * vy
    t = 0 if l2 == 0 else max(0, min(1, ((p[0] - a[0]) * vx + (p[1] - a[1]) * vy) / l2))
    return math.dist(p, (a[0] + vx * t, a[1] + vy * t))


def poly_dist(p, line):
    return min(seg_dist(p, a, b) for a, b in zip(line, line[1:]))


def point_in_poly(p, poly):
    x, y = p
    inside = False
    n = len(poly)
    for i in range(n):
        x1, y1 = poly[i]
        x2, y2 = poly[(i + 1) % n]
        if (y1 > y) != (y2 > y):
            if x < (x2 - x1) * (y - y1) / (y2 - y1) + x1:
                inside = not inside
    return inside


def blob(center, rx, ry, seed, wobble=.12, n=40, rot=0.0):
    """Organiczny obrys polany (świat), deterministyczny."""
    import random
    rng = random.Random(seed)
    phases = [rng.uniform(0, 2 * math.pi) for _ in range(3)]
    amps = [wobble * rng.uniform(.5, 1) for _ in range(3)]
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n
        r = 1 + sum(amp * math.sin((k + 2) * a + ph) for k, (amp, ph) in enumerate(zip(amps, phases)))
        x, y = math.cos(a) * rx * r, math.sin(a) * ry * r
        c, s = math.cos(rot), math.sin(rot)
        pts.append((center[0] + x * c - y * s, center[1] + x * s + y * c))
    return pts


def blob_inside(p, center, rx, ry, poly):
    return point_in_poly(p, poly)


class Grid:
    """Indeks przestrzenny okręgów (świat) do testów kolizji."""

    def __init__(self, cell=1.0):
        self.cell = cell
        self.cells = defaultdict(list)

    def _key(self, x, y):
        return (math.floor(x / self.cell), math.floor(y / self.cell))

    def add(self, x, y, r, tag=None):
        kx, ky = self._key(x, y)
        self.cells[(kx, ky)].append((x, y, r, tag))

    def near(self, x, y, radius):
        kx, ky = self._key(x, y)
        span = int(math.ceil(radius / self.cell)) + 1
        for dx in range(-span, span + 1):
            for dy in range(-span, span + 1):
                yield from self.cells.get((kx + dx, ky + dy), ())

    def free(self, x, y, r, scale=1.0):
        for (ox, oy, orr, _) in self.near(x, y, r + 3.0):
            if math.dist((x, y), (ox, oy)) < (r + orr) * scale:
                return False
        return True
