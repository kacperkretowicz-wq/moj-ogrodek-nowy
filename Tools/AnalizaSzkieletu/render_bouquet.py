"""Basia during ArrangeBouquet (clip keys): skinned right-arm/art disabled by the clip, unskinned
BouquetActivityArm/art + Forearm/art enabled. Renders scene-pose composite (rest bones) to check holes/overlaps.
Transforms from rig-data.json (scene YAML); clip euler keys from
Assets/Animations/CozyDirector/Basia_Basia_ArrangeBouquet_SingleOutlineCandidate.anim."""
import json, math, os
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
repo = '/home/claude/moj-ogrodek-nowy'
d = json.load(open(os.path.join(HERE, 'dane', 'rig-data.json')))
n = d['npcs']['basia']
nodes = {x['path']: x for x in n['nodes']}


def trs(p, rz, s):
    c, si = math.cos(math.radians(rz)), math.sin(math.radians(rz))
    return np.array([[c * s[0], -si * s[1], p[0]], [si * s[0], c * s[1], p[1]], [0, 0, 1.]])


def chain(path, overrides):
    parts = path.split('/')
    M = np.eye(3)
    for i in range(2, len(parts) + 1):  # skip root (index 1 = root itself)
        pth = '/'.join(parts[:i])
        nd = nodes[pth]
        rz = overrides.get(parts[i - 1], nd['localEulerZ'])
        M = M @ trs(nd['localPosition'], rz, nd['localScale'])
    return M


def sprite_of(path):
    return next(c for c in nodes[path]['components'] if c['type'] == 'SpriteRenderer')


def draw(canvas, path, overrides, S):
    sr = sprite_of(path); sp = sr['sprite']
    img = Image.open(os.path.join(repo, sp['path'])).convert('RGBA')
    W, Hh = img.size
    x0, y0, w, h = sp['rect']
    sub = img.crop((int(x0), int(Hh - (y0 + h)), int(x0 + w), int(Hh - y0)))
    piv = sp['pivotPx']; ppu = float(sp['ppu'])
    # sprite px (sx,sy top-left) -> art local
    A = np.array([[1 / ppu, 0, -piv[0] / ppu], [0, -1 / ppu, (h - piv[1]) / ppu], [0, 0, 1.]])
    M = chain(path, overrides) @ A
    # root-local -> canvas px (Basia: 100 px per root unit, pivot at (80,160))
    C = np.array([[100. * S, 0, 80. * S], [0, -100. * S, 160. * S], [0, 0, 1.]])
    F = C @ M
    inv = np.linalg.inv(F)
    out = sub.transform((160 * S, 160 * S), Image.AFFINE, tuple(inv[:2].flatten()), resample=Image.NEAREST)
    canvas.alpha_composite(out)


def render(t_name, ov, show_right_arm, S=4):
    canvas = Image.new('RGBA', (160 * S, 160 * S), (60, 160, 230, 255))
    items = []
    for path, nd in nodes.items():
        sr = next((c for c in nd['components'] if c['type'] == 'SpriteRenderer'), None)
        if not sr:
            continue
        name = path
        if path in n['skinnedRenderers']:
            if path.endswith('right-arm/art') and not show_right_arm:
                continue
            items.append((sr['sortingOrder'], path))
        elif 'BouquetActivityArm' in path and not show_right_arm:
            items.append((sr['sortingOrder'], path))
    for o, p in sorted(items):
        draw(canvas, p, ov, S)
    c2 = canvas.crop((40 * S, 15 * S, 130 * S, 150 * S))
    ImageDraw.Draw(c2).text((4, 4), t_name, fill=(0, 0, 0))
    return c2


frames = [('scene/Idle (right-arm skin)', {}, True),
          ('t=0.52 arm0 fore115', {'BouquetActivityArm': 0., 'Forearm': 115.}, False),
          ('t=1.7 arm-49 fore53', {'BouquetActivityArm': -49., 'Forearm': 53.}, False),
          ('t=2.15 arm-46 fore38', {'BouquetActivityArm': -46., 'Forearm': 38.}, False),
          ('t=4.48 arm38 fore59', {'BouquetActivityArm': 38.1, 'Forearm': 59.4}, False)]
ims = [render(*f) for f in frames]
sheet = Image.new('RGBA', (sum(i.width for i in ims), ims[0].height), (255, 255, 255, 255))
x = 0
for i in ims:
    sheet.paste(i, (x, 0)); x += i.width
sheet.save(os.path.join(HERE, 'overlay', 'basia-bouquet-clip.png'))
print('ok', sheet.size)
