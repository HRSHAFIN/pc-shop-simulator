"""Original surface textures made from filtered noise. Every one tiles. Usage: python synth_textures.py <outDir>"""
import sys, os
import numpy as np
from PIL import Image
from scipy import ndimage as nd

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)


def noise(n, lo, hi, seed, stretch=(1, 1)):
    """Tileable noise holding features between lo and hi cycles per tile, scaled to unit variance."""
    r = np.random.default_rng(seed)
    f = np.fft.fft2(r.standard_normal((n, n)))
    y, x = np.meshgrid(np.fft.fftfreq(n) * n / stretch[1], np.fft.fftfreq(n) * n / stretch[0], indexing="ij")
    k = np.hypot(x, y)
    band = np.exp(-(k / hi) ** 2) * (1 - np.exp(-(k / max(lo, .01)) ** 2))
    a = np.fft.ifft2(f * band).real
    return (a - a.mean()) / a.std()


def blur(a, s): return nd.gaussian_filter(a, s, mode="wrap")


def save(name, col, height, rough, mm_per_tile, relief_mm=1.0):
    """height in millimetres times relief; the normal map follows real slopes (OpenGL, green up)."""
    n = height.shape[0]
    px = mm_per_tile / n
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * relief_mm / (2 * px)
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * relief_mm / (2 * px)
    v = np.dstack([-dx, dy, np.ones_like(dx)])
    v /= np.linalg.norm(v, axis=2, keepdims=True)
    if col.ndim == 2: col = np.dstack([col] * 3)
    img = lambda a: Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8))
    img(col).save(f"{OUT}/{name}_diff.jpg", quality=93)
    img(v * .5 + .5).save(f"{OUT}/{name}_nor.jpg", quality=95)
    img(np.dstack([rough] * 3)).save(f"{OUT}/{name}_rough.jpg", quality=92)


def grid_dist(n, cells):
    """Distance in cells to the nearest grid line, along x and y."""
    c = (np.arange(n) + .5) / n * cells
    d = np.minimum(c % 1, 1 - c % 1)
    return np.meshgrid(d, d)


def ceiling_tile():
    n = 1024
    gx, gy = grid_dist(n, 2)
    d = np.minimum(gx, gy) * 600  # mm to tile edge
    bar = d < 12
    lip = np.clip((d - 12) / 5, 0, 1)
    pits = noise(n, 30, 230, 1)
    hole = (pits > 1.75) & (d > 26)
    fissure = (noise(n, 14, 90, 2) > 2.25) & (d > 26)
    h = np.where(bar, 0.0, -6 * (1 - lip) + 0) + np.where(bar, 0, noise(n, 60, 300, 3) * .12)
    h = blur(h - 1.3 * blur((hole | fissure).astype(float), .7), .6)
    col = .875 + .012 * noise(n, 2, 12, 4) + .008 * noise(n, 80, 400, 5)
    col = np.where(bar, .90, col) - .30 * blur((hole | fissure).astype(float), .8) - .30 * np.exp(-((d - 13.5) / 2.0) ** 2)
    save("ceiling_tile", col, h, np.where(bar, .42, .93), 1200)


def paint_wall():
    n = 1024
    h = .055 * noise(n, 90, 260, 11) + .03 * noise(n, 20, 80, 12)
    col = .800 + .004 * noise(n, 2, 9, 13) + .006 * noise(n, 90, 260, 11)
    save("paint_wall", col, h, .74 + .03 * noise(n, 4, 40, 14), 900)


def carpet_tile():
    n = 1024
    c = np.arange(n)
    X, Y = np.meshgrid(c, c)
    check = ((X // (n // 2) + Y // (n // 2)) % 2).astype(bool)
    loops = noise(n, 120, 300, 21)
    rib = lambda t: .5 + .5 * np.cos(2 * np.pi * t * 128 / n)
    ribs = np.where(check, rib(X), rib(Y))
    streak = np.where(check, noise(n, 3, 160, 22, (1, .05)), noise(n, 3, 160, 23, (.05, 1)))
    gx, gy = grid_dist(n, 2)
    seam = np.exp(-(np.minimum(gx, gy) * 500 / 1.6) ** 2)
    v = .165 + .022 * loops + .035 * (ribs - .5) + .017 * streak + np.where(check, .008, -.008) - .06 * seam
    fleck = blur((noise(n, 100, 280, 24) > 2.55).astype(float), .8)
    col = np.dstack([v, v * 1.03, v * 1.08]) + fleck[..., None] * np.array([.03, .22, .20]) * .8
    save("carpet_tile", col, .5 * ribs + .35 * loops - 1.0 * seam, np.full((n, n), .96), 1000)


def voronoi(n, count, seed, relax=2):
    r = np.random.default_rng(seed)
    p = r.random((count, 2)) * n
    from scipy.spatial import cKDTree
    yy, xx = np.mgrid[0:n, 0:n]
    q = np.stack([xx.ravel(), yy.ravel()], 1).astype(float)
    for _ in range(relax):
        t = cKDTree(np.clip(p, 0, n - 1e-6), boxsize=n)
        _, i = t.query(q[::37] % n)
        s = q[::37]
        d = (s - p[i] + n / 2) % n - n / 2
        cnt = np.bincount(i, minlength=count)[:, None].clip(1)
        p = (p + np.stack([np.bincount(i, d[:, k], count) for k in (0, 1)], 1) / cnt) % n
    d, i = cKDTree(np.clip(p, 0, n - 1e-6), boxsize=n).query(q, k=2)
    return i[:, 0].reshape(n, n), (d[:, 1] - d[:, 0]).reshape(n, n), r


def terrazzo():
    n = 1024
    cell, edge, r = voronoi(n, 2300, 31)
    warp = noise(n, 20, 90, 32) * 1.3
    k = 2300
    size = r.uniform(-2, 7, k)[cell]
    chip = np.clip(edge + warp - 3 - size, 0, 1)
    pal = np.array([[.36, .35, .34], [.62, .60, .57], [.23, .24, .25], [.70, .52, .40], [.18, .40, .38], [.86, .85, .82]])
    col_c = pal[r.choice(6, k, p=[.26, .26, .16, .12, .06, .14])][cell] * (1 + .05 * noise(n, 40, 200, 33))[..., None]
    base = np.array([.79, .78, .75]) * (1 + .018 * noise(n, 60, 300, 34) + .012 * noise(n, 3, 12, 35))[..., None]
    col = base * (1 - chip[..., None]) + col_c * chip[..., None]
    save("terrazzo", blur3(col, .5), .01 * noise(n, 10, 60, 36), .30 + .04 * noise(n, 4, 40, 37), 900)


def blur3(a, s): return np.dstack([blur(a[..., i], s) for i in range(3)])


def epoxy():
    n = 1024
    cell, edge, r = voronoi(n, 9000, 41, 1)
    pick = r.random(9000)
    chip = (np.clip(edge - 1.2, 0, 1)) * (pick < .30)[cell]
    pal = np.array([[.25, .27, .29], [.80, .81, .82], [.46, .48, .50]])
    c = pal[r.integers(0, 3, 9000)][cell]
    base = np.array([.565, .585, .60]) * (1 + .012 * noise(n, 2, 10, 42) + .01 * noise(n, 100, 400, 43))[..., None]
    col = base * (1 - chip[..., None]) + c * chip[..., None]
    save("epoxy_flake", blur3(col, .6), .05 * noise(n, 6, 40, 44) + .03 * blur(chip, 1), .34 + .05 * noise(n, 3, 30, 45), 1200)


def kraft():
    n = 1024
    c = np.arange(n) / n
    flute = np.cos(2 * np.pi * c * 72)[None, :].repeat(n, 0)
    fibre = noise(n, 20, 420, 51, (.12, 1)) * .6 + noise(n, 20, 420, 52, (1, .25)) * .4
    v = 1 + .022 * fibre + .012 * noise(n, 2, 9, 53) + .012 * flute
    speck = blur((noise(n, 100, 420, 54) > 3.1).astype(float), .6)
    col = np.array([.655, .500, .345])[None, None] * v[..., None] * (1 - .35 * speck[..., None])
    save("kraft", col, .10 * flute + .02 * fibre, .86 + .03 * fibre, 500)


def powder():
    n = 512
    h = noise(n, 26, 80, 61)
    save("powder_coat", .5 + .012 * noise(n, 40, 200, 62), .012 * h, .55 + .05 * noise(n, 12, 120, 63), 100)


def brushed():
    n = 1024
    s = noise(n, 1, 500, 71, (1, .012))
    save("brushed_steel", .60 + .022 * s, .006 * s, .34 + .055 * s + .02 * noise(n, 2, 20, 72), 250)


def pegboard():
    n = 512
    c = ((np.arange(n) + .5) / n * 4) % 1 - .5
    X, Y = np.meshgrid(c, c)
    d = np.hypot(X, Y) * 25.4
    hole = 1 - np.clip((d - 2.6) / .7, 0, 1)
    save("pegboard", .80 * (1 - .93 * hole) + .01 * noise(n, 10, 100, 81), -.7 * hole + .008 * noise(n, 30, 200, 82), .5 + .4 * hole, 101.6)


def fabric():
    n = 512
    c = np.arange(n) / n * 2 * np.pi * 48
    X, Y = np.meshgrid(c, c)
    weave = np.sin(X) * np.sin(Y) + .35 * np.sin(X + Y)
    f = noise(n, 60, 250, 91)
    save("fabric_weave", .62 * (1 + .10 * weave + .05 * f + .008 * noise(n, 2, 12, 92)), .10 * weave + .04 * f, np.full((n, n), .93), 100)


def slats():
    """Vertical oak slats on dark felt, cut from the CC0 oak veneer."""
    n = 1024
    src = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "textures", "oak_veneer_01_diff.jpg")
    oak = np.asarray(Image.open(src).convert("RGB").resize((n, n), Image.LANCZOS)) / 255.
    k = 12
    u = (np.arange(n) + .5) / n * k
    f, idx = u % 1, u.astype(int)
    col = np.zeros((n, n, 3)); h = np.zeros((n, n)); rough = np.full((n, n), .95)
    r = np.random.default_rng(5)
    edge = np.minimum(f - .12, .88 - f) * 50
    for i in range(k):
        m = (idx == i) & (edge > 0)
        cols = np.where(m)[0]
        shift = r.integers(0, n)
        col[:, cols] = np.roll(oak, r.integers(0, n), 0)[:, (cols + shift) % n] * r.uniform(.90, 1.08)
        h[:, cols] = 9 + np.clip(edge[cols], 0, 2) - 2
        rough[:, cols] = .55
    col[:, edge <= 0] = .025
    h = nd.gaussian_filter1d(h, .7, axis=1, mode="wrap")
    save("oak_slats", col, h, rough, 600)


for f in (ceiling_tile, paint_wall, carpet_tile, terrazzo, epoxy, kraft, powder, brushed, pegboard, fabric, slats):
    f()
print("textures written")
