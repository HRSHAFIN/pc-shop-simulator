"""Equipment the shop can buy: electric screwdriver, board tester, service drive, counter scanner and box sealer. Fronts face -Y; metres."""
from gear import *


def lathe(rows, m, n=40, smooth=35):
    """Turned shape around z from (radius, height) rows, from the bottom up."""
    return loft([[(r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n), z) for k in range(n)] for r, z in rows], m, smooth)


def rounded(w, d, r, n=7):
    """Outline of a rounded rectangle."""
    return [(cx + r * math.cos(a), cy + r * math.sin(a)) for cx, cy, a0 in ((w / 2 - r, d / 2 - r, 0), (-w / 2 + r, d / 2 - r, 90), (-w / 2 + r, -d / 2 + r, 180), (w / 2 - r, -d / 2 + r, 270)) for a in (math.radians(a0 + 90 * i / n) for i in range(n + 1))]


def slab(w, d, h, r, m, z=0.0, bevel=.0012): return plate("slab", rounded(w - 2 * bevel, d - 2 * bevel, max(.0006, r - bevel)), [], h, m, bevel, z)
def colours(): return dict(G(), black=material("BlackPlastic", (.016, .016, .018), .45), teal=material("Teal", hex_rgb("18A999"), .4), steel=material("SteelBrushed", (.6, .6, .6), .35, 1.0), grey=material("GreyPlastic", (.25, .26, .27), .5),
                           glow=material("TealGlow", hex_rgb("18A999"), .4, emit=2.0), red=material("ToolRed", (.55, .03, .02), .35), yellow=material("ToolYellow", (.75, .42, .02), .4), graphite=material("Graphite", (.045, .049, .054), .5, .2))


def power_driver():
    """A slim electric screwdriver standing in its charger, with a row of bits in front."""
    m = colours(); q = [slab(.092, .078, .016, .012, m["black"]), slab(.060, .036, .010, .010, m["graphite"], .016), B((.092 - .018, .0010, .0022), (0, -.0392, .008), m["glow"], .0002)]
    q += [B((.016, .012, .003), (x * .032, y * .025, .0008), m["rubber"], .001) for x in (-1, 1) for y in (-1, 1)]
    for i in range(7):  # bits in their holes
        x = -.033 + i * .011
        q += [C(.0030, .0006, (x, -.027, .0163), m["port"] if "port" in m else m["rubber"], segs=16), lathe([(.0021, .012), (.0021, .0285), (.0014, .0300), (.0014, .0345), (.0004, .0372)], m["steel"], 6, 20)]
        q[-1].location = (x, -.027, 0); apply(q[-1]); band = C(.00245, .0022, (x, -.027, .0225), (m["red"], m["yellow"], m["teal"])[i % 3], segs=16); q.append(band)
    # The tool itself, leaning back a little, its nose in the cradle.
    body = [lathe([(.0060, 0), (.0066, .004), (.0066, .010), (.0098, .020), (.0112, .030)], m["alum"]), lathe([(.0112, .030), (.0120, .034), (.0122, .060), (.0116, .064), (.0116, .092), (.0122, .096), (.0122, .142), (.0112, .152), (.0082, .1585), (.0030, .1612)], m["black"])]
    body += [C(.01235, .0024, (0, 0, .0345 + i * .0046), m["rubber"], segs=40, bevel=.0008) for i in range(6)] + [C(.0119, .0042, (0, 0, .0940), m["glow"], segs=40)]
    body += [B((.0072, .0036, .0150), (0, -.0112, .1080), m["satin"], .0014, 3), B((.0072, .0036, .0150), (0, -.0112, .1280), m["satin"], .0014, 3), B((.0026, .0012, .0026), (0, -.0131, .1085), m["teal"], .0004)]
    body += [text("t", "HALDEN", .0062, (0, 0, 0), m["satin"], extrude=.00006)]; apply(body[-1]); turn(body[-1], T((0, .0125, .118)) @ R(math.pi, 4, "Z") @ R(math.pi / 2, 4, "X") @ R(math.pi / 2, 4, "Z"))
    for o in body: apply(o)
    M = T((0, .012, .022)) @ R(math.radians(-7), 4, "X"); q += [turn(o, M) for o in body] + [lathe([(.0150, .016), (.0150, .040), (.0132, .043), (.0126, .040)], m["graphite"])]
    q[-1].location = (0, .0112, 0); apply(q[-1])
    return join("PowerDriver", q)


TESTER = T((0, .012, .052)) @ R(math.radians(-32), 4, "X")   # how the tester leans on its foot


def board_tester():
    """Handheld tester on its foot, with a flat cable that ends in a small plug. The picture on the screen is drawn by the game."""
    m = colours(); up = R(math.pi / 2, 4, "X")
    q = [turn(slab(.086, .112, .022, .012, m["black"], -.011, .002), up), turn(slab(.090, .030, .025, .010, m["teal"], -.0125, .002), T((0, 0, .044)) @ up), turn(slab(.090, .022, .025, .010, m["teal"], -.0125, .002), T((0, 0, -.047)) @ up)]
    q += [turn(slab(.070, .052, .0016, .004, m["port"] if "port" in m else m["rubber"], .0104, .0004), T((0, 0, .012)) @ up)]
    for i, k in enumerate(("satin", "satin", "satin", "red")): q.append(turn(slab(.0125, .0085, .0024, .003, m[k], .0104, .0006), T((-.0245 + i * .0163, 0, -.0265)) @ up))
    q += [turn(o, T((0, -.0126, .0445)) @ up) for o in [text("t", "BOARD TESTER", .0062, (0, 0, 0), m["white"], extrude=.00008)]]
    for o in q: apply(o)
    q = [turn(o, TESTER) for o in q]
    q += [B((.060, .0030, .066), (0, .046, .030), m["graphite"], .001, rot=R(math.radians(24), 4, "X"))]
    # The cable: from the head over the table to a plug that waits beside the PC.
    pts = [(.020, .040, .094), (.030, .054, .100), (.050, .062, .084), (.074, .058, .040), (.094, .044, .010), (.118, .020, .0030), (.144, -.008, .0026), (.168, -.020, .0030)]
    for s in (-1, 0, 1): q.append(tube("lead", [(x, y + s * .0026, z) for x, y, z in pts], .0013, (m["grey"], m["grey"], m["teal"])[s + 1], 5))
    q += [B((.017, .0125, .0070), (.176, -.022, .0040), m["black"], .0012, rot=R(math.radians(-14), 4, "Z")), B((.0050, .0100, .0040), (.186, -.0245, .0040), m["gold"] if "gold" in m else m["steel"], .0004, rot=R(math.radians(-14), 4, "Z"))]
    return join("BoardTester", q)


def tester_screen(w=.062, h=.044):
    o = screen(w, h, material("ScreenTester", (.05, .2, .2), .2, emit=1), T((0, -.0123, .012 - h / 2))); apply(o); o = turn(o, TESTER); o.name = "TesterScreen"; return join("TesterScreen", [o])


def service_drive():
    """A dock with a bare drive standing in it. The light at (.043, -.0395, .013) is drawn by the game."""
    m = colours(); q = [slab(.124, .080, .024, .010, m["alum"], 0, .0016), slab(.108, .034, .0016, .006, m["port"] if "port" in m else m["rubber"], .0236, .0004), B((.060, .0010, .0050), (-.018, -.0400, .012), m["port"] if "port" in m else m["rubber"], .0002)]
    q += [B((.014, .010, .002), (x * .046, y * .026, 0), m["rubber"], .0006) for x in (-1, 1) for y in (-1, 1)]
    drive = [B((.100, .0070, .070), (0, .002, .058), m["dark"], .0014, 3), B((.088, .0004, .046), (0, -.0016, .062), m["pale"], .0001)]
    for s, t, z, k in ((.0105, "SERVICE", .0720, "teal"), (.0058, "system · tools · tests", .0610, "graphite"), (.0046, "keep in the workshop", .0500, "graphite")):
        o = text("t", t, s, (0, 0, 0), m[k], extrude=.00005); apply(o); drive.append(turn(o, T((0, -.0019, z)) @ R(math.pi / 2, 4, "X")))
    q += drive + [B((.102, .012, .006), (0, .002, .0250), m["black"], .001)]
    q.append(tube("lead", [(-.044, .040, .012), (-.050, .058, .013), (-.066, .076, .010), (-.092, .086, .0036), (-.130, .088, .0034), (-.170, .082, .0034)], .0023, m["rubber"], 6))
    q.append(B((.012, .010, .008), (-.044, .042, .012), m["black"], .001))
    return join("ServiceDrive", q)


def table_scanner():
    """Presentation scanner: a tilted head with a big window that watches the counter."""
    m = colours(); window = material("ScanWindow", (.10, .004, .004), .08, coat=1.0); line = material("ScanLine", (1, .05, .03), .4, emit=3.0)
    q = [slab(.108, .100, .012, .022, m["graphite"], 0, .002), lathe([(.020, .010), (.016, .016), (.0150, .052)], m["black"])]
    up = R(math.pi / 2, 4, "X")
    head = [turn(slab(.146, .150, .058, .024, m["black"], -.029, .005), up), turn(slab(.122, .122, .0030, .012, m["satin"], .0275, .0010), T((0, 0, -.004)) @ up), turn(slab(.112, .112, .0016, .009, window, .0296, .0004), T((0, 0, -.004)) @ up)]
    for k in range(5):  # the pattern of light lines behind the window
        a = math.radians(36 * k + 10); head.append(turn(B((.102, .0010, .0003), (0, 0, .0314), line), T((0, 0, -.004)) @ up @ R(a, 4, "Z")))
    head += [turn(slab(.050, .0044, .0012, .0020, m["glow"], .0288, .0003), T((0, 0, .0665)) @ up), B((.060, .0030, .022), (0, .0292, .012), m["graphite"], .001)]
    head += [turn(o, T((0, .0295, .044)) @ R(math.pi, 4, "Z") @ up) for o in [text("t", "HALDEN", .0100, (0, 0, 0), m["satin"], extrude=.00010)]]
    for o in head: apply(o)
    q += [turn(o, T((0, -.004, .118)) @ R(math.radians(16), 4, "X")) for o in head]
    q.append(tube("lead", [(.010, .046, .006), (.018, .066, .0050), (.040, .088, .0030), (.076, .098, .0026), (.120, .092, .0026)], .0022, m["rubber"], 6))
    return join("TableScanner", q)


def box_sealer():
    """Tape and label in one machine: the tape hangs out of the front, a printed label waits below."""
    m = colours(); tape = material("TapeBrown", (.42, .24, .09), .18, coat=.6); core = material("Cardboard", (.42, .27, .14), .85); paper = material("PaperWhite", (.85, .85, .84), .75); w, d, h = .230, .290, .150
    side = [(-d / 2, .012), (-d / 2, .062), (-d / 2 + .040, h - .010), (-d / 2 + .062, h), (d / 2 - .016, h), (d / 2, h - .016), (d / 2, .012)]
    flip = Matrix(((0, 0, 1, 0), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
    q = [turn(plate("body", side, [], w - .024, m["graphite"], .004), T((-w / 2 + .012, 0, 0)) @ flip)] + [turn(plate("cheek", side, [], .012, m["teal"], .003), T((s, 0, 0)) @ flip) for s in (-w / 2, w / 2 - .012)]
    q += [B((.024, .024, .014), (x * (w / 2 - .022), y * (d / 2 - .030), .006), m["rubber"], .002) for x in (-1, 1) for y in (-1, 1)]
    # The roll of tape on top, between two arms.
    q += [C(.066, .050, (0, .036, h + .062), tape, axis="X", segs=64, bevel=.0008), C(.0385, .0504, (0, .036, h + .062), core, axis="X", segs=48), C(.0345, .0508, (0, .036, h + .062), m["rubber"], axis="X", segs=48), C(.012, .092, (0, .036, h + .062), m["steel"], axis="X", segs=28, bevel=.001)]
    q += [turn(slab(.034, .094, .008, .015, m["black"], -.004, .0012), T((s * .040, .036, h + .034)) @ R(math.pi / 2, 4, "Y") @ R(math.pi / 2, 4, "Z")) for s in (-1, 1)]
    # Its end runs over a roller at the front edge and is cut there.
    q += [C(.0095, .066, (0, -d / 2 + .046, h + .010), m["steel"], axis="X", segs=28, bevel=.001)] + [B((.006, .020, .026), (s * .036, -d / 2 + .048, h + .006), m["black"], .0015) for s in (-1, 1)]
    a, b = Vector((0, .036 - .062, h + .038)), Vector((0, -d / 2 + .037, h + .0125)); q.append(B((.049, (b - a).length, .0004), tuple((a + b) / 2), tape, 0, rot=R(math.atan2(a.z - b.z, a.y - b.y), 4, "X")))
    q += [B((.049, .0004, .024), (0, -d / 2 + .0355, h - .002), tape, 0)] + [turn(plate("saw", [(-.030 + i * .003, .0014 if i % 2 else 0) for i in range(21)] + [(.030, .008), (-.030, .008)], [], .0008, m["steel"]), T((0, -d / 2 + .033, h - .016)) @ R(math.pi / 2, 4, "X") @ R(math.pi, 4, "Z"))]
    # The slanted front: screen, buttons, and the slot with a label.
    slope = math.atan2(h - .072, .040); M = T((0, -d / 2 + .020, .062 + (h - .072) / 2)) @ R(slope, 4, "X")
    f = [slab(.064, .034, .0020, .004, m["port"] if "port" in m else m["rubber"], .0005, .0004), B((.052, .024, .0004), (0, 0, .0024), material("LcdTeal", (.10, .42, .38), .2, emit=.6), 0)] + [slab(.013, .013, .0040, .005, m[k], .0002, .0008) for k in ("glow", "satin")]
    for o, x in zip(f[2:], (.056, .076)): o.location = (x, 0, 0)
    t = text("t", "SEAL + LABEL", .0070, (-.066, 0, .0006), m["white"], extrude=.00010); f.append(t)
    for o in f: apply(o)
    q += [turn(o, M) for o in f] + [B((.112, .0020, .008), (0, -d / 2 - .0004, .046), m["port"] if "port" in m else m["rubber"], .0004), B((.100, .0004, .036), (0, -d / 2 - .0052, .031), paper, 0, rot=R(math.radians(-14), 4, "X"))]
    q += [B((.062 - i * .012, .0002, .0030), (-.014 - i * .006, -d / 2 - .0058 - i * .0016, .0390 - i * .0066), m["rubber"], 0, rot=R(math.radians(-14), 4, "X")) for i in range(3)]
    return join("BoxSealer", q)


JOBS = [("Props", power_driver), ("Props", board_tester), ("Props", tester_screen), ("Props", service_drive), ("Furniture", table_scanner), ("Props", box_sealer)]
