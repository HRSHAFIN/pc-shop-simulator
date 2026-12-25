"""Writes Godot import settings: normal maps and roughness as data, light maps as HDR, box art with mipmaps. Run after adding textures."""
import os, sys
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Game", "Assets")
HEAD = '[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[params]\n\n'
def params(name):
    n = name.lower()
    p = {"compress/mode": 2, "compress/high_quality": "true", "compress/normal_map": 2, "compress/hdr_compression": 1, "mipmaps/generate": "true", "roughness/mode": 1, "detect_3d/compress_to": 0, "process/normal_map_invert_y": "false"}
    if "_nor" in n: p["compress/normal_map"] = 1; p["roughness/mode"] = 0
    if n.endswith("_gloss.jpg"): p["compress/high_quality"] = "false"
    if n.endswith(".exr"): p["mipmaps/generate"] = "false"; p["compress/hdr_compression"] = 1
    if "/ui/" in n or "/photos/" in n: p["compress/mode"] = 0
    return p
made = 0
for d, _, fs in os.walk(root):
    for f in fs:
        if not f.lower().endswith((".jpg", ".png", ".webp", ".exr", ".hdr", ".tga")): continue
        path = os.path.join(d, f); imp = path + ".import"
        if os.path.exists(imp) and "--force" not in sys.argv: continue
        rel = "/" + os.path.relpath(path, root).replace("\\", "/")
        if f == "shop_rooms.png":  # three depths beside each other, one shop per row
            open(imp, "w", newline="\n").write('[remap]\n\nimporter="2d_array_texture"\ntype="CompressedTexture2DArray"\n\n[params]\n\ncompress/mode=2\ncompress/high_quality=true\ncompress/lossy_quality=0.7\ncompress/hdr_compression=1\ncompress/channel_pack=0\nmipmaps/generate=true\nmipmaps/limit=-1\nslices/horizontal=3\nslices/vertical=11\n'); made += 1; continue
        open(imp, "w", newline="\n").write(HEAD + "".join(f"{k}={v}\n" for k, v in params(rel).items())); made += 1
print("import settings written:", made)
