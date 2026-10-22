"""Koncepty postaci z Gemini → osobne widoki z przezroczystym tłem (21.10.2026).

Arkusz „turnaround” (4 widoki w rzędzie na białym tle: przód, profil w lewo, tył, profil w prawo) dzielimy na postacie
po pionowych pasach tła, wycinamy każdą do jej prostokąta i robimy alfę z odległości koloru od bieli
(miękka krawędź, bez białej obwódki). Widoki trafiają do <katalog>/<id>/{przod,lewy,tyl,prawy}.png.

    python Tools/Postacie3D/koncepty.py arkusz.png <katalog_wyjscia> <id> [--kolejnosc przod,lewy,tyl,prawy]
"""
import argparse
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage


def alfa_z_bieli(rgb, prog=242, miekko=18):
    """Alfa 0 dla tła bliskiego bieli, 1 dla postaci; tylko obszar połączony z brzegiem obrazu jest tłem
    (białe elementy w środku postaci, np. kołnierzyk, zostają nieprzezroczyste)."""
    jas = rgb.min(-1).astype(np.float32)
    # Tło: biel albo jasnoszary, mało nasycony cień pod butami (Gemini go dorysowuje mimo „bez cienia”; Hunyuan robi
    # z niego płytę). Liczy się tylko obszar połączony z brzegiem, więc siwe włosy i biały kołnierzyk w obrysie zostają.
    nas = rgb.max(-1).astype(np.float32) - jas
    tlo = (jas >= prog) | ((jas >= 196) & (nas <= 16))
    lab, n = ndimage.label(tlo)
    brzeg = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
    tlo_zew = np.isin(lab, brzeg[brzeg > 0])
    # miękka krawędź: odległość od tła zewnętrznego
    d = ndimage.distance_transform_edt(~tlo_zew)
    a = np.clip(d / 1.5, 0, 1)
    a = np.where(tlo_zew, 0, a)
    # piksele pośrednie przy krawędzi: częściowa przezroczystość z jasności
    kraw = (d > 0) & (d < 2.5)
    a = np.where(kraw, np.clip((prog + miekko - jas) / miekko, 0, 1) * a + (1 - a) * 0, a)
    return a


def podziel(obraz, ile=4):
    rgb = np.asarray(obraz.convert('RGB'))
    maska = rgb.min(-1) < 236
    maska = ndimage.binary_opening(maska, iterations=2)
    maska = ndimage.binary_closing(maska, iterations=3)
    # Postacie to spójne plamy (ronda kapeluszy mogą zachodzić na siebie w rzucie na oś x, ale się nie stykają).
    lab, n = ndimage.label(maska)
    rozmiary = ndimage.sum(maska, lab, range(1, n + 1))
    duze = [i + 1 for i in np.argsort(-rozmiary)[:ile]]
    duze = sorted(duze, key=lambda i: np.nonzero(lab == i)[1].mean())
    wyniki = []
    for i in duze:
        ys, xs = np.nonzero(lab == i)
        x0, x1 = max(0, xs.min() - 6), min(rgb.shape[1], xs.max() + 7)
        y0, y1 = max(0, ys.min() - 6), min(rgb.shape[0], ys.max() + 7)
        wyc = rgb[y0:y1, x0:x1].copy()
        # piksele innych postaci w prostokącie (zachodzące ronda) → tło
        inne = (lab[y0:y1, x0:x1] > 0) & (lab[y0:y1, x0:x1] != i)
        wyc[ndimage.binary_dilation(inne, iterations=2)] = 255
        a = alfa_z_bieli(wyc)
        wyniki.append(Image.fromarray(np.dstack([wyc, (a * 255).astype(np.uint8)]), 'RGBA'))
    return wyniki


def main(argv=None):
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('arkusz', type=Path)
    p.add_argument('wyjscie', type=Path)
    p.add_argument('id')
    p.add_argument('--kolejnosc', default='przod,lewy,tyl,prawy')
    a = p.parse_args(argv)
    nazwy = a.kolejnosc.split(',')
    widoki = podziel(Image.open(a.arkusz), len(nazwy))
    if len(widoki) != len(nazwy):
        raise SystemExit(f'Znaleziono {len(widoki)} postaci zamiast {len(nazwy)}')
    kat = a.wyjscie / a.id
    kat.mkdir(parents=True, exist_ok=True)
    for n, w in zip(nazwy, widoki):
        w.save(kat / f'{n}.png')
        print(kat / f'{n}.png', w.size)


if __name__ == '__main__':
    main()
