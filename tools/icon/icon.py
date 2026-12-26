"""
Draws the game's icon (RSB-T145): a Scrapper on guard, its visor lit between two raised fists, in the game's reds.

    python tools/icon/icon.py

tools/icon/<style>/<size>.png   every style at every size; 48 and under are drawn simpler, so they still read
tools/icon/ScrapJockey.ico      the tile, 16 to 256 in one file
Assets/Icon/<size>.png          the tile again, which the build puts in the exe
"""
import os
import numpy as np
from PIL import Image, ImageDraw
SIZES = (1024, 512, 256, 128, 96, 64, 48, 32, 16)
STYLES = ("tile", "square", "circle", "cutout", "white", "black")
K, U = 8, 256                           # drawn on a 256 grid at eight times the size, then brought down
BLACK, NIGHT, DARK, LOW, MID, BRIGHT, HOT = (0, 0, 0), (0x1C, 0, 0), (0x55, 0, 0), (0x80, 0, 0), (0xAA, 0, 0), (0xFF, 0, 0), (0xFF, 0x50, 0x40)

def boxer(simple):
    """The Scrapper on nothing."""
    im = Image.new("RGBA", (U * K, U * K), (0, 0, 0, 0)); d = ImageDraw.Draw(im); wide = 1.9 if simple else 1.0
    def poly(pts, fill, edge=3.0):
        p = [(x * K, y * K) for x, y in pts]
        d.polygon(p, fill=fill + (255,))
        if edge: d.line(p + p[:2], fill=BLACK + (255,), width=round(edge * wide * K), joint="curve")
    def both(pts, left, right, edge=3.0):
        # The same plate on each side of the middle; the light comes from the left.
        poly(pts, left, edge); poly([(U - x, y) for x, y in pts], right, edge)
    if simple:
        both([(128, 16), (100, 22), (68, 44), (56, 88), (128, 88)], BRIGHT, MID)
        both([(56, 88), (56, 130), (84, 172), (128, 184), (128, 88)], MID, LOW)
        poly([(56, 84), (200, 84), (194, 124), (128, 132), (62, 124)], BLACK, 3)
        both([(68, 93), (120, 95), (117, 118), (74, 114)], HOT, HOT, 0)
        both([(12, 158), (30, 136), (104, 136), (118, 158), (118, 214), (100, 236), (30, 236), (12, 214)], BRIGHT, MID)
        both([(50, 194), (114, 182), (126, 198), (118, 216), (56, 220)], MID, LOW)
        return im
    both([(22, 246), (30, 176), (78, 150), (128, 166), (128, 246)], DARK, DARK)                 # shoulders, behind everything
    both([(128, 18), (112, 24), (108, 70), (128, 72)], BRIGHT, MID)                             # the head: crest, crown, cheeks, jaw
    both([(110, 32), (78, 48), (64, 88), (128, 88), (128, 70), (109, 68)], MID, LOW)
    both([(64, 88), (62, 128), (82, 162), (108, 152), (104, 118), (128, 118), (128, 88)], LOW, DARK)
    both([(104, 118), (108, 152), (128, 176), (128, 118)], MID, LOW)
    poly([(70, 90), (186, 90), (182, 114), (138, 118), (128, 124), (118, 118), (74, 114)], BLACK, 3)     # the visor
    both([(77, 96), (120, 98), (118, 111), (80, 108)], HOT, HOT, 0)
    for y in (134, 144, 154): poly([(118, y), (138, y), (136, y + 4), (120, y + 4)], BLACK, 0)
    for flip, face, side, top in ((False, MID, DARK, BRIGHT), (True, LOW, DARK, MID)):
        f = (lambda pts: [(U - x, y) for x, y in pts]) if flip else (lambda pts: pts)
        poly(f([(34, 246), (40, 204), (104, 204), (106, 246)]), side, 4)                        # wrist
        poly(f([(18, 150), (34, 132), (100, 132), (114, 148), (114, 206), (98, 220), (34, 220), (18, 204)]), side, 5)
        for i in range(4):                                                                       # knuckles, then the fingers under them
            x = 21 + i * 23.2
            poly(f([(x, 150), (x + 5, 138), (x + 18, 138), (x + 22.5, 150), (x + 22.5, 170), (x, 170)]), top, 3)
            poly(f([(x, 170), (x + 22.5, 170), (x + 21, 194), (x + 2, 194)]), face, 3)
        poly(f([(52, 192), (112, 180), (122, 192), (116, 208), (60, 212)]), top, 4)             # thumb across the front
    return im

def styled(man, style, simple):
    if style == "cutout": return man
    if style in ("white", "black"):
        # One colour: every plate solid, and the black between them open.
        a = np.asarray(man).astype(np.int32); solid = (a[..., 0] > 40) & (a[..., 3] > 128); v = 255 if style == "white" else 0
        out = np.zeros(a.shape, np.uint8); out[..., :3] = v; out[..., 3] = solid * 255
        return Image.fromarray(out, "RGBA")
    edge = (9 if simple else 5) * K; box = (4 * K, 4 * K, (U - 4) * K, (U - 4) * K); whole = (0, 0, U * K, U * K)
    shape = {"tile": lambda d, **k: d.rounded_rectangle(box, 40 * K, **k), "square": lambda d, **k: d.rectangle(whole, **k), "circle": lambda d, **k: d.ellipse(box, **k)}[style]
    im = Image.new("RGBA", man.size, (0, 0, 0, 0)); shape(ImageDraw.Draw(im), fill=NIGHT + (255,))
    if style == "circle":                # smaller, so the fists stay inside the ring
        n = round(U * K * 0.8); small = man.resize((n, n), Image.LANCZOS); man = Image.new("RGBA", im.size, (0, 0, 0, 0)); man.paste(small, ((U * K - n) // 2, round(U * K * 0.09)))
    im.alpha_composite(man)
    mask = Image.new("L", im.size, 0); shape(ImageDraw.Draw(mask), fill=255); im.putalpha(mask)
    if style != "square": shape(ImageDraw.Draw(im), outline=MID + (255,), width=edge)
    return im

here = os.path.dirname(os.path.abspath(__file__)); assets = os.path.join(here, "..", "..", "Assets", "Icon"); os.makedirs(assets, exist_ok=True)
men = {simple: boxer(simple) for simple in (False, True)}
tiles = {}
for style in STYLES:
    os.makedirs(os.path.join(here, style), exist_ok=True)
    big = {simple: styled(men[simple], style, simple) for simple in men}
    for n in SIZES:
        icon = big[n <= 48].resize((n, n), Image.LANCZOS)
        icon.save(os.path.join(here, style, f"{n}.png"), optimize=True)
        if style == "tile":
            tiles[n] = icon; icon.save(os.path.join(assets, f"{n}.png"), optimize=True)
ico = [n for n in SIZES if n <= 256]
tiles[256].save(os.path.join(here, "ScrapJockey.ico"), sizes=[(n, n) for n in ico], append_images=[tiles[n] for n in ico[1:]])
