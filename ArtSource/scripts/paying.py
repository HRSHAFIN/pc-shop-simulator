"""Things for paying: the receipt printer, a bank card and a banknote. Fronts face -Y; metres."""
from gear import *


def inset(pts, d):
    """Moves the edges of a convex outline inwards: a bevelled plate grows by its bevel."""
    out, n = [], len(pts); s = 1 if sum(pts[i][0] * pts[(i + 1) % n][1] - pts[(i + 1) % n][0] * pts[i][1] for i in range(n)) > 0 else -1
    for i in range(n):
        (ax, ay), (bx, by), (cx, cy) = pts[i - 1], pts[i], pts[(i + 1) % n]; u = Vector((bx - ax, by - ay)).normalized(); v = Vector((cx - bx, cy - by)).normalized()
        p, q = Vector((-u.y, u.x)) * s, Vector((-v.y, v.x)) * s; k = d / (1 + p.dot(q)); out.append((bx + (p.x + q.x) * k, by + (p.y + q.y) * k))
    return out


def receipt_printer(w=.146):
    """The paper comes out of the slot at (0, -.044, .1285); the strip itself is drawn by the game."""
    m = G(); black = material("BlackPlastic", (.016, .016, .018), .45); steel = material("SteelBrushed", (.6, .6, .6), .35, 1.0); led = material("TealGlow", hex_rgb("18A999"), .4, emit=2.0)
    side = [(-.0975, .004), (-.0975, .060), (-.070, .118), (-.050, .128), (.078, .128), (.0975, .108), (.0975, .004)]
    body = plate("body", inset(side, .0035), [], w, black, .0035); q = [turn(body, Matrix(((0, 0, 1, -w / 2), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))))]
    q += [B((.086, .0085, .0012), (0, -.0430, .1281), m["port"]), B((.090, .0022, .0034), (0, -.0488, .1290), steel, .0002)] + [B((.0026, .0009, .0026), (-.0430 + i * .0859 / 25, -.0488, .1306), steel, 0, rot=R(math.pi / 4, 4, "Y")) for i in range(26)]
    q += [B((w - .0066, .0011, .0010), (0, -.030, .1279), m["port"])] + [B((.0010, .0011, .0485), (s * w / 2, -.030, .1000), m["port"]) for s in (-1, 1)] + [B((.0010, .105, .0011), (s * w / 2, .0225, .0760), m["port"]) for s in (-1, 1)]
    q.append(B((.0026, .024, .011), (w / 2 + .0004, .020, .094), m["soft"], .001))
    # The slanted front: light, button, name.
    M = T((0, -.0838, .0890)) @ R(math.atan2(.058, .0275), 4, "X")
    f = [C(.0020, .0010, (-.050, .010, .0004), led, segs=20), C(.0062, .0016, (.050, .010, .0004), m["soft"], segs=32, bevel=.0005), text("t", "HALDEN", .0066, (0, .011, .0003), m["satin"], extrude=.00006), text("t", "TP 80", .0046, (0, .003, .0003), m["satin"], extrude=.00006, weight="Medium"), text("t", "FEED", .0026, (.050, .0000, .0003), m["satin"], extrude=.00004, weight="Medium")]
    for o in f: apply(o)
    q += [turn(o, M) for o in f] + [B((.016, .016, .004), (x * .055, y * .080, .002), m["rubber"], .001) for x in (-1, 1) for y in (-1, 1)]
    return join("ReceiptPrinter", q)


def bank_card():
    """Lies flat in the x-y plane, front up. The game gives it a colour."""
    m = G(); r = .0032; w, h = .0856, .0540; n = 6
    pts = [(cx + r * math.cos(a), cy + r * math.sin(a)) for cx, cy, a0 in ((w / 2 - r, h / 2 - r, 0), (-w / 2 + r, h / 2 - r, 90), (-w / 2 + r, -h / 2 + r, 180), (w / 2 - r, -h / 2 + r, 270)) for a in (math.radians(a0 + 90 * i / n) for i in range(n + 1))]
    q = [plate("c", pts, [], .0009, material("CardFace", (.05, .25, .30), .35, coat=.3), .0001), B((.0125, .0095, .0002), (-.024, .006, .0010), m["gold"] if "gold" in m else material("GoldPlate", (.75, .55, .2), .3, 1), .0001)]
    q += [text("t", "4417 0000 0000 0000", .0058, (.002, -.0095, .00095), m["white"], extrude=.00004, weight="Medium"), text("t", "GOOD THRU 09/31", .0026, (.012, -.0168, .00095), m["white"], extrude=.00004, weight="Medium"), text("t", "bank", .0080, (.028, .0190, .00095), m["white"], extrude=.00004), B((w, .0110, .0001), (0, .015, -.00005), m["port"])]
    return join("BankCard", q)


def note():
    """A banknote that hangs down a little at its end."""
    q = []; w, d = .150, .066; bm = bmesh.new(); n = 14; face = material("NoteFace", (.30, .46, .34), .8)
    bend = lambda t: -.020 * t * t; rows = [[bm.verts.new((-w / 2 + w * i / n, s * d / 2, bend(i / n))) for s in (-1, 1)] for i in range(n + 1)]
    for i in range(n): bm.faces.new((rows[i][0], rows[i + 1][0], rows[i + 1][1], rows[i][1]))
    me = bpy.data.meshes.new("n"); bm.to_mesh(me); me.materials.append(face); a = bpy.data.objects.new("n", me); bpy.context.collection.objects.link(a)
    b = a.copy(); b.data = a.data.copy(); b.data.flip_normals(); b.data.transform(T((0, 0, -.0004))); bpy.context.collection.objects.link(b); q = [a, b]
    pale = material("NotePale", (.62, .74, .64), .8)
    for i in range(3): x = -.045 + i * .045; t = (x + w / 2) / w; q.append(turn(C(.013 if i == 1 else .0085, .0002, (0, 0, 0), pale, segs=28), T((x, 0, bend(t) + .0004)) @ R(math.atan(.040 * t / w), 4, "Y")))
    for o in q[:2]: shade(o, 60)
    return join("Note", q)


JOBS = [("Props", receipt_printer), ("Props", bank_card), ("Props", note)]
