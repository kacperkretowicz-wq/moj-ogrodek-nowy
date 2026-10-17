"""Katalog sprite'ów W2 r17: wyłącznie istniejące oryginały projektu.

Każdy wpis rejestru dostaje rzeczywistą ramkę alfy i pivot u podstawy
(pień drzewa, środek podstawy budynku). Skala jest względem szerokości domu
(4,4 u), jak w całym rejestrze W2. Ten sam oryginał może mieć kilka wpisów
w różnych skalach (rozmiary drzew w lesie), bez kopiowania pikseli.
"""
import hashlib
import re
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[4]
IE = 'Assets/ImportedEmber/'
INB = IE + 'Inbox/'
GEN = 'Assets/Scenes/W2/Generated/'

# id, ścieżka, skale (wzgledem_domu), rodzina, podstawa (kratki) lub None = z szerokości pnia
SPRITES = {
    # las
    'conifer': (IE + 'conifer.png', [.40, .47, .54], 'tree'),
    'deciduous': (IE + 'deciduous.png', [.46, .53, .60], 'tree'),
    'goldtree': (IE + 'gold-tree.png', [.44, .51, .58], 'tree'),
    # drzewa owocowe (sad, pasieka, ogród sąsiadki)
    'apple': (IE + 'estate_a5-03p2-apple-summer.png', [.42, .48], 'tree'),
    'cherry': (IE + 'estate_a5-03p2-cherry-summer.png', [.38, .44], 'tree'),
    'pear': (IE + 'estate_w7-tr-1-pear-summer.png', [.40, .46], 'tree'),
    'plum': (IE + 'estate_w7-tr-1-plum-summer.png', [.40, .46], 'tree'),
    # krzewy
    'goldbush': (IE + 'gold-bush.png', [.20, .26], 'shrub'),
    'round': (IE + 'round.png', [.18, .24], 'shrub'),
    'long': (IE + 'long.png', [.24, .30], 'shrub'),
    'flowering': (IE + 'flowering.png', [.20, .26, .34], 'shrub'),
    'wildrose': (IE + 'estate_w7-tr-2-wild_rose_bush-summer.png', [.26, .32, .40], 'shrub'),
    'quince': (IE + 'estate_w7-tr-2-quince_bush-summer.png', [.26, .32, .40], 'shrub'),
    'flshrub': (GEN + 'r16-flowering-shrub.png', [.28, .34, .42], 'shrub'),
    # kwiaty i kępy (pochodne W2 r15/r16 są bajtowo kopiami oryginałów)
    'daisy': (GEN + 'r15-w2-11-2.png', [.10, .13, .16], 'flower'),
    'tulip': (GEN + 'r15-w2-12-2.png', [.10, .13, .16], 'flower'),
    'marigold': (GEN + 'r15-w2-14-2.png', [.10, .13, .16], 'flower'),
    'bell': (GEN + 'r15-w2-15-2.png', [.10, .13, .16], 'flower'),
    'smallwhite': (GEN + 'r16-small-white.png', [.075, .09], 'flower'),
    'smallblue': (GEN + 'r16-small-blue.png', [.07, .085], 'flower'),
    'tuft': (GEN + 'r16-grass.png', [.08, .10], 'flower'),
    'meadowcool': (GEN + 'r15-r6-asset-28-2.png', [.20, .26, .36, .44], 'flat'),
    'meadowwarm': (GEN + 'r15-r6-asset-29-2.png', [.20, .26, .36, .44], 'flat'),
    'reeds': (GEN + 'reeds-r13.png', [.15, .19], 'shrub'),
    # kamienie
    'stone': (IE + 'decorations_stone_default.png', [.13, .18, .26], 'flat'),
    'stonesage': (IE + 'decorations_stone_sage.png', [.13, .18, .26], 'flat'),
    # wyposażenie stref
    'hive': (IE + 'decorations_beehive_default.png', [.15], 'object'),
    'pergola': (IE + 'decorations_pergola_default.png', [.36], 'object'),
    'pergolasage': (IE + 'decorations_pergola_sage.png', [.36], 'object'),
    'rosearch': (IE + 'decorations_wild_rose_arch_default.png', [.26], 'object'),
    'teatable': (IE + 'decorations_table_default.png', [.24], 'object'),
    'chair': (IE + 'chair.png', [.12], 'object'),
    'bench': (GEN + 'park-bench-r13.png', [.22], 'object'),
    'lantern': (IE + 'decorations_lantern_default.png', [.11], 'object'),
    'planter': (IE + 'decorations_planter_default.png', [.12], 'object'),
    'plantersage': (IE + 'decorations_planter_sage.png', [.12], 'object'),
    'specimen': (IE + 'decorations_specimen_default.png', [.11], 'object'),
    'sundial': (IE + 'decorations_sundial_default.png', [.13], 'object'),
    'mailbox': (IE + 'decorations_rose_mailbox_default.png', [.10], 'object'),
    'feeder': (IE + 'decorations_feeder_default.png', [.11], 'object'),
    'sheaf': (IE + 'decorations_wheat_sheaf_default.png', [.17, .21], 'object'),
    'crate': (IE + 'decorations_harvest_crate_default.png', [.17], 'object'),
    'seedchest': (IE + 'decorations_seed_chest_default.png', [.17], 'object'),
    'basket': (GEN + 'basket-r15.png', [.12], 'object'),
    'stonebed': (IE + 'decorations_stone_bed_default.png', [.30, .38], 'flat'),
    'stonebedv': (IE + 'decorations_stone_bed_variant.png', [.30, .38], 'flat'),
    'garland': (IE + 'decorations_festival_garland_default.png', [.30], 'object'),
    'bunting': (IE + 'decorations_stall_bunting_default.png', [.30], 'object'),
    'waymarker': (GEN + 'waymarker-r14.png', [.24], 'object'),
    'locksign': (INB + 'Props/lock-sign.png', [.52], 'object'),
    'stall2': (INB + 'Buildings/w7-stall-l2_2x-567b5be232a6.png', [.40], 'object'),
    'stall3': (INB + 'Buildings/w7-stall-l3_2x-c99063ae6b60.png', [.40], 'object'),
    'conservatory': (INB + 'Buildings/w7-greenhouse-l3_2x-fc9df1befdce.png', [1.08], 'building'),
    'halina': (INB + 'House/whole_2x-2097aa97bb90.png', [.78], 'building'),
    'fencey': (INB + 'Props/fence-straight_2x-c378933525cf.png', [.205], 'fence'),
    'fencex': (IE + 'decorations_fence_default.png', [.205], 'fence'),
    'gate': (INB + 'Props/fence-gate_2x-5f33a0c65405.png', [.16], 'object'),
}


def resolve(path):
    p = ROOT / path
    if p.exists():
        return path
    # Nazwy z hashem: dopasuj prefiks pliku (np. stall-l2 ma inny sufiks w repo).
    stem = Path(path).name.split('_2x')[0]
    hits = sorted(p.parent.glob(stem + '*.png'))
    if not hits:
        raise FileNotFoundError(path)
    return str(hits[0].relative_to(ROOT)).replace('\\', '/')


def guid_of(path):
    meta = ROOT / (path + '.meta')
    m = re.search(r'^guid: (\w+)', meta.read_text(encoding='utf-8'), re.M)
    return m[1]


def alpha_info(path):
    im = Image.open(ROOT / path).convert('RGBA')
    a = im.getchannel('A')
    w, h = im.size
    bbox = a.point(lambda v: 255 if v >= 16 else 0).getbbox()
    x0, y0, x1, y1 = bbox[0], bbox[1], bbox[2] - 1, bbox[3] - 1
    return im, a, (w, h), (x0, y0, x1, y1)


def foot_pivot(a, size, box, family):
    """Pivot (0..1, od dołu) w miejscu styku z ziemią."""
    w, h = size
    x0, y0, x1, y1 = box
    px = a.load()
    if family in ('tree', 'shrub', 'flower', 'object', 'fence', 'flat'):
        # najniższy pełny wiersz alfy; środek pikseli tego pasa (pień, stopka)
        rows = range(y1, y0, -1)
        for y in rows:
            xs = [x for x in range(x0, x1 + 1) if px[x, y] >= 128]
            if len(xs) >= 2:
                break
        band = []
        for yy in range(y, max(y0, y - max(3, (y1 - y0) // 25)), -1):
            band += [x for x in range(x0, x1 + 1) if px[x, yy] >= 128]
        cx = sum(band) / len(band) if band else (x0 + x1) / 2
        if family in ('flat', 'fence', 'object', 'flower'):
            cx = (x0 + x1 + 1) / 2
        foot = y + .5
        if family == 'flat':
            foot = (y0 + y1 + 1) / 2 + (y1 - y0) * .18   # płaskie leżą na ziemi: kotwica w środku ciężkości
        return [cx / w, 1 - foot / h]
    # budynek: środek rombu podstawy leży szerokość/4 nad najniższym punktem
    width = x1 - x0 + 1
    return [(x0 + x1 + 1) / 2 / w, 1 - (y1 + 1 - width / 4) / h]


def entry(key, scale_index=0):
    path, scales, family = SPRITES[key]
    path = resolve(path)
    scale = scales[scale_index]
    im, a, size, box = alpha_info(path)
    pivot = foot_pivot(a, size, box, family)
    width_u = scale * 4.4
    upp = width_u / (box[2] - box[0] + 1)
    if family == 'tree':
        base = round(max(.28, width_u * .16), 3)
        footprint = [base, base]
    elif family == 'building':
        b = round(width_u * .86, 2)
        footprint = [b, b]
    elif family == 'fence':
        footprint = [1.4, .12] if key == 'fencex' else [.12, 1.4]
    elif family == 'flat':
        b = round(max(.3, width_u * .55), 3)
        footprint = [b, b]
    else:
        b = round(max(.2, width_u * .42), 3)
        footprint = [b, b]
    if key in ('locksign', 'waymarker'):
        footprint = [.22, .22] if key == 'locksign' else [.25, .25]
    if key == 'locksign':
        pivot = [0.43359375, 0.0625]   # słupek tabliczki, jak r7-asset-30
    eid = f'r17-{key}-{scale_index}'
    return {
        'id': eid, 'nazwa': f'r17 {key} {scale}', 'sprite': path, 'rola': 'swiat', 'do_sceny': True,
        'status': 'warunkowy', 'zrodlo_statusu': 'W2 r17: oryginał projektu w skali układu wg zdjęcia właściciela 17.10',
        'typy': ['budynek', 'dekoracja'] if family == 'building' else (['dekoracja', 'budynek', 'mebel'] if family == 'object' else ['dekoracja']),
        'rozmiar_px': list(size), 'alfa_px': list(box),
        'skala': {'wymiar': 'szerokosc', 'wzgledem_domu': scale},
        'pivot': [round(pivot[0], 5), round(pivot[1], 5)], 'kotwica': 'srodek_podstawy',
        'podstawa': footprint, 'warstwa': 'World', 'ysort': True, 'guid': guid_of(path),
        'rodzina_r17': family, 'gatunek_r17': key, 'upp': upp,
    }


def all_entries():
    out = {}
    for key, (_, scales, _) in SPRITES.items():
        for i in range(len(scales)):
            e = entry(key, i)
            out[e['id']] = e
    return out


if __name__ == '__main__':
    import json
    es = all_entries()
    print(len(es))
    for e in list(es.values())[:4]:
        print(json.dumps(e, ensure_ascii=False))
