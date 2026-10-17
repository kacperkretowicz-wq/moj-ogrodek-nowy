#!/usr/bin/env python3
"""Podgląd ekranu gracza z UI jak MapaRoot (1080x2340): kapsuła stopnia, przycisk kadru,
złota kropka nad tabliczką dostępnego miejsca, panel po dotknięciu (opcjonalnie)."""
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

from common import ART, EVIDENCE, ROOT, load_json

KREM = (250, 242, 222, 248)
BRAZ = (92, 61, 46, 255)
FONT = str(ROOT / 'Assets/Fonts/Baloo2-Bold.ttf')


def pill(d, box, r=28):
    d.rounded_rectangle(box, r, fill=(163, 115, 69, 255))
    x0, y0, x1, y1 = box
    d.rounded_rectangle((x0 + 4, y0 + 4, x1 - 4, y1 - 4), r - 4, fill=KREM)


def ekran(tlo_path, kadr_world, out, poziom=1, panel=None):
    u = load_json(ART / 'mapa_uklad.json')
    im = Image.open(tlo_path).convert('RGBA')
    W, H = im.size
    # świat -> ekran dla kadru
    cx, cy, size = kadr_world
    hw = size * W / H
    sx = lambda x: (x - (cx - hw)) / (2 * hw) * W
    sy = lambda y: ((cy + size) - y) / (2 * size) * H
    over = Image.new('RGBA', im.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(over)
    f42, f40, f46, f36, f30 = (ImageFont.truetype(FONT, s) for s in (42, 40, 46, 36, 30))
    # kropki nad tabliczkami dostępnych miejsc
    for m in u['miejsca']:
        if m['stopien'] <= 0 or poziom < m['stopien'] or not m['tabliczka']:
            continue
        o = next(o for o in u['obiekty'] if o['id'] == m['tabliczka'])
        box = next(s for s in load_json(ROOT / 'Library/MapaWork/uklad.json')['sprite'] if s['id'] == o['id'])['box_zdjecie']
        x = sx((box[2] - 470.5) * 0.01 - 0.04); y = sy((836 - box[1]) * 0.01 + 0.06)
        r = 24 * (W / 1080) * (4.55 / size) * 0.55
        d.ellipse((x - r, y - r, x + r, y + r), fill=BRAZ)
        d.ellipse((x - r + 4, y - r + 4, x + r - 4, y + r - 4), fill=(255, 220, 90, 255))
    pill(d, (W / 2 - 280, 36, W / 2 + 280, 140))
    d.text((W / 2, 88), f'Mój Ogródek · stopień {poziom}', font=f42, fill=BRAZ, anchor='mm')
    pill(d, (W - 336, H - 180, W - 36, H - 40))
    d.text((W - 186, H - 110), 'Mapa', font=f40, fill=BRAZ, anchor='mm')
    if panel:
        x0 = W / 2 - 150 - 330
        pill(d, (x0, H - 370, x0 + 660, H - 40))
        d.text((x0 + 30, H - 340), panel[0], font=f46, fill=BRAZ)
        d.text((x0 + 30, H - 270), panel[1], font=f36, fill=(69, 128, 41, 255))
        d.text((x0 + 30, H - 214), panel[2], font=f30, fill=(115, 87, 66, 255))
        if len(panel) > 3:
            pill(d, (x0 + 660 - 344, H - 136, x0 + 660 - 24, H - 60), 22)
            d.text((x0 + 660 - 184, H - 98), panel[3], font=f36, fill=BRAZ, anchor='mm')
    Image.alpha_composite(im, over).convert('RGB').save(out)


if __name__ == '__main__':
    u = load_json(ART / 'mapa_uklad.json')
    o = u['ogrod']
    size = max(o['h'] / 2, o['w'] / (2 * 1080 / 2340))
    ekran(EVIDENCE / 'ekran-gracza.png', (o['x'] + o['w'] / 2, o['y'] + o['h'] / 2, size), EVIDENCE / 'ekran-gracza-ui.png',
          panel=('Ogród gracza', 'Twój ogród', 'Dom, przybudówka, szopa i 6 rabat z kwiatami.', 'Wejdź do ogrodu'))
    ekran(EVIDENCE / 'mapa-telefon.png', (0, 0, 9.41 / 2 * 2340 / 1080), EVIDENCE / 'mapa-telefon-ui.png')
    a = cv2.imread(str(EVIDENCE / 'ekran-gracza-ui.png')); b = cv2.imread(str(EVIDENCE / 'mapa-telefon-ui.png'))
    both = np.hstack([a, np.full((a.shape[0], 40, 3), 250, np.uint8), b])
    cv2.imwrite(str(EVIDENCE / 'ekran-gracza-i-mapa-ui.png'), cv2.resize(both, (both.shape[1] // 2, both.shape[0] // 2), interpolation=cv2.INTER_AREA))
