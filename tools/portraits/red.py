"""
Turns the picked Midjourney pictures into the story's stills (RSB-T94): the black bars cut off, greyscale, evenly exposed. The game colours them red.

    python tools/portraits/red.py OUT        picks.json says which of the four each one is, and how to nudge it
"""
import json, os, sys
from PIL import Image, ImageFilter
import numpy as np
here = os.path.dirname(os.path.abspath(__file__)); src = sys.argv[1]
out = os.path.join(here, "..", "..", "Assets", "Resources", "People"); os.makedirs(out, exist_ok=True)
W, H = 1280, 512
for key, pick in json.load(open(os.path.join(here, "picks.json"))).items():
    im = Image.open(os.path.join(src, f"{key}{pick['n']}.png")).convert("RGB")
    a = np.asarray(im).astype(np.float32) / 255
    rows = np.nonzero(a.max(axis=2).mean(axis=1) > 0.02)[0]; top, bot = rows[0], rows[-1] + 1
    if top > 8 or im.height - bot > 8: top += 3; bot -= 3
    a = a[top:bot]
    g = a[..., 0] * 0.62 + a[..., 1] * 0.25 + a[..., 2] * 0.13       # they're lit red, so red is where the light is
    lo, hi = np.percentile(g, 4), np.percentile(g, pick.get("white", 99.3))
    g = np.clip((g - lo) / max(hi - lo, 0.05), 0, 1) ** pick.get("gamma", 0.85)
    im = Image.fromarray((g * 255).astype(np.uint8))
    k = max(W / im.width, H / im.height) * pick.get("zoom", 1)
    im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    x = round((im.width - W) * pick.get("x", 0.5)); y = round((im.height - H) * pick.get("y", 0.3))
    im = im.crop((x, y, x + W, y + H)).filter(ImageFilter.UnsharpMask(2, 60, 2))
    im.save(os.path.join(out, key + ".jpg"), quality=88)
    print(key, im.size)
