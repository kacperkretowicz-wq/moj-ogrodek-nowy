"""Jedna lokalna korekta własności fizycznego iglaka 074/075, po przeglądzie V5.

Nie rozszerza automatycznie masek. Jawny kontur 3x obejmuje koronę i pień,
które segmentacja rozdzieliła między 074, 075, płot i sąsiednią roślinność.
Źródłowe kolory pozostają nietknięte; etykiety wciąż są partycją obrazu.
"""
import hashlib
from functools import lru_cache

import cv2
import numpy as np

from common import TOOLS, load_json

TARGET = 'drzewo-iglaste-074'
SECOND = 'drzewo-iglaste-075'


@lru_cache(maxsize=1)
def kontur():
    r = load_json(TOOLS / 'sylwetka074.json')
    x0, y0, x1, y1 = [int(v * r['skala']) for v in r['box']]
    mask = np.zeros((y1 - y0, x1 - x0), np.uint8)
    cv2.fillPoly(mask, [np.array(r['poly3'], np.int32) - [x0, y0]], 1)
    return r, (x0, y0, x1, y1), mask.astype(bool)


def cudze(identifier, x0, y0, shape):
    """Teksele kadru (x0, y0, shape) wewnątrz konturu iglaka, gdy obiekt nie jest jego segmentem."""
    out = np.zeros(shape, bool)
    if identifier in (TARGET, SECOND):
        return out
    _, (rx0, ry0, rx1, ry1), keep = kontur()
    xa, ya, xb, yb = max(x0, rx0), max(y0, ry0), min(x0 + shape[1], rx1), min(y0 + shape[0], ry1)
    if xa < xb and ya < yb:
        out[ya - y0:yb - y0, xa - x0:xb - x0] = keep[ya - ry0:yb - ry0, xa - rx0:xb - rx0]
    return out


def przytnij_alfe(alpha, identifier, x0, y0):
    """Zamknij lokalny over/halo; żadna druga warstwa nie nosi kopii iglaka."""
    _, (rx0, ry0, rx1, ry1), keep = kontur()
    x1, y1 = x0 + alpha.shape[1], y0 + alpha.shape[0]
    xa, ya, xb, yb = max(x0, rx0), max(y0, ry0), min(x1, rx1), min(y1, ry1)
    pine = identifier in (TARGET, SECOND)
    if xa >= xb or ya >= yb:
        if pine:
            alpha[:] = 0
        return alpha
    local_keep = keep[ya - ry0:yb - ry0, xa - rx0:xb - rx0]
    local = alpha[ya - y0:yb - y0, xa - x0:xb - x0]
    if pine:
        clipped = np.zeros_like(alpha)
        clipped[ya - y0:yb - y0, xa - x0:xb - x0] = np.where(local_keep, local, 0)
        alpha[:] = clipped
    else:
        local[local_keep] = 0
    return alpha


def dane(meta, skala=3):
    """Guard identyfikatorów i boxów; małe syntetyczne mapy testowe pomija."""
    by_id = {o['id']: (k, o) for k, o in enumerate(meta, 1)}
    if TARGET not in by_id and SECOND not in by_id:
        return None
    r, bounds, keep = kontur()
    if skala != r['skala']:
        raise ValueError('Sylwetka 074 wymaga ponownego przeglądu przy innej skali')
    for identifier, box in r['obiekty'].items():
        if identifier not in by_id or list(by_id[identifier][1]['box']) != box:
            raise ValueError(f'Sylwetka 074: zmienił się obiekt lub box {identifier}')
    x0, y0, x1, y1 = bounds
    return r, by_id, (slice(y0, y1), slice(x0, x1)), keep


def popraw(img, przed, czyste, meta, skala):
    """Zmienia wyłącznie ROI i sprawdzone źródła pikseli; nie modyfikuje wejść."""
    d = dane(meta, skala)
    if d is None:
        return czyste, None
    r, ids, roi, keep = d
    if hashlib.sha256(np.ascontiguousarray(img[roi]).tobytes()).hexdigest() != r['sha256_bgr_roi']:
        raise ValueError('Sylwetka 074: zmieniło się źródło pikseli; wymagany przegląd')
    raw = przed[roi]
    allowed = [0] + [ids[i][0] for i in r['obiekty']]
    if np.any(keep & ~np.isin(raw, allowed)):
        raise ValueError('Sylwetka 074: nieoczekiwany właściciel źródłowych pikseli')
    target, second = ids[TARGET][0], ids[SECOND][0]
    out = czyste.copy()
    local = out[roi]
    local[np.isin(local, [target, second]) & ~keep] = 0
    # Zachowaj wewnętrzny segment 075; brakujące brzegi, dziura i pień trafiają do 074.
    local[keep] = np.where(raw[keep] == second, second, target)
    changed = out != czyste
    report = {'kontur_texele': int(keep.sum()), 'zmienione_texele': int(changed.sum()),
              'box': r['box'], 'podstawa': r['podstawa'],
              'dotkniete_etykiety': np.unique(np.r_[czyste[changed], out[changed]]).tolist()}
    return out, report


def przyjecia_poprawne(przed, czyste, meta, skala):
    """QA dopuszcza migrację tylko do jawnej sylwetki, z zachowaniem 075."""
    migration = (przed != czyste) & (czyste != 0)
    if not migration.any():
        return True
    d = dane(meta, skala)
    if d is None:
        return False
    r, ids, roi, keep = d
    target, second = ids[TARGET][0], ids[SECOND][0]
    local = migration[roi]
    expected = np.where(przed[roi] == second, second, target)
    permitted = keep & (czyste[roi] == expected) & np.isin(przed[roi], [0] + [ids[i][0] for i in r['obiekty']])
    return int(migration.sum()) == int((local & permitted).sum())


def metadane(meta):
    """Tylko 074/075 otrzymują wspólną stopę i sortowanie pełnego drzewa."""
    d = dane(meta)
    if d is None:
        return meta
    base = d[0]['podstawa']
    return [dict(o, podstawa=list(base)) if o['id'] in (TARGET, SECOND) else o for o in meta]


def biblioteka(img):
    """Ten sam zatwierdzony iglak dla kopii lasu; bez niezależnego GrabCut."""
    r, (x0, y0, x1, y1), keep = kontur()
    source = img[y0:y1, x0:x1]
    if hashlib.sha256(np.ascontiguousarray(source).tobytes()).hexdigest() != r['sha256_bgr_roi']:
        raise ValueError('Sylwetka 074: zmieniło się źródło biblioteki')
    y, x = np.nonzero(keep)
    xa, ya = max(0, int(x.min()) - 2), max(0, int(y.min()) - 2)
    xb, yb = min(keep.shape[1], int(x.max()) + 3), min(keep.shape[0], int(y.max()) + 3)
    rgba = np.dstack([source[ya:yb, xa:xb], keep[ya:yb, xa:xb].astype(np.uint8) * 255])
    rgba[rgba[..., 3] == 0, :3] = 0
    base_x, base_y = [v * r['skala'] for v in r['podstawa']]
    pivot = ((base_x - x0 - xa) / rgba.shape[1], 1 - (base_y - y0 - ya) / rgba.shape[0])
    return rgba, pivot
