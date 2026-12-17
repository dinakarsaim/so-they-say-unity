"""Exports the cast as card textures for Unity: for each character, front / side / back
drawings with three pen-wobble frames each, plus a crayon mask per view.

Usage: python3 -I make_cards.py <out_dir>
Needs Google Chrome (headless) and Pillow.

Files: <name>_<i>.png, <name>_side_<i>.png, <name>_back_<i>.png (i = 0..2),
       <name>_mask.png, <name>_side_mask.png, <name>_back_mask.png.
Every view of a character shares one canvas, with the feet at the same spot, so the card can
swap views without a jump. CARDS below gives each canvas in drawing units; StyleTestBuilder
uses UNIT_M to size the cards (keep the two in step).
"""
import os
import subprocess
import sys
import tempfile

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import cast_art as ca  # noqa: E402

CHROME = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
PX = 2.4          # texture pixels per drawing unit
UNIT_M = 0.0064   # metres per drawing unit in the game (Pip's hood tip is about 1.33 m)
SEEDS = [3, 11, 19]

# name: (views, (x0, y0, x1, y1) canvas in drawing units, feet at (0, 0))
CARDS = {
    "pip": ({"": ca.pip_front, "side": ca.pip_side, "back": ca.pip_back}, (-62, -216, 62, 6)),
    "juno": ({"": ca.juno_front, "side": ca.juno_side, "back": ca.juno_back}, (-100, -262, 100, 6)),
    "crump": ({"": ca.crump_front, "side": ca.crump_side, "back": ca.crump_back}, (-82, -324, 82, 6)),
}


def render(path, box, body, seed):
    x0, y0, x1, y1 = box
    w, h = round((x1 - x0) * PX), round((y1 - y0) * PX)
    page = os.path.join(TMP, os.path.basename(path) + ".html")
    svg = (f'<svg width="{w}" height="{h}" viewBox="{x0} {y0} {x1 - x0} {y1 - y0}" xmlns="http://www.w3.org/2000/svg" '
           f'style="display:block">{ca.defs(seed)}{body}</svg>')
    open(page, "w").write(f"<!doctype html><html><body style='margin:0;background:transparent'>{svg}</body></html>")
    subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--default-background-color=00000000",
                    f"--window-size={w},{h}", f"--screenshot={path}", "file://" + page],
                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, check=True)
    return w, h


def to_mask(path):
    """Keep only the flat mask colour: white where crayon may go, black elsewhere."""
    im = Image.open(path).convert("RGBA")
    px = im.load()
    out = Image.new("RGBA", im.size, (0, 0, 0, 255))
    po = out.load()
    for y in range(im.size[1]):
        for x in range(im.size[0]):
            r, g, b, a = px[x, y]
            if a > 128 and r > 200 and g < 90 and b > 200:
                po[x, y] = (255, 255, 255, 255)
    out.save(path)


if __name__ == "__main__":
    OUT = sys.argv[1]
    os.makedirs(OUT, exist_ok=True)
    TMP = tempfile.mkdtemp(prefix="cast_cards_")
    for name, (views, box) in CARDS.items():
        for view, fn in views.items():
            stem = f"{name}_{view}_" if view else f"{name}_"
            ca.MASK = False
            for i, seed in enumerate(SEEDS):
                # Pip is always fully yellow; everyone else is plain ink (the game colours them in).
                w, h = render(os.path.join(OUT, f"{stem}{i}.png"), box, fn(1.0 if name == "pip" else 0.0), seed)
            ca.MASK = True
            mask = os.path.join(OUT, f"{stem}mask.png")
            render(mask, box, fn(1.0), SEEDS[0])
            to_mask(mask)
            ca.MASK = False
        x0, y0, x1, y1 = box
        print(f"{name}: {w}x{h} px, card {(y1 - y0) * UNIT_M:.3f} m tall, aspect {(x1 - x0) / (y1 - y0):.4f}, "
              f"feet {y1 * UNIT_M:.3f} m above the bottom edge")
