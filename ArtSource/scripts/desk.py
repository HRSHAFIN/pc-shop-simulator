"""More things for the desk: loudspeakers, microphones, webcams, racing and flight controls, power and stands.
Frame as in gear.py: stands on z = 0, front faces -y, origin in the middle. Parts with a front of their own are built looking along +z and then turned with FRONT."""
from gear import *

FRONT = R(math.pi / 2, 4, "X")  # +z becomes -y (to the front), +y becomes up
rad = math.radians


def rounded(w, d, r, n=8):
    """Outline of a rectangle with round corners."""
    return [(cx + r * math.cos(a), cy + r * math.sin(a)) for cx, cy, a0 in ((w / 2 - r, d / 2 - r, 0), (-w / 2 + r, d / 2 - r, 90), (-w / 2 + r, -d / 2 + r, 180), (w / 2 - r, -d / 2 + r, 270)) for a in (rad(a0 + 90 * i / n) for i in range(n + 1))]


def slab(name, w, d, r, holes, h, m, bevel, z=0.0, res=16):
    """A plate with round corners that is exactly w by d; a bevelled plate would grow by its bevel."""
    return plate(name, rounded(w - 2 * bevel, d - 2 * bevel, max(.0005, r - bevel)), holes, h, m, bevel, z=z, res=res)


def lathe(prof, m, n=64, smooth=45, cap=False):
    """A turned body around z. prof: (radius, height) in order."""
    return loft([[(r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n), z) for k in range(n)] for r, z in prof], m, smooth, cap)


def driver(r, m, ring=None, cap=None):
    """A loudspeaker looking along +z: ring, rubber edge, cone, dust cap. Its rim lies at z = 0, the cone behind it."""
    return [torus(r, r * .070, (0, 0, 0), ring or m["satin"], segs=72, sides=12), torus(r * .84, r * .115, (0, 0, -r * .02), m["rubber"], segs=72, sides=12),
            lathe([(r * .79, -r * .03), (r * .60, -r * .16), (r * .42, -r * .26), (r * .30, -r * .31)], m["chip"], 64, 40), lathe([(r * .315, -r * .312), (r * .27, -r * .235), (r * .17, -r * .185), (r * .06, -r * .168), (r * .004, -r * .166)], cap or m["alum"], 48, 60)]


def cabinet(w, h, d, m, shell, holes, front, depth):
    """A loudspeaker cabinet looking along +z with a baffle that has round holes; the baffle's face is at z = 0, the floor at y = 0."""
    q = [B((w, h, d - depth), (0, h / 2, -depth - (d - depth) / 2), shell, .004, 2), turn(plate("baffle", rounded(w - .001, h - .001, .006), [(x, y - h / 2, r) for x, y, r in holes], depth, front, .0012, z=-depth, res=20), T((0, h / 2, 0)))]
    return q + [C(r * 1.02, .001, (x, y, -depth + .0006), m["port"], segs=48) for x, y, r in holes]


def lead(pts, m, r=.0019): return rtube(pts, r, m["pvc"])
def usb(at, turned, m):
    """A USB plug lying on the table, its tip pointing along +x before the turn."""
    return [turn(o, T(at) @ R(rad(turned), 4, "Z")) for o in (B((.030, .0145, .0075), (0, 0, .0045), m["soft"], .0016, 2), B((.014, .0120, .0045), (.021, 0, .0045), m["steel"], .0004), B((.0135, .0098, .0014), (.0216, 0, .0054), m["port"]), C(.0032, .012, (-.018, 0, .0045), m["rubber"], "X", 16, .0008))]


# ---- loudspeakers ------------------------------------------------------------------------------------------------

def pair(p):
    """The classic pair: wooden cabinets, two loudspeakers each."""
    m = G(); q = []; wood = material("SpeakerWood", (.42, .27, .14), .45, grain=.06)
    for s in (-1, 1):
        w, h, d = .108, .182, .134; hs = [(0, .066, .0405), (0, .140, .0185)]; b = cabinet(w, h, d, m, wood, hs, m["soft"], .0165)
        for x, y, r in hs: b += [turn(o, T((x, y, .0004))) for o in driver(r * .96, m)]
        b += [text("n", "SONDRY", .0072, (0, .0120, .0002), accent(p), extrude=.0001)]
        if s > 0: b += [C(.0078, .009, (.036, .108, .004), m["alum"], segs=36, bevel=.0012), B((.0012, .0040, .0004), (.036, .1115, .0087), m["port"]), C(.0013, .0006, (.036, .0945, .0003), accent(p, True), segs=12)]
        q += [turn(o, T((s * .088, -.030, .004)) @ R(rad(-s * 7), 4, "Z") @ FRONT) for o in b]; q += [C(.007, .004, (s * .088 + a * .034, .032 + c * .046, .002), m["rubber"], segs=20) for a in (-1, 1) for c in (-1, 1)]
    q.append(lead([(-.088, .108, .040), (-.070, .135, .003), (0, .140, .0022), (.070, .135, .003), (.088, .108, .040)], m))
    return join(p["Id"], q)


def dots(p):
    """Two small balls on rubber rings, looking slightly upwards, with a dial in the lead."""
    m = G(); q = []; acc = accent(p)
    prof = [(.0006, -.0402), (.0100, -.0390), (.0200, -.0350), (.0300, -.0275), (.0372, -.0165), (.0405, -.0020), (.0398, .0100), (.0362, .0195), (.0330, .0226)]
    for s in (-1, 1):
        b = [lathe(smooth_profile(prof, 30) + [(.0312, .0226), (.0296, .0190), (.0290, .0120)], m["soft"], 72), torus(.0322, .0016, (0, 0, .0228), acc, segs=72)] + [turn(o, T((0, 0, .0178))) for o in driver(.0272, m, m["rubber"])] + [C(.0010, .0006, (0, -.0355, .0204), accent(p, True), segs=10)]
        q += [turn(o, T((s * .072, 0, .0450)) @ R(rad(76), 4, "X")) for o in b]; q += [torus(.0265, .0052, (s * .072, .003, .0052), m["rubber"], segs=56, sides=12), torus(.0262, .0015, (s * .072, .003, .0108), m["alum"], segs=56, sides=8)]
    q += [lead([(-.072, .040, .036), (-.066, .066, .004), (-.030, .080, .002), (0, .082, .006), (.030, .080, .002), (.066, .066, .004), (.072, .040, .036)], m, .0016), B((.034, .017, .0095), (0, .082, .0055), m["soft"], .0022, 2), C(.0066, .006, (0, .082, .0105), m["alum"], segs=32, bevel=.0008)]
    q += [lead([(.076, .038, .030), (.098, .062, .003), (.128, .050, .002), (.132, .010, .002), (.112, -.040, .0045)], m, .0016)] + usb((.104, -.057, 0), -116, m)
    return join(p["Id"], q)


def soundbar(p):
    m = G(); acc, glow = accent(p), accent(p, True); L = .460; zc = .0365; q = []
    ring = lambda x, f: [(x, y, z) for y, z in oval(0, zc, .072 * f, .061 * f, 44, 3.6)]
    q.append(loft([ring(x, f) for x, f in ((-L / 2, .82), (-L / 2 + .0022, .93), (-L / 2 + .0075, 1), (L / 2 - .0075, 1), (L / 2 - .0022, .93), (L / 2, .82))], m["soft"], 40))
    q.append(B((L - .056, .003, .0430), (0, -.0352, zc), m["cloth"], .0010)); q += [B((.0013, .0016, .0424), (-(L - .062) / 2 + i * (L - .062) / 95, -.0370, zc), m["shroud2"]) for i in range(96)]
    for z in (-.0222, .0222): q.append(B((L - .054, .0030, .0016), (0, -.0362, zc + z), m["alum"], .0004))
    for s in (-1, 1): q += [C(.0195, .0016, (s * (L / 2 + .0002), 0, zc), m["alum"], "X", 56, .0005), torus(.0205, .0024, (s * (L / 2 - .0002), 0, zc), m["rubber"], "X", 56, 10), B((.070, .046, .006), (s * .155, 0, .0032), m["rubber"], .0014, 2)]
    q += [turn(o, T((L / 2 - .050, .002, zc + .0305))) for o in (C(.0165, .0085, (0, 0, .0040), m["alum"], segs=64, bevel=.0014), torus(.0172, .0009, (0, 0, .0007), glow, segs=64, sides=6), B((.0010, .0060, .0004), (0, .0105, .0084), m["port"]))]
    q += [C(.0056, .0012, (-.030 + i * .020, .002, zc + .0307), m["satin"], segs=28, bevel=.0004) for i in range(4)] + [B((.0052, .0010, .0002), (-.030, .002, zc + .0314), m["white"]), B((.0052, .0010, .0002), (.030, .002, zc + .0314), m["white"]), B((.0010, .0052, .0002), (.030, .002, zc + .0314), m["white"])]
    q += [B((.074, .0010, .0018), (0, -.0382, zc - .0222), glow), label("SONDRY", .0092, -L / 2 + .060, -.0380, zc + .0140, m["white"], depth=.0003), lead([(.10, .033, .020), (.11, .060, .003), (.17, .072, .002), (.215, .050, .002)], m)] + usb((.232, .030, 0), -52, m)
    return join(p["Id"], q)


def stage(p):
    """A bass box with two small loudspeakers and a dial."""
    m = G(); acc, glow = accent(p), accent(p, True); q = []; W, H, D = .190, .252, .230
    hs = [(0, .150, .0700), (-.052, .040, .0150), (.052, .040, .0150)]; b = cabinet(W, H, D, m, m["soft"], hs, m["shroud2"], .0260) + [turn(o, T((0, .150, .0006))) for o in driver(.0672, m, acc)] + [torus(.0150, .0014, (x, .040, .0004), m["satin"], segs=40, sides=8) for x in (-.052, .052)]
    b += [text("n", "SONDRY", .0105, (0, .040, .0002), m["white"], extrude=.0002), B((.030, .0011, .0005), (0, .0285, .0003), glow)]
    q += [turn(o, T((0, -.040, .012)) @ FRONT) for o in b] + [C(.013, .012, (x * .070, .075 + y * .085, .006), m["rubber"], segs=28, bevel=.0012) for x in (-1, 1) for y in (-1, 1)]
    for s in (-1, 1):
        hs = [(0, .056, .0315), (0, .124, .0140)]; b = cabinet(.084, .165, .092, m, m["soft"], hs, m["shroud2"], .0130) + [turn(o, T((0, .056, .0004))) for o in driver(.0302, m, acc)] + [turn(o, T((0, .124, .0004))) for o in driver(.0132, m)] + [text("n", "S5", .0072, (0, .0110, .0002), m["white"], extrude=.0002)]
        q += [turn(o, T((s * .165, -.075, .013)) @ R(rad(-s * 12), 4, "Z") @ R(rad(-7), 4, "X") @ FRONT) for o in b]; q.append(turn(plate("foot", rounded(.076, .092, .012), [], .008, m["rubber"], .002), T((s * .168, -.028, .0002)) @ R(rad(-s * 12), 4, "Z")))
    dial = [lathe([(.0004, .0004), (.0270, .0004), (.0285, .0030), (.0285, .0062), (.0275, .0072)], m["rubber"], 72), torus(.0268, .0014, (0, 0, .0080), glow, segs=72, sides=8), lathe([(.0258, .0078), (.0258, .0205), (.0242, .0226), (.0150, .0232), (.0004, .0226)], m["alum"], 72), C(.0012, .0006, (0, .0195, .0232), glow, segs=12)]
    q += [turn(o, T((.052, -.135, 0))) for o in dial] + [lead([(.075, -.120, .004), (.100, -.090, .002), (.112, -.010, .002), (.104, .100, .003), (.070, .190, .010)], m)]
    return join(p["Id"], q)


# ---- microphones and cameras -------------------------------------------------------------------------------------

def clip_mic(p):
    """A small microphone for the collar, its lead rolled up."""
    m = G(); acc = accent(p); q = []; r = .0013; pts = []
    for i in range(130): a = i / 129 * 5.5 * 2 * math.pi; rr = .0300 + .0026 * math.sin(a * 1.31) + .0018 * math.sin(a * .7 + 1); pts.append((rr * 1.12 * math.cos(a), rr * math.sin(a) + .010, r + .0034 * (1 + math.sin(a * .5 + .4)) + r * .8 * (i / 129)))
    e = pts[-1]; pts = [(-.018, -.041, .0062), (.004, -.043, .0030), (.030, -.036, .0022), (.040, -.014, .0020)] + pts + [(e[0] + .004, e[1] + .018, .0070), (e[0] + .026, e[1] + .034, .0050), (e[0] + .044, e[1] + .034, .0046)]
    q.append(rtube(pts, r, m["pvc"], 4)); end = pts[-1]
    # The microphone: foam ball, capsule, spring clip.
    mic = [lathe(smooth_profile([(.0004, -.0104), (.0050, -.0092), (.0082, -.0060), (.0094, -.0014), (.0092, .0032), (.0074, .0072), (.0048, .0092)], 22), m["foam"], 56, 80), torus(.0048, .0011, (0, 0, .0098), acc, segs=40), lathe([(.0046, .0094), (.0046, .0215), (.0040, .0232), (.0026, .0246), (.0022, .0300), (.0015, .0345)], m["dark"], 44), torus(.0048, .0006, (0, 0, .0180), m["alum"], segs=40)]
    mic += [B((.0060, .0011, .0200), (0, -.0078, .0195), m["steel"], .0004), B((.0060, .0030, .0040), (0, -.0062, .0165), m["steel"], .0004), B((.0060, .0011, .0230), (0, -.0094, .0205), m["steel"], .0004, 1, R(rad(5), 4, "X")), C(.0013, .0072, (0, -.0086, .0262), m["alum"], "X", 16)] + [B((.0060, .0008, .0007), (0, -.0086, .0112 + i * .0014), m["steel"]) for i in range(3)]
    q += [turn(o, T((-.042, -.041, .0106)) @ R(rad(88), 4, "Y") @ R(rad(-90), 4, "Z")) for o in mic]
    q += [turn(o, T((end[0], end[1], 0))) for o in (B((.026, .0110, .0068), (.012, 0, .0044), m["alum"], .0020, 2), B((.0095, .0083, .0025), (.0290, 0, .0044), m["steel"], .0006), B((.0050, .0112, .0070), (.004, 0, .0044), acc, .0020, 2), C(.0024, .010, (-.004, 0, .0044), m["rubber"], "X", 16, .0006))]
    q.append(turn(torus(.0078, .0017, (0, 0, 0), m["rubber"], "Y", 24, 6), T((.0320, .018, .0062)) @ R(rad(16), 4, "Z")))
    return join(p["Id"], q)


def spring(a, b, r, wire, turns, m):
    """A coil spring between two points."""
    a, b = Vector(a), Vector(b); d = b - a; u = d.normalized(); v = u.cross(Vector((0, 1, 0))).normalized(); w = u.cross(v); n = turns * 10
    return rtube([tuple(a + d * (i / n) + v * r * math.cos(i * math.pi / 5) + w * r * math.sin(i * math.pi / 5)) for i in range(n + 1)], wire, m, 1)


def arm_mic(p):
    """A broadcast microphone on a sprung arm with a heavy foot."""
    m = G(); acc = accent(p); A, K, E = (.030, .02, .086), (.140, .02, .270), (-.055, .02, .372)
    q = [lathe([(.0004, .0004), (.0760, .0004), (.0790, .0030), (.0790, .0100), (.0770, .0130), (.0300, .0190), (.0004, .0195)], m["dark"], 80), torus(.0785, .0012, (0, 0, .0064), acc, segs=80, sides=6), C(.0092, .072, (.030, .02, .050), m["alum"], segs=32), C(.0125, .010, (.030, .02, .022), m["dark"], segs=32, bevel=.0015)]
    for s, e, share in ((A, K, (.12, .62)), (K, E, (.12, .60))):
        for y in (-1, 1): q.append(rtube([(s[0], s[1] + y * .0095, s[2]), tuple((Vector(s) + Vector(e)) / 2 + Vector((0, y * .0095, 0))), (e[0], e[1] + y * .0095, e[2])], .0046, m["alum"], 4))
        q.append(spring(tuple(Vector(s).lerp(Vector(e), share[0])), tuple(Vector(s).lerp(Vector(e), share[1])), .0048, .0008, 34, m["steel"])); q.append(rtube([tuple(Vector(s).lerp(Vector(e), t)) for t in (share[1], .8, .97)], .0016, m["steel"], 3))
        q.append(turn(B((.020, .024, .007), (0, 0, 0), m["dark"], .002, 2), T(Vector(s).lerp(Vector(e), .10)) @ R(math.atan2(e[0] - s[0], e[2] - s[2]), 4, "Y")))
    for c in (A, K, E): q += [C(.0125, .036, c, m["dark"], "Y", 40, .002), C(.0085, .003, (c[0], c[1] - .0190, c[2]), acc, "Y", 36, .0008)]
    q.append(C(.0068, .030, (E[0], E[1], E[2] - .020), m["alum"], segs=24))
    mic = [lathe([(.0004, -.0010), (.0170, 0), (.0238, .0050), (.0258, .0130), (.0258, .0880)], m["soft"], 72), torus(.0258, .0014, (0, 0, .0900), acc, segs=72, sides=8), lathe([(.0252, .0900), (.0270, .0960), (.0278, .1150), (.0272, .1330), (.0225, .1450), (.0120, .1510), (.0004, .1530)], m["foam"], 72, 70), torus(.0262, .0010, (0, 0, .0220), m["satin"], segs=72, sides=6), text("n", "SONDRY", .0100, (0, 0, 0), m["white"], extrude=.0008), C(.0030, .001, (0, -.0258, .0350), accent(p, True), "Y", 16)]
    mic[4].data.transform(T((0, -.0254, .0560)) @ FRONT @ R(rad(-90), 4, "Z"))
    q += [turn(o, T((E[0] + .050, E[1], E[2] - .046)) @ R(rad(-96), 4, "Y")) for o in mic]
    q += [B((.024, .006, .034), (E[0], E[1] + .028, E[2] - .032), m["dark"], .0015, 2), torus(.0285, .0026, (E[0], E[1], E[2] - .049), m["dark"], "X", 56, 8), lead([(E[0] + .052, E[1] + .010, E[2] - .046), (E[0] + .078, E[1] + .022, E[2] - .030), (.060, .034, .322), (.120, .036, .282), (.120, .036, .230), (.050, .036, .120), (.034, .040, .060), (.030, .090, .003), (.060, .115, .002)], m)]
    return join(p["Id"], q)


def foot(m, z, at=0):
    """The clamp with which a webcam sits on a screen."""
    return [B((.018, .018, z - .022), (0, .002, (z + .014) / 2), m["soft"], .003, 2), B((.044, .050, .006), (0, .004, .021), m["soft"], .002, 2), B((.044, .006, .022), (0, -.020, .013), m["soft"], .002, 2), B((.040, .044, .006), (0, .010, .004), m["rubber"], .002, 2)]


def cam_small(p):
    m = G(); z = .050; acc = accent(p); f = lambda y, k: [(x, y, zz) for x, zz in oval(0, z, .056 * k, .043 * k, 44, 4.2)]
    q = [loft([f(y, k) for y, k in ((-.0150, .86), (-.0142, .94), (-.0120, .99), (-.0100, 1), (.0060, 1), (.0095, .95), (.0110, .84))], m["soft"], 45), torus(.0133, .0012, (0, -.0152, z), acc, "Y", 56, 8), C(.0128, .0036, (0, -.0154, z), m["port"], "Y", 56, .0008), C(.0092, .0022, (0, -.0176, z), m["satin"], "Y", 48, .0006), C(.0062, .0020, (0, -.0184, z), material("Lens", (.02, .03, .07), .03, .2, coat=1), "Y", 40, .0008), C(.0011, .0008, (.0190, -.0150, z + .0110), accent(p, True), "Y", 14)]
    q += [B((.0010, .001, .0055), (-.0200 + i * .0020, -.0150, z - .0120), m["port"]) for i in range(3)] + foot(m, z - .020) + [lead([(0, .009, z), (0, .038, z - .016), (.03, .058, .004), (.07, .048, .002), (.078, .012, .002)], m, .0017)] + usb((.080, -.008, 0), -92, m)
    return join(p["Id"], q)


def cam_pro(p):
    """A camera in an aluminium tube with a light around the lens, on a small tripod."""
    m = G(); z = .104; acc = accent(p); light = material("RingLight", (.95, .93, .88), .4, emit=2.4); half = [(.0004, .0565), (.0150, .0562), (.0205, .0535), (.0225, .0490)]
    q = [turn(lathe(half[:3] + [half[3]] + [(r, -x) for r, x in reversed(half)], m["alum"], 72, 40), T((0, 0, z)) @ R(rad(90), 4, "Y"))]
    q += [turn(o, T((0, -.0185, z)) @ FRONT) for o in (lathe([(.0212, -.004), (.0212, .0085), (.0200, .0100), (.0178, .0104)], m["soft"], 72), torus(.0166, .0021, (0, 0, .0098), light, segs=72, sides=10), lathe([(.0146, .0104), (.0132, .0120), (.0112, .0120), (.0104, .0095), (.0070, .0070)], m["port"], 64), C(.0088, .0030, (0, 0, .0082), material("Lens", (.02, .03, .07), .03, .2, coat=1), segs=48, bevel=.0012), C(.0036, .0008, (0, 0, .0098), m["port"], segs=32))]
    for s in (-1, 1): q += [torus(.0227, .0006, (s * .0300, 0, z), m["port"], "X", 72, 6)] + [C(.0009, .0008, (s * (.0355 + (i % 4) * .0035), -.0224 + (abs(i // 4 - 1)) * .0008, z + (i // 4 - 1) * .0040), m["port"], "Y", 8) for i in range(12)]
    q += [B((.016, .0060, .0024), (0, -.0190, z + .0232), acc, .0008, 2), turn(text("n", "SONDRY", .0054, (0, 0, 0), m["dark"], extrude=.0004), T((-.0430, 0, z)) @ R(rad(-42), 4, "X") @ T((0, -.0224, 0)) @ FRONT), C(.0090, .008, (0, .001, z - .0262), m["dark"], segs=36, bevel=.0012), C(.0060, .014, (0, .001, z - .0350), m["steel"], segs=24), torus(.0090, .0048, (0, .001, z - .0440), m["soft"], segs=40, sides=12), C(.0092, .008, (0, .001, z - .0460), m["soft"], segs=36, bevel=.0015)]
    for k in range(3): a = rad(-90 + 120 * k); c, s = math.cos(a), math.sin(a); q += [rtube([(c * .006, s * .006 + .001, z - .048), (c * .022, s * .022, .036), (c * .046, s * .046, .0060)], .0048, m["soft"], 5), C(.0062, .0060, (c * .0475, s * .0475, .0030), m["rubber"], segs=20, bevel=.001)]
    q.append(lead([(0, .021, z), (.004, .048, z - .020), (.020, .066, .020), (.050, .070, .002), (.080, .050, .002)], m, .0017))
    return join(p["Id"], q)


# ---- racing and flying -------------------------------------------------------------------------------------------

BUTTONS = ("E0B03A", "D9466F", "48A07A", "2B6CA3")
def button(h): return material("Btn_" + h, hex_rgb(h), .25, coat=.6)


def wheel(p):
    """A racing wheel on its motor box, with three pedals."""
    m = G(); acc, glow = accent(p), accent(p, True); q = []; zc = .092
    q.append(loft([[(x, y, z) for x, z in oval(0, zc, .216 * k, .128 * k, 52, 5)] for y, k in ((-.010, .86), (-.006, .95), (.004, 1), (.105, 1), (.130, .97), (.142, .88), (.146, .74))], m["soft"], 40)); q += [B((.196, .118, .006), (0, .062, zc + .0640), m["shroud2"], .002, 2), B((.030, .016, .0012), (.070, .030, zc + .0675), m["port"], .0004), text("n", "APEX", .017, (-.052, .046, zc + .0672), m["white"], extrude=.0002)]
    for s in (-1, 1): q += [B((.052, .110, .026), (s * .070, .062, .014), m["dark"], .003, 2), C(.0085, .030, (s * .070, .010, .020), m["alum"], "Y", 28, .001), B((.044, .080, .003), (s * .070, .062, .0015), m["rubber"], .001)] + [B((.0012, .060, .0030), (s * .1082, .070, zc - .030 + i * .012), m["port"]) for i in range(6)]
    leds = ["48A07A"] * 3 + ["E0B03A"] * 3 + ["D9466F"] * 3
    for i, h in enumerate(leds): q.append(C(.0034, .0020, (-.040 + i * .010, -.0102, zc + .0505), material("Glow_" + h, hex_rgb(h), .4, emit=2.0), "Y", 20, .0005))
    # The wheel, seen from the driver.
    w = [torus(.1290, .0150, (0, 0, 0), m["leather"], segs=112, sides=18), rtube([(.1290 * math.sin(a), .1290 * math.cos(a), 0) for a in (rad(-5 + i * 2) for i in range(6))], .0156, acc, 3)]
    for s in (-1, 1): w.append(rtube([(.1286 * math.cos(a), .1286 * math.sin(a), .0010) for a in ((rad(8 + i * 7) if s > 0 else rad(172 - i * 7)) for i in range(7))], .0166, m["rubber"], 4))
    spoke = [(.012, -.0230), (.050, -.0190), (.118, -.0125), (.118, .0125), (.050, .0190), (.012, .0230)]
    for a in (0, 180, -90): w.append(turn(plate("spoke", spoke, [(.060, 0, .0070), (.080, 0, .0056), (.098, 0, .0044)], .0042, m["dark"], .0006, z=-.0042), R(rad(a), 4, "Z")))
    w += [C(.0450, .016, (0, 0, .0020), m["soft"], segs=80, bevel=.0030), torus(.0405, .0014, (0, 0, .0100), acc, segs=80, sides=8), C(.0300, .0030, (0, 0, .0110), m["alum"], segs=72, bevel=.0008), text("n", "QUILLON", .0080, (0, .0010, .0127), m["dark"], extrude=.0002), C(.0420, .050, (0, 0, -.0330), m["satin"], segs=64, bevel=.002)]
    for s in (-1, 1):
        for i in range(3): h = BUTTONS[(i + (s > 0)) % 4]; w.append(C(.0056, .0060, (s * (.0560 + i * .0015), .0230 + (i - 1) * .0165 - .023, .0040), button(h), segs=28, bevel=.0014))
        w.append(turn(plate("paddle", [(0, -.012), (.050, -.016), (.056, .010), (.040, .026), (0, .016)] if s > 0 else [(0, .016), (-.040, .026), (-.056, .010), (-.050, -.016), (0, -.012)], [], .0026, m["alum"], .0006), T((s * .050, .008, -.0220))))
    q += [turn(o, T((0, -.078, zc + .052)) @ R(rad(74), 4, "X")) for o in w]
    # The pedals stand beside it.
    px, py = .235, -.040; q += [B((.196, .170, .012), (px, py, .008), m["dark"], .003, 2), B((.186, .070, .006), (px, py - .046, .0160), m["rubber"], .0015, 2), B((.170, .040, .034), (px, py + .058, .030), m["soft"], .005, 2)] + [B((.176, .0022, .0016), (px, py - .074 + i * .0085, .0196), m["satin"]) for i in range(7)]
    for i, (w_, h) in enumerate(((.044, .056), (.050, .056), (.036, .092))):
        x = px - .062 + i * .062; tip = (x, py + .020, .100 if i < 2 else .092); q.append(rtube([(x, py + .058, .040), (x, py + .050, .075), (x, tip[1] + .006, tip[2])], .0048, m["steel"], 5))
        q.append(turn(plate("pedal", rounded(w_, h, .005), [(sx * w_ * .24, (j - (3 if h > .06 else 1.5)) * h * (.13 if h > .06 else .22), .0036) for sx in (-1, 1) for j in range(7 if h > .06 else 4)], .0034, m["alum"], .0007), T(tip) @ R(rad(58), 4, "X"))); q.append(C(.0065, .016, (x, py + .058, .040), m["steel"], "X", 24, .001))
    q.append(lead([(px, py + .080, .020), (px - .03, .090, .003), (.130, .140, .002), (.060, .165, .004), (.050, .146, .050)], m, .0026))
    return join(p["Id"], q)


def stick(p):
    """A flight stick: base with buttons and throttle, rubber boot, shaped grip."""
    m = G(); acc, glow = accent(p), accent(p, True)
    q = [plate("b0", rounded(.196, .200, .034), [], .026, m["soft"], .005, z=.004), plate("b1", rounded(.176, .180, .030), [], .010, m["shroud2"], .003, z=.029), torus(.0500, .0018, (0, .012, .0392), glow, segs=72, sides=8)] + [C(.012, .005, (x * .070, y * .072, .0025), m["rubber"], segs=24, bevel=.001) for x in (-1, 1) for y in (-1, 1)]
    q.append(turn(lathe([(.0480 - .0052 * i + (.0040 if i % 2 else 0), .0380 + i * .0055) for i in range(7)] + [(.0150, .0790)], m["rubber"], 64, 25), T((0, .012, 0))))
    keys = [(.0100, .0720, .026, .026), (.0090, .0850, .031, .036), (.0060, .1060, .038, .047), (.0020, .1320, .041, .052), (-.0010, .1580, .038, .047), (-.0010, .1820, .036, .044), (.0010, .2040, .041, .047), (.0020, .2220, .045, .050), (.0010, .2380, .042, .046), (.0000, .2470, .034, .037), (.0000, .2510, .022, .024)]
    prof = smooth_profile(keys, 40); q.append(loft([[(x, y + .012, z + (y - c) * -.16) for x, y in oval(0, c, w, d, 40, 2.4)] for c, z, w, d in prof], m["soft"], 60))
    q.append(turn(plate("rest", rounded(.074, .070, .026), [], .006, m["satin"], .002), T((.004, .014, .0880)) @ R(rad(-6), 4, "X")))
    top = T((0, -.0125, .2350)) @ R(rad(52), 4, "X")
    q += [turn(o, top) for o in (C(.0105, .004, (0, .004, .001), m["port"], segs=40, bevel=.001), C(.0044, .010, (0, .004, .005), m["satin"], segs=24), lathe([(.0078, .0085), (.0086, .0105), (.0070, .0122), (.0030, .0112), (.0004, .0108)], m["rubber"], 36), C(.0058, .0050, (-.0140, -.0070, .0010), button("D9466F"), segs=28, bevel=.0014), C(.0058, .0050, (.0140, -.0070, .0010), button("E0B03A"), segs=28, bevel=.0014), C(.0046, .0040, (0, -.0145, .0004), button("2B6CA3"), segs=28, bevel=.0012))]
    q.append(turn(plate("trigger", [(-.004, -.018), (.006, -.016), (.011, .000), (.009, .017), (-.004, .019)], [], .0120, acc, .0022), T((-.006, .0400, .2060)) @ R(rad(90), 4, "Z") @ R(rad(90), 4, "X"))); q.append(B((.010, .012, .006), (0, .0350, .2240), m["port"], .001))
    # Throttle and buttons on the base.
    q += [B((.0085, .070, .0014), (.0660, -.010, .0394), m["port"], .0004), turn(B((.022, .010, .030), (0, 0, .015), acc, .003, 3), T((.0660, .010, .0385)) @ R(rad(-16), 4, "X"))] + [B((.0060, .0008, .0004), (.0780, -.040 + i * .010, .0393), m["white"]) for i in range(7)]
    q += [C(.0078, .0046, (-.062 + (i % 2) * .020, -.056 + (i // 2) * .024, .0402), button(BUTTONS[i % 4]) if i < 2 else m["satin"], segs=32, bevel=.0014) for i in range(6)] + [text("n", "QUILLON", .0095, (.004, -.070, .0393), m["white"], extrude=.0002), lead([(0, .098, .016), (.010, .125, .003), (.070, .138, .002), (.120, .110, .002)], m, .0022)]
    return join(p["Id"], q)


# ---- power -------------------------------------------------------------------------------------------------------

def outlet(x, y, z, m, turned=0, r=.0190):
    """An earthed socket in a surface that looks up; the surface has a hole of the same radius."""
    o = [C(r * 1.01, .001, (0, 0, -.0080), m["chip"], segs=40), lathe([(r, 0), (r * .97, -.0078)], m["shroud2"], 48)] + [C(.0026, .0008, (s * .0095, 0, -.0073), m["port"], segs=16) for s in (-1, 1)] + [B((.0052, .0020, .0060), (0, s * (r - .0016), -.0045), m["steel"], .0004) for s in (-1, 1)]
    return [turn(k, T((x, y, z)) @ R(rad(turned), 4, "Z")) for k in o]


def ups_flat(p):
    """A battery the size of a thick book, with six sockets on top."""
    m = G(); acc, glow = accent(p), accent(p, True); W, D, H = .200, .285, .088; spots = [(s * .048, -.030 + i * .058) for s in (-1, 1) for i in range(3)]
    q = [slab("body", W, D, .026, [], H - .014, m["soft"], .006, z=.005), slab("top", W - .010, D - .010, .022, [(x, y, .0190) for x, y in spots], .0110, m["shroud2"], .0016, z=H - .012, res=12)]
    for x, y in spots: q += outlet(x, y, H - .0014, m, 90)
    q += [text("t", "BATTERY", .0062, (-.048, .112, H - .0009), m["white"], extrude=.0002), text("t", "SURGE ONLY", .0062, (.048, .112, H - .0009), m["white"], extrude=.0002), B((.0012, .180, .0006), (0, .028, H - .0008), m["port"])]
    f = [C(.0125, .0050, (0, 0, 0), m["alum"], segs=48, bevel=.0012), torus(.0142, .0014, (0, 0, .0022), glow, segs=48, sides=8), B((.0012, .0060, .0006), (0, .0030, .0026), m["port"]), text("n", "HALDEN", .0150, (-.052, .0010, .0022), m["white"], extrude=.0002), text("n", "500 VA", .0085, (.052, .0010, .0022), acc, extrude=.0002)]
    q += [turn(o, T((0, -D / 2 + .0021, .040)) @ FRONT) for o in f] + [B((.0012, .080, .0028), (s * W / 2, .030, .026 + i * .0075), m["port"]) for s in (-1, 1) for i in range(6)] + [B((.150, .018, .006), (0, y, .003), m["rubber"], .001) for y in (-.10, .10)]
    q += [text("n", "BALLAST", .0110, (0, -.105, H - .0009), m["white"], extrude=.0002), lead([(.060, D / 2, .030), (.070, D / 2 + .030, .006), (.020, D / 2 + .050, .004), (-.060, D / 2 + .040, .004)], m, .0038)]
    return join(p["Id"], q)


def ups_tower(p):
    m = G(); acc, glow = accent(p), accent(p, True); W, D, H = .150, .350, .300; zb = .010
    q = [B((W, D, H), (0, 0, H / 2 + zb), m["soft"], .005, 2)]; f = [turn(plate("bezel", rounded(W - .004, H - .004, .012), [], .016, m["shroud2"], .004), T((0, H / 2, 0))), turn(plate("glass", rounded(.112, .074, .006), [], .0024, m["port"], .0006), T((0, H - .062, .0150)))]
    f += [turn(screenlike, T((0, H - .062, .0176))) for screenlike in (B((.096, .058, .0004), (0, 0, 0), glow), text("a", "100", .0270, (-.020, .0060, .0004), m["port"], extrude=.0001), text("b", "%", .0130, (.0160, .0110, .0004), m["port"], extrude=.0001), text("c", "ON BATTERY 38 MIN", .0062, (0, -.0200, .0004), m["port"], extrude=.0001))] + [B((.0052, .0042 + i * .0030, .0003), (.0270 + i * .0058 - .002, H - .0665 + i * .0015, .0179), m["port"]) for i in range(5)]
    f += [C(.0095, .0050, (-.032 + i * .032, H - .122, .0165), m["alum"] if i == 1 else m["satin"], segs=40, bevel=.0012) for i in range(3)] + [torus(.0112, .0011, (0, H - .122, .0158), glow, segs=40, sides=8)] + [B((W - .044, .0040, .0016), (0, .034 + i * .0095, .0156), m["port"], .0004) for i in range(9)] + [text("n", "HALDEN", .0160, (0, .142, .0161), m["white"], extrude=.0002), text("n", "BALLAST 1200", .0082, (0, .127, .0161), acc, extrude=.0002)]
    q += [turn(o, T((0, -D / 2 - .001, zb)) @ FRONT) for o in f] + [B((.0014, .0060, .110), (s * W / 2, .010 + i * .0105, H * .58), m["port"]) for i in range(12) for s in (-1, 1)] + [B((.130, .022, .010), (0, y, .005), m["rubber"], .002, 2) for y in (-.135, .135)]
    return join(p["Id"], q)


def strip(p):
    """Six sockets in a row with a switch."""
    m = G(); acc = accent(p); L, W, H = .400, .060, .040; xs = [-.098 + i * .049 for i in range(6)]; shell = m["pale"]; red = material("Glow_E0402E", hex_rgb("E0402E"), .4, emit=1.6)
    q = [slab("body", L, W, .018, [], H - .010, shell, .004, z=.003), slab("top", L - .006, W - .006, .015, [(x, 0, .0190) for x in xs], .0095, shell, .0014, z=H - .0100, res=12)]
    for x in xs: q += outlet(x, 0, H - .0008, m, 45)
    q += [B((.026, .021, .003), (-.156, 0, H - .0005), m["port"], .001), turn(B((.022, .016, .0060), (0, 0, 0), red, .0016, 2), T((-.156, 0, H + .0015)) @ R(rad(7), 4, "Y")), C(.0022, .0010, (-.180, 0, H), accent(p, True), segs=16)]
    for y in (-.011, .011): q += [B((.0058, .0135, .0010), (.176, y, H), m["port"], .0003), B((.0018, .0108, .0010), (.1755, y, H + .0002), material("PortBlue", (.02, .10, .35), .4))]
    q += [label("OAKLINE", .0110, .118, -W / 2 - .0002, .0190, m["dark"]), B((.090, .0008, .0030), (.118, -W / 2 - .0002, .0100), acc), C(.0065, .024, (-L / 2 - .008, 0, .019), m["rubber"], "X", 24, .0015)]
    q += [rtube([(-L / 2 - .010, 0, .019), (-L / 2 - .045, .004, .012), (-L / 2 - .060, .040, .005), (-.200, .082, .005), (-.090, .088, .005), (-.020, .092, .009)], .0042, m["pale"])]
    q += [turn(o, T((.012, .093, .0195)) @ R(rad(4), 4, "Z")) for o in (C(.0185, .030, (0, 0, 0), shell, "X", 40, .004), C(.0170, .006, (.0170, 0, 0), m["dark"], "X", 40, .001), C(.0024, .019, (.0290, -.0095, 0), m["steel"], "X", 16, .0008), C(.0024, .019, (.0290, .0095, 0), m["steel"], "X", 16, .0008), C(.0060, .020, (-.0230, 0, -.004), shell, "X", 24, .0015))]
    return join(p["Id"], q)


# ---- on and around the desk --------------------------------------------------------------------------------------

def glow_pad(p):
    """A firm mouse pad with a lit edge."""
    m = G(); glow = accent(p, True); W, D = .350, .255; edge = rounded(W, D, .012, 6)
    q = [plate("pad", rounded(W - .003, D - .003, .011), [], .0036, m["satin"], .0008, z=.0004), plate("face", rounded(W - .010, D - .010, .009), [], .0008, m["shroud2"], .0002, z=.0037)]; ring = edge + edge[:1]
    for a in range(0, len(ring) - 1): x0, y0 = ring[a]; x1, y1 = ring[a + 1]; L = math.hypot(x1 - x0, y1 - y0); q.append(turn(C(.0021, L + .0006, (0, 0, 0), glow, "X", 10), T(((x0 + x1) / 2, (y0 + y1) / 2, .0024)) @ R(math.atan2(y1 - y0, x1 - x0), 4, "Z")))
    q += [B((.066, .020, .0120), (0, D / 2 - .004, .0066), m["soft"], .0030, 3), C(.0046, .0014, (-.018, D / 2 - .004, .0127), m["satin"], segs=24, bevel=.0004), B((.018, .0016, .0006), (.012, D / 2 - .004, .0127), glow), text("t", "QUILLON", .0135, (W / 2 - .052, -D / 2 + .020, .0046), m["white"], extrude=.0001), lead([(.020, D / 2 + .004, .006), (.024, D / 2 + .030, .003), (.090, D / 2 + .044, .002), (.150, D / 2 + .030, .002)], m, .0017)]
    for i in range(5): q.append(torus(.030 + i * .017, .0005, (-W * .20, 0, .0046), m["satin"], segs=72, sides=5))
    return join(p["Id"], q)


def band(pts, w, t, m, n=4):
    """A flat strip along a path in the y-z plane."""
    out = []
    for i, c in enumerate(pts):
        a, b = Vector(pts[max(0, i - 1)]), Vector(pts[min(len(pts) - 1, i + 1)]); d = (b - a).normalized(); nrm = Vector((0, -d.z, d.y)); c = Vector(c)
        out.append([tuple(c + Vector((u * w / 2, 0, 0)) + nrm * v * t / 2) for u, v in ((-1, -.7), (-.94, -1), (.94, -1), (1, -.7), (1, .7), (.94, 1), (-.94, 1), (-1, .7))])
    return loft(out, m, 40)


def stand(p):
    """Holds a headset; two USB ports in the foot."""
    m = G(); glow = accent(p, True); path = [(0, y, z) for y, z in smooth_profile([(.040, .012), (.040, .060), (.039, .130), (.036, .196), (.026, .238), (.006, .256), (-.018, .254), (-.036, .240), (-.043, .226)], 34)]
    q = [lathe([(.0004, .0006), (.0640, .0006), (.0665, .0030), (.0665, .0150), (.0640, .0180), (.0004, .0184)], m["dark"], 88), torus(.0664, .0013, (0, 0, .0052), glow, segs=88, sides=8), lathe([(.0004, .0186), (.0560, .0186), (.0560, .0192), (.0004, .0196)], m["rubber"], 80), band(path, .034, .0075, m["alum"]), band([(x, y - .0052 * 0, z + .0060) for x, y, z in path[19:29]], .046, .0075, m["rubber"]), B((.040, .014, .010), (0, .040, .0230), m["dark"], .002, 2)]
    for s in (-1, 1): q += [B((.0142, .0030, .0062), (s * .0120, -.0652, .0092), m["steel"], .0006), B((.0124, .0020, .0046), (s * .0120, -.0664, .0092), m["port"], .0003), B((.0104, .0012, .0014), (s * .0120, -.0670, .0098), material("PortBlue", (.02, .10, .35), .4))]
    q += [text("t", "OAKLINE", .0092, (0, -.030, .0197), m["white"], extrude=.0002), lead([(0, .066, .009), (.004, .092, .003), (.060, .108, .002), (.100, .084, .002)], m)]
    return join(p["Id"], q)


def screen_arm(p):
    """A sprung arm that carries a monitor: clamp, post, two links, plate."""
    m = G(); acc = accent(p); shell = m["pale"]; q = []; P, K, E = Vector((-.090, .045, .185)), Vector((.105, .055, .185)), Vector((-.020, -.040, .300))
    q += [B((.074, .066, .009), (P.x, P.y, .078), shell, .002, 2), B((.066, .010, .080), (P.x, P.y + .034, .042), shell, .002, 2), B((.066, .060, .008), (P.x, P.y + .006, .007), shell, .002, 2), C(.0060, .044, (P.x, P.y - .006, .030), m["steel"], segs=24), C(.0190, .006, (P.x, P.y - .006, .054), m["rubber"], segs=40, bevel=.001), B((.060, .050, .003), (P.x, P.y, .0722), m["rubber"], .0008)]
    q += [C(.0170, .150, (P.x, P.y, .155), m["alum"], segs=48, bevel=.001), C(.0230, .046, tuple(P), shell, segs=56, bevel=.003), C(.0190, .004, (P.x, P.y, .232), m["dark"], segs=48, bevel=.001)]
    def link(a, b, w, h, mt, up=0):
        d = b - a; L = d.length; o = plate("link", [(-w / 2 * math.cos(t) if False else 0, 0) for t in ()] or [(math.cos(t) * w / 2, math.sin(t) * w / 2) for t in (rad(90 + i * 15) for i in range(13))] + [(L + math.cos(t) * w * .42, math.sin(t) * w * .42) for t in (rad(-90 + i * 15) for i in range(13))], [], h, mt, .003, z=-h / 2)
        return turn(o, T(a) @ R(math.atan2(d.y, d.x), 4, "Z") @ R(-math.asin(d.z / L), 4, "Y"))
    q += [link(P, K, .042, .034, shell), C(.0225, .050, tuple(K), shell, segs=56, bevel=.003), C(.0170, .003, (K.x, K.y, K.z + .026), acc, segs=48, bevel=.0008), C(.0190, .034, (K.x, K.y, K.z + .036), shell, segs=56, bevel=.003)]
    A = K + Vector((0, 0, .040)); q += [link(A, E, .036, .030, shell), link(A + Vector((0, 0, -.0165)), E + Vector((0, 0, -.0165)), .018, .010, m["dark"]), C(.0185, .046, tuple(E), shell, segs=48, bevel=.003), C(.0140, .003, (E.x, E.y, E.z + .0245), acc, segs=48, bevel=.0008)]
    v = Vector((E.x, E.y - .046, E.z - .004)); q += [B((.026, .034, .026), (v.x, v.y + .018, v.z), m["dark"], .003, 2), C(.0110, .036, (v.x, v.y + .010, v.z), m["dark"], "X", 36, .001), turn(plate("vesa", rounded(.116, .116, .008), [(sx * r, sy * r, .0026) for sx in (-1, 1) for sy in (-1, 1) for r in (.0375, .0500)], .0032, m["dark"], .0006), T((v.x, v.y - .004, v.z)) @ FRONT), C(.0200, .004, (v.x, v.y - .008, v.z), shell, "Y", 48, .001)]
    q += [turn(text("n", "OAKLINE", .0125, (0, 0, 0), m["dark"], extrude=.0004), T((.052, P.y + .008 - .0246, P.z)) @ R(math.atan2(K.y - P.y, K.x - P.x), 4, "Z") @ FRONT)]
    return join(p["Id"], q)


def dongle(p):
    """USB-C on one side, HDMI on the other, a short lead between them."""
    m = G(); acc = accent(p); q = [B((.052, .025, .0115), (0, 0, .0070), m["alum"], .0032, 3), text("n", "HDMI 4K", .0062, (.004, 0, .0129), m["dark"], extrude=.0001), B((.0024, .0185, .0003), (-.0170, 0, .0128), acc, .0001), B((.0020, .0165, .0072), (.0258, 0, .0070), m["steel"], .0006), B((.0016, .0146, .0050), (.0264, 0, .0070), m["port"], .0003)]
    q += [rtube([(-.026, 0, .007), (-.046, .001, .0065), (-.070, .012, .0045), (-.074, .036, .004), (-.050, .050, .0044), (-.022, .050, .005)], .0024, m["pvc"]), C(.0034, .012, (-.030, 0, .007), m["rubber"], "X", 18, .0008), B((.026, .0125, .0070), (-.006, .050, .0050), m["alum"], .0022, 2), B((.0095, .0083, .0025), (.0110, .050, .0050), m["steel"], .0006), C(.0032, .010, (-.022, .050, .0050), m["rubber"], "X", 18, .0008)]
    return join(p["Id"], q)


def dock(p):
    m = G(); acc, glow = accent(p), accent(p, True); W, D, H = .205, .084, .031; blue = material("PortBlue", (.02, .10, .35), .4)
    q = [slab("body", W, D, .014, [], H, m["alum"], .0022, z=.002), slab("lid", W - .008, D - .008, .010, [], .0010, m["dark"], .0003, z=H + .0018), text("n", "OAKLINE", .0130, (-.055, 0, H + .0029), m["white"], extrude=.0002), text("n", "DOCK 11", .0085, (.062, 0, H + .0029), acc, extrude=.0002), B((W - .020, D - .018, .002), (0, 0, .001), m["rubber"], .0006)]
    y = -D / 2 - .0004; z = .0175; port = lambda x, w, h, inner=None: [B((w + .0016, .0010, h + .0016), (x, y, z), m["steel"], .0004), B((w, .0012, h), (x, y - .0003, z), m["port"], .0003)] + ([B((w * .8, .0012, h * .28), (x, y - .0006, z + h * .1), inner)] if inner else [])
    q += [C(.0060, .0030, (-.088, y, z), m["satin"], "Y", 36, .0008), torus(.0070, .0008, (-.088, y - .0004, z), glow, "Y", 36, 6)] + port(-.066, .0090, .0032) + port(-.048, .0090, .0032) + port(-.024, .0135, .0058, blue) + port(-.002, .0135, .0058, blue) + port(.032, .0250, .0030) + [C(.0036, .0014, (.062, y, z), m["steel"], "Y", 24), C(.0026, .0018, (.062, y - .0002, z), m["port"], "Y", 20), C(.0012, .0010, (.090, y, z), glow, "Y", 12)]
    q += [B((w, .0012, h), (x, D / 2 + .0003, z), m["port"], .0003) for x, w, h in ((-.078, .0150, .0050), (-.054, .0150, .0055), (-.030, .0150, .0055), (0, .0135, .0120), (.024, .0135, .0058), (.046, .0135, .0058), (.074, .0090, .0032))]
    q += [rtube([(.074, D / 2, z), (.078, D / 2 + .030, .012), (.060, D / 2 + .062, .004), (0, D / 2 + .070, .004), (-.0325, D / 2 + .0547, .005)], .0026, m["pvc"]), turn(B((.026, .0125, .0070), (0, 0, 0), m["alum"], .0022, 2), T((-.045, D / 2 + .048, .0050)) @ R(rad(28), 4, "Z")), turn(B((.0095, .0083, .0025), (-.0170, 0, 0), m["steel"], .0006), T((-.045, D / 2 + .048, .0050)) @ R(rad(28), 4, "Z"))]
    return join(p["Id"], q)


KINDS3 = {"pair": pair, "dots": dots, "bar": soundbar, "stage": stage, "clip": clip_mic, "arm": arm_mic, "cam": cam_small, "campro": cam_pro, "wheel": wheel, "stick": stick, "flat": ups_flat, "tower": ups_tower, "strip": strip, "glowpad": glow_pad, "stand": stand, "screenarm": screen_arm, "dongle": dongle, "dock": dock}
