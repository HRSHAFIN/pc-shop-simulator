using Godot;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>The building itself for one expansion stage: walls, floor and ceiling with baked bounce light, live ceiling lamps and reflections.</summary>
public partial class ShopShell : Node3D
{
    /// <summary>Watts per lamp used by the bake; 4 pi watts equal one engine light unit.</summary>
    private const float BakeEnergy = 40f / (4f * Mathf.Pi);
    public const uint ShellLayer = 1u << 1;
    private readonly List<(AreaLight3D Light, int Tint, int Panels)> _lamps = [];
    private readonly List<ReflectionProbe> _probes = [];
    public IReadOnlyList<ReflectionProbe> Probes => _probes;
    public float LampEnergy = 2.2f;

    private MeshInstance3D _shell = null!;
    private readonly List<Node3D> _roof = [];
    private int _stage;

    /// <summary>Looks of floors and walls: texture set, size of one tile in metres, tint, how much the tint replaces the picture, gloss and relief.</summary>
    private static (string Set, float Metres, Color Tint, float Mix, float Rough, float Shift, float Bump) Look(string kind, string finish) => (kind, finish) switch
    {
        ("FloorSales", "walnut") => ("laminate_floor_02", 2.4f, new Color(0.56f, 0.40f, 0.29f), 0f, 0.72f, 0f, 0.8f),
        ("FloorSales", "concrete") => ("smooth_concrete_floor", 3.0f, new Color(0.96f, 0.96f, 0.95f), 0f, 0.55f, 0f, 0.7f),
        ("FloorSales", "terrazzo") => ("terrazzo", 0.9f, new Color(1f, 0.99f, 0.97f), 0f, 0.85f, 0f, 1f),
        ("FloorSales", "slate") => ("large_floor_tiles_02", 2.4f, new Color(0.38f, 0.41f, 0.45f), 0f, 0.75f, 0f, 1f),
        ("FloorSales", "carpet") => ("carpet_tile", 1.0f, new Color(1f, 1f, 1f), 0f, 1f, 0f, 1f),
        ("FloorSales", _) => ("laminate_floor_02", 2.4f, new Color(1f, 0.95f, 0.88f), 0f, 0.80f, 0.02f, 0.8f),
        ("FloorBack", _) => ("epoxy_flake", 1.2f, new Color(0.92f, 0.95f, 0.98f), 0f, 1.0f, 0f, 1f),
        ("Ceiling", _) => ("ceiling_tile", 1.2f, new Color(1f, 1f, 0.99f), 0f, 1f, 0f, 1f),
        ("WallBack", _) => ("paint_wall", 0.9f, new Color(0.86f, 0.87f, 0.865f), 1f, 1f, 0f, 1f),
        ("WallAccent", "navy") => ("paint_wall", 0.9f, new Color(0.10f, 0.20f, 0.36f), 1f, 0.8f, 0f, 1f),
        ("WallAccent", "terracotta") => ("paint_wall", 0.9f, new Color(0.72f, 0.38f, 0.27f), 1f, 0.8f, 0f, 1f),
        ("WallAccent", "forest") => ("paint_wall", 0.9f, new Color(0.15f, 0.31f, 0.22f), 1f, 0.8f, 0f, 1f),
        ("WallAccent", "slats") => ("oak_slats", 0.6f, new Color(1f, 0.97f, 0.92f), 0f, 1f, 0f, 1f),
        ("WallAccent", "darkbrick") => ("brick_wall_10", 1.6f, new Color(0.52f, 0.50f, 0.50f), 0f, 1f, 0f, 1f),
        ("WallAccent", _) => ("paint_wall", 0.9f, new Color(0.09f, 0.40f, 0.38f), 1f, 0.8f, 0f, 1f),
        (_, "grey") => ("paint_wall", 0.9f, new Color(0.70f, 0.72f, 0.73f), 1f, 1f, 0f, 1f),
        (_, "sand") => ("paint_wall", 0.9f, new Color(0.84f, 0.77f, 0.65f), 1f, 1f, 0f, 1f),
        (_, "graphite") => ("paint_wall", 0.9f, new Color(0.27f, 0.29f, 0.31f), 1f, 0.9f, 0f, 1f),
        (_, "brick") => ("brick_wall_006", 2.0f, new Color(1f, 0.96f, 0.92f), 0f, 1f, 0f, 1f),
        _ => ("paint_wall", 0.9f, new Color(0.885f, 0.875f, 0.85f), 1f, 1f, 0f, 1f),
    };

    public static ShaderMaterial Surface(int stage, string kind, string finish = "")
    {
        var (set, metres, tint, mix, rough, shift, bump) = Look(kind, finish);
        var m = new ShaderMaterial { Shader = Paint(kind == "Ceiling", false) };
        m.SetShaderParameter("albedo_tex", Mats.Tex($"Pbr/{set}_diff.jpg"));
        m.SetShaderParameter("normal_tex", Mats.Tex($"Pbr/{set}_nor.jpg"));
        m.SetShaderParameter("rough_tex", Mats.Tex($"Pbr/{set}_rough.jpg"));
        m.SetShaderParameter("tint", tint);
        m.SetShaderParameter("tint_mix", mix);
        m.SetShaderParameter("uv_scale", 1f / metres);
        m.SetShaderParameter("rough_scale", rough);
        m.SetShaderParameter("rough_shift", shift);
        m.SetShaderParameter("normal_strength", bump);
        foreach (var layer in new[] { "sales", "back", "day" })
            m.SetShaderParameter("lm_" + layer, GD.Load<Texture2D>($"res://Assets/Shell/shell_{stage}_{layer}.exr"));
        return m;
    }

    private static readonly Shader?[] _paints = new Shader?[4];

    /// <summary>
    /// The shader of the building in its variants. The ceiling lamps shine down, so nothing live ever reaches the ceiling: it only shows
    /// its baked light and saves the graphics card the work of asking every lamp. The cut variant leaves out everything above a height.
    /// </summary>
    private static Shader Paint(bool ceiling, bool cut)
    {
        ref var s = ref _paints[(ceiling ? 1 : 0) + (cut ? 2 : 0)];
        if (s != null) return s;
        var normal = GD.Load<Shader>("res://Shaders/shell.gdshader");
        if (!ceiling && !cut) return s = normal;
        string code = normal.Code;
        if (cut) code = code.Replace("//CUT ", "");
        if (ceiling) code = code.Replace("render_mode diffuse_burley, specular_schlick_ggx;", "render_mode unshaded;").Replace("IRRADIANCE = vec4(light, 1.0);", "ALBEDO *= light;");
        return s = new Shader { Code = code };
    }

    /// <summary>
    /// What the walls look like to the lamps. Shadow maps of area lights bend straight lines, so long walls would leave slits at the corners:
    /// here they are cut into small pieces, stand a little behind the visible ones and overlap at the edges of the room.
    /// </summary>
    private static ArrayMesh Shade(Mesh shell, Building plan, int stage)
    {
        const float piece = 0.8f, over = 0.06f, behind = 0.02f;
        var points = new List<Vector3>();
        for (int s = 0; s < shell.GetSurfaceCount(); s++)
        {
            var from = shell.SurfaceGetArrays(s);
            var at = from[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var normal = from[(int)Mesh.ArrayType.Normal].AsVector3Array(); var index = from[(int)Mesh.ArrayType.Index].AsInt32Array();
            for (int i = 0; i + 2 < index.Length; i += 3)
            {
                var n = normal[index[i]];
                var mid = (at[index[i]] + at[index[i + 1]] + at[index[i + 2]]) / 3 + n * 0.02f;
                if (plan.RoomsAt(stage).FirstOrDefault(r => mid.X > r.X0 && mid.X < r.X1 && mid.Z > r.Z0 && mid.Z < r.Z1) is not { } room) continue;
                float Out(float v, float a, float b, float along) => Math.Abs(along) > 0.5f ? v : Math.Abs(v - a) < 0.004f ? v - over : Math.Abs(v - b) < 0.004f ? v + over : v;
                Vector3 Put(int k) { var v = at[index[k]]; return new Vector3(Out(v.X, room.X0, room.X1, n.X), Out(v.Y, 0, plan.Height, n.Y), Out(v.Z, room.Z0, room.Z1, n.Z)) - n * behind; }
                Vector3 p = Put(i), q = Put(i + 1), o = Put(i + 2);
                int cuts = Math.Max(1, (int)MathF.Ceiling(Math.Max((q - p).Length(), Math.Max((o - q).Length(), (o - p).Length())) / piece));
                Vector3 On(int a, int b) => p + (q - p) * ((float)a / cuts) + (o - p) * ((float)b / cuts);
                for (int a = 0; a < cuts; a++)
                    for (int b = 0; b < cuts - a; b++)
                    {
                        points.AddRange([On(a, b), On(a + 1, b), On(a, b + 1)]);
                        if (b < cuts - a - 1) points.AddRange([On(a + 1, b), On(a + 1, b + 1), On(a, b + 1)]);
                    }
            }
        }
        var made = new Godot.Collections.Array(); made.Resize((int)Mesh.ArrayType.Max);
        made[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, made);
        return mesh;
    }

    /// <summary>Takes the ceiling and the upper walls away for a view from above. They still keep the sun out.</summary>
    public void OpenRoof(bool open)
    {
        foreach (var n in _roof) n.Visible = !open;
        for (int i = 0; i < _shell.Mesh.GetSurfaceCount(); i++)
            if (_shell.GetSurfaceOverrideMaterial(i) is ShaderMaterial m) { m.Shader = Paint(_shell.Mesh.SurfaceGetMaterial(i).ResourceName == "Ceiling", open); m.SetShaderParameter("cut", 2.3f); }
    }

    /// <summary>Dresses floors and walls in the finishes the player chose.</summary>
    public void SetFinish(ShopState s)
    {
        for (int i = 0; i < _shell.Mesh.GetSurfaceCount(); i++)
        {
            string kind = _shell.Mesh.SurfaceGetMaterial(i).ResourceName;
            _shell.SetSurfaceOverrideMaterial(i, Surface(_stage, kind, kind == "FloorSales" ? s.FloorFinish : kind == "WallAccent" ? s.AccentFinish : kind == "WallSales" ? s.WallFinish : ""));
        }
        foreach (var (strip, kind) in _strips) strip.SetSurfaceOverrideMaterial(0, Surface(_stage, kind, kind == "FloorSales" ? s.FloorFinish : ""));
        if (_light != s.LightFinish) { _light = s.LightFinish; Tune(); }
        foreach (var p in _probes) { p.UpdateMode = ReflectionProbe.UpdateModeEnum.Always; p.UpdateMode = ReflectionProbe.UpdateModeEnum.Once; }
    }

    /// <summary>Joins lamps of one room that hang in a row, up to three at a time.</summary>
    private static List<List<(float X, float Z, string Zone)>> Rows(Building plan, int stage)
    {
        int most = (int)Args.Num("row", 3);
        var rooms = plan.RoomsAt(stage).ToList();
        int Room(float x, float z) => rooms.FindIndex(r => x > r.X0 && x < r.X1 && z > r.Z0 && z < r.Z1);
        var rows = new List<List<(float X, float Z, string Zone)>>();
        foreach (var l in plan.LampsAt(stage).OrderBy(l => l.Z).ThenBy(l => l.X))
        {
            var r = rows.Find(r => r.Count < most && Room(r[0].X, r[0].Z) == Room(l.X, l.Z) && Math.Abs(r[0].Z - l.Z) < 0.05f);
            if (r != null) r.Add(l); else rows.Add([l]);
        }
        return rows;
    }

    private readonly List<(MeshInstance3D Strip, string Kind)> _strips = [];

    /// <summary>The floor inside a doorway. Where both rooms have the same floor it simply runs on, otherwise a metal strip covers the joint.</summary>
    private void Threshold(Building plan, int stage, Building.Opening o)
    {
        bool x = o.Axis == "x";
        Building.Room? Beside(float at, bool before) => plan.RoomsAt(stage).FirstOrDefault(r => Math.Abs((x ? before ? r.Z1 : r.Z0 : before ? r.X1 : r.X0) - at) < 0.02f && (x ? r.X0 : r.Z0) < o.A0 + 0.1f && (x ? r.X1 : r.Z1) > o.A1 - 0.1f);
        float a = o.At - 0.075f, b = o.At + 0.075f;
        if (Beside(a, true) is not { } one || Beside(b, false) is not { } two) return;
        if (one.Zone != two.Zone)
        {
            AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = x ? new Vector3(o.A1 - o.A0, 0.008f, 0.17f) : new Vector3(0.17f, 0.008f, o.A1 - o.A0), Material = Mats.For("SteelBrushed") }, Position = x ? new Vector3((o.A0 + o.A1) / 2, 0.001f, o.At) : new Vector3(o.At, 0.001f, (o.A0 + o.A1) / 2) });
            return;
        }
        string kind = one.Zone == "sales" ? "FloorSales" : "FloorBack";
        for (int s = 0; s < _shell.Mesh.GetSurfaceCount(); s++)
        {
            if (_shell.Mesh.SurfaceGetMaterial(s).ResourceName != kind) continue;
            var from = _shell.Mesh.SurfaceGetArrays(s);
            var at = from[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var uv = from[(int)Mesh.ArrayType.TexUV].AsVector2Array(); var light = from[(int)Mesh.ArrayType.TexUV2].AsVector2Array(); var tan = from[(int)Mesh.ArrayType.Tangent].AsFloat32Array();
            int Corner(float cx, float cz) => Array.FindIndex(at, v => Math.Abs(v.X - cx) < 0.01f && Math.Abs(v.Z - cz) < 0.01f);
            int i = Corner(one.X0, one.Z0), j = Corner(one.X1, one.Z0), k = Corner(one.X0, one.Z1);
            if (i < 0 || j < 0 || k < 0) return;
            Vector2 Map(Vector2[] m, float px, float pz) => m[i] + (m[j] - m[i]) * ((px - one.X0) / (one.X1 - one.X0)) + (m[k] - m[i]) * ((pz - one.Z0) / (one.Z1 - one.Z0));
            var made = new Godot.Collections.Array(); made.Resize((int)Mesh.ArrayType.Max);
            Vector3[] p = x ? [new(o.A0, 0, a), new(o.A1, 0, a), new(o.A1, 0, b), new(o.A0, 0, b)] : [new(a, 0, o.A0), new(b, 0, o.A0), new(b, 0, o.A1), new(a, 0, o.A1)];
            made[(int)Mesh.ArrayType.Vertex] = p;
            made[(int)Mesh.ArrayType.Normal] = new[] { Vector3.Up, Vector3.Up, Vector3.Up, Vector3.Up };
            made[(int)Mesh.ArrayType.TexUV] = p.Select(v => Map(uv, v.X, v.Z)).ToArray();
            // The light at the edge of the room goes on into the doorway.
            made[(int)Mesh.ArrayType.TexUV2] = p.Select(v => Map(light, Math.Clamp(v.X, one.X0 + 0.03f, one.X1 - 0.03f), Math.Clamp(v.Z, one.Z0 + 0.03f, one.Z1 - 0.03f))).ToArray();
            if (tan.Length >= (i + 1) * 4) made[(int)Mesh.ArrayType.Tangent] = Enumerable.Range(0, 16).Select(n => tan[i * 4 + n % 4]).ToArray();
            made[(int)Mesh.ArrayType.Index] = new[] { 0, 1, 2, 0, 2, 3 };
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, made);
            var strip = new MeshInstance3D { Mesh = mesh, Layers = ShellLayer };
            AddChild(strip);
            _strips.Add((strip, kind));
            strip.SetSurfaceOverrideMaterial(0, Surface(_stage, kind, ""));
            return;
        }
    }

    public override void _EnterTree() { Settings.Changed += Tune; Mains.Changed += Tune; }
    public override void _ExitTree() { Settings.Changed -= Tune; Mains.Changed -= Tune; }

    private readonly List<OmniLight3D> _emergency = [];
    private StandardMaterial3D _rim = null!;
    private MeshInstance3D _warning = null!;
    private StandardMaterial3D _warn = null!;
    private double _blink;
    private bool _dark;
    private static readonly Color Lamp = new(1f, 0.992f, 0.978f), Panel = new(1f, 0.97f, 0.93f);
    /// <summary>What the lamps turn to on a gaming evening: the back rooms stay as they are, the rows of the sales rooms take turns.</summary>
    private static readonly Color[] Coloured = [Lamp, new(1f, 0.30f, 0.72f), new(0.30f, 0.44f, 1f)];
    private readonly StandardMaterial3D[] _panels = new StandardMaterial3D[3];
    private string _light = "neutral";
    /// <summary>Colour and strength of the ceiling lamps one can choose, compared with the plain ones for which the light was worked out.</summary>
    private static (Color Tone, float Power) Kind(string light) => light switch { "warm" => (new(1.04f, 0.90f, 0.72f), 1.03f), "cool" => (new(0.89f, 0.97f, 1.10f), 1.03f), "led" => (new(0.99f, 1f, 1.01f), 1.30f), _ => (Colors.White, 1) };

    /// <summary>Sets the lamps to the chosen quality, and to the power there is.</summary>
    private void Tune()
    {
        if (_rim == null) return;
        var (reach, gain) = (App.I?.Settings ?? new Settings()).Lamps; // the model viewer runs without the app
        // For a gaming evening the lamps of the sales rooms go down and turn pink and blue.
        var (tone, power) = Kind(_light);
        float sales = Mains.Level * (1 - 0.52f * Mains.Party) * power, back = Mains.Level * power;
        foreach (var (l, tint, n) in _lamps)
        {
            float k = tint > 0 ? sales : back;
            l.AreaRange = Args.Num("range", reach); l.LightEnergy = LampEnergy * n * gain * k; l.Visible = k > 0.005f; l.LightColor = tint == 0 ? Lamp * tone : (Lamp * tone).Lerp(Coloured[tint], Mains.Party);
        }
        for (int i = 0; i < Coloured.Length; i++) { _panels[i].Emission = i == 0 ? Panel * tone : (Panel * tone).Lerp(Coloured[i], Mains.Party); _panels[i].EmissionEnergyMultiplier = 3.4f * (i > 0 ? sales : back); }
        RenderingServer.GlobalShaderParameterSet(Names.Of("lamps_sales"), LampEnergy / BakeEnergy * sales * new Vector3(tone.R, tone.G, tone.B));
        RenderingServer.GlobalShaderParameterSet(Names.Of("lamps_back"), LampEnergy / BakeEnergy * back * new Vector3(tone.R, tone.G, tone.B));
        RenderingServer.GlobalShaderParameterSet(Names.Of("shelf_leds"), Args.Num("leds", 2.4f) * Mains.Level);
        _rim.EmissionEnergyMultiplier = Mains.Level;
        foreach (var l in _emergency) l.Visible = Mains.Dead;
        // Until they are taken again, the reflections still show the room as it was.
        if (_dark != Mains.Dead) { _dark = Mains.Dead; foreach (var p in _probes) p.Intensity = _dark ? 0.25f : 1; }
        SetProcess(Mains.Dead);
        if (!Mains.Dead) _warn.EmissionEnergyMultiplier = 0.5f;
        _warn.Emission = Mains.Dead ? new Color(1f, 0.10f, 0.06f) : new Color(0.10f, 0.9f, 0.35f);
    }

    /// <summary>Without power the little lamp on the fuse box blinks red.</summary>
    public override void _Process(double delta) { _blink = (_blink + delta) % 1; _warn.EmissionEnergyMultiplier = _blink < 0.5 ? 7 : 0.2f; }

    /// <summary>
    /// The house around the shop, only for the sun. A wall right behind the visible one is so near that its shadow starts a little too late,
    /// and a line of sunlight would creep in along the ceiling. These blocks stand further out; the front stays open for the windows.
    /// </summary>
    private void Surround(Building plan, int stage)
    {
        const float gap = 0.12f, thick = 0.30f, front = -0.02f;
        var rooms = plan.RoomsAt(stage).ToList();
        float x0 = rooms.Min(r => r.X0) - gap, x1 = rooms.Max(r => r.X1) + gap, z0 = rooms.Min(r => r.Z0) - gap, top = plan.Height + gap;
        void Block(Vector3 a, Vector3 b) => AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = b - a }, Position = (a + b) / 2, Layers = ShellLayer, CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly });
        Block(new Vector3(x0 - thick, top, z0 - thick), new Vector3(x1 + thick, top + thick, front));
        Block(new Vector3(x0 - thick, 0, z0 - thick), new Vector3(x1 + thick, top, z0));
        Block(new Vector3(x0 - thick, 0, z0), new Vector3(x0, top, front));
        Block(new Vector3(x1, 0, z0), new Vector3(x1 + thick, top, front));
    }

    public void Build(Building plan, int stage)
    {
        var root = GD.Load<PackedScene>($"res://Assets/Shell/shell_{stage}.glb").Instantiate();
        var mesh = root.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().First().Mesh;
        root.Free();
        _stage = stage;
        AddChild(_shell = new MeshInstance3D { Mesh = mesh, Layers = ShellLayer, Name = "Shell", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddChild(new MeshInstance3D { Mesh = Shade(mesh, plan, stage), Layers = ShellLayer, Name = "Shade", MaterialOverride = new StandardMaterial3D { CullMode = BaseMaterial3D.CullModeEnum.Disabled }, CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly });
        Surround(plan, stage);
        SetFinish(new ShopState());

        AddChild(new MeshInstance3D { Mesh = Models.Get($"Building/Trim_{stage}"), Name = "Trim" });
        foreach (var o in plan.OpeningsAt(stage)) if (o.Kind is "doorway" or "wideopening") Threshold(plan, stage, o);
        Outside.Pane(this, $"Building/TrimGlass_{stage}");
        for (int i = 0; i < _panels.Length; i++) _panels[i] = new StandardMaterial3D { AlbedoColor = Colors.Black, EmissionEnabled = true, Emission = Lamp, EmissionEnergyMultiplier = 3.4f, Roughness = 0.5f };
        var panels = _panels.Select(m => new BoxMesh { Size = new Vector3(0.58f, 0.012f, 0.58f), Material = m }).ToArray();
        var rows = Rows(plan, stage).ToList();
        int Tint(int row) => rows[row][0].Zone == "sales" ? 1 + row % 2 : 0;
        _rim = new StandardMaterial3D { AlbedoColor = new Color(0.45f, 0.45f, 0.445f), Roughness = 0.5f, EmissionEnabled = true, Emission = new Color(0.58f, 0.58f, 0.57f) };
        var frame = new BoxMesh { Size = new Vector3(0.62f, 0.02f, 0.62f), Material = _rim };
        foreach (var (x, z, zone) in plan.LampsAt(stage))
        {
            Node3D Up(MeshInstance3D m) { AddChild(m); _roof.Add(m); return m; }
            Up(new MeshInstance3D { Mesh = panels[Tint(rows.FindIndex(r => r.Any(p => p.X == x && p.Z == z)))], Position = new Vector3(x, plan.Height - 0.012f, z), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            Up(new MeshInstance3D { Mesh = frame, Position = new Vector3(x, plan.Height - 0.004f, z), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        // Exit signs have a battery. When the power is out their lamps give just enough light to find the way.
        foreach (var at in Services.Fit(this, _roof, plan, stage))
        {
            var l = new OmniLight3D { Position = at, LightColor = new Color(0.80f, 1f, 0.87f), LightEnergy = 0.34f, OmniRange = 7.5f, OmniAttenuation = 1.1f, ShadowEnabled = false, LightSpecular = 0.4f, Visible = false };
            AddChild(l);
            _emergency.Add(l);
        }
        var box = plan.FixturesAt(1).First(f => f.Kind == "fusebox");
        _warn = new StandardMaterial3D { AlbedoColor = new Color(0.10f, 0.10f, 0.10f), Roughness = 0.3f, EmissionEnabled = true };
        AddChild(_warning = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.011f, BottomRadius = 0.011f, Height = 0.008f, RadialSegments = 20, Rings = 0, Material = _warn }, Position = new Vector3(box.X + 0.135f, 1.5f + 0.235f, box.Z - 0.127f), RotationDegrees = new Vector3(90, 0, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // Neighbouring panels share one light as long as the row they form: the same light on everything, for a fraction of the work.
        for (int n = 0; n < rows.Count; n++)
        {
            var row = rows[n];
            float x0 = row.Min(p => p.X), x1 = row.Max(p => p.X), z0 = row.Min(p => p.Z), z1 = row.Max(p => p.Z);
            var l = new AreaLight3D
            {
                AreaSize = new Vector2(x1 - x0 + 0.56f, z1 - z0 + 0.56f), AreaAttenuation = 2f, AreaNormalizeEnergy = true, LightColor = Lamp,
                ShadowEnabled = true, ShadowBias = 0.03f, ShadowNormalBias = 1.2f, Position = new Vector3((x0 + x1) / 2, plan.Height - 0.03f, (z0 + z1) / 2), RotationDegrees = new Vector3(-90, 0, 0), LightBakeMode = Light3D.BakeMode.Disabled,
            };
            AddChild(l);
            _lamps.Add((l, Tint(n), row.Count));
        }
        // Two probes per room. The building keeps its baked bounce light and only takes reflections; everything else takes both.
        foreach (var r in plan.RoomsAt(stage))
            foreach (bool shell in new[] { true, false })
            {
                var p = new ReflectionProbe
                {
                    Position = new Vector3((r.X0 + r.X1) / 2, 1.5f, (r.Z0 + r.Z1) / 2), Size = new Vector3(r.X1 - r.X0 + 0.17f, plan.Height + 0.1f, r.Z1 - r.Z0 + 0.17f), BoxProjection = true, Interior = true,
                    MaxDistance = 60, UpdateMode = ReflectionProbe.UpdateModeEnum.Once, EnableShadows = true, BlendDistance = 0f, ReflectionMask = shell ? ShellLayer : ~(ShellLayer | Outside.GlassLayer) & 0xFFFFF,
                    AmbientMode = shell ? ReflectionProbe.AmbientModeEnum.Disabled : ReflectionProbe.AmbientModeEnum.Environment,
                };
                AddChild(p);
                _probes.Add(p);
            }
        Tune();
    }
}
