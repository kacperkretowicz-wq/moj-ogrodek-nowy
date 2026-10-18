"""Porównanie 1:1 póz dotyku kęp V5 -> V8 z rzeczywistych renderów Unity (18.10.2026).

Wejście: Logs/MapaKepy-v5 i Logs/MapaKepy-v8-final (MapaNarzedzia.DiagnostykaKep, prawdziwy
MapaDotyk, wiatr zamrożony t=10, ton 0,25). Bez retuszu i bez zmian w assetach.

1. Wyrównanie: kadr V8 ma dokładną kotwicę (kepy.txt), V5 tylko środek z dokładnością 0,01;
   V5 dopasowujemy do V8 całkowitym przesunięciem minimalizującym różnicę póz base.
2. Odsłonięte piksele R pozy: różne od base i od base przesuniętego o dx (±1 px bilinear).
   W każdym wierszu R tworzy pas; kontekst = 6 pikseli tła za pasem po stronie przeciwnej
   do ruchu. Kremowy pas = pas wyraźnie jaśniejszy od kontekstu (ΔL > 25).
3. Sylwetki 086/050/052: maska z Tools/Mapa/Sylwetki (3x zdjęcia) rzutowana na kadr V8.
   Zmienione piksele poza maską ∪ maską przesuniętą o dx (dylatacja 2 px) = obcy ruch.
   Ruch czubka/korony/pnia: błąd dopasowania do base przesuniętego vs nieruchomego w pasach
   wysokości maski (górne 15% / środek / dolne 15%).
Zapis: obrazy i metryki tutaj oraz w qa/podloze-odsloniecie/unity-v8.
"""
import json
import re
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[6]
OUT_S = Path(__file__).resolve().parent
OUT_P = ROOT / 'Docs/Evidence/Mapa/qa/podloze-odsloniecie/unity-v8'
V5 = ROOT / 'Logs/MapaKepy-v5'
V8 = ROOT / 'Logs/MapaKepy-v8-final'
PPU = 300.0
ZDJ_LEWO, ZDJ_GORA = -4.705, 8.36          # zdjęcie 941x1672 (1x) wyśrodkowane w (0, 0)
DRZEWA = {
    '074': None,
    '086': 'drzewo-iglaste-086',
    '051': 'drzewo-iglaste-050',
    '053': 'drzewo-iglaste-052',
}
POZY = {'prawo': 6.973, 'lewo': -5.902}     # rzeczywiste dx [px] z kepy.txt (obie wersje)
# Zbliżenia 4x (kadr V8, x0, y0, x1, y1): brzeg odsłaniany w danej pozie.
ZBLIZENIA = {
    '074': [('base', (120, 40, 200, 200)), ('lewo', (120, 40, 200, 200)), ('prawo', (120, 40, 200, 200))],
    '086': [('base', (0, 120, 110, 300)), ('prawo', (0, 120, 110, 300)), ('base', (126, 100, 236, 280)), ('lewo', (126, 100, 236, 280))],
    '051': [('base', (0, 150, 120, 320)), ('prawo', (0, 150, 120, 320)), ('base', (120, 150, 248, 320)), ('lewo', (120, 150, 248, 320))],
    '053': [('base', (0, 40, 90, 238)), ('prawo', (0, 40, 90, 238)), ('base', (94, 40, 184, 238)), ('lewo', (94, 40, 184, 238))],
}


def wczytaj(kat, t, poza):
    return np.asarray(Image.open(kat / f'drzewo-iglaste-{t}-{poza}.png').convert('RGB')).astype(np.int16)


def lum(a):
    return 0.299 * a[..., 0] + 0.587 * a[..., 1] + 0.114 * a[..., 2]


def przesun(a, dx, dy=0, ksztalt=None):
    """Wartość b[y, x] = a[y - dy, x - dx] w kadrze o kształcie ksztalt; brak danych = -1000."""
    h, w = ksztalt or a.shape[:2]
    b = np.full((h, w) + a.shape[2:], -1000, a.dtype)
    ha, wa = a.shape[:2]
    y0, y1 = max(0, dy), min(h, ha + dy)
    x0, x1 = max(0, dx), min(w, wa + dx)
    if y1 > y0 and x1 > x0:
        b[y0:y1, x0:x1] = a[y0 - dy:y1 - dy, x0 - dx:x1 - dx]
    return b


def kotwica_v8(t):
    tekst = (V8 / 'kepy.txt').read_text(encoding='utf-8')
    blok = tekst.split(f'drzewo-iglaste-{t} ->')[1]
    w, h = map(int, re.search(r'(\d+)x(\d+), PPU', blok).groups())
    kx, ky = (float(v.replace(',', '.')) for v in re.search(r'bounds\.min \((-?\d+,\d+),(-?\d+,\d+)\)', blok).groups())
    x0, y0 = map(int, re.search(r'kotwica\+\((-?\d+),(-?\d+)\)', blok).groups())
    lewo, dol = kx + x0 / PPU, ky + y0 / PPU
    return lewo, dol + h / PPU, w, h


def srodek_v5(t):
    tekst = (V5 / 'kepy.txt').read_text(encoding='utf-8')
    blok = tekst.split(f'drzewo-iglaste-{t} ->')[1]
    w, h = map(int, re.search(r'(\d+)x(\d+), PPU', blok).groups())
    cx, cy = map(float, re.search(r'srodek \((-?[\d.]+), (-?[\d.]+),', blok).groups())
    return cx - w / 2 / PPU, cy + h / 2 / PPU


def wyrownaj(t, base5, base8):
    """Przesunięcie (dx, dy) obrazu V5 do układu V8 o najmniejszej medianie różnicy.
    Start ze środków kadrów (V5: dokładność 0,01 = 3 px), przeszukanie ±5 px."""
    lewo8, gora8, _, _ = kotwica_v8(t)
    lewo5, gora5 = srodek_v5(t)
    sx, sy = int(round(PPU * (lewo5 - lewo8))), int(round(PPU * (gora8 - gora5)))
    najlepsze = None
    for dy in range(sy - 5, sy + 6):
        for dx in range(sx - 5, sx + 6):
            p = przesun(base5, dx, dy, base8.shape[:2])
            ok = (p[..., 0] > -1000)
            if ok.mean() < 0.6:
                continue
            blad = np.median(np.abs(p - base8).max(axis=2)[ok])
            if najlepsze is None or blad < najlepsze[0]:
                najlepsze = (float(blad), dx, dy)
    return najlepsze


def odsloniete(base, poza, dx):
    r = int(round(dx))
    d0 = np.abs(poza - base).max(axis=2)
    dm = np.min([np.abs(poza - przesun(base, s)).max(axis=2) for s in (r - 1, r, r + 1)], axis=0)
    return (d0 > 20) & (dm > 20)


def pasy(R, poza, dx):
    """Pasy odsłonięcia w wierszach i kontekst 6 px za pasem (strona przeciwna do ruchu)."""
    L = lum(poza.astype(np.float32))
    h, w = R.shape
    wynik = []
    for y in range(h):
        xs = np.flatnonzero(R[y])
        if xs.size == 0:
            continue
        for run in np.split(xs, np.flatnonzero(np.diff(xs) > 1) + 1):
            if run.size < 2:
                continue
            a, b = run[0], run[-1]
            kon = np.arange(b + 1, b + 7) if dx < 0 else np.arange(a - 6, a)
            kon = kon[(kon >= 0) & (kon < w)]
            kon = kon[~R[y, kon]]
            if kon.size < 3:
                continue
            wynik.append((float(L[y, run].mean()), float(L[y, kon].mean()), int(run.size)))
    return wynik


def maska_v8(t, nazwa, shape):
    cfg = json.loads((ROOT / 'Tools/Mapa/sylwetki.json').read_text(encoding='utf-8'))[nazwa]
    m = np.asarray(Image.open(ROOT / 'Tools/Mapa' / cfg['maska'])) > 127
    lewo, gora, w, h = kotwica_v8(t)
    ox = cfg['roi3'][0] + PPU * (ZDJ_LEWO - lewo)
    oy = cfg['roi3'][1] + PPU * (gora - ZDJ_GORA)
    oxi, oyi = int(round(ox)), int(round(oy))
    out = np.zeros(shape, bool)
    ys, xs = np.nonzero(m)
    ys, xs = ys + oyi, xs + oxi
    ok = (ys >= 0) & (ys < shape[0]) & (xs >= 0) & (xs < shape[1])
    out[ys[ok], xs[ok]] = True
    return out, (ox - oxi, oy - oyi), int(ok.sum()), int(m.sum())


def ruch_pasmami(base, poza, dx, maska):
    r = int(round(dx))
    wn = ndimage.binary_erosion(maska, iterations=2)
    ys = np.flatnonzero(wn.any(axis=1))
    y0, y1 = ys[0], ys[-1]
    hgt = y1 - y0 + 1
    pasma = {'czubek (górne 15%)': (y0, y0 + int(0.15 * hgt)),
             'korona': (y0 + int(0.15 * hgt), y1 - int(0.15 * hgt)),
             'pień (dolne 15%)': (y1 - int(0.15 * hgt), y1 + 1)}
    pp = przesun(poza, -r)          # poza cofnięta o dx -> powinna pasować do base, gdy pasmo jedzie z koroną
    wynik = {}
    for nazwa, (a, b) in pasma.items():
        sel = wn.copy()
        sel[:a] = False
        sel[b:] = False
        sel &= pp[..., 0] > -1000
        if sel.sum() == 0:
            continue
        b_ruch = float(np.abs(pp - base).max(axis=2)[sel].mean())
        b_stoi = float(np.abs(poza - base).max(axis=2)[sel].mean())
        wynik[nazwa] = {'piksele': int(sel.sum()), 'blad_przesunietej': round(b_ruch, 2),
                        'blad_nieruchomej': round(b_stoi, 2), 'jedzie_z_korona': bool(b_ruch < 0.5 * b_stoi)}
    return wynik


def duchy(poza, dx, maska):
    """Nieruchome ciemne linie przy brzegu drzewa w pozie: piksele poza drzewem po ruchu
    (maska przesunięta o dx, dylatacja 1), najwyżej 4 px na zewnątrz maski bazowej lub w pasie
    odsłonięcia, o luminancji < mediana 9x9 - 30 (cienka ciemna kreska na tle)."""
    r = int(round(dx))
    L = lum(poza.astype(np.float32))
    med = ndimage.median_filter(L, size=9)
    jedzie = np.zeros_like(maska)
    for s in (r - 1, r, r + 1):
        jedzie |= przesun(maska.astype(np.int16)[..., None], s)[..., 0] > 0
    jedzie = ndimage.binary_dilation(jedzie, iterations=1)
    obszar = (maska | (ndimage.distance_transform_edt(~maska) <= 4)) & ~jedzie
    d = obszar & (L < med - 30)
    lab, n = ndimage.label(d, structure=np.ones((3, 3)))
    rozm = np.bincount(lab.ravel())[1:] if n else np.zeros(0, int)
    duze = np.isin(lab, np.flatnonzero(rozm >= 3) + 1)
    return duze, {'piksele': int(duze.sum()), 'skladowe_od_3px': int((rozm >= 3).sum()),
                  'najdluzsza': int(rozm.max()) if rozm.size else 0}


def kafel(a, podpis, skala=2):
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    im = im.resize((im.width * skala, im.height * skala), Image.NEAREST)
    out = Image.new('RGB', (im.width, im.height + 16), (24, 24, 24))
    out.paste(im, (0, 16))
    ImageDraw.Draw(out).text((3, 2), podpis, fill=(255, 255, 255))
    return out


def siatka(wiersze, odstep=6):
    W = max(sum(k.width for k in w) + odstep * (len(w) - 1) for w in wiersze)
    H = sum(max(k.height for k in w) for w in wiersze) + odstep * (len(wiersze) - 1)
    out = Image.new('RGB', (W, H), (255, 0, 255))
    y = 0
    for w in wiersze:
        x = 0
        for k in w:
            out.paste(k, (x, y))
            x += k.width + odstep
        y += max(k.height for k in w) + odstep
    return out


def main():
    OUT_P.mkdir(parents=True, exist_ok=True)
    metryki = {'zrodla': {'v5': 'Logs/MapaKepy-v5', 'v8': 'Logs/MapaKepy-v8-final'}, 'drzewa': {}}
    for t, nazwa in DRZEWA.items():
        b8 = wczytaj(V8, t, 'base')
        b5 = wczytaj(V5, t, 'base')
        blad, wx, wy = wyrownaj(t, b5, b8)
        m = {'wyrownanie_v5': {'dx': wx, 'dy': wy, 'mediana_roznicy_base': blad}, 'pozy': {}}
        wiersze = []
        for wer, kat in (('V5', V5), ('V8', V8)):
            wiersz = []
            base = przesun(wczytaj(kat, t, 'base'), wx, wy, b8.shape[:2]) if wer == 'V5' else b8
            base = np.where(base < 0, 40, base)
            wiersz.append(kafel(base, f'{wer} {t} base'))
            for poza, dx in POZY.items():
                p = wczytaj(kat, t, poza)
                p = przesun(p, wx, wy, b8.shape[:2]) if wer == 'V5' else p
                p = np.where(p < 0, 40, p)
                R = odsloniete(base, p, dx)
                ps = pasy(R, p, dx)
                dl = np.array([a - c for a, c, _ in ps]) if ps else np.zeros(0)
                m['pozy'].setdefault(poza, {})[wer] = {
                    'odsloniete_px': int(R.sum()), 'wiersze_pasow': len(ps),
                    'L_pasa': round(float(np.mean([a for a, _, _ in ps])), 1) if ps else None,
                    'L_kontekstu': round(float(np.mean([c for _, c, _ in ps])), 1) if ps else None,
                    'srednie_dL': round(float(dl.mean()), 1) if dl.size else None,
                    'srednie_abs_dL': round(float(np.abs(dl).mean()), 1) if dl.size else None,
                    'wiersze_jasniejsze_o_25': int((dl > 25).sum()),
                }
                wiersz.append(kafel(p, f'{wer} {poza} dx {dx:+.1f}'))
                zazn = p.copy()
                zazn[R] = (zazn[R] * 0.3 + np.array([255, 0, 255]) * 0.7).astype(np.int16)
                wiersz.append(kafel(zazn, f'{wer} {poza}: odsloniete'))
            wiersze.append(wiersz)
        if nazwa:
            mask, faza, w_kadrze, wszystkie = maska_v8(t, nazwa, b8.shape[:2])
            m['maska'] = {'plik': f'Tools/Mapa/Sylwetki/{nazwa}.png', 'texele': wszystkie,
                          'w_kadrze': w_kadrze, 'ulamek_rzutu_px': [round(faza[0], 3), round(faza[1], 3)]}
            obce_wiersz = []
            for poza, dx in POZY.items():
                p = wczytaj(V8, t, poza)
                zm = np.abs(p - b8).max(axis=2) > 20
                dozw = mask.copy()
                for s in range(int(np.floor(dx)) - 1, int(np.ceil(dx)) + 2):
                    dozw |= przesun(mask.astype(np.int16)[..., None], s)[..., 0] > 0
                dozw = ndimage.binary_dilation(dozw, iterations=2)
                obce = zm & ~dozw
                lab, n = ndimage.label(obce)
                rozm = np.bincount(lab.ravel())[1:] if n else np.zeros(0, int)
                m['pozy'][poza]['V8_obcy_ruch'] = {'piksele': int(obce.sum()), 'skladowe': int(n),
                                                   'najwieksza': int(rozm.max()) if rozm.size else 0}
                m['pozy'][poza]['V8_ruch_pasmami'] = ruch_pasmami(b8, p, dx, mask)
                d8, m['pozy'][poza]['V8_duchy_obrysu'] = duchy(p, dx, mask)
                p5 = przesun(wczytaj(V5, t, poza), wx, wy, b8.shape[:2])
                _, m['pozy'][poza]['V5_duchy_obrysu'] = duchy(np.where(p5 < 0, 40, p5), dx, mask)
                over = p.copy().astype(np.float32)
                kr = mask ^ ndimage.binary_erosion(mask)
                over[kr] = (0, 255, 255)
                over[obce] = (255, 0, 0)
                over[d8] = (255, 230, 0)
                obce_wiersz.append(kafel(over, f'V8 {poza}: maska (cyjan), obcy ruch (czerwony), duchy (zolty)'))
                obce_wiersz.append(kafel(p, f'V8 {poza} 1:1 bez znacznikow'))
            wiersze.append(obce_wiersz)
        zb = []
        for wer, kat in (('V5', V5), ('V8', V8)):
            zw = []
            for poza, (x0, y0, x1, y1) in ZBLIZENIA[t]:
                a = wczytaj(kat, t, poza)
                a = przesun(a, wx, wy, b8.shape[:2]) if wer == 'V5' else a
                zw.append(kafel(np.where(a < 0, 40, a)[y0:y1, x0:x1], f'{wer} {poza}', skala=4))
            zb.append(zw)
        siatka(zb).save((OUT_P if t == '074' else OUT_S) / f'zblizenie-{t}.png')
        siatka(wiersze).save((OUT_P if t == '074' else OUT_S) / f'porownanie-{t}.png')
        metryki['drzewa'][t] = m
    tekst = json.dumps(metryki, ensure_ascii=False, indent=1)
    (OUT_S / 'metryki.json').write_text(tekst, encoding='utf-8', newline='\r\n')
    (OUT_P / 'metryki.json').write_text(tekst, encoding='utf-8', newline='\r\n')
    print(tekst)


if __name__ == '__main__':
    main()
