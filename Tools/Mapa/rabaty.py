#!/usr/bin/env python3
"""Działające rabaty na mapie: ramy bez wnętrza i geometria wnętrza (17.10.2026).

Zdjęcie ma 14 rabat (6 w ogrodzie gracza i 4 pary do odblokowania). W grze każda rabata
pokazuje ziemię i rośliny ze stanu gracza (NativeGarden), więc z wycinka zdjęcia potrzebna
jest sama rama. Skrypt dla każdej rabaty:
  1. wyznacza wnętrze (ciemna ziemia otoczona deską) jako równoległobok na zdjęciu 2x,
     z możliwością ręcznej poprawki w obiekty.json (pole „wnetrze”: 4 punkty zdjęcia 1x),
  2. zapisuje ramę: wycinek z atlasu z przezroczystym wnętrzem
     (Assets/Art/Mapa/Rabaty/rama_<id>.png, ten sam pivot co sprite w atlasie),
  3. liczy przekształcenie afiniczne sprite'a ziemi gry (bed-soil-*.png, romb 208x160)
     na wnętrze rabaty i 6 miejsc na rośliny (siatka 3x2 w układzie rabaty).
Wynik: WORK/rabaty.json (czyta go unity.py) i podgląd Docs/Evidence/Mapa/rabaty-wnetrza.png.
Kolejność rabat = indeksy NativeGarden.beds (zapis gracza): 0–5 ogród, potem pary katalogu.
Rabaty 13–14 (indeksy 12–13) stoją na leśnej polanie pod zdjęciem (polana.py): wnętrze i rama
jak u rabat 15–16, przesunięte o „przesuniecie” z obiekty.json.
"""
import json

import cv2
import numpy as np

import polana
from common import ART, EVIDENCE, OBRAZ, PPU, ROOT, SCALE, TOOLS, WORK, ensure, load_json, save_json

# Indeks rabaty w zapisie gracza → obiekt zdjęcia. Ogród (0–5) w kolejności rabat sceny
# MojOgrodekSprite (Rabatka 1…6), dopasowanej do układu zdjęcia (MapaRabaty.Uklad w C#).
KOLEJNOSC = {
    0: 'rabata-1', 1: 'rabata-2', 2: 'rabata-3', 3: 'rabata-4', 4: 'rabata-5', 5: 'rabata-6',
    6: 'rabata-7', 7: 'rabata-8',        # para-08, tabliczka 1
    8: 'rabata-9', 9: 'rabata-10',       # para-10, tabliczka 4
    10: 'rabata-10a', 11: 'rabata-10b',  # para-12, tabliczka 10 (pole kwiatów)
    12: 'rabata-13', 13: 'rabata-14',    # para-14, tabliczka 13 (leśna polana pod zdjęciem)
    14: 'rabata-15', 15: 'rabata-16',    # para-16, tabliczka 15 (oranżeria)
}
SOIL = ROOT / 'Assets/ImportedEmber/bed-soil-ok.png'
W2, H2 = 941 * SCALE, 1672 * SCALE  # zdjęcie w skali SCALE (nazwa historyczna: 2x)


def swiat(p):
    """Piksel zdjęcia 2x → świat Unity (1 px zdjęcia = 0,01 j., środek w 0,0)."""
    return [round((p[0] - W2 / 2) / PPU, 5), round((H2 / 2 - p[1]) / PPU, 5)]


def rog_lgpd(pts):
    """Porządek rogów: lewy, górny, prawy, dolny (na obrazie y w dół)."""
    pts = np.asarray(pts, np.float64)
    c = pts.mean(0)
    ang = np.arctan2(pts[:, 1] - c[1], pts[:, 0] - c[0])
    pts = pts[np.argsort(ang)]  # od -pi: lewy-górny ... kierunek zgodny z ruchem wskazówek na obrazie
    # Lewy = najmniejsze x; dalej zgodnie z ruchem wskazówek zegara (na obrazie): górny, prawy, dolny.
    i = int(np.argmin(pts[:, 0]))
    pts = np.roll(pts, -i, axis=0)
    if pts[1, 1] > pts[3, 1]:
        pts = pts[[0, 3, 2, 1]]
    return pts


def rownoleglobok(q):
    """Najbliższy równoległobok (uśrednione przeciwległe boki, ten sam środek)."""
    L, T, R, B = q
    c = q.mean(0)
    a = ((R - T) + (B - L)) / 2  # bok „w prawo-w dół”
    b = ((T - L) + (R - B)) / 2  # bok „w prawo-w górę”
    L2 = c - a / 2 - b / 2
    return np.array([L2, L2 + b, L2 + a + b, L2 + a])


def wykryj(img, hsv, box2):
    x0, y0, x1, y1 = box2
    pad = 24
    x0, y0, x1, y1 = max(0, x0 - pad), max(0, y0 - pad), min(W2, x1 + pad), min(H2, y1 + pad)
    h = hsv[y0:y1, x0:x1].astype(int)
    H, S, V = h[..., 0], h[..., 1], h[..., 2]
    soil = (V < 150) & ~((H >= 8) & (H <= 22) & (S > 110) & (V > 120))
    m = soil.astype(np.uint8) * 255
    m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (21, 21)))
    m = cv2.morphologyEx(m, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9)))
    n, lab, st, cen = cv2.connectedComponentsWithStats(m)
    c = np.array([(x1 - x0) / 2, (y1 - y0) / 2])
    best, bd = None, 1e9
    for i in range(1, n):
        if st[i, cv2.CC_STAT_AREA] < 500:
            continue
        dd = np.linalg.norm(cen[i] - c)
        if dd < bd:
            best, bd = i, dd
    comp = (lab == best).astype(np.uint8)
    cnts, _ = cv2.findContours(comp, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    hull = cv2.convexHull(max(cnts, key=cv2.contourArea))
    eps = 2
    while True:
        ap = cv2.approxPolyDP(hull, eps, True)
        if len(ap) <= 4:
            break
        eps += 1
    return ap.reshape(-1, 2).astype(np.float64) + [x0, y0]


def romb_ziemi():
    """Rogi górnej powierzchni rombu ziemi gry (piksele sprite'a, y w dół) i jego rozmiar."""
    im = cv2.imread(str(SOIL), cv2.IMREAD_UNCHANGED)
    a = im[..., 3] > 128
    ys, xs = np.nonzero(a)
    L = np.array([xs.min(), ys[xs == xs.min()].mean()])
    R = np.array([xs.max(), ys[xs == xs.max()].mean()])
    T = np.array([xs[ys == ys.min()].mean(), ys.min()])
    B = L + R - T
    return np.array([L, T, R, B]), im.shape[1], im.shape[0]


def afiniczne(src, dst):
    """Macierz 2x2 i przesunięcie: dst ≈ A·src + t (najmniejsze kwadraty po 4 rogach)."""
    X = np.hstack([src, np.ones((len(src), 1))])
    sol, *_ = np.linalg.lstsq(X, dst, rcond=None)
    A = sol[:2].T
    t = sol[2]
    return A, t


def rozklad(A):
    """A = R(k1)·diag(sx, sy)·R(k2) — dwa zagnieżdżone Transformy Unity (rodzic: obrót k1 i skala,
    dziecko: obrót k2). Kąty w stopniach, przeciwnie do ruchu wskazówek (oś y w górę)."""
    U, s, Vt = np.linalg.svd(A)
    if np.linalg.det(U) < 0:
        U[:, 1] *= -1
        s = s.copy()
        s[1] *= -1
    if np.linalg.det(Vt) < 0:
        Vt[1, :] *= -1
        s = s.copy()
        s[1] *= -1
    k1 = np.degrees(np.arctan2(U[1, 0], U[0, 0]))
    k2 = np.degrees(np.arctan2(Vt[1, 0], Vt[0, 0]))
    return float(k1), float(s[0]), float(s[1]), float(k2)


def main():
    spec = load_json(TOOLS / 'obiekty.json')
    uklad = load_json(WORK / 'uklad.json')
    img = cv2.imread(str(OBRAZ), cv2.IMREAD_COLOR)
    hsv = cv2.cvtColor(img, cv2.COLOR_BGR2HSV)
    sprites = {s['id']: s for s in uklad['sprite'] + polana.dodatki(uklad)}
    adnot = {o['id']: o for o in spec['obiekty']}
    pages = {}
    soil_q, soil_w, soil_h = romb_ziemi()
    # Lokalne współrzędne sprite'a ziemi (PPU 100, pivot dół-środek, y w górę).
    soil_local = np.stack([(soil_q[:, 0] - soil_w / 2) / 100.0, (soil_h - soil_q[:, 1]) / 100.0], 1)
    out_dir = ensure(ART / 'Rabaty')
    wynik = []
    podglad = img.copy()
    for indeks, oid in sorted(KOLEJNOSC.items()):
        s = sprites[oid]
        # Rabata polany: geometria wzoru ze zdjęcia przesunięta na polanę.
        wzor = sprites[s.get('wzor', oid)]
        o = adnot[wzor['id']]
        box2 = [v * SCALE for v in wzor['box_zdjecie']]
        if o.get('wnetrze'):
            q = np.array(o['wnetrze'], np.float64) * SCALE
        else:
            q = wykryj(img, hsv, box2)
        q = rownoleglobok(rog_lgpd(q)) + np.array(s.get('przesuniecie', [0, 0]), np.float64) * SCALE
        # Rama: wycinek atlasu z przezroczystym wnętrzem (wnętrze zwężone o 1 px pod deskę).
        p = s['strona']
        if p not in pages:
            pages[p] = cv2.imread(str(ART / f'Obiekty/mapa_obiekty_{p}.png'), cv2.IMREAD_UNCHANGED)
        page = pages[p]
        r = s['rect']
        top = page.shape[0] - (r['y'] + r['h'])
        crop = page[top:top + r['h'], r['x']:r['x'] + r['w']].copy()
        px = s['pozycja'][0] * PPU + W2 / 2
        py = H2 / 2 - s['pozycja'][1] * PPU
        left = px - s['pivot']['x'] * r['w']
        topy = py - (1 - s['pivot']['y']) * r['h']
        c = q.mean(0)
        q_in = c + (q - c) * 0.985
        poly = np.round((q_in - [left, topy]) * 4).astype(np.int32)
        mask = np.zeros(crop.shape[:2], np.uint8)
        cv2.fillPoly(mask, [poly], 255, lineType=cv2.LINE_AA, shift=2)
        crop[..., 3] = (crop[..., 3].astype(np.float32) * (1 - mask / 255.0)).astype(np.uint8)
        cv2.imwrite(str(out_dir / f'rama_{oid}.png'), crop, [cv2.IMWRITE_PNG_COMPRESSION, 9])
        # Ziemia: romb sprite'a gry → wnętrze rabaty (świat).
        qw = np.array([swiat(v) for v in q])
        A, t = afiniczne(soil_local, qw)
        k1, sx, sy, k2 = rozklad(A)
        # Rośliny: siatka 3x2 wzdłuż dłuższego boku; współrzędne (u, v) w równoległoboku L-T-R-B.
        L, T, R, B = qw
        a = B - L   # w prawo-w dół
        b = T - L   # w prawo-w górę
        dl_a, dl_b = np.linalg.norm(a), np.linalg.norm(b)
        miejsca = []
        if dl_a >= dl_b:
            uv = [(u, v) for v in (0.27, 0.73) for u in (0.18, 0.5, 0.82)]
        else:
            uv = [(u, v) for u in (0.27, 0.73) for v in (0.18, 0.5, 0.82)]
        for u, v in uv:
            w = L + a * u + b * v
            miejsca.append([round(float(w[0]), 4), round(float(w[1]), 4)])
        # Rośliny od tyłu do przodu (wyższy y = dalej) — kolejność rysowania rośnie ku przodowi.
        miejsca.sort(key=lambda m: -m[1])
        szer = min(dl_a, dl_b)
        wynik.append({
            'indeks': indeks, 'id': oid, 'miejsce': s['miejsce'], 'kolejnosc': s['kolejnosc'],
            'rama': f'Assets/Art/Mapa/Rabaty/rama_{oid}.png',
            'pivot': [s['pivot']['x'], s['pivot']['y']],
            'wnetrze': [[round(float(v[0]), 4), round(float(v[1]), 4)] for v in qw],
            'ziemia': {'x': round(float(t[0]), 5), 'y': round(float(t[1]), 5), 'obrot': round(k1, 4),
                       'sx': round(sx, 5), 'sy': round(sy, 5), 'obrot2': round(k2, 4)},
            'rosliny': miejsca,
            # Docelowa szerokość dojrzałej rośliny w świecie (~45% krótszego boku wnętrza).
            'roslina': round(float(szer * 0.62), 4),
        })
        cv2.polylines(podglad, [np.round(q).astype(np.int32)], True, (0, 0, 255), 2)
        for m in miejsca:
            x = int(round(m[0] * PPU + W2 / 2))
            y = int(round(H2 / 2 - m[1] * PPU))
            cv2.circle(podglad, (x, y), 4, (255, 255, 0), -1)
        cv2.putText(podglad, str(indeks), tuple(np.round(q[0]).astype(int) + [6, 0]), cv2.FONT_HERSHEY_SIMPLEX, 0.8, (0, 0, 255), 2)
    save_json(WORK / 'rabaty.json', {'ziemia_sprite': [soil_w, soil_h], 'rabaty': wynik})
    # Podgląd: kadr ogrodu i dolna część mapy.
    ensure(EVIDENCE)
    crop = podglad[725 * SCALE:1600 * SCALE, 190 * SCALE:1025 * SCALE]
    cv2.imwrite(str(EVIDENCE / 'rabaty-wnetrza.png'), cv2.resize(crop, None, fx=1.2 / SCALE, fy=1.2 / SCALE), [cv2.IMWRITE_PNG_COMPRESSION, 9])
    print('rabaty:', len(wynik))


if __name__ == '__main__':
    main()
