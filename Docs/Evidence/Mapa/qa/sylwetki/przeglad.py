"""Przegląd i zamrożenie fizycznych sylwetek iglaków 086, 050/051 i 052/053 (18.10.2026).

Uruchamiane z katalogu repo po zbudowaniu Library/MapaWork (segmentuj/buduj). Etykiety
po wycięciach liczone są BEZ reguły sylwetki.py (jak przed przeglądem), potem:
1. GrabCut (cv2.setRNGSeed(17), 8 iteracji) z nasionami: wnętrza segmentów drzewa
   (erozja 5 px, Lab b <= 140) i ręczny rdzeń pnia = pierwszy plan; cudze obiekty
   (poza segmentem mieszanym 207) i podłoże dalej niż 4 px od segmentów oraz ręczne
   wielokąty kamieni/brzegu = tło.
2. Domknięcie dziur, największa składowa, otwarcie 3x3.
3. Zewnętrzne AA obrysu: do 2 tekseli poza maską, ciemniejsze od lokalnego tła
   (pierścień 3–6 px) o > 10 luminancji, poza wielokątami tła.
4. 086: suma z 66 zatwierdzonymi texelami brzegu (obiekty.json, chronione_texele3).
Zapisuje Tools/Mapa/Sylwetki/*.png, Tools/Mapa/sylwetki.json i obrazy przeglądu tutaj.
"""
import hashlib
import json
import sys
from pathlib import Path
from unittest.mock import patch

import cv2
import numpy as np
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[5]
sys.path.insert(0, str(ROOT / 'Tools/Mapa'))
import buduj, sylwetka074, sylwetki, wyciecia  # noqa: E402
from common import SCALE, TOOLS, WORK, load_json  # noqa: E402

OUT = Path(__file__).resolve().parent
DRZEWA = {
    'drzewo-iglaste-086': {
        'roi3': [2470, 1770, 2770, 2120],
        'nasiona': ['drzewo-iglaste-086', 'drzewo-iglaste-089', 'drzewo-lisciaste-198'],
        'segmenty': ['drzewo-iglaste-086', 'drzewo-iglaste-089', 'drzewo-lisciaste-198'],
        'pien': [[2645, 1985], [2665, 1982], [2672, 2017], [2657, 2020]],
        'tlo': [[[2675, 1997], [2690, 1994], [2700, 1990], [2712, 1982], [2722, 1972], [2732, 1960], [2748, 1958],
                 [2748, 2052], [2688, 2052], [2684, 2030], [2683, 2022], [2673, 1999]],          # brzeg rzeki za pniem
                [[2703, 1837], [2716, 1829], [2740, 1808], [2765, 1808], [2765, 1925], [2730, 1925],
                 [2726, 1912], [2721, 1898], [2718, 1880], [2716, 1862], [2713, 1849]]],         # kamienie przy rzece
        'chronione': ['drzewo-lisciaste-198', 'drzewo-lisciaste-207'],
        'mieszane': ['drzewo-lisciaste-207'],   # dolne piętro i pień sosny + liście drzewa z przodu
        'opis': 'Iglak 086: korona 086/089/198 i pień z 207, bez liści drzewa z przodu (207), kamieni i brzegu rzeki.',
    },
    'drzewo-iglaste-050': {
        'roi3': [1150, 650, 1440, 1080],
        'nasiona': ['drzewo-iglaste-050', 'drzewo-iglaste-051', 'drzewo-lisciaste-082'],
        'segmenty': ['drzewo-iglaste-050', 'drzewo-iglaste-051'],
        'pien': [[1282, 975], [1310, 970], [1317, 1015], [1290, 1020]],
        'tlo': [],
        'opis': 'Iglak 050/051: czubek z liściastego 082, brzegi z 090 i pień z krzewów 107/115.',
    },
    'drzewo-iglaste-052': {
        'roi3': [990, 770, 1230, 1040],
        'nasiona': ['drzewo-iglaste-052', 'drzewo-iglaste-053'],
        'segmenty': ['drzewo-iglaste-052', 'drzewo-iglaste-053'],
        'pien': [[1110, 963], [1130, 963], [1139, 982], [1135, 989], [1103, 990], [1097, 984]],
        'tlo': [],
        'opis': 'Iglak 052/053: brzegi korony z 048/090/104 i pień z krzewów 104/107/114.',
    },
}


def wielokat(shape, poly, x0, y0):
    m = np.zeros(shape, np.uint8)
    cv2.fillPoly(m, [np.array(poly, np.int32) - [x0, y0]], 1)
    return m > 0


def grabcut(src, lab, ids, c):
    x0, y0 = c['roi3'][:2]
    seg = np.isin(lab, [ids[i] for i in c['nasiona']])
    tlo = np.zeros(lab.shape, bool)
    for poly in c['tlo']:
        tlo |= wielokat(lab.shape, poly, x0, y0)
    mask = np.full(lab.shape, cv2.GC_PR_BGD, np.uint8)
    mask[seg] = cv2.GC_PR_FGD
    b = cv2.cvtColor(src, cv2.COLOR_BGR2LAB)[..., 2].astype(np.int32)
    mask[seg & (ndimage.distance_transform_edt(seg) > 5) & (b <= 140)] = cv2.GC_FGD
    mieszane = np.isin(lab, [ids[i] for i in c.get('mieszane', [])])   # bez pewnego tła: GrabCut rozdziela
    mask[~seg & ~mieszane & (ndimage.distance_transform_edt(~seg) > 4)] = cv2.GC_BGD
    mask[wielokat(lab.shape, c['pien'], x0, y0)] = cv2.GC_FGD
    mask[tlo] = cv2.GC_BGD
    cv2.setRNGSeed(17)
    bgd, fgd = np.zeros((1, 65), np.float64), np.zeros((1, 65), np.float64)
    cv2.grabCut(src, mask, None, bgd, fgd, 8, cv2.GC_INIT_WITH_MASK)
    fg = ndimage.binary_fill_holes((mask == cv2.GC_FGD) | (mask == cv2.GC_PR_FGD))
    lab_c, n = ndimage.label(fg)
    if n > 1:
        fg = lab_c == 1 + int(np.argmax(ndimage.sum(fg, lab_c, range(1, n + 1))))
    fg = cv2.morphologyEx(fg.astype(np.uint8), cv2.MORPH_OPEN, np.ones((3, 3), np.uint8)).astype(bool)
    return ndimage.binary_fill_holes(fg), tlo


def aa(src, fg, tlo, prog=10.0):
    lum = (0.114 * src[..., 0] + 0.587 * src[..., 1] + 0.299 * src[..., 2]).astype(np.float32)
    dout = ndimage.distance_transform_edt(~fg)
    w = ((dout > 3) & (dout <= 6) & ~tlo).astype(np.float32)
    den = cv2.GaussianBlur(w, (0, 0), 3.0)
    tloj = cv2.GaussianBlur(lum * w, (0, 0), 3.0) / np.maximum(den, 1e-6)
    out = fg.copy()
    for _ in range(2):
        cand = (ndimage.distance_transform_edt(~out) <= 1.0) & ~out & ~tlo & (den > 0.05)
        sel = cand & ((tloj - lum) > prog)
        if not sel.any():
            break
        out |= sel
    return out


def main():
    img = buduj.upscaled_image()
    L = np.load(WORK / 'etykiety.npy')
    meta = sylwetka074.metadane(load_json(WORK / 'obiekty_seg.json'))
    przed = buduj.labels_2x(L)
    with patch.object(sylwetki, 'reguly', lambda: {}):
        Lz, _ = wyciecia.dopracuj(img, przed, meta, SCALE, np.load(WORK / 'podloze.npz'))
    ids = {o['id']: k for k, o in enumerate(meta, 1)}
    names = [''] + [o['id'] for o in meta]
    qa = load_json(TOOLS / 'obiekty.json')['wyciecia_qa']
    wynik, raport = {}, {}
    for name, c in DRZEWA.items():
        x0, y0, x1, y1 = c['roi3']
        src, lab = img[y0:y1, x0:x1], Lz[y0:y1, x0:x1]
        fg, tlo = grabcut(src, lab, ids, c)
        keep = aa(src, fg, tlo)
        for donor in c.get('chronione', []):
            for x, y in qa[donor]['chronione_texele3']:
                keep[y - y0, x - x0] = True
        raw = np.unique(przed[y0:y1, x0:x1][keep])
        dawcy = sorted(names[k] for k in raw if k and names[k] not in c['segmenty'])
        ys, xs = np.nonzero(keep)
        dol = ys >= ys.max() - 2
        podstawa = [round((x0 + float(xs[dol].mean()) - 1.0) / SCALE, 2), int(np.ceil((y0 + ys.max() + 1) / SCALE))]
        png = cv2.imencode('.png', keep.astype(np.uint8) * 255, [cv2.IMWRITE_PNG_COMPRESSION, 9])[1].tobytes()
        rel = f'Sylwetki/{name}.png'
        (TOOLS / rel).write_bytes(png)
        wynik[name] = {
            'opis': c['opis'], 'skala': SCALE, 'roi3': c['roi3'], 'maska': rel,
            'texele': int(keep.sum()), 'sha256_maska': hashlib.sha256(png).hexdigest(),
            'sha256_bgr_roi': hashlib.sha256(np.ascontiguousarray(src).tobytes()).hexdigest(),
            'segmenty': c['segmenty'], 'dawcy': dawcy, 'podstawa': podstawa,
            'obiekty': {i: list(meta[ids[i] - 1]['box']) for i in c['segmenty'] + dawcy},
        }
        wlasc = {names[k] or 'podloze': int(n) for k, n in zip(*np.unique(lab[keep], return_counts=True))}
        seg = np.isin(lab, [ids[i] for i in c['segmenty']])
        raport[name] = {'grabcut_texele': int(fg.sum()), 'aa_texele': int((keep & ~fg).sum()), 'texele': int(keep.sum()),
                        'wlasciciele_w_masce_przed': wlasc, 'segmenty_poza_maska_do_podloza': int((seg & ~keep).sum()),
                        'podstawa': podstawa, 'dawcy': dawcy}
        # Obrazy przeglądu 1:1 → x2: źródło, maska na magencie, kontur, zmiana właścicieli (zielone + / czerwone −).
        a = src.copy(); a[~keep] = (0.3 * a[~keep] + 0.7 * np.array([255, 0, 255])).astype(np.uint8)
        k3 = src.copy()
        cnt, _ = cv2.findContours(keep.astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
        cv2.drawContours(k3, cnt, -1, (255, 0, 255), 1)
        d = src.copy()
        d[keep & ~seg] = (0.4 * d[keep & ~seg] + 0.6 * np.array([0, 255, 0])).astype(np.uint8)
        d[seg & ~keep] = (0.4 * d[seg & ~keep] + 0.6 * np.array([0, 0, 255])).astype(np.uint8)
        cv2.imwrite(str(OUT / f'{name}-przeglad.png'),
                    cv2.resize(np.hstack([src, a, k3, d]), None, fx=2, fy=2, interpolation=cv2.INTER_NEAREST))
    (TOOLS / 'sylwetki.json').write_text(json.dumps(wynik, ensure_ascii=False, indent=1) + '\n', encoding='utf-8', newline='\r\n')
    (OUT / 'przeglad.json').write_text(json.dumps(raport, ensure_ascii=False, indent=1) + '\n', encoding='utf-8', newline='\r\n')
    print(json.dumps(raport, ensure_ascii=False, indent=1))


if __name__ == '__main__':
    main()
