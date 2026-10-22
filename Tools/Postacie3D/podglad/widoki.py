"""Obrót co 45° postaci 3D (bez Unity): python Tools/Postacie3D/podglad/widoki.py <katalog z <id>/model.bytes,atlas.png> wyjscie.png [id,id]"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
import numpy as np
from PIL import Image
from m3d import load
from rend import render

src = sys.argv[1]; out = sys.argv[2]
ids = sys.argv[3].split(',') if len(sys.argv) > 3 else ['halina', 'basia', 'zdzislaw']
rows = []
for id in ids:
    m = load(f'{src}/{id}/model.bytes')
    tex = np.asarray(Image.open(f'{src}/{id}/atlas.png').convert('RGB')).astype(np.float32)
    rows.append(np.concatenate([render(m['V'], m['N'], m['UV'], m['W'], m['T'], tex, k, size=300) for k in range(0, 360, 45)], 1))
Image.fromarray(np.concatenate(rows, 0)).save(out)
