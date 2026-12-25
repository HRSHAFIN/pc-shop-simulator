"""Checks the sound mix by numbers, after the broadcast rule ITU-R BS.1770.

loudness.py FILE.wav…   recordings made with the pilot command "record": how loud on the whole, and the moments that stick out
loudness.py --effects   every effect as loud as the game plays it with standard settings, next to the listener (needs ffmpeg)

A recording is taken before the master volume and therefore comes out 3.9 dB louder than what the player hears."""
import concurrent.futures as cf, io, json, os, subprocess, sys, warnings
import numpy as np
from scipy.io import wavfile
from scipy.signal import lfilter, welch

warnings.filterwarnings("ignore", category=wavfile.WavFileWarning) # sounds read through a pipe do not know their length
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")); AUDIO = os.path.join(ROOT, "Game", "Assets", "Audio")
db = lambda x: 20 * np.log10(np.maximum(x, 1e-9))
# Settings.cs has the standard volumes, Sound.Apply what is added to each bus.
MASTER = db(.8 ** 2) + 13; BUS = {"Effects": db(.8 ** 2) + 5, "Ambience": db(.6 ** 2) + 4, "Street": db(.6 ** 2) + 4, "Music": db(.45 ** 2) + 3}


def weigh(x, fs):
    """The ear's sensitivity: a shelf for the highs, and the lowest sounds count less."""
    k = np.tan(np.pi * 1681.974 / fs); q = .70718; vh = 10 ** (3.99984 / 20); vb = vh ** .49967; a0 = 1 + k / q + k * k
    x = lfilter([(vh + vb * k / q + k * k) / a0, 2 * (k * k - vh) / a0, (vh - vb * k / q + k * k) / a0], [1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0], x, axis=0)
    k = np.tan(np.pi * 38.1355 / fs); q = .50033; a0 = 1 + k / q + k * k
    return lfilter([1, -2, 1], [1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0], x, axis=0)


def windows(y, fs, length, step):
    n, h = int(length * fs), int(step * fs); return np.array([-.691 + 10 * np.log10((y[i:i + n] ** 2).mean(0).sum() + 1e-12) for i in range(0, max(1, len(y) - n), h)])


def read(source):
    fs, x = wavfile.read(source); x = x.astype(float) / np.iinfo(x.dtype).max; return fs, x if x.ndim == 2 else np.stack([x, x], 1)


def colour(x, fs):
    f, p = welch(x.mean(1), fs, nperseg=min(4096, len(x))); return f"centre {(f * p).sum() / (p.sum() + 1e-15):5.0f} Hz, strongest {f[p.argmax()]:5.0f} Hz"


def recording(path):
    fs, x = read(path); y = weigh(x, fs); L = windows(y, fs, .4, .1); loud = L[L > -70]; mean = lambda v: 10 * np.log10((10 ** (v / 10)).mean()) if len(v) else -99
    whole = mean(loud[loud > mean(loud) - 10]) if len(loud) else -99; M = windows(y, fs, .1, .05); middle = np.median(M)
    print(f"{os.path.basename(path)}: {len(x) / fs:.0f} s, {whole:.1f} LUFS, loudest 3 s {windows(y, fs, 3, .5).max():.1f}, peak {db(np.abs(x).max()):.1f} dB, middle {middle:.1f}")
    left = M.copy(); found = []
    for _ in range(14):
        i = int(left.argmax())
        if left[i] < middle + 5: break
        a = b = i
        while a > 0 and M[a - 1] > middle + 3 and i - a < 20: a -= 1
        while b < len(M) - 1 and M[b + 1] > middle + 3 and b - i < 20: b += 1
        found.append((a * .05, f"  {a * .05:6.2f} s for {(b - a) * .05 + .1:.2f} s: {M[i]:6.1f} LUFS, {colour(x[int(a * .05 * fs):int((b * .05 + .1) * fs)], fs)}")); left[max(0, a - 3):b + 4] = -99
    for _, line in sorted(found): print(line)


def effect(item):
    name, e = item; bus = e.get("Bus", "Effects"); best = None
    for f in e["Files"]:
        fs, x = read(io.BytesIO(subprocess.run(["ffmpeg", "-v", "error", "-i", os.path.join(AUDIO, f), "-f", "wav", "-bitexact", "-"], capture_output=True, check=True).stdout)); x = np.pad(x, ((0, int(.12 * fs)), (0, 0)))
        got = (windows(weigh(x, fs), fs, .1, .025).max() + e["Db"] + BUS[bus] + MASTER, db(np.abs(x).max()) + e["Db"] + BUS[bus] + MASTER, len(x) / fs - .12, colour(x, fs)); best = max(best, got) if best else got
    return best[0], f"{name:14} {best[0]:6.1f} LUFS  peak {best[1]:6.1f} dB  {best[2]:5.1f} s  {bus:8}  {best[3]}"


if __name__ == "__main__":
    if sys.argv[1:] == ["--effects"]:
        with cf.ThreadPoolExecutor(12) as ex:
            for _, line in sorted(ex.map(effect, json.load(open(os.path.join(ROOT, "Game", "Data", "sounds.json"), encoding="utf-8")).items()), reverse=True): print(line)
    else:
        for f in sys.argv[1:]: recording(f)
