"""Podgląd segmentacji: obiekty kolorami, kontury, nazwy konstrukcji."""
import sys
import cv2
import numpy as np
from common import *

def main(out_prefix, z=2):
    im = load_ref(); H, W = im.shape[:2]
    L = np.load(WORK / 'etykiety.npy'); meta = load_json(WORK / 'obiekty_seg.json')
    rng = np.random.default_rng(7); cols = rng.integers(30, 255, (len(meta) + 1, 3)).astype(np.uint8); cols[0] = 0
    over = cols[L]
    vis = im.copy()
    m = L > 0
    vis[m] = (0.45 * im[m] + 0.55 * over[m]).astype(np.uint8)
    big = cv2.resize(vis, (W * z, H * z), interpolation=cv2.INTER_NEAREST)
    Lz = cv2.resize(L, (W * z, H * z), interpolation=cv2.INTER_NEAREST)
    edge = (cv2.morphologyEx(Lz.astype(np.float32), cv2.MORPH_GRADIENT, np.ones((3, 3))) > 0)
    big[edge] = (255, 255, 255)
    for k, o in enumerate(meta, start=1):
        if o['zrodlo'] != 'adnotacja':
            continue
        x0, y0 = o['box'][0] * z, o['box'][1] * z
        cv2.putText(big, o['id'], (x0, y0 + 12), cv2.FONT_HERSHEY_SIMPLEX, 0.42, (0, 0, 0), 3)
        cv2.putText(big, o['id'], (x0, y0 + 12), cv2.FONT_HERSHEY_SIMPLEX, 0.42, (255, 255, 255), 1)
    for i, (a, b) in enumerate([(0, 430), (400, 830), (800, 1230), (1200, 1672)]):
        cv2.imwrite(f'{out_prefix}{i}.png', big[a * z:b * z])

if __name__ == '__main__':
    main(sys.argv[1])
