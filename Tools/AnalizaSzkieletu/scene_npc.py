"""Read-only: dump hierarchy of the 3 NPC roots in MojOgrodekSprite.unity, their Animator controllers,
and the GetComponentsInChildren pre-order (as used by MapaNpc.Zbuduj) under the NativeGarden object."""
import re, sys, os, glob
sys.path.insert(0, os.path.dirname(__file__))
from unityyaml import load_docs, field, ref, decode_name

REPO = '/home/claude/moj-ogrodek-nowy'
SCENE = os.path.join(REPO, 'Assets/Scenes/MojOgrodekSprite.unity')
docs, order = load_docs(SCENE)

# guid -> asset path
guid2path = {}
for meta in glob.glob(os.path.join(REPO, 'Assets/**/*.meta'), recursive=True):
    try:
        with open(meta, encoding='utf-8', errors='replace') as f:
            for line in f:
                if line.startswith('guid:'):
                    guid2path[line.split()[1]] = os.path.relpath(meta[:-5], REPO)
                    break
    except Exception:
        pass

CLS = {1: 'GameObject', 4: 'Transform', 95: 'Animator', 212: 'SpriteRenderer', 114: 'MonoBehaviour', 210: 'SortingGroup',
       224: 'RectTransform', 1839735485: 'SpriteSkin?', 198: 'ParticleSystem'}

go_name = {}
go_comps = {}
tr_of_go = {}
tr_father = {}
tr_children = {}
tr_go = {}
for fid, d in docs.items():
    t = d['text']
    if d['cls'] == 1:
        go_name[fid] = decode_name(field(t, 'm_Name'))
        go_comps[fid] = re.findall(r'component:\s*\{fileID:\s*(-?\d+)\}', t)
    elif d['cls'] in (4, 224):
        g = ref(t, 'm_GameObject')
        f = ref(t, 'm_Father')
        tr_go[fid] = g[0] if g else None
        tr_father[fid] = f[0] if f else '0'
        kids = re.search(r'm_Children:\s*\n((?:\s*- \{fileID: -?\d+\}\n)*)', t)
        tr_children[fid] = re.findall(r'fileID:\s*(-?\d+)', kids.group(1)) if kids else []
        if g:
            tr_of_go[g[0]] = fid


def comp_types(gofid):
    out = []
    for c in go_comps.get(gofid, []):
        d = docs.get(c)
        if not d:
            out.append(('?', c)); continue
        name = CLS.get(d['cls'], str(d['cls']))
        if d['cls'] == 114:
            s = ref(d['text'], 'm_Script')
            if s and s[1]:
                name = 'MB:' + os.path.basename(guid2path.get(s[1], s[1]))
        out.append((name, c))
    return out


def path_of(tr):
    parts = []
    while tr and tr != '0':
        parts.append(go_name.get(tr_go.get(tr), '?'))
        tr = tr_father.get(tr, '0')
    return '/'.join(reversed(parts))


def preorder(tr, depth=0, out=None):
    if out is None: out = []
    out.append((tr, depth))
    for c in tr_children.get(tr, []):
        preorder(c, depth + 1, out)
    return out

# NativeGarden object
ng_go = None
for fid, d in docs.items():
    if d['cls'] == 114:
        s = ref(d['text'], 'm_Script')
        if s and s[1] == '1a6d4850790f7904e92bce7b5935d72d':
            g = ref(d['text'], 'm_GameObject')
            ng_go = g[0]
            ng_mb = fid
            print('NativeGarden MB', fid, 'line', d['line'], 'on GO', go_name.get(g[0]), 'path', path_of(tr_of_go[g[0]]))

# GetComponentsInChildren<Transform>(true) of NativeGarden: pre-order from its transform
po = preorder(tr_of_go[ng_go])
wz = ['Pani Halina', 'Basia', 'Pan Zdzisław']
for w in wz:
    first = None
    for tr, dep in po:
        g = tr_go[tr]
        n = go_name.get(g, '')
        if n.startswith(w):
            hasAnim = any(ct[0] == 'Animator' for ct in comp_types(g))
            print('  candidate for', repr(w), ':', repr(n), 'hasAnimator', hasAnim, 'path', path_of(tr), 'line', docs[g]['line'])
            if hasAnim and first is None:
                first = tr
    print('==> MapaNpc.Zbuduj picks for', repr(w), ':', path_of(first) if first else None)
    if first:
        g = tr_go[first]
        for ct, c in comp_types(g):
            if ct == 'Animator':
                t = docs[c]['text']
                ctrl = ref(t, 'm_Controller')
                print('    Animator', c, 'line', docs[c]['line'], 'controller', ctrl, '->', guid2path.get(ctrl[1]) if ctrl and ctrl[1] else None)
                for k in ('m_Enabled', 'm_CullingMode', 'm_UpdateMode', 'm_ApplyRootMotion', 'm_WriteDefaultValuesOnDisable', 'm_KeepAnimatorStateOnDisable', 'm_Avatar'):
                    print('      ', k, field(t, k))
        print('    hierarchy:')
        for tr, dep in preorder(first):
            g = tr_go[tr]
            cts = [c for c in comp_types(g) if c[0] != 'Transform']
            extra = ''
            for ct, c in cts:
                if ct == 'SpriteRenderer':
                    sp = ref(docs[c]['text'], 'm_Sprite')
                    extra += ' sprite=' + (os.path.basename(guid2path.get(sp[1], sp[1])) + ':' + sp[0] if sp and sp[1] else str(sp))
                    extra += ' en=' + str(field(docs[c]['text'], 'm_Enabled'))
            act = field(docs[g]['text'], 'm_IsActive')
            tt = docs[tr]['text']
            lp = field(tt, 'm_LocalPosition'); lr = field(tt, 'm_LocalRotation'); ls = field(tt, 'm_LocalScale')
            print('      ' + '  ' * dep + go_name.get(g, '?'), '[act=%s]' % act, [c[0] for c in cts], extra)
            print('      ' + '  ' * dep + '   pos', lp, 'rot', lr, 'scale', ls)
