"""Spójne kępy wiatru z sąsiednich segmentów zdjęcia, bez zmiany masek ani pikseli.

Graf korzysta z etykiet przed czyszczeniem (wycięcie trawy nie urywa sąsiedztwa),
a podstawa i wysokość wynikają z pikseli pozostałych po czyszczeniu. Wszystkie
fragmenty kępy dostają identyczne parametry jednej afinicznej deformacji w shaderze.
"""
import math

import cv2
import numpy as np
from scipy import ndimage

ROSLINNOSC = {'drzewo_lisciaste', 'drzewo_iglaste', 'krzew_kwitnacy', 'trzcina', 'jablon'}
MIN_GRANICA = 0.15   # wspólna granica / mniejszy obwód segmentu
MAX_CHROMA = 18.0    # odległość a,b w standardowej przestrzeni CIE Lab
MAX_SWIATLO = 32.0
# Ciągły pas lasu nie może przez łańcuch sąsiedztw stać się jednym wielkim drzewem.
MAX_ROZMIAR = (180, 220)  # px zdjęcia, niezależnie od skali atlasu


def grupuj(etykiety, obraz, meta, czyste=None, zamkniete=()):
    """Zwróć parametry po id obiektu. Wejścia 1x pozostają nietknięte.

    Etykieta k wskazuje meta[k-1]; obiekty z adnotacji i kamienie nie należą
    do grafu. Przerwy podłoża i styki samym narożnikiem nie łączą kęp.
    `zamkniete`: listy etykiet zatwierdzonych fizycznych drzew (sylwetki.py) —
    każda to jedna kępa, do której nie dołącza żaden inny segment.
    """
    if czyste is None:
        czyste = etykiety
    if etykiety.shape != czyste.shape or obraz.shape[:2] != etykiety.shape:
        raise ValueError('Kępy wymagają obrazu i obu map etykiet w rozdzielczości zdjęcia 1x')
    n = len(meta) + 1
    sl = ndimage.find_objects(etykiety, max_label=n - 1)
    clean_sl = ndimage.find_objects(czyste, max_label=n - 1)
    aktywne = {i for i, o in enumerate(meta, 1)
               if o.get('zrodlo') == 'segmentacja' and o.get('kategoria') in ROSLINNOSC
               and sl[i - 1] is not None and clean_sl[i - 1] is not None}
    lab = cv2.cvtColor(obraz.astype(np.float32) / 255.0, cv2.COLOR_BGR2LAB)
    barwa, box, parent = {}, {}, {i: i for i in aktywne}
    for i in aktywne:
        sy, sx = sl[i - 1]
        barwa[i] = np.median(lab[sy, sx][etykiety[sy, sx] == i], axis=0)
        box[i] = (sx.start, sy.start, sx.stop, sy.stop)

    def root(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i

    zbior = {}
    for zi, grupa in enumerate(zamkniete):
        czlonkowie = sorted(k for k in grupa if k in aktywne)
        for k in czlonkowie:
            zbior[k] = zi
        for k in czlonkowie[1:]:
            ra, rb = root(czlonkowie[0]), root(k)
            if ra != rb:
                ba, bb = box[ra], box[rb]
                parent[rb] = ra
                box[ra] = (min(ba[0], bb[0]), min(ba[1], bb[1]), max(ba[2], bb[2]), max(ba[3], bb[3]))

    # Każda różna para pikseli 4-sąsiedztwa to jeden odcinek obwodu.
    pary = []
    for a, b in ((etykiety[:, :-1], etykiety[:, 1:]), (etykiety[:-1], etykiety[1:])):
        m = a != b
        pary.append(np.stack((a[m], b[m]), axis=1))
    pary = np.concatenate(pary)
    obwod = np.bincount(pary.ravel(), minlength=n)
    for brzeg in (etykiety[0], etykiety[-1], etykiety[:, 0], etykiety[:, -1]):
        obwod += np.bincount(brzeg, minlength=n)
    pary.sort(axis=1)
    kod, ile = np.unique(pary[:, 0].astype(np.int64) * n + pary[:, 1], return_counts=True)
    krawedzie = []
    for klucz, dlugosc in zip(kod, ile):
        a, b = divmod(int(klucz), n)
        if a not in aktywne or b not in aktywne:
            continue
        # Trzciny na brzegu nie przyłączają się do korony drzewa nad wodą.
        if (meta[a - 1]['kategoria'] == 'trzcina') != (meta[b - 1]['kategoria'] == 'trzcina'):
            continue
        # Zatwierdzone drzewo jest zamknięte: ani nie przyjmuje, ani nie oddaje segmentów.
        if zbior.get(a) != zbior.get(b):
            continue
        udzial = dlugosc / min(obwod[a], obwod[b])
        delta = barwa[a] - barwa[b]
        chroma = float(np.linalg.norm(delta[1:]))
        if udzial >= MIN_GRANICA and chroma <= MAX_CHROMA and abs(delta[0]) <= MAX_SWIATLO:
            # Najsilniejsze połączenia pierwsze; id rozstrzyga remisy deterministycznie.
            sila = udzial / (1 + chroma / MAX_CHROMA)
            ids = sorted((meta[a - 1]['id'], meta[b - 1]['id']))
            krawedzie.append((-sila, ids, a, b))
    for _, _, a, b in sorted(krawedzie):
        ra, rb = root(a), root(b)
        if ra == rb:
            continue
        ba, bb = box[ra], box[rb]
        razem = (min(ba[0], bb[0]), min(ba[1], bb[1]), max(ba[2], bb[2]), max(ba[3], bb[3]))
        if razem[2] - razem[0] > MAX_ROZMIAR[0] or razem[3] - razem[1] > MAX_ROZMIAR[1]:
            continue
        parent[rb] = ra
        box[ra] = razem

    grupy = {}
    for i in sorted(aktywne):
        grupy.setdefault(root(i), []).append(i)
    H, W = etykiety.shape
    wynik = {}
    for grupa in grupy.values():
        sy0 = min(clean_sl[i - 1][0].start for i in grupa)
        sy1 = max(clean_sl[i - 1][0].stop for i in grupa)
        sx0 = min(clean_sl[i - 1][1].start for i in grupa)
        sx1 = max(clean_sl[i - 1][1].stop for i in grupa)
        maska = np.isin(czyste[sy0:sy1, sx0:sx1], grupa)
        y, x = np.nonzero(maska)
        dol = y >= y.max() - max(2, (sy1 - sy0) // 8)
        bx = sx0 + float(x[dol].mean()) + 0.5
        by = sy1
        wx, wy = (bx - W / 2) / 100.0, (H / 2 - by) / 100.0
        parametry = {
            'kepa_wiatru': min(meta[i - 1]['id'] for i in grupa),
            'podstawa_wiatru': round(wy, 6),
            # Fala przechodzi przez całą mapę; bez hasha ani losowania faz.
            'faza_kepy': round(((wx * 0.6 + wy * 0.25) / math.tau) % 1.0, 6),
            'amplituda_kepy': 1.0,
            'wysokosc_kepy': round(max(0.2, (sy1 - sy0) / 100.0), 6),
        }
        for i in grupa:
            wynik[meta[i - 1]['id']] = dict(parametry)
    return wynik
