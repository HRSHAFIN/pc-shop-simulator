"""Microsoft Rocketbox characters (MIT) for the game. Args: chars|anims part count
chars: one skinned GLB each, standing on the floor and facing the viewer (-y here, +z in the game), metres, no pose baked in.
anims: writes clip pieces; clips.py packs them. A clip holds local bone rotations and the pelvis path, sampled at 20 frames a second."""
import bpy, sys, os, glob, json, math
import numpy as np
from mathutils import Matrix, Vector
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")); SRC = os.path.join(ROOT, "ArtSource", "rocketbox"); OUT = os.path.join(ROOT, "Game", "Assets", "People")
mode, part, count, tmp = (sys.argv[sys.argv.index("--") + 1:] + ["."])[:4]; part, count = int(part), int(count); os.makedirs(OUT, exist_ok=True)
AX = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))  # to the game's axes
FPS = 20


def fresh(path):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=path, use_anim=mode == "anims"); arm = next(o for o in bpy.data.objects if o.type == "ARMATURE"); return arm


def used(name): return name.startswith("Bip01 ") and (name[6:] in BODY or "Finger" in name)
BODY = {"Pelvis", "Spine", "Spine1", "Spine2", "Neck", "Head", *[f"{s} {n}" for s in "LR" for n in ("Clavicle", "UpperArm", "Forearm", "Hand", "Thigh", "Calf", "Foot", "Toe0")]}


def hair(o, eyes):
    """Hair is made of flat cards. They get the shading of one rounded shape around the skull and neck, and darker roots (vertex colours)."""
    me = o.data; slot = next((i for i, m in enumerate(me.materials) if m and m.name.endswith("_opacity")), None)
    col = me.color_attributes.new("shade", "FLOAT_COLOR", "CORNER"); shade = np.ones((len(me.loops), 4), np.float32)
    if slot is not None:
        from mathutils.bvhtree import BVHTree
        skull = eyes + Vector((0, 0.085, 0.02)); normals = [n.vector.copy() for n in me.corner_normals]
        tree = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons]); card = [p.material_index == slot for p in me.polygons]
        k = 64; turn = math.pi * (3 - math.sqrt(5)); rays = [Vector((math.cos(i * turn) * math.sqrt(1 - z * z), math.sin(i * turn) * math.sqrt(1 - z * z), z)) for i in range(k) for z in [1 - 2 * (i + 0.5) / k]]; known = {}
        for p in me.polygons:
            if p.material_index != slot: continue
            for li in p.loop_indices:
                v = me.loops[li].vertex_index; at = me.vertices[v].co
                out = (at - Vector((skull.x, skull.y, min(skull.z, max(at.z, skull.z - 0.4))))).normalized()
                own = normals[li] if normals[li].dot(out) >= 0 else -normals[li]; normals[li] = (out * 0.8 + own * 0.3).normalized()
                if v not in known:
                    seen = total = 0.0
                    for d in rays:
                        w = d.dot(out) + 0.25
                        if w <= 0: continue
                        total += w; hit = tree.ray_cast(at + out * 0.003 + d * 0.002, d, 0.07)
                        seen += w * (1 if hit[2] is None else (0.55 if card[hit[2]] else 0) + 0.45 * (hit[3] / 0.07))
                    known[v] = min(1.0, seen / total)
                shade[li, :3] = known[v]
        me.normals_split_custom_set(normals)
    col.data.foreach_set("color", shade.ravel()); me.color_attributes.active_color = col; me.color_attributes.render_color_index = 0


def rigid(m):
    l, r, _ = m.decompose(); return Matrix.Translation(l) @ r.to_matrix().to_4x4()


if mode == "chars":
    names = sorted(os.listdir(os.path.join(SRC, "chars")))
    for i, n in enumerate(names):
        if i % count != part: continue
        arm = fresh(next(f for f in glob.glob(f"{SRC}/chars/{n}/*") if f.lower().endswith(".fbx"))); arm.animation_data_clear()
        for pb in arm.pose.bones: pb.matrix_basis = Matrix.Identity(4)
        bpy.context.view_layer.update(); meshes = [o for o in bpy.data.objects if o.type == "MESH"]
        for o in meshes:
            M = o.matrix_world.copy(); o.parent = None; o.matrix_world = M
        for o in [arm] + meshes: bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        lo = min((v.co.z for o in meshes for v in o.data.vertices)); c = arm.data.bones["Bip01 Pelvis"].head_local.copy(); shift = Matrix.Translation((-c.x, -c.y, -lo)); arm.data.transform(shift)
        for o in meshes: o.data.transform(shift); o.parent = arm; (next((m for m in o.modifiers if m.type == "ARMATURE"), None) or o.modifiers.new("a", "ARMATURE")).object = arm
        toe = arm.data.bones["Bip01 L Toe0"].head_local - arm.data.bones["Bip01 L Foot"].head_local; b = arm.data.bones
        for m in bpy.data.materials: m.name = "C_" + m.name.split(".")[0]
        for o in meshes: hair(o, (b["Bip01 REye"].head_local + b["Bip01 LEye"].head_local) / 2)
        arm.name = "Rig"; meshes[0].name = "Body"; bpy.ops.object.select_all(action="SELECT")
        bpy.ops.export_scene.gltf(filepath=f"{OUT}/{n}.glb", export_format="GLB", export_image_format="NONE", export_animations=False, export_tangents=False, export_yup=True, export_skins=True, export_def_bones=False, export_vertex_color="ACTIVE", use_selection=True)
        print("PERSON " + json.dumps(dict(Name=n, Look=meshes[0].data.materials[0].name[2:].rsplit("_", 1)[0], Height=round(max(v.co.z for v in meshes[0].data.vertices), 3), Hip=round(b["Bip01 Pelvis"].head_local.z, 3), Eye=round(b["Bip01 REye"].head_local.z, 3), Facing=[round(v, 2) for v in toe.normalized()], Tris=sum(len(p.vertices) - 2 for p in meshes[0].data.polygons))))
else:
    files = sorted(glob.glob(f"{SRC}/anims/*.fbx"))
    for i, f in enumerate(files):
        if i % count != part: continue
        arm = fresh(f); act = max((o.animation_data.action for o in bpy.data.objects if o.animation_data and o.animation_data.action), key=lambda a: a.frame_range[1]); f0, f1 = act.frame_range; src = bpy.context.scene.render.fps; n = max(2, int((f1 - f0) / src * FPS) + 1); names = [b.name for b in arm.data.bones if used(b.name)]
        q = np.zeros((n, len(names), 4), np.float32); root = np.zeros((n, 3), np.float32)
        for k in range(n):
            t = f0 + min(k * src / FPS, f1 - f0); bpy.context.scene.frame_set(int(t), subframe=t % 1); W = {b.name: rigid(arm.matrix_world @ b.matrix) for b in arm.pose.bones}
            for j, nm in enumerate(names):
                p = arm.data.bones[nm].parent; L = AX @ W[nm] if p is None else W[p.name].inverted() @ W[nm]; r = L.to_quaternion(); q[k, j] = (r.x, r.y, r.z, r.w)
                if p is None: root[k] = L.to_translation()
        for k in range(1, n): d = (q[k] * q[k - 1]).sum(-1); q[k][d < 0] *= -1
        name = os.path.splitext(os.path.basename(f))[0].lower(); np.savez(os.path.join(tmp, name + ".npz"), q=q, root=root, bones=np.array(names)); print("CLIP", name, n, [round(float(v), 2) for v in root[0]], [round(float(v), 2) for v in root[-1]])
