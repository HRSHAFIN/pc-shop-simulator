"""Printed things on the walls of the back rooms, all on one sheet: the bench chart (true to the game's rules), the notice board, the static
electricity poster and the label of the extinguisher. Usage: service_art.py OUT.jpg   services.py knows where each one is."""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
S = 2; N = 2048
sheet = Image.new("RGB", (N * S, N * S), "#ffffff")
INK, SOFT, TEAL, CORAL, PAPER, DARK = "#1d2428", "#56626a", "#18998e", "#e8694a", "#f5f2ea", "#22292d"


def font(size, bold=True, brand=None):
    f = os.path.join(ROOT, "ArtSource", "fonts", "Barlow-Bold.ttf" if bold else "Barlow-Medium.ttf")
    if brand: f = next(os.path.join(ROOT, "ArtSource", "fonts", "brand", n) for n in sorted(os.listdir(os.path.join(ROOT, "ArtSource", "fonts", "brand"))) if n.lower().startswith(brand.lower()) and n.endswith(".ttf"))
    return ImageFont.truetype(f, int(size * S))


class Page:
    """A picture of its own with coordinates in sheet pixels."""
    def __init__(s, w, h, color): s.im = Image.new("RGB", (w * S, h * S), color); s.d = ImageDraw.Draw(s.im); s.w, s.h = w, h
    def rect(s, x0, y0, x1, y1, fill=None, r=0, line=None, lw=2): s.d.rounded_rectangle((x0 * S, y0 * S, x1 * S, y1 * S), r * S, fill=fill, outline=line, width=int(lw * S) if line else 0)
    def dot(s, x, y, r, fill): s.d.ellipse(((x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S), fill=fill)
    def line(s, pts, w, fill): s.d.line([(x * S, y * S) for x, y in pts], fill=fill, width=int(w * S), joint="curve")
    def poly(s, pts, fill): s.d.polygon([(x * S, y * S) for x, y in pts], fill=fill)
    def text(s, x, y, t, size, fill=INK, bold=True, at="l", gap=0, brand=None):
        """y is the middle of the capitals."""
        f = font(size, bold, brand); w = sum(f.getlength(c) + gap * S for c in t) - gap * S; _, b, _, e = f.getbbox("H")
        px = x * S - (0 if at == "l" else w / 2 if at == "m" else w)
        if gap == 0: s.d.text((px, y * S - (b + e) / 2), t, font=f, fill=fill); return w / S
        for c in t: s.d.text((px, y * S - (b + e) / 2), c, font=f, fill=fill); px += f.getlength(c) + gap * S
        return w / S
    def paste(s, x, y): sheet.paste(s.im, (int(x * S), int(y * S)))


# ---------------------------------------------------------------- the bench chart, 1024 x 1434
p = Page(1024, 1434, PAPER)
p.rect(0, 0, 1024, 142, TEAL); p.text(44, 62, "WHAT FITS WHAT", 88, "#ffffff", gap=2); p.text(46, 116, "Look here before you push.", 30, "#d5f1ec", False)


def title(y, t): p.text(44, y, t, 34, TEAL, gap=3); p.line([(44, y + 26), (980, y + 26)], 2, "#cfcabd")


title(178, "SOCKETS")
for i, (name, cpu, boards, mem, cut) in enumerate((("CV5", "Corvane Cadence 3, 5, 7, 9", "Varnholt B1, B5, Z9", "DDR5", 0), ("OR7", "Orrin Anvil 4, 6, 8 X, 9 X", "Halden A1, A5, A5i, A9", "DDR5", 1), ("CV4", "Corvane Cadence 2 SE", "Varnholt E4", "DDR4", 2))):
    x = 44 + i * 318; y = 226
    p.rect(x, y, x + 120, y + 120, "#bfc3c6", 8); p.rect(x + 8, y + 8, x + 112, y + 112, DARK, 4)
    n = 13
    for a in range(n):
        for b in range(n):
            if 4 <= a <= 8 and 4 <= b <= 8: continue
            if (cut == 0 and a in (0, n - 1) and b in (3, 9)) or (cut == 1 and (a + b < 2 or (a > n - 2 and b < 1))) or (cut == 2 and b == 0 and a in (5, 6, 7)): continue
            p.dot(x + 14 + a * 7.7, y + 14 + b * 7.7, 2.3, "#e2b45c")
    p.poly([(x + 12, y + 108), (x + 12, y + 97), (x + 23, y + 108)], "#f0f0ee")
    p.text(x + 134, y + 28, name, 52); p.text(x + 134, y + 74, mem, 27, CORAL)
    p.text(x, y + 146, cpu, 24, INK, False); p.text(x, y + 176, boards, 24, INK, False)

title(450, "MEMORY")
for i, (name, notch) in enumerate((("DDR4", .555), ("DDR5", .505))):
    x = 44 + i * 318; y = 500
    p.rect(x, y, x + 284, y + 58, "#2f7a4b" if i else "#2a6a86", 3)
    for k in range(8):
        if k != 4 or not i: p.rect(x + 12 + k * 33.5, y + 10, x + 38 + k * 33.5, y + 36, "#15191c", 2)
    for k in range(46):
        cx = x + 10 + k * 5.85
        if abs(cx + 2 - (x + 284 * notch)) > 6: p.rect(cx, y + 47, cx + 3.6, y + 58, "#e2b45c")
    p.rect(x + 284 * notch - 5, y + 46, x + 284 * notch + 5, y + 60, PAPER, 2)
    p.poly([(x + 284 * notch, y + 62), (x + 284 * notch - 8, y + 76), (x + 284 * notch + 8, y + 76)], CORAL)
    p.text(x, y + 88, name, 30)
for i, t in enumerate(("Look at the notch first.", "If it does not go in, stop.", "Two sticks: slots 2 and 4.")): p.text(684, 512 + i * 36, t, 25, INK, False)

title(638, "PLUGS")


def pins(x, y, cols, step=15, split=0, tab=True):
    w = cols * step + 8
    if tab: p.rect(x + w * .36, y - 9, x + w * .64, y + 6, "#15191c", 3)
    p.rect(x, y, x + w, y + 2 * step + 8, "#15191c", 3)
    for a in range(cols):
        for b in range(2):
            cx, cy = x + 4 + (a + .5) * step, y + 4 + (b + .5) * step
            p.rect(cx - 5.4, cy - 5.4, cx + 5.4, cy + 5.4, "#4a5257", 1 if (a + b) % 2 else 4); p.dot(cx, cy, 2.6, "#e2b45c")
    if split: p.line([(x + 4 + split * step, y), (x + 4 + split * step, y + 2 * step + 8)], 2.5, PAPER)
    return w


pins(44, 700, 12, split=10); p.text(44, 766, "24-pin", 28); p.text(44, 796, "board power", 23, SOFT, False)
pins(292, 700, 4, split=2); p.text(292, 766, "8-pin, 4 + 4", 28); p.text(292, 796, "processor power", 23, SOFT, False)
pins(510, 700, 4, split=3); p.text(510, 766, "8-pin, 6 + 2", 28); p.text(510, 796, "graphics card power", 23, SOFT, False)
x, y = 760, 712
p.rect(x, y - 6, x + 64, y + 30, "#15191c", 3)
for a in range(4): p.rect(x + 7 + a * 14, y + 6, x + 15 + a * 14, y + 16, "#e2b45c")
p.rect(x + 12, y - 12, x + 52, y - 4, "#15191c"); p.text(x, 766, "4-pin", 28); p.text(x, 796, "fans, cooler", 23, SOFT, False)
x, y = 44, 846
p.rect(x, y, x + 150, y + 30, "#15191c", 4); p.rect(x + 9, y + 11, x + 141, y + 18, "#e2b45c"); p.rect(x + 134, y + 11, x + 141, y + 25, "#e2b45c")
p.text(x, 904, "SATA power", 28); p.text(x, 934, "wide, with an L", 23, SOFT, False)
x = 292; p.rect(x, y, x + 74, y + 30, "#b3372b", 4); p.rect(x + 9, y + 11, x + 65, y + 18, "#e2b45c"); p.rect(x + 58, y + 11, x + 65, y + 25, "#e2b45c")
p.text(x, 904, "SATA data", 28); p.text(x, 934, "narrow, with an L", 23, SOFT, False)
x = 510
for a in range(5): p.rect(x + a * 17, y, x + 13 + a * 17, y + 13, "#15191c", 2); p.dot(x + 6.5 + a * 17, y + 6.5, 2.6, "#e2b45c"); p.rect(x + a * 17, y + 17, x + 13 + a * 17, y + 30, "#15191c", 2) if a != 4 else None; p.dot(x + 6.5 + a * 17, y + 23.5, 2.6, "#e2b45c") if a != 4 else None
p.text(x, 904, "Front panel", 28); p.text(x, 934, "the power button", 23, SOFT, False)
x = 760; p.rect(x, y + 4, x + 150, y + 26, "#2f7a4b", 2); p.rect(x + 18, y + 7, x + 66, y + 23, "#15191c", 2); p.rect(x + 74, y + 7, x + 112, y + 23, "#15191c", 2); p.rect(x, y + 4, x + 7, y + 26, "#e2b45c"); p.dot(x + 150, y + 15, 6, PAPER); p.rect(x - 1, y + 17, x + 8, y + 20, PAPER)
p.text(x, 904, "M.2 drive", 28); p.text(x, 934, "one small screw", 23, SOFT, False)

title(984, "CODES ON THE BOARD")
rows = (("--", "No power: supply, 24-pin plug, front panel plug"), ("00", "Processor, or its 8-pin plug"), ("55", "Memory: loose, missing or broken"), ("d6", "Graphics card, or its power plug"),
        ("A0", "Too hot: cooler, paste or CPU fan plug"), ("A2", "No system: drive, its plugs, or nothing installed"), ("FF", "All good"))
for i, (c, t) in enumerate(rows):
    y = 1040 + i * 46; p.rect(44, y - 19, 120, y + 19, "#14100f", 4); p.text(82, y, c, 32, "#ff5a3c" if c != "FF" else "#5fe0a0", at="m", gap=3); p.text(142, y, t, 29, INK, False)
p.rect(0, 1368, 1024, 1434, DARK); p.text(512, 1401, "Cooler: carries at least the watts of the processor.   Paste: the size of a pea.", 25, "#e9eef0", False, at="m")
p.paste(0, 0)

# ---------------------------------------------------------------- the label of the extinguisher, 512 x 768
q = Page(512, 768, "#f6f6f3"); q.rect(0, 0, 512, 150, "#1d4f86"); q.text(256, 58, "POWDER", 72, "#ffffff", at="m", gap=4); q.text(256, 118, "6 kg", 44, "#ffffff", False, at="m")
for i, (t, s) in enumerate((("1", "Pull the pin"), ("2", "Aim low, at the base"), ("3", "Squeeze and sweep"))):
    y = 204 + i * 108; q.rect(34, y - 40, 478, y + 46, "#ffffff", 10, "#c9ccca"); q.dot(84, y + 3, 30, "#c3251d"); q.text(84, y + 3, t, 40, "#ffffff", at="m"); q.text(134, y + 3, s, 34, INK, False)
for i, t in enumerate("ABC"): q.rect(60 + i * 136, 530, 180 + i * 136, 636, ("#3f9b4f", "#c3251d", "#2a6fb0")[i], 10); q.text(120 + i * 136, 583, t, 70, "#ffffff", at="m")
q.text(256, 676, "Checked every year", 30, SOFT, False, at="m"); q.text(256, 718, "Not for use on the lunch grill", 24, SOFT, False, at="m"); q.paste(1024, 0)

# ---------------------------------------------------------------- static electricity, 512 x 768
q = Page(512, 768, "#f2c21a"); q.rect(18, 18, 494, 750, None, 20, "#1d2428", 7)
q.poly([(300, 60), (176, 286), (252, 286), (196, 452), (350, 222), (268, 222), (342, 60)], "#1d2428")
q.text(256, 510, "TOUCH METAL", 66, INK, at="m", gap=1); q.text(256, 576, "FIRST", 66, INK, at="m", gap=1)
for i, t in enumerate(("Static kills parts quietly.", "Wear the strap, or touch the", "bare case before any part.")): q.text(256, 636 + i * 34, t, 28, INK, False, at="m")
q.paste(1536, 0)

# ---------------------------------------------------------------- the notice board, 1024 x 640
W, H = 1024, 640; r = np.random.default_rng(3); base = np.ones((H * S, W * S, 3)) * np.array([190, 146, 98.0])
for size, k in ((2, 16), (5, 20), (11, 15), (40, 7)):
    g = r.normal(size=(H * S // size + 2, W * S // size + 2)); g = np.asarray(Image.fromarray(g.astype("float32")).resize((W * S, H * S), Image.BICUBIC)); base += g[..., None] * k * np.array([1, .95, .85])
q = Page(W, H, "#000000"); q.im.paste(Image.fromarray(np.clip(base, 0, 255).astype("uint8"))); q.d = ImageDraw.Draw(q.im); rng = random.Random(8)


def note(w, h, color, draw, x, y, turn, pin="#c3251d"):
    """A sheet of paper, turned a little, with a soft shadow and a pin."""
    n = Page(w, h, color); draw(n); im = n.im.convert("RGBA").rotate(turn, Image.BICUBIC, True); sh = Image.new("RGBA", (im.width + 40 * S, im.height + 40 * S), (0, 0, 0, 0)); a = im.getchannel("A")
    sh.paste((40, 22, 8, 150), (22 * S, 24 * S), a); sh = sh.filter(ImageFilter.GaussianBlur(5 * S)); at = (int(x * S - im.width / 2), int(y * S - im.height / 2))
    q.im.paste(sh, (at[0] - 20 * S, at[1] - 20 * S), sh); q.im.paste(im, at, im)
    px, py = x + math.sin(math.radians(turn)) * (h / 2 - 5) * -1, y - math.cos(math.radians(turn)) * (h / 2 - 5)
    q.dot(px + 3, py + 4, 9, "#5a4128"); q.dot(px, py, 9, pin); q.dot(px - 2.5, py - 3, 3, "#ffffff")


def rota(n):
    n.text(16, 34, "ROTA", 34, TEAL); days = "MO TU WE TH FR SA SU".split()
    for i, d in enumerate(days): n.text(102 + i * 34, 66, d, 17, SOFT, at="m")
    for j, name in enumerate(("Till", "Shelves", "Bench", "Parcels", "Floor")):
        y = 94 + j * 32; n.line([(14, y - 16), (330, y - 16)], 1, "#c9ccca"); n.text(16, y, name, 18, INK, False)
        for i in range(7): n.rect(89 + i * 34, y - 11, 115 + i * 34, y + 11, ("#f0b9a8", "#a9dbd3", "#f3dc9a", "#c7cfd4", "#ffffff")[(i * 2 + j * 3 + (i * j) % 3) % 5], 3)


def vans(n):
    n.text(18, 34, "DELIVERIES", 32, CORAL)
    for i, t in enumerate(("Vans stop at the front.", "Count the cartons, then sign.", "Heavy ones on the lowest shelf.", "Fold the empty boxes!")): n.text(18, 78 + i * 32, t, 22, INK, False)


def menu(n):
    n.rect(0, 0, 230, 64, "#a3281f"); n.text(115, 34, "Nonna Rosa", 34, "#f3ead9", at="m", brand="Pacifico")
    for i, (a, b) in enumerate((("Penne", "8.50"), ("Gnocchi", "9.80"), ("Lasagne", "10.50"), ("Tiramisu", "5.20"))): n.text(18, 96 + i * 34, a, 23, "#4a1c17", False); n.text(212, 96 + i * 34, b, 23, "#4a1c17", False, at="r")
    n.text(115, 244, "Just across the street", 18, "#a3281f", False, at="m")


def post(n):
    pic = Image.open(os.path.join(ROOT, "Game", "Assets", "Textures", "Screens", "wall_dusk.jpg")).convert("RGB").resize((246 * S, 139 * S), Image.LANCZOS); n.im.paste(pic, (8 * S, 8 * S))


def sticky(*lines, size=25): return lambda n: [n.text(n.w / 2, n.h / 2 + 8 + (i - (len(lines) - 1) / 2) * size * 1.25, t, size, "#33302a", False, at="m") for i, t in enumerate(lines)]


note(344, 252, "#fbfaf6", rota, 212, 176, 2.2, "#2a6fb0"); note(330, 206, "#fbfaf6", vans, 222, 470, -1.6); note(230, 268, "#f6ecd8", menu, 512, 196, -2.6, "#3f9b4f"); note(262, 155, "#ffffff", post, 772, 142, 3.4, "#e0a81c")
note(150, 150, "#f9e36b", sticky("Dust filters", "every", "Friday"), 940, 330, -5); note(150, 150, "#f7a8b8", sticky("Who took", "the small", "Phillips?"), 742, 344, 4, "#1d2428"); note(150, 150, "#a8dcf0", sticky("Be kind.", "It is only", "a printer."), 480, 470, 3)
note(214, 158, "#fbfaf6", lambda n: (n.text(107, 36, "FOUND", 32, INK, at="m"), n.text(107, 78, "One USB stick, black.", 19, INK, False, at="m"), n.text(107, 104, "Full of cat pictures.", 19, INK, False, at="m"), n.text(107, 130, "Ask at the counter", 19, CORAL, at="m")), 836, 520, -2.4, "#3f9b4f")
q.paste(1024, 768)

# ---------------------------------------------------------------- rest: plain cork edge and paper white for the backs
Page(1024, 614, "#c08f5d").paste(0, 1434)

# ---------------------------------------------------------------- packing guide, 1024 x 614 at 1024, 1420
q = Page(1024, 614, "#f5f2ea"); q.rect(0, 0, 1024, 104, CORAL); q.text(40, 56, "FIVE STEPS TO A HAPPY PARCEL", 56, "#ffffff", gap=1)
KRAFT, KDARK, KLIGHT = "#c79a63", "#a57b49", "#ddb684"
for i, (t, u) in enumerate((("The right box", "little room to spare"), ("Bubble wrap", "all around"), ("Paper", "fills the gaps"), ("Tape", "along the middle"), ("Label", "flat, on top"))):
    x = 36 + i * 194; cx = x + 88; q.rect(x, 136, x + 176, 560, "#ffffff", 12, "#ddd8cc"); q.dot(x + 30, 168, 20, TEAL); q.text(x + 30, 168, str(i + 1), 26, "#ffffff", at="m")
    b = 352; q.poly([(cx - 62, b - 74), (cx, b - 96), (cx + 62, b - 74), (cx, b - 50)], KLIGHT if i > 2 else "#7a5a35"); q.poly([(cx - 62, b - 74), (cx, b - 50), (cx, b + 30), (cx - 62, b + 4)], KRAFT); q.poly([(cx + 62, b - 74), (cx, b - 50), (cx, b + 30), (cx + 62, b + 4)], KDARK)
    if i < 3: q.poly([(cx - 62, b - 74), (cx, b - 96), (cx - 30, b - 124), (cx - 88, b - 100)], KLIGHT); q.poly([(cx + 62, b - 74), (cx, b - 96), (cx + 30, b - 124), (cx + 88, b - 100)], KLIGHT)
    if i == 0: q.poly([(cx - 26, b - 100), (cx + 4, b - 110), (cx + 32, b - 98), (cx + 2, b - 86)], TEAL); q.poly([(cx - 26, b - 100), (cx + 2, b - 86), (cx + 2, b - 58), (cx - 26, b - 70)], "#127a71"); q.poly([(cx + 32, b - 98), (cx + 2, b - 86), (cx + 2, b - 58), (cx + 32, b - 72)], "#0e635c")
    if i == 1: [q.dot(cx - 34 + k % 5 * 17, b - 78 + k // 5 * 11 - abs(k % 5 - 2) * 3, 7.5, "#cfe6ee") or q.dot(cx - 36 + k % 5 * 17, b - 80 + k // 5 * 11 - abs(k % 5 - 2) * 3, 2.4, "#ffffff") for k in range(10)]
    if i == 2: [q.poly([(cx - 44 + k * 16, b - 84 + (k % 2) * 12), (cx - 28 + k * 16, b - 102 + (k % 3) * 6), (cx - 14 + k * 16, b - 78 + (k % 2) * 8), (cx - 30 + k * 16, b - 64 - abs(k - 2) * 5)], ("#d9c09a", "#e6d2b2", "#cdb087")[k % 3]) for k in range(5)]
    if i > 2: q.poly([(cx - 36, b - 86), (cx - 26, b - 90), (cx + 36, b - 64), (cx + 26, b - 60)], "#efe3c4"); q.poly([(cx + 26, b - 60), (cx + 36, b - 64), (cx + 36, b - 42), (cx + 26, b - 38)], "#e2d3ad")
    if i == 4: q.poly([(cx - 8, b - 88), (cx + 20, b - 78), (cx - 4, b - 68), (cx - 34, b - 78)], "#ffffff"); q.poly([(cx - 4, b - 83), (cx + 8, b - 79), (cx - 5, b - 74), (cx - 18, b - 78)], INK)
    q.text(cx, 434, t, 27, INK, at="m"); q.text(cx, 470, u, 21, SOFT, False, at="m")
q.text(512, 588, "Too large a box costs more postage. Too little padding costs a refund.", 23, SOFT, False, at="m"); q.paste(1024, 1420)
sheet.resize((N, N), Image.LANCZOS).save(sys.argv[1], quality=93)
