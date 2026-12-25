"""Chairs the shop sells: a mesh office chair, a gaming chair and the big one. Origin on the floor under the gas lift; front faces -Y."""
from gear import *
from shoplib import _object
import extras as X


def cloth(hexa): return material("Chair_" + hexa, hex_rgb(hexa), .66)


def rail(keys, m, n=26, sides=28, ends=(True, True), axis="Z", power=2.8):
    """A stuffed roll along a path. Rows: position on the axis, x, the other coordinate, width, depth, turn in degrees. Free ends are rounded off."""
    rows = smooth_profile(keys, n); out = []; L = abs(rows[-1][0] - rows[0][0])
    def cap(row, sign): return [((row[0] + sign * k[0] * min(row[3], row[4]),) + row[1:3] + (row[3] * k[1], row[4] * k[1], row[5])) for k in ((.40, .30), (.32, .62), (.18, .86))]
    d = 1 if rows[-1][0] > rows[0][0] else -1
    if ends[0]: rows = cap(rows[0], -d) + rows
    if ends[1]: rows = rows + cap(rows[-1], d)[::-1]
    for t, x, o, w, dp, r in rows:
        c, s = math.cos(math.radians(r)), math.sin(math.radians(r)); ring = [(x + a * c - b * s, o + a * s + b * c) for a, b in oval(0, 0, w, dp, sides, power)]
        out.append([(a, b, t) if axis == "Z" else (a, t, b) for a, b in ring])
    return loft(out, m, 80)


def mirror(rows): return [(t, -x, o, w, d, -r) for t, x, o, w, d, r in rows]


def foot(dark, metal, wide=1.0):
    """Star foot on castors, gas lift and tilt mechanism."""
    P = []
    for i in range(5):
        a = math.radians(90 + i * 72); c, s = math.cos(a), math.sin(a); leg = loft([[(x, y, z0 + z) for y, z in oval(0, 0, w, h, 20, 4)] for x, z0, w, h in smooth_profile([(.020, .104, .058, .040), (.10, .108, .052, .036), (.20, .098, .044, .030), (.29, .080, .038, .026), (.318, .072, .032, .020)], 14)], metal, 50)
        P.append(turn(leg, R(a, 4, "Z") @ Matrix.Diagonal((wide, 1, 1, 1)))); r = .302 * wide
        for k in (-1, 1): P.append(turn(C(.030, .017, (0, 0, 0), dark, segs=26, bevel=.005), T((r * c - k * .0145 * s, r * s + k * .0145 * c, .030)) @ R(a, 4, "Z") @ R(math.pi / 2, 4, "X")))
        P += [C(.009, .034, (r * c, r * s, .058), dark, segs=14), turn(C(.0335, .009, (0, 0, 0), dark, segs=26, bevel=.002), T((r * c, r * s, .032)) @ R(a, 4, "Z") @ R(math.pi / 2, 4, "X"))]
    return P + [C(.047, .062, (0, 0, .105), metal, segs=36, bevel=.010), C(.036, .15, (0, 0, .200), dark, segs=30, bevel=.004), C(.028, .10, (0, 0, .290), dark, segs=30, bevel=.003), C(.0165, .10, (0, 0, .350), material("Chrome", (.6, .6, .6), .12, 1), segs=28), B((.19, .26, .042), (0, .01, .392), dark, .010, 3), rtube([(.09, -.03, .392), (.17, -.03, .392), (.225, -.034, .386)], .0055, dark, 4), B((.050, .022, .009), (.232, -.034, .3855), dark, .004, 3)]


def bucket(acc, skin=None, metal=None, big=False):
    """Bucket seat: stuffed rolls run along the seat and the back in one piece."""
    skin = skin or material("ChairLeather", (.02, .02, .022), .5); dark, inner = material("BlackPlastic", (.014, .0145, .016), .42), material("ChairLeather", (.02, .02, .022), .5); k = 1.07 if big else 1.0; q = foot(dark, metal or material("GraphiteDark", (.02, .02, .02), .6), k)
    seat = [(.235, .172, .470, .080, .085, 6), (.12, .205, .480, .092, .118, 14), (-.06, .220, .480, .098, .128, 16), (-.20, .212, .466, .092, .112, 14), (-.262, .194, .448, .080, .085, 10)]; seat = [(y, x * k, z, w * k, h, r) for y, x, z, w, h, r in seat]
    q += [rail(seat, skin, 20, axis="Y"), rail(mirror(seat), skin, 20, axis="Y"), X.cushion("under", (.42 * k, .44, .040), (0, .0, .412), dark, .018, 0)]
    if big: n = 5; wd = .345 * k / n; q += [X.cushion("ch", (wd + .006, .500, .100), ((i - (n - 1) / 2) * wd, -.016, .462), inner, .028, .010, cuts=7) for i in range(n)]
    else: q += [X.cushion("seat", (.360, .500, .100), (0, -.014, .458), inner, .040, .016)] + [rtube([(s * .152, -.246, .478), (s * .156, -.236, .4985), (s * .158, -.10, .5065), (s * .158, .05, .5065), (s * .156, .20, .500)], .0042, acc, 5) for s in (-1, 1)]
    tilt = T((0, .222, .500)) @ R(math.radians(-10), 4, "X"); h = 1.06 if big else 1.0
    side = [(.020, .150, .040, .078, .084, 6), (.12, .182, .012, .094, .118, 20), (.26, .196, .000, .100, .134, 26), (.40, .184, .016, .088, .112, 18), (.52, .190, .026, .090, .096, 10), (.62, .190, .032, .092, .090, 6), (.71, .156, .038, .084, .084, 2), (.80, .116, .042, .070, .080, 0)]
    side = [(z * h, x * k, y, w * k, d, r) for z, x, y, w, d, r in side]; fine = smooth_profile(side, 43); cut = 27
    lower, upper = fine[:cut], fine[cut - 1:]; back = []
    for m_ in (lambda r: r, mirror): back += [rail(m_(lower), skin, len(lower), ends=(True, False)), rail(m_(upper), skin if big else acc, len(upper), ends=(False, True))]
    if big: back += [X.cushion("bch", (wd + .006, .090, .660), ((i - (n - 1) / 2) * wd, .044, .350), inner, .028, .010, cuts=7) for i in range(n)] + [X.cushion("top", (.215, .085, .200), (0, .044, .765), inner, .038, .010)]
    else: back += [X.cushion("back", (.330, .085, .800), (0, .046, .412), inner, .040, .012, cuts=11)]
    if big:
        for s in (-1, 1): back.append(rtube([(s * wd * n / 2 * 1.02, -.010, .04), (s * wd * n / 2 * 1.02, -.012, .22), (s * wd * n / 2 * 1.02, -.012, .42), (s * wd * n / 2 * 1.02, -.010, .66)], .0036, acc, 5))
    shell = rail([(.03, 0, .096, .300 * k, .040, 0), (.26 * h, 0, .098, .372 * k, .046, 0), (.60 * h, 0, .100, .360 * k, .046, 0), (.72 * h, 0, .100, .290 * k, .044, 0), (.795 * h, 0, .096, .190 * k, .036, 0)], dark, 24, 40, power=5)
    ink = material("ChairIvory", (.72, .69, .63), .5); hz = .722 * h; back += [shell, X.cushion("neck", (.225, .070, .120), (0, -.018, hz), acc if big else inner, .034, .012), X.cushion("lumbar", (.285, .075, .150), (0, -.016, .165), acc, .036, .014) if not big else B((.09, .004, .09), (0, .121, .63), metal, .002)]
    back += [turn(text("n", "PELLORY", .024, (0, 0, 0), ink, (math.pi / 2, 0, 0), .0004), T((0, -.0645, hz - .006))), turn(text("b", "PELLORY", .032, (0, 0, 0), ink, (math.pi / 2, 0, math.pi), .0004), T((0, .1238, .50)))]
    for s in (-1, 1):  # belt slots either side of the head
        if not big: back.append(turn(B((.052, .004, .024), (0, 0, 0), dark, .002), T((s * .092, .0015, .612)) @ R(math.radians(-s * 16), 4, "Y")))
    q += [turn(o, tilt) for o in back]
    for s in (-1, 1):
        x = .306 * k; q += [rtube([(s * .10, .03, .400), (s * (x - .05), .03, .402), (s * (x - .008), .03, .425), (s * x, .03, .475)], .0165, dark, 6), B((.034, .058, .105), (s * x, .03, .505), dark, .008, 3), B((.024, .044, .105), (s * x, .03, .590), metal if big else dark, .005, 3), B((.052, .095, .020), (s * x, .014, .640), dark, .007, 3), X.cushion("pad", (.088, .262, .034), (s * x, -.010, .662), dark, .016, .004)]
    return q


def mesh_back(dark, net, w=.47, h=.56, z0=.555, y0=.255):
    """A frame with a net in it, bent around the sitter: hollow from side to side, forward at the small of the back."""
    def S(u, v): return ((w / 2 - .018 * v) * u, y0 + .030 * (1 - u * u) - .034 * math.exp(-((v - .24) / .20) ** 2) + .075 * v + .055 * v * v, z0 + h * v)
    def edge(a, k=1.0):
        c, s = math.cos(a), math.sin(a); f = lambda t: math.copysign(abs(t) ** .42, t); return k * f(c), .5 + .5 * k * f(s)
    n, rings = 72, 9; bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap"); mid = bm.verts.new(S(0, .5)); grid = []
    for r in range(1, rings + 1): grid.append([(bm.verts.new(S(*edge(2 * math.pi * i / n, r / rings))), edge(2 * math.pi * i / n, r / rings)) for i in range(n)])
    def face(vs):
        f = bm.faces.new([v for v, _ in vs])
        for l, (_, (u, v)) in zip(f.loops, vs): l[uv].uv = (u * w / 2, v * h)
    for i in range(n):
        j = (i + 1) % n; face([(mid, (0, .5)), grid[0][i], grid[0][j]])
        for a, b in zip(grid, grid[1:]): face([a[i], b[i], b[j], a[j]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); q = [_object("net", bm, net, 80)]
    loop = [S(*edge(2 * math.pi * i / 60)) for i in range(61)]; q.append(tube("frame", loop, .0125, dark, 3))
    q.append(tube("bar", [S(u, .22) for u in (-.97, -.6, -.2, .2, .6, .97)], .010, dark, 3)); pad = X.cushion("lumbar", (.26, .026, .12), (0, S(0, .22)[1] + .016, S(0, .22)[2]), dark, .012, .006); q.append(pad)
    spine = [((0, .10, .392), .060, .040), ((0, .22, .400), .062, .038), ((0, .292, .455), .060, .036), ((0, .312, .56), .056, .032), ((0, S(0, .22)[1] + .040, .69), .052, .026), ((0, S(0, .5)[1] + .020, z0 + h * .5), .040, .020)]
    rs = []
    for i, (pt, a, b) in enumerate(spine):
        d = (Vector(spine[min(i + 1, len(spine) - 1)][0]) - Vector(spine[max(i - 1, 0)][0])).normalized(); nrm = Vector((0, d.z, -d.y))
        rs.append([tuple(Vector(pt) + Vector((x, 0, 0)) + nrm * z) for x, z in oval(0, 0, a, b, 24, 3)])
    keys = [tuple(c for p_ in r for c in p_) for r in rs]; fine = smooth_profile(keys, 22); q.append(loft([[tuple(k[i:i + 3]) for i in range(0, len(k), 3)] for k in fine], dark, 60)); return q


def office(p):
    dark, metal = material("BlackPlastic", (.014, .0145, .016), .42), material("GraphiteDark", (.02, .02, .02), .6); net, fab = material("ChairMesh", (.03, .03, .033), .7), cloth(p["AccentHex"])
    seat = X.cushion("seat", (.50, .48, .075), (0, -.005, .462), fab, .034, .014, cuts=13)
    for v in seat.data.vertices:  # the front edge falls away under the knees
        f = max(0, -.10 - v.co.y); v.co.z -= f * f * 1.9
    q = foot(dark, metal) + [seat, X.cushion("pan", (.44, .42, .030), (0, .005, .414), dark, .014, .0)] + mesh_back(dark, net)
    for s in (-1, 1):
        q += [B((.030, .062, .020), (s * .235, .045, .405), dark, .005), rtube([(s * .235, .045, .400), (s * .285, .045, .415), (s * .300, .042, .470), (s * .300, .030, .640)], .0145, dark, 5), B((.044, .070, .030), (s * .300, .026, .636), dark, .008, 3)]
        q.append(X.cushion("pad", (.082, .250, .030), (s * .298, -.010, .664), dark, .014, .004))
    q.append(turn(text("l", "PELLORY", .0105, (0, 0, 0), material("SatinGrey", (.2, .21, .22), .42, .3), (math.pi / 2, 0, math.pi), .0003), T((0, .355, .56)))); return q


def gaming(p): return bucket(cloth(p["AccentHex"]))


def big(p): return bucket(cloth(p["AccentHex"]), material("ChairIvory", (.72, .69, .63), .5), material("SteelBrushed", (.6, .6, .6), .35, 1.0), True)


def chair(p): return join(p["Id"], (office, gaming, big)[p["Look"]["Style"]](p))
