#!/usr/bin/env python3
"""2D port of MapaNpcSzkielet leg logic (Krok -> KopiujPoze, pelvis bob/rotation lines 320-324,
StopaWKroku lines 341-406, MapaNpcSkora.Kolano lines 34-43) on the REAL anchors from rig-data.json.
Assumptions (inferred, not Unity): straight horizontal walk at constant predkosc, 60 FPS, Animator
pose = rest (no idle curves), aktor scale positive, Visuals scale 1, udzial ramps like line 314.
Units: canvas art px of the 160x160 A5 sheet, Y up. World height wzrost == union opaque bbox
height in px (MapaNpc.Granice uses renderer bounds; Tight mesh bounds ~ opaque bbox)."""
import json, math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
d = json.load(open(os.path.join(HERE, 'dane', 'rig-data.json')))
MAP = {'halina': (0.27, 0.22), 'basia': (0.25, 0.22), 'zdzislaw': (0.28, 0.22)}  # MapaOgrodu.unity wysokosc/predkosc


def rot(v, ang):
    c, s = math.cos(ang), math.sin(ang)
    return (v[0] * c - v[1] * s, v[0] * s + v[1] * c)


def add(a, b): return (a[0] + b[0], a[1] + b[1])
def sub(a, b): return (a[0] - b[0], a[1] - b[1])
def mul(a, k): return (a[0] * k, a[1] * k)
def mag(a): return math.hypot(a[0], a[1])
def lerp(a, b, t): return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
def smooth(t): t = max(0., min(1., t)); return t * t * (3 - 2 * t)
def signed_angle(a, b): return math.atan2(a[0] * b[1] - a[1] * b[0], a[0] * b[0] + a[1] * b[1])


def kolano(cel, udo, pod):
    dist = max(1e-6, mag(cel)); os_ = mul(cel, 1 / dist)
    x = (udo * udo - pod * pod + dist * dist) / (2 * dist); x = max(-udo, min(udo, x))
    y = math.sqrt(max(0., udo * udo - x * x))
    return add(mul(os_, x), mul((-os_[1], os_[0]), y))


class Leg:
    def __init__(self, hip, knee, ankle, contact):
        self.hip0 = hip
        self.stawSp = sub(knee, hip); self.koniecSp = sub(ankle, knee); self.kontaktL = sub(contact, ankle)
        self.reset()

    def reset(self):
        self.znana = self.podparcie = self.wczesny = False
        self.kotwica = self.startLotu = self.ostatni = self.prevKontakt = (0., 0.)
        self.fazaPop = 0.; self.lotWiek = 0.; self.przes = 0.; self.blad = 0.


def P(px):  # canvas pixel (top-left) -> art px, origin at pivot (80,0 bottom), Y up
    return (px[0] - 80.0, 160.0 - px[1])


def simulate(prof, seconds=6.0, fps=60, speed_scale=1.0, verbose=False):
    n = d['npcs'][prof]; A = n['anchors']
    bbox = d['textures']
    # union opaque bbox over the 6 skinned parts (+disabled whole/eyelids have no larger extent)
    ys0, ys1 = 1e9, -1e9
    for rel in n['skinnedRenderers']:
        node = next(x for x in n['nodes'] if x['path'] == rel)
        sp = next(c for c in node['components'] if c['type'] == 'SpriteRenderer')['sprite']
        bb = sp['opaqueBBoxInRect_topLeft']; ys0 = min(ys0, bb[1]); ys1 = max(ys1, bb[3])
    H = ys1 - ys0 + 1
    wys, pred = MAP[prof]
    v = pred / wys * H * speed_scale  # px/s
    legs = {s: Leg(P(A['Hip' + s]['pixel']), P(A['Knee' + s]['pixel']), P(A['AnkleFoot' + s]['pixel']), P(A['Contact' + s]['pixel'])) for s in 'LR'}
    pelvis0 = mul(add(legs['L'].hip0, legs['R'].hip0), .5)
    noga = mag(sub(add(add(legs['L'].hip0, legs['L'].stawSp), legs['L'].koniecSp), legs['L'].hip0))
    krok = max(H * .32, min(H * .5, noga * 2.25))
    dt = 1 / fps; dyst = 0.; udzial = 0.; root = 0.; kier = (1., 0.)
    stats = {s: {'stance': 0, 'flight': 0, 'early': 0, 'maxKnee': 0., 'minKnee': 999.} for s in 'LR'}
    both_air = 0; frames = 0; double_sup = 0
    trace = []
    for f in range(int(seconds * fps)):
        root += v * dt; dyst += v * dt
        udzial = min(1., udzial + dt * 7)
        faza = (dyst / krok) % 1.0
        rytm = math.sin(faza * 2 * math.pi); odb = math.sin(faza * 4 * math.pi)
        pel = (root + pelvis0[0], pelvis0[1] + H * (-.013 + .004 * odb) * udzial)
        pang = math.radians(rytm * .8 * udzial)
        air = 0
        for s, ph in (('L', faza), ('R', (faza + .5) % 1)):
            L = legs[s]
            hip = add(pel, rot(sub(L.hip0, pelvis0), pang))
            gang = pang  # gora world angle before IK (Kopiuj rest = identity local)
            p = (ph + L.przes) % 1
            spocz = add(hip, rot(add(L.stawSp, L.koniecSp), gang))
            stopaRot = gang
            koff = rot(L.kontaktL, stopaRot)
            nowy = L.znana and p < L.fazaPop - .5
            if nowy: L.wczesny = False
            podp = p < .56 and not L.wczesny
            if not L.znana:
                L.znana = True; L.kotwica = add(spocz, koff); L.startLotu = spocz; L.ostatni = spocz; L.prevKontakt = L.kotwica
            if podp and not L.podparcie: L.kotwica = add(L.ostatni, koff)
            cel = sub(L.kotwica, koff) if podp else spocz
            lok = rot(sub(cel, hip), -gang)
            dl = mag(L.stawSp) + mag(L.koniecSp)
            mind = math.sqrt(mag(L.stawSp) ** 2 + mag(L.koniecSp) ** 2 + 2 * mag(L.stawSp) * mag(L.koniecSp) * math.cos(math.radians(115)))
            if podp and (mag(lok) > dl * .995 or mag(lok) < mind):
                L.wczesny = True; podp = False; L.lotWiek = 0.; stats[s]['early'] += 1
            zg = 0.; ladW = False
            if not podp:
                if L.podparcie: L.startLotu = L.ostatni; L.lotWiek = 0.
                L.lotWiek += dt
                u = min(1., L.lotWiek / .19) if L.wczesny else max(0., min(1., (p - .56) / .44))
                lad = add(spocz, mul(kier, krok * .14))
                cel = lerp(L.startLotu, lad, smooth(u))
                cel = add(cel, (0., math.sin(u * math.pi) * H * .032))
                zg = math.sin(u * math.pi) * 7 * udzial
                ladW = L.wczesny and u >= 1
            lok = rot(sub(cel, hip), -gang)
            zas = max(mind, min(mag(lok), dl * .999))
            lok = mul(lok, zas / mag(lok)) if mag(lok) > 1e-9 else (0., -mind)
            st = kolano(lok, mag(L.stawSp), mag(L.koniecSp))
            a = signed_angle(L.stawSp, st)
            b = signed_angle(L.koniecSp, sub(lok, st)) - a
            g2 = gang + a * udzial
            knee_w = add(hip, rot(L.stawSp, g2))
            ank_w = add(knee_w, rot(L.koniecSp, g2 + b * udzial))
            kangle = math.degrees(abs(signed_angle(sub(knee_w, hip), sub(ank_w, knee_w))))
            stats[s]['maxKnee'] = max(stats[s]['maxKnee'], kangle); stats[s]['minKnee'] = min(stats[s]['minKnee'], kangle)
            L.ostatni = ank_w
            if ladW:
                L.przes = (L.przes - p) % 1; p = 0.; L.wczesny = False; podp = True
                L.kotwica = add(ank_w, rot(L.kontaktL, stopaRot + math.radians(zg)))
            L.podparcie = podp; L.fazaPop = p
            if f > fps:  # skip the first second (ramp)
                stats[s]['stance' if podp else 'flight'] += 1
            if not podp: air += 1
            if verbose: trace.append((f, s, round(p, 3), podp, round(kangle, 1), L.wczesny, round(mag(sub(L.kotwica, hip)), 2)))
        if f > fps:
            frames += 1
            if air == 2: both_air += 1
            if air == 0: double_sup += 1
    out = {'H_px': H, 'speed_px_s': round(v, 2), 'dlugoscKroku_px': round(krok, 2), 'legLen_px': round(noga, 2),
           'pelvisDrop_px': [round(H * .009, 2), round(H * .017, 2)],
           'frames': frames, 'bothFeetAirborneFrac': round(both_air / frames, 3), 'doubleSupportFrac': round(double_sup / frames, 3)}
    for s in 'LR':
        st = stats[s]; tot = st['stance'] + st['flight']
        out['leg' + s] = {'stanceFrac': round(st['stance'] / tot, 3), 'earlyLiftsPerSec': round(st['early'] / (seconds - 1), 2),
                          'kneeBendDeg': [round(st['minKnee'], 1), round(st['maxKnee'], 1)],
                          'restStraightness': round(mag(add(legs[s].stawSp, legs[s].koniecSp)) / (mag(legs[s].stawSp) + mag(legs[s].koniecSp)), 4)}
    return out, trace


if __name__ == '__main__':
    res = {}
    for prof in ('halina', 'basia', 'zdzislaw'):
        res[prof] = {'full': simulate(prof)[0], 'halfSpeed': simulate(prof, speed_scale=.5)[0]}
    json.dump(res, open(os.path.join(HERE, 'dane', 'gait-sim.json'), 'w'), indent=1)
    print(json.dumps(res, indent=1))
