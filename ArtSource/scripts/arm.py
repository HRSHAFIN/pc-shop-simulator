"""Puts the surface maps of the Poly Haven models in order: red = shade in corners, green = roughness, blue = metal, as the game reads them.
In some of them the red part is empty (0) or the picture is only grey roughness; then the game would see deep shade or half metal everywhere.
Usage: arm.py [write]   Without "write" it only lists what is wrong."""
import glob, json, os, sys
import numpy as np
from PIL import Image
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")); SRC = os.path.join(ROOT, "ArtSource", "polyhaven"); DST = os.path.join(ROOT, "Game", "Assets", "Textures", "Props")
KIND = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}; WIDE = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}
write = "write" in sys.argv[1:]


def read(g, blob, i):
    a = g["accessors"][i]; v = g["bufferViews"][a["bufferView"]]; k = KIND[a["componentType"]]; w = WIDE[a["type"]]; step = v.get("byteStride", 0) or w * np.dtype(k).itemsize; at = v.get("byteOffset", 0) + a.get("byteOffset", 0)
    raw = np.frombuffer(blob, np.uint8, (a["count"] - 1) * step + w * np.dtype(k).itemsize, at)
    return np.stack([raw[n * step:n * step + w * np.dtype(k).itemsize] for n in range(a["count"])]).view(k).reshape(-1, w) if step != w * np.dtype(k).itemsize else raw.view(k).reshape(-1, w)


def seen(g, blob, number, red):
    """What the model shows of the red channel: its average, weighted by the area of the triangles."""
    total = area = 0.0
    for mesh in g["meshes"]:
        for p in mesh["primitives"]:
            if p.get("material") != number or "TEXCOORD_0" not in p["attributes"]: continue
            at, uv, tri = read(g, blob, p["attributes"]["POSITION"]), read(g, blob, p["attributes"]["TEXCOORD_0"]), read(g, blob, p["indices"]).reshape(-1, 3).astype(np.int64)
            size = np.linalg.norm(np.cross(at[tri[:, 1]] - at[tri[:, 0]], at[tri[:, 2]] - at[tri[:, 0]]), axis=1); mid = uv[tri].mean(1) % 1; h, w = red.shape
            total += float((red[(mid[:, 1] * h).astype(int) % h, (mid[:, 0] * w).astype(int) % w] * size).sum()); area += float(size.sum())
    return total / area if area else 1.0


for f in sorted(glob.glob(os.path.join(SRC, "*", "*.gltf"))):
    g = json.load(open(f, encoding="utf8")); blob = open(os.path.join(os.path.dirname(f), g["buffers"][0]["uri"]), "rb").read()
    for i, m in enumerate(g.get("materials", [])):
        p = m.get("pbrMetallicRoughness", {}); t = p.get("metallicRoughnessTexture"); out = os.path.join(DST, m["name"] + "_arm.jpg")
        if not t or not os.path.exists(out): continue
        a = np.asarray(Image.open(os.path.join(os.path.dirname(f), g["images"][g["textures"][t["index"]]["source"]]["uri"].replace("%20", " "))).convert("RGB")).copy(); why = []
        grey = float(np.abs(a[..., 0].astype(int) - a[..., 1]).mean()) < 2; ao = seen(g, blob, i, a[..., 0] / 255.0)
        if grey: a[..., 0] = 255; why.append("grey roughness only")
        elif ao < 0.18: a[..., 0] = 255; why.append(f"no shade in it ({ao:.2f})")
        if p.get("metallicFactor", 1) == 0 and a[..., 2].max() > 3: a[..., 2] = 0; why.append("not metal")
        print(f'{m["name"]:46} shade {ao:.2f}  {", ".join(why)}')
        if write and why: Image.fromarray(a).save(out, quality=92, subsampling=0)
