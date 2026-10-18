#!/usr/bin/env python3
"""Kopiuje dane robocze pipeline'u (Library/MapaWork) do repo: Tools/Mapa/praca/.

Library/ nie trafia do gita, a bez tych danych (zwłaszcza podziału zdjęcia z segmentuj.py) pipeline na innym
komputerze nie odtworzy tej samej mapy. common.py przy braku Library/MapaWork kopiuje je z powrotem.
Uruchom po każdej zmianie pipeline'u, którą commitujesz:

    PYTHONUTF8=1 python Tools/Mapa/zapisz_prace.py
"""
import shutil

from common import PRACA_REPO, WORK


def main():
    if not WORK.is_dir():
        raise SystemExit(f'Brak {WORK} — najpierw uruchom pipeline.')
    PRACA_REPO.mkdir(parents=True, exist_ok=True)
    zrodla = {p.name for p in WORK.iterdir() if p.is_file()}
    for stary in PRACA_REPO.iterdir():
        if stary.is_file() and stary.name not in zrodla:
            stary.unlink()
    for nazwa in sorted(zrodla):
        shutil.copy2(WORK / nazwa, PRACA_REPO / nazwa)
    print(f'praca: {len(zrodla)} plików -> {PRACA_REPO}')


if __name__ == '__main__':
    main()
