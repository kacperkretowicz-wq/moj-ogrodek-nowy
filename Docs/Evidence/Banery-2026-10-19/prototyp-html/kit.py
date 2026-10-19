# Klocki makiet: ikony SVG, wstęga, komponenty. Wspólne dla prototypów (MODE="local") i płótna (MODE="canvas").
L = "#5c3d2e"
MODE = "local"
BLOB = {}  # nazwa pliku -> /_blob/<id> (tryb płótna)

def R(name):
    """Adres obrazka: lokalnie img/<plik>, na płótnie wgrany zasób."""
    return BLOB[name] if MODE == "canvas" else f"img/{name}"

ICONS = {
 "coin": f'<circle cx="12" cy="12" r="9.2" fill="#f8c94f" stroke="{L}" stroke-width="1.8"/><circle cx="12" cy="12" r="6.1" fill="#f2b33d" stroke="#c98a22" stroke-width="1.2"/><path d="M9.2 14l.9-3.6 1.9 1.7 1.9-1.7.9 3.6z" fill="#ffe08a" stroke="#c98a22" stroke-width="1" stroke-linejoin="round"/><path d="M6.4 9a6.6 6.6 0 0 1 3.6-3.3" stroke="#fff6d0" stroke-width="1.5" fill="none" stroke-linecap="round"/>',
 "star": f'<path d="M12 2.8l2.7 5.6 6.1.8-4.5 4.2 1.1 6-5.4-2.9-5.4 2.9 1.1-6-4.5-4.2 6.1-.8z" fill="#ffd24f" stroke="{L}" stroke-width="1.8" stroke-linejoin="round"/><path d="M8.4 9.8l2.3-.3" stroke="#fff3b8" stroke-width="1.5" stroke-linecap="round"/>',
 "drop": f'<path d="M12 2.8C12 2.8 5.6 10.2 5.6 14.6a6.4 6.4 0 0 0 12.8 0C18.4 10.2 12 2.8 12 2.8z" fill="#5db8ea" stroke="{L}" stroke-width="1.8" stroke-linejoin="round"/><path d="M9 14.4c0-1.6.8-3.1 1.7-4.3" stroke="#e6f6ff" stroke-width="1.7" stroke-linecap="round" fill="none"/>',
 "rain": f'<path d="M7 14.8h10.3a3.7 3.7 0 0 0 .3-7.4 5.3 5.3 0 0 0-10.1-1A4.2 4.2 0 0 0 7 14.8z" fill="#fffdf6" stroke="{L}" stroke-width="1.7" stroke-linejoin="round"/><path d="M8.3 17.6l-1.1 2.6M12.3 17.6l-1.1 2.6M16.3 17.6l-1.1 2.6" stroke="#2f88c6" stroke-width="2.1" stroke-linecap="round"/>',
 "suncloud": f'<circle cx="15.6" cy="8.2" r="4.3" fill="#ffd24f" stroke="{L}" stroke-width="1.6"/><path d="M15.6 1.8v1.4M21.6 8.2h-1.3M19.9 3.9l-1 1" stroke="#e0a21c" stroke-width="1.6" stroke-linecap="round"/><path d="M5.6 19h9.6a3.5 3.5 0 0 0 .3-7 5 5 0 0 0-9.5-.9A3.9 3.9 0 0 0 5.6 19z" fill="#fffdf6" stroke="{L}" stroke-width="1.7" stroke-linejoin="round"/>',
 "flower": f'<g fill="{L}"><circle cx="12" cy="6.4" r="4.4"/><circle cx="17.4" cy="10.3" r="4.4"/><circle cx="15.3" cy="16.6" r="4.4"/><circle cx="8.7" cy="16.6" r="4.4"/><circle cx="6.6" cy="10.3" r="4.4"/></g><g fill="#f59cc2"><circle cx="12" cy="6.4" r="3.5"/><circle cx="17.4" cy="10.3" r="3.5"/><circle cx="15.3" cy="16.6" r="3.5"/><circle cx="8.7" cy="16.6" r="3.5"/><circle cx="6.6" cy="10.3" r="3.5"/></g><circle cx="12" cy="12" r="3.1" fill="#ffd24f" stroke="{L}" stroke-width="1.5"/>',
 "sprout": f'<path d="M12 20.5v-8" stroke="{L}" stroke-width="2" stroke-linecap="round"/><path d="M12 13.2c-.5-3.8-3.3-6.1-7.4-5.9.1 4 3 6.3 7.4 5.9z" fill="#86c25e" stroke="{L}" stroke-width="1.6" stroke-linejoin="round"/><path d="M12 11.6c.3-4.3 3.3-6.9 7.7-6.7-.1 4.4-3.2 7-7.7 6.7z" fill="#a6d874" stroke="{L}" stroke-width="1.6" stroke-linejoin="round"/><path d="M6.5 20.6h11" stroke="#9a6a45" stroke-width="2.4" stroke-linecap="round"/>',
 "swap": '<path d="M5 9.2h11.6l-3.1-3.1M19 14.8H7.4l3.1 3.1" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round"/>',
 "lock": f'<path d="M8.2 10.6V8.2a3.8 3.8 0 0 1 7.6 0v2.4" fill="none" stroke="{L}" stroke-width="2"/><rect x="5.6" y="10.4" width="12.8" height="10" rx="2.8" fill="#f2c45a" stroke="{L}" stroke-width="1.8"/><circle cx="12" cy="15.2" r="1.6" fill="{L}"/>',
 "hand": f'<path d="M9.4 21.2c-2.3 0-3.7-1.6-4-3.4l-.8-4.4c-.2-1 .5-1.8 1.4-1.8.7 0 1.2.4 1.4 1.1l.6 2V5.3c0-1 .7-1.8 1.7-1.8s1.7.8 1.7 1.8V10l.1-.6c.2-.8.9-1.2 1.6-1.1.8.1 1.3.8 1.2 1.6l-.1.9.3-.6c.3-.7 1.1-1 1.8-.7.6.3.9 1 .7 1.7l-.2.6c.3-.4.9-.6 1.4-.4.7.2 1 .9.8 1.6l-1.2 4.4c-.6 2.3-2.6 3.8-5 3.8z" fill="#ffe1c4" stroke="{L}" stroke-width="1.6" stroke-linejoin="round"/>',
 "leaf": f'<path d="M4.8 19.2c-.6-7.7 4.6-13.5 14.5-14.1.4 9.4-5.3 14.7-14.5 14.1z" fill="#86c25e" stroke="{L}" stroke-width="1.7" stroke-linejoin="round"/><path d="M5.4 18.6c3-3.6 6.4-6.8 10.5-9.7" stroke="#4f8a2f" stroke-width="1.5" stroke-linecap="round" fill="none"/>',
 "basket": f'<path d="M7.4 10.2a4.6 4.6 0 0 1 9.2 0" fill="none" stroke="{L}" stroke-width="2"/><path d="M3.8 10.2h16.4l-1.9 9a2 2 0 0 1-2 1.6H7.7a2 2 0 0 1-2-1.6z" fill="#e8a95e" stroke="{L}" stroke-width="1.8" stroke-linejoin="round"/><path d="M5 13.6h14M5.8 17h12.4M9.4 10.8l.6 9.6M14.6 10.8l-.6 9.6" stroke="#b9773a" stroke-width="1.2"/>',
 "bouquet": f'<path d="M7.4 11.6h9.2l-3.7 9.2a1 1 0 0 1-1.8 0z" fill="#f6e3bf" stroke="{L}" stroke-width="1.7" stroke-linejoin="round"/><circle cx="8.4" cy="9" r="3.1" fill="#f59cc2" stroke="{L}" stroke-width="1.5"/><circle cx="15.6" cy="9" r="3.1" fill="#b9a5ea" stroke="{L}" stroke-width="1.5"/><circle cx="12" cy="5.6" r="3.1" fill="#ffd24f" stroke="{L}" stroke-width="1.5"/>',
 "sign": f'<path d="M11.5 21.5V3.8" stroke="{L}" stroke-width="2.3" stroke-linecap="round"/><path d="M4.6 5.6h10.6l3.2 2.8-3.2 2.8H4.6z" fill="#e0a86b" stroke="{L}" stroke-width="1.7" stroke-linejoin="round"/><path d="M18.4 12.6H8.2l-3 2.6 3 2.6h10.2z" fill="#c98d55" stroke="{L}" stroke-width="1.7" stroke-linejoin="round"/>',
 "heart": f'<path d="M12 20.2s-7.6-4.6-7.6-10.1A4.2 4.2 0 0 1 12 7.7a4.2 4.2 0 0 1 7.6 2.4c0 5.5-7.6 10.1-7.6 10.1z" fill="#f2778f" stroke="{L}" stroke-width="1.7" stroke-linejoin="round"/>',
 "sparkle": f'<path d="M12 2.6l2.1 6.6 6.6 2.4-6.6 2.2L12 21l-2.1-7.2-6.6-2.2 6.6-2.4z" fill="#fff1a6" stroke="{L}" stroke-width="1.5" stroke-linejoin="round"/>',
 "chev": '<path d="M9 5l7 7-7 7" stroke="currentColor" stroke-width="2.8" fill="none" stroke-linecap="round" stroke-linejoin="round"/>',
 "bench": '<path fill="#b8ada0" d="M3 11h18v3H3zM5 14h2.2v6H5zM16.8 14H19v6h-2.2zM4.2 6.5h15.6V10H4.2z"/>',
 "lantern": '<path fill="#b8ada0" d="M11 1.8h2v3h-2zM8.4 4.8h7.2l1.2 3H7.2zM8 7.8h8v10.4H8zM9.6 18.2h4.8v2.6H9.6z"/>',
 "birdhouse": '<path fill="#b8ada0" d="M12 2.6l9 7.6H3zM5.6 10.2h12.8V21H5.6z"/><circle cx="12" cy="14.6" r="2.2" fill="#fff"/>',
 "pot": '<path fill="#b8ada0" d="M6.6 12.4h10.8l-1.6 8.2H8.2zM5.6 10h12.8v2.8H5.6z"/><circle fill="#b8ada0" cx="12" cy="5.6" r="3.2"/><circle fill="#b8ada0" cx="7.4" cy="7.4" r="2.4"/><circle fill="#b8ada0" cx="16.6" cy="7.4" r="2.4"/>',
}
INLINE_ONLY = {"swap", "chev"}  # kolor z currentColor, zostają w kodzie

def ic(name, cls="", style=""):
    st = f' style="{style}"' if style else ""
    if MODE == "canvas" and name not in INLINE_ONLY:
        return f'<img class="i {cls}" src="{R("i-" + name + ".svg")}" alt=""{st}>'
    return f'<svg class="i {cls}" viewBox="0 0 24 24" aria-hidden="true"{st}>{ICONS[name]}</svg>'

def icon_file(name):
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" width="48" height="48">{ICONS[name]}</svg>'

def img(src, cls="", alt=""):
    return f'<img src="{R(src)}" class="{cls}" alt="{alt}">'

# Kolory kategorii (do wstęg zapisanych jako pliki SVG)
CATS = {
  "k-ogrod":   ("#74b04a", "#93c967", "#3f7a26"),
  "k-woda":    ("#4ea6dd", "#79c1ec", "#22679b"),
  "k-plony":   ("#f0a83a", "#f8c460", "#ad6512"),
  "k-handel":  ("#ec7b5d", "#f59c80", "#a8452e"),
  "k-kronika": ("#9883d5", "#b5a5e6", "#5d4a9e"),
  "k-urzadz":  ("#45b3a1", "#6fcbbb", "#22786a"),
}

def _leaves():
    leaf = lambda x, y, r, s, c: (f'<g transform="translate({x} {y}) rotate({r}) scale({s})">'
        f'<path d="M0 0C6-11 24-12 32 0 24 12 6 11 0 0z" fill="{c}" stroke="{L}" stroke-width="2.4" stroke-linejoin="round"/>'
        f'<path d="M3 0h24" stroke="#4f8a2f" stroke-width="1.8" stroke-linecap="round"/></g>')
    return (leaf(46, 16, -150, .78, "#8fc764") + leaf(40, 22, -118, .62, "#a6d874") +
            leaf(254, 16, -30, .78, "#8fc764") + leaf(260, 22, -62, .62, "#a6d874"))

def ribbon_svg(gid, c, c2, cd, leaves=True, standalone=False):
    lv = _leaves() if leaves else ""
    # Plik: pole widzenia poszerzone o margines na listki (obrazek nie wychodzi poza swoje pole)
    ns = ' xmlns="http://www.w3.org/2000/svg" width="320" height="88" viewBox="-10 -12 320 88"' if standalone else ' aria-hidden="true" viewBox="0 0 300 64"'
    return (f'<svg{ns} preserveAspectRatio="none">'
      f'<defs><linearGradient id="{gid}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{c2}"/><stop offset=".7" stop-color="{c}"/></linearGradient></defs>'
      f'{lv}'
      f'<path d="M3 22h44v36H3l11-18z" fill="{c}" stroke="{L}" stroke-width="2.5" stroke-linejoin="round"/>'
      f'<path d="M297 22h-44v36h44l-11-18z" fill="{c}" stroke="{L}" stroke-width="2.5" stroke-linejoin="round"/>'
      f'<path d="M3 22h44v36H3l11-18z" fill="rgba(60,30,20,.22)"/><path d="M297 22h-44v36h44l-11-18z" fill="rgba(60,30,20,.22)"/>'
      f'<path d="M28 50l19 8V48z" fill="{cd}" stroke="{L}" stroke-width="2.2" stroke-linejoin="round"/>'
      f'<path d="M272 50l-19 8V48z" fill="{cd}" stroke="{L}" stroke-width="2.2" stroke-linejoin="round"/>'
      f'<path d="M28 10Q150-3 272 10V50Q150 37 28 50z" fill="url(#{gid})" stroke="{L}" stroke-width="2.6" stroke-linejoin="round"/>'
      f'<path d="M36 15Q150 3 264 15" fill="none" stroke="rgba(255,255,255,.55)" stroke-width="1.6" stroke-dasharray="5 4" stroke-linecap="round"/>'
      f'<path d="M36 45Q150 33 264 45" fill="none" stroke="rgba(255,255,255,.4)" stroke-width="1.6" stroke-dasharray="5 4" stroke-linecap="round"/>'
      f'</svg>')

_rid = [0]
def ribbon(label_html, w=300, leaves=True, cat="k-kronika"):
    """Wstęga tytułowa jak „Kronika ogrodu” z R01: pasmo w kolorze sprawy, ciemniejsze końce, listki."""
    c, c2, cd = CATS[cat]
    if MODE == "canvas":
        art = f'<img class="rb" src="{R("wstega-" + cat + ("" if leaves else "-bez") + ".svg")}" alt="">'
    else:
        _rid[0] += 1
        art = ribbon_svg(f"rg{_rid[0]}", c, c2, cd, leaves)
    return f'<div class="ribbon" style="width:{w}px">{art}<div class="lbl">{label_html}</div></div>'
