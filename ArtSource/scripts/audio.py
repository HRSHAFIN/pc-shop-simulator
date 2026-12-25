"""Makes every sound effect and background noise of the game and the list Game/Data/sounds.json.
Recordings come from CC0 packs (ArtSource/audio, sources in docs/ASSET-LICENCES.md); everything else is synthesised here.
Usage: audio.py [name ...]"""
import json, os, sys
import concurrent.futures as cf
from dsp import *
import dsp

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")); SRC = os.path.join(ROOT, "ArtSource", "audio"); OUT = os.path.join(ROOT, "Game", "Assets", "Audio")
R = lambda name: load(os.path.join(SRC, name + (".ogg" if "." not in name else "")))
S = lambda name: trim(R(name))
HALL = room(.55, 6000, 250, .006, 11); LONG = room(1.6, 5000, 200, .02, 5)


# ---- small instruments

def bell(f, d=1.2, bright=1.0, partials=((1, 1, 1), (2.76, .42, .45), (5.40, .20, .22), (8.93, .08, .10))):
    """A struck bell or bar. Partials: ratio, loudness, how long it rings."""
    t = tt(d); x = np.zeros(len(t))
    for r, a, k in partials:
        if f * r < 16000: x += a * (bright if r > 1 else 1) * np.sin(2 * np.pi * f * r * t) * np.exp(-t / (d * .30 * k))
    return x * np.minimum(1, t / .0015)


def mallet(f, d=.6): return bell(f, d, 1, ((1, 1, 1), (3.93, .16, .30), (9.2, .05, .12)))
def tone(f, d, a=.006, r=.03, h=(1, .22, .10)):
    t = tt(d); e = np.minimum(1, t / a) * np.minimum(1, (d - t) / r); return sum(g * np.sin(2 * np.pi * f * (i + 1) * t) for i, g in enumerate(h)) * e
def thump(f0, f1, d, decay): t = tt(d); f = f1 + (f0 - f1) * np.exp(-t / .018); return np.sin(2 * np.pi * np.cumsum(f) / SR) * ad(d, .002, decay)
def rub(d, lo, hi, decay, a=.004): return band(noise(d), lo, hi) * ad(d, a, decay)


def knock(lo, hi, d, slow, n=16, click=.25, tilt=.5):
    """A small plastic part that is struck: many short resonances between two frequencies (slow: how long the lowest rings) and the tick of the contact."""
    t = tt(d); f = lo * (hi / lo) ** rng.uniform(0, 1, n); x = sum((lo / g) ** tilt * rng.uniform(.4, 1) * np.sin(2 * np.pi * g * t + rng.uniform(0, 6)) * np.exp(-t / (slow * (lo / g) ** .45)) for g in f)
    return x / np.abs(x).max() * np.minimum(1, t / .0003) + click * rub(d, hi * .4, min(hi * 2, 15000), .0014, .0003)


# ---- things of the shop

def key(i):
    """One key of a keyboard: down, then up again a moment later. The last one is the space bar."""
    wide = i == 7; f = rng.uniform(.88, 1.14) * (.66 if wide else 1)
    x = mix((knock(290 * f, 6200 * f, .06, .0085), 0, 1), (thump(200 * f, 120 * f, .05, .008), .0005, .40), (knock(480 * f, 7200 * f, .045, .0050, click=.2), rng.uniform(.065, .105), .30))
    return mix((x, 0, 1), (rub(.05, 900, 3800, .012), .012, .10)) if wide else x
def mouse(i):
    """The button of a mouse, down and up."""
    f = rng.uniform(.93, 1.08); return mix((knock(1000 * f, 8500, .03, .0034, 14, .4, .2), 0, 1), (knock(1250 * f, 9000, .03, .0028, 14, .35, .2), rng.uniform(.055, .085), .55))

def beep(): return tone(2290, .082, .003, .012, (1, .30, .12, .05))
def card(): return mix((tone(1568, .07, .004, .02), 0, .8), (tone(2093, .16, .004, .07), .095, 1))
def wrong(): x = mix((tone(207, .11, .004, .03, (1, .5, .34, .2, .12)), 0, 1), (tone(196, .15, .004, .05, (1, .5, .34, .2, .12)), .15, 1)); return band(x, hi=2200)
def ring(): x = bell(2093, 1.5, .8) + .8 * bell(2101, 1.5, .5); return mix((x, 0, 1), (rub(.02, 3000, 9000, .004), 0, .25))


def sale():
    coins = pitch(S("item_coins_02"), 1.12); return mix((S("metalLatch"), 0, .5), (band(coins, 900), .05, 1.0), (bell(3136, .7, .6), .09, .16), (bell(4186, .6, .6), .15, .10))


def drawer(): return mix((band(S("handleCoins"), 700), 0, 1.0), (band(S("metal_close_01"), hi=4200), .42, .55), (thump(150, 70, .14, .04), .47, .5))
def cash(): return mix((S("card-slide-6"), 0, 1.0), (S("bookFlip3"), .12, .8), (band(S("item_coins_01"), 800), .28, .7))


def doorbell():
    x = mix((mallet(784, .9), 0, 1), (mallet(659.3, 1.1), .26, .9)); return reverb(x, HALL, .22).mean(1)


def delivery():
    """The side door of a van rolls open and hits its stop."""
    d = .62; t = tt(d); roll = band(noise(d), 160, 1100) * (.25 + .75 * (t / d) ** 1.6) * (1 + .5 * np.sin(2 * np.pi * (14 + 16 * t) * t)); rattle = np.zeros(secs(d))
    for k in range(16): add(rattle, rub(.03, 900, 4200, .006), .03 + k * .036 + rng.random() * .012, .35 + .4 * k / 16)
    return mix((roll, 0, .55), (rattle, 0, .8), (pitch(S("door_close_03"), .74), d - .02, 1.5), (thump(120, 48, .25, .07), d, .9))


def carton(up):
    if up: return mix((band(S("cloth1"), 120, 3500), 0, 1), (band(S("card-shove-4"), 200, 2600), .05, .7))
    k = int(rng.integers(1, 4)); return mix((pitch(band(S(f"bookPlace{k}"), hi=3000), .64), 0, 1), (thump(128, 58, .16, .040), .012, .9), (rub(.12, 260, 1700, .026), .008, .7), (rub(.05, 260, 1700, .012), .075, .3))


def put(i): return mix((pitch(band(S(f"bookPlace{i}"), 140, 5200), 1.0 + i * .06), 0, 1), (rub(.05, 500, 3600, .010), .004, .18))
def take(i): return band(trim(R(("card-slide-5", "card-slide-8", "card-shove-2")[i]), front=-20), 220, 5200)
def fold(i): return band(pitch(S(("cards-pack-open-1", "card-fan-1", "card-shove-4")[i]), .80), 160, 4800)
def label(): return mix((S("card-place-2"), 0, 1), (S("switch30.wav"), .17, .35))


def tape():
    """Packing tape pulled off the roll: torn glue makes hundreds of tiny snaps."""
    d = .92; n = secs(d); t = tt(d); rate = 210 + 260 * t / d; clicks = np.zeros(n); i = 0.
    while i < n - 1: clicks[int(i)] = .5 + rng.random(); i += SR / rate[int(i)] * (.55 + .9 * rng.random())
    body = band(np.convolve(clicks, np.exp(-np.arange(90) / 14.) * rng.standard_normal(90), "same"), 900, 7600); hum = band(clicks, 180, 900) * 2.2
    e = np.minimum(1, t / .05) * (.72 + .28 * np.sin(2 * np.pi * 3.1 * t + 1)) * np.where(t > d - .06, np.maximum(0, (d - t) / .06), 1)
    return mix(((body + hum) * e, 0, 1), (rub(.05, 1200, 9000, .010), d - .015, 3.2), (S("card-place-1"), d + .05, .5))


def printer():
    d = .62; t = tt(d); step = np.sin(2 * np.pi * 415 * t) + .5 * np.sign(np.sin(2 * np.pi * 830 * t)) * .5; gate = (np.sin(2 * np.pi * 23 * t) > -.55) * 1.0; gate = band(gate, hi=300)
    x = band(step * gate, 250, 3600) * .5 + band(noise(d), 2200, 8000) * .22 * gate; return mix((fade(x, .01, .03), 0, 1), (rub(.05, 1500, 9000, .012), d + .02, 1.6))


def receipt():
    """A small thermal printer: the motor whines line by line, then the paper is torn off."""
    d = .72; t = tt(d); line = 1 / 24; f = 610 * (1 + .012 * np.sin(2 * np.pi * 3.1 * t)); motor = np.sin(2 * np.pi * np.cumsum(f) / SR) + .45 * np.sin(2 * np.pi * np.cumsum(f * 2.01) / SR) + .30 * np.sign(np.sin(2 * np.pi * np.cumsum(f * .5) / SR)); at = (t % line) / line; gate = np.clip((at - .06) * 14, 0, 1) * np.clip((.86 - at) * 14, 0, 1)
    busy = np.interp(np.floor(t / line), np.arange(24), rng.uniform(.45, 1, 24)); x = band(motor * gate, 400, 5200) * .34 + band(noise(d), 2600, 9500) * .30 * gate * busy
    return mix((fade(x, .008, .02), 0, 1), (rub(.09, 1800, 10000, .020), d + .07, 1.5))


def bubble():
    x = band(noise(.5), 2600, 9000) * .035 * np.interp(tt(.5), [0, .1, .4, .5], [0, 1, 1, 0])
    for k in range(9): f = 700 + rng.random() * 900; t = tt(.04); add(x, (np.sin(2 * np.pi * f * t * (1 + 2 * t)) * np.exp(-t / .006) + rub(.04, 1500, 7000, .0025) * .5), .02 + rng.random() * .40, .35 + rng.random() * .65)
    return x


def paper(i): return band(S(("bookFlip2", "card-slide-6", "paper_04")[i]), 400, 9000)


# ---- workbench

def part(i): return mix((band(S(("item_misc_04", "lock_02", "metal_11")[i]), 200, 7500), 0, 1), (thump(260, 150, .05, .012), .004, .35))
def snap(i): c = S(("switch1.wav", "switch3.wav", "metalLatch")[i]); return mix((band(c, 250, 9000), 0, 1), (band(pitch(c, .86), 250, 8000), .062 + i * .012, .8), (thump(300, 170, .05, .012), .064, .3))
def unplug(i): c = S(("lock_02", "switch5.wav")[i]); return mix((band(c, 300, 8000), 0, 1), (band(S("card-slide-4"), 400, 6000), .03, .5))
def plug(): return mix((S("card-place-1"), 0, .7), (band(S("switch30.wav"), 300, 9000), .07, 1), (thump(320, 190, .04, .010), .07, .3))


def screw():
    """A small electric screwdriver: the motor runs up, then the clutch slips."""
    d = .52; t = tt(d); f = 118 * (1 - np.exp(-t / .05)) + 14 * t / d; f = np.where(t > .43, f * .72, f); ph = 2 * np.pi * np.cumsum(f) / SR
    m = sum(np.sin(ph * k + k * k) / k ** .8 for k in (1, 2, 3, 5, 6, 8, 11, 13)); w = band(noise(d), 1800, 6500) * .35 * (1 + .6 * np.sin(ph * 2)); x = band(m, 180, 5200) * .32 + w
    x = fade(x, .02, .05)
    out = mix((x, 0, 1), (S("switch_01"), 0, .4))
    for k in range(3): add(out, rub(.03, 1200, 7000, .005) + thump(420, 300, .03, .006) * .5, .415 + k * .035, 1.1)
    return out


def fan_up(d, top=1.0):
    t = tt(d); r = 1 - np.exp(-t / .55); x = coloured(secs(d), 1.0); lo = band(x, 90, 420) * r ** 1.5; hi = band(x, 500, 2600) * r ** 3 * .5; ph = 2 * np.pi * np.cumsum(172 * r) / SR; hum = (np.sin(ph) + .5 * np.sin(2 * ph) + .3 * np.sin(7 * ph)) * r ** 2 * .10
    return (lo * .55 + hi * 1.5 + hum) * top * np.interp(t, [0, d - .9, d], [1, 1, 0])


def power(beeps):
    x = mix((S("switch_01"), 0, .9), (S("lock_02"), .16, .30), (fan_up(2.9), .10, .34))
    for at, d in beeps: add(x, band(tone(985, d, .003, .01, (1, .33, .2, .12)), hi=4500), at, .16)
    return x


def air():
    x = S("sfx100v2_air_02"); y = band(noise(.75), 2500, 11000) * np.interp(tt(.75), [0, .02, .5, .75], [0, 1, .85, 0]); return mix((x, 0, .8), (y, .02, .10))


def panel(i): return mix((band(S(("metal_sheet_05", "metal_close_01")[i]), 140, 5000), 0, 1), (thump(190, 95, .10, .025), .01, .5))
def wipe(i): return band(S(("cloth4", "cloth2")[i]), 250, 6000)


# ---- building, door, street

def furniture(): d = .55; t = tt(d); s = band(noise(d), 180, 1500) * (1 + .55 * np.sin(2 * np.pi * 31 * t)) * np.interp(t, [0, .08, .4, .55], [0, 1, .8, 0]); return mix((s, 0, .35), (pitch(S("wood_hit_09"), .85), .46, 1.4), (band(S("wood_slam_02"), hi=3000), .47, .7))
def sign(): return mix((band(S("wood_hit_05"), 200, 5000), 0, 1), (band(S("wood_hit_06"), 300, 6000), .11, .45), (band(S("item_misc_05"), 1500, 9000), .02, .15))


def slide():
    d = 1.05; t = tt(d); v = np.sin(np.pi * np.clip(t / d, 0, 1)) ** .8; ph = 2 * np.pi * np.cumsum(62 + 58 * v) / SR
    m = (np.sin(ph) + .6 * np.sin(2 * ph + 1) + .35 * np.sin(5 * ph) + .2 * np.sin(9 * ph)) * .22; w = band(noise(d), 350, 2400) * .30 * v ** 1.4; return mix(((m + w) * v, 0, 1), (thump(150, 80, .08, .02), d - .06, .5), (rub(.05, 300, 2000, .012), d - .06, .5))


def thunder(i):
    x = pitch(R("sfx100v2_thunder_01"), (1.0, .80)[i]); d = 6.5; t = tt(d); r = band(coloured(secs(d), 2.0, 25), 28, 190); e = np.zeros(len(t))
    for k in range(9): c = .5 + rng.random() * 4.2; e += np.exp(-((t - c) / (.18 + rng.random() * .5)) ** 2) * (1 - c / 6.5)
    return mix((x, 0, 1), (r * e * np.interp(t, [0, 5, 6.5], [1, .5, 0]), .15, .20))


def van():
    """Idling diesel: four soft knocks per turn, no two alike. Pitch and loudness follow the speed in the game."""
    d = 3.0; n = secs(d); per = SR / 27.0; x = np.zeros(n + 4000); k = 0; i = 0.
    kn = [.92, 1.0, .85, .97]
    count = int(round(n / per)); per = n / count
    for k in range(count): p = np.exp(-np.arange(3000) / 420.) * np.sin(2 * np.pi * (74 + 5 * (k % 2)) * np.arange(3000) / SR) + .30 * np.exp(-np.arange(3000) / 110.) * np.sin(2 * np.pi * 410 * np.arange(3000) / SR); a = kn[k % 4] * (1 + .10 * (rng.random() - .5)); j = int(k * per); x[j:j + 3000] += p * a
    x[:4000] += x[n:n + 4000]; x = x[:n]; h = np.fft.irfft(np.fft.rfft(coloured(n, 1.2)) * (np.fft.rfftfreq(n, 1 / SR) > 250) * (np.fft.rfftfreq(n, 1 / SR) < 3200), n); g = np.convolve(np.concatenate([np.abs(x)] * 2), np.ones(200) / 200, "same")[n // 2:n // 2 + n]; g = np.roll(g, n // 2)
    y = np.concatenate([x + h * .10 * (0.4 + g)] * 2); return band(y, 45, 3000)[n:]


def step(i, kind):
    if kind == "street": return band(S(f"Fantozzi-Stone{'LR'[i % 2]}{i // 2 + 1}"), 90, 6500)
    if kind == "hard": return mix((band(S(("footstep00", "footstep01", "footstep03", "footstep07", "footstep08")[i]), 70, 5200), 0, 1), (rub(.05, 1200, 5200, .010), .004, .06))
    if kind == "wood": return mix((band(S(("sfx100v2_footstep_wood_01", "sfx100v2_footstep_wood_02", "sfx100v2_footstep_wood_03", "sfx100v2_footstep_wood_04", "footstep04")[i]), 70, 4200), 0, 1), (thump(150, 90, .07, .018), .006, .05))
    return band(S(("footstep05", "footstep06", "footstep09", "footstep02")[i]), 60, 900)


# ---- interface

def click(): return mix((mallet(1046, .05) * .5, 0, 1), (rub(.012, 1800, 8000, .002), 0, .5))
def page(up): f = (523.3, 784) if up else (784, 523.3); return mix((mallet(f[0], .18), 0, .7), (mallet(f[1], .24), .055, .8), (rub(.10, 1200, 5200, .03, .02), 0, .10))
def no(): return band(mix((tone(247, .09, .004, .03, (1, .35, .15)), 0, 1), (tone(208, .14, .004, .06, (1, .35, .15)), .10, 1)), hi=2400)
def chime(notes, gap, d, wet=.25, bright=.8):
    x = np.zeros(secs(gap * len(notes) + d))
    for i, f in enumerate(notes): add(x, bell(f, d, bright, ((1, 1, 1), (2, .28, .55), (3.01, .10, .35), (5.4, .05, .15))), i * gap, 1 - .06 * i)
    return fade(reverb(x, LONG, wet), .001, .2)


def goal(): return chime((523.3, 659.3, 784, 1046.5), .095, 1.3)
def reach():
    a = chime((392, 523.3, 659.3, 784, 1046.5, 1318.5), .085, 1.9, .35); t = np.arange(len(a)) / SR; pad = np.zeros(len(a))
    for f in (261.6, 329.6, 392, 493.9): pad += np.sin(2 * np.pi * f * t) + .3 * np.sin(2 * np.pi * f * 2.003 * t)
    pad *= np.interp(t, [0, .5, 1.2, len(a) / SR], [0, 1, .8, 0]) * .055; return a + reverb(pad, LONG, .5, False)


# ---- background

def stereo(f): return np.stack([f(0), f(1)], 1)


def hum():
    """The shop when nobody speaks: ventilation, lamps, a fridge somewhere behind the wall."""
    d = 20.; n = secs(d + 2); t = np.arange(n) / SR; base = coloured(n, 1.6)
    def side(c): return band(base * .75 + coloured(n, 1.6) * .66, 45, 260) * .8 + band(coloured(n, 1.0), 260, 2400) * .16 * (1 + .12 * np.sin(2 * np.pi * t / 7 + c)) + .05 * np.sin(2 * np.pi * 100 * t) + .02 * np.sin(2 * np.pi * 200 * t)
    return loop(stereo(side), d)


def bird(kind):
    """One call of a small bird, as falling or rising whistles."""
    out = np.zeros(secs(1.6)); at = 0.; f = 3100 + rng.random() * 1400
    for k in range(int(rng.integers(3, 9)) if kind == 0 else int(rng.integers(2, 5))):
        d = .045 + rng.random() * .05 if kind == 0 else .11 + rng.random() * .10; t = tt(d); sweep = (rng.random() - .4) * 1500 if kind == 0 else -700 - rng.random() * 500
        w = np.sin(2 * np.pi * np.cumsum(f + sweep * t / d + 60 * np.sin(2 * np.pi * 28 * t)) / SR) * np.sin(np.pi * t / d) ** 1.3; add(out, w, at, .6 + .4 * rng.random()); at += d + (.03 + rng.random() * .05 if kind == 0 else .06)
        if at > 1.4: break
    return out


def babble(d, voices, seed, lo=180, hi=2600):
    """Many people talking at once, no words to be made out: vowels sung by a buzzing source through moving resonances."""
    r = np.random.default_rng(seed); n = secs(d); out = np.zeros((n, 2)); vowels = ((730, 1090, 2440), (530, 1840, 2480), (270, 2290, 3010), (570, 840, 2410), (300, 870, 2240), (490, 1350, 1690), (660, 1720, 2410))
    for v in range(voices):
        female = v % 2; f0 = (205 if female else 118) * (1 + .18 * (r.random() - .5)); at = r.random() * 1.5; pan = r.random(); x = np.zeros(n); near = .35 + .65 * r.random()
        while at < d:
            phrase = 1.0 + r.random() * 2.6; end = min(d, at + phrase); p = at
            while p < end:
                s = .09 + r.random() * .14; m = secs(s); t = np.arange(m) / SR; g = f0 * (1.12 - .25 * (p - at) / phrase) * (1 + .10 * (r.random() - .5)); ph = 2 * np.pi * np.cumsum(g * (1 + .03 * np.sin(2 * np.pi * 5 * t))) / SR
                src = sum(np.sin(ph * k) / k for k in range(1, int(3400 / g))); y = np.zeros(m)
                for j, fr in enumerate(vowels[int(r.integers(len(vowels)))]): fr *= 1.14 if female else 1; q = signal.iirpeak(fr, fr / (90 + 60 * j), fs=SR); y += signal.lfilter(*q, src) * (1, .55, .22)[j]
                if r.random() < .35: h = r.standard_normal(m) * .05; y += signal.sosfilt(signal.butter(2, 3500, "highpass", fs=SR, output="sos"), h)
                i = secs(p); k = min(m, n - i); x[i:i + k] += (y * np.sin(np.pi * np.minimum(1, t / s)) ** .7)[:k] * (.6 + .4 * r.random()); p += s * (.92 + .5 * (r.random() < .16))
            at = end + .4 + r.random() * 2.8
        out[:, 0] += x * np.cos(pan * np.pi / 2) * near; out[:, 1] += x * np.sin(pan * np.pi / 2) * near
    return band(out, lo, hi)


def crowd(): d = 30.; x = babble(d + 2, 14, 41, 180, 1900); return loop(reverb(x / x.std(), room(.9, 3000, 200, .015, 8), .8, False), d)


def street():
    d = 44.; n = secs(d + 2); t = np.arange(n) / SR; far = np.zeros((n, 2)); base = coloured(n, 1.5)
    for c in range(2): far[:, c] = band(base * .7 + coloured(n, 1.5) * .7, 60, 520) + band(coloured(n, 1.0), 500, 1800) * .10
    x = far / far.std() * .55 * (1 + .22 * np.sin(2 * np.pi * t / 14.7) + .12 * np.sin(2 * np.pi * t / 6.1 + 2))[:, None]
    for k in range(5): # a car in the next street
        at, w, pan = 3 + k * 8.4 + rng.random() * 3, 2.4 + rng.random() * 1.4, rng.random(); s = band(coloured(n, 1.1), 90, 900) * np.exp(-((t - at) / w) ** 2) * .55; x[:, 0] += s * np.cos(pan * np.pi / 2); x[:, 1] += s * np.sin(pan * np.pi / 2)
    birds = np.zeros((n, 2))
    for k in range(17): b = bird(k % 3 // 2); at, pan, g = rng.random() * (d - 1.6), rng.random(), .05 + .13 * rng.random() ** 2; birds[secs(at):secs(at) + len(b), 0] += b * g * np.cos(pan * np.pi / 2); birds[secs(at):secs(at) + len(b), 1] += b * g * np.sin(pan * np.pi / 2)
    talk = babble(d + 2, 5, 77, 250, 1700); x += reverb(birds, LONG, .7, False) + reverb(talk / talk.std() * .10, LONG, .8, False); return loop(x, d)


def night():
    """The street late in the evening: less traffic, a few crickets."""
    d = 32.; n = secs(d + 2); t = np.arange(n) / SR; x = np.stack([band(coloured(n, 1.7), 50, 380) for _ in range(2)], 1); x = x / x.std() * .42 * (1 + .2 * np.sin(2 * np.pi * t / 10.6))[:, None]
    for c, (f, rate, ph) in enumerate(((4150, 2.6, 0), (4520, 2.1, 1.7))):
        chirp = np.sin(2 * np.pi * f * t) * (np.sin(2 * np.pi * rate * t + ph) > .35) * np.maximum(0, np.sin(2 * np.pi * 31 * t)) * (np.sin(2 * np.pi * t / 9.3 + ph) > -.2); x[:, c] += band(chirp, 3000) * .030; x[:, 1 - c] += band(chirp, 3000) * .012
    return loop(x, d)


def rain(): 
    d = 24.; n = secs(d + 2); x = np.stack([band(coloured(n, .6), 500, 9000) for _ in range(2)], 1); x /= x.std(); out = x * .33 + np.stack([band(coloured(n, 1.4), 120, 700) for _ in range(2)], 1) * .20
    drops = np.zeros((n, 2)); ks = [np.sin(2 * np.pi * (900 + 260 * k) * tt(.03) * (1 + 3 * tt(.03))) * np.exp(-tt(.03) / .004) for k in range(12)]
    for _ in range(int(d * 95)): i = int(rng.integers(0, n - 1400)); k = ks[int(rng.integers(12))]; p = rng.random(); a = .10 + rng.random() ** 3 * .9; drops[i:i + len(k), 0] += k * a * np.cos(p * np.pi / 2); drops[i:i + len(k), 1] += k * a * np.sin(p * np.pi / 2)
    return loop(out + drops * .40, d)


def pcfan():
    d = 6.; n = secs(d); f = np.fft.rfftfreq(n, 1 / SR); a = np.zeros(len(f)); k = f > 70; a[k] = f[k] ** -.55 * np.exp(-(f[k] / 1900) ** 1.2); x = np.fft.irfft(a * np.exp(2j * np.pi * rng.random(len(f))), n); x /= x.std(); t = np.arange(n) / SR
    return x + .22 * np.sin(2 * np.pi * 172 * t) + .10 * np.sin(2 * np.pi * 344 * t) + .05 * np.sin(2 * np.pi * 1204 * t)


# ---- the main switch, thieves, letters

def power_out():
    """The main switch trips: a hard clack in a metal box, and the relays behind it fall off."""
    return mix((band(pitch(S("metal_close_01"), .82), 90, 5200), 0, 1), (thump(170, 58, .22, .06), .004, .9), (band(S("switch1.wav"), 300, 8000), .055, .6), (band(pitch(S("switch3.wav"), .8), 200, 7000), .10, .45))


def power_down():
    """All the fans and transformers of the shop run out."""
    d = 2.6; t = tt(d); fall = np.exp(-t / .75); f = 100 * (.22 + .78 * fall); ph = 2 * np.pi * np.cumsum(f) / SR; hum = (np.sin(ph) + .55 * np.sin(2 * ph) + .28 * np.sin(4 * ph + .5) + .12 * np.sin(7 * ph)) * fall ** 1.2
    whirl = 2 * np.pi * np.cumsum(620 * fall + 60) / SR; air = band(noise(d), 250, 2600) * fall ** 1.6
    return mix((hum * .8, 0, 1), (np.sin(whirl) * .10 * fall, 0, 1), (air * .35, 0, 1)) * np.interp(t, [0, .02, d - .2, d], [0, 1, 1, 0])


def power_back():
    """The lever goes in, the hum returns, and the lamps tick as they start."""
    d = 1.7; t = tt(d); rise = 1 - np.exp(-t / .22); f = 100 * (.45 + .55 * rise); ph = 2 * np.pi * np.cumsum(f) / SR; hum = (np.sin(ph) + .5 * np.sin(2 * ph) + .22 * np.sin(4 * ph)) * rise * np.interp(t, [0, .5, d], [1, .8, 0])
    ticks = [(band(pitch(S("switch30.wav"), 1.25 + .1 * i), 900, 9000), .16 + g, .30 - .04 * i) for i, g in enumerate((0, .16, .22, .41))]
    return mix((band(pitch(S("metalLatch"), .78), 120, 6000), 0, 1), (thump(200, 72, .16, .045), .01, .8), (hum * .38, .05, 1), *ticks)


def pocket(): return band(mix((S("cloth1"), 0, 1), (S("card-slide-4"), .10, .5)), 220, 6000)
def alarm(): return mix(*[(tone(f, .10, .004, .03, (1, .42, .22, .08)), at, .9) for at, f in ((0, 1397), (.12, 1760), (.36, 1397), (.48, 1760))])
def caught(): return mix((mallet(587.3, .4), 0, .8), (mallet(740, .4), .08, .85), (mallet(880, .5), .16, 1), (band(S("cloth2"), 250, 6000), 0, .35))
def letter(): return mix((band(S("bookFlip2"), 400, 9000), 0, .9), (mallet(784, .5), .10, .8), (mallet(1174.7, .6), .20, .7))


# name: (maker, variants, loudness of the file, volume in the game in dB, spread of pitch, reach in metres, bus)
many = lambda f, n: [lambda i=i: f(i) for i in range(n)]
LIST = {
    "click": ([click], -20, -9, .03), "open": ([lambda: page(True)], -20, -11, .02), "close": ([lambda: page(False)], -20, -12, .02), "no": ([no], -20, -8, .02),
    "note": ([lambda: mix((mallet(880, .4), 0, 1), (mallet(1318.5, .45), .07, .6))], -20, -10, .01), "note-bad": ([lambda: mix((mallet(494, .4), 0, 1), (mallet(392, .5), .11, .9))], -20, -7, .01), "ask": ([lambda: mix((mallet(659.3, .3), 0, .8), (mallet(988, .4), .10, 1))], -20, -7, .02),
    "goal": ([goal], -18, -5, 0), "level": ([reach], -17, -6, 0),
    "coin": ([lambda: S("item_coins_01"), lambda: pitch(S("item_gem_02"), .9)], -20, -10, .06), "note-money": ([lambda: S("card-slide-6"), lambda: S("bookFlip3"), lambda: S("card-place-3")], -20, -8, .06),
    "step-street": (many(lambda i: step(i, "street"), 6), -22, -12, .06), "step-hard": (many(lambda i: step(i, "hard"), 5), -22, -14, .06), "step-wood": (many(lambda i: step(i, "wood"), 5), -22, -14, .06), "step-carpet": (many(lambda i: step(i, "carpet"), 4), -22, -18, .06),
    "box-put": (many(lambda i: put(i + 1), 3), -20, -7, .07), "box-take": (many(take, 3), -20, -7, .07), "carton-pick": ([lambda: carton(True)], -20, -7, .06), "carton-put": ([lambda: carton(False) for _ in range(3)], -18, -8, .06), "fold": (many(fold, 3), -20, -8, .05), "label": ([label], -20, -8, .04),
    "beep": ([beep], -20, -9, .004), "card": ([card], -20, -10, 0), "cash": ([cash], -20, -7, .03), "drawer": ([drawer], -19, -8, .03), "wrong": ([wrong], -20, -8, 0), "sale": ([sale], -19, -11, .01), "deskbell": ([ring], -19, -9, .004), "doorbell": ([doorbell], -20, -14, .0),
    "delivery": ([delivery], -17, -6, .02, 26), "part-put": (many(part, 3), -20, -7, .06), "part-click": (many(snap, 3), -20, -9, .04), "part-take": (many(unplug, 2), -20, -7, .05), "screw": ([screw], -20, -8, .05), "plug": ([plug], -20, -6, .05), "wipe": (many(wipe, 2), -21, -6, .06), "air": ([air], -20, -10, .05), "panel": (many(panel, 2), -20, -7, .04),
    "poweron": ([lambda: power([(1.15, .13)])], -19, -9, 0), "powerbad": ([lambda: power([(1.0, .11), (1.28, .11), (1.56, .11)])], -19, -9, 0), "switch": ([lambda: S("switch_01"), lambda: S("switch_02")], -20, -5, .05), "ready": ([lambda: chime((784, 1046.5), .12, .9, .15)], -20, -7, 0),
    "bubble": ([bubble, bubble], -20, -7, .05), "paper": (many(paper, 3), -21, -8, .05), "tape": ([tape], -18, -10, .03), "printer": ([printer], -20, -8, .01), "receipt": ([receipt], -21, -11, .02), "furniture": ([furniture], -18, -6, .05), "sign": ([sign], -20, -5, .03),
    "key": (many(key, 8), -25, -12, .035, 9), "mouse": (many(mouse, 3), -27, -13, .03, 8),
    "slide": ([slide], -20, -15, .03), "thunder": (many(thunder, 2), -15, -2, .05, 14, "Street"), "van": ([van], -20, -2, 0, 34, "Street"),
    "power-out": ([power_out], -17, -5, 0, 30), "power-down": ([power_down], -20, -7, 0), "power-back": ([power_back], -18, -4, 0, 30), "pocket": ([pocket], -24, -14, .06, 7), "alarm": ([alarm], -20, -6, 0), "caught": ([caught], -20, -5, 0), "letter": ([letter], -21, -7, 0),
    "pcfan": ([pcfan], -20, -19, .02, 5), "room": ([hum], -24, -18, 0, 14, "Ambience"), "street": ([street], -22, -7, 0, 14, "Street"), "night": ([night], -22, -12, 0, 14, "Street"), "crowd": ([crowd], -22, -8, 0, 14, "Ambience"), "rain": ([rain], -21, -6, 0, 14, "Street"),
}
LOOPS = {"van", "pcfan", "room", "street", "night", "crowd", "rain"}


def make(name):
    import zlib
    dsp.rng = globals()["rng"] = np.random.default_rng(zlib.crc32(name.encode())); makers, db = LIST[name][:2]; files, lengths = [], []
    for i, f in enumerate(makers):
        x = f(); file = f"{name}{'-' + str(i + 1) if len(makers) > 1 else ''}.ogg"
        if name in LOOPS: x = level(x, db, 2.0)
        else: x = level(fade(trim(x, -52, .001, .05, -40) if x.ndim == 1 else x), db)
        write(os.path.join(OUT, file), x, 4 if name in LOOPS else 5); files.append(file); lengths.append((len(x) / SR, float(np.abs(x).max()), loud(x)))
    return name, files, lengths


def entries(done):
    path = os.path.join(ROOT, "Game", "Data", "sounds.json"); data = json.load(open(path, encoding="utf-8")) if os.path.exists(path) else {}
    for name, files, _ in done:
        e = LIST[name]; d = {"Files": files, "Db": e[2], "Spread": e[3]}
        if len(e) > 4 and e[4] != 14: d["Reach"] = e[4]
        if len(e) > 5: d["Bus"] = e[5]
        data[name] = d
    order = [k for k in LIST if k in data] + [k for k in data if k not in LIST]
    with open(path, "w", encoding="utf-8", newline="\n") as f: f.write("{\n" + ",\n".join(f'  "{k}": {json.dumps(data[k])}' for k in order) + "\n}\n")


if __name__ == "__main__":
    names = sys.argv[1:] or list(LIST)
    with cf.ProcessPoolExecutor(12) as ex: done = list(ex.map(make, names))
    entries(done)
    for name, files, ls in done: print(f"{name:12s} {len(files)}  " + "  ".join(f"{a:.2f}s peak {p:.2f} loud {l:.0f}" for a, p, l in ls))
