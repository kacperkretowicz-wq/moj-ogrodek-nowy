#!/usr/bin/env python3
"""Zestaw UI w stylu wzorców R04/R01 (18.10.2026): stragan, karty, arkusz, kapsuły paska, ikony doku.

Decyzja właściciela 18.10: stragan i interfejs mają wyglądać jak wzorzec R04 — grafiki wycinamy z
wzorców (zamiast rysować je w kodzie), wyostrzone lokalnie Real-ESRGAN (realesrgan-x4plus-anime, jak
zdjęcie mapy w wyostrz.py), bez cieni rysowanych w kodzie. Liczby i ceny z makiet nie są brane (D11):
cyfry są wymazywane, karty mają pusty środek i pusty pasek ceny.

Źródła:
- R04 = ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif, panel 4 (prawy dół,
  768x1403) wyostrzony 4x -> ArtDirection/References/UI_2026-10-18/r04_panel4_ai_x4.png (LFS). Gdy pliku
  brak, a MAPA_REALESRGAN wskazuje folder z realesrgan-ncnn-vulkan.exe, skrypt go odtwarza.
  Stragan, karta i kafel, arkusz, X, kapsuły paska, ikony doku.
- R07 = ArtDirection/References/Gemini_Generated_Image_yz0swzyz0swzyz0s.jfif, panele 1 i 4 wyostrzone
  tak samo (r07_panel1_ai_x4.png, r07_panel4_ai_x4.png): zielony przycisk „Odbierz wszystko” bez napisu
  (warianty niebieski i złoty = odcień obręczy kapsuł R04), zakładki „Rośliny”/„Zwierzęta” bez napisu
  i linia pod zakładkami.
- R04 panel 3 (r04_panel3_ai_x4.png): ikony narzędzi z paska (konewka, łopatka, torebka nasion, worek);
  R07 panel 2 (r07_panel2_ai_x4.png): domek z dymka „Mój Ogród” (ikona doku „Ogród”).
- Inbox (T06): notatnik Kroniki (R04 nie ma tej ikony).
Wycięcia bez cieni wzorca: maska kształtu bierze tylko obrys i wnętrze (półprzezroczysta poświata
i chłodny cień pod kapsułami odpadają), brzeg wygładzony w 4x.

Wyjście: jeden atlas Assets/Art/Mapa/UI/ui_atlas.png (wszystkie elementy UI batchują się razem) w
rozdzielczości kanwy 1080 (1 px wzorca 1x = 1,40625 px); prostokąty i obramowania 9-slice w ui.json
(unity.py zapisuje .meta atlasu i podpina zestaw do MapaGra.wyglad).

    PYTHONUTF8=1 python Tools/Mapa/ui.py [--podglad katalog]
"""
import argparse
import hashlib
import json
import os
import subprocess
from pathlib import Path

import cv2
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
R04 = ROOT / 'ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif'
ZRODLA = ROOT / 'ArtDirection/References/UI_2026-10-18'
R04_AI = ZRODLA / 'r04_panel4_ai_x4.png'
R07 = ROOT / 'ArtDirection/References/Gemini_Generated_Image_yz0swzyz0swzyz0s.jfif'
R07_AI = {1: ZRODLA / 'r07_panel1_ai_x4.png', 2: ZRODLA / 'r07_panel2_ai_x4.png', 4: ZRODLA / 'r07_panel4_ai_x4.png'}
R04_P3_AI = ZRODLA / 'r04_panel3_ai_x4.png'
PANELE = {1: (0, 0, 768, 1403), 2: (768, 0, 1536, 1403), 3: (0, 1403, 768, 2806),
          4: (768, 1403, 1536, 2806)}   # panele wzorca 1536x2806 (x0, y0, x1, y1)
INBOX = ROOT / 'Assets/ImportedEmber/Inbox'
OUT = ROOT / 'Assets/Art/Mapa/UI'
PANEL4 = (768, 1403, 1536, 2806)          # prawy dolny panel R04 (x0, y0, x1, y1)
K = 4                                     # skala wyniku Real-ESRGAN
SKALA = 1080 / 768                        # 1 px wzorca -> px kanwy 1080x2340


def sha(p):
    return hashlib.sha256(Path(p).read_bytes()).hexdigest()


def zrodlo_ai(wzorzec=R04, panel=PANEL4, wynik=R04_AI):
    """Panel wzorca wyostrzony 4x (plik w ZRODLA); gdy go brak, odtwarzany narzędziem z MAPA_REALESRGAN."""
    if wynik.exists():
        return cv2.imread(str(wynik), cv2.IMREAD_COLOR)
    narzedzie = os.environ.get('MAPA_REALESRGAN')
    if not narzedzie:
        raise SystemExit(f'Brak {wynik}; ustaw MAPA_REALESRGAN (folder realesrgan-ncnn-vulkan.exe), aby go odtworzyć.')
    ZRODLA.mkdir(parents=True, exist_ok=True)
    wej = wynik.with_name(wynik.stem.replace('_ai_x4', '') + '.png')
    img = cv2.imread(str(wzorzec), cv2.IMREAD_COLOR)
    x0, y0, x1, y1 = panel
    cv2.imwrite(str(wej), img[y0:y1, x0:x1])
    subprocess.run([str(Path(narzedzie) / 'realesrgan-ncnn-vulkan.exe'), '-i', str(wej), '-o', str(wynik),
                    '-n', 'realesrgan-x4plus-anime'], check=True, cwd=narzedzie)
    wej.unlink()
    return cv2.imread(str(wynik), cv2.IMREAD_COLOR)


def wytnij(ai, x0, y0, x1, y1):
    """Wycinek w układzie wzorca 1x (768x1403) z obrazu 4x."""
    return ai[int(y0 * K):int(y1 * K), int(x0 * K):int(x1 * K)].copy()


def do_kanwy(img, szer=None):
    """4x -> rozdzielczość kanwy (LANCZOS, bez wyostrzania)."""
    h, w = img.shape[:2]
    nw = szer or max(1, round(w / K * SKALA))
    nh = max(1, round(h * nw / w))
    return cv2.resize(img, (nw, nh), interpolation=cv2.INTER_AREA)


def rgba(bgr, alfa=None):
    a = np.full(bgr.shape[:2], 255, np.uint8) if alfa is None else alfa
    return np.dstack([bgr, a])


def wymaz(img, maska, promien=9):
    return cv2.inpaint(img, maska.astype(np.uint8) * 255, promien, cv2.INPAINT_TELEA)


def alfa_od_tla(img, tlo_bgr, prog=(24, 60)):
    """Alfa obiektu na jednolitym tle: odległość koloru od tła, wypełnione dziury, łagodna krawędź."""
    d = np.sqrt(((img.astype(np.float32) - np.asarray(tlo_bgr, np.float32)) ** 2).sum(2))
    twarda = d > prog[1]
    twarda = cv2.morphologyEx(twarda.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8)).astype(bool)
    # największa spójna część + wypełnione dziury (białe okienka ikon)
    n, lab, stat, _ = cv2.connectedComponentsWithStats(twarda.astype(np.uint8), 8)
    if n > 1:
        duze = [i for i in range(1, n) if stat[i, cv2.CC_STAT_AREA] >= 0.02 * stat[1:, cv2.CC_STAT_AREA].max()]
        twarda = np.isin(lab, duze)
    wyp = twarda.copy().astype(np.uint8)
    h, w = wyp.shape
    zalew = np.zeros((h + 2, w + 2), np.uint8)
    tlo = wyp.copy()
    cv2.floodFill(tlo, zalew, (0, 0), 2)
    wyp = (tlo != 2)
    miekka = np.clip((d - prog[0]) / (prog[1] - prog[0]), 0, 1)
    brzeg = cv2.dilate(wyp.astype(np.uint8), np.ones((5, 5), np.uint8)).astype(bool)
    a = np.where(wyp, 1.0, np.where(brzeg, miekka, 0.0))
    return (a * 255).astype(np.uint8)


def odmieszaj(img, alfa, tlo):
    """Usuń poświatę tła z półprzezroczystych krawędzi: c = (c - (1 - a) * tło) / a."""
    a = (alfa.astype(np.float32) / 255)[..., None]
    c = (img.astype(np.float32) - (1 - a) * np.asarray(tlo, np.float32)) / np.maximum(a, 0.08)
    return np.where(a > 0.98, img, np.clip(c, 0, 255)).astype(np.uint8)


def maska_ksztaltu(img, tlo, prog=60, cien=False):
    """Alfa obiektu na jednolitym tle bez cieni wzorca: twarde piksele (odległość od tła > prog) z
    wypełnionymi dziurami i bez drobnych okruchów. cien=True odcina też mało nasycony cień pod
    kapsułami R04 i przyciskiem R07 (obręcze są nasycone, wnętrze jasne). Brzeg: kształt zwężony o 2 px 4x i wygładzony,
    więc półprzezroczysty jest tylko obrys — bez jasnej otoczki tła."""
    f = img.astype(np.float32)
    d = np.sqrt(((f - np.asarray(tlo, np.float32)) ** 2).sum(2))
    twarda = d > prog
    if cien:
        hsv = cv2.cvtColor(img, cv2.COLOR_BGR2HSV)
        s, v = hsv[..., 1], hsv[..., 2]
        chlodny = (s < 82) & (v < 218) & (f[..., 0] >= f[..., 2] - 12)   # cień kapsuł R04 na niebie
        szary = (s < 45) & (v < 225)                                    # cień przycisku R07 na arkuszu
        twarda &= ~(chlodny | szary)
    twarda = cv2.morphologyEx(twarda.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8))
    n, lab, stat, _ = cv2.connectedComponentsWithStats(twarda, 8)
    if n > 1:
        duze = [i for i in range(1, n) if stat[i, cv2.CC_STAT_AREA] >= 0.02 * stat[1:, cv2.CC_STAT_AREA].max()]
        twarda = np.isin(lab, duze).astype(np.uint8)
    h, w = twarda.shape
    zalew = twarda.copy()
    znacznik = np.zeros((h + 2, w + 2), np.uint8)
    for y, x in ((0, 0), (0, w - 1), (h - 1, 0), (h - 1, w - 1)):
        if zalew[y, x] == 0:
            cv2.floodFill(zalew, znacznik, (x, y), 2)
    ksztalt = cv2.erode((zalew != 2).astype(np.uint8), np.ones((3, 3), np.uint8)).astype(np.float32)
    return (np.clip(cv2.GaussianBlur(ksztalt, (0, 0), 1.6), 0, 1) * 255).astype(np.uint8)


def profil_wierszy(img, wnetrze, pasy):
    """Kolor każdego wiersza: mediana pikseli wnętrza w podanych pasach kolumn (bez napisów i ikon)."""
    h = img.shape[0]
    prof = np.zeros((h, 3), np.float32)
    ok = np.zeros(h, bool)
    for y in range(h):
        px = np.concatenate([img[y, a:b][wnetrze[y, a:b]] for a, b in pasy])
        if len(px) >= 3:
            prof[y] = np.median(px, 0)
            ok[y] = True
    ys = np.nonzero(ok)[0]
    for c in range(3):
        prof[:, c] = np.interp(np.arange(h), ys, prof[ys, c])
    return prof


def kadr_alfy(img):
    ys, xs = np.nonzero(img[..., 3] > 8)
    return img[max(0, ys.min() - 2):ys.max() + 3, max(0, xs.min() - 2):xs.max() + 3]


# ------------------------------------------------------------------ elementy

def stragan(ai):
    """Scena straganu z Panem Janem (R04 panel 4) od nieba nad markizą do dolnej linii przedniej deski lady."""
    x0, y0, x1, y1 = 0, 146, 768, 561
    img = wytnij(ai, x0, y0, x1, y1)
    # koralowe X wzorca (środek 1x ok. (711.5, 581.5), r 35) wchodzi w kadr od y≈549 — wymazane
    yy, xx = np.mgrid[0:img.shape[0], 0:img.shape[1]]
    cx, cy, r = (711.5 - x0) * K, (581.5 - y0) * K, 38 * K
    maska = (xx - cx) ** 2 + (yy - cy) ** 2 <= r * r
    img = wymaz(img, maska, 15)
    return rgba(do_kanwy(img, 1080))

def biegi_obrysu(obrys_wiersz):
    """Koniec lewego i początek prawego biegu obrysu w wierszu (None, gdy wiersz to sam obrys)."""
    xs = np.nonzero(obrys_wiersz)[0]
    if len(xs) < 2:
        return None
    l, p = xs[0], xs[-1]
    while l + 1 < len(obrys_wiersz) and obrys_wiersz[l + 1]:
        l += 1
    while p - 1 >= 0 and obrys_wiersz[p - 1]:
        p -= 1
    return (l, p) if p - l > 30 * K else None


def karta(ai):
    """Karta oferty R04 (nasiona róży, „150”) z pustym środkiem i pustym paskiem ceny.

    Każdy wiersz między lewym a prawym biegiem obrysu dostaje kolor mediany pasów tuż przy obrysie
    (pionowy gradient wzorca i pasek ceny bez paczki, monety i cyfr); alfa = obrys z wnętrzem,
    bez cienia pod kartą."""
    x0, y0, x1, y1 = 60, 615, 274, 851
    img = wytnij(ai, x0, y0, x1, y1)
    h, w = img.shape[:2]
    tlo = np.median(np.concatenate([img[:2 * K].reshape(-1, 3), img[:, :2 * K].reshape(-1, 3)]), 0)
    alfa = maska_ksztaltu(img, tlo, 60)
    obrys = img.astype(np.float32).mean(2) < 185
    out = img.copy()
    for y in range(h):
        biegi = biegi_obrysu(obrys[y])
        if biegi is None:
            continue
        l, p = biegi
        px = np.concatenate([img[y, l + 1 + 2 * K:l + 1 + 14 * K], img[y, p - 14 * K:p - 2 * K]])
        out[y, l + 1:p] = np.median(px, 0).astype(np.uint8)
    gora_paska = (784 - y0) * K
    wynik = do_kanwy(rgba(out, alfa))
    pasek_px = round((h - gora_paska) / K * SKALA)
    return wynik, pasek_px


def kafel(karta_img, pasek_px):
    """Kafel R04 (jak kafle narzędzi i ozdób w panelach 1 i 3): karta bez paska ceny — wiersze paska
    w kolorze wnętrza tuż nad nim, gruba dolna krawędź wzorca zostaje; 9-slice rozciąga środek."""
    img = karta_img.copy()
    h = img.shape[0]
    jasnosc = img[..., :3].astype(np.float32).mean(2)
    g = h - pasek_px - 6
    wzor = np.median(img[g, img.shape[1] // 3:2 * img.shape[1] // 3, :3], 0).astype(np.uint8)
    pasek = np.zeros(img.shape[:2], bool)
    pasek[g:] = (img[g:, :, 3] > 250) & (jasnosc[g:] > 195)      # pasek i wnętrze; obrys i dolna krawędź zostają
    img[pasek, :3] = wzor
    return img


def karta_wybrana(karta_img):
    """Ta sama karta ze złotą obwódką (#eca63e) zamiast brązowej — stan wybranej partii/towaru."""
    img = karta_img.copy()
    bgr = img[..., :3].astype(np.float32)
    lum = bgr.mean(2)
    a = img[..., 3] > 200
    wnetrze = cv2.erode(a.astype(np.uint8), np.ones((9, 9), np.uint8)).astype(bool)
    obwod = a & ~wnetrze & (lum < 215)
    zloty = np.array([62, 166, 236], np.float32)                 # BGR #eca63e
    bgr[obwod] = bgr[obwod] * 0.25 + zloty * 0.75
    img[..., :3] = np.clip(bgr, 0, 255).astype(np.uint8)
    return img


def arkusz(ai):
    """Arkusz R04 jako 9-slice: jasna obwódka 8 px, beżowa linia 3 px, kremowe wnętrze (kolory
    zmierzone na krawędzi arkusza wzorca), promień rogu 30 px wzorca; rysowane w 4x i zmniejszone."""
    obwodka, linia, wnetrze = (222, 243, 254), (180, 208, 224), (228, 246, 254)   # BGR
    r, n = 30 * K, 100 * K
    img = np.zeros((n, n, 4), np.uint8)
    def prostokat(inset, promien, kolor):
        m = np.zeros((n, n), np.uint8)
        a, b = inset, n - 1 - inset
        cv2.rectangle(m, (a + promien, a), (b - promien, b), 255, -1)
        cv2.rectangle(m, (a, a + promien), (b, b - promien), 255, -1)
        for cx, cy in ((a + promien, a + promien), (b - promien, a + promien), (a + promien, b - promien), (b - promien, b - promien)):
            cv2.circle(m, (cx, cy), promien, 255, -1, lineType=cv2.LINE_AA)
        a_ = m.astype(np.float32)[..., None] / 255
        img[..., :3] = (img[..., :3] * (1 - a_) + np.asarray(kolor, np.float32) * a_).astype(np.uint8)
        img[..., 3] = np.maximum(img[..., 3], m)
    prostokat(0, r, obwodka)
    prostokat(8 * K, r - 8 * K, linia)
    prostokat(11 * K, r - 11 * K, wnetrze)
    wynik = do_kanwy(img)
    b = round(34 * SKALA)
    return wynik, b

def zamknij(ai):
    """Koralowe X wzorca (okrąg z ciemną obwódką). Środek i promień dopasowane do konturu koła we wzorcu
    (19.10): dawny kadr 674..750 x 544..620 był o 2,6 px za wysoko i o 1 px za duży, więc u góry przycisku
    prześwitywał zielony sierp tła."""
    cx, cy, promien = 711.94, 584.6, 35.5          # środek i zewnętrzny brzeg konturu (1x, dopasowanie okręgu)
    x0, y0, x1, y1 = cx - 38, cy - 38, cx + 38, cy + 38
    img = wytnij(ai, x0, y0, x1, y1)
    h, w = img.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    r = promien * K
    d = np.sqrt((xx - (cx * K - int(x0 * K))) ** 2 + (yy - (cy * K - int(y0 * K))) ** 2)
    alfa = (np.clip(r - d, 0, 1.5 * K) / (1.5 * K) * 255).astype(np.uint8)
    return kadr_alfy(do_kanwy(rgba(img, alfa)))


KAPSULY = {
    # nazwa: (x0, x1, koniec ikony 1x, wymaz cyfr (x0, x1))
    'kapsula_gwiazda': (16, 181, 98, (100, 164)),
    'kapsula_moneta': (183, 474, 272, (290, 458)),
    'kapsula_kropla': (476, 626, 540, (548, 608)),
}


def wypelnij_wnetrze(img, cx0, cx1, srodek_y):
    """Zastąp wnętrze kapsuły między cx0 a cx1 płynnym przejściem lewa->prawa krawędź (wiersz po wierszu).
    Wiersze: tylko te, w których kolumna przed cx0 ma kolor wnętrza (bez obręczy i jej odblasku)."""
    wn = img[srodek_y, cx0 - 2 * K:cx0].astype(np.float32).mean(0)
    lewa = img[:, cx0 - 2 * K:cx0].astype(np.float32).mean(1)
    prawa = img[:, cx1:cx1 + 2 * K].astype(np.float32).mean(1)
    ok = (np.abs(lewa - wn).sum(1) < 40) & (np.abs(prawa - wn).sum(1) < 55)
    t = np.linspace(0, 1, cx1 - cx0, dtype=np.float32)[None, :, None]
    for y in np.nonzero(ok)[0]:
        img[y, cx0:cx1] = (lewa[y][None, :] * (1 - t[0]) + prawa[y][None, :] * t[0]).astype(np.uint8)
    return img


def kapsula(ai, x0, x1, ikona_x, cyfry):
    """Kapsuła paska R04 z ikoną po lewej; cyfry zastąpione gładkim wnętrzem, bez cienia pod obręczą."""
    y0, y1 = 22, 138
    img = wytnij(ai, x0, y0, x1, y1)
    img = wypelnij_wnetrze(img, (cyfry[0] - x0) * K, (cyfry[1] - x0) * K, (78 - y0) * K)
    tlo = np.array([224, 217, 168])                                 # niebo za paskiem (BGR)
    pelny = do_kanwy(rgba(img, maska_ksztaltu(img, tlo, 70, cien=True)))
    wynik = kadr_alfy(pelny)
    lewo = max(0, int(np.nonzero(pelny[..., 3] > 8)[1].min()) - 2)
    lewa = round((ikona_x - x0 + 6) * SKALA) - lewo
    prawa = wynik.shape[0] // 2
    return wynik, (lewa, prawa)


def kapsula_okragla(ai):
    """Okrągła kapsuła (zegar wzorca) bez zegara — tło przycisku plecaka."""
    x0, y0, x1, y1 = 630, 22, 757, 138
    img = wytnij(ai, x0, y0, x1, y1)
    img = wypelnij_wnetrze(img, (656 - x0) * K, (734 - x0) * K, (80 - y0) * K)
    tlo = np.array([224, 217, 168])
    return kadr_alfy(do_kanwy(rgba(img, maska_ksztaltu(img, tlo, 70, cien=True))))


def skroc(img, lewa, prawa, srodek=8):
    """Element 9-slice z jednolitym środkiem: końce (lewa/prawa px) i wąski pas prostego odcinka tuż za
    lewym końcem (ciągłość z końcem, bez szwu ze środka wzorca)."""
    w = img.shape[1]
    return np.hstack([img[:, :lewa], img[:, lewa:lewa + srodek], img[:, w - prawa:]])


def przycisk_r07(ai1):
    """Zielony przycisk R07 („Odbierz wszystko”, panel 1) bez napisu i bez cienia pod spodem.
    Zostają z wzorca: obrys z obrączką cieniowania (6 px wzorca od brzegu), połysk i dolna krawędź.
    Wnętrze dostaje pionowy profil koloru wzorca (mediana czystych pikseli każdego wiersza, wygładzona),
    więc po napisie nie zostają kontury liter. Zwraca (obraz skrócony do końców 9-slice, szerokość końca)."""
    x0, y0, x1, y1 = 180, 924, 592, 1042
    img = wytnij(ai1, x0, y0, x1, y1)
    h, w = img.shape[:2]
    tlo = np.median(np.concatenate([img[:2 * K].reshape(-1, 3), img[:, :2 * K].reshape(-1, 3),
                                    img[:, -2 * K:].reshape(-1, 3)]), 0)
    alfa = maska_ksztaltu(img, tlo, 60, cien=True)
    pelny = (alfa > 128).astype(np.uint8)
    wn = cv2.erode(pelny, np.ones((14, 14), np.uint8)).astype(bool)
    hsv = cv2.cvtColor(img, cv2.COLOR_BGR2HSV)
    bialy = (hsv[..., 1] < 90) & (hsv[..., 2] > 200) & wn
    c0, c1 = int(w * 0.3), int(w * 0.7)
    wiersze = np.nonzero(bialy[:, c0:c1].sum(1) > 2 * K)[0]
    g, d = wiersze.min() - 10 * K, wiersze.max() + 4 * K          # + wielkie litery i ogonki
    tekst = np.zeros_like(wn)
    tekst[g:d] = bialy[g:d]
    kolo = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9 * K + 1, 9 * K + 1))
    tekst = cv2.dilate(tekst.astype(np.uint8), kolo).astype(bool) & wn
    polysk = cv2.dilate((bialy & (np.arange(h)[:, None] < g)).astype(np.uint8), np.ones((3 * K, 3 * K), np.uint8)).astype(bool)
    f = img.astype(np.float32)
    prof = profil_wierszy(f, wn & ~tekst & ~polysk, [(0, w)])
    prof = cv2.GaussianBlur(prof[:, None, :], (1, 0), sigmaX=0.1, sigmaY=2 * K)[:, 0, :]
    wnetrze = cv2.erode(pelny, np.ones((12 * K + 1, 12 * K + 1), np.uint8)).astype(bool) & ~polysk
    m = cv2.GaussianBlur(wnetrze.astype(np.float32), (0, 0), 1.5 * K)[..., None] * pelny[..., None]
    out = (f * (1 - m) + prof[:, None, :] * m).astype(np.uint8)
    wynik = do_kanwy(rgba(out, alfa))
    koniec = round(wynik.shape[0] / 2 + 8)
    return kadr_alfy(skroc(wynik, koniec, koniec)), koniec


def odcien_obreczy(img):
    """Mediana odcienia (OpenCV 0–180) nasyconych pikseli obręczy kapsuły R04."""
    hsv = cv2.cvtColor(img[..., :3], cv2.COLOR_BGR2HSV)
    m = (img[..., 3] > 200) & (hsv[..., 1] > 110) & (hsv[..., 2] > 110)
    return int(np.median(hsv[..., 0][m]))


def przemaluj(img, cel_h, nasycenie=1.0, jasnosc=1.0):
    """Zielone piksele przycisku -> odcień cel_h; jasność i alfa bez zmian (rysunek wzorca zostaje)."""
    hsv = cv2.cvtColor(img[..., :3], cv2.COLOR_BGR2HSV).astype(np.float32)
    zielone = (hsv[..., 0] > 25) & (hsv[..., 0] < 85) & (hsv[..., 1] > 30)
    zr = np.median(hsv[..., 0][zielone & (img[..., 3] > 200)])
    hsv[..., 0] = np.where(zielone, (hsv[..., 0] + cel_h - zr) % 180, hsv[..., 0])
    hsv[..., 1] = np.clip(hsv[..., 1] * nasycenie, 0, 255)
    hsv[..., 2] = np.clip(hsv[..., 2] * jasnosc, 0, 255)
    out = img.copy()
    out[..., :3] = cv2.cvtColor(hsv.astype(np.uint8), cv2.COLOR_HSV2BGR)
    return out


def wcisniety(img):
    """Stan wciśnięty: ten sam rysunek o 12% ciemniejszy."""
    out = img.copy()
    out[..., :3] = (out[..., :3].astype(np.float32) * 0.88).astype(np.uint8)
    return out


def zakladka_r07(ai4, x0, y0, x1, y1, pasy):
    """Zakładka R07 (panel 4, „Rośliny”/„Zwierzęta”) bez napisu. Kształt = wszystko, czego nie da się
    zalać od górnych rogów kolorem arkusza (aktywna jest otwarta od dołu i ma odcinki linii po bokach).
    pasy: kolumny 1x wolne od napisu, z których bierze się kolor wierszy."""
    img = wytnij(ai4, x0, y0, x1, y1)
    h, w = img.shape[:2]
    tlo = np.median(img[:2 * K].reshape(-1, 3), 0)
    d = np.sqrt(((img.astype(np.float32) - tlo) ** 2).sum(2))
    zalew = (d > 45).astype(np.uint8)
    znacznik = np.zeros((h + 2, w + 2), np.uint8)
    for x in (0, w - 1):
        if zalew[0, x] == 0:
            cv2.floodFill(zalew, znacznik, (x, 0), 2)
    ksztalt = np.vstack([(zalew != 2), np.repeat((zalew != 2)[-1:], 8, 0)]).astype(np.uint8)
    wn = cv2.erode(ksztalt, np.ones((16, 16), np.uint8))[:h].astype(bool)
    # napis = ciemnobrązowe litery (obrys zakładki jest jaśniejszy), z marginesem na wygładzenie krawędzi;
    # wnętrze (bez obrączki 5 px wzorca przy obrysie) dostaje wygładzony profil wierszy z czystych pikseli
    ciemny = cv2.cvtColor(img, cv2.COLOR_BGR2HSV)[..., 2] < 130
    tekst = cv2.dilate((ciemny & wn).astype(np.uint8), np.ones((4 * K, 4 * K), np.uint8)).astype(bool) & wn
    f = img.astype(np.float32)
    pasy_k = [((a - x0) * K, (b - x0) * K) for a, b in pasy]
    prof = profil_wierszy(f, wn & ~tekst, pasy_k + [(pasy_k[0][1], pasy_k[-1][0])])
    prof = cv2.GaussianBlur(prof[:, None, :], (1, 0), sigmaX=0.1, sigmaY=2 * K)[:, 0, :]
    wnetrze = cv2.erode(ksztalt, np.ones((10 * K + 1, 10 * K + 1), np.uint8))[:h].astype(np.float32)
    m = (cv2.GaussianBlur(wnetrze, (0, 0), 1.5 * K) * ksztalt[:h])[..., None]
    out = (f * (1 - m) + prof[:, None, :] * m).astype(np.uint8)
    ksztalt = cv2.erode(ksztalt, np.ones((3, 3), np.uint8)).astype(np.float32)
    alfa = (np.clip(cv2.GaussianBlur(ksztalt, (0, 0), 1.6), 0, 1)[:h] * 255).astype(np.uint8)
    return do_kanwy(rgba(out, alfa))


def linia_r07(ai4):
    """Linia pod zakładkami R07 (odcinek za zakładką „Zwierzęta”): jedna kolumna powielona w poziomie."""
    img = wytnij(ai4, 696, 438, 720, 452)
    tlo = np.median(np.concatenate([img[:2 * K].reshape(-1, 3), img[-2 * K:].reshape(-1, 3)]), 0)
    d = np.sqrt(((img.astype(np.float32) - tlo) ** 2).sum(2))
    alfa = (np.clip((d - 15) / 60, 0, 1) * 255).astype(np.uint8)
    wynik = do_kanwy(rgba(img, alfa))
    kol = wynik[:, wynik.shape[1] // 2:wynik.shape[1] // 2 + 1]
    wynik = np.repeat(kol, 8, 1)
    ys = np.nonzero(wynik[:, 0, 3] > 8)[0]
    return wynik[ys.min():ys.max() + 1]


DOK = {
    'ikona_sklep': (44, 1280, 133, 1359),
    'ikona_plecak': (193, 1277, 282, 1361),
    'ikona_urzadz': (346, 1278, 426, 1360),
    'ikona_sasiedzi': (486, 1270, 588, 1363),
    'ikona_album': (644, 1281, 728, 1360),
}


# Ikony z zamkniętym ciemnym obrysem (1x, układ panelu): narzędzia z R04 panel 3 i domek „Mój Ogród” z R07 panel 2.
NARZEDZIA = {
    'ikona_konewka': (88.5, 1112.5, 204.2, 1191.5),
    'ikona_lopatka': (259.0, 1100.0, 352.8, 1202.0),
    'ikona_nasiona': (420.5, 1103.2, 503.5, 1199.8),
    'ikona_worek': (579.8, 1100.5, 660.8, 1201.5),
}
DOMEK = (144.0, 205.2, 220.2, 276.0)
# Prześwity w obrysie (punkt 1x w tle prześwitu): uchwyt konewki, otwór rączki łopatki. Jasna etykieta
# torebki nasion ma kolor tła, ale prześwitem nie jest — dlatego punkty są jawne.
DZIURY = {'ikona_konewka': [(188.0, 1135.5)], 'ikona_lopatka': [(331.2, 1121.6)]}


def ikona_z_obrysem(ai, x0, y0, x1, y1, margines=3, dziury=()):
    """Ikona wzorca na jasnym kafelku/dymku: kształt = wnętrze zamkniętego ciemnego obrysu (zalanie od
    rogów nie wchodzi do środka), więc tło i ramka kafelka odpadają. Brzeg: wygładzenie obrysu wg
    ciemności piksela względem tła i odmieszanie tła z półprzezroczystych pikseli."""
    img = wytnij(ai, x0 - margines, y0 - margines, x1 + margines, y1 + margines)
    h, w = img.shape[:2]
    v = cv2.cvtColor(img, cv2.COLOR_BGR2HSV)[..., 2].astype(np.float32)
    ciemny = cv2.morphologyEx((v < 110).astype(np.uint8), cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8))
    zalew = ciemny.copy()
    znacznik = np.zeros((h + 2, w + 2), np.uint8)
    for y, x in ((0, 0), (0, w - 1), (h - 1, 0), (h - 1, w - 1)):
        if zalew[y, x] == 0:
            cv2.floodFill(zalew, znacznik, (x, y), 2)
    wnetrze = zalew != 2
    poza = cv2.erode((~wnetrze).astype(np.uint8), np.ones((9, 9), np.uint8)).astype(bool)
    tlo = np.median(img[poza], 0)
    if dziury:
        d = np.sqrt(((img.astype(np.float32) - tlo) ** 2).sum(2))
        kandydat = (wnetrze & (d < 14) & (ciemny == 0)).astype(np.uint8)
        for px, py in dziury:
            sx, sy = int((px - x0 + margines) * K), int((py - y0 + margines) * K)
            cv2.floodFill(kandydat, np.zeros((h + 2, w + 2), np.uint8), (sx, sy), 2)
        wnetrze &= kandydat != 2
    v_tlo = float(np.median(v[poza]))
    pas = cv2.dilate(wnetrze.astype(np.uint8), np.ones((7, 7), np.uint8)).astype(bool) & ~wnetrze
    miekka = np.clip((v_tlo - v) / max(1.0, v_tlo - 95.0), 0, 1)
    alfa = (np.where(wnetrze, 1.0, np.where(pas, miekka, 0.0)) * 255).astype(np.uint8)
    return kadr_alfy(do_kanwy(rgba(odmieszaj(img, alfa, tlo), alfa)))


def ikona_doku(ai, x0, y0, x1, y1):
    img = wytnij(ai, x0, y0, x1, y1)
    tlo = np.median(np.concatenate([img[:2 * K].reshape(-1, 3), img[:, :2 * K].reshape(-1, 3), img[:, -2 * K:].reshape(-1, 3)]), 0)
    alfa = alfa_od_tla(img, tlo, (22, 55))
    return kadr_alfy(do_kanwy(rgba(odmieszaj(img, alfa, tlo), alfa)))

# Paczki nasion gry (oryginały T06 i Inbox) mają wpieczony kafel z ramką; R04 pokazuje torebkę bez
# ramki na karcie. Wycinamy samą torebkę: wnętrze jej zamkniętego ciemnego obrysu (zalanie kremowego tła od
# rogów wnętrza kafla), miękki brzeg wg ciemności obrysu. Rysunek torebki bez zmian.
PACZKI = {
    'daisy': 'Assets/ImportedEmber/seed-packet-daisy.png',
    'lavender': 'Assets/ImportedEmber/seed-packet-lavender.png',
    'pansy': 'Assets/ImportedEmber/seed-packet-pansy.png',
    'rose': 'Assets/ImportedEmber/seed-packet-rose.png',
    'sunflower': 'Assets/ImportedEmber/seed-packet-sunflower.png',
    'tulip': 'Assets/ImportedEmber/seed-packet-tulip.png',
    # Rzodkiewka: oryginał z Inbox w stylu pozostałych (pilot AI miał dziurę w etykiecie i inny rysunek; audyt 19.10).
    'radish': 'Assets/ImportedEmber/Inbox/Icons/seed-radish_2x-7349b5498bee.png',
}


def paczka_bez_ramki(sciezka, wnetrze_kafla=0.14):
    src = cv2.imread(str(ROOT / sciezka), cv2.IMREAD_UNCHANGED)
    if src is None:
        raise SystemExit('brak paczki ' + sciezka)
    h, w = src.shape[:2]
    m = int(round(min(h, w) * wnetrze_kafla))
    if src.shape[2] == 4 and src[m, m, 3] == 0 and src[h - m - 1, w - m - 1, 3] == 0:
        # Wnętrze kafla już przezroczyste (pilot rzodkiewki): torebka = nieprzezroczysta część ze środkiem kafla
        # (rama to osobny pierścień).
        wyc = src.copy()
        _, etyk = cv2.connectedComponents((wyc[..., 3] > 8).astype(np.uint8))
        wyc[etyk != etyk[h // 2, w // 2], 3] = 0
        wynik = kadr_alfy(wyc)
        k = 144 / max(wynik.shape[:2])
        return cv2.resize(wynik, None, fx=k, fy=k, interpolation=cv2.INTER_AREA) if k < 1 else wynik
    if src.shape[2] == 4:
        a = src[..., 3:4].astype(np.float32) / 255
        src = (src[..., :3] * a + 255 * (1 - a)).astype(np.uint8)
    h, w = src.shape[:2]
    m = int(round(min(h, w) * wnetrze_kafla))
    img = src[m:h - m, m:w - m].copy()
    h, w = img.shape[:2]
    v = cv2.cvtColor(img, cv2.COLOR_BGR2HSV)[..., 2].astype(np.float32)
    ciemny = cv2.morphologyEx((v < 120).astype(np.uint8), cv2.MORPH_CLOSE, np.ones((3, 3), np.uint8))
    zalew = ciemny.copy()
    znacznik = np.zeros((h + 2, w + 2), np.uint8)
    for y, x in ((0, 0), (0, w - 1), (h - 1, 0), (h - 1, w - 1)):
        if zalew[y, x] == 0:
            cv2.floodFill(zalew, znacznik, (x, y), 2)
    wnetrze = zalew != 2
    # tylko największa spójna część (bez okruchów obrysu kafla przy rogach)
    n, etyk, st, _ = cv2.connectedComponentsWithStats(wnetrze.astype(np.uint8))
    if n > 1:
        wnetrze = etyk == 1 + int(np.argmax(st[1:, cv2.CC_STAT_AREA]))
    poza = cv2.erode((~wnetrze).astype(np.uint8), np.ones((5, 5), np.uint8)).astype(bool)
    tlo = np.median(img[poza], 0)
    v_tlo = float(np.median(v[poza]))
    pas = cv2.dilate(wnetrze.astype(np.uint8), np.ones((5, 5), np.uint8)).astype(bool) & ~wnetrze
    miekka = np.clip((v_tlo - v) / max(1.0, v_tlo - 95.0), 0, 1)
    alfa = (np.where(wnetrze, 1.0, np.where(pas, miekka, 0.0)) * 255).astype(np.uint8)
    wynik = kadr_alfy(rgba(odmieszaj(img, alfa, tlo), alfa))
    # Na kartach torebka ma ~110–140 px kanwy; 144 px wystarcza i atlas zostaje 2048x1024.
    k = 144 / max(wynik.shape[:2])
    return cv2.resize(wynik, None, fx=k, fy=k, interpolation=cv2.INTER_AREA) if k < 1 else wynik


def kolo_zebate(bok=128, k=4):
    """Ikona ustawień. Wzorce R01/R04/R07 nie mają koła zębatego (w miejscu zegara R04 stoi teraz przycisk
    Dźwięk/Wibracje), więc rysujemy je w stylu ikon wzorca: kontur #5c3d2e, ciepłe drewno z jaśniejszą górą,
    kremowy środek; rysunek w 4x i zmniejszenie (gładki brzeg), bez cienia."""
    n = bok * k
    c = n / 2
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    r, kat = np.hypot(xx - c, yy - c), np.arctan2(yy - c, xx - c)
    zeby = 8
    faza = (kat * zeby / (2 * np.pi)) % 1.0
    zab = np.clip(1.0 - np.abs(faza - 0.5) * 2.6, 0, 1) > 0.18           # zęby z lekko ściętymi bokami
    R_wew, R_zew, R_dziura = 0.33 * n, 0.43 * n, 0.15 * n
    ksztalt = ((r <= R_wew) | ((r <= R_zew) & zab)) & (r > R_dziura)
    kontur = 0.035 * n
    d = cv2.distanceTransform(ksztalt.astype(np.uint8), cv2.DIST_L2, 5)
    obrys = np.array([46, 61, 92], np.float32)
    jasne, ciemne = np.array([132, 196, 236], np.float32), np.array([82, 138, 190], np.float32)
    t = np.clip((yy - (c - R_zew)) / (2 * R_zew), 0, 1)[..., None]             # jaśniej u góry
    kolor = jasne * (1 - t) + ciemne * t
    pierscien = (r > R_dziura) & (r < R_dziura + 0.05 * n)
    kolor[pierscien] = kolor[pierscien] * 0.85 + np.array([200, 225, 245], np.float32) * 0.15
    img = np.where((d <= kontur)[..., None], obrys, kolor)
    alfa = ksztalt.astype(np.float32)
    img = cv2.resize(img, (bok, bok), interpolation=cv2.INTER_AREA)
    alfa = cv2.resize(alfa, (bok, bok), interpolation=cv2.INTER_AREA)
    return kadr_alfy(rgba(np.clip(img, 0, 255).astype(np.uint8), (alfa * 255).astype(np.uint8)))


KRONIKA = 'UI/ui-notepad_2x-98e6fc1bea20.png'   # Inbox (T06): notatnik Kroniki, bez zmian rysunku
ATLAS = OUT / 'ui_atlas.png'


# ------------------------------------------------------------------ banery i okna (decyzja właściciela 19.10)
# Wybrany zestaw z Docs/Handoff/REKOMENDACJE_2026-10-19.md: A1 (karta zadania z medalem Kroniki), B1 (karta rabatki
# z pierścieniem wzrostu i paskiem wilgotności), C (wstęga w kolorze sprawy nad oknem), D1/D2 (komunikat ogrodu
# z kreską czasu, dymek Pani Haliny z portretem). Rozety, wstęga i dymek to oryginały z Inbox (T06); pierścień,
# paski, kółko i pigułka są rysowane tutaj w stylu ikon wzorca (kontur #5c3d2e, bez cieni), białe w środku,
# bo kolor sprawy nadaje im w grze Image.color (jeden sprite na wszystkie kolory, jeden atlas).

KONTUR = np.array([46, 61, 92], np.float32)          # BGR #5c3d2e
KREM_TOR = np.array([200, 228, 243], np.float32)     # BGR #f3e4c8 — wnętrze toru paska i pierścienia
ROZETY = {'rozeta_zielona': 'ui-rosette-green', 'rozeta_niebieska': 'ui-rosette-blue',
          'rozeta_zlota': 'ui-rosette-gold', 'rozeta_fioletowa': 'ui-rosette-purple'}
PORTRET_HALINY = ('Assets/ImportedEmber/HalinaR01.jpg', (82, 325, 294, 541), (108, 108, 80))  # kadr R01, środek i promień koła


def inbox_ui(prefiks):
    return cv2.imread(str(sorted((INBOX / 'UI').glob(prefiks + '*.png'))[0]), cv2.IMREAD_UNCHANGED)


def wstega():
    """Wstęga Kroniki z liśćmi (Inbox, jak R01) jako dwa sprite'y tej samej wielkości: cała wstęga z końcami
    w jasnej, neutralnej bieli (cieniowanie zostaje) i same końce na biało — kolor sprawy nadaje im Image.color,
    więc jedna para sprite'ów obsługuje wszystkie okna."""
    img = inbox_ui('ui-kronika-banner')
    hsv = cv2.cvtColor(img[..., :3], cv2.COLOR_BGR2HSV)
    fiolet = (hsv[..., 0] > 115) & (hsv[..., 0] < 165) & (hsv[..., 1] > 25) & (img[..., 3] > 0)
    v = hsv[..., 2].astype(np.float32)
    cien = np.clip(v / np.median(v[fiolet]), 0.55, 1.12)[..., None]
    baza = img.copy()
    neutralny = np.clip(np.array([236, 243, 248], np.float32) * cien, 0, 255).astype(np.uint8)
    baza[..., :3] = np.where(fiolet[..., None], neutralny, img[..., :3])
    maska = cv2.GaussianBlur(fiolet.astype(np.float32), (0, 0), 0.7) * fiolet.astype(np.float32)
    konce = np.zeros_like(img)
    konce[..., :3] = np.clip(255 * np.minimum(cien, 1.0), 0, 255).astype(np.uint8)
    konce[..., 3] = (np.clip(maska, 0, 1) * (img[..., 3].astype(np.float32) / 255) * 255).astype(np.uint8)
    return baza, konce


def dymek_postaci():
    """Dymek rozmowy (Inbox) rozjaśniony o 30% ku kremowi papieru — czytelny tekst Haliny, ciepły jak stragan.
    Obramowanie 9-slice: lewy koniec z ogonkiem, prawy i pionowe rogi."""
    img = inbox_ui('ui-speech').copy()
    krem = np.array([228, 246, 254], np.float32)
    a = img[..., 3] > 0
    hsv = cv2.cvtColor(img[..., :3], cv2.COLOR_BGR2HSV)
    wnetrze = a & (hsv[..., 2] > 180)
    f = img[..., :3].astype(np.float32)
    f[wnetrze] = f[wnetrze] * 0.7 + krem * 0.3
    img[..., :3] = np.clip(f, 0, 255).astype(np.uint8)
    return img, (64, 40, 44, 40)


def rysuj(n, k, fn):
    """Rysowanie w 4x (fn(yy, xx, n) -> (kolor BGR float, alfa 0..1)) i zmniejszenie z gładkim brzegiem."""
    yy, xx = np.mgrid[0:n * k, 0:n * k].astype(np.float32) if isinstance(n, int) else np.mgrid[0:n[1] * k, 0:n[0] * k].astype(np.float32)
    kolor, alfa = fn(yy, xx)
    w, h = (n, n) if isinstance(n, int) else n
    kolor = cv2.resize(kolor * alfa[..., None], (w, h), interpolation=cv2.INTER_AREA)
    alfa = cv2.resize(alfa, (w, h), interpolation=cv2.INTER_AREA)
    kolor = kolor / np.maximum(alfa[..., None], 1e-4)
    return rgba(np.clip(kolor, 0, 255).astype(np.uint8), (np.clip(alfa, 0, 1) * 255).astype(np.uint8))


def kolo(bok=72, obrys=4, k=4):
    """Białe kółko z konturem wzorca — tło ikony komunikatu (D1) w kolorze sprawy."""
    def fn(yy, xx):
        c = bok * k / 2
        r = np.hypot(xx - c + 0.5, yy - c + 0.5)
        R = c - k
        kolor = np.where((r > R - obrys * k)[..., None], KONTUR, np.full(3, 255, np.float32))
        return kolor, (r <= R).astype(np.float32)
    return rysuj(bok, k, fn)


def pierscien(bok=132, grubosc=16, obrys=3, k=4, tor=True):
    """Pierścień wzrostu (B1): tor = kremowy pas z konturem po obu brzegach; wypełnienie = sam biały pas
    (Image.Type.Filled, radialny), nakładany na tor w kolorze sprawy."""
    def fn(yy, xx):
        c = bok * k / 2
        r = np.hypot(xx - c + 0.5, yy - c + 0.5)
        R, Rw = c - k, c - k - grubosc * k
        if tor:
            pas = (r <= R) & (r >= Rw)
            kontur = (r > R - obrys * k) | (r < Rw + obrys * k)
            kolor = np.where(kontur[..., None], KONTUR, KREM_TOR)
            return kolor, pas.astype(np.float32)
        pas = (r <= R - obrys * k) & (r >= Rw + obrys * k)
        jasny = np.clip(1.0 - (yy / (bok * k)) * 0.12, 0.88, 1.0)[..., None] * 255
        return np.repeat(jasny, 3, 2).astype(np.float32), pas.astype(np.float32)
    return rysuj(bok, k, fn)


def pigulka(w, h, obrys=3, k=4, wypelnienie=None, polysk=True):
    """Pigułka (9-slice, promień = h/2): wypełnienie (BGR; None = biel do barwienia) z konturem wzorca;
    obrys=0 — sama pigułka bez konturu (wypełnienie paska nad torem). Lekki połysk u góry jak przyciski R07."""
    def fn(yy, xx):
        H, W, r = h * k, w * k, h * k / 2
        cx = np.clip(xx + 0.5, r, W - r)
        d = np.hypot(xx + 0.5 - cx, yy + 0.5 - r)
        R = r - 0.5 * k
        baza = np.full(3, 255, np.float32) if wypelnienie is None else np.asarray(wypelnienie, np.float32)
        kolor = np.broadcast_to(baza, yy.shape + (3,)).copy()
        if polysk:
            gora = (yy < H * 0.42) & (d < R - (obrys + 2) * k)
            kolor[gora] = kolor[gora] * 0.75 + 255 * 0.25
        if obrys:
            kolor[d > R - obrys * k] = KONTUR
        return kolor, (d <= R).astype(np.float32)
    img = rysuj((w, h), k, fn)
    return img, (h // 2 + 2, h // 2, h // 2 + 2, h // 2)


def strzalka(w=44, h=30, obrys=3, k=4, zaokraglenie=5):
    """Strzałka wskazówki samouczka (czubek w dół): zaokrąglony trójkąt, biały do barwienia, z konturem wzorca
    po bokach i na czubku. Góra otwarta (bez konturu, wypełnienie do krawędzi): wchodzi na etykietę jak ogonek
    dymka i przykrywa jej dolny kontur, więc etykieta i strzałka czytają się jak jeden kształt."""
    W, H = w * k, h * k
    ksztalt = np.zeros((H, W), np.uint8)
    m = (obrys + 1) * k
    cv2.fillPoly(ksztalt, [np.array([(m, 0), (W - m, 0), (W // 2, H - m)], np.int32)], 1)
    kolo_k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * zaokraglenie * k + 1,) * 2)
    ksztalt = cv2.dilate(cv2.erode(ksztalt, kolo_k), kolo_k)
    wnetrze = cv2.erode(ksztalt, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * obrys * k + 1,) * 2))
    kolor = np.where(wnetrze[..., None] > 0, np.full(3, 255, np.float32), KONTUR).astype(np.float32)
    alfa = ksztalt.astype(np.float32)
    kolor = cv2.resize(kolor * alfa[..., None], (w, h), interpolation=cv2.INTER_AREA)
    alfa = cv2.resize(alfa, (w, h), interpolation=cv2.INTER_AREA)
    kolor = kolor / np.maximum(alfa[..., None], 1e-4)
    return rgba(np.clip(kolor, 0, 255).astype(np.uint8), (np.clip(alfa, 0, 1) * 255).astype(np.uint8))


# Znaki tabliczek mapy (audyt 19.10, poz. 7): złota kropka nad tabliczką dostępnego miejsca i znak „Odblokowane”
# na pustej tabliczce kupionego. Dotąd rysował je MapaRoot w teksturze 48 px, pikselowej po przybliżeniu mapy.
# Ten sam rysunek (wymiary w pikselach tamtej tekstury, y w dół), tu w 3x z gładkim brzegiem i bez cienia; MapaRoot
# liczy PPU z szerokości wycinka, więc w świecie zostaje 0,4 j. (kropka) i 0,3 j. (znak).
KREM_ZNAKU = np.array([222, 242, 250], np.float32)    # BGR #faf2de — wnętrze znaku
ZIELEN_ZNAKU = np.array([51, 158, 92], np.float32)    # BGR #5c9e33 — ptaszek
ZLOTO = np.array([89, 219, 255], np.float32)          # BGR #ffdb59 — brzeg kropki
ZLOTO_JASNE = np.array([178, 247, 255], np.float32)   # BGR #fff7b2 — środek kropki


def od_odcinka(x, y, a, b):
    """Odległość punktów (x, y) od odcinka a–b."""
    abx, aby = b[0] - a[0], b[1] - a[1]
    t = np.clip(((x - a[0]) * abx + (y - a[1]) * aby) / (abx * abx + aby * aby), 0, 1)
    return np.hypot(x - a[0] - abx * t, y - a[1] - aby * t)


def znak_odblokowane(bok=144, k=4):
    """Zielony ptaszek w kremowym kółku z konturem wzorca: brzeg koła 22,5 z 24, kontur od 19,5, ptaszek
    (13,5; 23,5)–(21,5; 32,5)–(36,5; 14,5) o połowie grubości 3,7 (jednostki dawnej tekstury 48 px)."""
    def fn(yy, xx):
        s = bok * k / 48
        x, y = (xx + 0.5) / s, (yy + 0.5) / s
        d = np.hypot(x - 24, y - 24)
        kolor = np.where((d > 19.5)[..., None], KONTUR, KREM_ZNAKU)
        ptaszek = np.minimum(od_odcinka(x, y, (13.5, 23.5), (21.5, 32.5)), od_odcinka(x, y, (21.5, 32.5), (36.5, 14.5)))
        kolor = np.where((ptaszek <= 3.7)[..., None], ZIELEN_ZNAKU, kolor)
        return kolor, (d <= 22.5).astype(np.float32)
    return rysuj(bok, k, fn)


def kropka(bok=144, k=4):
    """Złota kropka z konturem wzorca (od 19 do brzegu 22,5 z 24) i jaśniejszym środkiem (gradient do promienia 23)."""
    def fn(yy, xx):
        s = bok * k / 48
        d = np.hypot((xx + 0.5) / s - 24, (yy + 0.5) / s - 24)
        t = np.clip(1 - d / 23, 0, 1)[..., None]
        kolor = np.where((d > 19)[..., None], KONTUR, ZLOTO * (1 - t) + ZLOTO_JASNE * t)
        return kolor, (d <= 22.5).astype(np.float32)
    return rysuj(bok, k, fn)


def portret(sciezka, kadr, srodek_r, bok=120, obrys=4):
    """Okrągły portret postaci (D2) z ilustracji R01: koło wycięte z kadru, kontur wzorca, bez ramki zdjęcia."""
    src = cv2.imread(str(ROOT / sciezka), cv2.IMREAD_COLOR)
    x0, y0, x1, y1 = kadr
    img = src[y0:y1, x0:x1]
    cx, cy, r = srodek_r
    k = 4
    duzy = cv2.resize(img[cy - r:cy + r, cx - r:cx + r], (bok * k, bok * k), interpolation=cv2.INTER_CUBIC).astype(np.float32)
    yy, xx = np.mgrid[0:bok * k, 0:bok * k].astype(np.float32)
    d = np.hypot(xx - bok * k / 2 + 0.5, yy - bok * k / 2 + 0.5)
    R = bok * k / 2 - k
    duzy[d > R - obrys * k] = KONTUR
    alfa = (d <= R).astype(np.float32)
    kolor = cv2.resize(duzy * alfa[..., None], (bok, bok), interpolation=cv2.INTER_AREA)
    a = cv2.resize(alfa, (bok, bok), interpolation=cv2.INTER_AREA)
    kolor = kolor / np.maximum(a[..., None], 1e-4)
    return rgba(np.clip(kolor, 0, 255).astype(np.uint8), (a * 255).astype(np.uint8))


def ikona_inbox(sciezka, wys):
    img = cv2.imread(str(ROOT / sciezka), cv2.IMREAD_UNCHANGED)
    k = wys / img.shape[0]
    return kadr_alfy(cv2.resize(img, None, fx=k, fy=k, interpolation=cv2.INTER_AREA)) if k < 1 else kadr_alfy(img)


# Ciepła paleta (właściciel 19.10: „leciutko poprawić kolory na przyjemniejsze, cieplejsze, jak pan ze straganu”).
# Kolory zmierzone na straganie R04 (Pan Jan): krem markizy #fee9cd, koral #fd927a, drewno #dfae7c, szałwia #729f73.
# Elementy z wzorców dostają lekką korektę w stronę tej palety; rysunek, kontury i alfa bez zmian.
OCIEPLENIE = {
    # nazwa: (docelowy odcień OpenCV 0–180 albo None, mnożnik nasycenia, mnożnik jasności, ciepło kremu 0..1)
    'przycisk_zielony': (41, 0.92, 1.03, 0), 'przycisk_zielony_wcisniety': (41, 0.92, 1.03, 0),
    'przycisk_niebieski': (101, 0.78, 1.05, 0), 'przycisk_niebieski_wcisniety': (101, 0.78, 1.05, 0),
    'przycisk_zloty': (None, 0.92, 1.04, 0), 'przycisk_zloty_wcisniety': (None, 0.92, 1.04, 0),
    'zamknij': (None, 0.88, 1.03, 0),
    'arkusz': (None, 1.0, 1.0, 0.7), 'kafel': (None, 1.0, 1.0, 0.5), 'kafel_wybrany': (None, 1.0, 1.0, 0.5),
    'karta': (None, 1.0, 1.0, 0.5), 'karta_wybrana': (None, 1.0, 1.0, 0.5),
    'kapsula_gwiazda': (None, 1.0, 1.0, 0.4), 'kapsula_moneta': (None, 1.0, 1.0, 0.4),
    'kapsula_kropla': (None, 1.0, 1.0, 0.4), 'kapsula_okragla': (None, 1.0, 1.0, 0.4),
    'zakladka': (None, 1.0, 1.0, 0.5), 'zakladka_aktywna': (None, 1.0, 1.0, 0.5),
}


def ociepl(img, odcien, nasycenie, jasnosc, krem):
    """Lekka korekta koloru: nasycone piksele (przyciski) -> docelowy odcień, nasycenie, jasność; jasne kremowe
    (arkusze, kafle, wnętrza kapsuł) -> o krok bliżej kremu markizy straganu (cieplej, bez zmiany jasności)."""
    out = img.copy()
    hsv = cv2.cvtColor(img[..., :3], cv2.COLOR_BGR2HSV).astype(np.float32)
    a = img[..., 3] > 0
    kolorowe = a & (hsv[..., 1] > 60) & (hsv[..., 2] > 70)
    if odcien is not None and kolorowe.any():
        zr = np.median(hsv[..., 0][kolorowe & (img[..., 3] > 200)])
        hsv[..., 0] = np.where(kolorowe, (hsv[..., 0] + odcien - zr) % 180, hsv[..., 0])
    hsv[..., 1] = np.where(kolorowe, np.clip(hsv[..., 1] * nasycenie, 0, 255), hsv[..., 1])
    hsv[..., 2] = np.where(kolorowe, np.clip(hsv[..., 2] * jasnosc, 0, 255), hsv[..., 2])
    bgr = cv2.cvtColor(hsv.astype(np.uint8), cv2.COLOR_HSV2BGR).astype(np.float32)
    if krem:
        jasne = a & (hsv[..., 2] > 200) & (hsv[..., 1] < 70)
        # krem markizy #fee9cd względem kremu arkusza #fef6e4: mniej niebieskiego, odrobinę mniej zielonego
        cel = bgr * np.array([0.955, 0.985, 1.0], np.float32)
        bgr = np.where(jasne[..., None], bgr * (1 - krem) + cel * krem, bgr)
    out[..., :3] = np.clip(bgr, 0, 255).astype(np.uint8)
    return out
ODSTEP = 4                                       # px między elementami atlasu (krawędzie powielone)


def atlas(elementy):
    """Pakowanie „linią horyzontu” (najniższe możliwe miejsce, od najwyższych elementów), szerokość 2048;
    odstęp wypełniony powielonymi krawędziami (filtrowanie bez szwów i bez jasnych obwódek).
    Zwraca (obraz, {nazwa: (x, y_unity, w, h)})."""
    szer = 2048
    horyzont = [(0, 0, szer)]                                   # (x, y, w) odcinki górnej krawędzi
    miejsca = {}
    for n in sorted(elementy, key=lambda n: (-elementy[n].shape[0], -elementy[n].shape[1], n)):
        h, w = elementy[n].shape[0] + 2 * ODSTEP, elementy[n].shape[1] + 2 * ODSTEP
        najlepsze = None
        for i, (x, _, _) in enumerate(horyzont):
            if x + w > szer:
                break
            y, j, koniec = 0, i, x + w
            while j < len(horyzont) and horyzont[j][0] < koniec:
                y = max(y, horyzont[j][1])
                j += 1
            if najlepsze is None or (y + h, x) < (najlepsze[1] + h, najlepsze[0]):
                najlepsze = (x, y)
        x, y = najlepsze
        miejsca[n] = (x + ODSTEP, y + ODSTEP, w - 2 * ODSTEP, h - 2 * ODSTEP)
        nowy = []
        for (sx, sy, sw) in horyzont:                           # przytnij odcinki pod nowym elementem
            if sx + sw <= x or sx >= x + w:
                nowy.append((sx, sy, sw))
                continue
            if sx < x:
                nowy.append((sx, sy, x - sx))
            if sx + sw > x + w:
                nowy.append((x + w, sy, sx + sw - x - w))
        nowy.append((x, y + h, w))
        horyzont = sorted(nowy)
    wys = 1 << (max(y + h + ODSTEP for x, y, w, h in miejsca.values()) - 1).bit_length()
    if wys > 2048:
        raise SystemExit('Zestaw UI nie mieści się w atlasie 2048x2048')
    out = np.zeros((wys, szer, 4), np.uint8)
    for n, (ex, ey, w, h) in miejsca.items():
        out[ey - ODSTEP:ey + h + ODSTEP, ex - ODSTEP:ex + w + ODSTEP] = cv2.copyMakeBorder(
            elementy[n], ODSTEP, ODSTEP, ODSTEP, ODSTEP, cv2.BORDER_REPLICATE)
    return out, {n: (ex, wys - ey - h, w, h) for n, (ex, ey, w, h) in miejsca.items()}


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--podglad', type=Path)
    args = ap.parse_args()
    ai = zrodlo_ai()
    ai1 = zrodlo_ai(R07, PANELE[1], R07_AI[1])
    ai4 = zrodlo_ai(R07, PANELE[4], R07_AI[4])
    el, info = {}, {}

    def dodaj(nazwa, img, obramowanie, opis):
        if img.shape[2] == 3:
            img = rgba(img)
        el[nazwa] = img
        info[nazwa] = {'rozmiar': [int(img.shape[1]), int(img.shape[0])], 'obramowanie': [int(v) for v in obramowanie],
                       'opis': opis, 'sha256': hashlib.sha256(img.tobytes()).hexdigest()}

    # R04: stragan, karta, kafel, arkusz, X, kapsuły paska, ikony doku (obramowania: l, d, p, g)
    dodaj('stragan', stragan(ai), (0, 0, 0, 0), 'R04 panel 4: stragan z Panem Janem, bez X')
    k, pasek = karta(ai)
    dodaj('karta', k, (52, pasek + 10, 52, 52), 'R04: karta oferty, pusty środek i pasek ceny')
    dodaj('karta_wybrana', karta_wybrana(k), (52, pasek + 10, 52, 52), 'karta ze złotą obwódką')
    kf = kafel(k, pasek)
    dodaj('kafel', kf, (56, 56, 56, 56), 'R04: kafel (karta bez paska ceny) — małe przyciski, etykiety, odznaki')
    dodaj('kafel_wybrany', karta_wybrana(kf), (56, 56, 56, 56), 'kafel ze złotą obwódką (wybrany)')
    a, b = arkusz(ai)
    dodaj('arkusz', a, (b, b, b, b), 'R04: arkusz 9-slice')
    dodaj('zamknij', zamknij(ai), (0, 0, 0, 0), 'R04: koralowe X')
    for nazwa, (x0, x1, ix, cyfry) in KAPSULY.items():
        img, (lewa, prawa) = kapsula(ai, x0, x1, ix, cyfry)
        dodaj(nazwa, img, (lewa, 0, prawa, 0), 'R04: kapsuła paska z ikoną, bez liczby i cienia')
    dodaj('kapsula_okragla', kapsula_okragla(ai), (0, 0, 0, 0), 'R04: okrągła kapsuła bez zegara i cienia')
    for nazwa, box in DOK.items():
        dodaj(nazwa, ikona_doku(ai, *box), (0, 0, 0, 0), 'R04: ikona doku')
    dodaj('ikona_kronika', cv2.imread(str(INBOX / KRONIKA), cv2.IMREAD_UNCHANGED), (0, 0, 0, 0),
          'Inbox (T06) ' + Path(KRONIKA).name)
    # R04 panel 3: narzędzia (Podlej, Zbierz, Posadź); R07 panel 2: domek „Mój Ogród” (dok: Ogród)
    ai3 = zrodlo_ai(R04, PANELE[3], R04_P3_AI)
    for nazwa, box in NARZEDZIA.items():
        dodaj(nazwa, ikona_z_obrysem(ai3, *box, dziury=DZIURY.get(nazwa, ())), (0, 0, 0, 0), 'R04 panel 3: narzędzie z paska')
    dodaj('ikona_ogrod', ikona_z_obrysem(zrodlo_ai(R07, PANELE[2], R07_AI[2]), *DOMEK), (0, 0, 0, 0),
          'R07 panel 2: domek „Mój Ogród”')
    for gatunek, sciezka in PACZKI.items():
        sciezka, wnetrze = sciezka if isinstance(sciezka, tuple) else (sciezka, 0.14)
        dodaj('paczka_' + gatunek, paczka_bez_ramki(sciezka, wnetrze), (0, 0, 0, 0), 'paczka nasion bez kafla i ramki: ' + sciezka)
    dodaj('ikona_ustawienia', kolo_zebate(), (0, 0, 0, 0), 'ikona ustawień narysowana w stylu ikon wzorca (brak we wzorcach)')
    # R07: przyciski (zielony wzorca, niebieski i złoty w odcieniu obręczy kropli i monety R04)
    zielony, koniec = przycisk_r07(ai1)
    obr = (koniec, 0, koniec, 0)
    warianty = {'zielony': zielony,
                'niebieski': przemaluj(zielony, odcien_obreczy(el['kapsula_kropla'])),
                'zloty': przemaluj(zielony, odcien_obreczy(el['kapsula_moneta']), 1.3, 1.12)}
    for kolor, img in warianty.items():
        dodaj('przycisk_' + kolor, img, obr, f'R07 panel 1: przycisk „Odbierz wszystko” bez napisu ({kolor})')
        dodaj('przycisk_' + kolor + '_wcisniety', wcisniety(img), obr, 'stan wciśnięty')
    dodaj('przycisk_nieaktywny', przemaluj(zielony, 20, 0.18, 1.06), obr, 'stan nieaktywny (wyblakły)')
    # R07: zakładki i linia pod nimi (panel 4); aktywna otwarta od dołu, z odcinkami linii po bokach
    aktywna = zakladka_r07(ai4, 86, 358, 378, 447.5, [(96, 106), (356, 366)])
    dodaj('zakladka_aktywna', skroc(aktywna, 48, 48), (40, 16, 40, 30), 'R07: zakładka aktywna („Rośliny”) bez napisu')
    nieaktywna = zakladka_r07(ai4, 392, 358, 688, 443.5, [(400, 410), (668, 678)])
    dodaj('zakladka', skroc(nieaktywna, 40, 40), (32, 4, 32, 30), 'R07: zakładka („Zwierzęta”) bez napisu')
    dodaj('linia', linia_r07(ai4), (0, 0, 0, 0), 'R07: linia pod zakładkami')

    # Banery i okna (19.10): A1, B1, C, D1/D2 — oryginały Inbox i proste kształty do barwienia kolorem sprawy.
    for nazwa, plik in ROZETY.items():
        dodaj(nazwa, kadr_alfy(inbox_ui(plik)), (0, 0, 0, 0), 'Inbox (T06): rozeta — medal Kroniki w pasku zadania (A1)')
    baza, konce = wstega()
    dodaj('wstega', baza, (0, 0, 0, 0), 'Inbox (T06): wstęga Kroniki z liśćmi, końce neutralne — nagłówek okna (C)')
    dodaj('wstega_konce', konce, (0, 0, 0, 0), 'końce wstęgi na biało (kolor sprawy z Image.color), ten sam rozmiar co wstega')
    d, obr = dymek_postaci()
    dodaj('dymek', d, obr, 'Inbox (T06): dymek rozmowy rozjaśniony — słowa postaci (D2)')
    dodaj('kolo', kolo(), (0, 0, 0, 0), 'białe kółko z konturem — ikona komunikatu w kolorze sprawy (D1)')
    dodaj('pierscien_tor', pierscien(), (0, 0, 0, 0), 'tor pierścienia wzrostu (B1)')
    dodaj('pierscien', pierscien(tor=False), (0, 0, 0, 0), 'pierścień wzrostu do barwienia, wypełnienie radialne (B1)')
    tor, obr = pigulka(64, 24, wypelnienie=KREM_TOR, polysk=False)
    dodaj('pasek_tor', tor, obr, 'tor paska (postęp zadania, wilgotność, czas komunikatu)')
    pas, obr = pigulka(64, 24, obrys=0)
    dodaj('pasek', pas, obr, 'wypełnienie paska do barwienia (bez konturu, z połyskiem)')
    chip, obr = pigulka(64, 40)
    dodaj('chip', chip, obr, 'pigułka z konturem do barwienia — etykiety stanu, cena, imię postaci')
    sciezka, kadr_p, srodek = PORTRET_HALINY
    dodaj('portret_halina', portret(sciezka, kadr_p, srodek), (0, 0, 0, 0), 'okrągły portret Pani Haliny z R01 (D2)')
    dodaj('ikona_moneta', ikona_inbox('Assets/ImportedEmber/coin.png', 72), (0, 0, 0, 0), 'moneta gry (nagroda, cena)')
    dodaj('ikona_kropla', ikona_inbox('Assets/ImportedEmber/drop.png', 72), (0, 0, 0, 0), 'kropla gry (wilgotność)')
    dodaj('strzalka', strzalka(), (0, 0, 0, 0), 'strzałka wskazówki samouczka (czubek w dół), biała do barwienia')
    dodaj('kropka', kropka(), (0, 0, 0, 0), 'złota kropka nad tabliczką dostępnego miejsca (mapa, MapaRoot: 0,4 j. w świecie)')
    dodaj('znak_odblokowane', znak_odblokowane(), (0, 0, 0, 0),
          'znak „Odblokowane” na pustej tabliczce kupionego miejsca (mapa, MapaRoot: 0,3 j. w świecie)')
    # Ciepła paleta: lekka korekta elementów z wzorców (patrz OCIEPLENIE).
    for nazwa, (odcien, nas, jas, krem) in OCIEPLENIE.items():
        if nazwa in el:
            dodaj(nazwa, ociepl(el[nazwa], odcien, nas, jas, krem), info[nazwa]['obramowanie'],
                  info[nazwa]['opis'] + ' · ciepła paleta 19.10')

    obraz, rect = atlas(el)
    OUT.mkdir(parents=True, exist_ok=True)
    for stary in list(OUT.glob('*.png')) + list(OUT.glob('*.png.meta')):
        if stary.name.split('.')[0] != ATLAS.stem:
            stary.unlink()
    cv2.imwrite(str(ATLAS), obraz, [cv2.IMWRITE_PNG_COMPRESSION, 9])
    for n in info:
        info[n]['rect'] = [int(v) for v in rect[n]]
    info['_atlas'] = {'plik': ATLAS.relative_to(ROOT).as_posix(), 'rozmiar': [int(obraz.shape[1]), int(obraz.shape[0])],
                      'sha256': sha(ATLAS)}
    info['_zrodla'] = {'r04': R04.relative_to(ROOT).as_posix(), 'r04_sha256': sha(R04),
                       'r04_ai_x4': R04_AI.relative_to(ROOT).as_posix(), 'r04_ai_x4_sha256': sha(R04_AI),
                       'r04_p3_ai_x4': R04_P3_AI.relative_to(ROOT).as_posix(), 'r04_p3_ai_x4_sha256': sha(R04_P3_AI),
                       'r07': R07.relative_to(ROOT).as_posix(), 'r07_sha256': sha(R07),
                       'r07_ai_x4': {str(k): v.relative_to(ROOT).as_posix() for k, v in R07_AI.items()},
                       'r07_ai_x4_sha256': {str(k): sha(v) for k, v in R07_AI.items()},
                       'model': 'realesrgan-x4plus-anime', 'panel4': PANEL4, 'panele_r07': PANELE, 'skala_kanwy': SKALA}
    (OUT.parent / 'ui.json').write_text(json.dumps(info, ensure_ascii=False, indent=1), encoding='utf-8', newline='\r\n')
    if args.podglad:
        args.podglad.mkdir(parents=True, exist_ok=True)
        for t in [(235, 245, 250), (60, 120, 80)]:
            kafle = []
            for nazwa, img in el.items():
                s = min(1.0, 360 / max(img.shape[:2]))
                img = cv2.resize(img, (max(1, int(img.shape[1] * s)), max(1, int(img.shape[0] * s))), interpolation=cv2.INTER_AREA)
                tlo = np.full((380, 380, 3), t, np.uint8)
                a = img[..., 3:4].astype(np.float32) / 255
                y, x = (380 - img.shape[0]) // 2, (380 - img.shape[1]) // 2
                tlo[y:y + img.shape[0], x:x + img.shape[1]] = (img[..., :3] * a + tlo[y:y + img.shape[0], x:x + img.shape[1]] * (1 - a)).astype(np.uint8)
                cv2.putText(tlo, nazwa, (6, 372), cv2.FONT_HERSHEY_SIMPLEX, 0.45, (40, 40, 40), 1)
                kafle.append(tlo)
            wiersze = [np.hstack(kafle[i:i + 6] + [np.full((380, 380, 3), t, np.uint8)] * (6 - len(kafle[i:i + 6]))) for i in range(0, len(kafle), 6)]
            cv2.imwrite(str(args.podglad / f'zestaw_{t[0]}.png'), np.vstack(wiersze))
    print(f"UI: {len(el)} elementów -> {ATLAS.relative_to(ROOT).as_posix()} {obraz.shape[1]}x{obraz.shape[0]}")


if __name__ == '__main__':
    main()
