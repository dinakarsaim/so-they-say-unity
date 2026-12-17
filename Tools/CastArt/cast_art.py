"""The cast of So They Say, drawn the "Coloured in" way: careful ink, one big shape each,
crayon only for what they believe (Pip is always yellow).

Every drawing is in local units: feet at (0, 0), up is negative y, about 1 unit = 1 cm.
Use place(svg, cx, base, s) to put one on a page.
"""
import random

PAPER = "#F7F1E3"
INK = "#2A2B45"
BIRO = "#2F4BA0"
PENCIL = "#8E8A99"
PIP = "#FFC93C"
ROSE = "#E8457C"
LAGOON = "#1FB5A8"
REDPEN = "#D6283B"
HAIR = "#4A3428"
WHITE = "#FFFFFF"

_id = [0]

# Set by make_cards.py: when True, crayon() paints its whole region in flat MASK_COLOUR,
# so the exporter can turn the drawing into the card's crayon mask.
MASK = False
MASK_COLOUR = "#FF00FF"


def nid(p="k"):
    _id[0] += 1
    return f"{p}{_id[0]}"


def defs(seed=4):
    return f"""<defs>
<filter id="wob" x="-5%" y="-5%" width="110%" height="110%"><feTurbulence type="fractalNoise" baseFrequency="0.022" numOctaves="2" seed="{seed}" result="t"></feTurbulence><feDisplacementMap in="SourceGraphic" in2="t" scale="3.2" xChannelSelector="R" yChannelSelector="G"></feDisplacementMap></filter>
<filter id="cray" x="-6%" y="-6%" width="112%" height="112%"><feTurbulence type="fractalNoise" baseFrequency="0.9" numOctaves="2" seed="9" result="n"></feTurbulence><feColorMatrix in="n" type="matrix" values="0 0 0 0 0  0 0 0 0 0  0 0 0 0 0  0 0 0 -1.7 1.75" result="a"></feColorMatrix><feComposite in="SourceGraphic" in2="a" operator="in" result="c"></feComposite><feTurbulence type="fractalNoise" baseFrequency="0.03" numOctaves="2" seed="2" result="t"></feTurbulence><feDisplacementMap in="c" in2="t" scale="7" xChannelSelector="R" yChannelSelector="G"></feDisplacementMap></filter>
<filter id="shadow" x="-10%" y="-10%" width="120%" height="120%" color-interpolation-filters="sRGB"><feColorMatrix type="matrix" values="0 0 0 0 0.165  0 0 0 0 0.169  0 0 0 0 0.27  0 0 0 1 0"></feColorMatrix></filter>
</defs>"""


# ------------------------------------------------------------------ pen and crayon
def ink(d, sw=2.6, col=INK, fill="none", extra=""):
    return (f'<path d="{d}" fill="{fill}" stroke="{col}" stroke-width="{sw}" stroke-linecap="round" '
            f'stroke-linejoin="round" filter="url(#wob)" {extra}></path>')


def shape(d, fill=PAPER, sw=2.6, col=INK):
    """A closed shape: paper (or a fill) with an ink outline."""
    return f'<path d="{d}" fill="{fill}"></path>' + ink(d, sw, col)


def dot(x, y, r=2.6, col=INK):
    return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{col}"></circle>'


def circ(cx, cy, r):
    return f"M{cx - r} {cy} a{r} {r} 0 1 0 {2 * r} 0 a{r} {r} 0 1 0 {-2 * r} 0 Z"


def ell(cx, cy, rx, ry):
    return f"M{cx - rx} {cy} a{rx} {ry} 0 1 0 {2 * rx} 0 a{rx} {ry} 0 1 0 {-2 * rx} 0 Z"


def rrect(x, y, w, h, r=3):
    return (f"M{x + r} {y} h{w - 2 * r} q{r} 0 {r} {r} v{h - 2 * r} q0 {r} {-r} {r} h{-(w - 2 * r)} "
            f"q{-r} 0 {-r} {-r} v{-(h - 2 * r)} q0 {-r} {r} {-r} Z")


def crayon(paths, bbox, col, level=1.0, width=5.0, step=4.6, seed=1):
    """Colour the union of `paths` in crayon from the feet up to `level` of the box's height."""
    if MASK:
        cid = nid("m")
        clip = "".join(f'<path d="{p}"></path>' for p in paths)
        x0, y0, x1, y1 = bbox
        return (f'<clipPath id="{cid}">{clip}</clipPath><g clip-path="url(#{cid})"><rect x="{x0 - 6}" y="{y0 - 6}" '
                f'width="{x1 - x0 + 12}" height="{y1 - y0 + 12}" fill="{MASK_COLOUR}"></rect></g>')
    if level <= 0:
        return ""
    rnd = random.Random(seed)
    cid = nid("c")
    x0, y0, x1, y1 = bbox
    top = y1 - (y1 - y0) * level
    pts, y, left = [], y1 + 3, True
    while y > top - 3:
        x = (x0 - 4 if left else x1 + 4) + rnd.uniform(-3, 3)
        pts.append(f"{x:.1f} {y + rnd.uniform(-1.2, 1.2):.1f}")
        y -= step
        left = not left
    clip = "".join(f'<path d="{p}"></path>' for p in paths)
    return (f'<clipPath id="{cid}">{clip}</clipPath>'
            f'<g clip-path="url(#{cid})"><rect x="{x0 - 6}" y="{top:.1f}" width="{x1 - x0 + 12}" height="{y1 - top + 6:.1f}" fill="{col}" opacity="0.32"></rect></g>'
            f'<g filter="url(#cray)"><g clip-path="url(#{cid})"><path d="M{" L".join(pts)}" fill="none" stroke="{col}" '
            f'stroke-width="{width}" stroke-linejoin="round" stroke-linecap="round"></path></g></g>')


def hatch(paths, bbox, gap=4.5, sw=1.0, op=0.8):
    cid = nid("h")
    x0, y0, x1, y1 = bbox
    lines, x = [], x0 - (y1 - y0)
    while x < x1:
        lines.append(f"M{x:.1f} {y1} L{x + (y1 - y0):.1f} {y0}")
        x += gap
    clip = "".join(f'<path d="{p}"></path>' for p in paths)
    return (f'<clipPath id="{cid}">{clip}</clipPath><g clip-path="url(#{cid})" filter="url(#wob)">'
            f'<path d="{" ".join(lines)}" fill="none" stroke="{PENCIL}" stroke-width="{sw}" opacity="{op}"></path></g>')


def place(svg, cx, base, s=1.0, flip=False, extra=""):
    sx = -s if flip else s
    return f'<g transform="translate({cx} {base}) scale({sx} {s})" {extra}>{svg}</g>'


def silhouette(svg, cx, base, s=1.0):
    return place(svg, cx, base, s, extra='filter="url(#shadow)"')


def ground(x0, x1, y=0, col=PENCIL):
    return ink(f"M{x0} {y} Q{(x0 + x1) / 2} {y + 2} {x1} {y}", 1.6, col)


# ------------------------------------------------------------------ Pip
# A small kid in a big yellow raincoat whose hood comes to a soft point, like a pencil
# tip or a candle flame. Black wellies, a satchel of "evidence", a spiral notebook,
# freckles, a plaster, a gap-toothed grin. The hood point pokes up over any cover.

PIP_COAT = "M-24 -94 Q-31 -60 -45 -27 Q-22 -20 0 -22 Q22 -20 45 -27 Q31 -60 24 -94 Q0 -88 -24 -94 Z"
PIP_HOOD = ("M-36 -98 C-50 -128 -42 -166 -10 -180 C-2 -184 6 -194 9 -208 C15 -194 15 -184 17 -177 "
            "C44 -164 51 -126 36 -98 Q0 -86 -36 -98 Z")
PIP_SLEEVE_L = "M-24 -91 Q-41 -76 -42 -55 L-30 -53 Q-30 -70 -19 -82 Z"
PIP_SLEEVE_R = "M24 -91 Q41 -76 42 -55 L30 -53 Q30 -70 19 -82 Z"


def pip_boots_front():
    l = "M-27 0 Q-30 -6 -22 -8 L-21 -25 L-6 -25 L-5 -4 Q-5 0 -10 0 Z"
    r = "M27 0 Q30 -6 22 -8 L21 -25 L6 -25 L5 -4 Q5 0 10 0 Z"
    return shape(l, INK) + shape(r, INK) + ink("M-19 -16 h9 M19 -16 h-9", 1.4, "#6A6C8A")


def pip_face(cx=0, cy=-127, mood="grin", look=0):
    """Pip's face inside the hood. mood: grin, plot, gasp, uhoh, draw."""
    o = [shape(ell(cx, cy, 28, 27), PAPER, 2.4)]
    # messy fringe poking out of the hood
    fr = (f"M{cx - 27} {cy - 13} Q{cx - 25} {cy - 31} {cx} {cy - 31} Q{cx + 25} {cy - 31} {cx + 27} {cy - 13} "
          f"L{cx + 22} {cy - 19} L{cx + 17} {cy - 13} L{cx + 11} {cy - 21} L{cx + 5} {cy - 14} L{cx} {cy - 22} "
          f"L{cx - 5} {cy - 14} L{cx - 11} {cy - 21} L{cx - 17} {cy - 13} L{cx - 22} {cy - 19} Z")
    o.append(f'<path d="{fr}" fill="{HAIR}"></path>' + ink(fr, 1.8))
    ex = look * 2.5
    if mood == "gasp":
        for x in (-10, 10):
            o.append(f'<circle cx="{cx + x}" cy="{cy - 1}" r="5.5" fill="{WHITE}" stroke="{INK}" stroke-width="1.8"></circle>' + dot(cx + x, cy - 1, 2.4))
        o.append(ink(f"M{cx - 15} {cy - 11} q5 -4 10 -2 M{cx + 5} {cy - 13} q5 -2 10 2", 2))
        o.append(f'<ellipse cx="{cx}" cy="{cy + 13}" rx="4.5" ry="5.5" fill="{INK}"></ellipse>')
    elif mood == "plot":
        o.append(ink(f"M{cx - 15} {cy - 1} q5 -3 10 0 M{cx + 5} {cy - 1} q5 -3 10 0", 2.4))
        o.append(dot(cx - 9 + ex, cy - 1.5, 2) + dot(cx + 11 + ex, cy - 1.5, 2))
        o.append(ink(f"M{cx - 15} {cy - 11} l10 4 M{cx + 15} {cy - 11} l-10 4", 2.2))
        o.append(ink(f"M{cx - 6} {cy + 12} Q{cx + 4} {cy + 15} {cx + 11} {cy + 7}", 2.2))
    elif mood == "uhoh":
        o.append(dot(cx - 11 + 3, cy - 1, 3) + dot(cx + 9 + 3, cy - 1, 3))
        o.append(ink(f"M{cx - 15} {cy - 9} q5 -4 10 -3 M{cx + 4} {cy - 12} q5 0 10 4", 2))
        o.append(ink(f"M{cx - 8} {cy + 13} q3 -3 6 0 q3 3 6 0 q3 -3 5 0", 2))
        o.append(f'<path d="M{cx + 29} {cy - 16} q-4 8 0 11 q4 -3 0 -11 Z" fill="{WHITE}" stroke="{BIRO}" stroke-width="1.5"></path>')
    else:
        for x in (-10, 10):
            o.append(dot(cx + x + ex, cy - 1, 3.6) + f'<circle cx="{cx + x + ex + 1.1}" cy="{cy - 2.3}" r="1.1" fill="{WHITE}"></circle>')
        if mood == "draw":
            o.append(ink(f"M{cx - 15} {cy - 9} q5 -3 10 -1 M{cx + 5} {cy - 10} q5 -2 10 1", 2))
            o.append(ink(f"M{cx - 6} {cy + 11} q6 4 12 0", 2.2))
            o.append(f'<path d="M{cx + 3} {cy + 12} q2 6 6 2 Z" fill="{ROSE}" opacity="0.8"></path>')
        else:
            o.append(ink(f"M{cx - 16} {cy - 9} q5 -6 11 -3 M{cx + 5} {cy - 8} q5 -2 11 0", 2.2))
            m = f"M{cx - 12} {cy + 7} Q{cx} {cy + 11} {cx + 12} {cy + 6} Q{cx + 9} {cy + 19} {cx} {cy + 19} Q{cx - 10} {cy + 19} {cx - 12} {cy + 7} Z"
            o.append(f'<path d="{m}" fill="{INK}"></path>')
            o.append(f'<path d="M{cx - 7} {cy + 8.4} h5 v4 h-5 Z M{cx + 1.6} {cy + 8.2} h5 v4 h-5 Z" fill="{WHITE}"></path>')
            o.append(f'<path d="M{cx - 5} {cy + 17} Q{cx} {cy + 13} {cx + 5} {cy + 17} Q{cx} {cy + 19} {cx - 5} {cy + 17} Z" fill="{ROSE}" opacity="0.85"></path>')
    for x, y in ((14, 8), (18, 11), (12, 12), (20, 6), (-3, 5), (3, 5)):
        o.append(dot(cx + x, cy + y, 1.05, "#9A6B4E"))
    # the plaster, on the left cheek
    o.append(f'<g transform="translate({cx - 17} {cy + 9}) rotate(-28)"><rect x="-7" y="-2.8" width="14" height="5.6" rx="2.4" '
             f'fill="#F3E2C6" stroke="{INK}" stroke-width="1.3"></rect>{dot(-1.5, -0.8, 0.6)}{dot(1.5, 0.8, 0.6)}{dot(1.5, -0.8, 0.6)}{dot(-1.5, 0.8, 0.6)}</g>')
    return "".join(o)


def pip_front(level=1.0, mood="grin", look=0, seed=1):
    o = [pip_boots_front()]
    o.append(shape(PIP_COAT, PAPER, 2.6))
    o.append(shape(PIP_SLEEVE_L, PAPER, 2.4) + shape(PIP_SLEEVE_R, PAPER, 2.4))
    o.append(shape(PIP_HOOD, PAPER, 2.6))
    o.append(crayon([PIP_COAT, PIP_SLEEVE_L, PIP_SLEEVE_R, PIP_HOOD], (-52, -210, 52, -18), PIP, level, seed=seed))
    o.append(ink(PIP_COAT, 2.6) + ink(PIP_SLEEVE_L, 2.4) + ink(PIP_SLEEVE_R, 2.4) + ink(PIP_HOOD, 2.6))
    # toggles and the satchel strap
    o.append(ink("M-3 -78 h6 M-3 -62 h6 M-3 -46 h6", 2.4))
    o.append(ink("M20 -92 L-30 -45", 2))
    sat = rrect(-46, -52, 24, 19, 4)
    o.append(shape(sat, PAPER, 2.2) + ink("M-46 -44 Q-34 -38 -22 -44", 1.8) + dot(-34, -42, 1.6))
    # hands: left rests on the satchel, right holds the spiral notebook
    o.append(shape(circ(-36, -50, 6.5), PAPER, 2.2))
    o.append(f'<g transform="translate(42 -46) rotate(-10)">{shape(rrect(-9, -12, 18, 23, 2), PAPER, 2.2)}'
             f'{ink("M-6 -13 v-3 M-2 -13 v-3 M2 -13 v-3 M6 -13 v-3", 1.5)}{ink("M-5 -4 h10 M-5 1 h8 M-5 6 h9", 1, BIRO)}</g>')
    o.append(shape(circ(37, -50, 6.5), PAPER, 2.2))
    # hood drawstrings
    o.append(ink("M-9 -99 q-2 8 -1 14 M9 -99 q2 8 1 14", 1.6) + dot(-10, -84, 2.2) + dot(10, -84, 2.2))
    o.append(pip_face(0, -127, mood, look))
    return "".join(o)


PIP_HOOD_SIDE = ("M-30 -98 C-46 -126 -42 -160 -16 -175 C-26 -186 -38 -194 -50 -197 C-30 -202 -12 -194 -2 -181 "
                 "C28 -178 44 -150 36 -112 Q22 -94 -30 -98 Z")
PIP_COAT_SIDE = "M-20 -94 Q-31 -60 -43 -27 Q0 -20 38 -27 Q27 -60 20 -94 Q0 -90 -20 -94 Z"


def pip_side_face(cx=10, cy=-127, mood="grin"):
    o = [shape(f"M{cx - 18} {cy - 22} Q{cx + 10} {cy - 30} {cx + 23} {cy - 12} Q{cx + 30} {cy - 5} {cx + 27} {cy + 2} "
               f"Q{cx + 33} {cy + 3} {cx + 31} {cy + 8} Q{cx + 26} {cy + 22} {cx + 4} {cy + 24} Q{cx - 16} {cy + 22} {cx - 18} {cy - 22} Z", PAPER, 2.4)]
    fr = (f"M{cx - 16} {cy - 14} Q{cx + 4} {cy - 32} {cx + 24} {cy - 13} L{cx + 19} {cy - 13} L{cx + 15} {cy - 6} "
          f"L{cx + 11} {cy - 15} L{cx + 6} {cy - 7} L{cx + 2} {cy - 16} L{cx - 3} {cy - 8} Z")
    o.append(f'<path d="{fr}" fill="{HAIR}"></path>' + ink(fr, 1.8))
    if mood == "gasp":
        o.append(f'<circle cx="{cx + 14}" cy="{cy - 2}" r="5" fill="{WHITE}" stroke="{INK}" stroke-width="1.8"></circle>' + dot(cx + 16, cy - 2, 2.2))
        o.append(f'<ellipse cx="{cx + 22}" cy="{cy + 14}" rx="3.5" ry="4.5" fill="{INK}"></ellipse>')
    elif mood == "plot":
        o.append(ink(f"M{cx + 9} {cy - 2} q5 -3 10 0", 2.4) + dot(cx + 16, cy - 2.5, 2))
        o.append(ink(f"M{cx + 8} {cy - 12} l11 4", 2.2))
        o.append(ink(f"M{cx + 12} {cy + 13} Q{cx + 20} {cy + 15} {cx + 25} {cy + 9}", 2.2))
    else:
        o.append(dot(cx + 15, cy - 2, 3.4) + f'<circle cx="{cx + 16}" cy="{cy - 3.2}" r="1" fill="{WHITE}"></circle>')
        o.append(ink(f"M{cx + 9} {cy - 11} q6 -4 11 -1", 2))
        m = f"M{cx + 12} {cy + 10} Q{cx + 20} {cy + 18} {cx + 26} {cy + 9} Q{cx + 19} {cy + 13} {cx + 12} {cy + 10} Z"
        o.append(f'<path d="{m}" fill="{INK}"></path><rect x="{cx + 17}" y="{cy + 10.6}" width="3.6" height="3" fill="{WHITE}"></rect>')
    for x, y in ((5, 7), (9, 10), (3, 11)):
        o.append(dot(cx + x, cy + y, 1.05, "#9A6B4E"))
    return "".join(o)


def pip_side(level=1.0, mood="grin", seed=2, pose="stand"):
    """Facing right. pose: stand, sneak (crouched tiptoe, finger to lips), whisper (leaning in, hand cupped)."""
    o = []
    if pose == "sneak":
        o.append(shape("M-20 0 Q-22 -4 -14 -6 L-12 -22 L-1 -22 L1 -6 Q6 -6 7 0 Z", INK))
        o.append(shape("M8 -3 Q6 -7 13 -9 L14 -24 L25 -24 L26 -9 Q32 -9 33 -3 Z", INK))
        body = "translate(4 12) rotate(14 0 -30) scale(1.04 0.86)"
    else:
        o.append(shape("M-18 0 L-17 -25 L-3 -25 L-2 -7 Q8 -7 10 0 Z", INK))
        o.append(shape("M-2 0 L-1 -25 L13 -25 L14 -7 Q24 -7 26 0 Z", INK))
        body = "rotate(8 0 -30)" if pose == "whisper" else ""
    sat = rrect(-40, -62, 19, 21, 4)
    arm = ("M-2 -90 Q22 -100 36 -112 L31 -120 Q16 -108 -6 -100 Z" if pose == "whisper" else
           "M-2 -90 Q16 -98 30 -116 L22 -122 Q10 -106 -8 -98 Z" if pose == "sneak" else
           "M-2 -91 Q11 -73 13 -55 L3 -53 Q1 -70 -10 -84 Z")
    hand = (38, -118) if pose == "whisper" else (26, -124) if pose == "sneak" else (8, -49)
    g = [shape(PIP_COAT_SIDE, PAPER, 2.6), shape(sat, PAPER, 2.2), ink("M-6 -93 L-30 -60", 2)]
    g.append(shape(PIP_HOOD_SIDE, PAPER, 2.6))
    g.append(crayon([PIP_COAT_SIDE, PIP_HOOD_SIDE], (-52, -202, 46, -18), PIP, level, seed=seed))
    g.append(ink(PIP_COAT_SIDE, 2.6) + ink(PIP_HOOD_SIDE, 2.6) + ink(sat, 2.2) + ink("M-40 -54 Q-30 -49 -21 -54", 1.8))
    g.append(ink("M4 -78 h5 M3 -62 h5", 2.2))
    g.append(pip_side_face(10, -127, "plot" if pose == "sneak" else mood))
    if pose == "sneak":
        g.append(ink("M26 -112 l3 -12", 2.6))
    g.append(shape(arm, PAPER, 2.4) + crayon([arm], (-10, -124, 40, -50), PIP, level, seed=seed + 5) + ink(arm, 2.4))
    g.append(shape(circ(hand[0], hand[1], 6.5), PAPER, 2.2))
    o.append(f'<g transform="{body}">{"".join(g)}</g>')
    return "".join(o)


def pip_back(level=1.0, seed=3):
    hood = ("M36 -98 C50 -128 42 -166 10 -180 C2 -184 -6 -194 -9 -208 C-15 -194 -15 -184 -17 -177 "
            "C-44 -164 -51 -126 -36 -98 Q0 -86 36 -98 Z")
    o = [shape("M27 0 Q30 -5 23 -6 L21 -25 L6 -25 L5 -4 Q5 0 10 0 Z", INK),
         shape("M-27 0 Q-30 -5 -23 -6 L-21 -25 L-6 -25 L-5 -4 Q-5 0 -10 0 Z", INK)]
    o.append(shape(PIP_COAT, PAPER, 2.6) + shape(PIP_SLEEVE_L, PAPER, 2.4) + shape(PIP_SLEEVE_R, PAPER, 2.4))
    o.append(shape(hood, PAPER, 2.6))
    o.append(crayon([PIP_COAT, PIP_SLEEVE_L, PIP_SLEEVE_R, hood], (-52, -210, 52, -18), PIP, level, seed=seed))
    o.append(ink(PIP_COAT, 2.6) + ink(PIP_SLEEVE_L, 2.4) + ink(PIP_SLEEVE_R, 2.4) + ink(hood, 2.6))
    o.append(ink("M-9 -205 Q0 -150 0 -96", 1.8))
    o.append(ink("M-20 -92 L30 -45", 2))
    sat = rrect(22, -52, 24, 19, 4)
    o.append(shape(sat, PAPER, 2.2))
    # a biro doodle Pip drew on the back of the coat
    o.append(ink("M0 -74 l3.5 7 l7.5 1 l-5.5 5 l1.5 7.5 l-7 -3.5 l-7 3.5 l1.5 -7.5 l-5.5 -5 l7.5 -1 Z", 1.6, BIRO))
    o.append(shape(circ(-37, -50, 6.5), PAPER, 2.2) + shape(circ(37, -50, 6.5), PAPER, 2.2))
    return "".join(o)


def pip_caught(seed=4):
    """Spotted: jumps out of the boots, hood point straight up, red-pen circle round Pip."""
    hood = ("M-36 -98 C-50 -128 -44 -168 -12 -182 C-6 -190 -3 -204 0 -218 C3 -204 6 -190 12 -182 "
            "C44 -168 50 -128 36 -98 Q0 -86 -36 -98 Z")
    sl = "M-24 -91 Q-42 -106 -46 -126 L-35 -130 Q-31 -112 -18 -100 Z"
    sr = "M24 -91 Q42 -106 46 -126 L35 -130 Q31 -112 18 -100 Z"
    g = [pip_boots_front(), shape(PIP_COAT, PAPER, 2.6), shape(sl, PAPER, 2.4), shape(sr, PAPER, 2.4), shape(hood, PAPER, 2.6)]
    g.append(crayon([PIP_COAT, sl, sr, hood], (-52, -220, 52, -18), PIP, 1, seed=seed))
    g.append(ink(PIP_COAT, 2.6) + ink(sl, 2.4) + ink(sr, 2.4) + ink(hood, 2.6))
    g.append(ink("M-3 -78 h6 M-3 -62 h6 M-3 -46 h6", 2.4))
    g.append(shape(circ(-41, -132, 6.5), PAPER, 2.2) + shape(circ(41, -132, 6.5), PAPER, 2.2))
    g.append(pip_face(0, -127, "gasp"))
    o = [f'<g transform="translate(0 -16)">{"".join(g)}</g>']
    o.append(ink("M-20 -6 l-6 6 M0 -4 v8 M20 -6 l6 6", 1.6, PENCIL))
    o.append(ink("M-70 -110 C-74 -190 66 -214 72 -130 C78 -48 -66 -34 -70 -110 Z", 2.6, REDPEN, extra='stroke-dasharray="9 7"'))
    o.append(f'<text x="58" y="-196" font-family="Gochi Hand, cursive" font-size="46" fill="{REDPEN}">?</text>')
    o.append(ink("M-58 -186 l-6 -14 M-48 -194 l-2 -14", 2.6))
    return "".join(o)


def pip_peek(seed=5):
    """Hidden behind a hedge: all you see is the yellow hood point and two eyes."""
    hedge = ("M-86 0 C-98 -30 -84 -62 -58 -60 C-56 -86 -20 -92 -8 -72 C4 -94 44 -92 48 -66 "
             "C74 -72 96 -46 86 -20 C94 -10 92 0 86 0 Z")
    hood = "M-30 -70 C-34 -100 -22 -116 -6 -122 C0 -128 4 -138 6 -146 C10 -136 10 -128 12 -122 C30 -114 36 -96 32 -70 Z"
    o = [shape(hood, PAPER, 2.6), crayon([hood], (-36, -148, 36, -66), PIP, 1, seed=seed), ink(hood, 2.6)]
    o.append(shape("M-21 -70 Q-21 -102 0 -104 Q21 -102 21 -70 Z", PAPER, 2.2))
    fr = "M-20 -90 Q-17 -106 0 -106 Q17 -106 20 -90 L15 -96 L10 -89 L5 -97 L0 -89 L-5 -97 L-10 -89 L-15 -96 Z"
    o.append(f'<path d="{fr}" fill="{HAIR}"></path>' + ink(fr, 1.6))
    o.append(dot(-1, -82, 3.2) + dot(13, -82, 3.2) + ink("M-6 -91 q4 -3 9 -1 M9 -92 q4 -2 9 1", 1.8))
    o.append(shape(hedge, PAPER, 2.8) + hatch([hedge], (-100, -95, 100, 0), 5, 1.2, 0.75) + ink(hedge, 2.8))
    o.append(ink("M-50 -30 q8 -8 16 0 M10 -40 q8 -8 16 0 M40 -18 q8 -8 16 0", 1.6))
    return "".join(o)


# ------------------------------------------------------------------ Crump: pompous, all chest
CRUMP_BODY = "M-30 -66 C-62 -80 -76 -142 -56 -178 C-42 -200 42 -200 56 -178 C76 -142 62 -80 30 -66 Q0 -58 -30 -66 Z"
CRUMP_TACHE = ("M0 -201 C-10 -208 -30 -207 -41 -197 C-49 -190 -53 -199 -48 -207 C-56 -198 -46 -186 -30 -192 "
               "C-19 -196 -8 -195 0 -195 C8 -195 19 -196 30 -192 C46 -186 56 -198 48 -207 C53 -199 49 -190 41 -197 "
               "C30 -207 10 -208 0 -201 Z")


def crump_hat(x=0):
    hat = f"M{x - 17} -238 L{x - 19} -312 Q{x} -316 {x + 19} -312 L{x + 17} -238 Z"
    return (shape(hat, PAPER, 2.6) + hatch([hat], (x - 22, -318, x + 22, -236), 4, 1, 0.85) + ink(hat, 2.6)
            + f'<path d="M{x - 17} -252 L{x + 17} -252 L{x + 17} -242 L{x - 17} -242 Z" fill="{INK}"></path>'
            + ink(f"M{x - 33} -237 Q{x} -244 {x + 33} -237", 4))


def crump_front(level=0.0, seed=6):
    o = [shape("M-24 -78 Q-36 -62 -36 -46 Q-28 -54 -18 -64 Z", PAPER, 2.2) + shape("M24 -78 Q36 -62 36 -46 Q28 -54 18 -64 Z", PAPER, 2.2)]
    o.append(ink("M-13 -3 L-12 -68 M13 -3 L12 -68", 4.2))
    o.append(shape(ell(-16, -3, 13, 5), INK) + shape(ell(16, -3, 13, 5), INK))
    o.append(f'<path d="M-15 -18 h7 v-8 h-7 Z M8 -18 h7 v-8 h-7 Z" fill="{WHITE}" stroke="{INK}" stroke-width="1.4"></path>')
    o.append(shape(CRUMP_BODY, PAPER, 2.8))
    head = ell(0, -213, 28, 25)
    o.append(crayon([CRUMP_BODY, head], (-78, -240, 78, -60), ROSE, level, seed=seed))
    o.append(ink(CRUMP_BODY, 2.8))
    o.append(ink("M-27 -186 L0 -104 L27 -186", 2.4))
    for y in (-156, -138, -122):
        o.append(f'<circle cx="0" cy="{y}" r="3" fill="{PAPER}" stroke="{INK}" stroke-width="1.6"></circle>')
    o.append(ink("M-7 -140 l-5 -3 M7 -140 l5 -3 M-7 -136 l-5 3 M7 -136 l5 3", 1.2))
    o.append(ink("M4 -146 Q20 -130 34 -146", 1.4) + dot(34, -146, 2.2))
    arm_l = "M-56 -172 Q-76 -142 -72 -114 L-60 -112 Q-62 -136 -46 -160 Z"
    arm_r = "M56 -172 Q74 -150 54 -134 L46 -142 Q58 -154 46 -164 Z"
    o.append(ink("M-66 -108 L-72 0", 3.6) + ink("M-66 -110 q-2 -14 12 -14", 3.6))
    o.append(shape(arm_l, PAPER, 2.4) + shape(arm_r, PAPER, 2.4))
    o.append(shape(circ(-66, -106, 8), WHITE, 2.2) + shape(circ(46, -138, 8), WHITE, 2.2))
    o.append(shape(head, PAPER, 2.6))
    o.append(crayon([head], (-78, -240, 78, -60), ROSE, level, seed=seed + 1) if level > 0.9 else "")
    o.append(ink(head, 2.6))
    o.append(crump_hat())
    o.append(f'<path d="{CRUMP_TACHE}" fill="{INK}"></path>')
    o.append(shape(circ(0, -208, 7), PAPER, 2.2))
    o.append(dot(-11, -219, 2.6) + ink("M-21 -229 l13 -3", 3))
    o.append(f'<circle cx="12" cy="-219" r="8" fill="{WHITE}" fill-opacity="0.5" stroke="{INK}" stroke-width="2"></circle>' + dot(12, -219, 2.4))
    o.append(ink("M3 -233 q9 -7 18 -2", 3) + ink("M20 -219 Q30 -190 20 -172", 1.2))
    o.append(ink("M-6 -186 q6 -3 12 0", 2))
    return "".join(o)


def crump_side(level=0.0, seed=7):
    body = "M-28 -66 C-42 -92 -46 -150 -30 -186 C-12 -202 34 -198 46 -170 C66 -130 54 -84 24 -66 Q0 -60 -28 -66 Z"
    o = [shape("M-24 -84 Q-46 -56 -46 -32 Q-30 -48 -14 -62 Z", PAPER, 2.4)]
    o.append(ink("M-4 -3 L-3 -68 M10 -3 L10 -68", 4.2))
    o.append(shape(ell(4, -3, 13, 5), INK) + shape(ell(18, -3, 13, 5), INK))
    o.append(shape(body, PAPER, 2.8) + crayon([body], (-50, -240, 70, -60), ROSE, level, seed=seed) + ink(body, 2.8))
    o.append(ink("M30 -170 Q46 -140 44 -100", 1.6))
    o.append(f'<path d="{CRUMP_TACHE}" fill="{INK}" transform="translate(14 0) scale(0.55 1) translate(-6 0)"></path>')
    o.append(shape(ell(6, -213, 27, 25), PAPER, 2.6))
    o.append(crump_hat(6))
    o.append(f'<path d="M20 -200 C32 -209 48 -207 56 -197 C60 -190 56 -186 52 -192 C46 -198 33 -196 22 -194 Z" fill="{INK}"></path>')
    o.append(shape(circ(33, -209, 7), PAPER, 2.2))
    o.append(f'<circle cx="20" cy="-220" r="8" fill="{WHITE}" fill-opacity="0.5" stroke="{INK}" stroke-width="2"></circle>' + dot(22, -220, 2.4))
    o.append(ink("M12 -233 q9 -6 18 -1", 3) + ink("M27 -217 Q34 -190 26 -172", 1.2))
    arm = "M8 -172 Q30 -148 26 -116 L15 -116 Q16 -142 -2 -162 Z"
    o.append(ink("M22 -112 L32 0", 3.6) + ink("M22 -114 q2 -14 14 -12", 3.6))
    o.append(shape(arm, PAPER, 2.4) + shape(circ(21, -110, 8), WHITE, 2.2))
    return "".join(o)


def crump_back(level=0.0, seed=8):
    o = []
    o.append(ink("M-13 -3 L-12 -68 M13 -3 L12 -68", 4.2))
    o.append(shape(ell(-16, -3, 13, 5), INK) + shape(ell(16, -3, 13, 5), INK))
    o.append(ink("M66 -108 L72 0", 3.6))
    o.append(shape(CRUMP_BODY, PAPER, 2.8) + crayon([CRUMP_BODY], (-78, -240, 78, -60), ROSE, level, seed=seed) + ink(CRUMP_BODY, 2.8))
    o.append(ink("M0 -64 L0 -104", 2.2) + ink("M-24 -78 Q-36 -62 -36 -46 M24 -78 Q36 -62 36 -46", 2))
    o.append(ink("M-20 -186 Q0 -178 20 -186", 2.2))
    arm_l = "M56 -172 Q76 -142 72 -114 L60 -112 Q62 -136 46 -160 Z"
    arm_r = "M-56 -172 Q-74 -150 -54 -134 L-46 -142 Q-58 -154 -46 -164 Z"
    o.append(shape(arm_l, PAPER, 2.4) + shape(arm_r, PAPER, 2.4))
    o.append(shape(circ(66, -106, 8), WHITE, 2.2))
    o.append(f'<path d="{CRUMP_TACHE}" fill="{INK}"></path>')
    o.append(shape(ell(0, -213, 28, 25), PAPER, 2.6))
    o.append(ink("M-12 -196 q12 5 24 0", 1.4))
    o.append(crump_hat())
    return "".join(o)


# ------------------------------------------------------------------ Juno: the teapot (hand on hip = handle, cup held out = spout)
JUNO_BODY = "M-44 0 C-62 -30 -60 -82 -38 -106 Q0 -120 38 -106 C60 -82 62 -30 44 0 Z"
JUNO_HEAD = circ(0, -140, 29)


def juno_front(level=0.0, seed=9, talking=True):
    o = [shape(ell(-15, 1, 10, 4), INK) + shape(ell(15, 1, 10, 4), INK)]
    handle = "M-38 -104 C-78 -102 -82 -56 -46 -52 L-45 -63 C-66 -66 -66 -92 -37 -92 Z"
    spout = "M38 -102 Q62 -96 74 -80 L66 -72 Q56 -84 37 -90 Z"
    o.append(shape(handle, PAPER, 2.4) + shape(spout, PAPER, 2.4))
    o.append(shape(JUNO_BODY, PAPER, 2.8))
    o.append(crayon([JUNO_BODY, handle, spout, JUNO_HEAD], (-82, -172, 78, 2), ROSE, level, seed=seed))
    o.append(ink(JUNO_BODY, 2.8) + ink(handle, 2.4) + ink(spout, 2.4))
    apron = "M-26 -100 L-31 -10 Q0 -4 31 -10 L26 -100 Q0 -96 -26 -100 Z"
    o.append(ink(apron, 2.2) + ink("M-11 -52 h22 v15 h-22 Z", 1.8))
    o.append(ink("M6 -52 L11 -66", 2) + f'<ellipse cx="12" cy="-69" rx="3" ry="4.5" fill="{PAPER}" stroke="{INK}" stroke-width="1.8" transform="rotate(20 12 -69)"></ellipse>')
    o.append(shape(circ(73, -74, 6.5), PAPER, 2.2))
    cup = "M70 -90 L72 -80 Q80 -74 88 -80 L90 -90 Z"
    o.append(shape(cup, WHITE, 2.2) + ink("M90 -88 q6 0 4 6 l-4 0", 1.8) + ink("M76 -96 q-3 -5 0 -9 M83 -97 q3 -6 0 -10", 1.4, PENCIL))
    bee = "M-25 -158 C-34 -198 -18 -232 0 -234 C18 -232 34 -198 25 -158 Q0 -166 -25 -158 Z"
    o.append(shape(bee, HAIR, 2.6))
    o.append(ink("M-14 -170 Q-18 -200 -2 -222 M8 -168 Q14 -198 4 -224", 1.4, "#8A6A55"))
    o.append(ink("M10 -214 L24 -246", 2.4) + f'<ellipse cx="26" cy="-250" rx="4.5" ry="6.5" fill="{WHITE}" stroke="{INK}" stroke-width="2" transform="rotate(28 26 -250)"></ellipse>')
    o.append(shape(JUNO_HEAD, PAPER, 2.6))
    if level > 0.88:
        o.append(crayon([JUNO_HEAD], (-30, -170, 30, -110), ROSE, 1, seed=seed + 2) + ink(JUNO_HEAD, 2.6))
    fringe = "M-28 -146 Q-26 -170 0 -170 Q26 -170 28 -146 Q18 -158 6 -150 Q-6 -160 -18 -150 Q-24 -152 -28 -146 Z"
    o.append(shape(fringe, HAIR, 2))
    for x in (-12, 12):
        o.append(f'<circle cx="{x}" cy="-139" r="10" fill="{WHITE}" fill-opacity="0.55" stroke="{INK}" stroke-width="2.2"></circle>' + dot(x + 1, -139, 2.6))
    o.append(ink("M-2 -140 h4", 2))
    if talking:
        o.append(f'<ellipse cx="0" cy="-121" rx="6" ry="4.5" fill="{INK}"></ellipse>')
        o.append(ink("M-40 -128 l-9 -2 M-40 -120 l-10 2 M-38 -136 l-8 -6", 1.6, BIRO))
    else:
        o.append(ink("M-6 -122 q6 4 12 0", 2))
    o.append(dot(-20, -126, 1.6, ROSE) + dot(20, -126, 1.6, ROSE))
    return "".join(o)


def juno_side(level=0.0, seed=13):
    """Facing right: the cup held out in front, the hip hand a loop behind, the beehive leaning back."""
    body = "M-36 0 C-54 -30 -52 -84 -30 -106 Q0 -116 30 -104 C52 -80 54 -30 40 0 Z"
    head = circ(4, -140, 29)
    handle = "M-26 -100 C-60 -98 -62 -58 -34 -54 L-33 -64 C-50 -68 -50 -88 -24 -88 Z"
    spout = "M14 -100 Q44 -96 64 -84 L58 -74 Q42 -84 12 -88 Z"
    o = [shape(ell(-4, 1, 10, 4), INK) + shape(ell(18, 1, 11, 4), INK)]
    o.append(shape(handle, PAPER, 2.4))
    o.append(shape(body, PAPER, 2.8))
    o.append(crayon([body, handle, spout, head], (-64, -172, 96, 2), ROSE, level, seed=seed))
    o.append(ink(body, 2.8) + ink(handle, 2.4))
    o.append(ink("M14 -100 L22 -10 Q32 -8 40 -10", 2.2) + ink("M-20 -98 q-8 10 -4 18 M-20 -98 q4 12 -2 18", 1.6))
    bee = "M-30 -160 C-44 -196 -30 -232 -10 -236 C8 -236 22 -204 20 -160 Q-6 -168 -30 -160 Z"
    o.append(shape(bee, HAIR, 2.6) + ink("M-18 -172 Q-26 -204 -12 -226", 1.4, "#8A6A55"))
    o.append(ink("M-2 -216 L10 -248", 2.4) + f'<ellipse cx="12" cy="-252" rx="4.5" ry="6.5" fill="{WHITE}" stroke="{INK}" stroke-width="2" transform="rotate(22 12 -252)"></ellipse>')
    o.append(shape(head, PAPER, 2.6))
    if level > 0.88:
        o.append(crayon([head], (-26, -170, 34, -110), ROSE, 1, seed=seed + 2) + ink(head, 2.6))
    hair = "M-25 -126 Q-30 -166 4 -170 Q30 -168 32 -150 Q16 -156 6 -148 Q-4 -150 -8 -138 Q-14 -128 -25 -126 Z"
    o.append(shape(hair, HAIR, 2))
    o.append(f'<circle cx="20" cy="-139" r="10" fill="{WHITE}" fill-opacity="0.55" stroke="{INK}" stroke-width="2.2"></circle>' + dot(23, -139, 2.6))
    o.append(ink("M30 -139 l4 -1 M10 -139 l-8 -3", 2))
    o.append(ink("M33 -132 l5 6 l-5 2", 2) + f'<ellipse cx="27" cy="-120" rx="4" ry="3.5" fill="{INK}"></ellipse>')
    o.append(dot(12, -126, 1.6, ROSE))
    o.append(shape(spout, PAPER, 2.4) + (crayon([spout], (-64, -172, 96, 2), ROSE, level, seed=seed + 4)) + ink(spout, 2.4))
    o.append(shape(circ(63, -78, 6.5), PAPER, 2.2))
    o.append(shape("M60 -94 L62 -84 Q70 -78 78 -84 L80 -94 Z", WHITE, 2.2) + ink("M80 -92 q6 0 4 6 l-4 0", 1.8) + ink("M66 -100 q-3 -5 0 -9 M73 -101 q3 -6 0 -10", 1.4, PENCIL))
    return "".join(o)


def juno_back(level=0.0, seed=14):
    """From behind: all beehive, apron strings tied in a bow, the cup peeking out on the left."""
    handle = "M38 -104 C78 -102 82 -56 46 -52 L45 -63 C66 -66 66 -92 37 -92 Z"
    spout = "M-38 -102 Q-62 -96 -74 -80 L-66 -72 Q-56 -84 -37 -90 Z"
    o = [shape(ell(-15, 1, 10, 4), INK) + shape(ell(15, 1, 10, 4), INK)]
    o.append(shape(handle, PAPER, 2.4) + shape(spout, PAPER, 2.4))
    o.append(shape(JUNO_BODY, PAPER, 2.8))
    o.append(crayon([JUNO_BODY, handle, spout, JUNO_HEAD], (-82, -172, 82, 2), ROSE, level, seed=seed))
    o.append(ink(JUNO_BODY, 2.8) + ink(handle, 2.4) + ink(spout, 2.4))
    o.append(ink("M-40 -96 Q0 -88 40 -96", 2))
    o.append(ink("M0 -92 q-14 -10 -16 2 q4 8 16 -2 q14 -10 16 2 q-4 8 -16 -2 M-2 -91 l-8 22 M2 -91 l9 22", 2))
    o.append(shape(circ(-73, -74, 6.5), PAPER, 2.2))
    o.append(shape("M-70 -90 L-72 -80 Q-80 -74 -88 -80 L-90 -90 Z", WHITE, 2.2))
    bee = "M-25 -158 C-34 -198 -18 -232 0 -234 C18 -232 34 -198 25 -158 Q0 -166 -25 -158 Z"
    o.append(shape(bee, HAIR, 2.6) + ink("M-10 -168 Q-16 -200 -2 -224 M10 -168 Q16 -200 4 -224", 1.4, "#8A6A55"))
    o.append(ink("M-10 -214 L-24 -246", 2.4) + f'<ellipse cx="-26" cy="-250" rx="4.5" ry="6.5" fill="{WHITE}" stroke="{INK}" stroke-width="2" transform="rotate(-28 -26 -250)"></ellipse>')
    o.append(shape(JUNO_HEAD, HAIR, 2.6))
    o.append(ink("M-16 -160 Q-20 -140 -12 -116 M14 -160 Q18 -140 10 -116", 1.4, "#8A6A55"))
    return "".join(o)


# ------------------------------------------------------------------ Nana: the cottage loaf, flour on everything
NANA_BODY = "M-58 0 C-64 -40 -50 -94 0 -98 C50 -94 64 -40 58 0 Z"


def nana_front(level=0.0, seed=10):
    o = [shape(ell(-16, 1, 11, 4), INK) + shape(ell(16, 1, 11, 4), INK)]
    o.append(shape(NANA_BODY, PAPER, 2.8) + crayon([NANA_BODY], (-64, -140, 64, 2), ROSE, level, seed=seed) + ink(NANA_BODY, 2.8))
    apron = "M-35 -80 L-39 -6 Q0 1 39 -6 L35 -80 Q0 -86 -35 -80 Z"
    o.append(ink(apron, 2.2))
    rnd = random.Random(3)
    o.append("".join(dot(rnd.uniform(-30, 30), rnd.uniform(-70, -12), rnd.uniform(0.7, 1.4), PENCIL) for _ in range(26)))
    o.append(ink("M-62 -40 h10 M52 -40 h10", 3.2))
    o.append(shape(rrect(-52, -45, 104, 10, 5), PAPER, 2.4))
    o.append(shape(circ(-40, -40, 7), PAPER, 2.2) + shape(circ(40, -40, 7), PAPER, 2.2))
    o.append(shape(circ(0, -118, 27), PAPER, 2.6))
    scarf = "M-29 -116 Q-33 -150 0 -152 Q33 -150 29 -116 Q14 -130 0 -128 Q-14 -130 -29 -116 Z"
    o.append(shape(scarf, PAPER, 2.4) + "".join(dot(x, y, 1.5) for x, y in ((-16, -136), (0, -143), (16, -136), (-8, -132), (8, -132), (-21, -126), (21, -126))))
    o.append(shape("M-4 -150 L-16 -172 L-1 -158 Z", PAPER, 2.2) + shape("M4 -150 L17 -174 L4 -158 Z", PAPER, 2.2))
    o.append(ink("M-15 -116 q5 -5 10 0 M5 -116 q5 -5 10 0", 2.2))
    o.append(f'<circle cx="-7" cy="-104" r="4.5" fill="none" stroke="{INK}" stroke-width="1.5"></circle><circle cx="7" cy="-104" r="4.5" fill="none" stroke="{INK}" stroke-width="1.5"></circle>' + ink("M-2.5 -104 h5", 1.4))
    o.append(ink("M-7 -96 q7 6 14 0", 2.2) + dot(-18, -106, 2, ROSE) + dot(18, -106, 2, ROSE))
    return "".join(o)


# ------------------------------------------------------------------ Hollis: all boots, all worry, and a pitchfork
def hollis_front(level=0.0, seed=11):
    o = []
    o.append(ink("M36 -4 L36 -262", 3) + ink("M23 -262 L23 -286 M36 -262 L36 -290 M49 -262 L49 -286 M23 -262 L49 -262", 2.6))
    legs = "M-21 -60 L-19 -126 L19 -126 L21 -60 L5 -60 L2 -104 L-2 -104 L-5 -60 Z"
    torso = "M-19 -124 L-21 -200 Q0 -208 21 -200 L19 -124 Z"
    o.append(shape(legs, PAPER, 2.6) + shape(torso, PAPER, 2.6))
    o.append(crayon([legs, torso], (-24, -214, 24, -58), ROSE, level, seed=seed))
    o.append(ink(legs, 2.6) + ink(torso, 2.6))
    o.append(ink("M-13 -176 h26 v42 h-26 Z M-13 -176 L-18 -200 M13 -176 L18 -200", 2) + dot(-9, -170, 1.8) + dot(9, -170, 1.8))
    o.append(shape("M-31 0 Q-34 -8 -25 -10 L-25 -64 L-5 -64 L-5 0 Z", INK) + shape("M31 0 Q34 -8 25 -10 L25 -64 L5 -64 L5 0 Z", INK))
    o.append(ink("M-25 -54 h20 M25 -54 h-20", 1.4, "#6A6C8A"))
    o.append(shape("M-19 -196 Q-34 -160 -30 -110 L-21 -110 Q-24 -152 -12 -184 Z", PAPER, 2.4) + shape(circ(-26, -104, 6.5), PAPER, 2.2))
    o.append(shape("M19 -196 Q36 -178 36 -152 L27 -152 Q28 -172 12 -184 Z", PAPER, 2.4) + shape(circ(33, -150, 7), PAPER, 2.2))
    o.append(shape("M-5 -216 L-5 -200 L5 -200 L5 -216 Z", PAPER, 2.2))
    o.append(shape(ell(0, -240, 18, 27), PAPER, 2.6))
    cap = "M-20 -252 Q-20 -274 2 -274 Q22 -272 21 -256 L36 -253 Q22 -246 -20 -252 Z"
    o.append(shape(cap, PAPER, 2.4) + hatch([cap], (-22, -276, 38, -246), 3.5, 0.9, 0.8) + ink(cap, 2.4))
    o.append(ink("M-14 -244 L-4 -251 M4 -251 L14 -244", 2.6))
    o.append(dot(-8, -238, 2.4) + dot(8, -238, 2.4))
    o.append(ink("M0 -236 L-3 -226 L2 -225", 1.8))
    o.append(ink("M-7 -218 q3 -3 5 0 q3 3 5 0 q2 -3 4 0", 1.8))
    o.append("".join(dot(x, y, 0.8) for x, y in ((-10, -222), (-12, -226), (10, -222), (12, -226), (-6, -216), (6, -216))))
    return "".join(o)


# ------------------------------------------------------------------ Wren: a question mark with a lantern
def wren_front(level=0.0, seed=12):
    o = []
    o.append(ink("M30 -92 C34 -150 44 -196 66 -200 C84 -202 90 -186 82 -172", 3))
    o.append(ink("M82 -172 L82 -160", 1.6))
    lamp = "M74 -160 L90 -160 L88 -134 Q82 -128 76 -134 Z"
    o.append(shape(lamp, WHITE, 2.2) + ink("M72 -160 h20 M74 -134 h16", 2.2) + ink("M82 -154 q-3 6 0 10 q3 -4 0 -10", 1.6, PENCIL))
    o.append(ink("M96 -150 l6 -2 M96 -140 l7 1 M68 -150 l-6 -2", 1.4, PENCIL))
    cloak = "M-24 0 L-28 -108 Q-24 -140 0 -146 Q24 -140 28 -108 L24 0 Z"
    o.append(shape(cloak, PAPER, 2.6) + crayon([cloak], (-30, -150, 30, 2), ROSE, level, seed=seed) + ink(cloak, 2.6))
    o.append(ink("M-8 -110 L-10 -4 M8 -110 L10 -4", 1.2, PENCIL))
    o.append(shape("M24 -118 Q34 -104 32 -92 L24 -90 Q24 -102 16 -110 Z", PAPER, 2.2) + shape(circ(29, -88, 6), PAPER, 2.2))
    o.append(shape("M-24 -118 Q-34 -100 -26 -84 L-18 -88 Q-24 -100 -16 -110 Z", PAPER, 2.2) + shape(circ(-21, -84, 6), PAPER, 2.2))
    for x in (-15, 15):
        o.append(shape(f"M{x - 5} -160 Q{x - 7} -130 {x} -106 Q{x + 7} -130 {x + 5} -160 Z", HAIR, 1.8))
    o.append(shape(circ(0, -166, 21), PAPER, 2.6))
    o.append(shape("M-21 -166 Q-22 -190 0 -190 Q22 -190 21 -166 L21 -172 L-21 -172 Z", HAIR, 2))
    scarf = "M-24 -146 Q0 -136 24 -146 L24 -136 Q0 -126 -24 -136 Z"
    tail = "M10 -136 L14 -66 L2 -66 L0 -134 Z"
    o.append(shape(tail, PAPER, 2.2) + ink("M3 -120 h10 M4 -104 h10 M4 -88 h10", 1.6) + ink("M2 -66 l-1 6 M6 -66 v6 M10 -66 v6 M14 -66 l1 6", 1.4))
    o.append(shape(scarf, PAPER, 2.4) + ink("M-14 -144 v8 M-4 -142 v8 M6 -142 v8 M16 -144 v8", 1.6))
    o.append(shape(circ(-6, -126, 4), WHITE, 1.6))
    for x in (-8, 8):
        o.append(f'<circle cx="{x}" cy="-166" r="5.2" fill="{WHITE}" stroke="{INK}" stroke-width="1.8"></circle>' + dot(x, -165, 2.4))
    o.append(ink("M-3 -153 q3 2 6 0", 1.8))
    return "".join(o)


CAST = [
    ("Pip", pip_front, 1.0),
    ("Nana", nana_front, 0.0),
    ("Juno", juno_front, 0.0),
    ("Wren", wren_front, 0.0),
    ("Hollis", hollis_front, 0.0),
    ("Crump", crump_front, 0.0),
]
