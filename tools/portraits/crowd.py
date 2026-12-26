"""
Cuts the spectators out of the Midjourney pictures one by one, for the benches and the pit at the Well (RSB-T92, RSB-T153): two rows
of 16 each of sitting, cheering, standing, wincing and jeering, from the top. The first ones are kept from crowd-first.png, the sheet the game had before.

    python tools/portraits/crowd.py OUT
"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
src = sys.argv[1]; N, W, H = 16, 96, 144; here = os.path.dirname(os.path.abspath(__file__))
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "People", "Crowd.png")

# Where they stand shoulder to shoulder, who is where was marked by eye: left and right edge, for a picture 900 wide.
BY_EYE = {
    "CrowdJeer1": [(51, 184), (184, 270), (268, 412), (411, 516), (516, 606), (604, 724), (724, 853)],
    "CrowdJeer2": [(26, 186), (184, 284), (283, 388), (388, 472), (470, 613), (612, 728), (728, 864)],
    "CrowdJeer3": [(6, 190), (246, 392), (381, 521), (514, 614), (606, 776), (764, 893)],
    "CrowdJeer4": [(23, 172), (150, 288), (253, 373), (353, 520), (520, 612), (588, 728), (720, 866)],
    "CrowdWince1": [(68, 166), (166, 246), (246, 331), (331, 423), (423, 516), (516, 626), (626, 724), (724, 824)],
    "CrowdWince3": [(81, 196), (196, 303), (302, 404), (396, 491), (521, 646), (639, 734), (729, 858)],
    "CrowdWince4": [(33, 166), (163, 285), (278, 378), (371, 513), (508, 626), (621, 728), (713, 883)],
}

def wall(g):
    """The empty studio wall behind them, light and dark corners and all: a smooth surface through what is plainly wall."""
    h, w = g.shape; y, x = np.mgrid[0:h:8, 0:w:8]; v = g[::8, ::8]; keep = v > np.percentile(g[:12], 50) - 30
    terms = lambda x, y: np.stack([np.ones_like(x), x, y, x * x, y * y, x * y], -1)
    full = terms(*[a / b for a, b in zip(np.meshgrid(np.arange(w), np.arange(h)), (w, h))]); some = full[::8, ::8]
    for _ in range(4):
        fit = np.linalg.lstsq(some[keep], v[keep], rcond=None)[0]; keep = np.abs(v - some @ fit) < 9
    return full @ fit

def body(mask):
    """The biggest piece of it: no neighbour's elbow."""
    m = mask.copy(); best = None
    for _ in range(12):
        a = np.asarray(m); ys, xs = np.nonzero(a == 255)
        if not len(ys): break
        k = len(ys) // 2; ImageDraw.floodfill(m, (int(xs[k]), int(ys[k])), 100)
        a = np.asarray(m); piece = a == 100
        if best is None or piece.sum() > best.sum(): best = piece
        m = Image.fromarray(np.where(piece, 0, a).astype(np.uint8))
    return Image.fromarray((best * 255).astype(np.uint8))

def cut(path):
    im = Image.open(path).convert("L"); g = np.asarray(im.filter(ImageFilter.GaussianBlur(1.5))).astype(np.float32)
    back = np.percentile(g[:12], 50); solid = g < back - 40
    # Pale clothes are nearly the wall, but not quite; near the floor that would only find shadows.
    fine = np.abs(wall(g) - g) > 13; fine[int(im.height * 0.86):] = solid[int(im.height * 0.86):]
    marked = BY_EYE.get(os.path.basename(path)[:-4])
    if marked: spans = [(int(a * im.width / 900), int(b * im.width / 900)) for a, b in marked]
    else:
        # Where one ends and the next begins: the emptiest column in each gap between two bodies.
        n = np.convolve(solid.sum(axis=0), np.ones(9) / 9, "same"); high = n.max(); cuts = [0]
        for x in range(60, im.width - 60):
            if n[x] == n[x - 60:x + 61].min() and n[x] < high * 0.45 and x - cuts[-1] > 60: cuts.append(x)
        spans = list(zip(cuts, cuts[1:] + [im.width]))
    for a, b in spans:
        m = solid[:, a:b]; rows = np.flatnonzero(m.sum(axis=1) > 3); cols = np.flatnonzero(m.sum(axis=0) > 3)
        if not len(rows) or rows[-1] - rows[0] < im.height * 0.45: continue
        a, b, t, u = max(a, a + cols[0] - 6), min(b, a + cols[-1] + 7), max(0, rows[0] - 3), rows[-1] + 1
        if not marked and not 0.25 < (b - a) / (u - t) < 0.75: continue        # part of someone, or two of them
        mask = Image.fromarray(((solid | fine)[t:u, a:b] * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MinFilter(9))
        # Whatever the wall can't reach from outside is part of them: teeth, white shirts.
        room = Image.new('L', (mask.width + 2, mask.height + 2)); room.paste(mask, (1, 1)); ImageDraw.floodfill(room, (0, 0), 128)
        mask = body(room.crop((1, 1, mask.width + 1, mask.height + 1)).point(lambda v: 0 if v == 128 else 255))
        p = np.asarray(im)[t:u, a:b].astype(np.float32); inside = p[solid[t:u, a:b]]
        lo, hi = np.percentile(inside, 5), np.percentile(inside, 95)
        yield Image.merge("LA", (Image.fromarray((np.clip((p - lo) / max(1, hi - lo), 0, 1) * 255).astype(np.uint8)), mask))

KINDS = (("CrowdSit", 9), ("CrowdUp", 14), ("CrowdStand", 0), ("CrowdWince", 0), ("CrowdJeer", 0))     # and how many different ones the first sheet has
first = Image.open(os.path.join(here, "crowd-first.png")).convert("RGBA")
sheet = Image.new("LA", (N * W, len(KINDS) * 2 * H))
for kind, (name, had) in enumerate(KINDS):
    cells = []
    for i in range(had):
        old = first.crop((i * W, kind * H, (i + 1) * W, (kind + 1) * H)); cells.append(Image.merge("LA", (old.getchannel("R"), old.getchannel("A"))))
    for f in sorted(f for f in os.listdir(src) if f.startswith(name + ("B" if had else "")) and f[:-4].rstrip("1234") == name + ("B" if had else "") and f.endswith(".png")):
        for p in cut(os.path.join(src, f)):
            k = min((W - 8) / p.width, (H - 8) / p.height); p = p.resize((round(p.width * k), round(p.height * k)), Image.LANCZOS)
            cell = Image.new("LA", (W, H)); cell.paste(p, ((W - p.width) // 2, H - 3 - p.height)); cells.append(cell)
    print(name, len(cells), "different")
    for i in range(2 * N):
        c = cells[i % len(cells)]
        if (i // len(cells)) % 2: c = c.transpose(Image.FLIP_LEFT_RIGHT)
        sheet.paste(c, (i % N * W, (kind * 2 + i // N) * H))
sheet.convert("RGBA").save(out)
