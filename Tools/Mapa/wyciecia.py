#!/usr/bin/env python3
"""Czyste wycięcia obiektów mapy (17.10.2026).

Segmentacja (SLIC + ramki konstrukcji) przydziela każdy piksel zdjęcia jakiemuś obiektowi albo podłożu,
ale drzewa, krzewy i płoty łapią całe płaty trawy i drogi między sobą. Taki obiekt kołysze się razem
z tłem, przygasa z „ramką” trawy i zasłania postacie pikselami podłoża (ludziki „wchodzą pod tekstury”).

`dopracuj` zwraca poprawione etykiety. Klasyfikator koloru (histogramy Lab) uczy się na całym zdjęciu:
podłoże = widoczna trawa i droga, obiekt = wnętrza obiektów daleko od brzegu. Piksele obiektu podobne
do podłoża, które stykają się z brzegiem obiektu, wracają do podłoża; wyspy wewnątrz (jasne liście,
prześwity) zostają. Etykiety dalej są partycją zdjęcia, więc złożenie warstw = zdjęcie co do piksela —
zmienia się tylko przydział pikseli, a podłoże pokazuje w tych miejscach prawdziwe piksele zdjęcia.
"""
import cv2
import numpy as np
from scipy import ndimage

# Konstrukcje, które łapią trawę między elementami (sztachety, deski, nogi, okolice kamieni).
TYPY = {'plot', 'tabliczka', 'drogowskaz', 'ul', 'lawka', 'kamien', 'doniczka', 'beczki', 'skrzynie', 'wiadro'}
# Nie ruszamy: rabaty i pole kwiatów (zieleń należy do obiektu), szkło (szklarnie, tunel, klatka),
# woda (most, pomost, łódka) i budynki (kontury z adnotacji są dokładne).
# Obiekt nie może stracić więcej (podejrzany wynik → zostaje jak był). Roślinność z segmentacji bywa
# w większości trawą (mały krzak + płat trawy), a oddane piksele i tak rysuje podłoże ze zdjęcia.
MAKS_UDZIAL = {'segmentacja': 0.92, 'adnotacja': 0.6}
BINY = 32            # histogram Lab 32^3
PROG = 1.2           # log-iloraz szans podłoże/obiekt, od którego piksel jest „podłożem”


def nadaje_sie(o):
    return o['zrodlo'] == 'segmentacja' or o['typ'] in TYPY


def _hist(idx, maska):
    h = np.bincount(idx[maska], minlength=BINY ** 3).astype(np.float64).reshape(BINY, BINY, BINY)
    h = ndimage.gaussian_filter(h, 0.8)
    return h / max(h.sum(), 1.0)


def podobne_do_podloza(img, Lz, znane_trawa, znane_droga, meta, skala):
    """Mapa bool: piksel ma kolor podłoża (trawy albo drogi) bardziej niż kolor obiektów."""
    lab = cv2.cvtColor(img, cv2.COLOR_BGR2LAB)
    q = (lab.astype(np.int32) * BINY) // 256
    idx = (q[..., 0] * BINY + q[..., 1]) * BINY + q[..., 2]
    # Wnętrza obiektów (≥ 3 px zdjęcia od brzegu) — próbka koloru obiektów.
    obj = Lz > 0
    brzeg = cv2.morphologyEx(Lz.astype(np.float32), cv2.MORPH_GRADIENT, np.ones((3, 3), np.uint8)) > 0
    odl = ndimage.distance_transform_edt(~brzeg)
    wnetrza = obj & (odl > 3 * skala)
    ho = _hist(idx, wnetrza)
    ht = _hist(idx, znane_trawa)
    hd = _hist(idx, znane_droga)
    e = 1e-7
    lo = np.log(ho + e)
    lt = np.log(ht + e) - lo
    ld = np.log(hd + e) - lo
    wynik = np.maximum(lt, ld)[q[..., 0], q[..., 1], q[..., 2]]
    return wynik > PROG


def dopracuj(img, Lz, meta, skala, gmask):
    H, W = Lz.shape
    znane = Lz == 0
    tr = cv2.resize(gmask['trawa'].astype(np.uint8), (W, H), interpolation=cv2.INTER_NEAREST) > 0
    dr = cv2.resize(gmask['sciezka'].astype(np.uint8), (W, H), interpolation=cv2.INTER_NEAREST) > 0
    pod = podobne_do_podloza(img, Lz, znane & tr, znane & dr, meta, skala)
    # Szum pojedynczych pikseli: otwarcie maski podłoża.
    pod = cv2.morphologyEx(pod.astype(np.uint8), cv2.MORPH_OPEN, np.ones((3, 3), np.uint8)).astype(bool)
    out = Lz.copy()
    slices = ndimage.find_objects(Lz)
    margines = 2
    stat = {'obiekty': 0, 'piksele_obiektow': 0, 'oddane_podlozu': 0, 'pominiete': 0}
    for k, o in enumerate(meta, start=1):
        if k - 1 >= len(slices) or slices[k - 1] is None or not nadaje_sie(o):
            continue
        ys, xs = slices[k - 1]
        y0, y1 = max(0, ys.start - margines), min(H, ys.stop + margines)
        x0, x1 = max(0, xs.start - margines), min(W, xs.stop + margines)
        m = Lz[y0:y1, x0:x1] == k
        if m.sum() < 40:
            continue
        kand = m & pod[y0:y1, x0:x1]
        if not kand.any():
            continue
        # Kandydaci połączeni z brzegiem obiektu (sąsiadują z czymkolwiek, co nie jest tym obiektem).
        zewn = cv2.dilate((~m).astype(np.uint8), np.ones((3, 3), np.uint8)).astype(bool) & m
        lab, n = ndimage.label(kand)
        przy = np.unique(lab[kand & zewn])
        oddane = np.isin(lab, przy[przy > 0])
        # Reszta obiektu: bez dziur i bez okruchów odciętych od głównej bryły.
        zost = ndimage.binary_fill_holes(m & ~oddane) & m
        lab2, n2 = ndimage.label(zost)
        if n2 > 1:
            pola = ndimage.sum(zost, lab2, range(1, n2 + 1))
            zost &= ~np.isin(lab2, 1 + np.nonzero(pola < max(8 * skala * skala, 0.04 * pola.max()))[0])
        oddane = m & ~zost
        udzial = oddane.sum() / m.sum()
        if udzial > MAKS_UDZIAL.get(o['zrodlo'], 0.6) or zost.sum() < 20:
            stat['pominiete'] += 1
            continue
        out[y0:y1, x0:x1][oddane] = 0
        stat['obiekty'] += 1
        stat['piksele_obiektow'] += int(m.sum())
        stat['oddane_podlozu'] += int(oddane.sum())
    return out, stat
