"""Wycinek zdjęcia mapy x4 z linijką do pomiaru wysokości obiektów (1 px zdjęcia = 0,01 j. świata).

Użycie: python .claude/skills/ogrodek-skala-assetow/linijka.py <katalog_wyjscia> nazwa.png:x0,y0,x1,y1 [...]
Współrzędne w pikselach zdjęcia 1× (941×1672). Kreski na lewej i górnej krawędzi co 5 px zdjęcia (0,05 j.),
dłuższe co 10 px (0,1 j.). Wycinek ma rozdzielczość x4 (1 j. = 400 px).
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

Image.MAX_IMAGE_PIXELS = None
REPO = Path(__file__).resolve().parents[3]
WZORZEC = REPO / 'ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy_ai_x4.png'


def main(argv):
    if len(argv) < 2:
        print(__doc__)
        return 2
    wyjscie = Path(argv[0])
    wyjscie.mkdir(parents=True, exist_ok=True)
    im = Image.open(WZORZEC).convert('RGB')
    for spec in argv[1:]:
        nazwa, xy = spec.split(':')
        x0, y0, x1, y1 = map(int, xy.split(','))
        c = im.crop((x0 * 4, y0 * 4, x1 * 4, y1 * 4))
        d = ImageDraw.Draw(c)
        for y in range(0, c.size[1], 20):
            d.line([(0, y), (8 if y % 40 else 18, y)], fill=(255, 0, 0), width=2)
        for x in range(0, c.size[0], 20):
            d.line([(x, 0), (x, 8 if x % 40 else 18)], fill=(255, 0, 0), width=2)
        c.save(wyjscie / nazwa)
        print(wyjscie / nazwa)
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
