#!/usr/bin/env python3
"""Review real Unity QA PNGs without modifying the source frames.

    python Tools/Mapa/qa_kadry.py
    python Tools/Mapa/qa_kadry.py --source Docs/Evidence/Mapa/qa/po-efekty --out Library/MapaKadryQA

The default input is the completed 27-frame Unity export. Existing output is
refused unless --overwrite is explicit. Differences and metrics use original
RGB pixels; contact-sheet thumbnails alone are resized. Pair crops retain the
original pixel resolution, and difference images multiply absolute RGB by 4.
Two fixed crown crops compare --before/ogrod.png with --source/ogrod.png at 1:1.
"""
import argparse
import hashlib
import json
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

from common import EVIDENCE, ROOT

PAIRS = [(f'szklo-{i}', f'szklo-{i}-bez-blysku.png', f'szklo-{i}-blysk.png') for i in range(3)] + [
    ('chmury', 'chmury-bez.png', 'chmury-cien.png')]
CROWN_CROPS = [('korony-gora-przed-po.png', (120, 200, 920, 760)),
               ('korony-dol-przed-po.png', (100, 1500, 1000, 2060))]
BACKGROUND = (245, 242, 233)
INK = (67, 48, 35)


def font(size):
    path = ROOT / 'Assets/Fonts/Baloo2-Bold.ttf'
    return ImageFont.truetype(str(path), size) if path.exists() else ImageFont.load_default()


class Frames:
    """Tie every result to input hashes and reject a concurrent Unity export."""
    def __init__(self, paths):
        self.records = {}
        for path in paths:
            before = path.stat()
            digest = hashlib.sha256(path.read_bytes()).hexdigest()
            after = path.stat()
            if (before.st_size, before.st_mtime_ns) != (after.st_size, after.st_mtime_ns):
                raise RuntimeError(f'Input changed while reading: {path}')
            self.records[path] = dict(sha256=digest, bytes=after.st_size, mtime_ns=after.st_mtime_ns)

    def read(self, path):
        with Image.open(path) as image:
            image.load()
            result = image.convert('RGB')
        record = self.records[path]
        record['size'] = list(result.size)
        return result

    def verify(self):
        for path, record in self.records.items():
            stat = path.stat()
            if (stat.st_size, stat.st_mtime_ns) != (record['bytes'], record['mtime_ns']):
                raise RuntimeError(f'Input changed during QA: {path}; wait for Unity to finish.')


def contact_sheet(paths, frames, output):
    columns = 5
    cell_w, cell_h = 236, 550
    margin, heading = 18, 62
    rows = math.ceil(len(paths) / columns)
    sheet = Image.new('RGB', (columns * cell_w + 2 * margin, rows * cell_h + margin + heading), BACKGROUND)
    draw = ImageDraw.Draw(sheet)
    draw.text((margin, 10), f'Unity QA: {len(paths)} source PNGs', font=font(24), fill=INK)
    draw.text((margin, 39), 'Thumbnails resized for the index; source PNGs remain unchanged.', font=font(15), fill=INK)
    for i, path in enumerate(paths):
        frame = frames.read(path)
        frame.thumbnail((cell_w - 16, cell_h - 40), Image.Resampling.LANCZOS)
        x = margin + (i % columns) * cell_w
        y = heading + (i // columns) * cell_h
        draw.text((x + 4, y), path.name, font=font(14), fill=INK)
        sheet.paste(frame, (x + (cell_w - frame.width) // 2, y + 30))
    sheet.save(output)


def compare_pair(name, before_path, after_path, frames, output, padding):
    before, after = frames.read(before_path), frames.read(after_path)
    if before.size != after.size:
        raise ValueError(f'Pair size mismatch: {before_path.name} {before.size}, {after_path.name} {after.size}')
    a, b = np.asarray(before), np.asarray(after)
    delta = np.abs(a.astype(np.int16) - b.astype(np.int16)).astype(np.uint8)
    largest = delta.max(axis=2)
    changed = largest > 0
    count = int(changed.sum())
    if count:
        yy, xx = np.nonzero(changed)
        box = [int(xx.min()), int(yy.min()), int(xx.max()) + 1, int(yy.max()) + 1]
        crop = [max(0, box[0] - padding), max(0, box[1] - padding),
                min(before.width, box[2] + padding), min(before.height, box[3] + padding)]
    else:
        box = None
        crop = [0, 0, before.width, before.height]
    difference = Image.fromarray(np.minimum(delta.astype(np.uint16) * 4, 255).astype(np.uint8))
    panel_w, panel_h = crop[2] - crop[0], crop[3] - crop[1]
    gap, header = 16, 88
    slot_w = max(panel_w, 260)
    montage = Image.new('RGB', (slot_w * 3 + gap * 4, panel_h + header + gap), BACKGROUND)
    draw = ImageDraw.Draw(montage)
    draw.text((gap, 8), f'{name}: {count:,} changed pixels; RGB difference x4', font=font(20), fill=INK)
    detail = f'Original pixel coordinates: {crop}; margin {padding}px; crop at 1:1 resolution.'
    if not count:
        detail = 'NO DIFFERENCE DETECTED. Full frames shown; no substitute image was generated.'
    draw.text((gap, 34), detail, font=font(14), fill=INK)
    for i, (image, label) in enumerate(((before, before_path.name), (after, after_path.name), (difference, 'absolute RGB difference x4'))):
        x = gap + i * (slot_w + gap)
        draw.text((x, 61), label, font=font(14), fill=INK)
        montage.paste(image.crop(tuple(crop)), (x + (slot_w - panel_w) // 2, header))
    montage_name = f'{name}-porownanie.png'
    difference_name = f'{name}-roznica-x4.png'
    montage.save(output / montage_name)
    difference.crop(tuple(crop)).save(output / difference_name)
    signed = b.astype(np.float32) - a.astype(np.float32)
    return dict(name=name, before=before_path.name, after=after_path.name, size=list(before.size),
                changed_pixels=count, changed_percent=round(100 * count / changed.size, 6),
                pixels_delta_gt_8=int((largest > 8).sum()), pixels_delta_gt_24=int((largest > 24).sum()),
                mean_absolute_rgb=float(delta.mean()), p99_max_rgb=float(np.percentile(largest, 99)),
                max_absolute_rgb=int(largest.max()), mean_signed_rgb=signed.mean(axis=(0, 1)).tolist(),
                changed_bbox_xyxy_exclusive=box, crop_xyxy_exclusive=crop, margin_px=padding,
                difference_gain=4, montage=montage_name, difference=difference_name,
                has_difference=bool(count))


def compare_crowns(name, crop, before_path, after_path, frames, output):
    before, after = frames.read(before_path), frames.read(after_path)
    if before.size != after.size:
        raise ValueError(f'Crown pair size mismatch: {before_path} {before.size}, {after_path} {after.size}')
    x0, y0, x1, y1 = crop
    if not (0 <= x0 < x1 <= before.width and 0 <= y0 < y1 <= before.height):
        raise ValueError(f'Crown crop {crop} does not fit source frames {before.size}')
    left, right = before.crop(crop), after.crop(crop)
    gap, header = 16, 88
    montage = Image.new('RGB', (left.width * 2 + gap * 3, left.height + header + gap), BACKGROUND)
    draw = ImageDraw.Draw(montage)
    draw.text((gap, 8), name, font=font(20), fill=INK)
    draw.text((gap, 34), f'Original pixel crop {list(crop)}; left/right at 1:1 resolution.', font=font(14), fill=INK)
    for i, (image, path) in enumerate(((left, before_path), (right, after_path))):
        x = gap + i * (left.width + gap)
        draw.text((x, 61), path.parent.name + '/' + path.name, font=font(14), fill=INK)
        montage.paste(image, (x, header))
    montage.save(output / name)
    delta = np.abs(np.asarray(left).astype(np.int16) - np.asarray(right).astype(np.int16))
    changed = np.any(delta > 0, axis=2)
    return dict(montage=name, before=str(before_path), after=str(after_path),
                before_sha256=frames.records[before_path]['sha256'], after_sha256=frames.records[after_path]['sha256'],
                size=list(before.size), crop_xyxy_exclusive=list(crop), scale=1,
                changed_pixels=int(changed.sum()), changed_percent=round(float(changed.mean()) * 100, 6),
                mean_absolute_rgb=float(delta.mean()), max_absolute_rgb=int(delta.max()))


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('--source', type=Path, default=EVIDENCE / 'qa/po-efekty')
    parser.add_argument('--before', type=Path, default=EVIDENCE / 'qa/przed', help='Baseline directory containing ogrod.png for fixed crown comparisons.')
    parser.add_argument('--out', type=Path, default=EVIDENCE / 'qa/porownania-efekty')
    parser.add_argument('--expected-count', type=int, default=27, help='Require this many source PNGs (default: 27).')
    parser.add_argument('--margin', type=int, default=24, help='Crop margin around every changed pixel (default: 24px).')
    parser.add_argument('--overwrite', action='store_true', help='Explicitly allow replacing generated output files.')
    args = parser.parse_args()
    source, before_dir, output = args.source.resolve(), args.before.resolve(), args.out.resolve()
    if not source.is_dir():
        parser.error(f'Source directory does not exist: {source}')
    if output == source or source in output.parents or output == before_dir or before_dir in output.parents:
        parser.error('Output must be separate from source and baseline frame directories.')
    if args.margin < 0 or args.expected_count < 1:
        parser.error('Margin must be non-negative; expected count must be positive.')
    if output.exists() and not args.overwrite:
        parser.error(f'Output already exists: {output}. Choose another --out or explicitly use --overwrite.')
    if output.exists() and not output.is_dir():
        parser.error(f'Output is not a directory: {output}')
    paths = sorted(source.glob('*.png'), key=lambda p: p.name)
    if len(paths) != args.expected_count:
        parser.error(f'Incomplete/unexpected export: {len(paths)} PNGs, expected {args.expected_count}.')
    missing = [name for _, before, after in PAIRS for name in (before, after) if not (source / name).is_file()]
    if missing:
        parser.error('Missing comparison frames: ' + ', '.join(missing))
    before_garden, after_garden = before_dir / 'ogrod.png', source / 'ogrod.png'
    for path in (before_garden, after_garden):
        if not path.is_file():
            parser.error(f'Missing crown-comparison source: {path}')
    frames = Frames(paths + [before_garden])
    output.mkdir(parents=True, exist_ok=True)
    contact_sheet(paths, frames, output / 'contact-sheet.png')
    pairs = [compare_pair(name, source / before, source / after, frames, output, args.margin) for name, before, after in PAIRS]
    crowns = [compare_crowns(name, crop, before_garden, after_garden, frames, output) for name, crop in CROWN_CROPS]
    frames.verify()
    report = dict(version=1, kind='Derived comparison of real Unity PNGs; no synthetic frames or retouching.',
                  source=str(source), output=str(output), source_png_count=len(paths),
                  contact_sheet='contact-sheet.png', all_pairs_have_differences=all(p['has_difference'] for p in pairs),
                  metric_definition='Absolute per-channel RGB differences on original-size frames; bbox includes every pixel with any channel delta > 0.',
                  inputs=[dict(file=path.name, **frames.records[path]) for path in paths], pairs=pairs,
                  before_source=str(before_dir), crown_comparisons=crowns)
    (output / 'metryki.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8', newline='\r\n')
    print(f'QA frames: {len(paths)} PNGs, {len(pairs)} pairs -> {output}')
    for pair in pairs:
        print(f"  {pair['name']}: {pair['changed_pixels']} pixels ({pair['changed_percent']}%), max RGB {pair['max_absolute_rgb']}")
    for crown in crowns:
        print(f"  {crown['montage']}: crop {crown['crop_xyxy_exclusive']}, {crown['changed_pixels']} changed pixels")
    if not report['all_pairs_have_differences']:
        print('ATTENTION: at least one pair has no pixel differences; inspect metryki.json.')


if __name__ == '__main__':
    main()
