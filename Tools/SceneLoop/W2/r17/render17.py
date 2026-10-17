"""Podgląd PIL W2 r17 — ta sama geometria co W2FarmGenerator (kotwica, pivot, skala,
cień multiply, sortowanie po Y podstawy). To NIE jest render Unity."""
import math
from functools import lru_cache
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont

from assets17 import ROOT
from geo import project


@lru_cache(maxsize=4096)
def _sprite(path, w, h):
    im = Image.open(ROOT / path).convert('RGBA')
    return im.resize((max(1, w), max(1, h)), Image.Resampling.LANCZOS)


@lru_cache(maxsize=4096)
def _shadow(path, w, h):
    return Image.open(ROOT / path).getchannel('A').resize((max(1, w), max(1, h)), Image.Resampling.LANCZOS)


def anchor_of(o, reg):
    e = reg.get(o.get('rejestr'))
    if e and e.get('kotwica') == 'stopy' and o.get('stopy'):
        return project(o['stopy'])
    return project((o['x'] + o['w'] / 2, o['y'] + o['h'] / 2))


def render(plan, registry, manifest, frame, out_w=1080, out_h=2340, crop=None):
    """frame=(x0,y0,x1,y1) świat; crop=(x0,y0,x1,y1) świat dla zbliżeń."""
    x0, y0, x1, y1 = crop or frame
    k = out_w / (x1 - x0)
    out_h = int(round((y1 - y0) * k)) if crop else out_h
    reg = {e['id']: e for e in registry['assety']}

    def xy(w):
        return ((w[0] - x0) * k, (y1 - w[1]) * k)

    image = Image.new('RGBA', (out_w, out_h), (120, 170, 90, 255))

    def stamp_surface(spec):
        cx, cy = spec['center']
        sw, sh = spec['size_u']
        src = Image.open(ROOT / spec['asset']).convert('RGBA')
        # wytnij tylko widoczny fragment (szybciej przy zbliżeniach)
        sx0, sy1 = cx - sw / 2, cy + sh / 2
        ppu = src.width / sw
        left = (x0 - sx0) * ppu
        top = (sy1 - y1) * ppu
        right = (x1 - sx0) * ppu
        bottom = (sy1 - y0) * ppu
        part = src.crop((round(left), round(top), round(right), round(bottom)))
        part = part.resize((out_w, out_h), Image.Resampling.LANCZOS)
        image.alpha_composite(part)

    stamp_surface(manifest['ground'])
    stamp_surface(manifest['roads'])
    objects = plan['layout_ogrodu']['obiekty']
    visible = [o for o in objects if o['typ'] not in ('granica', 'odblokowanie', 'roslina') and o.get('rysuj', True)]
    margin = 6
    # Cienie (multiply) pod wszystkimi obiektami.
    for o in visible:
        e = reg.get(o['rejestr'])
        s = manifest['shadows'].get(e['id']) if e else None
        if not s:
            continue
        ax, ay = anchor_of(o, reg)
        cx, cy = ax + s['center'][0], ay + s['center'][1]
        sw, sh = s['size_u']
        if cx + sw < x0 - margin or cx - sw > x1 + margin or cy + sh < y0 - margin or cy - sh > y1 + margin:
            continue
        w, h = max(1, round(sw * k)), max(1, round(sh * k))
        mask = _shadow(s['asset'], w, h)
        px_, py_ = xy((cx, cy))
        bx, by = round(px_ - w / 2), round(py_ - h / 2)
        clip = (max(0, bx), max(0, by), min(out_w, bx + w), min(out_h, by + h))
        if clip[2] <= clip[0] or clip[3] <= clip[1]:
            continue
        m = mask.crop((clip[0] - bx, clip[1] - by, clip[2] - bx, clip[3] - by)).point(lambda v: int(v * .95))
        crop_ = image.crop(clip)
        dark = ImageChops.multiply(crop_, Image.new('RGBA', crop_.size, (161, 158, 176, 255)))
        image.paste(Image.composite(dark, crop_, m), clip)
    # Obiekty od najdalszych (wyższe Y świata) do najbliższych.
    order = sorted(visible, key=lambda o: (-anchor_of(o, reg)[1], o['id']))
    numbers = manifest.get('level_numbers', {})
    for o in order:
        e = reg.get(o['rejestr'])
        if not e:
            continue
        ax, ay = anchor_of(o, reg)
        bx0, by0, bx1, by1 = e['alfa_px']
        upp = e['skala']['wzgledem_domu'] * 4.4 / (bx1 - bx0 + 1)
        sw, sh = e['rozmiar_px']
        if ax + sw * upp < x0 - margin or ax - sw * upp > x1 + margin or ay + sh * upp < y0 - margin or ay - sh * upp > y1 + margin:
            continue
        layers = o.get('warstwy_sprite') or ([o['ziemia']] if o.get('ziemia') else []) + [e['sprite']]
        px_, py_ = xy((ax, ay))
        for path in layers:
            src_w, src_h = Image.open(ROOT / path).size
            w, h = round(src_w * upp * k), round(src_h * upp * k)
            im = _sprite(path, w, h)
            box = (round(px_ - e['pivot'][0] * w), round(py_ - (1 - e['pivot'][1]) * h))
            image.alpha_composite(im, box)
        lvl = None
        if o.get('rola_slotu') in ('tabliczka_lock_sign', 'tabliczka_targu', 'tabliczka_pary', 'tabliczka_budynku'):
            lvl = o.get('poziom_tabliczki')
            if o.get('tekst_tabliczki') == 'Wkrótce':
                lvl = 'wkrotce'
        if lvl is not None and str(lvl) in numbers:
            w, h = round(sw * upp * k), round(sh * upp * k)
            im = _sprite(numbers[str(lvl)]['asset'], w, h)
            box = (round(px_ - e['pivot'][0] * w), round(py_ - (1 - e['pivot'][1]) * h))
            image.alpha_composite(im, box)
    return image
