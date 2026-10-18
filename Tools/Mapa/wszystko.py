#!/usr/bin/env python3
"""Pełna przebudowa mapy ze zdjęcia: segmentacja -> assety -> las -> pliki Unity -> dowody -> kontrola."""
import subprocess
import sys
from pathlib import Path

KROKI = [
    ['segmentuj.py'],
    ['buduj.py'],
    ['biblioteka.py'],
    ['las.py'],
    ['rabaty.py'],
    ['zycie.py'],
    ['ui.py'],
    ['unity.py'],
    ['podglad.py'],
    ['podglad.py', 'telefon'],
    ['ui_podglad.py'],
    ['sprawdz_unity.py'],
]

if __name__ == '__main__':
    here = Path(__file__).resolve().parent
    for k in KROKI:
        print('==>', ' '.join(k), flush=True)
        r = subprocess.run([sys.executable, str(here / k[0]), *k[1:]], cwd=here)
        if r.returncode:
            sys.exit(r.returncode)
    print('Mapa: przebudowa zakończona.')
