#!/usr/bin/env python3
"""Biblioteka czystych drzew do ponownego użycia (las poza kadrem zdjęcia, nowe nasadzenia).

Drzewa wycina się z najmniej zasłoniętych egzemplarzy zdjęcia (ramki ręczne, 1x) metodą
GrabCut w 2x: tło = trawa/ścieżka wokół drzewa, obiekt = korona, pień, cień.
Wynik: Assets/Art/Mapa/Biblioteka/<nazwa>.png + WORK/biblioteka_drzew.json (pivot = podstawa pnia).
"""
import sys

import cv2
import numpy as np
import sylwetka074
import sylwetki

from common import ART, OBRAZ, SCALE, WORK, ensure, save_json

DRZEWA = [
    # nazwa, ramka [x0, y0, x1, y1] w pikselach zdjęcia
    ('swierk_01', (434, 486, 500, 576)),
    ('swierk_02', (216, 980, 277, 1074)),
    ('swierk_03', (608, 956, 660, 1030)),
    ('swierk_04', (258, 1194, 325, 1292)),
    ('swierk_05', (676, 1254, 730, 1326)),
    ('swierk_06', (801, 1314, 855, 1400)),
    ('swierk_07', (166, 1244, 215, 1310)),
    ('swierk_08', (598, 394, 636, 452)),
    ('drzewo_kwitnace_rozowe', (320, 1164, 400, 1246)),
    ('drzewo_kwitnace_biale', (562, 1034, 666, 1130)),
    ('jablon_01', (502, 1374, 600, 1457)),
    ('jablon_02', (756, 264, 836, 354)),
    ('drzewo_lisciaste_01', (610, 578, 654, 640)),
    ('drzewo_lisciaste_02', (648, 582, 700, 646)),
    ('drzewo_lisciaste_03', (10, 1246, 92, 1346)),
]


def wytnij(img2, box):
    x0, y0, x1, y1 = [v * SCALE for v in box]
    m = 10
    H, W = img2.shape[:2]
    X0, Y0, X1, Y1 = max(0, x0 - m), max(0, y0 - m), min(W, x1 + m), min(H, y1 + m)
    sub = np.ascontiguousarray(img2[Y0:Y1, X0:X1])
    gm = np.full(sub.shape[:2], cv2.GC_BGD, np.uint8)
    gm[y0 - Y0:y1 - Y0, x0 - X0:x1 - X0] = cv2.GC_PR_FGD
    # Środek ramki (korona i pień) — pewny obiekt.
    cx0, cx1 = x0 - X0 + (x1 - x0) // 3, x0 - X0 + 2 * (x1 - x0) // 3
    cy0, cy1 = y0 - Y0 + (y1 - y0) // 4, y0 - Y0 + 3 * (y1 - y0) // 4
    gm[cy0:cy1, cx0:cx1] = cv2.GC_FGD
    bgd, fgd = np.zeros((1, 65), np.float64), np.zeros((1, 65), np.float64)
    # GrabCut inicjalizuje GMM losowo; kazde wyciecie ma powtarzalny seed.
    cv2.setRNGSeed(17)
    cv2.grabCut(sub, gm, None, bgd, fgd, 8, cv2.GC_INIT_WITH_MASK)
    fg = ((gm == cv2.GC_FGD) | (gm == cv2.GC_PR_FGD)).astype(np.uint8)
    # Cienkie linie (żyłka wędki, druty płotu) nie należą do drzewa.
    fg = cv2.morphologyEx(fg, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (5, 5)))
    n, lbl, st, _ = cv2.connectedComponentsWithStats(fg, 8)
    if n > 1:
        fg = (lbl == 1 + int(np.argmax(st[1:, 4]))).astype(np.uint8)
    # Dziury w koronie (prześwity) — wypełnij.
    inv = 1 - fg
    n2, l2, s2, _ = cv2.connectedComponentsWithStats(inv, 4)
    for i in range(1, n2):
        xx, yy, ww, hh, aa = s2[i]
        if xx > 0 and yy > 0 and xx + ww < fg.shape[1] and yy + hh < fg.shape[0]:
            fg[l2 == i] = 1
    # Miękki brzeg 1 px.
    a = cv2.GaussianBlur(fg.astype(np.float32), (0, 0), 0.7)
    a = np.clip((a - 0.15) / 0.7, 0, 1)
    ys, xs = np.nonzero(fg)
    ty0, ty1, tx0, tx1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    rgba = np.dstack([sub, (a * 255).astype(np.uint8)])[max(0, ty0 - 2):ty1 + 2, max(0, tx0 - 2):tx1 + 2]
    rgba[rgba[..., 3] == 0, :3] = 0
    # Podstawa: środek dolnych 6% wysokości maski.
    hh = ty1 - ty0
    bottom = ys >= ty1 - max(3, int(0.06 * hh))
    bx = xs[bottom].mean() - max(0, tx0 - 2)
    by = ty1 - max(0, ty0 - 2)
    pivot = (float(bx / rgba.shape[1]), float(1 - by / rgba.shape[0]))
    return rgba, pivot


def main():
    img2 = cv2.imread(str(OBRAZ), cv2.IMREAD_COLOR)
    lib = ensure(ART / 'Biblioteka')
    out = []
    for name, box in DRZEWA:
        rgba, pivot = sylwetka074.biblioteka(img2) if name == 'swierk_01' else wytnij(img2, box)
        cv2.imwrite(str(lib / f'{name}.png'), rgba, [cv2.IMWRITE_PNG_COMPRESSION, 9])
        out.append({'nazwa': name, 'pivot': pivot, 'w': rgba.shape[1], 'h': rgba.shape[0],
                    'rodzaj': 'iglaste' if name.startswith('swierk') else 'lisciaste'})
        print(name, rgba.shape[1], rgba.shape[0], 'pivot %.2f %.2f' % pivot)
    # Zatwierdzone fizyczne sylwetki (sylwetki.py) — kolejne kompletne iglaki lasu.
    for tree in sylwetki.reguly():
        name = 'swierk_' + tree[-3:]
        rgba, pivot = sylwetki.biblioteka(img2, tree)
        cv2.imwrite(str(lib / f'{name}.png'), rgba, [cv2.IMWRITE_PNG_COMPRESSION, 9])
        out.append({'nazwa': name, 'pivot': pivot, 'w': rgba.shape[1], 'h': rgba.shape[0], 'rodzaj': 'iglaste'})
        print(name, rgba.shape[1], rgba.shape[0], 'pivot %.2f %.2f' % pivot)
    save_json(WORK / 'biblioteka_drzew.json', out)


if __name__ == '__main__':
    main()
