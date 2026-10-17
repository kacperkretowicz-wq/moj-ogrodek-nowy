"""Szybki schemat kompozycji r17 (strefy, ścieżki, strumień) — tylko do pracy."""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).parent))
import design as D

W, H = 1080, 2340
x0, y0, x1, y1 = D.FRAME
k = W / (x1 - x0)


def px(p):
    return ((p[0] - x0) * k, (y1 - p[1]) * k)


def main(out):
    im = Image.new('RGB', (W, H), (60, 110, 60))
    d = ImageDraw.Draw(im)
    font = ImageFont.load_default()
    river = D.river_curve()
    d.line([px(p) for p in river], fill=(70, 150, 220), width=int(D.RIVER_W * k))
    d.ellipse([px((D.POND['c'][0] - D.POND['rx'], D.POND['c'][1] + D.POND['ry'])),
               px((D.POND['c'][0] + D.POND['rx'], D.POND['c'][1] - D.POND['ry']))], fill=(70, 150, 220))
    for z in D.ZONES:
        d.polygon([px(p) for p in D.zone_outline(z)], fill=(150, 200, 100), outline=(30, 60, 30))
    core = [(0, 0), (10, -5), (0, -10), (-10, -5)]
    d.polygon([px(p) for p in core], outline=(120, 70, 30), width=3)
    for p in D.PATHS:
        d.line([px(q) for q in D.path_curve(p)], fill=(222, 170, 105), width=int(p['w'] * k), joint='curve')
    d.line([px(D.BRIDGE['a']), px(D.BRIDGE['b'])], fill=(150, 95, 50), width=int(D.BRIDGE['width'] * k))
    for z in D.ZONES:
        label = f"{z['nazwa']}" + (f" [{z['poziom']}]" if z.get('poziom') else '')
        d.text(px(z['c']), label, fill=(20, 20, 20), font=font, anchor='mm')
    for e in D.EXITS:
        d.text(px(e['at']), '>> ' + e['nazwa'], fill=(255, 255, 255), font=font, anchor='mm')
    for g, p in D.GATES.items():
        d.ellipse([px((p[0] - .4, p[1] + .4)), px((p[0] + .4, p[1] - .4))], fill=(200, 40, 40))
        d.text(px(p), g, fill=(255, 255, 255), font=font)
    im.save(out)
    print(out)


if __name__ == '__main__':
    main(sys.argv[1])
