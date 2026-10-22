"""Postać 3D z konceptu (21.10.2026): kształt Hunyuan3D-2, kolor z 4 widoków konceptu, szkielet i wagi.

Wejście: <koncepty>/<id>/{przod,lewy,tyl,prawy}.png (koncepty.py). Kroki:
  1. kształt: Hunyuan3D-2 (Tencent, Hugging Face Space, gradio_client) z widoku z przodu → GLB (~500 tys. trójkątów);
  2. sprzątanie: największa spójna część, uproszczenie do CEL_TROJKATOW (fast_simplification), stopy na y=0, wysokość 1;
  3. kolor bez rozkładania UV: każdy wierzchołek ma 4 współrzędne rzutu (przód/lewy/tył/prawy) w atlasie 2×2 widoków
     i wagi widoków z normalnej (spoczynek), więc shader Mapa/Postac3D maluje postać rysunkiem z konceptu z każdej strony;
  4. szkielet z sylwetki rzutu z przodu: biodra, kręgosłup, klatka, szyja, głowa, ręce (bark, łokieć, dłoń), nogi
     (biodro, kolano, kostka); wagi z regionów i odległości od kości z miękkim przejściem przy stawach;
  5. zapis do Assets/Resources/Postacie3D/<id>/: model.bytes (siatka, UV, wagi, kości) i atlas.png (widoki 2×2).

    python Tools/Postacie3D/model3d.py <katalog_konceptow> <id> [--glb gotowy.glb] [--trojkaty 7000]
"""
import argparse
import shutil
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
WIDOKI = ('przod', 'lewy', 'tyl', 'prawy')
CEL_TROJKATOW = 7000
ATLAS_KOM = 1024          # komórka atlasu (jeden widok), atlas 2048×2048
# Kości: nazwa, rodzic (indeks), kolejność stała — MapaPostac3D.cs czyta je w tej kolejności.
KOSCI = ['Hips', 'Spine', 'Chest', 'Neck', 'Head',
         'UpperArmL', 'LowerArmL', 'HandL', 'UpperArmR', 'LowerArmR', 'HandR',
         'UpperLegL', 'LowerLegL', 'FootL', 'UpperLegR', 'LowerLegR', 'FootR']
RODZIC = [-1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15]


def ksztalt(przod, cel):
    from gradio_client import Client, handle_file
    c = Client('tencent/Hunyuan3D-2', verbose=False)
    r = c.predict(caption=None, image=handle_file(str(przod)), mv_image_front=None, mv_image_back=None,
                  mv_image_left=None, mv_image_right=None, steps=30, guidance_scale=5.0, seed=1234,
                  octree_resolution=256, check_box_rembg=True, num_chunks=8000, randomize_seed=False,
                  api_name='/shape_generation')
    p = r[0] if isinstance(r[0], str) else r[0].get('value')
    shutil.copy(p, cel)


def usun_podstawke(g):
    g = _przytnij_pas(g, (0.25, 0.45), 0.25, 2)     # płyta wystająca poza obrys nóg i sukni
    g = _przytnij_pas(g, (0.03, 0.12), 0.03, 1)      # podstawka pod samymi stopami: tylko pod butami
    return _odetnij_plaski_spod(g)


def _odetnij_plaski_spod(g):
    """Cienka płyta pod podeszwami: zajęta powierzchnia przekroju (x, z) na samym dole wyraźnie większa niż buty wyżej.
    Odcinamy do pierwszego przekroju, który ma < 60% tej powierzchni (spód butów jest niewidoczny z kamery mapy)."""
    import trimesh
    v, f = g.vertices, g.faces
    h = np.ptp(v[:, 1])
    y = (v[:, 1] - v[:, 1].min()) / (h + 1e-9)

    kom = 0.012 * h

    def pole(lo, hi):
        # Zajęta powierzchnia przekroju na siatce (nie prostokąt obwiedni: płyta go wypełnia, buty nie).
        s = v[(y >= lo) & (y < hi)]
        return len({(int(a // kom), int(c // kom)) for a, c in zip(s[:, 0], s[:, 2])}) if len(s) > 8 else 0
    spod = pole(0, 0.006)
    ciecie = 0.0
    for lo in np.arange(0.006, 0.06, 0.003):
        if spod > 0 and pole(lo, lo + 0.006) < 0.6 * spod:
            ciecie = lo
            break
    if ciecie <= 0:
        return g
    zostaw = (y[f] >= ciecie).all(1)
    m = trimesh.Trimesh(v, f[zostaw], process=False)
    m.remove_unreferenced_vertices()
    return sorted(m.split(only_watertight=False), key=lambda p: len(p.faces), reverse=True)[0]


def _przytnij_pas(g, odniesienie, dol, margines):
    """Hunyuan dorabia czasem płaską płytę przy stopach (cień tła). Poniżej `dol` zostawiamy tylko trójkąty, których
    wszystkie wierzchołki leżą pod obrysem (x, z) pasa `odniesienie` (z marginesem), i największą spójną część."""
    import trimesh
    v, f = g.vertices, g.faces
    y = (v[:, 1] - v[:, 1].min()) / (np.ptp(v[:, 1]) + 1e-9)
    nad = v[(y > odniesienie[0]) & (y < odniesienie[1])][:, [0, 2]]
    if len(nad) < 50:
        return g
    kom = 0.02 * np.ptp(v[:, 1])
    x0, z0 = nad.min(0) - 3 * kom
    siatka = np.zeros((int((nad[:, 0].max() - x0) / kom) + 8, int((nad[:, 1].max() - z0) / kom) + 8), bool)
    siatka[((nad[:, 0] - x0) / kom).astype(int), ((nad[:, 1] - z0) / kom).astype(int)] = True
    siatka = ndimage.binary_dilation(ndimage.binary_closing(siatka, iterations=2), iterations=margines)
    # Każdy wierzchołek trójkąta musi leżeć pod obrysem (płyta ma duże trójkąty, których środek wypada pod stopą).
    ix = ((v[:, 0] - x0) / kom).astype(int); iz = ((v[:, 2] - z0) / kom).astype(int)
    wewn = (ix >= 0) & (iz >= 0) & (ix < siatka.shape[0]) & (iz < siatka.shape[1])
    pod_w = np.zeros(len(v), bool)
    pod_w[wewn] = siatka[ix[wewn], iz[wewn]]
    pod_w |= y >= dol
    zostaw = pod_w[f].all(1)
    m = trimesh.Trimesh(v, f[zostaw], process=False)
    m.remove_unreferenced_vertices()
    return sorted(m.split(only_watertight=False), key=lambda p: len(p.faces), reverse=True)[0]


def wczytaj_i_uprosc(glb, trojkaty):
    import trimesh
    import fast_simplification
    sc = trimesh.load(glb)
    m = sc.to_geometry() if hasattr(sc, 'to_geometry') else sc
    czesci = sorted(m.split(only_watertight=False), key=lambda p: len(p.faces), reverse=True)
    g = usun_podstawke(czesci[0])
    v, f = fast_simplification.simplify(g.vertices.astype(np.float32), g.faces.astype(np.int32), target_count=trojkaty)
    m = trimesh.Trimesh(v, f, process=True)
    m.update_faces(m.nondegenerate_faces())
    m.remove_unreferenced_vertices()
    # stopy na y=0, wysokość 1, środek podstawy w (0, 0)
    v = m.vertices.copy()
    v[:, 1] -= v[:, 1].min()
    h = v[:, 1].max()
    v /= h
    stopa = v[v[:, 1] < 0.08]
    v[:, 0] -= (stopa[:, 0].min() + stopa[:, 0].max()) / 2
    v[:, 2] -= (stopa[:, 2].min() + stopa[:, 2].max()) / 2
    m.vertices = v
    return m


def rzut(v, widok):
    """Współrzędne (u w prawo, w górę) postaci w danym widoku; przód patrzy w +z."""
    if widok == 'przod':
        return np.stack([v[:, 0], v[:, 1]], 1)
    if widok == 'tyl':
        return np.stack([-v[:, 0], v[:, 1]], 1)
    if widok == 'lewy':      # postać patrzy w lewo obrazu: kamera z +x
        return np.stack([-v[:, 2], v[:, 1]], 1)
    return np.stack([v[:, 2], v[:, 1]], 1)   # prawy: postać patrzy w prawo, kamera z −x


KIERUNEK = {'przod': np.array([0, 0, 1.]), 'tyl': np.array([0, 0, -1.]), 'lewy': np.array([1., 0, 0]), 'prawy': np.array([-1., 0, 0])}


def atlas_i_uv(m, koncepty):
    """Atlas 2×2 widoków (każdy dopasowany do prostokąta postaci) i UV wierzchołków dla każdego widoku."""
    atlas = Image.new('RGBA', (ATLAS_KOM * 2, ATLAS_KOM * 2), (0, 0, 0, 0))
    uvs, wagi = [], []
    n = m.vertex_normals
    for i, w in enumerate(WIDOKI):
        img = Image.open(koncepty / f'{w}.png').convert('RGBA')
        bb = img.getbbox()
        img = img.crop(bb)
        s = min((ATLAS_KOM - 16) / img.width, (ATLAS_KOM - 16) / img.height)
        img = img.resize((max(1, round(img.width * s)), max(1, round(img.height * s))), Image.LANCZOS)
        ox = (i % 2) * ATLAS_KOM + (ATLAS_KOM - img.width) // 2
        oy = (i // 2) * ATLAS_KOM + (ATLAS_KOM - img.height)   # postać przy dole komórki
        atlas.alpha_composite(img, (ox, oy))
        p = rzut(m.vertices, w)
        u0, u1 = p[:, 0].min(), p[:, 0].max()
        # obraz: x w prawo, y w dół; UV Unity: v w górę od dołu atlasu
        px = ox + (p[:, 0] - u0) / max(1e-6, u1 - u0) * img.width
        py = oy + (1 - p[:, 1]) * img.height          # wysokość postaci = 1
        # Powierzchnie patrzące w górę (czubek kapelusza, rondo, ramiona) widać z kamery mapy z góry, a rzut z boku
        # trafiłby w twarz albo tło: bierzemy kolor tuż pod górną krawędzią sylwetki w tej kolumnie widoku.
        alfa = np.asarray(img)[..., 3] > 128
        gora = np.where(alfa.any(0), alfa.argmax(0), img.height - 1).astype(np.float32)
        kol = np.clip((px - ox).astype(int), 0, img.width - 1)
        py_gora = oy + gora[kol] + 0.025 * img.height
        t = np.clip((n[:, 1] - 0.35) / 0.35, 0, 1)
        t = t * t * (3 - 2 * t)
        # tylko przy górnej krawędzi (czubek, rondo); barki pod rondem zostają przy zwykłym rzucie
        t *= np.clip(1 - (py - py_gora) / (0.10 * img.height), 0, 1)
        py = py * (1 - t) + np.maximum(py_gora, np.minimum(py, py_gora + 0.06 * img.height)) * t
        uvs.append(np.stack([px / atlas.width, 1 - py / atlas.height], 1))
        wagi.append(np.clip(n @ KIERUNEK[w], 0, 1) ** 4)   # wąska strefa mieszania widoków (mniej „podwójnych” rysów)
    W = np.stack(wagi, 1) + 1e-4
    W /= W.sum(1, keepdims=True)
    # Atlas: tło przezroczyste dopełnione kolorem sąsiada (bez ciemnych/jasnych obwódek przy filtrowaniu).
    a = np.asarray(atlas).astype(np.float32)
    pusto = a[..., 3] < 8
    _, (iy, ix) = ndimage.distance_transform_edt(pusto, return_indices=True)
    a[..., :3] = a[iy, ix, :3]
    a[..., 3] = 255
    return Image.fromarray(a.astype(np.uint8), 'RGBA'), uvs, W


def maska_przodu(v, f, rozm=256):
    """Rastrowa sylwetka rzutu z przodu (x, y) w siatce rozm×rozm, x∈[-0.6,0.6], y∈[0,1]."""
    from PIL import ImageDraw
    img = Image.new('L', (rozm, rozm), 0)
    d = ImageDraw.Draw(img)
    def px(x, y):
        return ((x + 0.6) / 1.2 * (rozm - 1), (1 - y) * (rozm - 1))
    for t in f:
        d.polygon([px(*v[i, :2]) for i in t], fill=255)
    return np.asarray(img) > 0, lambda x, y: px(x, y)


def szkielet(m):
    v, f = m.vertices, m.faces
    rozm = 256
    maska, _ = maska_przodu(v, f, rozm)
    xs = np.linspace(-0.6, 0.6, rozm)
    ys = 1 - np.arange(rozm) / (rozm - 1)

    def odcinki(wiersz):
        lab, n = ndimage.label(wiersz)
        return [(xs[np.nonzero(lab == i)[0][0]], xs[np.nonzero(lab == i)[0][-1]]) for i in range(1, n + 1)]

    # Krok (rozwidlenie nóg): najwyższy wiersz w dolnej połowie, gdzie są ≥2 odcinki przy środku.
    krok = 0.18
    for r in range(rozm - 1, -1, -1):
        y = ys[r]
        if y > 0.5:
            break
        o = [s for s in odcinki(maska[r]) if abs((s[0] + s[1]) / 2) < 0.35]
        if len(o) >= 2:
            krok = y
    # Szyja: najwęższy wiersz w 50–85% wysokości (duża głowa chibi nad barkami).
    szer = [(maska[r].sum(), ys[r]) for r in range(rozm) if 0.5 < ys[r] < 0.85 and maska[r].any()]
    szyja = min(szer)[1] if szer else 0.66
    # Ręce: wiersze z 3+ odcinkami (ręka, tułów, ręka) poniżej szyi; kosmyki i kucyk nad szyją się nie liczą.
    wiersze_rak = [r for r in range(rozm) if 0.2 < ys[r] < szyja - 0.03 and len(odcinki(maska[r])) >= 3]
    if wiersze_rak:
        bark_y = min(ys[min(wiersze_rak)] + 0.07, szyja - 0.03)   # bark nad pachą, pod szyją
        dlon_y = ys[max(wiersze_rak)]
        srodek_r = wiersze_rak[len(wiersze_rak) // 2]
        o = odcinki(maska[srodek_r])
        reka_l = (o[-1][0] + o[-1][1]) / 2      # lewa ręka postaci = prawa strona obrazu (+x)
        reka_p = (o[0][0] + o[0][1]) / 2
        tulow = [s for s in o[1:-1]]
        tul_x = max(abs(tulow[0][0]), abs(tulow[-1][1])) if tulow else 0.15
    else:
        bark_y, dlon_y, reka_l, reka_p, tul_x = 0.62, 0.42, 0.22, -0.22, 0.15
    noga_x = []
    r_noga = int((1 - krok * 0.5) * (rozm - 1))
    o = [s for s in odcinki(maska[r_noga]) if abs((s[0] + s[1]) / 2) < 0.35]
    noga = max(0.05, np.mean([abs((s[0] + s[1]) / 2) for s in o])) if len(o) >= 2 else 0.07
    zg = float(np.median(v[np.abs(v[:, 1] - (krok + szyja) / 2) < 0.05, 2])) if len(v) else 0.0
    P = {
        'Hips': (0, krok + 0.03, zg), 'Spine': (0, krok + (szyja - krok) * 0.35, zg), 'Chest': (0, krok + (szyja - krok) * 0.75, zg),
        'Neck': (0, szyja, zg), 'Head': (0, szyja + 0.04, zg),
        'UpperArmL': (tul_x * 0.85, bark_y, zg), 'LowerArmL': ((tul_x * 0.85 + reka_l) / 2, (bark_y + dlon_y) / 2, zg), 'HandL': (reka_l, dlon_y, zg),
        'UpperArmR': (-tul_x * 0.85, bark_y, zg), 'LowerArmR': ((-tul_x * 0.85 + reka_p) / 2, (bark_y + dlon_y) / 2, zg), 'HandR': (reka_p, dlon_y, zg),
        'UpperLegL': (noga, krok, zg), 'LowerLegL': (noga, krok * 0.5, zg), 'FootL': (noga, 0.035, zg),
        'UpperLegR': (-noga, krok, zg), 'LowerLegR': (-noga, krok * 0.5, zg), 'FootR': (-noga, 0.035, zg),
    }
    poz = np.array([P[k] for k in KOSCI], np.float32)
    info = dict(krok=krok, bark=bark_y, dlon=dlon_y, szyja=szyja, tulow=tul_x, noga=noga)
    return poz, info


def wagi(m, poz, info):
    """Wagi 4 kości na wierzchołek: region + odległość od odcinka kości, miękkie przejścia przy stawach."""
    v = m.vertices
    n = len(v)
    idx = {k: i for i, k in enumerate(KOSCI)}
    W = np.zeros((n, len(KOSCI)), np.float32)

    def odleglosc(a, b):
        A, B = poz[idx[a]], poz[idx[b]] if b else poz[idx[a]] + np.array([0, 0.05, 0])
        ab = B - A
        t = np.clip(((v - A) @ ab) / max(1e-6, ab @ ab), 0, 1)
        return np.linalg.norm(v - (A + t[:, None] * ab), axis=1)

    x, y = v[:, 0], v[:, 1]
    tul = info['tulow']
    glowa = y > info['szyja']
    reka_l = (~glowa) & (x > tul * 0.95) & (y > info['dlon'] - 0.08) & (y < info['bark'] + 0.06)
    reka_p = (~glowa) & (x < -tul * 0.95) & (y > info['dlon'] - 0.08) & (y < info['bark'] + 0.06)
    nogi = (y < info['krok']) & ~reka_l & ~reka_p
    noga_l, noga_p = nogi & (x >= 0), nogi & (x < 0)
    tulow = ~(glowa | reka_l | reka_p | nogi)

    def lancuch(maska, segmenty, sigma=0.035):
        d = np.stack([odleglosc(a, b) for a, b, _ in segmenty], 1)
        w = np.exp(-(d / sigma) ** 2)
        w /= w.sum(1, keepdims=True) + 1e-9
        for j, (_, _, kosc) in enumerate(segmenty):
            W[maska, idx[kosc]] += w[maska, j]

    W[glowa, idx['Head']] = 1
    lancuch(reka_l, [('UpperArmL', 'LowerArmL', 'UpperArmL'), ('LowerArmL', 'HandL', 'LowerArmL'), ('HandL', None, 'HandL')])
    lancuch(reka_p, [('UpperArmR', 'LowerArmR', 'UpperArmR'), ('LowerArmR', 'HandR', 'LowerArmR'), ('HandR', None, 'HandR')])
    lancuch(noga_l, [('UpperLegL', 'LowerLegL', 'UpperLegL'), ('LowerLegL', 'FootL', 'LowerLegL'), ('FootL', None, 'FootL')])
    lancuch(noga_p, [('UpperLegR', 'LowerLegR', 'UpperLegR'), ('LowerLegR', 'FootR', 'LowerLegR'), ('FootR', None, 'FootR')])
    lancuch(tulow, [('Hips', 'Spine', 'Hips'), ('Spine', 'Chest', 'Spine'), ('Chest', 'Neck', 'Chest')], sigma=0.08)
    # Miękkie przejścia na granicach regionów: wygładzanie wag po sąsiedztwie siatki (bez zmiany sztywnej głowy).
    sasiedzi = m.vertex_neighbors
    for _ in range(4):
        W2 = W.copy()
        for i in range(n):
            if sasiedzi[i]:
                W2[i] = 0.5 * W[i] + 0.5 * W[sasiedzi[i]].mean(0)
        W = W2
    # 4 największe wagi
    top = np.argsort(-W, 1)[:, :4]
    tw = np.take_along_axis(W, top, 1)
    tw /= tw.sum(1, keepdims=True) + 1e-9
    return top.astype(np.int32), tw.astype(np.float32)


def zapisz(sciezka, m, uvs, wagi_widokow, kosci_i, kosci_w, poz):
    """Format binarny MP3D (MapaPostac3D.cs): nagłówek, wierzchołki, normalne, 4×UV, wagi widoków, kości."""
    v = m.vertices.astype(np.float32)
    nrm = m.vertex_normals.astype(np.float32)
    f = m.faces.astype(np.int32)
    with open(sciezka, 'wb') as o:
        o.write(b'MP3D')
        o.write(struct.pack('<iiii', 1, len(v), len(f), len(KOSCI)))
        o.write(v.tobytes()); o.write(nrm.tobytes())
        for uv in uvs:
            o.write(uv.astype(np.float32).tobytes())
        o.write(wagi_widokow.astype(np.float32).tobytes())
        o.write(kosci_i.astype(np.int32).tobytes()); o.write(kosci_w.astype(np.float32).tobytes())
        o.write(f.tobytes())
        o.write(np.array(RODZIC, np.int32).tobytes())
        o.write(poz.astype(np.float32).tobytes())


def _guid(sciezka):
    import hashlib
    return hashlib.md5(('Postacie3D:' + sciezka).encode()).hexdigest()


META_FOLDER = """fileFormatVersion: 2
guid: {guid}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""

META_BYTES = """fileFormatVersion: 2
guid: {guid}
TextScriptImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""

META_PLATFORMA = """  - serializedVersion: 4
    buildTarget: {cel}
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: {fmt}
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: {over}
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
"""

META_ATLAS = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 2
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 1
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 0
  spriteTessellationDetail: -1
  textureType: 0
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
{platformy}  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData:
    physicsShape: []
    bones: []
    spriteID:
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def metadane(out):
    """.meta Unity ze stałymi GUID: foldery, model.bytes (TextAsset), atlas.png (mipmapy, ASTC 6×6 na telefonie)."""
    for folder in (out.parent, out):
        meta = folder.with_name(folder.name + '.meta')
        if not meta.exists():
            meta.write_text(META_FOLDER.format(guid=_guid('folder/' + folder.name)), encoding='utf-8', newline='\n')
    (out / 'model.bytes.meta').write_text(META_BYTES.format(guid=_guid(out.name + '/model.bytes')), encoding='utf-8', newline='\n')
    platformy = ''.join(META_PLATFORMA.format(cel=c, fmt=f, over=o) for c, f, o in
                        (('DefaultTexturePlatform', -1, 0), ('Standalone', -1, 0), ('Android', 50, 1), ('iOS', 50, 1)))
    (out / 'atlas.png.meta').write_text(META_ATLAS.format(guid=_guid(out.name + '/atlas.png'), platformy=platformy),
                                        encoding='utf-8', newline='\n')


def main(argv=None):
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('koncepty', type=Path)
    p.add_argument('id')
    p.add_argument('--glb', type=Path)
    p.add_argument('--trojkaty', type=int, default=CEL_TROJKATOW)
    p.add_argument('--wyjscie', type=Path, default=ROOT / 'Assets/Resources/Postacie3D')
    a = p.parse_args(argv)
    kat = a.koncepty / a.id
    glb = a.glb or kat / 'ksztalt.glb'
    if not glb.exists():
        print('Hunyuan3D-2: kształt z', kat / 'przod.png')
        ksztalt(kat / 'przod.png', glb)
    m = wczytaj_i_uprosc(glb, a.trojkaty)
    atlas, uvs, W = atlas_i_uv(m, kat)
    poz, info = szkielet(m)
    ki, kw = wagi(m, poz, info)
    out = a.wyjscie / a.id
    out.mkdir(parents=True, exist_ok=True)
    zapisz(out / 'model.bytes', m, uvs, W, ki, kw, poz)
    atlas.save(out / 'atlas.png', optimize=True)
    metadane(out)
    print(f'{a.id}: {len(m.vertices)} wierzch., {len(m.faces)} trójk., szkielet {info}')
    return 0


if __name__ == '__main__':
    sys.exit(main())
