"""Original product models. Real-world sizes follow public standards (PCIe, DIMM, M.2 2280, ATX)."""
import math
import bpy
from mathutils import Matrix
from shoplib import *


def hex_rgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


def mats():
    return dict(
        shroud=material("PlasticDark", (0.018, 0.019, 0.021), 0.42, grain=0.08),
        shroud2=material("PlasticGrey", (0.075, 0.08, 0.086), 0.36, 0.55, grain=0.06),
        blade=material("BladePlastic", (0.012, 0.012, 0.013), 0.3, coat=0.15),
        steel=material("Steel", (0.56, 0.57, 0.58), 0.32, 1.0, grain=0.08),
        alu=material("Aluminium", (0.72, 0.73, 0.74), 0.38, 1.0, grain=0.06),
        copper=material("Copper", (0.86, 0.42, 0.25), 0.22, 1.0),
        gold=material("Gold", (0.95, 0.66, 0.25), 0.25, 1.0),
        pcb=material("PCB", (0.010, 0.022, 0.020), 0.45, coat=0.4),
        port=material("PortBlack", (0.01, 0.01, 0.01), 0.55),
        chip=material("Chip", (0.02, 0.02, 0.022), 0.38),
        white=material("PrintWhite", (0.75, 0.76, 0.77), 0.5),
    )


def text(name, body, size, loc, mat, rot=(0, 0, 0), extrude=0.0002, align="CENTER", weight="Bold"):
    cu = bpy.data.curves.new(name, "FONT")
    cu.body, cu.size, cu.extrude = body, size, extrude
    cu.align_x, cu.align_y = align, "CENTER"
    cu.resolution_u = 3
    cu.font = bpy.data.fonts.load(os.path.join(ROOT, "ArtSource", "fonts", f"Barlow-{weight}.ttf"), check_existing=True)
    o = bpy.data.objects.new(name, cu)
    o.location, o.rotation_euler = loc, rot
    bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    mw = o.matrix_world.copy()
    bpy.data.objects.remove(o)
    me.transform(mw)
    me.materials.clear()
    me.materials.append(mat)
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return o


def build_gpu(brand="TESSELAX", accent="18A999", name="GPU_TX70"):
    """Triple-fan card, 304 x 130 mm, 2.5 slots. Fans face +Z, PCIe edge faces -Y, bracket at -X."""
    m = mats()
    acc = hex_rgb(accent)
    glow = material("Glow_" + accent, acc, 0.4, emit=1.6)
    paint = material("Accent_" + accent, acc, 0.35, 0.3, coat=0.3)
    L, H = 0.304, 0.130
    x0, x1, y0, y1 = -L / 2, L / 2, -H / 2, H / 2
    parts = []
    c = 0.014
    outline = [(x0 + 0.004, y0), (-0.055, y0), (-0.047, y0 + 0.006), (0.047, y0 + 0.006), (0.055, y0), (x1 - c, y0), (x1, y0 + c),
               (x1, y1 - c * 1.6), (x1 - c * 1.6, y1), (0.062, y1), (0.054, y1 - 0.005), (-0.054, y1 - 0.005), (-0.062, y1), (x0 + 0.004, y1)]
    fr = 0.0455
    fx = [-0.099, 0.0, 0.099]
    fy = 0.0005
    # Front shroud: two layered plates give a stepped, bolted-on look.
    parts.append(plate("face", outline, [(x, fy, fr + 0.0012) for x in fx], 0.010, m["shroud"], 0.0012, z=0.030))
    for x in fx:
        parts.append(plate("bezel", [(x + (fr + 0.0055) * math.cos(a), fy + (fr + 0.0055) * math.sin(a)) for a in [2 * math.pi * i / 72 for i in range(72)]],
                           [(x, fy, fr + 0.0014)], 0.0022, m["shroud2"], 0.0006, z=0.0398, res=18))
        parts.append(fan("fan", fr, 0.013, (x, fy, 0.0325), m["blade"], m["shroud"], m["shroud2"]))
        for k in range(3):  # Struts behind each fan
            a = 2 * math.pi * k / 3 + 0.5
            parts.append(box("strut", (fr, 0.005, 0.002), (x + fr / 2 * math.cos(a), fy + fr / 2 * math.sin(a), 0.0235), m["shroud"], 0.0004, 1,
                             Matrix.Rotation(a, 4, "Z")))
    # Diagonal accents between the fans.
    for sx in (-1, 1):
        for k, (w, mt) in enumerate(((0.0042, m["shroud2"]), (0.0016, glow))):
            for sy in (-1, 1):
                sk = Matrix.Rotation(-sx * sy * 0.55, 4, "Z")
                parts.append(box("acc", (w, 0.024, 0.0022), (sx * (0.0495 + (0.0055 if k else 0)), sy * 0.0465, 0.0405), mt, 0.0004, 1, sk))
    # Side walls of the shroud, open enough to show the fin stack.
    parts.append(box("top", (L - 0.05, 0.003, 0.012), (0, y1 - 0.0025, 0.0265), m["shroud"], 0.0008))
    parts.append(box("topband", (0.118, 0.0032, 0.0165), (0, y1 - 0.0012, 0.0265), m["shroud2"], 0.001))
    parts.append(text("logo", brand, 0.0105, (0, y1 + 0.0004, 0.0265), glow, (-math.pi / 2, math.pi, 0), 0.0003))
    parts.append(box("bot", (L - 0.05, 0.003, 0.010), (0, y0 + 0.0025, 0.0275), m["shroud"], 0.0008))
    parts.append(box("endcap", (0.004, H - 0.05, 0.022), (x1 - 0.003, 0, 0.0225), m["shroud"], 0.001))
    # Fin stack.
    pitch, fins = 0.00235, []
    n = int((L - 0.034) / pitch)
    fin = box("fin0", (0.0004, H - 0.013, 0.0235), (0, 0, 0), m["alu"])
    for i in range(n):
        x = x0 + 0.02 + i * pitch
        o = link_copy(fin, "fin", Matrix.Translation((x, 0, 0.0168)))
        o.data = fin.data.copy()
        fins.append(o)
    bpy.data.objects.remove(fin)
    parts += fins
    for y in (-0.044, -0.026, -0.008, 0.012, 0.030, 0.046):
        parts.append(cylinder("pipe", 0.003, L - 0.022, (0.002, y, 0.0125), m["copper"], "X", 16, 0.0008))
    # Board, backplate and memory.
    parts.append(box("pcb", (0.262, 0.112, 0.0016), (x0 + 0.135, -0.004, 0.002), m["pcb"]))
    slots = [(x1 - 0.036, -0.036 + i * 0.012, 0.0036) for i in range(7)]
    bp = [(x0 + 0.003, y0 + 0.010), (x1 - c, y0 + 0.010), (x1 - 0.001, y0 + 0.010 + c), (x1 - 0.001, y1 - c), (x1 - c, y1 - 0.001), (x0 + 0.003, y1 - 0.001)]
    parts.append(plate("backplate", bp, slots + [(x1 - 0.052, y, r) for _, y, r in slots] + [(x1 - 0.020, y, r) for _, y, r in slots], 0.0018, m["shroud2"], 0.0004, z=-0.0022, res=5))
    parts.append(text("backlogo", brand, 0.020, (-0.035, 0.012, -0.0024), m["white"], (math.pi, 0, math.pi), 0.0001))
    parts.append(box("backline", (0.150, 0.0014, 0.0004), (-0.035, -0.008, -0.0024), paint))
    for x in (-0.13, -0.075, 0.01, 0.085):
        for y in (-0.045, 0.052):
            parts.append(cylinder("screw", 0.0027, 0.0012, (x, y, -0.0027), m["steel"], segs=16, bevel=0.0004))
            parts.append(box("cross1", (0.0030, 0.0006, 0.0004), (x, y, -0.0033), m["port"]))
            parts.append(box("cross2", (0.0006, 0.0030, 0.0004), (x, y, -0.0033), m["port"]))
    # PCIe x16 edge connector: 82 contact positions at 1 mm, with the key notch after the first 11.
    ex = x0 + 0.052
    parts.append(box("edgeA", (0.0115, 0.011, 0.0016), (ex + 0.0055, y0 - 0.0005, 0.002), m["pcb"]))
    parts.append(box("edgeB", (0.0715, 0.011, 0.0016), (ex + 0.0495, y0 - 0.0005, 0.002), m["pcb"]))
    for i in range(82):
        if i in (11, 12):
            continue
        for z in (0.00285, 0.00115):
            parts.append(box("pin", (0.0007, 0.0055, 0.00006), (ex + 0.0008 + i * 0.001 * 1.02, y0 - 0.0029, z), m["gold"]))
    # Power connector.
    parts.append(box("pwr", (0.0195, 0.009, 0.0078), (0.052, y1 - 0.008, -0.0000 + 0.0065), m["port"], 0.0006))
    for i in range(6):
        for j in range(2):
            parts.append(box("pwrpin", (0.0018, 0.0004, 0.0018), (0.052 - 0.0075 + i * 0.003, y1 - 0.0034, 0.005 + j * 0.003), m["gold"]))
    # Bracket, 2.5 slots.
    bz = 0.020
    parts.append(box("bracket", (0.0011, 0.120, 0.0405), (x0 - 0.001, 0.001, bz), m["steel"], 0.0003, 1))
    parts.append(box("tab", (0.0115, 0.0011, 0.0405), (x0 - 0.006, y1 - 0.0035, bz), m["steel"], 0.0003, 1))
    for i, w in enumerate((0.0165, 0.0165, 0.0165, 0.0150)):
        y = -0.044 + i * 0.022
        parts.append(box("port", (0.0022, w, 0.0062), (x0 - 0.0012, y, 0.0068), m["alu"], 0.0006))
        parts.append(box("portin", (0.0026, w - 0.0024, 0.0040), (x0 - 0.0013, y, 0.0068), m["port"], 0.0005))
    for i in range(15):
        for j in range(2):
            parts.append(box("vent", (0.0016, 0.0042, 0.0115), (x0 - 0.0012, -0.047 + i * 0.0068, 0.0195 + j * 0.0140), m["port"], 0.0008, 1))
    return join(name, parts)


def build_ram(accent="D65A4A", name="RAM_Pace"):
    """DDR5 DIMM, 133.35 mm wide. Stands on its contacts; heat spreader faces +/-Y."""
    m = mats()
    acc = hex_rgb(accent)
    glow = material("Glow_" + accent, acc, 0.4, emit=1.6)
    W = 0.13335
    p = [box("pcb", (W, 0.0013, 0.031), (0, 0, 0.0155), m["pcb"])]
    for i in range(72):
        x = -W / 2 + 0.004 + i * (W - 0.008) / 71
        if abs(x - 0.003) < 0.0022:
            continue
        for s in (-1, 1):
            p.append(box("pin", (0.0011, 0.0001, 0.0032), (x, s * 0.00068, 0.0019), m["gold"]))
    for s in (-1, 1):
        rot = Matrix.Rotation(math.pi / 2, 4, "X")
        o = plate("spreader", [(-W / 2, 0.0065), (W / 2, 0.0065), (W / 2, 0.030), (W / 2 - 0.010, 0.037), (0.022, 0.037), (0.016, 0.034), (-0.016, 0.034), (-0.022, 0.037), (-W / 2 + 0.010, 0.037), (-W / 2, 0.030)],
                  [], 0.0022, m["shroud2"], 0.0004)
        o.data.transform(Matrix.Translation((0, (0.0031 if s > 0 else -0.0009), 0)) @ rot)
        p.append(o)
        for k in range(5):
            p.append(box("groove", (0.0016, 0.0004, 0.017), (s * (0.030 + k * 0.006), s * 0.0032, 0.0205), m["shroud"], 0.0001, 1, Matrix.Rotation(0.5, 4, "Y")))
        p.append(text("logo", "NYVANE", 0.0085, (-s * 0.020, s * 0.0032, 0.0205), m["white"], (math.pi / 2, 0, math.pi if s > 0 else 0), 0.0001))
    p.append(box("bar", (W - 0.022, 0.0044, 0.0042), (0, 0, 0.0365), glow, 0.0012, 3))
    return join(name, p)


def build_ssd(accent="3FA35B", name="SSD_Drift"):
    """M.2 2280 drive, lying flat with its label up."""
    m = mats()
    paint = material("Accent_" + accent, hex_rgb(accent), 0.35, 0.3, coat=0.3)
    p = [plate("pcb", [(-0.040, -0.011), (0.040, -0.011), (0.040, 0.011), (-0.040, 0.011)], [], 0.0008, m["pcb"], 0)]
    for x, w, d in ((-0.022, 0.0125, 0.0125), (-0.006, 0.010, 0.013), (0.011, 0.0135, 0.018), (0.028, 0.0135, 0.018)):
        p.append(box("chip", (w, d, 0.0013), (x, 0, 0.0014), m["chip"], 0.0002, 1))
    for i in range(22):
        s = 1 if i % 2 else -1
        p.append(box("smd", (0.0011, 0.0006, 0.0005), (-0.033 + (i // 2) * 0.0061, s * 0.0098, 0.00105), m["alu"]))
    for i in range(37):
        y = -0.0095 + i * 0.019 / 36
        if 28 <= i <= 31:
            continue
        p.append(box("pin", (0.0038, 0.00034, 0.00006), (-0.0379, y, 0.00083), m["gold"]))
    p.append(box("label", (0.049, 0.0195, 0.0002), (0.0105, 0, 0.0022), m["shroud"]))
    p.append(box("stripe", (0.0035, 0.0195, 0.00022), (-0.0157, 0, 0.0022), paint))
    p.append(text("logo", "BRACKWELL", 0.0062, (0.012, 0.0030, 0.0024), m["white"], extrude=0.00002))
    p.append(text("sub", "DRIFT  NVMe M.2 2280", 0.0031, (0.012, -0.0040, 0.0024), m["white"], extrude=0.00002, weight="Medium"))
    return join(name, p)


def build_psu(accent="D98A2B", name="PSU_Keel", title="KEEL 750"):
    """ATX power supply, 150 x 140 x 86 mm. Fan faces +Z, sockets face +Y."""
    m = mats()
    paint = material("Accent_" + accent, hex_rgb(accent), 0.35, 0.3, coat=0.3)
    W, D, H = 0.150, 0.140, 0.086
    p = [box("body", (W, D, H - 0.004), (0, 0, (H - 0.004) / 2), m["shroud"], 0.0015)]
    p.append(plate("lid", [(-W / 2, -D / 2), (W / 2, -D / 2), (W / 2, D / 2), (-W / 2, D / 2)], [(0, 0, 0.061)], 0.0022, m["shroud"], 0.0005, z=H - 0.0040, res=20))
    p.append(cylinder("well", 0.0605, 0.0004, (0, 0, H - 0.0038), m["port"], segs=64))
    p.append(fan("fan", 0.0585, 0.006, (0, 0, H - 0.0010 - 0.0045), m["blade"], m["shroud2"], m["shroud2"], 7))
    for r in (0.016, 0.0265, 0.037, 0.0475, 0.058):
        bpy.ops.mesh.primitive_torus_add(major_radius=r, minor_radius=0.0009, major_segments=64, minor_segments=8, location=(0, 0, H + 0.0006))
        t = bpy.context.object
        t.data.materials.append(m["steel"])
        shade(t, 60)
        p.append(t)
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2
        p.append(box("spoke", (0.044, 0.0018, 0.0014), (0.036 * math.cos(a), 0.036 * math.sin(a), H), m["steel"], 0.0004, 1, Matrix.Rotation(a, 4, "Z")))
        sx, sy = (1 if math.cos(a) > 0 else -1), (1 if math.sin(a) > 0 else -1)
        p.append(cylinder("screw", 0.0032, 0.0012, (sx * 0.067, sy * 0.062, H - 0.0012), m["steel"], segs=16, bevel=0.0004))
    p.append(cylinder("badge", 0.0155, 0.0014, (0, 0, H + 0.0008), m["shroud2"], bevel=0.0004))
    p.append(text("badge_t", "HALDEN", 0.0062, (0, 0, H + 0.0016), m["white"], extrude=0.0001))
    for s in (-1, 1):
        p.append(box("stripe", (0.0004, D * 0.9, 0.004), (s * W / 2, 0, 0.018), paint))
        p.append(text("side", title, 0.0185, (s * (W / 2 + 0.0001), 0, 0.045), m["white"], (math.pi / 2, 0, s * math.pi / 2), 0.0001))
    for r, zc in ((0, 0.056), (1, 0.028)):
        for i in range(5):
            x = -0.054 + i * 0.027
            p.append(box("sock", (0.0225, 0.003, 0.0125), (x, D / 2, zc), m["port"], 0.0008))
            for a in range(4):
                for b in range(2):
                    p.append(box("hole", (0.0034, 0.0006, 0.0034), (x - 0.0066 + a * 0.0044, D / 2 + 0.0015, zc - 0.0023 + b * 0.0046), m["shroud2"], 0.0004, 1))
    for i in range(17):
        for j in range(8):
            if i > 11 and j < 6:
                continue
            p.append(cylinder("hex", 0.0032, 0.0008, (-0.066 + i * 0.0076 + (j % 2) * 0.0038, -D / 2, 0.012 + j * 0.0075), m["port"], "Y", 6))
    p.append(box("iec", (0.028, 0.002, 0.021), (0.047, -D / 2, 0.026), m["port"], 0.0015))
    p.append(box("switch", (0.013, 0.003, 0.018), (0.024 + 0.045 - 0.022, -D / 2, 0.048), m["port"], 0.0012))
    return join(name, p)


BUILDERS = {"gpu": build_gpu, "ram": build_ram, "ssd": build_ssd, "psu": build_psu}
