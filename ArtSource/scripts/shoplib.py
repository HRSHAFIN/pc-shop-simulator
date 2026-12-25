"""Helpers for building shop models in Blender. Units are metres; Z is up."""
import math, os
import bpy, bmesh
from mathutils import Matrix, Vector

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
TEX = os.path.join(ROOT, "ArtSource", "textures")
CM = 0.01
MM = 0.001


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"


def material(name, color=(0.8, 0.8, 0.8), rough=0.5, metal=0.0, emit=0.0, coat=0.0, glass=False, grain=0.0):
    """grain adds fine roughness variation so no surface is perfectly uniform."""
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    b.inputs["Coat Weight"].default_value = coat
    if emit:
        b.inputs["Emission Color"].default_value = (*color, 1)
        b.inputs["Emission Strength"].default_value = emit
    if glass:
        b.inputs["Transmission Weight"].default_value = 1.0
        b.inputs["IOR"].default_value = 1.05
    if grain:
        noise = nt.nodes.new("ShaderNodeTexNoise")
        noise.inputs["Scale"].default_value = 350
        ramp = nt.nodes.new("ShaderNodeMapRange")
        ramp.inputs["To Min"].default_value = max(0.02, rough - grain)
        ramp.inputs["To Max"].default_value = min(1, rough + grain)
        nt.links.new(noise.outputs[0], ramp.inputs["Value"])
        nt.links.new(ramp.outputs[0], b.inputs["Roughness"])
    return m


def textured(name, base, metres, tint=None, rough_shift=0.0, bump=0.6):
    """World-scaled PBR material from a downloaded CC0 set. `metres` is the size of one repeat."""
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    co = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (1 / metres,) * 3
    nt.links.new(co.outputs["UV"], mp.inputs[0])

    def img(kind, data):
        n = nt.nodes.new("ShaderNodeTexImage")
        n.image = bpy.data.images.load(os.path.join(TEX, f"{base}_{kind}.jpg"), check_existing=True)
        if data:
            n.image.colorspace_settings.name = "Non-Color"
        nt.links.new(mp.outputs[0], n.inputs[0])
        return n.outputs[0]

    col = img("diff", False)
    if tint:
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        mix.inputs[0].default_value = tint[3]
        a_in, b_in = [i for i in mix.inputs if i.type == "RGBA"][:2]
        nt.links.new(col, a_in)
        b_in.default_value = (*tint[:3], 1)
        col = next(o for o in mix.outputs if o.type == "RGBA")
    nt.links.new(col, b.inputs["Base Color"])
    add = nt.nodes.new("ShaderNodeMath")
    add.use_clamp = True
    add.inputs[1].default_value = rough_shift
    nt.links.new(img("rough", True), add.inputs[0])
    nt.links.new(add.outputs[0], b.inputs["Roughness"])
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nm.inputs["Strength"].default_value = bump
    nt.links.new(img("nor", True), nm.inputs["Color"])
    nt.links.new(nm.outputs[0], b.inputs["Normal"])
    return m


def image_material(name, path, rough=0.45):
    m = material(name, rough=rough)
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(path, check_existing=True)
    nt.links.new(t.outputs[0], b.inputs["Base Color"])
    return m


def _object(name, bm, mat, smooth_angle=35):
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    if mat:
        me.materials.append(mat)
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    shade(o, smooth_angle)
    return o


def shade(o, angle=35):
    me = o.data
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    me.set_sharp_from_angle(angle=math.radians(angle))


def world_uv(o, offset=(0, 0)):
    """Box-projected UVs in metres, so textures keep one real-world scale everywhere."""
    me = o.data
    uv = me.uv_layers.active or me.uv_layers.new(name="UVMap")
    for p in me.polygons:
        n = p.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for li in p.loop_indices:
            c = o.matrix_basis @ me.vertices[me.loops[li].vertex_index].co
            u, v = ((c.y, c.z), (c.x, c.z), (c.x, c.y))[ax]
            uv.data[li].uv = (u + offset[0], v + offset[1])
    return o


def box(name, size, loc=(0, 0, 0), mat=None, bevel=0.0, segs=2, rot=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=min(bevel, min(size) * 0.49), segments=segs, profile=0.5, affect="EDGES")
    if rot is not None:
        bmesh.ops.transform(bm, matrix=rot, verts=bm.verts)
    bmesh.ops.translate(bm, vec=loc, verts=bm.verts)
    return _object(name, bm, mat)


def cylinder(name, r, depth, loc=(0, 0, 0), mat=None, axis="Z", segs=48, bevel=0.0, r2=None):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=segs, radius1=r, radius2=r if r2 is None else r2, depth=depth)
    if bevel:
        rims = [e for e in bm.edges if len(e.link_faces) == 2 and any(len(f.verts) > 4 for f in e.link_faces)]
        bmesh.ops.bevel(bm, geom=rims, offset=bevel, segments=2, profile=0.5, affect="EDGES")
    if axis != "Z":
        bmesh.ops.transform(bm, matrix=Matrix.Rotation(math.pi / 2, 4, "Y" if axis == "X" else "X"), verts=bm.verts)
    bmesh.ops.translate(bm, vec=loc, verts=bm.verts)
    return _object(name, bm, mat)


def plate(name, outline, holes, thickness, mat, bevel=0.0, z=0.0, res=16):
    """Flat plate in XY with circular holes [(x, y, r)] and bevelled edges, extruded along Z from z."""
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "2D"
    cu.fill_mode = "BOTH"
    cu.extrude = thickness / 2 - bevel
    cu.bevel_depth = bevel
    cu.bevel_resolution = 1
    s = cu.splines.new("POLY")
    s.points.add(len(outline) - 1)
    for p, (x, y) in zip(s.points, outline):
        p.co = (x, y, 0, 1)
    s.use_cyclic_u = True
    for hx, hy, r in holes:
        s = cu.splines.new("POLY")
        n = res * 4
        s.points.add(n - 1)
        for i, p in enumerate(s.points):
            a = -2 * math.pi * i / n
            p.co = (hx + r * math.cos(a), hy + r * math.sin(a), 0, 1)
        s.use_cyclic_u = True
    o = bpy.data.objects.new(name, cu)
    bpy.context.scene.collection.objects.link(o)
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(o)
    me.transform(Matrix.Translation((0, 0, z + thickness / 2)))
    me.materials.clear()
    me.materials.append(mat)
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    shade(o, 30)
    return o


def tube(name, points, r, mat, res=6):
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = r
    cu.bevel_resolution = 2
    cu.resolution_u = res
    s = cu.splines.new("BEZIER")
    s.bezier_points.add(len(points) - 1)
    for bp, p in zip(s.bezier_points, points):
        bp.co = p
        bp.handle_left_type = bp.handle_right_type = "AUTO"
    o = bpy.data.objects.new(name, cu)
    bpy.context.scene.collection.objects.link(o)
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(o)
    me.materials.clear()
    me.materials.append(mat)
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    shade(o, 60)
    return o


def fan(name, r, depth, loc, mat_blade, mat_hub, mat_ring, blades=9):
    """Axial fan facing +Z: twisted, swept blades with an outer ring."""
    hub_r = r * 0.36
    bm = bmesh.new()
    rows, cols, th = 9, 7, 0.0011
    for k in range(blades):
        base = 2 * math.pi * k / blades
        grids = []
        for side in (0, 1):
            g = []
            for i in range(rows):
                t = i / (rows - 1)
                rad = hub_r * 0.96 + (r * 0.955 - hub_r * 0.96) * t
                sweep = 0.42 * t * t
                chord = (0.60 - 0.10 * t) * (2 * math.pi / blades) * 1.45
                pitch = depth * (0.86 - 0.34 * t)
                row = []
                for j in range(cols):
                    s = j / (cols - 1) - 0.5
                    ang = base + sweep + s * chord
                    zz = s * pitch + 0.10 * depth * (1 - 4 * s * s)
                    edge = th * (1 - (2 * s) ** 4 * 0.75)
                    row.append(bm.verts.new((rad * math.cos(ang), rad * math.sin(ang), zz + (edge / 2 if side else -edge / 2))))
                g.append(row)
            grids.append(g)
        lo, hi = grids
        for i in range(rows - 1):
            for j in range(cols - 1):
                bm.faces.new((hi[i][j], hi[i + 1][j], hi[i + 1][j + 1], hi[i][j + 1]))
                bm.faces.new((lo[i][j], lo[i][j + 1], lo[i + 1][j + 1], lo[i + 1][j]))
            bm.faces.new((lo[i][0], lo[i + 1][0], hi[i + 1][0], hi[i][0]))
            bm.faces.new((lo[i][-1], hi[i][-1], hi[i + 1][-1], lo[i + 1][-1]))
        for j in range(cols - 1):
            bm.faces.new((lo[0][j], hi[0][j], hi[0][j + 1], lo[0][j + 1]))
            bm.faces.new((lo[-1][j], lo[-1][j + 1], hi[-1][j + 1], hi[-1][j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    parts = [_object(name + "_blades", bm, mat_blade, 50)]
    parts.append(cylinder(name + "_hub", hub_r, depth * 0.95, (0, 0, 0), mat_hub, bevel=0.0018))
    parts.append(cylinder(name + "_cap", hub_r * 0.72, 0.0008, (0, 0, depth * 0.475 + 0.0003), mat_ring, bevel=0.0003))
    if mat_ring:
        bpy.ops.mesh.primitive_torus_add(major_radius=r * 0.957, minor_radius=0.0012, major_segments=72, minor_segments=8)
        t = bpy.context.object
        t.scale.z = 2.2
        t.data.materials.append(mat_blade)
        parts.append(t)
    o = join(name, parts)
    o.location = loc
    apply(o)
    return o


def apply(o):
    o.data.transform(o.matrix_basis)
    o.matrix_basis = Matrix.Identity(4)


def join(name, parts):
    parts = [p for p in parts if p]
    for p in parts:
        apply(p)
        if p.type == "MESH" and "UVMap" not in p.data.uv_layers and not p.data.uv_layers:
            p.data.uv_layers.new(name="UVMap")
        elif p.type == "MESH" and p.data.uv_layers and "UVMap" not in p.data.uv_layers:
            p.data.uv_layers[0].name = "UVMap"
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1:
        bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = o.data.name = name
    return o


def tris(o):
    o.data.calc_loop_triangles()
    return len(o.data.loop_triangles)


def link_copy(src, name, matrix):
    o = bpy.data.objects.new(name, src.data)
    o.matrix_world = matrix
    bpy.context.scene.collection.objects.link(o)
    return o


def use_cycles(samples, w, h):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    prefs = bpy.context.preferences.addons["cycles"].preferences
    prefs.compute_device_type = "OPTIX"
    prefs.get_devices()
    for d in prefs.devices:
        d.use = d.type == "OPTIX"
    sc.cycles.device = "GPU"
    sc.cycles.samples = samples
    sc.cycles.use_denoising = True
    sc.render.resolution_x, sc.render.resolution_y = w, h
    sc.view_settings.view_transform = "AgX"
    sc.view_settings.look = "AgX - Medium High Contrast"


def camera(loc, target, lens=35):
    cd = bpy.data.cameras.new("Cam")
    cd.lens = lens
    c = bpy.data.objects.new("Cam", cd)
    c.location = loc
    c.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(c)
    bpy.context.scene.camera = c
    return c


def area_light(loc, target, size, power, color=(1, 1, 1), size_y=None):
    ld = bpy.data.lights.new("Area", "AREA")
    ld.energy, ld.color, ld.size = power, color, size
    if size_y:
        ld.shape, ld.size_y = "RECTANGLE", size_y
    o = bpy.data.objects.new("Area", ld)
    o.location = loc
    o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(o)
    return o
