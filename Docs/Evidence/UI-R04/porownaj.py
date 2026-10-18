#!/usr/bin/env python3
"""Porównania wyglądu UI (R04/R07/R01): kadr gry po lewej, wzorce po prawej, ta sama wysokość.

    python Docs/Evidence/UI-R04/porownaj.py <katalog kadrów PlayMode> <katalog wyjścia>

Panele R04/R07 to ćwiartki obrazów 1536x2806 (768x1403), R01 cały obraz.
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
REF = ROOT / 'ArtDirection/References'
R04 = REF / 'Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif'
R07 = REF / 'Gemini_Generated_Image_yz0swzyz0swzyz0s.jfif'
R01 = REF / 'ui_kawaii_dialogue_1791276325973.jpg'
CWIARTKI = {1: (0, 0, 768, 1403), 2: (768, 0, 1536, 1403), 3: (0, 1403, 768, 2806), 4: (768, 1403, 1536, 2806)}
WYS = 1400

PARY = {
    'compare-stragan-kup': ('06g-stragan-kup', [('R04 panel 4', R04, 4), ('R07 panel 4 (zakładki)', R07, 4)]),
    'compare-stragan-sprzedaj': ('06d-stragan-oferta', [('R04 panel 4', R04, 4), ('R07 panel 1 (przycisk)', R07, 1)]),
    'compare-hud-ogrod': ('01-start', [('R01', R01, None), ('R04 panel 3', R04, 3)]),
    'compare-podlej-dymek': ('02-sucha-rabata-i-dymek', [('R01 (dymek, dok)', R01, None), ('R04 panel 3 (narzędzia)', R04, 3)]),
    'compare-koszyk': ('06b-wskazanie-koszyka', [('R07 panel 1 (arkusz)', R07, 1), ('R01', R01, None)]),
    'compare-sklep-arkusz': ('10b-ustawienia-dzwiek-wibracje', [('R07 panel 1 (arkusz)', R07, 1), ('R04 panel 4 (karty)', R04, 4)]),
    'compare-halina': ('11-halina', [('R07 panel 3 (sąsiedzi)', R07, 3), ('R01', R01, None)]),
    'compare-panel-miejsca': ('10-panel-miejsca', [('R07 panel 3 (arkusz z X)', R07, 3), ('R07 panel 2 (mapa)', R07, 2)]),
}


def wzorzec(plik, cwiartka):
    img = Image.open(plik).convert('RGB')
    return img.crop(CWIARTKI[cwiartka]) if cwiartka else img


def do_wysokosci(img):
    return img.resize((round(img.width * WYS / img.height), WYS), Image.LANCZOS)


def main():
    kadry, wyj = Path(sys.argv[1]), Path(sys.argv[2])
    wyj.mkdir(parents=True, exist_ok=True)
    for nazwa, (kadr, wzorce) in PARY.items():
        p = kadry / f'{kadr}.png'
        if not p.exists():
            print('brak kadru', p)
            continue
        czesci = [('gra: ' + kadr, do_wysokosci(Image.open(p).convert('RGB')))]
        czesci += [(opis, do_wysokosci(wzorzec(plik, c))) for opis, plik, c in wzorce]
        szer = sum(c.width for _, c in czesci) + 16 * (len(czesci) - 1)
        out = Image.new('RGB', (szer, WYS + 40), (255, 255, 255))
        x = 0
        rys = ImageDraw.Draw(out)
        for opis, c in czesci:
            out.paste(c, (x, 40))
            rys.text((x + 8, 12), opis, fill=(60, 40, 30))
            x += c.width + 16
        out.save(wyj / f'{nazwa}.png', optimize=True)
        print(nazwa, out.size)


if __name__ == '__main__':
    main()
