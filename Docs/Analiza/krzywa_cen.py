"""Propozycja krzywej cen (20.10.2026): zysk z jednego cyklu rośnie z czasem wzrostu.

Zasada z gier farmerskich: dłuższa uprawa daje mniej na godzinę, ale więcej na jedną wizytę,
bo pod nieobecność gracz nie sadzi ponownie. Dziś np. hortensja (6 h) daje 5 monet na cykl,
a ogórek (25 min) 10. Cel: P(T) = A * T**B monet zysku na cykl (T w minutach).
Uruchom: python Docs/Analiza/krzywa_cen.py  (czyta Assets/Data/GardenRulesSource.json, pisze krzywa_cen.csv)
"""
import csv, json
from pathlib import Path

A, B = 1.2, 0.62
ROOT = Path(__file__).resolve().parents[2]
rules = json.loads((ROOT / 'Assets/Data/GardenRulesSource.json').read_text(encoding='utf-8'))['rules']
rows = []
for r in sorted(rules, key=lambda r: r['growMinutes']):
    if r['needsGreenhouse'] or r.get('storyOnly') or r['growMinutes'] > 600:
        continue
    y = (r['yieldMin'] + r['yieldMax']) / 2
    now = y * r['productPrice'] - r['seedPrice']
    target = A * r['growMinutes'] ** B
    price = max(1, round((target + r['seedPrice']) / y))
    new = y * price - r['seedPrice']
    rows.append(dict(id=r['id'], nazwa=r['name'], minuty=r['growMinutes'], nasiona=r['seedPrice'], plon_sredni=y,
                     cena_dzis=r['productPrice'], zysk_cykl_dzis=round(now, 1), cena_propozycja=price,
                     zysk_cykl_propozycja=round(new, 1), zysk_h_propozycja=round(60 * new / r['growMinutes'], 1)))
out = Path(__file__).with_name('krzywa_cen.csv')
with out.open('w', newline='', encoding='utf-8') as f:
    w = csv.DictWriter(f, fieldnames=list(rows[0]))
    w.writeheader(); w.writerows(rows)
bad = sum(1 for a, b in zip(rows, rows[1:]) if b['zysk_cykl_dzis'] < a['zysk_cykl_dzis'] and b['minuty'] > a['minuty'])
print(f'{len(rows)} gatunków; dziś {bad} spadków zysku na cykl przy dłuższym wzroście; zapisano {out.name}')
