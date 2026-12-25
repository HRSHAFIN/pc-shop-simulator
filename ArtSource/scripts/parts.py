"""PC parts, modelled in the position they have inside a case.
Frame (Blender): x runs from the rear of the case (-) to its front (+), z is up, the open side faces -y (the person
building). Every part's origin is the point where it mounts, so the game only needs one anchor per slot.
The same numbers live in Game/Code/World/PcLayout.cs."""
import json
from products import *

R, T = Matrix.Rotation, Matrix.Translation
PRODUCTS = {p["Id"]: p for p in json.load(open(os.path.join(ROOT, "Game", "Data", "products.json"), encoding="utf8"))}
BOARD = {"ATX": (.244, .305), "mATX": (.244, .244), "ITX": (.170, .170)}
PCB_TEX = os.path.join(ROOT, "Game", "Assets", "Textures", "Pbr")


def B(size, loc, m, bevel=0.0, segs=1, rot=None): return box("b", size, loc, m, bevel, segs, rot)
def C(r, d, loc, m, axis="Z", segs=32, bevel=0.0, r2=None): return cylinder("c", r, d, loc, m, axis, segs, bevel, r2)
def turn(o, M): o.data.transform(M); return o
def named(name, fn): fn.__name__ = name; return fn  # so that ONLY=product builds just this one


def label(body, size, x, y, z, m, align="CENTER", depth=.0002, weight="Bold", rot=0):
    """Lettering on a surface that faces the builder (-y). rot turns it in its plane."""
    return text("t", body, size, (x, y, z), m, (math.pi / 2, rot, 0), depth, align, weight)


def torus(r, thick, loc, m, axis="Z", segs=48, sides=10):
    bpy.ops.mesh.primitive_torus_add(major_radius=r, minor_radius=thick, major_segments=segs, minor_segments=sides)
    o = bpy.context.object
    o.data.materials.append(m)
    if axis != "Z": o.data.transform(R(math.pi / 2, 4, "Y" if axis == "X" else "X"))
    o.data.transform(T(loc))
    shade(o, 60)
    return o


def sheet(u, v, holes, thick, m, axis, at, bevel=0):
    """Sheet metal with rectangular (u0,u1,v0,v1) and round (u,v,r) holes. axis: the direction it faces; (u,v) are the other two."""
    us, vs = {u[0], u[1]}, {v[0], v[1]}
    rects = [h for h in holes if len(h) == 4]; rounds = [h for h in holes if len(h) == 3]
    for h in rects: us |= {min(max(h[0], u[0]), u[1]), min(max(h[1], u[0]), u[1])}; vs |= {min(max(h[2], v[0]), v[1]), min(max(h[3], v[0]), v[1])}
    for x, y, r in rounds: us |= {x - r, x + r}; vs |= {y - r, y + r}
    us, vs = sorted(us), sorted(vs)
    bm = bmesh.new(); grid = {}
    P = lambda i, j: grid.setdefault((i, j), bm.verts.new((us[i], vs[j], 0)))
    for i in range(len(us) - 1):
        for j in range(len(vs) - 1):
            cu, cv = (us[i] + us[i + 1]) / 2, (vs[j] + vs[j + 1]) / 2
            if any(h[0] < cu < h[1] and h[2] < cv < h[3] for h in rects): continue
            c = next((h for h in rounds if abs(cu - h[0]) < h[2] and abs(cv - h[1]) < h[2]), None)
            if c is None: bm.faces.new((P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1)))
    for x, y, r in rounds:  # square frame around a round hole
        n = 48; ring = [bm.verts.new((x + r * .97 * math.cos(2 * math.pi * k / n), y + r * .97 * math.sin(2 * math.pi * k / n), 0)) for k in range(n)]
        def edge(a):
            c, s = math.cos(a), math.sin(a); k = r / max(abs(c), abs(s)); return (x + c * k, y + s * k, 0)
        rim = [bm.verts.new(edge(2 * math.pi * k / n)) for k in range(n)]
        for k in range(n): bm.faces.new((ring[k], rim[k], rim[(k + 1) % n], ring[(k + 1) % n]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ret = bmesh.ops.extrude_face_region(bm, geom=list(bm.faces))
    bmesh.ops.translate(bm, vec=(0, 0, thick), verts=[g for g in ret["geom"] if isinstance(g, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    M = {"z": Matrix(((1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 1, at), (0, 0, 0, 1))), "x": Matrix(((0, 0, 1, at), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))), "y": Matrix(((1, 0, 0, 0), (0, 0, 1, at), (0, 1, 0, 0), (0, 0, 0, 1)))}[axis]
    bmesh.ops.transform(bm, matrix=M, verts=bm.verts)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _object("sheet", bm, m, 30)


from shoplib import _object  # noqa: E402  (used by sheet)


def PM():
    m = mats()
    m["pcbtex"] = pbr("PCBoard", "pcb", .16)
    m["slot"] = material("SlotDark", (.012, .012, .013), .35)
    m["sink"] = material("SinkGrey", (.055, .058, .062), .38, .75, grain=.05)
    m["silver"] = material("SinkSilver", (.50, .51, .52), .34, .95, grain=.06)
    m["steelcase"] = material("CaseInner", (.03, .031, .033), .5, .3)
    m["brass"] = material("Brass", (.70, .48, .18), .28, 1.0)
    m["pvc"] = material("CableBlack", (.010, .010, .011), .55)
    m["clear"] = material("Diffuser", (.75, .77, .78), .4, emit=.25)
    return m


def pbr(name, base, metres):
    """Same surface as the game uses, for product photos."""
    global TEX
    import shoplib
    old, shoplib.TEX = shoplib.TEX, PCB_TEX
    try: return textured(name, base, metres, bump=.5)
    finally: shoplib.TEX = old


def accent(p, glow=False):
    h = p["AccentHex"]
    return material(("Glow_" if glow else "Accent_") + h, hex_rgb(h), .4 if glow else .32, 0 if glow else .3, emit=2.0 if glow else 0, coat=0 if glow else .3)


# ---- processor -------------------------------------------------------------------------------------------------

def cpu(p):
    """Origin: centre of the socket on the board surface. The lid faces the builder."""
    m = PM(); q = []
    w, h = (.0375, .045) if p["Look"]["Lid"] == 0 else (.040, .040)
    q.append(B((w, .0012, h), (0, -.0034, 0), m["pcb"], .0003))
    lid = material("LidSteel", (.60, .61, .62), .24, 1.0, grain=.05)
    if p["Look"]["Lid"] == 0:
        q.append(B((w - .003, .0012, h - .009), (0, -.0045, 0), lid, .0005, 2)); q.append(B((w - .0065, .0016, h - .0135), (0, -.0058, 0), lid, .0006, 2))
    else:
        e = .0178; cut = [(a, b, *z) for a, b in ((-.0125, -.007), (.007, .0125)) for z in ((-e - .001, -e + .0035), (e - .0035, e + .001))]
        q.append(sheet((-e, e), (-e, e), cut + [(c, d, a, b) for a, b, c, d in cut], .0027, lid, "y", -.0067))
        for i in range(6): q.append(B((.0008, .0005, .0005), (-.0105 + (i % 2) * .0014, -.0042, -.012 + i * .004), m["alu"]))
    ink = material("Engraved", (.16, .165, .17), .5, .6)
    top = -.0067 if p["Look"]["Lid"] == 0 else -.0067
    q += [label(p["Brand"].upper(), .0042, 0, top, .0085, ink, depth=.00005), label(p["Model"], .0036, 0, top, .0025, ink, depth=.00005), label("MADE FOR " + p["Spec"]["Socket"], .0019, 0, top, -.003, ink, depth=.00005, weight="Medium")]
    q.append(B((w - .004, .0003, h - .004), (0, -.00265, 0), m["gold"]))
    tri = plate("tri", [(0, 0), (.003, 0), (0, .003)], [], .0002, m["gold"]); q.append(turn(tri, T((-w / 2 + .001, -.0041, -h / 2 + .001)) @ R(math.pi / 2, 4, "X")))
    return join(p["Id"], q)


# ---- motherboard -----------------------------------------------------------------------------------------------

def spots(form):
    """Where things sit on a board: from its top left corner, right and down, in metres."""
    if form == "ITX": return dict(cpu=(.080, .072), dimm=(.142, .072), pcie=[.158], m2=[(.085, .134), (.085, .134)], atx=(.164, .110), sata=(.163, .144), eps=(.030, .007), chip=None)
    return dict(cpu=(.118, .083), dimm=(.178, .083), pcie=[.180, .241] if form == "ATX" else [.180, .2205], m2=[(.098, .163), (.100, .2045), (.100, .2665), (.100, .290)], atx=(.238, .112), sata=(.236, .205), eps=(.030, .007), chip=(.193, .222))


def board(p):
    """Origin: top left corner on the board surface. Sockets, slots and ports face the builder."""
    m = PM(); s = p["Spec"]; st = p["Look"]["Style"]; W, H = BOARD[s["Form"]]; L = spots(s["Form"]); q = []
    X = lambda u: u
    q.append(world_uv(B((W, .0016, H), (W / 2, .0008, -H / 2), m["pcbtex"], .0002)))
    acc, glow = accent(p), accent(p, True)
    sink = m["sink"] if st else m["silver"]
    # Processor socket: frame, lever, contact bed, cooler holes.
    cu, cv = L["cpu"]
    q.append(B((.056, .0024, .062), (cu, -.0012, -cv), m["slot"], .0006))
    for dz in (-.0275, .0275): q.append(B((.052, .0018, .006), (cu, -.0032, -cv + dz), m["steel"], .0006))
    for dx in (-.0245, .0245): q.append(B((.0045, .0018, .052), (cu + dx, -.0032, -cv), m["steel"], .0006))
    q.append(B((.036, .0005, .040), (cu, -.0026, -cv), m["gold"], 0)); q.append(B((.014, .0008, .016), (cu, -.0027, -cv), m["slot"]))
    q.append(tube("lever", [(cu + .031, -.003, -cv + .026), (cu + .031, -.0035, -cv - .020), (cu + .031, -.004, -cv - .030), (cu + .026, -.005, -cv - .034)], .0008, m["steel"], 4))
    for dx in (-.039, .039):
        for dz in (-.039, .039): q.append(torus(.0026, .0007, (cu + dx, -.0002, -cv + dz), m["silver"], "Y", 20, 6)); q.append(C(.0021, .0004, (cu + dx, -.0002, -cv + dz), m["port"], "Y", 16))
    # Memory slots.
    du, dv = L["dimm"]
    for i in range(s["MemSlots"]):
        x = du + i * .0098
        c = m["slot"] if (i % 2 == 0 or st == 0) else m["shroud2"]
        q.append(B((.0072, .0095, .142), (x, -.00475, -dv), c, .0006)); q.append(B((.0022, .0004, .132), (x, -.0096, -dv), m["port"]))
        for e in (-1, 1): q.append(B((.0066, .014, .0075), (x, -.008, -dv + e * .0735), m["white"] if st == 0 else m["shroud2"], .0012, 2))
        if st == 2: q.append(B((.0078, .0070, .1425), (x, -.0036, -dv), m["silver"], .0004))
    # Voltage regulators and their heatsinks, chokes and capacitors.
    vr = [(.040, .083, .022, .100)] + ([(.118, .021, .092, .020)] if st else [])
    if s["Form"] == "ITX": vr = [(.022, .070, .018, .078)] + [(.082, .017, .070, .014)]
    for (u, v, w, h) in vr:
        tall = .026 if st == 2 else .018
        q.append(B((w, .004, h), (u, -.002, -v), sink, .0008))
        long_x = w > h; n = int((w if long_x else h) / .0058)
        for k in range(n):
            t = -((w if long_x else h) / 2) + .003 + k * .0058
            q.append(B((.0032, tall, h) if long_x else (w, tall, .0032), (u + (t if long_x else 0), -.004 - tall / 2, -v + (0 if long_x else t)), sink, .0005))
        if st == 2: q.append(B((w * .8, .0012, .003) if long_x else (.003, .0012, h * .8), (u, -.0045 - tall, -v), glow, .0004))
    for i in range(8 if s["Form"] != "ITX" else 5):
        q.append(B((.0075, .0055, .0075), (.0565 + .0005 * (i % 2), -.00275, -.050 - i * .0092) if s["Form"] != "ITX" else (.036, -.00275, -.050 - i * .0092), m["chip"], .0008))
    rnd = __import__("random").Random(p["Id"])
    def caps(n, x0, x1, z0, z1):
        for _ in range(n):
            x, z = rnd.uniform(x0, x1), -rnd.uniform(z0, z1)
            q.append(C(.0029, .0080, (x, -.004, z), m["silver"], "Y", 14, .0004)); q.append(B((.0025, .0002, .0055), (x + .0014, -.0081, z), m["port"]))
    caps(7, .150, .168, .015, .150) if s["Form"] != "ITX" else caps(3, .12, .132, .02, .04)
    if s["Form"] != "ITX": caps(5, .010, .040, .200, min(.236, H - .01))
    for _ in range(90 if s["Form"] == "ATX" else 60):
        x, z = rnd.uniform(.006, W - .006), -rnd.uniform(.006, H - .006); a, b = rnd.choice([(.0016, .0009), (.0010, .0018), (.0032, .0025), (.0045, .0045)])
        q.append(B((a, .0009, b), (x, -.00045, z), rnd.choice([m["chip"], m["alu"], m["chip"]])))
    # Expansion slots.
    for i, v in enumerate(L["pcie"]):
        steel = i == 0 and st > 0
        q.append(B((.0895, .0110, .0072), (.0925, -.0055, -v), m["slot"], .0006)); q.append(B((.083, .0003, .0022), (.0925, -.0111, -v), m["port"]))
        if steel: q.append(B((.0900, .0085, .0084), (.0925, -.0043, -v), m["silver"], .0004))
        q.append(B((.008, .0085, .0095), (.1405, -.0062, -v), m["white"] if st == 0 else m["shroud2"], .001))
    if s["Form"] == "ATX": q.append(B((.025, .0110, .0072), (.060, -.0055, -.2205), m["slot"], .0006))
    # Drive slots on the board: socket at the left, stand-off at the right. Better boards have cooling plates.
    for i in range(s["M2"]):
        u, v = L["m2"][i]
        if s["Form"] == "ITX" and i == 1: continue
        q.append(B((.0065, .0042, .0225), (u - .0425, -.0021, -v), m["slot"], .0004)); q.append(C(.0028, .0026, (u + .0405, -.0013, -v), m["brass"], "Y", 16))
        q.append(label("M.2_" + str(i + 1), .0032, u + .0535, -.0001, -v, m["white"], depth=.00004, weight="Medium"))
    # Chipset cover, battery, connectors.
    if L["chip"] and L["chip"][1] + .02 < H:
        u, v = L["chip"]
        q.append(plate_y([(-.026, -.022), (.020, -.022), (.026, -.016), (.026, .022), (-.020, .022), (-.026, .016)], .008 + .004 * st, sink, (u, 0, -v)))
        q.append(label(p["Brand"].upper(), .0056, u, -(.0083 + .004 * st), -v + .003, m["white"] if st else m["chip"], depth=.0001)); q.append(label(p["Model"].split()[0].upper(), .0036, u, -(.0083 + .004 * st), -v - .005, m["white"] if st else m["chip"], depth=.0001, weight="Medium"))
        if st: q.append(B((.040, .0006, .0018), (u, -(.0083 + .004 * st), -v - .013), glow if st == 2 else acc, .0002))
    bu, bv = (.150, .2) if s["Form"] != "ITX" else (.050, .150)
    q.append(C(.0105, .0034, (bu, -.0040, -bv), m["steel"], "Y", 32, .0005)); q.append(C(.0118, .0030, (bu, -.0015, -bv), m["slot"], "Y", 32))
    au, av = L["atx"]
    q.append(B((.0085, .0125, .0520), (au, -.00625, -av), m["slot"], .0006))
    for i in range(12):
        for j in range(2): q.append(B((.0026, .0003, .0026), (au - .002 + j * .004, -.0126, -av + .0231 - i * .0042), m["port"], .0004))
    eu, ev = L["eps"]
    q.append(B((.0185, .0125, .0085), (eu, -.00625, -ev), m["slot"], .0006))
    for i in range(4):
        for j in range(2): q.append(B((.0026, .0003, .0026), (eu - .0063 + i * .0042, -.0126, -ev - .002 + j * .004), m["port"], .0004))
    su, sv = L["sata"]
    for i in range((s["Sata"] + 1) // 2): q.append(B((.0135, .0125, .0155), (su, -.00625, -sv - i * .0168), m["slot"], .0008)); q.append(B((.0004, .0055, .0120), (su + .0069, -.0065, -sv - i * .0168), m["port"]))
    for (u, n) in ((W - .030, 5), (W - .062, 5), (W - .100, 4), (.030, 5)):
        q.append(B((n * .00254, .0025, .0051), (u, -.00125, -H + .006), m["slot"]))
        for i in range(n):
            for j in range(2): q.append(B((.0006, .006, .0006), (u - (n - 1) * .00127 + i * .00254, -.0045, -H + .0047 + j * .00254), m["gold"]))
    for (u, v) in ((.150 if s["Form"] != "ITX" else .118, .006), (.012, H - .03)): q.append(B((.0102, .0062, .0033), (u, -.0031, -v), m["white"], .0003))
    # Rear connectors and their cover.
    ports(q, m, st, s)
    if st:
        q.append(B((.028 if st == 1 else .034, .037 + st * .003, .150 if s["Form"] != "ITX" else .140), (.0145 + st * .002, -.0205 - st * .0015, -.0795 if s["Form"] != "ITX" else -.074), m["shroud"], .0035, 2))
        q.append(label(p["Brand"].upper(), .0125, .0145 + st * .002, -.0393 - st * .003, -.079, m["white"], rot=-math.pi / 2)); q.append(B((.0022, .0004, .10), (.0255 + st * .002, -.0392 - st * .003, -.079), glow if st == 2 else acc))
    for (u, v) in ((.0065, .0065), (.0065, .1635), (.2360 if W > .2 else .1635, .0065), (W - .008, .1635), (.0065, H - .0065), (W - .008, H - .0065)):
        if v < H and u < W: q.append(C(.0040, .0003, (u, -.0001, -v), m["silver"], "Y", 20)); q.append(C(.0020, .0005, (u, -.0002, -v), m["port"], "Y", 14))
    q.append(label(p["Name"] if "Name" in p else p["Brand"] + " " + p["Model"], .0062, .098, -.0001, -(.1965 if s["Form"] == "ATX" else .2015 if s["Form"] == "mATX" else .1665), m["white"], depth=.00004))
    return join(p["Id"], q)


def plate_y(pts, thick, m, loc, bevel=.0008):
    """A flat shape in the x-z plane that rises towards the builder."""
    return turn(plate("p", pts, [], thick, m, min(bevel, thick * .3)), T(loc) @ R(math.pi / 2, 4, "X"))


def ports(q, m, st, s):
    """Rear connector block along the left edge, centred on x = 0."""
    x = .006; top = .012
    blue, red = material("PortBlue", (.02, .10, .35), .4), material("PortRed", (.35, .03, .03), .4)
    def usb(z, n, c):
        q.append(B((.020, .0165, .0145), (x, -.0083, -z), m["steel"], .0004))
        for k in range(n): q.append(B((.0008, .0058, .0128), (-.0042, -.0045 - k * .0078, -z), m["port"])); q.append(B((.001, .0016, .0108), (-.0046, -.0040 - k * .0078, -z), c))
    q.append(B((.020, .0060, .0150), (x, -.0035, -(top + .004)), m["steel"], .0004)); q.append(B((.0008, .0038, .0135), (-.0042, -.0035, -(top + .004)), m["port"]))
    q.append(B((.020, .0060, .0165), (x, -.0112, -(top + .004)), m["steel"], .0004)); q.append(B((.0008, .0038, .0145), (-.0042, -.0112, -(top + .004)), m["port"]))
    for k, z in enumerate((.036, .054, .072)): usb(z, 2, (m["port"], blue, red)[k])
    q.append(B((.020, .0290, .0165), (x, -.0145, -.092), m["steel"], .0005)); q.append(B((.0008, .0115, .0125), (-.0042, -.0075, -.092), m["port"])); q.append(B((.0008, .0100, .0125), (-.0042, -.0215, -.092), m["port"]))
    for k in range(3):
        c = (material("JackGreen", (.05, .30, .08), .4), material("JackPink", (.45, .12, .20), .4), blue)[k]
        q.append(C(.0042, .018, (x, -.006 - k * .0105, -.110), m["slot"], "X", 24)); q.append(C(.0035, .001, (-.0036, -.006 - k * .0105, -.110), c, "X", 24)); q.append(C(.0018, .0014, (-.0036, -.006 - k * .0105, -.110), m["port"], "X", 16))
    if st: q += [C(.0032, .012, (-.004, -.008 - k * .016, -.128), m["brass"], "X", 16) for k in range(2)]


# ---- memory, drives --------------------------------------------------------------------------------------------

def ram(p):
    """One stick standing in its slot. Origin: middle of the slot on the board surface."""
    st = p["Look"]["Style"]; m = PM(); o = None
    if st == 0:
        W = .13335; q = [world_uv(B((W, .0013, .031), (0, 0, .0155), material("PCBGreen", (.012, .05, .030), .42, coat=.3), 0))]
        for i in range(72):
            x = -W / 2 + .004 + i * (W - .008) / 71
            if abs(x - .003) > .0022: q += [B((.0011, .0001, .0032), (x, s * .00068, .0019), m["gold"]) for s in (-1, 1)]
        for i in range(8): q.append(B((.0105, .0011, .0125), (-.0560 + i * .016 + (.0 if i < 4 else .0), -.0012, .0170), m["chip"], .0002))
        for i in range(24): q.append(B((.0012, .0006, .0007), (-.060 + i * .0052, -.0009, .0268), m["alu"]))
        q.append(B((.046, .0002, .011), (.030, -.00185, .0170), m["white"])); q.append(label("NYVANE " + p["Model"].upper(), .0042, .030, -.0020, .0185, m["chip"], depth=.00003)); q.append(label(p["Tagline"].split()[-1], .0032, .030, -.0020, .0135, m["chip"], depth=.00003, weight="Medium"))
        o = join(p["Id"], q)
    else:
        o = build_ram(p["AccentHex"], p["Id"])
        if st == 2: o = join(p["Id"], [o, B((.118, .0052, .0078), (0, 0, .0390), m["clear"], .0018, 3), B((.112, .0056, .0022), (0, 0, .0405), accent(p, True), .0008, 2)])
    # Long side up the board, contacts towards the board.
    return turn(o, Matrix(((0, -1, 0, 0), (0, 0, -1, -.0040), (1, 0, 0, 0), (0, 0, 0, 1))))


def ssd(p):
    m = PM(); acc = accent(p); s = p["Spec"]
    big = f'{s["SizeGb"] // 1000} TB' if s["SizeGb"] >= 1000 else f'{s["SizeGb"]} GB'
    if p["Look"]["Kind"] == "M2":  # lies on the board; origin at the middle of the drive on the board surface
        o = build_ssd(p["AccentHex"], p["Id"]); q = [o]
        if p["Look"]["Sink"]:
            q.append(B((.074, .0215, .0032), (.002, 0, .0042), m["sink"], .0006))
            for i in range(9): q.append(B((.070, .0011, .0055), (.002, -.0092 + i * .0023, .0082), m["sink"], .0002))
            q.append(B((.016, .0215, .0062), (.028, 0, .0082), m["shroud"], .0006)); q.append(text("t", big, .0072, (.028, 0, .0114), m["white"], extrude=.0001))
        return turn(join(p["Id"], q), T((0, -.0030, 0)) @ R(math.pi / 2, 4, "X"))
    # 2.5 inch drive, label towards the builder; origin: middle of its back.
    q = [B((.0698, .0068, .1002), (0, -.0034, 0), m["sink"], .0014, 2), B((.060, .0003, .070), (0, -.0069, .006), m["shroud"], .0001), B((.060, .0004, .010), (0, -.0069, -.024), acc)]
    q += [label("BRACKWELL", .0088, 0, -.0071, .028, m["white"], depth=.0001), label("HARBOUR", .0062, 0, -.0071, .016, m["white"], depth=.0001, weight="Medium"), label(big, .0125, 0, -.0071, -.003, m["white"], depth=.0001), label("SATA SSD  2.5 in", .0042, 0, -.0072, -.024, m["shroud"], depth=.0001, weight="Medium")]
    q.append(B((.032, .0040, .0010), (.010, -.0032, -.0503), m["port"]))
    return join(p["Id"], q)


def hdd(p):
    """3.5 inch drive lying in a bay: lid up, long side towards the builder's left and right... origin: middle of its underside."""
    m = PM(); acc = accent(p); W, D, H = .1016, .147, .0261; q = []; tight = p["Look"].get("Sealed")  # filled with helium: a welded lid without a spindle
    q.append(B((W, D, H - .004), (0, 0, (H - .004) / 2), m["silver"], .001)); q.append(B((W - .002, D - .002, .004), (0, 0, H - .002), m["alu"] if not tight else m["shroud2"], .0012, 2))
    if not tight: q.append(C(.046, .0008, (0, -.020, H + .0002), m["silver"], segs=64, bevel=.0003)); q.append(C(.010, .0010, (0, -.020, H + .0004), m["steel"], segs=32, bevel=.0003))
    else: q += [B((W - .012, D - .012, .0010), (0, 0, H + .0002), m["steel"], .0004), text("t", "HELIUM", .0088, (0, .050, H + .0009), m["chip"], extrude=.00003)]
    q.append(B((.070, .085, .0002), (0, -.018, H + .0010), m["white"])); q.append(B((.070, .016, .0003), (0, -.052, H + .0010), acc))
    q += [text("t", "BRACKWELL", .0105, (0, .012, H + .0012), m["chip"], extrude=.00003), text("t", p["Model"], .0088, (0, -.004, H + .0012), m["chip"], extrude=.00003, weight="Medium"), text("t", "7200 rpm  SATA  3.5 in", .0050, (0, -.020, H + .0012), m["chip"], extrude=.00003, weight="Medium")]
    for sx in (-1, 1):
        for y in (-.068, 0, .068): q.append(C(.0026, .0008, (sx * .045, y, H + .0002), m["steel"], segs=14, bevel=.0002))
    q.append(B((.040, .0020, .0070), (.012, D / 2, .0060), m["port"], .0005)); q.append(label(p["Model"].split()[0].upper(), .010, 0, -D / 2 - .0001, .011, m["chip"], depth=.0001))
    return join(p["Id"], q)


# ---- graphics cards --------------------------------------------------------------------------------------------

def gpu(p):
    """Origin: rear case wall, board surface, middle of the slot. The card runs to the front, fans face down."""
    m = PM(); s = p["Spec"]; acc, glow = accent(p), accent(p, True)
    L, n, fat = s["LengthMm"] / 1000, p["Look"]["Fans"], s["Slots"]
    TH = .0195 * fat - .004; Hh = .112 if n == 1 else .118 if fat == 2 else .130
    tess = p["Brand"] == "Tesselax"; light = not tess
    shell = m["shroud"] if tess else material("PlasticSilver", (.36, .37, .385), .36, .5, grain=.05)
    trim = m["shroud2"] if tess else m["shroud"]
    new = p["Look"].get("Gen") == 2  # the generation that comes out during the game: colours the other way round, lit rings, wider cut corners
    if new: shell, trim = trim, (material("DarkAlu", (.07, .075, .082), .36, .8, grain=.05) if tess else shell)
    q = []
    # Local frame while building: x along the card from the bracket, y = distance from the board, z = up; fans at the bottom.
    zt, zb = .0060, .0060 - TH
    yb, yt = .0125, .0125 + Hh
    q.append(B((L - .030, Hh - .010, .0016), (.006 + (L - .030) / 2, yb + (Hh - .010) / 2, 0), m["pcb"]))
    fr = min((L - .020) / n / 2 - .004, Hh / 2 - .009); fx = [.010 + (L - .016) * (i + .5) / n for i in range(n)]; fy = yb + Hh / 2 + .002
    c = .021 if new else .012
    outline = [(.004, yb), (L - c, yb), (L, yb + c), (L, yt - c * 1.5), (L - c * 1.5, yt), (.004, yt)]
    face = plate("face", outline, [(x, fy, fr + .0012) for x in fx], .009, shell, .0014)
    q.append(turn(face, T((0, 0, zb))))
    for i, x in enumerate(fx):
        ring = plate("bz", [(x + (fr + .0048) * math.cos(a), fy + (fr + .0048) * math.sin(a)) for a in [2 * math.pi * k / 72 for k in range(72)]], [(x, fy, fr + .0014)], .0020, trim, .0005, z=0, res=18)
        q.append(turn(ring, T((0, 0, zb - .0014))))
        if new: q.append(torus(fr + .0030, .0009, (x, fy, zb - .0017), glow if tess else acc, "Z", 72, 8))
        f = fan("fan", fr, .012, (0, 0, 0), m["blade"], shell, trim, 9 if n == 3 else 11); q.append(turn(f, T((x, fy, zb + .0062)) @ R(math.pi, 4, "X")))
        for k in range(3):
            a = 2 * math.pi * k / 3 + .5; q.append(B((fr, .0045, .002), (x + fr / 2 * math.cos(a), fy + fr / 2 * math.sin(a), zb + .015), m["shroud"], .0004, 1, R(a, 4, "Z")))
    for i in range(n - 1):
        x = (fx[i] + fx[i + 1]) / 2
        for sy in (-1, 1):
            for k, (w, mt) in enumerate(((.0040, trim), (.0018, glow if tess else acc))): q.append(B((w, .022, .002), (x + sy * .003 + (.0055 if k else 0), fy + sy * (Hh / 2 - .016), zb - .0008), mt, .0004, 1, R(-sy * (.55 if tess else .0), 4, "Z")))
    # Fin block, heat pipes, side walls.
    fin = B((.0004, Hh - .014, TH - .017), (0, 0, 0), m["alu"]); pitch = .0030; cnt = int((L - .034) / pitch)
    for i in range(cnt):
        o = link_copy(fin, "f", T((.020 + i * pitch, fy, zb + .009 + (TH - .017) / 2))); o.data = fin.data.copy(); q.append(o)
    bpy.data.objects.remove(fin)
    for y in (-.040, -.022, .0, .022, .040):
        if abs(y) < Hh / 2 - .010: q.append(C(.003, L - .030, (L / 2 + .002, fy + y, zt - .012), m["copper"], "X", 14, .0008))
    side = .012 if fat == 2 else .017
    q.append(B((L - .040, .003, side), (L / 2, yt - .0022, zb + .009 + side / 2), shell, .0008)); q.append(B((L * .42, .0034, side + .003), (L * .44, yt - .0008, zb + .009 + side / 2), trim, .001))
    q.append(mtext(("TESSELAX " if tess else "ORRIN ") + p["Model"].upper(), .0098, glow if tess else acc, T((L * .44, yt + .0010, zb + .009 + side / 2)) @ R(math.pi, 4, "Z") @ R(math.pi / 2, 4, "X")))
    q.append(B((L - .040, .003, .008), (L / 2, yb + .0022, zb + .013), shell, .0008)); q.append(B((.004, Hh - .045, TH - .016), (L - .0028, fy, zb + .009 + (TH - .016) / 2), shell, .001))
    # Backplate with its name, on the upper side.
    if fat == 3 or n == 3:
        bp = [(.004, yb + .008), (L - c, yb + .008), (L - .001, yb + .008 + c), (L - .001, yt - c), (L - c, yt - .001), (.004, yt - .001)]
        q.append(turn(plate("bp", bp, [(L - .030, yb + .026 + i * .012, .0035) for i in range(6)], .0016, trim, .0004), T((0, 0, .0036))))
        q.append(mtext(p["Model"].upper(), .018, m["white"], T((L * .45, fy + .006, .0053)) @ R(math.pi, 4, "Z"), .0001)); q.append(B((L * .5, .0014, .0004), (L * .45, fy - .012, .0053), acc))
    # Slot contacts, power sockets, bracket.
    ex = .052
    q.append(B((.0115, .0135, .0016), (ex + .0055, yb - .0045, 0), m["pcb"])); q.append(B((.0715, .0135, .0016), (ex + .0495, yb - .0045, 0), m["pcb"]))
    for i in range(82):
        if i not in (11, 12): q += [B((.0007, .0055, .00006), (ex + .0008 + i * .00102, yb - .0076, z), m["gold"]) for z in (.00085, -.00085)]
    for k in range(s["Plugs"]):
        x = L * .72 - k * .022
        q.append(B((.0195, .010, .0080), (x, yt - .006, -.0052), m["port"], .0006))
        for i in range(4): q += [B((.0022, .0004, .0022), (x - .0063 + i * .0042, yt - .0009, -.0071 + j * .0042), m["gold"]) for j in range(2)]
    bh = .0203 * fat - .002
    q.append(B((.0011, .118, bh), (-.0006, .060, .0055 - bh / 2 + .004), m["steel"], .0003)); q.append(B((.0115, .0011, bh), (.005, .1192, .0055 - bh / 2 + .004), m["steel"], .0003))
    for i in range(4): q.append(B((.0022, .0165, .0062), (-.0006, .026 + i * .022, -.0040), m["alu"], .0006)); q.append(B((.0026, .0141, .0040), (-.0007, .026 + i * .022, -.0040), m["port"], .0005))
    for i in range(13): q.append(B((.0016, .0040, .0115), (-.0006, .018 + i * .0072, -.0230), m["port"], .0008))
    o = join(p["Id"], q)
    return turn(o, mirror_y(o))


def mtext(body, size, m, M, depth=.0002):
    o = text("t", body, size, (0, 0, 0), m, extrude=depth); o.data.transform(M @ Matrix.Scale(-1, 4, (1, 0, 0))); o.data.flip_normals(); return o


def mirror_y(o):
    """The frame above measures y away from the board; the builder's side is -y. Mirror the shape, then fix the faces and lettering."""
    o.data.flip_normals()
    return Matrix.Scale(-1, 4, (0, 1, 0))


# ---- power supply, coolers, fans --------------------------------------------------------------------------------

def psu(p):
    """Origin: middle of the lower rear edge. Power cord at the rear, cables towards the front of the case."""
    o = build_psu(p["AccentHex"], p["Id"], p["Model"].upper()); m = PM(); q = [o]
    q += [text("w", "Gold" if p["Spec"]["Watts"] < 850 else "Platinum", .0085, (s * .0752, 0, .0275), m["white"], (math.pi / 2, 0, s * math.pi / 2), .0001, weight="Medium") for s in (-1, 1)]
    return turn(join(p["Id"], q), T((.070, 0, 0)) @ R(-math.pi / 2, 4, "Z"))


def frame_fan(rgb=None, r=.0575, blades=9, tint=None):
    """120 mm case fan, centred; blows along -x."""
    m = PM(); q = []
    hub = m["shroud2"]
    f = plate("fr", [(-.060, -.060), (.060, -.060), (.060, .060), (-.060, .060)], [(0, 0, r)], .0045, m["shroud"], .001, res=20)
    g = f.copy(); g.data = f.data.copy(); bpy.context.scene.collection.objects.link(g)
    q += [turn(f, T((0, 0, -.0125))), turn(g, T((0, 0, .0080)))]
    bm = bmesh.new(); n = 64
    a = [bm.verts.new((r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n), z)) for z in (-.0085, .0085) for k in range(n)]; b = [bm.verts.new(((r + .0018) * math.cos(2 * math.pi * k / n), (r + .0018) * math.sin(2 * math.pi * k / n), z)) for z in (-.0085, .0085) for k in range(n)]
    for k in range(n): j = (k + 1) % n; bm.faces.new((a[k], a[n + k], a[n + j], a[j])); bm.faces.new((b[k], b[j], b[n + j], b[n + k]))
    q.append(_object("tube", bm, m["shroud"], 40))
    for sx in (-1, 1):
        for sy in (-1, 1): q.append(C(.0052, .016, (sx * .0525, sy * .0525, 0), m["rubber"] if "rubber" in m else m["port"], segs=14)); q.append(C(.0022, .0252, (sx * .0525, sy * .0525, 0), m["steel"], segs=12))
    blade = rgb or tint or m["blade"]
    q.append(fan("f", r * .985, .019, (0, 0, .001), blade, hub, None, blades)); q.append(C(r * .30, .0008, (0, 0, .0104), m["shroud"], segs=40, bevel=.0003))
    for k in range(4): a_ = k * math.pi / 2 + .5; q.append(B((r, .004, .0025), (r / 2 * math.cos(a_), r / 2 * math.sin(a_), -.0110), m["shroud"], .0004, 1, R(a_, 4, "Z")))
    if rgb: q.append(torus(r + .0008, .0016, (0, 0, .0095), rgb, segs=64))
    return turn(join("fan", q), R(-math.pi / 2, 4, "Y"))


def fan120(p):
    o = frame_fan(accent(p, True) if p["Look"]["Rgb"] else None, blades=p["Look"].get("Blades", 9), tint=accent(p) if p["Look"].get("Tint") else None); o.name = o.data.name = p["Id"]; return o


def cooler(p):
    """Origin: middle of the processor socket on the board surface; the cooler grows towards the builder."""
    m = PM(); k = p["Look"]["Kind"]; base = -.0085; q = []; H = p["Spec"]["HeightMm"] / 1000; acc = accent(p)
    if k.startswith("aio"): return pump(p)
    q.append(B((.040, .010, .040), (0, base - .005, 0), m["copper"], .001)); q.append(B((.052, .006, .044), (0, base - .012, 0), m["silver"], .001))
    for s in (-1, 1):  # mounting bar and screws
        q.append(B((.012, .003, .092), (s * .030, base - .008, 0), m["steel"], .0008))
        for z in (-.039, .039): q.append(C(.0042, .012, (s * .039, base - .004, z), m["steel"], "Y", 18, .0008))
    if k == "low":
        top = -.0085 - H + .025
        for i in range(34): q.append(B((.0005, .024, .092), (-.046 + i * .0028, base - .028, 0), m["alu"]))
        for z in (-.028, -.010, .010, .028): q.append(tube("hp", [(-.020, base - .010, z), (.036, base - .011, z), (.052, base - .020, z), (.040, base - .033, z), (-.040, base - .034, z)], .003, m["copper"], 5))
        f = frame_fan(); f.data.transform(R(math.pi / 2, 4, "Z")); f.data.transform(Matrix.Diagonal((.80, .62, .80, 1))); q.append(turn(f, T((0, -H - .0005, 0)))); return join(p["Id"], q)
    towers = [(0.0, .052)] if k == "tower" else [(-.0385, .048), (.0385, .048)]
    y0, y1 = base - .034, -H
    for tx, w in towers:
        n = int((y0 - y1 - .008) / .0021)
        sh = B((w, .0005, .122), (0, 0, 0), m["alu"], 0)
        for i in range(n): o = link_copy(sh, "fin", T((tx, y0 - i * .0021, 0))); o.data = sh.data.copy(); q.append(o)
        bpy.data.objects.remove(sh)
        q.append(B((w + .002, .0045, .124), (tx, y1 + .003, 0), m["shroud"], .0015, 2))
        for z in (-.045, -.027, .027, .045):
            q.append(tube("hp", [(0, base - .008, z * .42), (tx * .6 + math.copysign(.006, tx or 1), base - .014, z * .7), (tx, y0 + .004, z), (tx, (y0 + y1) / 2, z), (tx, y1 + .004, z)], .003, m["copper"], 6))
            q.append(C(.0034, .003, (tx, y1 - .0002, z), m["copper"], "Y", 16, .001))
        q.append(label("FROSTHOLM", .0085, tx, y1 + .0006, .0, m["white"], rot=-math.pi / 2, depth=.0002)); q.append(B((.003, .0006, .070), (tx + w * .30, y1 + .0006, 0), acc))
    yc = (y0 + y1) / 2 - .001
    fx = [.0392] if k == "tower" else [0, .0755]
    for x in fx: q.append(turn(frame_fan(), T((x, yc, 0))))
    return join(p["Id"], q)


def pump(p):
    """Liquid cooler, part on the processor. The hoses are drawn by the game."""
    m = PM(); g = accent(p, True); q = [B((.052, .003, .052), (0, -.0100, 0), m["copper"], .001)]
    for s in (-1, 1):
        q.append(B((.010, .003, .092), (s * .030, -.0130, 0), m["steel"], .0008))
        for z in (-.039, .039): q.append(C(.0042, .014, (s * .039, -.0125, z), m["steel"], "Y", 18, .0008))
    q.append(C(.033, .030, (0, -.0290, 0), m["shroud"], "Y", 64, .002)); q.append(C(.0335, .006, (0, -.0470, 0), m["shroud2"], "Y", 64, .0015)); q.append(torus(.0305, .0012, (0, -.0502, 0), g, "Y", 64, 8)); q.append(C(.0295, .0010, (0, -.0504, 0), m["slot"], "Y", 64, .0003))
    q += [label("FROSTHOLM", .0066, 0, -.0510, .004, m["white"], depth=.0001), label(p["Model"].upper(), .0048, 0, -.0510, -.006, g, depth=.0001)]
    for z in (-.011, .011): q.append(C(.0065, .012, (.034, -.028, z), m["shroud2"], "X", 20, .001))
    return join(p["Id"], q)


def radiator(p):
    """Origin: middle of its upper face. Hangs under the top of the case with its fans below."""
    m = PM(); n = p["Spec"]["RadMm"] // 120; L = n * .120 + .034; q = []
    q.append(B((L, .120, .004), (0, 0, -.002), m["shroud"], .001)); q.append(B((L, .120, .004), (0, 0, -.025), m["shroud"], .001))
    for s in (-1, 1): q.append(B((L, .004, .027), (0, s * .058, -.0135), m["shroud"], .001)); q.append(B((.015, .120, .027), (s * (L / 2 - .0075), 0, -.0135), m["shroud"], .003, 2))
    for i in range(14): q.append(B((L - .03, .0020, .020), (0, -.052 + i * .008, -.0135), m["shroud2"]))
    for i in range(int((L - .03) / .004)): q.append(B((.0008, .112, .018), (-L / 2 + .017 + i * .004, 0, -.0135), m["sink"]))
    for i in range(n): q.append(turn(frame_fan(accent(p, True)), T((-(n - 1) * .060 + i * .120, 0, -.0400)) @ R(math.pi / 2, 4, "Y")))
    for s in (-1, 1): q.append(C(.0065, .014, (L / 2 + .004, s * .022, -.0135), m["shroud2"], "X", 20, .001))
    return join(p["Id"] + "_rad", q)


# ---- cases -------------------------------------------------------------------------------------------------------

def dims(p):
    W, H, D = [v / 1000 for v in p["Look"]["Size"]]
    return dict(W=W, H=H, D=D, bx=-D / 2 + .012, by=W / 2 - .032, top=H - .045, shroud=.0985)


def case(p):
    """Origin: middle of the footprint. Open on the builder's side; the side panel is a separate model."""
    m = PM(); st = p["Look"]["Style"]; d = dims(p); W, H, D = d["W"], d["H"], d["D"]; white = p["Look"]["Color"] == "white"; q = []
    out = material("CaseWhite" if white else "CaseBlack", (.72, .73, .73) if white else (.022, .023, .025), .45, .2)
    inn = material("CaseWhiteInner", (.60, .61, .61), .5, .1) if white else m["steelcase"]
    net = pbr_alpha("MeshWhite" if white else "MeshBlack", (.70, .71, .71) if white else (.03, .031, .033))
    acc = accent(p); f0 = .016; t = .0014
    form = "ATX" if "ATX" in p["Spec"]["Forms"] else "mATX"; slots = 7 if form == "ATX" else 4
    yb, zt = d["by"], d["top"]; yc = (-W / 2 + yb - .045) / 2
    q.append(sheet((-D / 2, D / 2), (-W / 2, W / 2), [(-D / 2 + .02 + i * .03, -D / 2 + .038 + i * .03, -.05, .05) for i in range(4)], t, inn, "z", f0))
    io = (yb - .045, yb - .0005, zt - .160, zt - .002); pw = (-.0755, .0755, f0 + .002, f0 + .0885)
    pci = [(yb - .112, yb - .008, zt - .1905 - i * .0203, zt - .1735 - i * .0203) for i in range(slots) if zt - .1905 - i * .0203 > d["shroud"] + .006]
    q.append(sheet((-W / 2, W / 2), (f0, H), [io, pw, (yc, zt - .075, .0585)] + pci, t, out, "x", -D / 2))
    for r in (.014, .026, .038, .050): q.append(torus(r, .0008, (-D / 2 - .001, yc, zt - .075), inn, "X", 40, 6))
    for a in range(4): q.append(B((.0012, .115, .0018), (-D / 2 - .001, yc, zt - .075), inn, 0, 1, None) if a == 0 else turn(B((.0012, .115, .0018), (0, 0, 0), inn), T((-D / 2 - .001, yc, zt - .075)) @ R(a * math.pi / 4, 4, "X")))
    for i, s in enumerate(pci):  # slot covers with vents
        q.append(sheet((s[0], s[1]), (s[2], s[3]), [(s[0] + .010 + k * .012, s[0] + .017 + k * .012, s[2] + .005, s[3] - .005) for k in range(8)], .0008, m["steel"] if not white else inn, "x", -D / 2 + .0002))
    # Board tray, standoffs, back panel, shroud.
    bw, bh = BOARD[form]; tray = W / 2 - .025; right = -D / 2 + .012 + bw; front = D / 2 - .030
    cut = [(right + .006, right + .022, zt - .090, zt - .030), (right + .006, right + .022, zt - .180, zt - .115), (d["bx"] + .080, d["bx"] + .160, zt - .125, zt - .040), (d["bx"] + .010, d["bx"] + .060, zt + .006, zt + .022)]
    if form == "ATX": cut.append((right + .006, right + .022, zt - .270, zt - .205))
    q.append(sheet((-D / 2, front), (f0, H - .002), cut, t, inn, "y", tray)); q.append(sheet((-D / 2, D / 2 - .012), (f0, H), [], t, out, "y", W / 2 - t))
    for c in cut[:2] + cut[4:]: q += [B((.0012, .001, c[3] - c[2]), ((c[0] + c[1]) / 2 + (k - 3) * .0024, tray - .0004, (c[2] + c[3]) / 2), m["port"]) for k in range(7)]
    for u in (.0065, .2360 if bw > .2 else .1635, .1575):
        for v in (.0065, .1635, bh - .0065): q.append(C(.0030, .0066, (d["bx"] + u, tray - .0033, zt - v), m["brass"], "Y", 6))
    q.append(sheet((-D / 2 + .002, front - .003), (-W / 2 + .004, tray), [(-D / 2 + .16 + i * .013, -D / 2 + .164 + i * .013, -.04, .04) for i in range(7)] + [(right - .02, right + .018, tray - .03, tray - .008)], t, inn, "z", d["shroud"]))
    # Drive bay at the bottom front, and two mounts for flat drives beside the board.
    cx = D / 2 - .100
    for z in (.0190, .0560): q.append(B((.108, W - .050, .0012), (cx, -.004, z), inn)); q += [B((.0014, W - .050, .012), (cx + s * .054, -.004, z + .006), inn) for s in (-1, 1)]
    q += [B((.0016, W - .052, .080), (cx + s * .0560, -.004, .0565), inn) for s in (-1, 1)]
    sx = (right + front) / 2 + .004
    for z in (zt - .075, zt - .190): q += [B((.0040, .0030, .030), (sx + e * .037, tray - .0015, z), m["steel"], .0006) for e in (-1, 1)]
    # Top, front and feet.
    if st in (1, 2, 3): q.append(sheet((-D / 2, D / 2), (-W / 2, W / 2), [(-D / 2 + .030, D / 2 - .045, -W / 2 + .014, W / 2 - .040)], .0022, out, "z", H - .0022)); q.append(flat_uv((-D / 2 + .028, D / 2 - .043), (-W / 2 + .012, W / 2 - .038), net, "z", H - .0008))
    else: q.append(B((D, W, .0022), (0, 0, H - .0011), out, .0006))
    zc, fh = (f0 + H) / 2 + .004, H - f0 - .012
    if st == 0:
        q.append(B((.022, W - .002, H - f0), (D / 2 - .011, 0, (H + f0) / 2), out, .004, 3)); q.append(B((.0012, .0022, H - .10), (D / 2 + .0002, W * .26, H / 2 + .02), acc))
        q += [B((.0016, W * .40, .0016), (D / 2 + .0001, -W * .12, .060 + i * .007), m["port"]) for i in range(9)]
    elif st == 1:
        q.append(sheet((-W / 2, W / 2), (f0, H), [(-W / 2 + .012, W / 2 - .012, f0 + .014, H - .014)], .010, out, "x", D / 2 - .010)); q.append(flat_uv((-W / 2 + .010, W / 2 - .010), (f0 + .012, H - .012), net, "x", D / 2 - .003))
        q.append(B((.0012, .050, .0030), (D / 2 + .0002, 0, f0 + .007), acc))
    elif st == 2:
        q.append(sheet((-W / 2, W / 2), (f0, H), [(-W / 2 + .003, W / 2 - .020, f0 + .010, H - .004)], .004, out, "x", D / 2 - .004)); q.append(B((.004, W - .026, H - f0 - .016), (D / 2 - .002, -.0085, (H + f0) / 2 + .003), glass(), .0008))
    else:
        q.append(B((.028, W - .002, H - f0), (D / 2 - .014, 0, (H + f0) / 2), out, .006, 4)); q.append(B((.0020, .006, H - .09), (D / 2 + .0006, W * .36, H / 2), m["silver"], .0006)); q.append(turn(label("PELLORY", .012, 0, 0, 0, m["silver"], depth=.0003), T((D / 2 + .0001, -W * .18, f0 + .035)) @ R(math.pi / 2, 4, "Z")))
    q += [B((.004, W - .002, .0030), (D / 2 - .034, 0, z), inn) for z in (f0 + .004, H - .006)] + [B((.004, .012, H - f0 - .01), (D / 2 - .034, s * (W / 2 - .007), (H + f0) / 2), inn) for s in (-1, 1)]
    q.append(C(.0062, .0030, (D / 2 - .030, -W / 2 + .030, H + .0008), out if st else m["shroud2"], segs=28, bevel=.0008)); q.append(torus(.0066, .0007, (D / 2 - .030, -W / 2 + .030, H + .0004), accent(p, True), segs=28, sides=6))
    for i in range(2): q.append(B((.0065, .0145, .0012), (D / 2 - .030, -W / 2 + .054 + i * .022, H + .0002), m["port"], .0004)); q.append(B((.0020, .0115, .0014), (D / 2 - .029, -W / 2 + .054 + i * .022, H + .0003), material("PortBlue", (.02, .10, .35), .4)))
    q.append(C(.0024, .0014, (D / 2 - .030, -W / 2 + .094, H + .0002), m["port"], segs=16))
    for x in (-D / 2 + .045, D / 2 - .045):
        for y in (-W / 2 + .030, W / 2 - .030): q.append(C(.014, .012, (x, y, .006), m["port"], segs=24, bevel=.001)); q.append(C(.016, .006, (x, y, .0135), m["silver"] if st == 3 else inn, segs=24, bevel=.001))
    q.append(B((D - .02, .004, .010), (0, -W / 2 + .003, H - .006), inn)); q.append(B((D - .02, .004, .008), (0, -W / 2 + .003, f0 + .005), inn))
    return join(p["Id"], q)


def flat_uv(u, v, m, axis, at):
    return world_uv(sheet(u, v, [], .0004, m, axis, at))


def glass():
    m = bpy.data.materials.get("CaseGlass")
    if m: return m
    m = material("CaseGlass", (.10, .11, .12), .04)
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"); b.inputs["Alpha"].default_value = .28
    return m


def pbr_alpha(name, color):
    m = bpy.data.materials.get(name)
    if m: return m
    m = material(name, color, .42, .4); nt = m.node_tree; b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    co, mp, im = nt.nodes.new("ShaderNodeTexCoord"), nt.nodes.new("ShaderNodeMapping"), nt.nodes.new("ShaderNodeTexImage")
    mp.inputs["Scale"].default_value = (1 / .032,) * 3; im.image = bpy.data.images.load(os.path.join(PCB_TEX, "mesh_panel_diff.png"), check_existing=True)
    nt.links.new(co.outputs["UV"], mp.inputs[0]); nt.links.new(mp.outputs[0], im.inputs[0]); nt.links.new(im.outputs[1], b.inputs["Alpha"])
    return m


def case_panel(p):
    """The removable side. Same origin as the case."""
    m = PM(); st = p["Look"]["Style"]; d = dims(p); W, H, D = d["W"], d["H"], d["D"]; f0 = .016; white = p["Look"]["Color"] == "white"
    out = material("CaseWhite" if white else "CaseBlack", (.72, .73, .73) if white else (.022, .023, .025), .45, .2); y = -W / 2 - .0005
    if st == 0: q = [sheet((-D / 2, D / 2 - .022), (f0, H - .002), [(-D / 2 + .05, D / 2 - .085, .125, H - .045)], .0014, out, "y", y), B((D - .125, .003, H - .165), (-.0175, y + .002, (.125 + H - .045) / 2), glass())]
    elif st == 3: q = [B((D - .030, .0030, H - f0 - .002), (-.014, y + .0010, (H + f0) / 2), out, .0008)]
    else: q = [B((D - (.012 if st == 1 else .005), .0038, H - f0 - .004), (-.004, y, (H + f0) / 2), glass(), .0008)] + [B((D - .014, .0008, .012), (-.004, y + .0024, z), m["slot"]) for z in (f0 + .010, H - .012)]
    for x in (-D / 2 + .012, D / 2 - .040):
        for z in (f0 + .012, H - .014): q.append(C(.0045, .004, (x, y - .0022, z), m["steel"], "Y", 20, .0008))
    return join(p["Id"] + "_panel", q)


def syringe(p):
    """Thermal paste, lying on the table."""
    m = PM(); acc = accent(p); clear = material("SyringeClear", (.70, .74, .76), .15); q = []
    q.append(C(.0085, .070, (0, 0, .0095), clear, "X", 28, .001)); q.append(C(.0080, .040, (.012, 0, .0095), material("PasteGrey", (.30, .31, .32), .6), "X", 24)); q.append(C(.0030, .016, (.043, 0, .0095), acc, "X", 18, .0005, .0015))
    q.append(C(.0050, .045, (-.050, 0, .0095), m["shroud2"], "X", 18, .0008)); q.append(B((.003, .026, .010), (-.034, 0, .0095), clear, .0012)); q.append(C(.0085, .003, (-.073, 0, .0095), m["shroud2"], "X", 24, .0008))
    q.append(text("t", "CONTACT", .0065, (.002, 0, .0182), m["chip"], extrude=.0001))
    return join(p["Id"], q)


KINDS = {"cpu": cpu, "motherboard": board, "ram": ram, "ssd": ssd, "hdd": hdd, "gpu": gpu, "psu": psu, "cooler": cooler, "fan": fan120, "case": case, "paste": syringe}


def make(p): return KINDS[p["Category"]](p)


JOBS = []
for _p in PRODUCTS.values():
    if _p["Category"] in KINDS:
        JOBS.append(("Products", named(_p["Id"], lambda p=_p: make(p))))
        if _p["Category"] == "case": JOBS.append(("Products", lambda p=_p: case_panel(p)))
        if _p["Category"] == "cooler" and _p["Look"]["Kind"].startswith("aio"): JOBS.append(("Products", lambda p=_p: radiator(p)))
