#!/usr/bin/env python3
"""Złożenie mapy z assetów tak jak w Unity (pozycja pivotu, prostokąt w atlasie,
kolejność sortingOrder) i porównanie ze zdjęciem wzorca.

Wyjście (Docs/Evidence/Mapa): zlozenie.png, porownanie.png, ekran-gracza.png, roznica.json
"""
import sys

import cv2
import numpy as np

import polana
from common import ART, EVIDENCE, OBRAZ, PPU, ROOT, SCALE, WORK, ensure, load_json, load_ref, save_json


def compose(uklad, skip=lambda s: False):
    W, H = uklad['rozmiar_2x']
    ground = cv2.imread(str(ART / 'Podloze/mapa_podloze.png'), cv2.IMREAD_COLOR).astype(np.float32)
    pages = {}
    canvas = ground.copy()
    for s in sorted(uklad['sprite'], key=lambda s: s['kolejnosc']):
        if skip(s):
            continue
        p = s['strona']
        if p not in pages:
            pages[p] = cv2.imread(str(ART / f'Obiekty/mapa_obiekty_{p}.png'), cv2.IMREAD_UNCHANGED)
        page = pages[p]
        r = s['rect']
        ph = page.shape[0]
        y_top = ph - (r['y'] + r['h'])
        spr = page[y_top:y_top + r['h'], r['x']:r['x'] + r['w']].astype(np.float32)
        # Pozycja świata pivotu -> piksel 2x (jak kamera ortograficzna 1:1).
        px = s['pozycja'][0] * PPU + W / 2
        py = H / 2 - s['pozycja'][1] * PPU
        x0 = int(round(px - s['pivot']['x'] * r['w']))
        y0 = int(round(py - (1 - s['pivot']['y']) * r['h']))
        x1, y1 = x0 + r['w'], y0 + r['h']
        cx0, cy0, cx1, cy1 = max(0, x0), max(0, y0), min(W, x1), min(H, y1)
        if cx0 >= cx1 or cy0 >= cy1:
            continue
        sub = spr[cy0 - y0:cy1 - y0, cx0 - x0:cx1 - x0]
        a = sub[..., 3:4] / 255.0
        canvas[cy0:cy1, cx0:cx1] = sub[..., :3] * a + canvas[cy0:cy1, cx0:cx1] * (1 - a)
    return np.clip(canvas + 0.5, 0, 255).astype(np.uint8)


def label(img, text):
    out = img.copy()
    cv2.rectangle(out, (0, 0), (out.shape[1], 44), (245, 240, 230), -1)
    cv2.putText(out, text, (12, 31), cv2.FONT_HERSHEY_SIMPLEX, 0.9, (60, 50, 40), 2, cv2.LINE_AA)
    return out


def main():
    ensure(EVIDENCE)
    uklad = load_json(WORK / 'uklad.json')
    ref2 = cv2.imread(str(OBRAZ), cv2.IMREAD_COLOR)
    comp = compose(uklad)
    diff = np.abs(comp.astype(np.int16) - ref2.astype(np.int16)).max(-1)
    stats = {
        'piksele': int(diff.size),
        'roznica_srednia': round(float(diff.mean()), 4),
        'roznica_p99': int(np.percentile(diff, 99)),
        'roznica_max': int(diff.max()),
        'piksele_roznica_gt_8': int((diff > 8).sum()),
        'sprite': len(uklad['sprite']),
    }
    save_json(EVIDENCE / 'roznica.json', stats)
    cv2.imwrite(str(EVIDENCE / 'zlozenie.png'), comp, [cv2.IMWRITE_PNG_COMPRESSION, 9])
    # Bez konstrukcji — kontrola, że obiekty są osobne (pokazuje warstwę podłoża + roślinność).
    bez = compose(uklad, skip=lambda s: s['zrodlo'] == 'adnotacja')
    ref1 = load_ref()
    small = lambda im: cv2.resize(im, (941, 1672), interpolation=cv2.INTER_AREA)
    gap = np.full((1672 + 44, 16, 3), 250, np.uint8)
    row = np.hstack([label(np.vstack([np.zeros((44, 941, 3), np.uint8), ref1]), 'Zdjecie wlasciciela'), gap,
                     label(np.vstack([np.zeros((44, 941, 3), np.uint8), small(comp)]), 'Unity: zlozenie z assetow'), gap,
                     label(np.vstack([np.zeros((44, 941, 3), np.uint8), small(bez)]), 'Bez konstrukcji (osobne obiekty)')])
    cv2.imwrite(str(EVIDENCE / 'porownanie.png'), row, [cv2.IMWRITE_PNG_COMPRESSION, 9])
    print(stats)


def kadr_telefonu(comp, rect_world, out, w_px=1080, h_px=2340, granice=None):
    """Kadr jak MapaKamera: dopasuj prostokąt (świat) do ekranu, ogranicz do mapy."""
    W, H = comp.shape[1], comp.shape[0]
    aspect = w_px / h_px
    x, y, w, h = rect_world
    size = max(h / 2, w / (2 * aspect))           # orthographicSize
    gx, gy, gw, gh = granice
    size = min(size, min(gh / 2, gw / (2 * aspect)))
    cx, cy = x + w / 2, y + h / 2
    hw = size * aspect
    cx = min(max(cx, gx + hw), gx + gw - hw) if gw > 2 * hw else gx + gw / 2
    cy = min(max(cy, gy + size), gy + gh - size) if gh > 2 * size else gy + gh / 2
    # świat -> piksel 2x
    x0 = (cx - hw) * PPU + W / 2
    y0 = H / 2 - (cy + size) * PPU
    x1 = (cx + hw) * PPU + W / 2
    y1 = H / 2 - (cy - size) * PPU
    crop = comp[int(round(y0)):int(round(y1)), int(round(x0)):int(round(x1))]
    img = cv2.resize(crop, (w_px, h_px), interpolation=cv2.INTER_CUBIC if crop.shape[1] < w_px else cv2.INTER_AREA)
    cv2.imwrite(str(out), img, [cv2.IMWRITE_PNG_COMPRESSION, 9])
    return img


def telefony():
    u = load_json(ART / 'mapa_uklad.json')
    comp = cv2.imread(str(EVIDENCE / 'zlozenie.png'))
    g = u['granice']; o = u['ogrod']
    gr = (g['x'], g['y'], g['w'], g['h'])
    kadr_telefonu(comp, (o['x'], o['y'], o['w'], o['h']), EVIDENCE / 'ekran-gracza.png', granice=gr)


def compose_ze_lasem(uklad):
    """Całość świata: pasy lasu nad/pod zdjęciem + obiekty zdjęcia, wspólne sortowanie."""
    las = load_json(WORK / 'las.json')
    W, H = uklad['rozmiar_2x']
    gx, gy, gw, gh = las['granice_px']
    off = -gy * SCALE
    canvas = np.zeros((gh * SCALE, gw * SCALE, 3), np.float32)
    for k, (px, py, pw, ph) in las['pasy'].items():
        img = cv2.imread(str(ART / f'Las/las_{k}.png')).astype(np.float32)
        canvas[(py - gy) * SCALE:(py - gy) * SCALE + img.shape[0], (px - gx) * SCALE:(px - gx) * SCALE + img.shape[1]] = img
    canvas[off:off + H, :W] = cv2.imread(str(ART / 'Podloze/mapa_podloze.png')).astype(np.float32)
    atlasy = {}
    sheet = cv2.imread(str(ART / 'Las/mapa_las.png'), cv2.IMREAD_UNCHANGED)
    items = []
    # Zdjęcie + leśna polana pod nim (kopie rabat 15–16, tabliczka 13 z własnej tekstury).
    for s in uklad['sprite'] + polana.dodatki(uklad):
        if s.get('tekstura'):
            spr = cv2.imread(str(ROOT / s['tekstura']), cv2.IMREAD_UNCHANGED)
        else:
            p = s['strona']
            if p not in atlasy:
                atlasy[p] = cv2.imread(str(ART / f'Obiekty/mapa_obiekty_{p}.png'), cv2.IMREAD_UNCHANGED)
            atlas = atlasy[p]
            r = s['rect']; y_top = atlas.shape[0] - (r['y'] + r['h'])
            spr = atlas[y_top:y_top + r['h'], r['x']:r['x'] + r['w']]
        px = s['pozycja'][0] * PPU + W / 2; py = H / 2 - s['pozycja'][1] * PPU + off
        items.append((s['kolejnosc'], 0, spr, px, py, s['pivot']['x'], s['pivot']['y'], 1.0, False, 1.0))
    las_spr = {s['nazwa']: s for s in las['sprite']}
    for i, d in enumerate(las['drzewa']):
        s = las_spr[d['sprite']]; r = s['rect']; y_top = sheet.shape[0] - (r['y'] + r['h'])
        spr = sheet[y_top:y_top + r['h'], r['x']:r['x'] + r['w']]
        items.append((d['kolejnosc'], 1, spr, d['x'] * SCALE, (d['y'] - gy) * SCALE, s['pivot']['x'], s['pivot']['y'], d['skala'], d['odbicie'], d['ton']))
    items.sort(key=lambda it: (it[0], it[1]))
    for order, _, spr, px, py, pvx, pvy, sk, flip, ton in items:
        spr = spr.astype(np.float32)
        if flip:
            spr = spr[:, ::-1]; pvx = 1 - pvx
        if sk != 1.0:
            spr = cv2.resize(spr, (max(1, int(spr.shape[1] * sk)), max(1, int(spr.shape[0] * sk))), interpolation=cv2.INTER_LINEAR)
        h, w = spr.shape[:2]
        x0 = int(round(px - pvx * w)); y0 = int(round(py - (1 - pvy) * h))
        cx0, cy0, cx1, cy1 = max(0, x0), max(0, y0), min(canvas.shape[1], x0 + w), min(canvas.shape[0], y0 + h)
        if cx0 >= cx1 or cy0 >= cy1:
            continue
        sub = spr[cy0 - y0:cy1 - y0, cx0 - x0:cx1 - x0]
        a = sub[..., 3:4] / 255.0
        canvas[cy0:cy1, cx0:cx1] = sub[..., :3] * ton * a + canvas[cy0:cy1, cx0:cx1] * (1 - a)
    return np.clip(canvas + 0.5, 0, 255).astype(np.uint8), (gx, gy, gw, gh)


def telefon_wysoki():
    """Widok mapy na telefonie 1080x2340 (dopasowanie do szerokości zdjęcia) i 1080x1920."""
    uklad = load_json(WORK / 'uklad.json')
    swiat, (gx, gy, gw, gh) = compose_ze_lasem(uklad)
    cv2.imwrite(str(EVIDENCE / 'swiat-z-lasem.png'), cv2.resize(swiat, (swiat.shape[1] // SCALE, swiat.shape[0] // SCALE), interpolation=cv2.INTER_AREA), [cv2.IMWRITE_PNG_COMPRESSION, 9])
    out = []
    for (w_px, h_px) in ((1080, 2340), (1080, 1920)):
        vis_h = 941 * h_px / w_px                       # pikseli zdjęcia w pionie
        cy = 836 - gy                                   # środek zdjęcia w układzie płótna
        y0 = int(round((cy - vis_h / 2) * SCALE)); y1 = int(round((cy + vis_h / 2) * SCALE))
        crop = swiat[max(0, y0):y1, 0:941 * SCALE]
        out.append(cv2.resize(crop, (w_px, h_px), interpolation=cv2.INTER_AREA))
    cv2.imwrite(str(EVIDENCE / 'mapa-telefon.png'), out[0], [cv2.IMWRITE_PNG_COMPRESSION, 9])
    gap = np.full((2340, 40, 3), 250, np.uint8)
    b = np.vstack([out[1], np.full((420, 1080, 3), 250, np.uint8)])
    both = np.hstack([out[0], gap, b])
    cv2.imwrite(str(EVIDENCE / 'telefony-mapa.png'), cv2.resize(both, (both.shape[1] // 2, both.shape[0] // 2), interpolation=cv2.INTER_AREA))


if __name__ == '__main__':
    if len(sys.argv) > 1 and sys.argv[1] == 'telefon':
        telefony(); telefon_wysoki()
    else:
        main()
