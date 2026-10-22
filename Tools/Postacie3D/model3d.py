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
    python Tools/Postacie3D/model3d.py <katalog_konceptow> <id> --tylko-kolor   # tylko krok 3 na istniejącym model.bytes

Kolor (22.10.2026): sylwetka bryły dopasowana do sylwetki rysunku wiersz po wierszu, widok maluje tylko to, co z niego
widać (z-bufor) i co leży w sylwetce rysunku, sektory widoków zamiast mieszania cos⁴ (bez półprzezroczystych
„podwójnych” rysów przy 3/4), brzeg rysunku w atlasie zastąpiony wnętrzem (bez białej obwódki i ciemnych plam).
Atlas (22.10.2026 wieczorem): mipmapy filtrem Kaisera (ostrzejsze przy pomniejszeniu na mapie), ASTC 4×4 na telefonie.
Rzut widoków pod kątem kamery mapy (15°) sprawdzony i odrzucony: twarz z przodu podobna, ale rondo dostawało po bokach
kolor skóry, a widoki 3/4 bardziej się rozjeżdżały; twarz pod rondem odsłonił kontur tylko poza sylwetką (shader).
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
    uvs, wagi, maski = [], [], []
    pelne = np.zeros((ATLAS_KOM * 2, ATLAS_KOM * 2), bool)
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
        alfa = _czysta_sylwetka(np.asarray(img)[..., 3] > 128)
        pelne[oy:oy + img.height, ox:ox + img.width] |= ndimage.binary_erosion(alfa & (np.asarray(img)[..., 3] > 200), iterations=ZJEDZ_BRZEG)
        # Sylwetka bryły i rysunku dopasowana wiersz po wierszu (zwłaszcza profile: kształt Hunyuan3D ma inne
        # proporcje niż rysunek, więc twarz i przód sukni z profilu lądowały na boku głowy i tułowia).
        px = ox + _dopasuj_wiersze(px - ox, py - oy, m.faces, alfa)
        # Powierzchnie patrzące w górę (czubek kapelusza, rondo, ramiona) widać z kamery mapy z góry, a rzut z boku
        # trafiłby w twarz albo tło: bierzemy kolor tuż pod górną krawędzią sylwetki w tej kolumnie widoku.
        gora = np.where(alfa.any(0), alfa.argmax(0), img.height - 1).astype(np.float32)
        kol = np.clip((px - ox).astype(int), 0, img.width - 1)
        py_gora = oy + gora[kol] + 0.04 * img.height
        t = np.clip((n[:, 1] - 0.35) / 0.35, 0, 1)
        t = t * t * (3 - 2 * t)
        # tylko przy górnej krawędzi (czubek, rondo); barki pod rondem zostają przy zwykłym rzucie
        t *= np.clip(1 - (py - py_gora) / (0.10 * img.height), 0, 1)
        py = py * (1 - t) + np.maximum(py_gora, np.minimum(py, py_gora + 0.06 * img.height)) * t
        uvs.append(np.stack([px / atlas.width, 1 - py / atlas.height], 1))
        # Widok maluje tylko to, co z niego widać (z-bufor) i co leży w sylwetce rysunku: bez tego profil malował bok
        # tułowia ręką z rysunku, a ręka dostawała tło — przy 3/4 postać miała „podwójne” ręce, twarze i nogi.
        rzut_px = np.stack([px - ox, (1 - p[:, 1]) * img.height], 1)   # piksele obrazu widoku (przed poprawką czubka)
        widac = _widac_z_widoku(m.vertices, m.faces, w, rzut_px, img.width, img.height)
        w_sylwetce = ndimage.binary_dilation(alfa, iterations=3)[
            np.clip(rzut_px[:, 1].astype(int), 0, img.height - 1), np.clip(rzut_px[:, 0].astype(int), 0, img.width - 1)]
        wagi.append(_sektor_widoku(n, w))
        maski.append((widac & w_sylwetce).astype(np.float32))
    W0 = np.stack(wagi, 1)
    M = _wygladz_po_siatce(np.stack(maski, 1), m.faces, len(m.vertices), WYGLADZANIE_MASKI)
    W = W0 * M ** 2
    # Wierzchołek niewidoczny z żadnego widoku (pod pachą, między nogami): kolor jak dawniej, z samej normalnej.
    brak = W.sum(1) < 1e-3
    W[brak] = W0[brak]
    W += 1e-4
    W /= W.sum(1, keepdims=True)
    # Atlas: tło dopełnione kolorem sąsiada (bez ciemnych/jasnych obwódek przy filtrowaniu). Półprzezroczysty brzeg
    # rysunku po wycięciu tła jest jasny (biała obwódka na krawędzi bryły), więc też go zastępujemy wnętrzem.
    a = np.asarray(atlas).astype(np.float32)
    pusto = ~pelne
    _, (iy, ix) = ndimage.distance_transform_edt(pusto, return_indices=True)
    a[..., :3] = a[iy, ix, :3]
    a[..., 3] = 255
    return Image.fromarray(a.astype(np.uint8), 'RGBA'), uvs, W


# Sektory widoków (kąt normalnej w poziomie, 0° = przód): rysunek z przodu maluje do ±KAT_PRZODU, tył od 180−KAT_TYLU,
# profile resztę; przejście ±PAS_PRZEJSCIA. Dawniej cos⁴ normalnej: przy 3/4 przód i profil po połowie, a rysunki
# nie zgadzają się co do piksela — półprzezroczyste „podwójne” nosy, oczy i ręce.
KAT_PRZODU, KAT_TYLU, PAS_PRZEJSCIA = 62.0, 55.0, 9.0
# Brzeg rysunku (jasna obwódka po wycięciu tła i ciemny kontur) zastępowany wnętrzem: kontur bryły rysuje shader,
# a rzut tuż przy krawędzi albo w szczelinie (pacha, między nogami) brał kontur i malował ciemne plamy na bryle.
ZJEDZ_BRZEG = 5


def _sektor_widoku(n, widok):
    fi = np.degrees(np.arctan2(n[:, 0], n[:, 2]))          # +90° = lewy profil postaci (+x), −90° = prawy
    a = np.abs(fi)

    def krok(x):
        t = np.clip(x / PAS_PRZEJSCIA * .5 + .5, 0, 1)
        return t * t * (3 - 2 * t)
    przod = krok(KAT_PRZODU - a)
    tyl = krok(a - (180 - KAT_TYLU))
    if widok == 'przod':
        sektor = przod
    elif widok == 'tyl':
        sektor = tyl
    else:
        bok = np.clip(1 - przod - tyl, 0, 1)
        sektor = bok * (fi > 0) if widok == 'lewy' else bok * (fi <= 0)
    # Powierzchnie patrzące w górę (rondo, czubek, ramiona): kierunek w poziomie jest tam przypadkowy, a profil widzi
    # rondo na krawędzi (sam kontur) — jak dawniej mieszanka widoków według cos⁴ normalnej.
    wzwyz = np.clip((n[:, 1] - 0.45) / 0.3, 0, 1)
    wzwyz = wzwyz * wzwyz * (3 - 2 * wzwyz)
    cos4 = np.clip(n @ KIERUNEK[widok], 0, 1) ** 4
    suma = sum(np.clip(n @ KIERUNEK[w], 0, 1) ** 4 for w in WIDOKI) + 1e-6
    return sektor * (1 - wzwyz) + cos4 / suma * wzwyz
WYGLADZANIE_MASKI = 3      # przejścia między widokami po sąsiedztwie siatki (bez twardych szwów)


def _czysta_sylwetka(alfa):
    """Sylwetka postaci bez śmieci po wycięciu z arkusza (cienkie pionowe kreski na brzegu kadru, okruchy sąsiednich
    widoków): otwarcie morfologiczne i tylko duże spójne części; szczegóły postaci zostają z oryginału."""
    otwarta = ndimage.binary_opening(alfa, iterations=3)
    lab, n = ndimage.label(otwarta)
    if n == 0:
        return alfa
    pola = ndimage.sum(otwarta, lab, range(1, n + 1))
    duze = np.isin(lab, 1 + np.nonzero(pola >= 0.02 * pola.max())[0])
    return alfa & ndimage.binary_dilation(duze, iterations=4)


def _zakres_wierszy(maska):
    """Lewa i prawa krawędź sylwetki w każdym wierszu (NaN, gdy wiersz pusty)."""
    jest = maska.any(1)
    lewa = np.where(jest, maska.argmax(1), np.nan).astype(np.float64)
    prawa = np.where(jest, maska.shape[1] - 1 - maska[:, ::-1].argmax(1), np.nan).astype(np.float64)
    return lewa, prawa + 1


def _dopasuj_wiersze(x, y, f, alfa, sigma=2.5):
    """x (piksele obrazu widoku) przemapowane tak, by w każdym wierszu krawędzie sylwetki bryły trafiły w krawędzie
    sylwetki rysunku (liniowo między nimi); krawędzie wygładzone w pionie, puste wiersze z sąsiadów."""
    from PIL import ImageDraw
    wys, szer = alfa.shape
    mimg = Image.new('L', (szer, wys), 0)
    d = ImageDraw.Draw(mimg)
    for t in f:
        d.polygon([(x[i], y[i]) for i in t], fill=255)
    lm, pm = _zakres_wierszy(np.asarray(mimg) > 0)
    ld, pd = _zakres_wierszy(alfa)
    r = np.arange(wys)

    def wypelnij(a):
        ok = ~np.isnan(a)
        return np.interp(r, r[ok], a[ok]) if ok.any() else np.zeros(wys)
    lm, pm, ld, pd = (ndimage.gaussian_filter1d(wypelnij(a), sigma, mode='nearest') for a in (lm, pm, ld, pd))
    w = np.clip(y, 0, wys - 1)
    Lm, Pm, Ld, Pd = (np.interp(w, r, a) for a in (lm, pm, ld, pd))
    return Ld + (x - Lm) * (Pd - Ld) / np.maximum(1e-3, Pm - Lm)


def _widac_z_widoku(v, f, widok, rzut_px, szer, wys, skala=0.5, tolerancja=0.012):
    """Czy wierzchołek widać z kamery widoku: z-bufor rzutu ortogonalnego (rozdzielczość skala × obraz widoku)."""
    d = KIERUNEK[widok]
    glebia = -(v @ d)                                  # mniejsza = bliżej kamery widoku
    P = rzut_px * skala
    W_, H_ = int(szer * skala) + 2, int(wys * skala) + 2
    zb = np.full((H_, W_), np.inf, np.float32)
    tri = P[f]
    tz = glebia[f]
    for t in range(len(f)):
        a, b, c = tri[t]
        x0, x1 = int(max(0, np.floor(min(a[0], b[0], c[0])))), int(min(W_ - 1, np.ceil(max(a[0], b[0], c[0]))))
        y0, y1 = int(max(0, np.floor(min(a[1], b[1], c[1])))), int(min(H_ - 1, np.ceil(max(a[1], b[1], c[1]))))
        if x1 < x0 or y1 < y0:
            continue
        e = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        if abs(e) < 1e-9:
            continue
        xs, ys = np.meshgrid(np.arange(x0, x1 + 1) + .5, np.arange(y0, y1 + 1) + .5)
        w0 = ((b[0] - xs) * (c[1] - ys) - (b[1] - ys) * (c[0] - xs)) / e
        w1 = ((c[0] - xs) * (a[1] - ys) - (c[1] - ys) * (a[0] - xs)) / e
        w2 = 1 - w0 - w1
        mk = (w0 >= 0) & (w1 >= 0) & (w2 >= 0)
        z = w0 * tz[t, 0] + w1 * tz[t, 1] + w2 * tz[t, 2]
        okno = zb[y0:y1 + 1, x0:x1 + 1]
        mk &= z < okno
        okno[mk] = z[mk]
    # łagodnie przy krawędziach sylwetki: najdalsza głębia z sąsiedztwa 3×3 (tło = widać)
    zb = ndimage.maximum_filter(np.where(np.isfinite(zb), zb, 1e9), size=3)
    ix = np.clip(P[:, 0].astype(int), 0, W_ - 1)
    iy = np.clip(P[:, 1].astype(int), 0, H_ - 1)
    return glebia <= zb[iy, ix] + tolerancja


def _wygladz_po_siatce(x, f, n, razy):
    """Średnia z sąsiadami (krawędzie trójkątów), razy × — miękkie przejścia masek widoków."""
    from scipy import sparse
    i = np.concatenate([f[:, 0], f[:, 1], f[:, 2], f[:, 1], f[:, 2], f[:, 0]])
    j = np.concatenate([f[:, 1], f[:, 2], f[:, 0], f[:, 0], f[:, 1], f[:, 2]])
    A = sparse.csr_matrix((np.ones(len(i), np.float32), (i, j)), shape=(n, n))
    A.data[:] = 1
    A = A + sparse.identity(n, np.float32, format='csr')
    A = sparse.diags(1 / np.asarray(A.sum(1)).ravel()) @ A
    for _ in range(razy):
        x = A @ x
    return x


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
        # Względem najbliższego odcinka: daleko od wszystkich kości exp nie znika do zera (wierzchołek bez wag).
        w = np.exp(-(d ** 2 - (d ** 2).min(1, keepdims=True)) / sigma ** 2)
        w /= w.sum(1, keepdims=True)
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
    tw /= np.maximum(tw.sum(1, keepdims=True), 1e-30)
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


def wczytaj_mp3d(sciezka):
    """Odczyt model.bytes (format zapisz()): siatka, kości i wagi skóry — do ponownego kolorowania bez Hunyuan3D."""
    from types import SimpleNamespace
    b = Path(sciezka).read_bytes()
    assert b[:4] == b'MP3D'
    _, nv, nf, nb = struct.unpack_from('<iiii', b, 4)
    o = 20

    def czytaj(typ, n, k):
        nonlocal o
        a = np.frombuffer(b, typ, n * k, o).reshape(n, k) if k > 1 else np.frombuffer(b, typ, n, o)
        o += 4 * n * k
        return a.copy()
    v = czytaj('<f4', nv, 3).astype(np.float64)
    nrm = czytaj('<f4', nv, 3).astype(np.float64)
    for _ in range(4):
        czytaj('<f4', nv, 2)
    czytaj('<f4', nv, 4)
    ki, kw = czytaj('<i4', nv, 4), czytaj('<f4', nv, 4)
    f = czytaj('<i4', nf, 3)
    czytaj('<i4', nb, 1)
    poz = czytaj('<f4', nb, 3)
    return SimpleNamespace(vertices=v, vertex_normals=nrm, faces=f), ki, kw, poz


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
    mipMapMode: 1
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
    """.meta Unity ze stałymi GUID: foldery, model.bytes (TextAsset), atlas.png (mipmapy Kaisera, ASTC 4×4 na telefonie:
    przy 6×6 cienkie kreski rysunku na postaci wysokości ok. 200 px rozmywały się)."""
    for folder in (out.parent, out):
        meta = folder.with_name(folder.name + '.meta')
        if not meta.exists():
            meta.write_text(META_FOLDER.format(guid=_guid('folder/' + folder.name)), encoding='utf-8', newline='\n')
    (out / 'model.bytes.meta').write_text(META_BYTES.format(guid=_guid(out.name + '/model.bytes')), encoding='utf-8', newline='\n')
    platformy = ''.join(META_PLATFORMA.format(cel=c, fmt=f, over=o) for c, f, o in
                        (('DefaultTexturePlatform', -1, 0), ('Standalone', -1, 0), ('Android', 48, 1), ('iOS', 48, 1)))
    (out / 'atlas.png.meta').write_text(META_ATLAS.format(guid=_guid(out.name + '/atlas.png'), platformy=platformy),
                                        encoding='utf-8', newline='\n')


def main(argv=None):
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('koncepty', type=Path)
    p.add_argument('id')
    p.add_argument('--glb', type=Path)
    p.add_argument('--trojkaty', type=int, default=CEL_TROJKATOW)
    p.add_argument('--wyjscie', type=Path, default=ROOT / 'Assets/Resources/Postacie3D')
    p.add_argument('--tylko-kolor', action='store_true',
                   help='przelicz tylko kolor widoków (UV, wagi widoków, atlas) istniejącego model.bytes; siatka, kości i wagi skóry bez zmian')
    a = p.parse_args(argv)
    kat = a.koncepty / a.id
    if a.tylko_kolor:
        out = a.wyjscie / a.id
        m, ki, kw, poz = wczytaj_mp3d(out / 'model.bytes')
        atlas, uvs, W = atlas_i_uv(m, kat)
        zapisz(out / 'model.bytes', m, uvs, W, ki, kw, poz)
        atlas.save(out / 'atlas.png', optimize=True)
        print(f'{a.id}: kolor przeliczony ({len(m.vertices)} wierzch.)')
        return 0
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
