"""Composes the music for gaming evenings: a driving piece with an arpeggio, a pumping bass and a singing lead, like an arcade in 1986.
All notes are written below; the synthesisers are computed here. Usage: party.py"""
import json, os
from dsp import *

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")); OUT = os.path.join(ROOT, "Game", "Assets", "Audio")
BPM = 106; BEAT = 60 / BPM; r = np.random.default_rng(86)
hz = lambda m: 440 * 2 ** ((m - 69) / 12)


def saw(f, t, phase=0.0):
    """A sawtooth without the harsh mirror tones that a plain one would have."""
    p = (f * t + phase) % 1; dt = f / SR; y = 2 * p - 1
    a = p < dt; q = p[a] / dt; y[a] -= 2 * q - q * q - 1
    b = p > 1 - dt; q = (p[b] - 1) / dt; y[b] -= q * q + 2 * q + 1
    return y


def sweep(x, env, lo, hi, steps=5):
    """A low-pass filter that opens and closes: a blend between fixed filters."""
    cut = np.geomspace(lo, hi, steps); y = [band(x, hi=min(c, 18000), order=2) for c in cut]; at = np.clip(env, 0, 1) * (steps - 1); i = np.minimum(at.astype(int), steps - 2); f = at - i; s = np.stack(y); n = np.arange(len(x))
    return s[i, n] * (1 - f) + s[i + 1, n] * f


cache = {}
def once(fn):
    def get(*a):
        if (fn, a) not in cache: cache[(fn, a)] = fn(*a)
        return cache[(fn, a)]
    return get


@once
def arp(m, d, open_):
    t = tt(d + .10); f = hz(m); x = saw(f, t) * .6 + saw(f * 1.004, t, .3) * .5 + np.sign(np.sin(2 * np.pi * f / 2 * t)) * .18
    return sweep(x, np.exp(-t / .07) * open_ + .05, 260, 7600) * np.minimum(1, t / .002) * np.exp(-t / .13) * np.interp(t, [0, d, d + .10], [1, 1, 0])


@once
def bass(m, d):
    t = tt(d + .04); f = hz(m); x = saw(f, t) * .7 + saw(f * 1.006, t, .5) * .4; body = np.sin(2 * np.pi * f * t) * .85
    return (sweep(x, np.exp(-t / .09) * .62 + .10, 120, 3200) + body) * np.minimum(1, t / .003) * np.interp(t, [0, d * .75, d + .04], [1, .8, 0])


@once
def pad(notes, d, side):
    t = tt(d + 1.0); q = np.random.default_rng(sum(notes) * 2 + side); x = np.zeros(len(t))
    for m in notes:
        for c in (-.09, -.03, .04, .10): x += saw(hz(m + c * (1 if side else -1.13)), t, q.random())
    env = .34 + .22 * np.sin(np.pi * np.clip(t / d, 0, 1)); return band(sweep(x, env, 300, 5200), 170) * np.interp(t, [0, .25, d, d + 1.0], [0, 1, .95, 0]) / (len(notes) * 2.2)


def lead(m, d, v, before):
    t = tt(d + .22); glide = (before - m) * np.exp(-t / .035) if before else 0; vib = .16 * np.sin(2 * np.pi * 5.4 * t) * np.clip((t - .22) / .3, 0, 1)
    f = hz(m + glide + vib); p = np.cumsum(f) / SR; x = np.zeros(len(t))
    for k in range(1, 22):  # built from its overtones, because the pitch glides
        w = np.where(f * k < 15000, 1.0, 0); x += np.sin(2 * np.pi * k * p) / k * w * (1 if k % 2 else .55)
    x += .35 * np.sin(2 * np.pi * p * 1.0035 + 1); return sweep(x, .40 + .34 * np.exp(-t / .35), 600, 9500) * np.interp(t, [0, .012, .1, d, d + .22], [0, 1, .85, .75, 0]) * v


def kick(v=1.0): t = tt(.36); f = 48 + 150 * np.exp(-t / .018); return (np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / .13) + band(r.standard_normal(len(t)), 1800, 7000) * np.exp(-t / .003) * .16) * v
def snare(v=1.0):
    """With the short, cut-off room of the time."""
    t = tt(.42); hit = band(r.standard_normal(len(t)), 900, 9000) * np.exp(-t / .055) * .7 + np.sin(2 * np.pi * (188 + 60 * np.exp(-t / .012)) * t) * np.exp(-t / .07) * .8
    tail = band(r.standard_normal(len(t)), 350, 5200) * np.interp(t, [0, .02, .20, .235, .42], [0, .30, .20, 0, 0]); return (hit + tail) * v
def hat(v, d): t = tt(d * 6); return band(r.standard_normal(len(t)), 7600, 15500) * np.exp(-t / d) * v
def tom(m, v): t = tt(.40); f = hz(m) * (1 + .5 * np.exp(-t / .03)); return (np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / .16) + band(r.standard_normal(len(t)), 300, 3000) * np.exp(-t / .02) * .2) * v
def crash(v): t = tt(2.6); return band(r.standard_normal(len(t)), 3800, 14500) * np.exp(-t / .75) * v
def riser(d): t = tt(d); x = band(r.standard_normal(len(t)), 500, 12000); return sweep(x, t / d, 500, 12000) * (t / d) ** 2.2


def line(text):
    out = []
    for b, bar in enumerate(text.split("|")):
        for w in bar.split(): m, rest = w.split("@"); at, d = rest.split(":"); out.append((b * 4 + float(at), int(m), float(d)))
    return out


# One chord per bar: bass note, notes of the pad.
A = [(45, (57, 60, 64, 71)), (41, (57, 60, 64, 65)), (48, (55, 60, 62, 64)), (43, (55, 59, 62, 69)), (45, (57, 60, 64, 71)), (41, (57, 60, 64, 65)), (38, (57, 60, 62, 65)), (40, (56, 59, 62, 64))]
B = [(41, (57, 60, 65, 67)), (43, (55, 59, 62, 67)), (45, (57, 60, 64, 67)), (40, (55, 59, 64, 66)), (41, (57, 60, 65, 67)), (43, (55, 59, 62, 69)), (48, (55, 60, 64, 67)), (40, (56, 59, 62, 64))]
MA = line("76@0:1.5 74@1.5:.5 72@2:1 69@3:1|72@0:2.5 69@2.5:.5 67@3:1|67@0:1 72@1:1 76@2:1.5 74@3.5:.5|74@0:2.75 71@3:1|72@0:1.5 76@1.5:.5 81@2:2|79@0:1 77@1:.5 76@1.5:1 72@2.5:1.5|77@0:1.5 76@1.5:.5 74@2:1 69@3:1|71@0:2 68@2:1 71@3:1")
MB = line("81@0:1.5 79@1.5:.5 77@2:1 72@3:1|79@0:1.5 74@1.5:.5 71@2:2|72@0:.5 74@.5:.5 76@1:2 81@3:1|79@0:2.75 76@3:1|81@0:1 84@1:1.5 81@2.5:.5 79@3:1|83@0:1.5 79@1.5:.5 74@2:2|76@0:1.5 79@1.5:.5 84@2:2|83@0:2 80@2:1 76@3:1")
# What plays in each part: length in bars, chords, melody, and which instruments.
FORM = [(8, A, None, "arp pad"), (8, A, None, "arp pad bass kick hat"), (8, A, MA, "arp pad bass kick hat snare lead"), (8, B, MB, "arp pad bass four hat snare lead open"), (8, A, None, "pad arp soft"),
        (8, A, MA, "arp pad bass four hat snare lead open high"), (8, B, MB, "arp pad bass four hat snare lead open high"), (8, A, None, "arp pad bass kick hat snare"), (4, A, None, "arp pad")]


def main():
    bars = sum(f[0] for f in FORM); n = secs(bars * 4 * BEAT + 5); names = ("arp", "pad", "bass", "drums", "lead"); bus = {k: np.zeros((n, 2)) for k in names}; duck = np.ones(n)

    def put(k, x, b, g=1.0, pan=.5):
        i = secs(b * BEAT); m = min(len(x), n - i)
        if m > 0: bus[k][i:i + m, 0] += x[:m] * g * np.cos(pan * np.pi / 2) * 1.414; bus[k][i:i + m, 1] += x[:m] * g * np.sin(pan * np.pi / 2) * 1.414

    def beat_(b, v, kick_too=True):
        if kick_too: put("drums", kick(v), b, .60)
        i = secs(b * BEAT); w = 1 - .42 * v * np.exp(-np.arange(secs(.34)) / SR / .10); m = min(len(w), n - i); duck[i:i + m] = np.minimum(duck[i:i + m], w[:m])

    bar = 0
    for no, (size, chords, tune, play) in enumerate(FORM):
        play = play.split(); start = bar * 4
        if no in (2, 3, 5, 7): put("drums", crash(.30), start, .5, .56)
        for k in range(size):
            root, notes = chords[k % 8]; b0 = (bar + k) * 4; q = sorted(notes); up = [q[0], q[1], q[2], q[3], q[0] + 12, q[1] + 12]
            opening = np.interp(k + (0 if no else 0), [0, size], [.22, .62]) if no in (0, 1) else .36 if "soft" in play else .72
            if "arp" in play:
                for j, s in enumerate((0, 2, 3, 4, 2, 3, 4, 5, 3, 4, 2, 3, 4, 2, 1, 2) if k % 2 == 0 else (0, 2, 3, 4, 2, 3, 5, 4, 3, 5, 4, 3, 2, 4, 3, 1)):
                    put("arp", arp(up[s] + 12, .25 * BEAT * .8, round(float(opening) * (1.0 if j % 4 == 0 else .78), 2)), b0 + j * .25, .17 * (1.1 if j % 4 == 0 else .85), .34 if j % 2 else .66)
            if "pad" in play:
                for c in range(2): x = pad(tuple(notes), 4 * BEAT, c); i = secs(b0 * BEAT); m = min(len(x), n - i); bus["pad"][i:i + m, c] += x[:m] * (.40 if "soft" in play or no in (0, 8) else .27)
            if "bass" in play:
                low = root - 12 if root > 43 else root
                for j in range(8): put("bass", bass(low + (12 if j in (2, 5, 7) else 0), .5 * BEAT * .82), b0 + j * .5, .30)
            elif "soft" in play: put("bass", bass(root - 12 if root > 43 else root, 3.4 * BEAT), b0, .20)
            fill = k == size - 1 and "snare" in play
            if "four" in play: [beat_(b0 + j, 1.0 if j % 2 == 0 else .9) for j in range(4)]
            elif "kick" in play: [beat_(b0 + j, v) for j, v in ((0, 1.0), (2, .95), (2.75, .5) if k % 2 else (3.5, .45))]
            if "snare" in play:
                for j in (1, 3): put("drums", snare(), b0 + j, .34, .52)
                if fill:
                    for j, m in enumerate((57, 57, 52, 52, 47, 45)): put("drums", tom(m, .8), b0 + 2.5 + j * .25, .34, .30 + .08 * j)
            if "hat" in play:
                for j in range(16): put("drums", hat((.9 if j % 4 == 2 else .55 if j % 2 == 0 else .34) * (.85 + .3 * r.random()), .018), b0 + j * .25, .15, .62)
            if "open" in play:
                for j in range(4): put("drums", hat(.8, .06), b0 + j + .5, .13, .42)
        if no in (1, 4): x = riser(2 * 4 * BEAT); put("drums", x, start + (size - 2) * 4, .16)
        before = None
        for b, m, d in tune or []:
            up = 0; put("lead", lead(m + up, d * BEAT * .96, .8 + .2 * r.random(), before), start + b, .20, .48)
            if "high" in play: put("lead", lead(m + up - 5 if (m - 5) % 12 in (0, 2, 4, 5, 7, 9, 11) else m + up - 4, d * BEAT * .96, .8, None), start + b, .085, .62)
            before = m
        bar += size

    # Echoes that bounce from side to side, a hall for lead and pad; everything but the drums gives way to the kick.
    for name, step, feed, wet in (("arp", .75, .42, .34), ("lead", .75, .46, .36)):
        x = bus[name].mean(1); e = np.zeros((n, 2)); s = secs(step * BEAT)
        for k in range(1, 6): e[s * k:, k % 2] += x[:n - s * k] * wet * feed ** (k - 1)
        bus[name] = bus[name] + band(e, 380, 5200)
    ir = room(2.6, 6000, 260, .022, 8); x = np.zeros((n, 2))
    for name, b in bus.items():
        if name != "drums": b = b * duck[:, None]
        wet = {"arp": .14, "pad": .24, "bass": 0, "drums": .035, "lead": .26}[name]; x += reverb(b, ir, wet, False) if wet else b
    x = band(x, 34); x = peak_eq(x, 300, -2.0, .8); x = shelf(x, 6500, 1.5); x = np.tanh(x / np.abs(x).max() * 2.3) / 2.3; t = np.arange(n) / SR; end = bars * 4 * BEAT
    x = x * np.interp(t, [0, .03, end - 4 * BEAT, end + 3.5, end + 5], [0, 1, 1, 0, 0])[:, None]; x = level(x, -16.5, 3.0, .92); write(os.path.join(OUT, "music-party.ogg"), x, 4)
    spec = np.abs(np.fft.rfft(x.mean(1))) ** 2; fr = np.fft.rfftfreq(n, 1 / SR); edges = (30, 60, 120, 250, 500, 1000, 2000, 4000, 8000, 12000); parts = [10 * np.log10(spec[(fr >= a) & (fr < b)].sum() / spec.sum()) for a, b in zip(edges, edges[1:])]
    print(f"music-party {n / SR:.0f}s bars {bars} peak {np.abs(x).max():.2f} loud {loud(x, 3):.1f} rms {20 * np.log10(x.std()):.1f}  bands " + " ".join(f"{p:.0f}" for p in parts))
    path = os.path.join(ROOT, "Game", "Data", "sounds.json"); data = json.loads(open(path, encoding="utf-8").read()); data["music-party"] = {"Files": ["music-party.ogg"], "Db": -3, "Bus": "Music"}
    open(path, "w", encoding="utf-8", newline="\n").write("{\n" + ",\n".join(f'  "{k}": {json.dumps(v)}' for k, v in data.items()) + "\n}\n")


main()
