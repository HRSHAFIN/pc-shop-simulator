"""Pictures for the street: shop signs (16 rows, 8 : 1 each), the "to let" poster and leaf cards. Usage: street_art.py outDir (Game/Assets/Textures)."""
import math, os, random, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")); FONTS = os.path.join(ROOT, "ArtSource", "fonts")


def font(name, size):
    """A font by the start of its file name, from the shop fonts or the brand fonts."""
    for folder in (os.path.join(FONTS, "brand"), FONTS):
        for f in sorted(os.listdir(folder)):
            if f.lower().endswith(".ttf") and f.lower().startswith(name.lower()):
                t = ImageFont.truetype(os.path.join(folder, f), size)
                try: t.set_variation_by_axes([620 if a["name"] in (b"Weight", b"wght") or i == 0 else a["default"] for i, a in enumerate(t.get_variation_axes())])  # files with all weights in one start at the thinnest
                except OSError: pass
                return t
    raise FileNotFoundError(name)


SIGNS = [  # text, small text, font, background, ink
    ("Corner Cup", "COFFEE & CAKE", "Pacifico", "#1f3f57", "#f3e7d0"), ("Hollis & Daughter", "BAKERY", "JosefinSans", "#5b1f1c", "#f6e3bd"), ("Paper Lantern Books", "", "Raleway", "#1e4236", "#f1ead6"), ("Fern & Thistle", "FLOWERS", "Comfortaa", "#e9e4d6", "#2d5a3c"),
    ("MERIDIAN", "OPTICIANS", "Michroma", "#f2f2ef", "#17222b"), ("KEYS · SHOES", "REPAIRED WHILE YOU WAIT", "ArchivoBlack", "#c9a227", "#1a1a1a"), ("Northwell Savings", "", "Raleway", "#24303c", "#d8c48a"), ("LOOP RECORDS", "NEW AND USED VINYL", "Audiowide", "#1a1a1c", "#ef7f45"),
    ("The Willow", "HOTEL & GARDEN", "JosefinSans", "#20342c", "#e8dcc0"), ("Nonna Rosa", "PASTA FRESCA", "Pacifico", "#f3ead9", "#a3281f"), ("Kwon & Reyes", "TAILORS", "JosefinSans", "#2b2430", "#e6d3b0"), ("SPROCKET", "CYCLES", "SairaStencil", "#d9472b", "#fff6ea"),
    ("Studio Twelve", "HAIR", "Outfit", "#efe7e4", "#3a2f35"), ("Tandem Toys", "", "Nunito", "#2f6fa8", "#fff2c8"), ("Marlow Print", "COPIES · POSTERS · CARDS", "Poppins", "#e8e8e4", "#20415f"), ("Night Owl", "LATE SHOP", "BarlowCondensed", "#23233a", "#f5d76a"),
]


def signs(out):
    W, H = 2048, 256; im = Image.new("RGB", (W, H * 16))
    for i, (text, small, f, bg, ink) in enumerate(SIGNS):
        row = Image.new("RGB", (W, H), bg); d = ImageDraw.Draw(row)
        size = 178
        while size > 60 and ((b := font(f, size).getbbox(text))[2] > 1180 or b[3] - b[1] > (138 if small else 150)): size -= 4
        big = font(f, size); x0, y0, x1, y1 = big.getbbox(text); cy = H / 2 - (28 if small else 0); d.text((W / 2 - (x0 + x1) / 2, cy - (y0 + y1) / 2), text, font=big, fill=ink)
        if small:
            s = font("Barlow-Medium", 40); a, b, c, e = s.getbbox(small); sp = 5; w = sum(s.getlength(ch) + sp for ch in small) - sp; x = W / 2 - w / 2; y = H - 42 - (b + e) / 2
            for ch in small: d.text((x, y), ch, font=s, fill=ink); x += s.getlength(ch) + sp
            for q in (-1, 1): d.line([(W / 2 + q * (w / 2 + 30), H - 42), (W / 2 + q * (w / 2 + 130), H - 42)], fill=ink, width=3)
        d.rectangle((8, 8, W - 9, H - 9), outline=ink, width=3); im.paste(row, (0, i * H))
    im.resize((1024, 2048), Image.LANCZOS).save(os.path.join(out, "Screens", "street_signs.jpg"), quality=92)


def to_let(out):
    im = Image.new("RGB", (1024, 1024), "#f3f1ea"); d = ImageDraw.Draw(im); bold = lambda s: font("Barlow-Bold", s)
    d.rectangle((0, 0, 1024, 250), fill="#c8402c"); 
    for t, y, s, c in (("TO LET", 125, 210, "#fff6ea"), ("Shop, 65 square metres", 370, 84, "#1d2428"), ("Large front window, breaks", 500, 66, "#3b464c"), ("through to the shop next door", 580, 66, "#3b464c"), ("Ask on your shop computer:", 750, 62, "#3b464c"), ("Shop  ›  More space", 850, 92, "#c8402c")):
        f = bold(s); x0, y0, x1, y1 = f.getbbox(t); d.text((512 - (x0 + x1) / 2, y - (y0 + y1) / 2), t, font=f, fill=c)
    im.save(os.path.join(out, "Screens", "to_let.jpg"), quality=92)


def leaves(out, size=1024):
    """Four twigs with leaves on a clear background."""
    S = 2; N = size * S; im = Image.new("RGBA", (N, N), (0, 0, 0, 0)); rng = random.Random(4); h = N // 2
    for k in range(4):
        cell = Image.new("RGBA", (h, h), (0, 0, 0, 0)); d = ImageDraw.Draw(cell); stems = [((h * .5, h * .98), (h * rng.uniform(.42, .58), h * .10))]
        for s in (-1, 1): stems.append(((h * .5, h * rng.uniform(.62, .74)), (h * (.5 + s * rng.uniform(.30, .38)), h * rng.uniform(.26, .40))))
        todo = []
        for (ax, ay), (bx, by) in stems:
            d.line([(ax, ay), (bx, by)], fill=(92, 78, 48, 255), width=int(h * .010)); n = 7
            for i in range(n):
                t = (i + .6) / n; px, py = ax + (bx - ax) * t, ay + (by - ay) * t; base = math.atan2(by - ay, bx - ax)
                for s in (-1, 1): todo.append((px, py, base + s * rng.uniform(.55, 1.05), h * rng.uniform(.15, .21) * (1 - .25 * t)))
            todo.append((bx, by, math.atan2(by - ay, bx - ax), h * .17))
        rng.shuffle(todo)
        for px, py, a, L in todo:
            wid = L * rng.uniform(.26, .33); g = rng.uniform(-14, 16); c1 = (int(74 + g), int(116 + g * 1.2), int(44 + g * .4), 255); c2 = (int(92 + g), int(138 + g * 1.2), int(56 + g * .4), 255); ca, sa = math.cos(a), math.sin(a)
            def P(u, v): return (px + ca * u * L - sa * v * wid, py + sa * u * L + ca * v * wid)
            edge = [(t / 18, math.sin(math.pi * (t / 18) ** .78) * (1 - .10 * (t % 2))) for t in range(19)]
            d.polygon([P(u, v) for u, v in edge] + [P(1, 0), P(0, 0)], fill=c1); d.polygon([P(u, -v) for u, v in edge] + [P(1, 0), P(0, 0)], fill=c2)
            vein = (int(130 + g), int(160 + g), int(88 + g), 255); d.line([P(-.12, 0), P(.96, 0)], fill=vein, width=max(2, int(L * .018)))
            for i in range(1, 6):
                u = i / 6.5
                for s in (-1, 1): d.line([P(u, 0), P(min(1, u + .16), s * .62 * math.sin(math.pi * u ** .78))], fill=vein, width=max(1, int(L * .008)))
        im.paste(cell, ((k % 2) * h, (k // 2) * h))
    im = im.resize((size, size), Image.LANCZOS); a = im.split()[3]; solid = Image.new("RGB", im.size, (80, 122, 48)); solid.paste(im.convert("RGB"), mask=a.point(lambda v: 255 if v > 90 else 0)); r, g, b = solid.split(); Image.merge("RGBA", (r, g, b, a)).save(os.path.join(out, "Screens", "leaves.png"), optimize=True)


def noise(out, n=1024):
    """Seamless noise in three channels: cloud heaps, fine detail, wide stains (also puddles). Made in the frequency domain, so all edges fit."""
    import numpy as np
    rng = np.random.default_rng(12); fy = np.fft.fftfreq(n)[:, None] * n; fx = np.fft.fftfreq(n)[None, :] * n; f = np.sqrt(fx * fx + fy * fy); f[0, 0] = 1
    def layer(power, lo, hi):
        spec = np.fft.fft2(rng.standard_normal((n, n))) * f ** -power * (f >= lo) * np.exp(-(f / hi) ** 2); a = np.real(np.fft.ifft2(spec)); r = a.ravel().argsort().argsort().reshape(n, n) / (n * n - 1); g = (a - a.mean()) / a.std(); return .5 * r + .5 * np.clip(g * .17 + .5, 0, 1)  # evened out, so a threshold covers a known share
    billow = lambda a: 1 - np.abs(a * 2 - 1); heap = layer(1.75, 3, 400); heap = np.clip(heap * .82 + billow(layer(1.5, 9, 400)) * .18, 0, 1); pic = np.stack([heap, layer(1.1, 6, 420), layer(2.1, 2, 160)], -1)
    Image.fromarray((pic * 255 + .5).astype("uint8"), "RGB").save(os.path.join(out, "Screens", "street_noise.png"))


def door_signs(out):
    """The two faces of the sign beside the door."""
    for name, big, small, bg in (("sign_open", "OPEN", "Come in, we fix things", "#0f6f66"), ("sign_closed", "CLOSED", "Back at 9 in the morning", "#a5402b")):
        im = Image.new("RGB", (1408, 960), bg); d = ImageDraw.Draw(im); d.rounded_rectangle((34, 34, 1374, 926), 60, outline="#f6efe0", width=12)
        for t, y, s, f in ((big, 400, 340 if len(big) < 5 else 300, "Barlow-Bold"), (small, 745, 92, "Barlow-Medium")): q = font(f, s); x0, y0, x1, y1 = q.getbbox(t); d.text((704 - (x0 + x1) / 2, y - (y0 + y1) / 2), t, font=q, fill="#f6efe0")
        im.resize((704, 480), Image.LANCZOS).save(os.path.join(out, "Screens", name + ".jpg"), quality=92)


if __name__ == "__main__":
    for job in (signs, to_let, leaves, noise, door_signs): job(sys.argv[1])
