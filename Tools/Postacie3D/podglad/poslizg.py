"""Poślizg podpartej stopy w kadrze (lustro MapaPostac3D.Animuj, sim.py; dawny model: stary.py).
python Tools/Postacie3D/podglad/poslizg.py [Assets/Resources/Postacie3D]"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from sim import *
from stary import Stary

R = sys.argv[1] if len(sys.argv) > 1 else str(Path(__file__).resolve().parents[3] / 'Assets/Resources/Postacie3D')
for klasa in (Stary, P3D):
    for id, wys in [('halina', .43), ('basia', .4), ('zdzislaw', .44)]:
        m = load(f'{R}/{id}/model.bytes')
        for nazwa, d in [('bok', (1, 0)), ('skos20', (1, .36)), ('skos45', (1, 1)), ('pion', (0, 1))]:
            p = klasa(m, wys); d = np.array(d, float); d /= np.linalg.norm(d)
            dt = 1 / 60; poz = np.zeros(2); v = 0; vmax = min(.22, p.vn); stance = [None, None]; slips = []
            for f in range(600):
                v = min(vmax, v + vmax / .35 * dt); prev = poz.copy(); poz = poz + d * v * dt
                p.animuj(v, poz - prev, dt); Mw = p.swiat(poz)
                for li, kf in enumerate([FootL, FootR]):
                    fp = Mw[kf][:2, 3]
                    if p.st[li]['pod'] and f > 120:
                        if stance[li] is None: stance[li] = [fp, 0]
                        stance[li][1] = max(stance[li][1], np.linalg.norm(fp - stance[li][0]))
                    elif stance[li] is not None:
                        slips.append(stance[li][1]); stance[li] = None
            print(f'{klasa.__name__:5s} {id:9s} {nazwa:7s} poślizg {max(slips):.4f} j. = {max(slips) / (p.cyk * B) * 100:.0f}% drogi w podparciu')
