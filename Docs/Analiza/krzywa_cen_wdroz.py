# -*- coding: utf-8 -*-
"""Wdrożenie krzywej cen (decyzja właściciela 21.10.2026): cena_propozycja z krzywa_cen.csv → productPrice.

Zmienia tylko `productPrice` 34 gatunków z krzywa_cen.csv, w dwóch miejscach naraz:
  Assets/Data/GardenRulesSource.json        (źródło reguł),
  Assets/Data/GardenSpeciesCatalog.asset     (katalog używany przez grę; to samo co menu „Odśwież źródłowe reguły”).
Edycja tekstowa linia po linii (bez przeformatowania plików). Ponowne uruchomienie niczego nie zmienia.
Kontrola: python Docs/Evidence/Zestaw-2026-10-19/audyt-logiki/katalog.py → „diffs 0”; krzywa_cen.py → 0 spadków.
"""
import csv
import re
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
CENY = {r['id']: int(r['cena_propozycja']) for r in csv.DictReader((HERE / 'krzywa_cen.csv').open(encoding='utf-8'))}


def popraw(sciezka, wzor_id, wzor_ceny):
    tekst = sciezka.read_bytes().decode('utf-8')
    linie = tekst.splitlines(keepends=True)
    biezacy, zmiany = None, []
    for i, l in enumerate(linie):
        m = re.match(wzor_id, l)
        if m:
            biezacy = m.group(1)
            continue
        m = re.match(wzor_ceny, l)
        if m and biezacy in CENY:
            stara = int(m.group(2))
            nowa = CENY[biezacy]
            if stara != nowa:
                linie[i] = m.group(1) + str(nowa) + m.group(3)
                zmiany.append((biezacy, stara, nowa))
            biezacy = None
    sciezka.write_bytes(''.join(linie).encode('utf-8'))
    return zmiany


json_zm = popraw(ROOT / 'Assets/Data/GardenRulesSource.json', r'^\s*"id": "([^"]+)"', r'^(\s*"productPrice": )(\d+)(,?\r?\n)$')
kat_zm = popraw(ROOT / 'Assets/Data/GardenSpeciesCatalog.asset', r'^      id: (\S+)\r?$', r'^(      productPrice: )(\d+)(\r?\n)$')
print(f'GardenRulesSource.json: {len(json_zm)} zmian, GardenSpeciesCatalog.asset: {len(kat_zm)} zmian')
for g, a, b in sorted(json_zm):
    print(f'  {g:<16} {a:>3} -> {b}')
