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
from common import TOOLS, load_json
import sylwetka074
import sylwetki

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


def podobne_do_podloza(img, Lz, znane_trawa, znane_droga, meta, skala, tylko_droga=False, prog=PROG):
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
    wynik = (ld if tylko_droga else np.maximum(lt, ld))[q[..., 0], q[..., 1], q[..., 2]]
    return wynik > prog


def metadane(meta, reguly=None):
    """Stopa z reguły QA (pole „podstawa”, piksele zdjęcia 1x): obiekt po ręcznym konturze sortuje się po stopie
    tego, co zostało w sprite'cie, a nie po najniższym wierszu segmentu (np. pasie cienia oddanym podłożu)."""
    if reguly is None:
        reguly = load_json(TOOLS / 'obiekty.json').get('wyciecia_qa', {})
    stopy = {i: list(r['podstawa']) for i, r in reguly.items() if 'podstawa' in r}
    return [dict(o, podstawa=stopy[o['id']]) if o['id'] in stopy else o for o in meta]


def dopracuj(img, Lz, meta, skala, gmask, reguly=None, z_raportem=False):
    """Czyści maski i opcjonalnie zwraca ślad decyzji dla QA.

    Reguły wyciecia_qa w obiekty.json są ręcznym wynikiem przeglądu na magencie
    i na źródle. Identyfikator ORAZ box muszą pasować: ponowna segmentacja nie
    może przypadkiem zastosować decyzji o trawie do innego drzewa. Globalne
    progi i limit utraty zostają bez zmian. Piksele przenoszone są do podłoża,
    więc sam obraz źródłowy pozostaje nietknięty.
    """
    H, W = Lz.shape
    if reguly is None:
        reguly = load_json(TOOLS / 'obiekty.json').get('wyciecia_qa', {})
    for o in meta:
        r = reguly.get(o['id'])
        if r and list(o['box']) != r['box']:
            raise ValueError(f'Reguła wycięcia QA nie pasuje do aktualnej segmentacji: {o["id"]}; wymagany przegląd.')
    znane = Lz == 0
    tr = cv2.resize(gmask['trawa'].astype(np.uint8), (W, H), interpolation=cv2.INTER_NEAREST) > 0
    dr = cv2.resize(gmask['sciezka'].astype(np.uint8), (W, H), interpolation=cv2.INTER_NEAREST) > 0
    pod = podobne_do_podloza(img, Lz, znane & tr, znane & dr, meta, skala)
    # Szum pojedynczych pikseli: otwarcie maski podłoża.
    pod = cv2.morphologyEx(pod.astype(np.uint8), cv2.MORPH_OPEN, np.ones((3, 3), np.uint8)).astype(bool)
    droga = None
    if any(r['tryb'] == 'droga_brzeg' for r in reguly.values()):
        droga = podobne_do_podloza(img, Lz, znane & tr, znane & dr, meta, skala, tylko_droga=True, prog=3.0)
        droga = cv2.morphologyEx(droga.astype(np.uint8), cv2.MORPH_OPEN, np.ones((3, 3), np.uint8)).astype(bool)
    out = Lz.copy()
    slices = ndimage.find_objects(Lz)
    margines = 2
    stat = {'obiekty': 0, 'piksele_obiektow': 0, 'oddane_podlozu': 0, 'pominiete': 0,
            'podloze_qa': 0, 'zachowane_qa': 0, 'kontury_qa': 0, 'droga_brzeg_qa': 0}
    raport = {}
    for k, o in enumerate(meta, start=1):
        r = reguly.get(o['id'])
        d = {'kwalifikuje_sie': bool(nadaje_sie(o) or r), 'pominiety': False,
             'status': 'nieczyszczony_typ', 'proponowane_oddanie': 0.0, 'oddano_px': 0}
        raport[o['id']] = d
        if r:
            d['regula_qa'] = r
        if k - 1 >= len(slices) or slices[k - 1] is None:
            d['status'] = 'brak_pikseli_wejscia'
            continue
        if not d['kwalifikuje_sie']:
            continue
        ys, xs = slices[k - 1]
        y0, y1 = max(0, ys.start - margines), min(H, ys.stop + margines)
        x0, x1 = max(0, xs.start - margines), min(W, xs.stop + margines)
        m = Lz[y0:y1, x0:x1] == k
        d['piksele_wejscia'] = int(m.sum())
        if r and r['tryb'] == 'zachowaj':
            d['status'] = 'zachowany_qa'
            stat['zachowane_qa'] += 1
            continue
        if r and r['tryb'] == 'podloze':
            out[y0:y1, x0:x1][m] = 0
            d.update(status='podloze_qa', proponowane_oddanie=1.0, oddano_px=int(m.sum()))
            stat['podloze_qa'] += 1
            stat['obiekty'] += 1
            stat['piksele_obiektow'] += int(m.sum())
            stat['oddane_podlozu'] += int(m.sum())
            continue
        if r and r['tryb'] == 'kontur':
            # Kontur po ręcznym przeglądzie dwóch mieszanych segmentów:
            # zachowuje liście/kwiaty bez zależności od ich koloru.
            keep = np.zeros(m.shape, np.uint8)
            polygons = r.get('polys', [r['poly']] if 'poly' in r else [])
            if not polygons:
                raise ValueError(f'Brak konturu QA: {o["id"]}')
            for polygon in polygons:
                pts = np.round(np.array(polygon, np.float64) * skala - [x0, y0]).astype(np.int32)
                cv2.fillPoly(keep, [pts], 1)
            zost = m & keep.astype(bool)
            if zost.sum() < 20:
                raise ValueError(f'Kontur QA nie zachowuje rośliny: {o["id"]}; wymagany przegląd.')
            oddane = m & ~zost
            out[y0:y1, x0:x1][oddane] = 0
            d.update(status='kontur_qa', proponowane_oddanie=round(float(oddane.sum() / m.sum()), 6), oddano_px=int(oddane.sum()))
            stat['kontury_qa'] += 1
            stat['obiekty'] += 1
            stat['piksele_obiektow'] += int(m.sum())
            stat['oddane_podlozu'] += int(oddane.sum())
            continue
        if m.sum() < 40:
            d['status'] = 'za_maly'
            continue
        if r and r['tryb'] == 'droga_brzeg':
            # Wyłącznie jawnie wybrany pas pod gankiem. Bez zieleni, dachów,
            # największej składowej ani automatycznego przycinania reszty bryły.
            strefa = np.zeros(m.shape, np.uint8)
            polygon = np.round(np.array(r['poly'], np.float64) * skala - [x0, y0]).astype(np.int32)
            cv2.fillPoly(strefa, [polygon], 1)
            kolor_drogi = droga[y0:y1, x0:x1].copy()
            if 'kolor_drogi_bgr' in r:
                # Jasny plac pod gankiem ma inny ton niż główna droga. Próbka
                # jest zapisana po przeglądzie źródła; działa tylko w polygonie.
                lab = cv2.cvtColor(img[y0:y1, x0:x1], cv2.COLOR_BGR2LAB).astype(np.float32)
                probka = cv2.cvtColor(np.array([[r['kolor_drogi_bgr']]], np.uint8), cv2.COLOR_BGR2LAB)[0, 0].astype(np.float32)
                kolor_drogi |= np.linalg.norm(lab - probka, axis=-1) <= r.get('promien_lab', 12)
            kand = m & kolor_drogi & strefa.astype(bool)
        else:
            kand = m & pod[y0:y1, x0:x1]
        if not kand.any():
            d['status'] = 'bez_kandydatow'
            continue
        # Kandydaci połączeni z brzegiem obiektu (sąsiadują z czymkolwiek, co nie jest tym obiektem).
        zewn = cv2.dilate((~m).astype(np.uint8), np.ones((3, 3), np.uint8)).astype(bool) & m
        lab, n = ndimage.label(kand)
        przy = np.unique(lab[kand & zewn])
        oddane = np.isin(lab, przy[przy > 0])
        # Reszta obiektu: bez dziur i bez okruchów odciętych od głównej bryły.
        zost = ndimage.binary_fill_holes(m & ~oddane) & m
        lab2, n2 = ndimage.label(zost)
        if n2 > 1 and not (r and r['tryb'] == 'droga_brzeg'):
            pola = ndimage.sum(zost, lab2, range(1, n2 + 1))
            zost &= ~np.isin(lab2, 1 + np.nonzero(pola < max(8 * skala * skala, 0.04 * pola.max()))[0])
        oddane = m & ~zost
        udzial = oddane.sum() / m.sum()
        limit = r.get('maks_udzial', 0.04) if r and r['tryb'] == 'droga_brzeg' else MAKS_UDZIAL.get(o['zrodlo'], 0.6)
        d.update(proponowane_oddanie=round(float(udzial), 6), limit_oddania=limit)
        if udzial > limit or zost.sum() < 20:
            stat['pominiete'] += 1
            d.update(pominiety=True, status='pominiety_limit_straty' if udzial > limit else 'pominiety_za_mala_reszta')
            continue
        out[y0:y1, x0:x1][oddane] = 0
        stat['obiekty'] += 1
        stat['piksele_obiektow'] += int(m.sum())
        stat['oddane_podlozu'] += int(oddane.sum())
        d.update(status='oczyszczony', oddano_px=int(oddane.sum()))
        if r and r['tryb'] == 'droga_brzeg':
            stat['droga_brzeg_qa'] += 1
            d['status'] = 'droga_brzeg_qa'
    # Ręcznie obejrzane brzegi 086: przywróć wyłącznie wskazane źródłowe
    # texele, po zwykłym czyszczeniu i odrzuceniu małych składowych.
    indeksy = {o['id']: k for k, o in enumerate(meta, 1)}
    for identifier, r in reguly.items():
        if 'chronione_texele3' not in r:
            continue
        if skala != 3 or r.get('skala', 3) != 3:
            raise ValueError(f'Chronione texele QA wymagają skali 3: {identifier}')
        pts = np.asarray(r['chronione_texele3'])
        k = indeksy.get(identifier)
        if (k is None or pts.ndim != 2 or pts.shape[1] != 2 or not np.issubdtype(pts.dtype, np.integer)
                or len(np.unique(pts, axis=0)) != len(pts)):
            raise ValueError(f'Nieprawidłowe chronione texele QA lub identyfikator: {identifier}')
        x, y = pts.T
        if np.any((x < 0) | (x >= W) | (y < 0) | (y >= H)) or np.any(Lz[y, x] != k):
            raise ValueError(f'Chronione texele QA: zmienił się źródłowy właściciel lub zakres: {identifier}')
        if np.any((out[y, x] != 0) & (out[y, x] != k)):
            raise ValueError(f'Chronione texele QA nie mogą przejmować innego obiektu: {identifier}')
        przywrocone = int(np.count_nonzero(out[y, x] == 0))
        out[y, x] = k
        d = raport[identifier]
        d['chronione_texele3_qa'] = len(pts)
        d['przywrocono_px'] = przywrocone
        d['oddano_px'] -= przywrocone
        if przywrocone:
            d['proponowane_oddanie'] = round(d['oddano_px'] / d['piksele_wejscia'], 6)
        stat['oddane_podlozu'] -= przywrocone
    out, sylwetka = sylwetka074.popraw(img, Lz, out, meta, skala)
    if sylwetka:
        stat['sylwetka074'] = sylwetka
        # Po lokalnym przeglądzie etykiety mogą przyjąć piksele. Ślad rozróżnia
        # oddanie i przyjęcie, zamiast mylić migrację z ujemnym czyszczeniem.
        for k in sylwetka['dotkniete_etykiety']:
            if k == 0:
                continue
            d = raport[meta[k - 1]['id']]
            d['oddano_px'] = int(((Lz == k) & (out != k)).sum())
            d['przyjeto_px'] = int(((Lz != k) & (out == k)).sum())
            d['sylwetka074_qa'] = True
            d['pominiety'] = False
    # Kolejne fizyczne sylwetki (086, 050/051, 052/053) — zamrożone maski po przeglądzie.
    przed_sylwetkami = out
    out, drzewa = sylwetki.popraw(img, Lz, out, meta, skala)
    if drzewa:
        stat['sylwetki'] = drzewa
        dotkniete = sorted({k for r in drzewa.values() for k in r['dotkniete_etykiety'] if k})
        for k in dotkniete:
            d = raport[meta[k - 1]['id']]
            d['oddano_px'] = int(((Lz == k) & (out != k)).sum())
            d['przyjeto_px'] = int(((Lz != k) & (out == k)).sum())
            d['sylwetki_qa'] = True
            d['pominiety'] = False
        stat['oddane_podlozu'] += int(((przed_sylwetkami > 0) & (out == 0)).sum()) - int(((przed_sylwetkami == 0) & (out > 0)).sum())
    return (out, stat, raport) if z_raportem else (out, stat)
