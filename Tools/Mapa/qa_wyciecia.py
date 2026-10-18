#!/usr/bin/env python3
"""Offline QA wycięć: rzeczywiste sprite'y Unity na magencie i lista do przeglądu.

    python Tools/Mapa/qa_wyciecia.py
    python Tools/Mapa/qa_wyciecia.py --miejsca rdzen,m05,m13 --out Library/MapaQA

Czyta atlas PNG + jego .meta (rect, pivot, PPU) i mapa_uklad.json (pozycja,
sortingOrder, kopie polany). Nie przebudowuje i nie zmienia żadnych assetów.
Maski robocze służą tylko do odtworzenia decyzji wyciecia.py i uczenia koloru;
podglądy oraz pomiary krawędzi pochodzą z rzeczywistego kanału alfa atlasu.
To kontrola offline: nie symuluje shaderów, wiatru, ASTC ani roślin gry.

Wynik: miejsce-*.png, obiekty-*-NN.png (osobne sprite'y, także zasłonięte),
podejrzane-NN.png, raport.json (wszystkie obiekty, powody, pochodzenie/hash),
podejrzane.csv i indeks.html. Kolor podobny do podłoża jest wskazówką do
oceny wzrokowej, a nie dowodem błędnego wycięcia (liście także bywają zielone).
"""
import argparse
import csv
import hashlib
import html
import json
import math
from pathlib import Path

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage
import yaml

import buduj
import wyciecia
import sylwetka074
import sylwetki
from common import ART, EVIDENCE, OBRAZ, ROOT, SCALE, TOOLS, WORK, load_json

MAGENTA = (255, 0, 255)
DEFAULT_PLACES = ('rdzen', 'm01', 'm04', 'm05', 'm08', 'm09', 'm10', 'm12', 'm13', 'm15', 'zagroda',
                  'wies', 'szlak-zachod', 'szlak-poludnie')
INTENTIONAL_GREEN = {'rabata_kwiatowa', 'rabata_warzywna', 'pole_kwiatow', 'ogrodzona_dzialka'}


def read_image(path, channels=4):
    image = cv2.imread(str(path), cv2.IMREAD_UNCHANGED if channels == 4 else cv2.IMREAD_COLOR)
    if image is None:
        raise FileNotFoundError(f'Brak obrazu: {path}')
    if channels == 4 and (image.ndim != 3 or image.shape[2] != 4):
        raise ValueError(f'Brak kanału alfa: {path}')
    return image


def font(size):
    path = ROOT / 'Assets/Fonts/Baloo2-Bold.ttf'
    return ImageFont.truetype(str(path), size) if path.exists() else ImageFont.load_default()


class Inputs:
    """Wykrywa równoległą przebudowę; raport wiąże wyniki z hashami wejścia."""
    def __init__(self):
        self.files = {}

    def track(self, path):
        path = Path(path).resolve()
        stat = path.stat()
        before = (stat.st_size, stat.st_mtime_ns)
        if path in self.files:
            if self.files[path]['stat'] != before:
                raise RuntimeError(f'Wejście zmieniło się podczas QA: {path}; uruchom ponownie po pipeline.')
        else:
            self.files[path] = {'stat': before, 'sha256': hashlib.sha256(path.read_bytes()).hexdigest()}
        return path

    def report(self):
        out = []
        for path, entry in sorted(self.files.items()):
            self.track(path)
            try:
                name = path.relative_to(ROOT).as_posix()
            except ValueError:
                name = str(path)
            out.append({'plik': name, 'bajty': entry['stat'][0], 'sha256': entry['sha256']})
        return out


class Textures:
    def __init__(self, inputs):
        self.inputs = inputs
        self.cache = {}

    def get(self, relative):
        path = ROOT / relative
        if relative not in self.cache:
            image = read_image(self.inputs.track(path))
            meta = yaml.safe_load(self.inputs.track(Path(str(path) + '.meta')).read_text(encoding='utf-8'))
            importer = meta['TextureImporter']
            sprites = {s['name']: s for s in importer.get('spriteSheet', {}).get('sprites', [])}
            self.cache[relative] = (image, importer, sprites)
        return self.cache[relative]

    def sprite(self, relative, name=None):
        image, importer, sprites = self.get(relative)
        ppu = float(importer['spritePixelsToUnits'])
        if ppu <= 0:
            raise ValueError(f'Nieprawidłowe PPU w {relative}: {ppu}')
        if name is None:
            rect = {'x': 0, 'y': 0, 'width': image.shape[1], 'height': image.shape[0]}
            pivot = importer.get('spritePivot', {'x': 0.5, 'y': 0.5})
        else:
            if name not in sprites:
                raise ValueError(f'Brak sprite {name} w {relative}.meta')
            rect, pivot = sprites[name]['rect'], sprites[name]['pivot']
        x, y, w, h = (int(rect[k]) for k in ('x', 'y', 'width', 'height'))
        top = image.shape[0] - y - h  # Unity liczy Y od dołu atlasu.
        if x < 0 or top < 0 or w <= 0 or h <= 0 or x + w > image.shape[1] or top + h > image.shape[0]:
            raise ValueError(f'Sprite poza atlasem: {relative}:{name} {rect}')
        return image[top:top + h, x:x + w], dict(pivot), ppu, {'x': x, 'y': y, 'w': w, 'h': h}


def asset_record(obj, textures, atlases):
    standalone = obj.get('tekstura')
    page = int(obj['strona'])
    if not standalone and not 0 <= page < len(atlases):
        raise ValueError(f'Nieprawidłowa strona atlasu {page}: {obj["id"]}')
    texture = standalone or atlases[page]
    name = None if standalone else obj.get('sprite', obj['id'])
    rgba, pivot, ppu, rect = textures.sprite(texture, name)
    return dict(obj, rgba=rgba, pivot=pivot, ppu=ppu, tekstura=texture, sprite_atlasu=name, rect=rect)


def bounds(asset):
    h, w = asset['rgba'].shape[:2]
    x0 = asset['x'] - asset['pivot']['x'] * w / asset['ppu']
    y1 = asset['y'] + (1 - asset['pivot']['y']) * h / asset['ppu']
    return x0, y1 - h / asset['ppu'], x0 + w / asset['ppu'], y1


def intersects(a, b):
    return a[0] < b[2] and b[0] < a[2] and a[1] < b[3] and b[1] < a[3]


def blend(canvas, rgba, x, y):
    h, w = rgba.shape[:2]
    x0, y0 = max(0, x), max(0, y)
    x1, y1 = min(canvas.shape[1], x + w), min(canvas.shape[0], y + h)
    if x0 >= x1 or y0 >= y1:
        return
    src = rgba[y0 - y:y1 - y, x0 - x:x1 - x]
    alpha = src[..., 3:4].astype(np.float32) / 255.0
    dst = canvas[y0:y1, x0:x1]
    dst[:] = np.clip(src[..., :3] * alpha + dst * (1 - alpha) + 0.5, 0, 255).astype(np.uint8)


def render_region(assets, region, ppu):
    x0, y0, x1, y1 = region
    out = np.full((max(1, math.ceil((y1 - y0) * ppu)), max(1, math.ceil((x1 - x0) * ppu)), 3), MAGENTA, np.uint8)
    visible = []
    for asset in sorted(assets, key=lambda a: (a['kolejnosc'], a.get('warstwa', 0), a['id'])):
        box = bounds(asset)
        if not intersects(box, region):
            continue
        rgba = asset['rgba']
        scale = ppu / asset['ppu']
        if abs(scale - 1) > 1e-8:
            rgba = cv2.resize(rgba, (max(1, round(rgba.shape[1] * scale)), max(1, round(rgba.shape[0] * scale))),
                              interpolation=cv2.INTER_AREA if scale < 1 else cv2.INTER_LINEAR)
        blend(out, rgba, round((box[0] - x0) * ppu), round((y1 - box[3]) * ppu))
        visible.append(asset['id'])
    return out, visible


def colour_model(image, labels, ground, scale):
    """Ten sam model Lab co wyciecia.py, osobno trawa i droga."""
    h, w = labels.shape
    q = (cv2.cvtColor(image, cv2.COLOR_BGR2LAB).astype(np.int32) * wyciecia.BINY) // 256
    idx = (q[..., 0] * wyciecia.BINY + q[..., 1]) * wyciecia.BINY + q[..., 2]
    edge = cv2.morphologyEx(labels.astype(np.float32), cv2.MORPH_GRADIENT, np.ones((3, 3), np.uint8)) > 0
    inner = (labels > 0) & (ndimage.distance_transform_edt(~edge) > 3 * scale)
    known = labels == 0
    samples = {}
    for name, source in (('trawa', 'trawa'), ('droga', 'sciezka')):
        samples[name] = known & (cv2.resize(ground[source].astype(np.uint8), (w, h), interpolation=cv2.INTER_NEAREST) > 0)
        if samples[name].sum() == 0:
            raise ValueError(f'Brak próbek podłoża: {name}')
    if not inner.any():
        raise ValueError('Brak próbek wnętrz obiektów do modelu koloru.')
    lo = np.log(wyciecia._hist(idx, inner) + 1e-7)
    lookup = {name: np.log(wyciecia._hist(idx, mask) + 1e-7) - lo for name, mask in samples.items()}
    pod = np.maximum(lookup['trawa'], lookup['droga'])[q[..., 0], q[..., 1], q[..., 2]] > wyciecia.PROG
    pod = cv2.morphologyEx(pod.astype(np.uint8), cv2.MORPH_OPEN, np.ones((3, 3), np.uint8)).astype(bool)
    return lookup, pod, {'wnetrza': int(inner.sum()), **{name: int(mask.sum()) for name, mask in samples.items()}}


def cleaning_decisions(labels, clean, metadata, decisions):
    """Waliduje ślad produkcyjnej funkcji względem rzeczywistych masek.

    Dzięki śladowi z wyciecia.py QA nie ma drugiej, rozbieżnej implementacji
    czyszczenia. Kontroluje oddanie/przyjęcie pikseli; migrację między obiektami
    dopuszcza tylko w zatwierdzonej fizycznej sylwetce 074/075.
    """
    # Migracje zatwierdzonych sylwetek 086/050/052 cofamy przed kontrolą reguły 074.
    reszta = np.where(sylwetki.dozwolone(labels, clean, metadata, SCALE), labels, clean)
    if not sylwetka074.przyjecia_poprawne(labels, reszta, metadata, SCALE):
        raise RuntimeError('Czyszczenie przeniosło piksele do innego obiektu zamiast do podłoża.')
    before = np.bincount(labels.ravel(), minlength=len(metadata) + 1)
    after = np.bincount(clean.ravel(), minlength=len(metadata) + 1)
    for k, obj in enumerate(metadata, 1):
        decision = decisions[obj['id']]
        if before[k] - after[k] != decision['oddano_px'] - decision.get('przyjeto_px', 0) or (decision['pominiety'] and before[k] != after[k]):
            raise RuntimeError(f'Ślad QA nie odpowiada aktualnemu wynikowi wyciecia.dopracuj: {obj["id"]}')
    return decisions


def metrics(asset, lookup, args):
    rgba = asset['rgba']
    opaque = rgba[..., 3] == 255
    width = max(1, round(args.brzeg_px * asset['ppu'] / 100))
    # Padding jest ważny, gdy obiekt dochodzi do brzegu prostokąta sprite'a.
    padded = np.pad(opaque.astype(np.uint8), width, constant_values=0)
    core = cv2.erode(padded, np.ones((2 * width + 1, 2 * width + 1), np.uint8))[width:-width, width:-width] > 0
    edge = opaque & ~core
    q = (cv2.cvtColor(np.ascontiguousarray(rgba[..., :3]), cv2.COLOR_BGR2LAB).astype(np.int32) * wyciecia.BINY) // 256
    masks = {name: hist[q[..., 0], q[..., 1], q[..., 2]] > wyciecia.PROG for name, hist in lookup.items()}
    combined = masks['trawa'] | masks['droga']
    total, edge_count = int(opaque.sum()), int(edge.sum())
    frac = lambda mask, area: round(float((mask & area).sum() / max(1, area.sum())), 6)
    result = {'alfa_255_px': total, 'alfa_polprzezroczysta_px': int(((rgba[..., 3] > 0) & ~opaque).sum()),
              'brzeg_px': edge_count, 'szerokosc_brzegu_texele': width,
              'podloze_px': int((combined & opaque).sum()), 'podloze_brzeg_px': int((combined & edge).sum()),
              'udzial_podloza': frac(combined, opaque), 'udzial_podloza_brzeg': frac(combined, edge),
              'udzial_trawy_brzeg': frac(masks['trawa'], edge), 'udzial_drogi_brzeg': frac(masks['droga'], edge)}
    deliberate = asset['typ'] in INTENTIONAL_GREEN
    result['zamierzona_zielen'] = deliberate
    result['duzy_udzial_podloza'] = bool(not deliberate and result['podloze_brzeg_px'] >= args.min_piksele * (asset['ppu'] / 100) ** 2
                                         and (result['udzial_podloza_brzeg'] >= args.prog_brzeg
                                              or result['udzial_podloza'] >= args.prog_pole))
    return result


def alpha_consistency(asset, clean, label, image):
    """Sprawdza cache masek/obrazu wobec eksportowanego atlasu (także zakładkę i halo)."""
    x0 = round(asset['x'] * asset['ppu'] + image.shape[1] / 2 - asset['pivot']['x'] * asset['rgba'].shape[1])
    y0 = round(image.shape[0] / 2 - asset['y'] * asset['ppu'] - (1 - asset['pivot']['y']) * asset['rgba'].shape[0])
    h, w = asset['rgba'].shape[:2]
    if x0 < 0 or y0 < 0 or x0 + w > clean.shape[1] or y0 + h > clean.shape[0] or asset['ppu'] != 100 * SCALE:
        return {'sprawdzone': False, 'powod': 'inne_ppu_lub_prostokat_poza_zdjeciem'}
    # Margines 2 px zapobiega sztucznemu ucięciu dylatacji na brzegu wycinka.
    xa, ya, xb, yb = max(0, x0 - 2), max(0, y0 - 2), min(clean.shape[1], x0 + w + 2), min(clean.shape[0], y0 + h + 2)
    sub = clean[ya:yb, xa:xb]
    mask = sub == label
    over = cv2.dilate(mask.astype(np.uint8), np.ones((5, 5), np.uint8)).astype(bool) & ~mask & (sub > 0)
    halo = cv2.dilate(mask.astype(np.uint8), np.ones((3, 3), np.uint8)).astype(bool) & ~mask & (sub == 0)
    alpha = np.zeros(sub.shape, np.uint8)
    alpha[mask | over] = 255
    alpha[halo] = 128
    sylwetka074.przytnij_alfe(alpha, asset['id'], xa, ya)
    sylwetki.przytnij_alfe(alpha, asset['id'], xa, ya)
    expected = alpha[y0 - ya:y0 - ya + h, x0 - xa:x0 - xa + w]
    actual = asset['rgba'][..., 3]
    source = image[y0:y0 + h, x0:x0 + w]
    rgb_diff = np.any(asset['rgba'][..., :3] != source, axis=-1) & (actual > 0)
    return {'sprawdzone': True, 'roznica_alfa_px': int((expected != actual).sum()), 'roznica_rgb_px': int(rgb_diff.sum())}


def save_image(path, image, title=None, subtitle=None):
    pil = Image.fromarray(cv2.cvtColor(image, cv2.COLOR_BGR2RGB))
    if title:
        width = max(pil.width, 900)
        result = Image.new('RGB', (width, pil.height + 86), '#f4f0e9')
        result.paste(pil, ((width - pil.width) // 2, 86))
        draw = ImageDraw.Draw(result)
        draw.text((15, 3), title, font=font(25), fill='#332d2b')
        draw.text((15, 42), subtitle or '', font=font(15), fill='#514944')
        pil = result
    pil.save(path)


def contact_sheets(assets, records, out, prefix, title):
    files = []
    columns, rows, cw, ch = 4, 5, 320, 300
    for start in range(0, len(assets), columns * rows):
        subset = assets[start:start + columns * rows]
        sheet = Image.new('RGB', (columns * cw, math.ceil(len(subset) / columns) * ch + 64), '#f4f0e9')
        draw = ImageDraw.Draw(sheet)
        draw.text((12, 6), title, font=font(24), fill='#332d2b')
        draw.text((12, 36), 'Alfa z atlasu Unity; kolor podłoża = wskazówka, wymaga oceny wzrokowej.', font=font(15), fill='#514944')
        for i, asset in enumerate(subset):
            x, y = (i % columns) * cw, 64 + (i // columns) * ch
            rgba = asset['rgba']
            size = min((cw - 16) / rgba.shape[1], 206 / rgba.shape[0], 1.0)
            thumb = cv2.resize(rgba, (max(1, round(rgba.shape[1] * size)), max(1, round(rgba.shape[0] * size))), interpolation=cv2.INTER_AREA)
            background = np.full((216, cw - 12, 3), MAGENTA, np.uint8)
            blend(background, thumb, (background.shape[1] - thumb.shape[1]) // 2, (background.shape[0] - thumb.shape[0]) // 2)
            sheet.paste(Image.fromarray(cv2.cvtColor(background, cv2.COLOR_BGR2RGB)), (x + 6, y + 3))
            record = records[asset['id']]
            colour = '#b02a24' if record['powody'] else '#332d2b'
            draw.text((x + 8, y + 220), asset['id'], font=font(17), fill=colour)
            m = record['kolor']
            draw.text((x + 8, y + 246), f"{asset['typ']} · brzeg {m['udzial_podloza_brzeg']:.0%}", font=font(14), fill='#514944')
            draw.text((x + 8, y + 269), ('POMINIĘTY · ' if record['czyszczenie'].get('pominiety') else '') +
                      (', '.join(record['powody']) or 'bez flag QA'), font=font(12), fill=colour)
        name = f'{prefix}-{start // (columns * rows) + 1:02d}.png'
        sheet.save(out / name)
        files.append(name)
    return files


def write_reports(out, report, records, suspects):
    (out / 'raport.json').write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    fields = ['id', 'miejsce', 'typ', 'powody', 'pominiety', 'status', 'proponowane_oddanie',
              'udzial_podloza_brzeg', 'udzial_trawy_brzeg', 'udzial_drogi_brzeg', 'udzial_podloza', 'tekstura', 'sprite_atlasu']
    with (out / 'podejrzane.csv').open('w', encoding='utf-8-sig', newline='') as handle:
        writer = csv.DictWriter(handle, fieldnames=fields)
        writer.writeheader()
        for obj in suspects:
            flat = dict(obj, **obj['kolor'], **obj['czyszczenie'])
            flat['powody'] = ', '.join(obj['powody'])
            writer.writerow({key: flat.get(key) for key in fields})
    sections = []
    for place in report['miejsca']:
        links = [f'<a href="{html.escape(name)}">{html.escape(name)}</a>' for name in place['arkusze']]
        sections.append(f'<h2>{html.escape(place["id"])} — {html.escape(place["nazwa"])}</h2>'
                        f'<p>{place["wlasne_obiekty"]} własnych obiektów, {len(place["widoczne_obiekty"])} w kadrze. '
                        + ' · '.join(links) + f'</p><a href="{place["obraz"]}"><img src="{place["obraz"]}"></a>')
    table = ''.join('<tr>' + ''.join(f'<td>{html.escape(str(value))}</td>' for value in
                    (obj['id'], obj['miejsce'], ', '.join(obj['powody']), f"{obj['kolor']['udzial_podloza_brzeg']:.1%}",
                     obj['czyszczenie']['status'])) + '</tr>' for obj in suspects)
    page = ('<!doctype html><html lang="pl"><meta charset="utf-8"><title>QA wycięć mapy</title>'
            '<style>body{font:16px system-ui;max-width:1350px;margin:30px auto;background:#faf8f3;color:#332d2b}'
            'img{max-width:850px;max-height:1000px}td,th{padding:6px;border-bottom:1px solid #ccc;text-align:left}'
            'a{color:#345e23}table{font-size:13px;border-collapse:collapse}</style>'
            '<h1>Wycięcia mapy — kontrola offline</h1><p>PNG i alfa z eksportowanych atlasów Unity, ich .meta i mapa_uklad.json. '
            'Bez shaderów, ASTC, deformacji wiatru i warstw roślin gry. Magenta pokazuje przezroczystość. '
            'Zielone liście mogą mieć ten sam kolor co trawa: flagi wymagają przeglądu, nie oznaczają automatycznie błędu.</p>'
            f'<p>Obiekty: {len(records)}; do przeglądu: {len(suspects)}; pominięte przez wyciecia.py: '
            f'{report["podsumowanie"]["pominiete"]}. <a href="raport.json">Pełny JSON</a> · '
            '<a href="podejrzane.csv">Lista CSV</a></p><p>Las ze zdjęcia: '
            + ' · '.join(f'<a href="{name}">{name}</a>' for name in report['arkusze_lasu']) + '</p><p>'
            + ' · '.join(f'<a href="{name}">{name}</a>' for name in report['arkusze_podejrzanych'])
            + '</p><table><tr><th>Obiekt</th><th>Miejsce</th><th>Powody</th><th>Kolor podłoża przy brzegu</th><th>Czyszczenie</th></tr>'
            + table + '</table>' + ''.join(sections) + '</html>')
    (out / 'indeks.html').write_text(page, encoding='utf-8')


def parse_args():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('--out', type=Path, default=EVIDENCE / 'qa/wyciecia', help='Katalog raportu (bez zmiany assetów).')
    parser.add_argument('--miejsca', default=','.join(DEFAULT_PLACES), help='Identyfikatory miejsc, oddzielone przecinkami.')
    parser.add_argument('--brzeg-px', type=float, default=3.0, help='Szerokość brzegu w pikselach źródła 1×.')
    parser.add_argument('--prog-brzeg', type=float, default=0.35, help='Próg udziału koloru podłoża przy brzegu.')
    parser.add_argument('--prog-pole', type=float, default=0.25, help='Próg udziału koloru podłoża całego sprite’a.')
    parser.add_argument('--min-piksele', type=int, default=8, help='Minimalna liczba podejrzanych pikseli brzegu w 1×.')
    args = parser.parse_args()
    if args.brzeg_px <= 0 or args.min_piksele < 0 or not (0 <= args.prog_brzeg <= 1 and 0 <= args.prog_pole <= 1):
        parser.error('Szerokość brzegu > 0, liczba pikseli >= 0, progi z zakresu 0..1.')
    return args


def main():
    args = parse_args()
    out = args.out.resolve()
    # QA nie może nadpisać wejść ani atlasów przez omyłkowe --out.
    if out == ROOT or any(out == path or path in out.parents for path in (ART, TOOLS, WORK)):
        raise ValueError('Wybierz katalog wyników poza Assets/Art/Mapa, Tools/Mapa i Library/MapaWork.')
    inputs = Inputs()
    unity = load_json(inputs.track(ART / 'mapa_uklad.json'))
    spec = load_json(inputs.track(TOOLS / 'obiekty.json'))
    meta = load_json(inputs.track(WORK / 'obiekty_seg.json'))
    for script in ('wyciecia.py', 'buduj.py', 'common.py', 'qa_wyciecia.py',
                   'sylwetka074.py', 'sylwetka074.json', 'sylwetki.py', 'sylwetki.json'):
        inputs.track(TOOLS / script)
    image = read_image(inputs.track(OBRAZ), channels=3)
    labels = np.load(inputs.track(WORK / 'etykiety.npy'), allow_pickle=False)
    scale_x, scale_y = image.shape[1] / labels.shape[1], image.shape[0] / labels.shape[0]
    if scale_x != SCALE or scale_y != SCALE:
        raise ValueError(f'Cache obrazu i etykiet ma inną skalę: {scale_x}×{scale_y}, oczekiwano {SCALE}.')
    print('QA: maski robocze i model koloru...', flush=True)
    before = buduj.labels_2x(labels)
    if before.max() > len(meta):
        raise ValueError('Etykiety zawierają indeks spoza obiekty_seg.json.')
    with np.load(inputs.track(WORK / 'podloze.npz'), allow_pickle=False) as ground:
        lookup, candidates, training = colour_model(image, before, ground, SCALE)
        clean, production, trace = wyciecia.dopracuj(image, before, meta, SCALE, ground, z_raportem=True)
    print('QA: odtwarzanie decyzji czyszczenia...', flush=True)
    decisions = cleaning_decisions(before, clean, meta, trace)
    if sum(d['pominiety'] for d in decisions.values()) != production['pominiete']:
        raise RuntimeError('Liczba pominiętych obiektów różni się od wyciecia.dopracuj.')
    del before, candidates
    print('QA: rzeczywiste wycięcia atlasów i zgodność cache...', flush=True)
    textures = Textures(inputs)
    assets = [asset_record(obj, textures, unity['atlasy']) for obj in unity['obiekty']]
    if len({a['id'] for a in assets}) != len(assets):
        raise ValueError('Powtórzone identyfikatory obiektów w mapa_uklad.json.')
    by_id = {a['id']: a for a in assets}
    source_ids = {obj['id']: k for k, obj in enumerate(meta, 1)}
    records = {}
    for asset in assets:
        identifier = asset['id']
        colour = metrics(asset, lookup, args)
        decision = decisions.get(identifier, {'status': 'kopia_polany', 'pominiety': False})
        check = alpha_consistency(asset, clean, source_ids[identifier], image) if identifier in source_ids else {'sprawdzone': False, 'powod': 'kopia_polany'}
        reasons = []
        if decision.get('pominiety'):
            reasons.append('pominiety_wyciecia')
        if colour['duzy_udzial_podloza'] and decision['status'] not in ('zachowany_qa', 'kontur_qa'):
            reasons.append('kolor_podloza')
        if check.get('roznica_alfa_px') or check.get('roznica_rgb_px'):
            reasons.append('atlas_niezgodny_z_cache')
        records[identifier] = {key: value for key, value in asset.items() if key != 'rgba'}
        records[identifier].update(kolor=colour, czyszczenie=decision, zgodnosc=check, powody=reasons)
    ground_records = [dict(obj, czyszczenie=decisions[obj['id']]) for obj in meta
                      if obj['id'] not in by_id and decisions[obj['id']]['status'] == 'podloze_qa']
    missing = [obj['id'] for obj in meta if obj['id'] not in by_id and decisions[obj['id']]['status'] != 'podloze_qa']
    if missing:
        raise ValueError(f'Obiekty segmentacji pominięte w eksporcie Unity: {missing}')
    # Las: kontekst regionów, zwłaszcza polany. Rect/pivot/PPU także z własnego .meta.
    # To kopie biblioteki; nie mieszamy ich z 766 źródłowymi decyzjami czyszczenia.
    context = list(assets)
    forest = unity.get('las', {})
    for i, tree in enumerate(forest.get('drzewa', [])):
        rgba, pivot, ppu, _ = textures.sprite(forest['arkusz'], tree['sprite'])
        if tree['odbicie']:
            rgba, pivot = rgba[:, ::-1], dict(pivot, x=1 - pivot['x'])
        if tree['ton'] != 1:
            rgba = rgba.copy()
            rgba[..., :3] = np.clip(rgba[..., :3] * tree['ton'], 0, 255).astype(np.uint8)
        context.append(dict(tree, id=f'las-kopia-{i:03d}', rgba=rgba, pivot=pivot, ppu=ppu / tree['skala'], warstwa=1))
    requested = list(dict.fromkeys(s.strip() for s in args.miejsca.split(',') if s.strip()))
    places = {place['id']: place for place in unity['miejsca']}
    unknown = [s for s in requested if s not in places]
    if unknown or not requested:
        raise ValueError(f'Nieznane/puste miejsca: {unknown}; dostępne: {list(places)}')
    # Sprawdź stabilność wejść przed zapisem i jeszcze raz przed publikacją JSON.
    inputs.report()
    out.mkdir(parents=True, exist_ok=True)
    report_places = []
    for identifier in requested:
        print(f'QA: miejsce {identifier}', flush=True)
        place = places[identifier]
        owned = [asset for asset in assets if asset['miejsce'] == identifier]
        box = place['obszar']
        region = [box['x'] - 0.35, box['y'] - 0.35, box['x'] + box['w'] + 0.35, box['y'] + box['h'] + 0.35]
        for asset in owned:
            b = bounds(asset)
            region = [min(region[0], b[0] - 0.1), min(region[1], b[1] - 0.1), max(region[2], b[2] + 0.1), max(region[3], b[3] + 0.1)]
        view, visible = render_region(context, region, 100 * SCALE)
        name = f'miejsce-{identifier}.png'
        title = spec['miejsca'].get(identifier, {}).get('nazwa', identifier)
        save_image(out / name, view, f'{identifier} · {title}', f'{len(owned)} własnych obiektów; {len(visible)} w kadrze; alfa atlasu, bez shaderów / ASTC.')
        sheets = contact_sheets(sorted(owned, key=lambda a: a['id']), records, out, f'obiekty-{identifier}', f'{identifier} · osobne sprite’y Unity')
        report_places.append({'id': identifier, 'nazwa': title, 'obszar_swiat': region, 'ppu_podgladu': 100 * SCALE,
                              'obraz': name, 'arkusze': sheets, 'wlasne_obiekty': len(owned), 'widoczne_obiekty': visible})
    suspects = sorted((obj for obj in records.values() if obj['powody']),
                      key=lambda obj: (not obj['czyszczenie'].get('pominiety'), -obj['kolor']['udzial_podloza_brzeg'], obj['id']))
    sheets = contact_sheets([by_id[obj['id']] for obj in suspects], records, out, 'podejrzane', 'Obiekty do oceny wzrokowej')
    # Pełna lista segmentów lasu poza kadrami miejsc pozostaje dostępna do ręcznego QA.
    forest_owned = [asset for asset in assets if asset['miejsce'] == 'las']
    forest_sheets = contact_sheets(forest_owned, records, out, 'obiekty-las', 'Las ze zdjęcia · osobne sprite’y Unity')
    report = {'wersja': 1, 'tryb': 'tylko offline — atlas i alfa, bez shaderów/ASTC/ruchu/roślin gry',
              'progi': {'brzeg_zdjecie_px': args.brzeg_px, 'udzial_brzegu': args.prog_brzeg, 'udzial_pola': args.prog_pole,
                        'min_piksele_1x': args.min_piksele, 'Lab_log_iloraz': wyciecia.PROG},
              'podsumowanie': {'obiekty': len(records), 'podejrzane': len(suspects), 'pominiete': production['pominiete'],
                              'oddane_w_calosci_podlozu': len(ground_records), 'zachowane_po_przegladzie': production['zachowane_qa'],
                              'flaga_kolor': sum('kolor_podloza' in obj['powody'] for obj in records.values()),
                              'niezgodny_atlas': sum('atlas_niezgodny_z_cache' in obj['powody'] for obj in records.values()),
                              'kontekst_drzewa_lasu': len(context) - len(assets)},
              'model_probki': training, 'wyciecia_statystyka_produkcyjna': production,
              'uwagi': ['Flaga koloru wymaga przeglądu: zieleń liści może przypominać trawę.',
                        'Pomiary dotyczą alfa=255; półprzezroczyste halo jest liczone osobno.',
                        'Zielone wnętrza rabat, pola kwiatów i działki są celowe i nie dostają flagi koloru.',
                        'Kopie drzew z biblioteki lasu są w kadrach; osobno oceniane są źródłowe obiekty zdjęcia i polany.',
                        'Brak flagi nie jest automatyczną akceptacją wizualną.'],
              'miejsca': report_places, 'arkusze_podejrzanych': sheets, 'arkusze_lasu': forest_sheets,
              'podejrzane': [obj['id'] for obj in suspects], 'obiekty': list(records.values()),
              'oddane_w_calosci_podlozu': ground_records, 'wejscia': inputs.report()}
    write_reports(out, report, records, suspects)
    print(json.dumps(report['podsumowanie'], ensure_ascii=False))
    print(f'QA offline: {out / "indeks.html"}')
    if report['podsumowanie']['niezgodny_atlas']:
        raise SystemExit('Atlas różni się od cache/modelu wycięć — raport pokazuje atlas Unity; uruchom pipeline i powtórz QA.')


if __name__ == '__main__':
    main()
