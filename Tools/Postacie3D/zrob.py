"""Cała ścieżka jednej postaci: arkusz z Gemini → widoki → ESRGAN → model 3D w Assets/Resources/Postacie3D/<id>.

    PYTHONUTF8=1 MAPA_REALESRGAN="C:/.../rozpakowane" python Tools/Postacie3D/zrob.py arkusz.png <id> \
        [--kolejnosc przod,prawy,tyl,lewy] [--robocze katalog] [--wyjscie Assets/Resources/Postacie3D]

Arkusze i widoki (źródła) trzymamy w Tools/Postacie3D/koncepty/<id>/, żeby model dało się odtworzyć bez Gemini.
"""
import argparse
import os
import shutil
import subprocess
import sys
from pathlib import Path

from PIL import Image

TU = Path(__file__).resolve().parent
sys.path.insert(0, str(TU))
import koncepty  # noqa: E402
import model3d   # noqa: E402


def esrgan(sciezka, narzedzie, wysokosc=1000):
    """Widok ×4 modelem x4plus-anime (jak piksele mapy), potem do `wysokosc` px (Lanczos)."""
    if narzedzie:
        exe = Path(narzedzie) / 'realesrgan-ncnn-vulkan.exe'
        tmp = sciezka.with_name(sciezka.stem + '_x4.png')
        subprocess.run([str(exe), '-i', str(sciezka), '-o', str(tmp), '-n', 'realesrgan-x4plus-anime', '-s', '4',
                        '-m', str(Path(narzedzie) / 'models')], check=True, capture_output=True)
        im = Image.open(tmp).convert('RGBA')
        tmp.unlink()
    else:
        im = Image.open(sciezka).convert('RGBA')
    s = wysokosc / im.height
    im.resize((round(im.width * s), wysokosc), Image.LANCZOS).save(sciezka)


def main(argv=None):
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('arkusz', type=Path)
    p.add_argument('id')
    p.add_argument('--kolejnosc', default='przod,prawy,tyl,lewy')
    p.add_argument('--robocze', type=Path, default=TU / 'koncepty')
    p.add_argument('--wyjscie', type=Path, default=TU.parents[1] / 'Assets/Resources/Postacie3D')
    a = p.parse_args(argv)
    kat = a.robocze / a.id
    kat.mkdir(parents=True, exist_ok=True)
    if a.arkusz.resolve() != (kat / 'arkusz.png').resolve():
        shutil.copy(a.arkusz, kat / 'arkusz.png')
    koncepty.main([str(kat / 'arkusz.png'), str(a.robocze), a.id, '--kolejnosc', a.kolejnosc])
    narzedzie = os.environ.get('MAPA_REALESRGAN')
    for w in model3d.WIDOKI:
        esrgan(kat / f'{w}.png', narzedzie)
    return model3d.main([str(a.robocze), a.id, '--wyjscie', str(a.wyjscie)])


if __name__ == '__main__':
    sys.exit(main())
