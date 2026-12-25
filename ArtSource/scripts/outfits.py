"""Other clothes for the characters: recolours shirts, jackets and trousers in the body textures and keeps folds, seams and patterns.
Writes f001_body_color_1.jpg and _2.jpg next to the original. Usage: outfits.py [name…]"""
import os, sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image, ImageFilter
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")); DIR = os.path.join(ROOT, "Game", "Assets", "People")

# Per person two outfits (top, trousers); a colour, "keep", or "turn N" to rotate the hue by N degrees.
# Marks: long = no skin inside the top (warm colours are cloth), hue a b = only cloth of these hues, dull = only greyish cloth,
# hem = collar and hem are drawn below the top, shoes = light shoes are drawn next to it, box = dark shoes next to it, shirt = no skin at the neck.
KEEP = "keep"
OUTFITS = {
    "f001": ("hem", ("3c8a86", KEEP), ("ddd8cc", "3a3c42")),
    "f004": ("long", ("2b2b2f", "3f536e"), ("64262b", "55565a")),
    "f005": ("long shirt", ("turn 205", KEEP), ("turn 45", "34363c")),
    "f006": ("hem", ("c8573f", KEEP), ("e4e0d6", "3d506b")),
    "f007": ("long", ("8a6641", "33455e"), ("2b3750", KEEP)),
    "f008": ("", ("c0963a", KEEP), ("35486b", "33353b")),
    "f009": ("long", ("45604b", KEEP), ("6d3c4e", KEEP)),
    "f012": ("dull", ("6f7276", KEEP), ("5b3f66", KEEP)),
    "f014": ("dull", ("2c3a5a", "2c3a5a"), ("63666d", "63666d")),
    "f018": ("hem", ("a5475c", KEEP), ("dad6cc", KEEP)),
    "f019": ("dull", ("7c5a45", KEEP), ("385470", "34363c")),
    "f202": ("long", ("3a5474", "3a5474"), ("7c4654", "7c4654")),
    "m001": ("", ("b04a3c", KEEP), ("4c7c9a", "33353b")),
    "m003": ("long", ("4b637c", KEEP), ("7a3d3c", "3a3c42")),
    "m004": ("dull", ("3c4862", KEEP), ("94724c", "4a4038")),
    "m006": ("dull box", ("6a6b45", "4c4a46"), ("70747a", "2f3950")),
    "m007": ("long shoes", ("33353a", "3a3c42"), ("9a7f58", KEEP)),
    "m008": ("dull", ("4a4c51", "4a4c51"), ("5f4d3d", "5f4d3d")),
    "m009": ("long hue 24 60", ("5c7486", KEEP), ("8b4c3c", "34363c")),
    "m010": ("long dull", ("8a5a4c", KEEP), ("4a6078", "33353b")),
    "m011": ("shoes", ("2f7061", KEEP), ("e2ded4", KEEP)),
    "m012": ("long", ("6d86a6", "34425e"), ("a66a56", "4c4e53")),
    "m014": ("", ("e4e4e2", "4c4e53"), ("c79a9c", KEEP)),
    "m017": ("dull box", ("8a3a3a", KEEP), ("5d6d54", "33353b")),
    "m018": ("long", ("9db5cf", KEEP), ("4d525b", "8a7a60")),
    "m019": ("shoes", ("b8883a", KEEP), ("3e3f45", KEEP)),
    "m022": ("long hue 195 260", ("a53434", KEEP), ("2f6a4a", "33353b")),
}

def smooth(a, lo, hi): t = np.clip((a - lo) / (hi - lo), 0, 1); return t * t * (3 - 2 * t)

def hsv(a):
    mx, mn = a.max(2), a.min(2); d = mx - mn + 1e-6
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    h = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    return h % 360, d / (mx + 1e-6), mx

def turn(a, deg):
    """Rotates hues while brightness stays the same."""
    c, s = np.cos(np.radians(deg)), np.sin(np.radians(deg))
    m = np.array([[.299 + .701 * c + .168 * s, .587 - .587 * c + .330 * s, .114 - .114 * c - .497 * s], [.299 - .299 * c - .328 * s, .587 + .413 * c + .035 * s, .114 - .114 * c + .292 * s], [.299 - .3 * c + 1.25 * s, .587 - .588 * c - 1.05 * s, .114 + .886 * c - .203 * s]])
    return np.clip(a @ m.T, 0, 1)

def soft(m, r=1.2): return np.asarray(Image.fromarray((m * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(r)), float) / 255

def paint(a, mask, colour):
    if colour == KEEP: return a
    if colour.startswith("turn"): new = turn(a, float(colour.split()[1]))
    else:
        lum = a @ np.array([.299, .587, .114]); inside = lum[(mask > .6) & (lum > .03)]
        if len(inside) < 500: return a
        mid = np.median(inside)
        if mid < .33: mask = mask * (1 - smooth(lum, .55, .66))  # light trims, shirts and buckles on dark cloth stay
        target = np.array([int(colour[i:i + 2], 16) / 255 for i in (0, 2, 4)])
        # Dark cloth shows strong contrast in numbers but little to the eye; light cloth the other way round.
        power = np.interp(mid, [.06, .2, .5, .85], [.45, .65, .95, 1.35]) * np.interp(target.max(), [.15, .5, .9], [1.15, 1, .72])
        new = target * ((lum + .02) / (mid + .02))[..., None] ** power
        over = np.clip(new.max(2) - .97, 0, None)[..., None]
        new = np.clip(new - over, 0, 1)
    m = mask[..., None]
    return a * (1 - m) + new * m

def make(name):
    marks, *sets = OUTFITS[name]; words = marks.split()
    im = Image.open(f"{DIR}/{name}_body_color.jpg").convert("RGB"); a = np.asarray(im, float) / 255; n = a.shape[0]
    y, x = np.mgrid[0:n, 0:n] / n; side = (x < .325) | (x > .675)
    if name[0] == "f": low = side & (y > .552); high = (~side & (y < .76)) | ((y > .262) & (y < .552))
    else: low = (x < .3) | (x > .7); low &= y < .425; high = ((x > .285) & (x < .715) & (y < .885)) | (((x < .3) | (x > .7)) & (y >= .425) & (y < .83))
    if name == "f202": low = np.zeros_like(low); high = y > .0
    h, s, v = hsv(a)
    skin = smooth(h, 4, 9) * (1 - smooth(h, 34, 40)) * smooth(s, .2, .28) * (1 - smooth(s, .68, .78)) * smooth(v, .42, .5)
    skin = np.asarray(Image.fromarray((skin * 255).astype("uint8")).filter(ImageFilter.MedianFilter(7)), float) / 255
    if "hem" in words: high |= ~side
    if "box" in words: high &= ~(((x < .372) | (x > .628)) & (y > .69) & (x > .285) & (x < .715))
    if "shoes" in words:
        light = ((s < .17) & (v > .34) & (y > .66) & ((x < .44) | (x > .56)) & (x > .27) & (x < .73)).astype("uint8") * 255
        high &= np.asarray(Image.fromarray(light).filter(ImageFilter.MedianFilter(5)).filter(ImageFilter.MaxFilter(9))) < 128
    top = high.astype(float)
    neck = (abs(x - .5) < .09) & (y > .34) & (y < .63) if name[0] == "f" and "shirt" not in words else np.zeros_like(high)
    top *= 1 - skin * (neck if "long" in words else 1)
    if name == "f202": top *= 1 - skin * ((y < .3) & side)
    if "dull" in words: top *= 1 - smooth(s, .42, .58) * smooth(v, .16, .24)
    if "hue" in words: i = words.index("hue"); top *= smooth(h, float(words[i + 1]) - 6, float(words[i + 1])) * (1 - smooth(h, float(words[i + 2]), float(words[i + 2]) + 6)) * smooth(s, .16, .26)
    legs = low * (1 - skin if name in ("f012", "f018") else 1.0)
    for k, (up, down) in enumerate(sets):
        out = paint(paint(a, soft(top), up), soft(legs), down)
        Image.fromarray((out * 255 + .5).astype("uint8")).save(f"{DIR}/{name}_body_color_{k + 1}.jpg", quality=88)
    return name

if __name__ == "__main__":
    names = sys.argv[1:] or list(OUTFITS)
    with ProcessPoolExecutor(8) as ex: print("outfits for", len(list(ex.map(make, names))), "people")
