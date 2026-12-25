"""Joins the pictures of shopwindows.py into one sheet: a row per shop, a column per depth. Also makes a preview.
Shops that were not rendered again keep their row of the old sheet. Args: dir [sheet.png] [preview.jpg]"""
import glob, os, sys
import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt

WIDTHS = {0: 6.6, 1: 5.6, 2: 4.95, 3: 7.25, 4: 4.6, 7: 3.7, 8: 7.7, 9: 5.8, 10: 2.8, 11: 5.2, 13: 5.0}
src = sys.argv[1]; rows = sorted(WIDTHS); W, H = 1280, 640
old = np.asarray(Image.open(sys.argv[2]).convert("RGBA")) if len(sys.argv) > 2 and os.path.exists(sys.argv[2]) else None


def load(r, i):
    if old is not None and not os.path.exists(f"{src}/{r:02d}_{i}.png"): y = rows.index(r) * H; return old[y:y + H, i * W:(i + 1) * W].copy()
    a = np.asarray(Image.open(f"{src}/{r:02d}_{i}.png").convert("RGBA")).copy(); a[a[..., 3] < 6] = 0
    # Clear pixels take the colour of their neighbour, so smaller versions of the picture have no dark seams.
    solid = a[..., 3] > 200
    if solid.any() and not solid.all(): near = distance_transform_edt(~solid, return_distances=False, return_indices=True); rgb = a[..., :3][near[0], near[1]]; a[..., :3] = np.where(solid[..., None], a[..., :3], rgb)
    return a


sheet = np.zeros((H * len(rows), W * 3, 4), np.uint8); views = []
for y, r in enumerate(rows):
    layers = [load(r, i) for i in range(3)]; layers[2][..., 3] = 255
    for i, a in enumerate(layers): sheet[y * H:(y + 1) * H, i * W:(i + 1) * W] = a
    c = layers[2][..., :3].astype(float)
    for a in (layers[1], layers[0]): k = a[..., 3:] / 255; c = c * (1 - k) + a[..., :3] * k
    views.append(Image.fromarray(c.astype(np.uint8)).resize((int(WIDTHS[r] * 130), 390), Image.LANCZOS))
if len(sys.argv) > 2: Image.fromarray(sheet).save(sys.argv[2], optimize=False, compress_level=6); print("sheet", sheet.shape, round(os.path.getsize(sys.argv[2]) / 1e6, 1), "MB")
if len(sys.argv) > 3:
    rowsv, at, line = [], 0, []
    for v in views:
        if at + v.width > 2000: rowsv.append(line); line, at = [], 0
        line.append(v); at += v.width + 8
    rowsv.append(line); im = Image.new("RGB", (2000, len(rowsv) * 398), "#333")
    for j, l in enumerate(rowsv):
        x = 0
        for v in l: im.paste(v, (x, j * 398)); x += v.width + 8
    im.save(sys.argv[3], quality=90)
