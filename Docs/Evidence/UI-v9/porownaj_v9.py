#!/usr/bin/env python3
"""Przed / po / wzorzec (19.10.2026): kadr PlayMode z 18.10 (UI-R04/play-final), nowy kadr (UI-v9/play)
i panel wzorca, ta sama wysokość. Użycie z katalogu repo: python Docs/Evidence/UI-v9/porownaj_v9.py
"""
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
REF = ROOT / 'ArtDirection/References'
R04 = REF / 'Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif'
R07 = REF / 'Gemini_Generated_Image_yz0swzyz0swzyz0s.jfif'
R01 = REF / 'ui_kawaii_dialogue_1791276325973.jpg'
CWIARTKI = {1: (0, 0, 768, 1403), 2: (768, 0, 1536, 1403), 3: (0, 1403, 768, 2806), 4: (768, 1403, 1536, 2806)}
PRZED = ROOT / 'Docs/Evidence/UI-R04/play-final'
PO = Path(__file__).resolve().parent / 'play'
WYS = 1400

PARY = {
    'compare-hud-pasek': ('01-start', '01-start', ('R04 panel 4 (pasek: gwiazda, monety, kropla, okrągła)', R04, 4)),
    'compare-koszyk': ('06c-wskazanie-straganu', '06c-wskazanie-straganu', ('R07 panel 1 (arkusz)', R07, 1)),
    'compare-stragan-kup': ('06g-stragan-kup', '06g-stragan-kup', ('R04 panel 4 (paczki bez ramki)', R04, 4)),
    'compare-ustawienia': ('10b-ustawienia-dzwiek-wibracje', '10c-ustawienia-okienko', ('R07 panel 1 (arkusz, przycisk)', R07, 1)),
    'compare-720x1600': ('proporcje-720x1600-ogrod', 'proporcje-720x1600-ogrod', ('R01', R01, None)),
}


def kafel(img, podpis):
    img = img.resize((round(img.width * WYS / img.height), WYS), Image.LANCZOS)
    out = Image.new('RGB', (img.width, WYS + 36), (255, 255, 255))
    out.paste(img, (0, 36))
    ImageDraw.Draw(out).text((8, 10), podpis, fill=(0, 0, 0))
    return out


def main():
    out = Path(__file__).resolve().parent / 'compare'
    out.mkdir(exist_ok=True)
    for nazwa, (przed, po, (opis, plik, cw)) in PARY.items():
        if not (PRZED / f'{przed}.png').exists() or not (PO / f'{po}.png').exists():
            print('brak kadru', nazwa)
            continue
        wz = Image.open(plik).convert('RGB')
        wz = wz.crop(CWIARTKI[cw]) if cw else wz
        k = [kafel(Image.open(PRZED / f'{przed}.png').convert('RGB'), 'PRZED 18.10: ' + przed),
             kafel(Image.open(PO / f'{po}.png').convert('RGB'), 'PO 19.10: ' + po), kafel(wz, opis)]
        W = sum(x.width for x in k) + 24
        im = Image.new('RGB', (W, WYS + 36), (255, 255, 255))
        x = 0
        for kk in k:
            im.paste(kk, (x, 0))
            x += kk.width + 12
        im.save(out / f'{nazwa}.png')
        print('zapisano', nazwa)


if __name__ == '__main__':
    main()
