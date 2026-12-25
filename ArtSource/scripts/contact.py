"""Contact sheet of transparent product photos on a light ground. Usage: contact.py dir out.jpg cols width id..."""
import sys, os, glob
from PIL import Image, ImageDraw
d, out, cols, w = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
names = sys.argv[5:] or [os.path.splitext(os.path.basename(f))[0] for f in sorted(glob.glob(d + "/*.png"))]
s = Image.new("RGB", (cols * w, ((len(names) + cols - 1) // cols) * w), (205, 208, 212)); dr = ImageDraw.Draw(s)
for i, n in enumerate(names):
    im = Image.open(f"{d}/{n}.png").convert("RGBA").resize((w, w), Image.LANCZOS); p = (i % cols * w, i // cols * w)
    s.paste(im, p, im); dr.text((p[0] + 4, p[1] + 2), n, fill=(20, 20, 20))
s.save(out, quality=88)
