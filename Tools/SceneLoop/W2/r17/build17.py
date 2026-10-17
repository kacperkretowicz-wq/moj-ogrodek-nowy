#!/usr/bin/env python3
"""W2 r17 — przebudowa mapy wg zdjęcia właściciela (17.10.2026).

Uruchomienie (z katalogu repo):
    PYTHONUTF8=1 python Tools/SceneLoop/W2/r17/build17.py [KATALOG_PODGLADU]

Czyta bieżącą kompozycję W2 (rdzeń W1, targ, katalog), buduje nowy układ,
wypala powierzchnie i cienie, zapisuje plan/rejestr/manifest W2 oraz podglądy PIL.
"""
import copy
import json
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

import design as D
from assets17 import ROOT
from bake17 import bake_ground, bake_level_numbers, bake_roads, bake_shadows, sha
from fill17 import banks, edges, forest
from layout17 import Layout
from logic17 import logical_paths
from render17 import render
from zones17 import place_all

DATA = ROOT / 'Tools/SceneLoop/W2/Composition'
SOURCE = DATA / 'r16-zrodlo'


def read(p):
    return json.loads(Path(p).read_text(encoding='utf-8'))


def write(p, v):
    # LF zawsze: build.json trzyma SHA-256 bajtów planu/rejestru z repo (.gitattributes: eol=lf).
    Path(p).parent.mkdir(parents=True, exist_ok=True)
    with open(p, 'w', encoding='utf-8', newline='\n') as f:
        f.write(json.dumps(v, ensure_ascii=False, indent=2) + '\n')


def source_files():
    """Wejście r16 zachowane obok (kopia), żeby kolejne uruchomienia były powtarzalne."""
    SOURCE.mkdir(exist_ok=True)
    for name in ('w2.plan.json', 'w2.registry.json', 'build.json'):
        if not (SOURCE / name).exists():
            (SOURCE / name).write_bytes((DATA / name).read_bytes().replace(b'\r\n', b'\n'))
    return read(SOURCE / 'w2.plan.json'), read(SOURCE / 'w2.registry.json'), read(SOURCE / 'build.json')


MOVED = {'S', 'GH', 'TARG-rezerwa', 'TARG-stol', 'TARG-lawka'}


def comply(L, paths, log):
    """Dane r17 zgodne z C# PlanLogicValidator: sloty działek, dojścia, końce ścieżek, kolizje."""
    from access17 import clean, fix_access, report, U
    from geo import project
    from logic17 import record
    for lot in L.lots.values():
        lot['sloty'] = [o['id'] for o in L.objects if o.get('parent') == lot['id'] and
                        o.get('rola_slotu') in ('plot_dzialki', 'tabliczka_lock_sign')]
    for o in L.objects:
        if o['typ'] in ('budynek', 'mebel') and (o['id'] in MOVED or o.get('w2_r17') is True):
            o['w2_r17_access'] = True
    L.spurs = []

    def new_path(oid, pts):
        rec = record('P-R17-DOJSCIE-' + oid, pts, .7, 'dojscie', [project(q) for q in pts], logical=.5)
        paths.append(rec)
        L.spurs.append(rec)
    L.objects, _ = clean(L.objects, paths, L.registry, log)
    fix_access(L.objects, paths, L.registry, log, new_path)
    # Klient straganu stoi przed ladą (+y) na utwardzonym placu: logiczna odnoga z drogi do wsi do jego punktu.
    from access17 import Geo
    stall = next(o for o in L.objects if o['id'] == 'S')
    k = tuple(stall['klient'])
    g = Geo(L.objects, paths, L.registry)
    if g.to_paths(*k) > .28:
        verts = [v for (pid, a, b, w) in g.segments if pid == 'P-WIES' for v in (a, b)]
        v = min(verts, key=lambda q: U(q[0], q[1], k[0], k[1]))
        kk = (round(k[0] * 8) / 8, round(k[1] * 8) / 8)
        pts = [list(v), [v[0], kk[1]], list(kk)] if v[0] != kk[0] and v[1] != kk[1] else [list(v), list(kk)]
        new_path('S-klient', [q for i, q in enumerate(pts) if i == 0 or q != pts[i - 1]])
        stall['klient'] = list(kk)
        stall['podejscie'] = list(kk)
        log.append('odnoga klienta straganu z drogi do wsi')
    L.objects, _ = clean(L.objects, paths, L.registry, log)
    # Końce ścieżek bez celu: punkt podejścia najbliższej tabliczki/drogowskazu (ozdoba, bez L8).
    for kind, rid, msg, p in report(L.objects, paths, L.registry):
        if kind != 'L4' or rid != 'koniec' or p is None:
            continue
        holders = [o for o in L.objects if (o.get('rola_slotu') == 'drogowskaz' or
                   (o.get('rola_slotu') in ('tabliczka_lock_sign', 'tabliczka_targu', 'tabliczka_pary', 'tabliczka_budynku',
                                            'lawka', 'kosz', 'latarnia', 'skrzynka') and not isinstance(o.get('podejscie'), list)))
                   and o['typ'] not in ('budynek', 'mebel')]
        if not holders:
            continue
        best = min(holders, key=lambda o: U(p[0], p[1], o['x'] + o['w'] / 2, o['y'] + o['h'] / 2))
        d = U(p[0], p[1], best['x'] + best['w'] / 2, best['y'] + best['h'] / 2)
        if d <= 5.0:
            best['podejscie'] = [round(p[0], 5), round(p[1], 5)]
            log.append(f'koniec ścieżki → podejście {best["id"]} ({d:.1f} u)')
    # Podejście działki (dla logiki odblokowań i lintu): punkt na sieci ścieżek przy jej tabliczce.
    from access17 import Geo
    g = Geo(L.objects, paths, L.registry)
    verts = list(g.degree)
    by_id = {o['id']: o for o in L.objects}
    for lot in L.lots.values():
        sign = by_id.get(lot.get('znacznik'))
        if sign is None:
            continue
        if isinstance(sign.get('podejscie'), list):
            lot['podejscie'] = list(sign['podejscie'])
        else:
            sx, sy = sign['x'] + sign['w'] / 2, sign['y'] + sign['h'] / 2
            v = min(verts, key=lambda q: U(q[0], q[1], sx, sy))
            lot['podejscie'] = [round(v[0], 5), round(v[1], 5)]
    # Przestrzeń planu obejmuje całą mapę (kadr + korony przy krawędziach).
    xs = [o['x'] for o in L.objects] + [o['x'] + o['w'] for o in L.objects]
    ys = [o['y'] for o in L.objects] + [o['y'] + o['h'] for o in L.objects]
    L.space = (min(xs) - 1, min(ys) - 1, max(xs) + 1, max(ys) + 1)
    fails = report(L.objects, paths, L.registry)
    L.compliance = {'naprawy': log, 'fail': [list(map(str, f[:3])) for f in fails]}
    print('zgodność C#: naprawy', len(log), '| FAIL', len(fails))
    for f in fails[:40]:
        print('  FAIL', f[0], f[1], f[2])


def main(preview_dir=None):
    t0 = time.time()
    base_plan, base_reg, base_build = source_files()
    L = Layout(base_plan, base_reg)
    place_all(L)
    n_forest = forest(L)
    n_edge, n_grass = edges(L)
    n_bank = banks(L)
    paths = logical_paths(L)
    log = []
    comply(L, paths, log)
    used = sorted({o['rejestr'] for o in L.objects if o.get('rejestr')})
    # Jeden sprite = jeden wpis rejestru (AssetRegistry.Parse): skale r17 dostają bajtowe kopie oryginałów.
    import shutil
    from meta17 import sprite_meta
    for rid in used:
        if not rid.startswith('r17-'):
            continue
        e = L.registry[rid]
        orig = e.get('oryginal_r17') or e['sprite']
        rel = f'Assets/Scenes/W2/Generated/{rid}.png'
        dst = ROOT / rel
        if not dst.exists() or dst.read_bytes() != (ROOT / orig).read_bytes():
            shutil.copyfile(ROOT / orig, dst)
        pivot = (0.43359375, 0.0625) if rid.startswith('r17-locksign') else tuple(e['pivot'])
        e.update(oryginal_r17=orig, sprite=rel, guid=sprite_meta(dst, 100, pivot, mipmaps=True),
                 pochodzenie_r17='bajtowa kopia oryginału (osobny wpis skali; importer z mipmapami)')
    for o in L.objects:
        if str(o.get('rejestr', '')).startswith('r17-'):
            o['asset'] = L.registry[o['rejestr']]['sprite']
    reg_entries = [copy.deepcopy(L.registry[r]) for r in used]
    for e in reg_entries:
        e.pop('upp', None)
        if e['id'] in ('w2-3', 'w2-17', 'w2-18') and 'dekoracja' not in e.get('typy', []):
            # zagrody w „Wkrótce” są podglądem zamkniętego miejsca (T31), nie aktywnym budynkiem
            e['typy'] = list(e.get('typy', [])) + ['dekoracja']
    registry = copy.deepcopy(base_reg)
    registry['assety'] = reg_entries
    registry['status'] = 'W2 r17: rejestr układu wg zdjęcia właściciela (wyłącznie oryginały projektu)'
    plan = copy.deepcopy(base_plan)
    plan['layout_ogrodu']['obiekty'] = L.objects
    plan['layout_ogrodu']['sciezki'] = paths
    sx0, sy0, sx1, sy1 = L.space
    plan['layout_ogrodu'].update(x=round(sx0, 3), y=round(sy0, 3), w=round(sx1 - sx0, 3), h=round(sy1 - sy0, 3))
    plan['strefa_targu'] = L.market
    x0, y0, x1, y1 = D.FRAME
    plan['definicja_kadru'] = dict(base_plan['definicja_kadru'], id='calosc-r17',
                                   kamera='Całość: cała mapa w kadrze telefonu 1080×2340',
                                   granice_rzutowane_XY_u=[x0, -y1, x1, -y0],
                                   szerokosc_swiata_u=x1 - x0, wysokosc_swiata_u=y1 - y0,
                                   zrodlo='Zdjęcie właściciela 17.10 (mapa z polanami, strumień po prawej).')
    for key in ('strefy_r13', 'miejsca_r16', 'akcenty_r14', 'grupy_r15'):
        plan.pop(key, None)
    plan['w2_odlozone'] = base_plan.get('w2_odlozone', []) + [
        {'id': o['id'], 'nazwa': o.get('nazwa'), 'powod': 'r17: zastąpione układem wg zdjęcia'}
        for o in base_plan['layout_ogrodu']['obiekty']
        if o['id'] not in L.ids and o['typ'] in ('odblokowanie', 'budynek')]
    plan['strefy_r17'] = [{k: v for k, v in z.items() if k in ('id', 'nazwa', 'c', 'rx', 'ry', 'kind', 'katalog', 'poziom')}
                          for z in D.ZONES]
    plan['w2_budowa'] = dict(base_plan.get('w2_budowa', {}), runda=17, kontrakt='W2-r17-wg-zdjecia',
                             seed=1710, zrodlo='Tools/SceneLoop/W2/Composition/r16-zrodlo',
                             wejscie_r16_plan_sha256=sha(SOURCE / 'w2.plan.json'),
                             opis='Mapa jak na zdjęciu właściciela 17.10: polany w gęstym lesie, strumień z mostem, '
                                  'staw z przystanią, kręte ścieżki, strefy z katalogu odblokowań z numerami poziomów.')
    write(DATA / 'w2.plan.json', plan)
    write(DATA / 'w2.registry.json', registry)
    ground = bake_ground(L)
    roads = bake_roads(L)
    shadows = {k: v for k, v in base_build['shadows'].items() if k in used and not k.startswith('r17-')}
    shadows.update(bake_shadows(L, [r for r in used if r not in shadows]))
    levels = {o.get('poziom_tabliczki') for o in L.objects if o.get('poziom_tabliczki') is not None}
    levels = {('wkrotce' if v == 0 else v) for v in levels}
    numbers = bake_level_numbers(levels)
    manifest = {'seed': 1710, 'runda': 17,
                'source_plan_sha256': base_build.get('source_plan_sha256'),
                'source_registry_sha256': base_build.get('source_registry_sha256'),
                'plan_sha256': sha(DATA / 'w2.plan.json'), 'registry_sha256': sha(DATA / 'w2.registry.json'),
                'roads': roads, 'ground': ground, 'shadows': shadows, 'level_numbers': numbers,
                'zgodnosc_planlogic': getattr(L, 'compliance', None),
                'notes': 'W2 r17 wg zdjęcia właściciela: las z polanami, strumień, staw, most, pomosty, strefy z katalogu. '
                         'Podgląd PIL; odbiór w Unity wymaga uruchomienia generatora.'}
    write(DATA / 'build.json', manifest)
    write(DATA / 'level-numbers.json', {'font': 'Assets/Fonts/Baloo2-Bold.ttf', 'levels': numbers,
                                        'note': 'r17: poziomy z katalogu odblokowań; „Wkrótce” dla zagrody (T31).'})
    stats = {'obiekty': len(L.objects), 'las': n_forest, 'skraje': n_edge, 'trawa': n_grass, 'brzegi': n_bank,
             'sciezki': len(paths), 'dzialki': len(L.lots), 'rejestr': len(reg_entries), 's': round(time.time() - t0, 1)}
    print('W2 r17:', stats)
    if preview_dir:
        out = Path(preview_dir)
        out.mkdir(parents=True, exist_ok=True)
        img = render(plan, registry, manifest, D.FRAME)
        img.convert('RGB').save(out / 'r17-calosc.png')
        big = render(plan, registry, manifest, D.FRAME, out_w=2160, out_h=4680)
        big.convert('RGB').save(out / 'r17-calosc-2x.png')
        print('podgląd:', out / 'r17-calosc.png')
    return stats


if __name__ == '__main__':
    main(sys.argv[1] if len(sys.argv) > 1 else None)
