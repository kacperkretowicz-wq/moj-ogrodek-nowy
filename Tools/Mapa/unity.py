#!/usr/bin/env python3
"""Pliki Unity dla mapy: .meta (deterministyczne GUID), mapa_uklad.json, biblioteka assetów,
scena Assets/Scenes/Mapa/MapaOgrodu.unity (YAML Unity 6) i wpis w Build Settings.

Format YAML/meta skopiowano z istniejących plików projektu (Unity 6000.6.5f1):
W2Farma.unity (GameObject/Transform/SpriteRenderer/Camera/MonoBehaviour),
BasiaArmSegments.png.meta (arkusz sprite'ów).
"""
import hashlib
import re

import cv2
import numpy as np
from scipy import ndimage

from common import ART, PPU, ROOT, SCALE, SCENE_DIR, TOOLS, WORK, ensure, load_json, save_json

FONT_GUID = 'abe5dd6e88c71484b946fcd91fbb5429'  # Assets/Fonts/Baloo2-Bold.ttf
SPRITES_DEFAULT = '{fileID: 10754, guid: 0000000000000000f000000000000000, type: 0}'
SCENE_PATH = 'Assets/Scenes/Mapa/MapaOgrodu.unity'


def stable(text):
    v = int.from_bytes(hashlib.sha256(text.encode()).digest()[:8], 'little', signed=True)
    return v or 1


def guid(key):
    return hashlib.md5(('ember-mapa:' + key).encode()).hexdigest()


def write(path, text):
    ensure(path.parent)
    path.write_text(text, encoding='utf-8', newline='\n')


def ystr(s):
    """Łańcuch YAML: zwykły, jeśli bezpieczny; inaczej w cudzysłowie z \\uXXXX."""
    if s is None or s == '':
        return ''
    if re.fullmatch(r'[A-Za-z0-9_.\-/]+', s) and not re.fullmatch(r'[0-9.\-]+', s):
        return s
    out = []
    for ch in s:
        o = ord(ch)
        if ch == '"':
            out.append('\\"')
        elif ch == '\\':
            out.append('\\\\')
        elif ch == '\n':
            out.append('\\n')
        elif 32 <= o < 127:
            out.append(ch)
        else:
            out.append('\\u%04X' % o)
    return '"' + ''.join(out) + '"'


def f(v):
    s = ('%.6f' % v).rstrip('0').rstrip('.')
    return '0' if s in ('-0', '') else s


# ---------------------------------------------------------------- .meta

FOLDER_META = """fileFormatVersion: 2
guid: {g}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""

SCRIPT_META = """fileFormatVersion: 2
guid: {g}
MonoImporter:
  externalObjects: {{}}
  serializedVersion: 2
  defaultReferences: []
  executionOrder: 0
  icon: {{instanceID: 0}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""

TEXT_META = """fileFormatVersion: 2
guid: {g}
TextScriptImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""

SCENE_META = """fileFormatVersion: 2
guid: {g}
DefaultImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def platform(target, size, compression):
    return f"""  - serializedVersion: 4
    buildTarget: {target}
    maxTextureSize: {size}
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: {compression}
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
"""


def texture_meta(g, sprite_mode, sprites=(), pivot=(0.5, 0.5), alignment=0, mip=1, size=4096, main_id=None):
    """sprite_mode 1 = pojedynczy, 2 = arkusz. sprites: (name, rect(x,y,w,h), pivot(x,y), internalID)."""
    id_table = ''
    sheet = ''
    names = ''
    if sprites:
        id_table = '  internalIDToNameTable:\n' + ''.join(
            f"  - first:\n      213: {iid}\n    second: {name}\n" for name, _, _, iid in sprites)
        for name, (x, y, w, h), (px, py), iid in sprites:
            sid = hashlib.md5(('sprite:' + name).encode()).hexdigest()
            sheet += f"""    - serializedVersion: 2
      name: {name}
      rect:
        serializedVersion: 2
        x: {x}
        y: {y}
        width: {w}
        height: {h}
      alignment: 9
      pivot: {{x: {f(px)}, y: {f(py)}}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData:
      outline: []
      physicsShape: []
      tessellationDetail: -1
      bones: []
      spriteID: {sid}
      internalID: {iid}
      vertices: []
      indices:
      edges: []
      weights: []
"""
        names = '\n'.join(f'      {name}: {iid}' for name, _, _, iid in sorted(sprites)) + '\n'
    plats = ''.join(platform(t, size, 0 if t == 'DefaultTexturePlatform' else 2)
                    for t in ('DefaultTexturePlatform', 'Standalone', 'Android', 'iOS', 'WebGL'))
    return f"""fileFormatVersion: 2
guid: {g}
TextureImporter:
{id_table if id_table else '  internalIDToNameTable: []' + chr(10)}  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: {mip}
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
  maxTextureSize: {size}
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: {sprite_mode}
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: {alignment}
  spritePivot: {{x: {f(pivot[0])}, y: {f(pivot[1])}}}
  spritePixelsToUnits: {PPU}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationMethod: 0
  spriteTessellationDetail: -1
  spriteGeometrySubdivision: -1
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
{plats}  spriteSheet:
    serializedVersion: 2
    sprites:{(' []' + chr(10)) if not sheet else chr(10) + sheet}    outline: []
    customData:
    physicsShape: []
    bones: []
    spriteID: {main_id or hashlib.md5(('main:' + g).encode()).hexdigest()}
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable:{(' {}' + chr(10)) if not names else chr(10) + names}  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData: '|EmberMapaV1'
  assetBundleName:
  assetBundleVariant:
"""


# ---------------------------------------------------------------- biblioteka

def isolation(L, k, box):
    x0, y0, x1, y1 = box
    sub = L[max(0, y0 - 1):y1 + 1, max(0, x0 - 1):x1 + 1]
    m = sub == k
    ring = cv2.dilate(m.astype(np.uint8), np.ones((3, 3), np.uint8)).astype(bool) & ~m
    if ring.sum() == 0:
        return 0.0
    return float((sub[ring] == 0).mean())


def blank_sign(rgba):
    """Tabliczka bez liczby: ciemne piksele cyfr wewnątrz deski zastąpione kolorem deski."""
    bgr = np.ascontiguousarray(rgba[..., :3])
    a = rgba[..., 3]
    hsv = cv2.cvtColor(bgr, cv2.COLOR_BGR2HSV)
    solid = a == 255
    inner = cv2.erode(solid.astype(np.uint8), np.ones((15, 15), np.uint8)).astype(bool)
    rows = np.nonzero(inner.any(1))[0]
    if len(rows) == 0:
        return rgba
    board = inner.copy()
    board[int(rows.min() + 0.75 * (rows.max() - rows.min())):] = False  # bez słupka
    digits = board & (hsv[..., 2] < 140)
    digits = cv2.dilate(digits.astype(np.uint8), np.ones((5, 5), np.uint8))
    fixed = cv2.inpaint(bgr, digits, 7, cv2.INPAINT_TELEA)
    out = rgba.copy()
    out[..., :3] = fixed
    return out


def export_library(uklad, L):
    lib = ART / 'Biblioteka'
    ensure(lib)
    drzewa = {e['nazwa'] for e in load_json(WORK / 'biblioteka_drzew.json')}  # pliki biblioteka.py
    for old in list(lib.glob('*.png')) + list(lib.glob('*.png.meta')):
        if old.name.split('.')[0] not in drzewa:
            old.unlink()
    page = cv2.imread(str(ART / 'Obiekty/mapa_obiekty_0.png'), cv2.IMREAD_UNCHANGED)
    ph = page.shape[0]
    meta = load_json(WORK / 'obiekty_seg.json')
    index = {o['id']: k for k, o in enumerate(meta, start=1)}
    chosen = []
    per_cat = {}
    for s in uklad['sprite']:
        if s['zrodlo'] == 'adnotacja':
            chosen.append((s, f"{s['typ']}_{s['id']}"))
            continue
        k = index[s['id']]
        iso = isolation(L, k, s['box_zdjecie'])
        area = s['rect']['w'] * s['rect']['h']
        if iso >= 0.8 and area >= 3000:
            per_cat.setdefault(s['kategoria'], []).append((area * iso, s))
    for cat, items in per_cat.items():
        for n, (_, s) in enumerate(sorted(items, key=lambda t: -t[0])[:6], start=1):
            chosen.append((s, f"{cat.replace('_', '-')}_{n:02d}"))
    out = []
    for s, name in chosen:
        r = s['rect']
        y_top = ph - (r['y'] + r['h'])
        rgba = page[y_top:y_top + r['h'], r['x']:r['x'] + r['w']].copy()
        # Biblioteka: bez półprzezroczystej otoczki podłoża (czysty kontur).
        rgba[rgba[..., 3] < 255] = 0
        cv2.imwrite(str(lib / f'{name}.png'), rgba, [cv2.IMWRITE_PNG_COMPRESSION, 9])
        out.append((name, s['pivot']))
        if s['id'] == 'tab-1':
            cv2.imwrite(str(lib / 'tabliczka_pusta.png'), blank_sign(rgba), [cv2.IMWRITE_PNG_COMPRESSION, 9])
            out.append(('tabliczka_pusta', s['pivot']))
    for name, pv in out:
        g = guid('Assets/Art/Mapa/Biblioteka/' + name + '.png')
        write(lib / f'{name}.png.meta', texture_meta(g, 1, pivot=(pv['x'], pv['y']), alignment=9, size=2048))
    return out


# ---------------------------------------------------------------- scena

class Scene:
    def __init__(self):
        self.blocks = []
        self.next = 1000
        self.roots = []

    def fid(self):
        self.next += 1
        return self.next

    def go(self, name, parent=None, pos=(0, 0, 0), tag='Untagged'):
        g = {'id': self.fid(), 'tr': self.fid(), 'name': name, 'parent': parent, 'pos': pos,
             'comps': [], 'children': [], 'tag': tag}
        g['comps'].append(g['tr'])
        if parent:
            parent['children'].append(g)
        else:
            self.roots.append(g)
        return g

    def comp(self, g, cls_id, cls_name, body):
        cid = self.fid()
        g['comps'].append(cid)
        self.blocks.append((cid, f"--- !u!{cls_id} &{cid}\n{cls_name}:\n" + body.replace('@GO@', str(g['id']))))
        return cid

    def sprite(self, g, sprite_ref, order, w, h, ton=1.0):
        return self.comp(g, 212, 'SpriteRenderer', f"""  serializedVersion: 3
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: @GO@}}
  m_Enabled: 1
  m_CastShadows: 0
  m_ReceiveShadows: 0
  m_DynamicOccludee: 1
  m_StaticShadowCaster: 0
  m_MotionVectors: 1
  m_LightProbeUsage: 1
  m_ReflectionProbeUsage: 1
  m_RayTracingMode: 0
  m_RayTraceProcedural: 0
  m_RayTracingAccelStructBuildFlagsOverride: 0
  m_RayTracingAccelStructBuildFlags: 1
  m_SmallMeshCulling: 1
  m_ForceMeshLod: -1
  m_MeshLodSelectionBias: 0
  m_RenderingLayerMask: 1
  m_RendererPriority: 0
  m_Materials:
  - {SPRITES_DEFAULT}
  m_StaticBatchInfo:
    firstSubMesh: 0
    subMeshCount: 0
  m_StaticBatchRoot: {{fileID: 0}}
  m_ProbeAnchor: {{fileID: 0}}
  m_LightProbeVolumeOverride: {{fileID: 0}}
  m_ScaleInLightmap: 1
  m_ReceiveGI: 1
  m_PreserveUVs: 0
  m_IgnoreNormalsForChartDetection: 0
  m_ImportantGI: 0
  m_StitchLightmapSeams: 1
  m_SelectedEditorRenderState: 0
  m_MinimumChartSize: 4
  m_AutoUVMaxDistance: 0.5
  m_AutoUVMaxAngle: 89
  m_LightmapParameters: {{fileID: 0}}
  m_GlobalIlluminationMeshLod: 0
  m_SortingLayerID: 0
  m_SortingLayer: 0
  m_SortingOrder: {order}
  m_MaskInteraction: 0
  m_Sprite: {sprite_ref}
  m_Color: {{r: {f(ton)}, g: {f(ton)}, b: {f(ton)}, a: 1}}
  m_FlipX: 0
  m_FlipY: 0
  m_DrawMode: 0
  m_Size: {{x: {f(w)}, y: {f(h)}}}
  m_AdaptiveModeThreshold: 0.5
  m_SpriteTileMode: 0
  m_WasSpriteAssigned: 1
  m_SpriteSortPoint: 0
  m_BlendShapeWeights: []
""")

    def mono(self, g, script_guid, fields):
        return self.comp(g, 114, 'MonoBehaviour', f"""  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: @GO@}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {script_guid}, type: 3}}
  m_Name:
  m_EditorClassIdentifier:
{fields}""")

    def text(self):
        out = [HEADER]
        blocks = dict(self.blocks)
        def emit(g):
            comps = ''.join(f"  - component: {{fileID: {c}}}\n" for c in g['comps'])
            out.append(f"""--- !u!1 &{g['id']}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
{comps}  m_Layer: 0
  m_Name: {ystr(g['name'])}
  m_TagString: {g['tag']}
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
""")
            ch = ''.join(f"  - {{fileID: {c['tr']}}}\n" for c in g['children'])
            x, y, z = g['pos']
            out.append(f"""--- !u!4 &{g['tr']}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {g['id']}}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: {f(x)}, y: {f(y)}, z: {f(z)}}}
  m_LocalScale: {{x: {f(g.get('scale', (1, 1, 1))[0])}, y: {f(g.get('scale', (1, 1, 1))[1])}, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children:{(' []' + chr(10)) if not ch else chr(10) + ch}  m_Father: {{fileID: {g['parent']['tr'] if g['parent'] else 0}}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
""")
            for cid in g['comps'][1:]:
                out.append(blocks[cid])
            for c in g['children']:
                emit(c)
        for r in self.roots:
            emit(r)
        roots = ''.join(f"  - {{fileID: {r['tr']}}}\n" for r in self.roots)
        out.append(f"--- !u!1660057539 &9223372036854775807\nSceneRoots:\n  m_ObjectHideFlags: 0\n  m_Roots:\n{roots}")
        return ''.join(out)


HEADER = """%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!29 &1
OcclusionCullingSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_OcclusionBakeSettings:
    smallestOccluder: 5
    smallestHole: 0.25
    backfaceThreshold: 100
  m_SceneGUID: 00000000000000000000000000000000
  m_OcclusionCullingData: {fileID: 0}
--- !u!104 &2
RenderSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 10
  m_Fog: 0
  m_FogColor: {r: 0.5, g: 0.5, b: 0.5, a: 1}
  m_FogMode: 3
  m_FogDensity: 0.01
  m_LinearFogStart: 0
  m_LinearFogEnd: 300
  m_AmbientSkyColor: {r: 0.212, g: 0.227, b: 0.259, a: 1}
  m_AmbientEquatorColor: {r: 0.114, g: 0.125, b: 0.133, a: 1}
  m_AmbientGroundColor: {r: 0.047, g: 0.043, b: 0.035, a: 1}
  m_AmbientIntensity: 1
  m_AmbientMode: 0
  m_SubtractiveShadowColor: {r: 0.42, g: 0.478, b: 0.627, a: 1}
  m_SkyboxMaterial: {fileID: 10304, guid: 0000000000000000f000000000000000, type: 0}
  m_HaloStrength: 0.5
  m_FlareStrength: 1
  m_FlareFadeSpeed: 3
  m_HaloTexture: {fileID: 0}
  m_SpotCookie: {fileID: 10001, guid: 0000000000000000e000000000000000, type: 0}
  m_DefaultReflectionMode: 0
  m_DefaultReflectionResolution: 128
  m_ReflectionBounces: 1
  m_ReflectionIntensity: 1
  m_CustomReflection: {fileID: 0}
  m_Sun: {fileID: 0}
  m_UseRadianceAmbientProbe: 0
--- !u!157 &3
LightmapSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 13
  m_BakeOnSceneLoad: 0
  m_GISettings:
    serializedVersion: 2
    m_BounceScale: 1
    m_IndirectOutputScale: 1
    m_AlbedoBoost: 1
    m_EnvironmentLightingMode: 0
    m_EnableBakedLightmaps: 0
    m_EnableRealtimeLightmaps: 0
  m_LightmapEditorSettings:
    serializedVersion: 12
    m_Resolution: 2
    m_BakeResolution: 40
    m_AtlasSize: 1024
    m_AO: 0
    m_AOMaxDistance: 1
    m_CompAOExponent: 1
    m_CompAOExponentDirect: 0
    m_ExtractAmbientOcclusion: 0
    m_Padding: 2
    m_LightmapParameters: {fileID: 0}
    m_LightmapsBakeMode: 1
    m_TextureCompression: 1
    m_ReflectionCompression: 2
    m_MixedBakeMode: 2
    m_BakeBackend: 2
    m_PVRSampling: 1
    m_PVRDirectSampleCount: 32
    m_PVRSampleCount: 512
    m_PVRBounces: 2
    m_PVREnvironmentSampleCount: 256
    m_PVREnvironmentReferencePointCount: 2048
    m_PVRFilteringMode: 1
    m_PVRDenoiserTypeDirect: 2
    m_PVRDenoiserTypeIndirect: 2
    m_PVRDenoiserTypeAO: 2
    m_PVRFilterTypeDirect: 0
    m_PVRFilterTypeIndirect: 0
    m_PVRFilterTypeAO: 0
    m_PVREnvironmentMIS: 1
    m_PVRCulling: 1
    m_PVRFilteringGaussRadiusDirect: 1
    m_PVRFilteringGaussRadiusIndirect: 1
    m_PVRFilteringGaussRadiusAO: 1
    m_PVRFilteringAtrousPositionSigmaDirect: 0.5
    m_PVRFilteringAtrousPositionSigmaIndirect: 2
    m_PVRFilteringAtrousPositionSigmaAO: 1
    m_ExportTrainingData: 0
    m_TrainingDataDestination: TrainingData
    m_LightProbeSampleCountMultiplier: 4
  m_LightingDataAsset: {fileID: 0}
  m_LightingSettings: {fileID: 0}
--- !u!196 &4
NavMeshSettings:
  serializedVersion: 2
  m_ObjectHideFlags: 0
  m_BuildSettings:
    serializedVersion: 3
    agentTypeID: 0
    agentRadius: 0.5
    agentHeight: 2
    agentSlope: 45
    agentClimb: 0.4
    ledgeDropHeight: 0
    maxJumpAcrossDistance: 0
    minRegionArea: 2
    manualCellSize: 0
    cellSize: 0.16666667
    manualTileSize: 0
    tileSize: 256
    buildHeightMesh: 0
    maxJobWorkers: 0
    preserveTilesOutsideBounds: 0
    debug:
      m_Flags: 0
  m_NavMeshData: {fileID: 0}
"""


def rect_yaml(name, r, indent='  '):
    x, y, w, h = r
    return (f"{indent}{name}:\n{indent}  serializedVersion: 2\n{indent}  x: {f(x)}\n{indent}  y: {f(y)}\n"
            f"{indent}  width: {f(w)}\n{indent}  height: {f(h)}\n")


def world_rect(box_px, margin=6):
    """Prostokąt pikseli zdjęcia -> Rect świata (x, y, w, h)."""
    x0, y0, x1, y1 = box_px
    x0 -= margin; y0 -= margin; x1 += margin; y1 += margin
    return ((x0 - 470.5) * 0.01, (836 - y1) * 0.01, (x1 - x0) * 0.01, (y1 - y0) * 0.01)


def main():
    uklad = load_json(WORK / 'uklad.json')
    spec = load_json(TOOLS / 'obiekty.json')
    katalog = load_json(ROOT / 'Tools/SceneLoop/W2/Source/r8/katalog-odblokowan-r8.json')
    ceny = {w['id']: w['monety'] for w in katalog['wpisy']}
    L = np.load(WORK / 'etykiety.npy')
    podloze = np.load(WORK / 'podloze.npz')

    # Foldery.
    for folder in ['Assets/Art/Mapa', 'Assets/Art/Mapa/Podloze', 'Assets/Art/Mapa/Obiekty', 'Assets/Art/Mapa/Biblioteka', 'Assets/Art/Mapa/Las',
                   'Assets/Scenes/Mapa', 'Assets/Scripts/Mapa', 'Assets/Editor/Mapa']:
        ensure(ROOT / folder)
        write(ROOT / (folder + '.meta'), FOLDER_META.format(g=guid(folder)))
    # Skrypty.
    sg = {}
    for p in sorted((ROOT / 'Assets/Scripts/Mapa').glob('*.cs')) + sorted((ROOT / 'Assets/Editor/Mapa').glob('*.cs'))             + [ROOT / 'Assets/Tests/EditMode/MapaOgroduTests.cs']:
        rel = p.relative_to(ROOT).as_posix()
        sg[p.stem] = guid(rel)
        write(p.with_suffix('.cs.meta'), SCRIPT_META.format(g=sg[p.stem]))

    # Tekstury.
    g_ground = guid('Assets/Art/Mapa/Podloze/mapa_podloze.png')
    write(ART / 'Podloze/mapa_podloze.png.meta', texture_meta(g_ground, 1, pivot=(0.5, 0.5), alignment=0))
    pages = sorted(set(s['strona'] for s in uklad['sprite']))
    g_pages = {}
    for p in pages:
        path = f'Assets/Art/Mapa/Obiekty/mapa_obiekty_{p}.png'
        g_pages[p] = guid(path)
        entries = [(s['id'], (s['rect']['x'], s['rect']['y'], s['rect']['w'], s['rect']['h']),
                    (s['pivot']['x'], s['pivot']['y']), s['internalID']) for s in uklad['sprite'] if s['strona'] == p]
        write(ROOT / (path + '.meta'), texture_meta(g_pages[p], 2, entries))

    lib = export_library(uklad, L)
    las = load_json(WORK / 'las.json')
    g_las = guid('Assets/Art/Mapa/Las/mapa_las.png')
    las_entries = [(s['nazwa'], (s['rect']['x'], s['rect']['y'], s['rect']['w'], s['rect']['h']),
                    (s['pivot']['x'], s['pivot']['y']), stable('las/' + s['nazwa'])) for s in las['sprite']]
    write(ART / 'Las/mapa_las.png.meta', texture_meta(g_las, 2, las_entries, size=1024))
    las_ids = {n: iid for n, _, _, iid in las_entries}
    g_pasy = {}
    for k in las['pasy']:
        g_pasy[k] = guid(f'Assets/Art/Mapa/Las/las_{k}.png')
        write(ART / f'Las/las_{k}.png.meta', texture_meta(g_pasy[k], 1, pivot=(0.5, 0.5), alignment=0, size=2048))
    # Biblioteka drzew (biblioteka.py) — pojedyncze sprite'y z pivotem u podstawy pnia.
    for e in load_json(WORK / 'biblioteka_drzew.json'):
        g = guid('Assets/Art/Mapa/Biblioteka/' + e['nazwa'] + '.png')
        write(ART / 'Biblioteka' / (e['nazwa'] + '.png.meta'), texture_meta(g, 1, pivot=tuple(e['pivot']), alignment=9, size=2048))
        lib.append((e['nazwa'], {'x': e['pivot'][0], 'y': e['pivot'][1]}))

    # Miejsca: obszar dotyku = suma ramek konstrukcji miejsca; cena = suma wpisów katalogu.
    struct = [s for s in uklad['sprite'] if s['zrodlo'] == 'adnotacja']
    miejsca = []
    for mid, m in spec['miejsca'].items():
        if mid == 'las':
            continue
        boxes = [s['box_zdjecie'] for s in struct if s['miejsce'] == mid]
        if not boxes:
            continue
        box = [min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes)]
        tab = next((s['id'] for s in struct if s['miejsce'] == mid and s['typ'] in ('tabliczka', 'drogowskaz')), '')
        miejsca.append({
            'id': mid, 'nazwa': m['nazwa'], 'opis': m.get('opis', ''), 'stopien': m['stopien'],
            'monety': sum(ceny.get(k, 0) for k in m['katalog']), 'katalog': m['katalog'],
            'obszar': dict(zip('xywh', [round(v, 4) for v in world_rect(box)])), 'tabliczka': tab,
            'rdzen': mid == 'rdzen',
        })
    W2, H2 = uklad['rozmiar_2x']
    gx, gy, gw, gh = las['granice_px']
    granice = ((gx - 470.5) * 0.01, (836 - (gy + gh)) * 0.01, gw * 0.01, gh * 0.01)
    ogrod = world_rect((255, 607, 655, 1017), 0)
    # Punkty wody: widoczna woda (nie pod obiektami), co najmniej 6 px od brzegu.
    woda = podloze['woda'] & (L == 0)
    woda = ndimage.binary_erosion(woda, iterations=6)
    ys, xs = np.nonzero(woda)
    rng = np.random.default_rng(5)
    pick = rng.choice(len(xs), size=min(260, len(xs)), replace=False) if len(xs) else []
    punkty = [{'x': round((xs[i] - 470.5) * 0.01, 3), 'y': round((836 - ys[i]) * 0.01, 3)} for i in pick]

    obiekty = [{'id': s['id'], 'typ': s['typ'], 'kategoria': s['kategoria'], 'miejsce': s['miejsce'],
                'strona': s['strona'], 'x': s['pozycja'][0], 'y': s['pozycja'][1], 'kolejnosc': s['kolejnosc'],
                'chroniony': s['chroniony'], 'przod': s['przod']} for s in uklad['sprite']]
    unity_uklad = {
        'wersja': 1,
        'zrodlo': 'ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy.png',
        'podloze': 'Assets/Art/Mapa/Podloze/mapa_podloze.png',
        'atlasy': [f'Assets/Art/Mapa/Obiekty/mapa_obiekty_{p}.png' for p in pages],
        'granice': dict(zip('xywh', [round(v, 4) for v in granice])),
        'ogrod': dict(zip('xywh', [round(v, 4) for v in ogrod])),
        'miejsca': miejsca, 'obiekty': obiekty, 'woda': punkty,
        'las': {
            'arkusz': 'Assets/Art/Mapa/Las/mapa_las.png',
            'pasy': [{'nazwa': k, 'tekstura': f'Assets/Art/Mapa/Las/las_{k}.png',
                      'x': round((px + pw / 2 - 470.5) * 0.01, 4), 'y': round((836 - (py + ph / 2)) * 0.01, 4)}
                     for k, (px, py, pw, ph) in las['pasy'].items()],
            'drzewa': [{'sprite': d['sprite'], 'x': round((d['x'] - 470.5) * 0.01, 4), 'y': round((836 - d['y']) * 0.01, 4),
                        'skala': d['skala'], 'odbicie': d['odbicie'], 'ton': d['ton'], 'kolejnosc': d['kolejnosc']}
                       for d in las['drzewa']],
        },
        'biblioteka': [n for n, _ in lib],
    }
    save_json(ART / 'mapa_uklad.json', unity_uklad)
    write(ART / 'mapa_uklad.json.meta', TEXT_META.format(g=guid('Assets/Art/Mapa/mapa_uklad.json')))

    # Scena.
    sc = Scene()
    cam_go = sc.go('Kamera mapy', pos=(ogrod[0] + ogrod[2] / 2, ogrod[1] + ogrod[3] / 2, -10), tag='MainCamera')
    sc.comp(cam_go, 20, 'Camera', """  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: @GO@}
  m_Enabled: 1
  serializedVersion: 2
  m_ClearFlags: 2
  m_BackGroundColor: {r: 0.47058824, g: 0.65882355, b: 0.28627452, a: 1}
  m_projectionMatrixMode: 1
  m_GateFitMode: 2
  m_FOVAxisMode: 0
  m_Iso: 200
  m_ShutterSpeed: 0.005
  m_Aperture: 16
  m_FocusDistance: 10
  m_FocalLength: 50
  m_BladeCount: 5
  m_Curvature: {x: 2, y: 11}
  m_BarrelClipping: 0.25
  m_Anamorphism: 0
  m_SensorSize: {x: 36, y: 24}
  m_LensShift: {x: 0, y: 0}
  m_NormalizedViewPortRect:
    serializedVersion: 2
    x: 0
    y: 0
    width: 1
    height: 1
  near clip plane: 0.1
  far clip plane: 50
  field of view: 60
  orthographic: 1
  orthographic size: 4.4
  m_Depth: 0
  m_CullingMask:
    serializedVersion: 2
    m_Bits: 4294967295
  m_RenderingPath: -1
  m_TargetTexture: {fileID: 0}
  m_TargetDisplay: 0
  m_TargetEye: 3
  m_HDR: 0
  m_AllowMSAA: 0
  m_AllowDynamicResolution: 0
  m_ForceIntoRT: 0
  m_OcclusionCulling: 1
  m_StereoConvergence: 10
  m_StereoSeparation: 0.022
""")
    sc.comp(cam_go, 81, 'AudioListener', """  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: @GO@}
  m_Enabled: 1
""")
    kam_id = sc.mono(cam_go, sg['MapaKamera'],
                     rect_yaml('granice', granice) + rect_yaml('ogrod', ogrod) +
                     "  najblizej: 1.2\n  czasPrzejscia: 0.45\n  startWOgrodzie: 1\n")

    root = sc.go('MapaOgrodu')
    sc.mono(root, sg['MapaRoot'], f"  kamera: {{fileID: {kam_id}}}\n  czcionka: {{fileID: 12800000, guid: {FONT_GUID}, type: 3}}\n  poziomPodgladu: 0\n")
    pod = sc.go('Podłoże', parent=root)
    sc.sprite(pod, f'{{fileID: 21300000, guid: {g_ground}, type: 3}}', -1000, W2 / PPU, H2 / PPU)
    miejsca_go = sc.go('Miejsca', parent=root)
    place_go = {}
    for m in miejsca:
        place_go[m['id']] = sc.go(m['nazwa'], parent=miejsca_go)
    las_go = sc.go('Las', parent=miejsca_go)
    sr_ids = {}
    for s in sorted(uklad['sprite'], key=lambda s: (s['miejsce'], s['kolejnosc'], s['id'])):
        parent = place_go.get(s['miejsce'], las_go)
        g = sc.go(s['id'], parent=parent, pos=(s['pozycja'][0], s['pozycja'][1], 0))
        ref = f"{{fileID: {s['internalID']}, guid: {g_pages[s['strona']]}, type: 3}}"
        sr = sc.sprite(g, ref, s['kolejnosc'], s['rect']['w'] / PPU, s['rect']['h'] / PPU)
        sr_ids[s['id']] = sr
        sc.mono(g, sg['MapaObiekt'],
                f"  id: {ystr(s['id'])}\n  typ: {ystr(s['typ'])}\n  kategoria: {ystr(s['kategoria'])}\n"
                f"  miejsce: {ystr(s['miejsce'])}\n  chroniony: {int(s['chroniony'])}\n  przod: {int(s['przod'])}\n"
                f"  obraz: {{fileID: {sr}}}\n")
    for m in miejsca:
        kat = ''.join(f"  - {ystr(k)}\n" for k in m['katalog'])
        o = m['obszar']
        sc.mono(place_go[m['id']], sg['MapaMiejsce'],
                f"  id: {ystr(m['id'])}\n  nazwa: {ystr(m['nazwa'])}\n  opis: {ystr(m['opis'])}\n"
                f"  stopien: {m['stopien']}\n  monety: {m['monety']}\n"
                f"  katalog:{(' []' + chr(10)) if not kat else chr(10) + kat}"
                + rect_yaml('obszar', (o['x'], o['y'], o['w'], o['h'])) +
                f"  tabliczka: {{fileID: {sr_ids.get(m['tabliczka'], 0)}}}\n  rdzen: {int(m['rdzen'])}\n")
    las_go = sc.go('Las poza zdjęciem', parent=root)
    for pas in unity_uklad['las']['pasy']:
        k = pas['nazwa']
        px, py, pw, ph = las['pasy'][k]
        g = sc.go('Runo ' + k, parent=las_go, pos=(pas['x'], pas['y'], 0))
        sc.sprite(g, f'{{fileID: 21300000, guid: {g_pasy[k]}, type: 3}}', -1000, pw * 0.01, ph * 0.01)
    las_sprite = {s['nazwa']: s for s in las['sprite']}
    for i, d in enumerate(unity_uklad['las']['drzewa']):
        g = sc.go(f"{d['sprite']} {i:03d}", parent=las_go, pos=(d['x'], d['y'], 0))
        g['scale'] = (-d['skala'] if d['odbicie'] else d['skala'], d['skala'], 1)
        r = las_sprite[d['sprite']]['rect']
        sc.sprite(g, f"{{fileID: {las_ids[d['sprite']]}, guid: {g_las}, type: 3}}", d['kolejnosc'], r['w'] / PPU, r['h'] / PPU, d['ton'])
    woda_go = sc.go('Woda', parent=root)
    pts = ''.join(f"  - {{x: {f(p['x'])}, y: {f(p['y'])}}}\n" for p in punkty)
    sc.mono(woda_go, sg['MapaWoda'], f"  punkty:{(' []' + chr(10)) if not pts else chr(10) + pts}  liczba: 14\n  czasBlysku: 1.6\n")

    write(ROOT / SCENE_PATH, sc.text())
    g_scene = guid(SCENE_PATH)
    write(ROOT / (SCENE_PATH + '.meta'), SCENE_META.format(g=g_scene))

    # Build Settings: mapa jako pierwsza scena (ekran startowy), ogród zostaje w buildzie.
    bs = ROOT / 'ProjectSettings/EditorBuildSettings.asset'
    t = bs.read_text(encoding='utf-8')
    if SCENE_PATH not in t:
        entry = f"  - enabled: 1\n    path: {SCENE_PATH}\n    guid: {g_scene}\n"
        t = t.replace('  m_Scenes:\n', '  m_Scenes:\n' + entry, 1)
        bs.write_text(t, encoding='utf-8', newline='\n')
    print('scena:', SCENE_PATH, 'obiekty:', len(uklad['sprite']), 'miejsca:', len(miejsca),
          'woda:', len(punkty), 'biblioteka:', len(lib))


if __name__ == '__main__':
    main()
