"""Prints the retail boxes: every brand has its own packaging design. Needs Pillow and numpy.
Usage: python box_art.py <photoDir> <outDir> [part count]
Sheet (1024 x 1024): front 768 x 768 top left, side 256 x 768 top right, top 768 x 256 below, underside 256 x 256."""
import json, math, os, sys, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
FONTS = os.path.join(ROOT, "ArtSource", "fonts")
LOGO = {"Tesselax": ("Orbitron", 900), "Orrin": ("Sora", 800), "Corvane": ("Exo2", 800), "Varnholt": ("SairaStencil", 0), "Halden": ("ArchivoBlack", 0), "Nyvane": ("Michroma", 0),
        "Brackwell": ("SpaceGrotesk", 700), "Pellory": ("JosefinSans", 700), "Frostholm": ("Raleway", 800), "Lumeric": ("Outfit", 600), "Quillon": ("Audiowide", 0),
        "Sondry": ("Poppins-SemiBold", 0), "Meridex": ("Comfortaa", 700), "Oakline": ("Nunito", 900)}
rgb = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))
mix = lambda a, b, t: tuple(int(round(x * (1 - t) + y * t)) for x, y in zip(a, b))
lum = lambda c: (c[0] * .3 + c[1] * .59 + c[2] * .11) / 255
WHITE, BLACK = (246, 247, 248), (20, 22, 25)


def font(px, name="Bold"):
    if name in ("Bold", "Medium"): return ImageFont.truetype(f"{FONTS}/Barlow-{name}.ttf", max(6, int(px)))
    file, w = LOGO.get(name, (name, 0)); f = ImageFont.truetype(f"{FONTS}/brand/{file}.ttf", max(6, int(px)))
    if w: f.set_variation_by_axes([w])
    return f


def fit(txt, px, width, name="Bold"):
    f = font(px, name)
    while f.getlength(txt) > width and px > 7: px *= .95; f = font(px, name)
    return f


def facts(p):
    s, c = p["Spec"], p["Category"]; tb = lambda g: f"{g // 1000} TB" if g >= 1000 else f"{g} GB"
    if c == "cpu": return [f'{s["Cores"]} cores', f'{s["Watts"]} W', f'Socket {s["Socket"]}', s["Mem"]]
    if c == "gpu": return [f'{s["Vram"]} GB', f'{s["Watts"]} W', f'{s["LengthMm"]} mm', f'{s["Slots"]} slots']
    if c == "motherboard": return [s["Form"], f'Socket {s["Socket"]}', s["Mem"], f'{s["M2"]} x M.2']
    if c == "ram": return [f'{s["SizeGb"]} GB', s["Mem"], f'{s["Speed"]} MT/s', f'{s["Sticks"]} sticks']
    if c in ("ssd", "hdd"): return [tb(s["SizeGb"]), f'{s["Speed"]} MB/s', "NVMe" if s["Kind"] == "M2" else "SATA", "M.2 2280" if s["Kind"] == "M2" else "2.5 in" if c == "ssd" else "3.5 in"]
    if c == "psu": return [f'{s["Watts"]} W', p["Tagline"].split()[0].strip(","), f'{s["Efficiency"]} % efficient', "Modular" if s["Modular"] else "Fixed cables"]
    if c == "case": return [s["Forms"][0], f'GPU {s["GpuMaxMm"]} mm', f'Cooler {s["CoolerMaxMm"]} mm', f'{s["Fans"]} fan{"s" * (s["Fans"] > 1)} fitted']
    if c == "cooler": return [f'{s["CoolWatts"]} W', f'{s["HeightMm"]} mm high' if s["HeightMm"] else f'{s["RadMm"]} mm radiator', "CV4 CV5 OR7"]
    if c == "paste": return ["8 uses", "4 g", "Non-conductive"]
    if c == "fan": return ["120 mm", "4-pin PWM", f'{s.get("Count", 1)} fan{"s" * (s.get("Count", 1) > 1)}']
    if c == "monitor": return [f'{s["Inches"]} inch', s["Res"], f'{s["Hz"]} Hz', "HDMI + DP"]
    if c == "laptop": return [f'{s["Inches"]} inch', f'{s["SizeGb"]} GB RAM', tb(s["Ssd"]) + " SSD"]
    if c == "desktop": return [f'{s["SizeGb"]} GB RAM', tb(s["Ssd"]) + " SSD", "Ready to use"]
    if c == "mobile": return {"SODIMM": [f'{s.get("SizeGb")} GB', "SO-DIMM", "2 sticks" if s.get("Sticks", 1) == 2 else "1 stick", "5600 MT/s"], "BATTERY": ["60 Wh", "11.4 V", "3 cells", "14 to 16 inch laptops"], "PANEL": ["14 to 16 inch", "16:10", "Matt"], "KEYS": ["87 keys", "With backplate", "For laptops"], "FAN": ["75 W", "Heat pipe", "For laptops"]}[s["Kind"]]
    if c == "chair": return (["Mesh back", "Up to 120 kg", "Seat 42 to 52 cm high"], ["Reclines to 155 degrees", "Up to 130 kg", "Neck and back pillow"], ["Cold foam", "Up to 160 kg", "Arms move four ways"])[p["Look"]["Style"]]
    return [t.strip() for t in p["Tagline"].replace(" with ", ", ").split(",")][:3]


class Art:
    """A drawing surface with helpers; sizes in pixels, u = the shorter side."""
    def __init__(a, w, h, base):
        k = 1400 / max(w, h); a.W, a.H = max(64, int(w * k)), max(64, int(h * k)); a.u = min(a.W, a.H); a.im = Image.new("RGB", (a.W, a.H), base); a.d = ImageDraw.Draw(a.im); a.r = a.W / a.H

    def arr(a, x): a.im = Image.fromarray(np.clip(x, 0, 255).astype(np.uint8)); a.d = ImageDraw.Draw(a.im)
    def np(a): return np.asarray(a.im).astype(float)
    def grid(a): y, x = np.mgrid[0:a.H, 0:a.W].astype(float); return x, y

    def grad(a, c0, c1, angle=90):
        x, y = a.grid(); t = (x / a.W * math.cos(math.radians(angle)) + y / a.H * math.sin(math.radians(angle))); t = (t - t.min()) / (t.max() - t.min()); a.arr(np.array(c0) * (1 - t[..., None]) + np.array(c1) * t[..., None])

    def glow(a, cx, cy, r, c, k=1.0):
        x, y = a.grid(); g = np.exp(-(np.hypot(x - cx, y - cy) / r) ** 2)[..., None] * k; b = a.np(); a.arr(b + (np.array(c) - b) * g)

    def layer(a, fn, blur=0, alpha=1.0):
        l = Image.new("L", (a.W, a.H), 0); fn(ImageDraw.Draw(l)); l = l.filter(ImageFilter.GaussianBlur(blur)) if blur else l; return l.point(lambda v: int(v * alpha))

    def paint(a, c, mask): a.im.paste(c, (0, 0), mask); a.d = ImageDraw.Draw(a.im)

    def photo(a, img, cx, cy, w, h, shadow=.55, mono=None):
        art = img.crop(img.getbbox()); s = min(w * a.W / art.width, h * a.H / art.height); art = art.resize((max(1, int(art.width * s)), max(1, int(art.height * s))), Image.LANCZOS); x, y = int(cx * a.W - art.width / 2), int(cy * a.H - art.height / 2)
        if mono:  # one-colour print
            g = np.asarray(art.convert("L")).astype(float); al = np.asarray(art.getchannel("A")).astype(float) / 255; k = np.clip(1.05 - g / 215, 0, 1); lines = np.asarray(art.convert("L").filter(ImageFilter.FIND_EDGES)).astype(float) / 90
            a.paint(mono, _full(Image.fromarray((np.clip(k * .82 + lines * .3, 0, 1) * al * 255).astype(np.uint8)), a, x, y)); return
        if shadow:
            m = _full(art.getchannel("A"), a, x + int(a.u * .012), y + int(a.u * .035)).filter(ImageFilter.GaussianBlur(a.u * .028)); a.paint((0, 0, 0), m.point(lambda v: int(v * shadow)))
        a.im.paste(art, (x, y), art); a.d = ImageDraw.Draw(a.im)

    def txt(a, x, y, t, px, width, c, name="Bold", anchor="ls", track=0):
        f = fit(t, px * a.u, width * a.W, name); X, Y = x * a.W, y * a.H
        if track:
            tot = sum(f.getlength(ch) + track * f.size for ch in t) - track * f.size
            while tot > width * a.W and f.size > 8: f = font(f.size * .95, name); tot = sum(f.getlength(ch) + track * f.size for ch in t) - track * f.size
            X -= tot * {"l": 0, "m": .5, "r": 1}[anchor[0]]
            for ch in t: a.d.text((X, Y), ch, font=f, fill=c, anchor="l" + anchor[1]); X += f.getlength(ch) + track * f.size
        else: a.d.text((X, Y), t, font=f, fill=c, anchor=anchor)
        return f.size

    def chips(a, x, y, items, px, c, style="box", width=.5, back=None):
        """A row of facts."""
        s = px * a.u
        while True:
            f = font(s, "Bold"); pad = s * .55; ws = [f.getlength(t) + 2 * pad for t in items]; gap = s * .35
            if sum(ws) + gap * (len(ws) - 1) <= width * a.W or s < 8: break
            s *= .95
        X, Y = x * a.W, y * a.H; h = s * 1.75
        for t, w in zip(items, ws):
            if style == "box": a.d.rounded_rectangle([X, Y - h, X + w, Y], h * .18, outline=c, width=max(2, int(s * .08)))
            elif style == "fill": a.d.rounded_rectangle([X, Y - h, X + w, Y], h * .5, fill=back)
            else: a.d.line([X, Y - h, X, Y], fill=c, width=max(2, int(s * .10)))
            a.d.text((X + w / 2, Y - h / 2), t, font=f, fill=c, anchor="mm"); X += w + gap


def _full(mask, a, x, y): m = Image.new("L", (a.W, a.H), 0); m.paste(mask, (x, y)); return m


def spots(a):
    """Common composition for wide, square and tall fronts: photo box, text anchor."""
    if a.r > 1.9: return dict(ph=(.66, .50, .62, .84), tx=.045, tw=.34, model=.60, tag=.74, fact=.93, logo=.17)
    if a.r > 1.3: return dict(ph=(.655, .42, .62, .70), tx=.05, tw=.40, model=.79, tag=.86, fact=.95, logo=.14)
    if a.r > 1.15: return dict(ph=(.68, .38, .50, .58), tx=.06, tw=.52, model=.80, tag=.87, fact=.955, logo=.13)
    if a.r > .85: return dict(ph=(.52, .42, .80, .56), tx=.07, tw=.86, model=.80, tag=.865, fact=.955, logo=.12)
    return dict(ph=(.50, .43, .84, .50), tx=.07, tw=.86, model=.77, tag=.825, fact=.945, logo=.10)


# ---- one front design per brand ----------------------------------------------------------------------------------

def tesselax(a, p, img, acc):
    r = random.Random(p["Id"]); a.grad((13, 15, 18), (26, 29, 34), 20); s = a.u * .155; h = s * .866; L = Image.new("RGB", (a.W, a.H)); L.paste(a.im); d = ImageDraw.Draw(L)
    for j in range(-1, int(a.H / h) + 2):
        for i in range(-1, int(a.W / (s / 2)) + 2):
            x, y = i * s / 2, j * h; up = (i + j) % 2 == 0; t = [(x, y + h), (x + s, y + h), (x + s / 2, y)] if up else [(x, y), (x + s, y), (x + s / 2, y + h)]; k = np.clip((x / a.W - .36) * 1.5 + (.5 - y / a.H) * .35, 0, 1) * r.uniform(.25, 1)
            if k > .05: d.polygon(t, fill=mix((18, 20, 24), mix(acc, (255, 255, 255), .15 * r.random()), k * .95))
    a.im = L.filter(ImageFilter.GaussianBlur(.6)); a.d = ImageDraw.Draw(a.im); q = spots(a); a.photo(img, q["ph"][0], q["ph"][1], q["ph"][2], q["ph"][3], .75)
    a.txt(q["tx"], q["logo"], "TESSELAX", .075, .5, WHITE, "Tesselax", "ls", .08); a.txt(q["tx"], q["model"], p["Model"], .25, q["tw"], WHITE); a.d.rectangle([q["tx"] * a.W, q["model"] * a.H + a.u * .022, q["tx"] * a.W + a.u * .34, q["model"] * a.H + a.u * .034], fill=acc); a.chips(q["tx"], q["fact"], facts(p), .052, WHITE, "box", .62)


def orrin(a, p, img, acc):
    a.grad((250, 250, 251), (222, 226, 231), 60); q = spots(a); cx, cy = q["ph"][0] * a.W + a.u * .10, q["ph"][1] * a.H; R = a.u * .50
    a.paint(acc, a.layer(lambda d: d.ellipse([cx - R, cy - R, cx + R, cy + R], fill=255), 1.2))
    for i in range(1, 7): rr = R * (1.05 + i * .085); a.d.ellipse([cx - rr, cy - rr, cx + rr, cy + rr], outline=mix(acc, (236, 238, 241), .35 + i * .1), width=max(2, int(a.u * .004)))
    a.photo(img, *q["ph"]); a.txt(q["tx"], q["logo"], "orrin", .115, .5, BLACK, "Orrin"); a.txt(q["tx"], q["model"], p["Model"], .19, q["tw"], BLACK); a.txt(q["tx"], q["tag"], p["Tagline"], .058, q["tw"], (90, 95, 102), "Medium"); a.chips(q["tx"], q["fact"], facts(p), .046, BLACK, "line", .72)


def corvane(a, p, img, acc):
    deep = mix(acc, (6, 10, 24), .82); a.grad(mix(acc, (255, 255, 255), .08), deep, 65); q = spots(a); cx, cy = a.W * .56, a.H * .42; x, y = a.grid(); b = a.np(); rr = np.hypot(x - cx, y - cy) / a.u; an = np.arctan2(y - cy, x - cx)
    for i in range(16): ra = .20 + i * .058; w = .0035 + .002 * (i % 3); seg = (np.sin(an * (1 + i % 3) + i * 1.9) > -.2); m = np.clip(1 - np.abs(rr - ra) / w, 0, 1) * seg * (.75 - i * .035); b += m[..., None] * (np.array((255, 255, 255)) - b) * .75
    a.arr(b); a.glow(cx, cy, a.u * .34, mix(acc, (255, 255, 255), .55), .55); a.photo(img, .56, .42, .50, .52, .6); a.txt(.06, .15, "CORVANE", .105, .7, WHITE, "Corvane", "ls", .04); a.txt(.06, .80, p["Model"], .19, .88, WHITE); f = facts(p); a.chips(.06, .94, f[:3], .068, WHITE, "box", .88)


def varnholt(a, p, img, acc):
    a.grad((52, 56, 61), (30, 32, 36), 80)
    def lines(d):
        for i in range(-40, 80): x = i * a.u * .040; d.line([x, a.H, x + a.H * .55, 0], fill=60, width=max(1, int(a.u * .004)))
    a.paint((90, 96, 103), a.layer(lines)); q = spots(a); a.d.polygon([(a.W * .50, 0), (a.W * .66, 0), (a.W * .36, a.H), (a.W * .20, a.H)], fill=acc); a.d.polygon([(a.W * .685, 0), (a.W * .70, 0), (a.W * .40, a.H), (a.W * .385, a.H)], fill=acc)
    a.photo(img, .64, .44, .66, .74, .7); a.txt(.05, .125, "VARNHOLT", .095, .6, WHITE, "Varnholt"); a.d.rectangle([0, a.H * .82, a.W, a.H], fill=(22, 24, 27)); a.d.rectangle([0, a.H * .82, a.W, a.H * .828], fill=acc); a.txt(.05, .935, p["Model"], .115, .42, WHITE); a.chips(.52, .945, facts(p), .040, (200, 206, 212), "line", .44)


def halden(a, p, img, acc):
    a.grad((44, 45, 47), (24, 25, 26), 90); x, y = a.grid(); b = a.np(); b += ((y / a.u * 42) % 1 < .12)[..., None] * 7.0; a.arr(b); a.d.rectangle([0, a.H * .66, a.W, a.H], fill=acc); a.d.rectangle([0, a.H * .645, a.W, a.H * .653], fill=acc); q = spots(a); ink = BLACK if lum(acc) > .42 else WHITE
    a.photo(img, .68, .43, .58, .74, .7); a.txt(.05, .165, "HALDEN", .11, .40, WHITE, "Halden"); a.txt(.05, .86, p["Model"], .17, .40, ink); f = facts(p)[1:4]; a.txt(.05, .945, "  |  ".join(f), .052, .88, ink, "Medium")


def nyvane(a, p, img, acc):
    a.grad((14, 13, 17), (22, 20, 27), 90); r = random.Random(p["Id"]); b = a.np(); x, y = a.grid()
    for i in range(20): cx = a.W * (.30 + .70 * i / 19) + r.uniform(-1, 1) * a.W * .01; w = a.W * r.uniform(.003, .009); k = r.uniform(.35, 1) * (.25 + .75 * i / 19); c = np.array(mix(acc, (255, 255, 255), r.uniform(0, .35))); v = np.clip((y / a.H - r.uniform(-.2, .3)) * 2.2, 0, 1); b += (np.exp(-((x - cx) / w) ** 2) * v * k)[..., None] * c * .9 + (np.exp(-((x - cx) / (w * 9)) ** 2) * v * k)[..., None] * c * .16
    a.arr(b); a.photo(img, .55, .42, .82, .58, .8); a.txt(.05, .16, "NYVANE", .095, .55, WHITE, "Nyvane", "ls", .10); a.txt(.05, .85, p["Model"], .20, .62, WHITE); a.txt(.05, .95, p["Tagline"], .074, .60, mix(acc, (255, 255, 255), .45), "Medium"); a.txt(.95, .95, p["Spec"]["Mem"], .15, .3, mix(acc, (255, 255, 255), .15), "Bold", "rs")


def brackwell(a, p, img, acc):
    a.im.paste((241, 242, 239), (0, 0, a.W, a.H)); f = facts(p); m = a.u * .06; a.d.rounded_rectangle([m, a.H * .20, a.W - m, a.H * .72], a.u * .09, fill=acc); ink = BLACK; c2 = mix(acc, (255, 255, 255), .22)
    for i in range(5): a.d.rounded_rectangle([m + (i + 1) * a.u * .045, a.H * .20 + (i + 1) * a.u * .045, a.W - m - (i + 1) * a.u * .045, a.H * .72 - (i + 1) * a.u * .045], a.u * .07, outline=c2, width=max(2, int(a.u * .006)))
    a.photo(img, .5, .46, .84, .46, .55); a.txt(.06, .135, "brackwell", .115, .8, ink, "Brackwell"); w = p["Model"].rsplit(" ", 2); s = a.txt(.94, .865, f[0], .19, .5, mix(acc, BLACK, .15), "Bold", "rs"); a.txt(.06, .86, w[0], .13, .84 - font(s).getlength(f[0]) / a.W, ink); a.txt(.06, .945, " \u00b7 ".join(f[1:]), .066, .88, (96, 100, 104), "Medium")


def kraft(a):
    r = np.random.default_rng(3); base = np.array((186, 150, 108.)); n = r.normal(0, 1, (a.H // 3 + 1, a.W // 3 + 1)); n = np.asarray(Image.fromarray(n.astype(np.float32)).resize((a.W, a.H), Image.BICUBIC)); x, y = a.grid(); a.arr(base + n[..., None] * 5 + (np.sin(x / a.W * 700) * 1.3)[..., None])


def care(a, spots, Y, s, ink):
    """This way up, fragile, keep dry."""
    w = max(3, int(s * .07))
    for i, X in enumerate(spots):
        X *= a.W; a.d.rectangle([X - s * .45, Y - s, X + s * .45, Y], outline=ink, width=w)
        if i == 0: [a.d.polygon([(X + k * s * .2, Y - s * .85), (X + k * s * .2 - s * .14, Y - s * .55), (X + k * s * .2 + s * .14, Y - s * .55)], fill=ink) or a.d.rectangle([X + k * s * .2 - s * .05, Y - s * .55, X + k * s * .2 + s * .05, Y - s * .2], fill=ink) for k in (-1, 1)]; a.d.line([X - s * .33, Y - s * .13, X + s * .33, Y - s * .13], fill=ink, width=w)
        elif i == 1: a.d.polygon([(X - s * .22, Y - s * .85), (X + s * .22, Y - s * .85), (X + s * .14, Y - s * .5), (X, Y - s * .42), (X - s * .14, Y - s * .5)], fill=ink); a.d.line([X, Y - s * .45, X, Y - s * .15], fill=ink, width=w); a.d.line([X - s * .18, Y - s * .13, X + s * .18, Y - s * .13], fill=ink, width=w)
        else: a.d.pieslice([X - s * .32, Y - s * .85, X + s * .32, Y - s * .2], 180, 360, fill=ink); a.d.line([X, Y - s * .55, X, Y - s * .15], fill=ink, width=w)


def pellory(a, p, img, acc):
    kraft(a); ink = (52, 36, 24)
    if a.r > 2:  # long, low boxes: chairs. A coloured field with the photo at one end, words at the other.
        x0 = a.W * .60; a.d.polygon([(x0 + a.H * .22, 0), (a.W, 0), (a.W, a.H), (x0 - a.H * .22, a.H)], fill=acc); a.d.polygon([(x0 + a.H * .12, 0), (x0 + a.H * .17, 0), (x0 - a.H * .27, a.H), (x0 - a.H * .32, a.H)], fill=acc)
        a.photo(img, .815, .5, .36, .93, .5); a.txt(.035, .25, "PELLORY", .17, .5, ink, "Pellory", "ls", .10); a.txt(.035, .60, p["Model"], .25, .52, ink); a.txt(.035, .755, p["Tagline"], .095, .50, ink, "Medium"); care(a, (.056, .106, .156), a.H * .95, a.u * .125, ink); return
    a.photo(img, .5, .44, .78, .52, 0, ink); a.txt(.5, .125, "PELLORY", .155, .8, ink, "Pellory", "ms", .10); a.txt(.5, .80, p["Model"], .115, .84, ink, "Bold", "ms"); a.txt(.5, .845, p["Tagline"], .050, .84, ink, "Medium", "ms")
    care(a, (.10, .20, .30), a.H * .955, a.u * .10, ink)
    a.txt(.93, .915, facts(p)[0], .085, .4, ink, "Bold", "rs"); a.txt(.93, .952, facts(p)[1], .040, .4, ink, "Medium", "rs"); a.d.rectangle([a.W * .07, a.H * .862, a.W * .93, a.H * .866], fill=ink); a.d.rectangle([a.W * .90, a.H * .03, a.W * .955, a.H * .03 + a.W * .055], fill=acc)


def frostholm(a, p, img, acc):
    a.grad((250, 253, 255), mix(acc, (255, 255, 255), .55), 90); r = random.Random(p["Id"]); xs = np.arange(a.W) / a.W; b = a.np(); _, y = a.grid()
    for k in range(5):
        f = sum(np.abs(np.sin(xs * math.pi * o * (1.3 + .2 * k) + r.uniform(0, 6))) * r.uniform(.4, 1) / o for o in (1, 2, 4, 7)); e = a.H * (.60 + .08 * k) - f * a.H * .10; m = np.clip(y - e[None], 0, 1)[..., None]; c = np.array(mix(mix(acc, (255, 255, 255), .55), mix(acc, (8, 20, 44), .55), k / 4)); b = b * (1 - m) + c * m
    a.arr(b); q = spots(a); a.photo(img, .54, .44 if a.r < 1.5 else .42, .74 if a.r > 1 else .80, .52 if a.r < 1.5 else .56, .45); dark = mix(acc, (6, 16, 36), .78); a.txt(.06, .115, "FROSTHOLM", .080, .42 if a.r > 1.5 else .7, dark, "Frostholm", "ls", .06); a.txt(.06, .845, p["Model"], .15, .88, WHITE); a.txt(.06, .905, p["Tagline"], .060, .88, (226, 238, 247), "Medium"); a.txt(.06, .965, "  |  ".join(facts(p)[:3]), .046, .88, WHITE, "Bold")


def lumeric(a, p, img, acc):
    x, y = a.grid(); t = x / a.W; u_ = y / a.H; c = [np.array(v, float) for v in (mix(acc, (255, 255, 255), .55), (255, 214, 196), (206, 214, 250), mix(acc, (255, 255, 255), .25))]; w = [np.exp(-(((t - cx) * 1.6) ** 2 + ((u_ - cy) * 1.8) ** 2) * 3.2) for cx, cy in ((.1, .1), (.9, .1), (.2, .8), (.95, .75))]; s = sum(w); a.arr(sum(k[..., None] * v for k, v in zip(w, c)) / s[..., None]); a.d.rectangle([0, a.H * .78, a.W, a.H], fill=(252, 252, 253))
    a.photo(img, .56, .455, .74, .68, .4); a.txt(.045, .13, "lumeric", .11, .4, BLACK, "Lumeric"); a.txt(.045, .895, p["Model"], .098, .42, BLACK); a.txt(.045, .955, p["Tagline"], .050, .44, (98, 103, 110), "Medium"); a.chips(.52, .935, facts(p), .046, BLACK, "line", .44)


def quillon(a, p, img, acc):
    a.grad((20, 20, 24), (9, 9, 11), 90); m = a.u * .15; rect = [a.W * .05 + m * .2, a.H * .18, a.W * .95 - m * .2, a.H * .72]; ring = lambda d, w=.010: d.rounded_rectangle(rect, a.u * .09, outline=255, width=max(2, int(a.u * w)))
    a.paint(acc, a.layer(lambda d: ring(d, .03), a.u * .045, 1.0)); a.paint(mix(acc, (255, 255, 255), .55), a.layer(ring, 1)); a.photo(img, .5, .45, .80, .62 if a.r < 1.9 else .76, .8); wide = a.r > 1.9
    a.txt(.045, .15 if not wide else .16, "QUILLON", .078 if not wide else .095, .5, WHITE, "Quillon"); a.txt(.045, .87 if not wide else .92, p["Model"], .125 if not wide else .16, .88 if not wide else .5, WHITE)
    if wide: a.txt(.955, .92, p["Tagline"], .085, .44, mix(acc, (255, 255, 255), .4), "Medium", "rs")
    else: a.txt(.045, .945, p["Tagline"], .066, .88, mix(acc, (255, 255, 255), .4), "Medium")


def sondry(a, p, img, acc):
    a.grad(mix(acc, (255, 255, 255), .10), mix(acc, (30, 12, 6), .30), 70); r = random.Random(p["Id"]); n = 46; w = a.W / n
    for i in range(n): h = a.H * (.10 + .46 * abs(math.sin(i * .37 + r.uniform(0, .9)) * math.sin(i / n * math.pi))); a.d.rounded_rectangle([i * w + w * .22, a.H * .47 - h / 2, i * w + w * .78, a.H * .47 + h / 2], w * .28, fill=mix(acc, (255, 255, 255), .28))
    a.photo(img, .5, .47, .82, .58, .6); a.txt(.07, .125, "sondry", .13, .7, WHITE, "Sondry"); a.txt(.07, .885, p["Model"], .13, .86, WHITE); a.txt(.07, .945, p["Tagline"], .066, .86, mix(acc, (255, 255, 255), .82), "Medium")


def meridex(a, p, img, acc):
    a.im.paste((250, 251, 250), (0, 0, a.W, a.H)); cx, cy = a.W * .04, a.H * .98; R0 = math.hypot(a.W, a.H)
    for i in range(12, 0, -1): R = R0 * i / 12; a.d.ellipse([cx - R, cy - R, cx + R, cy + R], fill=mix((250, 251, 250), acc, .08 + .85 * (1 - i / 12) ** 1.1))
    a.photo(img, .56, .42, .74, .62 if a.r > .85 else .5, .45); a.txt(.06, .125, "meridex", .105, .6, BLACK, "Meridex"); t = BLACK if lum(acc) > .5 else WHITE; a.d.rectangle([0, a.H * .795, a.W, a.H], fill=mix(acc, BLACK, .18)); a.txt(.06, .89, p["Model"], .115, .88, WHITE); a.txt(.06, .955, p["Tagline"], .062, .88, (226, 240, 233), "Medium")


def oakline(a, p, img, acc):
    a.grad(mix(acc, (255, 255, 255), .06), mix(acc, (0, 0, 0), .10), 90); tall = a.r < .95; y0 = .70 if tall else .72; a.d.ellipse([a.W * .5 - a.u * .42, a.H * .42 - a.u * .42, a.W * .5 + a.u * .42, a.H * .42 + a.u * .42], fill=mix(acc, (255, 255, 255), .20)); a.d.rectangle([0, a.H * y0, a.W, a.H], fill=(249, 248, 244)); a.photo(img, .5, .43, .80, .46, .45)
    if tall: s = a.u; a.d.rounded_rectangle([a.W * .5 - s * .15, a.H * .035, a.W * .5 + s * .15, a.H * .035 + s * .050], s * .025, fill=(26, 26, 28)); a.d.ellipse([a.W * .5 - s * .045, a.H * .035 - s * .02, a.W * .5 + s * .045, a.H * .035 + s * .07], fill=(26, 26, 28))
    if tall: a.txt(.07, y0 + .065, "oakline", .085, .6, mix(acc, BLACK, .25), "Oakline"); a.txt(.07, y0 + .165, p["Model"], .115, .86, BLACK)
    else: a.txt(.93, y0 + .15, "oakline", .100, .36, mix(acc, BLACK, .25), "Oakline", "rs"); a.txt(.07, y0 + .145, p["Model"], .115, .50, BLACK)
    a.txt(.07, y0 + .235, p["Tagline"], .064, .86, (100, 100, 100), "Medium")


FRONT = {"Tesselax": tesselax, "Orrin": orrin, "Corvane": corvane, "Varnholt": varnholt, "Halden": halden, "Nyvane": nyvane, "Brackwell": brackwell, "Pellory": pellory, "Frostholm": frostholm, "Lumeric": lumeric, "Quillon": quillon, "Sondry": sondry, "Meridex": meridex, "Oakline": oakline}
SIDE = {"Tesselax": (20, 22, 26), "Orrin": (240, 241, 243), "Corvane": None, "Varnholt": (38, 41, 45), "Halden": (32, 33, 35), "Nyvane": (18, 17, 22), "Brackwell": (241, 242, 239), "Pellory": (186, 150, 108), "Frostholm": (240, 247, 252), "Lumeric": (250, 250, 251), "Quillon": (16, 16, 19), "Sondry": None, "Meridex": (250, 251, 250), "Oakline": None}
NAMES = {"Orrin": "orrin", "Brackwell": "brackwell", "Lumeric": "lumeric", "Sondry": "sondry", "Meridex": "meridex", "Oakline": "oakline"}


def barcode(d, x, y, w, h, seed):
    r = random.Random(seed); d.rectangle([x, y, x + w, y + h], fill=(252, 252, 250)); n = 95; m = w * .08; u = (w - 2 * m) / n; i = 0
    while i < n: k = r.choice([1, 1, 2, 3]); g = r.choice([1, 1, 2]); d.rectangle([x + m + i * u, y + h * .10, x + m + min(n, i + k) * u - .5, y + h * .74], fill=(16, 16, 16)); i += k + g
    d.text((x + w / 2, y + h * .87), " ".join(str(r.randint(0, 9)) for _ in range(12)), font=font(h * .17, "Medium"), fill=(20, 20, 20), anchor="mm")


def side(p, w, h, acc):
    """Side panel, read with the box standing: name along the height, facts, barcode at the foot."""
    paper = SIDE[p["Brand"]] or mix(acc, (0, 0, 0), .12); a = Art(w, h, paper); ink = WHITE if lum(paper) < .55 else BLACK; soft = mix(ink, paper, .35)
    if p["Brand"] == "Pellory": ink = soft = (52, 36, 24)
    if p["Category"] == "chair":  # long and low
        a.d.rectangle([0, 0, a.W, a.H * .03], fill=acc); a.txt(.05, .27, "PELLORY", .15, .5, ink, "Pellory", "ls", .10); a.txt(.05, .47, p["Model"], .17, .455, ink); care(a, (.075, .160, .245), a.H * .93, a.u * .16, ink); barcode(a.d, a.W * .66, a.H * .60, a.W * .29, a.H * .33, p["Id"])
        for i, t in enumerate(facts(p)): a.d.rectangle([a.W * .54, a.H * (.155 + i * .125), a.W * .547, a.H * (.235 + i * .125)], fill=acc); a.txt(.565, .23 + i * .125, t, .095, .41, ink, "Medium")
    elif a.r > .62:  # wide side: text level
        a.d.rectangle([0, 0, a.W, a.H * .016], fill=acc); a.txt(.07, .13, NAMES.get(p["Brand"], p["Brand"].upper()), .13, .86, ink, p["Brand"]); a.txt(.07, .25, p["Model"], .12, .86, ink)
        for i, t in enumerate(facts(p)): a.d.rectangle([a.W * .07, a.H * (.345 + i * .085), a.W * .07 + a.u * .012, a.H * (.395 + i * .085)], fill=acc if lum(acc) != lum(paper) else ink); a.txt(.12, .385 + i * .085, t, .078, .8, soft, "Medium")
        bw = min(a.W * .60, a.u * .62); barcode(a.d, a.W * .07, a.H * .95 - bw * .45, bw, bw * .45, p["Id"])
    else:  # narrow side: text runs up the box
        t = Art(h, w, paper); t.d.rectangle([0, t.H * .93, t.W, t.H], fill=acc if paper != acc else ink); bw = min(t.W * .22, t.H * 1.05); x0 = bw + t.H * .32; x1 = t.W - t.H * .22; room = x1 - x0; name = NAMES.get(p["Brand"], p["Brand"].upper()); info = "  \u00b7  ".join(facts(p)[:3])
        t.d.text((x0, t.H * .31), name, font=fit(name, t.H * .34, room * .44, p["Brand"]), fill=ink, anchor="lm"); t.d.text((x0, t.H * .68), info, font=fit(info, t.H * .19, room * .47, "Medium"), fill=soft, anchor="lm"); t.d.text((x1, t.H * .47), p["Model"], font=fit(p["Model"], t.H * .42, room * .47), fill=ink, anchor="rm"); barcode(t.d, t.H * .16, t.H * .14, bw, min(t.H * .70, bw * .60), p["Id"]); return t.im.rotate(90, expand=True)
    return a.im


def top(p, w, d, acc, img=None):
    paper = SIDE[p["Brand"]] or acc; a = Art(w, d, paper); ink = WHITE if lum(paper) < .55 else BLACK
    if p["Category"] == "chair":  # the largest side of the box
        kraft(a); a.d.ellipse([a.W * .58, a.H * .5 - a.W * .19, a.W * .96, a.H * .5 + a.W * .19], fill=acc); a.photo(img, .77, .5, .40, .93, .5); a.d.rectangle([0, a.H * .485, a.W * .035, a.H * .515], fill=(170, 134, 92))
        a.txt(.06, .24, "PELLORY", .11, .5, (52, 36, 24), "Pellory", "ls", .10); a.txt(.06, .72, p["Model"], .15, .5, (52, 36, 24)); a.txt(.06, .81, p["Tagline"], .055, .48, (52, 36, 24), "Medium"); return a.im
    if p["Brand"] == "Pellory": ink = (52, 36, 24); a.d.rectangle([0, a.H * .44, a.W, a.H * .56], fill=(170, 134, 92))
    else: a.d.rectangle([0, a.H * .90, a.W, a.H], fill=acc if paper != acc else mix(acc, (0, 0, 0), .25))
    room = a.W - a.H * .44 - min(a.W * .06, a.H * .3); name = NAMES.get(p["Brand"], p["Brand"].upper()); f = fit(name, a.H * .34, room * .5, p["Brand"])  # both names share the line
    a.d.text((a.H * .22, a.H * .46), name, font=f, fill=ink, anchor="lm"); a.d.text((a.W - a.H * .22, a.H * .46), p["Model"], font=fit(p["Model"], a.H * .36, room - f.getlength(name)), fill=ink, anchor="rm"); return a.im


if __name__ == "__main__":
    photos, out = sys.argv[1:3]; part, count = (int(sys.argv[3]), int(sys.argv[4])) if len(sys.argv) > 4 else (0, 1); os.makedirs(out, exist_ok=True)
    for i, p in enumerate(json.load(open(os.path.join(ROOT, "Game", "Data", "products.json"), encoding="utf8"))):
        if i % count != part or not os.path.exists(f'{photos}/{p["Id"]}.png'): continue  # only the products that were photographed
        w, h, dep = p["BoxSizeCm"]; acc = rgb(p["AccentHex"]); img = Image.open(f'{photos}/{p["Id"]}.png').convert("RGBA"); a = Art(w, h, (128, 128, 128)); FRONT[p["Brand"]](a, p, img, acc)
        s = Image.new("RGB", (1024, 1024), SIDE[p["Brand"]] or mix(acc, (0, 0, 0), .12)); s.paste(a.im.resize((768, 768), Image.LANCZOS), (0, 0)); s.paste(side(p, dep, h, acc).resize((256, 768), Image.LANCZOS), (768, 0)); s.paste(top(p, w, dep, acc, img).resize((768, 256), Image.LANCZOS), (0, 768)); s.save(f'{out}/box_{p["Id"]}.jpg', quality=93, subsampling=0); im = img.crop(img.getbbox()); k = 248 / max(im.size); im = im.resize((max(1, int(im.width * k)), max(1, int(im.height * k))), Image.LANCZOS); c = Image.new('RGBA', (256, 256), (0, 0, 0, 0)); c.paste(im, ((256 - im.width) // 2, (256 - im.height) // 2)); os.makedirs(out + '/../Photos', exist_ok=True); c.save(f'{out}/../Photos/{p["Id"]}.webp', quality=88)
