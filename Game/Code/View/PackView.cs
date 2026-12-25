using Godot;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>Parcels on a packing table: the one being packed, open or taped, and those waiting for the courier.</summary>
public partial class PackView : Node3D
{
    private const float Top = 0.922f;
    private readonly Node3D _work = new(), _done = new();
    private string _now = "";
    private bool _sealer;
    private readonly Dictionary<int, Node3D> _parcels = [];
    /// <summary>Parcels the rules have already sent off while the courier is still on the way to the table.</summary>
    public static readonly HashSet<int> Kept = [];
    private static StandardMaterial3D? _kraft, _tape, _white;
    public override void _Ready() { AddChild(_work); AddChild(_done); }

    private static StandardMaterial3D Kraft => _kraft ??= new StandardMaterial3D { AlbedoTexture = Mats.Tex("Pbr/kraft_diff.jpg"), AlbedoColor = new Color(0.97f, 0.95f, 0.92f), NormalEnabled = true, NormalTexture = Mats.Tex("Pbr/kraft_nor.jpg"), Roughness = 0.86f, MetallicSpecular = 0.35f, Uv1Triplanar = true, Uv1Scale = Vector3.One * 2f };
    private static StandardMaterial3D Tape => _tape ??= new StandardMaterial3D { AlbedoColor = new Color(0.62f, 0.45f, 0.26f, 0.72f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.12f, MetallicSpecular = 0.6f };
    private static StandardMaterial3D White => _white ??= new StandardMaterial3D { AlbedoColor = new Color(0.93f, 0.93f, 0.92f), Roughness = 0.6f };

    private static void Slab(Node3D to, Vector3 size, Vector3 at, Material m, Basis? turn = null) => to.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = m }, Transform = new Transform3D(turn ?? Basis.Identity, at) });

    public void Sync(Sim.World w, int table)
    {
        var o = w.S.WebOrders.Find(x => x.Table == table && x.Status == "packing");
        var ready = w.S.WebOrders.Where(x => x.Table == table && (x.Status == "packed" || Kept.Contains(x.Id))).Take(7).ToList();
        string now = (o == null ? "" : $"{o.Id}|{o.Box}|{o.Units.Count}|{o.Padding}|{o.Paper}|{o.Taped}") + "#" + string.Join(",", ready.Select(r => r.Id));
        if (!_sealer && w.HasTool("sealer")) { _sealer = true; Models.Spawn(this, "Props/BoxSealer", new Vector3(0.60f, Top - 0.002f, -0.215f), -8); }
        if (now == _now) return;
        _now = now;
        UI.Ui.Clear(_work); UI.Ui.Clear(_done);
        _parcels.Clear();
        if (o != null) Current(w, o);
        // Finished parcels pile up on the left, the big ones below.
        float y = Top;
        foreach (var r in ready.OrderByDescending(r => Size(w, r).X * Size(w, r).Z))
        {
            var s = Size(w, r);
            if (y + s.Y > Top + 0.72f) continue;
            var n = new Node3D { Transform = new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2 + (r.Id * 37 % 9 - 4) * 0.012f), new Vector3(-0.62f, y, 0.04f)) };
            _done.AddChild(n);
            _parcels[r.Id] = n;
            Closed(w, n, r, s);
            y += s.Y;
        }
    }

    /// <summary>The largest box needs the free side of the table.</summary>
    private static float WorkX(string box) => box == "XL" ? 0.16f : 0.06f;

    /// <summary>What the camera should look at, and how far away it should be, for a box of this size.</summary>
    public static (Vector3 At, float Far) Focus(Sim.World w, string box) { var b = Array.Find(w.ShipBoxes, x => x.Id == box); return (new Vector3(box == "" ? 0.02f : WorkX(box) + 0.02f, Top + (b?.H ?? 0.1f) * 0.45f, 0.02f), 1.16f + (b == null ? 0.42f : b.H * 0.85f + b.W * 0.28f)); }

    /// <summary>Where a finished parcel stands, or null when it is not in sight.</summary>
    public Transform3D? Where(int order) => _parcels.TryGetValue(order, out var n) ? n.GlobalTransform : null;
    public float Height(int order) => _parcels.TryGetValue(order, out var n) ? n.Position.Y : 0;
    /// <summary>A closed parcel on its own, for the courier's cart.</summary>
    public static Node3D Parcel(Sim.World w, WebOrder o) { var n = new Node3D(); Closed(w, n, o, Size(w, o)); return n; }

    public static Vector3 Size(Sim.World w, WebOrder o) { var b = Array.Find(w.ShipBoxes, x => x.Id == o.Box) ?? w.ShipBoxes[1]; return new Vector3(b.W, b.H, b.D); }

    private void Current(Sim.World w, WebOrder o)
    {
        var at = new Node3D { Position = new Vector3(WorkX(o.Box), Top, 0.06f) };
        _work.AddChild(at);
        var goods = o.Units.Where(w.HasUnit).Select(u => w.Data.P(w.U(u).Product)).OrderByDescending(p => p.W * p.H * p.D).ToList();
        if (o.Box == "")
        {
            // Not in a box yet: the goods lie on the table.
            var list = new List<BoxItem>();
            float x = -0.22f, y = 0;
            foreach (var p in goods)
            {
                bool flat = p.D < p.H;
                float high = flat ? p.D : p.H;
                list.Add(new BoxItem(new Transform3D(flat ? new Basis(Vector3.Right, -Mathf.Pi / 2) : Basis.Identity, new Vector3(p.W > 0.3f ? 0 : x, y + high / 2, 0.02f)), new Vector3(p.W, p.H, p.D), Goods.Layer(p.Id)));
                if (p.W > 0.3f || x > 0.1f) { y += high; x = -0.22f; } else x += 0.28f;
            }
            var c = new BoxCloud(); at.AddChild(c); c.Set(list);
            return;
        }
        var s = Size(w, o);
        if (o.Taped) { Closed(w, at, o, s); return; }
        Open(at, s);
        // The goods at their places inside; they stand on the bottom, turned so that they fit.
        var inside = new List<BoxItem>();
        float px = -s.X / 2 + 0.01f, py = 0.006f, row = 0;
        foreach (var p in goods)
        {
            float[] d = [p.W, p.H, p.D];
            int thin = Array.IndexOf(d, d.Min()), wide = Array.IndexOf(d, d.Max()), mid = 3 - thin - wide;
            var axes = new Vector3[3];
            axes[wide] = Vector3.Right; axes[thin] = Vector3.Up; axes[mid] = wide == mid ? Vector3.Back : Vector3.Forward;
            var turn = new Basis(axes[0], axes[1], axes[2]);
            if (turn.Determinant() < 0) { axes[mid] = -axes[mid]; turn = new Basis(axes[0], axes[1], axes[2]); }
            if (px + d[wide] > s.X / 2) { px = -s.X / 2 + 0.01f; py += row; row = 0; }
            inside.Add(new BoxItem(new Transform3D(turn, new Vector3(px + d[wide] / 2, py + d[thin] / 2, 0)), new Vector3(p.W, p.H, p.D), Goods.Layer(p.Id)));
            px += d[wide] + 0.008f; row = Math.Max(row, d[thin]);
        }
        var cloud = new BoxCloud(); at.AddChild(cloud); cloud.Set(inside);
        if (o.Padding)
        {
            // Air cushions fill what is left.
            var wrap = Mats.For("BubbleWrap");
            var rng = new RandomNumberGenerator { Seed = (ulong)o.Id };
            float top = Math.Min(s.Y - 0.03f, py + row + 0.02f);
            for (float x = -s.X / 2 + 0.055f; x < s.X / 2 - 0.03f; x += 0.092f)
                for (float z = -s.Z / 2 + 0.05f; z < s.Z / 2 - 0.03f; z += 0.082f)
                    at.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.05f, Height = 0.060f, RadialSegments = 16, Rings = 8, Material = wrap }, Transform = new Transform3D(new Basis(Vector3.Up, rng.Randf() * 3) * new Basis(Vector3.Right, rng.RandfRange(-0.3f, 0.3f)), new Vector3(x + rng.RandfRange(-0.01f, 0.01f), Math.Min(top, s.Y - 0.035f) + rng.RandfRange(-0.012f, 0.012f), z + rng.RandfRange(-0.01f, 0.01f))) });
        }
        if (o.Paper) { Slab(at, new Vector3(0.105f, 0.0012f, 0.148f), new Vector3(0.02f, s.Y - 0.018f, 0.01f), White, new Basis(Vector3.Up, 0.3f)); at.AddChild(new Label3D { Text = T("pack.thank-you"), Font = Fonts.Bold, FontSize = 40, PixelSize = 0.0004f, Modulate = UI.Ui.TealDark, OutlineSize = 0, Transform = new Transform3D(new Basis(Vector3.Up, 0.3f) * new Basis(Vector3.Right, -Mathf.Pi / 2), new Vector3(0.02f, s.Y - 0.0168f, 0.01f)) }); }
    }

    private static void Open(Node3D to, Vector3 s)
    {
        const float t = 0.004f;
        float hw = s.X / 2 + t, hd = s.Z / 2 + t;
        Slab(to, new Vector3(s.X + 2 * t, t, s.Z + 2 * t), new Vector3(0, t / 2, 0), Kraft);
        foreach (int q in new[] { -1, 1 })
        {
            Slab(to, new Vector3(s.X + 2 * t, s.Y, t), new Vector3(0, s.Y / 2, q * (hd - t / 2)), Kraft); Slab(to, new Vector3(t, s.Y, s.Z), new Vector3(q * (hw - t / 2), s.Y / 2, 0), Kraft);
            float flap = Math.Min(s.Z / 2, 0.16f);
            var a = new Basis(Vector3.Right, q * Mathf.DegToRad(116)); var b = new Basis(Vector3.Back, -q * Mathf.DegToRad(104));
            Slab(to, new Vector3(s.X, flap, t * 0.8f), new Vector3(0, s.Y, q * (hd - t / 2)) + a * new Vector3(0, flap / 2, 0), Kraft, a);
            Slab(to, new Vector3(t * 0.8f, flap, s.Z - 0.01f), new Vector3(q * (hw - t / 2), s.Y, 0) + b * new Vector3(0, flap / 2, 0), Kraft, b);
        }
    }

    private static void Closed(Sim.World w, Node3D to, WebOrder o, Vector3 s)
    {
        Slab(to, s, new Vector3(0, s.Y / 2, 0), Kraft);
        Slab(to, new Vector3(s.X + 0.0012f, 0.0008f, 0.050f), new Vector3(0, s.Y + 0.0004f, 0), Tape);
        foreach (int q in new[] { -1, 1 }) Slab(to, new Vector3(0.0008f, 0.07f, 0.050f), new Vector3(q * (s.X / 2 + 0.0004f), s.Y - 0.035f, 0), Tape);
        if (o.Label == "") return;
        float wide = Math.Min(0.15f, s.X * 0.55f), h = wide * 0.66f;
        var at = new Vector3(s.X * 0.18f, s.Y + 0.0016f, s.Z * 0.20f);
        Slab(to, new Vector3(wide, 0.0008f, h), at, White);
        var flat = new Basis(Vector3.Right, -Mathf.Pi / 2);
        to.AddChild(new Label3D { Text = o.Label.Replace(", ", "\n") + "\n" + (Array.Find(w.Economy.Shipping, m => m.Id == o.Method)?.Name.ToString() ?? "").ToUpperInvariant(), Font = Fonts.Bold, FontSize = 44, PixelSize = wide / 460f, Modulate = new Color("15191b"), OutlineSize = 0, HorizontalAlignment = HorizontalAlignment.Left, Transform = new Transform3D(flat, at + new Vector3(-wide * 0.06f, 0.001f, 0)) });
    }
}
