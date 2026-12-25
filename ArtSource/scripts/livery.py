"""Pictures that are not product boxes: van livery and shop signs. Usage: livery.py <outDir>"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from box_art import *
out = sys.argv[1]; TEAL, CORAL, INK = (24, 153, 142), (255, 122, 89), (22, 28, 32)
a = Art(280, 113, (232, 233, 232)); W, H = a.W, a.H
a.d.polygon([(0, H * .78), (W * .62, H * .78), (W, H * .30), (W, H), (0, H)], fill=TEAL); a.d.polygon([(0, H * .72), (W * .60, H * .72), (W, H * .215), (W, H * .30), (W * .62, H * .78), (0, H * .78)], fill=CORAL)
a.txt(.05, .40, "CITYPARTS", .30, .9, INK, "ArchivoBlack"); a.txt(.052, .60, "PC parts. Delivered before noon.", .115, .8, (90, 98, 102), "Medium"); a.txt(.05, .93, "cityparts.example", .10, .5, WHITE, "Bold")
a.im.resize((1400, 565), Image.LANCZOS).save(f"{out}/van_livery.jpg", quality=92); 
# The parcel service: a kestrel's wing in three stripes.
RED, CREAM, DARK = (170, 20, 26), (244, 236, 222), (112, 10, 16)
a = Art(280, 113, RED); W, H = a.W, a.H
for i, c in enumerate((CREAM, (236, 178, 74), CREAM)): y = H * (.60 + i * .115); a.d.polygon([(W * (.50 + i * .075), y), (W, y - H * .40), (W, y - H * .40 + H * .062), (W * (.52 + i * .075), y + H * .058)], fill=c)
a.d.rectangle([0, H * .93, W, H], fill=DARK)
a.txt(.05, .34, "KESTREL", .28, .75, CREAM, "Corvane"); a.txt(.052, .54, "PARCEL SERVICE", .115, .5, (236, 178, 74), "Bold"); a.txt(.052, .80, "Your door, tomorrow.", .115, .5, CREAM, "Medium")
a.im.resize((1400, 565), Image.LANCZOS).save(f"{out}/van_livery2.jpg", quality=92); print("liveries written")
