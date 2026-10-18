"""Porównania T14: po lewej rzeczywisty kadr gry (PlayMode, Unity 1080x2340), po prawej wzorzec.

python Docs/Evidence/T14/compare/porownaj.py
Wejście: Docs/Evidence/T14/play-final (kadry scenariusza MapaScenariusz), referencje z repo.
Kadry gry nie są retuszowane; obie strony skalowane do tej samej wysokości (LANCZOS) wyłącznie do podglądu.
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[4]
OUT = Path(__file__).resolve().parent
GRA = ROOT / 'Docs/Evidence/T14/play-final'
JS = ROOT / 'Docs/Plan/Referencje/js-top1/storybook-stall-house-2026-10-06'
R04 = ROOT / 'ArtDirection/References/Gemini_Generated_Image_ulo2bqulo2bqulo2.jfif'
A03 = ROOT / 'Docs/Plan/ikony-i-assety-do-uzycia/59721660a7acf0085e11c0ff9e1bf3d3cf36eca863975cf0712cd95c7befa124.png'
INBOX = ROOT / 'Assets/ImportedEmber'
H = 1400


def font(rozmiar):
    zrodlo = ROOT / 'Assets/Fonts/Baloo2-Bold.ttf'
    return ImageFont.truetype(str(zrodlo), rozmiar) if zrodlo.is_file() else ImageFont.load_default(size=rozmiar)


def wysokosc(im, h=H):
    return im.resize((max(1, round(im.width * h / im.height)), h), Image.Resampling.LANCZOS)


def para(lewy, prawy, podpis_l, podpis_p, nazwa, tytul):
    l, p = wysokosc(lewy.convert('RGB')), wysokosc(prawy.convert('RGB'))
    naglowek, margines = 120, 24
    out = Image.new('RGB', (l.width + p.width + 3 * margines, H + naglowek + margines), (246, 243, 236))
    d = ImageDraw.Draw(out)
    d.text((margines, 14), tytul, font=font(34), fill=(58, 40, 30))
    d.text((margines, 64), podpis_l, font=font(24), fill=(90, 70, 55))
    d.text((2 * margines + l.width, 64), podpis_p, font=font(24), fill=(90, 70, 55))
    out.paste(l, (margines, naglowek))
    out.paste(p, (2 * margines + l.width, naglowek))
    out.save(OUT / nazwa)
    return nazwa


def r04_panel4():
    im = Image.open(R04).convert('RGB')
    return im.crop((im.width // 2, im.height // 2, im.width, im.height))


def oryginaly():
    pliki = ['Inbox/Buildings/w7-stall-l1_2x-bb7962b32ad1.png', 'a5-basia-whole.png',
             'Inbox/Props/a2-04-deciduous_2x-0de1097e5e64.png', 'Inbox/Props/a2-04-fence_2x-096d3c46cfdf.png',
             'Inbox/Props/a2-04-flowering_2x-5eea8df187be.png', 'Inbox/Props/a2-04-round_2x-3065275b0ba6.png',
             'Inbox/Props/bd-grass-tuft_2x-85b5138d5071.png', 'Inbox/Props/bd-clover_2x-d0b22a47f464.png']
    kafle = []
    for rel in pliki:
        im = Image.open(INBOX / rel).convert('RGBA')
        s = 300 / max(im.size)
        im = im.resize((round(im.width * s), round(im.height * s)), Image.Resampling.LANCZOS)
        k = Image.new('RGBA', (320, 360), (246, 243, 236, 255))
        k.alpha_composite(im, ((320 - im.width) // 2, 300 - im.height))
        ImageDraw.Draw(k).text((8, 318), Path(rel).name.split('_2x')[0].replace('.png', ''), font=font(22), fill=(58, 40, 30))
        kafle.append(k)
    out = Image.new('RGBA', (4 * 320, 2 * 360), (246, 243, 236, 255))
    for i, k in enumerate(kafle):
        out.alpha_composite(k, ((i % 4) * 320, (i // 4) * 360))
    return out


def main():
    oferta = Image.open(GRA / '06d-stragan-oferta.png')
    wyniki = [
        para(oferta, r04_panel4(), 'Gra (Unity 1080x2340)',
             'Wzorzec: R04 panel 4 (bez cen 150/300)',
             'compare-stragan-r04.png', 'T14 · stragan przy furtce vs R04'),
        para(oferta, Image.open(JS / 'after-stragan.png'), 'Gra: partia, liczba, kwota przed sprzedażą',
             'Wzorzec: gra JS, after-stragan',
             'compare-stragan-js.png', 'T14 · panel straganu vs gra JS'),
        para(Image.open(GRA / '06e-stragan-po-sprzedazy.png'), Image.open(JS / 'after-stragan-pusty.png'),
             'Gra: po sprzedaży (pusty koszyk)',
             'Wzorzec: JS, after-stragan-pusty', 'compare-stragan-pusty.png', 'T14 · stan pusty vs gra JS'),
        para(Image.open(GRA / 'proporcje-720x1600-stragan.png'), Image.open(JS / 'after-stragan-320.png'),
             'Gra: 720x1600', 'Wzorzec: JS, after-stragan-320',
             'compare-stragan-waski.png', 'T14 · wąski ekran vs gra JS'),
        para(oferta.crop((0, 0, oferta.width, oferta.height // 2)), oryginaly(),
             'Gra: scena straganu', 'Oryginały A03/Inbox (bez nowych grafik)',
             'compare-stragan-a03.png', 'T14 · sprite’y z A03/Inbox'),
    ]
    print('\n'.join(wyniki))


if __name__ == '__main__':
    main()
