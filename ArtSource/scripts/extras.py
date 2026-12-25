"""Things people carry and the delivery van. Fronts face -Y; metres."""
from furniture import *


def M():
    return dict(teal=material("Teal", hex_rgb("18A999"), .4), dark=material("BlackPlastic", (.02, .02, .022), .45), steel=material("SteelBrushed", (.6, .6, .6), .35, 1.0), rubber=material("Rubber", (.02, .02, .02), .9),
                white=material("VanPaint", (.80, .81, .81), .22, coat=.6), glass=material("VanGlass", (.012, .015, .018), .05), chrome=material("Chrome", (.62, .62, .63), .12, 1.0), red=material("VanRed", (.45, .01, .01), .2),
                lamp=material("VanLamp", (.85, .87, .9), .1), grey=material("GreyPlastic", (.2, .21, .22), .5), bag=material("BagPaper", (.55, .40, .24), .8), art=material("VanLivery", (.8, .8, .8), .3), shop=material("BagPrint", (.55, .40, .24), .8))


def basket(name="Basket", w=.42, d=.28, h=.21):
    """Hand basket. The origin is the middle of the grip, where the hand closes."""
    m = M(); p = []; top = -.17; t = .004
    for k in range(6):
        z = top - h + .006 + k * (h - .012) / 5; s = .80 + .20 * k / 5
        for y in (-1, 1): p.append(box("bar", (w * s, t, .012), (0, y * d * s / 2, z), m["teal"], .0015, 1))
        for x in (-1, 1): p.append(box("bar", (t, d * s, .012), (x * w * s / 2, 0, z), m["teal"], .0015, 1))
    for i in range(9):
        x = (-.5 + i / 8)
        for y in (-1, 1): p.append(tube("rib", [(x * w * .80, y * d * .40, top - h), (x * w, y * d * .5, top)], .0032, m["teal"], 2))
    for i in range(1, 6):
        y = (-.5 + i / 6)
        for x in (-1, 1): p.append(tube("rib", [(x * w * .40, y * d * .80, top - h), (x * w * .5, y * d, top)], .0032, m["teal"], 2))
    p.append(box("floor", (w * .80, d * .80, .004), (0, 0, top - h + .002), m["teal"], .001, 1)); p.append(box("rim", (w + .016, .012, .018), (0, -d / 2, top), m["teal"], .004)); p.append(box("rim", (w + .016, .012, .018), (0, d / 2, top), m["teal"], .004))
    for x in (-1, 1): p.append(box("rim", (.012, d, .018), (x * w / 2, 0, top), m["teal"], .004))
    p.append(tube("handle", [(-w / 2, 0, top), (-w / 2 + .01, 0, -.06), (-.09, 0, -.004), (.09, 0, -.004), (w / 2 - .01, 0, -.06), (w / 2, 0, top)], .0055, m["dark"], 4)); p.append(cylinder("grip", .013, .12, (0, 0, 0), m["dark"], "X", 20, .004))
    return join(name, p)


def paper_bag(name="PaperBag", w=.32, d=.13, h=.36):
    """Carrier bag. The origin is where the hand holds the cords."""
    m = M(); top = -.16; t = .0015; p = []
    for y in (-1, 1): p.append(box("side", (w, t, h), (0, y * d / 2, top - h / 2), m["bag"], 0))
    for x in (-1, 1): p.append(box("end", (t, d, h), (x * w / 2, 0, top - h / 2), m["bag"], 0))
    p.append(box("floor", (w, d, t), (0, 0, top - h), m["bag"], 0))
    q = cylinder("mark", .072, .0006, (0, -d / 2 - .0012, top - h * .52), m["teal"], "Y", 48); p.append(q); p.append(cylinder("mark", .072, .0006, (0, d / 2 + .0012, top - h * .52), m["teal"], "Y", 48))
    for y in (-1, 1):
        p.append(box("chip", (.052, .001, .052), (0, y * (d / 2 + .0021), top - h * .52), m["bag"], .0, 1)); p.append(box("die", (.026, .001, .026), (0, y * (d / 2 + .0030), top - h * .52), m["teal"], .0, 1))
        for i in range(3):
            for s in (-1, 1): p.append(box("pin", (.006, .001, .016), ((i - 1) * .017, y * (d / 2 + .0021), top - h * .52 + s * .034), m["bag"])); p.append(box("pin", (.016, .001, .006), (s * .034, y * (d / 2 + .0021), top - h * .52 + (i - 1) * .017), m["bag"]))
        p.append(tube("cord", [(-.075, y * d / 2, top - .03), (-.07, y * d * .35, top + .05), (-.02, y * .006, -.004), (.02, y * .006, -.004), (.07, y * d * .35, top + .05), (.075, y * d / 2, top - .03)], .0024, m["bag"], 3))
    return join(name, p)


def phone(name="Phone"):
    m = M(); return join(name, [box("body", (.072, .008, .150), (0, 0, 0), m["dark"], .003, 3), box("glass", (.067, .0008, .143), (0, -.0043, 0), material("PhoneScreen", (.3, .5, .6), .1, emit=1.0), .0)])


def side(name, pts, width, mat, bevel=0.0, x=0.0):
    """A shape drawn from the side (forward, up), extruded across the vehicle."""
    if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(pts, pts[1:] + pts[:1])) < 0: pts = pts[::-1]
    o = plate(name, pts, [], width, mat, bevel, -width / 2); o.data.transform(Matrix.Translation((x, 0, 0)) @ Matrix(((0, 0, -1, 0), (-1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1)))); return o


def van(name="Van"):
    m = M(); W = 1.96; r = .335; axles = (.95, 4.32); y0 = 2.62
    def arch(c, R=.415, n=14, z0=.30): a0 = math.asin((z0 - .335) / R); return [(c + R * math.cos(a0 + (math.pi - 2 * a0) * i / n), .335 + R * math.sin(a0 + (math.pi - 2 * a0) * i / n)) for i in range(n + 1)]
    out = [(.03, .30), (.0, .50), (.0, 2.22), (.08, 2.34), (.26, 2.39), (3.45, 2.42), (3.80, 2.36), (3.98, 2.26), (4.66, 1.40), (4.80, 1.30), (5.16, 1.17), (5.30, 1.02), (5.35, .80), (5.35, .46), (5.26, .30)] + arch(axles[1]) + arch(axles[0])
    out = [(x - y0, z) for x, z in out]; p = [side("body", out, W, m["white"], .045)]
    p.append(side("under", [(.3 - y0, .24), (5.0 - y0, .24), (5.0 - y0, .62), (.3 - y0, .62)], W - .30, m["dark"]))
    def glass(pts, s, off=.004): p.append(side("window", [(x - y0, z) for x, z in pts], .006, m["glass"], .0, s * (W / 2 + off - .003)))
    for s in (-1, 1):
        glass([(3.42, 1.44), (4.42, 1.44), (4.00, 2.05), (3.90, 2.12), (3.42, 2.12)], s)
        for x, z0, z1 in ((3.33, .42, 2.20), (2.30, .42, 2.22), (4.55, .82, 1.40)): p.append(side("seam", [(x - y0 - .004, z0), (x - y0 + .004, z0), (x - y0 + .004, z1), (x - y0 - .004, z1)], .003, m["dark"], 0, s * (W / 2 + .0008)))
        p.append(side("strip", [(1.45 - y0, .52), (3.78 - y0, .52), (3.78 - y0, .64), (1.45 - y0, .64)], .022, m["dark"], .006, s * (W / 2 + .006)))
        p.append(side("handle", [(3.45 - y0, 1.24), (3.62 - y0, 1.24), (3.62 - y0, 1.28), (3.45 - y0, 1.28)], .030, m["dark"], .006, s * (W / 2 + .008)))
        for x in axles:
            c = (s * (W / 2 - .135), -(x - y0), r); p.append(cylinder("tyre", r, .215, c, m["rubber"], "X", 48, .028)); p.append(cylinder("rim", .215, .222, c, m["steel"], "X", 40, .010)); p.append(cylinder("hub", .060, .232, c, m["dark"], "X", 24, .006))
            for i in range(8): a = i * math.pi / 4; p.append(cylinder("vent", .026, .224, (c[0], c[1] + math.cos(a) * .145, c[2] + math.sin(a) * .145), m["dark"], "X", 14))
        mx = s * (W / 2 + .13); p.append(box("mirror", (.17, .10, .27), (mx, -(4.30 - y0), 1.62), m["dark"], .03, 3)); p.append(box("mglass", (.14, .004, .23), (mx, -(4.30 - y0) + .051, 1.62), m["chrome"], .001, 1)); p.append(box("marm", (.10, .04, .05), (s * (W / 2 + .03), -(4.32 - y0), 1.53), m["dark"], .01))
        p.append(box("lamp", (.30, .10, .17), (s * (W / 2 - .20), -(5.352 - y0), .90), m["lamp"], .03, 3, Matrix.Rotation(-s * .20, 4, "Z"))); p.append(box("tail", (.10, .03, .46), (s * (W / 2 - .075), y0 + .040, 1.05), m["red"], .008)); p.append(box("wheelwell", (.30, .86, .40), (s * (W / 2 - .20), -(axles[0] - y0), .54), m["dark"])); p.append(box("wheelwell", (.30, .86, .40), (s * (W / 2 - .20), -(axles[1] - y0), .54), m["dark"]))
        art = side("livery", [(.42 - y0, .92), (3.22 - y0, .92), (3.22 - y0, 2.05), (.42 - y0, 2.05)], .002, m["art"], 0, s * (W / 2 + .0012)); uv = art.data.uv_layers.active or art.data.uv_layers.new(name="UVMap")
        for l in art.data.loops: co = art.data.vertices[l.vertex_index].co; u = (co.y - (-(3.22 - y0))) / 2.80; uv.data[l.index].uv = (1 - u if s < 0 else u, (co.z - .92) / 1.13)
        p.append(art)
    # Windscreen follows the slope of the body.
    a, b = (4.00, 2.225), (4.635, 1.425); L = math.hypot(b[0] - a[0], b[1] - a[1]); ang = math.atan2(a[1] - b[1], b[0] - a[0]); g = box("screen", (W - .22, L, .008), (0, 0, 0), m["glass"], .003, 1); g.data.transform(Matrix.Translation((0, -((a[0] + b[0]) / 2 - y0) - .040, (a[1] + b[1]) / 2 + .032)) @ Matrix.Rotation(ang, 4, "X")); p.append(g)
    p += [box("grille", (1.05, .04, .20), (0, -(5.385 - y0), .84), m["dark"], .012), box("bumper", (W - .02, .12, .26), (0, -(5.36 - y0), .47), m["grey"], .03, 3), box("rbumper", (W - .04, .12, .18), (0, y0 + .06, .46), m["grey"], .03, 3), box("plate", (.52, .008, .11), (0, -(5.424 - y0), .47), material("PaperWhite", (.8, .8, .78), .6), .002, 1), box("rseam", (.008, .004, 1.75), (0, y0 + .0455, 1.28), m["dark"]), box("rhandle", (.05, .03, .16), (.09, y0 + .050, 1.15), m["dark"], .008), box("badge", (.16, .01, .05), (0, -(5.402 - y0), .985), m["chrome"], .004)]
    p += [box("rglass", (.62, .006, .50), (s * .42, y0 + .0455, 1.86), m["glass"], .002, 1) for s in (-1, 1)]
    return join(name, p)


def cushion(name, size, loc, mat, r=.05, puff=.02, rot=(0, 0, 0), cuts=9):
    """A soft block: rounded edges and a slightly raised middle on its large faces."""
    import bmesh
    from mathutils import Euler
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=2); bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=cuts, use_grid_fill=True); h = [s / 2 for s in size]; thin = min(range(3), key=lambda i: size[i]); turn = Euler(rot).to_matrix(); uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        n = max(range(3), key=lambda i: abs(f.normal[i])); a, b = [i for i in range(3) if i != n]
        for l in f.loops: l[uv].uv = (l.vert.co[a] * h[a] + n * .37, l.vert.co[b] * h[b] + n * .21)
    for v in bm.verts:
        c = Vector([v.co[i] * h[i] for i in range(3)]); inner = Vector([max(-(h[i] - r), min(h[i] - r, c[i])) for i in range(3)]); d = c - inner; q = inner + (d.normalized() * r if d.length > 1e-6 else d); k = 1
        for i in range(3):
            if i != thin: k *= 1 - abs(v.co[i]) ** 2.6
        q[thin] += (1 if v.co[thin] > 0 else -1) * puff * k * abs(v.co[thin]); v.co = turn @ q + Vector(loc)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(mat); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); shade(o, 80); return o


def pillow(name, s, loc, mat, rot):
    """Square throw pillow with pointed corners."""
    from mathutils import Euler
    n = 14; v, f, uv = [], [], []; turn = Euler(rot).to_matrix()
    for side in (1, -1):
        base = len(v)
        for j in range(n + 1):
            for i in range(n + 1):
                a, b = i / n * 2 - 1, j / n * 2 - 1; pinch = 1 - .07 * (1 - b * b) * abs(a) ** 3, 1 - .07 * (1 - a * a) * abs(b) ** 3; t = .068 * ((1 - a ** 4) * (1 - b ** 4)) ** .55
                v.append(tuple(turn @ Vector((a * s / 2 * pinch[0], side * t, b * s / 2 * pinch[1])) + Vector(loc))); uv.append((a * s / 2, b * s / 2))
        for j in range(n):
            for i in range(n): q = (base + j * (n + 1) + i, base + j * (n + 1) + i + 1, base + (j + 1) * (n + 1) + i + 1, base + (j + 1) * (n + 1) + i); f.append(q[::-1] if side > 0 else q)
    me = bpy.data.meshes.new(name); me.from_pydata(v, [], f); l = me.uv_layers.new(name="UVMap")
    for loop in me.loops: l.data[loop.index].uv = uv[loop.vertex_index]
    me.materials.append(mat); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); shade(o, 80); return o


def sofa():
    """Two-seater in grey cloth on oak legs. Front faces -Y."""
    w, d, h = 1.81, .82, .71; c = material("SofaCloth", (.2, .2, .22), .9); oak = material("Oak", (.45, .3, .18), .5); dark = material("GraphiteDark", (.02, .02, .02), .6); P = [box("frame", (w - .10, d - .12, .09), (0, .01, .185), dark, .01)]
    for x in (-1, 1):
        for y in (-1, 1): P.append(cylinder("leg", .016, .16, (x * (w / 2 - .09), y * (d / 2 - .09), .08), oak, segs=18, r2=.024))
        P.append(cushion("arm", (.17, d - .02, .40), (x * (w / 2 - .087), 0, .355), c, .045, .010)); P.append(cushion("seat", (.725, .62, .18), (x * .367, -.085, .335), c, .055, .022)); P.append(cushion("backrest", (.715, .17, .36), (x * .366, .205, .545), c, .060, .026, (math.radians(-11), 0, 0)))
    P += [cushion("back", (w - .36, .15, .46), (0, d / 2 - .085, .475), c, .045, .006), pillow("p1", .38, (-.52, .045, .60), material("SofaTeal", (.05, .3, .3), .9), (math.radians(-20), 0, math.radians(12))), pillow("p2", .34, (.56, .055, .585), material("SofaMustard", (.6, .35, .05), .9), (math.radians(-22), math.radians(4), math.radians(-14)))]
    return join("Sofa", P)


def gaming_chair():
    """The one at the demo station."""
    import chairs
    return join("GamingChair", chairs.bucket(material("ChairAccent", (.05, .4, .38), .5)))


JOBS = [("Decor", sofa), ("Props", gaming_chair), ("Props", basket), ("Props", paper_bag), ("Props", phone), ("Street", van)]
