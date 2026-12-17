"""Draws the style test's flat art other than the cast (doodles, ghost, sky page, sun, moon,
grass ticks, captions) as SVG pages, then renders each to a transparent PNG with headless Chrome.
The cast comes from make_cards.py.

Usage: python3 -I gen_cards.py <out_dir>
"""
import os
import subprocess
import sys
import tempfile

OUT = sys.argv[1]
TMP = tempfile.mkdtemp(prefix="sts_art_")
CHROME = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
os.makedirs(OUT, exist_ok=True)
os.makedirs(TMP, exist_ok=True)

PAPER = "#F7F1E3"
INK = "#2A2B45"
BIRO = "#2F4BA0"
PENCIL = "#8E8A99"
ROSE = "#E8457C"
SKIN = "#FBEBD8"
RULE = "#BCD3EC"
WHITE = "#FFFFFF"
SEEDS = [3, 11, 19]


def defs(seed):
    return (f'<defs><filter id="wob" filterUnits="userSpaceOnUse" x="-100" y="-100" width="4400" height="1400">'
            f'<feTurbulence type="fractalNoise" baseFrequency="0.012" numOctaves="2" seed="{seed}" result="t"></feTurbulence>'
            f'<feDisplacementMap in="SourceGraphic" in2="t" scale="7" xChannelSelector="R" yChannelSelector="G"></feDisplacementMap></filter></defs>')


def line(d, sw=8, col=INK, fill="none", extra=""):
    return (f'<path d="{d}" fill="{fill}" stroke="{col}" stroke-width="{sw}" stroke-linecap="round" '
            f'stroke-linejoin="round" filter="url(#wob)" {extra}></path>')


def solid(d, col):
    return f'<path d="{d}" fill="{col}"></path>'


def circ(cx, cy, r):
    return f"M{cx - r:.1f} {cy:.1f} a{r:.1f} {r:.1f} 0 1 0 {2 * r:.1f} 0 a{r:.1f} {r:.1f} 0 1 0 {-2 * r:.1f} 0 Z"


def ell(cx, cy, rx, ry):
    return f"M{cx - rx:.1f} {cy:.1f} a{rx:.1f} {ry:.1f} 0 1 0 {2 * rx:.1f} 0 a{rx:.1f} {ry:.1f} 0 1 0 {-2 * rx:.1f} 0 Z"


def rect(x, y, w, h):
    return f"M{x:.1f} {y:.1f} h{w:.1f} v{h:.1f} h{-w:.1f} Z"


def render(name, w, h, body):
    html = (f"<!doctype html><html><head><meta charset='utf-8'>"
            f"<link href='https://fonts.googleapis.com/css2?family=Gochi+Hand&display=swap' rel='stylesheet'></head>"
            f"<body style='margin:0;background:transparent'>"
            f"<svg width='{w}' height='{h}' viewBox='0 0 {w} {h}' xmlns='http://www.w3.org/2000/svg' style='display:block'>{body}</svg></body></html>")
    page = os.path.join(TMP, name + ".html")
    open(page, "w").write(html)
    out = os.path.join(OUT, name + ".png")
    subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars",
                    "--default-background-color=00000000", "--virtual-time-budget=3000",
                    f"--window-size={w},{h}", f"--screenshot={out}", "file://" + page],
                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, check=True)
    print("wrote", out)


# ------------------------------------------------------------------ doodles
def ghost_path(cx, top, s):
    return (f"M{cx - 26 * s:.1f} {top + 36 * s:.1f} q{-3 * s:.1f} {-36 * s:.1f} {26 * s:.1f} {-36 * s:.1f} "
            f"q{29 * s:.1f} 0 {26 * s:.1f} {36 * s:.1f} l{-6 * s:.1f} {-5 * s:.1f} l{-6 * s:.1f} {7 * s:.1f} "
            f"l{-7 * s:.1f} {-7 * s:.1f} l{-7 * s:.1f} {7 * s:.1f} l{-6 * s:.1f} {-7 * s:.1f} l{-6 * s:.1f} {7 * s:.1f} Z")


def doodle(seed):
    s = 3.2
    g = ghost_path(110, 14, s)
    return (defs(seed) + line(g, 9, ROSE, WHITE)
            + f'<circle cx="{110 - 7 * s:.1f}" cy="{14 + 16 * s:.1f}" r="{2.8 * s:.1f}" fill="{INK}"></circle>'
            f'<circle cx="{110 + 7 * s:.1f}" cy="{14 + 16 * s:.1f}" r="{2.8 * s:.1f}" fill="{INK}"></circle>')


def manor_ghost(seed, sketch):
    s = 5.4
    g = ghost_path(200, 16, s)
    if sketch:
        return defs(seed) + line(g, 6, PENCIL, "none", 'stroke-dasharray="18 14"')
    return (defs(seed) + line(g, 10, INK, WHITE)
            + f'<circle cx="{200 - 8 * s:.1f}" cy="{16 + 17 * s:.1f}" r="{3.4 * s:.1f}" fill="{INK}"></circle>'
            f'<circle cx="{200 + 8 * s:.1f}" cy="{16 + 17 * s:.1f}" r="{3.4 * s:.1f}" fill="{INK}"></circle>'
            + line(f"M{200 - 9 * s:.1f} {16 + 28 * s:.1f} q{9 * s:.1f} {-6 * s:.1f} {18 * s:.1f} 0", 8))


# ------------------------------------------------------------------ sky
def backdrop():
    W, H = 4096, 1024
    o = [defs(5), f'<rect width="{W}" height="{H}" fill="{PAPER}"></rect>']
    o.append(f'<g stroke="{RULE}" stroke-width="5">' + "".join(
        f'<line x1="0" y1="{y}" x2="{W}" y2="{y}"></line>' for y in range(64, H, 96)) + "</g>")
    def cloud(x, y, k):
        nums = [(8, -34), (40, -24), (14, -26), (44, -10), (30, -8), (34, 22), (24, 4), (12, 24)]
        q = " ".join(f"q{a * k:.0f} {b * k:.0f} {c * k:.0f} {d * k:.0f}" for (a, b), (c, d) in zip(nums[0::2], nums[1::2]))
        return f"M{x} {y} {q} l{-132 * k:.0f} {2 * k:.0f} q{-20 * k:.0f} {-6 * k:.0f} {2 * k:.0f} {-14 * k:.0f}"
    for (x, y, k) in ((1520, 470, 2.6), (2280, 300, 2.2), (2620, 520, 1.7)):
        o.append(line(cloud(x, y, k), 10, BIRO))
    hp = []
    import math
    for i in range(0, 4097, 32):
        y = 690 - 30 * math.sin(i * 0.0021 + 0.6) - 18 * math.sin(i * 0.0057 + 2.0)
        hp.append(f"{i} {y:.0f}")
    o.append(f'<path d="M0 1024 L{" L".join(hp)} L4096 1024 Z" fill="{PAPER}"></path>')
    o.append(line("M" + " L".join(hp), 9))
    o.append(line("M1880 470 l26 -20 l26 20 M1960 440 l20 -15 l20 15", 8, BIRO))
    return "".join(o)


def sun(seed):
    return defs(seed) + line(circ(200, 200, 110), 10) + line(
        "M200 40 L200 4 M200 360 L200 396 M40 200 L4 200 M360 200 L396 200 M86 86 L60 60 M314 86 L340 60 M86 314 L60 340 M314 314 L340 340", 10)


def moon(seed):
    return (defs(seed) + line("M250 80 a130 130 0 1 0 60 240 a100 100 0 1 1 -60 -240 Z", 10)
            + line("M60 70 l0 40 M40 90 l40 0 M340 340 l0 30 M325 355 l30 0 M80 330 l0 26 M67 343 l26 0", 7))


def ticks(seed):
    return defs(seed) + line("M14 56 l12 -36 l10 36 M50 58 l10 -30 l9 30", 6, PENCIL)


def caption(text, col=BIRO):
    return f'<text x="10" y="92" font-family="Gochi Hand, cursive" font-size="92" fill="{col}">{text}</text>'


for i, sd in enumerate(SEEDS):
    render(f"doodle_{i}", 220, 190, doodle(sd))
    render(f"ghost_ink_{i}", 400, 300, manor_ghost(sd, False))
render("ghost_sketch", 400, 300, manor_ghost(3, True))
render("backdrop", 4096, 1024, backdrop())
render("sun", 400, 400, sun(3))
render("moon", 400, 400, moon(3))
render("ticks", 80, 64, ticks(3))
render("cap_day", 1300, 120, caption("Tuesday. what I told Juno"))
render("cap_night", 1300, 120, caption("after bedtime"))
render("cap_dawn", 1300, 120, caption("Wednesday. it came TRUE!!"))


