"""Everything the shop sells that is not a PC part. Frame: stands on z = 0, front faces -y, origin in the middle."""
from parts import *
from shoplib import _object
from keys import layout
ART = os.path.join(ROOT, "ArtSource", "textures")


def G():
    m = PM()
    m["soft"] = material("SoftBlack", (.022, .023, .025), .62)
    m["rubber"] = material("Rubber", (.012, .012, .013), .8)
    m["satin"] = material("SatinGrey", (.20, .21, .22), .42, .3)
    m["alum"] = material("Aluminium", (.56, .57, .58), .32, 1.0, grain=.05)
    m["dark"] = material("DarkAlu", (.07, .075, .082), .36, .8, grain=.05)
    m["pale"] = material("PaleShell", (.70, .71, .70), .42, coat=.1)
    m["cloth"] = material("ClothBlack", (.020, .021, .023), .95)
    m["leather"] = material("LeatherBlack", (.020, .020, .021), .55)
    m["foam"] = material("Foam", (.012, .012, .013), .98)
    return m


def picture(name, file, rough=.35, glow=0.0):
    """Material showing a picture through the UV map."""
    m = bpy.data.materials.get(name)
    if m: return m
    m = material(name, (.5, .5, .5), rough); nt = m.node_tree; b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    im = nt.nodes.new("ShaderNodeTexImage"); im.image = bpy.data.images.load(os.path.join(ART, file), check_existing=True)
    nt.links.new(im.outputs[0], b.inputs["Base Color"])
    if glow: nt.links.new(im.outputs[0], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = glow; b.inputs["Base Color"].default_value = (0, 0, 0, 1); nt.links.remove(b.inputs["Base Color"].links[0])
    return m


def screen(w, h, m, M, curve=0, seg=1):
    """Picture surface facing -y, with 0..1 UVs; curve = radius of a curved screen."""
    bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap"); g = []
    for i in range(seg + 1):
        x = -w / 2 + w * i / seg; a = x / curve if curve else 0
        px, py = (curve * math.sin(a), -curve * (1 - math.cos(a))) if curve else (x, 0)
        g.append([bm.verts.new((px, py, z)) for z in (0, h)])
    for i in range(seg):
        f = bm.faces.new((g[i][0], g[i + 1][0], g[i + 1][1], g[i][1]))
        for l, c in zip(f.loops, ((i / seg, 0), ((i + 1) / seg, 0), ((i + 1) / seg, 1), (i / seg, 1))): l[uv].uv = c
    return turn(_object("Screen", bm, m, 60), M)


def loft(rings, m, smooth=50, cap=True):
    """Skin over closed rings with the same number of points."""
    bm = bmesh.new(); v = [[bm.verts.new(p) for p in r] for r in rings]; n = len(rings[0])
    for a, b in zip(v, v[1:]):
        for k in range(n): bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]))
    if cap: bm.faces.new(list(reversed(v[0]))); bm.faces.new(v[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return _object("loft", bm, m, smooth)


def oval(cx, cz, w, h, n=28, p=2.6, flat=0):
    """Points of a rounded rectangle; flat keeps the underside level."""
    r = []
    for k in range(n):
        a = 2 * math.pi * k / n; c, s = math.cos(a), math.sin(a); f = lambda t: math.copysign(abs(t) ** (2 / p), t)
        x, z = w / 2 * f(c), h / 2 * f(s); r.append((cx + x, cz + (max(z, -h / 2 * (1 - flat)) if flat else z)))
    return r


def smooth_profile(keys, n):
    """Catmull-Rom through key rows."""
    out = []; k = len(keys)
    for i in range(n):
        t = i / (n - 1) * (k - 1); j = min(int(t), k - 2); f = t - j; P = [keys[max(0, min(k - 1, j + d))] for d in (-1, 0, 1, 2)]
        out.append(tuple(.5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f ** 3) for a, b, c, d in zip(*P)))
    return out


def rtube(pts, r, m, res=6): return tube("tube", pts, r, m, res)


# ---- screens -----------------------------------------------------------------------------------------------------

WALLS = {"monitor-lumeric-24": "wall_dawn", "monitor-lumeric-24g": "wall_silk", "monitor-lumeric-27g": "wall_ember", "monitor-lumeric-27u": "wall_teal", "monitor-lumeric-34": "wall_dusk", "monitor-lumeric-32o": "wall_aurora", "laptop-lumeric-l1": "wall_dawn", "laptop-lumeric-l5": "wall_teal", "laptop-tesselax-l9": "wall_mint"}


def monitor(p):
    m = G(); st, inch = p["Look"]["Style"], p["Look"]["Inches"]; wide = inch == 34; ar = 21 / 9 if wide else 16 / 9; d = inch * .0254
    h = d / math.hypot(ar, 1); w = h * ar; q = []; z0 = .125 if inch < 30 else .145; acc, glow = accent(p), accent(p, True)
    pic = picture("Screen_" + WALLS[p["Id"]], WALLS[p["Id"]] + ".jpg", .25, 1.15); curve = 1.5 if wide else 0; body = m["dark"] if st == 2 else m["soft"]
    def bent(o, back=0):
        if curve:
            for v in o.data.vertices: a = v.co.x / curve; r = curve + v.co.y; v.co.x, v.co.y = r * math.sin(a), -curve + r * math.cos(a) * 1.0
            for v in o.data.vertices: v.co.y = v.co.y
        return o
    def slab(sx, sz, y0, y1, zc, mt, bev, n=24):
        bm = bmesh.new(); f = [[bm.verts.new((-sx / 2 + sx * i / n, y, zc + s * sz / 2)) for s in (-1, 1)] for y in (y0, y1) for i in range(n + 1)]; a, b = f[:n + 1], f[n + 1:]
        for i in range(n):
            bm.faces.new((a[i][0], a[i + 1][0], a[i + 1][1], a[i][1])); bm.faces.new((b[i][0], b[i][1], b[i + 1][1], b[i + 1][0]))
            for s in (0, 1): bm.faces.new((a[i][s], b[i][s], b[i + 1][s], a[i + 1][s]))
        for i in (0, n): bm.faces.new((a[i][0], a[i][1], b[i][1], b[i][0]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); o = _object("slab", bm, mt, 35); return bent(o)
    chin = .016 if st == 0 else .011
    q.append(slab(w + .014, h + .007 + chin, 0, .010, z0 + h / 2 + .0035 - chin / 2, body, 0)); q.append(slab(w * .72, h * .66, .010, .034, z0 + h * .46, body, 0)); q.append(slab(w * .60, h * .50, .034, .042, z0 + h * .46, body, 0))
    q.append(slab(w + .004, h + .004, -.0004, .001, z0 + h / 2, m["port"], 0)); q.append(screen(w, h, pic, T((0, -.0008, z0)), curve, 24 if curve else 1))
    if curve:  # bring the curved picture to the same bend as the frame
        o = q[-1]
        for v in o.data.vertices: a = math.asin(max(-1, min(1, v.co.x / curve))); r = curve - .0008; v.co.x, v.co.y = r * math.sin(a), -curve + r * math.cos(a)
    q.append(label("LUMERIC", .0062, 0, -.0006, z0 - chin * .55, m["satin"], depth=.0001)); q.append(B((.006, .0008, .0012), (w / 2 - .02 if not curve else 0, -.0003, z0 - chin * .75 if not curve else z0 - chin * .9), glow))
    yn = .062 - (0 if not curve else .0)
    if st == 0:
        q.append(B((.060, .016, z0 + h * .42), (0, yn, (z0 + h * .42) / 2 + .004), body, .003)); q.append(B((.050, .030, .070), (0, .046, z0 + h * .42), body, .003)); q.append(plate("base", [(-.115, -.085), (.115, -.085), (.115, .085), (-.115, .085)], [], .010, body, .003))
    elif st == 1:
        q.append(B((.050, .030, z0 + h * .52), (0, yn + .012, (z0 + h * .52) / 2 + .012), body, .006, 3)); q.append(B((.004, .032, z0 + h * .40), (.0, yn + .0125, (z0 + h * .40) / 2 + .02), acc, .001)); q.append(B((.060, .040, .075), (0, .052, z0 + h * .44), body, .004))
        for s in (-1, 1): q.append(turn(plate("leg", [(-.012, 0), (.012, 0), (.007, .235), (-.007, .235)], [], .014, body, .004), T((s * .010, yn + .020, 0)) @ R(math.pi + s * .72, 4, "Z")))
        q.append(turn(plate("leg", [(-.012, 0), (.012, 0), (.008, .085), (-.008, .085)], [], .014, body, .004), T((0, yn + .005, 0)))); q.append(C(.026, .020, (0, yn + .015, .012), body, segs=36, bevel=.004)); q.append(torus(.0265, .0012, (0, yn + .015, .021), glow, segs=40, sides=6))
    else:
        q.append(B((.055, .010, z0 + h * .45), (0, yn, (z0 + h * .45) / 2 + .004), m["alum"], .002)); q.append(B((.050, .028, .070), (0, .046, z0 + h * .42), m["alum"], .003)); q.append(plate("base", [(-.125, -.090), (.125, -.090), (.125, .085), (-.125, .085)], [], .007, m["alum"], .002)); q.append(slab(w + .0145, .0045, -.0004, .0105, z0 - .010, m["alum"], 0))
    return join(p["Id"], q)


def keycaps(kind, pic, top=.0092, taper=.0024, gap=.0011, u=.01905, bevel=True):
    ks, (W, H) = layout(kind); bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap")
    for x, y, kw, kh, t in ks:
        x0, x1, y0, y1 = (x * u + gap, (x + kw) * u - gap, -(y + kh) * u + gap, -y * u - gap); t_ = taper
        lo = [bm.verts.new(v) for v in ((x0, y0, 0), (x1, y0, 0), (x1, y1, 0), (x0, y1, 0))]; hi_ = [(x0 + t_, y0 + t_ * 1.1, top), (x1 - t_, y0 + t_ * 1.1, top), (x1 - t_, y1 - t_ * .5, top), (x0 + t_, y1 - t_ * .5, top)]; hi = [bm.verts.new(v) for v in hi_]
        flat = ((x + .06) / W, 1 - (y + kh - .06) / H)
        for k in range(4):
            f = bm.faces.new((lo[k], lo[(k + 1) % 4], hi[(k + 1) % 4], hi[k]))
            for l in f.loops: l[uv].uv = flat
        f = bm.faces.new(hi)
        for l in f.loops: l[uv].uv = (l.vert.co.x / u / W, 1 + l.vert.co.y / u / H)
    if bevel:
        e = [e for e in bm.edges if all(v.co.z > 1e-6 for v in e.verts) or abs(e.verts[0].co.z - e.verts[1].co.z) > 1e-6]
        bmesh.ops.bevel(bm, geom=e, offset=.0007, segments=1, affect="EDGES", clamp_overlap=True)
    o = _object("caps", bm, pic, 25); return turn(o, T((-W * u / 2, H * u / 2, 0))), W * u, H * u


def keyboard(p):
    m = G(); k, st = p["Look"]["Layout"], p["Look"]["Style"]; name = "note" if st == 0 else "atelier" if st == 2 else "stride" if k == "full" else "mag" if p["Id"].endswith("k8") else "stride_tkl"
    pic = picture("Keys_" + name, f"keys_{name}.png", .55); caps, W, H = keycaps(k, pic, .0045 if st == 0 else .0095, .0012 if st == 0 else .0024); q = []
    tilt = R(math.radians(3.5 if st < 2 else 5), 4, "X"); b = .009 if st < 2 else .013; ht = .016 if st == 0 else .020 if st == 1 else .026
    body = m["alum"] if st == 2 else m["pale"] if name == "mag" else m["soft"]; glow = accent(p, True)
    if st == 2: body = material("KeyboardAlu", (.52, .42, .28), .34, .9, grain=.05)
    base = plate("body", [(-W / 2 - b, -H / 2 - b), (W / 2 + b, -H / 2 - b), (W / 2 + b, H / 2 + b), (-W / 2 - b, H / 2 + b)], [], ht - .004, body, .003, z=0); q.append(base)
    q.append(B((W + .001, H + .001, .0006), (0, 0, ht - .0036), m["port"] if st != 1 else glow)); q.append(turn(caps, T((0, 0, ht - (.0036 if st == 0 else .0010)))))
    if st == 1: q.append(B((W + .001, H + .001, .0018), (0, 0, ht - .0046), glow))
    q = [turn(o, T((0, 0, .003)) @ tilt @ T((0, H / 2, 0))) for o in q]; lift = min(v.co.z for o in q for v in o.data.vertices); q = [turn(o, T((0, 0, .002 - lift))) for o in q]
    for s in (-1, 1): q.append(B((.03, .010, .012), (s * (W / 2 - .03), H - .01, .008), m["rubber"], .002)); q.append(B((.02, .008, .003), (s * (W / 2 - .03), .0, .0015), m["rubber"]))
    if st < 2: q.append(rtube([(-W * .18, H + .004, .016), (-W * .18, H + .030, .008), (-W * .26, H + .055, .003), (-W * .34, H + .050, .003)], .002, m["pvc"]))
    return turn(join(p["Id"], q), T((0, -H / 2, 0)))


def mouse(p):
    m = G(); st = p["Look"]["Style"]; glow = accent(p, True); q = []; body = m["soft"] if st else m["satin"]
    holes = p["Id"].endswith("m9")
    if p["Id"].endswith("m7"): body = m["pale"]
    if holes: body = m["satin"]
    if st == 2:  # tall, leaning ergonomic shape
        keys = [(-.0640, .018, .005, .004), (-.0615, .038, .012, .006), (-.055, .053, .026, .009), (-.042, .064, .044, .012), (-.018, .069, .060, .010), (.018, .072, .065, .004), (.042, .066, .052, .002), (.056, .053, .031, .001), (.0635, .034, .014, .0), (.0660, .014, .005, .0)]
    else:
        n = .92 if st else 1.0
        keys = [(-.0640, .022 * n, .004, 0), (-.0622, .040 * n, .010, 0), (-.056, .053 * n, .017, 0), (-.044, .058 * n, .0245, 0), (-.018, .059 * n, .0335, 0), (.014, .062 * n, .0388, 0), (.036, .060 * n, .0352, 0), (.050, .052 * n, .0262, 0), (.0585, .038 * n, .0150, 0), (.0622, .022 * n, .0068, 0), (.0632, .008 * n, .0024, 0)]
    prof = smooth_profile(keys, 40); rings = [[(x + (cx * z * 14 if st == 2 else 0), y, max(z, .0008)) for x, z in oval(0, 0, w, h * 2, 40, 2.5)] for y, w, h, cx in prof]
    if st < 2:
        def ring(y, w, h):
            r = []
            for k in range(44):
                a = 2 * math.pi * k / 44; c, s = math.cos(a), math.sin(a); f = lambda t, e: math.copysign(abs(t) ** e, t)
                r.append((w / 2 * f(c, .80), y, max(.0016, h * .40 + (h * .60 if s > 0 else h * .52) * f(s, .86))))
            return r
        rings = [ring(y, w, h) for y, w, h, cx in prof]
    q.append(loft(rings, body, 60)); from mathutils.bvhtree import BVHTree
    me = q[0].data; tree = BVHTree.FromPolygons([v.co for v in me.vertices], [f.vertices[:] for f in me.polygons]); at = lambda x, y: tree.ray_cast(Vector((x, y, .2)), Vector((0, 0, -1)))[0].z; top = lambda y: at(0, y)
    if st < 2:
        pts = [(0, y, top(y) - .0002) for y in [-.060 + i * .0045 for i in range(14)]]; q.append(rtube(pts, .0008, m["port"], 3))
        yb = -.004; q.append(rtube([(x, yb + .002 * math.cos(x * 60), at(x, yb + .002 * math.cos(x * 60)) - .0002) for x in [-.026 + i * .0052 for i in range(11)]], .0007, m["port"], 3))
        q.append(C(.0115, .0075, (0, -.040, top(-.040) - .0045), m["rubber"], "X", 32, .001)); q.append(C(.0118, .0022, (0, -.040, top(-.040) - .0045), glow if st else m["satin"], "X", 32))
        q.append(B((.006, .010, .003), (0, -.016, top(-.016) - .0006), m["rubber"], .001))
        if st:
            for y in (-.010, .012): q.append(B((.0040, .019, .0062), (-.0268, y, .0205), m["rubber"], .0014, 2))
            q.append(text("t", "QUILLON", .0085, (0, .036, top(.036) + .0003), glow, (math.radians(24), 0, math.pi), .0002))
        if holes:  # a shell full of holes saves weight
            q.pop()
            for r in range(9):
                for k in range(-3, 4):
                    x, y = (k + (r % 2) / 2) * .0072, .002 + r * .0062
                    if abs(x) > .0235 - max(0, y - .034) * .75: continue
                    hit, nrm = tree.ray_cast(Vector((x, y, .2)), Vector((0, 0, -1)))[:2]
                    if hit: q.append(turn(C(.0031, .0003, (0, 0, 0), m["port"], segs=6), T(hit) @ nrm.to_track_quat("Z", "Y").to_matrix().to_4x4()))
        elif not st: q.append(text("t", "QUILLON", .0070, (0, .036, top(.036) + .0003), m["white"], (math.radians(24), 0, math.pi), .0002))
        q.append(B((.040, .084, .0018), (0, 0, .0009), m["port"], .0006))
    else:
        q.append(C(.010, .008, (.004, -.044, .040), m["rubber"], "X", 28, .001)); q.append(B((.004, .030, .010), (-.030, -.006, .036), accent(p), .001)); q.append(B((.046, .086, .0018), (0, 0, .0009), m["port"], .0006))
    if p["Id"][-2:] in ("m1", "m5"): q.append(rtube([(0, -.058, .010), (0, -.075, .007), (.012, -.100, .003), (.045, -.112, .002), (.080, -.098, .002), (.085, -.060, .002)], .0018, m["pvc"]))
    return join(p["Id"], q)


def mousepad(p):
    m = G(); q = []; acc = accent(p)
    if p["Look"]["Size"] == 0:
        q.append(plate("pad", [(-.160, -.135), (.160, -.135), (.160, .135), (-.160, .135)], [], .003, m["cloth"], .0008)); q.append(text("t", "QUILLON", .014, (.115, -.115, .0032), m["satin"], extrude=.0001))
        for a, b, c, d in ((-.158, -.133, .158, -.133), (.158, -.133, .158, .133), (.158, .133, -.158, .133), (-.158, .133, -.158, -.133)): q.append(rtube([(a, b, .0022), ((a + c) / 2, (b + d) / 2, .0022), (c, d, .0022)], .0014, acc, 3))
        return join(p["Id"], q)
    L = .40; pts = []  # rolled up, end hanging out
    for i in range(110): a = i / 110 * 5.2 * 2 * math.pi; r = .012 + a / (2 * math.pi) * .0044; pts.append((r * math.cos(a), r * math.sin(a)))
    e = pts[-1]; pts += [(e[0] + .02, e[1] - .012), (e[0] + .06, -.0362), (e[0] + .11, -.0362)]
    def strip(off, mt, x0, x1):
        bm = bmesh.new(); up, dn = [], []
        for i, (y, z) in enumerate(pts):
            a, b = pts[max(0, i - 1)], pts[min(len(pts) - 1, i + 1)]; t = Vector((b[0] - a[0], b[1] - a[1])).normalized(); n = Vector((t.y, -t.x))
            for lst, o in ((up, off[0]), (dn, off[1])): lst.append([bm.verts.new((x, y + n.x * o, z + n.y * o)) for x in (x0, x1)])
        for l in (up, dn):
            for a, b in zip(l, l[1:]): bm.faces.new((a[0], a[1], b[1], b[0]))
        for a, b, c, d in zip(up, up[1:], dn, dn[1:]):
            for k in (0, 1): bm.faces.new((a[k], b[k], d[k], c[k]))
        bm.faces.new((up[-1][0], up[-1][1], dn[-1][1], dn[-1][0])); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return _object("roll", bm, mt, 40)
    q += [strip((-.0014, .0014), m["cloth"], -L / 2, L / 2), strip((-.0018, .0018), acc, -L / 2 - .001, -L / 2 + .002), strip((-.0018, .0018), acc, L / 2 - .002, L / 2 + .001), text("t", "QUILLON", .020, (.11, pts[-1][0] - .035, -.0342), acc, extrude=.0002)]
    return turn(join(p["Id"], q), T((0, 0, .0378)) @ R(math.pi, 4, "Z"))


def headset(p):
    """Stands upright, ear cups left and right."""
    m = G(); st = p["Look"]["Style"]; glow, acc = accent(p, True), accent(p); q = []; big = st == 1; r = .042 if big else .033; X = .078; zc = .055 if big else .046; H = .185 if big else .165; shell = m["soft"]; quiet = st == 2
    if quiet: r, zc, H, shell = .038, .050, .178, m["pale"]
    band = [((X + .004) * math.sin(a) * (1.0 if abs(a) < 1.2 else 1.0), 0, zc + .02 + (H - zc - .02) * math.cos(a) ** .82 if math.cos(a) > 0 else zc + .02) for a in [-1.5707 + math.pi * i / 32 for i in range(33)]]
    def strap(pts, w, t, mt, off=0):
        rs = []
        for i, pnt in enumerate(pts):
            a, b = Vector(pts[max(0, i - 1)]), Vector(pts[min(len(pts) - 1, i + 1)]); d = (b - a).normalized(); n = Vector((d.z, 0, -d.x)); c = Vector(pnt) - n * off
            rs.append([tuple(c + n * u * t / 2 + Vector((0, v * w / 2, 0))) for u, v in ((-1, -.8), (-.6, -1), (.6, -1), (1, -.8), (1, .8), (.6, 1), (-.6, 1), (-1, .8))])
        return loft(rs, mt, 40)
    q.append(strap(band, .030 if big else .018, .005, shell)); q.append(strap(band[6:-6], .036 if big else .030 if quiet else .022, .013, m["leather"], -.008))
    if big: q.append(strap(band[9:-9], .010, .0012, acc, .0036))
    for s in (-1, 1):
        q.append(C(r, .018, (s * X, 0, zc), shell, "X", 56, .005)); q.append(C(r * .80, .006, (s * (X + .010), 0, zc), m["shroud2"], "X", 56, .002)); q.append(torus(r * .72, .0125 if big else .009, (s * (X - .017), 0, zc), m["leather"], "X", 56, 14)); q.append(C(r * .62, .004, (s * (X - .013), 0, zc), m["foam"], "X", 40))
        q.append(torus(r * .66, .0016, (s * (X + .0130), 0, zc), glow if big else acc, "X", 56, 8)); q.append(turn(text("l", "SONDRY", .0088 if big else .007, (0, 0, 0), m["white"], (math.pi / 2, 0, s * math.pi / 2), .0002), T((s * (X + .0131), 0, zc))))
        for y in (-1, 1): q.append(rtube([(s * (X + .003), 0, zc + .055), (s * (X + .004), y * .020, zc + .045), (s * (X + .002), y * (r + .003), zc + .022), (s * X, y * (r + .003), zc)], .0032, m["steel"], 5))
    if not quiet: q.append(rtube([(-X - .004, -.02, zc - .015), (-X - .006, -.050, zc - .030), (-X + .010, -.092, zc - .042), (-X + .038, -.105, zc - .044)], .0028, m["rubber"], 6)); q.append(C(.0062, .022, (-X + .045, -.1055, zc - .044), m["foam"], "X", 24, .004))
    if not p["Id"].endswith(("h7", "h9")): q.append(rtube([(-X, .0, zc - r), (-X - .01, .03, .004), (-X + .03, .085, .002), (.02, .080, .002), (.05, .05, .002)], .0018, m["pvc"]))
    o = join(p["Id"], q); lo = min(v.co.z for v in o.data.vertices); return turn(o, T((0, 0, -lo)))


# ---- small devices --------------------------------------------------------------------------------------------------

def speaker(p):
    m = G(); q = []; wood = material("SpeakerWood", (.42, .27, .14), .45, grain=.06)
    for s in (-1, 1):
        w, d, h = .105, .130, .180; x = s * .085; q.append(B((w, d, h), (x, 0, h / 2 + .004), wood, .004, 2)); q.append(B((w - .006, .004, h - .006), (x, -d / 2 - .001, h / 2 + .004), m["soft"], .002))
        for z, r in ((.068, .039), (.142, .017)):
            y = -d / 2 - .003; q.append(torus(r, .0030, (x, y, z), m["satin"], "Y", 48, 10)); q.append(torus(r * .84, .0040 * r / .039 + .001, (x, y, z), m["rubber"], "Y", 48, 10)); q.append(C(r * .80, .010, (x, y + .006, z), m["chip"], "Y", 48, 0, r * .35)); q.append(C(r * .30, .003, (x, y + .001, z), m["alum"], "Y", 32, .0012))
        q.append(label("SONDRY", .0075, x, -d / 2 - .0031, .017, accent(p), depth=.0001)); q += [C(.006, .004, (x + a * .035, b * .045, .002), m["rubber"], segs=16) for a in (-1, 1) for b in (-1, 1)]
        if s > 0: q.append(C(.0075, .008, (x + .034, -d / 2 - .005, .118), m["alum"], "Y", 32, .001))
    return join(p["Id"], q)


def microphone(p):
    m = G(); acc = accent(p); z = .150; q = [C(.055, .012, (0, 0, .006), m["dark"], segs=64, bevel=.003), torus(.0545, .0010, (0, 0, .0105), acc, segs=64), C(.006, .060, (0, .018, .040), m["alum"], segs=24), C(.0245, .075, (0, 0, z - .040), m["dark"], segs=48, bevel=.003), C(.0250, .004, (0, 0, z + .001), acc, segs=48), C(.0240, .042, (0, 0, z + .024), m["alum"], segs=48, bevel=.010)]
    for i in range(13): q.append(torus(.0242, .0006, (0, 0, z + .005 + i * .0026), m["dark"], segs=48, sides=5))
    for k in range(24): a = k * math.pi / 12; q.append(rtube([(.0243 * math.cos(a), .0243 * math.sin(a), z + .004), (.0243 * math.cos(a), .0243 * math.sin(a), z + .037)], .0005, m["dark"], 2))
    for s in (-1, 1): q.append(rtube([(s * .0285, 0, z - .035), (s * .031, .006, z - .060), (s * .020, .016, z - .085), (0, .018, z - .088)], .0032, m["alum"], 6)); q.append(C(.0055, .006, (s * .0285, 0, z - .035), acc, "X", 24, .001))
    q += [C(.0060, .006, (0, -.026, z - .030), m["alum"], "Y", 28, .001), label("SONDRY", .0066, 0, -.0247, z - .055, m["white"], depth=.0008), C(.0022, .001, (0, -.0246, z - .014), accent(p, True), "Y", 16)]
    return join(p["Id"], q)


def webcam(p):
    m = G(); z = .050; q = []; rings = [[(x, y, zz) for x, zz in oval(0, z, .092 * f, .034 * f, 40, 3.0)] for y, f in ((-.0125, .90), (-.0115, .97), (-.008, 1), (.008, 1), (.012, .96), (.0135, .88))]
    q += [loft(rings, m["soft"], 45), C(.0120, .004, (0, -.0135, z), m["satin"], "Y", 48, .001), C(.0100, .003, (0, -.0148, z), m["port"], "Y", 48, .0008), C(.0060, .002, (0, -.0160, z), material("Lens", (.02, .03, .07), .03, .2, coat=1), "Y", 40, .0008), C(.0014, .001, (.022, -.0128, z), accent(p, True), "Y", 16)]
    for s in (-1, 1): q += [B((.0010, .001, .008), (s * .034 + i * .0024, -.0127, z), m["port"]) for i in range(-2, 3)]
    q += [B((.018, .018, .018), (0, .002, z - .025), m["soft"], .003), B((.044, .050, .006), (0, .004, .021), m["soft"], .002), B((.044, .006, .022), (0, -.020, .013), m["soft"], .002), B((.040, .044, .006), (0, .010, .004), m["rubber"], .002), rtube([(0, .012, z), (0, .040, z - .015), (.03, .060, .004), (.07, .050, .002), (.075, .010, .002)], .0018, m["pvc"])]
    return join(p["Id"], q)


def controller(p):
    m = G(); q = []; mb = bpy.data.metaballs.new("c"); mb.resolution = .0032; mb.render_resolution = .0032; mb.threshold = .55; ob = bpy.data.objects.new("c", mb); bpy.context.scene.collection.objects.link(ob)
    def ball(x, y, z, r, st=2.0): e = mb.elements.new(); e.co = (x, y, z); e.radius = r; e.stiffness = st
    for x in range(-4, 5): ball(x * .011, .006, .024, .031); ball(x * .010, -.012, .023, .028)
    for s in (-1, 1):
        for i in range(8): t = i / 7; ball(s * (.046 + .022 * t), -.012 - .056 * t, .024 - .010 * t, .031 - .009 * t)
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg)); bpy.data.objects.remove(ob); o = bpy.data.objects.new("body", me); bpy.context.scene.collection.objects.link(o); me.materials.clear(); me.materials.append((m["soft"], m["pale"], material("Pad_" + p["AccentHex"], hex_rgb(p["AccentHex"]), .34, coat=.25))[p["Look"].get("Style", 0)]); shade(o, 80); q.append(o)
    vs = [v.co.copy() for v in me.vertices]; Z = lambda x, y: max(v.z for v in vs if abs(v.x - x) < .004 and abs(v.y - y) < .004)
    for x, y in ((-.036, .010), (.020, -.016)): z = Z(x, y); q += [C(.0135, .004, (x, y, z), m["port"], segs=40, bevel=.001), C(.0050, .008, (x, y, z + .004), m["satin"], segs=24), C(.0095, .0040, (x, y, z + .0095), m["rubber"], segs=40, bevel=.0014), torus(.0078, .0012, (x, y, z + .0114), m["rubber"], segs=40, sides=6)]
    x, y = -.020, -.016; z = Z(x, y); q += [C(.0115, .003, (x, y, z), m["port"], segs=40, bevel=.0008), B((.0205, .0068, .0050), (x, y, z + .002), m["satin"], .001), B((.0068, .0205, .0050), (x, y, z + .002), m["satin"], .001)]
    for i, (dx, dy, h) in enumerate(((0, .0105, "E0B03A"), (.0105, 0, "D9466F"), (0, -.0105, "48A07A"), (-.0105, 0, "2B6CA3"))): x, y = .038 + dx, .010 + dy; q.append(C(.0050, .0050, (x, y, Z(x, y) + .0008), material("Btn_" + h, hex_rgb(h), .25, coat=.6), segs=28, bevel=.0012))
    q += [C(.0068, .002, (0, .008, Z(0, .008)), accent(p, True), segs=36, bevel=.0006)] + [B((.006, .0032, .002), (s * .013, .010, Z(s * .013, .010)), m["satin"], .0008) for s in (-1, 1)]
    for s in (-1, 1): y1 = max(v.y for v in vs if abs(v.x - s * .038) < .004); q.append(B((.030, .010, .009), (s * .038, y1 - .001, .031), m["satin"], .003, 3)); q.append(B((.024, .014, .012), (s * .040, y1, .017), m["rubber"], .004, 3))
    if p["Look"].get("Style") == 2: y1 = max(v.y for v in vs if abs(v.x) < .004); q += [C(.0050, .016, (0, y1 + .004, .022), m["rubber"], "Y", 20, .001), rtube([(0, y1 + .010, .022), (.004, y1 + .034, .012), (.040, y1 + .050, .004), (.085, y1 + .036, .003), (.098, y1 - .010, .003)], .0019, m["pvc"])]
    if p["Look"].get("Style") == 1:  # the second one: levers on the back, a lit line round the middle
        for s in (-1, 1): q += [turn(B((.011, .034, .005), (0, 0, 0), m["alum"], .002, 3), T((s * .046, -.026, .0035)) @ R(math.radians(s * 14), 4, "Z")), rtube([(s * (.010 + i * .009), .032 - i * i * .00055, Z(s * (.010 + i * .009), .030 - i * i * .00055) - .001) for i in range(6)], .0009, accent(p, True), 4)]
    o = join(p["Id"], q); lo = min(v.co.z for v in o.data.vertices); return turn(o, T((0, 0, -lo)))


def network(p):
    m = G(); k = p["Look"]["Kind"]; glow, acc = accent(p, True), accent(p); q = []
    if k == "router":
        big = p["Id"].endswith("r9"); W, D, H = (.300, .200, .046) if big else (.235, .150, .032); c = .030
        base = [(-W / 2 + c, -D / 2), (W / 2 - c, -D / 2), (W / 2, -D / 2 + c), (W / 2, D / 2), (-W / 2, D / 2), (-W / 2, -D / 2 + c)]; q += [plate("a", base, [], H * .55, m["soft"], .003, z=.004), plate("b", [(x * .97, y * .97) for x, y in base], [], H * .45, m["shroud2"], .005, z=.004 + H * .5)]
        q.append(B((W - 2 * c - .02, .0012, .0022), (0, -D / 2 - .0002, .004 + H * .3), glow)); q.append(plate("v", [(-.016, -.03), (.016, -.03), (.034, .05), (-.034, .05)], [], .0015, m["port"], .0004, z=.004 + H * .95)); q.append(text("t", "MERIDEX", .011, (0, -D / 2 + .024, .0043 + H * .95), m["white"], extrude=.0002))
        for i in range(8): q.append(B((.040 + i * .003, .0022, .0020), (0, -.022 + i * .0085, .0062 + H * .95), acc if i % 3 == 0 else m["satin"]))
        n = 4 if not big else 8
        for i in range(n):
            if big and i >= 4: s = 1 if i % 2 else -1; x, y, a = s * (W / 2 + .004), -.02 + (i // 6) * .075, s * .10
            else: x, y, a = -W / 2 + .03 + i * (W - .06) / 3, D / 2 + .004, (i - 1.5) * .09
            q.append(C(.0062, .016, (x, y, .022), m["rubber"], "X" if big and i >= 4 else "Y", 20, .001)); q.append(turn(plate("ant", [(-.0065, 0), (.0065, 0), (.0050, .150), (-.0050, .150)], [], .007, m["soft"], .002), T((x + math.copysign(.004, x) * (big and i >= 4), y + .004 * (not (big and i >= 4)), .022)) @ R(a, 4, "Y") @ R(math.pi / 2, 4, "X") @ T((0, 0, -.0035))))
        q += [C(.0025, .001, (-.03 + i * .010, -D / 2 - .0004, .004 + H * .42), glow, "Y", 12) for i in range(7)]
    elif k == "switch":
        W, D, H = .158, .100, .027; q += [B((W, D, H), (0, 0, H / 2 + .003), m["dark"], .0012), label("MERIDEX", .0070, -.056, -D / 2 - .0002, .0225, m["white"], depth=.0001)]
        for i in range(8): x = -.052 + i * .0152; q += [B((.0142, .003, .0125), (x, -D / 2 - .0008, .0125), m["steel"], .0006), B((.0116, .0006, .0092), (x, -D / 2 - .0022, .0118), m["port"]), B((.0022, .0006, .0014), (x - .004, -D / 2 - .0004, .0215), glow if i < 5 else m["satin"])]
    else:
        q += [B((.018, .044, .0085), (0, 0, .0062), m["soft"], .002, 2), B((.0122, .015, .0046), (0, -.0290, .0062), m["steel"], .0004), B((.0118, .012, .0018), (0, -.0300, .0052), m["port"]), text("t", "LINK", .0065, (0, .004, .0106), m["white"], (0, 0, math.pi / 2), .0001), B((.0020, .010, .0006), (.0055, -.008, .0105), glow)]; q += [turn(plate("ant", [(-.006, 0), (.006, 0), (.0050, .115), (-.0050, .115)], [], .005, m["soft"], .0015), T((0, .020, .006)) @ R(math.radians(58), 4, "X"))]
    return join(p["Id"], q)


def ups(p):
    m = G(); W, D, H = .100, .300, .230; q = [B((W, D, H), (0, 0, H / 2 + .006), m["soft"], .005, 2), B((W - .012, .006, H - .012), (0, -D / 2 - .001, H / 2 + .006), m["shroud2"], .003), B((.052, .003, .034), (0, -D / 2 - .0040, H - .040), m["port"], .001), B((.046, .001, .028), (0, -D / 2 - .0054, H - .040), accent(p, True)), C(.0095, .004, (0, -D / 2 - .004, H - .082), m["alum"], "Y", 36, .001), label("HALDEN", .0125, 0, -D / 2 - .0042, .060, m["white"]), label("BALLAST 700", .0066, 0, -D / 2 - .0042, .044, m["white"], weight="Medium")]
    q += [label("98%", .017, 0, -D / 2 - .0060, H - .041, m["port"], depth=.0001)] + [B((.0016, .006, .10), (s * W / 2, .02 + i * .010, H * .55), m["port"]) for i in range(8) for s in (-1, 1)] + [B((.090, .02, .006), (0, y, .003), m["rubber"], .001) for y in (-.12, .12)]
    return join(p["Id"], q)


PLUG = {"hdmi": (.0205, .0100, .0139, .0045), "dp": (.0205, .0105, .0160, .0048), "usbc": (.0125, .0070, .0083, .0025), "eth": (.0125, .0105, .0116, .0080)}


def cable(p):
    m = G(); k = p["Look"]["Kind"]; acc = accent(p); q = []; r = {"hdmi": .0030, "dp": .0032, "usbc": .0022, "eth": .0028}[k]; line = m["pvc"] if k != "eth" else acc; pts = []
    for i in range(120): a = i / 119 * 5.0 * 2 * math.pi; rr = .048 + .0045 * math.sin(a * 1.31) + .003 * math.sin(a * .7 + 1); pts.append((rr * 1.10 * math.cos(a), rr * math.sin(a), r + .0060 * (1 + math.sin(a * .5 + .4)) + r * .8 * (i / 119)))
    e = pts[-1]; pts = [(.012, -.092, r + .002), (.045, -.080, r + .002), (.056, -.040, r + .002)] + pts + [(e[0] - .002, e[1] + .035, r + .010), (e[0] - .030, e[1] + .066, r + .006), (e[0] - .060, e[1] + .070, r + .004)]
    q.append(rtube(pts, r, line, 4)); w, h, tw, th = PLUG[k]
    for end, nxt in ((pts[0], pts[1]), (pts[-1], pts[-2])):
        d = Vector(end) - Vector(nxt); a = math.atan2(d.y, d.x) - math.pi / 2; M = T(Vector(end) + Vector((0, 0, h / 2 - r))) @ R(a, 4, "Z"); body = [B((w, .030, h), (0, .012, 0), m["soft"] if k != "eth" else material("EthPlug", (.62, .66, .68), .15), .002, 2), C(r * 1.7, .014, (0, -.008, 0), m["rubber"], "Y", 18, .0006), B((tw, .012, th), (0, .032, 0), m["steel"] if k != "eth" else m["gold"], .0004)]
        if k != "eth": body.append(B((w * .55, .012, .0004), (0, .012, h / 2), acc))
        q += [turn(b, M) for b in body]
    for a in (.5, 3.6): q.append(turn(torus(.0125, .0022, (0, 0, 0), m["rubber"], "Y", 24, 6), T((.052 * math.cos(a), .048 * math.sin(a), .011)) @ R(a, 4, "Z")))
    return join(p["Id"], q)


def hub(p):
    m = G(); L, W, H = .112, .031, .0115; q = [B((L, W, H), (0, 0, H / 2 + .001), m["alum"], .0035, 3), text("t", "OAKLINE", .0085, (.018, 0, H + .0012), m["dark"], extrude=.0001), B((.002, .010, .0004), (-.040, 0, H + .001), accent(p, True))]
    for x, w, h in ((-.034, .0135, .0055), (-.015, .0135, .0055), (.010, .0150, .0050), (.032, .0090, .0032)): q.append(B((w, .0010, h), (x, -W / 2, H / 2 + .001), m["port"], .0006)); q.append(B((w * .8, .0012, h * .28), (x, -W / 2 - .0002, H / 2 + .0006), material("PortBlue", (.02, .10, .35), .4) if w == .0135 else m["satin"]))
    q += [rtube([(-L / 2, 0, .007), (-L / 2 - .03, .002, .006), (-L / 2 - .06, .022, .004), (-L / 2 - .05, .050, .004), (-L / 2 - .02, .058, .004)], .0024, m["pvc"]), turn(B((.022, .0115, .0065), (0, 0, 0), m["alum"], .0018, 2), T((-L / 2 - .008, .060, .005))), B((.009, .0083, .0025), (-L / 2 + .007, .060, .005), m["steel"], .0006)]
    return join(p["Id"], q)


def accessory(p):
    m = G(); k = p["Look"]["Kind"]; acc = accent(p); q = []
    if k == "stick": q += [B((.0185, .044, .0080), (0, 0, .0050), m["alum"], .0028, 3), B((.0125, .016, .0046), (0, -.028, .0050), m["steel"], .0004), B((.0105, .0145, .0016), (0, -.0290, .0060), m["port"]), text("t", "128 GB", .0062, (0, .000, .0091), m["dark"], (0, 0, math.pi / 2), .0001), torus(.0050, .0011, (0, .026, .0050), acc, segs=28, sides=8)]
    elif k == "ext": q += [B((.057, .100, .0095), (0, 0, .0058), m["dark"], .0040, 3), B((.0575, .012, .0097), (0, -.034, .0058), acc, .0040, 3), text("t", "OAKLINE", .0085, (0, .022, .0107), m["white"], extrude=.0001), text("t", "1 TB", .0130, (0, .000, .0107), m["white"], extrude=.0001), rtube([(0, .050, .006), (0, .070, .004), (.030, .085, .003), (.055, .060, .003), (.050, .020, .003)], .0020, m["pvc"]), B((.0095, .020, .0065), (.049, .008, .0040), m["soft"], .0015, 2), B((.0083, .007, .0025), (.0485, -.005, .0040), m["steel"], .0006)]
    elif k == "air": q += [C(.030, .175, (0, 0, .0885), material("CanWhite", (.66, .70, .72), .25, .5), segs=64, bevel=.002), C(.0302, .090, (0, 0, .085), acc, segs=64), torus(.029, .0018, (0, 0, .002), m["alum"], segs=56), torus(.0285, .0020, (0, 0, .176), m["alum"], segs=56), C(.024, .012, (0, 0, .181), m["alum"], segs=56, bevel=.002, r2=.014), C(.012, .022, (0, 0, .196), m["rubber"], segs=36, bevel=.002), B((.012, .030, .010), (0, .010, .206), m["rubber"], .003, 2), C(.0014, .110, (0, -.062, .200), m["port"], "Y", 12), label("CLEAN", .0165, 0, -.0304, .102, m["white"], depth=.0006), label("AIR", .0230, 0, -.0304, .078, m["white"], depth=.0006), label("OAKLINE", .0062, 0, -.0304, .058, m["white"], depth=.0006)]
    else:
        W, D = .165, .105; q += [B((W, D, .018), (0, 0, .009), m["soft"], .004, 2), B((W - .012, D - .012, .0016), (0, 0, .0182), m["foam"]), B((W, .018, D), (0, D / 2 + .007, .012 + D / 2), m["soft"], .004, 2), label("OAKLINE", .0165, 0, D / 2 - .0022, .012 + D * .62, m["white"]), label("BUILDER KIT", .0085, 0, D / 2 - .0022, .012 + D * .40, acc)]
        q += [C(.0085, .072, (-.030, -.030, .0225), acc, "X", 28, .002), C(.0092, .018, (-.052, -.030, .0225), m["rubber"], "X", 28, .0015), C(.0032, .055, (.030, -.030, .0225), m["steel"], "X", 20), C(.0048, .012, (.054, -.030, .0225), m["alum"], "X", 20, .0006)]
        for i in range(24): x = -.070 + (i % 12) * .0127; y = .004 + (i // 12) * .026; q.append(C(.0032, .020, (x, y, .0215), m["steel"], "Y", 6)); q.append(C(.0018, .008, (x, y - .013, .0215), acc if i % 6 == 0 else m["dark"], "Y", 10, 0, .0008))
    return join(p["Id"], q)


def laptop(p):
    m = G(); inch = p["Spec"]["Inches"]; game = p["Look"]["Style"] == 1; h = inch * .0254 / math.hypot(16 / 10, 1); w = h * 1.6; W, D, H = w + .014, h + .024, .021 if game else .0145; q = []; body = m["dark"] if game else m["alum"]; glow = accent(p, True)
    if p["Id"].endswith("l5"): body = material("SlateAlu", (.16, .20, .25), .34, .9, grain=.05)
    q += [plate("base", [(-W / 2, -D / 2), (W / 2, -D / 2), (W / 2, D / 2), (-W / 2, D / 2)], [], H - .003, body, .003, z=.003)]; pic = picture("Keys_laptop", "keys_laptop.png", .5); caps, kw, kh = keycaps("tkl", pic, .0016, .0004, .0010, .01905 * .86 * W / .34, False)
    q += [B((kw + .006, kh + .006, .0006), (0, .040, H + .0002), m["port"] if not game else glow), turn(caps, T((0, .040, H + .0004))), B((.125, .076, .0004), (0, -D / 2 + .046, H + .0002), m["satin"] if game else material("PadAlu", (.46, .47, .48), .25, .9)), B((W * .3, .0030, .0030), (0, -D / 2, H - .002), m["port"])]
    lid = [plate("lid", [(-W / 2, 0), (W / 2, 0), (W / 2, D - .006), (-W / 2, D - .006)], [], .0062, body, .0022), plate("bz", [(-W / 2 + .002, .002), (W / 2 - .002, .002), (W / 2 - .002, D - .008), (-W / 2 + .002, D - .008)], [], .0006, m["port"], .0001, z=.0061)]; bg = picture("Screen_" + WALLS[p["Id"]], WALLS[p["Id"]] + ".jpg", .25, 1.15)
    s = screen(w, h, bg, R(-math.pi / 2, 4, "X") @ T((0, 0, 0))); s.data.transform(T((0, D - .006 - (D - .006 - h) * .35, .0069)) @ R(math.pi, 4, "Z") @ Matrix.Scale(1, 4)); lid.append(s)
    # The screen was made facing up with its top towards the hinge; turn it so the top is far from the hinge.
    c = Vector((0, D - .006 - (D - .006 - h) * .35 - h / 2, 0)); s.data.transform(T(c) @ R(math.pi, 4, "Z") @ T(-c)); lid.append(turn(text("n", p["Brand"].upper(), .0055, (0, 0, 0), m["satin"], extrude=.0001), T((0, .0075, .0069))))
    a = math.radians(108); q += [turn(o, T((0, D / 2 - .004, H - .001)) @ R(math.pi - a, 4, "X") @ T((0, 0, -.0062))) for o in lid]
    for s_ in (-1, 1): q += [C(.0042, .040, (s_ * W * .32, D / 2 - .002, H - .001), m["port"], "X", 20, .0006), B((.012, .010, .003), (s_ * (W / 2 - .02), -D / 2 + .02, .0015), m["rubber"]), B((.012, .010, .003), (s_ * (W / 2 - .02), D / 2 - .02, .0015), m["rubber"])]
    if game: q += [B((W - .06, .0014, .0024), (0, -D / 2 - .0003, H * .45), glow)] + [B((.0014, .010, .006), (s_ * W / 2, D * .15 + i * .014, H * .6), m["port"]) for s_ in (-1, 1) for i in range(5)]
    q += [B((.0012, .0135, .0050), (s_ * W / 2, -.02 + i * .022, H * .55), m["port"]) for s_ in (-1, 1) for i in range(2)]
    return join(p["Id"], q)


def desktop(p):
    m = G(); W, D, H = .165, .350, .355; q = [B((W, D, H), (0, 0, H / 2 + .008), m["soft"], .003), B((W, .012, H - .004), (0, -D / 2 - .004, H / 2 + .008), m["shroud2"], .005, 3), B((.0035, .0016, H - .06), (-W * .30, -D / 2 - .0104, H / 2 + .008), accent(p))]
    q += [label("PELLORY", .0130, .018, -D / 2 - .0103, .060, m["white"]), label("HUTCH", .0085, .018, -D / 2 - .0103, .044, m["white"], weight="Medium"), C(.0085, .003, (.045, -D / 2 - .010, H - .030), m["alum"], "Y", 32, .001), torus(.0092, .0007, (.045, -D / 2 - .0108, H - .030), accent(p, True), "Y", 32, 6)]
    q += [B((.0145, .002, .0065), (.045, -D / 2 - .0100, H - .058 - i * .015), m["port"], .0006) for i in range(3)] + [B((W * .42, .0016, .0030), (.018, -D / 2 - .0100, .10 + i * .0085), m["port"]) for i in range(14)]
    q += [C(.013, .010, (x * .055, y * .13, .005), m["rubber"], segs=24, bevel=.001) for x in (-1, 1) for y in (-1, 1)] + [B((.001, .10, .003), (s * W / 2, .05, .09 + i * .012), m["port"]) for s in (-1, 1) for i in range(12)] + [B((.030, .002, .15), (-.055, D / 2, H - .10), m["steel"]), B((.12, .002, .11), (0, D / 2, .075), m["satin"])]
    return join(p["Id"], q)


KINDS2 = {"monitor": monitor, "keyboard": keyboard, "mouse": mouse, "mousepad": mousepad, "headset": headset, "speaker": speaker, "microphone": microphone, "webcam": webcam, "controller": controller, "networking": network, "ups": ups, "cable": cable, "adapter": hub, "accessory": accessory, "laptop": laptop, "desktop": desktop, "chair": lambda p: __import__("chairs").chair(p)}
TILT = {"keyboard": 34, "mouse": 26, "mousepad": 26, "controller": 50, "cable": 40, "adapter": 28, "accessory": 24, "networking": 12, "laptop": 6, "webcam": 6}
YAW = {"monitor": -16, "keyboard": -18, "mouse": 146, "mousepad": -20, "headset": -32, "speaker": -20, "microphone": -14, "webcam": -20, "controller": 12, "networking": -24, "ups": -34, "cable": -20, "adapter": -24, "accessory": -22, "laptop": -26, "desktop": -34, "chair": -34}


def make2(p): return __import__("desk").KINDS3[p["Look"]["Make"]](p) if "Make" in p["Look"] else KINDS2[p["Category"]](p)


def photo(p):
    flat = p["Look"].get("Kind") == "air"; tilt, yaw = p["Look"].get("Tilt", 0 if flat else TILT.get(p["Category"], 0)), p["Look"].get("Yaw", 0 if p["Id"] == "mousepad-quillon-p3" else YAW[p["Category"]])
    return [make2(p)], R(math.radians(tilt), 4, "X") @ R(math.radians(yaw), 4, "Z")


JOBS = [("Products", named(p["Id"], lambda p=p: make2(p))) for p in PRODUCTS.values() if p["Category"] in KINDS2]
