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
"""
import os
import subprocess
import sys
from pathlib import Path

from common import REF, REF_AI

MODEL = 'realesrgan-x4plus-anime'


def main():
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
