"""Draws what broken laptop parts look like: cracks in a screen, tea on a keyboard. Pictures with transparency. Needs Pillow and numpy. Usage: python damage.py"""
import math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Game", "Assets", "Textures", "Screens")


def cracks():
    W, H, k = 1024, 640, 2; r = random.Random(11); im = Image.new("RGBA", (W * k, H * k), (0, 0, 0, 0)); d = ImageDraw.Draw(im); cx, cy = W * k * .30, H * k * .36
    def line(pts, w, a, c=(236, 242, 246)):
        for p, q in zip(pts, pts[1:]): d.line([p, q], fill=(*c, a), width=max(1, round(w)))
    rays = []
    for i in range(23):
        a = i / 23 * math.tau + r.uniform(-.10, .10); far = r.choice([.25, .45, .8, 1.3]) * H * k * r.uniform(.8, 1.2); pts = [(cx, cy)]; t = 0
        while t < far:
            t += r.uniform(40, 110); a += r.gauss(0, .034); pts.append((cx + math.cos(a) * t, cy + math.sin(a) * t))
            if r.random() < .16 and t > 90:
                b = a + r.choice([-1, 1]) * r.uniform(.35, .9); side = [pts[-1]]; s = 0
                while s < far * .32: s += r.uniform(22, 60); b += r.gauss(0, .05); side.append((side[0][0] + math.cos(b) * s, side[0][1] + math.sin(b) * s))
                line(side, 1.6, 120)
        rays.append(pts)
        for n, (p, q) in enumerate(zip(pts, pts[1:])):
            w = 4.4 * (1 - n / len(pts)) + 1.2; line([(p[0] + 2, p[1] + 2), (q[0] + 2, q[1] + 2)], w + 1.5, 150, (8, 10, 12)); line([p, q], w, 225 if n < 4 else 180)
    # Rings between neighbouring rays, like a spider's web.
    for ring in (34, 62, 104, 158, 236, 330):
        for a, b in zip(rays, rays[1:] + rays[:1]):
            at = lambda ray: next((p for p in ray if math.dist(p, (cx, cy)) >= ring), None)
            if at(a) and at(b) and r.random() < (.95 if ring < 110 else .55): line([at(a), at(b)], 2.6 if ring < 110 else 1.6, 200 if ring < 110 else 130)
    for _ in range(90):  # splinters around the impact
        a, t = r.uniform(0, math.tau), abs(r.gauss(0, 44)); x, y = cx + math.cos(a) * t, cy + math.sin(a) * t; s = r.uniform(3, 13); d.polygon([(x + r.uniform(-s, s), y + r.uniform(-s, s)) for _ in range(3)], fill=(240, 245, 248, r.randint(40, 170)))
    im.resize((W, H), Image.LANCZOS).save(os.path.join(OUT, "cracks.png"), optimize=True)


def tea():
    W, H = 1024, 380; g = np.random.default_rng(5); y, x = np.mgrid[0:H, 0:W].astype(float)
    def cloud(n):
        z = np.zeros((H, W))
        for o in range(1, 6): s = 2 ** (o + 1); z += np.asarray(Image.fromarray(g.random((s * H // W + 2, s)).astype(np.float32)).resize((W, H), Image.BICUBIC)) / 2 ** o
        return (z - z.mean()) / z.std() * n
    e = 1 - np.sqrt(((x - 400) / 330) ** 2 + ((y - 170) / 150) ** 2) + cloud(.10); e2 = .42 - np.sqrt(((x - 790) / 260) ** 2 + ((y - 250) / 170) ** 2) + cloud(.05); f = np.maximum(e, e2)
    body = np.clip(f * 7, 0, 1); edge = np.exp(-((f - .035) / .035) ** 2); a = body * (.40 + .12 * np.clip(cloud(1), -1, 1)) + edge * .42
    for _ in range(60):
        px, py, s = g.uniform(30, W - 30), g.uniform(20, H - 20), g.uniform(2, 9); r_ = np.hypot(x - px, y - py) / s; a = np.maximum(a, np.where(r_ < 1, .35 + .45 * r_ ** 4, 0))
    c = np.stack([np.full_like(a, 158) - edge * 40, np.full_like(a, 108) - edge * 34, np.full_like(a, 64) - edge * 26, np.clip(a, 0, .92) * 255], -1)
    Image.fromarray(c.astype(np.uint8), "RGBA").filter(ImageFilter.GaussianBlur(.6)).save(os.path.join(OUT, "tea.png"), optimize=True)


cracks(); tea()
