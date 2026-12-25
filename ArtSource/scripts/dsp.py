"""Small sound toolbox: loading, filters, envelopes, reverb, loudness, writing OGG files. Needs numpy, scipy and ffmpeg."""
import os, subprocess
import numpy as np
from scipy import signal

SR = 44100
rng = np.random.default_rng(20260)


def secs(t): return int(round(t * SR))
def tt(d): return np.arange(secs(d)) / SR


def load(path, stereo=False):
    raw = subprocess.run(["ffmpeg", "-v", "quiet", "-i", path, "-ac", "2" if stereo else "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    x = np.frombuffer(raw, np.float32).astype(float)
    return x.reshape(-1, 2) if stereo else x


def band(x, lo=None, hi=None, order=2):
    """Keeps what lies between two frequencies; either may be left out."""
    if lo and hi: s = signal.butter(order, [lo, hi], "bandpass", fs=SR, output="sos")
    elif lo: s = signal.butter(order, lo, "highpass", fs=SR, output="sos")
    else: s = signal.butter(order, hi, "lowpass", fs=SR, output="sos")
    return signal.sosfilt(s, x, axis=0)


def peak_eq(x, f, gain, q=1.0):
    a = 10 ** (gain / 40); w = 2 * np.pi * f / SR; al = np.sin(w) / (2 * q)
    b = np.array([1 + al * a, -2 * np.cos(w), 1 - al * a]); c = np.array([1 + al / a, -2 * np.cos(w), 1 - al / a])
    return signal.lfilter(b / c[0], c / c[0], x, axis=0)


def shelf(x, f, gain):
    """Raises or lowers everything above a frequency."""
    a = 10 ** (gain / 40); w = 2 * np.pi * f / SR; c = np.cos(w); al = np.sin(w) / 2 * np.sqrt(2); q = 2 * np.sqrt(a) * al
    b = np.array([a * ((a + 1) + (a - 1) * c + q), -2 * a * ((a - 1) + (a + 1) * c), a * ((a + 1) + (a - 1) * c - q)]); d = np.array([(a + 1) - (a - 1) * c + q, 2 * ((a - 1) - (a + 1) * c), (a + 1) - (a - 1) * c - q]); return signal.lfilter(b / d[0], d / d[0], x, axis=0)


def pitch(x, factor):
    """Plays a recording faster (above 1) or slower."""
    n = int(len(x) / factor); return np.interp(np.arange(n) * factor, np.arange(len(x)), x)


def trim(x, db=-46, before=0.002, after=0.03, front=-32):
    """Cuts silence off. The start is cut closer than the end, so that a sound comes at once."""
    e = np.sqrt(np.convolve(x ** 2, np.ones(220) / 220, "same")); on = np.nonzero(e > e.max() * 10 ** (db / 20))[0]; first = np.nonzero(e > e.max() * 10 ** (front / 20))[0]
    if len(on) == 0: return x
    return x[max(0, first[0] - secs(before)):min(len(x), on[-1] + secs(after))]


def fade(x, a=0.002, b=0.012):
    x = x.copy(); n, m = min(secs(a), len(x) // 2), min(secs(b), len(x) // 2)
    w = np.linspace(0, 1, n) if n else np.ones(0); v = np.linspace(1, 0, m) ** 1.5 if m else np.ones(0)
    if x.ndim == 2: w, v = w[:, None], v[:, None]
    if n: x[:n] *= w
    if m: x[-m:] *= v
    return x


def ad(d, attack, decay):
    """Rises quickly, then dies away; decay is the time to fall to about a third."""
    t = tt(d); return np.minimum(1, t / max(attack, 1e-5)) * np.exp(-np.maximum(0, t - attack) / decay)


def noise(d): return rng.standard_normal(secs(d))


def coloured(n, slope, lo=20.0):
    """Noise whose spectrum falls with frequency: slope 0 white, 1 pink, 2 brown."""
    f = np.fft.rfftfreq(n, 1 / SR); a = np.zeros_like(f); k = f > lo; a[k] = f[k] ** (-slope / 2)
    x = np.fft.irfft(a * np.exp(2j * np.pi * rng.random(len(f))), n); return x / x.std()


def add(to, x, at, gain=1.0):
    """Mixes x into to, starting at a time in seconds; what does not fit is left out."""
    i = secs(at); n = min(len(x), len(to) - i)
    if n > 0 and i >= 0: to[i:i + n] += x[:n] * gain
    return to


def mix(*parts):
    """Parts are (sound, start, gain)."""
    end = max(secs(s) + len(x) for x, s, g in parts); out = np.zeros(end)
    for x, s, g in parts: add(out, x, s, g)
    return out


def room(seconds=1.2, bright=5200, dark=180, pre=0.012, seed=3):
    """The echo of a room as a stereo impulse response."""
    r = np.random.default_rng(seed); n = secs(seconds); t = np.arange(n) / SR; out = np.zeros((n + secs(pre), 2))
    for c in range(2):
        x = r.standard_normal(n) * np.exp(-t * 6.9 / seconds); y = band(x, dark, bright); z = band(x, dark, bright * .35) * np.exp(t * 1.4 / seconds); out[secs(pre):, c] = y * .6 + z * .7
        for k in range(9): i = secs(pre * .5 + r.random() * .05); out[i, c] += (r.random() - .5) * 6 * (1 - k / 9)
    return out / np.sqrt((out ** 2).sum(0))


def reverb(x, ir, wet, tail=True):
    s = x if x.ndim == 2 else np.stack([x, x], 1); w = np.stack([signal.fftconvolve(s[:, c], ir[:, c]) for c in range(2)], 1)
    out = np.zeros((len(w) if tail else len(s), 2)); out[:len(s)] += s; out += w[:len(out)] * wet; return out


def weigh(x):
    """The ear's sensitivity, as in the loudness standard BS.1770."""
    s1 = signal.butter(2, 60, "highpass", fs=SR, output="sos"); return peak_eq(signal.sosfilt(s1, x, axis=0), 3200, 4, .6)


def loud(x, window=0.05):
    """Loudness in dB of the loudest moment."""
    y = weigh(x); p = (y ** 2).sum(1) if y.ndim == 2 else y ** 2; n = min(secs(window), len(p)); c = np.concatenate([[0], np.cumsum(p)]); return 10 * np.log10(((c[n:] - c[:-n]) / n).max() + 1e-12)


def level(x, db, window=0.05, top=0.89):
    """Brings a sound to a loudness without letting its peaks clip."""
    x = x * 10 ** ((db - loud(x, window)) / 20); p = np.abs(x).max()
    return np.tanh(x / p * 1.15) / np.tanh(1.15) * top if p > top else x


def loop(x, seconds, blend=1.5):
    """Makes an endless loop: the end is mixed softly into the beginning."""
    n, m = secs(seconds), secs(blend); x = x[:n + m]; out = x[:n].copy(); w = np.sqrt(np.linspace(0, 1, m)); v = np.sqrt(np.linspace(1, 0, m))
    if x.ndim == 2: w, v = w[:, None], v[:, None]
    out[:m] = out[:m] * w + x[n:n + m] * v; return out


def write(path, x, quality=5):
    x = np.clip(x, -1, 1); ch = 2 if x.ndim == 2 else 1; os.makedirs(os.path.dirname(path), exist_ok=True)
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", str(ch), "-i", "-", "-c:a", "libvorbis", "-q:a", str(quality), "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact", path], input=x.astype(np.float32).tobytes(), check=True)
