#!/usr/bin/env python3
"""Leśna polana pod zdjęciem: Rabaty 13–14 (para-14, stopień 13) i tabliczka „13” (17.10.2026).

Zdjęcie właściciela ma 14 rabat (indeksy zapisu 0–11 i 14–15). Para-14 (indeksy 12–13) nie ma na nim
miejsca: każdy wolny skrawek trawy jest za mały na dwie rabaty. Polana leży więc w lesie dorysowanym
pod zdjęciem (las.py), na końcu drogi na południe, i kadr zdjęcia zostaje 1:1.
Rabaty są kopiami rabat 15–16 (ten sam sprite atlasu, osobna rama), tabliczka to tabliczka 4
(najczystszy wycinek) z liczbą 13 (czcionka gry Baloo 2). Opis polany: pole „polana” w obiekty.json (piksele zdjęcia 1x,
y > 1672 = pod zdjęciem). Moduł wołają las.py (runo polany, bez drzew), rabaty.py (wnętrza rabat)
i unity.py (obiekty, miejsce m13, tekstura tabliczki).
"""
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

from common import ROOT, TOOLS, load_json

CZCIONKA = ROOT / 'Assets/Fonts/Baloo2-Bold.ttf'


def spec():
    return load_json(TOOLS / 'obiekty.json').get('polana')


def _przesun(w, dx, dy):
    b = w['box_zdjecie']
    return {
        'pozycja': [round(w['pozycja'][0] + dx * 0.01, 5), round(w['pozycja'][1] - dy * 0.01, 5)],
        'box_zdjecie': [b[0] + dx, b[1] + dy, b[2] + dx, b[3] + dy],
        # Kolejność rysowania = wiersz podstawy (tabliczki „przod”: + stała), więc przesuwa się z y.
        'kolejnosc': w['kolejnosc'] + dy,
    }


def dodatki(uklad, p=None):
    """Obiekty polany w formacie uklad['sprite'] (+ wzor, przesuniecie; tabliczka: tekstura zamiast atlasu)."""
    p = p if p is not None else spec()
    if not p:
        return []
    by = {s['id']: s for s in uklad['sprite']}
    out = []
    for r in p['rabaty']:
        w = by[r['wzor']]
        dx, dy = r['przesuniecie']
        s = dict(w, id=r['id'], miejsce=p['miejsce'], zrodlo='polana', wzor=w['id'], przesuniecie=[dx, dy], indeks=r['indeks'])
        s.update(_przesun(w, dx, dy))
        out.append(s)
    t = p['tabliczka']
    w = by[t['wzor']]
    dx, dy = t['przesuniecie']
    s = dict(w, id=t['id'], miejsce=p['miejsce'], zrodlo='polana', wzor=w['id'], przesuniecie=[dx, dy],
             liczba=t['liczba'], tekstura=f"Assets/Art/Mapa/Polana/tabliczka_{t['liczba']}.png")
    s.update(_przesun(w, dx, dy))
    out.append(s)
    return out


def obszar(uklad, p=None):
    """Prostokąt [x0, y0, x1, y1] (piksele zdjęcia) obejmujący obiekty polany."""
    d = dodatki(uklad, p)
    if not d:
        return None
    return [min(s['box_zdjecie'][0] for s in d), min(s['box_zdjecie'][1] for s in d),
            max(s['box_zdjecie'][2] for s in d), max(s['box_zdjecie'][3] for s in d)]


def bez_drzew(x, y, p, rabaty_box):
    """Czy drzewo z podstawą (x, y) zasłoniłoby polanę: wnętrze polany i pas przed rabatami
    (korony drzew stojących niżej, bliżej widza, sięgają ~90 px w górę)."""
    cx, cy = p['srodek']
    rx, ry = p['promien']
    if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 < 1:
        return True
    x0, _, x1, y1 = rabaty_box
    return x0 - 40 <= x <= x1 + 40 and y1 - 10 <= y <= y1 + 95


def _elipsa(w2, h2, cx, cy, rx, ry, rng, falowanie=0.06):
    """Odległość eliptyczna (1 = brzeg) z łagodnie pofalowanym brzegiem — jak działki na zdjęciu."""
    yy, xx = np.mgrid[0:h2, 0:w2].astype(np.float32)
    kat = np.arctan2((yy - cy) / ry, (xx - cx) / rx)
    fala = np.zeros_like(kat)
    for k, faza, amp in zip((3, 5, 7), rng.uniform(0, 6.28, 3), (1.0, 0.6, 0.4)):
        fala += amp * np.sin(k * kat + faza)
    return np.sqrt(((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2) * (1 + falowanie * fala / 2.0)


def maluj(img, y_pasa, kolor_trawy, kolor_drogi, droga, p, scale):
    """Runo polany na pasie lasu pod zdjęciem (img w 2x, y_pasa = wiersz zdjęcia górnej krawędzi pasa).
    droga = (x0, x1) drogi w ostatnim wierszu zdjęcia: przedłużenie dochodzi do placu przed rabatami."""
    rng = np.random.default_rng(13)
    h2, w2 = img.shape[:2]
    img = img.astype(np.float32)
    s = scale
    cx, cy = p['srodek'][0] * s, (p['srodek'][1] - y_pasa) * s
    rx, ry = p['promien'][0] * s, p['promien'][1] * s
    # 1. Jasna trawa polany (szum runa zostaje, zmienia się ton) z miękkim brzegiem w cieniu drzew.
    d = _elipsa(w2, h2, cx, cy, rx, ry, rng)
    a = np.clip((1.0 - d) / 0.18, 0, 1)
    a = a * a * (3 - 2 * a)
    runo = img.mean((0, 1))
    trawa = img - runo + np.array(kolor_trawy, np.float32)
    img = img * (1 - a[..., None]) + trawa * a[..., None]
    kol = np.array(kolor_drogi, np.float32)
    # 2. Droga ze zdjęcia: od krawędzi zdjęcia łukiem do środka placu (bez zwężania jak w zwykłym lesie).
    px, py, prx, pry = p['plac']
    if droga:
        x0, x1 = droga
        yy = np.arange(h2, dtype=np.float32)
        y_end = (py - y_pasa) * s
        t = np.clip(yy / max(1.0, y_end), 0, 1)
        t = t * t * (3 - 2 * t)
        c = ((x0 + x1) / 2 * (1 - t) + px * t) * s
        half = (x1 - x0) / 2 * s * (1 - 0.15 * t)
        xs = np.arange(w2, dtype=np.float32)[None, :]
        dist = np.abs(xs - c[:, None]) - half[:, None]
        ad = np.clip(0.5 - dist / 3.0, 0, 1) * (yy <= y_end)[:, None]
        brzeg = np.clip(1 - np.abs(dist) / 5.0, 0, 1) * 0.25
        col = kol * (1 - brzeg[..., None]) + kol * 0.78 * brzeg[..., None]
        img = img * (1 - ad[..., None]) + col * ad[..., None]
    # 3. Piaszczysty plac pod rabatami (jak plac przed oranżerią), ciemniejszy obrys.
    d = _elipsa(w2, h2, px * s, (py - y_pasa) * s, prx * s, pry * s, rng, 0.03)
    ap = np.clip((1.0 - d) * (min(prx, pry) * s) / 2.0, 0, 1)
    brzeg = np.clip(1 - np.abs(1.0 - d) * (min(prx, pry) * s) / 6.0, 0, 1) * 0.22
    szum = cv2.GaussianBlur(rng.normal(0, 1, (h2, w2)).astype(np.float32), (0, 0), 1.2)[..., None] * 4
    col = kol * (1 - brzeg[..., None]) + kol * 0.8 * brzeg[..., None] + szum
    img = img * (1 - ap[..., None]) + col * ap[..., None]
    return np.clip(img, 0, 255).astype(np.uint8)


def tabliczka(rgba, liczba):
    """Tabliczka wzoru z inną liczbą: cyfry zdjęcia zamalowane kolorem deski, nowa liczba czcionką gry
    (wysokość, kolor i środek jak cyfry zdjęcia)."""
    bgr = np.ascontiguousarray(rgba[..., :3])
    a = rgba[..., 3]
    hsv = cv2.cvtColor(bgr, cv2.COLOR_BGR2HSV)
    inner = cv2.erode((a == 255).astype(np.uint8), np.ones((15, 15), np.uint8)).astype(bool)
    # The broad plank has many opaque pixels per row; the narrow post is excluded.
    # A fixed fraction of the full sprite height included the post on the page-1 sign.
    widths = inner.sum(axis=1)
    rows = np.flatnonzero(widths >= 0.6 * widths.max())
    board = inner.copy()
    board[:rows.min()] = False
    board[rows.max() + 1:] = False
    # Cyfry zdjęcia są prawie czarne; cienie deski są jaśniejsze (V > 100).
    ciemne = board & (hsv[..., 2] < 95)
    n, lab, st, _ = cv2.connectedComponentsWithStats(ciemne.astype(np.uint8), 8)
    # Cyfry to zwarte plamy; ciemny brzeg deski jest długi (szerszy/wyższy niż 60% deski).
    bw = np.ptp(np.nonzero(board.any(0))[0]) + 1
    bh = np.ptp(np.nonzero(board.any(1))[0]) + 1
    cyfry = np.isin(lab, [i for i in range(1, n) if st[i, cv2.CC_STAT_AREA] >= 40
                          and st[i, cv2.CC_STAT_WIDTH] < 0.6 * bw and st[i, cv2.CC_STAT_HEIGHT] < 0.6 * bh])
    ys, xs = np.nonzero(cyfry)
    y0, y1, x0, x1 = ys.min(), ys.max(), xs.min(), xs.max()
    kolor = np.median(bgr[cyfry], axis=0)
    maska = cv2.dilate(cyfry.astype(np.uint8), np.ones((7, 7), np.uint8))
    czysta = cv2.inpaint(bgr, maska, 7, cv2.INPAINT_TELEA).astype(np.float32)
    # Liczba renderowana 4x i zmniejszona (gładkie krawędzie); wysokość cyfr = wysokość cyfr zdjęcia.
    k = 4
    font = ImageFont.truetype(str(CZCIONKA), 100 * k)
    l, t, r, b = font.getbbox(liczba)
    rozmiar = int(round(100 * k * (y1 - y0 + 1) * k / (b - t)))
    font = ImageFont.truetype(str(CZCIONKA), rozmiar)
    l, t, r, b = font.getbbox(liczba)
    H, W = bgr.shape[:2]
    pl = Image.new('L', (W * k, H * k), 0)
    cx, cy = (x0 + x1 + 1) / 2 * k, (y0 + y1 + 1) / 2 * k
    ImageDraw.Draw(pl).text((cx - (l + r) / 2, cy - (t + b) / 2), liczba, fill=255, font=font)
    m = np.asarray(pl.resize((W, H), Image.LANCZOS), np.float32)[..., None] / 255.0
    out = rgba.copy()
    out[..., :3] = np.clip(czysta * (1 - m) + kolor * m, 0, 255).astype(np.uint8)
    return out
