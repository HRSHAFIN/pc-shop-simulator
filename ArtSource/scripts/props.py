"""Turns Poly Haven models (CC0) into game props: chosen parts, real size, sensible triangle counts.
Materials become P_<name>; their maps go to Game/Assets/Textures/Props with a small index the game reads. After adding a model run arm.py write."""
import json, shutil
from shoplib import *
import bmesh

SRC = os.path.join(ROOT, "ArtSource", "polyhaven")
DST = os.path.join(ROOT, "Game", "Assets", "Textures", "Props")
R, T = Matrix.Rotation, Matrix.Translation


def maps(folder):
    """Copies the pictures of every material once and notes how they are used."""
    g = json.load(open(os.path.join(SRC, folder, folder + ".gltf"), encoding="utf8")); os.makedirs(DST, exist_ok=True)
    for m in g.get("materials", []):
        note = os.path.join(DST, m["name"] + ".json")
        if os.path.exists(note): continue
        pic = lambda t: g["images"][g["textures"][t["index"]]["source"]]["uri"] if t else None
        pb = m.get("pbrMetallicRoughness", {}); row = dict(Alpha=m.get("alphaMode", "OPAQUE"), TwoSided=m.get("doubleSided", False), Color=pb.get("baseColorFactor", [1, 1, 1, 1]), Rough=pb.get("roughnessFactor", 1), Metal=pb.get("metallicFactor", 1))
        for key, t in (("diff", pb.get("baseColorTexture")), ("nor", m.get("normalTexture")), ("arm", pb.get("metallicRoughnessTexture"))):
            uri = pic(t)
            if uri:
                ext = os.path.splitext(uri)[1]; shutil.copyfile(os.path.join(SRC, folder, uri.replace("%20", " ")), os.path.join(DST, f'{m["name"]}_{key}{ext}')); row[key.capitalize()] = f'{m["name"]}_{key}{ext}'
        json.dump(row, open(note, "w"))


def load(folder, only=None, drop=()):
    maps(folder); old = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.path.join(SRC, folder, folder + ".gltf")); obs = [o for o in bpy.data.objects if o not in old]
    keep = []
    for o in obs:
        if o.type != "MESH" or (only and not any(o.name.startswith(n) for n in only)) or any(d in o.name for d in drop): continue
        keep.append(o)
    bpy.context.view_layer.update()
    for o in keep:
        M = o.matrix_world.copy(); o.parent = None; o.matrix_world = Matrix.Identity(4); o.data = o.data.copy(); o.data.transform(M)
        for s in o.material_slots:
            if s.material and not s.material.name.startswith("P_"): s.material.name = "P_" + s.material.name.split(".")[0] if not bpy.data.materials.get("P_" + s.material.name.split(".")[0]) else s.material.name
    for o in obs:
        if o not in keep: bpy.data.objects.remove(o)
    for o in keep:
        for s in o.material_slots:
            if s.material and not s.material.name.startswith("P_"): s.material = bpy.data.materials["P_" + s.material.name.split(".")[0]]
    return keep


def slim(o, target):
    n = tris(o)
    if n <= target: return o
    m = o.modifiers.new("d", "DECIMATE"); m.ratio = target / n; m.use_collapse_triangulate = True; dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg); o.modifiers.clear(); o.data = me; return o


def flat(o):
    if o.data.has_custom_normals:
        bpy.context.view_layer.objects.active = o; bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.ops.mesh.customdata_custom_splitnormals_clear()
    shade(o, 45); return o


def bounds(o):
    v = [p.co for p in o.data.vertices]; return Vector(tuple(min(c[i] for c in v) for i in range(3))), Vector(tuple(max(c[i] for c in v) for i in range(3)))


def prop(name, folder, target, scale=1.0, yaw=0.0, only=None, drop=(), pre=None, base="floor", keep_xy=False):
    """base: floor = origin under the middle; wall = back at the origin plane, bottom centre; top = hangs."""
    parts = load(folder, only, drop); parts = [slim(o, max(60, int(target * tris(o) / max(1, sum(tris(q) for q in parts))))) for o in parts] if target else parts
    o = join(name, [flat(p) for p in parts]); s = scale if isinstance(scale, tuple) else (scale,) * 3; o.data.transform(Matrix.Diagonal((*s, 1))); o.data.transform(R(math.radians(yaw), 4, "Z"))
    if pre: pre(o)
    lo, hi = bounds(o); c = (lo + hi) / 2
    if not keep_xy: o.data.transform(T((-c.x, -hi.y if base == "wall" else -c.y, -lo.z)))
    return o


def tall_plant():
    leaves = prop("PlantTall", "pachira_aquatica_01", 17000, (.66, .70, .755), only=("pachira_aquatica_01_bark_d", "pachira_aquatica_01_leaves_d")); leaves.data.transform(T((0, 0, .34)))
    w = material("PlanterWhite", (.70, .69, .66), .55); d = material("Soil", (.05, .035, .025), .95); q = [box("p", (.40, .40, .40), (0, 0, .20), w, .012, 3), box("s", (.35, .35, .01), (0, 0, .398), d), box("g", (.36, .36, .02), (0, 0, .402), d, .004)]
    q[0].data.transform(Matrix.Identity(4)); return join("PlantTall", [leaves] + q)


def bench():
    P = load("modular_street_seating", ("seat", "seat_back", "back_support", "legs_single", "arm_rest_01", "crossbar")); by = {o.name.split(".")[0]: o for o in P}; q = []
    def put(n, dx=0): o = by[n].copy(); o.data = by[n].data.copy(); bpy.context.scene.collection.objects.link(o); o.data.transform(T((dx, 0, 0))); q.append(o)
    put("seat"); put("seat_back"); put("back_support_l"); put("back_support_r"); put("legs_single"); put("legs_single", 2.32); put("arm_rest_01"); put("arm_rest_01", 2.32); put("crossbar")
    for o in P: bpy.data.objects.remove(o)
    o = join("Bench", [flat(slim(x, 1400)) for x in q]); lo, hi = bounds(o); c = (lo + hi) / 2; o.data.transform(T((-c.x, -c.y, -lo.z))); return o


L = lambda folder, *a, **k: (folder, lambda: prop(*a, **k))
JOBS = [
    L("Decor", "ArmChair", "modern_arm_chair_01", 7000), L("Decor", "CoffeeTable", "modern_coffee_table_01", 3500, yaw=90), L("Decor", "Plant", "potted_plant_01", 15000, .89), ("Decor", tall_plant),
    L("Decor", "Clock", "wall_clock", 0, drop=("hand", "glass"), base="wall"), L("Decor", "Camera", "security_camera_02", 5000, .85, base="wall"), L("Props", "PlantLow", "potted_plant_02", 9000, .8), L("Props", "Pillows", "throw_pillows_01", 3000),
    L("Props", "Extinguisher", "korean_fire_extinguisher_01", 4500, .85), L("Props", "FireAlarm", "fire_alarm", 0, base="wall"), L("Props", "HandTruck", "hand_truck", 6000), L("Props", "ToolChest", "metal_tool_chest", 6000, .85), L("Props", "WetFloorSign", "WetFloorSign_01", 0),
    L("Props", "Stool", "metal_stool_01", 4000, .86), L("Props", "PowerBox", "power_box_01", 4000, base="wall"), L("Props", "Binders", "binder_notebook", 2400), L("Props", "Stapler", "vintage_stapler", 1800),
    L("Props", "Thermos", "plastic_thermos", 2400), L("Props", "Crate", "plastic_crate_01", 4000, 1.25), L("Props", "Duck", "rubber_duck_toy", 1500, .25), L("Props", "Screwdriver", "screwdriver", 900), L("Props", "Pliers", "pliers", 1200),
    L("Props", "TapeMeasure", "measuring_tape_01", 900), L("Props", "Wrench", "ratchet_wrench", 1200), L("Props", "Multimeter", "retro_multimeter", 3500, .8), L("Props", "Clipboard", "clipboard", 1400), L("Props", "Frame", "hanging_picture_frame_01", 0, base="wall"),
    L("Props", "BinCan", "metal_trash_can", 3500, only=("metal_trash_can",), drop=("rust", "lid")), L("Props", "CoffeeCart", "CoffeeCart_01", 16000),
    L("Street", "LampPost", "street_lamp_01", 8000, 1.12), L("Street", "WallLamp", "street_lamp_02", 5000, .8, yaw=180, base="wall"), L("Street", "CoveredCar", "covered_car", 9000), ("Street", bench), L("Street", "Planter1", "planter_box_01", 2500), L("Street", "Planter2", "planter_box_02", 2500),
    L("Street", "UtilityBox1", "utility_box_01", 2400), L("Street", "UtilityBox2", "utility_box_02", 3000), L("Street", "Manhole", "water_manhole_cover", 1800), L("Street", "TrashBag", "trashbag", 2500), L("Street", "Aircon", "exterior_aircon_unit", 4000, only=("exterior_aircon_unit",), drop=("rusted",)),
    L("Street", "CafeSet", "outdoor_table_chair_set_01", 7000), L("Street", "Chalkboard", "standing_chalkboard_01", 0, .85),
]
