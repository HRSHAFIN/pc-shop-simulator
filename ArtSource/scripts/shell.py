"""Builds the shop interior for one expansion stage and bakes its light. Args: stage outDir res samples
Every wall, floor and ceiling is one flat chart, so the light map has no seams inside a surface.
Bakes three layers the game mixes live: bounced light from the sales lamps, from the back-room lamps, and daylight."""
import json, sys
import numpy as np
sys.path.insert(0, __file__.rsplit("shell.py", 1)[0])
from shoplib import *

stage, out, res, samples = int(sys.argv[-4]), sys.argv[-3], int(sys.argv[-2]), int(sys.argv[-1])
B = json.load(open(os.path.join(ROOT, "Game", "Data", "building.json"), encoding="utf8"))
H = B["Height"]
rooms = [r for s in B["Stages"][:stage] for r in s["Rooms"]]
opens = [o for s in B["Stages"][:stage] for o in s["Openings"]]
lamps = [l for s in B["Stages"][:stage] for l in s["Lamps"]]
reset()
bpy.context.scene.render.engine = "CYCLES"

# Bounce colours are kept close to neutral, as a camera would balance them.
ALBEDO = {"FloorSales": (.43, .40, .37), "FloorBack": (.40, .405, .41), "WallSales": (.72, .715, .70), "WallAccent": (.07, .15, .15), "WallBack": (.70, .705, .70), "Ceiling": (.82, .82, .815)}
mat = {k: material(k, c, 0.9) for k, c in ALBEDO.items()}
charts = []  # name, origin, u axis, v axis, width, height, holes, material


def holes_on(axis, at, flip, lo, hi):
    """Openings lying on this wall, in chart coordinates."""
    h = []
    for o in opens:
        if o["Axis"] == axis and abs(o["At"] - at) < 0.09 and o["A1"] > lo and o["A0"] < hi:
            a0, a1 = max(o["A0"], lo), min(o["A1"], hi)
            h.append((hi - a1, o["Y0"], hi - a0, o["Y1"]) if flip else (a0 - lo, o["Y0"], a1 - lo, o["Y1"]))
    return h


for r in rooms:
    x0, x1, y0, y1 = r["X0"], r["X1"], -r["Z1"], -r["Z0"]
    sales = r["Zone"] == "sales"
    w, d = x1 - x0, y1 - y0
    wall = mat["WallSales" if sales else "WallBack"]
    charts.append((r["Id"] + "_floor", (x0, y0, 0), (1, 0, 0), (0, 1, 0), w, d, [], mat["FloorSales" if sales else "FloorBack"]))
    charts.append((r["Id"] + "_ceil", (x0, y1, H), (1, 0, 0), (0, -1, 0), w, d, [], mat["Ceiling"]))
    # Walls seen from inside the room, left to right.
    charts.append((r["Id"] + "_n", (x0, y1, 0), (1, 0, 0), (0, 0, 1), w, H, holes_on("x", -y1, False, x0, x1), wall))
    charts.append((r["Id"] + "_s", (x1, y0, 0), (-1, 0, 0), (0, 0, 1), w, H, holes_on("x", -y0, True, x0, x1), wall))
    charts.append((r["Id"] + "_w", (x0, y0, 0), (0, 1, 0), (0, 0, 1), d, H, [(a, b, c, e) for a, b, c, e in holes_on("z", x0, True, -y1, -y0)], wall))
    charts.append((r["Id"] + "_e", (x1, y1, 0), (0, -1, 0), (0, 0, 1), d, H, holes_on("z", x1, False, -y1, -y0), mat["WallAccent"] if r["Id"] == "sales" else wall))

# Shelf-pack the charts into the light map at one density.
pad = 6
def pack(density):
    placed, x, y, row = {}, pad, pad, 0
    for c in sorted(charts, key=lambda c: -c[5]):
        w, h = int(c[4] * density) + 1, int(c[5] * density) + 1
        if x + w + pad > res:
            x, y, row = pad, y + row + pad, 0
        if x + w + pad > res or y + h + pad > res:
            return None
        placed[c[0]] = (x, y)
        x, row = x + w + pad, max(row, h)
    return placed
density = 400
while (where := pack(density)) is None:
    density *= 0.985
print(f"LIGHTMAP stage {stage}: {len(charts)} charts at {density:.0f} texels per metre")



def smooth(a, radius):
    """Blurs inside each chart only, skipping openings, then pads the edges. Indirect light has no sharp detail to lose."""
    k = np.exp(-0.5 * (np.arange(-3 * radius, 3 * radius + 1) / radius) ** 2)
    res_out = np.zeros_like(a)
    for name, o, u, v, w, h, holes, m in charts:
        px, py = where[name]
        cw, ch = int(w * density) + 1, int(h * density) + 1
        t = a[py:py + ch, px:px + cw, :3].copy()
        mask = np.ones((ch, cw), np.float32)
        # Samples right at an edge can fall behind the neighbouring wall and catch light from outside: take the light from further in.
        mask[:2] = mask[-3:] = 0; mask[:, :2] = mask[:, -3:] = 0
        for q in holes:
            mask[max(0, int(q[1] * density) - 1):int(q[3] * density) + 2, max(0, int(q[0] * density) - 1):int(q[2] * density) + 2] = 0
        def blur(x):
            p3 = len(k) // 2
            for axis in (0, 1):
                pad_w = [(p3, p3) if i == axis else (0, 0) for i in range(x.ndim)]
                y = np.pad(x, pad_w, mode="reflect") if x.shape[axis] > p3 else np.pad(x, pad_w, mode="edge")
                acc = np.zeros_like(x)
                for i, kv in enumerate(k):
                    acc += kv * np.take(y, range(i, i + x.shape[axis]), axis=axis)
                x = acc
            return x
        num, den = blur(t * mask[..., None]), blur(mask)
        t = num / np.maximum(den, 1e-6)[..., None]
        e = pad - 1
        block = np.pad(t, ((e, e), (e, e), (0, 0)), mode="edge")
        y0, x0 = py - e, px - e
        res_out[y0:y0 + block.shape[0], x0:x0 + block.shape[1], :3] = block[:res - y0, :res - x0]
    res_out[..., 3] = 1
    return res_out


phase = {}
for r in rooms:
    inside = [l for l in lamps if r["X0"] < l[0] < r["X1"] and r["Z0"] < l[1] < r["Z1"]]
    phase[r["Id"] + "_ceil"] = (inside[0][0], -inside[0][1])
bm = bmesh.new()
uv, lm = bm.loops.layers.uv.new("UVMap"), bm.loops.layers.uv.new("LightMap")
names = list(mat)
for name, o, u, v, w, h, holes, m in charts:
    o, u, v = Vector(o), Vector(u), Vector(v)
    us = sorted({0, w, *[a for q in holes for a in (q[0], q[2])]})
    vs = sorted({0, h, *[a for q in holes for a in (q[1], q[3])]})
    vert = {}
    px, py = where[name]
    get = lambda a, b: vert.setdefault((a, b), bm.verts.new(o + u * a + v * b)) if (a, b) not in vert else vert[(a, b)]
    for a0, a1 in zip(us, us[1:]):
        for b0, b1 in zip(vs, vs[1:]):
            ca, cb = (a0 + a1) / 2, (b0 + b1) / 2
            if any(q[0] < ca < q[2] and q[1] < cb < q[3] for q in holes):
                continue
            f = bm.faces.new([get(a0, b0), get(a1, b0), get(a1, b1), get(a0, b1)])
            f.material_index = names.index(m.name)
            for loop, (a, b) in zip(f.loops, ((a0, b0), (a1, b0), (a1, b1), (a0, b1))):
                p = loop.vert.co
                # Planks run from the door to the back; ceiling tiles line up with the lamps.
                loop[uv].uv = (p.x - phase[name][0] + .3, p.y - phase[name][1] + .3) if name in phase else (p.y, p.x) if abs(v.z) < .5 else (a, b)
                loop[lm].uv = ((px + a * density) / res, (py + b * density) / res)
me = bpy.data.meshes.new("Shell")
bm.normal_update()
bm.to_mesh(me)
for n in names:
    me.materials.append(mat[n])
shell = bpy.data.objects.new("Shell", me)
bpy.context.scene.collection.objects.link(shell)

# Bake-only surroundings: street, buildings opposite, wall tops and the building's own upper floors.
occl = [box("street", (120, 40, .1), (0, -20.1, -.1), material("Street", (.22, .22, .21), 1)), box("across", (90, 4, 13), (0, -18, 6.5), material("Across", (.35, .27, .23), 1)),
        box("upper", (30, 14.4, 5), (-4, 7.0, H + 2.6), material("Black", (.1, .1, .1), 1)), box("canopy", (30, .9, .12), (-4, -.5, 2.95), material("Black", (.1, .1, .1), 1))]
xs = min(r["X0"] for r in rooms)
occl += [box("sideW", (.3, 14.5, H + .2), (xs - .2, 7, H / 2), mat["WallSales"]), box("sideE", (.3, 14.5, H + .2), (5.2, 7, H / 2), mat["WallSales"]), box("rear", (30, .3, H + .2), (-4, 13.7, H / 2), mat["WallSales"])]
if stage == 1:  # The unbought neighbour is dark behind the party wall.
    pass
lights = {"sales": [], "back": []}
for x, z, zone in lamps:
    l = area_light((x, -z, H - .012), (x, -z, 0), .56, 40, (1.0, .955, .90))
    l.data.shape = "SQUARE"
    lights[zone].append(l)
world = bpy.data.worlds.new("W")
bpy.context.scene.world = world
world.use_nodes = True
bg = world.node_tree.nodes["Background"]
use_cycles(samples, 64, 64)
sc = bpy.context.scene
sc.cycles.max_bounces = sc.cycles.diffuse_bounces = 12
sc.cycles.sample_clamp_indirect = 0
sc.render.bake.margin = pad
sc.render.bake.use_clear = True
me.uv_layers["LightMap"].active = True
sc.render.image_settings.file_format = "OPEN_EXR"
sc.render.image_settings.color_mode = "RGB"
sc.render.image_settings.color_depth = "16"

for layer in ("sales", "back", "day"):
    img = bpy.data.images.new("lm_" + layer, res, res, float_buffer=True, alpha=False)
    img.colorspace_settings.name = "Linear Rec.709"
    for m in mat.values():
        nt = m.node_tree
        n = nt.nodes.get("bake") or nt.nodes.new("ShaderNodeTexImage")
        n.name, n.image = "bake", img
        nt.nodes.active = n
    for z, ls in lights.items():
        for l in ls:
            l.hide_render = z != layer
    bg.inputs[0].default_value = (.72, .84, 1.0, 1)
    bg.inputs[1].default_value = 1.0 if layer == "day" else 0.0
    bpy.ops.object.select_all(action="DESELECT")
    shell.select_set(True)
    bpy.context.view_layer.objects.active = shell
    bpy.ops.object.bake(type="DIFFUSE", pass_filter={"DIRECT", "INDIRECT"} if layer == "day" else {"INDIRECT"}, uv_layer="LightMap", margin=pad)
    a = np.empty(res * res * 4, np.float32)
    img.pixels.foreach_get(a)
    a = smooth(a.reshape(res, res, 4), 5 if layer != "day" else 3)
    img.pixels.foreach_set(a.ravel())
    img.filepath_raw = os.path.join(out, f"shell_{stage}_{layer}.exr")
    sc.render.image_settings.exr_codec = "ZIP"
    img.save_render(img.filepath_raw, scene=sc)
    print("BAKED", stage, layer, "max", round(float(a[..., 0].max()), 3))

for o in occl:
    bpy.data.objects.remove(o)
for m in mat.values():
    m.node_tree.nodes.remove(m.node_tree.nodes["bake"])
bpy.ops.object.select_all(action="DESELECT")
shell.select_set(True)
bpy.ops.export_scene.gltf(filepath=os.path.join(out, f"shell_{stage}.glb"), use_selection=True, export_format="GLB", export_yup=True, export_materials="EXPORT", export_image_format="NONE", export_tangents=False)
