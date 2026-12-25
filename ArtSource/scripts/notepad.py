"""Draws the top page of the notepad that lies on the service counter and the office desk: a printed form, filled in by hand.
Usage (inside ArtSource/scripts): ../../Tools/pyenv/Scripts/python notepad.py"""
import json, math, os, random
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."); OUT = os.path.join(ROOT, "Game", "Assets", "Textures", "Props")
W, H, S = 1024, 1456, 2  # drawn twice as large
K = W * S / 148          # dots per millimetre
font = lambda mm, w="Medium": ImageFont.truetype(os.path.join(ROOT, "Game", "Assets", "Fonts", f"Barlow-{w}.ttf"), int(mm * K))

# Letters as strokes: x to the right, y up, height of a small letter = 1.
A = {
    "a": [(.55, .85), (.25, 1), (0, .45), (.2, 0), (.5, .5), (.56, .95), (.55, .15), (.8, .1)], "b": [(0, .1), (.3, 1.9), (.12, 2), (.08, .2), (.35, 0), (.55, .5), (.3, .9), (.7, .8)], "c": [(.10, .92), (.34, 1.02), (.50, .84), (.36, .98), (.16, .92), (0, .45), (.25, 0), (.62, .2)],
    "d": [(.5, .85), (.2, 1), (0, .4), (.2, 0), (.5, .5), (.62, 2.1), (.55, .15), (.8, .1)], "e": [(0, .4), (.42, .65), (.25, 1), (.02, .5), (.22, 0), (.6, .2)], "f": [(0, .1), (.4, 1.7), (.25, 2.1), (.12, 1), (.05, -.8), (.2, -.6), (.2, .3), (.55, .4)],
    "g": [(.5, .85), (.2, 1), (0, .45), (.2, 0), (.5, .6), (.52, -.6), (.2, -.95), (.1, -.5), (.75, .2)], "h": [(0, .1), (.3, 1.9), (.12, 2), (.06, 0), (.25, .9), (.45, .85), (.45, .05), (.75, .15)], "i": [(0, .2), (.2, 1), (.18, .1), (.42, .2)],
    "k": [(0, .1), (.3, 1.9), (.12, 2), (.06, 0), (.2, .7), (.5, .95), (.2, .5), (.5, 0), (.75, .2)], "l": [(0, .1), (.35, 1.8), (.18, 2.05), (.1, .3), (.25, 0), (.5, .2)], "m": [(0, .8), (.1, .95), (.1, 0), (.28, .95), (.4, .8), (.4, 0), (.58, .95), (.72, .8), (.72, .08), (.95, .15)],
    "n": [(0, .8), (.1, .95), (.1, 0), (.3, .95), (.46, .8), (.46, .08), (.72, .15)], "o": [(.35, 1), (.05, .7), (.1, .1), (.42, .1), (.5, .7), (.3, 1), (.75, .85)], "p": [(0, .7), (.12, 1), (.05, -.9), (.12, .6), (.38, 1), (.52, .5), (.2, .05), (.7, .15)],
    "r": [(0, .7), (.12, 1), (.12, .05), (.2, .7), (.45, .95), (.6, .75)], "s": [(0, .2), (.35, 1), (.15, .75), (.42, .25), (.1, 0), (.62, .15)], "t": [(0, .2), (.22, 1.7), (.18, .15), (.45, .15)], "u": [(0, .9), (.05, .15), (.3, .05), (.48, .9), (.48, .1), (.75, .15)],
    "v": [(0, .9), (.2, 0), (.45, .95), (.7, .85)], "w": [(0, .9), (.12, 0), (.32, .7), (.5, 0), (.7, .95), (.9, .85)], "x": [(0, .9), (.45, 0), (.25, .45), (.5, .95), (0, 0), (.6, .1)], "y": [(0, .9), (.1, .15), (.45, .9), (.3, -.8), (.05, -.7), (.7, .2)], "z": [(0, .9), (.45, .95), (.02, .05), (.30, .10), (.65, .2)],
    "0": [(.3, 1.6), (0, .8), (.2, 0), (.5, .7), (.3, 1.6)], "1": [(0, 1.2), (.2, 1.6), (.2, 0)], "2": [(0, 1.3), (.3, 1.6), (.4, 1.1), (0, 0), (.5, .05)], "3": [(0, 1.5), (.4, 1.4), (.15, .85), (.45, .4), (0, 0)], "4": [(.3, 1.6), (0, .6), (.5, .6), (.35, 1), (.32, 0)],
    "5": [(.45, 1.6), (.05, 1.55), (.05, .9), (.45, .6), (.05, 0)], "6": [(.4, 1.6), (.05, .7), (.2, 0), (.45, .4), (.08, .6)], "7": [(0, 1.5), (.45, 1.55), (.15, 0)], "8": [(.4, 1.4), (.05, 1.3), (.42, .4), (.15, 0), (.05, .4), (.4, 1.4)], "9": [(.42, 1.3), (.1, 1.5), (.08, .9), (.42, 1.2), (.35, 0)],
    ",": [(0, .1), (-.06, -.25)], ".": [(0, .05), (.03, .02)], "-": [(0, .6), (.35, .62)],
}


def smooth(p, n=7):
    q = [p[0]] + p + [p[-1]]; out = []
    for a, b, c, d in zip(q, q[1:], q[2:], q[3:]):
        for i in range(n):
            t = i / n; out.append(tuple(.5 * (2 * b[k] + (c[k] - a[k]) * t + (2 * a[k] - 5 * b[k] + 4 * c[k] - d[k]) * t * t + (3 * b[k] - a[k] - 3 * c[k] + d[k]) * t ** 3) for k in (0, 1)))
    return out + [p[-1]]


def write(d, x, y, words, size=2.5, ink=(24, 44, 110), rnd=random):
    """Joined-up writing: every word is one stroke; crosses and dots come after it."""
    for word in words.split(" "):
        line = []; extra = []; tilt = rnd.uniform(-.02, .02)
        for ch in word:
            g = A.get(ch.lower()); s = size * rnd.uniform(.92, 1.10) * (1.35 if ch.isupper() else 1)
            if not g: continue
            joined = ch.isalpha() and line
            if line and not joined: extra.append(line); line = []
            for px, py in g: line.append((x + (px + .26 * py) * s + rnd.uniform(-.04, .04) * s, y - (py + rnd.uniform(-.05, .05)) * s + px * tilt * s))
            if ch == "t": extra.append([(x + .15 * s, y - 1.15 * s), (x + .75 * s, y - 1.25 * s)])
            if ch == "i": extra.append([(x + .52 * s, y - 1.5 * s), (x + .54 * s, y - 1.44 * s)])
            x += (max(p[0] for p in g) + (.05 if ch.isalpha() else .28)) * s
        for run in extra + [line]:
            if len(run) < 2: continue
            p = [(a * K, b * K) for a, b in smooth(run)]
            for a, b in zip(p, p[1:]):
                r = (.17 + .05 * min(1, max(0, (b[1] - a[1]) / 9))) * K; d.line((a, b), fill=ink, width=int(2 * r)); d.ellipse((b[0] - r, b[1] - r, b[0] + r, b[1] + r), fill=ink)
        x += size * .75
    return x


def page():
    rnd = random.Random(11); im = Image.new("RGB", (W * S, H * S), (240, 238, 230)); d = ImageDraw.Draw(im); grey, teal = (120, 128, 134), (24, 140, 128)
    say = lambda x, y, t, mm=2.6, c=grey, w="Medium": d.text((x * K, y * K), t, font=font(mm, w), fill=c)
    rule = lambda x0, x1, y, c=(188, 194, 198), t=.18: d.line((x0 * K, y * K, x1 * K, y * K), fill=c, width=max(1, int(t * K)))
    d.rectangle((0, 0, W * S, 15 * K), fill=teal); say(10, 3.6, "SERVICE NOTES", 6.0, (240, 245, 243), "Bold")
    for y, label, text in ((27, "Name", "Mina Dietz"), (37, "Phone", "0174 552 081"), (47, "Device", "desktop pc, no picture")): say(10, y - 3.4, label); rule(30, 138, y); write(d, 32, y - .6, text, 2.7, rnd=rnd)
    say(10, 55, "What to do", 3.2, teal, "Bold")
    for i, (text, done) in enumerate((("check the memory first", True), ("dust in the cooler", True), ("new ssd, 1 tb", False), ("call back on thursday", False))):
        y = 66 + i * 11; d.rectangle((11 * K, (y - 4) * K, 15 * K, y * K), outline=grey, width=int(.3 * K)); rule(20, 138, y); write(d, 21, y - .6, text, 2.7, rnd=rnd)
        if done: p = [(x * K, z * K) for x, z in smooth([(11.4, y - 2.2), (12.8, y - .6), (16.4, y - 6)])]; d.line(p, fill=(24, 44, 110), width=int(.5 * K), joint="curve")
    say(10, 110, "Notes", 3.2, teal, "Bold")
    for i in range(8): rule(10, 138, 121 + i * 10)
    write(d, 12, 120.4, "customer needs it for school", 2.7, rnd=rnd); write(d, 12, 130.4, "offer 32 gb", 2.7, rnd=rnd)
    d.line([(x * K, z * K) for x, z in smooth([(11, 132.4), (24, 131.8), (38, 132.6)])], fill=(24, 44, 110), width=int(.4 * K))
    say(10, 201, "A5 / 50", 2.2, (170, 175, 178))
    return im.resize((W, H), Image.LANCZOS)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); page().save(os.path.join(OUT, "notepad_diff.png"), optimize=True)
    json.dump(dict(Alpha="OPAQUE", TwoSided=False, Color=[1, 1, 1, 1], Rough=.85, Metal=0, Diff="notepad_diff.png"), open(os.path.join(OUT, "notepad.json"), "w"))
