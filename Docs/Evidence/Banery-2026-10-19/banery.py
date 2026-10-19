"""Makiety banerów HUD (propozycje do akceptacji, 19.10.2026) — rysowane na prawdziwych kadrach gry.

Użycie z katalogu repo (venv z Tools/Mapa/requirements.txt): python Docs/Evidence/Banery-2026-10-19/banery.py
Grafiki: Assets/ImportedEmber/Inbox (rozety, wstęgi, dymek), atlas UI mapy, Assets/Fonts/Baloo2-Bold.ttf;
opisy plansz czcionką Segoe UI (Windows). Tło: Docs/Evidence/UI-v9/play/01-start.png.
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops

R = Path(__file__).resolve().parents[3]          # katalog repo
OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parent / 'makiety'
OUT.mkdir(exist_ok=True)
INBOX = R / 'Assets/ImportedEmber/Inbox'
BALOO = str(R / 'Assets/Fonts/Baloo2-Bold.ttf')
SEG = 'C:/Windows/Fonts/segoeuib.ttf'
SS = 3  # supersampling

BRAZ = (92, 61, 46); KREM = (251, 243, 224); KREM2 = (244, 228, 198)
KOLORY = {  # (jasny, główny, ciemny) — rodzaj zadania
    'sadzenie': ((196, 230, 150), (125, 186, 76), (70, 120, 40)),
    'podlewanie': ((190, 228, 246), (95, 176, 222), (44, 104, 150)),
    'zbior': ((255, 228, 150), (242, 179, 61), (156, 98, 22)),
    'kronika': ((226, 210, 245), (172, 140, 214), (104, 74, 150)),
    'brzoskwinia': ((255, 222, 196), (240, 160, 110), (170, 92, 52)),
}


def F(rozmiar, plik=BALOO):
    return ImageFont.truetype(plik, rozmiar * SS)


def ink(path):
    return Image.open(path).convert('RGBA')


def glob1(folder, prefix):
    return sorted((INBOX / folder).glob(prefix + '*.png'))[0]


class Plotno:
    """Rysowanie w SSx z antyaliasingiem, potem zmniejszenie."""
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.im = Image.new('RGBA', (w * SS, h * SS), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.im)

    def rr(self, box, r, fill, outline=BRAZ, width=4, lip=None):
        x0, y0, x1, y1 = [v * SS for v in box]
        if lip:  # „warga” R04: ciemniejszy pas od dołu zamiast cienia
            self.d.rounded_rectangle((x0, y0 + 6 * SS, x1, y1 + 6 * SS), r * SS, fill=lip, outline=outline, width=width * SS)
        self.d.rounded_rectangle((x0, y0, x1, y1), r * SS, fill=fill, outline=outline, width=width * SS)

    def grad(self, box, r, top, bottom, outline=BRAZ, width=4, lip=None):
        x0, y0, x1, y1 = box
        if lip:
            self.rr((x0, y0 + 0, x1, y1), r, lip, outline, width)
            y1b = y1 - 6
        else:
            y1b = y1
        g = Image.new('RGBA', (int((x1 - x0) * SS), int((y1b - y0) * SS)))
        gd = ImageDraw.Draw(g)
        for y in range(g.height):
            t = y / max(1, g.height - 1)
            gd.line([(0, y), (g.width, y)], fill=tuple(int(top[i] * (1 - t) + bottom[i] * t) for i in range(3)) + (255,))
        m = Image.new('L', g.size, 0)
        ImageDraw.Draw(m).rounded_rectangle((0, 0, g.width - 1, g.height - 1), r * SS, fill=255)
        self.im.paste(g, (int(x0 * SS), int(y0 * SS)), m)
        self.d.rounded_rectangle((x0 * SS, y0 * SS, x1 * SS, y1b * SS), r * SS, outline=outline, width=width * SS)
        # połysk u góry
        hl = Image.new('RGBA', g.size, (0, 0, 0, 0))
        ImageDraw.Draw(hl).rounded_rectangle((width * SS * 2, width * SS * 1.5, g.width - width * SS * 2, g.height * 0.42), r * SS * 0.8, fill=(255, 255, 255, 70))
        self.im.alpha_composite(hl, (int(x0 * SS), int(y0 * SS)))

    def text(self, xy, s, font, fill=BRAZ, anchor='la', stroke=0, stroke_fill=None):
        self.d.text((xy[0] * SS, xy[1] * SS), s, font=font, fill=fill, anchor=anchor,
                    stroke_width=stroke * SS, stroke_fill=stroke_fill)

    def paste(self, img, box, keep=True):
        x0, y0, x1, y1 = box
        w, h = int((x1 - x0) * SS), int((y1 - y0) * SS)
        i = img.copy()
        if keep:
            k = min(w / i.width, h / i.height)
            i = i.resize((max(1, int(i.width * k)), max(1, int(i.height * k))), Image.LANCZOS)
            ox, oy = (w - i.width) // 2, (h - i.height) // 2
        else:
            i = i.resize((w, h), Image.LANCZOS); ox = oy = 0
        self.im.alpha_composite(i, (int(x0 * SS) + ox, int(y0 * SS) + oy))

    def wynik(self):
        return self.im.resize((self.w, self.h), Image.LANCZOS)


def przebarw(img, kolor):
    """Fiolet wstęgi Kroniki -> inny kolor (zachowuje jasność i cieniowanie, zmienia barwę)."""
    import numpy as np, cv2
    a = np.asarray(img).copy()
    hsv = cv2.cvtColor(a[..., :3], cv2.COLOR_RGB2HSV).astype(np.int32)   # H 0..179
    fiolet = (hsv[..., 0] > 120) & (hsv[..., 0] < 160) & (hsv[..., 1] > 30) & (a[..., 3] > 0)
    t = cv2.cvtColor(np.uint8([[kolor]]), cv2.COLOR_RGB2HSV)[0, 0].astype(np.int32)
    hsv[..., 0] = np.where(fiolet, t[0], hsv[..., 0])
    hsv[..., 1] = np.where(fiolet, np.clip(hsv[..., 1] * t[1] // 60, 0, 255), hsv[..., 1])
    a[..., :3] = cv2.cvtColor(hsv.astype(np.uint8), cv2.COLOR_HSV2RGB)
    return Image.fromarray(a)


def rozeta(kolor):
    nazwa = {'sadzenie': 'ui-rosette-green', 'podlewanie': 'ui-rosette-blue', 'zbior': 'ui-rosette-gold', 'kronika': 'ui-rosette-purple'}[kolor]
    return ink(glob1('UI', nazwa))


import json
_UIJ = json.load(open(R / 'Assets/Art/Mapa/ui.json', encoding='utf-8'))
_ATL = Image.open(R / 'Assets/Art/Mapa/UI/ui_atlas.png').convert('RGBA')


def atlas(n):
    x, y, w, h = _UIJ[n]['rect']
    H = _ATL.height
    return _ATL.crop((x, H - y - h, x + w, H - y))


IK = {
    'sadzenie': atlas('paczka_rose'),
    'podlewanie': atlas('ikona_konewka'),
    'zbior': atlas('ikona_lopatka'),
    'kronika': ink(glob1('UI', 'ui-notepad_2x')),
}
ROZA = ink(glob1('Icons', 'plant-rose_2x'))


# ---------------------------------------------------------------- A: pasek zadania Kroniki
def zadanie_karta(rodzaj, tytul, postep, cel, nagroda, w=860, h=150):
    k1, k2, k3 = KOLORY[rodzaj]
    p = Plotno(w, h)
    p.grad((70, 18, w - 6, h - 12), 30, KREM, KREM2, lip=(214, 190, 150))
    # pasek koloru rodzaju po lewej (pod rozetą)
    p.rr((70, 18, 150, h - 18), 30, k2, width=0)
    p.rr((70, 18, w - 6, h - 18), 30, None, width=4)
    p.paste(rozeta(rodzaj), (-4, -4, 156, 160))
    p.paste(IK[rodzaj], (46, 24, 106, 84))
    p.text((172, 30), 'KRONIKA · ROZDZIAŁ 1', F(19), fill=k3)
    p.text((172, 52), tytul, F(36))
    # pasek postępu z segmentami
    x0, x1, y = 172, w - 210, 112
    p.rr((x0, y - 13, x1, y + 13), 13, (232, 214, 182), width=3)
    if postep:
        p.rr((x0, y - 13, x0 + (x1 - x0) * postep / cel, y + 13), 13, k2, width=3)
    for i in range(1, cel):
        xx = x0 + (x1 - x0) * i / cel
        p.d.line([(xx * SS, (y - 10) * SS), (xx * SS, (y + 10) * SS)], fill=BRAZ + (120,), width=2 * SS)
    p.text((x1 + 14, y), f'{postep}/{cel}', F(28), anchor='lm')
    # nagroda
    p.rr((w - 120, 36, w - 24, h - 40), 22, k1, width=3)
    p.text((w - 72, h / 2 - 10), nagroda, F(26), anchor='mm', fill=k3)
    p.text((w - 72, h / 2 + 18), 'nagroda', F(15), anchor='mm', fill=k3)
    return p.wynik()


def zadanie_wstega(rodzaj, tytul, postep, cel, w=860, h=150):
    k1, k2, k3 = KOLORY[rodzaj]
    p = Plotno(w, h)
    wst = ink(glob1('UI', 'ui-task-ribbon'))
    if rodzaj != 'zbior':
        pass
    p.paste(wst, (60, 4, w - 10, 118), keep=False)
    p.paste(rozeta(rodzaj), (0, 0, 140, 150))
    p.paste(IK[rodzaj], (43, 24, 97, 78))
    p.text(((60 + w - 10) / 2 + 30, 58), tytul, F(36), anchor='mm')
    # kropki postępu pod wstęgą
    cx = (60 + w) / 2 + 30
    for i in range(cel):
        x = cx + (i - (cel - 1) / 2) * 44
        p.d.ellipse(((x - 14) * SS, 112 * SS, (x + 14) * SS, 140 * SS), fill=k2 if i < postep else (240, 228, 205), outline=BRAZ, width=3 * SS)
        if i < postep:
            p.d.line([((x - 7) * SS, 126 * SS), ((x - 2) * SS, 132 * SS), ((x + 8) * SS, 119 * SS)], fill=(255, 255, 255), width=4 * SS, joint='curve')
    return p.wynik()


def zadanie_pigulka(rodzaj, tytul, postep, cel, w=860, h=96):
    k1, k2, k3 = KOLORY[rodzaj]
    p = Plotno(w, h)
    p.grad((4, 8, w - 4, h - 4), 40, k1, k2, lip=k3)
    p.d.ellipse((14 * SS, 14 * SS, 84 * SS, 84 * SS), fill=KREM + (255,), outline=BRAZ, width=4 * SS)
    p.paste(IK[rodzaj], (22, 20, 76, 74))
    p.text((104, 44), tytul, F(34), fill=(255, 255, 255), anchor='lm', stroke=3, stroke_fill=k3)
    p.rr((w - 140, 22, w - 22, h - 26), 22, KREM, width=3)
    p.text((w - 81, (h - 4) / 2 + 2), f'{postep}/{cel}', F(28), anchor='mm', fill=k3)
    return p.wynik()


# ---------------------------------------------------------------- B: karta rabatki
def rabatka_karta(w=1010, h=150):
    p = Plotno(w, h)
    p.grad((4, 8, w - 4, h - 6), 32, KREM, KREM2, lip=(214, 190, 150))
    # miniatura rośliny w okrągłym oknie
    p.d.ellipse((20 * SS, 18 * SS, 132 * SS, 130 * SS), fill=(214, 236, 190, 255), outline=BRAZ, width=4 * SS)
    p.paste(ROZA, (30, 24, 122, 124))
    p.text((152, 22), 'Róża Angielska', F(38))
    p.rr((152, 76, 320, 116), 20, (232, 222, 206), width=3)
    p.text((236, 96), 'pusta rabatka', F(20), anchor='mm', fill=(130, 110, 95))
    # wilgotność: kropla + mini pasek
    k1, k2, k3 = KOLORY['podlewanie']
    p.rr((338, 76, 560, 116), 20, k1, width=3)
    p.paste(atlas('kapsula_kropla').crop((0, 0, atlas('kapsula_kropla').height, atlas('kapsula_kropla').height)), (344, 79, 378, 113))
    p.rr((384, 89, 488, 103), 7, (255, 255, 255), width=2)
    p.rr((384, 89, 384 + 104 * .24, 103), 7, k2, width=2)
    p.text((524, 96), '24%', F(22), anchor='mm', fill=k3)
    # nasiona: cena
    z1, z2, z3 = KOLORY['zbior']
    p.rr((578, 76, 760, 116), 20, z1, width=3)
    p.paste(atlas('paczka_rose'), (588, 78, 620, 114))
    p.text((690, 96), '35 monet', F(22), anchor='mm', fill=z3)
    # Zmień: okrągły przycisk z podpisem
    g1, g2, g3 = KOLORY['sadzenie']
    p.grad((w - 210, 30, w - 26, h - 30), 34, g1, g2, lip=g3)
    p.text((w - 118, h / 2 - 4), 'Zmień', F(30), anchor='mm', fill=(255, 255, 255), stroke=3, stroke_fill=g3)
    return p.wynik()


def rabatka_kompakt(w=1010, h=110):
    p = Plotno(w, h)
    p.grad((4, 6, w - 4, h - 4), 55, KREM, KREM2, lip=(214, 190, 150))
    p.d.ellipse((14 * SS, 10 * SS, 104 * SS, 100 * SS), fill=(214, 236, 190, 255), outline=BRAZ, width=4 * SS)
    p.paste(ROZA, (20, 12, 98, 98))
    p.text((124, 18), 'Róża Angielska', F(34))
    p.text((124, 62), 'Pusta rabatka · sucha ziemia', F(22), fill=(140, 110, 90))
    k1, k2, k3 = KOLORY['podlewanie']
    # okrągły wskaźnik wilgotności
    cx, cy, r = w - 300, h / 2, 36
    p.d.ellipse(((cx - r) * SS, (cy - r) * SS, (cx + r) * SS, (cy + r) * SS), fill=(255, 255, 255, 255), outline=BRAZ, width=3 * SS)
    p.d.arc(((cx - r + 6) * SS, (cy - r + 6) * SS, (cx + r - 6) * SS, (cy + r - 6) * SS), -90, -90 + 360 * .24, fill=k2 + (255,), width=9 * SS)
    p.text((cx, cy), '24%', F(20), anchor='mm', fill=k3)
    z1, z2, z3 = KOLORY['zbior']
    p.rr((w - 236, 30, w - 130, h - 30), 22, z1, width=3)
    p.text((w - 183, h / 2), '35', F(26), anchor='mm', fill=z3)
    g1, g2, g3 = KOLORY['sadzenie']
    p.d.ellipse(((w - 112) * SS, 14 * SS, (w - 30) * SS, (h - 14) * SS), fill=g2 + (255,), outline=BRAZ, width=4 * SS)
    p.paste(atlas('paczka_rose'), (w - 96, 26, w - 46, h - 26))
    return p.wynik()


# ---------------------------------------------------------------- C: nagłówki okien (wstęga z liśćmi)
def naglowek(tytul, kolor, podtytul=None, w=760, h=190):
    k1, k2, k3 = KOLORY[kolor]
    p = Plotno(w, h)
    ban = ink(glob1('UI', 'ui-kronika-banner'))
    if kolor != 'kronika':
        ban = przebarw(ban, k2)
    p.paste(ban, (0, 0, w, h - 30), keep=False)
    p.text((w / 2, (h - 30) / 2 - 8), tytul, F(48), anchor='mm', fill=BRAZ)
    if podtytul:
        p.text((w / 2, h - 20), podtytul, F(26), anchor='mm', fill=(255, 255, 255), stroke=4, stroke_fill=k3)
    return p.wynik()


# ---------------------------------------------------------------- D: dymek komunikatu
HALINA = ink(R / 'Assets/ImportedEmber/a5-halina-whole.png')


def dymek(tekst, w=1000, h=150):
    p = Plotno(w, h)
    bub = ink(glob1('UI', 'ui-speech'))
    p.paste(bub, (120, 6, w - 6, h - 6), keep=False)
    bb = HALINA.getbbox(); glowa = HALINA.crop((bb[0], bb[1], bb[2], bb[1] + int((bb[3] - bb[1]) * 0.36)))
    p.d.ellipse((6 * SS, 16 * SS, 122 * SS, 132 * SS), fill=(255, 238, 214, 255), outline=BRAZ, width=4 * SS)
    p.paste(glowa, (14, 18, 114, 128))
    p.text((214, 34), 'Pani Halina', F(24), fill=(170, 92, 52))
    p.text((214, 70), tekst, F(30))
    return p.wynik()


# ---------------------------------------------------------------- tablice
def tablica(nazwa, tytul, wiersze, tlo):
    """wiersze: [(podpis, obraz)]; tło = rozmyty kadr gry (żeby oceniać na mapie)."""
    W = 1180
    H = 110 + sum(o.height + 70 for _, o in wiersze)
    bg = Image.open(tlo).convert('RGB').resize((W, int(W * 2340 / 1080)))
    bg = bg.crop((0, 700, W, 700 + H)).filter(ImageFilter.GaussianBlur(3)).convert('RGBA')
    d = ImageDraw.Draw(bg)
    d.rectangle((0, 0, W, 96), fill=(251, 243, 224))
    d.text((40, 30), tytul, font=ImageFont.truetype(BALOO, 46), fill=BRAZ)
    y = 110
    for podpis, o in wiersze:
        if podpis:
            tw = d.textlength(podpis, font=ImageFont.truetype(SEG, 26))
            d.rounded_rectangle((28, y - 6, 52 + tw, y + 36), 12, fill=(251, 243, 224))
            d.text((40, y), podpis, font=ImageFont.truetype(SEG, 26), fill=(60, 40, 30))
        bg.alpha_composite(o, ((W - o.width) // 2, y + 40))
        y += o.height + 70
    bg.convert('RGB').save(OUT / nazwa)
    print(nazwa)


TLO = R / 'Docs/Evidence/UI-v9/play/01-start.png'
stary = Image.open(TLO).convert('RGBA')

tablica('A-pasek-zadania.png', 'Pasek zadania Kroniki — propozycje', [
    ('Teraz', stary.crop((20, 175, 1060, 285))),
    ('A1  Karta zadania: rozeta w kolorze rodzaju, nagłówek rozdziału, pasek postępu, nagroda', zadanie_karta('sadzenie', 'Posadź 3 rośliny', 1, 3, '+20')),
    ('A1  ten sam układ dla innych zadań (podlewanie / zbiór)', zadanie_karta('podlewanie', 'Podlej 4 razy', 3, 4, '+15')),
    ('', zadanie_karta('zbior', 'Zbierz 2 plony', 0, 2, '+60')),
    ('A2  Wstęga z kropkami postępu (bliżej R01)', zadanie_wstega('sadzenie', 'Posadź 3 rośliny', 1, 3)),
    ('A3  Kolorowa pigułka (najmniej miejsca)', zadanie_pigulka('podlewanie', 'Podlej 4 razy', 3, 4)),
], TLO)

tablica('B-karta-rabatki.png', 'Karta wybranej rabatki — propozycje', [
    ('Teraz', stary.crop((20, 2050, 1060, 2170))),
    ('B1  Karta z miniaturą rośliny i kolorowymi „chipami” stanu (wilgotność, cena nasion)', rabatka_karta()),
    ('B2  Kompaktowa: okrągły wskaźnik wilgotności, cena, przycisk zamiany', rabatka_kompakt()),
], TLO)

tablica('C-naglowki-okien.png', 'Nagłówki okien — wstęga z liśćmi (jak R01)', [
    ('Koszyk (brzoskwinia)', naglowek('Koszyk ogrodu', 'brzoskwinia', 'plony · nasiona · bukiety')),
    ('Urządź (zieleń)', naglowek('Urządź ogród', 'sadzenie', 'wkrótce')),
    ('Zadania Kroniki (fiolet, oryginał wzorca)', naglowek('Pierwsza wiosna', 'kronika', 'rozdział 1')),
], TLO)

tablica('D-dymek-komunikatu.png', 'Komunikat w grze — dymek z mówiącą postacią', [
    ('Teraz', stary.crop((30, 300, 1050, 460))),
    ('D1  Dymek R01 z portretem (kto mówi) i nagłówkiem', dymek('Ogród spokojnie na Ciebie czekał!')),
], TLO)


# ---------------------------------------------------------------- całość w kadrze gry
def wklej(baza, o, x, y):
    baza.alpha_composite(o, (int(x), int(y)))

import numpy as np, cv2
baza = np.array(Image.open(TLO).convert('RGB'))
maska = np.zeros(baza.shape[:2], np.uint8)
for (x0, y0, x1, y1) in [(30, 172, 840, 276), (40, 300, 1040, 456), (20, 1940, 1060, 2064)]:
    maska[y0:y1, x0:x1] = 255
baza = cv2.inpaint(baza, maska, 9, cv2.INPAINT_TELEA)
baza = Image.fromarray(baza).convert('RGBA')
wklej(baza, zadanie_karta('sadzenie', 'Posadź 3 rośliny', 1, 3, '+20', w=840, h=150), 14, 150)
wklej(baza, dymek('Ogród spokojnie na Ciebie czekał!', w=900, h=150), 20, 318)
wklej(baza, rabatka_karta(w=1040, h=150), 20, 1908)
baza.convert('RGB').save(OUT / 'E-calosc-wariant-A1-B1-D1.png')
przed = Image.open(TLO).convert('RGB')
po = Image.open(OUT / 'E-calosc-wariant-A1-B1-D1.png')
both = Image.new('RGB', (2 * 1080 + 40, 2340 + 90), (251, 243, 224))
d = ImageDraw.Draw(both)
d.text((20, 20), 'TERAZ', font=ImageFont.truetype(BALOO, 56), fill=BRAZ)
d.text((1120, 20), 'PROPOZYCJA (A1 + B1 + D1)', font=ImageFont.truetype(BALOO, 56), fill=BRAZ)
both.paste(przed, (0, 90)); both.paste(po, (1120, 90))
both.resize((both.width // 2, both.height // 2), Image.LANCZOS).save(OUT / 'E-teraz-vs-propozycja.png')
print('E ok')
