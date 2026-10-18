"""Fixtures testu sylwetek: prawdziwe ROI iglaków 086 i 050 (źródło 3x, etykiety przed i po czyszczeniu).

Etykiety po wycięciach liczone BEZ reguły sylwetki.py (jak wejście funkcji popraw). Zapisuje
Tools/Mapa/Fixtures/sylwetki086_050.npz z oryginalnymi numerami etykiet i boxami obiektów ROI.
"""
import sys
from pathlib import Path
from unittest.mock import patch

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[5] / 'Tools/Mapa'))
import buduj, sylwetka074, sylwetki, wyciecia  # noqa: E402
from common import SCALE, TOOLS, WORK, load_json  # noqa: E402

img = buduj.upscaled_image()
L = np.load(WORK / 'etykiety.npy')
meta = sylwetka074.metadane(load_json(WORK / 'obiekty_seg.json'))
przed = buduj.labels_2x(L)
with patch.object(sylwetki, 'reguly', lambda: {}):
    czyste, _ = wyciecia.dopracuj(img, przed, meta, SCALE, np.load(WORK / 'podloze.npz'))
dane = {}
for name in ('drzewo-iglaste-086', 'drzewo-iglaste-050'):
    x0, y0, x1, y1 = load_json(TOOLS / 'sylwetki.json')[name]['roi3']
    tag = name[-3:]
    dane[f'src{tag}'] = img[y0:y1, x0:x1]
    dane[f'przed{tag}'] = przed[y0:y1, x0:x1].astype(np.int32)
    dane[f'czyste{tag}'] = czyste[y0:y1, x0:x1].astype(np.int32)
    ks = np.unique(np.r_[dane[f'przed{tag}'].ravel(), dane[f'czyste{tag}'].ravel()])
    ks = ks[ks > 0]
    dane[f'ids{tag}'] = np.array([meta[k - 1]['id'] for k in ks])
    dane[f'idx{tag}'] = ks.astype(np.int32)
    dane[f'box{tag}'] = np.array([meta[k - 1]['box'] for k in ks], np.int32)
np.savez_compressed(TOOLS / 'Fixtures/sylwetki086_050.npz', liczba=np.int32(len(meta)), **dane)
print({k: v.shape for k, v in dane.items()})
