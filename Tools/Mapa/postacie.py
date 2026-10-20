"""Postacie w stylu mapy (21.10.2026): arkusz sprite'ów Basi, Haliny i Zdzisława tylko dla mapy.

Właściciel: postacie „nie pasują do całości, jakby były z innej bajki, mało jakościowe wycięte obrazki”.
Pomiar (Docs/Evidence/Postacie-2026-10-21): źródła A5 mają 160×160 px, części ciała to dokładny podział całej postaci
bez zakładki (0 px wspólnych), więc na każdym cięciu filtr daje jasny szew, a przy ruchu kończyny szczelinę.
Kontur ma ~0,0065 j. świata, a obiekty mapy 0,010–0,015 j. Mapa ma piksele zdjęcia wyostrzone Real-ESRGAN
x4plus-anime (wyostrz.py), postacie tylko klasyczne skalowanie.

Kroki dla każdej postaci (źródła A5 i chroniona scena T02 zostają bez zmian):
  1. cała postać 160 px → Real-ESRGAN x4plus-anime (ten sam model co mapa) → 640 px;
  2. styl mapy na całej postaci: obwódka #5c3d2e pogrubiona o OBWODKA px źródła (kontur ≈ 0,011 j.),
     ciepłe biele, miękkie światło z lewej u góry i cień kontaktowy przy stopach;
  3. zmniejszenie do SKALA× (320 px, premultiplied alpha);
  4. części z podziału A5 (etykiety najbliższej części także dla nowej obwódki) z zakładką ZAKLADKA px
     w głąb sylwetki: na stawach leżą te same piksele całej postaci, więc w spoczynku obraz jest identyczny,
     a przy ruchu nie ma szwu ani dziury;
  5. jeden arkusz Assets/Resources/MapaPostacie/postacie_mapy.png (6×4 komórek 320 px, PPU 200, pivot dół-środek,
     jak A5 przy PPU 100) + .meta. Sprite'y mają nazwy A5 („a5-basia-torso”); MapaNpc podmienia je na kopii mapy.

    PYTHONUTF8=1 MAPA_REALESRGAN="C:/.../rozpakowane" python Tools/Mapa/postacie.py [--bez-esrgan] [--podglad katalog]
"""
import argparse
import hashlib
import os
import subprocess
import sys
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
ZRODLA = ROOT / 'Assets/ImportedEmber'
WYJSCIE = ROOT / 'Assets/Resources/MapaPostacie/postacie_mapy.png'
NPC = ('basia', 'halina', 'zdzislaw')
CZESCI = ('head', 'torso', 'left-arm', 'right-arm', 'left-leg', 'right-leg')
KOMORKI = ('whole',) + CZESCI + ('eyelids',)
PLOTNO = 160          # płótno A5 (MapaNpcSzkielet liczy stawy w tych pikselach)
SKALA = 2             # 320 px na komórkę, PPU 200: ta sama geometria w jednostkach co A5 przy PPU 100
PPU = 100 * SKALA
OBWODKA = 1.3         # px źródła: kontur sylwetki pogrubiony do środka (0,0065 → ~0,011 j. przy wzroście 0,34 j.)
NA_ZEWNATRZ = 0.5     # px źródła: gładka krawędź konturu na zewnątrz (bez zalewania szczelin)
ZAKLADKA = 1.5        # px źródła: zakładka części na stawach (te same piksele całej postaci)
DOMKNIECIE = 10       # px źródła: wnęka po części z przodu, którą dopełniamy (np. tułów pod ręką)
DOPELNIENIE = 6       # px źródła: pas dopełnienia pod częścią z przodu przy styku
# Kolejność rysowania części w T02 (m_SortingOrder rosnąco, ta sama u wszystkich trzech postaci).
KOLEJNOSC = {'left-leg': 0, 'right-leg': 1, 'torso': 2, 'left-arm': 3, 'right-arm': 4, 'head': 5}
KONTUR = np.array([92, 61, 46], np.float32)        # #5c3d2e (AGENTS.md, STYLE)
KREM = np.array([250, 240, 220], np.float32)        # biel mapy (ciepła, nie #fff)
MODEL = 'realesrgan-x4plus-anime'


def esrgan(obraz, narzedzie):
    """RGBA 160 → 640. ncnn-vulkan skaluje też kanał alfa; bez narzędzia: Lanczos (podgląd)."""
    if not narzedzie:
        return obraz.resize((obraz.width * 4, obraz.height * 4), Image.LANCZOS)
    exe = Path(narzedzie) / 'realesrgan-ncnn-vulkan.exe'
    with tempfile.TemporaryDirectory() as tmp:
        wej, wyj = Path(tmp) / 'w.png', Path(tmp) / 'o.png'
        obraz.save(wej)
        subprocess.run([str(exe), '-i', str(wej), '-o', str(wyj), '-n', MODEL, '-s', '4', '-m', str(Path(narzedzie) / 'models')],
                       check=True, capture_output=True)
        wynik = Image.open(wyj).convert('RGBA')
        wynik.load()
    return wynik


def styl(rgba):
    """Styl mapy na całej postaci w 640 px (float 0..255, alfa 0..1)."""
    s = rgba.shape[0] / PLOTNO
    rgb, a = rgba[..., :3].copy(), rgba[..., 3] / 255.0
    # Ciepłe biele i jasne szarości (koszula, białe włosy) jak kremowe biele mapy.
    lum = rgb.mean(-1)
    nas = rgb.max(-1) - rgb.min(-1)
    biel = np.clip((lum - 190) / 50, 0, 1) * np.clip(1 - nas / 40, 0, 1)
    rgb = rgb * (1 - 0.55 * biel[..., None]) + KREM * (0.55 * biel[..., None])
    # Ciemne linie rysunku w kolorze konturu mapy (zachowujemy ich jasność względną).
    ciemne = np.clip((85 - lum) / 35, 0, 1)
    rgb = rgb * (1 - 0.6 * ciemne[..., None]) + KONTUR * (0.6 * ciemne[..., None])
    # Światło z lewej u góry (biblia stylu) i cień kontaktowy przy stopach.
    ys, xs = np.nonzero(a > 0.5)
    y0, y1, x0, x1 = ys.min(), ys.max(), xs.min(), xs.max()
    yy, xx = np.mgrid[0:rgba.shape[0], 0:rgba.shape[1]].astype(np.float32)
    u = np.clip((xx - x0) / max(1, x1 - x0), 0, 1)
    v = np.clip((yy - y0) / max(1, y1 - y0), 0, 1)
    swiatlo = 1.06 - 0.12 * (0.45 * u + 0.55 * v)
    stopy = np.clip((v - 0.9) / 0.1, 0, 1) * 0.08
    rgb = rgb * (swiatlo - stopy)[..., None]
    # Pogrubienie konturu jak narysowanej linii: OBWODKA px źródła do środka sylwetki (kształt bez zmian,
    # szczeliny między ręką a tułowiem zostają) i tylko NA_ZEWNATRZ px gładkiej krawędzi na zewnątrz.
    # Pierwsza wersja (cały pierścień na zewnątrz) dawała jednolitą obwódkę naklejki i zalewała szczeliny.
    srodek = ndimage.distance_transform_edt(a >= 0.5)
    w_srodku = np.clip((OBWODKA * s + 0.5 - srodek) / 1.0, 0, 1) * (a >= 0.5) * 0.85
    rgb = rgb * (1 - w_srodku[..., None]) + KONTUR * w_srodku[..., None]
    dist = ndimage.distance_transform_edt(a < 0.5)
    pierscien = np.clip(NA_ZEWNATRZ * s + 0.5 - dist, 0, 1) * (a < 0.98)
    nowa_a = np.maximum(a, pierscien)
    udzial = np.where(nowa_a > 0, (nowa_a - a) / np.maximum(nowa_a, 1e-6), 0)
    rgb = rgb * (1 - udzial[..., None]) + KONTUR * udzial[..., None]
    return np.dstack([np.clip(rgb, 0, 255), nowa_a * 255])


def zmniejsz(rgba, rozmiar):
    """Premultiplied alpha, Lanczos: bez ciemnych i jasnych obwódek na krawędziach."""
    a = rgba[..., 3:4] / 255.0
    pm = np.dstack([rgba[..., :3] * a, a[..., 0] * 255]).astype(np.float32)
    kanaly = [np.asarray(Image.fromarray(pm[..., i]).resize((rozmiar, rozmiar), Image.LANCZOS)) for i in range(4)]
    pm = np.dstack(kanaly)
    al = np.clip(pm[..., 3], 0, 255)
    rgb = np.where(al[..., None] > 0.5, pm[..., :3] / np.maximum(al[..., None] / 255.0, 1e-6), 0)
    return np.dstack([np.clip(rgb, 0, 255), al])


def etykiety(npc, rozmiar):
    """Etykieta części (0..5) każdego piksela płótna w rozmiarze docelowym; -1 poza postacią A5."""
    lab = np.full((PLOTNO, PLOTNO), -1, np.int32)
    for i, c in enumerate(CZESCI):
        a = np.asarray(Image.open(ZRODLA / f'a5-{npc}-{c}.png').convert('RGBA'))[..., 3]
        lab[a > 0] = i
    k = rozmiar // PLOTNO
    return np.kron(lab, np.ones((k, k), np.int32))


def dysk(r):
    yy, xx = np.mgrid[-r:r + 1, -r:r + 1]
    return xx * xx + yy * yy <= r * r


def czesci(npc, cala, zakladka_px):
    """Części z całej postaci: najbliższa etykieta A5 dla każdego piksela sylwetki, zakładka w głąb sylwetki
    i dopełnienie pod częściami z przodu (kolejność T02: nogi < tułów < ręce < głowa).

    Dopełnienie: wnęka, którą w części wycięła część z przodu (domknięcie maski kołem DOMKNIECIE px), i pas DOPELNIENIE px
    przy styku, wypełnione inpaintingiem z własnych pikseli części. W spoczynku leży pod częścią z przodu (obraz bez
    zmian); gdy ręka albo noga się obraca, w odsłoniętym miejscu jest materiał zamiast tła."""
    import cv2
    s = cala.shape[0] / PLOTNO
    lab = etykiety(npc, cala.shape[0])
    sylwetka = cala[..., 3] > 0
    znane = lab >= 0
    _, (iy, ix) = ndimage.distance_transform_edt(~znane, return_indices=True)
    pelne = np.where(sylwetka, lab[iy, ix], -1)
    wnetrze = cala[..., 3] > 127
    rgb8 = np.clip(cala[..., :3], 0, 255).astype(np.uint8)
    wynik = {}
    for i, c in enumerate(CZESCI):
        wlasna = pelne == i
        z_zakladka = ndimage.binary_dilation(wlasna, iterations=int(round(zakladka_px))) & sylwetka if zakladka_px > 0 else wlasna
        z_przodu = np.isin(pelne, [j for j, k in enumerate(CZESCI) if KOLEJNOSC[k] > KOLEJNOSC[c]])
        wneka = ndimage.binary_closing(wlasna, structure=dysk(int(round(DOMKNIECIE * s)))) & ~wlasna
        pas = ndimage.binary_dilation(wlasna, structure=dysk(int(round(DOPELNIENIE * s)))) & ~wlasna
        dopelnienie = (wneka | pas) & z_przodu & wnetrze & ~z_zakladka
        img = cala.copy()
        if dopelnienie.any():
            # Inpainting tylko z pikseli własnej części: reszta płótna jest „do wypełnienia”.
            maska = (~wlasna).astype(np.uint8) * 255
            wyp = cv2.inpaint(np.ascontiguousarray(rgb8[..., ::-1]), maska, 3 * s, cv2.INPAINT_TELEA)[..., ::-1]
            img[..., :3] = np.where(dopelnienie[..., None], wyp.astype(np.float32), img[..., :3])
        img[..., 3] = np.where(z_zakladka, img[..., 3], np.where(dopelnienie, 255, 0))
        wynik[c] = img
    return wynik


def powieki(npc, narzedzie, rozmiar):
    src = Image.open(ZRODLA / f'a5-{npc}-eyelids.png').convert('RGBA')
    duze = np.asarray(esrgan(src, narzedzie)).astype(np.float32)
    rgb = duze[..., :3]
    lum = rgb.mean(-1)
    ciemne = np.clip((85 - lum) / 35, 0, 1)
    duze[..., :3] = rgb * (1 - 0.6 * ciemne[..., None]) + KONTUR * (0.6 * ciemne[..., None])
    return zmniejsz(duze, rozmiar)


def meta(guid, nazwy, kom, w, h):
    """TextureImporter: arkusz (spriteMode 2), PPU 200, pivot (0.5, 0), mipmapy, Android ASTC 4×4."""
    def iid(n):
        return int(hashlib.md5(('postacie:' + n).encode()).hexdigest()[:15], 16)
    tab = ''.join(f"  - first:\n      213: {iid(n)}\n    second: {n}\n" for n, _ in nazwy)
    arkusz = ''
    for n, (x, y) in nazwy:
        arkusz += (f"    - serializedVersion: 2\n      name: {n}\n      rect:\n        serializedVersion: 2\n"
                   f"        x: {x}\n        y: {y}\n        width: {kom}\n        height: {kom}\n"
                   f"      alignment: 9\n      pivot: {{x: 0.5, y: 0}}\n      border: {{x: 0, y: 0, z: 0, w: 0}}\n"
                   f"      customData: \n      outline: []\n      physicsShape: []\n      tessellationDetail: -1\n      bones: []\n"
                   f"      spriteID: {hashlib.md5(('sprite:' + n).encode()).hexdigest()}\n      internalID: {iid(n)}\n"
                   f"      vertices: []\n      indices: \n      edges: []\n      weights: []\n")
    nazwy_tab = ''.join(f"      {n}: {iid(n)}\n" for n, _ in sorted(nazwy))

    def plat(cel, fmt, over):
        return (f"  - serializedVersion: 4\n    buildTarget: {cel}\n    maxTextureSize: 2048\n    resizeAlgorithm: 0\n"
                f"    textureFormat: {fmt}\n    textureCompression: 1\n    compressionQuality: 50\n    crunchedCompression: 0\n"
                f"    allowsAlphaSplitting: 0\n    overridden: {over}\n    ignorePlatformSupport: 0\n    androidETC2FallbackOverride: 0\n"
                f"    forceMaximumCompressionQuality_BC6H_BC7: 0\n")
    return f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable:
{tab}  externalObjects: {{}}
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
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 2
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0}}
  spritePixelsToUnits: {PPU}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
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
{plat('DefaultTexturePlatform', -1, 0)}{plat('Standalone', -1, 0)}{plat('Android', 48, 1)}{plat('iOS', 48, 1)}  spriteSheet:
    serializedVersion: 2
    sprites:
{arkusz}    outline: []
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
    nameFileIdTable:
{nazwy_tab}  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def main(argv=None):
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('--bez-esrgan', action='store_true', help='Lanczos zamiast modelu (tylko podgląd)')
    p.add_argument('--podglad', type=Path, help='katalog na podgląd porównawczy (bez zapisu do Assets)')
    a = p.parse_args(argv)
    narzedzie = None if a.bez_esrgan else os.environ.get('MAPA_REALESRGAN')
    if not a.bez_esrgan and not (narzedzie and (Path(narzedzie) / 'realesrgan-ncnn-vulkan.exe').exists()):
        sys.exit('Ustaw MAPA_REALESRGAN na folder z realesrgan-ncnn-vulkan.exe (albo --bez-esrgan do podglądu).')
    kom = PLOTNO * SKALA
    kolumny, wiersze = 6, 4
    arkusz = np.zeros((wiersze * kom, kolumny * kom, 4), np.float32)
    nazwy, wyniki = [], {}
    for n_i, npc in enumerate(NPC):
        cala_src = Image.open(ZRODLA / f'a5-{npc}-whole.png').convert('RGBA')
        duza = np.asarray(esrgan(cala_src, narzedzie)).astype(np.float32)
        cala = zmniejsz(styl(duza), kom)
        komorki = {'whole': cala, **czesci(npc, cala, ZAKLADKA * SKALA), 'eyelids': powieki(npc, narzedzie, kom)}
        wyniki[npc] = komorki
        for k_i, c in enumerate(KOMORKI):
            idx = n_i * len(KOMORKI) + k_i
            cx, cy = idx % kolumny, idx // kolumny
            arkusz[cy * kom:(cy + 1) * kom, cx * kom:(cx + 1) * kom] = komorki[c]
            # rect Unity liczy od dołu tekstury
            nazwy.append((f'a5-{npc}-{c}', (cx * kom, (wiersze - 1 - cy) * kom)))
    obraz = Image.fromarray(np.clip(arkusz, 0, 255).astype(np.uint8), 'RGBA')
    if a.podglad:
        a.podglad.mkdir(parents=True, exist_ok=True)
        obraz.save(a.podglad / 'postacie_mapy.png')
        print('podgląd:', a.podglad / 'postacie_mapy.png')
        return 0
    WYJSCIE.parent.mkdir(parents=True, exist_ok=True)
    obraz.save(WYJSCIE, optimize=True)
    guid = hashlib.md5(b'Assets/Resources/MapaPostacie/postacie_mapy.png').hexdigest()
    WYJSCIE.with_name(WYJSCIE.name + '.meta').write_text(meta(guid, nazwy, kom, *obraz.size), encoding='utf-8', newline='\n')
    folder = WYJSCIE.parent.with_name(WYJSCIE.parent.name + '.meta')
    if not folder.exists():
        folder.write_text(f"fileFormatVersion: 2\nguid: {hashlib.md5(b'Assets/Resources/MapaPostacie').hexdigest()}\n"
                          "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
                          encoding='utf-8', newline='\n')
    print(f'{WYJSCIE.relative_to(ROOT)}: {obraz.size[0]}x{obraz.size[1]}, {len(nazwy)} sprite')
    return 0


if __name__ == '__main__':
    sys.exit(main())
