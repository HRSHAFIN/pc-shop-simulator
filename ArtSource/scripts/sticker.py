"""Draws the round sticker on boxes of used parts. Usage: sticker.py OUT.png"""
import math, os, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
N, S = 256, 4  # drawn four times larger, then reduced
im = Image.new("RGBA", (N * S, N * S), (240, 118, 24, 0)); d = ImageDraw.Draw(im)
ORANGE, WHITE, DARK = (240, 118, 24, 255), (252, 250, 244, 255), (38, 24, 12, 255)


def font(size): return ImageFont.truetype(os.path.join(ROOT, "ArtSource", "fonts", "Barlow-Bold.ttf"), int(size * S))
def disc(r, fill): c = N / 2; d.ellipse(((c - r) * S, (c - r) * S, (c + r) * S, (c + r) * S), fill=fill)
def ring(t, r, size, fill, top, gap):
    """Writes along a circle, around the top or around the bottom."""
    f = font(size); widths = [f.getlength(ch) / S + gap for ch in t]; a = -sum(widths) / 2
    for ch, w in zip(t, widths):
        turn = (a + w / 2) / r; a += w
        cell = Image.new("RGBA", (int(size * 2 * S),) * 2, (0, 0, 0, 0)); ImageDraw.Draw(cell).text((size * S, size * S), ch, font=f, fill=fill, anchor="mm")
        x, y = (N / 2 + r * math.sin(turn), N / 2 - r * math.cos(turn)) if top else (N / 2 + r * math.sin(turn), N / 2 + r * math.cos(turn))
        cell = cell.rotate(math.degrees(-turn if top else turn), resample=Image.BICUBIC)
        im.alpha_composite(cell, (int(x * S - cell.width / 2), int(y * S - cell.height / 2)))


disc(126, WHITE); disc(117, ORANGE); disc(82, WHITE); disc(78, ORANGE)
d.rounded_rectangle((8 * S, 88 * S, (N - 8) * S, 168 * S), 10 * S, fill=WHITE)
d.text((N / 2 * S, 128 * S), "USED", font=font(88), fill=DARK, anchor="mm")
ring("CHECKED", 99, 25, WHITE, True, 3); ring("20 % OFF", 99, 25, WHITE, False, 3)
im.resize((N, N), Image.LANCZOS).save(sys.argv[1])
