#!/usr/bin/env python3
"""Kontrola offline plików Unity mapy (bez Edytora):
- YAML sceny i .meta parsują się,
- każdy fileID w scenie wskazuje istniejący blok, hierarchia Transform jest spójna,
- każde odwołanie do sprite'a trafia w istniejący internalID atlasu / GUID tekstury,
- każdy skrypt ma .meta, a pola MonoBehaviour istnieją w klasie C#,
- prostokąty sprite'ów mieszczą się w atlasie, nazwy unikalne.
"""
import re
import sys

import cv2
import yaml

from common import ART, ROOT, load_json

ERR = []


def err(msg):
    ERR.append(msg)
    print('FAIL', msg)


class Loader(yaml.SafeLoader):
    pass


def unity_tag(loader, suffix, node):
    return loader.construct_mapping(node, deep=True)


Loader.add_multi_constructor('tag:unity3d.com,2011:', unity_tag)


def parse_unity(path):
    text = path.read_text(encoding='utf-8')
    docs = {}
    parts = re.split(r'^--- !u!(\d+) &(-?\d+)\s*$', text, flags=re.M)
    head = parts[0]
    if not head.startswith('%YAML 1.1'):
        err(f'{path}: brak nagłówka YAML')
    for i in range(1, len(parts), 3):
        cls, fid, body = int(parts[i]), int(parts[i + 1]), parts[i + 2]
        try:
            d = yaml.load(body, Loader=Loader)
        except yaml.YAMLError as e:
            err(f'{path}: blok {fid} nie parsuje się: {e}')
            continue
        if fid in docs:
            err(f'{path}: zdublowany fileID {fid}')
        docs[fid] = (cls, d)
    return docs


def guid_of(meta_path):
    m = re.search(r'^guid: ([0-9a-f]{32})$', meta_path.read_text(encoding='utf-8'), re.M)
    return m.group(1) if m else None


def cs_fields(path):
    src = path.read_text(encoding='utf-8')
    fields = set()
    for m in re.finditer(r'public\s+(?!static|const|event|sealed|class|enum|void|override)([\w<>\[\],.]+)\s+([^;(=]+?)\s*(=[^;]*)?;', src):
        for name in m.group(2).split(','):
            fields.add(name.strip())
    return fields


def main():
    # .meta wszystkich nowych plików parsują się i mają unikalne GUID.
    guids = {}
    for meta in list((ROOT / 'Assets').glob('**/*.meta')):
        rel = meta.relative_to(ROOT).as_posix()
        if 'Mapa' not in rel:
            continue
        try:
            yaml.load(meta.read_text(encoding='utf-8'), Loader=Loader)
        except yaml.YAMLError as e:
            err(f'{rel}: {e}')
        g = guid_of(meta)
        if g in guids:
            err(f'GUID {g} zdublowany: {rel} i {guids[g]}')
        guids[g] = rel
        asset = ROOT / rel[:-5]
        if not asset.exists():
            err(f'{rel}: brak pliku assetu')
    # GUID-y nie kolidują z resztą projektu.
    all_guids = {}
    for meta in (ROOT / 'Assets').glob('**/*.meta'):
        g = guid_of(meta)
        if g:
            all_guids.setdefault(g, []).append(meta.relative_to(ROOT).as_posix())
    for g, paths in all_guids.items():
        if len(paths) > 1:
            err(f'Kolizja GUID {g}: {paths}')

    # Atlas: internalID i prostokąty.
    atlas_ids = {}
    for meta in list((ART / 'Obiekty').glob('*.png.meta')) + [ART / 'Las/mapa_las.png.meta',
                                                                            ART / 'Polana/tabliczki_bez_liczb.png.meta']:
        d = yaml.load(meta.read_text(encoding='utf-8'), Loader=Loader)['TextureImporter']
        img = cv2.imread(str(meta.with_suffix('')), cv2.IMREAD_UNCHANGED)
        h, w = img.shape[:2]
        names = set()
        g = guid_of(meta)
        for s in d['spriteSheet']['sprites']:
            r = s['rect']
            if r['x'] < 0 or r['y'] < 0 or r['x'] + r['width'] > w or r['y'] + r['height'] > h:
                err(f"{meta.name}: sprite {s['name']} poza teksturą")
            if s['name'] in names:
                err(f"{meta.name}: zdublowana nazwa {s['name']}")
            names.add(s['name'])
            if d['spriteSheet']['nameFileIdTable'].get(s['name']) != s['internalID']:
                err(f"{meta.name}: nameFileIdTable != internalID dla {s['name']}")
            atlas_ids[(g, s['internalID'])] = s['name']
            # Sprite nie jest pusty.
            y_top = h - (r['y'] + r['height'])
            if img[y_top:y_top + r['height'], r['x']:r['x'] + r['width'], 3].max() == 0:
                err(f"{meta.name}: pusty sprite {s['name']}")
        print(f'atlas {meta.name}: {len(names)} sprite, {w}x{h}')
    single = {guid_of(m) for m in (ART / 'Podloze').glob('*.png.meta')} | {guid_of(m) for m in (ART / 'Biblioteka').glob('*.png.meta')}         | {guid_of(m) for m in (ART / 'Las').glob('las_*.png.meta')}
    # Rabaty z logiką i życie mapy (17.10.2026): ramy, jabłko, nurt; sprite'y roślin gry (ImportedEmber).
    single |= {guid_of(m) for m in (ART / 'Rabaty').glob('*.png.meta')} | {guid_of(m) for m in (ART / 'Zycie').glob('*.png.meta')}
    # Leśna polana pod zdjęciem (polana.py): tabliczka „13”.
    single |= {guid_of(m) for m in (ART / 'Polana').glob('*.png.meta')}
    single |= {guid_of(m) for m in (ROOT / 'Assets/ImportedEmber').glob('*.png.meta')}
    # T14: stragan L1 z Inbox (T06, oryginał bez zmiany importu) na MapaGra.stragan.
    single |= {guid_of(m) for m in (ROOT / 'Assets/ImportedEmber/Inbox/Buildings').glob('w7-stall-*.png.meta')}
    single |= {guid_of(m) for m in (ROOT / 'Assets/ImportedEmber/Inbox/Props').glob('*.png.meta')}
    materialy = {guid_of(m) for m in ART.glob('*.mat.meta')}
    for m in ART.glob('*.mat'):
        sh = re.search(r'm_Shader: \{fileID: 4800000, guid: ([0-9a-f]{32})', m.read_text(encoding='utf-8'))
        if not sh or not any(guid_of(s) == sh.group(1) for s in (ROOT / 'Assets/Shaders').glob('*.shader.meta')):
            err(f'{m.name}: shader materiału nie istnieje')

    # Skrypty.
    scripts = {}
    for cs in list((ROOT / 'Assets/Scripts/Mapa').glob('*.cs')) + list((ROOT / 'Assets/Editor/Mapa').glob('*.cs')):
        meta = cs.with_suffix('.cs.meta')
        if not meta.exists():
            err(f'{cs.name}: brak .meta')
            continue
        scripts[guid_of(meta)] = (cs.stem, cs_fields(cs))

    # Scena.
    scene = ROOT / 'Assets/Scenes/Mapa/MapaOgrodu.unity'
    docs = parse_unity(scene)
    counts = {}
    for fid, (cls, d) in docs.items():
        counts[cls] = counts.get(cls, 0) + 1
    print('scena: bloki', len(docs), 'klasy', counts)

    def refs(obj):
        if isinstance(obj, dict):
            if 'fileID' in obj and len(obj) <= 3:
                yield obj
            for v in obj.values():
                yield from refs(v)
        elif isinstance(obj, list):
            for v in obj:
                yield from refs(v)

    font_guid = 'abe5dd6e88c71484b946fcd91fbb5429'
    for fid, (cls, d) in docs.items():
        if fid == 9223372036854775807:
            continue
        name, body = next(iter(d.items()))
        for r in refs(body):
            rf = r['fileID']
            if rf == 0:
                continue
            if 'guid' not in r:
                if rf not in docs:
                    err(f'blok {fid} ({name}): odwołanie do nieistniejącego {rf}')
                continue
            g = r['guid']
            if g.startswith('0000000000000000'):
                continue
            if r.get('type') == 3 and rf == 11500000:
                if g not in scripts:
                    err(f'blok {fid}: nieznany skrypt {g}')
                continue
            if g == font_guid:
                continue
            if rf == 2100000 and r.get('type') == 2:
                if g not in materialy:
                    err(f'blok {fid}: nieznany materiał {g}')
                continue
            if rf == 21300000:
                if g not in single:
                    err(f'blok {fid}: sprite pojedynczy z nieznanej tekstury {g}')
            elif (g, rf) not in atlas_ids:
                err(f'blok {fid}: sprite {rf} nie istnieje w atlasie {g}')
        if cls == 114:
            g = body['m_Script']['guid']
            if g in scripts:
                cname, fields = scripts[g]
                for k in body:
                    if not k.startswith('m_') and k not in fields:
                        err(f'blok {fid}: pole {k} nie istnieje w {cname}')
    # Hierarchia Transform.
    for fid, (cls, d) in docs.items():
        if cls != 4:
            continue
        t = d['Transform']
        for c in t['m_Children']:
            ch = docs.get(c['fileID'])
            if not ch or ch[1]['Transform']['m_Father']['fileID'] != fid:
                err(f'Transform {fid}: dziecko {c} bez zwrotnego rodzica')
        go = docs.get(t['m_GameObject']['fileID'])
        if not go or fid not in [c['component']['fileID'] for c in go[1]['GameObject']['m_Component']]:
            err(f'Transform {fid}: GameObject nie zawiera komponentu')
    for fid, (cls, d) in docs.items():
        if cls == 1:
            for c in d['GameObject']['m_Component']:
                c = c['component']
                comp = docs.get(c['fileID'])
                if not comp:
                    err(f'GO {fid}: brak komponentu {c}')
                    continue
                body = next(iter(comp[1].values()))
                if body.get('m_GameObject', {}).get('fileID') != fid:
                    err(f'GO {fid}: komponent {c} wskazuje inny GameObject')
    roots = docs[9223372036854775807][1]['SceneRoots']['m_Roots']
    for r in roots:
        if docs[r['fileID']][1]['Transform']['m_Father']['fileID'] != 0:
            err(f'korzeń {r} ma rodzica')

    # Układ JSON zgodny ze sceną.
    u = load_json(ART / 'mapa_uklad.json')
    n_obj = sum(1 for fid, (cls, d) in docs.items() if cls == 114 and scripts.get(d['MonoBehaviour']['m_Script']['guid'], ('',))[0] == 'MapaObiekt')
    if n_obj != len(u['obiekty']):
        err(f'scena ma {n_obj} MapaObiekt, układ {len(u["obiekty"])}')
    bs = (ROOT / 'ProjectSettings/EditorBuildSettings.asset').read_text(encoding='utf-8')
    if 'Assets/Scenes/Mapa/MapaOgrodu.unity' not in bs:
        err('mapa nie jest w Build Settings')
    print('WYNIK:', 'PASS' if not ERR else f'FAIL ({len(ERR)})')
    sys.exit(1 if ERR else 0)


if __name__ == '__main__':
    main()
