"""Circuit board and perforated panel textures. Usage: python synth_tech.py <outDir>"""
import sys
sys.argv = [sys.argv[0], sys.argv[1]]
import os
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
OUT = sys.argv[1]
N = 2048  # 160 mm per tile


def save(name, col, h, rough, mm, alpha=None):
    px = mm / h.shape[0]
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / (2 * px); dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / (2 * px)
    v = np.dstack([-dx, dy, np.ones_like(dx)]); v /= np.linalg.norm(v, axis=2, keepdims=True)
    im = lambda a: Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8))
    if alpha is None: im(col).save(f"{OUT}/{name}_diff.jpg", quality=92)
    else: Image.fromarray((np.clip(np.dstack([col, alpha]), 0, 1) * 255 + .5).astype(np.uint8), "RGBA").save(f"{OUT}/{name}_diff.png")
    im(v * .5 + .5).save(f"{OUT}/{name}_nor.jpg", quality=94)
    im(np.dstack([rough] * 3)).save(f"{OUT}/{name}_rough.jpg", quality=92)


def pcb():
    r = np.random.default_rng(12)
    trace = Image.new("L", (N * 2, N * 2), 0); d = ImageDraw.Draw(trace)
    via = Image.new("L", (N * 2, N * 2), 0); dv = ImageDraw.Draw(via)
    silk = Image.new("L", (N * 2, N * 2), 0); ds = ImageDraw.Draw(silk)
    def wrap(fn, pts):
        for ox in (-2 * N, 0, 2 * N):
            for oy in (-2 * N, 0, 2 * N): fn([(x + ox, y + oy) for x, y in pts])
    for _ in range(210):  # bundles of parallel traces with 45 degree bends
        x, y = r.integers(0, 2 * N, 2).astype(float); n = r.integers(3, 15); gap = r.choice([13, 15, 18]); w = int(r.choice([5, 6, 7]))
        a = r.integers(0, 4) * np.pi / 2; segs = []
        for _ in range(r.integers(2, 5)): segs.append((a, r.uniform(120, 700))); a += r.choice([-1, 1]) * np.pi / 4
        for k in range(n):
            off = (k - n / 2) * gap; p = [(x - np.sin(segs[0][0]) * off, y + np.cos(segs[0][0]) * off)]
            for i, (ang, ln) in enumerate(segs):
                turn = (segs[i + 1][0] - ang) if i + 1 < len(segs) else 0
                ln2 = ln - np.tan(turn / 2) * off - (np.tan((ang - segs[i - 1][0]) / 2) * off if i else 0)
                p.append((p[-1][0] + np.cos(ang) * ln2, p[-1][1] + np.sin(ang) * ln2))
            wrap(lambda q: d.line(q, fill=255, width=w, joint="curve"), p)
            for e in (p[0], p[-1]): wrap(lambda q: dv.ellipse([q[0][0] - 8, q[0][1] - 8, q[0][0] + 8, q[0][1] + 8], fill=255), [e])
    for _ in range(900):
        x, y = r.integers(0, 2 * N, 2); wrap(lambda q: dv.ellipse([q[0][0] - 6, q[0][1] - 6, q[0][0] + 6, q[0][1] + 6], fill=255), [(x, y)])
    for _ in range(170):  # small part outlines
        x, y = r.integers(60, 2 * N - 160, 2); w, h = r.choice([26, 40, 64]), r.choice([18, 26, 40])
        ds.rectangle([x, y, x + w, y + h], outline=255, width=3)
    f = lambda im: np.asarray(im.resize((N, N), Image.LANCZOS)) / 255.0
    t, v, s = f(trace), f(via), f(silk)
    base = np.array([.030, .034, .037]); col = base + t[..., None] * np.array([.030, .036, .038]) + v[..., None] * np.array([.10, .085, .05]) + s[..., None] * .20
    grain = nd.gaussian_filter(r.standard_normal((N, N)), 1.2, mode="wrap"); grain /= grain.std()
    save("pcb", np.clip(col + grain[..., None] * .003, 0, 1) ** (1 / 2.2), t * .05 + v * .03, .42 - t * .06 + v * .08, 160)


def mesh():
    n = 1024; cells = 16  # 32 mm tile, 2 mm pitch, hexagonal holes
    y, x = np.mgrid[0:n, 0:n] / n * cells
    row = np.floor(y); best = np.full((n, n), 9.0)
    for dy in (-1, 0, 1):
        cy = row + dy + .5; sh = (np.mod(row + dy, 2)) * .5
        cx = np.round(x - sh - .5) + sh + .5
        dx_, dy_ = np.abs(x - cx), np.abs(y - cy) * .97
        best = np.minimum(best, np.maximum(dx_, dx_ * .5 + dy_ * .866))
    hole = 1 - np.clip((best - .385) * n / cells / 1.5 + .5, 0, 1)
    h = -np.clip((.46 - best) / .08, 0, 1) * .25
    save("mesh_panel", np.full((n, n, 3), .72), h, np.full((n, n), .5), 32, 1 - hole)


pcb(); mesh(); print("tech textures written")
