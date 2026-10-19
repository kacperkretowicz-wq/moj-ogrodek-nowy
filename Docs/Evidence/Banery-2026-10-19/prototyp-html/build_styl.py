import build
from build import page, img, ic, ribbon, questA, toast, BAR_CSS, WIN_CSS, BOARD_CSS

STYLE_CSS = """
.sb{padding:30px 34px 40px;width:1440px;display:grid;gap:34px}
.sb h2{margin:0 0 12px;font:800 28px/1.1 "Baloo 2";color:#4a3123}
.sb h2 small{font:800 15px/1.3 Nunito;color:#8a6a55;margin-left:10px}
.pal{display:grid;grid-template-columns:repeat(6,1fr);gap:14px}
.sw{background:#fff8e9;border:2.5px solid #5c3d2e;border-radius:20px;overflow:hidden;box-shadow:0 3px 0 #d9bc8f}
.sw .top{height:74px;background:linear-gradient(var(--c2),var(--c));border-bottom:2.5px solid #5c3d2e;display:flex;align-items:center;justify-content:center;gap:10px}
.sw .top .medal{width:50px;height:50px}
.sw .body{padding:10px 12px 12px;display:grid;gap:8px}
.sw .nm{font:800 19px/1 "Baloo 2";color:var(--cx)}
.sw .use{font:800 12.5px/1.35 Nunito;color:#6b4f3c;min-height:52px}
.sw .hex{display:flex;gap:6px;flex-wrap:wrap;font:800 11px/1 Nunito;color:#8a6a55}
.sw .hex i{display:inline-block;width:14px;height:14px;border-radius:4px;border:1.5px solid #5c3d2e;vertical-align:-3px;margin-right:3px}
.sw .btn{height:40px;font-size:15px;border-radius:13px;padding:0 10px}
.neutrals{display:flex;gap:10px;align-items:center;flex-wrap:wrap;font:800 13px/1 Nunito;color:#6b4f3c}
.neutrals span{display:inline-flex;align-items:center;gap:6px;padding:6px 10px 6px 6px;background:#fff8e9;border:2px solid #5c3d2e;border-radius:999px}
.neutrals i{width:18px;height:18px;border-radius:50%;border:1.5px solid #5c3d2e;display:inline-block}
.fonts{display:grid;grid-template-columns:repeat(3,1fr);gap:18px}
.fset{background:#fff8e9;border:2.5px solid #5c3d2e;border-radius:22px;padding:16px;display:grid;gap:12px;box-shadow:0 3px 0 #d9bc8f;align-content:start}
.fset.rec{background:#f4f9ec;border-color:#3f7a26;box-shadow:0 3px 0 #3f7a26}
.fset .hd{display:flex;align-items:center;gap:8px;justify-content:space-between}
.fset .hd b{font:800 20px/1 "Baloo 2";color:#4a3123}
.fset .fwho{font:800 12.5px/1.4 Nunito;color:#6b4f3c;min-height:54px}
.fset .fwho em{font-style:normal;color:#4a3123}
.fset .spec{font-family:var(--f-title);font-weight:var(--w-title);font-size:30px;line-height:1.05;color:#4a3123}
.fset .spec2{font-family:var(--f-body);font-weight:var(--w-body);font-size:15px;line-height:1.35;color:#4a3123}
.fset .spec3{font-family:var(--f-hand);font-weight:600;font-size:17px;color:#5d4a9e}
.fset .demo{background:url(img/swiat.jpg) 50% 10% / 420px auto;border:2.5px solid #5c3d2e;border-radius:18px;padding:12px 10px;display:grid;gap:10px}
.fset .demo .ribbon{margin:8px auto 0}
.cols2{display:grid;grid-template-columns:1.1fr 1fr;gap:26px;align-items:start}
.rules{background:#fff8e9;border:2.5px solid #5c3d2e;border-radius:22px;padding:18px 20px;box-shadow:0 3px 0 #d9bc8f}
.rules ol{margin:0;padding-left:0;list-style:none;display:grid;gap:12px;counter-reset:r}
.rules li{counter-increment:r;display:grid;grid-template-columns:34px 1fr;gap:10px;font:800 14.5px/1.4 Nunito;color:#4a3123}
.rules li::before{content:counter(r);display:grid;place-items:center;width:30px;height:30px;border-radius:50%;background:#9883d5;color:#fff;border:2px solid #5c3d2e;font:800 16px/1 "Baloo 2";box-shadow:0 2px 0 #5d4a9e}
.rules li span{color:#8a6a55;font-weight:700}
.insp{display:grid;gap:10px}
.ins{display:grid;grid-template-columns:150px 1fr;gap:12px;align-items:start;background:#fff8e9;border:2px solid #5c3d2e;border-radius:16px;padding:10px 14px;box-shadow:0 2.5px 0 #d9bc8f}
.ins b{font:800 15px/1.2 "Baloo 2";color:#4a3123}
.ins span{font:800 13px/1.4 Nunito;color:#6b4f3c}
.ins a{color:#22679b;text-decoration:none;font-weight:900}
"""

PAL = [
  ("k-ogrod", "Zieleń ogrodu", "#74b04a", "Sadzenie, wzrost, Ogród w doku, komunikaty ogrodu.", "ikona_nasiona.png", "Posadź"),
  ("k-woda", "Błękit wody", "#4ea6dd", "Podlewanie, wilgotność, deszcz.", "ikona_konewka.png", "Podlej"),
  ("k-plony", "Miód plonów", "#f0a83a", "Zbiór, Spiżarnia, nagrody i monety.", "ikona_lopatka.png", "Zbierz"),
  ("k-handel", "Koral straganu", "#ec7b5d", "Sklep, stragan, sprzedaż Basi.", "ikona_sklep.png", "Na stragan"),
  ("k-kronika", "Lawenda Kroniki", "#9883d5", "Kronika, rozdziały, sąsiedzi i ich prośby.", "ikona_kronika.png", "Ułóż bukiet"),
  ("k-urzadz", "Mięta Urządź", "#45b3a1", "Dekoracje i rozbudowa ogrodu.", "ikona_urzadz.png", "Rozbuduj"),
]

RULES = [
  ("Kolor mówi, czego dotyczy sprawa.", "Ten sam kolor w pasku, w oknie i na przycisku: woda zawsze niebieska, sprzedaż zawsze koralowa."),
  ("Na początku każdego paska medal z ikoną z naszego atlasu.", "Ikona mówi szybciej niż słowo „Kronika:”."),
  ("Trzy poziomy tekstu: mały nagłówek kategorii, duży tytuł, liczby w pigułkach.", "Tekst do lewej, nie wszystko na środku."),
  ("Postęp widać, a nie tylko czytać.", "Sloty, które się wypełniają, albo pasek z podziałką zamiast „0/3”."),
  ("Kontur #5c3d2e i jednolita dolna krawędź zamiast rozmytego cienia.", "Wygląda jak naklejka z R04, bez ciężkich cieni."),
  ("Każde okno ma wstęgę w kolorze sprawy i to samo tło: przyciemniony, lekko rozmyty ogród.", "Zamknięcie zawsze koralowym X w prawym górnym rogu."),
]

INSP = [
  ("Stardew Valley", "Paczki w Centrum Społeczności: sloty wypełniają się przedmiotami. U nas sloty z kiełkami w pasku zadania.", "https://wiki.stardewvalley.net/Bundles"),
  ("Animal Crossing: New Horizons", "Imię postaci na osobnej tabliczce na krawędzi dymka. U nas dymek Haliny.", "https://interfaceingame.com/screenshots/animal-crossing-new-horizons-dialogue/"),
  ("TOEM", "Pieczątki za dobre uczynki. U nas kółko na końcu zadania w Kronice.", "https://petapixel.com/2021/09/01/toem-is-a-hand-drawn-photography-adventure-game/"),
  ("Cozy Grove", "Szare szkice, które nabierają koloru. U nas zapowiedź Urządź z pieczątką „Wkrótce”.", "https://filmstories.co.uk/?p=59620"),
  ("Strange Horticulture", "Rysunek rośliny mówi najwięcej. U nas paczka nasion na początku karty rabatki.", "https://www.gamedeveloper.com/design/strange-horticulture---bad-viking"),
  ("„Designing for Coziness”", "Ciepłe kolory, łagodne przejścia, głębia z koloru krawędzi zamiast cieni.", "https://www.gamedeveloper.com/design/designing-for-coziness"),
  ("Nasze wzorce R01, R05, R07", "Wstęga „Kronika ogrodu” z liśćmi, zakładki tytułów, karty zadań z nagrodą i paskiem.", ""),
]

FONTSETS = [
  ("fs-obecna", "Obecna", "Wszystko <em>Baloo 2 Bold</em>: tytuły, opisy i liczby mają tę samą grubość, więc nic się nie wybija.", False),
  ("fs-polecana", "Polecana", "Tytuły i liczby <em>Baloo 2 ExtraBold</em> (zostaje charakter gry), opisy <em>Nunito</em> (czytelniejsze w małym rozmiarze), słowa Haliny <em>Playpen Sans</em>.", True),
  ("fs-bajkowa", "Bajkowa", "Tytuły <em>Sour Gummy</em> (miękkie, „żelkowe”), opisy <em>Nunito</em>, Halina <em>Playpen Sans</em>. Najbardziej przytulna, ale mniej poważna.", False),
]

def swatches():
    out = ""
    for k, nm, hx, use, ico, b in PAL:
        out += (f'<div class="sw {k}"><div class="top"><div class="medal">{img(ico)}</div></div><div class="body"><div class="nm">{nm}</div>'
                f'<div class="use">{use}</div><div class="btn">{b}</div><div class="hex"><span><i style="background:var(--c)"></i>{hx}</span>'
                f'<span><i style="background:var(--cl)"></i>jasny</span><span><i style="background:var(--cd)"></i>ciemny</span></div></div></div>')
    return out

def neutrals():
    return "".join(f'<span><i style="background:{c}"></i>{n} {c}</span>' for n, c in
                   [("Kontur", "#5c3d2e"), ("Tekst", "#4a3123"), ("Papier", "#fff8e9"), ("Wnęka", "#fbefd6"), ("Dolna krawędź", "#d9bc8f")])

def fontset(cls, title, who, rec):
    r = '<span class="cap-lab po" style="font-size:11px;padding:5px 9px">polecam</span>' if rec else ""
    demo = (f'<div class="demo"><div style="display:flex;gap:6px;align-items:center">{questA("posadz")}</div>'
            f'<div class="k-kronika">{ribbon(img("ikona_kronika.png") + "Kronika", w=230)}</div>'
            f'{toast("Ogród spokojnie na Ciebie czekał. <b>Rośliny są na swoich rabatkach.</b>")}</div>')
    return (f'<div class="fset {cls}{" rec" if rec else ""}"><div class="hd"><b>{title}</b>{r}</div><div class="fwho">{who}</div>'
            f'<div class="spec">Pierwsza wiosna</div><div class="spec2">Zażółć gęślą jaźń. Ten ogródek długo czekał na kogoś takiego jak Ty.</div>'
            f'<div class="spec3">Reszta przyjdzie sama.</div>{demo}</div>')

def rules():
    return "<ol>" + "".join(f"<li><div>{a} <span>{b}</span></div></li>" for a, b in RULES) + "</ol>"

def inspirations():
    out = ""
    for n, t, u in INSP:
        link = f' <a href="{u}">źródło</a>' if u else ""
        out += f'<div class="ins"><b>{n}</b><span>{t}{link}</span></div>'
    return out

def board_styl():
    return (f'<div class="sb">'
            f'<div><h2>Kolor = rodzaj sprawy<small>sześć kolorów, każdy z jasnym tłem i ciemnym konturem napisów</small></h2><div class="pal">{swatches()}</div>'
            f'<div class="neutrals" style="margin-top:12px">{neutrals()}</div></div>'
            f'<div><h2>Czcionki<small>wszystkie sprawdzone na polskich znakach; Fredoka i Lilita One odpadły, bo nie mają ą, ę, ś, ź, ż</small></h2>'
            f'<div class="fonts">{"".join(fontset(*f) for f in FONTSETS)}</div></div>'
            f'<div class="cols2"><div><h2>Zasady, żeby to miało ręce i nogi</h2><div class="rules">{rules()}</div></div>'
            f'<div><h2>Skąd pomysły</h2><div class="insp">{inspirations()}</div></div></div>'
            f'</div>')

if __name__ == "__main__":
    page("styl.html", board_styl(), BAR_CSS + WIN_CSS + BOARD_CSS + STYLE_CSS)
    print("styl ok")
