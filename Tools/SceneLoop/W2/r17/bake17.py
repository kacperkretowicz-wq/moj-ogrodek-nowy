"""Wypalanie powierzchni W2 r17: łąka z lasem, strumień i staw, ścieżki, most,
pomosty, łódki, cienie kontaktowe i numery poziomów na tabliczkach.

Wszystko powstaje z istniejących tekstur projektu (trawa grass-a/b, żwir
gravel, ścieżka) i prostych kształtów w kolorach stylu (kontur #5c3d2e).
"""
import hashlib
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

import design as D
from assets17 import ROOT
from geo import catmull, resample
from layout17 import MX0, MX1, MY0, MY1

ART = ROOT / 'Assets/Scenes/W2/Generated'
PPU = 40
OUTLINE = (92, 61, 46)
W = int(round((MX1 - MX0) * PPU))
H = int(round((MY1 - MY0) * PPU))


def px(p):
    return ((p[0] - MX0) * PPU, (MY1 - p[1]) * PPU)


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def tile(texture, size, offset=(0, 0)):
    tw, th = texture.size
    out = Image.new(texture.mode, size)
    for y in range(-offset[1] % th - th, size[1], th):
        for x in range(-offset[0] % tw - tw, size[0], tw):
            out.paste(texture, (x, y))
    return out


def noise(size, cells, seed, blur):
    rng = random.Random(seed)
    small = Image.new('L', cells)
    small.putdata([rng.randrange(0, 256) for _ in range(cells[0] * cells[1])])
    return small.resize(size, Image.Resampling.BICUBIC).filter(ImageFilter.GaussianBlur(blur))


def mask_poly(polys, blur=0.0):
    m = Image.new('L', (W, H))
    d = ImageDraw.Draw(m)
    for poly in polys:
        d.polygon([px(p) for p in poly], fill=255)
    return m.filter(ImageFilter.GaussianBlur(blur)) if blur else m


def mask_lines(lines, blur=0.0):
    m = Image.new('L', (W, H))
    d = ImageDraw.Draw(m)
    for line, width in lines:
        pts = [px(p) for p in line]
        wpx = max(1, int(round(width * PPU)))
        d.line(pts, fill=255, width=wpx, joint='curve')
        r = wpx / 2
        for p in (pts[0], pts[-1]):
            d.ellipse((p[0] - r, p[1] - r, p[0] + r, p[1] + r), fill=255)
    return m.filter(ImageFilter.GaussianBlur(blur)) if blur else m


def colour_layer(rgb):
    return Image.new('RGBA', (W, H), rgb + (255,))


def bake_ground(L):
    grass_a = Image.open(ROOT / 'Assets/ImportedEmber/grass-a.png').convert('RGB')
    grass_b = Image.open(ROOT / 'Assets/ImportedEmber/grass-b.png').convert('RGB')
    # Tekstura trawy w skali 8 u na kafel, dwa warianty mieszane szumem (bez widocznego powtórzenia).
    ta = tile(grass_a, (W, H))
    tb = tile(grass_b, (W, H), (97, 151))
    mix = noise((W, H), (24, 48), 'r17-trawa-mix', 18)
    grass = Image.composite(ta, tb, mix)
    # Ton jak na zdjęciu: soczysta, ale nie neonowa zieleń; jasne i ciemne płaty.
    arr = np.asarray(grass).astype(np.float32)
    arr *= np.array([.86, .96, .68], np.float32)
    patch = np.asarray(noise((W, H), (40, 80), 'r17-plamy', 26)).astype(np.float32)[..., None] / 255
    arr *= .9 + .2 * patch
    ground = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).convert('RGBA')
    # Runo leśne: ciemniejsza, chłodniejsza zieleń pod lasem, miękki brzeg.
    clear = Image.fromarray((L.m_clear | L.m_core).astype(np.uint8) * 255).resize((W, H), Image.Resampling.NEAREST)
    clear = clear.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(14))
    forest = ImageChops.invert(clear)
    floor = Image.fromarray(np.clip(np.asarray(ground.convert('RGB')).astype(np.float32) *
                                    np.array([.66, .74, .66]), 0, 255).astype(np.uint8)).convert('RGBA')
    ground = Image.composite(floor, ground, forest)
    # Łąka sąsiadki: cieplejsza, „sianowa” zieleń.
    for poly, rgb in L.surfaces['meadow_tint']:
        m = mask_poly([poly], 10)
        tint = Image.blend(ground, colour_layer(rgb), .28)
        ground = Image.composite(tint, ground, m)
    # Piaszczyste brzegi przy pomostach.
    sand = colour_layer((222, 199, 146))
    sandtex = tile(Image.open(ROOT / 'Assets/ImportedEmber/Inbox/Props/gravel-f74b79cafbed.png').convert('RGBA'), (W, H))
    sand = Image.blend(sand, sandtex, .55)
    for poly in L.surfaces['shore']:
        ground = Image.composite(sand, ground, mask_poly([poly], 6))
    # Wydeptany wybieg na Łące sąsiadki (jak na zdjęciu: piaszczysty prostokąt w zagrodzie).
    dirt = Image.blend(colour_layer((206, 170, 118)), sandtex, .5)
    for poly in L.surfaces.get('dirt', []):
        ground = Image.composite(dirt, ground, mask_poly([poly], 3).point(lambda v: v * .9))
    # Plac targowy: bruk z kostek jak W2 (ciepłe beże), miękki brzeg.
    if L.surfaces['plaza']:
        plaza = mask_poly(L.surfaces['plaza'], 2)
        paving = Image.new('RGBA', (W, H), (216, 194, 143, 255))
        pd = ImageDraw.Draw(paving)
        bb = plaza.getbbox()
        rng = random.Random('r17-bruk')
        s = 15
        for row, y in enumerate(range(bb[1] - s, bb[3] + s, s)):
            for x in range(bb[0] - 2 * s, bb[2] + 2 * s, 2 * s):
                xx = x + (s if row % 2 else 0)
                c = rng.choice([(216, 194, 143), (222, 203, 160), (211, 189, 141), (220, 199, 155)])
                pd.polygon([(xx, y), (xx + s, y + s / 2), (xx, y + s), (xx - s, y + s / 2)], fill=c,
                           outline=(189, 167, 120))
        rim = ImageChops.subtract(plaza.filter(ImageFilter.MaxFilter(5)), plaza)
        ground = Image.composite(paving, ground, plaza)
        ground = Image.composite(colour_layer((150, 122, 82)), ground, rim.point(lambda v: v * .55))
    # Pole: zaorane bruzdy w ciepłym brązie.
    for f in L.surfaces['field_rows']:
        soil = mask_lines([(row, f['width']) for row in f['rows']], 1.2)
        furrow = mask_lines([(row, f['width'] * .35) for row in f['rows']], .8)
        bed = Image.blend(colour_layer((150, 106, 66)), tile(Image.open(ROOT / 'Assets/ImportedEmber/bed-soil-ok.png')
                                                            .convert('RGBA').resize((64, 50)), (W, H)), .35)
        ground = Image.composite(bed, ground, soil)
        ground = Image.composite(colour_layer((118, 80, 50)), ground, furrow.point(lambda v: v * .7))
    ground = bake_water(L, ground)
    # Drobne kwiatki i źdźbła w trawie polan (gęściej przy skrajach), jak na zdjęciu.
    d = ImageDraw.Draw(ground)
    rng = random.Random('r17-kropki')
    clear_np = np.asarray(Image.fromarray((L.m_zones | L.m_core).astype(np.uint8) * 255)
                          .resize((W, H), Image.Resampling.NEAREST))
    water_np = np.asarray(Image.fromarray((L.m_water | L.m_paths).astype(np.uint8) * 255)
                          .resize((W, H), Image.Resampling.NEAREST))
    colours = [(255, 255, 255), (255, 244, 170), (246, 180, 205), (190, 170, 240), (255, 214, 120)]
    for _ in range(11000):
        x, y = rng.randrange(W), rng.randrange(H)
        if water_np[y, x]:
            continue
        if clear_np[y, x]:
            if rng.random() < .45:
                c = rng.choice(colours)
                d.ellipse((x - 1, y - 1, x + 1, y + 1), fill=c)
            else:
                d.line((x - 1, y + 2, x, y - 1, x + 1, y + 2), fill=(118, 160, 70), width=1)
        elif rng.random() < .12:
            d.line((x - 1, y + 1, x, y - 1, x + 1, y + 1), fill=(66, 104, 52), width=1)
    path = ART / 'ground-r17.png'
    ground.convert('RGB').save(path)
    from meta17 import sprite_meta
    sprite_meta(path, PPU, mipmaps=True)
    return {'asset': str(path.relative_to(ROOT)).replace('\\', '/'), 'center': [(MX0 + MX1) / 2, (MY0 + MY1) / 2],
            'size_u': [MX1 - MX0, MY1 - MY0], 'ppu': PPU, 'sha256': sha(path), 'coverage': False,
            'opis': 'łąka (grass-a/b), runo leśne, strumień, staw, brzegi, plac, pole; bez obiektów'}


def bake_water(L, ground):
    river = catmull(D.RIVER, samples=14)
    water = mask_lines([(river, D.RIVER_W)])
    pond = mask_poly([L.pond_poly])
    water = ImageChops.lighter(water, pond)
    soft = water.filter(ImageFilter.GaussianBlur(1.2))
    # Brzeg: wąski pas wilgotnej ziemi i trawy, potem woda.
    bank = soft.filter(ImageFilter.MaxFilter(11)).filter(ImageFilter.GaussianBlur(3))
    ground = Image.composite(colour_layer((112, 128, 70)), ground, bank.point(lambda v: v * .55))
    rim = soft.filter(ImageFilter.MaxFilter(5))
    ground = Image.composite(colour_layer((176, 150, 104)), ground, rim)
    # Woda: głębsza przy brzegach, jaśniejsza w nurcie.
    inner = soft.filter(ImageFilter.MinFilter(9)).filter(ImageFilter.GaussianBlur(10))
    deep = colour_layer((66, 146, 204))
    light = colour_layer((118, 200, 236))
    surface = Image.composite(light, deep, inner)
    d = ImageDraw.Draw(surface)
    rng = random.Random('r17-fale')
    wnp = np.asarray(water)
    for _ in range(2600):
        x, y = rng.randrange(W), rng.randrange(H)
        if wnp[y, x] < 200:
            continue
        l = rng.uniform(4, 11)
        a = rng.uniform(-.35, .35)
        c = (236, 248, 252) if rng.random() < .6 else (176, 226, 246)
        d.line((x - l * math.cos(a), y - l * math.sin(a) * .4, x + l * math.cos(a), y + l * math.sin(a) * .4),
               fill=c, width=2)
    # Liście lilii na stawie przystani.
    for (lx, ly) in L.surfaces['lilies']:
        cx, cy = px((lx, ly))
        r = rng.uniform(7, 10)
        d.pieslice((cx - r, cy - r * .62, cx + r, cy + r * .62), 30, 330, fill=(98, 164, 86), outline=OUTLINE)
        if rng.random() < .6:
            d.ellipse((cx - 3, cy - 4, cx + 3, cy + 1), fill=(246, 180, 205), outline=OUTLINE)
    ground = Image.composite(surface, ground, soft)
    edge = ImageChops.subtract(soft, soft.filter(ImageFilter.MinFilter(3)))
    ground = Image.composite(colour_layer(OUTLINE), ground, edge.point(lambda v: v * .45))
    return ground


def plank_strip(d, a, b, width, colours, outline=OUTLINE, plank=.32, posts=False, rails=False):
    """Deski w poprzek osi a→b (świat); kontur stylu; słupki/poręcze opcjonalnie."""
    ax, ay = a
    bx, by = b
    length = math.dist(a, b)
    ux, uy = (bx - ax) / length, (by - ay) / length
    nx, ny = -uy, ux
    n = max(2, int(length / plank))
    rng = random.Random(f'deski{a}{b}')
    hw = width / 2
    for i in range(n):
        t0, t1 = i / n, (i + 1) / n
        p0 = (ax + ux * length * t0, ay + uy * length * t0)
        p1 = (ax + ux * length * t1, ay + uy * length * t1)
        jag = rng.uniform(-.03, .03)
        quad = [(p0[0] + nx * (hw + jag), p0[1] + ny * (hw + jag)), (p1[0] + nx * hw, p1[1] + ny * hw),
                (p1[0] - nx * hw, p1[1] - ny * hw), (p0[0] - nx * (hw - jag), p0[1] - ny * (hw - jag))]
        d.polygon([px(q) for q in quad], fill=rng.choice(colours), outline=outline)
    # Cień pod spodem (dół krawędzi) i jaśniejsza krawędź górna.
    d.line([px((ax - nx * hw, ay - ny * hw - .03)), px((bx - nx * hw, by - ny * hw - .03))], fill=outline, width=3)
    if rails:
        for s in (1, -1):
            base = [(ax + nx * hw * s, ay + ny * hw * s), (bx + nx * hw * s, by + ny * hw * s)]
            for k in range(0, 5):
                t = k / 4
                p = (base[0][0] + (base[1][0] - base[0][0]) * t, base[0][1] + (base[1][1] - base[0][1]) * t)
                x, y = px(p)
                d.rectangle((x - 2, y - 13, x + 2, y), fill=(150, 98, 58), outline=outline)
            x0, y0 = px(base[0])
            x1, y1 = px(base[1])
            d.line((x0, y0 - 11, x1, y1 - 11), fill=(176, 118, 68), width=4)
            d.line((x0, y0 - 13, x1, y1 - 13), fill=outline, width=1)
    if posts:
        for t in (.15, .55, .95):
            p = (ax + ux * length * t, ay + uy * length * t)
            for s in (1, -1):
                q = (p[0] + nx * hw * s, p[1] + ny * hw * s)
                x, y = px(q)
                d.rectangle((x - 2.5, y - 3, x + 2.5, y + 6), fill=(124, 82, 52), outline=outline)


def boat(d, c, ang, scale):
    """Łódka wiosłowa w stylu assetów (obrys #5c3d2e, ciepłe drewno)."""
    a = math.radians(ang)
    ca, sa = math.cos(a), math.sin(a)
    L_, Wd = 1.5 * scale, .62 * scale

    def P(u, v):
        return px((c[0] + u * ca - v * sa, c[1] + u * sa * .55 + v * ca * .55))
    hull = [P(-L_ / 2, 0), P(-L_ * .32, Wd / 2), P(L_ * .3, Wd / 2), P(L_ / 2, 0), P(L_ * .3, -Wd / 2),
            P(-L_ * .32, -Wd / 2)]
    d.polygon(hull, fill=(176, 108, 60), outline=OUTLINE)
    inner = [P(-L_ * .4, 0), P(-L_ * .26, Wd * .33), P(L_ * .26, Wd * .33), P(L_ * .4, 0), P(L_ * .26, -Wd * .33),
             P(-L_ * .26, -Wd * .33)]
    d.polygon(inner, fill=(214, 160, 98), outline=OUTLINE)
    for u in (-.18, .12):
        d.line([P(L_ * u, Wd * .33), P(L_ * u, -Wd * .33)], fill=(150, 92, 52), width=3)
    d.line([P(-L_ * .1, Wd * .5), P(L_ * .25, Wd * .95)], fill=(150, 98, 58), width=3)


def bake_roads(L):
    lines = [(pv['line'], pv['w']) for pv in L.paths_visual]
    # Ścieżki ogrodu W1 (schodkowe w kratkach) — węższe, ta sama nawierzchnia.
    from geo import project as _pr
    for cp in getattr(L, 'core_paths', []):
        lines.append(([_pr(q) for q in cp['punkty']], .5))
    # Odnogi dojść do budynków (poza brukiem placu targowego, który sam jest nawierzchnią).
    from geo import point_in_poly as _pip
    for sp in getattr(L, 'spurs', []):
        pts = [_pr(q) for q in sp['punkty']]
        mid = pts[len(pts) // 2]
        if any(_pip(mid, poly) for poly in L.surfaces['plaza']):
            continue
        lines.append((pts, .62))
    base = mask_lines(lines)
    soft = base.filter(ImageFilter.GaussianBlur(1.1))
    gravel = Image.open(ROOT / 'Assets/ImportedEmber/Inbox/Props/gravel-f74b79cafbed.png').convert('RGB')
    tex = tile(gravel, (W, H))
    arr = np.asarray(tex).astype(np.float32)
    # Ciepła, pomarańczowo-piaskowa ścieżka jak na zdjęciu.
    arr = arr * np.array([1.02, .84, .60], np.float32) + np.array([14, 4, -6], np.float32)
    centre = np.asarray(base.filter(ImageFilter.MinFilter(15)).filter(ImageFilter.GaussianBlur(8))).astype(np.float32)[..., None] / 255
    arr = arr * (.9 + .14 * centre)
    road = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).convert('RGBA')
    rim = ImageChops.subtract(soft, soft.filter(ImageFilter.MinFilter(5)))
    road = Image.composite(colour_layer((150, 98, 58)), road, rim.point(lambda v: min(255, v * 2.2)))
    d = ImageDraw.Draw(road)
    rng = random.Random('r17-kamyki')
    bnp = np.asarray(base)
    for _ in range(2200):
        x, y = rng.randrange(W), rng.randrange(H)
        if bnp[y, x] < 255:
            continue
        r = rng.uniform(1.2, 2.6)
        d.ellipse((x - r, y - r * .7, x + r, y + r * .7), fill=rng.choice([(196, 172, 140), (214, 196, 168),
                                                                            (178, 150, 116)]), outline=(150, 120, 90))
    road.putalpha(soft)
    # Most, pomosty i łódki (nad wodą, pod obiektami).
    deck = Image.new('RGBA', (W, H))
    dd = ImageDraw.Draw(deck)
    plank_colours = [(196, 138, 82), (186, 128, 74), (204, 148, 90), (178, 122, 70)]
    plank_strip(dd, D.BRIDGE['a'], D.BRIDGE['b'], D.BRIDGE['width'], plank_colours, rails=True)
    for dock in L.surfaces['docks']:
        plank_strip(dd, dock['a'], dock['b'], dock['w'], plank_colours, posts=dock.get('posts'))
    for b in L.surfaces['boats']:
        boat(dd, b['c'], b['ang'], b['scale'])
    road = Image.alpha_composite(road, deck)
    path = ART / 'roads-r17.png'
    road.save(path)
    from meta17 import sprite_meta
    sprite_meta(path, PPU, mipmaps=True)
    return {'asset': str(path.relative_to(ROOT)).replace('\\', '/'), 'center': [(MX0 + MX1) / 2, (MY0 + MY1) / 2],
            'size_u': [MX1 - MX0, MY1 - MY0], 'ppu': PPU, 'sha256': sha(path),
            'geometry': 'wizualne krzywe ścieżek r17; osie logiczne w planie przebiegają w ich wnętrzu',
            'most': D.BRIDGE, 'pomosty': L.surfaces['docks'], 'lodki': L.surfaces['boats']}


TREE_FAMILIES = ('tree',)
FLAT_FAMILIES = ('flat', 'flower')


def bake_shadows(L, used):
    """Cień kontaktowy z rzeczywistej dolnej krawędzi alfy (jak W2), kierunek prawo–dół."""
    result = {}
    for rid in sorted(used):
        e = L.registry[rid]
        fam = e.get('rodzina_r17') or e.get('rodzina_r14') or 'object'
        w, h = e['rozmiar_px']
        x0, y0, x1, y1 = e['alfa_px']
        upp = e['skala'].get('wzgledem_domu', 1) * 4.4 / (x1 - x0 + 1)
        vh = (y1 - y0 + 1) * upp
        alpha = Image.open(ROOT / e['sprite']).convert('RGBA').getchannel('A')
        a = alpha.load()
        profile = []
        for x in range(x0, x1 + 1):
            ys = [y for y in range(y1, y0 - 1, -1) if a[x, y] >= 128]
            if not ys:
                continue
            y = ys[0]
            if fam == 'tree' and y < y1 - (y1 - y0) * .12:
                continue
            profile.append(((x + .5 - e['pivot'][0] * w) * upp, (h - y - 1 - e['pivot'][1] * h) * upp))
        if not profile:
            continue
        lowest = min(y for _, y in profile)
        bottom = [x for x, y in profile if y <= lowest + 2 * upp]
        mid = sum(bottom) / len(bottom)
        contact = list(min(profile, key=lambda q: abs(q[0] - mid) if q[1] <= lowest + upp else math.inf))
        flat = fam in FLAT_FAMILIES or rid in ('w2-9', 'w2-25', 'w2-24', 'w2-21')
        k = .025 if flat else (.30 if fam == 'tree' else .22)
        cast = (vh * k, -vh * k * .35)
        pad = .09 if fam != 'tree' else .22
        left = min(x for x, _ in profile) - pad
        right = max(x for x, _ in profile) + cast[0] + pad
        bot = min(y for _, y in profile) + cast[1] - pad
        top = max(y for _, y in profile) + pad
        scale = 128 / (right - left)
        size = (128, max(16, math.ceil((top - bot) * scale)))
        bot = top - size[1] / scale
        im = Image.new('L', size)
        d = ImageDraw.Draw(im)

        def pp(q):
            return ((q[0] - left) * scale, (top - q[1]) * scale)
        width = max(2, round((.05 if fam == 'tree' else .035) * scale))
        for q in profile:
            d.line([pp(q), pp((q[0] + cast[0], q[1] + cast[1]))], fill=150, width=width)
        if fam == 'tree':
            # Miękka plama pod koroną (jak na zdjęciu: ciemne runo przy pniu).
            cx, cy = pp((contact[0] + cast[0] * .55, contact[1] + cast[1] * .4))
            rx = (x1 - x0) * upp * .34 * scale
            d.ellipse((cx - rx, cy - rx * .32, cx + rx, cy + rx * .32), fill=120)
        im = im.filter(ImageFilter.GaussianBlur(max(.6, (.05 if fam == 'tree' else .025) * scale)))
        d = ImageDraw.Draw(im)
        for q in profile:
            x, y = pp(q)
            d.ellipse((x - 1, y - 1, x + 1, y + 1), fill=255)
        rgba = Image.new('RGBA', size, (255, 255, 255))
        rgba.putalpha(im)
        path = ART / f'shadow-{rid}.png'
        rgba.save(path)
        from meta17 import sprite_meta
        sprite_meta(path, scale)
        result[rid] = {'asset': str(path.relative_to(ROOT)).replace('\\', '/'),
                       'center': [(left + right) / 2, (bot + top) / 2], 'size_u': [right - left, top - bot],
                       'contact': contact, 'profile_samples': len(profile), 'cast': list(cast), 'height_u': vh,
                       'grounded': True, 'contact_alpha_min': 128, 'flat': flat, 'darkening': .38,
                       'multiply_rgb': [.63, .62, .69], 'source': e['sprite'], 'sha256': sha(path), 'ppu': scale}
    return result


def bake_level_numbers(levels):
    font_path = ROOT / 'Assets/Fonts/Baloo2-Bold.ttf'
    out = {}
    for level in sorted(levels, key=lambda v: (isinstance(v, str), v)):
        text = 'Wkrótce' if level == 'wkrotce' else str(level)
        size = 110 if text.isdigit() else 70
        font = ImageFont.truetype(str(font_path), size)
        glyph = Image.new('RGBA', (420, 200))
        ImageDraw.Draw(glyph).text((12, 12), text, font=font, fill='#5C3D2E')
        glyph = glyph.crop(glyph.getbbox())
        target_h = 70 if text.isdigit() else 44
        glyph = glyph.resize((round(glyph.width * target_h / glyph.height), target_h), Image.Resampling.LANCZOS)
        glyph = glyph.rotate(-math.degrees(math.atan(.5)), resample=Image.Resampling.BICUBIC, expand=True)
        image = Image.new('RGBA', (512, 512))
        centre = (278, 278) if text.isdigit() else (262, 268)
        image.alpha_composite(glyph, (centre[0] - glyph.width // 2, centre[1] - glyph.height // 2))
        name = f'level-{level}.png'
        path = ART / name
        image.save(path)
        from meta17 import sprite_meta
        sprite_meta(path, 100, (0.43359375, 0.0625))
        out[str(level)] = {'asset': str(path.relative_to(ROOT)).replace('\\', '/'), 'sha256': sha(path),
                           'alpha_bbox_px': list(image.getbbox())}
    return out
