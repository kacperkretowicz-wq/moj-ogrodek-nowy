"""Fizyczne sylwetki kolejnych drzew po przeglądzie 18.10.2026 (wzorem sylwetka074).

Segmentacja SLIC dzieliła drzewo między obce kępy: czubek iglaka 050 należał do
liściastego 082, pnie 050/052 do krzewów 104/107, a kępa 086 woziła ze sobą
liście drzewa z przodu (207), kamienie i brzeg rzeki. Każda reguła to zamrożona
maska 3x (Sylwetki/*.png, wynik przeglądu) z guardami identyfikatorów, boxów,
skali, hashy źródła i maski. W masce piksele dostaje najbliższy segment drzewa,
segmenty drzewa poza maską wracają do podłoża, a dawcy zachowują resztę pikseli.
Kolory źródła pozostają nietknięte; etykiety wciąż są partycją obrazu.
"""
import hashlib
from functools import lru_cache

import cv2
import numpy as np
from scipy import ndimage

from common import TOOLS, load_json

PLIK = TOOLS / 'sylwetki.json'


@lru_cache(maxsize=1)
def reguly():
    out = {}
    for name, r in load_json(PLIK).items():
        path = TOOLS / r['maska']
        raw = path.read_bytes()
        if hashlib.sha256(raw).hexdigest() != r['sha256_maska']:
            raise ValueError(f'Sylwetka {name}: zmieniła się maska; wymagany przegląd')
        mask = cv2.imdecode(np.frombuffer(raw, np.uint8), cv2.IMREAD_GRAYSCALE) > 127
        x0, y0, x1, y1 = r['roi3']
        if mask.shape != (y1 - y0, x1 - x0) or int(mask.sum()) != r['texele']:
            raise ValueError(f'Sylwetka {name}: maska nie pasuje do ROI lub liczby texeli')
        out[name] = (r, mask)
    return out


def dane(meta, skala=3):
    """Reguły aktywne w tej segmentacji: (nazwa, reguła, maska, indeksy segmentów, indeksy dawców).

    Mapy testowe bez głównego segmentu reguły ją pomijają; częściowa zgodność
    (zmieniony obiekt lub box) wymaga przeglądu.
    """
    by_id = {o['id']: (k, o) for k, o in enumerate(meta, 1)}
    wynik = []
    for name, (r, mask) in reguly().items():
        if name not in by_id:
            continue
        if skala != r['skala']:
            raise ValueError(f'Sylwetka {name} wymaga ponownego przeglądu przy innej skali')
        for identifier, box in r['obiekty'].items():
            if identifier not in by_id or list(by_id[identifier][1]['box']) != box:
                raise ValueError(f'Sylwetka {name}: zmienił się obiekt lub box {identifier}')
        seg = [by_id[i][0] for i in r['segmenty']]
        don = [by_id[i][0] for i in r['dawcy']]
        wynik.append((name, r, mask, seg, don))
    return wynik


def popraw(img, przed, czyste, meta, skala):
    """Zmienia wyłącznie ROI sprawdzonych drzew; nie modyfikuje wejść."""
    out = czyste.copy()
    raport = {}
    for name, r, keep, seg, don in dane(meta, skala):
        x0, y0, x1, y1 = r['roi3']
        roi = (slice(y0, y1), slice(x0, x1))
        if hashlib.sha256(np.ascontiguousarray(img[roi]).tobytes()).hexdigest() != r['sha256_bgr_roi']:
            raise ValueError(f'Sylwetka {name}: zmieniło się źródło pikseli; wymagany przegląd')
        if np.any(keep & ~np.isin(przed[roi], [0] + seg + don)):
            raise ValueError(f'Sylwetka {name}: nieoczekiwany właściciel źródłowych pikseli')
        poza = np.isin(out, seg)
        poza[roi] = False
        if poza.any():
            raise ValueError(f'Sylwetka {name}: segment drzewa wychodzi poza ROI przeglądu')
        local = out[roi]
        before = local.copy()
        drzewo = np.isin(local, seg)
        if not (drzewo & keep).any():
            raise ValueError(f'Sylwetka {name}: brak segmentów drzewa w masce')
        # Najbliższy piksel segmentu drzewa wewnątrz maski wyznacza właściciela przyjętego piksela.
        _, (iy, ix) = ndimage.distance_transform_edt(~(drzewo & keep), return_indices=True)
        local[keep] = local[iy, ix][keep]
        local[drzewo & ~keep] = 0
        changed = local != before
        raport[name] = {'texele': int(keep.sum()), 'zmienione_texele': int(changed.sum()),
                        'roi3': r['roi3'], 'podstawa': r['podstawa'],
                        'dotkniete_etykiety': np.unique(np.r_[before[changed], local[changed]]).tolist()}
    return out, raport


def dozwolone(przed, czyste, meta, skala):
    """Maska migracji obiekt→obiekt dopuszczonych przez sylwetki (dla QA czyszczenia)."""
    ok = np.zeros(czyste.shape, bool)
    for name, r, keep, seg, don in dane(meta, skala):
        x0, y0, x1, y1 = r['roi3']
        roi = (slice(y0, y1), slice(x0, x1))
        permitted = keep & np.isin(czyste[roi], seg) & np.isin(przed[roi], [0] + seg + don)
        ok[roi] |= permitted
    return ok


def cudze(identifier, x0, y0, shape):
    """Teksele kadru (x0, y0, shape) wewnątrz zamrożonych sylwetek, których obiekt nie jest segmentem."""
    out = np.zeros(shape, bool)
    for name, (r, keep) in reguly().items():
        if identifier in r['segmenty']:
            continue
        rx0, ry0, rx1, ry1 = r['roi3']
        xa, ya, xb, yb = max(x0, rx0), max(y0, ry0), min(x0 + shape[1], rx1), min(y0 + shape[0], ry1)
        if xa < xb and ya < yb:
            out[ya - y0:yb - y0, xa - x0:xb - x0] |= keep[ya - ry0:yb - ry0, xa - rx0:xb - rx0]
    return out


def przytnij_alfe(alpha, identifier, x0, y0):
    """Segment drzewa nie wychodzi poza sylwetkę (bez over/halo); sąsiedzi nie noszą kopii drzewa."""
    x1, y1 = x0 + alpha.shape[1], y0 + alpha.shape[0]
    for name, (r, keep) in reguly().items():
        rx0, ry0, rx1, ry1 = r['roi3']
        xa, ya, xb, yb = max(x0, rx0), max(y0, ry0), min(x1, rx1), min(y1, ry1)
        own = identifier in r['segmenty']
        if xa >= xb or ya >= yb:
            if own:
                alpha[:] = 0
            continue
        local_keep = keep[ya - ry0:yb - ry0, xa - rx0:xb - rx0]
        local = alpha[ya - y0:yb - y0, xa - x0:xb - x0]
        if own:
            clipped = np.zeros_like(alpha)
            clipped[ya - y0:yb - y0, xa - x0:xb - x0] = np.where(local_keep, local, 0)
            alpha[:] = clipped
        else:
            local[local_keep] = 0
    return alpha


def metadane(meta):
    """Wszystkie segmenty drzewa dostają wspólną stopę pnia (sortowanie całego drzewa)."""
    stopy = {}
    for name, (r, _) in reguly().items():
        for identifier in r['segmenty']:
            stopy[identifier] = list(r['podstawa'])
    return [dict(o, podstawa=stopy[o['id']]) if o['id'] in stopy else o for o in meta]


def biblioteka(img, name):
    """Zatwierdzona sylwetka jako czyste drzewo lasu (jak sylwetka074.biblioteka; bez GrabCut)."""
    r, keep = reguly()[name]
    x0, y0, x1, y1 = r['roi3']
    source = img[y0:y1, x0:x1]
    if hashlib.sha256(np.ascontiguousarray(source).tobytes()).hexdigest() != r['sha256_bgr_roi']:
        raise ValueError(f'Sylwetka {name}: zmieniło się źródło biblioteki')
    y, x = np.nonzero(keep)
    xa, ya = max(0, int(x.min()) - 2), max(0, int(y.min()) - 2)
    xb, yb = min(keep.shape[1], int(x.max()) + 3), min(keep.shape[0], int(y.max()) + 3)
    rgba = np.dstack([source[ya:yb, xa:xb], keep[ya:yb, xa:xb].astype(np.uint8) * 255])
    rgba[rgba[..., 3] == 0, :3] = 0
    base_x, base_y = [v * r['skala'] for v in r['podstawa']]
    pivot = ((base_x + r['skala'] / 2 - x0 - xa) / rgba.shape[1], 1 - (base_y - y0 - ya) / rgba.shape[0])
    return rgba, pivot


def zamkniete(meta):
    """Indeksy etykiet segmentów każdego drzewa: jedna kępa wiatru, bez dołączania dawców i sąsiadów."""
    return [seg for _, _, _, seg, _ in dane(meta)]
