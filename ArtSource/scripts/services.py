"""Fittings of the building: signs, switches, sockets, detectors, vents, boxes. Wall things have their back at y = 0 and face -Y;
ceiling things hang down from z = 0. The signs share one sheet (service_signs.py)."""
from furniture import *

ART = 2048  # the second sheet, service_art.jpg: left, top, right, bottom in pixels
PAGES = dict(chart=(0, 0, 1024, 1434), powder=(1024, 0, 1536, 768), static=(1536, 0, 2048, 768), notice=(1024, 768, 2048, 1408), packing=(1024, 1420, 2048, 2034))
CELLS = dict(exit=(0, 0, 2, 1), extinguisher=(2, 0, 3, 1), aid=(3, 0, 4, 1), mains=(0, 1, 1, 2), call=(1, 1, 2, 2), keypad=(2, 1, 3, 2), socket=(3, 1, 4, 2), staff=(0, 2, 4, 3), camera=(0, 3, 2, 4), label=(2, 3, 4, 4))


def W(): return dict(white=material("FittingWhite", (.80, .80, .79), .38), dark=material("BlackPlastic", (.02, .02, .022), .45), grey=material("FittingGrey", (.52, .54, .55), .5), red=material("ToolRed", (.48, .025, .02), .32),
                     steel=material("SteelBrushed", (.6, .6, .6), .35, 1.0), gap=material("FittingGrey", (.52, .54, .55), .5), roof=material("CeilingWhite", (.80, .80, .79), .5), art=material("ServiceArt", (.8, .8, .8), .5), extred=material("ExtinguisherRed", (.55, .02, .015), .22, coat=.6), sign=material("ServiceSigns", (.8, .8, .8), .4), lit=material("ServiceSignsLit", (.8, .8, .8), .4, emit=1), chrome=material("Chrome", (.62, .62, .63), .12, 1.0))


def face(cell, w, h, y, z=0, x=0, mat=None, trim=.006):
    """A flat picture facing -Y, taken from the sheet."""
    a, b, c, d = CELLS[cell]; u0, u1, v0, v1 = a / 4 + trim / 4, c / 4 - trim / 4, 1 - d / 4 + trim / 4, 1 - b / 4 - trim / 4
    me = bpy.data.meshes.new("face"); me.from_pydata([(x - w / 2, y, z - h / 2), (x + w / 2, y, z - h / 2), (x + w / 2, y, z + h / 2), (x - w / 2, y, z + h / 2)], [], [(0, 1, 2, 3)])
    uv = me.uv_layers.new(name="UVMap")
    for i, p in enumerate(((u0, v0), (u1, v0), (u1, v1), (u0, v1))): uv.data[i].uv = p
    me.materials.append(mat); o = bpy.data.objects.new("face", me); bpy.context.scene.collection.objects.link(o); return o


def page(cell, w, h, y, z=0, x=0, mat=None, back=False):
    """A flat print facing -Y from the second sheet."""
    a, b, c, d = PAGES[cell]; u0, u1, v0, v1 = (a + 2) / ART, (c - 2) / ART, 1 - (d - 2) / ART, 1 - (b + 2) / ART
    me = bpy.data.meshes.new("page"); me.from_pydata([(x - w / 2, y, z - h / 2), (x + w / 2, y, z - h / 2), (x + w / 2, y, z + h / 2), (x - w / 2, y, z + h / 2)], [], [(0, 1, 2, 3)])
    uv = me.uv_layers.new(name="UVMap")
    for i, p in enumerate(((u0, v0), (u1, v0), (u1, v1), (u0, v1))): uv.data[i].uv = p
    me.materials.append(mat); o = bpy.data.objects.new("page", me); bpy.context.scene.collection.objects.link(o); return o


def poster(name, cell, w, h, frame=None):
    """A print on the wall; with a frame it is a board."""
    m = W(); y = -.0025 if not frame else -.012; p = [box("b", (w, -y, h), (0, y / 2, 0), m["white"] if not frame else m["dark"], .0008, 1), page(cell, w, h, y - .0004, mat=m["art"])]
    if frame:
        oak = material("Oak", (.55, .36, .20), .5); t = .026
        for s in (-1, 1): p += [ubox("fr", (w + 2 * t, .022, t), (0, -.011, s * (h / 2 + t / 2)), oak, .003), ubox("fr", (t, .022, h), (s * (w / 2 + t / 2), -.011, 0), oak, .003)]
    return join(name, p)


def lathe(name, profile, mat, n=44, smooth=40):
    """A round body from (radius, height) pairs."""
    v, f = [], []
    for r, z in profile: v += [(r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n), z) for i in range(n)]
    for k in range(len(profile) - 1):
        for i in range(n): j = (i + 1) % n; f.append((k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i))
    me = bpy.data.meshes.new(name); me.from_pydata(v, [], f); me.uv_layers.new(name="UVMap"); me.materials.append(mat); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); shade(o, smooth); return o


def extinguisher(name="Extinguisher"):
    """Six kilograms of powder. The origin is the middle of its foot."""
    m = W(); R = .0775; p = [lathe("body", [(.001, .002), (.066, .002), (.073, .006), (.0768, .014), (R, .03), (R, .385), (.0745, .412), (.066, .434), (.050, .452), (.030, .463), (.021, .466), (.021, .474)], m["extred"]), lathe("foot", [(.060, 0), (.0785, 0), (.0795, .004), (.0795, .036), (.0785, .038)], m["dark"])]
    a0, n, z0, z1 = math.radians(62), 20, .112, .362; a, b, c, d = PAGES["powder"]; v, f, uv = [], [], []
    for i in range(n + 1): t = i / n; g = -math.pi / 2 - a0 + 2 * a0 * t; v += [((R + .0006) * math.cos(g), (R + .0006) * math.sin(g), z0), ((R + .0006) * math.cos(g), (R + .0006) * math.sin(g), z1)]
    for i in range(n): f.append((2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1)); uv += [((a + (c - a) * q) / ART, 1 - e / ART) for q, e in ((i / n, d), ((i + 1) / n, d), ((i + 1) / n, b), (i / n, b))]
    me = bpy.data.meshes.new("label"); me.from_pydata(v, [], f); lay = me.uv_layers.new(name="UVMap")
    for i, q in enumerate(uv): lay.data[i].uv = q
    me.materials.append(m["art"]); o = bpy.data.objects.new("label", me); bpy.context.scene.collection.objects.link(o); shade(o, 60); p.append(o)
    p += [cylinder("neck", .0155, .026, (0, 0, .484), m["chrome"], segs=24, bevel=.002), box("head", (.030, .052, .030), (0, 0, .510), m["dark"], .005, 3), cylinder("gauge", .0145, .012, (0, -.031, .507), m["chrome"], "Y", 28, .001), cylinder("dial", .0125, .001, (0, -.0375, .507), m["white"], "Y", 28), box("green", (.012, .0006, .004), (0, -.0383, .511), material("ToolGreen", (.05, .4, .1), .5))]
    p += [box("carry", (.024, .128, .007), (0, -.050, 0), m["dark"], .003, 2, Matrix.Rotation(math.radians(-6), 4, "X")), box("lever", (.022, .134, .007), (0, -.056, 0), m["dark"], .003, 2, Matrix.Rotation(math.radians(-17), 4, "X"))]
    p[-2].data.transform(Matrix.Translation((0, 0, .528))); p[-1].data.transform(Matrix.Translation((0, 0, .556)))
    p += [tube("ring", [(.017, -.004, .531), (.036, -.004, .543), (.044, -.004, .524), (.030, -.004, .512), (.017, -.004, .526)], .0014, m["chrome"], 5), cylinder("pin", .0018, .044, (0, -.004, .531), m["chrome"], "X", 10)]
    p += [tube("hose", [(.012, .004, .508), (.052, .006, .500), (.088, .006, .440), (.0935, .004, .330), (.0915, .002, .205)], .0078, m["dark"], 10), cylinder("cuff", .0110, .026, (.0915, .002, .200), m["dark"], segs=20, bevel=.002), cylinder("horn", .0205, .075, (.0915, .002, .152), m["dark"], segs=24, bevel=.001, r2=.0105), box("clip", (.034, .020, .014), (.082, .002, .245), m["dark"], .002)]
    return join(name, p)


def exit_sign():
    m = W(); return join("ExitSign", [box("b", (.34, .030, .180), (0, -.015, 0), m["white"], .004), face("exit", .316, .158, -.0312, mat=m["lit"])])


def exit_hung(name="ExitSignHung"):
    """The sign over the entrance hangs from the ceiling and can be read from both sides."""
    m = W(); p = [box("b", (.40, .030, .205), (0, 0, -.225), m["white"], .004), face("exit", .376, .188, -.0162, -.225, mat=m["lit"])]
    q = face("exit", .376, .188, -.0162, -.225, mat=m["lit"]); q.data.transform(Matrix.Rotation(math.pi, 4, "Z")); p.append(q)
    for s in (-1, 1): p += [cylinder("rod", .0035, .125, (s * .15, 0, -.0625), m["steel"], segs=12), cylinder("rose", .017, .008, (s * .15, 0, -.004), m["roof"], segs=24, bevel=.002)]
    return join(name, p)


def sign(name, cell, w, h): m = W(); return join(name, [box("b", (w, .003, h), (0, -.0015, 0), m["white"], .001, 1), face(cell, w - .004, h - .004, -.0034, mat=m["sign"])])


def switch(name="LightSwitch", pipe=False):
    m = W(); p = [box("plate", (.084, .009, .084), (0, -.0045, 0), m["white"], .003, 3)]
    for s in (-1, 1): p.append(box("rocker", (.0265, .007, .054), (s * .0145, -.0105, 0), m["white"], .0015, 2, Matrix.Rotation(math.radians(5 * s), 4, "X"))); p.append(box("gap", (.0285, .0008, .056), (s * .0145, -.0090, 0), m["gap"]))
    if pipe: p += [box("trunk", (.024, .014, 1.84), (0, -.007, .962), m["white"], .002, 1)]
    return join(name, p)


def socket(name="Socket"):
    m = W(); p = [box("plate", (.152, .0085, .082), (0, -.00425, 0), m["white"], .003, 3)]
    for s in (-1, 1): p += [face("socket", .060, .060, -.0088, 0, s * .036, m["sign"]), box("rim", (.062, .0014, .003), (s * .036, -.0092, .0305), m["white"], .0005, 1), box("rim", (.062, .0014, .003), (s * .036, -.0092, -.0305), m["white"], .0005, 1)]
    return join(name, p)


def smoke(name="SmokeDetector"):
    m = W(); m["white"] = m["roof"]; return join(name, [cylinder("base", .056, .012, (0, 0, -.006), m["white"], segs=40, bevel=.002), cylinder("slot", .046, .012, (0, 0, -.016), m["dark"], segs=40), cylinder("cap", .050, .016, (0, 0, -.029), m["white"], segs=40, bevel=.005),
                               cylinder("dome", .022, .008, (0, 0, -.040), m["white"], segs=28, bevel=.003), cylinder("led", .0028, .003, (.034, 0, -.038), material("Glow_E03A2A", hex_rgb("E03A2A"), .4, emit=2.5), segs=10)])


def vent(name="Vent", w=.594):
    """Air outlet the size of one ceiling tile."""
    m = W(); m["white"] = m["roof"]; p = [box("back", (w - .06, w - .06, .003), (0, 0, -.0015), m["dark"])]
    for s in (-1, 1): p += [box("rim", (w, .030, .010), (0, s * (w / 2 - .015), -.005), m["white"], .002, 1), box("rim", (.030, w - .06, .010), (s * (w / 2 - .015), 0, -.005), m["white"], .002, 1)]
    for k in range(4):
        r = w / 2 - .055 - k * .058
        for a in range(4):
            t = box("slat", (2 * r, .046, .0022), (0, 0, 0), m["white"], .0005, 1); t.data.transform(Matrix.Rotation(a * math.pi / 2, 4, "Z") @ Matrix.Translation((0, -r, -.012)) @ Matrix.Rotation(math.radians(33), 4, "X")); p.append(t)
    p.append(box("mid", (.10, .10, .003), (0, 0, -.018), m["white"], .001, 1)); return join(name, p)


def speaker(name="CeilingSpeaker"):
    m = W(); m["white"] = m["roof"]; p = [cylinder("rim", .108, .010, (0, 0, -.005), m["white"], segs=56, bevel=.003), cylinder("grille", .092, .003, (0, 0, -.0108), material("CeilingGrey", (.45, .45, .45), .6), segs=48)]
    for k in range(6): p.append(ring(.016 + k * .0145, .0042, -.0128, m["white"]))
    for a in range(4): t = box("rib", (.184, .0026, .0016), (0, 0, -.0130), m["white"]); t.data.transform(Matrix.Rotation(a * math.pi / 4, 4, "Z")); p.append(t)
    return join(name, p)


def ring(r, w, z, mat, n=48):
    v, f = [], []
    for i in range(n):
        c, s = math.cos(2 * math.pi * i / n), math.sin(2 * math.pi * i / n); v += [((r - w / 2) * c, (r - w / 2) * s, z), ((r + w / 2) * c, (r + w / 2) * s, z)]
    for i in range(n): j = (i + 1) % n; f.append((2 * i, 2 * j, 2 * j + 1, 2 * i + 1))
    me = bpy.data.meshes.new("ring"); me.from_pydata(v, [], f); me.uv_layers.new(name="UVMap"); me.materials.append(mat); o = bpy.data.objects.new("ring", me); bpy.context.scene.collection.objects.link(o); return o


def keypad(name="Keypad"): m = W(); return join(name, [box("b", (.112, .022, .122), (0, -.011, 0), m["white"], .005, 3), face("keypad", .102, .102, -.0224, .002, 0, m["sign"])])


def call_point(name="CallPoint"): m = W(); return join(name, [box("b", (.092, .040, .092), (0, -.020, 0), m["red"], .006, 3), face("call", .080, .080, -.0404, 0, 0, m["sign"])])


def bell(name="AlarmBell"):
    m = W(); p = [cylinder("base", .055, .040, (0, -.020, 0), m["red"], "Y", 40, .004), cylinder("dome", .076, .030, (0, -.058, 0), m["red"], "Y", 56, .013), cylinder("nut", .010, .010, (0, -.076, 0), m["chrome"], "Y", 6, .001)]
    return join(name, p)


def aid_box(name="FirstAid"):
    m = W(); w, d, h = .30, .115, .36
    return join(name, [box("b", (w, d - .012, h), (0, -(d - .012) / 2, 0), m["white"], .008, 3), box("door", (w - .004, .014, h - .004), (0, -d + .007, 0), m["white"], .005, 3), box("gap", (w - .008, .003, h - .008), (0, -d + .0145, 0), m["dark"]), face("aid", .19, .19, -d - .0004, .02, 0, m["sign"]),
                       box("latch", (.034, .008, .018), (w / 2 - .035, -d - .003, -.135), m["chrome"], .002)])


def fuse_box(name="FuseBox"):
    """Distribution board with its cable pipes up to the ceiling. The origin is 1.5 m above the floor."""
    m = W(); w, d, h = .44, .125, .62; p = [box("b", (w, d - .014, h), (0, -(d - .014) / 2, 0), m["grey"], .004, 2), box("door", (w - .030, .016, h - .030), (0, -d + .008, 0), m["grey"], .004, 2), box("gap", (w - .022, .002, h - .022), (0, -d + .0165, 0), m["dark"])]
    p += [face("mains", .11, .11, -d - .0004, .17, -.09, m["sign"]), face("label", .15, .075, -d - .0004, .17, .075, m["sign"]), cylinder("lock", .012, .010, (w / 2 - .045, -d - .003, 0), m["chrome"], "Y", 24, .002), box("key", (.004, .003, .012), (w / 2 - .045, -d - .0085, 0), m["dark"])]
    for s in (-1, 1): p.append(cylinder("hinge", .006, .05, (-w / 2 + .012, -d + .002, s * .20), m["steel"], segs=16, bevel=.001))
    for i in range(5):
        x = -.14 + i * .07; p += [cylinder("pipe", .0105, 1.5 - h / 2, (x, -.030, h / 2 + (1.5 - h / 2) / 2), m["white"], segs=14), cylinder("nut", .0155, .016, (x, -.030, h / 2 + .008), m["grey"], segs=6, bevel=.001)]
        for z in (.62, 1.05): p.append(box("clip", (.028, .046, .012), (x, -.021, z), m["white"], .002, 1))
    return join(name, p)


def bracket(name="Hook"):
    """What an extinguisher hangs on."""
    m = W(); return join(name, [box("b", (.05, .012, .22), (0, -.006, 0), m["steel"], .002), box("strap", (.13, .003, .022), (0, -.012, -.05), m["dark"], .001)])


JOBS = [("Building", f) for f in (exit_sign, exit_hung, extinguisher, switch, socket, smoke, vent, speaker, keypad, call_point, bell, aid_box, fuse_box, bracket)]
JOBS += [("Building", lambda: poster("BenchChart", "chart", .62, .868)), ("Building", lambda: poster("StaticPoster", "static", .34, .51)), ("Building", lambda: poster("PackingGuide", "packing", .86, .516)), ("Building", lambda: poster("NoticeBoard", "notice", .96, .60, True))]
JOBS += [("Building", lambda: switch("LightSwitchBack", True)), ("Building", lambda: sign("SignExtinguisher", "extinguisher", .20, .20)), ("Building", lambda: sign("SignStaff", "staff", .60, .15)), ("Building", lambda: sign("SignCamera", "camera", .28, .14))]
