"""Skirting, door frames, windows and the shop front for one expansion stage, read from building.json."""
import json
from furniture import *

PLAN = json.load(open(os.path.join(ROOT, "Game", "Data", "building.json"), encoding="utf8"))
H = PLAN["Height"]
DOOR = (0.7, 2.5)  # sliding door gap in the first shop front


def spans(lo, hi, gaps):
    out, at = [], lo
    for a, b in sorted(gaps):
        if a > at:
            out.append((at, min(a, hi)))
        at = max(at, b)
    if at < hi:
        out.append((at, hi))
    return [s for s in out if s[1] - s[0] > 0.02]


def trim(stage):
    f = F()
    rooms = [r for s in PLAN["Stages"][:stage] for r in s["Rooms"]]
    opens = [o for s in PLAN["Stages"][:stage] for o in s["Openings"]]
    wall = material("RevealPaint", (0.74, 0.74, 0.72), 0.85)
    cove = material("Cove", (0.74, 0.74, 0.72), 0.85)  # level with the lamps: takes its light from the ceiling, not from them
    soffit = material("Soffit", (0.74, 0.74, 0.72), 0.85)  # looks down: the light of the ceiling, not the colour of the floor
    p, glass = [], []

    def gaps(axis, at, floor=True):
        return [(o["A0"], o["A1"]) for o in opens if o["Axis"] == axis and abs(o["At"] - at) < 0.09 and (not floor or o["Y0"] < 0.05)]

    h, t = 0.09, 0.013
    for r in rooms:
        x0, x1, y0, y1 = r["X0"], r["X1"], -r["Z1"], -r["Z0"]
        for y, s in ((y0, 1), (y1, -1)):
            for a, b in spans(x0, x1, gaps("x", -y)):
                p.append(box("sk", (b - a, t, h), ((a + b) / 2, y + s * t / 2, h / 2), f["graphite"], 0.002))
        for x, s in ((x0, 1), (x1, -1)):
            for a, b in spans(r["Z0"], r["Z1"], gaps("z", x)):
                p.append(box("sk", (t, b - a, h), (x + s * t / 2, -(a + b) / 2, h / 2), f["graphite"], 0.002))
        # Shadow-gap strip where walls meet the ceiling.
        for y, s in ((y0, 1), (y1, -1)):
            p.append(box("cv", (x1 - x0, 0.022, 0.022), ((x0 + x1) / 2, y + s * 0.011, H - 0.011), cove, 0.002))
        for x, s in ((x0, 1), (x1, -1)):
            p.append(box("cv", (0.022, y1 - y0, 0.022), (x + s * 0.011, (y0 + y1) / 2, H - 0.011), cove, 0.002))

    def bar(o, a0, a1, z0, z1, depth, mat, bevel=0.0, inset=0.0):
        """A member lying in an opening's plane."""
        size = (a1 - a0, depth, z1 - z0) if o["Axis"] == "x" else (depth, a1 - a0, z1 - z0)
        m = (a0 + a1) / 2
        loc = (m, -o["At"] + inset, (z0 + z1) / 2) if o["Axis"] == "x" else (o["At"] + inset, -m, (z0 + z1) / 2)
        return box("bar", size, loc, mat, bevel)

    for o in opens:
        a0, a1, y0, y1, k = o["A0"], o["A1"], o["Y0"], o["Y1"], o["Kind"]
        if k in ("doorway", "wideopening", "window"):
            d, m, w = (0.18, f["graphite"], 0.05) if k != "wideopening" else (0.152, wall, 0.012)
            p += [bar(o, a0 - (w if k == "window" else 0), a0 + (0 if k == "window" else w), y0, y1, d, m, 0.003), bar(o, a1 - (0 if k == "window" else w), a1 + (w if k == "window" else 0), y0, y1, d, m, 0.003), bar(o, a0 - 0.0, a1 + 0.0, y1 - (0 if k == "window" else w), y1 + (w if k == "window" else 0), d, soffit if k == "wideopening" else m, 0.003)]
            # The walls are hollow: a core behind their edges, or light would shine through the hairline beside the rounded lining.
            # Window frames lie around the edge and need none.
            if k != "window": p += [bar(o, a0 - 0.03, a0 + 0.006, y0, y1 + 0.03, 0.146, wall), bar(o, a1 - 0.006, a1 + 0.03, y0, y1 + 0.03, 0.146, wall), bar(o, a0, a1, y1 - 0.006, y1 + 0.03, 0.146, wall)]
        if k == "window":
            p.append(bar(o, a0 - 0.05, a1 + 0.05, y0 - 0.05, y0, 0.26, f["oak"], 0.004))
            p.append(bar(o, (a0 + a1) / 2 - 0.02, (a0 + a1) / 2 + 0.02, y0, y1, 0.05, f["graphite"], 0.003))
            glass.append(bar(o, a0, a1, y0, y1, 0.010, f["glass"]))
        if k == "doorway" and o["Id"] == "staffdoor":
            p.append(bar(o, a0 + 0.10, a1 - 0.10, y1 + 0.10, y1 + 0.30, 0.02, f["graphite"], 0.003, -0.09))
        if k == "glazing":
            door = [DOOR] if o["Id"] == "front" else []
            w = 0.055
            p += [bar(o, a0 - 0.12, a1 + 0.12, y1, y1 + 0.10, 0.14, f["graphite"], 0.004), bar(o, a0 - 0.12, a0, 0, y1, 0.14, f["graphite"], 0.004), bar(o, a1, a1 + 0.12, 0, y1, 0.14, f["graphite"], 0.004)]
            for a, b in spans(a0, a1, door):
                n = max(1, round((b - a) / 1.25))
                p.append(bar(o, a, b, 0, 0.12, 0.10, f["graphite"], 0.003))
                for i in range(n + 1):
                    c = a + (b - a) * i / n
                    p.append(bar(o, min(max(c - w / 2, a), b - w), min(max(c + w / 2, a + w), b), 0.12, y1, 0.09, f["graphite"], 0.003))
                glass.append(bar(o, a + 0.01, b - 0.01, 0.12, y1, 0.012, f["glass"]))
            for a, b in door:  # overhead track and a fixed light above the doors
                p += [bar(o, a - 0.1, b + 0.1, 2.32, 2.46, 0.16, f["graphite"], 0.004), bar(o, a, b, 0, 0.006, 0.30, f["steel"])]
                glass.append(bar(o, a, b, 2.46, y1, 0.012, f["glass"]))
    return [join(f"Trim_{stage}", p), join(f"TrimGlass_{stage}", glass)]


def door_leaf(name="DoorLeaf", w=0.92, h=2.30):
    """One sliding leaf. Origin at the bottom centre."""
    f = F()
    p = [box("rail", (w, 0.045, 0.10), (0, 0, 0.055), f["graphite"], 0.003), box("rail", (w, 0.045, 0.06), (0, 0, h - 0.03), f["graphite"], 0.003)]
    p += [box("stile", (0.05, 0.045, h - 0.01), (s * (w / 2 - 0.025), 0, h / 2), f["graphite"], 0.003) for s in (-1, 1)]
    p += [box("manifest", (w - 0.12, 0.0135, 0.05), (0, 0, z), f["paper"]) for z in (1.05, 1.50)]
    return [join(name, p), join(name + "Glass", [box("pane", (w - 0.09, 0.012, h - 0.15), (0, 0, h / 2 + 0.02), f["glass"])])]
