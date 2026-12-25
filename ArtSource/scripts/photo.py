"""Product photos for boxes, shelves of the computer and checks. Args: outDir part count size samples id[,id...]|all"""
import sys
sys.path.insert(0, __file__.rsplit("photo.py", 1)[0])
from parts import *
try:
    import gear
except ImportError:
    gear = None

out, part, count, size, samples, ids = sys.argv[sys.argv.index("--") + 1:][:6]
os.makedirs(out, exist_ok=True)
todo = [p for p in PRODUCTS.values() if (ids == "all" or p["Id"] in ids.split(",") or p["Category"] in ids.split(","))]
todo = [p for i, p in enumerate(todo) if i % int(count) == int(part)]
rx, ry, rz = (lambda a: R(math.radians(a), 4, "X")), (lambda a: R(math.radians(a), 4, "Y")), (lambda a: R(math.radians(a), 4, "Z"))


def scene(p):
    c = p["Category"]; k = p["Look"]
    if c in KINDS:
        o = make(p); parts_ = [o]
        if c == "case": parts_.append(case_panel(p)); pose = rz(38)
        elif c == "cpu": pose = rz(20) @ rx(24)
        elif c == "motherboard": pose = rz(24) @ rx(14)
        elif c == "ram": M = Matrix(((0, -1, 0, 0), (0, 0, -1, -.0040), (1, 0, 0, 0), (0, 0, 0, 1))).inverted(); o.data.transform(M); o2 = link_copy(o, "b", T((.012, .032, 0))); o2.data = o.data.copy(); parts_.append(o2); pose = rz(24)
        elif c == "ssd": pose = rz(22) @ (ry(18) @ rx(8) if k["Kind"] == "M2" else rx(16))
        elif c == "hdd": pose = rz(28) @ rx(48)
        elif c == "gpu": pose = rz(-20) @ rx(-68) @ T((-p["Spec"]["LengthMm"] / 2000, 0, 0))
        elif c == "psu": pose = rx(46) @ rz(-52)
        elif c == "cooler":
            pose = rz(38) @ rx(-62)
            if k["Kind"].startswith("aio"):
                r = radiator(p); L = p["Spec"]["RadMm"] / 1000
                r.data.transform(T((0, .02, .10)) @ R(math.radians(90), 4, "X") @ R(math.pi, 4, "X")); parts_ = [r]
                h = PM()["pvc"]; o.data.transform(T((-.02, -.13, -.02))); parts_.append(o)
                for s in (-1, 1): parts_.append(tube("hose", [(.016, -.158, -.02 + s * .011), (.07, -.16, -.03 + s * .012), (L / 2 + .06, -.10, .02 + s * .02), (L / 2 + .05, .006, .10 + s * .022), (L / 2 + .012, .006, .10 + s * .022)], .0058, h))
                pose = rz(-16) @ rx(6)
        elif c == "fan":
            pose = rz(56)
            if p["Spec"].get("Count", 1) > 1:
                for i in (1, 2): f = link_copy(o, "f", T((-.030 * i, .070 * i, 0))); f.data = o.data.copy(); parts_.append(f)
        else: pose = rz(-30)
    elif c == "mobile":
        import laptops; parts_, pose = laptops.photo(p)
    else:
        parts_, pose = gear.photo(p)
    o = join("photo", parts_); o.data.transform(pose); return o


failed = 0
for p in todo:
    reset()
    try: o = scene(p)
    except Exception:
        import traceback; print("FAILED", p["Id"]); traceback.print_exc(file=sys.stdout); failed = 1; continue
    print("TRIS", p["Id"], tris(o), "mm", [round(v * 1000) for v in o.dimensions])
    lo = [min(v.co[i] for v in o.data.vertices) for i in range(3)]; hi = [max(v.co[i] for v in o.data.vertices) for i in range(3)]
    mid = [(a + b) / 2 for a, b in zip(lo, hi)]; o.data.transform(T((-mid[0], -mid[1], -lo[2]))); h = hi[2] - lo[2]
    S = max(b - a for a, b in zip(lo, hi)); mid = (0, 0, h / 2)
    w = bpy.data.worlds.new("W"); bpy.context.scene.world = w; w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (.60, .64, .70, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .75
    area_light((-S * 1.6, -S * 1.8, S * 2.0), mid, S * 1.3, 85 * S * S); area_light((S * 2.0, -S * 1.1, S * .9), mid, S * 1.1, 45 * S * S, (.9, .95, 1)); area_light((0, S * 1.6, S * 2.0), mid, S * 1.6, 70 * S * S)
    use_cycles(int(samples), int(size), int(size)); sc = bpy.context.scene; sc.render.film_transparent = True
    cam = camera((S * .22, -S * 4.4, S * 1.15 + h / 2), mid, 85)
    bpy.context.view_layer.update()
    # Fill the frame.
    from bpy_extras.object_utils import world_to_camera_view as wv
    pts = [wv(sc, cam, v.co) for v in list(o.data.vertices)[:: max(1, len(o.data.vertices) // 4000)]]
    ext = max(max(q.x for q in pts) - min(q.x for q in pts), max(q.y for q in pts) - min(q.y for q in pts))
    cam.data.lens *= .94 / ext; cam.data.shift_x += ((max(q.x for q in pts) + min(q.x for q in pts)) / 2 - .5) * .94 / ext; cam.data.shift_y += ((max(q.y for q in pts) + min(q.y for q in pts)) / 2 - .5) * .94 / ext
    sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"
    sc.render.filepath = f'{out}/{p["Id"]}.png'; bpy.ops.render.render(write_still=True)
print("photos done"); sys.exit(failed)
