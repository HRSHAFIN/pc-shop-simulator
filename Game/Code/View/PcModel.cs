using Godot;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>One physical computer, drawn part by part exactly as it is in the simulation: loose memory sits crooked, unplugged cables hang out, dust lies on everything. Laptops stand open or lie turned over.</summary>
public partial class PcModel : Node3D
{
    /// <summary>One thing the player can point at: a part, a plug or the side panel. Size is measured in the node's own space, around its origin.</summary>
    public sealed record Piece(Node3D Node, Vector3 Size);
    public readonly Dictionary<string, Piece> Parts = [], Plugs = [];
    public MachineLayout? Layout { get; private set; }
    public LaptopLayout? Laptop => Layout as LaptopLayout;
    /// <summary>Laptops are shut, as on a shelf.</summary>
    public bool Shut { get; init; }
    public Vector3 Size => Layout?.Room ?? new Vector3(0.44f, 0.40f, 0.22f);
    /// <summary>Installed parts with their products, in a fixed order.</summary>
    public readonly List<(string Slot, ProductDef P)> Have = [];
    private string _now = "";
    private Label3D? _code;
    private static ShaderMaterial? _dust, _spin;
    private static readonly Dictionary<string, Material> Dark = [];
    private static StandardMaterial3D? _screw, _plug, _wire, _paste, _hose;
    private static readonly Dictionary<string, StandardMaterial3D> Sleeves = [];

    private static StandardMaterial3D Plain(Color c, float rough, float metal = 0) => new() { AlbedoColor = c, Roughness = rough, Metallic = metal };
    public static StandardMaterial3D PlugMat => _plug ??= Plain(new Color("17191b"), 0.35f);
    private static StandardMaterial3D WireMat => _wire ??= Plain(new Color("101112"), 0.55f);
    private static StandardMaterial3D ScrewMat => _screw ??= Plain(new Color("9b9ea2"), 0.28f, 0.9f);
    private static StandardMaterial3D PasteMat => _paste ??= Plain(new Color("9a9c9d"), 0.5f, 0.15f);
    public static StandardMaterial3D HoseMat => _hose ??= Plain(new Color("0d0e0f"), 0.62f);

    /// <summary>Puts models together around their common middle, so that the group can be moved, turned and pointed at.</summary>
    public static Piece Group(Node3D parent, IReadOnlyList<(string Model, Transform3D At)> models, Basis? lean = null)
    {
        // Slanted things are measured along their own sides.
        var frame = new Transform3D(lean ?? Basis.Identity, Vector3.Zero); var back = frame.AffineInverse();
        Aabb box = default; bool first = true;
        foreach (var (model, at) in models) { var b = back * at * Models.Get(model).GetAabb(); box = first ? b : box.Merge(b); first = false; }
        var root = new Node3D { Transform = frame * new Transform3D(Basis.Identity, box.GetCenter()) };
        parent.AddChild(root);
        foreach (var (model, at) in models) root.AddChild(new MeshInstance3D { Mesh = Models.Get(model), Transform = (back * at).Translated(-box.GetCenter()) });
        return new Piece(root, box.Size);
    }

    /// <summary>Marks of what happened to a broken laptop part: a cracked screen, tea on the keys, a swollen battery.</summary>
    public static void Wear(Piece piece, ProductDef p, Unit u)
    {
        if (u.Defect != Defect.Dead || p.Category != "mobile") return;
        if (p.Spec.Kind == "BATTERY") { foreach (var m in Meshes(piece.Node)) m.Scale = new Vector3(1, 1, 1.62f); return; }
        bool glass = p.Spec.Kind == "PANEL";
        if (!glass && p.Spec.Kind != "KEYS") return;
        foreach (var m in Meshes(piece.Node).ToList())
        {
            var box = m.Mesh.GetAabb();
            var size = glass ? LaptopLayout.Picture : new Vector2(box.Size.X, box.Size.Y);
            m.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = size, Material = Stain(glass ? "cracks" : "tea", glass ? 0.12f : 0.35f) }, Position = new Vector3(box.GetCenter().X, box.GetCenter().Y, box.End.Z + (glass ? 0.0005f : 0.0003f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
    }
    private static readonly Dictionary<string, StandardMaterial3D> Stains = [];
    private static StandardMaterial3D Stain(string picture, float rough)
    {
        if (Stains.TryGetValue(picture, out var m)) return m;
        return Stains[picture] = new StandardMaterial3D { AlbedoTexture = Mats.Tex($"Screens/{picture}.png"), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = rough, RenderPriority = 2, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic };
    }

    private static IEnumerable<MeshInstance3D> Meshes(Node n)
    {
        if (n is MeshInstance3D m) yield return m;
        foreach (var c in n.GetChildren()) foreach (var k in Meshes(c)) yield return k;
    }

    /// <summary>Lights in parts are off while the PC is off.</summary>
    public static void Lights(Node n, bool on)
    {
        foreach (var m in Meshes(n))
            for (int i = 0; i < (m.Mesh?.GetSurfaceCount() ?? 0); i++)
            {
                if (m.Mesh!.SurfaceGetMaterial(i) is not StandardMaterial3D own || !own.ResourceName.StartsWith("Glow_") && own.ResourceName != "PowerLight") continue;
                if (on) { m.SetSurfaceOverrideMaterial(i, null); continue; }
                if (!Dark.TryGetValue(own.ResourceName, out var d)) { var c = own.AlbedoColor; Dark[own.ResourceName] = d = Plain(new Color(c.R * 0.25f + 0.06f, c.G * 0.25f + 0.06f, c.B * 0.25f + 0.06f), 0.35f); }
                m.SetSurfaceOverrideMaterial(i, d);
            }
    }

    private static string Sign(Pc pc) => $"{string.Join(",", pc.Parts.Select(p => p.Slot + p.Unit + (p.Screwed ? "s" : "") + (p.Loose ? "l" : "")))}|{string.Join(",", pc.Cables)}|{pc.Paste:0.00}{pc.PasteOld}|{pc.Dust:0.0}|{pc.PanelOn}|{pc.On}|{pc.Code}";

    /// <summary>Draws the PC as it is now. Returns true when something changed.</summary>
    public bool Show(Sim.World w, Pc pc)
    {
        string now = Sign(pc);
        if (now == _now) return false;
        _now = now;
        UI.Ui.Clear(this);
        Parts.Clear(); Plugs.Clear(); Have.Clear(); _code = null;
        foreach (var p in pc.Parts.OrderBy(p => p.Slot, StringComparer.Ordinal)) if (w.HasUnit(p.Unit)) Have.Add((p.Slot, w.Data.P(w.U(p.Unit).Product)));
        ProductDef? Of(string slot) => Have.Find(h => h.Slot == slot).P;
        if (Of("case") is not { } box) { Layout = null; return true; }
        bool laptop = box.Category == "laptop";
        MachineLayout l = Layout = laptop ? new LaptopLayout(box, Shut ? LaptopLayout.Pose.Shut : pc.PanelOn ? LaptopLayout.Pose.Open : LaptopLayout.Pose.Turned) : new PcLayout(box, Of("motherboard"));
        Basis = l.Stand;
        foreach (var (slot, p) in Have)
        {
            var place = l.Place(slot, p, Have);
            if (place.Count == 0) continue;
            var piece = Group(this, place, laptop && slot == "display" ? LaptopLayout.Leaning : null);
            Wear(piece, p, w.U(pc.Part(slot)!.Unit));
            if (slot == "motherboard") piece = piece with { Size = piece.Size with { Z = 0.004f } }; // things on the board come first
            Parts[slot] = piece;
            if (pc.Part(slot) is { Loose: true })
            {
                if (laptop) { piece.Node.Rotation = new Vector3(0.20f, 0, 0); piece.Node.Position += new Vector3(0, 0, 0.0040f); }
                else if (slot.StartsWith("ram")) { piece.Node.Rotation = new Vector3(Mathf.DegToRad(2.4f), 0, 0); piece.Node.Position += new Vector3(0, 0, 0.0055f); }
                else if (slot == "gpu") { piece.Node.Rotation = new Vector3(0, 0, Mathf.DegToRad(-2.2f)); piece.Node.Position += new Vector3(0, -0.004f, 0.006f); }
                else piece.Node.Position += new Vector3(0, 0, 0.004f);
            }
            if (PcRules.NeedsScrews(slot)) Heads(l.Screws(slot, p, Have), pc.Part(slot)!.Screwed);
        }
        if (Laptop is { } lap)
        {
            if (lap.Now == LaptopLayout.Pose.Open)
            {
                Parts["panel"] = Group(this, lap.Body(null)); // the body is what one takes hold of to turn it over
                // The charger lies behind it.
                var brick = new Transform3D(new Basis(Vector3.Up, 0.28f), new Vector3(-0.335f, -0.002f, -0.150f)); var plug = lap.Charge;
                AddChild(new MeshInstance3D { Mesh = Models.Get("Props/charger"), Transform = brick });
                AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.0036f, BottomRadius = 0.0036f, Height = 0.026f, RadialSegments = 14, Rings = 0, Material = PlugMat }, Transform = new Transform3D(new Basis(Vector3.Back, Mathf.Pi / 2), plug + new Vector3(-0.011f, 0, 0)) });
                Vector3 a = brick * new Vector3(0.054f, 0.014f, 0), b = brick * new Vector3(-0.054f, 0.014f, 0);
                AddChild(new MeshInstance3D { Mesh = Tube.Make([[plug + new Vector3(-0.022f, 0, 0), plug + new Vector3(-0.045f, -0.004f, -0.004f), new Vector3(-0.262f, 0.0012f, -0.012f), new Vector3(-0.245f, 0.0012f, -0.085f), a + new Vector3(0.030f, -0.012f, -0.012f), a], [b, b + new Vector3(-0.030f, -0.010f, 0.004f), new Vector3(-0.450f, 0.0012f, -0.190f), new Vector3(-0.440f, 0.0012f, -0.330f), new Vector3(-0.440f, -0.012f, -0.392f), new Vector3(-0.440f, -0.140f, -0.400f)]], 0.0021f, WireMat, 8, 10) });
            }
            if (lap.Now == LaptopLayout.Pose.Turned && Of("cooler") == null) { var chip = new Node3D { Position = lap.Chip.At }; AddChild(chip); Parts["cpu"] = new Piece(chip, lap.Chip.Size); if (pc.Paste > 0.01) Blob(l, pc); }
            if (lap.Now == LaptopLayout.Pose.Turned) { foreach (string c in w.CablesNeeded(pc)) Cable(l, c, pc.Cables.Contains(c)); if (pc.Dust > 0.04) Fluff(w, pc); }
            Lights(this, pc.On && pc.Code != "55");
            if (pc.On && lap.Button is { } key) AddChild(new PowerLight(pc.Code == "55" ? 3 : 0) { Position = key });
            return true;
        }
        if (l is PcLayout tower && Of("cooler") is { Spec.RadMm: > 0 } aio) AddChild(new MeshInstance3D { Mesh = Tube.Make(tower.Hoses(aio.Spec.RadMm), 0.0058f, HoseMat, 12, 10) });
        if (Of("cpu") != null && Of("cooler") == null && pc.Paste > 0.01) Blob(l, pc);
        foreach (string c in w.CablesNeeded(pc)) Cable(l, c, pc.Cables.Contains(c));
        if (pc.PanelOn) Parts["panel"] = Group(this, [("Products/" + box.Id + "_panel", Transform3D.Identity)]);
        if (pc.Dust > 0.04) Fluff(w, pc);
        Lights(this, pc.On);
        if (pc.On) Alive((PcLayout)l, pc, Of);
        return true;
    }

    /// <summary>The little light in the power button of a laptop. When something is wrong with the memory, it blinks three times and waits.</summary>
    private partial class PowerLight(int blinks) : Node3D
    {
        private double _t;
        public override void _Ready()
        {
            AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.0044f, 0.0004f, 0.0011f), Material = Mats.Glow(Colors.White, 3) }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(0.030f, 0.024f), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoTexture = PcStand.Soft(), AlbedoColor = new Color(0.85f, 0.93f, 1, 0.55f) } }, Position = new Vector3(0, 0.0004f, 0), Rotation = new Vector3(-Mathf.Pi / 2, 0, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        public override void _Process(double delta) { _t += delta; if (blinks > 0) { double at = _t % (blinks * 0.42 + 1.1); Visible = at < blinks * 0.42 && at % 0.42 < 0.22; } }
    }

    private void Heads(List<Vector3> at, bool tight)
    {
        foreach (var p in at)
        {
            var head = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.0030f, BottomRadius = 0.0034f, Height = 0.0020f, RadialSegments = 18, Rings = 0, Material = ScrewMat }, Transform = new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2), p + new Vector3(0, 0, tight ? 0.0010f : 0.0085f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(head);
            foreach (float a in new[] { 0f, Mathf.Pi / 2 }) head.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.0040f, 0.0004f, 0.0009f), Material = PlugMat }, Position = new Vector3(0, 0.0010f, 0), Rotation = new Vector3(0, a + p.X * 90, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            if (!tight) head.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.0015f, BottomRadius = 0.0015f, Height = 0.0070f, RadialSegments = 10, Rings = 0, Material = ScrewMat }, Position = new Vector3(0, -0.0042f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
    }

    private void Blob(MachineLayout l, Pc pc)
    {
        // Fresh paste is a drop, old paste is smeared over the whole lid.
        float a = (float)Math.Clamp(pc.Paste, 0.1, 3), r = (pc.PasteOld ? 0.0155f : 0.0052f * MathF.Pow(a, 0.42f)) * l.Drop, h = (pc.PasteOld ? 0.0009f : 0.0038f * MathF.Pow(a, 0.30f)) * l.Drop;
        var m = pc.PasteOld ? Plain(new Color("77736c"), 0.95f) : PasteMat;
        AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = r, Height = r * 2, RadialSegments = 32, Rings = 12, Material = m }, Transform = new Transform3D(Basis.Identity.Scaled(new Vector3(1, pc.PasteOld ? 1.05f : 0.93f, h / r)), l.Paste) });
        if (!pc.PasteOld && a > 1.6f) AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = r * 1.2f, Height = r * 2.4f, RadialSegments = 32, Rings = 12, Material = m }, Transform = new Transform3D(Basis.Identity.Scaled(new Vector3(1, 0.8f, 0.10f)), l.Paste + new Vector3(0.0016f, -0.0034f, 0)) });
    }

    private void Cable(MachineLayout l, string id, bool plugged)
    {
        if (l.Wire(id, plugged, Have) is not { } c) return;
        var m = WireMat;
        if (id is "gpu" or "atx" or "eps" && Have.Find(h => h.Slot == "psu").P is { Spec.Watts: >= 700 } psu)
        {
            // Better power supplies come with coloured sleeves.
            if (!Sleeves.TryGetValue(psu.AccentHex, out var s)) Sleeves[psu.AccentHex] = s = Plain(new Color(psu.AccentHex).Lerp(new Color("202326"), 0.55f), 0.8f);
            m = s;
        }
        var node = new Node3D { Position = c.Now };
        AddChild(node);
        node.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = c.Size, Material = PlugMat }, Position = c.Pull * (c.Pull.Z > 0 ? c.Size.Z * 0.42f : c.Size.Y * 0.42f) });
        AddChild(new MeshInstance3D { Mesh = Tube.Make(c.Wires, c.Radius, m, 6, 6) });
        Plugs[id] = new Piece(node, c.Size + (l is LaptopLayout ? new Vector3(0.005f, 0.005f, 0.010f) : new Vector3(0.010f, 0.010f, 0.022f)));
    }

    private void Fluff(Sim.World w, Pc pc)
    {
        float dust = (float)pc.Dust;
        if (_dust == null)
        {
            _dust = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/dust.gdshader") };
            _dust.SetShaderParameter("noise", new NoiseTexture2D { Seamless = true, GenerateMipmaps = true, Width = 512, Height = 512, Noise = new FastNoiseLite { Frequency = 0.018f, FractalOctaves = 5 } });
        }
        // Nothing settles on the panel, and new parts are clean.
        var clean = new HashSet<Node>();
        if (Parts.TryGetValue("panel", out var cover)) clean.Add(cover.Node);
        if (w.JobById(pc.Job) is { Kind: not "build" }) foreach (var (slot, piece) in Parts) if (pc.Part(slot) is { } part && w.U(part.Unit).Supplier != "customer") clean.Add(piece.Node);
        foreach (var m in Meshes(this)) { if (clean.Contains(m.GetParent())) continue; m.MaterialOverlay = _dust; m.SetInstanceShaderParameter("amount", Math.Min(1, dust)); if (Laptop != null) m.SetInstanceShaderParameter("fine", 2.6f); }
    }

    /// <summary>Running: fans turn, lights glow, the board shows its code.</summary>
    private void Alive(PcLayout l, Pc pc, Func<string, ProductDef?> of)
    {
        _spin ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/spin.gdshader") };
        Color light = new(0.8f, 0.9f, 1f); float strength = 0;
        void Disc(Vector3 at, Basis turn, float d, Color? glow)
        {
            var n = new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(d, d) }, MaterialOverride = _spin, Transform = new Transform3D(turn, at), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            n.SetInstanceShaderParameter(Names.Of("glow"), glow is { } g ? new Color(g, 1) : new Color(0, 0, 0, 0));
            AddChild(n);
        }
        bool Runs(string slot) => pc.Part(slot) is not null;
        foreach (var (slot, p) in Have.Where(h => h.Slot.StartsWith("fan") && pc.Cables.Contains(h.Slot)))
        {
            Color? glow = p.Look.GetProperty("Rgb").GetInt32() == 1 ? new Color(p.AccentHex) : null;
            if (glow is { } g) { light = g; strength += 0.10f; }
            foreach (var (_, t) in l.Place(slot, p, Have)) foreach (float s in new[] { -0.0135f, 0.0135f }) Disc(t * new Vector3(s, 0, 0), t.Basis * new Basis(Vector3.Up, Mathf.Pi / 2), 0.112f, glow);
        }
        if (of("cooler") is { } c && pc.Cables.Contains("cpufan"))
        {
            if (c.Spec.RadMm > 0)
            {
                light = new Color(c.AccentHex); strength += 0.14f;
                int n = c.Spec.RadMm / 120;
                for (int i = 0; i < n; i++) Disc(l.Radiator + new Vector3(-(n - 1) * 0.060f + i * 0.120f, -0.0535f, 0), new Basis(Vector3.Right, Mathf.Pi / 2), 0.112f, light);
            }
            else if (c.Look.GetProperty("Kind").GetString() == "low") Disc(l.Cpu + new Vector3(0, 0, c.Spec.HeightMm / 1000f + 0.0085f), Basis.Identity, 0.090f, null);
            else Disc(l.Cpu + new Vector3(0.0530f, 0, (0.0425f + c.Spec.HeightMm / 1000f) / 2 + 0.001f), new Basis(Vector3.Up, Mathf.Pi / 2), 0.112f, null);
        }
        if (of("gpu") is { } gpu && Runs("gpu")) strength += 0.05f;
        if (of("ramA") is { } ram && ram.Look.GetProperty("Style").GetInt32() == 2) { light = new Color(ram.AccentHex); strength += 0.05f; }
        AddChild(new OmniLight3D { Position = new Vector3(0.02f, l.H * 0.62f, l.W * 0.18f), LightColor = light, LightEnergy = 0.05f + strength, OmniRange = 0.55f, OmniAttenuation = 1.4f, ShadowEnabled = false, LightSpecular = 0.3f });
        AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.0030f, BottomRadius = 0.0030f, Height = 0.0006f, RadialSegments = 16, Rings = 0, Material = Mats.Glow(Colors.White, 2.5f) }, Position = new Vector3(l.D / 2 - 0.030f, l.H + 0.0026f, l.W / 2 - 0.030f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        if (pc.Code is "" or "--") return;
        // The small display on the board.
        AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.0170f, 0.0110f, 0.0040f), Material = PlugMat }, Position = l.On(l.BoardSize.X - 0.034f, 0.0190f, 0.0020f) });
        AddChild(_code = new Label3D { Text = pc.Code, Font = Fonts.Bold, FontSize = 64, PixelSize = 0.00014f, Modulate = new Color(3.2f, 0.35f, 0.18f), OutlineSize = 0, Shaded = false, Position = l.On(l.BoardSize.X - 0.034f, 0.0190f, 0.0043f) });
    }

    /// <summary>What is under a line of sight: kind (plug, part or panel), its name and how far away it is.</summary>
    public (string Kind, string Id, float Far)? Pick(Vector3 from, Vector3 dir)
    {
        (string, string, float)? best = null; float near = float.MaxValue;
        void Try(string kind, string id, Piece p, float bonus)
        {
            var inv = p.Node.GlobalTransform.AffineInverse();
            if (Play.Aim.Box(inv * from, inv.Basis * dir, -p.Size / 2, p.Size / 2) is not { } far || far - bonus >= near) return;
            near = far - bonus; best = (kind, id, far);
        }
        foreach (var (id, p) in Parts) if (id is not "case") Try(id == "panel" ? "panel" : "part", id, p, 0);
        if (!Parts.ContainsKey("panel")) foreach (var (id, p) in Plugs) Try("plug", id, p, 0.06f);
        if (best == null && Parts.TryGetValue("case", out var box)) Try("part", "case", box, 0);
        return best;
    }

    /// <summary>The middle of a socket, in this PC's own space.</summary>
    public Vector3? Seat(string cable) => Layout?.Wire(cable, true, Have)?.Seat;
}
