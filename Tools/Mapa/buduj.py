#!/usr/bin/env python3
"""Budowa assetów mapy (SCALE x, źródło: zdjęcie wyostrzone AI): podłoże, atlasy obiektów, układ dla sceny.

Wejście: WORK/etykiety.npy, WORK/obiekty_seg.json (segmentuj.py), zdjęcie wzorca.
Wyjście:
  Assets/Art/Mapa/Podloze/mapa_podloze.png      — trawa/ścieżki/woda, pod obiektami wypełnione
  Assets/Art/Mapa/Obiekty/mapa_obiekty_N.png    — atlasy sprite'ów (Sprite Mode: Multiple)
  WORK/uklad.json                                — sprite'y, prostokąty, pivoty, pozycje świata
"""
import hashlib

import cv2
import numpy as np
from scipy import ndimage

import wyciecia
import kepy
import sylwetka074
import sylwetki
import tabliczki
from common import ART, OBRAZ, PPU, SCALE, WORK, ensure, load_json, load_ref, save_json, upscale

PAGE = 4096
PAD = 4


def upscaled_image():
    cache = OBRAZ
    if cache.exists():
        return cv2.imread(str(cache), cv2.IMREAD_COLOR)
    up = upscale(load_ref())
    cv2.imwrite(str(cache), up)
    return up


def labels_2x(L):
    """Etykiety 2x: najbliższy sąsiad + filtr dominanty 3x3 (gładsze brzegi, nadal partycja)."""
    Lz = cv2.resize(L, (L.shape[1] * SCALE, L.shape[0] * SCALE), interpolation=cv2.INTER_NEAREST)
    pad = np.pad(Lz, 1, mode='edge')
    stack = np.stack([pad[dy:dy + Lz.shape[0], dx:dx + Lz.shape[1]] for dy in range(3) for dx in range(3)])
    center = stack[4]
    # Dominanta: piksel przejmuje etykietę, jeśli ma ją >=6 z 9 sąsiadów.
    best, bestc = center.copy(), np.zeros_like(center)
    for k in range(9):
        c = (stack == stack[k]).sum(0)
        better = c > bestc
        best[better], bestc[better] = stack[k][better], c[better]
    return np.where(bestc >= 6, best, center)


def push_pull(img, known):
    """Wypełnienie nieznanych pikseli średnią wieloskalową (gładko, bez smug)."""
    img = img.astype(np.float32)
    w = known.astype(np.float32)
    levels = []
    cur, cw = img * w[..., None], w
    while min(cur.shape[:2]) > 4:
        levels.append((cur, cw))
        cur = cv2.pyrDown(cur)
        cw = cv2.pyrDown(cw)
    filled = cur / np.maximum(cw[..., None], 1e-6)
    for cur, cw in reversed(levels):
        up = cv2.resize(filled, (cur.shape[1], cur.shape[0]), interpolation=cv2.INTER_LINEAR)
        a = np.clip(cw * 4, 0, 1)[..., None]
        filled = a * (cur / np.maximum(cw[..., None], 1e-6)) + (1 - a) * up
    return filled


# Pas odsłaniany ruchem kępy (wiatr + dotyk ≤ ~7 tekseli 3x): pod brzegiem obiektu podłoże
# kontynuuje to, co widać tuż obok niego (trawę, ścieżkę, płot za drzewem), a nie globalny ton klasy.
ODSL_PIERSCIEN = 2    # teksele AA obrysu własnej kępy pomijane jako źródło (ciemny kontur nie wycieka)
ODSL_MARGINES = 24    # zasięg kontekstu wokół kępy
ODSL_PELNY = 8.0      # do tej odległości od kontekstu — sam kontekst
ODSL_PRZEJSCIE = 10.0  # dalej łagodne przejście do wypełnienia klas
ODSL_INPAINT = 4      # promień Telea: linie kontekstu (szczeble płotu, brzeg ścieżki) biegną dalej pod kępą
ODSL_AA = 3           # teksele podłoża ≤ tyle od obiektu: AA jego obrysu jedzie ze sprite'em (bez nieruchomych „duchów”)
ODSL_OBRYS = 0        # graniczne teksele innych obiektów (± tyle dodatkowo) nie są kontekstem: bez wciągania ich AA
ODSL_KRAWEDZ = 36     # górny/dolny pas zdjęcia zostaje przy wypełnieniu klas — las.py przedłuża z niego szew w las


def grupy_etykiet(meta, wiatr):
    """Etykieta k → numer grupy: segmenty jednej kępy wiatru ruszają się razem, więc tworzą jedną grupę."""
    nazwy, grupy = {}, np.zeros(len(meta) + 1, np.int32)
    for k, o in enumerate(meta, start=1):
        klucz = wiatr.get(o['id'], {}).get('kepa_wiatru') or o['id']
        grupy[k] = nazwy.setdefault(klucz, len(nazwy) + 1)
    return grupy


def pierscien_aa(Lz, r=ODSL_AA):
    """Etykieta najbliższego obiektu dla tekseli podłoża ≤ r od niego (0 = dalej). Te teksele to zwykle
    antyaliasing obrysu obiektu: sprite obiektu nosi je z pełną alfą, więc ruszają się razem z nim."""
    d, (iy, ix) = ndimage.distance_transform_edt(Lz == 0, return_indices=True)
    wl = Lz[iy, ix].astype(np.int32)
    wl[(Lz != 0) | (d > r)] = 0
    return wl


def odsloniecie(out, img, Lz, grupy, wl=None):
    """Pod każdą grupą (i w jej pierścieniu AA `wl`): wypełnienie Telea z widocznych pikseli wokół niej
    (podłoże i inne obiekty, bez własnych segmentów, pierścieni AA i granicznych tekseli obiektów) —
    linie kontekstu przechodzą pod brzeg zamiast rozmytej plamy; głębiej dotychczasowe `out`.
    Zmienia wyłącznie piksele pod obiektami i w pierścieniach, które sprite'y pokrywają zdjęciem —
    statyczne złożenie zostaje równe zdjęciu."""
    H, W = Lz.shape
    G = grupy[Lz]
    G[Lz == 0] = 0
    Gp = np.where(wl > 0, grupy[wl], 0) if wl is not None else np.zeros_like(G)
    pierscienie = Gp > 0
    granica = cv2.morphologyEx(Lz.astype(np.float32), cv2.MORPH_GRADIENT, np.ones((3, 3), np.uint8)) > 0
    obrysy = granica & (Lz > 0)
    wiersze = np.arange(H, dtype=np.float32)
    krawedz = np.clip((ODSL_KRAWEDZ - np.minimum(wiersze, H - 1 - wiersze)) / 12.0, 0, 1)
    for g, sl in enumerate(ndimage.find_objects(G), start=1):
        if sl is None:
            continue
        ys, xs = sl
        y0, y1 = max(0, ys.start - ODSL_MARGINES), min(H, ys.stop + ODSL_MARGINES)
        x0, x1 = max(0, xs.start - ODSL_MARGINES), min(W, xs.stop + ODSL_MARGINES)
        m = G[y0:y1, x0:x1] == g
        kontekst = (~m & (ndimage.distance_transform_edt(~m) > ODSL_PIERSCIEN)
                    & ~obrysy[y0:y1, x0:x1] & ~pierscienie[y0:y1, x0:x1])
        if kontekst.sum() < 16:
            continue
        ciag = cv2.inpaint(np.ascontiguousarray(img[y0:y1, x0:x1]), (~kontekst).astype(np.uint8),
                           ODSL_INPAINT, cv2.INPAINT_TELEA).astype(np.float32)
        d = ndimage.distance_transform_edt(~kontekst)
        w = np.maximum(np.clip((d - ODSL_PELNY) / ODSL_PRZEJSCIE, 0, 1), krawedz[y0:y1, None])[..., None]
        cel = m | (Gp[y0:y1, x0:x1] == g)
        lok = out[y0:y1, x0:x1]
        lok[cel] = ((1 - w) * ciag + w * lok)[cel]
    return out


def ground_layer(img, Lz, gmask, grupy=None, pokryte=None):
    """Piksele podłoża ze zdjęcia; pod obiektami — gładka mieszanka klas
    (trawa / ścieżka / woda) z tonem klasy i łagodną fakturą, a przy brzegu
    każdej kępy kontynuacja jej lokalnego otoczenia (`odsloniecie`). `pokryte` — etykiety właścicieli
    tekseli podłoża, które sprite właściciela pokrywa pikselami zdjęcia z pełną alfą (pierścień AA);
    tam podłoże też jest wypełniane, poza nimi widoczne podłoże zostaje pikselem zdjęcia."""
    known = Lz == 0
    H, W = Lz.shape
    base = push_pull(img, known)
    cls = np.zeros(Lz.shape, np.uint8)  # 0 trawa, 1 ścieżka, 2 woda
    p = cv2.resize(gmask['sciezka'].astype(np.uint8), (W, H), interpolation=cv2.INTER_NEAREST)
    wtr = cv2.resize(gmask['woda'].astype(np.uint8), (W, H), interpolation=cv2.INTER_NEAREST)
    cls[p > 0] = 1
    cls[wtr > 0] = 2
    onehot = np.dstack([(cls == c).astype(np.float32) for c in range(3)])
    prob = push_pull(onehot * 255, known) / 255
    # Wyostrz granice klas (bez kolców najbliższego sąsiada).
    prob = np.clip(prob, 1e-4, None) ** 3
    prob /= prob.sum(-1, keepdims=True)
    rng = np.random.default_rng(17)
    noise = rng.normal(0, 1, (H // 4 + 1, W // 4 + 1)).astype(np.float32)
    noise = cv2.resize(cv2.GaussianBlur(noise, (0, 0), 1.2), (W, H), interpolation=cv2.INTER_CUBIC)[:H, :W]
    fine = cv2.GaussianBlur(rng.normal(0, 1, (H, W)).astype(np.float32), (0, 0), 0.8)
    fill = np.zeros((H, W, 3), np.float32)
    for c, amp in zip(range(3), (6.0, 4.0, 5.0)):
        vis = known & (cls == c)
        tone = np.median(img[vis].reshape(-1, 3), axis=0).astype(np.float32) if vis.sum() > 100 else np.zeros(3, np.float32)
        fill += prob[..., c:c + 1] * (tone + (noise * amp + fine * 3.0)[..., None])
    # Przy krawędzi widocznego podłoża łagodne przejście do jego pikseli.
    d = ndimage.distance_transform_edt(~known).astype(np.float32)
    w = np.clip(d / 10.0, 0, 1)[..., None]
    out = (1 - w) * base + w * fill
    if grupy is not None:
        # Kolejność jak w dotychczasowym wyniku: najpierw zaokrąglenie wypełnienia klas.
        out = odsloniecie(np.clip(out, 0, 255).astype(np.uint8).astype(np.float32), img, Lz, grupy, pokryte)
    widoczne = known if pokryte is None else known & (pokryte == 0)
    out[widoczne] = img[widoczne]
    return np.clip(out, 0, 255).astype(np.uint8)


class Packer:
    """Prosty pakowacz półkowy (sortowanie po wysokości), wiele stron."""

    def __init__(self, size):
        self.size = size
        self.pages = []  # list of shelves per page: [ [y, h, x_cursor], ... ]

    def add(self, w, h):
        w, h = w + 2 * PAD, h + 2 * PAD
        for pi, shelves in enumerate(self.pages):
            for sh in shelves:
                if h <= sh[1] and sh[2] + w <= self.size:
                    x = sh[2]
                    sh[2] += w
                    return pi, x + PAD, sh[0] + PAD
            top = shelves[-1][0] + shelves[-1][1] if shelves else 0
            if top + h <= self.size:
                shelves.append([top, h, w])
                return pi, PAD, top + PAD
        self.pages.append([[0, h, w]])
        return len(self.pages) - 1, PAD, PAD


def stable_id(text):
    """Deterministyczny internalID (int64) i spriteID dla Unity z nazwy."""
    h = hashlib.sha256(text.encode()).digest()
    v = int.from_bytes(h[:8], 'little', signed=True)
    if v == 0:
        v = 1
    return v


def main():
    ensure(WORK)
    img = upscaled_image()
    L = np.load(WORK / 'etykiety.npy')
    meta = wyciecia.metadane(sylwetki.metadane(sylwetka074.metadane(load_json(WORK / 'obiekty_seg.json'))))
    gmask = np.load(WORK / 'podloze.npz')
    Lz = labels_2x(L)
    # Czyste wycięcia: trawa i droga doklejone do drzew, krzewów i płotów wracają do podłoża.
    Lz, st = wyciecia.dopracuj(img, Lz, meta, SCALE, gmask)
    print('wycięcia:', st)
    # Etykiety po wycięciach w 1x (środek każdego bloku) — dla tras postaci (zycie.py: zasłonięcia).
    czyste = Lz[SCALE // 2::SCALE, SCALE // 2::SCALE][:L.shape[0], :L.shape[1]].astype(np.int32)
    np.save(WORK / 'etykiety_czyste.npy', czyste)
    wiatr = kepy.grupuj(L, load_ref(), meta, czyste, sylwetki.zamkniete(meta))
    print('wiatr:', len(set(o['kepa_wiatru'] for o in wiatr.values())), 'kęp,', len(wiatr), 'segmentów')
    H, W = Lz.shape

    # Pierścień AA obrysów (teksele podłoża przy obiekcie): właściciel = najbliższy obiekt.
    wl = pierscien_aa(Lz)
    pokryte = np.zeros_like(wl)

    # Obiekty: wycinki z alfą. Otoczka 1 px podłoża z alfą 0.5 wygładza brzeg
    # (w złożeniu daje dokładnie piksel zdjęcia, bo podłoże ma tam ten sam piksel).
    known = Lz == 0
    objs = []
    slices = ndimage.find_objects(Lz)
    for k, o in enumerate(meta, start=1):
        sl = slices[k - 1]
        if sl is None:
            continue
        ys, xs = sl
        y0, y1 = max(0, ys.start - 1), min(H, ys.stop + 1)
        x0, x1 = max(0, xs.start - 1), min(W, xs.stop + 1)
        y0, y1 = max(0, ys.start - 3), min(H, ys.stop + 3)
        x0, x1 = max(0, xs.start - 3), min(W, xs.stop + 3)
        sub = Lz[y0:y1, x0:x1]
        m = sub == k
        # Zakładka 2 px na sąsiednie obiekty (te same piksele zdjęcia) — bez szczelin
        # przy filtrowaniu/mipmapach w Unity; złożenie nadal równe zdjęciu.
        over = cv2.dilate(m.astype(np.uint8), np.ones((5, 5), np.uint8)).astype(bool) & ~m & (sub > 0)
        halo = cv2.dilate(m.astype(np.uint8), np.ones((3, 3), np.uint8)).astype(bool) & ~m & known[y0:y1, x0:x1]
        alpha = np.zeros(m.shape, np.uint8)
        alpha[m | over] = 255
        alpha[halo] = 128
        # Tabliczki mają zamrożoną geometrię pustych wariantów (tabliczki.py) — ich pierścień zostaje w podłożu.
        wlasny = (wl[y0:y1, x0:x1] == k) if o['id'] not in tabliczki.ROZMIARY else np.zeros(m.shape, bool)
        alpha[wlasny] = 255
        sylwetka074.przytnij_alfe(alpha, o['id'], x0, y0)
        sylwetki.przytnij_alfe(alpha, o['id'], x0, y0)
        # Zamrożone sylwetki (074, 086, 050, 052) przycinają sprite do konturu drzewa; pierścień AA na podłożu
        # wraca do właściciela (bez nieruchomych „duchów” obrysu), o ile nie leży w cudzej sylwetce.
        alpha[wlasny & ~sylwetka074.cudze(o['id'], x0, y0, m.shape) & ~sylwetki.cudze(o['id'], x0, y0, m.shape)] = 255
        # Tylko teksele, które sprite naprawdę nosi z pełną alfą, podłoże może wypełnić pod spodem.
        pokryte[y0:y1, x0:x1][wlasny & (alpha == 255)] = k
        rgba = np.dstack([img[y0:y1, x0:x1], alpha])
        rgba[alpha == 0, :3] = 0
        yy, xx = np.nonzero(alpha)
        ty0, ty1, tx0, tx1 = yy.min(), yy.max() + 1, xx.min(), xx.max() + 1
        rgba = rgba[ty0:ty1, tx0:tx1]
        y0, x0 = y0 + ty0, x0 + tx0
        bx, by = o['podstawa']
        objs.append(dict(o, rgba=rgba, x0=x0, y0=y0, base2=(bx * SCALE + SCALE / 2, by * SCALE)))

    # Podłoże (po sprite'ach: zna pierścienie AA, które sprite'y pokrywają).
    gdir = ensure(ART / 'Podloze')
    ground = ground_layer(img, Lz, gmask, grupy_etykiet(meta, wiatr), pokryte)
    cv2.imwrite(str(gdir / 'mapa_podloze.png'), ground, [cv2.IMWRITE_PNG_COMPRESSION, 9])
    print('pierścień AA:', int((wl > 0).sum()), 'tekseli, pokryte przez sprite:', int((pokryte > 0).sum()))

    # Strony atlasu według wiersza rysowania (kolejnosc): obiekty jednej strony rysują się po kolei,
    # więc paczki sprite'ów przerywa tylko granica stron, a nie każda zmiana tekstury (assety 3x nie
    # mieszczą się na jednej stronie 4096²). W obrębie strony — pakowanie od najwyższych.
    rzad = lambda o: o['base2'][1] / SCALE + (2000 if o.get('przod') else 0)
    kolejka = sorted(range(len(objs)), key=lambda i: rzad(objs[i]))

    def miesci(idx):
        p = Packer(PAGE)
        for i in sorted(idx, key=lambda i: -objs[i]['rgba'].shape[0]):
            h, w = objs[i]['rgba'].shape[:2]
            if p.add(w, h)[0] > 0:
                return False
        return True

    strony_obj = []
    while kolejka:
        lo, hi = 1, len(kolejka)
        while lo < hi:  # najdłuższy początek kolejki mieszczący się na jednej stronie
            mid = (lo + hi + 1) // 2
            if miesci(kolejka[:mid]):
                lo = mid
            else:
                hi = mid - 1
        strony_obj.append(kolejka[:lo])
        kolejka = kolejka[lo:]
    for pi, idx in enumerate(strony_obj):
        packer = Packer(PAGE)
        for i in sorted(idx, key=lambda i: -objs[i]['rgba'].shape[0]):
            h, w = objs[i]['rgba'].shape[:2]
            _, objs[i]['ax'], objs[i]['ay'] = packer.add(w, h)
            objs[i]['page'] = pi
    pages = [np.zeros((PAGE, PAGE, 4), np.uint8) for _ in strony_obj]
    for o in objs:
        h, w = o['rgba'].shape[:2]
        pages[o['page']][o['ay']:o['ay'] + h, o['ax']:o['ax'] + w] = o['rgba']
    odir = ensure(ART / 'Obiekty')
    for old in odir.glob('mapa_obiekty_*.png'):
        old.unlink()
    used_h = []
    for pi, page in enumerate(pages):
        ys = np.nonzero(page[..., 3].any(1))[0]
        hh = int(ys.max()) + 1 + PAD
        hh = 1 << (hh - 1).bit_length()  # potęga dwójki — przyjazna kompresji
        used_h.append(min(PAGE, hh))
        bgra = page[:used_h[-1]]
        cv2.imwrite(str(odir / f'mapa_obiekty_{pi}.png'), bgra, [cv2.IMWRITE_PNG_COMPRESSION, 9])

    # Układ: współrzędne świata (1 px zdjęcia = 0.01 j., środek mapy w (0,0)).
    cx, cy = W / 2, H / 2
    sprites = []
    for o in objs:
        h, w = o['rgba'].shape[:2]
        page_h = used_h[o['page']]
        bx, by = o['base2']
        rect = {'x': o['ax'], 'y': page_h - (o['ay'] + h), 'w': w, 'h': h}  # Unity: y od dołu
        pivot = {'x': round((bx - o['x0']) / w, 6), 'y': round((o['y0'] + h - by) / h, 6)}
        sprites.append({
            'id': o['id'], 'typ': o['typ'], 'kategoria': o['kategoria'], 'miejsce': o['miejsce'],
            'zrodlo': o['zrodlo'], 'nazwa': o.get('nazwa'), 'liczba': o.get('liczba'),
            'chroniony': bool(o.get('chroniony')), 'przod': bool(o.get('przod')),
            'strona': o['page'], 'rect': rect, 'pivot': pivot,
            'internalID': stable_id('mapa/' + o['id']),
            'pozycja': [round((bx - cx) / PPU, 4), round((cy - by) / PPU, 4)],
            'kolejnosc': int(round(by / SCALE)) + (2000 if o.get('przod') else 0),
            'box_zdjecie': o['box'],
            **wiatr.get(o['id'], {}),
        })
    save_json(WORK / 'uklad.json', {
        'ppu': PPU, 'skala': SCALE, 'rozmiar_2x': [W, H], 'strony': used_h,
        'swiat': {'szerokosc': W / PPU, 'wysokosc': H / PPU},
        'sprite': sprites,
    })
    print('strony atlasu:', len(pages), used_h, 'sprite:', len(sprites))


if __name__ == '__main__':
    main()
