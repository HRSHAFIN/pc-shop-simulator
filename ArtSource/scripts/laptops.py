"""Laptops that can be taken apart, and the spare parts for them.
Everything is modelled lying flat: x to the right, y away from the person working on it, z up. Parts, the opened underside and the bottom
cover are then turned so that "up" points to the builder, like every other PC part (see parts.py). The same numbers live in Game/Code/View/LaptopLayout.cs."""
import random
from gear import *

LAPTOPS = [p for p in PRODUCTS.values() if p["Category"] == "laptop"]
SPARES = [p for p in PRODUCTS.values() if p["Category"] == "mobile"]
OUT = R(math.pi / 2, 4, "X")
LID = .0062          # thickness of the lid
COVER = .0018        # thickness of the bottom cover
KEY_U = .01905 * .86  # key spacing of a laptop that is 34 cm wide
CPU = (-.012, -.054)  # from the middle of the hinge side
FAN = (-.084, -.002)  # from the processor


def dims(p):
    inch = p["Spec"]["Inches"]; h = inch * .0254 / math.hypot(1.6, 1); w = h * 1.6
    return w + .014, h + .024, .021 if p["Look"]["Style"] == 1 else .0145, w, h


def skin(p):
    m = G()
    if p["Look"]["Style"] == 1: return m["dark"]
    return material("SlateAlu", (.16, .20, .25), .34, .9, grain=.05) if p["Id"].endswith("l5") else m["alum"]


def carve(o, size, loc, mat):
    """Cuts a box out of an object; the new faces get the given material."""
    c = B(size, loc, mat); b = o.modifiers.new("cut", "BOOLEAN"); b.operation = "DIFFERENCE"; b.object = c; b.solver = "EXACT"
    if hasattr(b, "material_mode"): b.material_mode = "TRANSFER"
    bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    o.modifiers.clear(); old = o.data; o.data = me; bpy.data.objects.remove(c); shade(o, 30); return o


def rim(W, D): return [(-W / 2, -D / 2), (W / 2, -D / 2), (W / 2, D / 2), (-W / 2, D / 2)]


def deck(p):
    """The laptop itself, standing open, without lid, keyboard and bottom cover. Origin: middle of the footprint on the table."""
    m = G(); W, D, H, w, h = dims(p); game = p["Look"]["Style"] == 1; body = skin(p); glow = accent(p, True); s = W / .34; well = material("WellBlack", (.014, .015, .016), .6)
    _, (cols, rows) = layout("tkl"); kw, kh = cols * KEY_U * s, rows * KEY_U * s
    o = plate("base", rim(W, D), [], H - .003 - COVER, body, .0026, z=.003 + COVER); carve(o, (kw + .008, kh + .008, .0084), (0, .040, H), well); q = [o]; z = H - .0042
    q += [B((.052, .008, .0012), (-.02, .040 - kh * .30, z + .0006), m["port"], .0002), B((.040, .0030, .0014), (-.02, .040 - kh * .30 + .004, z + .0007), m["white"], .0002), B((.036, .020, .0003), (-.02, .040 - kh * .30 + .016, z + .0010), material("Ribbon", (.62, .34, .12), .45))]
    for x in (-.42, -.14, .14, .42):
        for y in (-.40, .40): q += [C(.0028, .0014, (x * kw, .040 + y * kh, z + .0007), m["brass"], segs=16), C(.0013, .0016, (x * kw, .040 + y * kh, z + .0008), m["port"], segs=12)]
    q += [B((kw * .94, .0025, .0010), (0, .040 + y * kh, z + .0005), m["satin"]) for y in (-.12, .14)]
    q += [B((.1262, .0772, .0001), (0, -D / 2 + .046, H + .00005), m["port"]), B((.125, .076, .0001), (0, -D / 2 + .046, H + .00012), m["satin"] if game else material("PadAlu", (.46, .47, .48), .25, .9))]
    q += [B((.0150, .0062, .0007), (W / 2 - .024, D / 2 - .013, H + .0002), m["satin"], .0003), B((.0040, .0008, .0008), (W / 2 - .024, D / 2 - .013, H + .0004), material("PowerLight", (.9, .95, 1), .4, emit=.8))]
    for i in range(34): q.append(B((.0018, .0018, .0002), (-W * .30 + i * W * .60 / 33 * .82, D / 2 - .0125, H + .0001), m["port"]))
    for i in range(2): q.append(B((.0022, .0012, .0004), (-W / 2 + .030 + i * .006, -D / 2 + .006, H + .0001), material("PowerLight", (.9, .95, 1), .4, emit=.8)))
    for k in (-1, 1): q.append(C(.0042, .040, (k * W * .32, D / 2 - .002, H - .001), m["port"], "X", 20, .0006))
    if game: q += [B((W - .06, .0014, .0024), (0, -D / 2 - .0003, H * .45), glow)] + [B((.0014, .010, .006), (k * W / 2, D * .15 + i * .014, H * .6), m["port"]) for k in (-1, 1) for i in range(5)]
    q += [B((.0012, .0135, .0044), (k * W / 2, -.02 + i * .022, H * .58), m["port"]) for k in (-1, 1) for i in range(2)]
    return named(p["Id"] + "_deck", q)


def lid(p):
    """The lid without its screen, lying on its back. Origin: middle of the hinge, y towards the upper edge."""
    m = G(); W, D, H, w, h = dims(p); body = skin(p); L = D - .006; c = L - (L - h) * .35 - h / 2; k = p["Spec"]["Inches"] / 15; well = material("WellBlack", (.014, .015, .016), .6)
    o = plate("lid", [(-W / 2, 0), (W / 2, 0), (W / 2, L), (-W / 2, L)], [], LID, body, .0022); carve(o, (w + .008, h + .0075, .0060), (0, c, LID), well); q = [o]
    a, b = (w + .0072) / 2, (h + .0068) / 2
    q.append(sheet((-W / 2 + .0032, W / 2 - .0032), (.0032, L - .0032), [(-a, a, c - b, c + b)], .0005, m["port"], "z", LID - .0001))
    for s in (-1, 1): q += [B((.0070, h * .93, .0007), (s * (w / 2 - .010), c, LID - .0025), m["steel"], .0002)] + [C(.0018, .0012, (s * (w / 2 - .010), c + y * h, LID - .0020), m["brass"], segs=12) for y in (-.42, 0, .42)]
    q += [B((.030, .0065, .0016), (.030, c - h * .36, LID - .0022), m["port"], .0003), rtube([(.030, c - h * .36, LID - .0018), (.055, c - h * .43, LID - .0018), (W * .30, c - h * .47, LID - .0020)], .0011, m["pvc"])]
    q += [C(.0016, .0003, (0, L - (L - c - h / 2) * .45, LID + .0004), material("Lens", (.03, .04, .07), .08), segs=20), C(.0028, .0002, (0, L - (L - c - h / 2) * .45, LID + .0003), m["satin"], segs=24)]
    q.append(turn(text("n", p["Brand"].upper(), .0055, (0, 0, 0), m["satin"], extrude=.0001), T((0, .0075, LID + .0005))))
    q.append(turn(text("l", p["Brand"].upper(), .0125, (0, 0, 0), m["satin"], extrude=.0001), T((0, L * .52, -.0001)) @ R(math.pi, 4, "Y") @ R(math.pi, 4, "Z")))
    return named(p["Id"] + "_lid", q)


def cover(p):
    """The bottom cover, seen from outside."""
    m = G(); W, D, H, w, h = dims(p); body = skin(p); q = [plate("c", rim(W, D), [], COVER, body, .0006)]; top = COVER; fx, fy = CPU[0] + FAN[0], D / 2 + CPU[1] + FAN[1]
    for r in range(4):
        for i in range(13): q.append(B((.0022, .0095, .0002), (fx + (i - 6) * .0042, fy - .022 + r * .0135, top), m["port"], .0))
    for i in range(30): q.append(B((.0032, .0050, .0002), (.022 + i * .0052 * W / .34 * .85, D / 2 - .030, top), m["port"], .0))
    q += [B((W * .72, .0080, .0032), (0, D / 2 - .012, top + .0014), m["rubber"], .0009, 2)] + [B((W * .16, .0080, .0032), (s * W * .30, -D / 2 + .012, top + .0014), m["rubber"], .0009, 2) for s in (-1, 1)]
    for x in (-.455, 0, .455):
        for y in (-.44, .10, .45):
            if x == 0 and y < .2: continue
            q += [C(.0033, .0005, (x * W, y * D, top), m["satin"], segs=20, bevel=.0001), C(.0014, .0007, (x * W, y * D, top), m["port"], segs=6)]
    q += [text("t", p["Brand"].upper() + "  " + p["Model"], .0062, (.055, -D * .18, top), m["satin"] if p["Look"]["Style"] else m["chip"], extrude=.0001), text("t", "19.5 V   3.3 A      made for being repaired", .0034, (.055, -D * .18 - .0085, top), m["satin"] if p["Look"]["Style"] else m["chip"], extrude=.0001, weight="Medium")]
    q += [B((.046, .018, .0002), (-.075, -D * .20, top + .0001), m["white"])] + [B((.0004 + .0005 * (i * 7 % 3), .0070, .0001), (-.094 + i * .00125, -D * .20 + .003, top + .0002), m["chip"]) for i in range(30)] + [text("t", "SN 4T" + str(7313 + len(p["Id"]) * 41) + "-" + str(p["Spec"]["Inches"]), .0036, (-.075, -D * .20 - .0050, top + .0002), m["chip"], extrude=.00003, weight="Medium")]
    return named(p["Id"] + "_panel", q, OUT)


def inside(p):
    """Turned over with the cover off: what one sees before anything is taken out except the parts that can be changed."""
    m = G(); W, D, H, w, h = dims(p); body = skin(p); rnd = random.Random(p["Id"]); top = D / 2; z0 = LID - .0010; zt = z0 + H - .003 - COVER; zf = zt - .0082; zb = zt - .0066
    mag = material("Magnesium", (.10, .105, .11), .55, .55, grain=.10); q = [plate("lid", rim(W, D - .004), [], LID, body, .0022)]
    tub = plate("tub", rim(W, D), [], H - .003 - COVER, body, .0014, z=z0); carve(tub, (W - .0090, D - .0100, .02), (0, 0, zf + .01), mag); q.append(tub)
    # Posts for the screws of the cover, ribs on the floor.
    for x in (-.455, 0, .455):
        for y in (-.44, .45) if x else (.45,): q += [C(.0036, zt - zf - .0004, (x * W, y * D, (zt + zf) / 2), mag, segs=20), C(.0019, .0006, (x * W, y * D, zt - .0002), m["brass"], segs=14), C(.0010, .0008, (x * W, y * D, zt - .0002), m["port"], segs=10)]
    q += [B((W - .012, .0012, .0022), (0, -top + y, zf + .0011), mag) for y in (.0075, .0865)] + [B((.0012, .070, .0016), (x, -top + .047, zf + .0008), mag) for x in (-.079, 0, .079)]
    # The board with a notch for the fan.
    cx, cy = CPU[0], top + CPU[1]; fx, fy = cx + FAN[0], cy + FAN[1]; l, r, lo, hi = -W / 2 + .0085, W / 2 - .0085, -top + .0885, top - .0125; nl, nr, nb = fx - .0325, fx + .0325, fy - .0320
    pts = [(l, lo), (r, lo), (r, hi), (nr, hi), (nr, nb), (nl, nb), (nl, hi), (l, hi)]
    q.append(world_uv(plate("pcb", pts, [], .0010, m["pcbtex"], .0001, z=zb - .0010)))
    b = lambda sx, sy, sz, x, y, mat, bev=.0002, dz=0.0: q.append(B((sx, sy, sz), (x, y, zb + sz / 2 + dz), mat, bev))
    # Processor: green package, bare silicon, four posts.
    b(.034, .028, .0011, cx, cy, material("Package", (.02, .085, .05), .4, coat=.2)); b(.0135, .0105, .0008, cx, cy, material("Silicon", (.30, .32, .37), .10, .95), .0001, .0011); b(.0055, .0065, .0006, cx + .0125, cy - .004, material("Silicon", (.30, .32, .37), .10, .95), .0001, .0011)
    for sx in (-1, 1):
        for sy in (-1, 1): q += [C(.0030, .0022, (cx + sx * .0205, cy + sy * .0175, zb + .0011), m["brass"], segs=18), C(.0014, .0024, (cx + sx * .0205, cy + sy * .0175, zb + .0012), m["port"], segs=12)]
    for i in range(5): b(.0066, .0066, .0030, cx + .031, cy + .018 - i * .0088, m["chip"], .0007); b(.0050, .0042, .0009, cx + .0385 - .0005 * i, cy + .018 - i * .0088, m["chip"], .0001)
    # Memory slots: the long edge towards the builder plugs in, clips hold both short sides.
    for y in (top - .038, top - .073):
        b(.0720, .0062, .0044, .074, y - .0172, m["slot"], .0005); b(.0660, .0006, .0003, .074, y - .0142, m["gold"], 0, .0022)
        for s in (-1, 1): b(.0016, .0270, .0030, .074 + s * .0366, y - .002, m["steel"], .0003); b(.0040, .0030, .0034, .074 + s * .0360, y + .0110, m["steel"], .0004)
        q.append(text("t", "RAM", .0034, (.074, y + .002, zb + .00005), m["white"], extrude=.00002, weight="Medium"))
    # Slot for the drive.
    y = top - .1035; b(.0066, .0225, .0040, .068 - .0425, y, m["slot"], .0004); q += [C(.0028, .0024, (.068 + .0405, y, zb + .0012), m["brass"], segs=18), text("t", "SSD", .0040, (.068, y, zb + .00005), m["white"], extrude=.00002, weight="Medium")]
    # Sockets: battery, fan, screen.
    b(.0150, .0052, .0030, -.050, -top + .0945, m["slot"], .0004); b(.0072, .0042, .0026, -.046, top - .0915, m["white"], .0003); b(.0190, .0044, .0022, .022, top - .0175, m["slot"], .0003)
    q += [text("t", s, .0026, (x, y, zb + .00005), m["white"], extrude=.00002, weight="Medium") for s, x, y in (("BATTERY", -.050, -top + .0998), ("FAN", -.036, top - .0915), ("LCD", .022, top - .0222))]
    # Radio card with its two aerial wires.
    rx, ry = l + .024, (lo + nb) / 2 + .002; b(.024, .019, .0010, rx, ry, m["pcb"]); b(.0190, .0140, .0014, rx + .001, ry, m["steel"], .0002, .0010); q.append(text("t", "Wi-Fi 6", .0030, (rx + .001, ry, zb + .00245), m["chip"], extrude=.00002, weight="Medium"))
    for i, c in enumerate((m["pvc"], m["pale"])): q += [C(.0011, .0016, (rx - .006 + i * .008, ry + .0078, zb + .0018), m["gold"], segs=12), rtube([(rx - .006 + i * .008, ry + .0078, zb + .0026), (l + .006 + i * .003, ry + .020, zb + .0018), (l + .004 + i * .003, top - .045, zb + .0012), (l + .010 + i * .004, top - .012, zb + .0012)], .00055, c)]
    # Small parts everywhere.
    taken = [(nl - .002, nr + .002, nb - .002, hi), (cx - .026, cx + .046, cy - .024, cy + .024), (.034, .114, top - .098, top - .016), (.018, .114, top - .117, top - .091), (rx - .014, rx + .014, ry - .012, ry + .012), (-.062, -.036, -top + .090, -top + .103), (-.054, -.026, top - .096, top - .087), (.008, .036, top - .025, top - .0125)]
    free = lambda x, y, g: not any(a - g < x < b_ + g and c - g < y < d + g for a, b_, c, d in taken)
    for sx, sy, sz, n, mat in ((.0110, .0110, .0011, 3, "chip"), (.0070, .0055, .0010, 7, "chip"), (.0042, .0042, .0009, 14, "chip"), (.0032, .0026, .0018, 14, "alu"), (.0016, .0009, .0008, 130, "alu"), (.0010, .0017, .0007, 90, "chip"), (.0022, .0014, .0010, 40, "brass")):
        for _ in range(n):
            for _t in range(40):
                x, y = rnd.uniform(l + .004, r - .004), rnd.uniform(lo + .004, hi - .004); g = max(sx, sy) / 2
                if free(x, y, g + .0006): b(sx, sy, sz, x, y, m[mat], .0001 if sx > .003 else 0); taken.append((x - sx / 2, x + sx / 2, y - sy / 2, y + sy / 2)) if sx > .003 else None; break
    # Connectors along both sides, speakers, hinges.
    for s in (-1, 1):
        for i, (sy, sz) in enumerate(((.0145, .0062), (.0150, .0050), (.0092, .0036))): q.append(B((.0130, sy, sz), (s * (W / 2 - .0105), .022 - i * .0215 + (.004 if s > 0 else 0), zb + sz / 2 - .0008), m["steel"], .0003))
        sw = (W - .012 - .240) / 2; q += [B((sw - .003, .060, .0058), (s * (W / 2 - .006 - sw / 2), -top + .044, zf + .0029), m["soft"], .0012, 2), B((sw * .55, .034, .0003), (s * (W / 2 - .006 - sw / 2), -top + .044, zf + .0059), m["port"], .0)]
        q += [B((.034, .0100, .0026), (s * W * .32, top - .0100, zt - .0030), m["steel"], .0006, 2)] + [C(.0022, .0010, (s * W * .32 + d, top - .0100, zt - .0012), m["silver"], segs=16, bevel=.0002) for d in (-.011, 0, .011)]
        q.append(rtube([(s * (W / 2 - .010), -top + .076, zf + .0030), (s * (W / 2 - .016), -top + .086, zf + .0036), (s * .055, -top + .0866, zf + .0036)], .0007, m["pvc"]))
    q += [B((.030, .0110, .0002), (-.105, lo + .008, zb + .0001), m["white"]), text("t", p["Model"].upper() + "  REV B", .0030, (-.105, lo + .0095, zb + .0002), m["chip"], extrude=.00002), text("t", "mainboard, processor soldered", .0019, (-.105, lo + .0055, zb + .0002), m["chip"], extrude=.00002, weight="Medium")]
    return named(p["Id"] + "_under", q, OUT)


def named(name, q, M=None):
    o = join(name, q); return turn(o, M) if M else o


# ---- spare parts: origin on the surface they are mounted on

def sodimm(p):
    """One stick lying in its slot, contacts towards the builder."""
    m = PM(); green = material("PCBLaptop", (.010, .045, .034), .42, coat=.3); q = [B((.0696, .0300, .0011), (0, 0, .0022), green, .0001)]; zt = .00275
    for i in range(66):
        x = -.0330 + i * .0660 / 65
        if abs(x + .006) > .0016: q.append(B((.00062, .0025, .0001), (x, -.0135, zt), m["gold"]))
    q += [B((.0100, .0125, .0010), (-.0262 + i * .0175, .0012, zt + .0005), m["chip"], .0002) for i in range(4)] + [B((.0011, .0006, .0005), (-.031 + i * .0027, -.0098, zt + .0002), m["alu"]) for i in range(24)]
    big = f'{p["Spec"]["SizeGb"] // p["Spec"]["Sticks"]} GB'
    q += [B((.052, .0130, .0001), (0, .0014, zt + .00108), m["white"]), B((.0045, .0130, .00012), (-.0240, .0014, zt + .00108), accent(p)), text("t", "NYVANE", .0040, (.004, .0046, zt + .00115), m["chip"], extrude=.00002), text("t", big + "  DDR5", .0040, (.004, .0000, zt + .00115), m["chip"], extrude=.00002, weight="Medium"), text("t", "SO-DIMM 5600", .0026, (.004, -.0036, zt + .00115), m["chip"], extrude=.00002, weight="Medium")]
    return named(p["Id"], q, OUT)


def battery(p):
    m = PM(); wrap = material("BatteryWrap", (.016, .017, .019), .32, coat=.25); acc = accent(p); q = [B((.2350, .0720, .0012), (0, 0, .0006), m["shroud"], .0004)]
    q += [B((.0762, .0660, .0056), (x, -.0020, .0036), wrap, .0016, 3) for x in (-.0778, 0, .0778)] + [B((.2300, .0070, .0036), (0, .0325, .0028), m["shroud2"], .0006)]
    q += [B((.0100, .0090, .0014), (sx * .1130, sy * .0310, .0010), m["shroud"], .0004) for sx in (-1, 1) for sy in (-1, 1)]
    z = .0065; q += [B((.150, .044, .0001), (-.012, -.004, z), m["white"]), B((.0110, .044, .00012), (-.0815, -.004, z), acc), text("t", "HALDEN", .0100, (-.040, .0095, z + .0001), m["chip"], extrude=.00002), text("t", "CELL 60", .0070, (-.040, .0005, z + .0001), m["chip"], extrude=.00002, weight="Medium"), text("t", "11.4 V   60 Wh   lithium-ion", .0042, (-.034, -.0085, z + .0001), m["chip"], extrude=.00002, weight="Medium")]
    q += [text("t", "Do not open, bend or heat.", .0032, (.036, .0110, z + .0001), m["chip"], extrude=.00002, weight="Medium"), text("t", "Recycle it when it is swollen.", .0032, (.036, .0050, z + .0001), m["chip"], extrude=.00002, weight="Medium"), text("t", "!", .0130, (.036, -.0090, z + .0001), acc, extrude=.00002)]
    tri = plate("tri", [(-.010, 0), (.010, 0), (0, .0172)], [], .0001, m["chip"]); q.append(turn(tri, T((.036, -.0205, z))))
    return named(p["Id"], q, OUT)


def pane(p):
    """The screen of a 15 inch laptop; the others are scaled from it."""
    m = PM(); h = 15 * .0254 / math.hypot(1.6, 1); w = h * 1.6; glass = material("ScreenOff", (.010, .011, .013), .10, coat=.2); q = [B((w + .0060, h + .0060, .0022), (0, 0, .0011), m["steel"], .0002), B((w + .0060, h + .0060, .0007), (0, 0, .0025), glass, .0001)]
    q += [B((w * .62, .0085, .0012), (0, -h / 2 + .012, -.0004), m["pcb"]), B((.030, .0055, .0014), (.030, -h / 2 + .012, -.0008), m["port"], .0002)]
    return named(p["Id"], q, OUT)


def keys(p):
    m = G(); caps, kw, kh = keycaps("tkl", picture("Keys_laptop", "keys_laptop.png", .5), .0016, .0004, .0010, KEY_U, False)
    q = [B((kw + .0060, kh + .0060, .0016), (0, 0, .0008), m["port"], .0003), turn(caps, T((0, 0, .0017)))]
    return named(p["Id"], q, OUT)


def slim(p):
    """Fan, heat pipe and copper plate. Origin: middle of the processor on the board surface."""
    m = PM(); fx, fy = FAN; acc = accent(p); steel = material("FanSheet", (.10, .105, .11), .38, .8, grain=.05); q = [B((.034, .030, .0022), (0, 0, .0030), m["copper"], .0004)]
    for s in (-1, 1): q.append(B((.0590, .0062, .0009), (0, 0, .0044), m["steel"], .0002, rot=R(s * math.atan2(.0175, .0205), 4, "Z")))
    for sx in (-1, 1):
        for sy in (-1, 1): q.append(C(.0036, .0010, (sx * .0205, sy * .0175, .0044), m["steel"], segs=20, bevel=.0002))
    # A flattened pipe over the plate to the fins at the back.
    pipe = tube("hp", [(.0130, -.004, 0), (-.022, -.001, 0), (-.046, .022, 0), (-.062, .0315, 0), (fx - .030, .0325, 0)], .0036, m["copper"], 10); pipe.data.transform(Matrix.Diagonal((1, 1, .55, 1))); q.append(turn(pipe, T((0, 0, .0050))))
    q += [B((.0006, .0105, .0062), (fx - .029 + i * .0019, .0325, .0004), m["alu"]) for i in range(32)] + [B((.0610, .0108, .0005), (fx + .0005, .0325, -.0029), m["alu"])]
    # The blower.
    zc = .0004; hole = .0205; q.append(turn(plate("f", [(-.0295, -.0270), (.0240, -.0270), (.0295, -.0215), (.0295, .0270), (-.0295, .0270)], [(0, 0, hole)], .0008, steel, .0002, z=0), T((fx, fy, zc + .0026)))); q.append(B((.0590, .0540, .0006), (fx, fy, zc - .0032), steel, .0002))
    q += [B((.0008, .0540, .0062), (fx + s * .0291, fy, zc - .0002), steel) for s in (-1, 1)] + [B((.0590, .0008, .0062), (fx, fy - .0266, zc - .0002), steel)]
    for i in range(37): q.append(turn(B((.0098, .0007, .0044), (.0162, 0, 0), m["blade"]), T((fx, fy, zc)) @ R(2 * math.pi * i / 37, 4, "Z") @ T((.0002, 0, 0)) @ R(.18, 4, "Z")))
    q += [C(.0118, .0046, (fx, fy, zc), m["blade"], segs=40, bevel=.0004), C(.0098, .0002, (fx, fy, zc + .0024), m["white"], segs=32), text("t", "FROSTHOLM", .0024, (fx, fy + .0028, zc + .0026), m["chip"], extrude=.00002), text("t", "RIME SLIM", .0020, (fx, fy - .0004, zc + .0026), m["chip"], extrude=.00002, weight="Medium"), B((.0100, .0010, .00005), (fx, fy - .0036, zc + .00255), acc)]
    return named(p["Id"], q, OUT)


def charger():
    """The power brick that lies behind a laptop on the bench. The leads are drawn by the game."""
    m = G(); q = [B((.108, .048, .028), (0, 0, .0150), m["soft"], .0075, 4), B((.070, .030, .0001), (-.006, 0, .02905), m["port"])] + [B((.012, .008, .002), (x, y, .001), m["rubber"], .0005) for x in (-.040, .040) for y in (-.014, .014)]
    q += [text("t", "HALDEN", .0060, (-.006, .0080, .0291), m["satin"], extrude=.00002), text("t", "AC adapter  19.5 V  3.3 A  65 W", .0034, (-.006, -.0005, .0291), m["satin"], extrude=.00002, weight="Medium"), text("t", "Do not cover. Keep dry.", .0030, (-.006, -.0078, .0291), m["satin"], extrude=.00002, weight="Medium"), C(.0011, .0002, (.044, 0, .0291), material("PowerLight", (.9, .95, 1), .4, emit=.8), segs=16)]
    return named("charger", q)


SPARE = {"sodimm": sodimm, "battery": battery, "panel": pane, "keys": keys, "slim": slim}


def photo(p):
    k = p["Look"]["Kind"]; o = SPARE[k](p); lie = R(-math.pi / 2, 4, "X"); q = [turn(o, lie)]
    if k == "sodimm" and p["Spec"]["Sticks"] == 2: s = link_copy(o, "b", T((.012, .035, 0))); s.data = o.data.copy(); q.append(s)
    if k == "panel":
        h = 15 * .0254 / math.hypot(1.6, 1); s = screen(h * 1.6, h, picture("Screen_wall_dawn", "wall_dawn.jpg", .25, 1.1), R(-math.pi / 2, 4, "X") @ T((0, 0, 0))); lo = min(v.co.y for v in s.data.vertices); s.data.transform(T((0, -lo - h / 2, .0032))); q.append(s)
    return q, R(math.radians({"sodimm": 48, "battery": 52, "panel": 62, "keys": 40, "slim": 50}[k]), 4, "X") @ R(math.radians({"sodimm": -20, "battery": -16, "panel": -14, "keys": -18, "slim": -18}[k]), 4, "Z")


JOBS = [("Products", lambda p=p, f=f: f(p)) for p in LAPTOPS for f in (deck, lid, cover, inside)] + [("Products", lambda p=p: SPARE[p["Look"]["Kind"]](p)) for p in SPARES] + [("Props", charger)]
