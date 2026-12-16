# Slice map (metres; x east, z north): the source of truth for MAP-SLICE.md. Run: python3 docs/slice_map.py docs/slice-map.svg /tmp/slice-map.json  (prints which poster spots and hints are watched per block)
import math, sys, json
S = 9.0
OX, OY = 340, 268
def P(x, z): return (OX + S * x, OY - S * z)
INK = "#3A2A22"; FONT = "font-family:-apple-system,'Helvetica Neue',Helvetica,Arial,sans-serif"
out = []
add = out.append
def rect(x0, z0, x1, z1, fill, stroke="none", sw=0.5, rx=3, op=1):
    (a, b), (c, d) = P(x0, z1), P(x1, z0)
    add(f'<rect x="{a:.1f}" y="{b:.1f}" width="{c-a:.1f}" height="{d-b:.1f}" rx="{rx}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" opacity="{op}"/>')
def circ(x, z, r, fill, stroke="none", sw=0.5, op=1):
    cx, cy = P(x, z)
    add(f'<circle cx="{cx:.1f}" cy="{cy:.1f}" r="{r*S:.1f}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" opacity="{op}"/>')
def line(pts, stroke, sw, dash=None, op=1):
    d = " ".join(f"{'M' if i == 0 else 'L'}{P(*p)[0]:.1f} {P(*p)[1]:.1f}" for i, p in enumerate(pts))
    da = f' stroke-dasharray="{dash}"' if dash else ""
    add(f'<path d="{d}" fill="none" stroke="{stroke}" stroke-width="{sw}" stroke-linecap="round" stroke-linejoin="round" opacity="{op}"{da}/>')
def text(x, z, s, size=12, weight=400, anchor="middle", fill=INK):
    tx, ty = P(x, z)
    add(f'<text x="{tx:.1f}" y="{ty:.1f}" text-anchor="{anchor}" dominant-baseline="central" style="{FONT};font-size:{size}px;font-weight:{weight};fill:{fill}">{s}</text>')
def badge(x, z, label, kind):
    cx, cy = P(x, z)
    if kind == "M":
        add(f'<circle cx="{cx:.1f}" cy="{cy:.1f}" r="9.5" fill="#E8803A" stroke="{INK}" stroke-width="0.8"/>'); tf = "#FFFFFF"
    elif kind == "P":
        add(f'<rect x="{cx-9:.1f}" y="{cy-9:.1f}" width="18" height="18" rx="2" fill="#D9453B" stroke="{INK}" stroke-width="0.8"/>'); tf = "#FFFFFF"
    else:
        add(f'<path d="M{cx:.1f} {cy-11:.1f}L{cx+11:.1f} {cy:.1f}L{cx:.1f} {cy+11:.1f}L{cx-11:.1f} {cy:.1f}Z" fill="#F5CF4B" stroke="{INK}" stroke-width="0.8"/>'); tf = INK
    add(f'<text x="{cx:.1f}" y="{cy:.1f}" text-anchor="middle" dominant-baseline="central" style="{FONT};font-size:11px;font-weight:500;fill:{tf}">{label}</text>')
def gap(x, z):
    cx, cy = P(x, z)
    add(f'<path d="M{cx-6:.1f} {cy+5:.1f}L{cx+6:.1f} {cy+5:.1f}L{cx:.1f} {cy-6:.1f}Z" fill="#FFC530" stroke="{INK}" stroke-width="0.8"/>')
def refuge(x, z):
    cx, cy = P(x, z)
    add(f'<circle cx="{cx:.1f}" cy="{cy:.1f}" r="6" fill="#4F8A4A" stroke="#FFFFFF" stroke-width="1.6"/>')

# ---- design data -------------------------------------------------------------
MEET = {"M1": (0, 9.0), "M2": (-15, 0.5), "M3": (1.5, -1.0), "M4": (18, 22)}
POST = {"P1": (-11.2, -2.8), "P2": (-2.0, -6.4), "P3": (12.6, 13.6)}
HINT = {"H1": (-3.0, 19.0), "H2": (26.4, -12.9), "H3": (21.2, 24.6), "H4": (19.4, -6.2), "H5": (-1.6, -4.0), "H6": (-19.6, -1.4)}
REFUGE = [(2.7, 9.0), (-17.6, 0.6), (0.4, -3.6), (21.0, -4.6), (20.8, 19.6), (-22, -11)]
# villagers per block: (x, z, facing degrees; 0 = north, 90 = east)
BLOCKS = {
 "Morning":   {"Pell": (0, 9.9, 180), "Juno": (0, 8.2, 0), "Crump": (24, -3.6, 180), "Hollis": (-20, -13, 0), "Wren": (14.6, 16.4, 220)},
 "Midday":    {"Pell": (0, 9.9, 180), "Juno": (-15, 1.6, 180), "Crump": (-15, -0.6, 0), "Hollis": (1.5, 0.4, 180), "Wren": (1.5, -2.4, 0)},
 "Afternoon": {"Pell": (16.6, 21.0, 45), "Hollis": (19.4, 21.0, 315), "Wren": (18, 23.4, 180), "Juno": (-15, 1.6, 180), "Crump": (0.1, -1.0, 90)},
 "Evening":   {"Pell": (1.5, 0.6, 180), "Juno": (-0.1, -1.0, 90), "Hollis": (3.1, -1.0, 270), "Wren": (1.5, -2.6, 0), "Crump": (19.6, 2.5, 270)},
}
SIGHT, HALF = 7.0, 65.0
def status(px, pz, block):
    near = []; seen = []
    for n, (x, z, f) in BLOCKS[block].items():
        dx, dz = px - x, pz - z; d = math.hypot(dx, dz)
        if d > SIGHT: continue
        near.append(n)
        fx, fz = math.sin(math.radians(f)), math.cos(math.radians(f))
        ang = math.degrees(math.acos(max(-1, min(1, (dx * fx + dz * fz) / max(d, 1e-6)))))
        if ang <= HALF: seen.append(n)
    return near, seen

# ---- drawing -----------------------------------------------------------------
W, H = 680, 610
add(f'<svg width="100%" viewBox="0 0 {W} {H}" role="img" xmlns="http://www.w3.org/2000/svg">')
add('<title>So They Say: slice map, redesigned</title>')
add('<desc>Top-down plan of the redesigned village: the green as a public hub, the tea garden, Crump\'s private manor grounds, the shrine hill, the fields and a ring of kid-only back lanes, with meeting points, hints, poster spots, hiding spots and kid-sized gaps.</desc>')
add(f'<rect x="0" y="0" width="{W}" height="{H}" rx="12" fill="#F7F1E3"/>')
rect(-34, -27, 34, 28.5, "#A9CB8B", rx=8)
line([(-34, -21.5), (-20, -21), (-8, -22), (0, -21.5), (10, -21), (22, -22), (34, -21.3)], "#73B6C6", 2.4 * S, op=0.9)
rect(13, -15, 31, 9, "#D6CDEA", stroke="#4F8A4A", sw=4, rx=4)               # private grounds
rect(21, 11, 30, 19, "#9CC47A", rx=4)                                       # orchard
for i in range(3):
    for j in range(3): circ(22.8 + i * 3, 12.6 + j * 2.6, 0.9, "#70AD5D")
rect(-30, -18, -13, -8, "#C9A46E", rx=3)                                    # fields
for k in range(9):
    x = -29 + k * 1.8; line([(x, -17.3), (x, -8.7)], "#E8B92E", 0.9 * S, op=0.9)
circ(18, 21.5, 5.6, "#BCD5A6", stroke="#8BB86D", sw=1)                        # shrine hill
rect(-26, -6, -12, 8, "#AFD48C", stroke="#4F8A4A", sw=4, rx=4)              # tea garden
circ(-19.5, 1.0, 2.9, "#70AD5D", op=0.6)                                     # chestnut
rect(-10, -8, 10, 8, "#EAD9B5", rx=4)                                       # green
for seg in [[(0, 8), (0, 10)], [(-10, 1.0), (-12, 1.0)], [(10, 2.2), (13, 2.2), (19.5, 2.2)], [(8.5, 7), (12.6, 13.6), (15.8, 18.4)],
            [(0, -8), (0, -27)], [(-9, -7), (-13, -10)]]:
    line(seg, "#E6D3AC", 2.4 * S)
line([(-2.6, -9), (-2.6, -19.8)], "#4F8A4A", 0.8 * S)                       # hedged lane
line([(2.6, -9), (2.6, -19.8)], "#4F8A4A", 0.8 * S)
rect(-2.6, -23.0, 2.6, -20.0, "#C49D74", stroke=INK, sw=0.6, rx=1)           # bridge
rect(-5, 10, 5, 16, "#F6EBD6", stroke=INK, sw=0.8)                          # bakery
rect(-6, 16, 6, 20.6, "#DDE9C6", stroke="#C49D74", sw=1.5, rx=2)             # bakery yard
line([(-5, 18.0), (-1, 18.0)], "#FFFFFF", 2.2)                              # washing line
rect(-19, 10, -11, 15, "#F2CFC1", stroke=INK, sw=0.8)                        # Pip's cottage
rect(-20, 15, -10, 20.6, "#DDE9C6", stroke="#C49D74", sw=1.5, rx=2)          # Pip's garden
rect(6, 10, 10, 15, "#D3E1EC", stroke=INK, sw=0.8)                           # cottage NE
rect(-10, -16, -4, -11, "#F6E2A9", stroke=INK, sw=0.8)                       # cottage SW
rect(4, -16, 10, -11, "#DAE5C9", stroke=INK, sw=0.8)                         # cottage SE
rect(20, -2, 28, 7, "#D0C9BD", stroke=INK, sw=0.8)                           # manor
circ(21, 7.0, 1.6, "#9E6B83", stroke=INK, sw=0.8)                            # tower
rect(20, -5, 28, -2, "#EADCBD", stroke=INK, sw=0.5, rx=1)                    # terrace
rect(14, -0.2, 19, 7.5, "#B9D79A", rx=2)                                     # open lawn
for (x, z) in [(14.8, -12), (17.2, -12), (14.8, -9.4), (17.2, -9.4), (14.8, -6.8), (17.2, -6.8), (15.4, -3.4)]:
    rect(x - 0.9, z - 0.9, x + 0.9, z + 0.9, "#4F8A4A", rx=2)                 # topiary
rect(21, -14.5, 30, -7, "#B7CF8E", rx=2)                                     # kitchen garden
circ(26.4, -10.6, 1.6, "#73B6C6", stroke=INK, sw=0.5)                          # pond
rect(-16.6, 2.2, -13.4, 3.6, "#C49D74", stroke=INK, sw=0.8, rx=1)            # tea stall
circ(-15, 0.5, 0.8, "#F7F1E3", stroke=INK, sw=0.6)                           # tea table
rect(-15.6, -11, -13.6, -9, "#966A4E", stroke=INK, sw=0.6, rx=1)             # shed
circ(1.5, -1.0, 0.9, "#B3AB9F", stroke=INK, sw=0.8)                          # well
circ(18, 22, 0.8, "#E2AE3C", stroke=INK, sw=0.8)                             # shrine bell
lanes = [[(-31, 23.5), (12, 23.5), (17, 27.4), (26, 24.5), (26, 19.6)],
         [(-31, 23.5), (-31, -19.3)], [(-31, -19.3), (32, -19.3)], [(32, -19.3), (32, -12)],
         [(0, 20.6), (0, 23.5)], [(-15, 20.6), (-15, 23.5)], [(-26, 0), (-31, 0)], [(-30, -13), (-31, -13)],
         [(13, -9), (11.2, -10), (11.2, -19.3)], [(25, 11), (25, 9)], [(32, -12), (31, -12)]]
for l in lanes: line(l, "#FFC530", 3.2, dash="7 4")
for g in [(0, 21.2), (-15, 21.2), (-26, 0), (0, -19.3), (31.4, -12), (13, -9), (25, 9.6), (-30.5, -13)]: gap(*g)
for r in REFUGE: refuge(*r)
MB = {"M1": (-1.4, 9.4), "M2": (-12.8, 0.2), "M3": (0.0, 1.0), "M4": (15.6, 22.6)}
for k, (x, z) in MB.items(): badge(x, z, k, "M")
for k, (x, z) in HINT.items(): badge(x, z, k, "H")
for k, (x, z) in POST.items(): badge(x, z, k, "P")
text(0, 13.6, "Nana's bakery", 13, 500); text(0, 12.1, "Pip's home, start", 11)
text(-15, 12.5, "Cottage", 11)
text(-19.5, 5.8, "Tea garden", 13, 500)
text(-5.4, 4.0, "Village green", 13, 500); text(-5.4, 2.5, "the hub, public", 11)
text(24, 3.2, "Manor", 13, 500); text(24, 1.7, "Crump's", 11)
text(16.5, 5.6, "Front", 11); text(16.5, 4.3, "lawn", 11)
text(16.5, -14.3, "Topiary", 11)
text(25.5, -7.9, "Kitchen garden", 11)
text(25.5, 17.5, "Orchard", 11)
text(10.6, 26.6, "Shrine hill", 13, 500)
text(-21.5, -15.8, "Hollis's fields", 13, 500)
text(5.8, -24.8, "Road out", 11, 400, "start")
text(-24, 25.6, "North lane", 11, 400, "start")
text(-33.2, 11, "West", 11, 400, "start"); text(-33.2, 9.6, "lane", 11, 400, "start")
text(-24, -24.3, "Stream bank", 11, 400, "start")
add('<g id="people"></g>')
ly = 548
def leg(x, y, kind, label):
    if kind == "M": add(f'<circle cx="{x}" cy="{y}" r="8" fill="#E8803A" stroke="{INK}" stroke-width="0.8"/>')
    if kind == "H": add(f'<path d="M{x} {y-9}L{x+9} {y}L{x} {y+9}L{x-9} {y}Z" fill="#F5CF4B" stroke="{INK}" stroke-width="0.8"/>')
    if kind == "P": add(f'<rect x="{x-7.5}" y="{y-7.5}" width="15" height="15" rx="2" fill="#D9453B" stroke="{INK}" stroke-width="0.8"/>')
    if kind == "R": add(f'<circle cx="{x}" cy="{y}" r="6" fill="#4F8A4A" stroke="#FFFFFF" stroke-width="1.6"/>')
    if kind == "G": add(f'<path d="M{x-6} {y+5}L{x+6} {y+5}L{x} {y-6}Z" fill="#FFC530" stroke="{INK}" stroke-width="0.8"/>')
    if kind == "L": add(f'<path d="M{x-12} {y}L{x+12} {y}" stroke="#FFC530" stroke-width="3.2" stroke-dasharray="7 4" fill="none"/>')
    if kind == "V": add(f'<rect x="{x-10}" y="{y-7}" width="20" height="14" rx="2" fill="#D6CDEA" stroke="#4F8A4A" stroke-width="2"/>')
    add(f'<text x="{x+18}" y="{y}" dominant-baseline="central" style="{FONT};font-size:12px;fill:{INK}">{label}</text>')
leg(48, ly, "M", "Meeting point"); leg(48, ly + 26, "H", "Hint")
leg(220, ly, "P", "Poster spot"); leg(220, ly + 26, "R", "Hiding spot (cover)")
leg(410, ly, "G", "Kid-sized gap"); leg(410, ly + 26, "L", "Back lane (Pip only)")
leg(560, ly, "V", "Private")
add(f'<text x="550" y="{ly+26}" dominant-baseline="central" style="{FONT};font-size:12px;fill:{INK}">68 × 56 m</text>')
add('</svg>')
svg = "\n".join(out)
open(sys.argv[1], "w").write(svg)

# ---- watch table ---------------------------------------------------------------
for name, (px, pz) in {**POST, "H2": HINT["H2"], "H1": HINT["H1"], "H3": HINT["H3"]}.items():
    row = []
    for b in BLOCKS:
        near, seen = status(px, pz, b)
        row.append(f"{b}: near={near} seen={seen}")
    print(name, " | ".join(row))
for r in REFUGE:
    print("refuge", r, [ (b, status(*r, b)[1]) for b in BLOCKS if status(*r, b)[1]])
json.dump({"S": S, "OX": OX, "OY": OY, "blocks": BLOCKS, "posts": POST}, open(sys.argv[2], "w"))
