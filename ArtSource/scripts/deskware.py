"""What stands and lies about on counters and desks: the notepad with its pen (the page is drawn by notepad.py; the reader sits at -y) and the clamp lamp. Metres."""
from gear import *
from shoplib import _object
from props import prop


def sheet(w, d, z, m):
    """A flat page with 0..1 UVs, face up."""
    bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap"); f = bm.faces.new([bm.verts.new((x * w / 2, y * d / 2, z)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    for l, c in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): l[uv].uv = c
    return _object("page", bm, m, 30)


def pen(m, ink):
    """Lies along x, tip at -x."""
    ring = lambda x, r, n=20: [(x, r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n)) for k in range(n)]
    q = [loft([ring(x, r) for x, r in ((-.0560, .0024), (-.0470, .0043), (.0420, .0046), (.0600, .0044), (.0604, .0040))], ink, 35), loft([ring(x, r) for x, r in ((-.0650, .0004), (-.0640, .0008), (-.0560, .0023), (-.0555, .0026), (-.0535, .0028))], m["steel"], 35)]
    q += [loft([ring(x, r) for x, r in ((.0600, .0022), (.0700, .0022), (.0706, .0018))], m["steel"], 35), loft([ring(x, r) for x, r in ((.0405, .00475), (.0425, .00475))], m["steel"], 35)]
    q += [B((.0380, .0032, .0009), (.0400, 0, .0066), m["steel"], .0003), B((.0040, .0032, .0030), (.0570, 0, .0052), m["steel"], .0003), C(.0011, .0032, (.0222, 0, .0058), m["steel"], axis="Y", segs=12)]
    return q


def notepad(w=.148, d=.210, h=.009):
    m = G(); paper = material("PaperStack", (.74, .73, .68), .9); q = [B((w, d, .0012), (0, 0, .0006), material("CardGrey", (.28, .26, .23), .9)), B((w - .0010, d - .0008, h - .0014), (0, -.0002, .0012 + (h - .0014) / 2), paper)]
    # A few sheets have slipped, and the glued edge at the top.
    q += [B((w - .0008, d - .0010, .0003), (x, y, z), paper, rot=R(math.radians(a), 4, "Z")) for x, y, z, a in ((.0008, -.0010, .0032, .25), (-.0006, -.0006, .0052, -.2), (.0004, -.0012, .0070, .3))]
    q += [B((w + .0006, .0010, h - .0004), (0, d / 2, h / 2 + .0002), material("GlueTeal", (.02, .26, .23), .5)), sheet(w - .0010, d - .0006, h - .0001, material("P_notepad", (.8, .8, .8), .85))]
    ink = material("PenBlue", (.015, .055, .26), .3, coat=.4); M = T((.046, -.034, h + .0046)) @ R(math.radians(62), 4, "Z")
    parts = pen(m, ink)
    for o in parts: apply(o)
    return join("Notepad", q + [turn(o, M) for o in parts])


def lamp(arm):
    """The desk lamp in two pieces, so that the arm can point another way than its clamp. The clamp's origin lies on the edge of the table top, the
    table towards +y; the arm's origin is the pin it turns on."""
    o = prop("DeskLamp" if arm else "DeskLampClamp", "desk_lamp_arm_01", 7000, .75); me = o.data; edge, pin, jaw, top = Vector((.0128, -.006, .066)), Vector((.0128, -.0175, .0705)), .055, .040
    at = {}; root = {}
    def find(a):
        while root[a] != a: a = root[a]
        return a
    for v in me.vertices: root[v.index] = at.setdefault(tuple(round(c, 5) for c in v.co), v.index)
    for e in me.edges:
        a, b = find(e.vertices[0]), find(e.vertices[1])
        if a != b: root[max(a, b)] = min(a, b)
    low = {}
    for v in me.vertices: r = find(v.index); low[r] = min(low.get(r, 9), v.co.z)
    own = {v.index for v in me.vertices if (low[find(v.index)] > .0685) == arm}
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in own], context="VERTS")
    for v in bm.verts:
        if not arm and v.co.z < jaw: v.co.z -= top - .015  # opened as far as a table top is thick
        v.co -= pin if arm else edge
    bm.to_mesh(me); bm.free(); return o


JOBS = [("Props", notepad), ("Props", lambda: lamp(True)), ("Props", lambda: lamp(False))]
