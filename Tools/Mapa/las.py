#!/usr/bin/env python3
"""Las poza kadrem zdjęcia: pasy nad, pod i po bokach mapy, żeby na każdym telefonie
całe zdjęcie było widoczne 1:1 (wyższe ekrany pokazują więcej lasu zamiast pustki).

Drzewa = czyste egzemplarze z biblioteki (biblioteka.py) na wspólnym arkuszu
Assets/Art/Mapa/Las/mapa_las.png (jedna tekstura -> batching). Podłoże pasów:
Assets/Art/Mapa/Las/las_{gora,dol,lewo,prawo}.png. Pod zdjęciem leży leśna polana z Rabatami 13–14
(polana.py, pole „polana” w obiekty.json): jasna trawa, droga ze zdjęcia doprowadzona do placu, bez drzew.
Wynik: WORK/las.json (pozycje w pikselach zdjęcia, skala, odbicie, odcień, kolejność).
"""
import cv2
import numpy as np

import polana
from common import ART, OBRAZ, PPU, SCALE, WORK, ensure, load_json, save_json

GORA, DOL, BOK = 280, 280, 0            # pasy w pikselach zdjęcia (boki zbędne: telefon pokazuje pełną szerokość)
W1, H1 = 941, 1672
# Tylko kompletne sylwetki odebrane na magencie (18.10.2026) oraz trzy fizyczne iglaki
# z przeglądu sylwetek (sylwetki.py: 086, 050/051, 052/053) — 6 wzorców zamiast 3.
# Pozostale 12 PNG zostaje w bibliotece jako referencje; nie klonujemy ich w lesie.
SKLAD = [('swierk_01', 3), ('swierk_04', 3), ('swierk_07', 2), ('swierk_086', 2), ('swierk_050', 2), ('swierk_052', 2)]
PAD = 4
# Kolejność rysowania rzędu przykrywającego górną krawędź zdjęcia (ponad drzewami z podstawą do ~wiersza 200).
PRZYKRYCIE = 200


def podloze(w, h, seed, sciezka=None):
    """Runo leśne: ciemniejsza trawa z łagodnym szumem (w 2x). sciezka = (x0, x1, kolor, od_gory)
    przedłuża drogę ze zdjęcia w głąb lasu (zwęża się i znika pod drzewami)."""
    rng = np.random.default_rng(seed)
    w2, h2 = w * SCALE, h * SCALE
    base = np.array([78, 168, 122], np.float32)  # BGR, ton trawy w półcieniu (jak luki w lesie zdjęcia)
    n = rng.normal(0, 1, (h2 // 6 + 2, w2 // 6 + 2)).astype(np.float32)
    n = cv2.resize(cv2.GaussianBlur(n, (0, 0), 1.5), (w2, h2), interpolation=cv2.INTER_CUBIC)
    f = cv2.GaussianBlur(rng.normal(0, 1, (h2, w2)).astype(np.float32), (0, 0), 0.8)
    img = base + (n * 9 + f * 3)[..., None] * np.array([0.6, 1.0, 0.7], np.float32)
    if sciezka:
        x0, x1, kolor, od_gory = sciezka
        yy = np.arange(h2, dtype=np.float32)
        d = (h2 - yy) if od_gory else yy          # odległość od krawędzi zdjęcia
        t_ = np.clip(d / (h2 * 0.75), 0, 1)
        c = np.full_like(t_, (x0 + x1) * SCALE / 2)
        half = (x1 - x0) * SCALE / 2 * (1 - 0.55 * t_)
        xs = np.arange(w2, dtype=np.float32)[None, :]
        dist = np.abs(xs - c[:, None]) - half[:, None]
        a = np.clip(0.5 - dist / 3.0, 0, 1) * (1 - t_[:, None] ** 2)
        brzeg = np.clip(1 - np.abs(dist) / 5.0, 0, 1) * 0.25
        col = np.array(kolor, np.float32) * (1 - brzeg[..., None]) + np.array(kolor, np.float32) * 0.78 * brzeg[..., None]
        img = img * (1 - a[..., None]) + col * a[..., None]
    return np.clip(img, 0, 255).astype(np.uint8)


def main():
    lib = load_json(WORK / 'biblioteka_drzew.json')
    by = {e['nazwa']: e for e in lib}
    out_dir = ensure(ART / 'Las')
    # Arkusz drzew lasu.
    imgs = {n: cv2.imread(str(ART / 'Biblioteka' / f'{n}.png'), cv2.IMREAD_UNCHANGED) for n, _ in SKLAD}
    x, y, row_h, sheet_w = PAD, PAD, 0, 1024
    rects = {}
    for n, _ in SKLAD:
        h, w = imgs[n].shape[:2]
        if x + w + PAD > sheet_w:
            x, y, row_h = PAD, y + row_h + 2 * PAD, 0
        rects[n] = (x, y, w, h)
        x += w + 2 * PAD
        row_h = max(row_h, h)
    sheet_h = 1 << (y + row_h + PAD - 1).bit_length()
    sheet = np.zeros((sheet_h, sheet_w, 4), np.uint8)
    for n, (x, y, w, h) in rects.items():
        sheet[y:y + h, x:x + w] = imgs[n]
    cv2.imwrite(str(out_dir / 'mapa_las.png'), sheet, [cv2.IMWRITE_PNG_COMPRESSION, 9])
    sprites = [{'nazwa': n, 'rect': {'x': x, 'y': sheet_h - (y + h), 'w': w, 'h': h},
                'pivot': {'x': by[n]['pivot'][0], 'y': by[n]['pivot'][1]}} for n, (x, y, w, h) in rects.items()]

    # Podłoże pasów (świat: x od 0 do W1, y od -GORA do H1+DOL w pikselach zdjęcia).
    ref = cv2.imread(str(OBRAZ))
    g = np.load(WORK / 'podloze.npz')
    sc = g['sciezka']

    def droga(row):
        xs = np.nonzero(sc[row])[0]
        if len(xs) == 0:
            return None
        x0, x1 = int(xs.min()), int(xs.max())
        kol = np.median(ref[row * SCALE, x0 * SCALE:x1 * SCALE].reshape(-1, 3), axis=0)
        return x0, x1, [float(v) for v in kol]

    dg, dd = droga(1), droga(H1 - 2)
    pasy = {'gora': (0, -GORA, W1, GORA), 'dol': (0, H1, W1, DOL)}
    L = np.load(WORK / 'etykiety.npy')
    # Leśna polana pod zdjęciem (Rabaty 13–14): droga ze zdjęcia dochodzi do jej placu.
    pol = polana.spec()
    pol_box = polana.obszar(load_json(WORK / 'uklad.json'), pol) if pol else None
    cv2.imwrite(str(out_dir / 'las_gora.png'), podloze(W1, GORA, 30, dg and (dg[0], dg[1], dg[2], True)), [cv2.IMWRITE_PNG_COMPRESSION, 9])
    dol = podloze(W1, DOL, 31, None if pol else dd and (dd[0], dd[1], dd[2], False))
    if pol:
        trawa = g['trawa'] & (L == 0)
        trawa[:H1 // 2] = False
        kolor_trawy = np.median(ref[np.repeat(np.repeat(trawa, SCALE, 0), SCALE, 1)].reshape(-1, 3), axis=0)
        dol = polana.maluj(dol, H1, kolor_trawy, dd[2], dd and (dd[0], dd[1]), pol, SCALE)
        # Bez szwu na styku ze zdjęciem (polana odsłania krawędź przy drodze): pierwsze wiersze runa
        # przechodzą płynnie z przedłużenia ostatniego wiersza (lustro dawałoby „jodełkę” na skośnej krawędzi
        # drogi). Nad polaną widać prawdziwe piksele zdjęcia (także trawę z wycinków obiektów), więc tam
        # przedłużenie bierze zdjęcie, dalej — podłoże.
        pz = cv2.imread(str(ART / 'Podloze/mapa_podloze.png'), cv2.IMREAD_COLOR)
        R = 24 * SCALE
        xs = np.arange(pz.shape[1], dtype=np.float32) / SCALE
        zz = np.clip(1 - (np.abs(xs - pol['srodek'][0]) - pol['promien'][0]) / 30.0, 0, 1)[:, None]
        wiersz = ref[-1].astype(np.float32) * zz + pz[-1].astype(np.float32) * (1 - zz)
        odb = np.repeat(wiersz[None], R, axis=0)
        w = np.linspace(1, 0, R, dtype=np.float32)
        w = (w * w * (3 - 2 * w))[:, None, None]
        dol[:R] = np.clip(odb * w + dol[:R].astype(np.float32) * (1 - w), 0, 255).astype(np.uint8)
    cv2.imwrite(str(out_dir / 'las_dol.png'), dol, [cv2.IMWRITE_PNG_COMPRESSION, 9])
    meta = load_json(WORK / 'obiekty_seg.json')
    roslina = np.array([False] + [o['zrodlo'] == 'segmentacja' for o in meta])

    def wolne(x, y):
        """Drzewo nie stoi na drodze (w zdjęciu i na jej przedłużeniu) ani na konstrukcji."""
        xi = int(round(x))
        if pol and y > H1:
            if polana.bez_drzew(x, y, pol, pol_box):
                return False
            # Droga do placu polany: łuk od krawędzi zdjęcia do środka placu (jak w polana.maluj).
            px, py = pol['plac'][0], pol['plac'][1]
            t_ = float(np.clip((y - H1) / max(1.0, py - H1), 0, 1))
            t_ = t_ * t_ * (3 - 2 * t_)
            c = (dd[0] + dd[1]) / 2 * (1 - t_) + px * t_
            half = (dd[1] - dd[0]) / 2 * (1 - 0.15 * t_)
            return not (y <= py and abs(xi - c) < half + 10)
        for d_, za in ((dg, y < 0), (dd, y > H1)):
            if d_ and za:
                glab = -y if y < 0 else y - H1
                t_ = min(1.0, glab / (GORA * 0.75))
                half = (d_[1] - d_[0]) / 2 * (1 - 0.55 * t_)
                if abs(xi - (d_[0] + d_[1]) / 2) < half + 10 and t_ < 0.95:
                    return False
        if 0 <= y < H1 and 0 <= xi < W1:
            k = L[int(y), xi]
            return bool(roslina[k]) or (k == 0 and not sc[int(y), xi] and not g['woda'][int(y), xi])
        return True

    # Rozmieszczenie: siatka z rozrzutem, gęsto (korony nachodzą jak na zdjęciu).
    rng = np.random.default_rng(2026)
    names = [n for n, _ in SKLAD]
    wts = np.array([w for _, w in SKLAD], np.float64)
    wts /= wts.sum()
    drzewa = []

    def dodaj(x, y, odl, przykrywa=False):
        if not wolne(x, y):
            return
        n = names[rng.choice(len(names), p=wts)]
        s = float(rng.uniform(1.05, 1.25) if przykrywa else rng.uniform(0.85, 1.15))
        ton = float(np.clip(1.0 - 0.0006 * odl, 0.82, 1.0))
        drzewa.append({'sprite': n, 'x': round(float(x), 1), 'y': round(float(y), 1), 'skala': round(s, 3),
                       'odbicie': bool(rng.random() < 0.5), 'ton': round(ton, 3), 'przykrywa': przykrywa})

    dx, dy = 44, 30
    # Góra i dół: podstawy od krawędzi zdjęcia na zewnątrz. Pierwszy rząd (y = 30) wchodzi w zdjęcie
    # i rysuje się PRZED uciętymi koronami górnego rzędu zdjęcia (kolejność PRZYKRYCIE), więc zakrywa
    # proste cięcie na krawędzi (drzewa tylko na roślinności, nie na drodze/wodzie/konstrukcjach).
    for j, yy in enumerate(np.arange(30, -GORA, -dy)):
        for xx in np.arange(-10 + (j % 2) * dx / 2, W1 + 10, dx):
            dodaj(xx + rng.uniform(-12, 12), yy + rng.uniform(-6, 6), max(0, -yy), przykrywa=(j == 0))
    for j, yy in enumerate(np.arange(H1 + 26, H1 + DOL + 90, dy)):
        for xx in np.arange(-10 + (j % 2) * dx / 2, W1 + 10, dx):
            dodaj(xx + rng.uniform(-12, 12), yy + rng.uniform(-8, 8), yy - H1)
    for d in drzewa:
        d['kolejnosc'] = PRZYKRYCIE + int(round(d['y'])) if d.pop('przykrywa') else int(round(d['y']))
    save_json(WORK / 'las.json', {'sprite': sprites, 'arkusz': [sheet_w, sheet_h], 'pasy': pasy, 'drzewa': drzewa,
                                  'granice_px': [0, -GORA, W1, H1 + GORA + DOL]})
    print('drzewa lasu:', len(drzewa), 'arkusz', sheet_w, sheet_h)


if __name__ == '__main__':
    main()
