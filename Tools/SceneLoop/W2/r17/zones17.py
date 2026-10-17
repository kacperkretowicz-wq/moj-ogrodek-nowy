"""Wyposażenie polan W2 r17. Pozycje w świecie; wysokie obiekty z tyłu (wyższe Y),
niskie z przodu, nic na ścieżkach i nic przed tabliczkami."""
import copy
import math
import random

import design as D
from geo import blob, inverse, project

FLOWERS = ['r17-daisy-0', 'r17-tulip-0', 'r17-marigold-0', 'r17-bell-0', 'r17-smallwhite-0', 'r17-smallblue-0']
FLOWERS_BIG = ['r17-daisy-1', 'r17-tulip-1', 'r17-marigold-1', 'r17-bell-1']
MEADOW = ['r17-meadowcool-0', 'r17-meadowwarm-0', 'r17-meadowcool-1', 'r17-meadowwarm-1']
BUSH = ['r17-goldbush-0', 'r17-round-0', 'r17-flowering-0', 'r17-goldbush-1', 'r17-round-1', 'r17-flowering-1']
BLOOM = ['r17-flowering-1', 'r17-wildrose-0', 'r17-flshrub-0', 'r17-wildrose-1', 'r17-quince-0']
# Duże kępy kwiatów i kwitnące krzewy — w skali planszy czytają się jak plamy kwiatów na zdjęciu.
PATCH = ['r17-meadowcool-2', 'r17-meadowwarm-2', 'r17-meadowcool-3', 'r17-meadowwarm-3', 'r17-flowering-2',
         'r17-wildrose-2', 'r17-flshrub-2', 'r17-quince-2', 'r17-stonebed-1', 'r17-stonebedv-1']


def lot(L, pid):
    P = D.place(pid)
    return P, L.lot_from_place(P, P.get('lot') or ('R17-' + pid))


def inner(lotrec, pad):
    return (lotrec['x'] + pad, lotrec['y'] + pad, lotrec['x'] + lotrec['w'] - pad, lotrec['y'] + lotrec['h'] - pad)


def put(L, oid, rid, p, parent=None, role='wyposazenie', typ='dekoracja', radius=None, check=True, **extra):
    ex = dict(extra)
    if parent:
        ex['parent'] = parent
    o = L.add(oid, rid, p, typ=typ, role=role, deco='dzialka', radius=radius, extra=ex or None, check=check)
    if o is None:
        L.dropped.append(oid)
    return o


def move_base(L, oid, world, **extra):
    base = {o['id']: o for o in L.base['layout_ogrodu']['obiekty']}
    o = copy.deepcopy(base[oid])
    cx, cy = inverse(world)
    o['x'], o['y'] = round(cx - o['w'] / 2, 5), round(cy - o['h'] / 2, 5)
    o['sortowanie']['kotwica'] = [round(cx, 5), round(cy, 5)]
    o.update(extra)
    L.objects.append(o)
    L.ids.add(oid)
    L.grid.add(world[0], world[1], .5 if o['typ'] == 'budynek' else .3, oid)
    return o


def place_market(L):
    plaza = blob((11.6, 4.9), 4.4, 2.75, 'r17:plac', wobble=.05, n=48)
    L.surfaces['plaza'].append(plaza)
    note = 'plac targowy przy drodze ze wsi (most); z dala od domu'
    spots = {'S': (10.5, 6.75), 'TARG-sprzedawca': (11.7, 6.25), 'TARG-rezerwa': (13.25, 6.95),
             'TARG-skrzynka-1': (9.4, 5.0), 'TARG-skrzynka-2': (13.9, 5.3), 'TARG-nasiona': (10.45, 4.75),
             'TARG-kosz-1': (12.4, 4.9), 'TARG-kosz-2': (11.5, 3.6), 'TARG-donica-1': (7.9, 4.3),
             'TARG-donica-2': (12.9, 3.3), 'TARG-donica-wejscie': (8.95, 2.45), 'TARG-lawka': (9.95, 3.25)}
    base = {o['id']: o for o in L.base['layout_ogrodu']['obiekty']}
    lw, st = base['TARG-lawka'], base['TARG-stol']
    lx, ly = inverse(spots['TARG-lawka'])
    # stół przesunięty o ten sam wektor kratek co w r16 (ławka siedziskiem do blatu, L13)
    spots['TARG-stol'] = project((lx + (st['x'] + st['w'] / 2) - (lw['x'] + lw['w'] / 2),
                                  ly + (st['y'] + st['h'] / 2) - (lw['y'] + lw['h'] / 2)))
    for oid, world in spots.items():
        o = move_base(L, oid, world, strefa='TARG-W2', w2_r17=note)
        if oid == 'S':
            cx, cy = inverse(world)
            o['klient'] = o['podejscie'] = [round(cx, 5), round(cy + o['h'] / 2 + .55, 5)]
            o['rezerwacja_W4'].update(droga='P-WIES', dojscie='P-WIES', brama_klientow='G-NW')
            o['nota'] = 'Plac targowy przy drodze ze wsi (most) — klienci przychodzą od strony wsi.'
    put(L, 'TARG-R17-stoisko-3', 'r17-stall3-0', (14.6, 6.9), typ='budynek', role='wyposazenie_targu', radius=.55,
        strefa='TARG-W2', zablokowany=True, nazwa='stoisko z daszkiem')
    put(L, 'TARG-R17-stoisko-2', 'r17-stall2-0', (8.25, 5.85), typ='budynek', role='wyposazenie_targu', radius=.55,
        strefa='TARG-W2', zablokowany=True, nazwa='stoisko z daszkiem 2')
    put(L, 'TARG-R17-girlanda-1', 'r17-garland-0', (11.95, 7.45), role='wyposazenie_targu', radius=.25,
        strefa='TARG-W2')
    put(L, 'TARG-R17-girlanda-2', 'r17-bunting-0', (7.2, 6.4), role='wyposazenie_targu', radius=.25, strefa='TARG-W2')
    sign_t = move_base(L, 'TARG-lock', (8.15, 2.55), poziom_tabliczki=1, rejestr='r17-locksign-0', szerokosc_D=.52)
    sign_t.pop('podejscie', None)
    market = copy.deepcopy(L.base['strefa_targu'])
    market['wielokat'] = [[round(v, 5) for v in inverse(p)] for p in plaza] + [[round(v, 5) for v in inverse(plaza[0])]]
    market.update(poziom=1, dojscie='P-WIES', droga='P-WIES',
                  funkcja='Duży osobny plac targowy przy drodze ze wsi (za mostem); klienci przychodzą od wsi, '
                          'z dala od domu. Odblokowanie: stopień 1, 10 monet (decyzja 16.10 23:40).')
    market['wyposazenie'] = sorted(set(market['wyposazenie']) | {'TARG-R17-stoisko-3', 'TARG-R17-stoisko-2',
                                                                    'TARG-R17-girlanda-1', 'TARG-R17-girlanda-2'})
    L.market = market


def sign(L, sid, world, lo, poziom, tekst=None):
    extra = dict(zablokowany=True, poziom_tabliczki=poziom, nazwa='tabliczka lock sign')
    if tekst:
        extra['tekst_tabliczki'] = tekst
    put(L, sid, 'r17-locksign-0', world, lo['id'], role='tabliczka_lock_sign', radius=.3, check=False, **extra)
    L.bind_sign(lo, sid, poziom, tekst)


def place_laka(L, rng):
    P, lo = lot(L, 'LAKA-8')
    x0, y0, x1, y1 = inner(lo, .35)
    L.surfaces['dirt'].append([project(p) for p in [(x0 + 1.3, y0 + 1.3), (x1 - 1.3, y0 + 1.3), (x1 - 1.3, y1 - 1.3),
                                                    (x0 + 1.3, y1 - 1.3)]])
    L.fence_rect('R17-LAKA', lo['id'], x0, y0, x1, y1, gaps=[D.up((7.0, 17.7)), D.up((7.3, 18.3))])
    for i, p in enumerate([D.up((2.1, 18.7)), D.up((4.7, 19.3)), D.up((5.7, 17.7)), D.up((2.9, 17.3))]):
        put(L, f'R17-LAKA-snop-{i}', 'r17-sheaf-1' if i % 2 else 'r17-sheaf-0', p, lo['id'], role='snop_zboza')
    sign(L, 'R17-LAKA-lock', D.up((4.8, 15.3)), lo, 8)
    # Pasieka: ule w rzędzie, drzewa owocowe po bokach, kwietna łąka z przodu.
    P, lo = lot(L, 'PASIEKA')
    for i, p in enumerate([D.up((9.6, 21.0)), D.up((10.8, 21.45)), D.up((12.0, 21.7)), D.up((13.2, 21.5)), D.up((14.3, 21.0))]):
        put(L, f'R17-PASIEKA-ul-{i}', 'r17-hive-0', p, lo['id'], role='ul_pasieki', radius=.3, zablokowany=True)
    for i, (rid, p) in enumerate([('r17-apple-1', D.up((9.2, 23.5))), ('r17-cherry-1', D.up((14.9, 23.7))),
                                  ('r17-plum-0', D.up((15.5, 20.1))), ('r17-pear-0', D.up((12.0, 23.9)))]):
        put(L, f'R17-PASIEKA-drzewo-{i}', rid, p, lo['id'], role='drzewo_sadu', radius=.6)
    L.scatter('R17-PASIEKA-laka', MEADOW + FLOWERS_BIG, D.up((12.0, 19.3)), 3.2, .8, 12, rng, role='laka_kwiatowa',
              parent=lo['id'], min_r=.28)
    put(L, 'R17-PASIEKA-lawka', 'r17-bench-0', D.up((14.6, 18.9)), lo['id'], role='lawka')
    sign(L, 'R17-PASIEKA-lock', D.up((9.05, 18.2)), lo, 12)
    # Herbaciarnia: pergola, stoliki, latarnie, donice; łuk różany przy wejściu.
    P, lo = lot(L, 'HERBACIARNIA')
    put(L, 'R17-HERB-pergola', 'r17-pergola-0', D.up((2.4, 26.5)), lo['id'], typ='dekoracja', role='herbaciarnia', radius=.8,
        zablokowany=True)
    put(L, 'R17-HERB-stol-1', 'r17-teatable-0', (.5, 25.6), lo['id'], role='stol')
    put(L, 'R17-HERB-stol-2', 'r17-teatable-0', D.up((4.1, 25.3)), lo['id'], role='stol')
    for i, p in enumerate([(-.4, 26.9), D.up((5.3, 26.6))]):
        put(L, f'R17-HERB-latarnia-{i}', 'r17-lantern-0', p, lo['id'], role='latarnia')
    for i, p in enumerate([D.up((1.4, 24.7)), D.up((3.5, 24.4)), (-.9, 25.0)]):
        put(L, f'R17-HERB-donica-{i}', 'r17-plantersage-0' if i % 2 else 'r17-planter-0', p, lo['id'], role='donica')
    put(L, 'R17-HERB-luk', 'r17-rosearch-0', D.up((6.0, 25.6)), lo['id'], role='luk_rozany')
    sign(L, 'R17-HERB-lock', D.up((5.35, 23.25)), lo, 16)
    # Dom Haliny (sąsiadka) w głębi łąki, z ogródkiem.
    put(L, 'R17-HALINA-dom', 'r17-halina-0', D.up((11.8, 27.7)), typ='budynek', role='dom_sasiadki', radius=1.5,
        nazwa='Dom Haliny', opis='Sąsiadka i mentorka; jej łąka to parcela 2 (Łąka sąsiadki).')
    put(L, 'R17-HALINA-skrzynka', 'r17-mailbox-0', D.up((9.7, 25.7)), role='skrzynka')
    put(L, 'R17-HALINA-donica-1', 'r17-planter-0', D.up((10.7, 25.5)), role='donica')
    put(L, 'R17-HALINA-donica-2', 'r17-plantersage-0', D.up((13.9, 26.1)), role='donica')
    put(L, 'R17-HALINA-krzew', 'r17-wildrose-0', D.up((15.1, 27.2)), role='krzew')
    put(L, 'R17-HALINA-grusza', 'r17-pear-1', D.up((8.3, 28.3)), role='drzewo_ogrodu', radius=.6)
    L.scatter('R17-LAKA-kwiat', PATCH + FLOWERS_BIG, D.up((7.4, 21.6)), 7.6, 6.2, 18, rng, role='kwiaty', min_r=.3)
    L.scatter('R17-LAKA-krzew', BLOOM, D.up((7.4, 22.0)), 8.0, 6.6, 8, rng, role='krzew', min_r=.5)


def place_zagajnik(L, rng):
    P, lo = lot(L, 'ZAGAJNIK')
    big = [('r17-deciduous-2', D.up((-15.0, 27.6))), ('r17-goldtree-2', D.up((-12.6, 29.7))), ('r17-deciduous-2', D.up((-7.8, 29.5))),
           ('r17-goldtree-2', D.up((-4.9, 27.1))), ('r17-deciduous-1', D.up((-17.0, 25.0))), ('r17-goldtree-1', D.up((-4.2, 24.0)))]
    for i, (rid, p) in enumerate(big):
        put(L, f'R17-ZAGAJNIK-drzewo-{i}', rid, p, lo['id'], role='drzewo_zagajnika', radius=.8)
    sign(L, 'R17-ZAGAJNIK-lock', D.up((-5.0, 17.3)), lo, 19)
    P, lo2 = lot(L, 'ORANZERIA')
    put(L, 'R17-ORANZ-szklarnia', 'r17-conservatory-0', D.up((-10.5, 25.4)), lo2['id'], typ='dekoracja', role='oranzeria',
        radius=2.1, zablokowany=True)
    for i, (rid, p) in enumerate([('r17-stonebed-0', D.up((-13.5, 22.3))), ('r17-stonebedv-0', D.up((-11.9, 21.2))),
                                  ('r17-stonebed-0', D.up((-7.7, 21.1)))]):
        put(L, f'R17-ORANZ-rabata-{i}', rid, p, lo2['id'], role='kwietnik')
    put(L, 'R17-ORANZ-luk-1', 'r17-rosearch-0', D.up((-14.2, 24.2)), lo2['id'], role='luk_rozany')
    put(L, 'R17-ORANZ-luk-2', 'r17-rosearch-0', D.up((-6.6, 24.6)), lo2['id'], role='luk_rozany')
    put(L, 'R17-ORANZ-zegar', 'r17-sundial-0', D.up((-11.4, 23.0)), lo2['id'], role='zegar_sloneczny')
    for i, (rid, p) in enumerate([('r17-planter-0', D.up((-12.4, 23.7))), ('r17-plantersage-0', D.up((-8.8, 23.8))),
                                  ('r17-specimen-0', D.up((-13.2, 23.3)))]):
        put(L, f'R17-ORANZ-donica-{i}', rid, p, lo2['id'], role='donica')
    sign(L, 'R17-ORANZ-lock', D.up((-7.0, 22.35)), lo2, 45)
    L.scatter('R17-ZAGAJNIK-kwiat', PATCH + FLOWERS_BIG, D.up((-10.2, 21.2)), 6.4, 2.4, 18, rng, role='kwiaty',
              parent=lo['id'], min_r=.26)
    L.scatter('R17-ZAGAJNIK-krzew', BLOOM + BUSH, D.up((-9.6, 24.0)), 7.4, 5.8, 9, rng, role='krzew', min_r=.55)


def place_bukiety(L, rng):
    P, lo = lot(L, 'BUKIETY')
    x0, y0, x1, y1 = inner(lo, .35)
    L.fence_rect('X7-09', lo['id'], x0, y0, x1, y1, gaps=[(-11.6, 6.4), (-11.9, 7.0)])
    rows = ['r17-tulip-2', 'r17-daisy-2', 'r17-marigold-2', 'r17-bell-2', 'r17-tulip-2', 'r17-daisy-2', 'r17-marigold-2']
    nrow, ncol = 7, 9
    for r in range(nrow):
        ty = y0 + .8 + r * (y1 - y0 - 1.6) / (nrow - 1)
        for k in range(ncol):
            tx = x0 + .8 + k * (x1 - x0 - 1.6) / (ncol - 1)
            put(L, f'X7-09-rzad-{r}-{k}', rows[r], project((tx, ty)), lo['id'], role='kwiaty_pola', radius=.12)
    sign(L, 'X7-09-lock', (-10.6, 4.6), lo, 10)
    L.scatter('R17-BUKIETY-krzew', BLOOM, (-15.4, 8.0), 5.0, 3.6, 4, rng, role='krzew', min_r=.5)


def place_zagroda(L, rng):
    P, lo = lot(L, 'ZAGRODA')
    for oid, world in (('K', (-17.4, -7.2)), ('KR', (-13.8, -7.0)), ('OW', (-15.6, -8.7))):
        src = next(o for o in L.archived if o['id'] == oid)
        o = copy.deepcopy(src)
        cx, cy = inverse(world)
        o['x'], o['y'] = round(cx - o['w'] / 2, 5), round(cy - o['h'] / 2, 5)
        o['sortowanie']['kotwica'] = [round(cx, 5), round(cy, 5)]
        o.update(parent=lo['id'], zablokowany=True, typ='dekoracja', typ_docelowy='budynek',
                 w2_r17='zagroda poza rdzeniem: zwierzęta dopiero w T31 — „Wkrótce”')
        o.pop('podejscie', None)
        L.objects.append(o)
        L.ids.add(oid)
        L.grid.add(world[0], world[1], 1.1, oid)
    x0, y0, x1, y1 = inner(lo, .2)
    L.fence_rect('R17-ZAGRODA', lo['id'], x0, y0, x1, y1, gaps=[(-11.9, -7.7), (-12.1, -7.1)])
    for i, (rid, p) in enumerate([('r17-sheaf-1', (-18.7, -7.6)), ('r17-crate-0', (-13.7, -8.2)),
                                  ('r17-feeder-0', (-12.6, -7.6)), ('r17-sheaf-0', (-17.3, -8.3))]):
        put(L, f'R17-ZAGRODA-{i}', rid, p, lo['id'], role='wyposazenie_zagrody')
    sign(L, 'R17-ZAGRODA-lock', (-10.55, -9.95), lo, 0, 'Wkrótce')
    L.scatter('R17-ZAGRODA-krzew', BLOOM + BUSH, (-15.4, -7.6), 5.2, 3.8, 4, rng, role='krzew', min_r=.5)


def place_polana(L, rng):
    P, lo = lot(L, 'POLANA')
    for i, (rid, p) in enumerate([('r17-stone-2', (-14.2, -22.4)), ('r17-stonesage-2', (-8.8, -25.6)),
                                  ('r17-stone-1', (-12.6, -26.0)), ('r17-stone-0', (-13.4, -22.0)),
                                  ('r17-wildrose-1', (-15.6, -23.6)), ('r17-quince-1', (-7.6, -22.6)),
                                  ('r17-flshrub-1', (-12.4, -21.4)), ('r17-feeder-0', (-14.8, -25.0))]):
        put(L, f'R17-POLANA-{i}', rid, p, lo['id'], role='polana')
    put(L, 'R17-POLANA-lawka', 'r17-bench-0', (-11.0, -23.4), lo['id'], role='lawka')
    L.scatter('R17-POLANA-kwiat', ['r17-bell-1', 'r17-bell-2', 'r17-daisy-2', 'r17-meadowcool-2', 'r17-meadowcool-3',
                                   'r17-flowering-2', 'r17-wildrose-2'], (-11.2, -24.2), 5.6, 3.8, 22, rng,
              role='kwiaty', parent=lo['id'], min_r=.24)
    sign(L, 'R17-POLANA-lock', (-6.45, -19.65), lo, 20)


def place_pole(L, rng):
    P, lo = lot(L, 'POLE')
    x0, y0, x1, y1 = inner(lo, .3)
    rows = []
    n = 7
    for r in range(n):
        ty = y0 + 1.0 + r * (y1 - y0 - 2.0) / (n - 1)
        rows.append([project((x0 + .9, ty)), project((x1 - .9, ty))])
    L.surfaces['field_rows'].append(dict(rows=rows, width=.42))
    L.fence_rect('R17-POLE', lo['id'], x0, y0, x1, y1, gaps=[(5.2, -21.8), (5.8, -22.3)], sides='nwe')
    for i, p in enumerate([(-1.0, -23.3), (6.4, -24.9)]):
        put(L, f'R17-POLE-snop-{i}', 'r17-sheaf-1', p, lo['id'], role='snop_zboza')
    put(L, 'R17-POLE-skrzynka-0', 'r17-crate-0', (1.0, -26.2), lo['id'], role='skrzynia_zbiorow')
    sign(L, 'R17-POLE-lock', (5.15, -18.85), lo, 13)
    # Łowisko nad strumieniem
    P, lo = lot(L, 'LOWISKO')
    L.surfaces['shore'].append(blob((15.2, -19.9), 1.9, 1.4, 'r17:brzeg-lowisko', wobble=.1, n=32))
    L.surfaces['docks'].append(dict(a=(14.6, -19.55), b=(16.95, -20.2), w=.9, posts=True))
    L.surfaces['boats'].append(dict(c=(16.6, -21.25), ang=-12, scale=1.0))
    put(L, 'R17-LOWISKO-lawka', 'r17-bench-0', (12.0, -20.6), lo['id'], role='lawka')
    put(L, 'R17-LOWISKO-kosz', 'r17-basket-0', (13.4, -20.5), lo['id'], role='kosz')
    for i, p in enumerate([(15.6, -18.3), (15.3, -21.5), (14.6, -21.9)]):
        put(L, f'R17-LOWISKO-trzcina-{i}', 'r17-reeds-0', p, lo['id'], role='trzciny', radius=.2, check=False)
    sign(L, 'R17-LOWISKO-lock', (10.15, -17.75), lo, 5)
    # Przystań nad stawem
    P, lo = lot(L, 'PRZYSTAN')
    L.surfaces['shore'].append(blob((8.6, -30.2), 1.9, 1.3, 'r17:brzeg-przystan', wobble=.1, n=32))
    L.surfaces['docks'].append(dict(a=(8.0, -30.05), b=(11.8, -31.0), w=1.05, posts=True))
    L.surfaces['boats'].append(dict(c=(11.6, -32.15), ang=8, scale=1.1))
    L.surfaces['lilies'] += [(14.2, -29.4), (15.2, -31.6), (13.4, -32.2), (16.0, -30.0), (13.8, -28.6)]
    put(L, 'R17-PRZYSTAN-latarnia', 'r17-lantern-0', (8.25, -28.45), lo['id'], role='latarnia')
    put(L, 'R17-PRZYSTAN-lawka', 'r17-bench-0', (6.2, -31.5), lo['id'], role='lawka')
    for i, p in enumerate([(5.2, -30.6), (5.7, -31.0)]):
        put(L, f'R17-PRZYSTAN-skrzynia-{i}', 'r17-crate-0', p, lo['id'], role='skrzynia')
    sign(L, 'R17-PRZYSTAN-lock', (5.6, -28.2), lo, 24)
    L.scatter('R17-POLE-kwiat', PATCH + FLOWERS_BIG, (6.4, -24.6), 8.4, 6.4, 18, rng, role='kwiaty', min_r=.3)
    L.scatter('R17-POLE-krzew', BLOOM + BUSH, (6.4, -24.6), 8.4, 6.6, 8, rng, role='krzew', min_r=.55)


def place_sad(L, rng):
    P, lo = lot(L, 'SAD')
    cx, cy = inverse(P['c'])
    kinds = ['r17-apple-0', 'r17-pear-0', 'r17-plum-0', 'r17-cherry-1', 'r17-apple-1', 'r17-plum-1',
             'r17-pear-1', 'r17-cherry-0', 'r17-apple-0']
    k = 0
    for i in (-1, 0, 1):
        for j in (-1, 0, 1):
            put(L, f'X7-14-drzewo-{k}', kinds[k], project((cx + i * 2.9, cy + j * 2.9)), lo['id'], role='drzewo_sadu',
                radius=.6)
            k += 1
    put(L, 'X7-14-kosz', 'r17-basket-0', project((cx + 1.45, cy + 3.3)), lo['id'], role='kosz')
    put(L, 'X7-14-skrzynia', 'r17-crate-0', project((cx - 1.45, cy + 3.4)), lo['id'], role='skrzynia')
    x0, y0, x1, y1 = inner(lo, .2)
    L.fence_rect('X7-14', lo['id'], x0, y0, x1, y1, gaps=[(-6.6, -35.6), (-6.2, -36.2)], sides='ne')
    sign(L, 'X7-14-lock', (-8.25, -34.5), lo, 15)
    L.scatter('R17-SAD-kwiat', PATCH + FLOWERS_BIG, (-4.6, -39.6), 7.0, 4.4, 14, rng, role='kwiaty', min_r=.3)


def place_exits(L):
    put(L, 'R17-WYJSCIE-WIES', 'r17-waymarker-0', (21.25, 10.35), role='drogowskaz', radius=.3,
        nazwa='Drogowskaz: Okolica (wieś)', podejscie=list(inverse((21.8, 9.1))))
    put(L, 'R17-WYJSCIE-WZGORZE', 'r17-waymarker-0', (-20.6, 37.7), role='drogowskaz', radius=.3,
        nazwa='Drogowskaz: Wzgórze Wiatrakowe', podejscie=list(inverse((-20.0, 33.2))))
    put(L, 'R17-WYJSCIE-MLYN', 'r17-waymarker-0', (13.8, -44.9), role='drogowskaz', radius=.3,
        nazwa='Drogowskaz: Stary Młyn Wodny', podejscie=list(inverse((12.4, -45.4))))
    for zid, world, poziom, kid, name in [('WZGORZE', (-19.6, 34.5), 35, 'wzgorze', 'Wzgórze Wiatrakowe'),
                                          ('MLYN', (10.8, -44.6), 30, 'mlyn', 'Stary Młyn Wodny')]:
        P = dict(id=zid, zone=zid, nazwa=name, katalog=kid, poziom=poziom, c=world, hw=1.0, hh=.5)
        lo = L.lot_from_place(P, 'R17-' + zid)
        lo['renderowanie'] = 'miejsce_za_krawedzia_mapy'
        sign(L, 'R17-' + zid + '-lock', world, lo, poziom)


def place_core(L):
    """Rdzeń W1 bez zmian; kolejne pary rabat i tunel foliowy z tabliczkami; płot z przęseł."""
    for sid, bed, world, poziom, kid in [('R17-PARA-08-lock', 'A1', (1.425, -2.2125), 1, 'para-08'),
                                         ('R17-PARA-10-lock', 'R9', (-3.0, -6.8), 4, 'para-10')]:
        put(L, sid, 'r17-locksign-0', world, bed, role='tabliczka_pary', radius=.3, check=False, zablokowany=True,
            poziom_tabliczki=poziom, katalog_id=kid, nazwa='tabliczka pary rabat')
    gh = copy.deepcopy(next(o for o in L.base['w2_odlozone'] if o.get('id') == 'GH'))
    gh.update(rejestr='w2-2', zablokowany=True, stan_odblokowania='Soon', katalog_id='szklarnia-1',
              w2_r17='przywrócony: tunel foliowy jak na zdjęciu właściciela (strefa 5); zamknięty do poziomu 5')
    L.objects.append(gh)
    L.ids.add('GH')
    wx, wy = project((gh['x'] + gh['w'] / 2, gh['y'] + gh['h'] / 2))
    L.grid.add(wx, wy, 1.2, 'GH')
    put(L, 'R17-GH-lock', 'r17-locksign-0', (5.35, -6.2), 'GH', role='tabliczka_budynku', radius=.3, check=False,
        zablokowany=True, poziom_tabliczki=5, katalog_id='szklarnia-1', nazwa='tabliczka tunelu foliowego')
    gates = [(10, 0), (20, 12.7), (10, 20), (0, 12.7)]
    k = 0
    off = .2   # przęsła 0,2 kratki na zewnątrz linii granicy: ścieżki W1 biegną tuż przy niej (L4)
    for side in range(4):
        n = 14
        for j in range(n):
            t = .75 + j * 18.5 / (n - 1)
            on_line = [(t, 0), (20, t), (20 - t, 20), (0, 20 - t)][side]
            if any(math.dist(on_line, g) < 1.15 for g in gates):
                continue
            tile = [(t, -off), (20 + off, t), (20 - t, 20 + off), (-off, 20 - t)][side]
            rid = 'r17-fencex-0' if side in (0, 2) else 'r17-fencey-0'
            L.add(f'R17-PLOT-RDZEN-{k:03}', rid, project(tile), role='plot_rdzenia', deco='rdzen', radius=.15,
                  check=False, extra={'nazwa': 'przęsło płotu rdzenia', 'zastepuje': 'proceduralny płot W2'})
            k += 1
    # Ścieżki ogrodu W1 bez zmian, poza dojściami do zagród przeniesionych do „Wkrótce”.
    L.core_paths = []
    for p in L.base['layout_ogrodu']['sciezki']:
        if not all(-.6 <= q[0] <= 20.6 and -.6 <= q[1] <= 20.6 for q in p['punkty']) or p['id'] in ('P-coop', 'P-sheep'):
            continue
        p = copy.deepcopy(p)
        if p['id'] == 'P-rabbit':
            p['punkty'] = p['punkty'][:2]   # węzeł dla P7-V-dojscie zostaje; koniec przy dawnej zagrodzie znika
            p['w2_r17'] = 'skrócona: zagroda królików przeniesiona'
        L.core_paths.append(p)


def place_all(L):
    rng = random.Random('r17-strefy')
    L.dropped = []
    L.surfaces.setdefault('dirt', [])
    L.keep_core()
    place_core(L)
    place_market(L)
    place_laka(L, rng)
    place_zagajnik(L, rng)
    place_bukiety(L, rng)
    place_zagroda(L, rng)
    place_polana(L, rng)
    place_pole(L, rng)
    place_sad(L, rng)
    place_exits(L)
    if L.dropped:
        print('UWAGA: nie zmieściły się:', L.dropped)
