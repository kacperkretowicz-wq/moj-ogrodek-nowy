#!/usr/bin/env python3
"""Dane życia mapy (17.10.2026): kominy (dym), trasy NPC po ścieżkach zdjęcia, jabłko, strumień.

Wejście: obiekty.json (pola „komin” domów i „trasy” NPC w pikselach zdjęcia 1x),
         WORK/podloze.npz (maski ścieżki i wody z segmentuj.py), zdjęcie 2x.
Wyjście: WORK/zycie.json (czyta unity.py),
         Assets/Art/Mapa/Zycie/jablko.png (jabłko wycięte ze zdjęcia, do nagrody z jabłoni),
         Assets/Art/Mapa/Zycie/strumien.png (maska wody i kierunek nurtu dla shadera wody),
         Docs/Evidence/Mapa/trasy-npc.png (podgląd tras).
Trasy liczy A* po masce ścieżki (koszt poza ścieżką bardzo wysoki), potem upraszcza do punktów.
Od 17.10.2026 A* omija też miejsca, gdzie postać zasłoniłyby obiekty stojące bliżej widza (korony drzew,
stragan): koszt rośnie z udziałem zasłoniętej sylwetki (etykiety po czystych wycięciach z buduj.py).
"""
import cv2
import numpy as np
from scipy import ndimage
from skimage.graph import route_through_array
import sylwetka074
import sylwetki
import wyciecia

from common import OBRAZ, SCALE, ART, EVIDENCE, TOOLS, WORK, ensure, load_json, save_json

W, H = 941, 1672


def swiat(x, y):
    return [round((x - W / 2) / 100.0, 4), round((H / 2 - y) / 100.0, 4)]


# Sylwetka postaci w pikselach zdjęcia 1x: szerokość ±8, wysokość 42 nad stopami
# (MapaSkala.WzrostPostaciWGrze ≈ 0,42 j. od 21.10.2026; wcześniej 0,26 j. → (15, 27), A* nie widział zasłony głowy).
SYLWETKA = (17, 43)


def zaslony(meta):
    """Udział sylwetki postaci stojącej w pikselu (x, y) zasłoniętej przez obiekty rysowane przed nią
    (podstawa obiektu niżej niż stopy postaci albo obiekt „przod”). Wynik 1x, 0..1."""
    sciezka_L = WORK / 'etykiety_czyste.npy'
    L = np.load(sciezka_L if sciezka_L.exists() else WORK / 'etykiety.npy')
    wynik = np.zeros(L.shape, np.float32)
    sl = ndimage.find_objects(L)
    sw, sh = SYLWETKA
    for k, o in enumerate(meta, start=1):
        if k - 1 >= len(sl) or sl[k - 1] is None:
            continue
        ys, xs = sl[k - 1]
        y0, y1 = max(0, ys.start), min(H, ys.stop + sh)
        x0, x1 = max(0, xs.start - sw), min(W, xs.stop + sw)
        m = (L[y0:y1, x0:x1] == k).astype(np.float32)
        # Okno sylwetki zakotwiczone w stopach (dół, środek): cv2.boxFilter z kotwicą.
        pokr = cv2.boxFilter(m, -1, (sw, sh), anchor=(sw // 2, sh - 1), normalize=True, borderType=cv2.BORDER_CONSTANT)
        podstawa = 10 ** 6 if o.get('przod') else o['podstawa'][1]
        rzedy = np.arange(y0, y1)[:, None]
        pokr[(rzedy >= podstawa).ravel(), :] = 0   # postać przed obiektem — obiekt jej nie zasłania
        wynik[y0:y1, x0:x1] += pokr
    return np.clip(wynik, 0, 1)


def trasa(koszt, sciezka, punkty):
    """Łączy kolejne punkty najkrótszą drogą po ścieżce; zwraca uproszczoną łamaną (1x px)."""
    ys, xs = np.nonzero(sciezka)
    pts = np.stack([xs, ys], 1)
    wynik = []
    for (ax, ay), (bx, by) in zip(punkty[:-1], punkty[1:]):
        def najblizszy(x, y):
            i = int(np.argmin((pts[:, 0] - x) ** 2 + (pts[:, 1] - y) ** 2))
            return int(pts[i, 1]), int(pts[i, 0])
        a, b = najblizszy(ax, ay), najblizszy(bx, by)
        droga, _ = route_through_array(koszt, a, b, fully_connected=True, geometric=True)
        droga = np.array([[c, r] for r, c in droga], np.int32)
        if wynik:
            droga = droga[1:]
        wynik.extend(droga.tolist())
    poly = cv2.approxPolyDP(np.array(wynik, np.int32).reshape(-1, 1, 2), 2.5, False).reshape(-1, 2)
    return poly.tolist()


def jablko(img):
    """Najbardziej czerwone, okrągłe jabłko z korony jabłoni (zdjęcie 2x) → sprite z alfą."""
    x0, y0, x1, y1 = [v * SCALE for v in (490, 40, 650, 150)]  # sad Haliny u góry zdjęcia (piksele 1x · SCALE)
    sub = img[y0:y1, x0:x1].astype(np.int32)
    b, g, r = sub[..., 0], sub[..., 1], sub[..., 2]
    czerw = (r > 170) & (r - g > 90) & (r - b > 80)
    lab, n = ndimage.label(czerw)
    best = None
    for i in range(1, n + 1):
        m = lab == i
        a = m.sum()
        if a < 15 * SCALE * SCALE or a > 150 * SCALE * SCALE:
            continue
        ys, xs = np.nonzero(m)
        h, w = np.ptp(ys) + 1, np.ptp(xs) + 1
        okr = a / (h * w)
        if best is None or abs(h - w) + (1 - okr) * 20 < best[0]:
            best = (abs(h - w) + (1 - okr) * 20, xs.min(), ys.min(), xs.max(), ys.max())
    _, ax0, ay0, ax1, ay1 = best
    pad = 4
    ax0, ay0, ax1, ay1 = ax0 - pad, ay0 - pad, ax1 + pad + 1, ay1 + pad + 1
    crop = img[y0 + ay0:y0 + ay1, x0 + ax0:x0 + ax1]
    m = czerw[ay0:ay1, ax0:ax1].astype(np.uint8)
    m = cv2.dilate(m, np.ones((3, 3), np.uint8), iterations=2)
    m = ndimage.binary_fill_holes(m).astype(np.uint8) * 255
    m = cv2.GaussianBlur(m, (3, 3), 0)
    return np.dstack([crop, m])


def strumien(woda):
    """Maska wody (A) i kierunek nurtu (R,G = wektor jednostkowy *0.5+0.5) w 1/2 rozdzielczości zdjęcia.
    Nurt: wzdłuż osi strumienia (tensor struktury maski), zwrot w dół zdjęcia."""
    m = woda.astype(np.float32)
    m = cv2.GaussianBlur(m, (0, 0), 1.0)
    gx = cv2.Sobel(m, cv2.CV_32F, 1, 0, ksize=5)
    gy = cv2.Sobel(m, cv2.CV_32F, 0, 1, ksize=5)
    s = 9
    jxx = cv2.GaussianBlur(gx * gx, (0, 0), s)
    jyy = cv2.GaussianBlur(gy * gy, (0, 0), s)
    jxy = cv2.GaussianBlur(gx * gy, (0, 0), s)
    # Kierunek o najmniejszej zmienności (wzdłuż brzegów) = oś strumienia.
    kat = 0.5 * np.arctan2(2 * jxy, jxx - jyy) + np.pi / 2
    vx, vy = np.cos(kat), np.sin(kat)
    flip = vy < 0  # obraz: y w dół — nurt płynie w dół zdjęcia
    vx[flip] *= -1
    vy[flip] *= -1
    # W teksturze Unity v rośnie w górę: zapisujemy wektor świata (x, -y).
    rgba = np.zeros(woda.shape + (4,), np.uint8)
    rgba[..., 2] = np.clip((vx * 0.5 + 0.5) * 255, 0, 255)       # R (cv2: BGR → indeks 2)
    rgba[..., 1] = np.clip((-vy * 0.5 + 0.5) * 255, 0, 255)      # G
    a = cv2.erode(woda.astype(np.uint8), np.ones((3, 3), np.uint8))
    a = cv2.GaussianBlur(a.astype(np.float32) * 255, (0, 0), 1.2)
    rgba[..., 3] = np.clip(a, 0, 255)
    return cv2.resize(rgba, (W // 2, H // 2), interpolation=cv2.INTER_AREA)


def main():
    spec = load_json(TOOLS / 'obiekty.json')
    pod = np.load(WORK / 'podloze.npz')
    sciezka = pod['sciezka'].copy()
    # Ścieżka pod obiektami (np. przed domem) też jest drogą — domknięcie małych przerw.
    sciezka = cv2.morphologyEx(sciezka.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8)).astype(bool)
    dist = ndimage.distance_transform_edt(sciezka)
    # Środkiem drogi taniej niż przy krawędzi; poza drogą bardzo drogo.
    koszt = np.where(sciezka, 1.0 + 4.0 / (1.0 + dist), 400.0).astype(np.float64)
    # Zasłonięta sylwetka: od 15% coraz drożej (postać „znika pod teksturą”), pełna zasłona ≈ zejście ze ścieżki.
    zas = zaslony(wyciecia.metadane(sylwetki.metadane(sylwetka074.metadane(load_json(WORK / 'obiekty_seg.json')))))
    koszt += 450.0 * np.clip(zas - 0.15, 0, 1) ** 1.2

    kominy = []
    for o in spec['obiekty']:
        for k in o.get('kominy', []):
            kominy.append(swiat(*k))
    npc = []
    for n in spec.get('npc', []):
        t = trasa(koszt, sciezka, n['punkty'])
        npc.append({'id': n['id'], 'wzor': n['wzor'], 'trasa': [swiat(x, y) for x, y in t],
                    'postoje': [swiat(x, y) for x, y in n['punkty']]})

    img = cv2.imread(str(OBRAZ), cv2.IMREAD_COLOR)
    out = ensure(ART / 'Zycie')
    cv2.imwrite(str(out / 'jablko.png'), jablko(img))
    cv2.imwrite(str(out / 'strumien.png'), strumien(pod['woda']))
    save_json(WORK / 'zycie.json', {'kominy': kominy, 'npc': npc})

    ref = cv2.imread(str(TOOLS.parents[1] / 'ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy.png'))
    kolory = [(255, 0, 255), (0, 200, 255), (255, 120, 0), (0, 255, 0)]
    for i, n in enumerate(npc):
        p = np.array([[x * 100 + W / 2, H / 2 - y * 100] for x, y in n['trasa']], np.int32)
        cv2.polylines(ref, [p], False, kolory[i % 4], 3)
    for k in kominy:
        cv2.circle(ref, (int(k[0] * 100 + W / 2), int(H / 2 - k[1] * 100)), 6, (255, 255, 255), -1)
    ensure(EVIDENCE)
    cv2.imwrite(str(EVIDENCE / 'trasy-npc.png'), cv2.resize(ref, None, fx=0.6, fy=0.6))
    print('kominy:', len(kominy), 'npc:', [(n['id'], len(n['trasa'])) for n in npc])


if __name__ == '__main__':
    main()
