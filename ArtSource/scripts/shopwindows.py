"""What stands behind the windows of the shops in the street. Every shop is a small set, rendered as three pictures: the window display,
the middle of the room and its back wall. In the game the pictures stand one behind the other, so they move against each other when
someone walks past. x runs along the window, y is the depth behind the glass, z is up. Args: outDir part count samples [row,row...]"""
import sys, random
sys.path.insert(0, __file__.rsplit("shopwindows.py", 1)[0])
from extras import *

H, DEEP, SIZE = 3.0, 4.2, (1280, 640)
SLABS = ((.05, .98), (.98, 3.05), (3.05, 4.6))
# Row of the sign picture: function, width of the shop. The same rows are used in street.py.
WIDTHS = {0: 6.6, 1: 5.6, 2: 4.95, 3: 7.25, 4: 4.6, 7: 3.7, 8: 7.7, 9: 5.8, 10: 2.8, 11: 5.2, 13: 5.0}
Rx, Ry, Rz = (lambda a: Matrix.Rotation(math.radians(a), 4, "X")), (lambda a: Matrix.Rotation(math.radians(a), 4, "Y")), (lambda a: Matrix.Rotation(math.radians(a), 4, "Z"))
R = random.Random(1)
MESH = {}

WOOD, DARKWOOD, PALE = (.36, .20, .10), (.13, .065, .035), (.62, .47, .31)
CREAM, WHITE, BLACK, BRASS, STEEL = (.80, .72, .58), (.84, .83, .80), (.018, .018, .02), (.72, .47, .16), (.62, .62, .63)
LEAF = [(.06, .17, .05), (.09, .23, .06), (.05, .14, .07), (.13, .25, .07)]
MUTED = [(.45, .09, .06), (.07, .16, .28), (.62, .44, .12), (.13, .25, .16), (.60, .55, .44), (.10, .10, .11), (.42, .20, .09), (.25, .10, .22), (.12, .33, .36), (.68, .30, .10)]
GAY = [(.75, .06, .05), (.05, .28, .68), (.85, .55, .04), (.10, .50, .16), (.80, .25, .45), (.85, .30, .04), (.35, .12, .55), (.05, .52, .55)]


def look(name):
    """Materials that take their colour from the object, so one shape serves for many things."""
    if name in bpy.data.materials: return bpy.data.materials[name]
    rough, metal, emit = dict(Matt=(.75, 0, 0), Silk=(.38, 0, 0), Gloss=(.14, 0, 0), Metal=(.24, 1, 0), Lamp=(.5, 0, 5.0), Glow=(.5, 0, 1.1), Neon=(.5, 0, 1.5))[name]
    m = material(name, rough=rough, metal=metal); nt = m.node_tree; b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"); i = nt.nodes.new("ShaderNodeObjectInfo")
    nt.links.new(i.outputs["Color"], b.inputs["Base Color"])
    if emit: nt.links.new(i.outputs["Color"], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = emit
    return m


def keep(key, make):
    """Builds a shape once and keeps only its mesh."""
    if key not in MESH:
        o = make(); apply(o); MESH[key] = o.data; bpy.data.objects.remove(o)
        if not MESH[key].materials: MESH[key].materials.append(look("Matt"))
    return MESH[key]


def lathe(points, segs=28):
    """Turned shape from (radius, height) pairs."""
    v, f = [], []
    for r, z in points: v += [(r * math.cos(2 * math.pi * i / segs), r * math.sin(2 * math.pi * i / segs), z) for i in range(segs)]
    for k in range(len(points) - 1):
        for i in range(segs): j = (i + 1) % segs; f.append((k * segs + i, k * segs + j, (k + 1) * segs + j, (k + 1) * segs + i))
    me = bpy.data.meshes.new("lathe"); me.from_pydata(v, [], f); o = bpy.data.objects.new("lathe", me); bpy.context.scene.collection.objects.link(o); shade(o, 50); return o


def torus(R0, r, segs=48, name="torus"):
    bpy.ops.mesh.primitive_torus_add(major_radius=R0, minor_radius=r, major_segments=segs, minor_segments=10); o = bpy.context.object; shade(o, 80); return o


SHAPES = dict(
    cube=lambda: box("cube", (1, 1, 1)), soft=lambda: box("soft", (1, 1, 1), bevel=.06, segs=3), cyl=lambda: cylinder("cyl", .5, 1, segs=36, bevel=.012), cone=lambda: cylinder("cone", .5, 1, r2=.28, segs=36),
    ball=lambda: lathe([(.5 * math.sin(math.pi * i / 16), -.5 * math.cos(math.pi * i / 16)) for i in range(17)]),
    loaf=lambda: cushion("loaf", (1, 1, 1), (0, 0, 0), None, .34, .06), cup=lambda: lathe([(0, 0), (.026, 0), (.036, .02), (.041, .07), (.038, .07), (.03, .02), (0, .012)]),
    bottle=lambda: lathe([(0, 0), (.036, 0), (.038, .01), (.038, .19), (.030, .225), (.014, .25), (.013, .31), (0, .312)]), jar=lambda: lathe([(0, 0), (.05, 0), (.055, .02), (.055, .15), (.045, .165), (.05, .17), (.05, .195), (0, .2)]),
    pot=lambda: lathe([(0, 0), (.36, 0), (.5, .9), (.54, .9), (.54, 1), (.47, 1), (.45, .86), (0, .86)]), bucket=lambda: lathe([(0, 0), (.38, 0), (.5, .98), (.52, 1), (.47, .98), (0, .8)]),
    glass=lambda: lathe([(0, 0), (.034, 0), (.034, .004), (.004, .01), (.004, .09), (.03, .11), (.038, .15), (.033, .20), (.031, .20), (.034, .15), (0, .10)]),
    shade=lambda: lathe([(.03, .17), (.05, .15), (.17, .0), (.165, .0), (.045, .14), (.03, .16)]), ring=lambda: torus(1, .035), wheel=lambda: wheel(), frame=lambda: frame(), gear=lambda: gear_(), specs=lambda: specs(), torso=lambda: lathe([(0, 0), (.150, 0), (.155, .06), (.135, .18), (.150, .30), (.178, .42), (.185, .50), (.165, .57), (.085, .615), (.052, .63), (.050, .70), (.035, .73), (0, .74)]),
    leaf=lambda: leaf(), jacket=lambda: cushion("jacket", (.09, .44, .92), (0, 0, 0), None, .04, .012), seat=lambda: seat_())


def put(shape, x, y, z, s=1, c=(.5, .5, .5), mat="Matt", rz=0, rx=0, ry=0):
    """One more thing in the shop."""
    me = keep(shape, SHAPES[shape]); o = bpy.data.objects.new(shape, me); s = (s, s, s) if isinstance(s, (int, float)) else s
    o.matrix_world = Matrix.Translation((x, y, z)) @ Rz(rz) @ Rx(rx) @ Ry(ry) @ Matrix.Diagonal((*s, 1)); o.color = (*c, 1); bpy.context.scene.collection.objects.link(o)
    if me.materials: o.material_slots[0].link = "OBJECT"; o.material_slots[0].material = look(mat)
    return o


def bar(x0, x1, y0, y1, z0, z1, c, mat="Matt", soft=False): return put("soft" if soft else "cube", (x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2, (x1 - x0, y1 - y0, z1 - z0), c, mat)
def vary(c, k=.18): f = 1 + R.uniform(-k, k); return tuple(min(1, max(.005, v * f * (1 + R.uniform(-.05, .05)))) for v in c)
def ink(name, c, emit=0): return material("Ink" + name, c, .6, emit=emit)
def words(s, size, x, y, z, m, align="CENTER", weight="Bold"): return text("t", s, size, (x, y, z), m, (math.pi / 2, 0, 0), .001, align, weight)


# ---- shapes that need more than one step

def wheel():
    p = [torus(.33, .019, 56), torus(.305, .009, 56)]
    for i in range(20): a = i * math.pi / 10; p.append(tube("s", [(0, 0, 0), (.30 * math.cos(a), .30 * math.sin(a), 0)], .0016, None, 1))
    p.append(cylinder("hub", .022, .07, segs=16)); o = join("wheel", p); o.data.transform(Rx(90)); o.data.materials.clear(); return o


def frame():
    a, b, c, d, e, f = (-.52, 0, .34), (-.08, 0, .29), (-.20, 0, .80), (.36, 0, .84), (.39, 0, .70), (.53, 0, .34)
    o = join("frame", [tube("f", [p, q], r, None, 1) for p, q, r in ((b, c, .017), (c, d, .015), (b, e, .019), (a, b, .010), (a, c, .009), (d, e, .020), (e, f, .013))]); o.data.materials.clear(); return o


def gear_():
    p = [cushion("saddle", (.27, .13, .05), (-.23, 0, .93), None, .024, .008), tube("post", [(-.20, 0, .80), (-.225, 0, .91)], .013, None, 1), tube("stem", [(.36, 0, .84), (.35, 0, .95), (.41, 0, .97)], .012, None, 2), tube("bar", [(.40, -.27, .98), (.42, 0, .97), (.40, .27, .98)], .013, None, 3), cylinder("ring", .085, .012, (-.08, -.05, .29), None, "Y", 30), tube("crank", [(-.08, -.07, .29), (-.02, -.09, .14)], .009, None, 1), tube("chain", [(-.08, -.05, .375), (-.52, -.05, .385)], .005, None, 1), tube("chain", [(-.08, -.05, .205), (-.52, -.05, .295)], .005, None, 1)]
    o = join("gear", p); o.data.materials.clear(); return o


def specs():
    p = []
    for s in (-1, 1): t = torus(.024, .0028, 28); t.data.transform(Matrix.Translation((s * .032, 0, 0)) @ Rx(90) @ Matrix.Diagonal((1.12, .92, 1, 1))); p += [t, tube("arm", [(s * .058, 0, .008), (s * .064, .02, .008), (s * .062, .12, -.004)], .0022, None, 2)]
    o = join("specs", p + [tube("bridge", [(-.009, 0, .005), (0, -.003, .009), (.009, 0, .005)], .0024, None, 2)]); o.data.materials.clear(); return o


def leaf():
    """A bent leaf of length 1 that points along x."""
    v, f, n = [], [], 7
    for i in range(n + 1): t = i / n; w = .17 * math.sin(math.pi * min(1, t * .94 + .06)) ** .8; z = .32 * t - .62 * t * t; v += [(t, -w, z + .05), (t, 0, z), (t, w, z + .05)]
    for i in range(n): a = i * 3; f += [(a, a + 3, a + 4, a + 1), (a + 1, a + 4, a + 5, a + 2)]
    me = bpy.data.meshes.new("leaf"); me.from_pydata(v, [], f); o = bpy.data.objects.new("leaf", me); bpy.context.scene.collection.objects.link(o); shade(o, 90); return o


def seat_():
    """Bentwood chair, facing -y."""
    p = [cylinder("s", .20, .03, (0, 0, .46), None, segs=32, bevel=.01)] + [tube("l", [(x * .15, y * .15, .45), (x * .19, y * .19, 0)], .013, None, 1) for x in (-1, 1) for y in (-1, 1)]
    p += [tube("b", [(-.19, .15, .45), (-.19, .20, .75), (0, .22, .92), (.19, .20, .75), (.19, .15, .45)], .013, None, 5), tube("b", [(-.12, .17, .46), (-.11, .20, .68), (0, .21, .80), (.11, .20, .68), (.12, .17, .46)], .010, None, 5)]
    o = join("seat", p); o.data.materials.clear(); return o


# ---- things that several shops have

def room(W, wall, floor=(.20, .12, .07), low=None, low_h=1.1, ceiling=(.70, .68, .64)):
    bar(-.1, W + .1, DEEP, DEEP + .1, 0, H, wall); bar(-.1, 0, -.2, DEEP, 0, H, wall); bar(W, W + .1, -.2, DEEP, 0, H, wall); bar(-.1, W + .1, -.2, DEEP, -.1, 0, floor, "Silk"); bar(-.1, W + .1, -.2, DEEP, H, H + .1, ceiling)
    if low:
        bar(0, W, DEEP - .02, DEEP, 0, low_h, low, "Silk"); bar(0, W, DEEP - .04, DEEP, low_h, low_h + .05, tuple(v * .6 for v in low), "Silk"); bar(0, W, DEEP - .035, DEEP, 0, .12, tuple(v * .6 for v in low), "Silk")


def lamps(W, power, color=(1, .86, .68), front=1.0):
    n = max(2, round(W / 1.9))
    for i in range(n):
        for y in (1.2, 3.0): area_light((W * (i + .5) / n, y, H - .03), (W * (i + .5) / n, y + .25, 0), .9, power, color)
    area_light((W / 2, -1.6, 2.5), (W / 2, 3, 1.0), W, power * n * .55 * front, tuple(.5 * a + .5 for a in color), 1.6)
    for x in (.25, W - .25): area_light((x, .05, 2.6), (W / 2, 1.0, .7), .5, power * .30, color)


def pendant(x, y, z, c=(.05, .05, .055), lamp=(1, .72, .38), s=1.0):
    put("shade", x, y, z, s, c, "Metal" if max(c) > .3 else "Silk"); put("ball", x, y, z + .01, .10 * s, lamp, "Lamp"); put("cyl", x, y, (z + .16 * s + H) / 2, (.008, .008, H - z - .16 * s), BLACK)
    l = bpy.data.lights.new("p", "POINT"); l.energy, l.color, l.shadow_soft_size = 9 * s, lamp, .06; o = bpy.data.objects.new("p", l); o.location = (x, y, z - .10); bpy.context.scene.collection.objects.link(o)


def bouquet(x, y, z, r, c, n=26, tall=.22):
    """Leaves below, blossoms on top."""
    for i in range(int(n * .8)): a, b = R.uniform(0, 360), R.uniform(-30, 25); put("leaf", x, y, z, (r * R.uniform(.9, 1.5), r * 1.4, r * 1.1), R.choice(LEAF), "Silk", a, 0, b - 45)
    for i in range(n):
        a, k = R.uniform(0, 2 * math.pi), math.sqrt(R.random()); s = r * R.uniform(.30, .50); q = (x + math.cos(a) * k * r, y + math.sin(a) * k * r, z + tall * (1.25 - .55 * k * k) + R.uniform(-.02, .02))
        put("ball", *q, (s, s, s * .72), vary(c, .25), "Matt"); put("ball", q[0], q[1] - s * .2, q[2] + s * .26, s * .36, (.75, .50, .08) if sum(c) > 1.2 else tuple(min(1, v * 1.7 + .03) for v in c), "Matt")


def plant(x, y, z, h, c=(.45, .20, .11), n=15, pot=.26):
    put("pot", x, y, z, (pot, pot, pot * .95), c, "Silk")
    for i in range(n): up = i / n; put("leaf", x, y, z + pot * .9 + up * h * .55, h * R.uniform(.42, .62), R.choice(LEAF), "Silk", i * 137.5 + R.uniform(-15, 15), 0, -30 - 42 * up)


def book(x, y, z, w, h, c, d=.16): put("cube", x, y, z + h / 2, (w, d, h), c, "Silk")


def cover(x, y, z, s, lean=-12, rz=0, kind=None, w=1.0, pal=MUTED):
    """A printed square or book cover that faces the street."""
    a, b, k = R.choice(pal), R.choice(pal), kind if kind is not None else R.randrange(6); M_ = Matrix.Translation((x, y, z)) @ Rz(rz) @ Rx(lean); b = b if b != a else WHITE
    def on(shape, u, v, sx, sz, c, lift=.006): o = put(shape, 0, 0, 0, 1, c, "Silk"); o.matrix_world = M_ @ Matrix.Translation((u * s * w, -lift, (v + .5) * s)) @ (Rx(90) if shape in ("cyl", "ring") else Matrix.Identity(4)) @ Matrix.Diagonal((sx * s * w, sz * s, .004, 1) if shape == "cyl" else (sx * s * w, .004, sz * s, 1))
    o = put("cube", 0, 0, 0, 1, a, "Silk"); o.matrix_world = M_ @ Matrix.Translation((0, 0, s / 2)) @ Matrix.Diagonal((s * w, .010, s, 1))
    if k == 0: on("cyl", 0, .06, .56, .56, b)
    elif k == 1: on("cube", 0, -.22, 1, .34, b)
    elif k == 2: [on("cube", -.36 + i * .24, .05, .11, .60, b if i % 2 else R.choice(pal)) for i in range(4)]
    elif k == 3: on("cyl", -.14, .10, .42, .42, b); on("cyl", .16, .02, .42, .42, R.choice(pal), .010)
    elif k == 4: on("cube", 0, .08, .66, .56, b); on("cube", 0, .08, .40, .30, a, .010)
    else: on("cube", 0, 0, .10, 1, b); on("cube", .18, 0, .05, 1, R.choice(pal))
    on("cube", 0, .40, .62, .055, WHITE if sum(a) < 1.2 else BLACK, .012)


def bike(x, y, z, c, s=1.0, rz=0, lean=0):
    for shape, off, col, m in (("wheel", (-.52, 0, .34), (.03, .03, .032), "Silk"), ("wheel", (.53, 0, .34), (.03, .03, .032), "Silk"), ("frame", (0, 0, 0), c, "Gloss"), ("gear", (0, 0, 0), (.05, .05, .055), "Silk")):
        o = put(shape, 0, 0, 0, 1, col, m); o.matrix_world = Matrix.Translation((x, y, z)) @ Rz(rz) @ Rx(lean) @ Matrix.Diagonal((s, s, s, 1)) @ Matrix.Translation(off)


def teddy(x, y, z, s, c):
    for px, py, pz, r in ((0, 0, .17, .30), (0, -.02, .42, .24), (-.09, 0, .53, .09), (.09, 0, .53, .09), (-.15, -.05, .22, .11), (.15, -.05, .22, .11), (-.10, -.13, .06, .13), (.10, -.13, .06, .13)): put("ball", x + px * s, y + py * s, z + pz * s, r * s, vary(c, .06))
    put("ball", x, y - .125 * s, z + .39 * s, .10 * s, tuple(min(1, v * 1.7) for v in c)); put("ball", x, y - .17 * s, z + .41 * s, .03 * s, BLACK, "Gloss")
    for e in (-1, 1): put("ball", x + e * .045 * s, y - .105 * s, z + .46 * s, .025 * s, BLACK, "Gloss")


def counter(x0, x1, y0, y1, h, c, top, slats=True):
    bar(x0, x1, y0, y1, 0, h - .04, c, "Silk"); bar(x0 - .04, x1 + .04, y0 - .05, y1 + .02, h - .04, h, top, "Gloss")
    if slats: [bar(x0 + i * .11 + .02, x0 + i * .11 + .09, y0 - .015, y0, .06, h - .06, vary(c, .12), "Silk") for i in range(int((x1 - x0) / .11))]


def vitrine(x0, x1, y0, y1, z0, z1, lit=(1, .85, .62)):
    """Glass case; the goods inside are lit from above."""
    for x in (x0, x1): bar(x - .012, x + .012, y0, y0 + .02, z0, z1, STEEL, "Metal")
    bar(x0, x1, y0, y1, z1 - .02, z1, STEEL, "Metal"); bar(x0 + .02, x1 - .02, y0 + .03, y0 + .05, z1 - .03, z1 - .021, lit, "Lamp"); area_light(((x0 + x1) / 2, (y0 + y1) / 2 - .1, z1 - .04), ((x0 + x1) / 2, (y0 + y1) / 2, z0), x1 - x0, 7 * (x1 - x0), lit, .10)


def cake(x, y, z, r, c, top, stand=0):
    if stand: put("cyl", x, y, z + stand / 2, (.03, .03, stand), WHITE, "Gloss"); put("cyl", x, y, z + .006, (r * 1.3, r * 1.3, .012), WHITE, "Gloss"); put("cyl", x, y, z + stand, (r * 2.4, r * 2.4, .014), WHITE, "Gloss"); z += stand + .007
    put("cyl", x, y, z + r * .40, (r * 2, r * 2, r * .8), c, "Silk"); put("cyl", x, y, z + r * .83, (r * 2.03, r * 2.03, r * .1), top, "Silk")
    for i in range(8): a = i * math.pi / 4; put("ball", x + math.cos(a) * r * .75, y + math.sin(a) * r * .75, z + r * .95, r * .24, R.choice(((.55, .03, .04), WHITE, (.55, .03, .04))), "Gloss")


# ---- the shops

def cafe(W):
    room(W, (.66, .55, .40), (.22, .12, .06), (.020, .10, .125), 1.35); lamps(W, 30)
    chalk, warm = ink("Chalk", (.75, .75, .70)), ink("ChalkWarm", (.80, .50, .16))
    for i, (head, rows) in enumerate((("COFFEE", ("Espresso", "Flat white", "Cappuccino", "Latte")), ("CAKE", ("Carrot", "Lemon", "Apple pie", "Brownie")), ("LUNCH", ("Soup", "Quiche", "Bagel", "Salad")))):
        x = 1.0 + i * 1.62; bar(x - .70, x + .70, 4.12, 4.18, 1.92, 2.84, WOOD); bar(x - .66, x + .66, 4.10, 4.13, 1.96, 2.80, (.02, .024, .024)); words(head, .15, x, 4.095, 2.61, warm)
        for k, r in enumerate(rows): words(r, .095, x - .56, 4.095, 2.44 - k * .125, chalk, "LEFT", "Medium"); words(f"{2.4 + R.randrange(20) / 10:.1f}0", .095, x + .56, 4.095, 2.44 - k * .125, chalk, "RIGHT", "Medium")
    bar(.2, W - .9, 3.86, 4.16, 1.62, 1.65, WOOD, "Silk")
    for i in range(34):
        x = .32 + i * (W - 1.35) / 34; k = R.random()
        if k < .62: put("cup", x, 3.98, 1.65, 1.15, R.choice((WHITE, (.05, .20, .25), CREAM)), "Gloss"); put("cup", x, 3.98, 1.72, 1.15, WHITE, "Gloss")
        elif k < .82: put("jar", x, 4.0, 1.65, .95, R.choice(((.30, .17, .08), (.55, .40, .22), (.10, .06, .03))), "Gloss")
        else: put("bottle", x, 4.0, 1.65, .85, R.choice(((.35, .15, .04), (.05, .15, .07))), "Gloss")
    bar(.2, W - .9, 3.55, 4.15, 0, .92, (.05, .13, .15), "Silk"); bar(.15, W - .85, 3.5, 4.16, .92, .96, PALE, "Silk")
    bar(1.5, 2.45, 3.62, 4.05, 1.0, 1.42, (.55, .10, .06), "Gloss"); bar(1.45, 2.5, 3.6, 4.08, 1.42, 1.46, STEEL, "Metal"); bar(1.55, 2.40, 3.58, 3.62, 1.02, 1.16, STEEL, "Metal")
    for x in (1.7, 1.97, 2.25): put("cyl", x, 3.56, 1.2, (.07, .07, .05), STEEL, "Metal"); put("cup", x, 3.56, 1.02, 1.0, WHITE, "Gloss")
    for x in (2.9, 3.2): put("cone", x, 3.8, 1.36, (.17, .17, -.20), (.10, .06, .03), "Gloss"); bar(x - .08, x + .08, 3.7, 3.9, .96, 1.26, BLACK, "Silk")
    counter(.35, W - 1.7, 2.1, 2.7, 1.06, (.10, .16, .16), (.80, .79, .76)); vitrine(2.35, W - 1.8, 2.14, 2.6, 1.06, 1.52)
    for i in range(6): cake(2.6 + i * (W - 4.5) / 5, 2.34, 1.075 + (.10 if i % 2 else 0), .12, R.choice(((.45, .22, .10), (.75, .60, .38), (.20, .09, .05), (.78, .55, .50))), R.choice((WHITE, (.80, .66, .28), (.25, .11, .06))), 0 if i % 2 == 0 else .001)
    bar(.75, 1.15, 2.2, 2.5, 1.06, 1.30, BLACK, "Silk"); bar(1.4, 1.75, 2.25, 2.5, 1.07, 1.10, WOOD); put("jar", 1.95, 2.3, 1.06, 1.1, (.60, .36, .16), "Gloss")
    for x in (1.0, 2.35, 3.7, 5.05): pendant(x, 1.95, 2.02, (.72, .47, .16), s=1.25)
    bar(.25, W - .25, .34, .70, .95, .99, WOOD, "Silk", True)
    for x in (.35, W / 2, W - .35): bar(x - .02, x + .02, .48, .56, 0, .95, BLACK)
    for x in (1.35, 2.25, 4.1, 5.0): put("cyl", x, .84, .70, (.33, .33, .045), PALE, "Silk"); [put("cyl", x + math.cos(a) * .12, .84 + math.sin(a) * .10, .34, (.022, .022, .68), BLACK, "Silk") for a in (.8, 2.4, 3.9, 5.5)]; put("ring", x, .84, .26, (.13, .13, .13), BLACK)
    for x, k in ((1.2, 0), (2.35, 1), (4.0, 0), (5.15, 0)): put("cup", x, .47, .992, 1.1, WHITE, "Gloss"); put("cyl", x, .47, .991, (.13, .13, .006), WHITE, "Gloss")
    bar(2.9, 3.2, .42, .56, .99, 1.0, (.70, .66, .55)); plant(.45, .52, .99, .42, WHITE, 13, .16); plant(W - .5, .52, .99, .46, (.70, .42, .14), 13, .17); put("jar", 3.45, .5, .99, .8, WHITE, "Gloss")


def bakery(W):
    room(W, (.80, .74, .63), (.30, .19, .11), (.72, .70, .65), 1.2); lamps(W, 28); crust = [(.50, .26, .09), (.38, .17, .05), (.62, .38, .16), (.28, .12, .045)]
    words("BREAD", .30, W / 2, 4.12, 2.50, ink("Wood", (.20, .09, .04)))
    for k, z in enumerate((1.10, 1.52, 1.94)):
        bar(.3, W - .3, 3.72, 4.16, z, z + .03, WOOD, "Silk"); bar(.3, W - .3, 3.70, 3.72, z, z + .09, DARKWOOD, "Silk"); x = .55
        while x < W - .5:
            c = R.choice(crust); n = R.randint(2, 4); w = R.uniform(.20, .30) if k != 1 else R.uniform(.12, .16)
            for i in range(n):
                if x > W - .5: break
                put("loaf", x, 3.90, z + .13, (w, .22, w * .62), vary(c, .15), "Matt", R.uniform(-8, 8), 18); [put("cube", x + e * w * .2, 3.80, z + .145, (.012, .03, w * .34), (.75, .55, .30), "Matt", 0, 18, 24) for e in (-1, 0, 1)]; x += w + .03
            x += .06
    for x in (.45, W - .45): put("bucket", x, 3.45, 0, (.42, .42, .62), (.45, .28, .13)); [put("loaf", x + R.uniform(-.12, .12), 3.45 + R.uniform(-.1, .1), .80, (.075, .075, .72), vary(crust[0], .2), "Matt", 0, R.uniform(-8, 8), R.uniform(-9, 9)) for _ in range(9)]
    bar(.45, W - .45, 2.0, 2.65, 0, .56, (.78, .76, .70), "Silk"); bar(.45, W - .45, 1.98, 2.0, .10, .46, (.40, .06, .05), "Silk"); vitrine(.5, W - .5, 2.0, 2.6, .56, 1.22); bar(.5, W - .5, 2.05, 2.55, .87, .885, (.75, .80, .80), "Gloss")
    for z in (.57, .89):
        x = .68
        while x < W - .65:
            k = R.random()
            if k < .5: cake(x, 2.28, z, .10, R.choice(((.72, .48, .24), (.24, .10, .05), (.80, .62, .55))), R.choice((WHITE, (.55, .06, .08), (.24, .11, .06), (.82, .60, .18)))); x += .27
            else: [put("loaf", x + (i % 3) * .10, 2.2 + (i // 3) * .12, z + .04, (.09, .09, .075), vary(R.choice(crust), .1)) for i in range(6)]; x += .36
    bar(1.0, 1.35, 2.2, 2.5, 1.22, 1.48, BLACK, "Silk"); bar(W - 1.6, W - 1.2, 2.2, 2.5, 1.22, 1.28, STEEL, "Metal"); put("cyl", W - 1.4, 2.35, 1.31, (.30, .30, .02), STEEL, "Metal")
    for i in range(3): pendant(W * (i + .5) / 3, 1.9, 2.1, (.60, .07, .05), s=1.3)
    bar(.15, W - .15, .18, .92, 0, .55, (.76, .72, .64)); bar(.15, W - .15, .58, .92, .55, .84, (.76, .72, .64)); bar(.15, W - .15, .16, .18, .47, .56, (.40, .06, .05))
    for i in range(6):
        x = .55 + i * (W - 1.1) / 5; put("bucket", x, .36, .55, (.42, .30, .13), (.42, .26, .12)); c = R.choice(crust)
        for k in range(13): put("loaf", x + R.uniform(-.15, .15), .36 + R.uniform(-.08, .08), .69 + R.uniform(0, .06), (.12, .11, .09) if i % 2 else (.17, .09, .08), vary(c, .15), "Matt", R.uniform(0, 180))
    for i, x in enumerate((.9, 2.0, W / 2 + .35, W - 1.65, W - .75)):
        if i == 2: cake(x, .72, .84, .17, WHITE, WHITE, .10); cake(x, .72, 1.10, .12, WHITE, WHITE); cake(x, .72, 1.21, .075, WHITE, (.85, .60, .62))
        elif i % 2: cake(x, .72, .84, .14, (.30, .12, .06), (.22, .09, .04), .16)
        else: [put("loaf", x + (k - 1) * .23, .74, .97, (.20, .13, .24), vary(crust[k % 4]), "Matt", 0, -14) for k in range(3)]


def books(W):
    room(W, (.25, .20, .15), (.17, .09, .05)); lamps(W, 27, (1, .82, .60)); n = 5
    for i in range(n + 1): x = .1 + i * (W - .2) / n; bar(x - .025, x + .025, 3.78, 4.18, 0, 2.86, DARKWOOD, "Silk")
    bar(.05, W - .05, 3.74, 4.18, 2.84, 2.93, DARKWOOD, "Silk"); bar(.05, W - .05, 4.14, 4.19, 0, 2.86, (.07, .035, .02))
    for r in range(8):
        z = .10 + r * .345; bar(.1, W - .1, 3.80, 4.16, z - .025, z, WOOD, "Silk"); x = .14
        while x < W - .16:
            if min(abs(x - (.1 + i * (W - .2) / n)) for i in range(n + 1)) < .05: x += .055; continue
            w = R.uniform(.016, .042); h = R.uniform(.19, .29)
            if R.random() < .035: x += R.uniform(.05, .16); continue
            book(x + w / 2, 3.92, z, w * .94, h, vary(R.choice(MUTED), .3)); x += w
    for x0, x1, y in ((.55, 2.0, 2.2), (2.75, W - .45, 2.45)):
        bar(x0, x1, y - .38, y + .38, .72, .77, WOOD, "Silk"); [bar(x - .03, x + .03, y + s * .32 - .03, y + s * .32 + .03, 0, .72, DARKWOOD) for x in (x0 + .06, x1 - .06) for s in (-1, 1)]; x = x0 + .16
        while x < x1 - .12: k = R.randint(2, 7); [put("cube", x + R.uniform(-.012, .012), y - .16, .785 + .035 * j, (.17, .23, .032), vary(R.choice(MUTED), .2), "Silk", R.uniform(-9, 9)) for j in range(k)]; (R.random() < .6) and cover(x, y + .12, .77 + .0, .27, -12, 0, None, .72); x += .245
    for x, y, z, s, c in ((.8, 1.7, 2.35, .46, (1, .78, .48)), (1.75, 2.3, 2.1, .36, (1, .60, .36)), (2.6, 1.6, 2.42, .52, (1, .82, .55)), (3.55, 2.1, 2.15, .40, (1, .70, .42)), (4.3, 1.7, 2.45, .48, (1, .80, .52))):
        put("ball", x, y, z, (s, s, s * .84), c, "Glow"); [put("ring", x, y, z + s * .42 * k, (s * .5 * math.sqrt(1 - (k * .97) ** 2),) * 2 + (.12,), (.30, .16, .07)) for k in (-.8, -.6, -.4, -.2, 0, .2, .4, .6, .8)]; put("cyl", x, y, (z + H) / 2 + s * .2, (.006, .006, H - z - s * .4), BLACK)
        l = bpy.data.lights.new("p", "POINT"); l.energy, l.color, l.shadow_soft_size = 14, c, s / 2; o = bpy.data.objects.new("p", l); o.location = (x, y - s * .6, z - .1); bpy.context.scene.collection.objects.link(o)
    bar(.12, W - .12, .16, .92, 0, .50, (.09, .18, .14), "Silk"); bar(.4, W - .4, .56, .92, .50, .78, (.11, .21, .16), "Silk"); x = .42
    while x < W - .3: s = R.uniform(.24, .33); cover(x, .36 + R.uniform(-.05, .06), .505, s, -16, R.uniform(-12, 12), None, .70); x += s * .7 + R.uniform(.07, .16)
    x = .7
    while x < W - .6:
        if R.random() < .72: s = R.uniform(.27, .36); cover(x, .74, .785, s, -14, R.uniform(-8, 8), None, .70); x += s * .7 + .10
        else: [put("cube", x + .05, .74, .80 + .04 * j, (.24, .17, .036), vary(R.choice(MUTED)), "Silk", R.uniform(-12, 12)) for j in range(R.randint(3, 6))]; x += .36


def florist(W):
    room(W, (.40, .48, .35), (.33, .30, .26)); lamps(W, 23, (1, .90, .74)); blooms = [(.80, .10, .12), (.88, .52, .60), (.90, .72, .15), (.88, .86, .80), (.48, .18, .60), (.90, .40, .10), (.30, .32, .75), (.75, .16, .40)]
    for k, (z, y) in enumerate(((.42, 3.55), (.95, 3.78), (1.48, 3.98))):
        bar(.25, W - .25, y - .20, y + .2, z - .04, z, PALE, "Silk"); n = 13 - k
        for i in range(n): x = .5 + (i + .5 * (k % 2)) * (W - 1.0) / n; c = R.choice(blooms); put("bucket", x, y, z, (.23, .23, .22), (.42, .44, .45), "Metal"); bouquet(x, y, z + .22, .145, c, 20, .17)
    for i in range(44): x = R.uniform(.1, W - .1); put("leaf", x, 4.05, 2.85 - R.uniform(0, .05), R.uniform(.12, .22), R.choice(LEAF), "Silk", R.uniform(0, 360), 0, 60); (R.random() < .55) and [put("leaf", x + R.uniform(-.05, .05), 4.02, 2.75 - j * .10, .13, R.choice(LEAF), "Silk", R.uniform(200, 340), 0, 70) for j in range(R.randint(2, 7))]
    bar(2.2, 4.9, 1.9, 2.6, .84, .90, WOOD, "Silk"); [bar(x - .04, x + .04, 1.95 + s * .5, 2.03 + s * .5, 0, .84, DARKWOOD) for x in (2.3, 4.8) for s in (0, 1)]; bar(2.3, 4.8, 1.95, 2.55, .28, .31, WOOD)
    for i, c in enumerate(((.55, .38, .20), (.80, .78, .72), (.45, .60, .48))): put("cyl", 2.75 + i * .02, 2.25, .97 + i * .085, (.09, .09, .75), c, "Matt", 0, 0, 90)
    bouquet(3.75, 2.2, 1.0, .20, blooms[1], 34, .22); bouquet(4.45, 2.2, .98, .15, blooms[2], 26, .18); put("jar", 3.75, 2.2, .90, 1.2, (.55, .62, .62), "Gloss"); [put("cyl", 3.2 + i * .10, 2.0, .94, (.07, .07, .06), c, "Gloss") for i, c in enumerate(GAY[:3])]
    for x, h in ((.75, 1.35), (1.45, .95), (5.65, 1.15), (6.55, 1.45)): plant(x, 2.1, 0, h, R.choice(((.45, .20, .11), WHITE, (.09, .12, .13))), 20, .36)
    for x in (1.1, 2.9, 4.3, 6.1): pendant(x, 1.7, 2.35, (.12, .20, .14), (1, .84, .60), 1.1)
    x = .42; i = 0
    while x < W - .3:
        z = (.0, .32, .16, .42, .24)[i % 5]; y = (.36, .70, .50, .74, .42)[i % 5]
        if z: bar(x - .17, x + .17, y - .17, y + .17, 0, z, vary(PALE, .15))
        if i % 3 == 2: plant(x, y, z, R.uniform(.55, .85), R.choice(((.45, .20, .11), WHITE, (.10, .22, .24))), 15, .25)
        else: put("bucket", x, y, z, (.27, .27, .30), (.42, .44, .45), "Metal"); bouquet(x, y, z + .30, .18, blooms[i * 3 % 8], 30, .20)
        x += .36; i += 1


def optician(W):
    room(W, (.50, .52, .52), (.42, .33, .24), None, 1, (.6, .6, .6)); lamps(W, 17, (1, .95, .88)); rims = [BLACK, (.22, .09, .03), (.70, .48, .18), (.05, .14, .30), (.45, .05, .05), (.55, .55, .56), (.02, .22, .20)]
    for x in (.72, 1.92, 3.12):
        bar(x - .52, x + .52, 4.10, 4.18, .62, 2.55, (.10, .42, .42), "Silk"); bar(x - .47, x + .47, 4.08, 4.11, .67, 2.50, (.56, .60, .60), "Glow")
        for k in range(6):
            z = .74 + k * .30; bar(x - .47, x + .47, 3.92, 4.08, z, z + .010, (.60, .72, .72), "Gloss")
            for i in range(4): put("specs", x - .345 + i * .23, 3.94, z + .035, 1.45, R.choice(rims), "Gloss", R.uniform(-10, 10))
    x = W - .52; bar(x - .32, x + .32, 4.10, 4.16, 1.02, 2.12, (.62, .61, .56), "Glow"); m = ink("Black", (.01, .01, .012)); [words(s, h, x, 4.09, z, m) for s, h, z in (("E", .30, 1.80), ("F P", .18, 1.62), ("T O Z", .125, 1.47), ("L P E D", .09, 1.34), ("P E C F D", .062, 1.23), ("E D F C Z P", .04, 1.15))]
    bar(1.3, 2.75, 1.75, 2.35, .72, .76, WHITE, "Gloss"); [bar(x - .02, x + .02, 1.8 + s * .46, 1.84 + s * .46, 0, .72, STEEL, "Metal") for x in (1.36, 2.69) for s in (0, 1)]; put("cyl", 2.05, 2.05, .98, (.30, .34, .02), (.85, .88, .90), "Metal", 0, 82); put("cyl", 2.05, 2.05, .79, (.12, .12, .05), STEEL, "Metal"); put("specs", 1.6, 1.95, .80, 1.6, rims[1], "Gloss", 14); put("specs", 2.45, 1.95, .80, 1.6, rims[4], "Gloss", -10)
    for x, c in ((1.65, (.04, .32, .33)), (2.45, (.04, .32, .33))): put("soft", x, 1.42, .46, (.44, .44, .09), c, "Silk"); put("soft", x, 1.22, .72, (.42, .06, .42), c, "Silk", 0, 8); put("cyl", x, 1.42, .22, (.04, .04, .42), STEEL, "Metal"); put("cyl", x, 1.42, .015, (.40, .40, .03), STEEL, "Metal")
    for x in (.8, 2.3, 3.8): put("cyl", x, 1.4, 2.62, (.34, .34, .10), (1, .96, .90), "Lamp"); put("cyl", x, 1.4, 2.83, (.012, .012, .36), STEEL, "Metal")
    for i, (x, h) in enumerate(((.55, .72), (1.25, .98), (2.05, .60), (2.85, .92), (3.55, .70), (4.12, 1.02))):
        y = .42 if i % 2 else .62; bar(x - .15, x + .15, y - .15, y + .15, 0, h, (.88, .88, .87), "Silk")
        if i % 2: put("ball", x, y, h + .30, (.17, .21, .25), (.80, .78, .74), "Silk"); put("cone", x, y + .01, h + .10, (.15, .15, .22), (.80, .78, .74), "Silk"); put("specs", x, y - .108, h + .31, 1.25, rims[i], "Gloss")
        else: [put("specs", x + (k - .5) * .02, y - .06 + k * .10, h + .035 + k * .07, 1.7, rims[(i + k * 2) % 7], "Gloss", R.uniform(-14, 14)) for k in range(2)]
    bar(1.55, 2.62, .80, .82, 1.42, 2.12, (.10, .42, .42), "Silk"); words("NEW FRAMES", .125, 2.085, .79, 1.83, ink("White", (.9, .9, .9))); words("Second pair half price", .066, 2.085, .79, 1.66, ink("White", (.9, .9, .9)), "CENTER", "Medium"); [bar(x - .003, x + .003, .80, .81, 2.12, H, STEEL, "Metal") for x in (1.7, 2.47)]


def records(W):
    room(W, (.055, .055, .065), (.12, .075, .05), None, 1, (.10, .10, .11)); lamps(W, 30, (1, .84, .66)); n = int((W - .3) / .345)
    for r in range(5):
        z = .55 + r * .40; bar(.12, W - .12, 4.06, 4.16, z - .03, z, WOOD, "Silk")
        for i in range(n): cover(.32 + i * (W - .64) / (n - 1), 4.06, z, .315, -7, 0, None, 1, GAY + MUTED)
    t = ink("Neon", (1, .17, .02), 1.5); words("LOOP", .34, W / 2, 3.45, 2.42, t); put("ring", W / 2, 3.46, 2.54, (.66, .66, .5), (1, .17, .02), "Neon", 0, 90).matrix_world @= Matrix.Diagonal((1, .42, 1, 1)); l = area_light((W / 2, 3.3, 2.4), (W / 2, 4.1, 1.4), .8, 16, (1, .35, .12))
    for b, (x0, x1) in enumerate(((.25, 1.75), (1.95, W - .25))):
        bar(x0, x1, 1.55, 2.45, .30, .86, DARKWOOD, "Silk"); bar(x0 - .02, x1 + .02, 1.53, 1.56, .28, .98, WOOD, "Silk"); m = round((x1 - x0) / .36)
        for i in range(m):
            x = x0 + (x1 - x0) * (i + .5) / m; words(R.choice(("JAZZ", "SOUL", "ROCK", "FOLK", "FUNK", "DUB")), .075, x, 1.52, .62, ink("Cream", (.8, .7, .5)))
            for k in range(8): cover(x, 1.62 + k * .09, .82 + k * .012, .31, -16 + R.uniform(-3, 3), R.uniform(-2, 2), None, 1, GAY + MUTED)
    for x in (.62, W - .62): pendant(x, 1.5, 2.15, (.06, .06, .065), (1, .74, .42), 1.1)
    bar(.12, W - .12, .20, .92, 0, .52, (.10, .10, .115), "Silk"); [cover(.42 + i * .56, .55, .525, .34, -15, R.uniform(-10, 10), None, 1, GAY) for i in range(6) if .42 + i * .56 < W - .25]
    for i, (x, z) in enumerate(((.55, 1.75), (1.22, 2.18), (1.95, 1.72), (2.62, 2.12), (3.2, 1.68))):
        put("cyl", x, .5, z, (.40, .40, .008), (.012, .012, .014), "Gloss", 0, 90); put("cyl", x, .492, z, (.135, .135, .008), GAY[i], "Silk", 0, 90); put("cyl", x, .487, z, (.02, .02, .008), BLACK, "Silk", 0, 90); [put("ring", x, .4945, z, (k, k, .012), (.05, .05, .055), "Gloss", 0, 90) for k in (.10, .135, .165, .19)]; put("cyl", x, .5, (z + .2 + H) / 2, (.003, .003, H - z - .2), STEEL, "Metal")


def hotel(W):
    room(W, (.055, .13, .10), (.10, .05, .03), (.045, .10, .075), 1.05); lamps(W, 25, (1, .80, .55))
    for i in range(int(W / .62)): x = .2 + i * .62; [bar(x + a, x + b, 4.13, 4.16, c, d, (.075, .16, .12), "Silk") for a, b, c, d in ((.02, .54, .20, .23), (.02, .54, .92, .95), (.02, .05, .20, .95), (.51, .54, .20, .95))]
    for x, w, h, c in ((1.15, .95, .70, ((.55, .62, .66), (.20, .30, .22), (.10, .18, .10))), (2.75, 1.30, .85, ((.75, .60, .42), (.34, .25, .30), (.12, .16, .14))), (4.35, .80, .70, ((.45, .58, .70), (.30, .36, .26), (.45, .36, .18)))):
        z = 1.95; bar(x - w / 2 - .06, x + w / 2 + .06, 4.08, 4.16, z - h / 2 - .06, z + h / 2 + .06, BRASS, "Metal"); bar(x - w / 2, x + w / 2, 4.06, 4.10, z - h / 2, z + h / 2, c[0])
        put("ball", x - w * .16, 4.06, z - h * .22, (w * .66, .02, h * .54), c[1]); put("ball", x + w * .20, 4.05, z - h * .30, (w * .58, .02, h * .38), c[2]); bar(x - w / 2, x + w / 2, 4.045, 4.06, z - h / 2, z - h * .26, tuple(v * .8 for v in c[2])); put("cyl", x + w * .24, 4.055, z + h * .24, (h * .14, h * .14, .01), (.95, .85, .60), "Matt", 0, 90)
        put("cyl", x, 3.98, z + h / 2 + .16, (.03, .03, w * .5), BRASS, "Metal", 0, 0, 90); area_light((x, 3.90, z + h / 2 + .14), (x, 4.1, z), w * .6, 5, (1, .82, .55), .05)
    bar(5.35, W - .25, 4.08, 4.16, 1.15, 2.25, DARKWOOD, "Silk"); [(put("cyl", 5.50 + i * .245, 4.07, 1.34 + k * .27, (.012, .012, .05), BRASS, "Metal", 0, 90), R.random() < .7 and put("cube", 5.50 + i * .245, 4.05, 1.26 + k * .27, (.045, .012, .11), R.choice((BRASS, (.45, .06, .05))), "Silk")) for i in range(9) if 5.50 + i * .245 < W - .3 for k in range(4)]
    counter(5.15, W - .15, 3.1, 3.6, 1.10, DARKWOOD, (.05, .10, .08), False); [bar(5.3 + i * .60, 5.80 + i * .60, 3.085, 3.10, .22, .92, WOOD, "Silk") for i in range(4)]; put("ball", 5.6, 3.3, 1.13, (.09, .09, .06), BRASS, "Metal")
    put("cyl", W - .65, 3.35, 1.24, (.025, .025, .28), BRASS, "Metal"); put("cone", W - .65, 3.35, 1.46, (.30, .30, .20), (1, .74, .42), "Glow")
    for x, r in ((1.0, 24), (3.6, -24)):
        c = (.42, .20, .055) if x < 2 else (.09, .22, .24); [bar(x + s * .24 - .02, x + s * .24 + .02, 2.0 + q * .5, 2.04 + q * .5, 0, .20, DARKWOOD) for s in (-1, 1) for q in (0, 1)]
        for shape, px, py, pz, s in (("loaf", 0, 0, .36, (.66, .64, .26)), ("loaf", 0, .30, .70, (.70, .20, .66)), ("loaf", -.36, 0, .52, (.17, .66, .34)), ("loaf", .36, 0, .52, (.17, .66, .34))): q = Rz(r) @ Vector((px, py, 0)); put(shape, x + q.x, 2.25 + q.y, pz, s, c, "Matt", r)
    put("cyl", 2.3, 2.15, .53, (.80, .80, .035), DARKWOOD, "Gloss"); put("cone", 2.3, 2.15, .26, (.30, .30, .52), DARKWOOD, "Silk"); put("jar", 2.3, 2.15, .55, 1.15, (.62, .60, .54), "Gloss"); bouquet(2.3, 2.15, .78, .20, (.88, .84, .74), 34, .22)
    put("cyl", 4.55, 2.4, .80, (.025, .025, 1.58), BRASS, "Metal"); put("cyl", 4.55, 2.4, .015, (.32, .32, .03), BRASS, "Metal"); put("cone", 4.55, 2.4, 1.70, (.44, .44, .30), (1, .72, .40), "Glow"); area_light((4.55, 2.3, 1.55), (4.55, 2.3, 0), .3, 10, (1, .74, .42))
    for cx in (2.3, 5.4):
        put("ring", cx, 1.9, 2.36, (.42, .42, .42), BRASS, "Metal"); put("cyl", cx, 1.9, 2.70, (.02, .02, .62), BRASS, "Metal"); put("ball", cx, 1.9, 2.34, .10, BRASS, "Metal")
        for i in range(8): a = i * math.pi / 4 + .2; put("cyl", cx + .42 * math.cos(a), 1.9 + .42 * math.sin(a), 2.43, (.022, .022, .11), (.85, .80, .68)); put("ball", cx + .42 * math.cos(a), 1.9 + .42 * math.sin(a), 2.52, (.045, .045, .07), (1, .78, .45), "Lamp")
        area_light((cx, 1.9, 2.3), (cx, 1.9, 0), .8, 12, (1, .78, .48))
    for x0, s in ((.05, 1), (W - .05, -1)):
        for i in range(9): put("cyl", x0 + s * (.05 + i * .072), .30 + .035 * (i % 2), 1.45, (.10, .11, 2.9), vary((.16, .055, .035), .10))
        for i in range(8): put("cyl", x0 + s * (.06 + i * .066 * .9), .285, 1.12, (.075, .10, .09), BRASS, "Silk")
    for i in range(int(W / .17)): put("cyl", .1 + i * .17, .30, 2.83, (.19, .13, .34), vary((.16, .055, .035), .10))
    for x, h in ((1.05, 1.25), (W - 1.1, 1.35)): plant(x, .60, 0, h, BRASS, 22, .40)
    bar(2.6, 5.1, .36, .74, 0, .34, DARKWOOD, "Silk")
    for i in range(6): plant(2.85 + i * .40, .55, .34, .42, R.choice((WHITE, (.12, .24, .20), BRASS)), 12, .18)


def trattoria(W):
    room(W, (.60, .42, .26), (.32, .15, .08), (.33, .10, .06), 1.05); lamps(W, 25, (1, .78, .50)); glassy = [(.03, .09, .04), (.10, .015, .02), (.04, .06, .03), (.32, .24, .08)]
    for z in (1.45, 1.90, 2.35):
        bar(2.35, W - .2, 3.88, 4.18, z - .03, z, DARKWOOD, "Silk"); x = 2.45
        while x < W - .28: put("bottle", x, 4.02, z, 1.12, R.choice(glassy), "Gloss"); (R.random() < .8) and put("cyl", x, 4.018, z + .10, (.0875, .0875, .085), R.choice((CREAM, WHITE, (.45, .05, .04)))); x += R.choice((.095, .095, .10, .22))
    put("cyl", 1.15, 3.75, .95, (1.80, 1.80, .9), (.40, .17, .10), "Matt", 0, 90); bar(.25, 2.05, 3.32, 4.18, 0, .92, (.42, .18, .11)); [put("cube", 1.15 + math.cos(a) * .52, 3.29, 1.05 + math.sin(a) * .52, (.085, .06, .16), vary((.50, .24, .14)), "Matt", 0, 0, 90 - math.degrees(a)) for a in [math.pi * i / 13 for i in range(14)]]
    put("cyl", 1.15, 3.31, 1.05, (.94, .94, .05), (.03, .015, .01), "Matt", 0, 90); put("ball", 1.0, 3.27, 1.12, (.34, .02, .20), (1, .34, .05), "Lamp"); put("ball", 1.32, 3.27, 1.08, (.26, .02, .13), (1, .55, .10), "Lamp"); bar(.30, 2.0, 3.22, 3.36, .90, .96, (.30, .28, .26)); bar(.55, 1.75, 3.26, 3.30, .96, 1.05, (.42, .18, .11)); area_light((1.15, 3.1, 1.2), (1.15, 2.2, .6), .5, 10, (1, .45, .12))
    m = bpy.data.materials.new("Checks"); m.use_nodes = True; nt = m.node_tree; b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"); ch = nt.nodes.new("ShaderNodeTexChecker"); g = nt.nodes.new("ShaderNodeNewGeometry"); ch.inputs["Scale"].default_value = 11; ch.inputs["Color1"].default_value = (.62, .035, .03, 1); ch.inputs["Color2"].default_value = (.85, .82, .76, 1); nt.links.new(g.outputs["Position"], ch.inputs["Vector"]); nt.links.new(ch.outputs[0], b.inputs["Base Color"])
    for i, (x, y) in enumerate(((1.05, 1.75), (2.95, 2.1), (4.75, 1.7))):
        o = put("soft", x, y, .74, (.86, .76, .03)); o.material_slots[0].material = m; o = put("cube", x, y - .381, .635, (.86, .004, .22)); o.material_slots[0].material = m; put("cyl", x, y, .36, (.06, .06, .72), BLACK); put("cyl", x, y, .02, (.45, .45, .04), BLACK)
        put("seat", x - .62, y + .05, 0, 1, WOOD, "Silk", 90); put("seat", x + .62, y + .05, 0, 1, WOOD, "Silk", -90); put("seat", x, y + .60, 0, 1, WOOD, "Silk")
        put("bottle", x, y + .10, .755, .75, (.03, .09, .04), "Gloss"); put("cyl", x, y + .10, 1.03, (.022, .022, .10), CREAM); put("ball", x, y + .10, 1.10, (.022, .022, .05), (1, .62, .22), "Lamp"); l = bpy.data.lights.new("c", "POINT"); l.energy, l.color = 1.5, (1, .62, .25); q = bpy.data.objects.new("c", l); q.location = (x, y - .06, 1.12); bpy.context.scene.collection.objects.link(q)
        for s in (-1, 1): put("cyl", x + s * .24, y - .12, .762, (.23, .23, .012), WHITE, "Gloss"); put("glass", x + s * .16, y + .16, .755, 1.0, (.75, .80, .80), "Gloss")
        pendant(x, y, 1.98, (.50, .05, .04), s=1.35)
    bar(.1, W - .1, .20, .72, .34, .39, WOOD, "Silk"); bar(.1, W - .1, .66, .72, 0, .34, (.30, .10, .06)); [bar(x - .03, x + .03, .24, .30, 0, .34, DARKWOOD) for x in (.2, W / 2, W - .2)]
    things = ["jar", "bottle", "bowl", "jar", "pot", "bottle", "jar", "bowl", "bottle", "pot", "jar", "jar", "bottle", "bowl", "pot", "jar"]
    for i, k in enumerate(things):
        x = .42 + i * (W - .84) / (len(things) - 1); y = .40 + .12 * (i % 2)
        if k == "jar": put("jar", x, y, .39, 1.55, R.choice(((.72, .48, .14), (.76, .56, .24), (.40, .14, .05), (.55, .60, .30))), "Gloss"); put("cyl", x, y, .70, (.17, .17, .03), WOOD)
        elif k == "bottle": [put("bottle", x + (j - .5) * .11, y, .39, 1.1, ((.40, .34, .07), (.10, .015, .02))[j], "Gloss") for j in range(2)]
        elif k == "bowl": put("cone", x, y, .45, (.36, .36, -.12), (.10, .25, .30), "Gloss"); [put("ball", x + R.uniform(-.11, .11), y + R.uniform(-.1, .1), .54 + R.uniform(-.01, .05), .085, vary((.62, .045, .025), .15), "Gloss") for _ in range(16)]
        else: put("pot", x, y, .39, (.17, .17, .16), (.45, .20, .11)); [put("leaf", x, y, .55 + R.uniform(0, .07), R.uniform(.10, .17), R.choice(LEAF[1::2]), "Silk", R.uniform(0, 360), 0, R.uniform(-70, -20)) for _ in range(26)]
    for i in range(7):
        x = .5 + i * (W - 1.0) / 6
        for k in range(9): put("ball", x + R.uniform(-.035, .035), .42 + R.uniform(-.03, .03), 2.88 - k * .062, (.075, .075, .065) if i % 2 else (.03, .03, .09), (.80, .74, .62) if i % 2 else (.58, .03, .02), "Silk")


def tailor(W):
    room(W, (.20, .11, .065), (.13, .07, .04)); lamps(W, 30, (1, .85, .65)); cloth = [(.03, .035, .06), (.09, .09, .10), (.20, .20, .21), (.17, .10, .06), (.05, .08, .07), (.30, .24, .17), (.10, .03, .04), (.35, .35, .35)]
    for i in range(4): x = .1 + i * (W - .9) / 3; bar(x - .02, x + .02, 3.66, 4.18, .1, 2.7, DARKWOOD, "Silk")
    for r in range(7):
        z = .22 + r * .36; bar(.1, W - .8, 3.66, 4.18, z - .025, z, WOOD, "Silk")
        for i in range(3):
            for k in range(6): put("cyl", .10 + (i + .5) * (W - .9) / 3 + (k % 3 - 1) * .175 + .02 * (k // 3), 3.72, z + .075 + (k // 3) * .13, (.145, .145, .10), vary(R.choice(cloth), .3), "Matt", 0, 90)
    x = W - .42; put("cyl", x, 3.95, 1.35, (.62, 1.75, .03), BRASS, "Metal", 0, 90); put("cyl", x, 3.92, 1.35, (.55, 1.65, .03), (.80, .82, .84), "Metal", 0, 90); bar(x - .28, x + .28, 3.85, 4.1, 0, .46, DARKWOOD, "Silk")
    bar(.35, W - .5, 2.3, 2.33, 1.72, 1.75, BRASS, "Metal"); [bar(x - .015, x + .015, 2.3, 2.33, 0, 1.75, BRASS, "Metal") for x in (.35, W - .5)]
    for i in range(14): x = .46 + i * (W - 1.07) / 13; put("jacket", x, 2.3, 1.20, (1, 1, R.uniform(.92, 1.05)), vary(R.choice(cloth), .3), "Matt", R.uniform(-9, 9)); put("cyl", x, 2.31, 1.71, (.008, .008, .10), STEEL, "Metal")
    for x in (.7, W - .7): pendant(x, 1.6, 2.2, BRASS, s=1.1)
    bar(.1, W - .1, .15, .92, 0, .22, DARKWOOD, "Silk")
    for x, c, tie, r in ((.75, (.035, .045, .085), (.42, .05, .05), 12), (W - .78, (.24, .23, .22), (.05, .10, .24), -12)):
        T_ = Matrix.Translation((x, .52, 1.02)) @ Rz(r)
        def on(shape, px, py, pz, s, col, mat="Matt", ry=0, rx=0): o = put(shape, 0, 0, 0, 1, col, mat); o.matrix_world = T_ @ Matrix.Translation((px, py, pz)) @ Ry(ry) @ Rx(rx) @ Matrix.Diagonal((*s, 1))
        on("torso", 0, 0, 0, (1.15, .78, 1), c); on("torso", 0, 0, -.27, (1.17, .80, .72), c); on("cyl", 0, 0, .655, (.115, .10, .05), WHITE); on("ball", 0, 0, .75, (.05, .05, .05), BRASS, "Metal"); on("cyl", 0, 0, -.62, (.035, .035, .75), BRASS, "Metal"); put("cyl", x, .52, .235, (.40, .40, .03), BRASS, "Metal")
        on("cube", 0, -.125, .46, (.105, .03, .27), WHITE, "Silk", 0, 10); on("cube", 0, -.143, .43, (.042, .012, .26), tie, "Silk", 0, 10); [on("cube", s * .075, -.135, .43, (.055, .02, .33), tuple(v * 1.25 for v in c), "Matt", s * 15, 9) for s in (-1, 1)]; [on("ball", .0, -.128, .19 - k * .10, (.018, .010, .018), BLACK, "Gloss") for k in range(2)]
        for s in (-1, 1): on("loaf", s * .235, .01, .27, (.125, .15, .62), c, "Matt", s * 7); on("ball", s * .195, 0, .50, (.17, .20, .17), c)
        on("cube", -.105, -.118, .40, (.055, .012, .03), WHITE, "Silk", 0, 12)
    for i, c in enumerate(((.10, .10, .11), (.17, .10, .06), (.03, .04, .08))): put("cyl", W / 2, .42 + .10 * i, .27 + (.09 if i == 2 else 0), (.10, .10, .62), c, "Matt", 0, 0, 90)
    cover(W / 2, .72, .42, .40, -10, 0, 4, .8)


def cycles(W):
    room(W, (.42, .43, .43), (.26, .25, .24)); lamps(W, 30, (1, .92, .80)); bar(.2, W - .2, 4.12, 4.17, 1.35, 2.85, (.62, .60, .55), "Silk")
    for i in range(6): x = .62 + i * (W - 1.24) / 5; put("wheel", x, 4.02, 2.42, 1.0, (.035, .035, .038), "Silk")
    bike(1.45, 3.86, 1.15, (.05, .24, .30), .98); bike(W - 1.45, 3.86, 1.15, (.70, .42, .05), .98)
    for z in (.42, .86): bar(.25, W - .25, 3.75, 4.12, z - .03, z, PALE, "Silk"); [(put("soft", x, 3.92, z + .11, (.23, .24, .21), R.choice(GAY + [BLACK, WHITE]), "Silk") if R.random() < .55 else put("ball", x, 3.92, z + .10, (.22, .27, .20), R.choice(GAY + [BLACK, WHITE]), "Gloss")) for x in [.45 + i * .285 for i in range(int((W - .8) / .285) + 1)]]
    put("cyl", 1.6, 2.2, .80, (.05, .05, 1.6), (.55, .07, .04), "Gloss"); put("cyl", 1.6, 2.2, .03, (.62, .62, .06), BLACK); bar(1.58, 1.62, 1.95, 2.2, 1.40, 1.45, STEEL, "Metal"); bike(1.8, 1.85, .60, (.75, .09, .05), 1.0, 0)
    counter(3.1, W - .3, 2.1, 2.7, 1.0, (.62, .20, .07), PALE, False); bar(3.5, 3.85, 2.2, 2.5, 1.0, 1.26, BLACK, "Silk"); [put("bottle", 4.05 + i * .13, 2.3, 1.0, .78, GAY[i], "Silk") for i in range(5)]; words("SERVICE", .17, (3.1 + W - .3) / 2, 2.09, .52, ink("White", (.9, .9, .9)))
    for x in (1.2, 2.6, 4.0): pendant(x, 1.5, 2.2, (.55, .07, .04), (1, .86, .64), 1.2)
    bike(1.35, .46, .0, (.05, .20, .55), 1.05, 6); bike(3.15, .62, .0, (.82, .80, .74), 1.05, -8); bar(W - .95, W - .15, .25, .85, 0, .55, (.62, .20, .07), "Silk")
    for i, x in enumerate((W - .75, W - .37)): put("cyl", x, .5, .66, (.02, .02, .22), STEEL, "Metal"); put("ball", x, .5, .84, (.24, .29, .21), (GAY[2], GAY[1])[i], "Gloss"); [put("cube", x + (k - 1) * .06, .5, .925, (.022, .20, .05), BLACK, "Silk") for k in range(3)]


def toys(W):
    room(W, (.24, .46, .66), (.52, .36, .20)); lamps(W, 30, (1, .92, .78))
    for i in range(9): put("ball", R.uniform(.3, W - .3), 4.19, R.uniform(2.3, 2.9), (R.uniform(.4, .8), .02, .20), (.88, .92, .95))
    for r in range(4):
        z = .42 + r * .50; bar(.2, W - .2, 3.72, 4.14, z - .035, z, WHITE, "Silk"); x = .42
        while x < W - .35:
            k = R.random(); c = R.choice(GAY)
            if k < .45: h = R.uniform(.18, .34); w = R.uniform(.20, .32); bar(x - w / 2 + .02, x + w / 2 - .02, 3.84, 4.06, z, z + h, c, "Silk"); bar(x - w * .28, x + w * .28, 3.835, 3.84, z + h * .3, z + h * .75, R.choice((WHITE, GAY[2])), "Silk"); x += w + .02
            elif k < .72: teddy(x, 3.94, z, .52, R.choice(((.40, .22, .10), (.62, .42, .22), (.75, .70, .62)))); x += .27
            else: put("ball", x, 3.92, z + .11, .22, c, "Gloss"); put("ball", x, 3.90, z + .11, (.222, .20, .07), WHITE, "Gloss"); x += .25
    bar(.7, W - .7, 1.9, 2.6, .60, .65, (.80, .10, .08), "Silk"); [bar(x - .04, x + .04, 2.0, 2.08, 0, .60, WHITE) for x in (.85, W - .85)]
    for i in range(4): x = 1.2 + i * .42; bar(x - .17, x + .17, 2.05, 2.25, .70, .84 + (.10 if i == 3 else 0), GAY[i], "Silk", True); [put("cyl", x + s * .11, 2.04, .70, (.10, .10, .03), BLACK, "Silk", 0, 90) for s in (-1, 1)]
    put("cyl", 2.52, 2.15, 1.02, (.07, .07, .16), GAY[2], "Silk")
    for k in range(7): put("soft", W - 1.35 + R.uniform(-.02, .02), 2.2, .71 + k * .115, .11, GAY[k], "Silk", R.uniform(-20, 20))
    for x, c in ((1.1, GAY[0]), (2.5, GAY[2]), (3.9, GAY[1])): pendant(x, 1.6, 2.25, c, (1, .88, .68), 1.3)
    bar(.12, W - .12, .2, .92, 0, .42, (.88, .62, .10), "Silk"); teddy(1.0, .55, .42, 1.35, (.45, .25, .11)); teddy(W - .75, .55, .42, .85, (.75, .70, .62))
    for k in range(6): put("cyl", 2.0, .5, .455 + k * .065, (.34 - k * .045, .34 - k * .045, .065), GAY[k], "Gloss")
    put("ball", 2.0, .5, .87, .10, GAY[0], "Gloss"); put("ball", 2.65, .5, .60, .36, GAY[1], "Gloss"); put("ball", 2.65, .48, .60, (.363, .34, .12), WHITE, "Gloss"); [put("soft", 3.25 + (k % 3) * .17 - (.08 if k > 2 else 0) + (.08 if k > 4 else 0), .5, .50 + (0 if k < 3 else .155 if k < 5 else .31), .15, GAY[(k * 3 + 1) % 8], "Silk", R.uniform(-12, 12)) for k in range(6)]
    for x, z, c, d in ((1.7, 2.05, GAY[0], GAY[2]), (3.4, 2.2, GAY[3], GAY[5])): put("cube", x, .5, z, (.40, .012, .40), c, "Silk", 0, 0, 45); put("cube", x + .10, .49, z + .10, (.20, .012, .20), d, "Silk", 0, 0, 45); put("cube", x - .10, .49, z - .10, (.20, .012, .20), d, "Silk", 0, 0, 45); [put("cube", x + .04 * math.sin(k), .5, z - .34 - k * .09, (.09, .01, .035), GAY[k], "Silk", 0, 0, 20 * (-1) ** k) for k in range(5)]


SHOPS = {0: cafe, 1: bakery, 2: books, 3: florist, 4: optician, 7: records, 8: hotel, 9: trattoria, 10: tailor, 11: cycles, 13: toys}


def render(row, out, samples):
    global R
    reset(); MESH.clear(); R = random.Random(row * 7 + 3); W = WIDTHS[row]; SHOPS[row](W)
    w = bpy.data.worlds.new("W"); bpy.context.scene.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.8, .85, 1, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .05
    use_cycles(samples, *SIZE); sc = bpy.context.scene; sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"; sc.render.film_transparent = True; sc.cycles.max_bounces = 6; sc.render.use_persistent_data = True
    a = (W / SIZE[0]) / (H / SIZE[1]); sc.render.pixel_aspect_x, sc.render.pixel_aspect_y = max(1, a), max(1, 1 / a)
    c = camera((W / 2, -3, H / 2), (W / 2, 5, H / 2)); c.data.type = "ORTHO"; c.data.ortho_scale = W if W * 1.0 >= H else H
    sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"
    for i, (y0, y1) in enumerate(SLABS): c.data.clip_start, c.data.clip_end = 3 + y0, 3 + y1; sc.render.filepath = f"{out}/{row:02d}_{i}.png"; bpy.ops.render.render(write_still=True)
    print("SHOP", row, SHOPS[row].__name__, len(bpy.data.objects), "things")


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:]; out, part, count, samples = a[0], int(a[1]), int(a[2]), int(a[3]); rows = [int(v) for v in a[4].split(",")] if len(a) > 4 else sorted(SHOPS)
    os.makedirs(out, exist_ok=True)
    for i, row in enumerate(rows):
        if i % count == part: render(row, out, samples)
