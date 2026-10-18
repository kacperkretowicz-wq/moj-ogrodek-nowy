"""Fixture testu podłoża odsłanianego ruchem: prawdziwe ROI kępy 074/075 z płotem plot-8.

Uruchamiane jednorazowo z katalogu repo po buduj.py (etykiety po wycięciach liczone tak jak w buduj.main).
Zapisuje Tools/Mapa/Fixtures/podloze074.npz: źródło 3x, etykiety (zwarte numery), grupy kęp, maski klas 1x.
"""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[5] / 'Tools/Mapa'))
import buduj, kepy, sylwetka074, wyciecia  # noqa: E402
from common import SCALE, TOOLS, WORK, load_json, load_ref  # noqa: E402

Y0, Y1, X0, X1 = 1428, 1752, 1269, 1521   # wielokrotności 3 (maski klas 1x)

img = buduj.upscaled_image()
L = np.load(WORK / 'etykiety.npy')
meta = sylwetka074.metadane(load_json(WORK / 'obiekty_seg.json'))
gmask = np.load(WORK / 'podloze.npz')
Lz, _ = wyciecia.dopracuj(img, buduj.labels_2x(L), meta, SCALE, gmask)
czyste = Lz[SCALE // 2::SCALE, SCALE // 2::SCALE][:L.shape[0], :L.shape[1]].astype(np.int32)
grupy = buduj.grupy_etykiet(meta, kepy.grupuj(L, load_ref(), meta, czyste))
roi = Lz[Y0:Y1, X0:X1]
ids = np.unique(roi[roi > 0])
compact = np.zeros(roi.shape, np.int32)
for i, k in enumerate(ids, 1):
    compact[roi == k] = i
names = np.array([meta[k - 1]['id'] for k in ids])
_, grp = np.unique(grupy[ids], return_inverse=True)
np.savez_compressed(TOOLS / 'Fixtures/podloze074.npz', source=img[Y0:Y1, X0:X1], labels=compact,
                    grupy=np.r_[0, grp + 1].astype(np.int32), nazwy=names,
                    sciezka=gmask['sciezka'][Y0 // 3:Y1 // 3, X0 // 3:X1 // 3],
                    woda=gmask['woda'][Y0 // 3:Y1 // 3, X0 // 3:X1 // 3])
print(len(ids), 'etykiet;', dict(zip(names.tolist(), (grp + 1).tolist())))
