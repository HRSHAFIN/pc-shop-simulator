"""Exports models to GLB and lists their size. Args: outDir part count group...   Groups: furniture trim products (see JOBS).
ONLY=name1,name2 in the environment builds just these functions of a group."""
import os
import sys
sys.path.insert(0, __file__.rsplit("export.py", 1)[0])
import importlib
import json
from trim import *

args = sys.argv[sys.argv.index("--") + 1:]
out, part, count, groups = args[0], int(args[1]), int(args[2]), args[3:]
JOBS = []
if "furniture" in groups:
    JOBS += [("Furniture", fn) for fn in ALL.values()]
if "trim" in groups:
    JOBS += [("Building", lambda s=s: trim(s)) for s in (1, 2, 3)] + [("Building", door_leaf)]
for g in groups:
    if g not in ("furniture", "trim"):
        JOBS += importlib.import_module(g).JOBS
if os.environ.get("ONLY"): JOBS = [j for j in JOBS if j[1].__name__ in os.environ["ONLY"].split(",")]
rows = []
for i, (folder, make) in enumerate(JOBS):
    if i % count != part:
        continue
    reset()
    made = make()
    for o in made if isinstance(made, list) else [made]:
        apply(o)
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        d = os.path.join(out, folder)
        os.makedirs(d, exist_ok=True)
        bpy.ops.export_scene.gltf(filepath=os.path.join(d, o.name + ".glb"), use_selection=True, export_format="GLB", export_yup=True, export_image_format="NONE", export_tangents=False)
        rows.append(dict(Name=o.name, File=f"{folder}/{o.name}", Triangles=tris(o), SizeCm=[round(v * 100, 1) for v in (o.dimensions.x, o.dimensions.z, o.dimensions.y)]))
print("MANIFEST " + json.dumps(rows))
