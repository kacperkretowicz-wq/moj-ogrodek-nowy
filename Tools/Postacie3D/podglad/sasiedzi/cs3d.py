"""C#-faithful variant of sim.P3D (MapaPostac3D @ 7376fee + diagnostic): greeting branch, Zatrzymaj, Kontroluj with
C# semantics (idzie = u > .005 of the last substep, restart-after-idle segment, record only when foot lifts),
Unity Vector2.normalized epsilon, zamiar/Gotowosc guards. Toggle flags let each divergence be switched on/off."""
import sys, math
from pathlib import Path as _P; sys.path.insert(0, str(_P(__file__).resolve().parents[1]))
import numpy as np
from sim import *
from sim import P3D, smoothdampangle, mt
from m3d import load

R = str(_P(__file__).resolve().parents[4] / 'Assets/Resources/Postacie3D')
ObrotPow = 480.; WygPow = .12; CzasPow = 1.6


def unorm(v):
    """Unity Vector2.normalized: zero below kEpsilon 1e-5"""
    n = math.hypot(v[0], v[1])
    return v / n if n > 1e-5 else np.zeros(2)


def dang(a, b):
    """Mathf.DeltaAngle"""
    d = (b - a) % 360.
    if d > 180: d -= 360
    return d


class CS3D(P3D):
    def __init__(s, m, wys, cs=True):
        super().__init__(m, wys)
        s.cs = cs            # True: C# behaviour in nogi (greeting, guards, normalized eps)
        s.pow = -1.; s.celPow = 0.; s.czas = 0.
        s.Poslizg = 0.; s.Czyste = 0; s.Opis = ''
        s.opad = 0.
        s.last = dict(dt=0, v=0, n=0)
        for st in s.st: st.update(czysta=False, liczona=False, widz=0, start=None, posl=0., opisS=None, czasP=0.)
        s.log = None          # list to append per-frame diagnostics

    # --- public API mirrors -------------------------------------------------------------------------------------
    def przywitaj(s, doGracza):
        s.pow = 0.
        s.celPow = s.katk(np.array([math.copysign(1, doGracza[0]), -.5])) if abs(doGracza[0]) > .001 else 0.

    def zatrzymaj(s, poz):
        s.c = 0; s.faza = 0; s.pow = -1; s.vk = 0
        for st in s.st: st['got'] = st['pod'] = st['liczona'] = st['czysta'] = False
        s.wyd = 1; s.kwm = True; s.ostatnia = None
        s.animuj(0., np.zeros(2), 1e-4, None, poz)

    def gotowosc(s, kier):
        if s.cs and kier[0] ** 2 + kier[1] ** 2 < 1e-10: return 1.
        return super().gotowosc(kier)

    # --- Animuj ---------------------------------------------------------------------------------------------------
    def animuj(s, v, ruch, dt, zamiar=None, poz=None):
        if dt <= 0: return
        s.czas += dt
        n = int(min(MaxKrokow, max(1, math.ceil(dt / KrokA - 1e-3))))
        s.last = dict(dt=dt, v=v, n=n)
        ruch = np.asarray(ruch, float); idzie = False
        for _ in range(n): idzie = s.nogi(v, ruch / n, dt / n, zamiar)
        s.idzie = idzie
        s.poza(ruch)
        if poz is not None:
            Mw = s.swiat(poz)
            for st, kf in zip(s.st, (FootL, FootR)): s.kontroluj(st, kf, Mw[kf][:2, 3].copy(), idzie)
        if s.pow >= 0:
            s.pow += dt
            if s.pow / CzasPow >= 1: s.pow = -1.

    # --- Nogi (C# line order) ------------------------------------------------------------------------------------
    def nogi(s, v, ruch, dt, zamiar=None):
        s.dt = dt
        rg = np.array([ruch[0], ruch[1] / SIN]) / max(1e-4, s.skala)
        u = np.linalg.norm(rg) * s.skala / dt if v > .005 else 0
        k = u / s.vn if s.vn > 0 else 0
        cel = max(min(k, 1), MinA) if u > .005 else 0
        s.c = float(mt(s.c, cel, dt * 3)); s.wyd = float(mt(s.wyd, np.clip(math.sqrt(k), 1, MaxWyd) if k > 1 else 1, dt * 2))
        zam_ok = zamiar is not None and (zamiar[0] ** 2 + zamiar[1] ** 2 > (1e-10 if s.cs else 1e-12))
        if ruch[0] ** 2 + ruch[1] ** 2 > 1e-8 and v > .005:
            s.celk = s.katk(ruch)
            s.kier, s.vk = smoothdampangle(s.kier, s.kier + dang(s.kier, s.celk), s.vk, .22, ObrotKW if s.kwm else 540, dt)
        elif zam_ok:
            s.celk = s.katk(zamiar)
            s.kier, s.vk = smoothdampangle(s.kier, s.kier + dang(s.kier, s.celk), s.vk, .22, ObrotKW, dt)
        elif s.cs and s.pow >= 0:
            s.celk = s.celPow
            s.kier, s.vk = smoothdampangle(s.kier, s.celPow, s.vk, WygPow, ObrotPow, dt)
        else:
            s.vk = float(mt(s.vk, 0, 2000 * dt))
        c = s.c; idzie = u > .005; blad = abs(dang(s.kier, s.celk))
        for st in s.st:
            if not st['got']: st['p'] = s.na_grunt(s.rest[st['k']]); st['h'] = 0; st['got'] = st['pod'] = True
        pk = W * s.L * c * s.wyd
        dl = s.cyk * max(c, MinA) * s.wyd / max(1e-4, s.skala)
        if s.kwm and idzie and blad < KatM and s.st[0]['pod'] and s.st[1]['pod']:
            kr = unorm(rg) if s.cs else rg / np.linalg.norm(rg)
            zL = np.dot(s.st[0]['p'] - s.na_grunt(s.rest[FootL]), kr)
            zP = np.dot(s.st[1]['p'] - s.na_grunt(s.rest[FootR]), kr)
            pS = float(np.clip(B - (max(zL, zP) + pk) / max(1e-4, dl), 0, .42))
            s.faza = (pS - (0 if zL >= zP else .5)) % 1.; s.kwm = False
        elif not s.kwm and (not idzie or blad > KatKW):
            s.kwm = True
            for st in s.st:
                if not st['pod']: s.zacznij(st)
        if s.kwm: s.kroki_w_miejscu(rg, dt)
        else:
            s.faza = (s.faza + u * dt / max(1e-4, s.cyk * max(c, MinA) * s.wyd)) % 1.
            dop = 0
            for st, ph in ((s.st[0], s.faza), (s.st[1], (s.faza + .5) % 1)):
                if not st['pod'] or ph < B * .5 or ph >= B: continue
                e = np.linalg.norm(st['p'] - s.na_grunt(s.rest[st['k']])); dop = max(dop, B * (pk + e) / (2 * max(1e-4, pk)) - ph)
            s.faza = (s.faza + min(dop, KorF * dt)) % 1.
            if s.cs: cykl = unorm(rg) * dl
            else:
                n = np.linalg.norm(rg); cykl = (rg / n if n > 0 else rg) * dl
            s.krok_marszu(s.st[0], s.faza, pk, rg, cykl, c); s.krok_marszu(s.st[1], (s.faza + .5) % 1, pk, rg, cykl, c)
        return idzie

    # --- Kontroluj (C#) ------------------------------------------------------------------------------------------
    def opis_stopy(s, st, kf):
        l = s.z_gruntu(st['p']) - s.rest[UpperLegL if kf == FootL else UpperLegR]
        poz = math.hypot(l[0], l[2]) / s.L
        return (f"{'lewa' if kf == FootL else 'prawa'} t={s.czas:.2f}s dt={s.last['dt']*1000:.0f}ms({s.last['n']}) v={s.last['v']:.3f} "
                f"{'KWM' if s.kwm else 'marsz'} c={s.c:.2f} faza={s.faza:.2f} blad={dang(s.kier, s.celk):.0f} vk={s.vk:.0f} "
                f"stopa_od_biodra={poz:.2f}L podparcie_od={s.czas - st['czasP']:.2f}s")

    def kontroluj(s, st, kf, p, idzie):
        if st['odr'] != st['widz']:
            st['widz'] = st['odr']
            if st['liczona'] and st['czysta']: s.zalicz(st)
            st['liczona'] = False
        if st['pod'] and not st['liczona']:
            st['start'] = p; st['czysta'] = idzie; st['posl'] = 0.; st['czasP'] = s.czas; st['opisS'] = None
        elif st['pod']:
            st['czysta'] = st['czysta'] and idzie
            d = float(np.linalg.norm(p - st['start']))
            if d > st['posl']:
                st['posl'] = d
                if d > s.Poslizg and d > s.cyk * B * .01: st['opisS'] = s.opis_stopy(st, kf)
        elif st['liczona'] and st['czysta']: s.zalicz(st)
        st['liczona'] = st['pod'] and idzie

    def zalicz(s, st):
        if st['posl'] > s.Poslizg: s.Poslizg = st['posl']; s.Opis = st['opisS'] or ''
        s.Czyste += 1


def nowa(id, wys, cs=True):
    return CS3D(load(f'{R}/{id}/model.bytes'), wys, cs)
