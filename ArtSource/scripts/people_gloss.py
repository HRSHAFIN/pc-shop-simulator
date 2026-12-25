"""Gloss maps for the characters, from the specular pictures of Microsoft Rocketbox (MIT). They say where skin, lips, eyes, buttons and buckles shine
and where hair and cloth stay dull. The originals are very dark, so the values are stored as a square root. Usage: people_gloss.py SOURCEDIR"""
import glob, os, sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")); OUT = os.path.join(ROOT, "Game", "Assets", "People")


def one(f):
    look, part, _ = os.path.basename(f).rsplit("_", 2); size = 1024 if part == "head" else 512
    im = Image.open(f).convert("L").resize((size, size), Image.Resampling.BOX); v = np.asarray(im, np.float32) / 255
    Image.fromarray((np.sqrt(np.clip(v / 0.6, 0, 1)) * 255 + 0.5).astype(np.uint8)).save(f"{OUT}/{look}_{part}_gloss.jpg", quality=90)
    return os.path.basename(f)


if __name__ == "__main__":
    with ProcessPoolExecutor(10) as ex: print(len(list(ex.map(one, sorted(glob.glob(sys.argv[1] + "/*/*_specular.tga"))))), "gloss maps")
