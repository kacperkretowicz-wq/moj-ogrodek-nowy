#!/usr/bin/env python3
"""Kontrola offline danych W2 r17 tak, jak sprawdzi je generator Unity (bez Unity).

Odwzorowuje: AssetRegistry.Parse (unikalne id i sprite'y, pola, zakresy), W2FarmGenerator.Build
(hash planu/rejestru, GUID sprite'a z .meta, cień dla każdego rysowanego wpisu, pliki numerów
tabliczek), PlanCore.Parse (Draw) oraz kontrakt W2R17Contract.Validate (dane).
Kod wyjścia 0 = OK, 1 = błędy.
"""
import hashlib
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]
DATA = ROOT / 'Tools/SceneLoop/W2/Composition'
GEN = 'Assets/Scenes/W2/Generated/'
SIGN_ROLES = ('tabliczka_lock_sign', 'tabliczka_targu', 'tabliczka_pary', 'tabliczka_budynku')


def sha(p):
    return hashlib.sha256(Path(p).read_bytes()).hexdigest()


def meta_guid(path):
    m = ROOT / (path + '.meta')
    if not m.exists():
        return None
    g = re.search(r'^guid: (\w+)', m.read_text(encoding='utf-8'), re.M)
    return g[1] if g else None


def draw(o):
    return (o.get('rysuj') is not False and o.get('osobny_sprite') is not False and o['typ'] != 'granica'
            and o.get('stan') != 'zamkniete')


def level_key(o):
    return 'wkrotce' if o.get('tekst_tabliczki') == 'Wkrótce' else str(o['poziom_tabliczki'])


def main():
    errors = []
    plan = json.loads((DATA / 'w2.plan.json').read_text(encoding='utf-8'))
    reg = json.loads((DATA / 'w2.registry.json').read_text(encoding='utf-8'))
    build = json.loads((DATA / 'build.json').read_text(encoding='utf-8'))
    if sha(DATA / 'w2.plan.json') != build['plan_sha256'] or sha(DATA / 'w2.registry.json') != build['registry_sha256']:
        errors.append('hash planu/rejestru ≠ build.json')
    if reg.get('schema_version') != 1:
        errors.append('rejestr: schema_version ≠ 1')
    ids, sprites = set(), set()
    entries = {}
    for e in reg['assety']:
        if e['id'] in ids:
            errors.append('rejestr: powtórzone id ' + e['id'])
        ids.add(e['id'])
        entries[e['id']] = e
        if e.get('rola') not in ('swiat', 'ikona', 'ui', 'teren', 'proceduralny'):
            errors.append('rejestr: rola ' + e['id'])
        if e.get('status') not in ('zatwierdzony', 'warunkowy', 'odrzucony') or not e.get('zrodlo_statusu'):
            errors.append('rejestr: status/źródło ' + e['id'])
        s = e.get('sprite')
        if s:
            if s in sprites:
                errors.append('rejestr: ten sam sprite w dwóch wpisach ' + s)
            sprites.add(s)
            if e.get('rola') == 'swiat' and e.get('do_sceny'):
                w, h = e['rozmiar_px']
                x0, y0, x1, y1 = e['alfa_px']
                if not (w > 0 and h > 0 and x0 >= 0 and y0 >= 0 and x1 < w and y1 < h and x1 >= x0 and y1 >= y0):
                    errors.append('rejestr: wymiary/alfa ' + e['id'])
                sk = e.get('skala', {})
                if sk.get('wymiar') not in ('szerokosc', 'wysokosc') or not (0 < sk.get('wzgledem_domu', 0) <= 3):
                    errors.append('rejestr: skala ' + e['id'])
                px, py = e['pivot']
                if not (0 <= px <= 1 and 0 <= py <= 1):
                    errors.append('rejestr: pivot ' + e['id'])
                if e.get('kotwica') not in ('srodek_podstawy', 'stopy'):
                    errors.append('rejestr: kotwica ' + e['id'])
                if min(e['podstawa']) <= 0:
                    errors.append('rejestr: podstawa ' + e['id'])
            if not (ROOT / s).exists():
                errors.append('brak pliku sprite ' + s)
            elif e.get('guid') != meta_guid(s):
                errors.append(f'GUID rejestru ≠ .meta: {e["id"]} {s}')
    house = entries.get(reg['odniesienie']['asset'])
    if not house or house['skala'].get('wzgledem_domu') != 1:
        errors.append('rejestr: odniesienie (dom) musi mieć skalę 1')
    objs = plan['layout_ogrodu']['obiekty']
    seen = set()
    for o in objs:
        if o['id'] in seen:
            errors.append('plan: powtórzone id ' + o['id'])
        seen.add(o['id'])
        if not draw(o) and o['typ'] != 'roslina':
            continue
        e = entries.get(o.get('rejestr'))
        if not e:
            errors.append('plan: brak wpisu rejestru dla ' + o['id'])
            continue
        if e.get('typy') and o['typ'] not in e['typy']:
            errors.append(f'plan: typ {o["typ"]} nie pasuje do {e["id"]} ({o["id"]})')
        if e['id'] not in build['shadows']:
            errors.append('brak cienia dla ' + e['id'])
        else:
            sp = build['shadows'][e['id']]['asset']
            if not (ROOT / sp).exists() or not meta_guid(sp):
                errors.append('brak pliku/.meta cienia ' + sp)
        for layer in (o.get('warstwy_sprite') or []) + ([o['ziemia']] if o.get('ziemia') else []):
            if not (ROOT / layer).exists() or not meta_guid(layer):
                errors.append('brak warstwy/.meta ' + layer)
        if o.get('rola_slotu') in SIGN_ROLES:
            if not isinstance(o.get('poziom_tabliczki'), int):
                errors.append('tabliczka bez poziomu ' + o['id'])
            else:
                lv = GEN + 'level-' + level_key(o) + '.png'
                if not (ROOT / lv).exists() or not meta_guid(lv):
                    errors.append('brak numeru/.meta ' + lv)
    for key in ('ground', 'roads'):
        a = build[key]['asset']
        if not (ROOT / a).exists() or not meta_guid(a):
            errors.append(f'brak {key}/.meta ' + a)
    if (plan.get('w2_budowa') or {}).get('kontrakt') != 'W2-r17-wg-zdjecia':
        errors.append('plan nie jest oznaczony kontraktem r17')
    for e in errors:
        print('BŁĄD', e)
    print(f'verify17: {len(errors)} błędów; obiekty {len(objs)}, rejestr {len(entries)}, cienie {len(build["shadows"])}')
    return 1 if errors else 0


if __name__ == '__main__':
    sys.exit(main())
