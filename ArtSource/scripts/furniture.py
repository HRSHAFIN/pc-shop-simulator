"""Shop furniture. Origin: centre of the footprint on the floor. Front faces -Y (towards the customer).
Sizes must match Game/Data/furniture.json; a test compares them."""
from products import *

SHELF_LEVELS = (0.12, 0.62, 1.07, 1.49)
GONDOLA_LEVELS = (0.12, 0.56, 0.98)
RACK_LEVELS = (0.10, 0.65, 1.20, 1.75)


def F():
    return dict(
        graphite=material("Graphite", (0.045, 0.049, 0.054), 0.5, 0.2), dark=material("GraphiteDark", (0.018, 0.019, 0.021), 0.6),
        white=material("WhiteMetal", (0.72, 0.72, 0.70), 0.45), back=material("ShelfBack", (0.70, 0.69, 0.66), 0.7),
        oak=material("Oak", (0.45, 0.30, 0.18), 0.5), chip=material("Chipboard", (0.50, 0.36, 0.22), 0.8), orange=material("OrangeBeam", (0.80, 0.22, 0.03), 0.45),
        steel=material("SteelBrushed", (0.6, 0.6, 0.6), 0.35, 1.0), chrome=material("Chrome", (0.75, 0.75, 0.76), 0.12, 1.0), rubber=material("Rubber", (0.02, 0.02, 0.02), 0.85),
        teal=material("Teal", hex_rgb("18A999"), 0.4), mat=material("TealMat", (0.035, 0.13, 0.13), 0.8), led=material("LedStrip", (1, .93, .84), 0.5, emit=5), wash=material("LedWash", (1, .85, .65), 0.5, emit=1),
        glass=material("Glass", (0.9, 0.95, 0.95), 0.03, glass=True), holder=material("LabelHolder", (0.10, 0.105, 0.11), 0.25), paper=material("PaperWhite", (0.85, 0.85, 0.84), 0.75),
        card=material("Cardboard", (0.42, 0.27, 0.14), 0.85), wrap=material("BubbleWrap", (0.75, 0.80, 0.82), 0.2), peg=material("Pegboard", (0.6, 0.6, 0.6), 0.6),
        black=material("BlackPlastic", (0.016, 0.016, 0.018), 0.45), grey=material("GreyPlastic", (0.25, 0.26, 0.27), 0.5), till=material("ScreenTill", (0.05, 0.2, 0.2), 0.2, emit=1),
        cardscreen=material("ScreenCard", (0.05, 0.2, 0.2), 0.2, emit=1), pc=material("ScreenPC", (0.05, 0.2, 0.2), 0.2, emit=1), red=material("ToolRed", (0.55, 0.03, 0.02), 0.35), yellow=material("ToolYellow", (0.75, 0.42, 0.02), 0.4),
    )


def ubox(name, size, loc, mat, bevel=0.0, off=(0, 0), segs=2):
    return world_uv(box(name, size, loc, mat, bevel, segs), off)


def foot(f, x, y, h=0.02):
    return cylinder("foot", 0.022, h, (x, y, h / 2), f["rubber"], segs=16)


def shelf(name="WallShelf", w=1.2, d=0.5, h=2.2):
    f = F()
    yb, yf = d / 2, -d / 2
    p = [ubox("back", (w - 0.05, 0.012, h - 0.14), (0, yb - 0.012, h / 2 + 0.03), f["back"])]
    for s in (-1, 1):
        x = s * (w / 2 - 0.016)
        p += [box("upright", (0.032, 0.055, h), (x, yb - 0.0275, h / 2), f["graphite"], 0.002), box("slot", (0.008, 0.002, h - 0.3), (x, yb - 0.0555, h / 2 + 0.05), f["dark"])]
        p += [foot(f, x, yf + 0.07), box("base", (0.032, d - 0.06, 0.05), (x, 0, 0.045), f["graphite"], 0.002)]
    p.append(box("kick", (w - 0.004, 0.016, 0.075), (0, yf + 0.03, 0.058), f["dark"], 0.002))
    for i, z in enumerate(SHELF_LEVELS):
        dd = d - 0.012
        p.append(ubox("deck", (w - 0.004, dd - 0.012, 0.022), (0, 0.000, z - 0.011), f["oak"], 0.0012, (i * 0.31, i * 0.17)))
        p.append(box("rail", (w - 0.004, 0.010, 0.044), (0, yf + 0.005, z - 0.014), f["graphite"], 0.0015))
        p.append(box("holder", (w - 0.02, 0.0022, 0.036), (0, yf - 0.0008, z - 0.014), f["holder"], 0.0006, 1))
        for s in (-1, 1):
            p.append(box("arm", (0.004, d - 0.09, 0.05), (s * (w / 2 - 0.034), 0.02, z - 0.047), f["graphite"], 0.001, 1))
        if i:
            p.append(box("led", (w - 0.08, 0.012, 0.004), (0, yf + 0.032, z - 0.0245), f["led"]))
            p.append(box("ledprofile", (w - 0.06, 0.020, 0.006), (0, yf + 0.032, z - 0.0205), f["steel"]))
    top = 1.93
    p.append(ubox("canopy", (w - 0.004, d - 0.10, 0.022), (0, 0.05, top + 0.011), f["oak"], 0.0012))
    p.append(box("led", (w - 0.08, 0.012, 0.004), (0, yf + 0.13, top - 0.003), f["led"]))
    p.append(box("ledprofile", (w - 0.06, 0.020, 0.006), (0, yf + 0.13, top + 0.001), f["steel"]))
    p.append(box("header", (w - 0.004, 0.022, 0.22), (0, yf + 0.10, h - 0.115), f["graphite"], 0.003))
    p.append(box("headertop", (w - 0.004, d - 0.13, 0.012), (0, 0.055, h - 0.012), f["graphite"], 0.002))
    p.append(box("line", (0.05, 0.003, 0.006), (-w / 2 + 0.085, yf + 0.0885, h - 0.19), f["teal"]))
    return join(name, p)


def gondola(name="Gondola", w=1.2, d=0.95, h=1.42):
    f = F()
    p = [ubox("spine", (w - 0.05, 0.03, h - 0.16), (0, 0, h / 2 + 0.03), f["back"])]
    for s in (-1, 1):
        x = s * (w / 2 - 0.016)
        p += [box("upright", (0.032, 0.07, h - 0.02), (x, 0, h / 2), f["graphite"], 0.002), box("base", (0.032, d - 0.06, 0.05), (x, 0, 0.045), f["graphite"], 0.002)]
        p += [foot(f, x, t * (d / 2 - 0.08)) for t in (-1, 1)]
    for side in (-1, 1):
        for i, z in enumerate(GONDOLA_LEVELS):
            dd = 0.445 if i == 0 else 0.385
            yc = side * (0.017 + dd / 2)
            yf = side * (0.017 + dd)
            p.append(ubox("deck", (w - 0.004, dd - 0.01, 0.022), (0, yc, z - 0.011), f["oak"], 0.0012, (i * 0.31, side * 0.17)))
            p.append(box("rail", (w - 0.004, 0.010, 0.044), (0, yf, z - 0.014), f["graphite"], 0.0015))
            p.append(box("holder", (w - 0.02, 0.0022, 0.036), (0, yf + side * 0.0058, z - 0.014), f["holder"], 0.0006, 1))
            for s in (-1, 1):
                p.append(box("arm", (0.004, dd - 0.06, 0.05), (s * (w / 2 - 0.034), yc, z - 0.047), f["graphite"], 0.001, 1))
            if i:
                p.append(box("led", (w - 0.08, 0.012, 0.004), (0, yf - side * 0.032, z - 0.0245), f["led"]))
        p.append(box("led", (w - 0.08, 0.012, 0.004), (0, side * 0.20, h - 0.0265), f["led"]))
        p.append(box("kick", (w - 0.004, 0.016, 0.075), (0, side * (d / 2 - 0.045), 0.058), f["dark"], 0.002))
    p.append(ubox("cap", (w, 0.50, 0.026), (0, 0, h - 0.011), f["oak"], 0.003))
    return join(name, p)


def display_table(name="DisplayTable", w=1.6, d=0.8, h=0.9):
    f = F()
    p = [ubox("top", (w, d, 0.04), (0, 0, h - 0.02), f["oak"], 0.004), ubox("low", (w - 0.12, d - 0.14, 0.022), (0, 0, 0.25), f["oak"], 0.002, (0.3, 0.2))]
    p.append(box("led", (w - 0.16, 0.012, 0.004), (0, -d / 2 + 0.05, h - 0.043), f["led"]))
    for sx in (-1, 1):
        for sy in (-1, 1):
            p += [box("leg", (0.045, 0.045, h - 0.04), (sx * (w / 2 - 0.05), sy * (d / 2 - 0.05), (h - 0.04) / 2), f["graphite"], 0.003), foot(f, sx * (w / 2 - 0.05), sy * (d / 2 - 0.05), 0.008)]
        p.append(box("side", (0.03, d - 0.14, 0.03), (sx * (w / 2 - 0.05), 0, h - 0.06), f["graphite"], 0.002))
        p.append(box("side", (0.03, d - 0.14, 0.03), (sx * (w / 2 - 0.05), 0, 0.225), f["graphite"], 0.002))
    for sy in (-1, 1):
        p.append(box("beam", (w - 0.14, 0.03, 0.03), (0, sy * (d / 2 - 0.05), h - 0.06), f["graphite"], 0.002))
    p.append(box("cable", (0.10, 0.05, 0.004), (0, d / 2 - 0.09, h + 0.001), f["black"], 0.001, 1))
    return join(name, p)


def cabinet(name="GlassCabinet", w=0.9, d=0.45, h=1.98):
    f = F()
    p = [box("base", (w, d, 0.14), (0, 0, 0.09), f["graphite"], 0.003), box("top", (w, d, 0.06), (0, 0, h - 0.03), f["graphite"], 0.003), ubox("back", (w - 0.04, 0.01, h - 0.2), (0, d / 2 - 0.012, h / 2 + 0.05), f["back"])]
    p.append(ubox("deck0", (w - 0.03, d - 0.03, 0.012), (0, 0, 0.166), f["oak"], 0.001))
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(box("post", (0.022, 0.022, h - 0.2), (sx * (w / 2 - 0.011), sy * (d / 2 - 0.011), h / 2 + 0.04), f["graphite"], 0.002))
        p.append(box("led", (0.006, 0.008, h - 0.26), (sx * (w / 2 - 0.028), -d / 2 + 0.03, h / 2 + 0.04), f["led"]))
        p.append(foot(f, sx * (w / 2 - 0.06), 0, 0.02))
    p.append(box("ledtop", (w - 0.1, 0.012, 0.004), (0, -d / 2 + 0.05, h - 0.062), f["led"]))
    g = [box("side", (0.006, d - 0.05, h - 0.2), (sx * (w / 2 - 0.010), 0, h / 2 + 0.04), f["glass"]) for sx in (-1, 1)]
    g += [box("door", (w / 2 - 0.026, 0.006, h - 0.205), (sx * (w / 4 - 0.006), -d / 2 + 0.008, h / 2 + 0.04), f["glass"], 0.001, 1) for sx in (-1, 1)]
    g += [box("shelf", (w - 0.03, d - 0.05, 0.008), (0, 0.005, z - 0.004), f["glass"], 0.001, 1) for z in (0.62, 1.06, 1.50)]
    p += [cylinder("handle", 0.006, 0.18, (sx * 0.03, -d / 2 - 0.018, 1.05), f["chrome"], segs=16) for sx in (-1, 1)]
    p.append(cylinder("lock", 0.010, 0.012, (0.0, -d / 2 - 0.002, 0.92), f["chrome"], "Y", 20))
    return join(name, p + g)


def counter(name="Counter", w=2.2, d=0.75, h=1.02, front="oak"):
    f = F()
    p = [box("body", (w - 0.04, 0.60, h - 0.10), (0, -0.03, h / 2), f["graphite"], 0.004), box("kick", (w - 0.12, 0.50, 0.07), (0, 0.0, 0.035), f["rubber"])]
    n = int((w - 0.05) / 0.05)
    for i in range(n):
        x = -(n - 1) * 0.025 + i * 0.05
        p.append(ubox("slat", (0.034, 0.018, h - 0.15), (x, -0.337, h / 2 - 0.005), f["oak"] if front == "oak" else f["teal"], 0.003, (i * 0.083, 0)))
    p.append(ubox("top", (w, d, 0.04), (0, 0, h - 0.02), f["oak"], 0.004))
    p.append(box("wash", (w - 0.05, 0.003, 0.046), (0, -0.332, h - 0.063), f["wash"])) # the light of a hidden strip runs down this groove
    p.append(box("foot", (w - 0.10, 0.012, 0.004), (0, -0.31, 0.074), f["led"]))
    p.append(box("mat", (0.46, 0.30, 0.004), (0, -0.16, h + 0.002), f["mat"], 0.001, 1))
    # Staff side: open shelves with carrier bags and paper rolls.
    p.append(box("nook", (w - 0.12, 0.012, h - 0.30), (0, 0.275, h / 2), f["dark"]))
    for z in (0.18, 0.50, 0.80):
        p.append(ubox("inner", (w - 0.10, 0.085, 0.018), (0, 0.315, z), f["oak"], 0.001))
    for i in range(3):
        p.append(cylinder("roll", 0.032, 0.08, (-w / 2 + 0.2 + i * 0.075, 0.318, 0.849), f["paper"], segs=24, bevel=0.002))
    for i in range(6):
        p.append(box("bag", (0.30, 0.007, 0.25), (w / 2 - 0.32, 0.295 + i * 0.009, 0.635), f["paper"], 0.001, 1))
    return join(name, p)


def rack(name="StockRack", w=1.5, d=0.6, h=2.1):
    f = F()
    p = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(box("post", (0.05, 0.045, h), (sx * (w / 2 - 0.025), sy * (d / 2 - 0.0225), h / 2), f["graphite"], 0.002))
            for k in range(20):
                p.append(box("hole", (0.012, 0.001, 0.022), (sx * (w / 2 - 0.025), sy * (d / 2 + 0.0003), 0.12 + k * 0.10), f["dark"]))
        for k in range(5):
            a, b = 0.15 + k * 0.38, 0.15 + (k + 1) * 0.38
            q = Matrix.Rotation(math.atan2(d - 0.09, 0.38) * (1 if k % 2 else -1), 4, "X")
            p.append(box("brace", (0.004, 0.022, math.hypot(d - 0.09, 0.38)), (sx * (w / 2 - 0.03), 0, (a + b) / 2), f["graphite"], rot=q))
    for i, z in enumerate(RACK_LEVELS):
        for sy in (-1, 1):
            p.append(box("beam", (w - 0.10, 0.028, 0.075), (0, sy * (d / 2 - 0.018), z - 0.052), f["orange"], 0.004))
        p.append(ubox("deck", (w - 0.102, d - 0.02, 0.016), (0, 0, z - 0.008), f["chip"], 0.001, (i * 0.3, i * 0.2)))
    p.append(box("load", (0.16, 0.002, 0.06), (-w / 2 + 0.18, -d / 2 - 0.0045, RACK_LEVELS[2] - 0.052), f["paper"]))
    return join(name, p)


def screwdriver(f, x, z, y, s=1.0, c="red"):
    return [cylinder("h", 0.013 * s, 0.10 * s, (x, y, z), f[c], segs=14, bevel=0.004 * s), cylinder("s", 0.0032 * s, 0.12 * s, (x, y, z - 0.11 * s), f["chrome"], segs=8)]


def workbench(name="Workbench", w=1.8, d=0.8, h=0.92):
    f = F()
    yb = d / 2
    p = [ubox("top", (w, d, 0.045), (0, 0, h - 0.0225), f["oak"], 0.004), box("mat", (1.05, 0.62, 0.005), (-0.12, -0.06, h + 0.0025), f["mat"], 0.0015, 1), box("edge", (w - 0.01, 0.012, 0.03), (0, -d / 2 - 0.002, h - 0.024), f["graphite"], 0.002)]
    for sx in (-1, 1):
        for sy in (-1, 1):
            p += [box("leg", (0.05, 0.05, h - 0.05), (sx * (w / 2 - 0.05), sy * (d / 2 - 0.06), (h - 0.05) / 2), f["graphite"], 0.003)]
        p += [box("side", (0.03, d - 0.17, 0.04), (sx * (w / 2 - 0.05), 0, 0.16), f["graphite"], 0.002), box("post", (0.045, 0.045, 1.12), (sx * (w / 2 - 0.03), yb - 0.03, h + 0.55), f["graphite"], 0.002)]
    p.append(ubox("low", (w - 0.12, d - 0.16, 0.022), (0, 0, 0.19), f["oak"], 0.002))
    for k in range(4):
        p += [box("drawer", (0.44, 0.02, 0.135), (w / 2 - 0.32, -d / 2 + 0.05, 0.80 - k * 0.15), f["white"], 0.004), box("pull", (0.16, 0.014, 0.012), (w / 2 - 0.32, -d / 2 + 0.034, 0.845 - k * 0.15), f["steel"], 0.003)]
    p.append(box("chest", (0.47, 0.60, 0.62), (w / 2 - 0.32, 0.06, 0.575), f["graphite"], 0.004))
    p += [ubox("peg", (w - 0.10, 0.008, 0.66), (0, yb - 0.035, h + 0.46), f["peg"]), box("pegframe", (w - 0.02, 0.03, 0.03), (0, yb - 0.03, h + 0.125), f["graphite"], 0.002), box("pegframe", (w - 0.02, 0.03, 0.03), (0, yb - 0.03, h + 0.80), f["graphite"], 0.002)]
    p += [ubox("upper", (w, 0.26, 0.022), (0, yb - 0.13, h + 1.02), f["oak"], 0.002), box("led", (w - 0.2, 0.02, 0.006), (0, yb - 0.20, h + 1.005), f["led"])]
    y = yb - 0.055
    for i in range(6):
        p += screwdriver(f, -0.80 + i * 0.055, h + 0.70, y, 1.0 - i * 0.06, "red" if i % 2 else "yellow")
    for i, c in enumerate(("red", "yellow", "teal")):  # pliers
        x = -0.40 + i * 0.11
        for s in (-1, 1):
            p += [box("grip", (0.014, 0.016, 0.11), (x + s * 0.018, y, h + 0.56), f[c], 0.005, 3, Matrix.Rotation(s * 0.12, 4, "Y"))]
        p += [cylinder("pivot", 0.011, 0.02, (x, y, h + 0.625), f["steel"], "Y", 20), box("jaw", (0.018, 0.012, 0.06), (x, y, h + 0.66), f["steel"], 0.004)]
    for i in range(5):  # parts bins
        x = 0.02 + i * 0.15
        c = ("teal", "yellow", "teal", "red", "teal")[i]
        p += [box("bin", (0.13, 0.004, 0.05), (x, yb - 0.165, h + 0.225), f[c], 0.001, 1), box("bin", (0.13, 0.11, 0.004), (x, yb - 0.11, h + 0.20), f[c]), box("bin", (0.13, 0.004, 0.09), (x, yb - 0.053, h + 0.245), f[c])]
        p += [box("bin", (0.004, 0.11, 0.065), (x + s * 0.063, yb - 0.11, h + 0.232), f[c]) for s in (-1, 1)]
        p += [cylinder("screw", 0.004, 0.006, (x - 0.045 + (j % 5) * 0.021, yb - 0.145 + (j // 5) * 0.022, h + 0.207 + (j % 3) * 0.002), f["steel"], segs=8) for j in range(20)]
    p += [cylinder("tape", 0.05, 0.022, (0.62, y - 0.005, h + 0.62), f["black"], "Y", 40, 0.002), cylinder("core", 0.034, 0.0235, (0.62, y - 0.005, h + 0.62), f["paper"], "Y", 32)]
    p += [cylinder("coil", 0.055, 0.03, (0.78, y - 0.01, h + 0.62), f["teal"], "Y", 40, 0.006), cylinder("core", 0.030, 0.0312, (0.78, y - 0.01, h + 0.62), f["dark"], "Y", 32)]
    # Screen on an arm for the PC under test.
    p += [cylinder("arm", 0.014, 0.34, (0.50, yb - 0.10, h + 0.17), f["steel"], segs=20), box("clamp", (0.06, 0.06, 0.03), (0.50, yb - 0.10, h + 0.015), f["black"], 0.004)]
    return join(name, p)


def packing_table(name="PackingTable", w=1.8, d=0.8, h=0.92):
    f = F()
    yb = d / 2
    p = [ubox("top", (w, d, 0.04), (0, 0, h - 0.02), f["oak"], 0.004), ubox("low", (w - 0.12, d - 0.16, 0.022), (0, 0, 0.19), f["chip"], 0.002)]
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(box("leg", (0.05, 0.05, h - 0.04), (sx * (w / 2 - 0.05), sy * (d / 2 - 0.06), (h - 0.04) / 2), f["graphite"], 0.003))
        p += [box("side", (0.03, d - 0.17, 0.04), (sx * (w / 2 - 0.05), 0, 0.16), f["graphite"], 0.002), box("post", (0.04, 0.04, 0.86), (sx * (w / 2 - 0.03), yb - 0.03, h + 0.43), f["graphite"], 0.002)]
        p.append(box("arm", (0.012, 0.22, 0.03), (sx * (w / 2 - 0.03), yb - 0.13, h + 0.42), f["graphite"], 0.002))
    p += [cylinder("bar", 0.010, w - 0.05, (0, yb - 0.20, h + 0.42), f["steel"], "X", 20)]
    p += [cylinder("bubble", 0.125, 0.80, (-0.40, yb - 0.20, h + 0.42), f["wrap"], "X", 64, 0.004), cylinder("core", 0.035, 0.81, (-0.40, yb - 0.20, h + 0.42), f["card"], "X", 32), cylinder("paper", 0.085, 0.60, (0.45, yb - 0.20, h + 0.42), f["card"], "X", 56, 0.003)]
    p += [ubox("upper", (w, 0.30, 0.022), (0, yb - 0.15, h + 0.84), f["oak"], 0.002), box("led", (w - 0.2, 0.02, 0.006), (0, yb - 0.25, h + 0.825), f["led"])]
    for i in range(14):
        p.append(ubox("flat", (0.60, 0.007, 0.44), (-0.46, -0.20 + i * 0.030, 0.425), f["card"], 0.001, (i * .1, 0), 1))
    for i in range(9):
        p.append(ubox("flat", (0.46, 0.007, 0.32), (0.42, -0.20 + i * 0.034, 0.365), f["card"], 0.001, (i * .1, .2), 1))
    p += [box("scale", (0.34, 0.30, 0.035), (0.66, -0.06, h + 0.0215), f["black"], 0.004), box("plate", (0.32, 0.24, 0.006), (0.66, -0.03, h + 0.042), f["steel"], 0.002), box("disp", (0.10, 0.03, 0.02), (0.66, -0.195, h + 0.03), f["cardscreen"], 0.002)]
    p += [box("printer", (0.17, 0.21, 0.15), (-0.76, yb - 0.17, h + 0.075), f["black"], 0.010, 3), box("slot", (0.115, 0.002, 0.004), (-0.76, yb - 0.276, h + 0.10), f["grey"]), box("label", (0.10, 0.05, 0.001), (-0.76, yb - 0.30, h + 0.098), f["paper"])]
    return join(name, p)


def desk(name="OfficeDesk", w=1.4, d=0.7, h=0.74):
    f = F()
    p = [ubox("top", (w, d, 0.03), (0, 0, h - 0.015), f["oak"], 0.003)]
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(box("leg", (0.04, 0.04, h - 0.03), (sx * (w / 2 - 0.04), sy * (d / 2 - 0.04), (h - 0.03) / 2), f["graphite"], 0.003))
        p.append(box("rail", (0.03, d - 0.12, 0.04), (sx * (w / 2 - 0.04), 0, h - 0.05), f["graphite"], 0.002))
    p.append(box("modesty", (w - 0.10, 0.012, 0.36), (0, d / 2 - 0.05, 0.50), f["graphite"], 0.002))
    for k in range(3):
        p += [box("drawer", (0.36, 0.018, 0.16), (w / 2 - 0.25, -d / 2 + 0.06, 0.60 - k * 0.18), f["white"], 0.004), box("pull", (0.12, 0.012, 0.010), (w / 2 - 0.25, -d / 2 + 0.046, 0.655 - k * 0.18), f["steel"], 0.003)]
    p.append(box("chest", (0.38, 0.54, 0.56), (w / 2 - 0.25, 0.02, 0.41), f["graphite"], 0.004))
    return join(name, p)


def job_shelf(name="JobShelf", w=1.2, d=0.55, h=2.0):
    f = F()
    p = [ubox("back", (w - 0.06, 0.010, h - 0.2), (0, d / 2 - 0.02, h / 2 + 0.05), f["peg"])]
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.append(box("post", (0.035, 0.035, h), (sx * (w / 2 - 0.0175), sy * (d / 2 - 0.0175), h / 2), f["graphite"], 0.002))
    for i, z in enumerate((0.12, 0.72, 1.32)):
        p += [ubox("deck", (w - 0.004, d - 0.004, 0.022), (0, 0, z - 0.011), f["oak"], 0.0015, (i * .3, 0)), box("rail", (w, 0.012, 0.05), (0, -d / 2 - 0.002, z - 0.016), f["teal"], 0.002)]
        if i:
            p.append(box("led", (w - 0.12, 0.012, 0.004), (0, -d / 2 + 0.05, z - 0.0245), f["led"]))
    p += [box("header", (w, 0.02, 0.16), (0, -d / 2 + 0.01, h - 0.08), f["teal"], 0.003), box("top", (w, d, 0.016), (0, 0, h - 0.008), f["graphite"], 0.002), box("led", (w - 0.12, 0.012, 0.004), (0, -d / 2 + 0.05, h - 0.019), f["led"])]
    return join(name, p)


def till(name="Till"):
    """Touch screen facing the staff side (+Y). Stands on the counter."""
    f = F()
    tilt = Matrix.Rotation(math.radians(16), 4, "X")
    p = [box("base", (0.20, 0.18, 0.014), (0, 0, 0.007), f["graphite"], 0.004), box("neck", (0.05, 0.03, 0.17), (0, -0.01, 0.09), f["steel"], 0.004), box("panel", (0.37, 0.020, 0.245), (0, 0, 0.255), f["black"], 0.006, 3, tilt)]
    p += [box("custneck", (0.02, 0.02, 0.12), (0.12, -0.05, 0.07), f["steel"], 0.003), box("custpanel", (0.17, 0.014, 0.09), (0.12, -0.065, 0.155), f["black"], 0.004, 2, Matrix.Rotation(math.radians(-12), 4, "X"))]
    return join(name, p)


def screen_quad(name, w, h, mat):
    """A flat screen facing -Y with 0..1 UVs, for live textures."""
    bm = bmesh.new()
    v = [bm.verts.new(c) for c in ((-w / 2, 0, -h / 2), (w / 2, 0, -h / 2), (w / 2, 0, h / 2), (-w / 2, 0, h / 2))]
    fa = bm.faces.new(v)
    uv = bm.loops.layers.uv.new("UVMap")
    for l, c in zip(fa.loops, ((0, 0), (1, 0), (1, 1), (0, 1))):
        l[uv].uv = c
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    me.materials.append(mat)
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return o


def cash_drawer(name="CashDrawer"):
    f = F()
    return join(name, [box("body", (0.41, 0.42, 0.10), (0, 0, 0.05), f["graphite"], 0.004)])


def cash_tray(name="CashTray"):
    f = F()
    p = [box("front", (0.40, 0.012, 0.085), (0, 0.206, 0.05), f["graphite"], 0.003), box("floor", (0.38, 0.40, 0.004), (0, 0, 0.012), f["black"]), cylinder("lock", 0.010, 0.004, (0, 0.213, 0.05), f["chrome"], "Y", 20)]
    p += [box("wall", (0.003, 0.40, 0.05), (x, 0, 0.037), f["black"]) for x in (-0.19, -0.114, -0.038, 0.038, 0.114, 0.19)] + [box("div", (0.38, 0.003, 0.05), (0, 0.06, 0.037), f["black"]), box("div", (0.38, 0.003, 0.05), (0, -0.2, 0.037), f["black"])]
    greens = [material(f"Bill{i}", c, 0.8) for i, c in enumerate(((.34, .44, .33), (.42, .36, .46), (.50, .38, .26), (.30, .42, .50), (.46, .44, .30)))]
    for i in range(5):
        p.append(box("bills", (0.066, 0.155, 0.016 + 0.004 * (i % 3)), (-0.152 + i * 0.076, -0.07, 0.024), greens[i], 0.001, 1))
        for j in range(7):
            p.append(cylinder("coin", 0.011, 0.002, (-0.172 + i * 0.076 + (j % 3) * 0.02, 0.09 + (j // 3) * 0.028, 0.0155 + (j % 2) * 0.002), f["steel"] if i % 2 else material("Brass", (0.62, 0.42, 0.14), 0.3, 1.0), segs=16))
    return join(name, p)


def scanner(name="Scanner"):
    f = F()
    r = Matrix.Rotation(math.radians(20), 4, "X")
    p = [box("grip", (0.032, 0.04, 0.11), (0, 0.02, 0.055), f["black"], 0.012, 4, r), box("head", (0.062, 0.095, 0.038), (0, -0.018, 0.125), f["black"], 0.012, 4), box("window", (0.046, 0.002, 0.018), (0, -0.0665, 0.125), material("ScanGlass", (0.35, 0.01, 0.01), 0.1, emit=0.6)), box("trim", (0.064, 0.05, 0.006), (0, -0.005, 0.146), f["teal"], 0.002)]
    p += [cylinder("stand", 0.045, 0.012, (0, 0.03, 0.006), f["graphite"], segs=32, bevel=0.002)]
    return join(name, p)


def card_terminal(name="CardTerminal"):
    f = F()
    r = Matrix.Rotation(math.radians(14), 4, "X")
    p = [box("body", (0.080, 0.17, 0.032), (0, 0, 0.034), f["black"], 0.009, 3, r), box("shield", (0.082, 0.05, 0.012), (0, 0.062, 0.062), f["graphite"], 0.004, 2, r)]
    for i in range(12):
        x, y = -0.022 + (i % 3) * 0.022, -0.012 - (i // 3) * 0.016
        c = f["grey"] if i < 9 or i == 10 else (f["red"] if i == 9 else material("KeyGreen", (0.03, 0.35, 0.10), 0.4))
        p.append(box("key", (0.016, 0.010, 0.004), (x, y, 0.051 + y * math.tan(math.radians(14))), c, 0.0015, 1, r))
    return join(name, p)


ALL = {
    "WallShelf": shelf, "Gondola": gondola, "DisplayTable": display_table, "GlassCabinet": cabinet, "Counter": counter, "ServiceCounter": lambda: counter("ServiceCounter", 1.6, front="teal"),
    "StockRack": rack, "Workbench": workbench, "PackingTable": packing_table, "OfficeDesk": desk, "JobShelf": job_shelf, "Till": till, "CashDrawer": cash_drawer, "CashTray": cash_tray, "Scanner": scanner,
    "CardTerminal": card_terminal,
    "TillScreen": lambda: screen_quad("TillScreen", 0.345, 0.215, F()["till"]), "CardScreen": lambda: screen_quad("CardScreen", 0.060, 0.042, F()["cardscreen"]),
}
