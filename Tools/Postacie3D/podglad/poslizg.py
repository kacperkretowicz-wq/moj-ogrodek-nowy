"""Chód postaci 3D w symulacji (lustro MapaPostac3D.Animuj w sim.py; dawny model: stary.py).
Trasy: proste w 6 kierunkach, łuk, zawracanie z postojem i prawdziwe trasy NPC ze sceny MapaOgrodu (wygładzanie jak
MapaNpc.Wygladz, prędkość jak MapaNpc.Krok: SkalaPredkosci, zwalnianie na zakrętach ZakretDrogi, GotowoscDoMarszu,
postoje; bez sąsiadów), także przy 30 kl./s z zacięciami klatki do 0,33 s. Miary: poślizg podpartej stopy w kadrze, opad bioder (min…max, % nogi), najwęższy rozstaw stóp
w poprzek ciała (ułamek spoczynku; < 0 = nogi skrzyżowane), klatki z obiema stopami w powietrzu.
python Tools/Postacie3D/podglad/poslizg.py [Assets/Resources/Postacie3D] [--stary]"""
import sys, re
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from sim import *
from stary import Stary

KORZEN = Path(__file__).resolve().parents[3]
R = next((a for a in sys.argv[1:] if not a.startswith('--')), str(KORZEN / 'Assets/Resources/Postacie3D'))
DT = 1 / 60
POSTACIE = [('halina', 'Pani Halina'), ('basia', 'Basia'), ('zdzislaw', 'Pan Zdzis\\u0142aw')]


def prosta(d):
    d = np.array(d, float); d /= np.linalg.norm(d)
    return lambda t: (d, 1.0)


def luk(t):   # okrąg o promieniu 0,6 j. w kadrze (na ziemi elipsa: w głąb 3,9× dłuższa)
    a = t * .37; return np.array([-math.sin(a), math.cos(a)]), 1.0


def zwrot(t):   # w prawo, postój 1,5 s, w lewo (koniec trasy MapaNpc)
    if t < 4: return np.array([1., 0.]), 1.0
    if t < 5.5: return np.array([1., 0.]), 0.0
    return np.array([-1., 0.]), 1.0


class Miary:
    def __init__(s, p):
        s.p = p; s.stance = [None, None]; s.odr = [0, 0]; s.slip = 0.; s.opady = []; s.sep = 9.; s.obie = 0; s.rest = None

    def klatka(s, poz, v, t0=1.):
        p = s.p; Mw = p.swiat(poz)
        lx = [np.linalg.inv(Mw[Hips][:3, :3]) @ (Mw[k][:3, 3] - Mw[Hips][:3, 3]) for k in (FootL, FootR)]
        if s.rest is None: s.rest = p.rest[FootL][0] - p.rest[FootR][0]
        s.sep = min(s.sep, (lx[0][0] - lx[1][0]) / s.rest)
        if not p.st[0]['pod'] and not p.st[1]['pod']: s.obie += 1
        if v > .005: s.opady.append(p.opad / p.L)
        for li, kf in enumerate((FootL, FootR)):
            fp = Mw[kf][:2, 3]
            if p.st[li].get('odr', 0) != s.odr[li]:   # w długiej klatce stopa mogła zrobić cały krok i znów stać
                s.odr[li] = p.st[li].get('odr', 0)
                if s.stance[li] is not None: s.slip = max(s.slip, s.stance[li][1]); s.stance[li] = None
            if p.st[li]['pod'] and v > .005:
                if s.stance[li] is None: s.stance[li] = [fp, 0]
                s.stance[li][1] = max(s.stance[li][1], np.linalg.norm(fp - s.stance[li][0]))
            elif s.stance[li] is not None:
                s.slip = max(s.slip, s.stance[li][1]); s.stance[li] = None

    def opis(s):
        o = s.opady or [0]
        return (f'poślizg {s.slip:.5f} j. = {s.slip / (s.p.cyk * B) * 100:4.1f}% podparcia  opad {min(o) * 100:4.1f}…{max(o) * 100:4.1f}%'
                f'  rozstaw min {s.sep:+.2f}  obie w powietrzu {s.obie}')


def jedz(klasa, m, wys, trasa, czas=12.):
    p = klasa(m, wys); poz = np.zeros(2); v = 0; mi = Miary(p); nowy = type(p) is P3D
    for f in range(int(czas / DT)):
        d, cel = trasa(f * DT)
        vmax = min(.22, p.vn) * cel
        if nowy and cel: vmax *= p.skala_predkosci(d, vmax) * p.gotowosc(d)
        v = float(mt(v, vmax, min(.22, p.vn) / .35 * DT))
        prev = poz.copy(); poz = poz + d * v * DT
        if nowy: p.animuj(v, poz - prev, DT, d if cel else None)
        else: p.animuj(v, poz - prev, DT)
        mi.klatka(poz, v)
    return mi


SCENA = None


def trasa_sceny(nazwa):
    global SCENA
    if SCENA is None: SCENA = (KORZEN / 'Assets/Scenes/Mapa/MapaOgrodu.unity').read_text(encoding='utf-8')
    m = re.search(r'\n  wzor: "?' + re.escape(nazwa) + r'"?\r?\n  trasa:\r?\n(?P<t>.*?)  postoje:\r?\n(?P<p>.*?)  wysokosc: ([-.\d]+)', SCENA, re.S)
    wek = lambda t: [np.array([float(a), float(b)]) for a, b in re.findall(r'\{x: ([-.\d]+), y: ([-.\d]+)\}', t)]
    pts = wek(m['t'])
    for _ in range(3):   # MapaNpc.Wygladz
        if len(pts) <= 2: break
        n = [pts[0]]
        for a, b in zip(pts[:-1], pts[1:]): n += [a + (b - a) * .25, a + (b - a) * .75]
        n.append(pts[-1]); pts = n
    return np.array(pts), wek(m['p']), float(m.group(3))


def zaciecia(f):   # 30 kl./s, co 47 klatek zacięcie 0,1…0,33 s (obciążony komputer; Unity daje do 0,33 s)
    return .1 + .23 * (f * 37 % 11) / 10 if f % 47 == 23 else 1 / 30


def jedz_trasa(id, nazwa, czas=60., klatka=lambda f: DT):
    dr, po, wys = trasa_sceny(nazwa); dl = np.r_[0, np.cumsum(np.linalg.norm(np.diff(dr, axis=0), axis=1))]
    def P(l):
        l = np.clip(l, 0, dl[-1]); i = min(np.searchsorted(dl, l, side='right') - 1, len(dl) - 2); s = dl[i + 1] - dl[i]
        return dr[i] + (dr[i + 1] - dr[i]) * ((l - dl[i]) / s if s > 1e-5 else 0)
    stop = [0, dl[-1]]
    for q in po:
        i = np.argmin(((dr - q) ** 2).sum(1))
        if ((dr[i] - q) ** 2).sum() < .01 and .05 < dl[i] < dl[-1] - .05: stop.append(dl[i])
    stop = sorted(stop)
    m = load(f'{R}/{id}/model.bytes'); p = P3D(m, wys); s = 0.; k = 1; v = 0.; postoj = 0.; poz = P(0); mi = Miary(p)
    t = 0.; f = 0
    while t < czas - 1e-9:
        DT = klatka(f); f += 1; t += DT
        d = P(s + k * .06) - P(s - k * .06); kt = d / np.linalg.norm(d) if np.linalg.norm(d) > 1e-6 else np.array([1., 0])
        pred = min(.22, p.vn); pred *= p.skala_predkosci(kt, pred); przysp = pred / .35
        k0 = p.katk(kt); zakret = 0   # MapaNpc.ZakretDrogi
        for i in range(1, 5):
            dd = i * .05; r = P(s + k * (dd + .06)) - P(s + k * (dd - .06))
            if np.hypot(*r) > 1e-5: zakret = max(zakret, abs((p.katk(r) - k0 + 180) % 360 - 180) / dd)
        pred = min(pred, OMAX / max(1e-3, zakret)) * p.gotowosc(kt)
        if postoj > 0: postoj -= DT; v = 0
        else:
            nast = [x for x in stop if (x - s) * k > 1e-4]; cel = (min(nast) if k > 0 else max(nast)) if nast else (dl[-1] if k > 0 else 0)
            dist = abs(cel - s); v = float(mt(v, min(pred, math.sqrt(2 * przysp * dist) + .01), przysp * DT)); krok = v * DT
            if dist <= krok + .0005:
                s = cel; v = 0; kon = cel <= 0 or cel >= dl[-1]; postoj = 4 if kon else 2
                if kon: k = -k
            else: s += k * krok
        prev = poz; poz = P(s)
        p.animuj(v, poz - prev, DT, None if postoj > 0 else kt)
        mi.klatka(poz, v)
    return mi, dl[-1]


if __name__ == '__main__':
    trasy = [('bok', prosta((1, 0))), ('skos20', prosta((1, .36))), ('skos45', prosta((1, 1))), ('pion', prosta((0, 1))),
             ('w-dol', prosta((0, -1))), ('skos-dol', prosta((-1, -1))), ('luk', luk), ('zwrot', zwrot)]
    for klasa in ((Stary, P3D) if '--stary' in sys.argv else (P3D,)):
        for id, nazwa in POSTACIE:
            m = load(f'{R}/{id}/model.bytes'); wys = trasa_sceny(nazwa)[2]
            for opis, tr in trasy:
                print(f'{klasa.__name__:5s} {id:9s} {opis:9s} ' + jedz(klasa, m, wys, tr, 12 if opis != 'zwrot' else 9).opis())
            if klasa is P3D:
                mi, dlug = jedz_trasa(id, nazwa)
                print(f'{klasa.__name__:5s} {id:9s} {"trasa":9s} ' + mi.opis() + f'  ({dlug:.1f} j., 60 s ze sceny)')
                mi, dlug = jedz_trasa(id, nazwa, klatka=zaciecia)
                print(f'{klasa.__name__:5s} {id:9s} {"zaciecia":9s} ' + mi.opis() + '  (ta sama trasa, 30 kl./s z zacięciami 0,1…0,33 s)')
