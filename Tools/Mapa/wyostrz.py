#!/usr/bin/env python3
"""Wyostrzenie zdjęcia mapy AI 4x (17.10.2026) — źródło pikseli wszystkich assetów mapy.

Zdjęcie właściciela ma 941×1672 px; powiększone klasycznie było miękkie („niewyraźne”). Real-ESRGAN
(model realesrgan-x4plus-anime, do grafiki rysunkowej, licencja BSD-3) daje czyste kontury jak w grach.
Wynik jest w repo (LFS): ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy_ai_x4.png, więc pipeline
działa bez narzędzia. Ten skrypt jest potrzebny tylko przy nowym zdjęciu.

Narzędzie (poza repo, za zgodą właściciela): oficjalne wydanie xinntao/Real-ESRGAN v0.2.5.0,
realesrgan-ncnn-vulkan-20220424-windows.zip (SHA-256 abc02804e17982a3be33675e4d471e91ea374e65b70167abc09e31acb412802d),
rozpakowane do Desktop/Nowy folder (4)/narzedzia/realesrgan/rozpakowane. Ścieżkę podaje MAPA_REALESRGAN
(folder z realesrgan-ncnn-vulkan.exe i models/). Na Intel HD 620 trwa ~3 min.

    PYTHONUTF8=1 MAPA_REALESRGAN="C:/.../rozpakowane" python Tools/Mapa/wyostrz.py

Opcjonalne mieszanie istniejących wyników 4x (bez uruchamiania modelu):
    python Tools/Mapa/wyostrz.py --base obecny.png --alternate wariant.png --mask maska.png --output kandydat.png
Maska: szarość PNG 0..255 albo tablica .npy 0..1 w dokładnie tym samym rozmiarze.
0 zachowuje base, 1 wybiera alternate. Tryb mieszania wymaga nowego pliku PNG;
nie nadpisuje wejść, REF ani REF_AI. Oryginalny tryb bez argumentów pozostaje bez zmian.
"""
import argparse
import os
import subprocess
import sys
from pathlib import Path

import cv2
import numpy as np

from common import REF, REF_AI

MODEL = 'realesrgan-x4plus-anime'


def mieszaj(base, alternate, mask):
    """Mieszaj po masce 0..1, zachowując dokładne bajty na obszarach 0 oraz 1."""
    if base.shape != alternate.shape or base.dtype != np.uint8 or alternate.dtype != np.uint8:
        raise ValueError('Oba wyniki muszą mieć identyczny rozmiar, kanały i format uint8')
    if base.ndim != 3 or base.shape[2] not in (3, 4):
        raise ValueError('Wyniki muszą być obrazami RGB lub RGBA')
    if mask.shape != base.shape[:2]:
        raise ValueError('Maska musi mieć dokładny rozmiar wyników 4x; skrypt nie skaluje jej automatycznie')
    if not np.isfinite(mask).all() or np.any(mask < 0) or np.any(mask > 1):
        raise ValueError('Maska musi zawierać skończone wartości z zakresu 0..1')
    a = mask.astype(np.float32)[..., None]
    return np.rint(base.astype(np.float32) * (1 - a) + alternate.astype(np.float32) * a).astype(np.uint8)


def mieszaj_pliki(base, alternate, mask, output):
    """Zapisz wyłącznie nowego kandydata. Nie dotyka modelu, źródeł ani cache pipeline'u."""
    base, alternate, mask, output = (Path(p).resolve() for p in (base, alternate, mask, output))
    if output in {base, alternate, mask, REF.resolve(), REF_AI.resolve()}:
        raise ValueError('Wynik mieszania musi być osobnym plikiem; źródła i REF_AI są chronione')
    if output.suffix.lower() != '.png':
        raise ValueError('Wynik mieszania musi być bezstratnym plikiem .png')
    if output.exists():
        raise FileExistsError('Wynik już istnieje; wybierz nową ścieżkę: ' + str(output))
    b = cv2.imread(str(base), cv2.IMREAD_UNCHANGED)
    alt = cv2.imread(str(alternate), cv2.IMREAD_UNCHANGED)
    if b is None or alt is None:
        raise ValueError('Nie można odczytać obu istniejących wyników')
    if mask.suffix.lower() == '.npy':
        m = np.load(mask, allow_pickle=False)
    else:
        m = cv2.imread(str(mask), cv2.IMREAD_UNCHANGED)
        if m is None or m.ndim != 2 or m.dtype != np.uint8:
            raise ValueError('Maska PNG musi być jednokanałowa, 8-bitowa (0..255); .npy przyjmuje 0..1')
        m = m.astype(np.float32) / 255.0
    out = mieszaj(b, alt, m)
    output.parent.mkdir(parents=True, exist_ok=True)
    if not cv2.imwrite(str(output), out, [cv2.IMWRITE_PNG_COMPRESSION, 9]):
        raise OSError('Nie można zapisać wyniku: ' + str(output))
    return output


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    for name in ('base', 'alternate', 'mask', 'output'):
        parser.add_argument('--' + name, type=Path)
    args = parser.parse_args(argv)
    pola = (args.base, args.alternate, args.mask, args.output)
    if any(p is not None for p in pola):
        if not all(p is not None for p in pola):
            parser.error('Mieszanie wymaga razem --base, --alternate, --mask i --output')
        try:
            wynik = mieszaj_pliki(*pola)
        except (ValueError, OSError) as exc:
            parser.error(str(exc))
        print('zapisano kandydata', wynik, '— model i źródła nie były zmieniane')
        return
    folder = os.environ.get('MAPA_REALESRGAN')
    if not folder:
        sys.exit('Ustaw MAPA_REALESRGAN (folder realesrgan-ncnn-vulkan). Wynik już jest w repo: ' + str(REF_AI))
    exe = Path(folder) / 'realesrgan-ncnn-vulkan.exe'
    r = subprocess.run([str(exe), '-i', str(REF), '-o', str(REF_AI), '-n', MODEL, '-s', '4', '-m', str(Path(folder) / 'models')])
    if r.returncode:
        sys.exit(r.returncode)
    print('zapisano', REF_AI, '— uruchom wszystko.py (buduj.py wczyta nowe źródło po usunięciu WORK/wzorzec_*x.png)')


if __name__ == '__main__':
    main()
