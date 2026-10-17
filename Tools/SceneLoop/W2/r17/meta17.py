"""Pliki .meta dla nowych plików W2 r17 (deterministyczny GUID jak w prepare.py W2).

Istniejące .meta nigdy nie są nadpisywane (oryginały i ich importery bez zmian).
Kopie sprite'ów r17 mają mipmapy: w widoku całej mapy drzewa są zmniejszane
kilkukrotnie i bez mipmap migotałyby w Unity.
"""
import hashlib
import re
from pathlib import Path

from assets17 import ROOT


def guid_for(rel):
    return hashlib.md5(('ember-w2:' + rel).encode()).hexdigest()


def sprite_meta(path, ppu, pivot=(.5, .5), mipmaps=False):
    path = Path(path)
    rel = str(path.relative_to(ROOT)).replace('\\', '/')
    meta = Path(str(path) + '.meta')
    guid = guid_for(rel)
    if meta.exists():
        found = re.search(r'^guid: (\w+)', meta.read_text(encoding='utf-8'), re.M)[1]
        return found
    mip = '1' if mipmaps else '0'
    meta.write_text(f'''fileFormatVersion: 2
guid: {guid}
TextureImporter:
  externalObjects: {{}}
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
  isReadable: 0
  textureType: 8
  textureShape: 1
  alphaIsTransparency: 1
  alphaSource: 1
  spriteMode: 1
  spritePixelsToUnits: {ppu}
  spriteMeshType: 0
  alignment: 9
  spritePivot: {{x: {pivot[0]}, y: {pivot[1]}}}
  maxTextureSize: 8192
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  textureCompression: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: {guid}
    internalID: 0
    secondaryTextures: []
    nameFileIdTable: {{}}
''', encoding='utf-8')
    return guid
