"""Wspólne ścieżki i pomocniki pipeline'u mapy wg zdjęcia (17.10.2026)."""
from pathlib import Path
import json
import os

import cv2
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
REF = ROOT / 'ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy.png'
TOOLS = ROOT / 'Tools/Mapa'
# Wyniki pośrednie (maski, podglądy) — poza repo, odtwarzalne skryptami.
WORK = Path(os.environ.get('MAPA_WORK', ROOT / 'Library/MapaWork'))
ART = ROOT / 'Assets/Art/Mapa'
SCENE_DIR = ROOT / 'Assets/Scenes/Mapa'
EVIDENCE = ROOT / 'Docs/Evidence/Mapa'

SCALE = 2          # sprite'y i podłoże powstają w 2x rozdzielczości zdjęcia
PPU = 200          # 2x piksel = 1/200 jednostki => 1 piksel zdjęcia = 0.01 j.


def ensure(path: Path) -> Path:
    path.mkdir(parents=True, exist_ok=True)
    return path


def load_ref() -> np.ndarray:
    im = cv2.imread(str(REF), cv2.IMREAD_COLOR)
    if im is None:
        raise FileNotFoundError(REF)
    return im


def upscale(im: np.ndarray, k: int = SCALE) -> np.ndarray:
    """Odszumienie artefaktów webp + powiększenie z zachowaniem krawędzi."""
    d = cv2.fastNlMeansDenoisingColored(im, None, 3, 3, 5, 15)
    u = cv2.resize(d, (d.shape[1] * k, d.shape[0] * k), interpolation=cv2.INTER_CUBIC)
    u = cv2.bilateralFilter(u, 5, 20, 3)
    blur = cv2.GaussianBlur(u, (0, 0), 1.2)
    return cv2.addWeighted(u, 1.6, blur, -0.6, 0)


def save_json(path: Path, data) -> None:
    ensure(path.parent)
    path.write_text(json.dumps(data, ensure_ascii=False, indent=1), encoding='utf-8', newline='\n')


def load_json(path: Path):
    return json.loads(path.read_text(encoding='utf-8'))
