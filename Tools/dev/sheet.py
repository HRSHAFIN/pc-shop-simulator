"""Joins screenshots into one picture for review. Usage: sheet.py dir out.jpg cols width name..."""
import sys
from PIL import Image
d, out, cols, w, names = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]), sys.argv[5:]
if not names: sys.exit(0)
ims = [Image.open(f"{d}/{n}.png").convert("RGB") for n in names]
h = round(w * ims[0].height / ims[0].width)
sheet = Image.new("RGB", (cols * w, ((len(ims) + cols - 1) // cols) * h))
for i, im in enumerate(ims): sheet.paste(im.resize((w, h), Image.LANCZOS), (i % cols * w, i // cols * h))
sheet.save(out, quality=90)
