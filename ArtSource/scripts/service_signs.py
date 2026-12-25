"""Draws the sheet of small signs for the building: exit, extinguisher, first aid, mains, call point, keypad, staff door, camera notice.
Usage: service_signs.py OUT.png   Cells of 256 pixels; services.py knows where each one is."""
import math, os, sys
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
S = 4  # drawn four times larger, then reduced
im = Image.new("RGB", (1024 * S, 1024 * S), "#f4f4f1"); d = ImageDraw.Draw(im)
GREEN, RED, YELLOW, WHITE, BLACK = "#0b8a57", "#c3251d", "#f2c21a", "#f7f7f4", "#17191b"


def font(size, bold=True): return ImageFont.truetype(os.path.join(ROOT, "ArtSource", "fonts", "Barlow-Bold.ttf" if bold else "Barlow-Medium.ttf"), int(size * S))
def P(x0, y0, pts): return [((x0 + x) * S, (y0 + y) * S) for x, y in pts]
def rect(x0, y0, x1, y1, fill, r=0): d.rounded_rectangle((x0 * S, y0 * S, x1 * S, y1 * S), r * S, fill=fill)
def line(x0, y0, pts, w, fill): d.line(P(x0, y0, pts), fill=fill, width=int(w * S), joint="curve"); [d.ellipse(((x0 + x - w / 2) * S, (y0 + y - w / 2) * S, (x0 + x + w / 2) * S, (y0 + y + w / 2) * S), fill=fill) for x, y in pts]
def dot(x, y, r, fill): d.ellipse(((x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S), fill=fill)
def text(cx, cy, t, size, fill, bold=True, gap=0):
    f = font(size, bold); w = sum(f.getlength(c) + gap * S for c in t) - gap * S; a, b, c, e = f.getbbox("H"); x = cx * S - w / 2
    for ch in t: d.text((x, cy * S - (b + e) / 2), ch, font=f, fill=fill); x += f.getlength(ch) + gap * S


# Exit: a person running through a door towards an arrow (0,0 to 512,256)
rect(0, 0, 512, 256, GREEN)
rect(300, 34, 424, 222, WHITE); rect(312, 46, 412, 222, GREEN); rect(300, 214, 470, 222, WHITE)
dot(306, 70, 17, WHITE)
line(0, 0, [(292, 96), (262, 148)], 30, WHITE)                       # body
line(0, 0, [(262, 150), (296, 172), (288, 212)], 17, WHITE)          # front leg
line(0, 0, [(260, 150), (232, 184), (196, 188)], 17, WHITE)          # back leg
line(0, 0, [(292, 98), (322, 124), (346, 112)], 13, WHITE)           # front arm
line(0, 0, [(286, 98), (246, 100), (228, 130)], 13, WHITE)           # back arm
d.polygon(P(0, 0, [(40, 128), (92, 80), (92, 110), (160, 110), (160, 146), (92, 146), (92, 176)]), fill=WHITE)

# Extinguisher (512,0)
x = 512; rect(x, 0, x + 256, 256, RED); rect(x + 92, 92, x + 150, 226, WHITE, 16); rect(x + 108, 70, x + 134, 96, WHITE, 4); rect(x + 96, 56, x + 160, 70, WHITE, 5)
line(x, 0, [(100, 62), (78, 74), (66, 110), (62, 150)], 11, WHITE); d.polygon(P(x, 0, [(50, 150), (74, 150), (80, 184), (42, 184)]), fill=WHITE)
for fx, fy, k in ((196, 176, 1.0), (206, 150, .55)): d.polygon(P(x, 0, [(fx, fy - 66 * k), (fx + 20 * k, fy - 28 * k), (fx + 27 * k, fy + 10 * k), (fx + 14 * k, fy + 40 * k), (fx - 14 * k, fy + 40 * k), (fx - 27 * k, fy + 10 * k), (fx - 10 * k, fy - 20 * k)]), fill=WHITE)
# First aid (768,0)
x = 768; rect(x, 0, x + 256, 256, GREEN); rect(x + 102, 48, x + 154, 208, WHITE); rect(x + 48, 102, x + 208, 154, WHITE)
# Mains (0,256)
x, y = 0, 256; rect(x, y, x + 256, y + 256, "#d9dad8"); d.polygon(P(x, y, [(128, 26), (236, 214), (20, 214)]), fill=BLACK); d.polygon(P(x, y, [(128, 50), (214, 201), (42, 201)]), fill=YELLOW)
d.polygon(P(x, y, [(142, 86), (106, 146), (130, 146), (112, 190), (154, 130), (130, 130), (150, 86)]), fill=BLACK)
# Call point (256,256)
x = 256; rect(x, y, x + 256, y + 256, RED); rect(x + 40, y + 62, x + 216, y + 210, WHITE, 8); dot(x + 128, y + 136, 34, BLACK); dot(x + 128, y + 136, 22, "#e9e9e5"); text(x + 128, y + 34, "FIRE", 40, WHITE, gap=4)
for s in (-1, 1): d.polygon(P(x, y, [(128 + s * 76, 116), (128 + s * 76, 156), (128 + s * 46, 136)]), fill=BLACK)
text(x + 128, y + 192, "BREAK GLASS", 19, BLACK, gap=1)
# Keypad (512,256)
x = 512; rect(x, y, x + 256, y + 256, "#e7e8e6"); rect(x + 28, y + 20, x + 228, y + 84, "#12251f", 6); text(x + 128, y + 52, "READY  08:30", 27, "#7fe0b4", False, 1)
for i, k in enumerate("123456789*0#"): cx, cy = x + 62 + i % 3 * 66, y + 112 + i // 3 * 38; rect(cx - 24, cy - 14, cx + 24, cy + 14, "#fafaf8", 5); text(cx, cy, k, 21, "#33393d", False)
# Socket face (768,256): two round recesses on a plate 2 : 1 are drawn as one cell each
x = 768; rect(x, y, x + 256, y + 256, "#efefeb"); dot(x + 128, y + 128, 106, "#d5d5d0"); dot(x + 128, y + 128, 98, "#e4e4df"); dot(x + 86, y + 128, 13, BLACK); dot(x + 170, y + 128, 13, BLACK)
rect(x + 116, y + 24, x + 140, y + 44, "#b9a77a", 3); rect(x + 116, y + 212, x + 140, y + 232, "#b9a77a", 3)
# Staff door (0,512 to 1024,768)
rect(0, 512, 1024, 768, "#22292d"); text(512, 640, "STAFF ONLY", 128, "#f0f1ee", gap=16)
# Camera notice (0,768 to 512,1024)
x, y = 0, 768; rect(x, y, x + 512, y + 256, "#1d5c86"); rect(x + 64, y + 84, x + 190, y + 150, WHITE, 10); d.polygon(P(x, y, [(190, 104), (222, 88), (222, 146), (190, 130)]), fill=WHITE); line(x, y, [(126, 150), (126, 190), (84, 190)], 12, WHITE)
text(x + 368, y + 96, "CAMERAS", 50, WHITE, gap=2); text(x + 368, y + 150, "IN USE", 50, WHITE, gap=2)
# Hours of the first aid box and others: a plain label (512,768)
x = 512; rect(x, y, x + 512, y + 256, "#f4f4f1"); text(x + 256, y + 70, "MAIN SWITCH", 52, BLACK, gap=2); text(x + 256, y + 128, "Lighting 1-4   Sockets 5-9", 32, "#4a5155", False); text(x + 256, y + 176, "Workshop 10-12   Door 13", 32, "#4a5155", False)
im.resize((1024, 1024), Image.LANCZOS).save(sys.argv[1])
