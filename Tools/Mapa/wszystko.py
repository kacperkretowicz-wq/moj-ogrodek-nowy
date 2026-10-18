#!/usr/bin/env python3
"""Przebudowa mapy ze zdjęcia: assety -> las -> UI -> pliki Unity -> dowody -> kontrola.

Segmentacja (segmentuj.py) tylko z --od-zera: zamrożone maski i sylwetki zależą od obecnego podziału zdjęcia
(Library/MapaWork, kopia w Tools/Mapa/praca), więc nowa segmentacja może zmienić mapę.
"""
import subprocess
import sys
from pathlib import Path

KROKI = [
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
    kroki = ([['segmentuj.py']] if '--od-zera' in sys.argv else []) + KROKI
    for k in kroki:
        print('==>', ' '.join(k), flush=True)
        r = subprocess.run([sys.executable, str(here / k[0]), *k[1:]], cwd=here)
        if r.returncode:
            sys.exit(r.returncode)
    print('Mapa: przebudowa zakończona.')
