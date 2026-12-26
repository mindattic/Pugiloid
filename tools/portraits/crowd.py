"""
Cuts the spectators out of the Midjourney pictures one by one, for the benches at the Well (RSB-T92): sitting along the top, cheering below.

    python tools/portraits/crowd.py OUT
"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
src = sys.argv[1]; N, W, H = 16, 96, 144
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "People", "Crowd.png")

def cut(path):
    im = Image.open(path).convert("L"); g = np.asarray(im.filter(ImageFilter.GaussianBlur(1.5))).astype(np.float32)
    back = np.percentile(g[:12], 50); solid = g < back - 40
    # Where one ends and the next begins: the emptiest column in each gap between two bodies.
    n = np.convolve(solid.sum(axis=0), np.ones(9) / 9, "same"); high = n.max(); cuts = [0]
    for x in range(60, im.width - 60):
        if n[x] == n[x - 60:x + 61].min() and n[x] < high * 0.45 and x - cuts[-1] > 60: cuts.append(x)
    cuts.append(im.width)
    for a, b in zip(cuts, cuts[1:]):
        m = solid[:, a:b]; rows = np.flatnonzero(m.sum(axis=1) > 3); cols = np.flatnonzero(m.sum(axis=0) > 3)
        if not len(rows) or rows[-1] - rows[0] < im.height * 0.45: continue
        a, b, t, u = a + cols[0], a + cols[-1] + 1, rows[0], rows[-1] + 1
        if not 0.25 < (b - a) / (u - t) < 0.75: continue        # part of someone, or two of them
        mask = Image.fromarray((solid[t:u, a:b] * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MinFilter(9))
        # Whatever the wall can't reach from outside is part of them: teeth, white shirts.
        room = Image.new('L', (mask.width + 2, mask.height + 2)); room.paste(mask, (1, 1)); ImageDraw.floodfill(room, (0, 0), 128)
        mask = room.crop((1, 1, mask.width + 1, mask.height + 1)).point(lambda v: 0 if v == 128 else 255)
        p = np.asarray(im)[t:u, a:b].astype(np.float32); inside = p[solid[t:u, a:b]]
        lo, hi = np.percentile(inside, 5), np.percentile(inside, 95)
        yield Image.merge("LA", (Image.fromarray((np.clip((p - lo) / max(1, hi - lo), 0, 1) * 255).astype(np.uint8)), mask))

sheet = Image.new("LA", (N * W, 2 * H))
for row, kind in enumerate(("CrowdSit", "CrowdUp")):
    people = [p for n in "1234" for p in cut(os.path.join(src, f"{kind}{n}.png"))]
    print(kind, len(people))
    for i in range(N):
        p = people[i % len(people)]
        if i >= len(people): p = p.transpose(Image.FLIP_LEFT_RIGHT)
        k = min((W - 8) / p.width, (H - 8) / p.height); p = p.resize((round(p.width * k), round(p.height * k)), Image.LANCZOS)
        sheet.paste(p, (i * W + (W - p.width) // 2, row * H + H - 3 - p.height))
sheet.convert("RGBA").save(out)