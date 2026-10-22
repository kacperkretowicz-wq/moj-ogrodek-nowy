"""Klatki marszu postaci 3D w stałym oknie kadru (lustro MapaPostac3D.Animuj, sim.py; prędkość jak MapaNpc.Krok).
Kropka = kostka (pełna: stopa podparta), krzyżyk = miejsce przyziemienia; czerwone lewa, niebieskie prawa.
Postać startuje przodem do kamery, więc marsz w górę kadru zaczyna się obrotem w miejscu.
python Tools/Postacie3D/podglad/kadry.py <id> <wysokość> <kierunek x,y> <wyjście.png> [start s] [co klatek] [liczba]"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from sim import *
from rend import render_swiat
from PIL import Image, ImageDraw

R = Path(__file__).resolve().parents[3] / 'Assets/Resources/Postacie3D'
id, wys = sys.argv[1], float(sys.argv[2]); d = np.array([float(x) for x in sys.argv[3].split(',')]); d /= np.linalg.norm(d)
out = sys.argv[4]
start = float(sys.argv[5]) if len(sys.argv) > 5 else 3.0; co = int(sys.argv[6]) if len(sys.argv) > 6 else 4
n = int(sys.argv[7]) if len(sys.argv) > 7 else 16
m = load(f'{R}/{id}/model.bytes'); tex = np.asarray(Image.open(f'{R}/{id}/atlas.png').convert('RGB')).astype(np.float32)
p = P3D(m, wys); DT = 1 / 60; poz = np.zeros(2); v = 0; kl = []; przyz = []; pod = [True, True]
for f in range(int((start + n * co * DT + .1) / DT)):
    vmax = min(.22, p.vn); vmax *= p.skala_predkosci(d, vmax) * p.gotowosc(d); v = float(mt(v, vmax, min(.22, p.vn) / .35 * DT))
    prev = poz.copy(); poz = poz + d * v * DT; p.animuj(v, poz - prev, DT, d); Mw = p.swiat(poz)
    for i, k in enumerate((FootL, FootR)):
        if p.st[i]['pod'] and not pod[i]: przyz.append((i, Mw[k][:2, 3].copy()))
        pod[i] = p.st[i]['pod']
    if f * DT >= start and len(kl) < n and (f - int(start / DT)) % co == 0:
        kl.append((p.skin(poz), m['N'] @ (Rx(-KAT) @ Ry(180 + p.kier)).T, poz.copy(),
                   [Mw[FootL][:3, 3].copy(), Mw[FootR][:3, 3].copy()], p.opad / p.L, [s['pod'] for s in p.st]))
cx = np.mean([k[2][0] for k in kl]); cy = np.mean([k[2][1] for k in kl]) - .02
sk = 560; W_, H_ = 150, 280; tiles = []
for j, (Vw, Nw, pz, stopy, op, pd) in enumerate(kl):
    im = Image.fromarray(render_swiat(Vw, Nw, m['UV'], m['W'], m['T'], tex, cx, cy, sk, size=(W_, H_))); dr = ImageDraw.Draw(im)
    px = lambda x, y: (W_ / 2 + (x - cx) * sk, H_ * 0.92 - (y - cy) * sk)
    for i, q in przyz:
        x, y = px(*q); col = (220, 40, 40) if i == 0 else (40, 90, 220); dr.line([x - 4, y, x + 4, y], fill=col); dr.line([x, y - 4, x, y + 4], fill=col)
    for i, (st, col) in enumerate(zip(stopy, [(220, 40, 40), (40, 90, 220)])):
        x, y = px(st[0], st[1]); dr.ellipse([x - 3, y - 3, x + 3, y + 3], fill=col if pd[i] else None, outline=col)
    dr.text((4, 4), f'{start + j * co / 60:.1f} s', fill=(0, 0, 0)); tiles.append(np.asarray(im))
rows = [np.concatenate(tiles[i:i + 8], 1) for i in range(0, len(tiles), 8)]
Image.fromarray(np.concatenate(rows, 0)).save(out)
