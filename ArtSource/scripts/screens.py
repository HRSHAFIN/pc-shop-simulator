"""Key legends and screen pictures, all drawn here. Usage: python screens.py <outDir>"""
import sys, os, colorsys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from keys import layout
OUT = sys.argv[1]; ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
font = lambda n, s: ImageFont.truetype(os.path.join(ROOT, "Game", "Assets", "Fonts", f"Barlow-{n}.ttf"), s)
rgb = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def legends(name, kind, cap, ink, accent, keys=("Esc", "Enter", "\u2191", "\u2190", "\u2193", "\u2192"), mod=None):
    ks, (w, h) = layout(kind); u = 88
    im = Image.new("RGB", (int(w * u), int(h * u)), cap); d = ImageDraw.Draw(im)
    for x, y, kw, kh, t in ks:
        c = accent if t in keys else mod if mod and (len(t) > 1 or kw > 1) else cap
        d.rectangle([x * u, y * u, (x + kw) * u, (y + kh) * u], fill=c)
        lum = sum(c) / 765; col = ink if c == cap else ((20, 20, 22) if lum > .5 else (245, 245, 245))
        f = font("Medium", 34 if len(t) == 1 else 20)
        if t in "\u2190\u2191\u2192\u2193" and t:
            cx, cy = (x + kw / 2) * u, (y + kh / 2) * u; p = {"\u2191": [(0, -13), (12, 8), (-12, 8)], "\u2193": [(0, 13), (12, -8), (-12, -8)], "\u2190": [(-13, 0), (8, 12), (8, -12)], "\u2192": [(13, 0), (-8, 12), (-8, -12)]}[t]
            d.polygon([(cx + a, cy + b) for a, b in p], fill=col)
        elif t: d.text(((x + (kw / 2 if len(t) == 1 or kw == 1 else .32)) * u if kw == 1 else x * u + 24, (y + .5) * u), t, fill=col, font=f, anchor="mm" if kw == 1 else "lm")
    im.save(f"{OUT}/keys_{name}.png")


def fbm(w, h, seed, base=2, octaves=5):
    r = np.random.default_rng(seed); a = np.zeros((h, w)); amp = 1
    for o in range(octaves):
        n = base * 2 ** o; g = r.random((n + 3, int(n * w / h) + 3)).astype(np.float32)
        a += amp * np.asarray(Image.fromarray(g).resize((w, h), Image.BICUBIC)); amp *= .5
    return (a - a.min()) / (a.max() - a.min())


def ramp(t, cols):
    t = np.clip(t, 0, 1) * (len(cols) - 1); i = np.minimum(t.astype(int), len(cols) - 2); f = (t - i)[..., None]; f = f * f * (3 - 2 * f)
    c = np.array(cols, float); return c[i] * (1 - f) + c[i + 1] * f


def ridges(name, sky, far, near, seed, sun=None, w=1920, h=1080):
    """Layered hills in mist."""
    y, x = np.mgrid[0:h, 0:w]; im = ramp(y / h * 1.1, sky)
    if sun: d = np.hypot(x - sun[0] * w, y - sun[1] * h) / h; im += (np.exp(-(d / .30) ** 2)[..., None] * .5 + (d < .062)[..., None] * .9) * (np.array(sun[2]) - im) * 1.0
    r = np.random.default_rng(seed)
    for k in range(7):
        t = k / 6; f = np.zeros(w); xs = np.arange(w) / w
        for o in range(1, 9): f += np.sin(xs * 2 * np.pi * o * (1.1 + .4 * t) + r.uniform(0, 7)) * r.uniform(.4, 1) / o ** 1.25
        edge = h * (.42 + .10 * k) - f * h * (.030 + .026 * t); m = np.clip(y - edge[None, :] + .5, 0, 1)[..., None]
        col = np.array(far) * (1 - t) + np.array(near) * t; fog = np.clip((y - edge[None, :]) / (h * .28), 0, 1)[..., None]
        im = im * (1 - m) + (col * (1 - fog * .45 * (1 - t)) + np.array(sky[-1]) * fog * .45 * (1 - t)) * m
    im += np.random.default_rng(1).normal(0, 1.1, im.shape)
    Image.fromarray(np.clip(im, 0, 255).astype(np.uint8)).save(f"{OUT}/{name}.jpg", quality=93)


def silk(name, cols, seed, w=1920, h=1080):
    """Folded ribbons of light."""
    y, x = np.mgrid[0:h, 0:w] / h; im = np.zeros((h, w, 3)) + np.array(cols[0]) * (1 - .4 * y[..., None]); r = np.random.default_rng(seed)
    for k in range(9):
        a, b, c, p = r.uniform(.05, .20), r.uniform(.7, 1.9), r.uniform(2.0, 4.5), r.uniform(0, 7)
        cy = .25 + k * .075 + a * np.sin(x * b * 2 + p) + .05 * np.sin(x * c * 2 + p * 2); wd = .05 + .085 * (1 + np.sin(x * 1.7 + p))
        t = (y - cy) / wd; band = np.where((t > 0) & (t < 1), (1 - t) ** 1.6, 0) + np.exp(-(t / .035) ** 2) * .55
        im += band[..., None] * (np.array(cols[1 + k % (len(cols) - 1)]) - im * .35) * .85
    Image.fromarray(np.clip(im, 0, 255).astype(np.uint8)).save(f"{OUT}/{name}.jpg", quality=93)


legends("note", "full", (44, 47, 51), (220, 224, 228), (44, 47, 51))
legends("stride", "full", (24, 25, 28), (240, 240, 244), rgb("D9466F"), mod=(36, 37, 41))
legends("stride_tkl", "tkl", (24, 25, 28), (240, 240, 244), rgb("B23BD0"), mod=(36, 37, 41))
legends("atelier", "65", (232, 228, 219), (58, 60, 64), rgb("C8A46A"), keys=("Esc", "Enter"), mod=(92, 98, 106))
legends("laptop", "tkl", (30, 32, 35), (214, 218, 222), (30, 32, 35))
ridges("wall_dawn", [(246, 190, 140), (246, 214, 178), (250, 232, 208)], (196, 160, 156), (38, 46, 66), 4, (.68, .30, (255, 246, 220)))
ridges("wall_teal", [(16, 52, 74), (52, 122, 136), (176, 212, 204)], (104, 160, 164), (8, 24, 34), 9, (.30, .24, (235, 250, 240)))
ridges("wall_dusk", [(28, 20, 62), (112, 52, 116), (240, 128, 110)], (140, 74, 122), (16, 12, 34), 15, (.5, .40, (255, 214, 160)))
silk("wall_silk", [(6, 14, 34), (30, 110, 220), (20, 190, 200), (100, 70, 220), (240, 250, 255)], 5)
silk("wall_ember", [(20, 8, 14), (230, 70, 40), (250, 150, 50), (160, 30, 90), (255, 230, 200)], 8)
silk("wall_aurora", [(2, 3, 8), (240, 170, 40), (30, 200, 190), (220, 60, 110), (120, 80, 240), (255, 250, 235)], 33)
silk("wall_mint", [(8, 24, 26), (20, 150, 130), (90, 210, 160), (20, 90, 130), (230, 255, 245)], 21)
legends("mag", "tkl", (226, 229, 233), (62, 68, 78), rgb("5B6CF0"), mod=(192, 199, 210))
print("screens written")
