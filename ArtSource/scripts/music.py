"""Composes and plays the game's music: six quiet pieces for the menu, the shop day and the evening.
Every note is written down below as chords and melodies; the instruments are synthesised here. Usage: music.py [piece ...]"""
import json, os, sys
import concurrent.futures as cf
from dsp import *

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")); OUT = os.path.join(ROOT, "Game", "Assets", "Audio")
VOLUME = -3 # in the game, before the player's own setting
hz = lambda m: 440 * 2 ** ((m - 69) / 12)
r = np.random.default_rng(5)


# ---- instruments: midi note, seconds, strength 0..1 -> mono sound

def ep(m, d, v):
    """Electric piano: a tine and a tone bar."""
    f = hz(m); d = d + .35; t = tt(d); idx = (.45 + 2.0 * v) * np.exp(-t * 2.6) + .30; body = np.sin(2 * np.pi * f * t + idx * np.sin(2 * np.pi * f * t + .2)); tine = (np.sin(2 * np.pi * f * 7 * t) * np.exp(-t * 9) * .20 + np.sin(2 * np.pi * f * 14 * t) * np.exp(-t * 26) * .10) * v
    e = np.exp(-t / (2.7 * (58 / m) ** 1.4)) * np.minimum(1, t / .004) * np.interp(t, [0, d - .35, d], [1, 1, 0]) ** 1.4; return (body + tine + .12 * np.sin(4 * np.pi * f * t)) * e * (.35 + .65 * v)


def pluck(m, d, v, bright=.52, ring=.996):
    """Plucked nylon string: a burst of noise runs round a delay line and loses its highs."""
    f = hz(m); n = secs(d + .45); per = SR / f - .5; k = int(per); frac = per - k; burst = band(r.standard_normal(k + 60), hi=1500 + 5200 * v * bright)[:k]; p = max(1, int(k * .19)); burst = burst - np.roll(burst, p) * .8; x = np.zeros(n); x[:k] = burst * np.hanning(k * 2 + 1)[1:k + 1] ** .2
    g = ring ** (110 / f * 1.1 + .35); a = np.zeros(k + 3); a[0] = 1; w0, w1, w2 = (1 - frac) * .5, .5, frac * .5; a[k] -= g * w0; a[k + 1] -= g * w1; a[k + 2] -= g * w2
    y = signal.lfilter([1], a, x); y = band(y, 70); t = np.arange(n) / SR; y *= np.interp(t, [0, d, d + .45], [1, 1, 0]); return y / (np.abs(y[:secs(.2)]).max() + 1e-9) * (.3 + .7 * v) * .8


def vibes(m, d, v):
    f = hz(m); d = max(d, .5) + 1.1; t = tt(d); trem = 1 + .22 * np.sin(2 * np.pi * 4.8 * t + 1) * np.minimum(1, t / .4)
    return (np.sin(2 * np.pi * f * t) * np.exp(-t / 1.25) + .22 * v * np.sin(2 * np.pi * f * 4 * t) * np.exp(-t / .22) + .05 * np.sin(2 * np.pi * f * 9.9 * t) * np.exp(-t / .05)) * trem * np.minimum(1, t / .003) * np.interp(t, [0, d - .3, d], [1, 1, 0]) * (.35 + .65 * v)


def reed(m, d, v):
    """A soft lead, somewhere between flute and muted horn."""
    f = hz(m); d = d + .16; t = tt(d); vib = 1 + .0042 * np.sin(2 * np.pi * 5.1 * t) * np.clip((t - .25) / .4, 0, 1); ph = 2 * np.pi * np.cumsum(f * vib * (1 - .012 * np.exp(-t / .03))) / SR
    x = np.sin(ph) + .30 * np.sin(2 * ph) + .16 * np.sin(3 * ph) + .06 * np.sin(4 * ph); breath = band(r.standard_normal(len(t)), f * .9, min(9000, f * 4)) * .05
    return (x + breath) * np.interp(t, [0, .05, .16, d - .16, d], [0, .85, 1, .9, 0]) * (.4 + .6 * v) * .6


def bass(m, d, v):
    f = hz(m); d = d + .08; t = tt(d); ph = 2 * np.pi * np.cumsum(f * (1 + .02 * np.exp(-t / .015))) / SR
    return (np.sin(ph) + .34 * np.sin(2 * ph) * np.exp(-t / .5) + .12 * np.sin(3 * ph) * np.exp(-t / .2)) * np.minimum(1, t / .008) * np.exp(-t / 1.5) * np.interp(t, [0, d - .08, d], [1, 1, 0]) * (.45 + .55 * v)


def pad(notes, d, side):
    """Slow strings in the background; left and right are tuned a little apart."""
    d = d + 1.6; t = tt(d); x = np.zeros(len(t)); q = np.random.default_rng(int(sum(notes)) * 2 + side)
    for m in notes:
        for c in (-.055, .0, .06):
            f = hz(m + c + (side - .5) * .03); p = q.random(); x += 2 * ((f * t + p) % 1) - 1 + .4 * np.sin(2 * np.pi * f / 2 * t)
    x = band(band(x, hi=760, order=2), 120, 1500); return x * np.interp(t, [0, 1.3, d - 1.6, d], [0, 1, 1, 0]) ** 1.3 / (len(notes) * 1.5)


def kick(v): t = tt(.34); f = 45 + 92 * np.exp(-t / .021); return (np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / .105) + band(r.standard_normal(len(t)), 900, 3200) * np.exp(-t / .003) * .10) * v
def snare(v): t = tt(.26); return (band(r.standard_normal(len(t)), 700, 5200) * np.exp(-t / .062) * .60 + np.sin(2 * np.pi * (182 + 40 * np.exp(-t / .01)) * t) * np.exp(-t / .045) * .55) * v
def rim(v): t = tt(.09); return (np.sin(2 * np.pi * 1690 * t) * np.exp(-t / .010) + np.sin(2 * np.pi * 610 * t) * np.exp(-t / .014) * .8 + band(r.standard_normal(len(t)), 1500, 7000) * np.exp(-t / .004) * .3) * v * .7
def brush(v): t = tt(.30); return band(r.standard_normal(len(t)), 1300, 7500) * (np.exp(-t / .05) * .5 + np.minimum(1, t / .05) * np.exp(-t / .12) * .35) * v * .8
def hat(v, d=.030): t = tt(d * 7); return band(r.standard_normal(len(t)), 6800, 13500) * np.exp(-t / d) * v * .5
def shaker(v): t = tt(.13); return band(r.standard_normal(len(t)), 4200, 10500) * np.minimum(1, t / .016) * np.exp(-np.maximum(0, t - .016) / .026) * v * .42


# ---- the pieces

def line(text):
    """'68@1.5:.5' is note 68 at beat 1.5 for half a beat; bars are separated by |."""
    out = []
    for b, bar in enumerate(text.split("|")):
        for w in bar.split(): m, rest = w.split("@"); at, d = rest.split(":"); out.append((b * 4 + float(at), int(m), float(d)))
    return out


# A chord is (bass note, notes of the right hand). One chord per bar.
DB = [(37, (53, 56, 60, 63)), (34, (56, 60, 61, 65)), (39, (54, 58, 61, 65)), (32, (54, 58, 60, 65)), (41, (56, 60, 63, 65)), (34, (56, 59, 62, 65)), (39, (54, 58, 61, 65)), (32, (54, 58, 61, 63))]
DB2 = [(30, (54, 58, 61, 65)), (32, (54, 58, 60, 63)), (29, (56, 60, 63, 65)), (34, (56, 60, 61, 65)), (39, (54, 58, 61, 66)), (32, (54, 58, 60, 65)), (37, (53, 56, 60, 63)), (37, (53, 56, 58, 63))]
F1 = [(43, (58, 62, 65, 69)), (36, (58, 64, 69, 74)), (41, (57, 60, 64, 67)), (38, (57, 60, 64, 65))] * 2
F2 = [(34, (57, 60, 62, 65)), (33, (55, 61, 65, 67)), (38, (57, 60, 64, 65)), (31, (53, 59, 64, 69)), (43, (58, 62, 65, 69)), (36, (58, 62, 65, 67)), (41, (57, 60, 64, 67)), (41, (55, 57, 60, 62))]
A1 = [(45, (56, 59, 61, 64)), (42, (57, 61, 64, 68)), (47, (57, 61, 62, 66)), (40, (56, 61, 62, 66))] * 2
A2 = [(37, (56, 59, 63, 64)), (42, (58, 61, 64, 67)), (47, (57, 61, 62, 66)), (40, (57, 62, 66, 71)), (45, (56, 59, 61, 64)), (44, (54, 59, 62, 64)), (42, (57, 61, 64, 68)), (40, (56, 61, 62, 66))]
C1 = [(41, (57, 60, 64, 67)), (40, (55, 59, 62, 64)), (38, (53, 57, 60, 64)), (36, (55, 59, 62, 64)), (41, (57, 60, 64, 67)), (43, (53, 57, 59, 64)), (45, (55, 59, 60, 64)), (40, (56, 62, 67, 71))]
C2 = [(33, (55, 59, 60, 64)), (38, (54, 57, 60, 64)), (38, (53, 57, 60, 64)), (31, (53, 57, 59, 64)), (36, (55, 59, 62, 64)), (33, (55, 58, 61, 65)), (38, (53, 57, 60, 64)), (31, (53, 57, 60, 62))]
E1 = [(36, (55, 59, 62, 64)), (35, (54, 57, 62, 66)), (33, (55, 59, 60, 64)), (38, (55, 57, 60, 64)), (31, (54, 57, 59, 62)), (40, (55, 59, 62, 66)), (33, (55, 59, 60, 64)), (38, (55, 57, 60, 62))]
E2 = [(40, (55, 59, 62, 66)), (33, (55, 57, 61, 64)), (36, (55, 59, 62, 64)), (35, (54, 57, 62, 66)), (33, (55, 59, 60, 64)), (35, (57, 62, 64, 66)), (36, (55, 59, 62, 67)), (38, (55, 57, 60, 64))]
D1 = [(38, (54, 57, 61, 64)), (43, (54, 57, 59, 62)), (35, (54, 57, 61, 62)), (43, (55, 59, 61, 66)), (38, (54, 57, 61, 64)), (40, (54, 55, 59, 62)), (43, (54, 57, 59, 62)), (33, (55, 57, 62, 64))]

PIECES = {
    "music-menu": dict(bpm=73, form="iABAcAo", A=DB, B=DB2, comp="soft", lead=vibes, kit="soft", pluck=0, pad=.55, swing=.075, seed=1,
        mA=line("68@1.5:.5 72@2:1 75@3:1|73@0:1.5 72@1.5:.5 68@2:2|70@.5:.5 73@1:1 77@2:1 75@3:1|72@0:2.5 70@3:.5 68@3.5:.5|68@0:1 72@1:1 75@2:2|74@0:1 71@1:1 68@2:2|66@0:.5 70@.5:.5 73@1:1 77@2:2|75@0:3"),
        mB=line("70@0:1 73@1:.5 77@1.5:2.5|75@0:1 72@1:.5 68@1.5:2|68@.5:.5 72@1:.5 75@1.5:.5 80@2:2|77@0:1.5 75@1.5:.5 73@2:2|78@0:1 77@1:.5 73@1.5:.5 70@2:2|72@0:1 73@1:.5 75@1.5:2|73@0:1 72@1:1 68@2:2|65@0:3")),
    "music-day1": dict(bpm=85, form="iAABAcBAo", A=F1, B=F2, comp="late", lead=reed, kit="dusty", pluck=.8, pad=.25, swing=.085, seed=2,
        mA=line("69@1:.5 70@1.5:.5 72@2:1.5 69@3.5:.5|67@0:1.5 64@2:.5 65@2.5:.5 67@3:1|69@0:2.5 67@3:.5 65@3.5:.5|64@0:2|69@1:.5 70@1.5:.5 74@2:1.5 72@3.5:.5|70@0:1 69@1:.5 67@1.5:2|67@0:.5 69@.5:.5 72@1:2.5|69@0:2"),
        mB=line("74@0:1.5 72@1.5:.5 69@2:2|73@0:1 70@1:.5 69@1.5:.5 65@2:2|64@.5:.5 65@1:.5 69@1.5:.5 72@2:2|71@0:1.5 69@1.5:.5 64@2:2|70@0:1 74@1:1 77@2:1.5 74@3.5:.5|72@0:2 70@2:.5 69@2.5:.5 67@3:1|69@0:3|")),
    "music-day2": dict(bpm=97, form="iAABBcAAo", A=A1, B=A2, comp="bossa", lead=pluck, kit="bossa", pluck=0, pad=.22, swing=.0, seed=3,
        mA=line("76@0:1.5 73@1.5:.5 71@2:2|73@1:.5 76@1.5:.5 80@2:1.5 76@3.5:.5|74@0:1.5 73@1.5:.5 69@2:2|66@1:.5 68@1.5:.5 71@2:1 73@3:1|76@0:1.5 73@1.5:.5 71@2:2|68@.5:.5 69@1:.5 73@1.5:.5 76@2:2|78@0:1 76@1:.5 74@1.5:.5 73@2:2|71@0:3"),
        mB=line("80@0:1.5 78@1.5:.5 76@2:2|79@0:1 76@1:.5 73@1.5:.5 70@2:2|69@.5:.5 73@1:.5 74@1.5:.5 78@2:2|76@0:1 74@1:.5 71@1.5:2|73@0:1 76@1:.5 80@1.5:2|78@0:1 74@1:.5 71@1.5:.5 68@2:2|69@0:.5 73@.5:.5 76@1:1 80@2:2|78@0:1 73@1:.5 71@1.5:2")),
    "music-day3": dict(bpm=79, form="iABAcBAo", A=C1, B=C2, comp="soft", lead=ep, kit="dusty", pluck=.55, pad=.40, swing=.085, seed=4,
        mA=line("76@0:.75 79@.75:.75 84@1.5:2|83@0:1 79@1:.5 74@1.5:2|77@.5:.5 76@1:.5 72@1.5:.5 69@2:2|71@0:1 74@1:.5 79@1.5:2|81@0:.75 79@.75:.75 76@1.5:2|77@0:1 76@1:.5 74@1.5:.5 71@2:2|72@.5:.5 76@1:.5 79@1.5:.5 83@2:2|80@0:1 79@1:.5 74@1.5:2"),
        mB=line("72@0:1.5 71@1.5:.5 67@2:2|69@0:1 72@1:.5 78@1.5:2|77@0:1 76@1:.5 72@1.5:.5 69@2:2|71@0:1 69@1:.5 64@1.5:2|67@.5:.5 71@1:.5 74@1.5:.5 79@2:2|77@0:1 73@1:.5 70@1.5:.5 67@2:2|69@0:1 72@1:.5 76@1.5:.5 77@2:2|74@0:3")),
    "music-evening": dict(bpm=66, form="iABAcAo", A=E1, B=E2, comp="soft", lead=vibes, kit="brush", pluck=.35, pad=.75, swing=.09, seed=5,
        mA=line("|74@0:1 78@1:1 76@2:2|72@1:1 71@2:.5 67@2.5:1.5|69@0:2 72@2:1 76@3:1|78@0:2.5 74@3:1|71@0:1.5 67@1.5:.5 66@2:2|67@1:1 71@2:1 72@3:1|69@0:3"),
        mB=line("78@0:1.5 76@1.5:.5 71@2:2|73@0:1 76@1:1 79@2:2|78@0:1 74@1:1 71@2:2|74@0:3|72@0:1 76@1:1 79@2:1 83@3:1|81@0:1.5 78@1.5:.5 74@2:2|76@0:1 74@1:1 71@2:2|69@0:3")),
    "music-night": dict(bpm=58, form="iAAo", A=D1, B=D1, comp="slow", lead=vibes, kit="", pluck=0, pad=1.0, swing=0, seed=6,
        mA=line("|78@0:3|73@1:1 74@2:2|81@0:3|76@1:3|74@0:1 71@1:3|69@2:2|76@0:3"), mB=[]),
}


def play(name):
    global r
    P = PIECES[name]; r = np.random.default_rng(P["seed"]); beat = 60 / P["bpm"]; sizes = {"i": 4, "A": 8, "B": 8, "c": 4, "o": 4}; bars = sum(sizes[s] for s in P["form"]); n = secs(bars * 4 * beat + 5); bus = {k: np.zeros((n, 2)) for k in ("keys", "lead", "bass", "drums", "pad", "pluck")}; duck = np.ones(n)

    def at(b):
        """Beat to seconds, with swing and a human touch."""
        f = b % 1; late = P["swing"] if abs(f - .5) < .01 else P["swing"] * .55 if abs(f % .5 - .25) < .01 else 0; return max(0, (b + late) * beat + r.normal(0, .0045))

    def put(k, x, b, gain=1.0, pan=.5, exact=None):
        i = secs(at(b) if exact is None else exact); m = min(len(x), n - i)
        if m > 0: bus[k][i:i + m, 0] += x[:m] * gain * np.cos(pan * np.pi / 2) * 1.414; bus[k][i:i + m, 1] += x[:m] * gain * np.sin(pan * np.pi / 2) * 1.414

    bar = 0
    for no, part in enumerate(P["form"]):
        size = sizes[part]; chords = P["B"] if part == "B" else P["A"]; first = P["form"].index(part) == no
        full = part in "AB" and no > 0 and not (part == "A" and no == 1 and P["form"].startswith("iAA")); calm = part in "ico"
        for k in range(size):
            b0 = (bar + k) * 4; root, notes = chords[k % 8] if part != "o" else P["A"][(4 + k) % 8] if k < 3 else P["A"][0]
            # A long melody note right above a chord note would grate: that chord note steps down (major seventh to sixth, ninth to root).
            for b, m, d in (P["mB"] if part == "B" else P["mA"] if part == "A" else []):
                if d >= 1 and int(b // 4) == k: notes = tuple(q - 2 if (m - q) % 12 == 1 and (q - root) % 12 in (11, 2, 9) else q for q in notes)
            # Keys.
            style = P["comp"]
            hits = {"soft": [[(0, 3.6, .62)], [(0, 1.9, .60), (2.5, 1.3, .40)], [(0, 1.4, .60), (1.5, .8, .34), (2.5, 1.4, .44)]], "late": [[(0, 1.3, .60), (1.5, .5, .42), (3, .8, .40)], [(.5, 1.0, .52), (2.5, 1.3, .50)], [(0, 2.3, .60), (2.5, .5, .36), (3.5, .5, .40)]],
                    "bossa": [[(0, .9, .58), (1.5, .9, .46), (3, .8, .50)], [(1, .9, .50), (2.5, 1.3, .48)]], "slow": [[(0, 3.9, .46)]]}[style]
            choice = hits[(k % 2) if style == "bossa" else 0 if calm and style != "late" else int(r.integers(len(hits)))]
            for t0, d, v in choice:
                for j, m in enumerate(notes): put("keys", ep(m, d * beat, v * (.90 + .1 * r.random()) * (.8 if calm else 1)), b0 + t0, .15, .36 + .28 * j / 3, at(b0 + t0) + j * (.011 + .006 * r.random()))
            if P["pad"]:
                for c in range(2): x = pad((notes[0] + 0, notes[1], notes[3], root + 12), 4 * beat, c); i = secs(b0 * beat); m = min(len(x), n - i); bus["pad"][i:i + m, c] += x[:m] * P["pad"] * .16
            # Bass.
            if part != "i" or k >= 2:
                if style == "bossa": steps = [(0, 1.4, 0), (1.5, .5, 7), (2, 1.4, 7 if root < 42 else -5), (3.5, .5, 0)]
                elif style == "slow": steps = [(0, 3.8, 0)]
                elif calm: steps = [(0, 3.5, 0)]
                else: steps = [[(0, 2.2, 0), (2.5, 1.2, 0)], [(0, 1.4, 0), (1.5, .5, 7), (2.5, 1.3, 0)], [(0, 2.4, 0), (3, .5, 12), (3.5, .5, 7)]][int(r.integers(3))]
                for t0, d, up in steps: m = root + up; m = m + 12 if m < 28 else m; put("bass", bass(m, d * beat, .62 + .1 * r.random()), b0 + t0, .30)
            # Broken chords on a guitar.
            if P["pluck"] and part in "ABc" and (part != "A" or not first or no > 1):
                for j, s in enumerate((0, 2, 1, 3, 2, 1, 3, 1) if k % 2 == 0 else (0, 1, 3, 2, 1, 3, 2, 0)):
                    if r.random() < (.86 if part != "c" else 1): put("pluck", pluck(notes[s] + (12 if notes[s] < 58 else 0), .9 * beat, .30 + .22 * r.random() + (.08 if j % 4 == 0 else 0)), b0 + j * .5, .15 * P["pluck"], .70)
            # Drums.
            kit = P["kit"]
            if kit and not calm:
                fill = k == 7
                if kit in ("soft", "dusty"):
                    for t0, v in [(0, 1.0), (2.5, .72)] + ([(1.75, .36)] if k % 2 else []) + ([(3.75, .4)] if fill else []):
                        x = kick(v); put("drums", x, b0 + t0, .50); i = secs((b0 + t0) * beat); w = 1 - .20 * v * np.exp(-np.arange(secs(.28)) / SR / .09); m = min(len(w), n - i); duck[i:i + m] = np.minimum(duck[i:i + m], w[:m])
                    if full:
                        for t0, v in [(1, .85), (3, .9)] + ([(3.5, .35), (3.75, .5)] if fill else [(2.75, .14)] if k % 4 == 1 else []): put("drums", snare(v) if kit == "dusty" else mixmono(rim(v), brush(v * .55)), b0 + t0, .26, .53)
                    for j in range(8): put("drums", hat((.62 if j % 2 == 0 else .40) * (.85 + .3 * r.random()), .10 if j == 7 and k % 4 == 3 else .028), b0 + j * .5, .20, .60)
                elif kit == "bossa":
                    for t0, v in ((0, .8), (1.5, .45), (2, .7), (3.5, .45)): put("drums", kick(v), b0 + t0, .36)
                    for j in range(8 if not full else 16): q = j * (.5 if not full else .25); put("drums", shaker((.75 if j % 4 == 2 else .45) * (.85 + .3 * r.random())), b0 + q, .26, .36)
                    if full:
                        for t0 in ((0, 1.5, 3) if k % 2 == 0 else (1, 2.5)): put("drums", rim(.55), b0 + t0, .16, .62)
                elif kit == "brush":
                    put("drums", kick(.7), b0, .36)
                    if full: put("drums", kick(.4), b0 + 2.5, .36)
                    for t0, v in ((1, .6), (3, .66)): put("drums", brush(v), b0 + t0, .30, .55)
                    for j in range(8): put("drums", hat(.26 if j % 2 else .40, .022), b0 + j * .5, .14, .62)
        # Melody: plain the first time, an octave or an echo of itself later on.
        tune = P["mB"] if part == "B" else P["mA"] if part == "A" else []
        if part == "A" and P["form"].startswith("iAA") and no == 1: tune = []
        again = P["form"][:no].count(part) > (1 if P["form"].startswith("iAA") else 0)
        for j, (b, m, d) in enumerate(tune):
            if again and r.random() < .10: continue
            lead = vibes if again and P["lead"] is not vibes and part == "A" else P["lead"]; v = .55 + .16 * r.random() + (.08 if b % 4 < .01 else 0); up = 12 if lead is pluck and m < 64 else -12 if lead is reed and m > 76 else 0
            put("lead", lead(m + up, d * beat * (.92 if lead is reed else 1), v), bar * 4 + b, .17 if lead is not ep else .15, .46)
            if again and lead is vibes and d >= 2: put("lead", vibes(m + up - (3 if (m - 3) % 12 in {x % 12 for x in P["A"][int(b // 4) % 8][1]} else 5), d * beat, v * .6), bar * 4 + b, .09, .40)
        bar += size
    # Mix: echoes for the melody, a room for all, the keys give way to the kick, tape at the end.
    ir = room(2.1, 4600, 220, .018, 21); t = np.arange(n) / SR; e = np.zeros((n, 2)); step = secs(beat * .75)
    for k in range(1, 5): e[step * k:, k % 2] += bus["lead"][:n - step * k].mean(1) * .30 * .55 ** (k - 1)
    bus["lead"] = bus["lead"] + band(e, 350, 3200) * .8; trem = .16 * np.sin(2 * np.pi * 4.3 * t); bus["keys"][:, 0] *= 1 + trem; bus["keys"][:, 1] *= 1 - trem; q = bus["keys"]; q = q / (np.abs(q).max() + 1e-9); bus["keys"] = band(np.tanh(q * 2.0 + .18) - np.tanh(.18), 95, 7000) * .62 * np.abs(bus["keys"]).max()
    bus["drums"] *= 1.35; wets = {"keys": .16, "lead": .24, "bass": 0, "drums": .05, "pad": .30, "pluck": .22}; x = np.zeros((n, 2))
    for k, b in bus.items(): b = b * duck[:, None] if k in ("keys", "pad", "bass") else b; x += reverb(b, ir, wets[k], False) if wets[k] else b
    x = band(x, 32); x = shelf(x, 1500, 7.0); x = peak_eq(x, 280, -2.2, .8); x = peak_eq(x, 95, 1.0, .9); env = np.sqrt(signal.sosfilt(signal.butter(1, 4, "lowpass", fs=SR, output="sos"), (x ** 2).mean(1)) + 1e-9); ref = np.percentile(env, 80); x = x * (np.minimum(1, (ref / env)) ** .35)[:, None]
    x = np.tanh(x / np.abs(x).max() * 1.9) / 1.9; w = np.interp(t + .0011 * np.sin(2 * np.pi * .55 * t) + .00005 * np.sin(2 * np.pi * 6.3 * t), t, np.arange(n)); i = np.clip(w.astype(int), 0, n - 2); f = (w - i)[:, None]; x = x[i] * (1 - f) + x[i + 1] * f; x = band(x, hi=12500, order=2)
    if name != "music-night":
        dust = np.zeros((n, 2)); m = int(n / SR * 7)
        for _ in range(m): i = int(r.integers(0, n - 60)); dust[i:i + 40, int(r.integers(2))] += r.standard_normal(40) * np.exp(-np.arange(40) / 6) * r.random() ** 4
        x += band(dust, 900, 7000) * .035 + np.stack([band(coloured(n, 1), 200, 8000) for _ in range(2)], 1) * .00045
    x = x * np.interp(t, [0, .05, n / SR - 5.5, n / SR - .3, n / SR], [0, 1, 1, 0, 0])[:, None]; x = level(x, -17, 3.0, .92); write(os.path.join(OUT, name + ".ogg"), x, 4)
    spec = np.abs(np.fft.rfft(x.mean(1))) ** 2; fr = np.fft.rfftfreq(n, 1 / SR); edges = (30, 60, 120, 250, 500, 1000, 2000, 4000, 8000, 12000); parts = [10 * np.log10(spec[(fr >= a) & (fr < b)].sum() / spec.sum()) for a, b in zip(edges, edges[1:])]
    return f"{name:15s} {n / SR:5.0f}s bars {bars} peak {np.abs(x).max():.2f} loud {loud(x, 3):.1f} rms {20 * np.log10(x.std()):.1f}  bands " + " ".join(f"{p:.0f}" for p in parts)


def mixmono(a, b): m = max(len(a), len(b)); x = np.zeros(m); x[:len(a)] += a; x[:len(b)] += b; return x


if __name__ == "__main__":
    names = sys.argv[1:] or list(PIECES)
    with cf.ProcessPoolExecutor(6) as ex:
        for s in ex.map(play, names): print(s, flush=True)
    path = os.path.join(ROOT, "Game", "Data", "sounds.json"); text = open(path, encoding="utf-8").read(); data = json.loads(text)
    for k in names: data[k] = {"Files": [k + ".ogg"], "Db": VOLUME, "Bus": "Music"}
    open(path, "w", encoding="utf-8", newline="\n").write("{\n" + ",\n".join(f'  "{k}": {json.dumps(v)}' for k, v in data.items()) + "\n}\n")
