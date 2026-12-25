"""Shows printed boxes at their true proportions. Usage: box_sheet.py dir out.jpg cols cell id-prefix..."""
import sys, json, os
from PIL import Image
d, out, cols, c = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]); want = sys.argv[5:]
P = [p for p in json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Game", "Data", "products.json"), encoding="utf8")) if any(p["Id"].startswith(w) for w in want)]
s = Image.new("RGB", (cols * c, ((len(P) + cols - 1) // cols) * c), (120, 124, 130))
for i, p in enumerate(P):
    im = Image.open(f'{d}/box_{p["Id"]}.jpg'); w, h, dp = p["BoxSizeCm"]; k = (c - 14) / max(w + dp, h); fr = im.crop((0, 0, 768, 768)).resize((int(w * k), int(h * k)), Image.LANCZOS); sd = im.crop((768, 0, 1024, 768)).resize((int(dp * k), int(h * k)), Image.LANCZOS)
    x = i % cols * c + (c - int((w + dp) * k)) // 2; y = i // cols * c + (c - int(h * k)) // 2; s.paste(fr, (x, y)); s.paste(sd, (x + fr.width + 2, y))
s.save(out, quality=88)
