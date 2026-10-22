"""Port of MapaNpc (Krok, UnikajSasiadow, ZblizaZaBardzo, ZbudujTrase, NastepnyPostoj, ZakretDrogi, KierunekDrogi)
driving CS3D, several NPCs on their real scene routes (MapaOgrodu.unity), neighbours included."""
import re, math
from pathlib import Path
import numpy as np
from cs3d import CS3D, nowa, dang, unorm
from sim import mt, OMAX

KORZEN = Path(__file__).resolve().parents[4]
SCENA = (KORZEN / 'Assets/Scenes/Mapa/MapaOgrodu.unity').read_text(encoding='utf-8')
ODS_GRUNT = True   # MapaNpc: odsuniecie 0,16 j/s po gruncie (jak C#); False = stare zachowanie
BUDZET = True      # odsunięcie ≤ MaxOdsunieciaGruntu, a marsz po trasie dostaje resztę tempa nóg (C# od 22.10 wieczorem)
PLYNNIE = True     # cel odsunięcia przechodzi płynnie z mijania w odsunięcie od sąsiada (1,5 → 1 odstępu), jak C#
POSTACIE = [('halina', 'Pani Halina'), ('basia', 'Basia'), ('zdzislaw', 'Pan Zdzis\\u0142aw')]


def scena(nazwa):
    m = re.search(r'\n  wzor: "?' + re.escape(nazwa) + r'"?\r?\n  trasa:\r?\n(?P<t>.*?)  postoje:\r?\n(?P<p>.*?)  wysokosc: ([-.\d]+)\r?\n  predkosc: ([-.\d]+)', SCENA, re.S)
    wek = lambda t: [np.array([float(a), float(b)]) for a, b in re.findall(r'\{x: ([-.\d]+), y: ([-.\d]+)\}', t)]
    return wek(m['t']), wek(m['p']), float(m.group(3)), float(m.group(4))


def mt2(a, b, d):
    a = np.asarray(a, float); b = np.asarray(b, float); r = b - a; n = math.hypot(*r)
    return b.copy() if n <= d or n == 0 else a + r / n * d


def clampmag(v, m):
    n = math.hypot(*v)
    return v * (m / n) if n > m else v


class Npc:
    def __init__(s, id, nazwa, rng, cs=True):
        s.id = id; s.wzor = nazwa; s.rng = rng
        trasa, postoje, s.wys, s.predkosc = scena(nazwa)
        s.p3 = nowa(id, s.wys, cs)
        s.wygladz(trasa, postoje)
        s.s = 0.; s.v = 0.; s.kier = 1; s.postoj = 0.; s.ods = np.zeros(2); s.witanie = 0.
        s.kt = np.array([1., 0.]); s.poz = np.zeros(2); s.Idzie = False; s.zbud = False
        s.sasiedzi = []; s.priorytet = 0; s.aktywny = True
        s.blok = 0; s.blok2 = 0

    def wygladz(s, trasa, postoje):
        pts = list(trasa)
        for _ in range(3):
            if len(pts) <= 2: break
            n = [pts[0]]
            for a, b in zip(pts[:-1], pts[1:]): n += [a + (b - a) * .25, a + (b - a) * .75]
            n.append(pts[-1]); pts = n
        s.droga = np.array(pts); s.dlug = np.r_[0, np.cumsum(np.linalg.norm(np.diff(s.droga, axis=0), axis=1))]
        stop = [0., s.dlug[-1]]
        for p in postoje:
            d = ((s.droga - p) ** 2).sum(1); b = int(np.argmin(d))
            if d[b] < .01 and s.dlug[b] > .05 and s.dlug[b] < s.dlug[-1] - .05: stop.append(s.dlug[b])
        s.przyst = sorted(stop)

    def punkt(s, l):
        l = min(max(l, 0.), s.dlug[-1]); lo, hi = 0, len(s.dlug) - 1
        while hi - lo > 1:
            m = (lo + hi) // 2
            if s.dlug[m] <= l: lo = m
            else: hi = m
        seg = s.dlug[hi] - s.dlug[lo]
        return s.droga[lo] + (s.droga[hi] - s.droga[lo]) * ((l - s.dlug[lo]) / seg if seg > 1e-5 else 0.)

    def nastepny(s):
        eps = .004
        if s.kier > 0:
            for p in s.przyst:
                if p > s.s + eps: return p
            return s.dlug[-1]
        for p in reversed(s.przyst):
            if p < s.s - eps: return p
        return 0.

    def kierunek_drogi(s):
        d = s.punkt(s.s + s.kier * .06) - s.punkt(s.s - s.kier * .06)
        return d / math.hypot(*d) if d @ d > 1e-6 else s.kt

    def zakret(s):
        kat = s.p3.katk(s.kt); mx = 0.
        for i in range(1, 5):
            d = i * .05; r = s.punkt(s.s + s.kier * (d + .06)) - s.punkt(s.s + s.kier * (d - .06))
            if r @ r > 1e-10: mx = max(mx, abs(dang(kat, s.p3.katk(r))) / d)
        return mx

    def inni(s):
        return [n for n in s.sasiedzi if n is not s and n.zbud and n.aktywny]

    def zbuduj_trase(s, uzyj_rng=True):
        L = s.dlug[-1]
        s.s = s.rng.uniform(0, L) if uzyj_rng else 0.
        for _ in range(12):
            wolne = all(((n.poz - s.punkt(s.s)) ** 2).sum() >= (max(s.wys, n.wys) * .65) ** 2 for n in s.inni())
            if wolne: break
            s.s = (s.s + .37) % max(.001, L)
        s.kier = 1 if s.rng.random() < .5 else -1
        s.poz = s.punkt(s.s).copy(); s.kt = s.kierunek_drogi()
        s.postoj = s.rng.uniform(.5, 2.)
        s.zbud = True

    def unikaj(s):
        bok = np.zeros(2); tempo = 1.; bd = math.inf; odb = np.zeros(2); ob = 0.
        for n in s.inni():
            delta = n.poz - s.poz; d = math.hypot(*delta); odst = max(s.wys, n.wys) * .55
            if d >= odst * 3.2: continue
            if d < odst * 1.5 and d < bd and d > 1e-5: bd = d; odb = -delta / d; ob = odst
            zg = float(s.kt @ n.kt)
            if zg < -.25:
                sila = min(max((odst * 3.2 - d) / (odst * 1.7), 0), 1)
                bok = bok + np.array([-s.kt[1], s.kt[0]]) * (odst * .62 * sila)
            elif delta @ s.kt > 0 and (zg > .5 or s.priorytet > n.priorytet):
                wb = abs(delta[0] * s.kt[1] - delta[1] * s.kt[0])
                if wb < odst: tempo = min(tempo, min(max((d - odst * 1.1) / odst, 0), 1))
        if bd < math.inf:
            lewo = np.array([-s.kt[1], s.kt[0]])
            if abs(odb @ lewo) < .01: odb = unorm(odb + lewo * .25)
            w = min(max((ob * 1.5 - bd) / (ob * .5), 0), 1) if PLYNNIE else 1.
            bok = bok + (odb * (s.wys * .36) - bok) * w
        return tempo, clampmag(bok, s.wys * .36)

    def zbliza(s, cel, przed):
        for n in s.inni():
            odst = max(s.wys, n.wys) * .55
            d = ((cel - n.poz) ** 2).sum()
            if d < odst * odst and d < ((przed - n.poz) ** 2).sum() - 1e-7: return True
        return False

    def krok(s, dt):
        if not s.zbud or not s.aktywny or dt <= 0: return
        pS = s.s; pOds = s.ods.copy(); pPoz = s.poz.copy()
        s.kt = s.kierunek_drogi()
        tempo, bok = s.unikaj()
        s.tempo = tempo; s.bok = bok
        dryf = 0.
        if s.witanie > 0: s.witanie -= dt
        else:
            szybk = min(.16, s.p3.max_ods) if BUDZET else .16
            s.ods = mt2(s.ods, bok, dt * szybk / (s.p3.wg(bok - s.ods) if ODS_GRUNT else 1.))
            if BUDZET: r = s.ods - pOds; dryf = math.hypot(*r) * s.p3.wg(r) / dt
        pred = min(s.predkosc, s.p3.vn)
        pred *= s.p3.skala_predkosci(s.kt, pred, dryf)
        przysp = pred / .35
        pred = min(pred, OMAX / max(1e-3, s.zakret())) * s.p3.gotowosc(s.kt)
        if s.postoj > 0:
            s.postoj -= dt; s.v = 0.
        else:
            cel = s.nastepny(); dist = abs(cel - s.s)
            vmax = min(pred * tempo, math.sqrt(2 * przysp * dist) + .01)
            s.v = float(mt(s.v, vmax, przysp * dt)); krok = s.v * dt
            if dist <= krok + .0005:
                s.s = cel; s.v = 0.
                kon = cel <= 0 or cel >= s.dlug[-1]
                s.postoj = s.rng.uniform(3, 7) if kon else s.rng.uniform(1.5, 4)
                if kon: s.kier = -s.kier
                if s.rng.random() < .6: s.postoj = max(s.postoj, 3.4)   # Postac3D.ZacznijCzynnosc
            else: s.s += s.kier * krok
        prop = s.punkt(s.s) + s.ods
        s.blokada = 0
        if s.zbliza(prop, pPoz):
            s.s = pS; s.v = 0.; prop = s.punkt(s.s) + s.ods; s.blokada = 1; s.blok += 1
            if s.zbliza(prop, pPoz): s.ods = pOds; prop = pPoz.copy(); s.blokada = 2; s.blok2 += 1
        s.Idzie = s.v > .01
        s.poz = prop
        s.ruch = s.poz - pPoz
        s.p3.animuj(s.v, s.ruch, dt, np.zeros(2) if s.postoj > 0 else s.kt, s.poz)

    def przywitaj(s, punkt):
        s.Idzie = False; s.v = 0.; s.postoj = max(2.5, 1.6); s.witanie = s.postoj
        s.p3.przywitaj(punkt - s.poz)


def swiat(rng, ktore=(0, 1, 2), cs=True, kolejnosc_budowy=None):
    npcs = [Npc(*POSTACIE[i], rng, cs) for i in ktore]
    for i, n in enumerate(npcs): n.sasiedzi = npcs; n.priorytet = ktore[i]
    for i in (kolejnosc_budowy or range(len(npcs))): npcs[i].zbuduj_trase()
    for n in npcs: n.p3.zatrzymaj  # noqa (not called at build)
    return npcs
