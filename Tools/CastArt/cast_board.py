"""Builds the claude.ai canvas board "The cast: who Pip draws" and a local preview."""
import base64
import sys

import os

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from cast_art import *  # noqa: E402

# Usage: python3 -I cast_board.py <out_dir>  (writes Cast.dc.html, the canvas board, and Cast-preview.html)
OUT_DIR = sys.argv[1] if len(sys.argv) > 1 else HERE
OUT = os.path.join(OUT_DIR, "Cast.dc.html")
PREVIEW = os.path.join(OUT_DIR, "Cast-preview.html")
BOARD_H = 4120
RULE = "#BCD3EC"
MUTED = "#6B6480"


def ruled(w, h, start=36, gap=36, op=1):
    return f'<g stroke="{RULE}" stroke-width="1.1" opacity="{op}">' + "".join(
        f'<line x1="0" y1="{y}" x2="{w}" y2="{y}"></line>' for y in range(start, h, gap)) + "</g>"


def hand(x, y, text, size=22, col=BIRO, anchor="middle", rot=0):
    t = f' transform="rotate({rot} {x} {y})"' if rot else ""
    return (f'<text x="{x}" y="{y}" font-family="Gochi Hand, cursive" font-size="{size}" fill="{col}" '
            f'text-anchor="{anchor}"{t}>{text}</text>')


def svg_open(w, h, label, seed=4):
    return (f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}" role="img" aria-label="{label}" '
            f'style="display: block; border-radius: 14px">' + defs(seed) + f'<rect width="{w}" height="{h}" fill="{PAPER}"></rect>')


def ghost(cx, top, s, col=ROSE):
    g = (f"M{cx - 26 * s:.1f} {top + 36 * s:.1f} q{-3 * s:.1f} {-36 * s:.1f} {26 * s:.1f} {-36 * s:.1f} "
         f"q{29 * s:.1f} 0 {26 * s:.1f} {36 * s:.1f} l{-6 * s:.1f} {-5 * s:.1f} l{-6 * s:.1f} {7 * s:.1f} "
         f"l{-7 * s:.1f} {-7 * s:.1f} l{-7 * s:.1f} {7 * s:.1f} l{-6 * s:.1f} {-7 * s:.1f} l{-6 * s:.1f} {7 * s:.1f} Z")
    return (ink(g, 2.6, col, WHITE) + dot(cx - 7 * s, top + 15 * s, 2.5 * s) + dot(cx + 7 * s, top + 15 * s, 2.5 * s))


# ---------------------------------------------------------------- 1. the lineup
LINEUP = [
    ("Pip", pip_front, 110, ["me", "(the artist)"]),
    ("Nana", nana_front, 288, ["my Nana.", "best buns"]),
    ("Juno", juno_front, 468, ["tea + gossip,", "10am sharp"]),
    ("Wren", wren_front, 652, ["hears", "EVERYTHING"]),
    ("Hollis", hollis_front, 838, ["makes it", "worse"]),
    ("Crump", crump_front, 1012, ["owns everything.", "even the pond."]),
]


def lineup():
    W, H = 1120, 676
    o = [svg_open(W, H, "Pip's notebook page titled 'People in my village (by me)': a lineup of the six characters in ink at their relative heights. Pip in a yellow raincoat with a pointed hood; Nana, short and round like a loaf, with a knotted headscarf and a rolling pin; Juno, shaped like a teapot with a towering beehive and a teacup; Wren, thin with a scarf and a lantern on a hooked pole; Hollis, tall and thin in huge wellies with a flat cap and a pitchfork; Crump, an enormous puffed chest on matchstick legs, with a top hat, monocle and handlebar moustache.")]
    o.append(ruled(W, H, 40, 40, 0.8))
    o.append(f'<line x1="44" y1="0" x2="44" y2="{H}" stroke="#E7A1A1" stroke-width="1.6"></line>')
    o.append(hand(60, 52, "People in my village (by me)", 34, BIRO, "start"))
    base, s = 548, 1.25
    for k in range(1, 7):
        y = base - k * 50 * s
        o.append(f'<line x1="44" y1="{y}" x2="{W}" y2="{y}" stroke="{PENCIL}" stroke-width="1" stroke-dasharray="3 7" opacity="0.6"></line>')
    o.append(ink(f"M50 {base} L{W - 20} {base}", 2, PENCIL))
    for name, fn, x, note in LINEUP:
        o.append(place(fn(1.0 if name == "Pip" else 0.0), x, base, s))
        o.append(hand(x, base + 40, name, 30, INK))
        for i, line in enumerate(note):
            o.append(hand(x, base + 66 + i * 22, line, 19, BIRO))
    o.append("</svg>")
    return "".join(o)


def silhouettes():
    W, H = 1120, 300
    o = [svg_open(W, H, "The same six characters as solid ink silhouettes. Each is recognisable by shape alone: the pointed hood, the loaf with knot ears, the beehive teapot, the question-mark lantern, the pitchfork, the top hat and moustache.", 6)]
    base, s = 268, 0.82
    xs = [90, 258, 438, 620, 800, 986]
    for (name, fn, _, _), x in zip(LINEUP, xs):
        o.append(silhouette(fn(0.0), x, base, s))
    o.append(ink(f"M30 {base + 2} L{W - 30} {base + 2}", 1.6, PENCIL))
    o.append("</svg>")
    return "".join(o)


# ---------------------------------------------------------------- 2. Pip
def pip_before_after():
    W, H = 520, 400
    old = base64.b64encode(open(os.path.join(HERE, "pip_before.png"), "rb").read()).decode()
    o = [svg_open(W, H, "Before and after. Before: the style-test Pip, a stick figure with a floppy hood and a frown. After: the new Pip, a small kid in a yellow raincoat whose hood comes to a soft point like a candle flame, with a gap-toothed grin, freckles, a plaster, black wellies, a satchel and a notebook.", 7)]
    o.append(ruled(W, H, 36, 36, 0.6))
    o.append(f'<image href="data:image/png;base64,{old}" x="14" y="66" width="225" height="242" opacity="0.55"></image>')
    o.append(hand(126, 352, "before", 26, PENCIL))
    o.append(ink("M248 210 l34 0 m-10 -9 l10 9 l-10 9", 2.6, BIRO))
    o.append(place(pip_front(), 392, 318, 1.38))
    o.append(hand(392, 352, "after", 26, BIRO))
    o.append("</svg>")
    return "".join(o)


def pip_turnaround():
    W, H = 1120, 380
    o = [svg_open(W, H, "Pip turnaround and poses: front, side and back (a star doodle in biro on the back of the coat), then sneaking on tiptoe with a finger to the lips, whispering with a hand cupped, caught (jumping, arms up, inside a dashed red-pen circle with a red question mark), and hidden behind a hedge with only the yellow hood point and eyes showing.", 8)]
    o.append(ruled(W, H, 36, 36, 0.6))
    base = 316
    items = [(pip_front(), 80, "front"), (pip_side(), 214, "side"), (pip_back(), 344, "back"),
             (pip_side(pose="sneak"), 500, "sneak"), (pip_side(pose="whisper"), 640, "whisper"),
             (pip_caught(), 806, "caught!"), (pip_peek(), 990, "hiding")]
    o.append(ink(f"M420 30 L420 {H - 30}", 1.4, PENCIL, extra='stroke-dasharray="4 6"'))
    for svg, x, label in items:
        o.append(place(svg, x, base, 1.18))
        o.append(hand(x, base + 46, label, 24, INK))
    o.append(place(ghost(0, 0, 0.55), 706, 146, 1))
    o.append(ink("M686 176 q10 -12 18 -22", 1.6, ROSE, extra='stroke-dasharray="3 5"'))
    o.append("</svg>")
    return "".join(o)


def pip_faces():
    W, H = 1120, 196
    o = [svg_open(W, H, "Four of Pip's faces: the gap-toothed grin, plotting (narrowed eyes, sly smile), a gasp (wide eyes, open mouth), and uh-oh (eyes darting, wobbly mouth, a bead of sweat).", 9)]
    o.append(ruled(W, H, 30, 30, 0.6))
    hood = PIP_HOOD
    for i, (mood, label) in enumerate([("grin", "grin"), ("plot", "plotting"), ("gasp", "gasp"), ("uhoh", "uh-oh")]):
        x = 150 + i * 270
        g = shape(hood, PAPER, 2.6) + crayon([hood], (-52, -210, 52, -86), PIP, 1, seed=20 + i) + ink(hood, 2.6) + pip_face(0, -127, mood, 1 if mood == "plot" else 0)
        o.append(place(g, x, 262, 1.2))
        o.append(hand(x + 76, 122, label, 26, INK, "start"))
    o.append("</svg>")
    return "".join(o)


# ---------------------------------------------------------------- 3. Crump turnaround, belief on the new shapes
def crump_turn():
    W, H = 544, 470
    o = [svg_open(W, H, "Crump turnaround: front, side and back. From behind, the tips of his handlebar moustache still stick out on both sides of his head, so you always know which way he's facing.", 10)]
    o.append(ruled(W, H, 36, 36, 0.6))
    base = 420
    for svg, x, label in [(crump_front(), 96, "front"), (crump_side(), 272, "side"), (crump_back(), 446, "back")]:
        o.append(place(svg, x, base, 1.18))
        o.append(hand(x, base + 34, label, 24, INK))
    o.append("</svg>")
    return "".join(o)


def belief():
    W, H = 544, 470
    o = [svg_open(W, H, "Belief on the new shapes: Juno three times. Heard it: plain ink. Half sure: rose crayon to her waist. Certain: coloured all over, with the rose ghost doodle floating above her beehive.", 11)]
    o.append(ruled(W, H, 36, 36, 0.6))
    base = 420
    for lv, x, label in [(0.0, 92, "heard it"), (0.5, 270, "half sure"), (1.0, 448, "certain")]:
        o.append(place(juno_front(lv, seed=30 + int(lv * 10), talking=lv > 0.9), x, base, 1.0))
        o.append(hand(x, base + 34, label, 24, INK))
    o.append(place(ghost(0, 0, 0.7), 470, 108, 1))
    o.append("</svg>")
    return "".join(o)


# ---------------------------------------------------------------- HTML
def card(name, shape_txt, gossip, behind):
    return (f'<div style="display: flex; flex-direction: column; gap: 8px; min-width: 0">'
            f'<h3 style="margin: 0; font-family: \'Gochi Hand\', cursive; font-weight: 400; font-size: 30px; line-height: 1; color: {BIRO}">{name}</h3>'
            f'<p style="margin: 0; font-size: 15px; line-height: 1.55"><b style="font-weight: 500">Shape:</b> {shape_txt}</p>'
            f'<p style="margin: 0; font-size: 15px; line-height: 1.55"><b style="font-weight: 500">In the gossip:</b> {gossip}</p>'
            f'<p style="margin: 0; font-size: 15px; line-height: 1.55"><b style="font-weight: 500">From behind:</b> {behind}</p></div>')


def block(title, body):
    return (f'<div style="display: flex; flex-direction: column; gap: 8px; min-width: 0"><h3 style="margin: 0; font-size: 18px; font-weight: 500; color: {BIRO}">{title}</h3>'
            f'<p style="margin: 0; font-size: 15px; line-height: 1.55">{body}</p></div>')


def fig(svg, caption):
    return (f'<figure style="margin: 0; display: flex; flex-direction: column; gap: 10px; min-width: 0">{svg}'
            f'<figcaption style="font-size: 14px; line-height: 1.5; color: {MUTED}">{caption}</figcaption></figure>')


def h2(text, sub=""):
    s = f'<p style="margin: 0; font-size: 15px; line-height: 1.5; color: {MUTED}; max-width: 900px">{sub}</p>' if sub else ""
    return (f'<div style="display: flex; flex-direction: column; gap: 6px; padding-top: 8px">'
            f'<h2 style="margin: 0; font-family: \'Gochi Hand\', cursive; font-weight: 400; font-size: 46px; line-height: 1; color: {BIRO}">{text}</h2>{s}</div>')


BODY = f"""<div style="width: 1200px; height: {BOARD_H}px; box-sizing: border-box; padding: 56px 40px; display: flex; flex-direction: column; gap: 30px; background: {PAPER}; color: #2A2740; font-family: Inter, sans-serif">
<div style="display: flex; flex-direction: column; gap: 10px">
<p style="margin: 0; font-size: 14px; letter-spacing: 0.06em; color: {MUTED}">Coloured in · the cast</p>
<h1 style="margin: 0; font-family: 'Gochi Hand', cursive; font-weight: 400; font-size: 80px; line-height: 1; color: {BIRO}">Who Pip draws</h1>
<p style="margin: 0; font-family: Fraunces, serif; font-style: italic; font-size: 25px; line-height: 1.4; max-width: 1060px">Everyone in the village is drawn the way Pip sees them, so each person's shape is Pip's opinion of them. One big shape each, readable across the square, at night and from behind. Ink only; crayon arrives when they start believing things.</p>
</div>
{fig(lineup(), "The lineup, at their real heights in the game. Only Pip is coloured: nobody believes anything yet.")}
{fig(silhouettes(), "Shape test: the same six in solid ink. You can name every one without a face, which is what a sneaking game needs when someone turns the corner.")}
{h2("Pip, redrawn", "The style-test Pip was a stick figure with a flag on its head and a frown. The new Pip keeps the Godot design's raincoat, satchel of evidence, notebook, freckles, plaster and gap-toothed grin, and gets one strong idea: the hood.")}
<div style="display: grid; grid-template-columns: 520px minmax(0, 1fr); gap: 32px; align-items: start">
{fig(pip_before_after(), "Before and after, at the same height.")}
<div style="display: flex; flex-direction: column; gap: 22px; padding-top: 6px">
{block("The hood comes to a point", "Like a sharpened pencil, or a candle flame. It's Pip's whole silhouette, it bobs when Pip runs, and it pokes up over any hedge, so a hidden Pip is still easy for the player to find.")}
{block("Small body, big head, big boots", "Pip is the smallest person in the village, so the grown-ups loom. The coat flares like a bell and the black wellies are chunky, which makes sneaking on tiptoe read from far away.")}
{block("A face that schemes", "Big eyes with a glint, one eyebrow always up, a gap-toothed grin. Four faces cover the game: grin, plotting, gasp and uh-oh. The poses do the rest of the acting.")}
{block("Yellow, always", "The only thing coloured from the start. The red notebook and teal boots from the Godot design are dropped: red belongs to the grown-ups' pen and teal is a lie's crayon.")}
</div>
</div>
{fig(pip_turnaround(), "Turnaround (front, side, back: drawn once each, mirrored for the other side) and the poses the slice needs. On the back of the coat, a star Pip doodled in biro. When Pip whispers, the lie's doodle drifts out.")}
{fig(pip_faces(), "Pip's four faces.")}
{h2("The grown-ups", "Each villager's shape comes from their part in the gossip, and each has one thing you can see from behind, so you always know which way they're facing.")}
<div style="display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 32px">
{fig(crump_turn(), "Crump from three sides. His moustache tips stick out past his head even from behind.")}
{fig(belief(), "Belief on the new shapes: Juno heard it, half believes it, is certain.")}
</div>
<div style="display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 28px 32px">
{card("Pip", "a candle flame (or a pencil tip).", "starts every lie, and is the only thing in colour from the start.", "the hood point, and the satchel.")}
{card("Nana", "a cottage loaf: short, wide and floury.", "Pip's nana. The bakery is home base: Pip starts each day there.", "the headscarf knot, two little ears on top.")}
{card("Juno", "a teapot: one hand on her hip is the handle, the cup she holds out is the spout.", "the fastest mouth in the village: tell Juno and everyone hears by lunch.", "the beehive, with a teaspoon stuck in it.")}
{card("Wren", "a question mark, with the lantern hanging from the hook.", "keeper of the shrine. Believes in signs, so spooky lies take hold fastest.", "the lantern pole curling over her head.")}
{card("Hollis", "a pitchfork: long, thin, with the tines on top.", "twists every story once, always for the worse: 'haunted' becomes 'cursed'.", "the pitchfork and the cap's peak.")}
{card("Crump", "a huge puffed chest on matchstick legs, plus a tall hat.", "the main target. He stays for his rent, his standing and his manor.", "moustache tips on both sides of his head.")}
</div>
<div style="display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 32px; padding-top: 24px; border-top: 2px dashed #C9BFA8">
{block("How they're drawn", "Careful ink at one line weight, round ends, a gentle wobble. Faces are simple: dot eyes, one feature each (Juno's glasses, Crump's monocle, Nana's specs). Flat, no shading on people, so the crayon belief reads clearly.")}
{block("What it costs", "Each pose is drawn three times (front, side, back); the three wobble frames come free from the pen. For the slice: Pip needs 7 poses, each villager about 5 (stand, walk, chat, look round, surprised). That's roughly 100 drawings, all made the same way as these.")}
{block("Next", "Your call on the cast: keep, change or swap anyone. Then the approved drawings go into the style test in Unity, replacing the placeholder cards, and then into the slice.")}
</div>
</div>"""

HEAD = """<link rel="preconnect" href="https://fonts.googleapis.com">
<link href="https://fonts.googleapis.com/css2?family=Gochi+Hand&amp;family=Inter:wght@400;500&amp;family=Fraunces:ital,opsz,wght@1,9..144,400&amp;display=swap" rel="stylesheet">
<style>
body{margin:0}
</style>"""

HTML = f"""<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>The cast: who Pip draws</title>
<script src="./support.js"></script>
</head>
<body>
<x-dc>
<helmet>
{HEAD}
</helmet>
{BODY}
</x-dc>
<script type="text/x-dc" data-dc-script data-props='{{"$preview":{{"width":1200,"height":{BOARD_H}}}}}'>
class Component extends DCLogic {{
renderVals() {{
return {{}};
}}
}}
</script>
</body>
</html>
"""

open(OUT, "w").write(HTML)
open(PREVIEW, "w").write(f"<!doctype html><html><head><meta charset='utf-8'></head><body style='margin:0'>{HEAD}{BODY}</body></html>")
print(len(HTML))
