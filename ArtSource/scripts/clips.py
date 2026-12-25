"""Packs sampled clips into one file per sex and prepares character pictures. Usage: clips.py <clipDir>
File: int32 length of the JSON head, JSON, then int16 rotations [frames][bones][4] and float32 pelvis path [frames][3] per clip."""
import sys, os, glob, json, struct
import numpy as np
from PIL import Image
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")); OUT = os.path.join(ROOT, "Game", "Assets", "People"); SRC = os.path.join(ROOT, "ArtSource", "rocketbox", "chars")
for sex in "fm" if __name__ == "__main__" else "":
    head, blob, at, bones = [], b"", 0, None
    for f in sorted(glob.glob(os.path.join(sys.argv[1], sex + "_*.npz"))):
        z = np.load(f); q, r, b = z["q"], z["root"], [str(x) for x in z["bones"]]; bones = bones or b; assert b == bones, f; name = os.path.basename(f)[2:-4]; n = len(q); speed = 0.0
        walk = name.startswith("walk"); drift = (r[-1] - r[0]) * [1, 0, 1]
        if walk: speed = float(np.linalg.norm(drift) / ((n - 1) / 20)); r = r - drift * (np.arange(n) / (n - 1))[:, None]
        r[:, 0] -= r[:, 0].mean(); r[:, 2] -= r[:, 2].mean()
        # Close the loop: spread the small difference between last and first frame over the final part.
        if not name.startswith(("wave", "gestic_shrug", "idle_scratch", "idle_stretch", "idle_yawn", "idle_touch")):
            m = min(8, n // 4)
            for k in range(m): w = (k + 1) / m; i = n - m + k; t = q[0] * np.sign((q[i] * q[0]).sum(-1, keepdims=True)); q[i] = q[i] * (1 - w) + t * w; q[i] /= np.linalg.norm(q[i], axis=-1, keepdims=True); r[i] = r[i] * (1 - w) + r[0] * w
        data = (np.clip(q, -1, 1) * 32767).astype("<i2").tobytes() + r.astype("<f4").tobytes(); head.append(dict(Name=name, Frames=n, At=at, Speed=round(speed, 3), Hip=round(float(r[:, 1].mean()), 3))); blob += data; at += len(data)
    j = json.dumps(dict(Fps=20, Bones=bones, Clips=head)).encode(); j += b" " * (-len(j) % 4); open(f"{OUT}/clips_{sex}.bin", "wb").write(struct.pack("<i", len(j)) + j + blob); print(sex, len(head), "clips", round((len(blob)) / 1e6, 1), "MB", {h["Name"]: h["Speed"] for h in head if h["Speed"]})
def picture(f):
    n = os.path.splitext(os.path.basename(f))[0]; im = Image.open(f); size = 1024 if "body" in n or "head" in n else 512
    if im.width > size: im = im.resize((size, round(im.height * size / im.width)), Image.LANCZOS)
    if "opacity" in n: im.convert("RGBA").save(f"{OUT}/{n}.png")
    else: im.convert("RGB").save(f"{OUT}/{n}.jpg", quality=93)


if __name__ == "__main__" and "--pictures" in sys.argv:
    from multiprocessing import Pool
    with Pool(10) as pool: pool.map(picture, sorted(glob.glob(SRC + "/*/*.tga")))
