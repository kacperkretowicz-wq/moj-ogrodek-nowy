"""Wspólne ścieżki i pomocniki pipeline'u mapy wg zdjęcia (17.10.2026)."""
from pathlib import Path
import json
import os
import shutil

import cv2
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
REF = ROOT / 'ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy.png'
# Zdjęcie wyostrzone AI 4x (Real-ESRGAN x4plus-anime, wyostrz.py) — źródło pikseli assetów.
# Segmentacja dalej pracuje na zdjęciu 1x (REF); brak pliku = klasyczne powiększenie (miękkie).
REF_AI = ROOT / 'ArtDirection/References/Mapa_2026-10-17/wzorzec_mapy_ai_x4.png'
TOOLS = ROOT / 'Tools/Mapa'
# Wyniki pośrednie (maski, podglądy) — w Library/ (poza repo).
WORK = Path(os.environ.get('MAPA_WORK', ROOT / 'Library/MapaWork'))
# Kopia danych roboczych w repo (zapisz_prace.py): podział zdjęcia z segmentuj.py, którego nie uruchamiamy ponownie
# (zamrożone maski i sylwetki zależą od niego), i obrazy robocze. Świeży klon / nowy komputer nie ma Library/ —
# wtedy odtwarzamy z kopii, żeby pipeline dał tę samą mapę.
PRACA_REPO = Path(__file__).resolve().parent / 'praca'
if not WORK.exists() and PRACA_REPO.is_dir():
    shutil.copytree(PRACA_REPO, WORK)
ART = ROOT / 'Assets/Art/Mapa'
SCENE_DIR = ROOT / 'Assets/Scenes/Mapa'
EVIDENCE = ROOT / 'Docs/Evidence/Mapa'

SCALE = 3          # sprite'y i podłoże powstają w 3x rozdzielczości zdjęcia (kadr Ogród ≈ 1 teksel na piksel telefonu)
PPU = 100 * SCALE  # 1 piksel zdjęcia = 0.01 j. świata niezależnie od skali
# Obraz roboczy w skali SCALE (cache budowany przez buduj.py, czytany przez pozostałe kroki).
OBRAZ = WORK / f'wzorzec_{SCALE}x.png'


def ensure(path: Path) -> Path:
    path.mkdir(parents=True, exist_ok=True)
    return path


def load_ref() -> np.ndarray:
    im = cv2.imread(str(REF), cv2.IMREAD_COLOR)
    if im is None:
        raise FileNotFoundError(REF)
    return im


def upscale(im: np.ndarray, k: int = SCALE) -> np.ndarray:
    """Zdjęcie w skali k: z wyostrzonego AI 4x (zmniejszenie INTER_AREA), a bez niego klasycznie
    (odszumienie artefaktów webp + powiększenie z zachowaniem krawędzi)."""
    ai = cv2.imread(str(REF_AI), cv2.IMREAD_COLOR) if REF_AI.exists() else None
    if ai is not None and ai.shape[1] == im.shape[1] * 4 and ai.shape[0] == im.shape[0] * 4:
        return cv2.resize(ai, (im.shape[1] * k, im.shape[0] * k), interpolation=cv2.INTER_AREA if k < 4 else cv2.INTER_CUBIC)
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
