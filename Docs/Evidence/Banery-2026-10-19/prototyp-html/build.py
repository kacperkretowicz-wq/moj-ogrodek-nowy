import sys, os, re
sys.path.insert(0, os.path.dirname(__file__))
from kit import ic, img, ribbon

ROOT = os.path.dirname(os.path.abspath(__file__))

HEAD = '''<!doctype html><html lang="pl"><head><meta charset="utf-8"><link rel="stylesheet" href="../allfonts.css"><link rel="stylesheet" href="ui.css">
<style>
body{margin:0;background:#efe6d2;font-family:Nunito}
.board{padding:28px;display:flex;gap:36px;align-items:flex-start}
.col{display:grid;gap:12px;justify-items:center;align-content:start}
.cap-lab{font:900 13px/1 Nunito;letter-spacing:.08em;text-transform:uppercase;padding:7px 12px;border-radius:999px;border:2px solid #5c3d2e;background:#fff8e9;color:#5c3d2e}
.cap-lab.po{background:#74b04a;color:#fff;text-shadow:0 1px 0 #3f7a26}
.phone{box-shadow:0 0 0 6px #2b211b, 0 0 0 8px #5c4a3e}
.bed .tag{position:absolute;top:-13px;left:80px;height:22px;font-size:11.5px;padding:0 9px;z-index:3}
.bed .thumb .ring{position:absolute;inset:-6px;width:calc(100% + 12px);height:calc(100% + 12px)}
.btn .cost{display:inline-flex;align-items:center;gap:3px;margin-left:4px;padding:3px 8px 3px 4px;border-radius:999px;background:#fffdf3;border:2px solid #5c3d2e;color:#7f4a0e;font:800 14px/1 "Baloo 2";text-shadow:none}
%s
</style></head><body class="ui">'''

BTN_RE = re.compile(r'<div class="((?:btn|swapbtn|it)\b[^"]*)"([^>]*)>(.*?)</div>', re.S)

def finalize(html):
    def rep(m):
        cls, attrs, inner = m.group(1), m.group(2), m.group(3)
        aria = ' aria-label="Zmień roślinę"' if cls.startswith("swapbtn sm") else ""
        return f'<button type="button" class="{cls}"{attrs}{aria}>{inner}</button>'
    return BTN_RE.sub(rep, html)

BTN_CSS = """
button.btn,button.swapbtn,button.it,button.close{-webkit-appearance:none;appearance:none;margin:0;cursor:pointer}
button.it{background:none;border:0;font-family:inherit}
button.close{padding:0;border:0;background:none}
button.close img{width:100%;height:100%;display:block}
"""

def page(name, body, extra_css=""):
    css = extra_css + BTN_CSS + bg_css(lambda n: "img/" + n)
    open(os.path.join(ROOT, "proto", name), "w").write(HEAD.replace("%s", css) + finalize(body) + "</body></html>")

# ---------- klocki ----------
TASKS = {
  "posadz": ("k-ogrod", "ikona_nasiona.png", "sprout", "Posadź 3 rośliny", 1, 3),
  "podlej": ("k-woda", "ikona_konewka.png", "drop", "Podlej 4 razy", 1, 4),
  "zbierz": ("k-plony", "ikona_lopatka.png", "flower", "Zbierz 2 plony", 1, 2),
}

def slots(done, total, icon):
    return '<span class="slots">' + "".join(f'<i class="slot{" on" if i < done else ""}">{ic(icon)}</i>' for i in range(total)) + '</span>'

def questA(task="posadz", chapter="rozdział 1", d=None):
    k, ico, si, t, d0, n = TASKS[task]
    d = d0 if d is None else d
    return f'''<div class="quest k-kronika" style="flex:1">
<div class="medal">{img("ikona_kronika.png")}</div>
<div class="card paper"><div class="txt"><div class="eyebrow">Kronika · {chapter}</div>
<div class="t ttl {k}">{img(ico)}{t}</div></div>
<div class="prog {k}"><div class="num">{d}<b>/{n}</b></div>{slots(d, n, si)}</div></div></div>'''

def questB(task="posadz"):
    k, ico, si, t, d, n = TASKS[task]
    return f'''<div class="questB k-kronika">{ribbon(img(ico) + t, w=290, leaves=True)}
<div class="under {k}"><span class="eyebrow" style="color:#5d4a9e">Kronika</span>{slots(d, n, si)}<span class="num" style="font-size:14px;color:var(--cx)">{d}/{n}</span></div></div>'''

def questC(task="posadz"):
    k, ico, si, t, d, n = TASKS[task]
    return f'''<div class="questC {k}" style="flex:1"><div class="medal">{img(ico)}</div><div class="t ttl">{t}</div><div class="cnt num">{d}/{n}</div></div>'''

def weather(on=False):
    return f'''<div class="weather k-woda{' on' if on else ''}"><div class="disc">{ic("rain" if on else "suncloud")}</div><div class="lab">Deszcz</div></div>'''

def toast(text, kind="k-ogrod", icon="leaf", progress=62):
    return f'''<div class="toast paper {kind}"><div class="medal sm">{ic(icon)}</div><p>{text}</p><div class="timer"><i style="width:{progress}%"></i></div></div>'''

def say(name, text, avatar="halina_avatar.jpg", kind="k-kronika"):
    return f'''<div class="say {kind}"><div class="ava">{img(avatar)}</div><div class="bubble"><span class="name">{name}</span><p>{text}</p></div></div>'''

BED_STATES = {
  "pusta":  ("k-neutral", "Pusta rabatka", 0, 24, "k-woda", ""),
  "rosnie": ("k-ogrod", "Rośnie · 50%", 50, 65, "k-woda", ""),
  "sucho":  ("k-handel", "Sucho, podlej!", 50, 12, "k-handel", "za sucho"),
  "zbior":  ("k-plony", "Do zbioru!", 100, 58, "k-woda", ""),
}

def bed(state="pusta", packet="paczka_rose.png", name="Róża angielska"):
    k, label, growth, moist, mk, note = BED_STATES[state]
    ring = ""
    if growth:
        col = "#f0a83a" if growth >= 100 else "#74b04a"
        ring = (f'<svg class="ring" viewBox="0 0 64 64"><circle cx="32" cy="32" r="29" fill="none" stroke="rgba(92,61,46,.15)" stroke-width="5"/>'
                f'<circle cx="32" cy="32" r="29" fill="none" stroke="{col}" stroke-width="5" stroke-linecap="round" stroke-dasharray="{182.2*growth/100:.1f} 999" transform="rotate(-90 32 32)"/></svg>')
    nt = f'<span class="note">{note}</span>' if note else ""
    return f'''<div class="bed paper k-ogrod" style="position:relative">
<span class="chip solid {k} tag">{label}</span>
<div class="thumb">{ring}{img(packet)}</div>
<div class="mid"><div class="name ttl">{name}</div>
<div class="moist {mk}">{ic("drop","s")}<div class="bar"><span class="ok"></span><i style="width:{moist}%"></i></div><span class="pct">{moist}%</span>{nt}</div></div>
<div class="swapbtn">{ic("swap")}Zmień</div></div>'''

def bedB2(state="rosnie", packet="paczka_rose.png", name="Róża angielska"):
    k, label, growth, moist, mk, note = BED_STATES[state]
    c = {"k-woda": "#4ea6dd", "k-handel": "#ec7b5d"}[mk]
    return f'''<div class="bed2 paper"><div class="thumb2">{img(packet)}</div>
<div class="mid2"><div class="ttl n2">{name}</div><span class="chip solid {k}" style="height:20px;font-size:11px">{label}</span></div>
<div class="gauge"><svg viewBox="0 0 44 44"><circle cx="22" cy="22" r="18" fill="#fffdf6" stroke="#f3e2c0" stroke-width="5"/><circle cx="22" cy="22" r="18" fill="none" stroke="{c}" stroke-width="5" stroke-linecap="round" stroke-dasharray="{113.1*moist/100:.1f} 999" transform="rotate(-90 22 22)"/></svg><span>{ic("drop","s")}</span><b class="num">{moist}%</b></div>
<div class="swapbtn sm">{ic("swap")}</div></div>'''

def actions(state="pusta"):
    if state == "pusta":
        return f'''<div class="btn k-woda off" style="flex:1">{img("ikona_konewka.png")}Podlej</div>
<div class="btn k-ogrod" style="flex:1.3">{img("ikona_nasiona.png")}Posadź<span class="cost">{ic("coin","s")}35</span></div>'''
    if state in ("rosnie", "sucho"):
        return f'''<div class="btn k-woda" style="flex:1.3">{img("ikona_konewka.png")}Podlej</div>
<div class="btn k-plony off" style="flex:1">{img("ikona_lopatka.png")}Zbierz</div>'''
    return f'''<div class="btn k-woda off" style="flex:1">{img("ikona_konewka.png")}Podlej</div>
<div class="btn k-plony" style="flex:1.3">{img("ikona_lopatka.png")}Zbierz</div>'''

DOCK = [("ikona_ogrod.png", "Ogród", "k-ogrod"), ("ikona_sklep.png", "Sklep", "k-handel"), ("ikona_plecak.png", "Spiżarnia", "k-plony"),
        ("ikona_urzadz.png", "Urządź", "k-urzadz"), ("ikona_sasiedzi.png", "Okolica", "k-kronika")]

def dock(active=0):
    return '<div class="layer dock" style="bottom:0">' + "".join(
        f'<div class="it {k}{" on" if i == active else ""}">{img(s)}{n}</div>' for i, (s, n, k) in enumerate(DOCK)) + '</div>'

def hud(state="pusta", quest="A", task="posadz", message=True, dock_active=0):
    q = questA(task) if quest == "A" else questC(task) if quest == "C" else questB(task)
    msg = f'<div class="layer" style="top:118px;padding:0 10px">{toast("Ogród spokojnie na Ciebie czekał. <b>Rośliny są na swoich rabatkach.</b>")}</div>' if message else ""
    return f'''<div class="layer" style="top:54px;padding:0 8px 0 10px;display:flex;gap:6px;align-items:center">{q}{weather(False)}</div>
{msg}
<div class="layer" style="bottom:140px;padding:0 10px">{bed(state)}</div>
<div class="layer" style="bottom:82px;padding:0 10px;display:flex;gap:10px">{actions(state)}</div>
{dock(dock_active)}'''

def garden_after(**kw):
    return f'<div class="phone bg-start">{hud(**kw)}</div>'

BG = {"swiat-start.jpg": "bg-start", "swiat.jpg": "bg-swiat", "przed-01-start.jpg": "bg-p-ogrod", "przed-06c-wskazanie-straganu.jpg": "bg-p-spizarnia",
      "przed-16c-urzadz.jpg": "bg-p-urzadz", "przed-16d-kronika-ze-skrotu.jpg": "bg-p-kronika", "przed-11-halina.jpg": "bg-p-halina"}

def bg_css(resolver):
    return "".join(f".{c}{{background-image:url({resolver(n)})}}" for n, c in BG.items())

def shot(name):
    return f'<div class="phone shot {BG[name]}"></div>'

def win_phone(win_html, top=150, dock_active=None, extra=""):
    # Okno: świat i HUD pod spodem lekko rozmyte i przyciemnione (jedna reguła dla wszystkich okien)
    return f'''<div class="phone"><div class="under-win bg-start">{hud(message=False, dock_active=(dock_active if dock_active is not None else 0))}</div>
<div class="scrim"></div>{extra}<div class="win" style="top:{top}px">{win_html}</div></div>'''

def close_btn():
    return f'<button type="button" class="close" aria-label="Zamknij">{img("zamknij.png")}</button>'

def win_spizarnia():
    rows = [
      ("paczka_rose.png", "Róża angielska", 4, 0, "64", "×4 zwykłe", False),
      ("paczka_daisy.png", "Stokrotka", 0, 2, "", "", True),
      ("paczka_sunflower.png", "Słonecznik", 0, 0, "", "", True),
    ]
    rh = ""
    for pk, n, plony, nasiona, val, cap, dim in rows:
        chips = (f'<span class="chip k-plony{" ghost" if not plony else ""}">{ic("flower","s")}<span class="num">{plony}</span></span>'
                 f'<span class="chip k-ogrod{" ghost" if not nasiona else ""}">{ic("sprout","s")}<span class="num">{nasiona}</span></span>')
        v = f'<div class="val"><span class="num">{ic("coin")}{val}</span><small>{cap}</small></div>' if val else '<div class="val"><small>brak plonów</small></div>'
        rh += f'<div class="rowc k-plony{" dim" if dim and not nasiona else ""}"><div class="thumb">{img(pk)}</div><div class="mid"><div class="n ttl">{n}</div><div class="chips">{chips}</div></div>{v}</div>'
    return f'''<div class="head k-plony">{ribbon(img("ikona_plecak.png") + "Spiżarnia", cat="k-plony")}</div>{close_btn()}
<div class="sub">Koszyk ogrodu: plony {ic("flower","s")} i nasiona {ic("sprout","s")}</div>
<div class="tray">{rh}</div>
<div class="grid2">
 <div class="btn sm k-kronika">{ic("bouquet","l")}Ułóż bukiet</div>
 <div class="btn sm alt k-kronika">{ic("bouquet","l")}Moje bukiety</div>
 <div class="btn sm k-handel" style="position:relative">{img("ikona_sklep.png")}Na stragan</div>
 <div class="btn sm alt k-ogrod">{img("ikona_ogrod.png")}Do ogrodu</div>
</div>'''

def win_urzadz():
    sk = "".join(f'<div class="sketch">{ic(n)}<span>{l}</span></div>' for n, l in [("bench", "Ławka"), ("lantern", "Latarnia"), ("birdhouse", "Budka"), ("pot", "Donica")])
    return f'''<div class="head k-urzadz">{ribbon(img("ikona_urzadz.png") + "Urządź ogród", cat="k-urzadz")}</div>{close_btn()}
<div class="sub">Dekoracje i rozbudowa</div>
<div class="tray k-urzadz soon"><div class="sketches">{sk}</div><span class="stamp">Wkrótce</span></div>
<p class="lead">Ustawianie dekoracji szykujemy. <b>Już teraz możesz powiększyć ogród:</b> na mapie dotknij tabliczki ze strzałką.</p>
<div class="btn k-urzadz" style="width:100%">{ic("sign","l")}Rozbuduj ogród</div>'''

def win_kronika():
    tasks = [("k-ogrod", "sprout", "Posadź 3 rośliny", 2, 3), ("k-woda", "drop", "Podlej 4 razy", 1, 4), ("k-plony", "flower", "Zbierz 2 plony", 1, 2)]
    th = ""
    for k, i, t, d, n in tasks:
        done = d >= n
        th += f'''<div class="task {k}{" done" if done else ""}"><div class="medal sm">{ic(i)}</div><div class="mid"><div class="n ttl">{t}</div>
<div class="bar seg s{n}"><i style="width:{100*d/n:.1f}%"></i></div></div><span class="num">{d}/{n}</span><span class="stampc{" on" if done else ""}">{ic(i)}</span></div>'''
    return f'''<div class="head k-kronika">{ribbon(img("ikona_kronika.png") + "Pierwsza wiosna")}</div>{close_btn()}
<div class="sub">Kronika · rozdział 1</div>
<div class="story"><div class="polaroid">{img("halina_karta.jpg")}</div>
<div class="say k-kronika"><div class="bubble"><span class="name">Pani Halina</span><p>Ten ogródek długo czekał na kogoś takiego jak Ty. Zacznij od najprostszej rzeczy: posadź, podlej i doczekaj pierwszych kwiatów.</p><p class="hand sig">Reszta przyjdzie sama.</p></div></div></div>
<div class="tray">{th}</div>
<div class="reward"><span class="eyebrow" style="color:#7f4a0e">Nagroda</span><span class="chip k-plony">{ic("coin","s")}<span class="num">60</span> monet</span><span class="chip k-plony">{ic("star","s")}<span class="num">20</span> Mądrości</span></div>
<div class="btn k-plony off" style="width:100%">{ic("lock","l")}Odbierz nagrodę<span class="mini">ukończone 0 z 3</span></div>'''

def win_halina():
    return f'''<div class="head k-kronika">{ribbon(img("ikona_sasiedzi.png") + "Pani Halina")}</div>{close_btn()}
<div class="sub">Sąsiadka · prośba</div>
<div class="story"><div class="polaroid">{img("halina_karta.jpg")}</div>
<div class="say k-kronika"><div class="bubble"><span class="name">Pani Halina</span><p>Kwiaty dla sąsiadki. Wybierz chwilę, która Ci pasuje.</p><p class="hand sig">Prośbę możesz wymienić.</p></div></div></div>
<div class="ask paper k-kronika"><div class="thumb">{img("paczka_pansy.png")}</div>
<div class="mid"><div class="ttl" style="font-size:20px;line-height:1">2 × bukiet bratków</div><div class="hand" style="font-size:14px;color:#8a6a55">na stół dla wnuków</div>
<div class="row" style="display:flex;gap:6px;align-items:center;margin-top:2px"><span class="eyebrow" style="color:#8a6a55">W koszyku</span>{slots(0, 2, "bouquet")}<span class="num" style="font-size:14px;color:#4b3a86">0/2</span></div></div></div>
<div class="reward"><span class="eyebrow" style="color:#7f4a0e">Nagroda</span><span class="chip k-plony">{ic("coin","s")}<span class="num">15</span> monet</span></div>
<div style="display:flex;gap:10px"><div class="btn sm k-kronika off" style="flex:1">{ic("bouquet","l")}Przekaż kwiaty</div><div class="btn sm alt k-kronika" style="flex:1">{ic("swap","l")}Inna prośba</div></div>'''

WIN_CSS = '''
.grid2{display:grid;grid-template-columns:1fr 1fr;gap:10px;margin-top:12px}
.grid2 .btn{padding:0 10px;font-size:15.5px;gap:6px}
.grid2 .btn img{width:26px;height:26px}
.tray .rowc .chip{height:22px;font-size:11.5px;padding:0 8px 0 5px}
.tray .rowc .chip .num{font-size:13px}
.soon{position:relative;padding:14px 10px 12px}
.sketches{display:grid;grid-template-columns:repeat(4,1fr);gap:8px}
.sketch{display:grid;justify-items:center;gap:4px;padding:10px 4px 8px;border-radius:14px;border:2px dashed rgba(34,120,106,.35);background:rgba(255,255,255,.55)}
.sketch .i{width:34px;height:34px;fill:#b8ada0;opacity:.9}
.sketch span{font:800 11px/1 Nunito;color:#9a8b7c}
.soon .stamp{position:absolute;left:50%;top:50%;transform:translate(-50%,-50%) rotate(-9deg);font-size:22px;padding:6px 16px;background:rgba(255,253,246,.92)}
.lead{margin:12px 2px 14px;font:var(--w-body) 14.5px/1.4 var(--f-body)}
.lead b{color:#1b5f54}
.story{display:flex;gap:4px;align-items:flex-start;margin-bottom:12px}
.polaroid{flex:none;width:96px;padding:0;transform:rotate(-4deg);margin:4px 6px 0 0;filter:drop-shadow(0 3px 0 rgba(92,61,46,.25))}
.polaroid img{width:96px;height:96px;border-radius:10px}
.story .say{flex:1}
.story .bubble{padding:16px 12px 9px}
.story .bubble p{font-size:13.5px}
.sig{margin-top:4px !important;text-align:right;font:600 14px/1.2 var(--f-hand) !important;color:#5d4a9e}
.task .medal.sm{width:32px;height:32px}
.reward{display:flex;align-items:center;gap:6px;flex-wrap:wrap;margin:12px 2px 12px}
.btn .mini{position:absolute;right:12px;bottom:-11px;font:900 10.5px/1 Nunito;color:#8a6a55;background:#fff8e9;border:2px solid #5c3d2e;border-radius:999px;padding:3px 7px;text-shadow:none}
.who{display:flex;gap:12px;align-items:center;margin:0 4px 12px}
.ava2{width:64px;height:64px;border-radius:50%;overflow:hidden;border:2.5px solid #5c3d2e;box-shadow:0 0 0 3px #9883d5,0 0 0 5.5px #5c3d2e;margin:4px}
.ava2 img{width:100%;height:100%;object-fit:cover}
.hearts{display:flex;gap:2px}
.ask{display:flex;gap:10px;padding:10px;border-radius:18px;background:#f6f2fd}
.ask .thumb{width:70px;height:70px;border-radius:16px;background:radial-gradient(circle at 50% 40%,#fff,#ede8fa 80%);border:2px solid #5c3d2e;display:grid;place-items:center;flex:none}
.ask .thumb img{width:58px;height:58px;object-fit:contain}
.ask .mid{display:grid;gap:4px;align-content:center}
.guidepos{position:absolute;z-index:5}
.bar.seg.s2{--seg:50%}.bar.seg.s3{--seg:33.3333%}.bar.seg.s4{--seg:25%}
.under-win{position:absolute;inset:-6px;background-size:402px 857px;background-position:center;filter:blur(2.2px)}
.guide{position:relative}
.guide::before{content:"";position:absolute;top:-9px;left:22px;width:14px;height:14px;background:#ffe58a;border-left:2.5px solid #5c3d2e;border-top:2.5px solid #5c3d2e;transform:rotate(45deg)}
'''

BAR_CSS = '''
.bed .note{font:900 11px/1 Nunito;color:#a8452e;margin-left:2px}
.bed2{display:flex;align-items:center;gap:10px;padding:7px 8px;border-radius:18px}
.thumb2{width:46px;height:46px;border-radius:13px;border:2px solid #5c3d2e;background:radial-gradient(circle at 50% 40%,#fff,#e7f3d9 80%);display:grid;place-items:center;flex:none}
.thumb2 img{width:40px;height:40px;object-fit:contain}
.mid2{flex:1;display:grid;gap:4px;justify-items:start}
.n2{font-size:17px;line-height:1}
.gauge{position:relative;width:46px;height:46px;flex:none}
.gauge svg{position:absolute;inset:0}
.gauge span{position:absolute;left:0;right:0;top:7px;display:flex;justify-content:center}
.gauge b{position:absolute;left:0;right:0;bottom:8px;text-align:center;font-size:11px;color:#1d5682}
.swapbtn.sm{width:46px;height:46px;border-radius:14px}
'''

if __name__ == "__main__":
    # 1. Ogród: teraz i propozycja
    body = f'''<div class="board">
<div class="col"><span class="cap-lab">Teraz</span>{shot("przed-01-start.jpg")}</div>
<div class="col"><span class="cap-lab po">Propozycja</span>{garden_after()}</div>
</div>'''
    page("ogrod.html", body, BAR_CSS)

    # 2. Okna: teraz i propozycja
    guide = '<div class="guidepos" style="left:40px;top:616px;z-index:30"><span class="guide">' + ic("hand") + 'Sprzedaj plony Basi</span></div>'
    body = f'''<div class="board">
<div class="col"><span class="cap-lab">Spiżarnia · teraz</span>{shot("przed-06c-wskazanie-straganu.jpg")}</div>
<div class="col"><span class="cap-lab po">Spiżarnia · propozycja</span>{win_phone(win_spizarnia(), top=150, extra=guide)}</div>
</div>'''
    page("okno-spizarnia.html", body, BAR_CSS + WIN_CSS)
    body = f'''<div class="board">
<div class="col"><span class="cap-lab">Urządź · teraz</span>{shot("przed-16c-urzadz.jpg")}</div>
<div class="col"><span class="cap-lab po">Urządź · propozycja</span>{win_phone(win_urzadz(), top=220)}</div>
</div>'''
    page("okno-urzadz.html", body, BAR_CSS + WIN_CSS)
    body = f'''<div class="board">
<div class="col"><span class="cap-lab">Kronika · teraz</span>{shot("przed-16d-kronika-ze-skrotu.jpg")}</div>
<div class="col"><span class="cap-lab po">Kronika · propozycja</span>{win_phone(win_kronika(), top=120)}</div>
</div>'''
    page("okno-kronika.html", body, BAR_CSS + WIN_CSS)
    body = f'''<div class="board">
<div class="col"><span class="cap-lab">Prośba Haliny · teraz</span>{shot("przed-11-halina.jpg")}</div>
<div class="col"><span class="cap-lab po">Prośba Haliny · propozycja</span>{win_phone(win_halina(), top=170)}</div>
</div>'''
    page("okno-halina.html", body, BAR_CSS + WIN_CSS)
    print("ok")

# ---------- Tablica wariantów pasków ----------
BOARD_CSS = '''
.vb{padding:30px 34px 40px;display:grid;gap:30px;width:1320px}
.vb h2{margin:0;font:800 28px/1.1 "Baloo 2";color:#4a3123}
.vb h2 small{font:800 15px/1.3 Nunito;color:#8a6a55;margin-left:10px}
.sec{display:grid;gap:14px}
.grid3{display:grid;grid-template-columns:repeat(3,410px);gap:22px 24px}
.grid2b{display:grid;grid-template-columns:repeat(2,410px);gap:22px 24px}
.item{display:grid;gap:8px;align-content:start}
.lab{display:flex;gap:8px;align-items:center;font:900 12.5px/1 Nunito;letter-spacing:.06em;text-transform:uppercase;color:#6b4f3c}
.lab b{display:inline-grid;place-items:center;min-width:30px;height:24px;padding:0 7px;border-radius:8px;background:#4a3123;color:#fff8e9;font:800 14px/1 "Baloo 2";letter-spacing:0}
.lab .rec{padding:4px 8px;border-radius:999px;background:#74b04a;color:#fff;letter-spacing:.04em}
.strip{position:relative;width:410px;padding:16px 10px;border-radius:22px;background:url(img/swiat.jpg) center / 420px auto;overflow:hidden;box-shadow:0 0 0 3px #5c3d2e}
.strip.tall{padding:22px 10px 14px}
.strip .row{display:flex;gap:6px;align-items:center}
.note2{font:700 13.5px/1.35 Nunito;color:#6b4f3c;max-width:410px}
'''

def strip(inner, pos="50% 20%", cls=""):
    return f'<div class="strip {cls}" style="background-position:{pos}">{inner}</div>'

def item(code, name, inner, rec=False, note=""):
    r = '<span class="rec">polecam</span>' if rec else ""
    n = f'<div class="note2">{note}</div>' if note else ""
    b = f'<b>{code}</b>' if code else ""
    return f'<div class="item"><div class="lab">{b}{name}{r}</div>{inner}{n}</div>'

def board_paski():
    A = [
      item("A1", "Karta z medalem Kroniki", strip(f'<div class="row">{questA("posadz")}{weather(False)}</div>', "50% 8%"), True,
           "Medal Kroniki to też przycisk otwierający Kronikę. Ikona i sloty mają kolor zadania."),
      item("A1", "ta sama karta, podlewanie", strip(f'<div class="row">{questA("podlej")}{weather(True)}</div>', "50% 30%"), False,
           "Pada deszcz: przycisk pogody robi się niebieski."),
      item("A1", "ta sama karta, zbiór", strip(f'<div class="row">{questA("zbierz", d=1)}{weather(False)}</div>', "50% 52%"), False,
           "Sloty wypełniają się kwiatkami, jak paczki w Stardew Valley."),
      item("A2", "Wstęga jak w R01", strip(questB("posadz"), "50% 70%", "tall"), False,
           "Najbardziej ozdobna, zajmuje więcej miejsca u góry ekranu."),
      item("A3", "Kolorowa pigułka", strip(f'<div class="row">{questC("posadz")}{weather(False)}</div><div class="row" style="margin-top:10px">{questC("podlej")}{weather(False)}</div><div class="row" style="margin-top:10px">{questC("zbierz")}{weather(False)}</div>', "50% 88%"), False,
           "Najoszczędniejsza. Kolor zmienia się z zadaniem, ale ginie informacja, że to Kronika."),
    ]
    B = [
      item("B1", "Karta rabatki: pusta", strip(bed("pusta"), "50% 60%", "tall"), True, "Etykieta stanu na krawędzi karty, wilgotność jako pasek z zakresem „w sam raz”."),
      item("B1", "rośnie", strip(bed("rosnie"), "50% 64%", "tall"), False, "Pierścień wokół paczki pokazuje wzrost."),
      item("B1", "sucho", strip(bed("sucho"), "50% 68%", "tall"), False, "Za mało wody: etykieta i pasek na koralowo."),
      item("B1", "do zbioru", strip(bed("zbior", packet="paczka_tulip.png", name="Tulipan"), "50% 72%", "tall"), False, "Pełny złoty pierścień, gotowe do zbioru."),
      item("B2", "Wersja zwarta", strip(bedB2("rosnie") + '<div style="height:10px"></div>' + bedB2("sucho"), "50% 76%"), False, "Jeden rząd, okrągły wskaźnik wody. Mniej miejsca, mniej tekstu."),
    ]
    D = [
      item("D1", "Komunikat ogrodu", strip(toast("Ogród spokojnie na Ciebie czekał. <b>Rośliny są na swoich rabatkach.</b>"), "50% 12%"), True, "Kolor i ikona mówią, czego dotyczy wiadomość. Kreska na dole to czas do zniknięcia."),
      item("D1", "woda", strip(toast("Ziemia na rabatce wyschła. <b>Podlej różę, zanim zwiędnie.</b>", "k-woda", "drop", 35), "50% 34%"), False, ""),
      item("D1", "sprzedaż", strip(toast("Basia kupiła 4 róże. <b>+64 monety</b> trafiają do sakiewki.", "k-handel", "coin", 80), "50% 56%"), False, ""),
      item("D2", "Dymek postaci", strip(say("Pani Halina", "Dzień dobry! Ogród kwitnie w oczach. Pamiętaj o podlewaniu róż."), "50% 80%", "tall"), True, "Gdy mówi postać: portret i imię na tabliczce, jak w Animal Crossing i w R01."),
    ]
    E = [
      item("", "Przycisk pogody", strip(f'<div class="row" style="justify-content:center;gap:30px">{weather(False)}{weather(True)}</div>', "50% 40%"), False, "Słońce z chmurką = nie pada, chmura z kroplami = pada."),
      item("", "Wskazówka samouczka", strip('<div class="row" style="justify-content:center;padding-top:8px"><span class="guide">' + ic("hand") + 'Sprzedaj plony Basi</span></div>', "50% 90%"), False, "Jedna żółta wskazówka ze strzałką do celu, zawsze w tym samym stylu."),
      item("", "Przyciski akcji", strip(f'<div class="row" style="gap:10px">{actions("pusta")}</div><div class="row" style="gap:10px;margin-top:10px">{actions("zbior")}</div>', "50% 95%"), False, "Podlej zawsze niebieski, Posadź zielony, Zbierz złoty. Koszt nasion na przycisku."),
    ]
    return f'''<div class="vb">
<div class="sec"><h2>A · Pasek zadania Kroniki<small>zamiast „Kronika: Posadź 3 rośliny · 0/3”</small></h2><div class="grid3">{"".join(A)}</div></div>
<div class="sec"><h2>B · Karta wybranej rabatki<small>zamiast „Róża Angielska · Pusta rabatka / Wilgotność 24% · Nasiona: 35 monet”</small></h2><div class="grid3">{"".join(B)}</div></div>
<div class="sec"><h2>D · Komunikaty<small>zamiast kremowego paska z tekstem na środku</small></h2><div class="grid2b">{"".join(D)}</div></div>
<div class="sec"><h2>Drobiazgi w tym samym stylu</h2><div class="grid3">{"".join(E)}</div></div>
</div>'''

if __name__ == "__main__":
    page("paski.html", board_paski(), BAR_CSS + WIN_CSS + BOARD_CSS)
    print("paski ok")
