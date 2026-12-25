using Godot;
using PCShop.Sim;
using PCShop.UI;

namespace PCShop.View;

/// <summary>The PCs standing on a workbench or a job shelf, the loose parts beside them, and the monitor on the bench.</summary>
public partial class PcStand(bool bench) : Node3D
{
    private const float Top = 0.922f;
    public static readonly Vector3 PcAt = new(-0.14f, Top + 0.002f, -0.02f);
    public PcModel? Model { get; private set; }
    /// <summary>Loose parts on the bench by unit number.</summary>
    public readonly Dictionary<int, PcModel.Piece> Tray = [];
    /// <summary>The side panel leaning at the back of the bench.</summary>
    public PcModel.Piece? Panel { get; private set; }
    private readonly Dictionary<int, PcModel> _shelf = [];
    private readonly Dictionary<int, Transform3D> _last = [];
    private readonly Node3D _loose = new(), _side = new();
    private BoxCloud? _boxes;
    private string _trayNow = "", _panelNow = "";
    private int _pc;
    private BenchScreen? _screen, _lapScreen;
    private Leads? _leads;
    private BenchDevices? _devices;
    /// <summary>The electric screwdriver is used.</summary>
    public void Drive() => _devices?.Drive();
    /// <summary>Where the mouse of the bench lies.</summary>
    public static readonly Vector3 Mouse = new(0.846f, Top + 0.002f, 0.004f);
    private LiveScreen? _lap;
    private Flip? _flip;
    /// <summary>A laptop is just being turned over or opened.</summary>
    public bool Turning => _flip != null;

    public override void _Ready()
    {
        AddChild(_loose); AddChild(_side);
        if (!bench) return;
        AddChild(_boxes = new BoxCloud()); AddChild(_devices = new BenchDevices());
        // A small monitor on the arm.
        var at = new Vector3(0.50f, 1.285f, -0.235f);
        var turn = new Basis(Vector3.Up, Mathf.DegToRad(-14)) * new Basis(Vector3.Right, Mathf.DegToRad(-4));
        var frame = new Node3D { Transform = new Transform3D(turn, at) };
        AddChild(frame);
        frame.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.530f, 0.318f, 0.022f), Material = Mats.For("BlackPlastic") } });
        frame.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.300f, 0.180f, 0.022f), Material = Mats.For("GreyPlastic") }, Position = new Vector3(0, -0.01f, -0.020f) });
        frame.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.030f, 0.030f, 0.060f), Material = Mats.For("Graphite") }, Position = new Vector3(0, -0.02f, -0.045f) });
        var quad = LiveScreen.Create(new QuadMesh { Size = new Vector2(0.510f, 0.287f) }, new Vector2I(960, 540), 1.0f);
        quad.Position = new Vector3(0, 0.004f, 0.0114f);
        frame.AddChild(quad);
        _screen = new BenchScreen(quad);
        AddChild(_screen);
        AddChild(_leads = new Leads());
        Models.Spawn(this, "Products/keyboard-quillon-k1", new Vector3(0.572f, Top + 0.0005f, -0.018f));
        Models.Spawn(this, "Products/mouse-quillon-m7", Mouse, -4);
        // The screen of a laptop on the bench; it moves to wherever the lid is.
        AddChild(_lap = LiveScreen.Create(new QuadMesh { Size = LaptopLayout.Picture }, new Vector2I(960, 600), 1.05f));
        _lap.Visible = false;
        AddChild(_lapScreen = new BenchScreen(_lap, true));
    }

    public void Sync(Sim.World w, int furniture)
    {
        if (!bench) { Shelf(w, furniture); return; }
        var pc = w.PcOn(furniture);
        bool changed = false;
        if ((pc?.Id ?? 0) != _pc) { _pc = pc?.Id ?? 0; EndFlip(); Model?.QueueFree(); Model = null; changed = true; }
        PcModel? was = null;
        if (pc != null && Model?.Laptop is { } old && pc.PanelOn != (old.Now == LaptopLayout.Pose.Open)) { EndFlip(); was = Model; Model = null; }
        if (pc != null && Model == null) AddChild(Model = new PcModel { Position = PcAt });
        if (pc != null) changed |= Model!.Show(w, pc);
        changed |= Loose(w, furniture, pc);
        if (changed) Travel(pc, was != null);
        if (was != null) StartFlip(was);
        _devices?.Sync(w, pc);
        bool laptop = Model?.Laptop != null, glass = Model?.Laptop is { Now: LaptopLayout.Pose.Open } && pc!.Has("display") && _flip == null;
        _leads!.Set(!laptop && pc != null && pc.Has("psu") && pc.Has("motherboard") ? Model!.Layout as PcLayout : null, pc != null && pc.Has("gpu"), pc is { Linked: true });
        _screen!.Tick(w, laptop ? null : pc);
        _lapScreen!.Tick(w, laptop && glass ? pc : null);
        _lap!.Visible = glass && pc!.On && !_lapScreen.Dark;
        if (glass) _lap.Transform = Model!.Transform * Model.Laptop!.Glass;
    }

    private void StartFlip(PcModel was)
    {
        var now = Model!;
        bool apart = now.Laptop!.Now == LaptopLayout.Pose.Turned;
        var inside = apart ? now : was; var stands = apart ? was : now;
        string id = now.Have.Find(h => h.Slot == "case").P.Id;
        // The cover stands at the back of the bench while the laptop is open.
        var mid = Models.Get("Products/" + id + "_panel").GetAabb();
        AddChild(_flip = new Flip(stands.Laptop!, id, stands.Have, apart, inside, Lean(mid.Size) * new Transform3D(Basis.Identity, -mid.GetCenter())));
        stands.Visible = false;
        if (Panel != null) Panel.Node.Visible = false;
        if (apart) was.QueueFree();
        _flip.Done = () => { _flip = null; now.Visible = true; if (!apart) was.QueueFree(); if (Panel != null) Panel.Node.Visible = true; };
    }
    private void EndFlip() { if (_flip is { } f) { f.Finish(); } }

    /// <summary>A laptop is shut and rolled over to get at its inside, and the bottom cover comes off; or all of that backwards.</summary>
    private partial class Flip(LaptopLayout lap, string id, List<(string Slot, ProductDef P)> have, bool apart, PcModel inside, Transform3D lean) : Node3D
    {
        private const float Shut = 0.28f, Roll = 0.52f, Off = 0.34f, Total = Shut + Roll + Off;
        public Action? Done;
        private float _t;
        private readonly Node3D _body = new(), _lid = new(), _cover = new();
        private static void Put(Node3D on, string model, Transform3D at) => on.AddChild(new MeshInstance3D { Mesh = Models.Get(model), Transform = at });
        private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

        public override void _Ready()
        {
            AddChild(_body); AddChild(_cover); _body.AddChild(_lid);
            Put(_body, $"Products/{id}_deck", Transform3D.Identity); Put(_lid, $"Products/{id}_lid", Transform3D.Identity); Put(_cover, $"Products/{id}_panel", Transform3D.Identity);
            foreach (var (slot, p) in have) if (slot == "display") Put(_lid, "Products/" + p.Id, lap.InLid); else if (slot == "keyboard") foreach (var (m, at) in lap.Place(slot, p, have)) Put(_body, m, at);
            Set();
        }

        public override void _Process(double delta) { _t += (float)delta; if (_t >= Total) Finish(); else Set(); }

        private void Set()
        {
            float u = apart ? _t : Total - _t, roll = Ease((u - Shut) / Roll), off = Ease((u - Shut - Roll) / Off);
            bool lies = u > Shut + Roll;
            _body.Visible = !lies; inside.Visible = lies;
            _lid.Transform = lap.Lid(Mathf.Lerp(LaptopLayout.Angle, 180, Ease(u / Shut)));
            _body.Transform = new Transform3D(Basis.Identity, PcAt) * lap.Rolling(roll);
            var on = _body.Transform * LaptopLayout.Cover;
            var q = on.Basis.GetRotationQuaternion().Slerp(lean.Basis.GetRotationQuaternion(), off);
            _cover.Transform = off <= 0 ? on : new Transform3D(new Basis(q), on.Origin.Lerp(lean.Origin, off) + new Vector3(0, MathF.Sin(off * Mathf.Pi) * 0.16f, 0));
        }

        public void Finish() { SetProcess(false); Visible = false; inside.Visible = apart; Done?.Invoke(); QueueFree(); }
    }

    private static Transform3D Lean(Vector3 size) => new(new Basis(Vector3.Up, 0.10f) * new Basis(Vector3.Right, -0.16f), new Vector3(-0.60f, Top + size.Y / 2 - 0.004f, -0.235f));

    private void Shelf(Sim.World w, int id)
    {
        var here = w.S.Pcs.Where(p => p.Shelf == id).ToList();
        foreach (var gone in _shelf.Keys.Where(k => !here.Exists(p => p.Id == k)).ToList()) { _shelf[gone].QueueFree(); _shelf.Remove(gone); }
        foreach (var p in here)
        {
            if (!_shelf.TryGetValue(p.Id, out var m)) AddChild(_shelf[p.Id] = m = new PcModel { Shut = true });
            m.Show(w, p);
            float[] decks = [0.125f, 0.725f, 1.325f];
            // Front to the shopper's side, so the names and lights can be seen.
            m.Transform = new Transform3D(new Basis(Vector3.Up, (m.Laptop != null ? 0 : -Mathf.Pi / 2) + (p.Id * 37 % 7 - 3) * 0.02f), new Vector3((p.Slot % 2 == 0 ? -1 : 1) * 0.29f, decks[p.Slot / 2] , 0.02f));
        }
    }

    /// <summary>How a part lies on the table: which way it is turned.</summary>
    private static Basis Lie(ProductDef p) => p.Category switch
    {
        "motherboard" or "cpu" or "ssd" or "cooler" or "mobile" => new Basis(Vector3.Right, -Mathf.Pi / 2), "ram" => new Basis(Vector3.Back, Mathf.Pi / 2), "fan" => new Basis(Vector3.Back, -Mathf.Pi / 2), _ => Basis.Identity,
    };

    private bool Loose(Sim.World w, int id, Pc? pc)
    {
        var units = w.TrayOf(id).Where(w.HasUnit).ToList();
        string now = string.Join(",", units) + (pc != null && pc.Has("case"));
        bool changed = now != _trayNow;
        string panel = pc is { PanelOn: false } && w.PartOf(pc, "case") is { } c ? c.Id : "";
        if (panel != _panelNow)
        {
            _panelNow = panel;
            Ui.Clear(_side);
            Panel = null;
            if (panel != "")
            {
                var g = PcModel.Group(_side, [("Products/" + panel + "_panel", Transform3D.Identity)]);
                g.Node.Transform = Lean(g.Size);
                Panel = g;
            }
        }
        if (!changed) return false;
        _trayNow = now;
        Ui.Clear(_loose);
        Tray.Clear();
        var boxes = new List<BoxItem>();
        // Big things first; each takes the first free spot on the right, then in front of the PC, then on the left.
        (float X0, float X1, float Z0, float Z1)[] areas = [(0.42f, 0.88f, 0.075f, 0.385f), (-0.62f, 0.40f, 0.19f, 0.385f), (-0.88f, -0.46f, -0.16f, 0.17f)];
        var taken = new List<Rect2>();
        var made = new List<(int Unit, PcModel.Piece P, Vector3 Size)>();
        foreach (int u in units)
        {
            var p = w.Data.P(w.U(u).Product);
            string model = "Products/" + p.Id;
            bool part = PcRules.SlotsFor(p).Any() && Models.Exists(model);
            if (!part) { boxes.Add(new BoxItem(Transform3D.Identity, new Vector3(p.W, p.H, p.D), Goods.Layer(p.Id))); continue; }
            var turn = Lie(p);
            List<(string, Transform3D)> list = [(model, new Transform3D(turn, Vector3.Zero))];
            if (p.Category == "ram") for (int i = 1; i < p.Spec.Sticks; i++) list.Add((model, new Transform3D(turn, new Vector3(0, 0, i * 0.046f))));
            if (p.Category == "mobile") for (int i = 1; i < p.Spec.Sticks; i++) list.Add((model, new Transform3D(turn, new Vector3(0, 0, i * 0.036f))));
            if (p.Category == "fan") for (int i = 1; i < p.Spec.Count; i++) list.Add((model, new Transform3D(turn, new Vector3(0, i * 0.0265f, 0))));
            if (p.Category == "cooler" && p.Spec.RadMm > 0) list.Add((model + "_rad", new Transform3D(new Basis(Vector3.Right, Mathf.Pi), new Vector3(p.Spec.RadMm / 2000f - 0.03f, 0, 0.125f))));
            var g = PcModel.Group(_loose, list);
            PcModel.Lights(g.Node, false);
            PcModel.Wear(g, p, w.U(u));
            made.Add((u, g, g.Size));
            Tray[u] = g;
        }
        foreach (var (u, g, size) in made.OrderByDescending(m => m.Size.X * m.Size.Z))
        {
            var p = w.Data.P(w.U(u).Product);
            if (p.Category == "case")
            {
                // A new case waits on the mat until the build starts, or on the floor beside the bench.
                bool free = pc == null || !pc.Has("case");
                g.Node.Position = free ? new Vector3(PcAt.X, Top + size.Y / 2, PcAt.Z) : new Vector3(-0.35f, size.Y / 2 + 0.01f, 0.0f);
                continue;
            }
            bool done = false;
            for (int layer = 0; layer < 3 && !done; layer++)
                foreach (var (x0, x1, z0, z1) in areas)
                {
                    foreach (bool quarter in new[] { false, true })
                    {
                        float a = quarter ? size.Z : size.X, b = quarter ? size.X : size.Z;
                        for (float z = z0; z + b <= z1 + 0.001f && !done; z += 0.02f)
                            for (float x = x1 - a; x >= x0 - 0.001f && !done; x -= 0.02f)
                            {
                                var r = new Rect2(x + layer * 10, z, a + 0.012f, b + 0.012f);
                                if (taken.Exists(t => t.Intersects(r))) continue;
                                taken.Add(r);
                                g.Node.Transform = new Transform3D(new Basis(Vector3.Up, (quarter ? Mathf.Pi / 2 : 0) + (u * 37 % 9 - 4) * 0.012f), new Vector3(x + a / 2, Top + size.Y / 2 + layer * 0.055f, z + b / 2));
                                done = true;
                            }
                        if (done) break;
                    }
                    if (done) break;
                }
            if (!done) g.Node.Position = new Vector3(0.2f, Top + 0.1f + size.Y / 2, 0.3f);
        }
        float bx = -0.80f, by = 0;
        for (int i = 0; i < boxes.Count; i++) { boxes[i] = boxes[i] with { At = new Transform3D(Basis.Identity, new Vector3(bx, Top + by + boxes[i].Size.Y / 2, -0.10f)) }; by += boxes[i].Size.Y; if (by > 0.4f) { by = 0; bx += 0.30f; } }
        _boxes!.Set(boxes);
        return true;
    }

    /// <summary>Parts move from where they were to where they are now.</summary>
    private void Travel(Pc? pc, bool turned)
    {
        var now = new Dictionary<int, Node3D>();
        foreach (var (u, g) in Tray) now[u] = g.Node;
        if (pc != null && Model != null) foreach (var p in pc.Parts) if (Model.Parts.TryGetValue(p.Slot, out var g)) now[p.Unit] = g.Node;
        foreach (var (u, n) in now)
        {
            if (!n.IsInsideTree()) continue;
            var to = n.Transform;
            var from = _last.TryGetValue(u, out var was) ? n.GetParentNode3D().GlobalTransform.AffineInverse() * was : _last.Count == 0 ? to : new Transform3D(to.Basis, n.GetParentNode3D().GlobalTransform.AffineInverse() * (GlobalTransform * new Vector3(0.15f, Top + 0.42f, 0.75f)));
            _last[u] = n.GlobalTransform;
            if (from.Origin.DistanceTo(to.Origin) < 0.004f || turned && n.GetParent() == Model) continue;
            // Out of the case towards the builder, across, and straight into place.
            Vector3 a = from.Origin, b = to.Origin; var out1 = Model?.Laptop is { Now: LaptopLayout.Pose.Open } ? new Vector3(0, 0.13f, 0.11f) : new Vector3(0, 0, 0.20f);
            bool into = n.GetParent() == Model, leaves = !into && was != default && pc != null;
            Quaternion q0 = from.Basis.Orthonormalized().GetRotationQuaternion(), q1 = to.Basis.Orthonormalized().GetRotationQuaternion();
            void Step(float t)
            {
                if (!IsInstanceValid(n)) return;
                float e = t * t * (3 - 2 * t);
                var mid = into ? b + out1 : leaves ? a + new Vector3(0, 0.16f, 0.16f) : (a + b) / 2 + new Vector3(0, 0.12f, 0);
                n.Transform = new Transform3D(new Basis(q0.Slerp(q1, Math.Min(1, e * 1.35f))), a.Lerp(mid, e).Lerp(mid.Lerp(b, e), e));
            }
            Step(0);
            n.CreateTween().TweenMethod(Callable.From<float>(Step), 0f, 1f, 0.38f);
        }
        foreach (int gone in _last.Keys.Where(k => !now.ContainsKey(k)).ToList()) _last.Remove(gone);
    }

    /// <summary>A cloud of dust blown out of the case.</summary>
    public void Puff(Vector3 at)
    {
        var p = new CpuParticles3D
        {
            Position = at, Emitting = true, OneShot = true, Amount = 40, Lifetime = 1.1, Explosiveness = 0.85f, Direction = new Vector3(0.1f, 0.5f, 1), Spread = 40, InitialVelocityMin = 0.25f, InitialVelocityMax = 0.8f, DampingMin = 0.7f, DampingMax = 1.2f, Gravity = new Vector3(0, -0.12f, 0),
            ScaleAmountMin = 0.5f, ScaleAmountMax = 1.4f, Mesh = new QuadMesh { Size = new Vector2(0.05f, 0.05f), Material = new StandardMaterial3D { BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, BillboardKeepScale = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true, AlbedoColor = new Color(0.62f, 0.58f, 0.52f, 0.30f), AlbedoTexture = Soft(), Roughness = 1 } },
        };
        var ramp = new Gradient(); ramp.SetColor(0, new Color(1, 1, 1, 1)); ramp.SetColor(1, new Color(1, 1, 1, 0));
        p.ColorRamp = ramp;
        AddChild(p);
        GetTree().CreateTimer(1.6).Timeout += () => { if (IsInstanceValid(p)) p.QueueFree(); };
    }

    private static GradientTexture2D? _soft;
    public static GradientTexture2D Soft()
    {
        if (_soft != null) return _soft;
        var g = new Gradient(); g.SetColor(0, Colors.White); g.SetColor(1, new Color(1, 1, 1, 0));
        return _soft = new GradientTexture2D { Gradient = g, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(0.5f, 0), Width = 64, Height = 64 };
    }

    /// <summary>The loose part under a line of sight, or 0.</summary>
    public int PickLoose(Vector3 from, Vector3 dir)
    {
        int best = 0; float near = float.MaxValue;
        foreach (var (u, g) in Tray)
        {
            var inv = g.Node.GlobalTransform.AffineInverse();
            if (Play.Aim.Box(inv * from, inv.Basis * dir, -g.Size / 2 - Vector3.One * 0.006f, g.Size / 2 + Vector3.One * 0.006f) is { } far && far < near) { near = far; best = u; }
        }
        return best;
    }
}
