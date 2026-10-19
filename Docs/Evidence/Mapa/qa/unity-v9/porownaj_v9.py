"""Porównanie póz dotyku kęp V8 -> V9 (19.10.2026): pierścień AA obrysu w sprite'cie i podłoże Telea.

V8: rendery DiagnostykaKep z 18.10 nie są w repo, ale zapisane porównania (`unity-v8/porownanie-*.png`)
zawierają je 1:1 w skali 2x NEAREST (wiersz „V8”) — odzyskujemy je co drugim pikselem, bajtowo.
V9: `MapaNarzedzia.DiagnostykaKep -qaDir Logs/MapaKepy-v9` (ten sam kadr i dx). Metryki i rysunek
z funkcji `../sylwetki/unity-v8/porownaj.py` (odsłonięte piksele, pasy ΔL, duchy obrysu).
Użycie: python porownaj_v9.py  (z katalogu repo, venv z Tools/Mapa/requirements.txt).
"""
import importlib.util
import json
from pathlib import Path

import numpy as np
from PIL import Image

TU = Path(__file__).resolve().parent
ROOT = TU.parents[4]
spec = importlib.util.spec_from_file_location('v8', TU.parent / 'sylwetki/unity-v8/porownaj.py')
v8 = importlib.util.module_from_spec(spec)
spec.loader.exec_module(v8)

V9 = ROOT / 'Logs/MapaKepy-v10'
v8.V8 = V9                                   # kotwica kadru (kepy.txt): ten sam kadr w V8 i V9
ZRODLA = {'074': TU.parent / 'podloze-odsloniecie/unity-v8/porownanie-074.png',
          '086': TU.parent / 'sylwetki/unity-v8/porownanie-086.png',
          '051': TU.parent / 'sylwetki/unity-v8/porownanie-051.png',
          '053': TU.parent / 'sylwetki/unity-v8/porownanie-053.png'}
POZY = {'base': 0, 'prawo': 1, 'lewo': 3}      # kolumny wiersza V8: base, prawo, prawo-odsł., lewo, lewo-odsł.


def odzyskaj_v8(t):
    """Rendery V8 z rysunku (5 kafli na wiersz, podpis 16 px, odstęp 6) i przesunięcie do kadru V9:
    kadr V9 bywa o 1–2 teksele szerszy (pierścień AA w sprite'cie poszerza bounds kępy), więc
    dopasowujemy całkowite przesunięcie o najmniejszej medianie różnicy póz base."""
    b9 = v8.wczytaj(V9, t, 'base')
    fig = np.asarray(Image.open(ZRODLA[t]).convert('RGB')).astype(np.int16)
    w = (fig.shape[1] - 4 * 6) // 10
    h = (fig.shape[0] - (2 if t == '074' else 3) * 6 - (2 if t == '074' else 3) * 16) // (4 if t == '074' else 6)
    y = (2 * h + 16) + 6 + 16                    # wiersz V8 (drugi), pod paskiem podpisu
    surowe = {p: fig[y:y + 2 * h:2, k * (2 * w + 6):k * (2 * w + 6) + 2 * w:2] for p, k in POZY.items()}
    najlepsze = None
    for dy in range(-4, 5):
        for dx in range(-4, 5):
            q = v8.przesun(surowe['base'], dx, dy, b9.shape[:2])
            ok = q[..., 0] > -1000
            if ok.mean() < 0.9:
                continue
            blad = float(np.median(np.abs(q - b9).max(axis=2)[ok]))
            if najlepsze is None or blad < najlepsze[0]:
                najlepsze = (blad, dx, dy)
    _, dx, dy = najlepsze
    return {p: np.where((a := v8.przesun(v, dx, dy, b9.shape[:2])) < 0, 40, a) for p, v in surowe.items()}, (w, h, dx, dy, najlepsze[0])


def main():
    metryki = {'zrodla': {'v8': 'odzyskane z unity-v8/porownanie-*.png (2x NEAREST)', 'v9': 'Logs/MapaKepy-v9'}, 'drzewa': {}}
    for t, nazwa in v8.DRZEWA.items():
        stare, (w8, h8, sx, sy, blad) = odzyskaj_v8(t)
        nowe = {p: v8.wczytaj(V9, t, p) for p in POZY}
        m = {'kadr_v8': [w8, h8], 'kadr_v9': list(nowe['base'].shape[1::-1]), 'przesuniecie_v8': [sx, sy],
             'mediana_roznicy_base': blad, 'pozy': {}}
        wiersze = []
        maska = v8.maska_v8(t, nazwa, nowe['base'].shape[:2])[0] if nazwa else None
        for wer, zb in (('V8', stare), ('V9', nowe)):
            base = zb['base']
            wiersz = [v8.kafel(base, f'{wer} {t} base')]
            for poza, dx in v8.POZY.items():
                p = zb[poza]
                R = v8.odsloniete(base, p, dx)
                ps = v8.pasy(R, p, dx)
                dl = np.array([a - c for a, c, _ in ps]) if ps else np.zeros(0)
                wpis = {'odsloniete_px': int(R.sum()), 'wiersze_pasow': len(ps),
                        'srednie_dL': round(float(dl.mean()), 1) if dl.size else None,
                        'wiersze_jasniejsze_o_25': int((dl > 25).sum())}
                if maska is not None:
                    wpis['duchy_obrysu'] = v8.duchy(p, dx, maska)[1]
                m['pozy'].setdefault(poza, {})[wer] = wpis
                wiersz.append(v8.kafel(p, f'{wer} {poza} dx {dx:+.1f}'))
                zazn = p.copy()
                zazn[R] = (zazn[R] * 0.3 + np.array([255, 0, 255]) * 0.7).astype(np.int16)
                wiersz.append(v8.kafel(zazn, f'{wer} {poza}: odsloniete'))
            wiersze.append(wiersz)
        zbl = []
        for wer, zb in (('V8', stare), ('V9', nowe)):
            zbl.append([v8.kafel(zb[poza][y0:y1, x0:x1], f'{wer} {poza}', skala=4) for poza, (x0, y0, x1, y1) in v8.ZBLIZENIA[t]])
        v8.siatka(wiersze).save(TU / f'porownanie-{t}.png')
        v8.siatka(zbl).save(TU / f'zblizenie-{t}.png')
        metryki['drzewa'][t] = m
    tekst = json.dumps(metryki, ensure_ascii=False, indent=1)
    (TU / 'metryki.json').write_text(tekst, encoding='utf-8', newline='\r\n')
    print(tekst)


if __name__ == '__main__':
    main()
