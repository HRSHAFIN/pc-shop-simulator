"""Wall posters and product films for the shop. Usage: posters.py <photoDir> <outDir>"""
import sys, os, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from box_art import *
photos, out = sys.argv[1:3]; os.makedirs(out, exist_ok=True)
pic = lambda i: Image.open(f"{photos}/{i}.png").convert("RGBA")
TEAL, CORAL, CREAM, INK = (24, 153, 142), (255, 122, 89), (244, 238, 226), (22, 28, 32)


def save(a, name, w, h): a.im.resize((w, h), Image.LANCZOS).save(f"{out}/{name}.jpg", quality=92)


a = Art(70, 100, CREAM); cx, cy = a.W * .5, a.H * .43
for i in range(28): t = i / 28 * 2 * math.pi; a.d.polygon([(cx, cy), (cx + math.cos(t) * a.H, cy + math.sin(t) * a.H), (cx + math.cos(t + .112) * a.H, cy + math.sin(t + .112) * a.H)], fill=(238, 222, 196))
a.d.ellipse([cx - a.u * .40, cy - a.u * .40, cx + a.u * .40, cy + a.u * .40], fill=TEAL); a.photo(pic("case-pellory-view"), .50, .43, .52, .44, .45); a.photo(pic("gpu-tesselax-tx70"), .24, .27, .40, .16, .4); a.photo(pic("cooler-frostholm-t1"), .80, .27, .24, .15, .4); a.photo(pic("ram-nyvane-32g"), .80, .60, .34, .12, .4); a.photo(pic("cpu-corvane-c9"), .20, .61, .18, .11, .4)
a.txt(.5, .815, "BUILD SOMETHING", .118, .88, INK, "Bold", "ms"); a.txt(.5, .915, "GREAT", .175, .88, CORAL, "ArchivoBlack", "ms"); a.txt(.5, .96, "Your parts. Your rules. We help.", .042, .8, (96, 100, 100), "Medium", "ms"); save(a, "poster1", 720, 1024)
a = Art(70, 100, (8, 16, 34)); a.grad((18, 40, 82), (246, 150, 108), 90); xs = np.arange(a.W) / a.W; b = a.np(); _, y = a.grid(); r = random.Random(4)
for k in range(6):
    f = sum(np.abs(np.sin(xs * math.pi * o * 1.4 + r.uniform(0, 6))) * r.uniform(.5, 1) / o for o in (1, 2, 4, 8, 13)); e = a.H * (.50 + .085 * k) - f * a.H * .13 * (1 - k * .08); m = np.clip(y - e[None], 0, 1)[..., None]; c = np.array(mix((150, 118, 150), (12, 20, 44), k / 5)); b = b * (1 - m) + c * m
a.arr(b); a.glow(a.W * .5, a.H * .40, a.u * .42, (255, 226, 196), .55); a.photo(pic("cooler-frostholm-t2"), .5, .43, .66, .40, .55); a.txt(.5, .13, "STAY COOL", .165, .86, WHITE, "Bold", "ms"); a.txt(.5, .18, "UNDER PRESSURE", .070, .86, (255, 214, 186), "Bold", "ms", .12); a.txt(.5, .94, "FROSTHOLM", .060, .7, WHITE, "Frostholm", "ms", .10); save(a, "poster2", 720, 1024)
a = Art(70, 100, (26, 34, 40)); a.grad((30, 40, 47), (18, 24, 29), 90); items = [("cpu-orrin-a8", "Processor", "does the thinking"), ("motherboard-varnholt-z9", "Motherboard", "connects it all"), ("ram-nyvane-32", "Memory", "holds what you use now"), ("gpu-tesselax-tx90", "Graphics card", "draws the picture"), ("ssd-brackwell-4t", "SSD", "keeps your files"), ("psu-halden-1000", "Power supply", "feeds everything"), ("cooler-frostholm-t1", "CPU cooler", "keeps it calm"), ("fan-frostholm-f1", "Fan", "moves the air"), ("case-pellory-flow", "Case", "holds it together")]
a.txt(.5, .105, "KNOW YOUR PARTS", .100, .88, WHITE, "Bold", "ms"); a.d.rectangle([a.W * .40, a.H * .125, a.W * .60, a.H * .129], fill=CORAL)
for i, (n, t, w) in enumerate(items):
    x, y_ = .06 + (i % 3) * .30, .155 + (i // 3) * .272; a.d.rounded_rectangle([a.W * x, a.H * y_, a.W * (x + .28), a.H * (y_ + .255)], a.u * .02, fill=(40, 52, 60)); a.photo(pic(n), x + .14, y_ + .095, .23, .15, .4); a.txt(x + .14, y_ + .212, t, .040, .26, WHITE, "Bold", "ms"); a.txt(x + .14, y_ + .240, w, .026, .26, (150, 190, 186), "Medium", "ms")
save(a, "poster3", 720, 1024)
for i, (n, brand, line, c0, c1) in enumerate((("gpu-tesselax-tx90", "Tesselax", "TX-90. Every frame counts.", (14, 16, 20), (150, 98, 14)), ("monitor-lumeric-34", "Lumeric", "Arc 34. See the whole story.", (250, 206, 176), (106, 92, 190)), ("headset-sondry-h7", "Sondry", "Echo H7. Hear them first.", (224, 96, 40), (70, 20, 10)), ("keyboard-quillon-k9", "Quillon", "Atelier 65. Made to be typed on.", (40, 38, 36), (150, 118, 66)), ("case-pellory-view", "Pellory", "Gallery. Show your work.", (226, 224, 218), (120, 92, 190)))):
    a = Art(16, 9, c0); a.grad(c0, c1, 25); a.glow(a.W * .66, a.H * .5, a.u * .6, mix(c1, (255, 255, 255), .5), .5); a.photo(pic(n), .66, .52, .56, .80, .6); k = WHITE if lum(c0) < .55 else INK; a.txt(.06, .20, NAMES.get(brand, brand.upper()), .11, .4, k, brand); t = line.split(". ", 1); a.txt(.06, .70, t[0] + ".", .15, .40, k); a.txt(.06, .80, t[1], .062, .40, mix(k, c0, .2), "Medium"); save(a, f"promo{i + 1}", 1024, 576)
print("posters written")
