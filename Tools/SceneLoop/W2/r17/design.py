"""Projekt mapy W2 r17 — układ według zdjęcia właściciela (17.10.2026).

Wszystkie współrzędne w świecie (jednostki Unity, X w prawo, Y w górę).
Rdzeń 20×20 kratek zostaje tam, gdzie był (romb o środku (0, -5)).

Jak na zdjęciu: kilka dużych, gęsto wypełnionych polan w lesie, kręte ścieżki,
strumień po prawej z mostem (droga do wsi), staw z przystanią. Kierunki jak na
zatwierdzonej makiecie v3. Miejsca, które w katalogu odblokowań wymagają tej
samej parceli, stoją na wspólnej polanie (logika katalogu, nie przypadek):
  - Łąka sąsiadki (parcela-2, 8) + Pasieka (12) + Herbaciarnia (16) + dom Haliny,
  - Zagajnik za domem (parcela-4, 19) + Oranżeria i Motylarnia (45),
  - Pole przy strumieniu (parcela-3, 13) + Przystań nad Stawem (24) + Łowisko (5).
Poziomy na tabliczkach pochodzą z katalogu odblokowań planu W2.
"""
from geo import blob, catmull

FRAME_W = 44.0
FRAME_H = FRAME_W * 2340 / 1080
CORE_C = (0.0, -5.0)
FRAME = (-FRAME_W / 2, CORE_C[1] - .5 * FRAME_H, FRAME_W / 2, CORE_C[1] + .5 * FRAME_H)  # x0, y0, x1, y1

# Bramy rdzenia W1 (kratki planu → świat); nazwy zostają jak w W1.
GATES = {'G-NW': (5.0, -2.5), 'G-NE': (3.65, -8.175), 'G-SE': (-5.0, -7.5), 'G-SW': (-6.35, -3.175)}

# Polany (obrys w lesie).
ZONES = [
    dict(id='RDZEN', nazwa='Przytulna działka', c=CORE_C, rx=12.6, ry=7.4, wob=.035, kind='core'),
    dict(id='TARG', nazwa='Plac targowy', c=(11.9, 4.7), rx=5.4, ry=3.5, wob=.08, kind='market'),
    dict(id='LAKA', nazwa='Łąka sąsiadki (Halina)', c=(7.4, 21.6), rx=8.8, ry=7.4, wob=.08, kind='complex'),
    dict(id='ZAGAJNIK', nazwa='Zagajnik za domem', c=(-9.6, 23.6), rx=8.2, ry=7.0, wob=.08, kind='complex'),
    dict(id='BUKIETY', nazwa='Bukiety', c=(-15.4, 8.0), rx=5.4, ry=3.9, wob=.09, kind='flowerfield'),
    dict(id='ZAGRODA', nazwa='Zagroda (Wkrótce)', c=(-15.4, -7.6), rx=5.6, ry=4.1, wob=.09, kind='pens'),
    dict(id='POLANA', nazwa='Leśna Polana', c=(-11.2, -24.2), rx=6.8, ry=5.0, wob=.12, kind='glade'),
    dict(id='POLE', nazwa='Pole przy strumieniu', c=(6.4, -24.6), rx=9.0, ry=7.2, wob=.07, kind='complex'),
    dict(id='SAD', nazwa='Sad', c=(-4.6, -39.6), rx=7.8, ry=5.0, wob=.09, kind='orchard'),
]

# Miejsca z katalogu (działki logiczne) wewnątrz polan: środek i pół-wymiary w świecie.
PLACES = [
    dict(id='LAKA-8', zone='LAKA', nazwa='Łąka sąsiadki', katalog='parcela-2', poziom=8, c=(3.8, 18.2), hw=4.2, hh=2.6,
         sign=(.2, 15.5)),
    dict(id='PASIEKA', zone='LAKA', nazwa='Kwietna Łąka Zapylaczy i Pasieka', katalog='pasieka', poziom=12,
         c=(11.6, 21.4), hw=3.6, hh=3.0, sign=(8.6, 17.8)),
    dict(id='HERBACIARNIA', zone='LAKA', nazwa='Herbaciarnia', katalog='herbaciarnia', poziom=16, c=(3.0, 25.9),
         hw=3.2, hh=2.0, sign=(6.2, 24.4)),
    dict(id='ZAGAJNIK', zone='ZAGAJNIK', nazwa='Zagajnik za domem', katalog='parcela-4', poziom=19, c=(-9.6, 22.6),
         hw=6.0, hh=4.6, sign=(-5.0, 17.4)),
    dict(id='ORANZERIA', zone='ZAGAJNIK', nazwa='Szklana Oranżeria i Motylarnia', katalog='oranzeria', poziom=45,
         c=(-10.4, 25.6), hw=3.4, hh=2.6, sign=(-6.4, 22.8)),
    dict(id='BUKIETY', zone='BUKIETY', nazwa='Bukiety', katalog='w2-X7-09', poziom=10, c=(-15.6, 8.2), hw=4.0,
         hh=2.8, sign=(-11.0, 5.0), lot='X7-09'),
    dict(id='ZAGRODA', zone='ZAGRODA', nazwa='Zagroda', katalog='zwierzeta', poziom=0, c=(-15.6, -7.4), hw=4.2,
         hh=3.0, sign=(-10.4, -9.6), tekst='Wkrótce'),
    dict(id='POLANA', zone='POLANA', nazwa='Leśna Polana', katalog='polana', poziom=20, c=(-11.2, -24.0), hw=5.0,
         hh=3.6, sign=(-6.8, -19.8)),
    dict(id='POLE', zone='POLE', nazwa='Pole przy strumieniu', katalog='parcela-3', poziom=13, c=(2.6, -24.4),
         hw=4.6, hh=3.2, sign=(5.4, -18.6)),
    dict(id='LOWISKO', zone='POLE', nazwa='Łowisko przy strumieniu', katalog='lowisko', poziom=5, c=(12.8, -19.8),
         hw=2.4, hh=2.0, sign=(10.2, -18.0)),
    dict(id='PRZYSTAN', zone='POLE', nazwa='Przystań nad Stawem', katalog='przystan', poziom=24, c=(8.8, -29.4),
         hw=3.0, hh=2.2, sign=(5.2, -29.6)),
    dict(id='SAD', zone='SAD', nazwa='Sad', katalog='w2-X7-14', poziom=15, c=(-4.6, -39.8), hw=5.6, hh=3.4,
         sign=(-8.6, -34.6), lot='X7-14'),
]

POND = dict(c=(12.8, -30.4), rx=4.4, ry=2.8)
RIVER = [(18.2, 47.5), (17.6, 39.0), (18.6, 31.0), (17.4, 23.0), (18.4, 15.0), (18.4, 7.8),
         (17.6, .0), (18.6, -8.0), (17.4, -16.0), (17.2, -24.0), (16.4, -30.0), (16.8, -36.0),
         (17.8, -42.0), (17.2, -47.5), (17.8, -55.0)]
RIVER_W = 2.6
BRIDGE = dict(a=(16.5, 7.25), b=(20.5, 8.55), width=1.35)
EXITS = [
    dict(id='WYJSCIE-WIES', nazwa='Okolica: wieś', at=(21.3, 10.0)),
    dict(id='WYJSCIE-WZGORZE', nazwa='Wzgórze Wiatrakowe', at=(-19.2, 34.6), katalog='wzgorze', poziom=35),
    dict(id='WYJSCIE-MLYN', nazwa='Stary Młyn Wodny', at=(12.8, -46.4), katalog='mlyn', poziom=30),
]

MAIN, SIDE = 1.45, 1.1
PATHS = [
    # droga do wsi: brama → plac targowy → most
    dict(id='P-WIES', w=MAIN, pts=[GATES['G-NW'], (6.6, -.6), (8.8, 1.4), (12.0, 1.8), (15.0, 3.4), (16.5, 7.25)]),
    dict(id='P-WIES-MOST', w=MAIN, pts=[(20.5, 8.55), (21.8, 9.1), (23.6, 9.5)], bridge_end=True),
    # na Łąkę sąsiadki i dalej w głąb polany
    dict(id='P-LAKA', w=SIDE, pts=[(7.6, .9), (6.6, 5.8), (6.0, 10.2), (5.6, 14.4), (7.4, 17.4)]),
    dict(id='P-LAKA-WNETRZE', w=SIDE * .9, pts=[(7.4, 17.4), (8.0, 20.6), (7.6, 23.4), (6.8, 25.0)]),
    dict(id='P-HALINA', w=SIDE * .85, pts=[(7.6, 23.4), (9.4, 25.0), (10.7, 26.5)]),
    # Zagajnik i Oranżeria, dalej Wzgórze
    dict(id='P-NW', w=MAIN, pts=[GATES['G-SW'], (-7.6, .6), (-6.0, 6.0), (-4.8, 11.0), (-5.6, 15.4),
                                 (-7.4, 18.0)]),
    dict(id='P-ORANZERIA', w=SIDE * .9, pts=[(-7.4, 18.0), (-9.2, 20.4), (-10.0, 22.6)]),
    dict(id='P-WZGORZE', w=SIDE, pts=[(-15.4, 28.4), (-17.6, 31.0), (-20.0, 33.2), (-23.0, 34.6)]),
    dict(id='P-ZAGAJNIK-PETLA', w=SIDE * .9, pts=[(-7.4, 18.0), (-12.6, 18.6), (-15.6, 22.2), (-15.4, 28.4)]),
    # Bukiety i zagroda
    dict(id='P-BUKIETY', w=SIDE, pts=[(-6.4, 4.0), (-9.2, 4.6), (-11.4, 6.0)]),
    dict(id='P-ZAGRODA', w=SIDE, pts=[GATES['G-SE'], (-7.8, -9.0), (-10.4, -8.6)]),
    # Polana i sad
    dict(id='P-POLANA', w=SIDE, pts=[(-7.0, -9.4), (-6.8, -13.6), (-7.4, -17.4), (-8.0, -20.2)]),
    dict(id='P-SAD', w=SIDE, pts=[(-7.4, -17.4), (-4.6, -21.6), (-3.8, -27.0), (-5.6, -31.4), (-6.6, -35.0)]),
    # Pole, łowisko, przystań, młyn
    dict(id='P-POLE', w=MAIN, pts=[GATES['G-NE'], (5.4, -10.8), (6.6, -14.0), (6.8, -17.6)]),
    dict(id='P-LOWISKO', w=SIDE * .9, pts=[(6.8, -17.6), (9.4, -18.8), (12.0, -19.2), (14.0, -19.4)]),
    dict(id='P-PRZYSTAN', w=SIDE * .9, pts=[(6.8, -17.6), (7.6, -21.8), (8.0, -26.2), (7.2, -29.0)]),
    dict(id='P-MLYN', w=SIDE, pts=[(7.2, -29.0), (7.6, -33.4), (9.6, -37.4), (11.6, -41.8), (12.4, -45.4)]),
    # skrót: sad ↔ pole (pętla jak na zdjęciu)
    dict(id='P-SAD-POLE', w=SIDE * .9, pts=[(-3.8, -27.0), (-1.4, -29.6), (2.4, -30.2), (5.6, -29.6), (7.4, -28.4)], end_join=True),
]


def zone(zid):
    return next(z for z in ZONES if z['id'] == zid)


def place(pid):
    return next(p for p in PLACES if p['id'] == pid)


def core_outline(margin=2.4):
    """Polana rdzenia: zaokrąglony romb działki 20×20 z marginesem łąki (nie elipsa)."""
    import math
    import random
    rng = random.Random('r17:rdzen')
    top, right, bottom, left = (0, margin * .62), (10 + margin, -5), (0, -10 - margin * .62), (-10 - margin, -5)
    pts = []
    for a, b in ((top, right), (right, bottom), (bottom, left), (left, top)):
        for i in range(14):
            t = i / 14
            x, y = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
            bulge = math.sin(math.pi * t) * margin * .55 + rng.uniform(-.18, .18)
            cx, cy = x - CORE_C[0], y - CORE_C[1]
            ln = math.hypot(cx, cy * 2) or 1
            pts.append((x + cx / ln * bulge, y + cy * 2 / ln * bulge * .5))
    for _ in range(3):
        sm = []
        for i in range(len(pts)):
            p, q = pts[i], pts[(i + 1) % len(pts)]
            sm += [(.75 * p[0] + .25 * q[0], .75 * p[1] + .25 * q[1]), (.25 * p[0] + .75 * q[0], .25 * p[1] + .75 * q[1])]
        pts = sm
    return pts


def zone_outline(z):
    if z['kind'] == 'core':
        return core_outline()
    return blob(z['c'], z['rx'], z['ry'], 'r17:' + z['id'], wobble=z.get('wob', .07), n=60)


def path_curve(p, samples=10):
    return catmull(p['pts'], samples=samples)


def river_curve():
    return catmull(RIVER, samples=14)


# Polany północne przesunięte w górę (wypełniają kadr jak na zdjęciu).
DY_TOP = 3.0
_TOP_ZONES = {'LAKA', 'ZAGAJNIK'}
_TOP_PATHS_ALL = {'P-LAKA-WNETRZE', 'P-HALINA', 'P-ORANZERIA', 'P-ZAGAJNIK-PETLA', 'P-WZGORZE'}
_TOP_PATHS_TAIL = {'P-LAKA': 2, 'P-NW': 2}


def up(p):
    return (p[0], p[1] + DY_TOP)


for _z in ZONES:
    if _z['id'] in _TOP_ZONES:
        _z['c'] = up(_z['c'])
for _p in PLACES:
    if _p['zone'] in _TOP_ZONES:
        _p['c'] = up(_p['c'])
        _p['sign'] = up(_p['sign'])
for _p in PATHS:
    if _p['id'] in _TOP_PATHS_ALL:
        _p['pts'] = [up(q) for q in _p['pts']]
    elif _p['id'] in _TOP_PATHS_TAIL:
        n = _TOP_PATHS_TAIL[_p['id']]
        _p['pts'] = _p['pts'][:-n] + [up(q) for q in _p['pts'][-n:]]
for _e in EXITS:
    pass
