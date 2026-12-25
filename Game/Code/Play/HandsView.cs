using Godot;
using PCShop.Sim;
using PCShop.View;

namespace PCShop.Play;

/// <summary>What the player carries, in front of the camera: a carton or a small stack of boxes.</summary>
public partial class HandsView : Node3D
{
    private const float Small = 0.55f; // shown small and close, so it does not poke into shelves
    private readonly OpenCarton _open = new();
    private readonly BoxCloud _closed = new(true), _boxes = new();
    private int _now = -1;
    private float _sway, _in;
    private Vector3 _rest;

    public override void _Ready()
    {
        foreach (var n in new Node3D[] { _open, _closed, _boxes }) { AddChild(n); n.Visible = false; }
        Scale = Vector3.One * Small;
    }

    private static void NoShadow(Node n) { if (n is GeometryInstance3D g) g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; foreach (var c in n.GetChildren()) NoShadow(c); }

    public void Show(World w, Hand h)
    {
        int now = h.Carton != 0 && w.CartonById(h.Carton) is { } c ? HashCode.Combine(c.Id, c.Units.Count) : h.Units.Count == 0 ? 0 : h.Units.Aggregate(7, HashCode.Combine);
        if (now == _now) return;
        bool fresh = _now <= 0 || now == 0;
        _now = now;
        if (fresh) _in = 0;
        _open.Visible = _closed.Visible = _boxes.Visible = false;
        if (now == 0) return;
        if (h.Carton != 0 && w.CartonById(h.Carton) is { } k)
        {
            var p = w.Data.P(k.Product);
            _rest = new Vector3(0, -0.40f - p.Pack.H, -0.40f - p.Pack.D / 2);
            // Full cartons open as soon as they are carried: the player is about to use what is inside.
            _open.Visible = true;
            _open.Show(w, k);
        }
        else
        {
            var list = new List<BoxItem>();
            float y = 0, z = 0, high0 = 0, deep = 0; bool big = false;
            foreach (var (id, g) in h.Units.Where(w.HasUnit).Select(u => (u, w.Data.P(w.U(u).Product))).OrderByDescending(i => i.Item2.W * i.Item2.D))
            {
                bool lie = g.H > 0.30f && g.D < 0.25f;
                float high = lie ? g.D : g.H;
                if (y + high > 0.50f && list.Count > 0) { y = 0; z -= 0.26f; }
                list.Add(BoxItem.Of(w, id, new Transform3D(lie ? new Basis(Vector3.Right, -Mathf.Pi / 2) : Basis.Identity, new Vector3(0, y + high / 2, z))));
                y += high;
                big |= World.Bulk(g) >= 6; high0 = Math.Max(high0, y); deep = Math.Max(deep, lie ? g.H : g.D);
            }
            _boxes.Set(list);
            _boxes.Visible = true;
            // Big boxes are carried in front of the belly like a carton, small ones a little to the side.
            _rest = big ? new Vector3(0, -0.40f - high0, -0.40f - deep / 2) : new Vector3(0.20f, -0.58f, -0.72f);
        }
        NoShadow(this);
    }

    public void Follow(Camera3D cam, float speed, double delta)
    {
        float dt = (float)delta;
        _in = Mathf.MoveToward(_in, 1, dt * 4.5f);
        _sway += dt * Math.Min(speed, 4) * 2.2f;
        float up = 1 - (1 - _in) * (1 - _in);
        var at = _rest + new Vector3(MathF.Sin(_sway) * 0.010f, Math.Abs(MathF.Cos(_sway)) * 0.012f - (1 - up) * 0.35f, 0);
        // Tip the box a little toward the eyes so that its contents can be seen.
        GlobalTransform = cam.GlobalTransform * new Transform3D(new Basis(Vector3.Right, 0.30f).Scaled(Vector3.One * Small), at * Small);
    }
}
