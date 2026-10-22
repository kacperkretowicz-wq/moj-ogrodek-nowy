#!/usr/bin/env python3
"""Model chodu v2 (krok 3 planu szkieletu, 20.10.2026) na prawdziwych punktach riga (dane/rig-data.json).

Ten sam algorytm co MapaNpcSzkielet po zmianie, w pikselach grafiki A5 (Y w górę), 60 FPS, chód poziomy:
- faza z przebytej drogi, długość cyklu S = 2*Wysieg*L/Podparcie, prędkość naturalna = S*Kadencja/2;
- podparta stopa stoi w świecie, stopa w wymachu ląduje w przewidzianym punkcie: kostka +S*Podparcie/2
  przed biodrem w chwili przyziemienia (punkt neutralny = kostka pod biodrem, nie spoczynkowe ugięcie grafiki);
- miednica jak odwrócone wahadło: opuszcza się tylko tyle, ile trzeba, by podparte stopy były w zasięgu
  Zasieg*L (opadanie natychmiast, wznoszenie z ograniczoną prędkością); od Ladowanie wymachu zapowiada
  lądowanie, a do Puszczanie trzyma odrywaną stopę w zasięgu IK (ZasiegWymachu);
- IK dwóch odcinków jak MapaNpcSkora.Kolano (strona +1).
To przybliżenie (bez Animatora, ramion, postoju i zwrotów), nie wynik z Unity. Wynik: dane/gait-v2.json.
Parametry z linii poleceń, np. `python3 -I gait_v2.py Wysieg=.42 Kadencja=2.2` (bez zapisu pliku)."""
import json, math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
d = json.load(open(os.path.join(HERE, 'dane', 'rig-data.json')))
MAP = {'halina': 0.27, 'basia': 0.25, 'zdzislaw': 0.28}  # MapaOgrodu.unity wysokosc


def P(px): return (px[0] - 80.0, 160.0 - px[1])
def sub(a, b): return (a[0] - b[0], a[1] - b[1])
def add(a, b): return (a[0] + b[0], a[1] + b[1])
def mul(a, k): return (a[0] * k, a[1] * k)
def mag(a): return math.hypot(a[0], a[1])
def rot(v, ang):
    c, s = math.cos(ang), math.sin(ang); return (v[0] * c - v[1] * s, v[0] * s + v[1] * c)
def smooth(t): t = max(0., min(1., t)); return t * t * (3 - 2 * t)
def sa(a, b): return math.atan2(a[0] * b[1] - a[1] * b[0], a[0] * b[0] + a[1] * b[1])


def kolano(cel, udo, pod):
    dist = max(1e-6, mag(cel)); o = mul(cel, 1 / dist)
    x = max(-udo, min(udo, (udo * udo - pod * pod + dist * dist) / (2 * dist)))
    y = math.sqrt(max(0., udo * udo - x * x))
    return add(mul(o, x), mul((-o[1], o[0]), y))


def H_px(n):
    ys0, ys1 = 1e9, -1e9
    for rel in n['skinnedRenderers']:
        node = next(x for x in n['nodes'] if x['path'] == rel)
        bb = next(c for c in node['components'] if c['type'] == 'SpriteRenderer')['sprite']['opaqueBBoxInRect_topLeft']
        ys0 = min(ys0, bb[1]); ys1 = max(ys1, bb[3])
    return ys1 - ys0 + 1


def simulate(prof, Zasieg=.99, Wysieg=.38, Podparcie=.58, Kadencja=2.1, Uniesienie=.06, Wznoszenie=1.2, Ladowanie=.85, ZasiegWymachu=.995, Puszczanie=.3,
             seconds=8.0, fps=60, speed=None, kolysanie=.8):
    n = d['npcs'][prof]; A = n['anchors']; H = H_px(n)
    legs = {}
    for s in 'LR':
        hip, knee, ank, con = (P(A[k + s]['pixel']) for k in ('Hip', 'Knee', 'AnkleFoot', 'Contact'))
        legs[s] = dict(hip0=hip, a=mag(sub(knee, hip)), b=mag(sub(ank, knee)), stawSp=sub(knee, hip),
                       koniecSp=sub(ank, knee), kontakt=sub(con, ank), L=mag(sub(ank, hip)), con0=con,
                       podp=True, kotX=con[0], startX=con[0], hStart=0., pLift=0., early=0,
                       # neutralny punkt stopy w chodzie: kostka pod biodrem (nie spoczynkowe ugięcie grafiki)
                       neutral=hip[0] - ank[0])
    pel0 = mul(add(legs['L']['hip0'], legs['R']['hip0']), .5)
    Lavg = (legs['L']['L'] + legs['R']['L']) * .5
    S = 2 * Wysieg * Lavg / Podparcie
    vnat = S * Kadencja / 2
    v = vnat if speed is None else speed
    dt = 1 / fps; root = 0.; dyst = 0.; opad = 0.
    st = dict(both=0, frames=0, td=0, maxKneeSwing=0., maxKneeStance=0., minOpad=0., maxOpad=-9., clamp=0, early=0,
              anchorErr=0., stance={'L': 0, 'R': 0})
    # start: L w połowie wymachu, R w połowie podparcia (jak synchronizacja po ruszeniu z miejsca)
    dyst = (Podparcie / 2 + .5) * S  # faza L = .79
    legs['L'].update(podp=False, startX=legs['L']['con0'][0], pLift=(dyst / S) % 1, hStart=0.)
    for f in range(int(seconds * fps)):
        root += v * dt; dyst += v * dt
        faza = (dyst / S) % 1
        rytm = math.sin(2 * math.pi * faza)
        pang = math.radians(rytm * kolysanie)
        targets = {}
        for s, ph in (('L', faza), ('R', (faza + .5) % 1)):
            g = legs[s]
            restX = g['con0'][0] + root; ground = g['con0'][1]
            if g['podp'] and ph >= Podparcie:
                other = legs['R' if s == 'L' else 'L']
                if other['podp']:
                    g.update(podp=False, startX=g['kotX'], pLift=ph, hStart=0.)
            elif not g['podp'] and ph < g['pLift'] - .5:  # zawinięcie fazy = przyziemienie
                g['podp'] = True; g['kotX'] = g['landX']; st['td'] += 1
            if g['podp']:
                tx, ty, sw = g['kotX'], ground, None
            else:
                u = max(0., min(1., ((ph - g['pLift']) % 1) / max(1e-6, 1 - g['pLift'])))
                g['zostalo'] = (1 - ph) % 1 * S
                g['landX'] = restX + g['neutral'] + g['zostalo'] + S * Podparcie / 2
                s_ = smooth(u)
                tx = g['startX'] + (g['landX'] - g['startX']) * s_
                lift = Uniesienie * g['L']
                ty = ground + max((1 - u) * g['hStart'], math.sin(math.pi * u) * lift)
                sw = u
            targets[s] = (tx, ty, sw)
        # miednica: biodra po obrocie kołysania
        pel = (pel0[0] + root, pel0[1])
        hips = {s: add(pel, rot(sub(legs[s]['hip0'], pel0), pang)) for s in 'LR'}
        cel = 0.
        for s in 'LR':
            g = legs[s]; tx, ty, sw = targets[s]
            ank = (tx - g['kontakt'][0], ty - g['kontakt'][1])
            rho = Zasieg * g['L']
            if sw is None:
                dx = ank[0] - hips[s][0]; dy = hips[s][1] - ank[1]
                dl = math.sqrt(max(0., rho * rho - dx * dx)) - dy if abs(dx) < rho else -dy
                cel = min(cel, dl)
            else:
                # lądowanie względem biodra w chwili przyziemienia (biodro przejdzie jeszcze (1-faza)*S)
                lx = g['landX'] - g['kontakt'][0] - g['zostalo']; ly = g['con0'][1] - g['kontakt'][1]
                dx = lx - hips[s][0]; dy = hips[s][1] - ly
                dl = math.sqrt(max(0., rho * rho - dx * dx)) - dy if abs(dx) < rho else -dy
                cel = min(cel, smooth((sw - Ladowanie) / (1 - Ladowanie)) * dl)
                # początek wymachu w zasięgu IK (bez ściągania stopy do biodra po oderwaniu), potem stopa sięga sama
                rs = ZasiegWymachu * (g['a'] + g['b'])
                dx = ank[0] - hips[s][0]; dy = hips[s][1] - ank[1]
                dl = math.sqrt(max(0., rs * rs - dx * dx)) - dy if abs(dx) < rs else -dy
                cel = min(cel, (1 - smooth((sw - Puszczanie) / Puszczanie)) * dl)
        opad = cel if cel < opad else min(cel, opad + Wznoszenie * Lavg * dt)
        frames_ok = f > fps
        air = 0
        for s in 'LR':
            g = legs[s]; tx, ty, sw = targets[s]
            hip = (hips[s][0], hips[s][1] + opad)
            ank = (tx - g['kontakt'][0], ty - g['kontakt'][1])
            lok = rot(sub(ank, hip), -pang)
            dl_ = g['a'] + g['b']
            mind = math.sqrt(g['a'] ** 2 + g['b'] ** 2 + 2 * g['a'] * g['b'] * math.cos(math.radians(115)))
            m = mag(lok)
            if m > dl_ * .999 or m < mind: st['clamp'] += frames_ok
            z = max(mind, min(m, dl_ * .999)); lok = mul(lok, z / m)
            k = kolano(lok, g['a'], g['b'])
            bend = math.degrees(abs(sa(k, sub(lok, k))))
            if frames_ok:
                if sw is None:
                    st['maxKneeStance'] = max(st['maxKneeStance'], bend); st['stance'][s] += 1
                    st['anchorErr'] = max(st['anchorErr'], abs(m - z))
                else:
                    st['maxKneeSwing'] = max(st['maxKneeSwing'], bend); air += 1
        if frames_ok:
            st['frames'] += 1; st['both'] += air == 2
            st['minOpad'] = min(st['minOpad'], opad); st['maxOpad'] = max(st['maxOpad'], opad)
    T = seconds - 1
    return dict(H_px=H, L_px=round(Lavg, 2), S_px=round(S, 2), v_px_s=round(v, 2),
                v_world=round(v / H * MAP[prof], 4), v_heights_s=round(v / H, 3),
                cadence=round(2 * v / S, 2), bothAir=st['both'], frames=st['frames'],
                stanceFrac={s: round(st['stance'][s] / st['frames'], 3) for s in 'LR'},
                kneeSwingMax=round(st['maxKneeSwing'], 1), kneeStanceMax=round(st['maxKneeStance'], 1),
                pelvisDrop_px=[round(st['minOpad'], 2), round(st['maxOpad'], 2)],
                pelvisBob_frac_H=round((st['maxOpad'] - st['minOpad']) / H, 4),
                ikClampFrames=st['clamp'], anchorErr_px=round(st['anchorErr'], 4))


if __name__ == '__main__':
    kw = {}
    for a in sys.argv[1:]:
        k, v = a.split('='); kw[k] = float(v)
    res = {p: simulate(p, **kw) for p in ('halina', 'basia', 'zdzislaw')}
    if not kw:
        json.dump(res, open(os.path.join(HERE, 'dane', 'gait-v2.json'), 'w'), indent=1)
    print(json.dumps(res, indent=1))
