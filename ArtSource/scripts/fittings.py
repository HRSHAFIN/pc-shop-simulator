"""The rest of the furniture: bulk shelf, demo station, water cooler, rug and things for the walls."""
from furniture import *
import gear


def bulk_shelf(name="BulkShelf", w=1.2, d=0.6, h=2.2):
    f = F(); yb, yf = d / 2, -d / 2
    p = [ubox("back", (w - .05, .012, h - .30), (0, yb - .012, h / 2 - .04), f["back"])]
    for s in (-1, 1):
        x = s * (w / 2 - .020)
        p += [box("post", (.040, .040, h - .02), (x, yy, h / 2), f["graphite"], .003) for yy in (yb - .022, yf + .028)]
        p += [box("slot", (.010, .002, h - .3), (x, yf + .0072, h / 2 + .05), f["dark"]), foot(f, x, yf + .03), foot(f, x, yb - .03), box("side", (.006, d - .08, .10), (x, 0, h - .12), f["graphite"], .001)]
        p += [turn_bar(f, x, yb - .03, yf + .035, z, z + .52) for z in (.16, .80, 1.44)]
    for i, z in enumerate((.12, .76, 1.40)):
        p.append(ubox("deck", (w - .082, d - .03, .024), (0, .002, z - .012), f["oak"], .0012, (i * .27, i * .13)))
        p.append(box("beam", (w - .075, .030, .060), (0, yf + .022, z - .030), f["graphite"], .003)); p.append(box("beamb", (w - .075, .030, .050), (0, yb - .030, z - .030), f["graphite"], .003))
        p.append(box("holder", (w - .09, .0022, .036), (0, yf + .0060, z - .026), f["holder"], .0006, 1))
        if i: p.append(box("led", (w - .10, .012, .004), (0, yf + .055, z - .0265), f["led"])); p.append(box("ledprofile", (w - .08, .020, .006), (0, yf + .055, z - .0235), f["steel"]))
    p += [ubox("canopy", (w - .004, d - .02, .022), (0, 0, 1.985), f["oak"], .0012), box("led", (w - .10, .012, .004), (0, yf + .055, 1.971), f["led"]), box("header", (w - .004, .022, .19), (0, yf + .014, h - .098), f["graphite"], .003), box("line", (.05, .003, .006), (-w / 2 + .085, yf + .002, h - .16), f["teal"])]
    return join(name, p)


def turn_bar(f, x, y0, y1, z0, z1):
    """Diagonal brace on the side of a rack."""
    L = math.hypot(y1 - y0, z1 - z0); o = box("brace", (.004, L, .018), (0, 0, 0), f["graphite"], .001, 1); o.data.transform(Matrix.Translation((x, (y0 + y1) / 2, (z0 + z1) / 2)) @ Matrix.Rotation(math.atan2(z1 - z0, y1 - y0), 4, "X")); return o


def moved(o, loc, yaw=0.0):
    o.data.transform(Matrix.Translation(loc) @ Matrix.Rotation(yaw, 4, "Z")); return o


def demo_station(name="DemoStation"):
    f = F(); w, d, h = 1.4, .75, .74; P = gear.PRODUCTS; g = gear.G()
    p = [ubox("top", (w, d, .034), (0, 0, h - .017), material("GraphiteDark", (.018, .019, .021), .6), .004), box("edge", (w - .02, .006, .010), (0, -d / 2 - .001, h - .020), material("Glow_18A999", hex_rgb("18A999"), .4, emit=2.5), .001)]
    for s in (-1, 1): p += [box("leg", (.060, .070, h - .06), (s * (w / 2 - .10), .02, h / 2 - .005), f["graphite"], .004), box("footbar", (.070, d - .06, .030), (s * (w / 2 - .10), 0, .018), f["graphite"], .004), box("arm", (.060, d - .12, .034), (s * (w / 2 - .10), 0, h - .050), f["graphite"], .003)]
    p.append(box("beam", (w - .24, .05, .06), (0, .08, h - .07), f["graphite"], .003))
    m = gear.monitor(P["monitor-lumeric-27g"])
    for sl in m.material_slots:
        if sl.material.name.startswith("Screen_"): sl.material = material("ScreenGame", (.05, .1, .2), .2, emit=1)
    p.append(moved(m, (-.10, .16, h))); p.append(moved(plate("pad", [(-.36, -.14), (.36, -.14), (.36, .14), (-.36, .14)], [], .004, g["cloth"], .001), (-.02, -.20, h)))
    p.append(moved(gear.keyboard(P["keyboard-quillon-k7"]), (-.12, -.20, h + .003))); mo = gear.mouse(P["mouse-quillon-m7"]); p.append(moved(mo, (.22, -.19, h + .004), math.pi)); p[-1].data.transform(Matrix.Identity(4))
    c = gear.case(P["case-pellory-flow"]); fan_ = [gear.frame_fan(gear.accent(P["case-pellory-flow"], True)) for _ in range(3)]
    for i, o in enumerate(fan_): o.data.transform(Matrix.Translation((.19, -.01, .13 + i * .123)))
    rot = Matrix.Translation((.47, .05, h)) @ Matrix.Rotation(-math.pi / 2, 4, "Z") @ Matrix.Diagonal((.92, .92, .92, 1))
    pan = gear.case_panel(P["case-pellory-flow"]); gp = gear.gpu(P["gpu-tesselax-tx70"]); gp.data.transform(Matrix.Translation((-.215, .065, .245)))
    for o in [c, pan, gp, *fan_]: o.data.transform(rot); p.append(o)
    # The desk stands at the back of the place; the chair (a model of its own) stands on the mat in front.
    for o in p: o.data.transform(o.matrix_world); o.matrix_world = Matrix.Identity(4); o.data.transform(Matrix.Translation((0, .325, 0)))
    r, mx, my = .07, .69, .69; mat = [(sx * (mx - r) + r * math.cos(math.radians(a0 + a)), sy * (my - r) + r * math.sin(math.radians(a0 + a))) for sx, sy, a0 in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)) for a in range(0, 91, 15)]
    p.append(plate("mat", mat, [], .005, material("ChairMat", (.02, .021, .023), .8), .0015))
    o = join(name, p); mod = o.modifiers.new("d", "DECIMATE"); n = tris(o)
    if n > 29000: mod.ratio = 29000 / n * .985; mod.use_collapse_triangulate = True; dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg); o.modifiers.clear(); o.data = me; me.name = name
    return o


def water_cooler(name="WaterCooler"):
    f = F(); w, d = .32, .32; white = material("CoolerWhite", (.74, .75, .75), .35, coat=.2); water = material("WaterBlue", (.35, .62, .80), .08); water.node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = .45
    p = [box("body", (w, d, .92), (0, 0, .48), white, .018, 4), box("recess", (w - .07, .02, .20), (0, -d / 2 + .004, .74), f["black"], .006), box("tray", (w - .09, .075, .018), (0, -d / 2 - .012, .645), f["grey"], .004), box("base", (w - .02, d - .02, .03), (0, 0, .017), f["dark"], .003)]
    for x, c in ((-.055, "ToolRed"), (.055, "TapBlue")): p += [cylinder("tap", .013, .045, (x, -d / 2 - .016, .800), f["grey"], segs=20, bevel=.002), box("lever", (.022, .030, .010), (x, -d / 2 - .030, .826), material(c, (.05, .2, .6) if c == "TapBlue" else (.55, .03, .02), .35), .003)]
    p += [cylinder("collar", .100, .035, (0, 0, .955), white, segs=48, bevel=.006), cylinder("neck", .045, .05, (0, 0, .985), water, segs=36), cylinder("bottle", .126, .245, (0, 0, 1.130), water, segs=56, bevel=.022), cylinder("ringa", .1275, .010, (0, 0, 1.09), water, segs=56, bevel=.003), cylinder("ringb", .1275, .010, (0, 0, 1.17), water, segs=56, bevel=.003), cylinder("cups", .038, .20, (w / 2 + .034 - .045, -d / 2 + .02, .30), white, segs=28, r2=.036)]
    p[-1].data.transform(Matrix.Translation((.0, .0, .0))); return join(name, p)


def rug(name="Rug", w=2.0, d=1.4):
    m = material("RugPile", (.10, .22, .23), .95); e = material("RugEdge", (.55, .50, .42), .95)
    return join(name, [world_uv(box("pile", (w - .05, d - .05, .011), (0, 0, .0057), m, .003)), world_uv(box("rim", (w, d, .009), (0, 0, .0045), e, .003))])


def chair_stand(name="ChairStand", r=.43):
    """A round mat with a ring of light and a small sign. The chair is a model of its own."""
    f = F(); p = [cylinder("disc", r, .010, (0, 0, .005), material("ChairMat", (.02, .021, .023), .8), segs=96, bevel=.003), cylinder("rim", r + .014, .006, (0, 0, .003), f["graphite"], segs=96, bevel=.002)]
    ring = bmesh.new(); vs = [[ring.verts.new((q * math.cos(a), q * math.sin(a), .0104)) for a in [2 * math.pi * i / 96 for i in range(96)]] for q in (r - .030, r - .018)]
    for i in range(96): j = (i + 1) % 96; ring.faces.new((vs[0][i], vs[1][i], vs[1][j], vs[0][j]))
    from shoplib import _object
    p.append(_object("glow", ring, material("Glow_18A999", hex_rgb("18A999"), .4, emit=2.5))); x, y = -.37, .37
    p += [cylinder("foot", .070, .012, (x, y, .006), f["graphite"], segs=40, bevel=.003), cylinder("post", .0075, .96, (x, y, .49), f["steel"], segs=20)]
    t = Matrix.Translation((x, y - .010, 1.0)) @ Matrix.Rotation(math.radians(-14), 4, "X"); sign = [box("plate", (.235, .008, .150), (0, 0, 0), f["graphite"], .002, 2), box("line", (.235, .0084, .010), (0, 0, -.070), material("Teal", hex_rgb("18A999"), .4), .001), text("a", "Take a seat", .036, (0, -.0045, .012), f["paper"], (math.pi / 2, 0, 0), .0003), text("b", "Try it before you buy it", .0145, (0, -.0045, -.030), f["paper"], (math.pi / 2, 0, 0), .0003, weight="Medium")]
    for o in sign: o.data.transform(t); p.append(o)
    return join(name, p)


def framed(name, w, h, d, pic, frame="graphite"):
    """Hangs on a wall: back at +y, origin at the bottom centre."""
    f = F(); y = d / 2; p = [box("back", (w - .02, .010, h - .02), (0, y - .005, h / 2), f["dark"])]
    for s in (-1, 1): p += [box("fr", (.022, d, h), (s * (w / 2 - .011), 0, h / 2), f[frame], .002), box("fr", (w - .044, d, .022), (0, 0, h / 2 + s * (h / 2 - .011)), f[frame], .002)]
    q = screen_quad("Art", w - .044, h - .044, pic); q.data.transform(Matrix.Translation((0, y - .022, h / 2))); return p + [q]


def poster(name="Poster"): return join(name, framed(name, .70, 1.0, .040, material("PosterArt", (.3, .5, .5), .6)))


def wall_screen(name="WallScreen", w=1.3, d=.08, h=.75):
    f = F(); p = [box("body", (w, .042, h), (0, d / 2 - .040, h / 2), f["black"], .004), box("mount", (.40, .020, .30), (0, d / 2 - .010, h / 2), f["graphite"], .002)]
    q = screen_quad("Pic", w - .018, h - .022, material("ScreenPromo", (.05, .2, .2), .2, emit=1)); q.data.transform(Matrix.Translation((0, d / 2 - .0615, h / 2 + .003))); return join(name, p + [q])


def neon(name="NeonSign", w=1.2, h=.5):
    f = F(); glow = material("Glow_FF7A59", hex_rgb("FF7A59"), .4, emit=6); acr = material("Acrylic", (.85, .92, .92), .05); acr.node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = .16
    p = [box("board", (w, .006, h), (0, .020, h / 2), acr, .002)] + [cylinder("peg", .008, .022, (sx * (w / 2 - .04), .026 - .012, h / 2 + sz * (h / 2 - .04)), f["steel"], "Y", 20, .001) for sx in (-1, 1) for sz in (-1, 1)]
    c = bpy.data.curves.new("n", "FONT"); c.body = "Build it."; c.font = bpy.data.fonts.load(os.path.join(ROOT, "ArtSource", "fonts", "brand", "Pacifico.ttf")); c.size = .40; c.align_x, c.align_y = "CENTER", "CENTER"; c.offset = -.0065; c.extrude = .005; c.bevel_depth = .003; c.bevel_resolution = 0; c.resolution_u = 3
    o = bpy.data.objects.new("n", c); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); o = bpy.data.objects.new("n", me); bpy.context.scene.collection.objects.link(o); me.materials.clear(); me.materials.append(glow)
    k = (w - .16) / o.dimensions.x if o.dimensions.x > w - .16 else 1; bpy.context.view_layer.update(); xs = [v.co.x for v in me.vertices]; zs = [v.co.y for v in me.vertices]; k = min((w - .14) / (max(xs) - min(xs)), (h - .10) / (max(zs) - min(zs)))
    o.data.transform(Matrix.Translation((0, .006, h / 2)) @ Matrix.Rotation(math.pi / 2, 4, "X") @ Matrix.Diagonal((k, k, 1, 1)) @ Matrix.Translation((-(max(xs) + min(xs)) / 2, -(max(zs) + min(zs)) / 2, 0))); p.append(o); return join(name, p)


JOBS = [("Furniture", fn) for fn in (bulk_shelf, chair_stand, demo_station, water_cooler, rug, poster, wall_screen, neon)]
