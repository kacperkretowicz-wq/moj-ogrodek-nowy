#!/usr/bin/env python3
"""Regenerates rig-data.json: exact data map of the 3 map NPC rigs (Basia, Pani Halina,
Pan Zdzislaw) as serialized in Assets/Scenes/MojOgrodekSprite.unity (read-only).

Usage:  python3 -I rig_data.py [--repo /home/claude/moj-ogrodek-nowy] [--lfs] [--out rig-data.json]

--lfs runs `git lfs pull --include=<png>` for exactly the sprite textures used under the
three NPC roots (needed to read pixel sizes and alpha). Never writes into the repo except
for the LFS smudge of those PNG files (git lfs pull replaces pointer files by content).
"""
import argparse, json, math, os, re, subprocess, sys
from collections import defaultdict

import yaml

try:
    Loader = yaml.CSafeLoader
except AttributeError:  # pragma: no cover
    Loader = yaml.SafeLoader

HERE = os.path.dirname(os.path.abspath(__file__))

# ---------------------------------------------------------------- Unity YAML scene

HDR = re.compile(r'^--- !u!(\d+) &(-?\d+)( stripped)?\s*$')

CLASS = {1: 'GameObject', 4: 'Transform', 224: 'RectTransform', 212: 'SpriteRenderer',
         95: 'Animator', 114: 'MonoBehaviour', 210: 'SortingGroup', 1001: 'PrefabInstance',
         61: 'BoxCollider2D', 58: 'CircleCollider2D', 70: 'CapsuleCollider2D', 60: 'PolygonCollider2D',
         50: 'Rigidbody2D', 82: 'AudioSource', 198: 'ParticleSystem', 199: 'ParticleSystemRenderer',
         23: 'MeshRenderer', 33: 'MeshFilter', 120: 'LineRenderer', 96: 'TrailRenderer',
         1839735485: 'SpriteMask?', 331: 'SpriteMask', 483693784: 'TilemapRenderer'}


def load_scene(path):
    docs = {}
    cur = None
    buf = []
    with open(path, encoding='utf-8') as f:
        for line in f:
            m = HDR.match(line)
            if m:
                if cur is not None:
                    docs[cur[1]] = (cur[0], cur[2], ''.join(buf))
                cur = (int(m.group(1)), int(m.group(2)), bool(m.group(3)))
                buf = []
            elif cur is not None:
                buf.append(line)
    if cur is not None:
        docs[cur[1]] = (cur[0], cur[2], ''.join(buf))
    parsed = {}
    for fid, (cls, stripped, text) in docs.items():
        d = yaml.load(text, Loader=Loader) or {}
        # top-level key is the type name
        (tname, body), = d.items() if isinstance(d, dict) and len(d) == 1 else (('?', d),)
        parsed[fid] = {'cls': cls, 'type': tname, 'stripped': stripped, 'body': body or {}}
    return parsed


# ---------------------------------------------------------------- math (Unity conventions)

def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw * bx + ax * bw + ay * bz - az * by,
            aw * by - ax * bz + ay * bw + az * bx,
            aw * bz + ax * by - ay * bx + az * bw,
            aw * bw - ax * bx - ay * by - az * bz)


def qrot(q, v):
    x, y, z, w = q
    # rotation matrix
    xx, yy, zz = x * x, y * y, z * z
    xy, xz, yz, wx, wy, wz = x * y, x * z, y * z, w * x, w * y, w * z
    return (v[0] * (1 - 2 * (yy + zz)) + v[1] * 2 * (xy - wz) + v[2] * 2 * (xz + wy),
            v[0] * 2 * (xy + wz) + v[1] * (1 - 2 * (xx + zz)) + v[2] * 2 * (yz - wx),
            v[0] * 2 * (xz - wy) + v[1] * 2 * (yz + wx) + v[2] * (1 - 2 * (xx + yy)))


def trs_matrix(t, q, s):
    """4x4 row-major local->parent matrix = T * R * S (Unity)."""
    cols = [qrot(q, (s[0], 0, 0)), qrot(q, (0, s[1], 0)), qrot(q, (0, 0, s[2]))]
    return [[cols[0][0], cols[1][0], cols[2][0], t[0]],
            [cols[0][1], cols[1][1], cols[2][1], t[1]],
            [cols[0][2], cols[1][2], cols[2][2], t[2]],
            [0.0, 0.0, 0.0, 1.0]]


def mmul(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(4)) for j in range(4)] for i in range(4)]


def mpoint(m, p):
    return tuple(m[i][0] * p[0] + m[i][1] * p[1] + m[i][2] * p[2] + m[i][3] for i in range(3))


def det3(m):
    return (m[0][0] * (m[1][1] * m[2][2] - m[1][2] * m[2][1])
            - m[0][1] * (m[1][0] * m[2][2] - m[1][2] * m[2][0])
            + m[0][2] * (m[1][0] * m[2][1] - m[1][1] * m[2][0]))


def euler_z_deg(q):
    x, y, z, w = q
    return math.degrees(math.atan2(2 * (w * z + x * y), 1 - 2 * (y * y + z * z)))


def v3(d):
    return (float(d.get('x', 0)), float(d.get('y', 0)), float(d.get('z', 0)))


def q4(d):
    return (float(d.get('x', 0)), float(d.get('y', 0)), float(d.get('z', 0)), float(d.get('w', 1)))


def rnd(v, n=6):
    if isinstance(v, (list, tuple)):
        return [rnd(x, n) for x in v]
    if isinstance(v, float):
        return round(v, n)
    return v


# ---------------------------------------------------------------- assets

def guid_map(repo):
    out = {}
    for root_dir in ('Assets', 'Packages'):
        base = os.path.join(repo, root_dir)
        for dp, dn, fn in os.walk(base):
            for f in fn:
                if not f.endswith('.meta'):
                    continue
                p = os.path.join(dp, f)
                try:
                    with open(p, encoding='utf-8', errors='replace') as fh:
                        for _ in range(4):
                            line = fh.readline()
                            if line.startswith('guid:'):
                                out[line.split(':', 1)[1].strip()] = os.path.relpath(p[:-5], repo)
                                break
                except OSError:
                    pass
    return out


def texture_meta(repo, rel):
    with open(os.path.join(repo, rel + '.meta'), encoding='utf-8') as f:
        d = yaml.load(f, Loader=Loader)
    ti = d.get('TextureImporter', {})
    sheet = ti.get('spriteSheet', {}) or {}
    sprites = []
    for s in sheet.get('sprites', []) or []:
        r = s.get('rect', {})
        sprites.append({'name': s.get('name'), 'internalID': s.get('internalID'),
                        'rect': [r.get('x'), r.get('y'), r.get('width'), r.get('height')],
                        'alignment': s.get('alignment'), 'pivot': [s.get('pivot', {}).get('x'), s.get('pivot', {}).get('y')],
                        'border': s.get('border')})
    plat = []
    for p in ti.get('platformSettings', []) or []:
        plat.append({'buildTarget': p.get('buildTarget'), 'maxTextureSize': p.get('maxTextureSize'),
                     'overridden': p.get('overridden'), 'textureCompression': p.get('textureCompression')})
    nft = {}
    for k, v in (ti.get('internalIDToNameTable') or []):
        pass
    name_id = {}
    for e in ti.get('internalIDToNameTable', []) or []:
        try:
            (k, v), = e['first'].items()
            name_id[str(v)] = e.get('second')
        except Exception:
            pass
    tbl = (sheet.get('nameFileIdTable') or {})
    return {
        'path': rel,
        'textureType': ti.get('textureType'),
        'spriteMode': ti.get('spriteMode'),
        'spriteMeshType': ti.get('spriteMeshType'),
        'alignment': ti.get('alignment'),
        'spritePivot': [ti.get('spritePivot', {}).get('x'), ti.get('spritePivot', {}).get('y')],
        'spritePixelsToUnits': ti.get('spritePixelsToUnits'),
        'spriteExtrude': ti.get('spriteExtrude'),
        'spriteGenerateFallbackPhysicsShape': ti.get('spriteGenerateFallbackPhysicsShape'),
        'alphaIsTransparency': ti.get('alphaIsTransparency'),
        'npotScale': ti.get('npotScale'),
        'maxTextureSize': ti.get('maxTextureSize'),
        'filterMode': (ti.get('textureSettings') or {}).get('filterMode'),
        'platformSettings': plat,
        'sprites': sprites,
        'nameFileIdTable': tbl,
        'spriteSheetName': sheet.get('name'),
        'spriteID': sheet.get('spriteID'),
        'internalID': sheet.get('internalID'),
    }


def is_lfs_pointer(path):
    try:
        with open(path, 'rb') as f:
            head = f.read(64)
        return head.startswith(b'version https://git-lfs')
    except OSError:
        return None


def png_info(path):
    try:
        from PIL import Image
    except ImportError:
        return None, None
    if is_lfs_pointer(path):
        return {'lfs_pointer': True}, None
    im = Image.open(path)
    im.load()
    info = {'lfs_pointer': False, 'size': list(im.size), 'mode': im.mode}
    rgba = im.convert('RGBA')
    return info, rgba


# ---------------------------------------------------------------- sprite resolution

def resolve_sprite(ref, gmap, metas, repo):
    if not ref or not ref.get('guid'):
        return None
    guid, fid = ref.get('guid'), ref.get('fileID')
    rel = gmap.get(guid)
    out = {'guid': guid, 'fileID': fid, 'path': rel}
    if not rel or not rel.lower().endswith(('.png', '.psd', '.jpg', '.tga', '.psb')):
        out['note'] = 'not a plain texture asset (atlas/psb/other)'
        return out
    if rel not in metas:
        metas[rel] = texture_meta(repo, rel)
    m = metas[rel]
    out['meta'] = rel
    if m['spriteMode'] == 1 or fid == 21300000:
        out['spriteName'] = os.path.splitext(os.path.basename(rel))[0]
        out['single'] = True
        out['rect'] = None  # full texture (filled after PNG read)
        out['pivotNorm'] = m['spritePivot'] if m['alignment'] == 9 else ALIGN.get(m['alignment'], m['spritePivot'])
        out['alignment'] = m['alignment']
    else:
        sp = None
        for s in m['sprites']:
            if str(s['internalID']) == str(fid):
                sp = s; break
        if sp is None:
            # nameFileIdTable maps name -> internalID
            for name, iid in (m['nameFileIdTable'] or {}).items():
                if str(iid) == str(fid):
                    sp = next((s for s in m['sprites'] if s['name'] == name), None)
        if sp is None:
            out['note'] = 'sprite fileID not found in meta'
            return out
        out['single'] = False
        out['spriteName'] = sp['name']
        out['rect'] = sp['rect']
        out['alignment'] = sp['alignment']
        out['pivotNorm'] = sp['pivot'] if sp['alignment'] == 9 else ALIGN.get(sp['alignment'], sp['pivot'])
    out['ppu'] = m['spritePixelsToUnits']
    out['spriteMeshType'] = m['spriteMeshType']
    return out


# SpriteAlignment enum -> normalized pivot
ALIGN = {0: [0.5, 0.5], 1: [0, 1], 2: [0.5, 1], 3: [1, 1], 4: [0, 0.5], 5: [1, 0.5],
         6: [0, 0], 7: [0.5, 0], 8: [1, 0]}

# ---------------------------------------------------------------- anchors (MapaNpcSzkielet.cs:104-133)

ANCHORS = {
    'halina': {
        'Spine':  ('UpperBody|torso', (80, 88)), 'Head': ('head', (81, 58)),
        'HipL': ('left-leg', (75, 117)), 'KneeL': ('left-leg', (75, 125)), 'AnkleFootL': ('left-leg', (76, 136)), 'ContactL': ('left-leg', (77, 144)),
        'HipR': ('right-leg', (92, 117)), 'KneeR': ('right-leg', (91, 125)), 'AnkleFootR': ('right-leg', (92, 135)), 'ContactR': ('right-leg', (92, 143)),
        'ShoulderL': ('left-arm', (64, 68)), 'ElbowL': ('left-arm', (61, 85)), 'HandL': ('left-arm', (60, 102)),
        'ShoulderR': ('right-arm', (97, 68)), 'ElbowR': ('right-arm', (102, 83)), 'HandR': ('right-arm', (107, 102)),
    },
    'basia': {
        'Spine':  ('UpperBody|torso', (80, 88)), 'Head': ('head', (81, 58)),
        'HipL': ('left-leg', (76, 110)), 'KneeL': ('left-leg', (76, 124)), 'AnkleFootL': ('left-leg', (76, 136)), 'ContactL': ('left-leg', (76, 144)),
        'HipR': ('right-leg', (93, 110)), 'KneeR': ('right-leg', (93, 124)), 'AnkleFootR': ('right-leg', (95, 136)), 'ContactR': ('right-leg', (96, 143)),
        'ShoulderL': ('left-arm', (65, 68)), 'ElbowL': ('left-arm', (64, 83)), 'HandL': ('left-arm', (62, 99)),
        'ShoulderR': ('right-arm', (96, 68)), 'ElbowR': ('right-arm', (105, 82)), 'HandR': ('right-arm', (110, 98)),
    },
    'zdzislaw': {
        'Spine':  ('UpperBody|torso', (80, 83)), 'Head': ('head', (76, 54)),
        'HipL': ('left-leg', (65, 104)), 'KneeL': ('left-leg', (65, 122)), 'AnkleFootL': ('left-leg', (61, 135)), 'ContactL': ('left-leg', (60, 142)),
        'HipR': ('right-leg', (86, 104)), 'KneeR': ('right-leg', (86, 122)), 'AnkleFootR': ('right-leg', (86, 136)), 'ContactR': ('right-leg', (86, 144)),
        'ShoulderL': ('left-arm', (56, 65)), 'ElbowL': ('left-arm', (51, 78)), 'HandL': ('left-arm', (49, 94)),
        'ShoulderR': ('right-arm', (97, 66)), 'ElbowR': ('right-arm', (100, 81)), 'HandR': ('right-arm', (100, 95)),
    },
}
ANCHOR_SRC_LINES = {'Spine': '104-105', 'Head': '106-107',
                    'halina': '115-118', 'basia': '122-125', 'zdzislaw': '129-132'}

NPCS = [('Pani Halina', 'halina'), ('Basia', 'basia'), ('Pan Zdzisław', 'zdzislaw')]
SKINNED_PARENTS = ['head', 'UpperBody', 'torso', 'left-arm', 'right-arm', 'left-leg', 'right-leg']


CHAINS = {'left-leg': ['HipL', 'KneeL', 'AnkleFootL', 'ContactL'], 'right-leg': ['HipR', 'KneeR', 'AnkleFootR', 'ContactR'],
          'left-arm': ['ShoulderL', 'ElbowL', 'HandL'], 'right-arm': ['ShoulderR', 'ElbowR', 'HandR']}


def _components(mask):
    """8-connected components of a boolean 2D numpy array -> list of (ys, xs)."""
    import numpy as np
    H, W = mask.shape
    seen = np.zeros_like(mask, dtype=bool)
    out = []
    for y0, x0 in zip(*np.nonzero(mask)):
        if seen[y0, x0]:
            continue
        stack = [(y0, x0)]; seen[y0, x0] = True; ys = []; xs = []
        while stack:
            y, x = stack.pop(); ys.append(y); xs.append(x)
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    yy, xx = y + dy, x + dx
                    if 0 <= yy < H and 0 <= xx < W and mask[yy, xx] and not seen[yy, xx]:
                        seen[yy, xx] = True; stack.append((yy, xx))
        out.append((np.array(ys), np.array(xs)))
    return out


def _dist_to_polyline(px, py, pts):
    import numpy as np
    best = np.full(px.shape, np.inf)
    for (ax, ay), (bx, by) in zip(pts[:-1], pts[1:]):
        vx, vy = bx - ax, by - ay
        L2 = vx * vx + vy * vy
        t = np.clip(((px - ax) * vx + (py - ay) * vy) / L2, 0, 1) if L2 > 0 else 0
        dx, dy = px - (ax + t * vx), py - (ay + t * vy)
        best = np.minimum(best, np.sqrt(dx * dx + dy * dy))
    return best


def mask_analysis(npc, images, art_by_parent):
    """Disjoint-mask analysis of the 6 skinned parts (all share one 160x160 canvas, same origin/scale:
    verified via rootLocalOrigin of each art). Owner map = top-most opaque part by sortingOrder."""
    import numpy as np
    parts = {}
    for rel in npc['skinnedRenderers']:
        pname = rel.split('/')[-2]
        t, e = npc['_art'][rel]
        sp = e['sprite']
        if sp['path'] not in images:
            return {'error': 'png missing'}
        A = np.array(images[sp['path']].getchannel('A'))
        parts[pname] = {'alpha': A, 'order': e['sortingOrder']}
    order = sorted(parts, key=lambda p: parts[p]['order'])
    owner = np.full((160, 160), '', dtype=object)
    for p in order:
        owner[parts[p]['alpha'] > 16] = p
    seams = {}
    for (dy, dx) in ((0, 1), (1, 0)):
        a = owner[:160 - dy, :160 - dx]; b = owner[dy:, dx:]
        diff = (a != b) & (a != '') & (b != '')
        for y, x in zip(*np.nonzero(diff)):
            k = '|'.join(sorted((a[y, x], b[y, x])))
            seams.setdefault(k, {'edges': 0, 'vertical_cut_cols': {}, 'horizontal_cut_rows': {}})
            seams[k]['edges'] += 1
            if dx == 1:
                seams[k]['vertical_cut_cols'][int(x)] = seams[k]['vertical_cut_cols'].get(int(x), 0) + 1
            else:
                seams[k]['horizontal_cut_rows'][int(y)] = seams[k]['horizontal_cut_rows'].get(int(y), 0) + 1
    for k, v in seams.items():
        v['vertical_cut_cols'] = {str(c): n for c, n in sorted(v['vertical_cut_cols'].items()) if n >= 3}
        v['horizontal_cut_rows'] = {str(r): n for r, n in sorted(v['horizontal_cut_rows'].items()) if n >= 3}
    comps = {}
    for p, d in parts.items():
        m = d['alpha'] > 16
        lst = []
        chain = CHAINS.get(p)
        pts = [tuple(npc['anchors'][b]['pixel']) for b in chain] if chain else None
        for ys, xs in _components(m):
            c = {'pixels': int(len(xs)), 'bbox_topLeft': [int(xs.min()), int(ys.min()), int(xs.max()), int(ys.max())]}
            if pts:
                dd = _dist_to_polyline(xs.astype(float), ys.astype(float), pts)
                c['minDistToChainPx'] = round(float(dd.min()), 2)
                c['maxDistToChainPx'] = round(float(dd.max()), 2)
                # projection along shoulder->hand / hip->ankle axis like MapaNpcSkora.cs:79-84 (bone 0 before joint 1)
                (x0, y0), (x2, y2) = pts[0], pts[2]
                ax, ay = x2 - x0, y2 - y0; L = math.hypot(ax, ay)
                proj = ((xs - x0) * ax + (ys - y0) * ay) / L
                c['projAlongAxisPx'] = [round(float(proj.min()), 1), round(float(proj.max()), 1)]
            lst.append(c)
        lst.sort(key=lambda c: -c['pixels'])
        comps[p] = lst
    # composite ownership counts
    counts = {p: int((owner == p).sum()) for p in parts}
    return {'ownerPixelCounts': counts, 'seams': seams, 'components': comps,
            'note': 'canvas px, image top-left origin; seams counted on composite owner map (alpha>16)'}


def _load_unity_multi(path):
    txt = open(path, encoding='utf-8').read()
    parts = re.split(r'^--- !u!(\d+) &(-?\d+).*$', txt, flags=re.M)
    docs = {}
    for i in range(1, len(parts), 3):
        docs[int(parts[i + 1])] = (int(parts[i]), yaml.load(parts[i + 2], Loader=Loader))
    return docs


def controller_analysis(repo, ctrl_rel, gmap, npc):
    docs = _load_unity_multi(os.path.join(repo, ctrl_rel))
    names = {fid: d['AnimatorState']['m_Name'] for fid, (c, d) in docs.items() if c == 1102}
    out = {'controller': ctrl_rel, 'parameters': [], 'states': {}, 'anyStateTransitions': []}
    node_paths = {n['path'].split('/', 1)[1] if '/' in n['path'] else '' for n in npc['nodes']}
    for fid, (c, d) in docs.items():
        if c == 91:
            for p in d['AnimatorController'].get('m_AnimatorParameters') or []:
                out['parameters'].append({'name': p['m_Name'], 'type': {1: 'Float', 3: 'Int', 4: 'Bool', 9: 'Trigger'}.get(p['m_Type'], p['m_Type'])})
        if c == 1107:
            sm = d['AnimatorStateMachine']
            out['defaultState'] = names.get(sm['m_DefaultState']['fileID'])
            for t in sm.get('m_AnyStateTransitions') or []:
                td = docs[t['fileID']][1]['AnimatorStateTransition']
                out['anyStateTransitions'].append({'to': names.get(td['m_DstState']['fileID']),
                                                   'conditions': [x['m_ConditionEvent'] for x in td['m_Conditions']]})
    trig = [p['name'] for p in out['parameters']]
    # MapaNpc.cs:162-167: first Trigger that is not Walking/Greet becomes 'czynnosc', fired at stops (MapaNpc.cs:431)
    cz = None
    for p in out['parameters']:
        if p['name'] == 'Walking' or p['name'] == 'Greet':
            continue
        if p['type'] == 'Trigger' and cz is None:
            cz = p['name']
    out['mapaNpcCzynnoscTrigger'] = cz
    out['mapaNpcHasWalkingParam'] = 'Walking' in trig
    for fid, (c, d) in docs.items():
        if c != 1102:
            continue
        st = d['AnimatorState']
        motions = []
        m = st.get('m_Motion') or {}
        if m.get('guid'):
            motions.append(gmap.get(m['guid']))
        elif m.get('fileID') and m['fileID'] in docs and docs[m['fileID']][0] == 206:
            for ch in docs[m['fileID']][1]['BlendTree'].get('m_Childs') or []:
                g = (ch.get('m_Motion') or {}).get('guid')
                if g:
                    motions.append(gmap.get(g))
        trans = []
        for t in st.get('m_Transitions') or []:
            td = docs[t['fileID']][1]['AnimatorStateTransition']
            trans.append({'to': names.get(td['m_DstState']['fileID']), 'conditions': [x['m_ConditionEvent'] for x in td['m_Conditions']],
                          'hasExitTime': td.get('m_HasExitTime'), 'exitTime': td.get('m_ExitTime')})
        clips = []
        for mp in motions:
            cd = _load_unity_multi(os.path.join(repo, mp))
            clip = next(d2['AnimationClip'] for (c2, d2) in cd.values() if c2 == 74)
            rows = []
            unresolved = set()
            for key in ('m_PositionCurves', 'm_EulerCurves', 'm_ScaleCurves', 'm_RotationCurves'):
                for cv in clip.get(key) or []:
                    ks = cv['curve']['m_Curve']
                    vals = [[float(k['value'][a]) for a in 'xyz'] for k in ks]
                    rows.append({'kind': key[2:-6], 'path': cv['path'],
                                 'range': [[round(min(v[i] for v in vals), 4), round(max(v[i] for v in vals), 4)] for i in range(3)]})
                    if cv['path'] not in node_paths:
                        unresolved.add(cv['path'])
            for cv in clip.get('m_FloatCurves') or []:
                ks = cv['curve']['m_Curve']
                rows.append({'kind': 'float', 'path': cv['path'], 'attribute': cv['attribute'], 'classID': cv['classID'],
                             'keys': [[round(float(k['time']), 3), round(float(k['value']), 4)] for k in ks]})
                if cv['path'] not in node_paths:
                    unresolved.add(cv['path'])
            for cv in clip.get('m_PPtrCurves') or []:
                rows.append({'kind': 'pptr', 'path': cv['path'], 'attribute': cv['attribute'], 'classID': cv['classID'],
                             'keys': [[round(float(k['time']), 3), k['value']] for k in cv['curve']]})
                if cv['path'] not in node_paths:
                    unresolved.add(cv['path'])
            st_ = clip.get('m_AnimationClipSettings') or {}
            clips.append({'clip': mp, 'loop': st_.get('m_LoopTime'), 'length': st_.get('m_StopTime'), 'curves': rows,
                          'unresolvedPaths': sorted(unresolved)})
        out['states'][st['m_Name']] = {'writeDefaults': st.get('m_WriteDefaultValues'), 'speed': st.get('m_Speed'),
                                       'transitions': trans, 'clips': clips}
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--repo', default='/home/claude/moj-ogrodek-nowy')
    ap.add_argument('--scene', default='Assets/Scenes/MojOgrodekSprite.unity')
    ap.add_argument('--out', default=os.path.join(HERE, 'dane', 'rig-data.json'))
    ap.add_argument('--lfs', action='store_true')
    a = ap.parse_args()
    repo = a.repo

    docs = load_scene(os.path.join(repo, a.scene))
    gmap = guid_map(repo)
    # script guid -> name
    def script_name(mb):
        s = (mb.get('m_Script') or {})
        p = gmap.get(s.get('guid'))
        return os.path.basename(p) if p else s.get('guid')

    go_comps = defaultdict(list)
    tr_of_go = {}
    for fid, d in docs.items():
        if d['type'] == 'GameObject':
            for c in d['body'].get('m_Component', []) or []:
                cfid = c['component']['fileID']
                go_comps[fid].append(cfid)
        if d['cls'] in (4, 224) and not d['stripped']:
            tr_of_go[d['body']['m_GameObject']['fileID']] = fid

    def go_name(gofid):
        return docs[gofid]['body'].get('m_Name')

    def children(trfid):
        return [c['fileID'] for c in docs[trfid]['body'].get('m_Children', []) or []]

    def comps_of(gofid, cls=None):
        out = []
        for c in go_comps[gofid]:
            if c in docs and (cls is None or docs[c]['cls'] == cls):
                out.append(c)
        return out

    # NativeGarden GameObject
    ng_guid = next((g for g, p in gmap.items() if p == 'Assets/Scripts/NativeGarden.cs'), None)
    ng_go = None
    for fid, d in docs.items():
        if d['cls'] == 114 and (d['body'].get('m_Script') or {}).get('guid') == ng_guid:
            ng_go = d['body']['m_GameObject']['fileID']
    ng_tr = tr_of_go.get(ng_go)

    stripped_children = []

    def dfs(trfid):
        yield trfid
        for c in children(trfid):
            if c in docs and not docs[c]['stripped'] and 'm_GameObject' in docs[c]['body']:
                yield from dfs(c)
            else:
                stripped_children.append((trfid, c))

    def path_of(trfid, stop=None):
        names = []
        t = trfid
        while t and t in docs:
            g = docs[t]['body']['m_GameObject']['fileID']
            names.append(go_name(g))
            if t == stop:
                break
            t = docs[t]['body'].get('m_Father', {}).get('fileID')
        return '/'.join(reversed(names))

    def active_in_hierarchy(trfid):
        t = trfid
        while t and t in docs:
            g = docs[t]['body']['m_GameObject']['fileID']
            if not docs[g]['body'].get('m_IsActive', 1):
                return False
            t = docs[t]['body'].get('m_Father', {}).get('fileID')
        return True

    def local_matrix(trfid):
        b = docs[trfid]['body']
        return trs_matrix(v3(b['m_LocalPosition']), q4(b['m_LocalRotation']), v3(b['m_LocalScale']))

    def to_ancestor(trfid, anc):
        """matrix local(trfid) -> local(anc)"""
        m = [[1.0 if i == j else 0.0 for j in range(4)] for i in range(4)]
        t = trfid
        while t != anc:
            m = mmul(local_matrix(t), m)
            t = docs[t]['body']['m_Father']['fileID']
            if not t:
                raise RuntimeError('anc not found')
        return m

    metas = {}
    result = {'generatedBy': 'rig_data.py', 'scene': a.scene, 'sceneReadOnly': True,
              'nativeGarden': {'gameObject': ng_go, 'path': path_of(ng_tr) if ng_tr else None},
              'formula': 'MapaNpcSzkielet.cs:174-179 Punkt(): art.TransformPoint((px-pivot.x)/PPU, (rect.height-py-pivot.y)/PPU, 0); pivot in pixels = pivotNorm*rect.size',
              'npcs': {}, 'textures': {}, 'allNameMatches': {}}

    # candidate roots in garden hierarchy order (GetComponentsInChildren(true) = preorder DFS)
    order = list(dfs(ng_tr)) if ng_tr else []
    for wzor, prof in NPCS:
        matches = []
        for t in order:
            g = docs[t]['body']['m_GameObject']['fileID']
            n = go_name(g) or ''
            if n.startswith(wzor):
                matches.append({'transform': t, 'path': path_of(t), 'hasAnimator': bool(comps_of(g, 95)),
                                'activeSelf': bool(docs[g]['body'].get('m_IsActive', 1)),
                                'activeInHierarchy': active_in_hierarchy(t)})
        result['allNameMatches'][wzor] = matches
        root = next((m['transform'] for m in matches if m['hasAnimator']), None)
        npc = {'wzor': wzor, 'profile': prof, 'rootTransform': root}
        if root is None:
            result['npcs'][prof] = npc
            continue
        rgo = docs[root]['body']['m_GameObject']['fileID']
        npc['rootPath'] = path_of(root)
        npc['rootActiveInHierarchy'] = active_in_hierarchy(root)
        anim = docs[comps_of(rgo, 95)[0]]['body']
        ctrl = anim.get('m_Controller') or {}
        npc['animator'] = {'enabled': anim.get('m_Enabled'), 'controller': gmap.get(ctrl.get('guid')), 'controllerGuid': ctrl.get('guid'),
                           'cullingMode': anim.get('m_CullingMode'), 'applyRootMotion': anim.get('m_ApplyRootMotion')}
        npc['rootComponents'] = []
        for c in go_comps[rgo]:
            d = docs.get(c)
            if not d:
                continue
            e = {'fileID': c, 'type': d['type']}
            if d['cls'] == 114:
                e['script'] = script_name(d['body']); e['enabled'] = d['body'].get('m_Enabled')
            npc['rootComponents'].append(e)
        nodes = []
        art_info = {}
        for t in dfs(root):
            b = docs[t]['body']
            g = b['m_GameObject']['fileID']
            gb = docs[g]['body']
            rel = path_of(t, stop=root)
            m_root = to_ancestor(t, root) if t != root else [[1.0 if i == j else 0.0 for j in range(4)] for i in range(4)]
            node = {'path': rel, 'transform': t, 'gameObject': g, 'activeSelf': bool(gb.get('m_IsActive', 1)),
                    'activeInHierarchy': active_in_hierarchy(t),
                    'localPosition': rnd(list(v3(b['m_LocalPosition']))),
                    'localRotation': rnd(list(q4(b['m_LocalRotation']))),
                    'localEulerZ': rnd(euler_z_deg(q4(b['m_LocalRotation'])), 3),
                    'localScale': rnd(list(v3(b['m_LocalScale']))),
                    'rootLocalOrigin': rnd([m_root[0][3], m_root[1][3], m_root[2][3]]),
                    'rootLocalDet': rnd(det3(m_root), 6),
                    'mirroredVsRoot': det3(m_root) < 0,
                    'components': []}
            for c in go_comps[g]:
                d = docs.get(c)
                if not d:
                    node['components'].append({'fileID': c, 'type': 'missing'})
                    continue
                if d['cls'] in (4, 224):
                    continue
                e = {'type': d['type']}
                if d['cls'] == 114:
                    e['script'] = script_name(d['body']); e['enabled'] = d['body'].get('m_Enabled')
                if d['cls'] == 212:
                    sb = d['body']
                    sref = sb.get('m_Sprite') or {}
                    sp = resolve_sprite(sref, gmap, metas, repo)
                    col = sb.get('m_Color') or {}
                    e.update({'enabled': sb.get('m_Enabled'), 'sprite': sp,
                              'sortingLayerID': sb.get('m_SortingLayerID'), 'sortingLayer': sb.get('m_SortingLayer'),
                              'sortingOrder': sb.get('m_SortingOrder'),
                              'color': [col.get('r'), col.get('g'), col.get('b'), col.get('a')],
                              'flipX': sb.get('m_FlipX'), 'flipY': sb.get('m_FlipY'),
                              'drawMode': sb.get('m_DrawMode'), 'size': [sb.get('m_Size', {}).get('x'), sb.get('m_Size', {}).get('y')],
                              'maskInteraction': sb.get('m_MaskInteraction'),
                              'material': gmap.get((sb.get('m_Materials') or [{}])[0].get('guid'), (sb.get('m_Materials') or [{}])[0].get('fileID'))})
                    art_info[rel] = (t, e)
                node['components'].append(e)
            nodes.append(node)
        npc['nodes'] = nodes
        npc['_art'] = art_info
        result['npcs'][prof] = npc

    # textures used
    tex_paths = sorted({e['sprite']['path'] for n in result['npcs'].values() for (_, e) in n.get('_art', {}).values()
                        if e.get('sprite') and e['sprite'].get('path')})
    print('textures:', *tex_paths, sep='\n  ')
    if a.lfs and tex_paths:
        inc = ','.join(tex_paths)
        subprocess.run(['git', '-C', repo, 'lfs', 'pull', '--include=' + inc], check=False)
    images = {}
    for p in tex_paths:
        info, rgba = png_info(os.path.join(repo, p))
        meta = metas.get(p, {})
        result['textures'][p] = {'meta': {k: v for k, v in meta.items() if k != 'path'}, 'png': info}
        if rgba is not None:
            images[p] = rgba
            # opaque bbox
            alpha = rgba.getchannel('A')
            bb = alpha.point(lambda v: 255 if v > 16 else 0).getbbox()
            result['textures'][p]['png']['opaqueBBox_alpha>16'] = list(bb) if bb else None

    import numpy as np

    def alpha_arr(p):
        return np.array(images[p].getchannel('A'))

    # anchors
    for prof, npc in result['npcs'].items():
        if npc.get('rootTransform') is None:
            continue
        root = npc['rootTransform']
        names = {n['path'].split('/')[-1]: n for n in npc['nodes']}
        # renderer rect / pivot fill
        for rel, (t, e) in npc['_art'].items():
            sp = e.get('sprite')
            if not sp or not sp.get('path'):
                continue
            png = result['textures'].get(sp['path'], {}).get('png') or {}
            if sp.get('single') and png.get('size'):
                sp['rect'] = [0, 0, png['size'][0], png['size'][1]]
            if sp.get('rect') and sp.get('pivotNorm'):
                sp['pivotPx'] = [sp['pivotNorm'][0] * sp['rect'][2], sp['pivotNorm'][1] * sp['rect'][3]]
            # opaque bbox inside the sprite rect (image coords, top-left origin relative to rect)
            if sp.get('rect') and sp['path'] in images:
                A = alpha_arr(sp['path'])
                H = A.shape[0]
                x0, y0, w, h = [int(round(v)) for v in sp['rect']]
                sub = A[H - (y0 + h):H - y0, x0:x0 + w]
                ys, xs = np.nonzero(sub > 16)
                sp['opaqueBBoxInRect_topLeft'] = [int(xs.min()), int(ys.min()), int(xs.max()), int(ys.max())] if len(xs) else None
                sp['opaquePixels'] = int(len(xs))
        anchors = {}
        art_by_parent = {}
        for rel, (t, e) in npc['_art'].items():
            parts = rel.split('/')
            if len(parts) >= 2 and parts[-1] == 'art':
                art_by_parent.setdefault(parts[-2], []).append((rel, t, e))
        for bone, (parent, px) in ANCHORS[prof].items():
            cands = []
            for pn in parent.split('|'):
                cands += art_by_parent.get(pn, [])
                if cands:
                    break
            # MapaNpcSzkielet.Znajdz returns FIRST transform named X in preorder; art = its direct child 'art'
            if not cands:
                anchors[bone] = {'error': 'no art for ' + parent}
                continue
            rel, t, e = cands[0]
            sp = e['sprite']
            ppu = float(sp['ppu']); piv = sp['pivotPx']; rh = sp['rect'][3]
            local = ((px[0] - piv[0]) / ppu, (rh - px[1] - piv[1]) / ppu, 0.0)
            m = to_ancestor(t, root)
            p_root = mpoint(m, local)
            rec = {'source': rel, 'pixel': list(px), 'artLocal': rnd(list(local)), 'rootLocal': rnd(list(p_root)),
                   'srcLine': 'MapaNpcSzkielet.cs:' + (ANCHOR_SRC_LINES.get(bone) or ANCHOR_SRC_LINES[prof]),
                   'candidatesWithSameName': len(cands)}
            if sp['path'] in images:
                A = alpha_arr(sp['path'])
                H, W = A.shape
                x0, y0, w, h = [int(round(v)) for v in sp['rect']]
                ix, iy = x0 + int(px[0]), H - (y0 + h) + int(px[1])
                inside = 0 <= px[0] < w and 0 <= px[1] < h
                a_val = int(A[iy, ix]) if inside else None
                rec['alpha'] = a_val
                rec['opaque'] = bool(a_val is not None and a_val > 16)
                sub = A[H - (y0 + h):H - y0, x0:x0 + w]
                ys, xs = np.nonzero(sub > 16)
                if len(xs):
                    d2 = (xs - px[0]) ** 2 + (ys - px[1]) ** 2
                    k = int(np.argmin(d2))
                    rec['distToOpaquePx'] = round(float(math.sqrt(d2[k])), 3)
                    rec['nearestOpaquePx'] = [int(xs[k]), int(ys[k])]
                    # horizontal opaque span on that row
                    row = np.nonzero(sub[int(px[1])] > 16)[0] if inside else []
                    rec['rowOpaqueSpan'] = [int(row.min()), int(row.max())] if len(row) else None
                    col = np.nonzero(sub[:, int(px[0])] > 16)[0] if inside else []
                    rec['colOpaqueSpan'] = [int(col.min()), int(col.max())] if len(col) else None
            anchors[bone] = rec
        npc['anchors'] = anchors
        # segment lengths in root-local units
        def dist(a_, b_):
            pa, pb = anchors[a_].get('rootLocal'), anchors[b_].get('rootLocal')
            if not pa or not pb:
                return None
            return round(math.dist(pa[:2], pb[:2]), 6)
        segs = {}
        for s in ('L', 'R'):
            segs['thigh' + s] = dist('Hip' + s, 'Knee' + s)
            segs['shin' + s] = dist('Knee' + s, 'AnkleFoot' + s)
            segs['foot' + s] = dist('AnkleFoot' + s, 'Contact' + s)
            segs['upperArm' + s] = dist('Shoulder' + s, 'Elbow' + s)
            segs['forearm' + s] = dist('Elbow' + s, 'Hand' + s)
        npc['segmentsRootLocal'] = segs
        # extra renderers (not the 6 skinned arts)
        skinned = set()
        for pn in ['head', 'left-arm', 'right-arm', 'left-leg', 'right-leg']:
            if art_by_parent.get(pn):
                skinned.add(art_by_parent[pn][0][0])
        if art_by_parent.get('UpperBody'):
            skinned.add(art_by_parent['UpperBody'][0][0])
        elif art_by_parent.get('torso'):
            skinned.add(art_by_parent['torso'][0][0])
        npc['skinnedRenderers'] = sorted(skinned)
        extras = []
        for rel, (t, e) in npc['_art'].items():
            if rel in skinned:
                continue
            node = next(n for n in npc['nodes'] if n['path'] == rel)
            extras.append({'path': rel, 'activeInHierarchy': node['activeInHierarchy'], 'activeSelf': node['activeSelf'],
                           'rendererEnabled': e.get('enabled'), 'sprite': (e.get('sprite') or {}).get('spriteName'),
                           'spritePath': (e.get('sprite') or {}).get('path'), 'sortingOrder': e.get('sortingOrder'),
                           'color': e.get('color'), 'rootLocalOrigin': node['rootLocalOrigin']})
        npc['extraRenderers'] = extras
        # world-space bounds of every renderer's sprite rect (root-local), for overlap checks
        boxes = {}
        for rel, (t, e) in npc['_art'].items():
            sp = e.get('sprite') or {}
            if not sp.get('rect') or not sp.get('pivotPx'):
                continue
            ppu = float(sp['ppu']); piv = sp['pivotPx']; w, h = sp['rect'][2], sp['rect'][3]
            bb = sp.get('opaqueBBoxInRect_topLeft')
            m = to_ancestor(t, root)
            def pt(px_, py_):
                return mpoint(m, ((px_ - piv[0]) / ppu, (h - py_ - piv[1]) / ppu, 0.0))
            if bb:
                corners = [pt(bb[0], bb[1]), pt(bb[2] + 1, bb[1]), pt(bb[0], bb[3] + 1), pt(bb[2] + 1, bb[3] + 1)]
                xs_ = [c[0] for c in corners]; ys_ = [c[1] for c in corners]
                boxes[rel] = rnd([min(xs_), min(ys_), max(xs_), max(ys_)])
        npc['opaqueBoxesRootLocal'] = boxes
        npc['maskAnalysis'] = mask_analysis(npc, images, art_by_parent)
        del npc['_art']

    # Animator controllers/clips: which renderer/GameObject properties the Animator writes.
    for prof, npc in result['npcs'].items():
        ctrl = (npc.get('animator') or {}).get('controller')
        if ctrl:
            npc['animatorAnalysis'] = controller_analysis(repo, ctrl, gmap, npc)

    with open(a.out, 'w', encoding='utf-8') as f:
        json.dump(result, f, ensure_ascii=False, indent=1)
    print('wrote', a.out)


if __name__ == '__main__':
    main()
