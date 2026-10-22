#!/usr/bin/env python3
"""Raport zasłonięć postaci na trasach (17.10.2026): ile punktów tras NPC ma > 25% sylwetki zasłoniętej
przez obiekty rysowane przed postacią. Przelicza czyste wycięcia (jak buduj.py); sylwetka jak w zycie.py
(SYLWETKA, wzrost postaci w grze). Użycie z Tools/Mapa:
    PYTHONUTF8=1 python zaslony_tras.py
"""
import numpy as np, cv2, json
from common import WORK, SCALE, OBRAZ, load_json
import buduj, wyciecia, sylwetka074, sylwetki
from zycie import SYLWETKA
img = cv2.imread(str(OBRAZ)); L = np.load(WORK / 'etykiety.npy'); meta = wyciecia.metadane(sylwetki.metadane(sylwetka074.metadane(load_json(WORK / 'obiekty_seg.json'))))
Lz, _ = wyciecia.dopracuj(img, buduj.labels_2x(L), meta, SCALE, np.load(WORK / 'podloze.npz'))
rows = np.zeros(len(meta) + 1); typ = [''] + [m['typ'] for m in meta]; ids = [''] + [m['id'] for m in meta]
for k, m in enumerate(meta, 1): rows[k] = m['podstawa'][1] + (2000 if m.get('przod') else 0)
z = load_json(WORK / 'zycie.json')
for n in z['npc']:
    pts = np.array([[x * 100 + 470.5, 836 - y * 100] for x, y in n['trasa']])
    # zagęść trasę co 2 px
    dense = []
    for a, b in zip(pts[:-1], pts[1:]):
        d = np.linalg.norm(b - a); k = max(1, int(d / 2))
        for t in np.linspace(0, 1, k, endpoint=False): dense.append(a + (b - a) * t)
    dense.append(pts[-1]); dense = np.array(dense)
    zle = []
    for x, y in dense:
        x0, x1 = int((x - SYLWETKA[0] // 2) * SCALE), int((x + SYLWETKA[0] // 2) * SCALE)
        y0, y1 = int((y - SYLWETKA[1] + 1) * SCALE), int(y * SCALE)
        sub = Lz[max(0, y0):y1, max(0, x0):x1]
        front = (sub > 0) & (rows[sub] > y + 0.5)
        f = front.mean() if sub.size else 0
        if f > 0.25:
            ks, c = np.unique(sub[front], return_counts=True)
            zle.append((round(x), round(y), round(f, 2), ids[ks[np.argmax(c)]]))
    print(n['id'], 'punktów', len(dense), 'zasłonięte >25%:', len(zle))
    for z_ in zle[::max(1, len(zle) // 12)]: print('   ', z_)
