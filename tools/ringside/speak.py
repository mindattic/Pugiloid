"""
Turns lines.txt into the announcers' speech (RSB-T93), with Kokoro-82M, a free (Apache 2.0) speech model that runs on this machine.

    python tools/ringside/speak.py MODEL.onnx VOICES.bin

Writes Assets/Resources/Ringside/booths.json and one .ogg per line beside it. A line already spoken isn't spoken again.
Needs: pip install kokoro-onnx soundfile numpy. The models are on github.com/thewh1teagle/kokoro-onnx/releases (model-files-v1.0).
"""
import hashlib, json, os, sys
here = os.path.dirname(os.path.abspath(__file__)); out = os.path.join(here, "..", "..", "Assets", "Resources", "Ringside")
booths = []; ev = None
for n, raw in enumerate(open(os.path.join(here, "lines.txt"), encoding="utf-8"), 1):
    s = raw.strip()
    if not s or s[0] == "#": continue
    if s[0] == "=":
        f = [x.strip() for x in s[1:].split(";")]
        booths.append(dict(speakers=[dict(name=f[0], arc=int(f[1]), voice=f[2], speed=float(f[3])), dict(name=f[4], arc=int(f[5]), voice=f[6], speed=float(f[7]))], calls=[]))
    elif s[0] == "*": ev = s[1:].strip()
    else:
        lines = []
        for i, t in enumerate(x.strip() for x in s.split("|")):
            assert len(t) < 100, (n, len(t), t)
            v = booths[-1]["speakers"][i % 2]
            lines.append(dict(who=i % 2, text=t, clip=hashlib.sha1(f"{v['voice']}|{v['speed']}|{t}".encode()).hexdigest()[:12]))
        booths[-1]["calls"].append({"event": ev, "lines": lines})
# Some openings are the second speaker's to start, but whoever comes first in the file always speaks first.
os.makedirs(out, exist_ok=True)
want = {l["clip"]: (b["speakers"][l["who"]], l["text"]) for b in booths for c in b["calls"] for l in c["lines"]}
print(len(booths), "booths", sum(len(b["calls"]) for b in booths), "exchanges", len(want), "lines")
todo = [k for k in want if not os.path.exists(os.path.join(out, k + ".ogg"))]
if todo:
    import numpy as np, soundfile as sf
    from kokoro_onnx import Kokoro
    k = Kokoro(sys.argv[1], sys.argv[2])
    for i, c in enumerate(todo):
        v, t = want[c]
        a, rate = k.create(t, voice=v["voice"], speed=v["speed"], lang="en-gb" if v["voice"][0] == "b" else "en-us")
        a = np.asarray(a, dtype=np.float32)
        loud = np.nonzero(np.abs(a) > 0.01)[0]; a = a[max(0, loud[0] - 400): loud[-1] + 2400]
        a = a / max(1e-4, np.sqrt(np.mean(a[np.abs(a) > 0.01] ** 2))) * 0.13; a = np.tanh(a * 1.1) / 1.1
        sf.write(os.path.join(out, c + ".ogg"), a, rate, format="OGG", subtype="VORBIS")
        if i % 40 == 0: print(i, "/", len(todo), flush=True)
for b in booths:
    for s in b["speakers"]: s.pop("speed")
json.dump(dict(booths=booths), open(os.path.join(out, "booths.json"), "w", encoding="utf-8", newline="\n"), ensure_ascii=False, separators=(",", ":"))
for f in os.listdir(out):
    if f.endswith(".ogg") and f[:-4] not in want: os.remove(os.path.join(out, f)); print("dropped", f)
