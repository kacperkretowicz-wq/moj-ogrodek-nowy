#!/usr/bin/env python3
"""Rozkład zdjęcia mapy na podłoże i obiekty (etykiety 1x).

Wynik (WORK):
  podloze.npz  — maski: sciezka, woda, trawa (bool, 1x)
  etykiety.npy — int32 1x: 0 = podłoże, k = obiekt k (indeks w obiekty_seg.json)
  obiekty_seg.json — lista obiektów: id, typ, kategoria, miejsce, box, podstawa, priorytet

Zasada: maski obiektów tworzą rozbicie (partycję) pikseli zdjęcia, więc złożenie
warstw w Unity odtwarza zdjęcie co do piksela niezależnie od kolejności rysowania.
"""
import sys

import cv2
import numpy as np
from skimage.morphology import reconstruction
from skimage.segmentation import slic

from common import TOOLS, WORK, ensure, load_json, load_ref, save_json

K = lambda r: cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * r + 1, 2 * r + 1))


def lab_dist(lab, rgb):
    c = cv2.cvtColor(np.uint8([[rgb[::-1]]]), cv2.COLOR_BGR2LAB).astype(np.float32)[0, 0]
    return np.sqrt(((lab - c) ** 2).sum(-1))


def keep_components(mask, min_area):
    n, lbl, st, _ = cv2.connectedComponentsWithStats(mask.astype(np.uint8), 8)
    ok = np.zeros(n, bool)
    ok[1:] = st[1:, 4] >= min_area
    return ok[lbl]


def ground_masks(im):
    hsv = cv2.cvtColor(im, cv2.COLOR_BGR2HSV).astype(np.int32)
    h, s, v = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    lab = cv2.cvtColor(im, cv2.COLOR_BGR2LAB).astype(np.float32)

    path = lab_dist(lab, (244, 188, 126)) < 22
    # Fugi bruku i rysy (1-2 px) domykamy; tabliczki w kolorze ścieżki to małe
    # oddzielne składowe — sieć dróg i piaszczyste działki są duże.
    path = cv2.morphologyEx(path.astype(np.uint8), cv2.MORPH_CLOSE, K(2)).astype(bool)
    # Duże składowe albo odcinki uciekające za krawędź mapy.
    n, lbl, st, _ = cv2.connectedComponentsWithStats(path.astype(np.uint8), 8)
    H, W = path.shape
    ok = np.zeros(n, bool)
    for i in range(1, n):
        x, y, w, h_, a = st[i]
        edge = x == 0 or y == 0 or x + w >= W or y + h_ >= H
        ok[i] = a >= 6000 or (edge and a >= 600)
    path = ok[lbl]
    # Zacienione fragmenty tej samej drogi: wzrost z luźniejszą tolerancją.
    loose = (lab_dist(lab, (244, 188, 126)) < 34) | path
    path = reconstruction(path.astype(np.uint8), loose.astype(np.uint8), method='dilation').astype(bool)
    # Jasna obwódka ścieżki należy do ścieżki (ciemniejsze drewno płotów/rabat — nie).
    tan = (h >= 8) & (h <= 22) & (s >= 60) & (s <= 150) & (v >= 170) & (v <= 240)
    near = cv2.dilate(path.astype(np.uint8), K(3)).astype(bool)
    path = path | (near & tan)

    water = (h >= 95) & (h <= 112) & (s > 110) & (v > 150)
    water = cv2.morphologyEx(water.astype(np.uint8), cv2.MORPH_CLOSE, K(2)).astype(bool)
    water = keep_components(water, 500)

    cand = (h >= 27) & (h <= 46) & (s > 90) & (v > 160)
    c8 = cv2.morphologyEx(cand.astype(np.uint8), cv2.MORPH_CLOSE, K(2))
    op = cv2.morphologyEx(c8, cv2.MORPH_OPEN, K(4))
    big = keep_components(op, 900)
    grass = cv2.dilate(big.astype(np.uint8), K(5)).astype(bool) & (c8 > 0)
    grass &= ~path & ~water
    return path, water, grass, hsv


def vegetation_like(hsv):
    h, s, v = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    return (h >= 30) & (h <= 84) & (s > 60) & (v > 40)


def fill_holes(fg, max_area):
    inv = (~fg).astype(np.uint8)
    n2, l2, s2, _ = cv2.connectedComponentsWithStats(inv, 4)
    fg = fg.copy()
    for i in range(1, n2):
        xx, yy, ww, hh, aa = s2[i]
        if xx > 0 and yy > 0 and xx + ww < fg.shape[1] and yy + hh < fg.shape[0] and aa < max_area:
            fg[l2 == i] = True
    return fg


def sign_mask(fg, box_w):
    """Deska = górny ciągły blok szerokich wierszy (wnętrze w kolorze ścieżki
    dołączone przez otoczkę), słupek = wąska kolumna pod deską."""
    ys, xs = np.nonzero(fg)
    if len(ys) == 0:
        return fg
    rows = {}
    for yy, xx in zip(ys, xs):
        lo, hi = rows.get(yy, (xx, xx))
        rows[yy] = (min(lo, xx), max(hi, xx))
    top = min(rows)
    wide = [yy for yy in sorted(rows) if rows[yy][1] - rows[yy][0] > 0.45 * box_w]
    if not wide:
        return fg
    run = [wide[0]]
    for yy in wide[1:]:
        if yy - run[-1] <= 3 and yy - run[0] < 0.72 * box_w:
            run.append(yy)
        else:
            break
    if run[0] - top > 0.3 * (max(rows) - top):
        return fg
    pts = [(rows[yy][0], yy) for yy in run] + [(rows[yy][1], yy) for yy in run]
    out = np.zeros(fg.shape, np.uint8)
    cv2.fillConvexPoly(out, cv2.convexHull(np.array(pts, np.int32)), 1)
    out = out.astype(bool)
    bottom = run[-1]
    below = [yy for yy in sorted(rows) if bottom < yy <= bottom + 6]
    if below:
        cx = np.median([xs[i] for i in range(len(xs)) if ys[i] in below])
        col = np.zeros(fg.shape, bool)
        c0, c1 = int(cx - 7), int(cx + 8)
        col[bottom:, max(0, c0):max(0, c1)] = True
        post = fg & col
        # Tylko składowa słupka dotykająca deski.
        n, lbl = cv2.connectedComponents((post | out).astype(np.uint8), connectivity=8)
        board_ids = np.unique(lbl[out])
        post &= np.isin(lbl, board_ids[board_ids > 0])
        out |= post
    return out


HULL_TYPES = {'szklarnia', 'oranzeria', 'tunel', 'stragan', 'altanka', 'kurnik', 'wiata', 'klatka',
              'rabata_kwiatowa', 'rabata_warzywna', 'pole_kwiatow', 'doniczka', 'ul', 'skrzynie', 'beczki'}
OPEN_TYPES = {'plot', 'ogrodzona_dzialka', 'pomost', 'most'}


def structure_mask(im, ground, veg, ob):
    """Maska konstrukcji bez GrabCut: podłożem w ramce jest tylko to podłoże,
    które łączy się z podłożem poza ramką; wnętrza zamknięte konturem (tablice,
    szyby, ramy rabat) należą do obiektu."""
    H, W = ground.shape
    x0, y0, x1, y1 = ob['box']
    m = 6
    X0, Y0, X1, Y1 = max(0, x0 - m), max(0, y0 - m), min(W, x1 + m), min(H, y1 + m)
    inner = np.zeros((Y1 - Y0, X1 - X0), bool)
    inner[y0 - Y0:y1 - Y0, x0 - X0:x1 - X0] = True
    g = ground[Y0:Y1, X0:X1]
    v = veg[Y0:Y1, X0:X1]
    n, lbl = cv2.connectedComponents(g.astype(np.uint8), connectivity=4)
    outside_ids = np.unique(lbl[~inner & g])
    g_ext = np.isin(lbl, outside_ids[outside_ids > 0])
    typ = ob['typ']
    if ob.get('poly'):
        # Ręczny kontur: obiekt = wnętrze wielokąta bez zewnętrznego podłoża i
        # bez roślinności przed nim (chyba że keep_green).
        poly = np.zeros(inner.shape, np.uint8)
        pts = np.array([[x - X0, y - Y0] for x, y in ob['poly']], np.int32)
        cv2.fillPoly(poly, [pts], 1)
        fg = poly.astype(bool)
        if not ob.get('z_podlozem'):
            fg &= ~g_ext
        if not ob.get('keep_green') and not ob.get('z_podlozem'):
            fg &= ~(v & ~g)
        fg = cv2.morphologyEx(fg.astype(np.uint8), cv2.MORPH_OPEN, K(1)).astype(bool)
        fg = fill_holes(fg, 600)
        out = np.zeros_like(ground)
        out[Y0:Y1, X0:X1] = fg
        return out
    nonveg = inner & ~g_ext & ~(v & ~g)
    nonveg = cv2.morphologyEx(nonveg.astype(np.uint8), cv2.MORPH_OPEN, K(1)).astype(bool)
    if nonveg.sum() < 8:
        return np.zeros_like(ground)
    if typ in OPEN_TYPES:
        fg = keep_components(nonveg, 10)
    else:
        n, lbl, st, _ = cv2.connectedComponentsWithStats(nonveg.astype(np.uint8), 8)
        main = 1 + int(np.argmax(st[1:, 4]))
        core = lbl == main
        halo = cv2.dilate(core.astype(np.uint8), K(4)).astype(bool)
        ids = [i for i in np.unique(lbl[halo & (lbl > 0)]) if st[i, 4] >= 8]
        fg = np.isin(lbl, ids)
        if typ in HULL_TYPES or ob.get('keep_green'):
            pts = cv2.findNonZero(fg.astype(np.uint8))
            hull = np.zeros(fg.shape, np.uint8)
            cv2.fillConvexPoly(hull, cv2.convexHull(pts), 1)
            fg = fg | (hull.astype(bool) & inner & ~g_ext)
        if typ in ('tabliczka', 'drogowskaz'):
            fg = sign_mask(fg, x1 - x0)
        if typ.startswith('rabata'):
            # Jasna krawędź ramy ma kolor bruku — dołącz pas 2 px wokół bryły.
            fg = fg | (cv2.dilate(fg.astype(np.uint8), K(2)).astype(bool) & inner)
        # Wypełnij dziury bryły (okna, szyby, cienie).
        fg = fill_holes(fg, 600)
    out = np.zeros_like(ground)
    out[Y0:Y1, X0:X1] = fg & inner
    return out


def classify_veg(px_bgr, px_hsv, near_water):
    h, s, v = px_hsv[:, 0].astype(int), px_hsv[:, 1].astype(int), px_hsv[:, 2].astype(int)
    n = max(1, len(h))
    red = ((h <= 6) | (h >= 172)) & (s > 120) & (v > 120)
    pink = (h >= 140) & (h <= 171) & (s > 40) & (v > 150)
    white = (s < 45) & (v > 200)
    purple = (h >= 120) & (h < 140) & (s > 40) & (v > 120)
    grey = (s < 40) & (v > 90) & (v <= 200)
    yellow = (h >= 18) & (h <= 30) & (s > 120) & (v > 180)
    teal = (h >= 60) & (h <= 85) & (s > 60)
    green = (h >= 30) & (h < 60) & (s > 60)
    f = lambda a: a.sum() / n
    if f(grey) > 0.45:
        return 'kamien'
    if f(red) > 0.035:
        return 'jablon'
    if near_water and f(green) > 0.5:
        return 'trzcina'
    if f(pink) + f(white) + f(purple) + f(yellow) > 0.18:
        return 'krzew_kwitnacy'
    if f(teal) > 0.45:
        return 'drzewo_iglaste'
    return 'drzewo_lisciaste'


def main():
    ensure(WORK)
    im = load_ref()
    H, W = im.shape[:2]
    path, water, grass, hsv = ground_masks(im)
    ground = path | water | grass
    veg = vegetation_like(hsv)
    spec = load_json(TOOLS / 'obiekty.json')
    obs = spec['obiekty']

    # 1) Konstrukcje.
    masks = []
    for ob in obs:
        mk = structure_mask(im, ground, veg, ob)
        masks.append(mk)
        print(f"{ob['id']:22s} {int(mk.sum()):6d} px", flush=True)

    # 2) Rozstrzygnięcie nakładania: tabliczki/drogowskazy z przodu, potem podstawa niżej = bliżej.
    def base_y(i):
        ys = np.nonzero(masks[i])[0]
        return int(ys.max()) if len(ys) else obs[i]['box'][3]
    def rank(i):
        o = obs[i]
        warstwa = 2 if o.get('przod') else (0 if o['typ'] in OPEN_TYPES else 1)
        return (warstwa, base_y(i))
    order = sorted(range(len(obs)), key=rank, reverse=True)
    labels = np.zeros((H, W), np.int32)
    meta = []
    for i in order:
        free = masks[i] & (labels == 0)
        if free.sum() == 0:
            print('PUSTY', obs[i]['id'], file=sys.stderr)
            continue
        meta.append(dict(obs[i], kategoria=obs[i]['typ'], zrodlo='adnotacja'))
        labels[free] = len(meta)
    # Podłoże pod konstrukcją z adnotacji (np. piasek działki) pozostaje podłożem.
    struct_any = labels > 0

    # 3) Roślinność i drobne elementy: wszystko, co nie jest podłożem ani konstrukcją.
    rest = ~ground & ~struct_any
    # Cienkie pasy (obwódki dróg, rysy trawy) zostają w podłożu jako piksele zdjęcia.
    rest = cv2.morphologyEx(rest.astype(np.uint8), cv2.MORPH_OPEN, K(2)).astype(bool)
    rest = keep_components(rest, 60)
    area = int(rest.sum())
    nseg = max(50, area // 900)
    seg = slic(im[..., ::-1], n_segments=nseg, compactness=9, sigma=0.8, mask=rest, start_label=1)
    # Scal maleńkie segmenty z sąsiadem o najdłuższej wspólnej granicy.
    for _ in range(3):
        ids, cnt = np.unique(seg[seg > 0], return_counts=True)
        small = ids[cnt < 160]
        if len(small) == 0:
            break
        for sid in small:
            m = seg == sid
            ring = cv2.dilate(m.astype(np.uint8), K(1)).astype(bool) & ~m
            nb = seg[ring]
            nb = nb[nb > 0]
            if len(nb):
                vals, c = np.unique(nb, return_counts=True)
                seg[m] = vals[np.argmax(c)]
    # Każdy segment rozbij na spójne kawałki; okruchy wracają do podłoża.
    pieces = np.zeros_like(seg)
    nxt = 1
    for sid in np.unique(seg[seg > 0]):
        n, lbl, st, _ = cv2.connectedComponentsWithStats((seg == sid).astype(np.uint8), 8)
        for i in range(1, n):
            if st[i, 4] >= 60:
                pieces[lbl == i] = nxt
                nxt += 1
    seg = pieces
    water_near = cv2.dilate(water.astype(np.uint8), K(14)).astype(bool)
    counters = {}
    for sid in np.unique(seg[seg > 0]):
        m = seg == sid
        ys, xs = np.nonzero(m)
        kat = classify_veg(im[m], hsv[m], bool(water_near[m].mean() > 0.3))
        counters[kat] = counters.get(kat, 0) + 1
        meta.append({
            'id': f'{kat.replace("_", "-")}-{counters[kat]:03d}',
            'typ': kat, 'kategoria': kat, 'miejsce': 'las', 'zrodlo': 'segmentacja',
            'box': [int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1],
        })
        labels[m] = len(meta)

    # 4) Przypisz miejsce roślinności wg najbliższej konstrukcji z tym samym obszarem (polana).
    centers = [(np.mean(o['box'][0::2]), np.mean(o['box'][1::2]), o['miejsce']) for o in meta if o['zrodlo'] == 'adnotacja' and o['miejsce'] not in ('las',)]
    for o in meta:
        if o['zrodlo'] != 'segmentacja':
            continue
        cx, cy = np.mean(o['box'][0::2]), np.mean(o['box'][1::2])
        best = min(centers, key=lambda c: (c[0] - cx) ** 2 + (c[1] - cy) ** 2)
        if (best[0] - cx) ** 2 + (best[1] - cy) ** 2 < 70 ** 2:
            o['miejsce'] = best[2]

    for k, o in enumerate(meta, start=1):
        ys, xs = np.nonzero(labels == k)
        o['box'] = [int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1]
        o['px'] = int(len(xs))
        # Podstawa (pivot): środek dolnej części maski.
        bottom = ys >= ys.max() - max(2, (ys.max() - ys.min()) // 8)
        o['podstawa'] = [round(float(xs[bottom].mean()), 2), int(ys.max()) + 1]
    np.save(WORK / 'etykiety.npy', labels)
    np.savez_compressed(WORK / 'podloze.npz', sciezka=path, woda=water, trawa=grass)
    save_json(WORK / 'obiekty_seg.json', meta)
    print('obiekty:', len(meta), 'roślinność:', counters, 'podłoże %.1f%%' % (100 * (labels == 0).mean()))


if __name__ == '__main__':
    main()
