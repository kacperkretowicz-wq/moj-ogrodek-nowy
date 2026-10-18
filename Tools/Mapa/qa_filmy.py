"""Create thumbnail indices and unchanged 1:1 crops of real Unity film frames.

python Tools/Mapa/qa_filmy.py --frames Logs/MapaFilm-20261018
    --output Docs/Evidence/Mapa/qa/filmy-podglad

Sources are read only. An existing output directory is never replaced.
"""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[2]
CLIPS = ('01-kepy-wiatr', '02-npc-nogi-powitanie', '03-sadzenie-pop', '04-panel-zakup')
FRAMES = (0, 12, 24, 36, 55, 75, 89)
PANEL_FRAMES = (15, 40, 60, 80)
SIZE = (1080, 2340)
# Pixel coordinates in PNG files, measured from the top left. No resampling.
CROPS = {
    'panel-miejsca': (0, 380, 1080, 870),
    'dolny-hud': (0, 1850, 1080, 2340),
}


def font(size: int):
    source = ROOT / 'Assets/Fonts/Baloo2-Bold.ttf'
    return ImageFont.truetype(str(source), size) if source.is_file() else ImageFont.load_default(size=size)


def frame_path(source: Path, clip: str, number: int) -> Path:
    return source / clip / f'frame_{number:04}.png'


def validate(source: Path) -> None:
    for clip in CLIPS:
        capture = json.loads((source / clip / 'capture.json').read_text(encoding='utf-8-sig'))
        if (capture['klatki'], capture['fps'], capture['szerokosc'], capture['wysokosc']) != (90, 30, *SIZE):
            raise ValueError(f'{clip}: expected 90 Unity frames, 1080x2340/30 fps')
        if capture.get('blad') or not capture.get('kolejneKlatki'):
            raise ValueError(f'{clip}: source capture reported a failure or discontinuous frames')
        numbers = set(FRAMES) | (set(PANEL_FRAMES) if clip == CLIPS[-1] else set())
        for number in numbers:
            path = frame_path(source, clip, number)
            with Image.open(path) as image:
                if image.size != SIZE:
                    raise ValueError(f'{path}: expected {SIZE}, found {image.size}')
                image.verify()


def build(source: Path, output: Path, npc_crop=(400, 850, 700, 1220)) -> dict:
    if output.exists():
        raise FileExistsError(f'Refusing to replace existing QA output: {output}')
    validate(source)
    output.mkdir(parents=True)
    thumb_width, thumb_height, margin, header, caption = 216, 468, 16, 72, 36
    report = {
        'source_directory': str(source.resolve()),
        'method': 'Thumbnail index of selected real Unity frames. Source PNG files are unchanged; crops retain their original 1:1 pixels.',
        'source_size': SIZE,
        'thumbnail_size': (thumb_width, thumb_height),
        'frame_indices': FRAMES,
        'contact_sheets': [],
        'crops_1_to_1': [],
    }
    for clip in CLIPS:
        sheet = Image.new('RGB', (len(FRAMES) * thumb_width + (len(FRAMES) + 1) * margin,
                                  header + thumb_height + caption + margin), (246, 243, 236))
        draw = ImageDraw.Draw(sheet)
        draw.text((margin, 10), clip + ' | Unity 1080x2340, odtwarzanie nominalne 30 fps', font=font(24), fill=(42, 37, 29))
        draw.text((margin, 41), 'Miniatury przegladowe; pelne klatki pozostaja w Logs. Bez oceny odsluchu.', font=font(17), fill=(83, 74, 61))
        for column, number in enumerate(FRAMES):
            with Image.open(frame_path(source, clip, number)) as original:
                thumbnail = original.convert('RGB').resize((thumb_width, thumb_height), Image.Resampling.LANCZOS)
            x = margin + column * (thumb_width + margin)
            sheet.paste(thumbnail, (x, header))
            draw.text((x, header + thumb_height + 4), f'{number:02} / {number / 30:.3f} s', font=font(19), fill=(42, 37, 29))
        target = output / f'{clip}-indeks.png'
        sheet.save(target)
        report['contact_sheets'].append(target.name)
    for number in PANEL_FRAMES:
        path = frame_path(source, CLIPS[-1], number)
        with Image.open(path) as original:
            for name, box in CROPS.items():
                target = output / f'04-{name}-{number:02}-1to1.png'
                original.crop(box).save(target)
                report['crops_1_to_1'].append({'file': target.name, 'source': str(path.resolve()), 'frame': number, 'box': box, 'scale': 1})
    # Measured on real 1080x2340 captures. Keep the complete NPC, including feet.
    details = (
        (CLIPS[0], (0, 6, 16), (350, 940, 750, 1460), '01-kepa-szczyty-1to1.png'),
        (CLIPS[1], (0, 12, 36, 55, 75, 89), npc_crop, '02-nogi-1to1.png'),
        (CLIPS[3], (42, 48), (140, 180, 940, 1100), '04-monety-42-48-1to1.png'),
    )
    for clip, numbers, box, name in details:
        width, height = box[2] - box[0], box[3] - box[1]
        sheet = Image.new('RGB', (width * len(numbers), height + 32), (246, 243, 236))
        draw = ImageDraw.Draw(sheet)
        for column, number in enumerate(numbers):
            path = frame_path(source, clip, number)
            with Image.open(path) as original:
                sheet.paste(original.crop(box).convert('RGB'), (column * width, 32))
            draw.text((column * width + 4, 4), f'{clip} / {number:02} / 1:1', font=font(16), fill=(42, 37, 29))
            report['crops_1_to_1'].append({
                'file': name, 'source': str(path.resolve()), 'frame': number,
                'box': box, 'scale': 1, 'sha256_source': hashlib.sha256(path.read_bytes()).hexdigest(),
            })
        sheet.save(output / name)
    (output / 'indeks.json').write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    return report


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--frames', type=Path, default=ROOT / 'Logs/MapaFilm-20261018')
    parser.add_argument('--output', type=Path, default=ROOT / 'Docs/Evidence/Mapa/qa/filmy-podglad')
    parser.add_argument('--npc-crop', nargs=4, type=int, default=(400, 850, 700, 1220), metavar=('X0', 'Y0', 'X1', 'Y1'),
                        help='1:1 NPC crop, chosen after inspecting this capture; walking positions vary between runs.')
    args = parser.parse_args()
    try:
        x0, y0, x1, y1 = args.npc_crop
        if not (0 <= x0 < x1 <= SIZE[0] and 0 <= y0 < y1 <= SIZE[1]):
            raise ValueError('NPC crop is outside source image bounds')
        report = build(args.frames, args.output, tuple(args.npc_crop))
    except (OSError, ValueError, KeyError) as error:
        parser.exit(1, str(error) + '\n')
    print(f'{args.output}: {len(report["contact_sheets"])} indices, {len(report["crops_1_to_1"])} unchanged 1:1 crops')


if __name__ == '__main__':
    main()
