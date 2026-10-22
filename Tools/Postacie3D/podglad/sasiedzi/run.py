"""Multi-NPC runs (Halina, Basia, Zdzisław on scene routes, neighbours on) with C# Kontroluj metric.
python run.py [seeds] [profile] [czas]"""
import sys, math
import numpy as np
from npc import swiat, POSTACIE


def profil(nazwa, rng):
    if nazwa == '60': return lambda f: 1 / 60
    if nazwa == '30': return lambda f: 1 / 30
    if nazwa == '144': return lambda f: 1 / 144
    if nazwa == 'load':   # scene load hitches, then jittery 25..60 fps with hitches
        def f(i):
            if i < 6: return .33
            if rng.random() < .03: return rng.uniform(.1, .33)
            return rng.uniform(1 / 60, 1 / 25)
        return f
    raise ValueError(nazwa)


def jedz(seed, prof='60', czas=20., ktore=(0, 1, 2), cs=True, verbose=False):
    rng = np.random.default_rng(seed); prng = np.random.default_rng(seed + 10_000)
    npcs = swiat(rng, ktore, cs)
    kl = profil(prof, prng); t = 0.; f = 0
    stat = {n.id: dict(chod=0, marsz=0, blok=0, minDist=9) for n in npcs}
    while t < czas:
        dt = kl(f); f += 1; t += dt
        for n in npcs: n.krok(dt)
        for n in npcs:
            st = stat[n.id]
            if n.Idzie: st['chod'] += 1; st['marsz'] += (not n.p3.kwm)
            for m in npcs:
                if m is not n: st['minDist'] = min(st['minDist'], float(np.hypot(*(m.poz - n.poz))))
    return npcs, stat


if __name__ == '__main__':
    seeds = range(int(sys.argv[1]) if len(sys.argv) > 1 else 20)
    prof = sys.argv[2] if len(sys.argv) > 2 else '60'
    czas = float(sys.argv[3]) if len(sys.argv) > 3 else 20.
    for sd in seeds:
        npcs, stat = jedz(sd, prof, czas)
        out = []
        for n in npcs:
            lim = n.p3.cyk * 0.58 * .03; st = stat[n.id]
            out.append(f"{n.id[:4]} slip {n.p3.Poslizg:.5f}{'!' if n.p3.Poslizg > lim else ' '} ({n.p3.Czyste:3d}) "
                       f"m {st['marsz']}/{st['chod']} blk {n.blok}/{n.blok2} dmin {st['minDist']:.2f}")
        print(f'seed {sd:3d} ' + ' | '.join(out))
        for n in npcs:
            if n.p3.Poslizg > n.p3.cyk * .58 * .03: print('      ', n.id, n.p3.Opis)
