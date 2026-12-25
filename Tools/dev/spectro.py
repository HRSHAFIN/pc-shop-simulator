"""Draws spectrograms of sounds so that they can be checked by eye: spectro.py OUT.jpg COLS FILE…  Left to right: time; bottom to top: 40 Hz to 16 kHz (log)."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "ArtSource", "scripts"))
from dsp import *
from PIL import Image, ImageDraw
import concurrent.futures as cf
W, H = 300, 150
def pic(p):
    x = load(p); n = 2048; hop = max(64, len(x) // W); x = np.pad(x, n // 2); fr = np.geomspace(40, 16000, H); k = np.clip((fr / (SR / n)).astype(int), 1, n // 2 - 1); win = np.hanning(n); im = np.zeros((H, W))
    for i in range(W):
        a = i * hop
        if a + n > len(x): break
        im[::-1, i] = np.abs(np.fft.rfft(x[a:a + n] * win))[k]
    db = np.clip((20 * np.log10(im / n * 4 + 1e-9) + 88) / 72, 0, 1); rgb = np.stack([np.clip(db * 1.6 - .1, 0, 1), np.clip(db * 1.8 - .75, 0, 1), np.clip(.35 * db + np.maximum(0, db - .8) * 3, 0, 1)], 2)
    pic = Image.fromarray((rgb * 255).astype(np.uint8)); d = ImageDraw.Draw(pic); env = np.abs(x[n // 2:n // 2 + hop * W]); env = env[:len(env) // hop * hop].reshape(-1, hop).max(1) if len(env) >= hop else env
    d.line([(i, H - 1 - v * 45) for i, v in enumerate(env)], fill=(120, 255, 170)); d.text((3, 2), f"{os.path.basename(p)[:-4]}  {(len(x) - n) / SR:.2f}s", fill=(255, 255, 255)); return pic
if __name__ == "__main__":
    files = sys.argv[3:]; cols = int(sys.argv[2])
    with cf.ThreadPoolExecutor(12) as ex: pics = list(ex.map(pic, files))
    s = Image.new("RGB", (cols * (W + 4), -(-len(files) // cols) * (H + 4)), (60, 60, 60))
    for i, p in enumerate(pics): s.paste(p, (i % cols * (W + 4), i // cols * (H + 4)))
    s.save(sys.argv[1], quality=90)
