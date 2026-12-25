"""The street in front of the shop: houses, shop fronts, trees and small things. x runs along the street, fronts face -Y; metres.
Houses are plain quads with real depth. Glass carries UV = metres from the lower middle of the window and UV2 = (random, kind) for the game's window shader."""
import random
from furniture import *

APART, SHOP, PAPER, DARK = 0.05, 0.25, 0.45, 0.85  # what is behind a window
HOME = (-13.15, 5.15)  # our own building


class Mesh:
    """Collects quads per material and turns them into one object."""
    def __init__(s):
        s.v, s.f, s.m, s.uv, s.uv2, s.names = [], [], [], [], [], []

    def quad(s, mat, a, b, c, d, uv=None, uv2=(0, 0)):
        if mat not in s.names: s.names.append(mat)
        n = (Vector(b) - Vector(a)).cross(Vector(d) - Vector(a)); ax = max(range(3), key=lambda i: abs(n[i]))
        uv = uv or [((p[1], p[2]), (p[0], p[2]), (p[0], p[1]))[ax] for p in (a, b, c, d)]
        i = len(s.v); s.v += [a, b, c, d]; s.f.append((i, i + 1, i + 2, i + 3)); s.m.append(s.names.index(mat)); s.uv += uv; s.uv2 += [uv2] * 4

    def box(s, mat, x0, x1, y0, y1, z0, z1, skip=""):
        """Sides to leave out: b back, f front, l left, r right, t top, u underside."""
        q = s.quad
        if "f" not in skip: q(mat, (x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1))
        if "b" not in skip: q(mat, (x1, y1, z0), (x0, y1, z0), (x0, y1, z1), (x1, y1, z1))
        if "l" not in skip: q(mat, (x0, y1, z0), (x0, y0, z0), (x0, y0, z1), (x0, y1, z1))
        if "r" not in skip: q(mat, (x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1))
        if "t" not in skip: q(mat, (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1))
        if "u" not in skip: q(mat, (x0, y1, z0), (x1, y1, z0), (x1, y0, z0), (x0, y0, z0))

    def wall(s, mat, x0, x1, z0, z1, holes=(), y=0.0):
        """A wall with rectangular holes [(x0, x1, z0, z1)]."""
        xs = sorted({x0, x1, *[min(max(v, x0), x1) for h in holes for v in h[:2]]})
        for a, b in zip(xs, xs[1:]):
            if b - a < 1e-5: continue
            cut = sorted((h[2], h[3]) for h in holes if h[0] < (a + b) / 2 < h[1]); at = z0
            for lo, hi in cut + [(z1, z1)]:
                if lo - at > 1e-5: s.quad(mat, (a, y, at), (b, y, at), (b, y, lo), (a, y, lo))
                at = max(at, hi)

    def reveal(s, mat, x0, x1, z0, z1, depth, y=0.0, floor=True):
        s.quad(mat, (x0, y, z0), (x0, y + depth, z0), (x0, y + depth, z1), (x0, y, z1)); s.quad(mat, (x1, y + depth, z0), (x1, y, z0), (x1, y, z1), (x1, y + depth, z1)); s.quad(mat, (x0, y + depth, z1), (x1, y + depth, z1), (x1, y, z1), (x0, y, z1))
        if floor: s.quad(mat, (x0, y, z0), (x1, y, z0), (x1, y + depth, z0), (x0, y + depth, z0))

    def glass(s, x0, x1, z0, z1, y, kind, rnd, shop=None):
        """shop = (left edge, width, row of the sign): all panes of a shop look into one room (shopwindows.py)."""
        if shop:
            a, w, row = shop; s.quad("StreetGlass", (x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1), [(x0 - a, z0), (x1 - a, z0), (x1 - a, z1), (x0 - a, z1)], (row + w / 16, kind)); return
        w = (x1 - x0) / 2; h = z1 - z0
        s.quad("StreetGlass", (x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1), [(-w, 0), (w, 0), (w, h), (-w, h)], (rnd, kind))

    def make(s, name):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f)
        for n in s.names: me.materials.append(material(n, (.6, .6, .6)))
        me.polygons.foreach_set("material_index", s.m)
        for layer, data in (("UVMap", s.uv), ("Extra", s.uv2)):
            l = me.uv_layers.new(name=layer); l.data.foreach_set("uv", [c for p in data for c in p])
        me.validate(); me.update(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o


def window(q, cx, z, w, h, st, rng, kind=APART, balcony=False):
    """One window in an opening of width w and height h; z is its lower edge."""
    x0, x1, z1, dep = cx - w / 2, cx + w / 2, z + h, .16; fr, t = st["frame"], .055
    q.reveal(st.get("reveal", st["wall"]), x0, x1, z, z1, dep)
    y0, y1 = dep - .06, dep
    for a, b, c, d in ((x0, x0 + t, z, z1), (x1 - t, x1, z, z1), (x0 + t, x1 - t, z, z + t), (x0 + t, x1 - t, z1 - t, z1)): q.box(fr, a, b, y0, y1, c, d, "b")
    if w > .75: q.box(fr, cx - .035, cx + .035, y0 - .006, y1, z + t, z1 - t, "bt")
    if h > 1.3 and st.get("bars", True): c = z + h * .70; q.box(fr, x0 + t, x1 - t, y0 + .004, y1, c - .025, c + .025, "b")
    q.glass(x0 + t, x1 - t, z + t, z1 - t, dep - .02, kind, rng.random())
    tr = st["trim"]
    if not balcony: q.box(tr, x0 - .07, x1 + .07, -.075, dep, z - .07, z, "b")
    s = st.get("surround", "lintel")
    if s == "lintel": q.box(tr, x0 - .10, x1 + .10, -.022, .01, z1, z1 + .19, "b")
    elif s == "frame":
        b = .12
        for a, c, d, e in ((x0 - b, x0, z, z1 + b), (x1, x1 + b, z, z1 + b), (x0, x1, z1, z1 + b)): q.box(tr, a, c, -.035, .01, d, e, "b")
        q.box(tr, x0 - b - .06, x1 + b + .06, -.09, .01, z1 + b, z1 + b + .07, "b")
    if st.get("shutters") and not balcony:
        for a, b in ((x0 - w / 2 - .02, x0 - .02), (x1 + .02, x1 + w / 2 + .02)):
            q.box(st["shutters"], a, b, -.045, -.005, z, z1, "b")
            n = int(h / .11)
            for i in range(n): c = z + .06 + i * (h - .12) / n; q.quad(st["shutters"], (a + .05, -.047, c), (b - .05, -.047, c), (b - .05, -.066, c + .075), (a + .05, -.066, c + .075))
    if balcony:
        bx, by = w / 2 + .42, .95; q.box(tr, cx - bx, cx + bx, -by, 0, z - .16, z - .02, "b")
        for x in (cx - bx + .18, cx + bx - .18): q.box(tr, x - .05, x + .05, -.55, 0, z - .42, z - .16, "bt")
        rail = "StreetIron"; a, b, c = cx - bx + .03, cx + bx - .03, -by + .04
        q.box(rail, a, b, c - .02, c + .02, z + .95, z + .99); q.box(rail, a, b, c - .012, c + .012, z + .05, z + .08)
        for x in (a, b): q.box(rail, x - .02, x + .02, c, 0, z + .95, z + .99, "bf"); q.box(rail, x - .012, x + .012, c, 0, z + .05, z + .08, "bf")
        n = int((b - a) / .115)
        for i in range(n + 1): x = a + (b - a) * i / n; q.box(rail, x - .007, x + .007, c - .007, c + .007, z + .08, z + .95, "tu")
        m = int(by / .115)
        for i in range(m):
            for x in (a, b): y = c + (0 - c) * (i + .5) / m; q.box(rail, x - .007, x + .007, y - .007, y + .007, z + .08, z + .95, "tu")
        if rng.random() < .55:
            x = a + .10; e = b - .10; q.box("StreetTerracotta", x, e, c - .20, c - .02, z + .62, z + .82, ""); bush(q, x + .03, e - .03, c - .11, z + .80, rng)


def bush(q, x0, x1, y, z, rng, size=.17, mat="StreetPlants"):
    """Balcony flowers: crossed cards with the leaf picture."""
    n = max(3, int((x1 - x0) / .13))
    for i in range(n):
        x = x0 + (x1 - x0) * (i + .5) / n; a = rng.random() * 3.14; s = size * rng.uniform(.8, 1.35); c, d = math.cos(a) * s, math.sin(a) * s; u, v = rng.choice((0, .5)), rng.choice((0, .5)); uv = [(u, v), (u + .5, v), (u + .5, v + .5), (u, v + .5)]
        q.quad(mat, (x - c, y - d, z - .06), (x + c, y + d, z - .06), (x + c, y + d, z + s * 1.5), (x - c, y - d, z + s * 1.5), uv, (rng.random(), .3)); q.quad(mat, (x + d, y - c, z - .06), (x - d, y + c, z - .06), (x - d, y + c, z + s * 1.5), (x + d, y - c, z + s * 1.5), uv, (rng.random(), .3))


def sign(q, x0, x1, z0, z1, row, y=-.12, depth=.12, back="StreetDark"):
    """A lit box with one row of the sign picture; rows are 8 : 1."""
    q.box(back, x0, x1, y, y + depth, z0, z1, "bf"); w, h = x1 - x0, z1 - z0; u = min(1.0, w / (h * 8)) / 2; v1 = 1 - row / 16; k = 0
    q.quad("StreetSigns", (x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1), [(.5 - u, v1 - 1 / 16), (.5 + u, v1 - 1 / 16), (.5 + u, v1), (.5 - u, v1)], (.5, .5))


def awning(q, x0, x1, z, cols, out=1.15, drop=.42):
    n = max(4, round((x1 - x0) / .30))
    for i in range(n):
        a, b = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n; m = cols[i % 2]; f = z - drop
        q.quad(m, (a, -out, f), (b, -out, f), (b, -.02, z), (a, -.02, z)); q.quad(m, (b, -out, f - .012), (a, -out, f - .012), (a, -.02, z - .012), (b, -.02, z - .012))
        c = (a + b) / 2; pts = [(a, f - .13), (a + (b - a) * .25, f - .20), (c, f - .22), (a + (b - a) * .75, f - .20), (b, f - .13)]
        for (xa, za), (xb, zb) in zip(pts, pts[1:]): q.quad(m, (xa, -out, za), (xb, -out, zb), (xb, -out, f), (xa, -out, f)); q.quad(m, (xb, -out + .004, zb), (xa, -out + .004, za), (xa, -out + .004, f), (xb, -out + .004, f))
    for x in (x0 + .06, x1 - .06): q.box("StreetIron", x - .012, x + .012, -out + .03, -.02, z - drop - .05, z - drop - .025, "b")


def shopfront(q, x0, x1, H, st, row, rng, kind=SHOP, door=1, aw=None):
    """Ground floor of a shop: pillars, low panel, panes, door and sign."""
    room = None if kind == DARK else (x0, x1 - x0, row); p, tr, fr = .28, st["ground"], st["shopframe"]; top = H - .62; dep = .22; a, b = x0 + p, x1 - p; dw = 1.05
    q.wall(tr, x0, x1, 0, H, [(a, b, 0, top)]); q.reveal(tr, a, b, 0, top, dep, floor=False)
    dx = b - dw - .10 if door > 0 else a + .10; parts = [(a, dx - .05), (dx + dw + .05, b)]
    for l, r in parts:
        if r - l < .35:
            if r - l > .01: q.box(fr, l, r, dep - .06, dep, 0, top, "b")
            continue
        q.box(fr, l, r, dep - .10, dep, 0, .46, "b"); q.box(fr, l + .10, r - .10, dep - .118, dep - .09, .09, .37, "b"); q.box(fr, l, r, dep - .16, dep, .46, .50, "b"); n = max(1, round((r - l) / 1.5)); q.box(fr, l, r, dep - .07, dep, top - .07, top, "b")
        for i in range(n):
            c, d = l + (r - l) * i / n, l + (r - l) * (i + 1) / n; q.box(fr, c, c + .05, dep - .07, dep, .50, top - .07, "b"); q.box(fr, d - .05, d, dep - .07, dep, .50, top - .07, "b"); q.glass(c + .05, d - .05, .50, top - .07, dep - .03, kind, rng.random(), room)
    l, r = dx, dx + dw
    q.box(fr, l - .05, l, dep - .08, dep, 0, top, "b"); q.box(fr, r, r + .05, dep - .08, dep, 0, top, "b"); q.box(fr, l, r, dep - .08, dep, 2.18, 2.25, "b"); q.glass(l, r, 2.25, top, dep - .03, kind, rng.random(), room)
    for c, d, e, f in ((l, l + .11, 0, 2.18), (r - .11, r, 0, 2.18), (l + .11, r - .11, 0, .30), (l + .11, r - .11, 2.06, 2.18)): q.box(fr, c, d, dep - .06, dep - .015, e, f, "b")
    q.glass(l + .11, r - .11, .30, 2.06, dep - .04, kind, rng.random(), room); hx = l + .06 if door > 0 else r - .06; q.box("StreetBrass", hx - .012, hx + .012, dep - .12, dep - .10, .85, 1.35); q.box("StreetBrass", hx - .010, hx + .010, dep - .11, dep - .05, .88, .90); q.box("StreetBrass", hx - .010, hx + .010, dep - .11, dep - .05, 1.30, 1.32)
    q.box(tr, x0 - .02, x1 + .02, -.10, .01, H - .06, H + .05, "b"); sign(q, x0 + .10, x1 - .10, top + .05, H - .10, row, -.07, .08)
    if aw: awning(q, x0 + .12, x1 - .12, top + .02, aw)


def shutterfront(q, x0, x1, H, st, row, rng):
    """A small shop with its roller shutter down."""
    top = H - .62; a, b = x0 + .25, x1 - .25
    q.wall(st["ground"], x0, x1, 0, H, [(a, b, 0, top)]); q.reveal(st["ground"], a, b, 0, top, .16, floor=False); n = int(top / .085)
    for i in range(n): z = top * i / n; q.quad("StreetShutter", (a, .15, z), (b, .15, z), (b, .125, z + top / n), (a, .125, z + top / n))
    q.box("StreetIron", a, b, .10, .15, 0, .06, "b"); sign(q, x0 + .1, x1 - .1, top + .05, H - .10, row, -.07, .08); q.box(st["ground"], x0 - .02, x1 + .02, -.10, .01, H - .06, H + .05, "b")


def door(q, cx, st, rng, h=2.35):
    """House door with panels, a step and a light above."""
    w = 1.08; x0, x1 = cx - w / 2, cx + w / 2; q.reveal(st["trim"], x0, x1, 0, h, .24); m = st["door"]
    q.box(m, x0, x1, .20, .24, 0, h - .42, "b")
    for a, b in ((x0 + .10, cx - .05), (cx + .05, x1 - .10)):
        for c, d in ((.14, .78), (.90, 1.78)): q.box(m, a, b, .185, .21, c, d, "b")
    q.box(m, x0, x1, .18, .24, h - .42, h - .36, "b"); q.glass(x0, x1, h - .36, h, .21, APART, rng.random()); q.box("StreetBrass", x1 - .12, x1 - .07, .14, .19, .98, 1.10); q.box(st["trim"], x0 - .16, x0, -.05, .01, 0, h + .14, "b"); q.box(st["trim"], x1, x1 + .16, -.05, .01, 0, h + .14, "b"); q.box(st["trim"], x0 - .22, x1 + .22, -.14, .01, h + .14, h + .24, "b"); q.box("StreetStone", x0 - .12, x1 + .12, -.32, .20, 0, .11, "bu")
    return (x0, x1, 0, h)


def passage(q, x0, x1, st, rng, h=2.85, deep=5.6):
    """A covered way through the house. People come and go here. It turns to the side at its end."""
    m = st["ground"]; k = "StreetPlasterGrey"
    q.quad(k, (x0, 0, 0), (x0, deep, 0), (x0, deep, h), (x0, 0, h)); q.quad(k, (x1, deep, 0), (x1, 0, 0), (x1, 0, h), (x1, deep, h)); q.quad(k, (x0, 0, h), (x0, deep, h), (x1, deep, h), (x1, 0, h)); q.quad(k, (x0, deep, 0), (x1, deep, 0), (x1, deep, h), (x0, deep, h)); q.quad("StreetFloor", (x0, 0, .004), (x1, 0, .004), (x1, deep, .004), (x0, deep, .004))
    q.box(st["door"], x0 + .35, x1 - .35, deep - .06, deep, 0, 2.15, "b"); q.box("StreetLamp", (x0 + x1) / 2 - .10, (x0 + x1) / 2 + .10, 2.2, 2.4, h - .07, h, "t")
    for x, s in ((x0, -1), (x1, 1)): q.box(st["trim"], min(x, x + s * .16), max(x, x + s * .16), -.05, .01, 0, h + .16, "b")
    q.box(st["trim"], x0, x1, -.05, .01, h, h + .16, "b")
    return (x0, x1, 0, h)


def roof(q, x0, x1, top, st, rng, depth=9.0):
    kind = st.get("roof", "flat"); tr = st["trim"]
    for i, (p, a, b) in enumerate(((.10, -.42, -.28), (.20, -.28, -.12), (.32, -.12, .02))): q.box(tr, x0, x1, -p, .02, top + a, top + b, "b")
    if kind == "flat":
        q.wall(st["wall"], x0, x1, top, top + .55); q.box(tr, x0 - .02, x1 + .02, -.06, .34, top + .55, top + .63); q.quad("StreetRoof", (x0, .3, top + .3), (x1, .3, top + .3), (x1, depth, top + .3), (x0, depth, top + .3)); z = top + .3
    else:
        h, back = 2.45, 1.35; q.quad("StreetSlate", (x0, -.02, top), (x1, -.02, top), (x1, back, top + h), (x0, back, top + h)); q.quad("StreetRoof", (x0, back, top + h), (x1, back, top + h), (x1, depth, top + h + .5), (x0, depth, top + h + .5)); q.box("StreetZinc", x0, x1, back - .10, back + .08, top + h - .04, top + h + .07); q.box("StreetZinc", x0, x1, -.16, -.02, top + .02, top + .10)
        n = max(1, round((x1 - x0) / 3.1))
        for i in range(n):
            cx = x0 + (x1 - x0) * (i + .5) / n; w, z0 = .55, top + .45; a, b = cx - w, cx + w; z1 = z0 + 1.45; y = .18
            q.wall("StreetZinc", a, b, z0, z1, [(a + .12, b - .12, z0 + .10, z1 - .16)], y); q.quad("StreetZinc", (a, y, z0), (a, y, z1), (a, 1.0, z1), (a, .45, z0)); q.quad("StreetZinc", (b, .45, z0), (b, 1.0, z1), (b, y, z1), (b, y, z0)); q.box("StreetZinc", a - .08, b + .08, y - .12, 1.1, z1, z1 + .07)
            for c, d, e, f in ((a + .12, a + .17, z0 + .10, z1 - .16), (b - .17, b - .12, z0 + .10, z1 - .16), (cx - .025, cx + .025, z0 + .10, z1 - .16)): q.box("StreetWhite", c, d, y - .01, y + .05, e, f, "b")
            q.glass(a + .12, b - .12, z0 + .10, z1 - .16, y + .04, APART, rng.random())
        z = top + h
    for i in range(rng.choice((1, 2))):
        x = rng.uniform(x0 + .8, x1 - .8); y = rng.uniform(1.8, 3.4); q.box(st.get("chimney", "StreetBrickRed"), x - .35, x + .35, y, y + .5, z, z + 1.5, "u"); q.box(tr, x - .40, x + .40, y - .05, y + .55, z + 1.5, z + 1.58)
        for s in (-.15, .15): q.box("StreetTerracotta", x + s - .08, x + s + .08, y + .16, y + .34, z + 1.58, z + 1.95)
    for x, s in ((x0, "l"), (x1, "r")):
        a, b = ((x, depth, 0), (x, 0, 0)) if s == "l" else ((x, 0, 0), (x, depth, 0)); e = z if kind == "flat" else top; q.quad(st["wall"], a, b, (b[0], b[1], e), (a[0], a[1], e))
        if kind != "flat": q.quad(st["wall"], *(((x, .0, top), (x, 1.35, top + 2.45), (x, depth, top + 2.9), (x, depth, top)) if s == "r" else ((x, depth, top), (x, depth, top + 2.9), (x, 1.35, top + 2.45), (x, .0, top)))[::1])


STYLES = dict(
    brick=dict(wall="StreetBrickRed", trim="StreetStone", frame="StreetWhite", ground="StreetStone", shopframe="StreetGreen", door="StreetGreen", surround="lintel", roof="flat"),
    dark=dict(wall="StreetBrickDark", trim="StreetStone", frame="StreetWhite", ground="StreetPlasterDark", shopframe="StreetDark", door="StreetRed", surround="lintel", roof="flat", bars=False),
    ochre=dict(wall="StreetPlasterOchre", trim="StreetStone", frame="StreetWhite", ground="StreetStone", shopframe="StreetBlue", door="StreetBlue", surround="frame", roof="mansard", shutters="StreetShutterGreen"),
    rose=dict(wall="StreetPlasterRose", trim="StreetPlasterWhite", frame="StreetWhite", ground="StreetPlasterWhite", shopframe="StreetRed", door="StreetDark", surround="frame", roof="mansard"),
    white=dict(wall="StreetPlasterWhite", trim="StreetStone", frame="StreetDark", ground="StreetPlasterGrey", shopframe="StreetDark", door="StreetDark", surround="none", roof="flat", bars=False),
    green=dict(wall="StreetPlasterGreen", trim="StreetPlasterWhite", frame="StreetWhite", ground="StreetPlasterWhite", shopframe="StreetGreen", door="StreetGreen", surround="frame", roof="mansard", shutters="StreetWhite"),
    grey=dict(wall="StreetPlasterGrey", trim="StreetPlasterWhite", frame="StreetWhite", ground="StreetStone", shopframe="StreetDark", door="StreetBlue", surround="frame", roof="mansard"))


def house(q, x0, x1, floors, style, seed, ground=("door",), G=3.6, F_=3.12, start=0, win=(1.05, 1.72), sides=True):
    """One house. ground lists what fills the street level from left to right: ("shop", width, sign row, kind, awning colours), ("door", width), ("passage", x), ("shutter", width, row)."""
    st = dict(STYLES[style]); rng = random.Random(seed); at = x0
    if start == 0:
        holes = []; left = x1 - x0 - sum(g[1] for g in ground if len(g) > 1 and g[0] != "wall"); free = [g for g in ground if len(g) == 1 or g[0] == "wall"]
        for g in ground:
            w = g[1] if len(g) > 1 and g[0] != "wall" else left / max(1, len(free)); a, b = at, at + w; at = b
            if g[0] == "shop": shopfront(q, a, b, G, st, g[2], rng, g[3], g[4] if len(g) > 4 else 1, g[5] if len(g) > 5 else None)
            elif g[0] == "shutter": shutterfront(q, a, b, G, st, g[2], rng)
            elif g[0] == "passage": q.wall(st["ground"], a, b, 0, G, [passage(q, a + .0 + (w - 1.8) / 2, b - (w - 1.8) / 2, st, rng)])
            elif g[0] == "door": q.wall(st["ground"], a, b, 0, G, [door(q, (a + b) / 2, st, rng)])
            else:
                n = max(1, round(w / 2.4)); hs = []
                for i in range(n): c = a + w * (i + .5) / n; window(q, c, 1.05, 1.05, 1.55, dict(st, wall=st["ground"], surround="none"), rng, APART); hs.append((c - .525, c + .525, 1.05, 2.60))
                q.wall(st["ground"], a, b, 0, G, hs)
        q.box(st["trim"], x0, x1, -.09, .01, G - .05, G + .16, "b"); q.box("StreetStone", x0, x1, -.03, .01, 0, .30, "b")
    top = G + floors * F_; n = max(2, round((x1 - x0) / 2.35)); w, h = win; w = min(w, (x1 - x0) / n * .55); holes = []; bal = rng.random() < .6 and style != "dark"; col = rng.randrange(n)
    for f in range(floors):
        for i in range(n):
            cx = x0 + (x1 - x0) * (i + .5) / n; b = bal and f > 0 and (i + col) % 2 == 0 and f < 3; z = G + f * F_ + (.10 if b else .82); hh = 2.42 if b else h - (.18 if f == floors - 1 else 0)
            window(q, cx, z, w * (1.12 if b else 1), hh, st, rng, APART, b); ww = w * (1.12 if b else 1) / 2; holes.append((cx - ww, cx + ww, z, z + hh))
        if f and style in ("rose", "grey", "green"): q.box(st["trim"], x0, x1, -.045, .01, G + f * F_ - .06, G + f * F_ + .06, "b")
    q.wall(st["wall"], x0, x1, G + (.16 if start == 0 else 0), top, holes)
    if style in ("ochre", "rose", "green"):
        for x, s in ((x0, 1), (x1, -1)):
            for i in range(int((top - G - .5) / .62)): z = G + .25 + i * .62; d = .42 if i % 2 else .30; q.box(st["trim"], min(x, x + s * d), max(x, x + s * d), -.025, .01, z, z + .50, "b")
    roof(q, x0, x1, top, st, rng)
    # A drainpipe where two houses meet.
    p = x1 - .10; q.box("StreetZinc", p - .045, p + .045, -.14, -.05, .25 if start == 0 else G, top - .35, "bu")
    for i in range(int(top / 2.4)): z = (0 if start == 0 else G) + 1.2 + i * 2.4; q.box("StreetZinc", p - .06, p + .06, -.15, .0, z, z + .05)


RED, BLUE, GREEN, WHITE = "StreetClothRed", "StreetClothBlue", "StreetClothGreen", "StreetClothWhite"


def home():
    """Three floors above our own shop, and the board that carries its name."""
    q = Mesh(); a, b = HOME; house(q, a, b, 3, "brick", 11, G=3.52, start=1)
    q.box("StreetSignBoard", a, b, -.17, .02, 2.74, 3.44, "b"); q.box("StreetStone", a - .0, b + .0, -.26, .02, 3.44, 3.56, "b"); q.box("StreetIron", a, b, -.19, -.15, 2.70, 2.74, "b")
    for l, r in ((a, a + .24), (-5.24, -4.93), (b - .24, b)): q.box("StreetStone", l, r, -.12, .02, 0, 2.74, "b")
    return q.make("Home")


def vacant():
    """The empty unit next door, before it is rented: papered windows."""
    q = Mesh(); x0, x1 = -12.91, -5.24; rng = random.Random(3); fr = "StreetIron"; n = 5; q.box(fr, x0, x1, .0, .06, 0, .09, "b"); q.box(fr, x0, x1, .0, .06, 2.62, 2.74, "b"); q.box(fr, x0, x1, .0, .06, 2.08, 2.14, "b")
    for i in range(n + 1): x = x0 + (x1 - x0) * i / n; q.box(fr, x - .03, x + .03, .0, .06, .09, 2.62, "b")
    for i in range(n):
        a, b = x0 + (x1 - x0) * i / n + .03, x0 + (x1 - x0) * (i + 1) / n - .03; q.glass(a, b, .09, 2.08, .03, PAPER, (i + .5) / n); q.glass(a, b, 2.14, 2.62, .03, PAPER, (i + .3) / n)
    m = (x0 + x1) / 2; q.quad("StreetToLet", (m - .52, -.004, .82), (m + .52, -.004, .82), (m + .52, -.004, 1.86), (m - .52, -.004, 1.86), [(0, 0), (1, 0), (1, 1), (0, 1)]); return q.make("Vacant")


def left():
    """Our side of the street, seen from the shop to the left (smaller x)."""
    q = Mesh()
    house(q, -17.95, HOME[0], 2, "white", 21, (("passage", 1.86), ("shutter", 2.94, 5)))
    house(q, -26.6, -17.95, 3, "ochre", 22, (("shop", 5.6, 1, SHOP, 1, (RED, WHITE)), ("door", 1.9), ("wall",)))
    house(q, -34.0, -26.6, 4, "dark", 23, (("wall",), ("door", 1.9), ("wall",)))
    return q.make("HousesLeft")


def right():
    q = Mesh()
    house(q, HOME[1], 12.05, 3, "grey", 31, (("shop", 4.95, 2, SHOP, -1), ("passage", 1.95)))
    house(q, 12.05, 21.2, 2, "green", 32, (("door", 1.9), ("shop", 7.25, 3, SHOP, 1, (GREEN, WHITE))))
    house(q, 21.2, 34.0, 3, "brick", 33, (("wall",), ("door", 1.9), ("shop", 5.2, 11, SHOP)))
    return q.make("HousesRight")


def across():
    """The other side. Modelled facing -Y like the rest and turned round in the game."""
    q = Mesh(); W_ = (WHITE,)
    house(q, -34.0, -24.4, 3, "green", 41, (("wall",), ("door", 1.9), ("wall",)))
    house(q, -24.4, -14.6, 4, "brick", 42, (("shop", 4.2, 6, DARK), ("door", 1.9), ("shop", 3.7, 7, SHOP)))
    house(q, -14.6, -6.9, 3, "rose", 43, (("door", 1.9), ("shop", 5.8, 9, SHOP, 1, (GREEN, WHITE))))
    house(q, -6.9, 3.3, 3, "ochre", 44, (("shop", 6.6, 0, SHOP, -1, (BLUE, WHITE)), ("door", 1.9), ("wall",)))
    house(q, 3.3, 12.6, 4, "grey", 45, (("shop", 4.6, 4, SHOP), ("door", 1.9), ("shop", 2.8, 10, SHOP)))
    house(q, 12.6, 22.2, 3, "dark", 46, (("door", 1.9), ("shop", 7.7, 8, SHOP, -1)))
    house(q, 22.2, 34.0, 3, "white", 47, (("wall",), ("door", 1.9), ("wall",)))
    return q.make("HousesAcross")


def ends():
    """Houses that close the view at both ends of the street."""
    q = Mesh()
    house(q, -21.0, -11.2, 3, "rose", 51, (("wall",), ("door", 1.9), ("wall",))); house(q, -11.2, .2, 4, "brick", 52, (("shop", 5.0, 13, SHOP), ("door", 1.9), ("wall",))); house(q, .2, 10.4, 3, "white", 53, (("wall",), ("door", 1.9), ("wall",))); house(q, 10.4, 21.0, 3, "ochre", 54, (("door", 1.9), ("wall",)))
    return q.make("HousesEnd")


# ---- small things

def SM(n, c=(.5, .5, .5)): return material(n, c)


def tree(seed, name, H=5.8, R=1.8, cards=1150):
    """A city tree: branching trunk, and leaf cards spread over the crown."""
    rng = random.Random(seed); parts = []; tips = []; bark = SM("StreetBark")
    def grow(p, d, length, r, level):
        pts = [p]; n = 4; v = d.normalized()
        for i in range(n):
            v = (v + Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-.2, .5))) * (.10 if level == 0 else .20)).normalized(); pts.append(pts[-1] + v * length / n)
        cu = bpy.data.curves.new("limb", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = 1; cu.bevel_resolution = 1 if level else 3; cu.resolution_u = 3; s = cu.splines.new("NURBS" if False else "POLY"); s.points.add(n)
        for i, q in enumerate(pts): s.points[i].co = (*q, 1); s.points[i].radius = r * (1 - .42 * i / n)
        o = bpy.data.objects.new("limb", cu); bpy.context.scene.collection.objects.link(o); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); me.materials.clear(); me.materials.append(bark); o = bpy.data.objects.new("limb", me); bpy.context.scene.collection.objects.link(o); shade(o, 70); parts.append(o)
        if level >= 2: tips.extend(pts[1:]); return
        k = 5 if level == 0 else 4
        for i in range(k):
            a = 2 * math.pi * (i + rng.random() * .5) / k; t = rng.uniform(.62, 1.0) if level == 0 else rng.uniform(.45, 1); j = min(n - 1, int(t * n)); base = pts[j].lerp(pts[j + 1], t * n - j); out = Vector((math.cos(a), math.sin(a), rng.uniform(.45, 1.1) if level == 0 else rng.uniform(.0, .7))); grow(base, out, length * (.62 if level == 0 else .60), r * .48, level + 1)
        if level == 0: grow(pts[-1], Vector((rng.uniform(-.2, .2), rng.uniform(-.2, .2), 1)), length * .55, r * .52, 1)
    grow(Vector((0, 0, 0)), Vector((0, 0, 1)), H * .48, .085, 0)
    q = Mesh(); mid = Vector((0, 0, H * .66)); hz = H * .33
    for i in range(cards):
        if tips and rng.random() < .55: c = rng.choice(tips) + Vector([rng.gauss(0, .22) for _ in range(3)])
        else:
            d = Vector([rng.gauss(0, 1) for _ in range(3)]).normalized() * rng.uniform(.55, 1.0) ** .5; c = mid + Vector((d.x * R, d.y * R, d.z * hz))
        e = c - mid; k = math.sqrt((e.x / R) ** 2 + (e.y / R) ** 2 + (e.z / hz) ** 2)
        if k > 1.05: c = mid + e / k * rng.uniform(.9, 1.03)
        if c.z < H * .36: continue
        s = rng.uniform(.15, .25); n = Vector([rng.gauss(0, 1) for _ in range(3)]).normalized(); a = n.orthogonal().normalized(); b = n.cross(a); u, v = rng.choice((0, .5)), rng.choice((0, .5)); uv = [(u, v), (u + .5, v), (u + .5, v + .5), (u, v + .5)]
        pts = [tuple(c - a * s - b * s), tuple(c + a * s - b * s), tuple(c + a * s + b * s), tuple(c - a * s + b * s)]; q.quad("StreetLeaves", *pts, uv, (rng.random(), min(1, max(0, (c.z - 1.6) / 4))))
    parts.append(q.make("leaves")); return join(name, parts)


def grate():
    """Iron ring round the foot of a tree."""
    q = Mesh(); s = .75; m = "StreetIron"
    for i in range(15):
        x = -s + .05 + i * (2 * s - .1) / 14
        for a, b in ((-s, -.17), (.17, s)) if abs(x) < .2 else ((-s, s),): q.box(m, x - .03, x + .03, a, b, .001, .016, "u")
    for y in (-s, -.35, .35, s - .05): q.box(m, -s, s, y, y + .05, .001, .018, "u")
    q.quad("StreetSoil", (-s, -s, .0015), (s, -s, .0015), (s, s, .0015), (-s, s, .0015)); return q.make("TreeGrate")


def bollard():
    m = SM("StreetIron"); return join("Bollard", [cylinder("b", .055, .92, (0, 0, .46), m, segs=20, bevel=.008), cylinder("c", .070, .10, (0, 0, .86), m, segs=20, bevel=.02), cylinder("r", .058, .05, (0, 0, .74), SM("StreetWhite"), segs=20), cylinder("f", .085, .05, (0, 0, .025), m, segs=20, bevel=.01)])


def parasol():
    q = Mesh(); R, z0, z1, n = 1.45, 2.18, 2.72, 8; cloth = WHITE
    for i in range(n):
        a, b = 2 * math.pi * (i + .5) / n, 2 * math.pi * (i + 1.5) / n; p, r = (R * math.cos(a), R * math.sin(a), z0), (R * math.cos(b), R * math.sin(b), z0); t = (0, 0, z1); m = tuple((Vector(p) + Vector(r)) / 2 * .97 + Vector((0, 0, .03 * z0 * 0)))
        q.quad(BLUE if i % 2 else WHITE, p, r, t, t); q.quad(BLUE if i % 2 else WHITE, r, p, t, t); q.quad(BLUE if i % 2 else WHITE, (p[0], p[1], z0 - .16), (r[0], r[1], z0 - .16), r, p); q.quad(BLUE if i % 2 else WHITE, (r[0], r[1], z0 - .16), (p[0], p[1], z0 - .16), p, r)
    o = q.make("cloth"); w = SM("Oak"); parts = [o, cylinder("pole", .024, 2.62, (0, 0, 1.36), w, segs=14), cylinder("base", .27, .07, (0, 0, .035), SM("StreetStone"), segs=28, bevel=.012), cylinder("tube", .032, .30, (0, 0, .2), SM("StreetIron"), segs=14)]
    for i in range(n): a = 2 * math.pi * (i + .5) / n; parts.append(tube("rib", [(0, 0, z1 - .06), (R * .98 * math.cos(a), R * .98 * math.sin(a), z0 - .01)], .007, w, 2))
    return join("Parasol", parts)


def umbrella(name, cloth):
    """Open umbrella. Origin at the grip."""
    q = Mesh(); R, n, rings = .53, 8, 4; m, k = SM(cloth), SM("BlackPlastic")
    def at(i, j):
        a = 2 * math.pi * i / n; t = j / rings; return (R * t * math.cos(a), R * t * math.sin(a), .98 - .23 * t ** 2.1)
    for i in range(n):
        for j in range(rings):
            pts = [at(i, j), at(i, j + 1), at(i + 1, j + 1), at(i + 1, j)]
            q.quad(cloth, *pts); q.quad(cloth, *[(x, y, z - .004) for x, y, z in reversed(pts)])
    o = q.make("cloth"); shade(o, 40); P = [o, cylinder("pole", .0055, 1.02, (0, 0, .49), SM("Chrome"), segs=10), cylinder("grip", .013, .13, (0, 0, 0), k, segs=12, bevel=.004), tube("hook", [(0, 0, -.06), (0, 0, -.10), (.02, 0, -.125), (.045, 0, -.11)], .011, k, 3)]
    for i in range(n): a = 2 * math.pi * i / n; P.append(tube("rib", [(0, 0, .72), (R * .5 * math.cos(a), R * .5 * math.sin(a), .92)], .0022, SM("Chrome"), 1))
    return join(name, P)


def bicycle(name="Bicycle", paint="StreetBikeRed"):
    """Side view along x; the front wheel is at +x."""
    m, k, c, r = SM(paint), SM("BlackPlastic"), SM("Chrome"), SM("Rubber"); R = .335; F1, B1 = (.54, 0, R), (-.50, 0, R); P = []
    for w in (F1, B1):
        bpy.ops.mesh.primitive_torus_add(major_radius=R - .016, minor_radius=.017, major_segments=40, minor_segments=8, location=w, rotation=(math.pi / 2, 0, 0)); t = bpy.context.object; t.data.materials.append(r); shade(t, 60); P.append(t); bpy.ops.mesh.primitive_torus_add(major_radius=R - .038, minor_radius=.009, major_segments=40, minor_segments=6, location=w, rotation=(math.pi / 2, 0, 0)); t = bpy.context.object; t.data.materials.append(c); shade(t, 60); P.append(t); P.append(cylinder("hub", .022, .07, w, c, "Y", 12))
        for i in range(16): a = 2 * math.pi * i / 16; P.append(tube("spoke", [(w[0], (-.02 if i % 2 else .02), w[2]), (w[0] + (R - .04) * math.cos(a), 0, w[2] + (R - .04) * math.sin(a))], .0014, c, 1))
    crank, seat, head = (-.08, 0, .28), (-.24, 0, .80), (.40, 0, .84); low = (.42, 0, .74)
    for a, b, q in ((crank, seat, .015), (seat, head, .015), (crank, low, .018), (low, (.385, 0, .90), .018), (B1, crank, .010), (B1, (-.235, 0, .77), .008)): P.append(tube("tube", [a, b], q, m, 1))
    P += [tube("fork", [low, (.455, 0, .55), F1], .011, m, 4), tube("post", [seat, (-.265, 0, .92)], .012, c, 1), tube("stem", [(.385, 0, .90), (.37, 0, 1.0), (.40, 0, 1.02)], .012, c, 3), tube("bar", [(.30, -.28, 1.04), (.40, -.18, 1.03), (.41, 0, 1.02), (.40, .18, 1.03), (.30, .28, 1.04)], .010, c, 4)]
    for y in (-.25, .25): P.append(cylinder("grip", .015, .11, (.32, y, 1.037), k, "X", 12))
    P += [box("saddle", (.25, .13, .05), (-.29, 0, .945), k, .024, 3), box("nose", (.14, .05, .04), (-.16, 0, .945), k, .018, 3), cylinder("ring", .085, .006, (-.08, -.045, .28), c, "Y", 28), tube("chain", [(-.08, -.045, .365), (-.50, -.045, .375)], .004, k, 1), tube("chain", [(-.08, -.045, .195), (-.50, -.045, .295)], .004, k, 1)]
    for s in (-1, 1): P.append(tube("crank", [(-.08, s * .05, .28), (-.08 + s * .12, s * .06, .28 - s * .10)], .008, c, 1)); P.append(box("pedal", (.09, .07, .018), (-.08 + s * .12, s * .11, .28 - s * .10), k, .004))
    for w, a0, a1 in ((F1, 20, 150), (B1, 40, 190)): pts = [(w[0] + (R + .022) * math.cos(math.radians(a)), 0, w[2] + (R + .022) * math.sin(math.radians(a))) for a in range(a0, a1 + 1, 13)]; P.append(tube("guard", pts, .011, m, 3))
    P += [box("rack", (.30, .11, .010), (-.55, 0, .735), k, .004), tube("stay", [(-.67, 0, .73), (-.50, 0, .34)], .005, k, 1), box("lamp", (.05, .05, .06), (.47, 0, .93), k, .015)]
    return join(name, P)


def rack():
    m = SM("StreetSteel"); return join("BikeRack", [tube("hoop", [(-.36, 0, 0), (-.36, 0, .62), (-.30, 0, .78), (0, 0, .82), (.30, 0, .78), (.36, 0, .62), (.36, 0, 0)], .022, m, 6), cylinder("f", .055, .012, (-.36, 0, .006), m, segs=18), cylinder("f", .055, .012, (.36, 0, .006), m, segs=18)])


def handcart():
    """Flat trolley the courier pushes. The handle is at the back (+Y)."""
    k, s = SM("BlackPlastic"), SM("StreetSteel"); P = [box("deck", (.62, .92, .04), (0, 0, .20), SM("StreetBlue"), .012), tube("bow", [(-.27, .44, .21), (-.27, .50, .92), (-.20, .515, 1.0), (.20, .515, 1.0), (.27, .50, .92), (.27, .44, .21)], .014, s, 5)]
    for x in (-.22, .22):
        for y in (-.34, .34): P += [cylinder("wheel", .075, .035, (x, y, .075), SM("Rubber"), "X", 20, .008), box("fork", (.055, .05, .10), (x, y, .13), s, .005)]
    return join("Handcart", P)


def parking_sign():
    """Blue sign with a white P on a pole, and a small plate below it."""
    from gear import text
    from tools import slab
    b, w, s, k = SM("StreetParking"), SM("StreetWhite"), SM("StreetSteel"), SM("StreetIron"); up = Matrix.Rotation(math.pi / 2, 4, "X"); P = [cylinder("pole", .030, 2.72, (0, 0, 1.36), s, segs=20), cylinder("cap", .033, .02, (0, 0, 2.73), k, segs=20), cylinder("foot", .075, .03, (0, 0, .015), k, segs=24, bevel=.008)]
    def flat(o, z, y): o.matrix_world = Matrix.Translation((0, y, z)) @ up @ o.matrix_world; bpy.context.view_layer.update(); o.data.transform(o.matrix_world); o.matrix_world = Matrix(); P.append(o)
    flat(slab(.50, .50, .004, .045, w, 0, .001), 2.42, -.036); flat(slab(.465, .465, .0055, .035, b, 0, .001), 2.42, -.036)
    flat(slab(.50, .17, .004, .025, w, 0, .001), 2.05, -.036)
    for t, size, z, m in (("P", .40, 2.42, w), ("2 hours free", .070, 2.05, k)): flat(text("t", t, size, (0, 0, 0), m, extrude=.0004), z, -.0422)
    for z in (2.30, 2.54, 2.05): P.append(cylinder("clip", .037, .03, (0, 0, z), s, segs=20))
    return join("ParkingSign", P)


JOBS = [("Street", f) for f in (home, vacant, left, right, across, ends, lambda: tree(7, "Tree1"), lambda: tree(19, "Tree2", 5.3, 1.6, 980), grate, bollard, parasol, bicycle, lambda: bicycle("Bicycle2", "StreetBikeBlue"), rack, parking_sign, handcart, lambda: umbrella("Umbrella1", "StreetClothBlack"), lambda: umbrella("Umbrella2", "StreetClothRed"), lambda: umbrella("Umbrella3", "StreetClothTeal"))]
