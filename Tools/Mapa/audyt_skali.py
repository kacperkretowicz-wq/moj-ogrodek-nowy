"""Audyt skali assetów (21.10.2026): czy import nie przycina tekstur i czy rodziny sprite'ów mają spójne PPU.

Bez Unity, tylko pliki repo. Dla każdego PNG/JPG z .meta w podanych katalogach (domyślnie mapa, rośliny,
postacie, UI) czyta wymiary z nagłówka obrazu oraz TextureImporter z .meta: PPU, mipmapy, maxTextureSize
domyślne i nadpisania platform (Android, Standalone). Zgłasza:
  * PRZYCIETA — dłuższy bok obrazu > maxTextureSize na danej platformie (Unity zmniejsza teksturę przy imporcie,
    sprite traci rozdzielczość, np. pasy lasu 2823 px przy 2048: −27%);
  * PPU_OBCE — PPU inne niż dominujące w tej samej rodzinie (katalog + przyrostek), np. *-weak 49 przy fazach 100.
Skala w świecie (wzrost postaci, rozpiętość motyla) jest mierzona w grze: MapaScenariusz.SprawdzSkaleSwiata.

Uruchom:  python Tools/Mapa/audyt_skali.py [--json wynik.json] [katalog ...]
Kod wyjścia 1, gdy są przycięte tekstury mapy (Assets/Art/Mapa) — tam rozdzielczość jest dobrana 1:1 do telefonu.
"""
import json
import re
import struct
import sys
from collections import Counter, defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DOMYSLNE = ['Assets/Art/Mapa', 'Assets/ImportedEmber', 'Assets/Art/Cozy', 'Assets/Art/Characters']
PLATFORMY = ('DefaultTexturePlatform', 'Standalone', 'Android')


def wymiary(p: Path):
    with p.open('rb') as f:
        h = f.read(32)
        if h[:8] == b'\x89PNG\r\n\x1a\n':
            return struct.unpack('>II', h[16:24])
        if h[:2] == b'\xff\xd8':  # JPEG: szukamy znacznika SOFn
            f.seek(2)
            while True:
                b = f.read(1)
                while b and b != b'\xff':
                    b = f.read(1)
                while b == b'\xff':
                    b = f.read(1)
                if not b:
                    return None
                m = b[0]
                n = struct.unpack('>H', f.read(2))[0]
                if 0xC0 <= m <= 0xCF and m not in (0xC4, 0xC8, 0xCC):
                    f.read(1)
                    hh, ww = struct.unpack('>HH', f.read(4))
                    return ww, hh
                f.seek(n - 2, 1)
    return None  # np. wskaźnik LFS bez pobranej treści


def importer(meta: str):
    def liczba(klucz, dom=None):
        m = re.search(r'^  ' + klucz + r': ([-\d.]+)', meta, re.M)
        return float(m.group(1)) if m else dom
    plat = {}
    for blok in re.split(r'\n  - serializedVersion: \d+\n', meta.split('platformSettings:', 1)[-1])[1:]:
        cel = re.search(r'buildTarget: (\S+)', blok)
        if not cel:
            continue
        size = re.search(r'maxTextureSize: (\d+)', blok)
        over = re.search(r'overridden: (\d)', blok)
        plat[cel.group(1)] = (int(size.group(1)) if size else None, bool(over and over.group(1) == '1'))
    dom = plat.get('DefaultTexturePlatform', (int(liczba('maxTextureSize', 2048)), True))[0]
    efekt = {}
    for t in PLATFORMY:
        s, o = plat.get(t, (None, False))
        efekt[t] = s if (t == 'DefaultTexturePlatform' or o) and s else dom
    return {'ppu': liczba('spritePixelsToUnits'), 'mip': int(liczba('enableMipMap', 0) or 0),
            'tryb': int(liczba('spriteMode', 0) or 0), 'max': efekt}


def rodzina(rel: str):
    """Rodzina, która musi mieć wspólne PPU: fazy roślin (ten sam przyrostek) i podkatalogi mapy.
    Luźne pliki ImportedEmber skaluje kod (postać do wzrostu, roślina do rabaty), więc ich PPU nie porównujemy."""
    p = Path(rel)
    for przyr in ('-weak', '-ready', '-bud', '-growing', '-sprout'):
        if p.stem.endswith(przyr):
            return f'{p.parent}/*{przyr}'
    return str(p.parent) if rel.startswith('Assets/Art/Mapa/') else None


def audyt(katalogi):
    wiersze = []
    for k in katalogi:
        for p in sorted((ROOT / k).rglob('*')):
            if p.suffix.lower() not in ('.png', '.jpg', '.jpeg') or not p.with_name(p.name + '.meta').exists():
                continue
            rel = p.relative_to(ROOT).as_posix()
            wh = wymiary(p)
            imp = importer(p.with_name(p.name + '.meta').read_text(encoding='utf-8', errors='ignore'))
            wiersz = {'plik': rel, 'w': wh[0] if wh else None, 'h': wh[1] if wh else None, **imp, 'rodzina': rodzina(rel), 'uwagi': []}
            if wh:
                bok = max(wh)
                for t, s in imp['max'].items():
                    if s and bok > s:
                        wiersz['uwagi'].append(f'PRZYCIETA {t}: {bok} px > {s} ({100 * (1 - s / bok):.0f}% mniej)')
            else:
                wiersz['uwagi'].append('BRAK_TRESCI (wskaźnik LFS?)')
            wiersze.append(wiersz)
    ppu = defaultdict(Counter)
    for w in wiersze:
        if w['tryb'] and w['ppu'] and w['rodzina']:
            ppu[w['rodzina']][round(w['ppu'], 1)] += 1
    for w in wiersze:
        c = ppu.get(w['rodzina'])
        if c and len(c) > 1 and w['ppu'] and sum(c.values()) >= 4:
            glowne, ile = c.most_common(1)[0]
            if abs(w['ppu'] - glowne) > 0.02 * glowne and ile >= 0.6 * sum(c.values()):
                w['uwagi'].append(f'PPU_OBCE {w["ppu"]:g} (w rodzinie {glowne:g})')
    return wiersze


def main(argv):
    wyjscie = None
    if '--json' in argv:
        i = argv.index('--json')
        wyjscie = argv[i + 1]
        argv = argv[:i] + argv[i + 2:]
    wiersze = audyt(argv or DOMYSLNE)
    problemy = [w for w in wiersze if w['uwagi']]
    print(f'{len(wiersze)} tekstur, {len(problemy)} z uwagami')
    for w in problemy:
        print(f"  {w['plik']} ({w['w']}x{w['h']}, PPU {w['ppu']}, mip {w['mip']}): " + '; '.join(w['uwagi']))
    if wyjscie:
        Path(wyjscie).parent.mkdir(parents=True, exist_ok=True)
        Path(wyjscie).write_text(json.dumps(problemy, ensure_ascii=False, indent=1), encoding='utf-8')
    mapa = [w for w in problemy if w['plik'].startswith('Assets/Art/Mapa/') and any(u.startswith('PRZYCIETA') for u in w['uwagi'])]
    return 1 if mapa else 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
