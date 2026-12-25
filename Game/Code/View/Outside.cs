using Godot;
using PCShop.Play;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>Everything in front of the shop: street, houses, shop sign, sliding door, weather and the people and vans that pass.</summary>
public partial class Outside : Node3D
{
    /// <summary>Things that street lamps shine on. The lamps leave out the inside of the shop, so they need no shadows.</summary>
    public const uint StreetLayer = 1u << 2;
    /// <summary>The street side of the shop windows: it mirrors the street, not the shop.</summary>
    public const uint GlassLayer = 1u << 3;
    public const float DoorX = 1.6f, LaneZ = 5.7f;
    /// <summary>How far the player can walk along the street.</summary>
    public const float WalkX = 25.2f, WalkZ = 15.35f;

    private Game _g = null!;
    public Daylight Day { get; private set; } = null!;
    public StreetLife Life { get; private set; } = null!;
    /// <summary>Round obstacles that never move: x, z and radius.</summary>
    public readonly List<(float X, float Z, float R)> Solids = [];
    private readonly List<OmniLight3D> _lamps = [], _ways = [];
    private readonly Node3D[] _leaves = new Node3D[2];
    private float _door, _doorWant;
    private Node3D _vacant = null!, _tag = null!;
    private MeshInstance3D _name = null!, _tagFront = null!, _tagBack = null!;
    private StandardMaterial3D _letters = null!;
    private string _shown = "";
    private int _stage = -1;
    private float _flip = 1;
    private bool _open;
    private ReflectionProbe _probe = null!;
    private int _nextProbe;
    private double _probeWait = 1.2;
    private readonly Dictionary<ReflectionProbe, float> _caught = [];
    private (bool, float) _power = (true, 0);
    private int _hurry;
    private MultiMeshInstance3D _drops = null!, _flakes = null!, _splash = null!;
    private Material[] _bulbs = [];
    private float _eye = -1, _wide;

    public void Setup(Game g)
    {
        _g = g;
        AddChild(Day = new Daylight { Name = "Day" });
        AddChild(_slippery = new MeshInstance3D { Name = "WetFloor", Mesh = Models.Get("Props/WetFloorSign"), Position = new Vector3(2.66f, 0, -0.85f), RotationDegrees = new Vector3(0, -28, 0), Visible = false });
        Houses();
        Ground();
        Furnish();
        Door();
        ShopSign();
        Weather();
        AddChild(_probe = new ReflectionProbe
        {
            Position = new Vector3(0, 4.2f, 8), Size = new Vector3(88, 30, 16.6f), OriginOffset = new Vector3(0, -1.6f, 0), BoxProjection = true, MaxDistance = 90, EnableShadows = true, UpdateMode = ReflectionProbe.UpdateModeEnum.Once, BlendDistance = 0.5f,
            AmbientMode = ReflectionProbe.AmbientModeEnum.Environment, Intensity = 1f, ReflectionMask = StreetLayer | GlassLayer,
        });
        AddChild(Life = new StreetLife { Name = "Life" });
        Life.Setup(g, this);
        Frame(0);
    }

    // ---- building it

    private MeshInstance3D Put(string model, float x, float z, float yaw = 0, float y = 0, float radius = 0)
    {
        var n = Models.Spawn(this, "Street/" + model, new Vector3(x, y, z), yaw);
        n.Layers = 1 | StreetLayer;
        if (radius > 0) Solids.Add((x, z, radius));
        return n;
    }

    /// <summary>A van without any lettering that stands in a bay all day.</summary>
    private void Parked(float x, float z, float yaw, Color paint)
    {
        var van = Put("Van", x, z, yaw);
        var plain = (StandardMaterial3D)Mats.For("VanPaint").Duplicate(); plain.AlbedoColor = paint;
        for (int i = 0; i < van.Mesh.GetSurfaceCount(); i++) if (van.Mesh.SurfaceGetMaterial(i).ResourceName is "VanPaint" or "VanLivery") van.SetSurfaceOverrideMaterial(i, plain);
    }

    /// <summary>A long thing: a row of round obstacles along its x axis.</summary>
    private void Block(float x, float z, float yaw, float half, float r)
    {
        var d = new Vector3(1, 0, 0).Rotated(Vector3.Up, Mathf.DegToRad(yaw));
        for (float t = -half + r; t <= half - r + 0.01f; t += r) Solids.Add((x + d.X * t, z + d.Z * t, r));
    }

    private void Houses()
    {
        _row.AddRange([Put("Home", 0, 0), Put("HousesLeft", 0, 0), Put("HousesRight", 0, 0)]);
        _vacant = Put("Vacant", 0, 0);
        Put("HousesAcross", 0, 16, 180);
        Put("HousesEnd", -43.5f, 8, 90);
        Put("HousesEnd", 43.5f, 8, -90);
        // The cross streets end at houses too.
        foreach (int s in new[] { -1, 1 }) { Put("HousesEnd", s * 39f, -20, 0).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; Put("HousesEnd", s * 39f, 36, 180).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        Put("WallLamp", -13.0f, 0.0f, 0, 2.35f);
        Put("WallLamp", 12.25f, 0.0f, 0, 2.35f);
        Put("WallLamp", 7.55f, 16f, 180, 2.35f);
        Put("WallLamp", -7.0f, 16f, 180, 2.35f);
        _row.AddRange([Put("Aircon", 14.2f, 0.24f, 0, 3.9f), Put("Aircon", -15.0f, 0.24f, 0, 3.9f)]);
        Put("UtilityBox2", 13.3f, 0.26f, 0, 0, 0.4f);
        Put("UtilityBox1", -12.1f, 15.72f, 180, 0, 0.3f);
        Put("TrashBag", 12.55f, 0.36f, 40, 0, 0.2f);
        Put("TrashBag", 12.42f, 0.78f, 160, 0, 0.2f);
    }

    private void Ground()
    {
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/paving.gdshader") };
        foreach (var (part, set) in new[] { ("slab", "concrete_pavement"), ("sett", "pavement_04"), ("road", "asphalt_04") })
        {
            m.SetShaderParameter(part + "_c", Mats.Tex($"Pbr/{set}_diff.jpg"));
            m.SetShaderParameter(part + "_n", Mats.Tex($"Pbr/{set}_nor.jpg"));
            m.SetShaderParameter(part + "_r", Mats.Tex($"Pbr/{set}_rough.jpg"));
        }
        m.SetShaderParameter("noise", Mats.Tex("Screens/street_noise.png"));
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(88, 16.0f), Material = m }, Position = new Vector3(0, 0, 8), Layers = 1 | StreetLayer, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // The cross streets go on behind the corners.
        foreach (int s in new[] { -1, 1 })
            foreach (float z in new[] { -10f, 26f })
                AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(10, 20), Material = m }, Position = new Vector3(s * 39f, 0, z), Layers = 1 | StreetLayer, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    private void Furnish()
    {
        _bulbs = [Mats.For("P_street_lamp_01_bulb"), Mats.For("P_street_lamp_02_bulb")];
        foreach (float x in new[] { -31.5f, -21.4f, -11.4f, -2.9f, 9.6f, 20.3f, 31.5f })
        {
            Put("LampPost", x, 8.1f, 90, 0, 0.16f);
            var l = new OmniLight3D { Position = new Vector3(x, 3.75f, 8.1f), OmniRange = 13, OmniAttenuation = 1.15f, LightColor = new Color(1f, 0.87f, 0.69f), LightCullMask = StreetLayer, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 45, DistanceFadeLength = 10, LightSpecular = 0.6f };
            AddChild(l);
            _lamps.Add(l);
        }
        // The covered ways where people come from have a lamp of their own.
        foreach (float x in new[] { Nav.WayLeft, Nav.WayRight })
        {
            var l = new OmniLight3D { Position = new Vector3(x, 2.55f, -2.8f), OmniRange = 5.5f, LightColor = new Color(1f, 0.86f, 0.66f), LightCullMask = StreetLayer, DistanceFadeEnabled = true, DistanceFadeBegin = 30, DistanceFadeLength = 8 };
            AddChild(l);
            _ways.Add(l);
        }
        int i = 0;
        foreach (float x in new[] { -26.4f, -16.2f, -5.7f, 4.4f, 14.9f, 25.6f })
        {
            Put("TreeGrate", x, 8.7f);
            Put(i++ % 2 == 0 ? "Tree1" : "Tree2", x, 8.7f, i * 77, 0, 0.16f);
        }
        foreach (var (x, yaw) in new[] { (-13.4f, 180f), (1.8f, 180f), (12.3f, 180f), (-18.9f, 0f) }) { Put("Bench", x, 8.75f, yaw); Block(x, 8.75f, yaw, 1.25f, 0.34f); }
        foreach (var (x, z, yaw, kind) in new[] { (-3.3f, 8.9f, 0f, 2), (7.1f, 8.9f, 0f, 2), (17.6f, 8.8f, 0f, 2), (-23.6f, 8.8f, 0f, 2), (0.15f, 14.2f, 90f, 1), (6.75f, 14.2f, 90f, 1), (-20.1f, 1.0f, 90f, 1), (20.4f, 0.75f, 0f, 2) })
        {
            var box = Put("Planter" + kind, x, z, yaw);
            Block(x, z, yaw, kind == 2 ? 0.64f : 0.47f, 0.22f);
            Shrub(box, kind == 2 ? 0.56f : 0.40f, kind == 2 ? 0.40f : 0.38f);
        }
        foreach (var (x, bike) in new[] { (-8.7f, "Bicycle"), (-7.8f, ""), (-6.9f, "Bicycle2"), (16.2f, ""), (22.6f, "Bicycle2"), (23.5f, "Bicycle") })
        {
            Put("BikeRack", x, 8.6f, 90);
            Block(x, 8.6f, 90, 0.42f, 0.14f);
            if (bike != "") { var b = Put(bike, x + 0.13f, 8.62f, x * 31 % 2 > 1 ? 90 : -90); b.RotationDegrees += new Vector3(0, 0, 0); b.RotateObjectLocal(Vector3.Right, 0.07f); Block(x + 0.13f, 8.62f, 90, 0.85f, 0.22f); }
        }
        foreach (var (x, z) in new[] { (-2.6f, 5.1f), (11.2f, 6.2f), (-15.3f, 5.9f), (27.5f, 5.4f) }) Put("Manhole", x, z, x * 40, -0.058f);
        // Café tables opposite the shop.
        foreach (var (x, z, yaw) in new[] { (1.75f, 13.35f, 90f), (3.6f, 14.05f, 84f), (5.45f, 13.35f, 95f) }) { Put("CafeSet", x, z, yaw); Block(x, z, yaw + 90, 0.86f, 0.34f); }
        foreach (float x in new[] { 1.75f, 5.45f }) Put("Parasol", x, 12.88f, x * 20, 0, 0.12f);
        Put("Chalkboard", 0.35f, 13.1f, 165, 0, 0.35f);
        Put("Chalkboard", 9.2f, 14.6f, 190, 0, 0.35f);
        foreach (int s in new[] { -1, 1 })
        {
            foreach (float z in new[] { 0.9f, 2.3f, 3.7f, 8.1f, 9.6f, 11f, 12.4f, 13.8f, 15.2f }) Put("Bollard", s * 26.8f, z);
            // Parking bays in the cross streets; the lines are painted by the shader of the ground, one bay every 6.4 metres.
            Put("CoveredCar", s * 41.35f, 14.2f, 180 - s * 2);
            Put("ParkingSign", s * 42.98f, 4.6f, s * -90);
        }
        Put("CoveredCar", 41.3f, 1.4f, 3); Put("CoveredCar", -41.4f, -5.0f, 2);
        Parked(41.35f, -5.0f, 181, new Color(0.30f, 0.33f, 0.36f)); Parked(-41.35f, 7.8f, 1, new Color(0.13f, 0.155f, 0.19f));
    }

    /// <summary>Green for a planter: leaf cards from the tree picture, denser than on a branch.</summary>
    private void Shrub(Node3D box, float half, float top)
    {
        var rng = new RandomNumberGenerator { Seed = (ulong)(box.Position.X * 100 + 9000) };
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < 46; i++)
        {
            float x = rng.RandfRange(-half, half) * 0.9f, z = rng.RandfRange(-0.12f, 0.12f), s = rng.RandfRange(0.10f, 0.19f), a = rng.Randf() * Mathf.Pi, lean = rng.RandfRange(-0.5f, 0.5f), y = top - 0.05f + rng.RandfRange(0, 0.13f);
            var b = new Basis(Vector3.Up, a) * new Basis(Vector3.Right, lean);
            float u = rng.RandiRange(0, 1) * 0.5f, v = rng.RandiRange(0, 1) * 0.5f, shade = rng.Randf();
            Vector3 P(float px, float py) => new Vector3(x, y, z) + b * new Vector3(px * s, py * s * 1.7f, 0);
            foreach (var (px, py) in new[] { (-1f, 0f), (-1f, 1f), (1f, 1f), (-1f, 0f), (1f, 1f), (1f, 0f) }) { st.SetUV(new Vector2(u + (px + 1) * 0.25f, v + (1 - py) * 0.5f)); st.SetUV2(new Vector2(shade, 0.7f)); st.SetNormal((b * Vector3.Back + Vector3.Up).Normalized()); st.AddVertex(P(px, py)); }
        }
        var m = st.Commit();
        m.SurfaceSetMaterial(0, Mats.For("StreetPlants"));
        box.AddChild(new MeshInstance3D { Mesh = m, Layers = 1 | StreetLayer });
    }

    private void Door()
    {
        for (int i = 0; i < 2; i++)
        {
            AddChild(_leaves[i] = new Node3D { Position = new Vector3(DoorX + (i == 0 ? -0.45f : 0.45f), 0.006f, -0.078f) });
            Models.Spawn(_leaves[i], "Building/DoorLeaf", Vector3.Zero);
            Pane(_leaves[i], "Building/DoorLeafGlass");
        }
    }

    /// <summary>Glass with its two sides drawn apart.</summary>
    public static void Pane(Node parent, string model)
    {
        foreach (bool street in new[] { false, true })
            parent.AddChild(new MeshInstance3D { Mesh = Models.Get(model), MaterialOverride = Mats.Pane(street), Layers = street ? GlassLayer : 1, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, SortingOffset = street ? 0.2f : 0 });
    }

    private void ShopSign()
    {
        _letters = new StandardMaterial3D { AlbedoColor = new Color(0.96f, 0.95f, 0.90f), Roughness = 0.45f, EmissionEnabled = true, Emission = new Color(1f, 0.93f, 0.80f), EmissionEnergyMultiplier = 0 };
        AddChild(_name = new MeshInstance3D { Layers = 1 | StreetLayer });
        // The open sign hangs behind the glass beside the door.
        AddChild(_tag = new Node3D { Position = new Vector3(2.66f, 1.36f, -0.135f) });
        var cord = new CylinderMesh { TopRadius = 0.0022f, BottomRadius = 0.0022f, Height = 0.82f, RadialSegments = 6, Rings = 1, Material = Mats.For("Rubber") };
        foreach (float x in new[] { -0.17f, 0.17f }) _tag.AddChild(new MeshInstance3D { Mesh = cord, Position = new Vector3(x, 0.15f + 0.41f, 0) });
        _tag.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.45f, 0.31f, 0.010f), Material = Mats.For("Oak") } });
        var quad = new QuadMesh { Size = new Vector2(0.44f, 0.30f) };
        _tag.AddChild(_tagFront = new MeshInstance3D { Mesh = quad, Position = new Vector3(0, 0, 0.0056f) });
        _tag.AddChild(_tagBack = new MeshInstance3D { Mesh = quad, Position = new Vector3(0, 0, -0.0056f), RotationDegrees = new Vector3(0, 180, 0) });
        _open = _g.W.S.Phase == Phase.Open;
        ShowTag();
    }

    private void ShowTag() => _tagFront.MaterialOverride = _tagBack.MaterialOverride = Mats.Sign(_open ? "sign_open" : "sign_closed");

    /// <summary>The name of the shop in solid letters above the window, as large as it fits.</summary>
    private void WriteName(string name, int stage)
    {
        const float cap = 0.40f;
        var text = new TextMesh { Text = name, Font = Fonts.Bold, FontSize = 64, PixelSize = cap / 0.70f / 64, Depth = 0.045f, CurveStep = 1.2f, Material = _letters, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        float wide = text.GetAabb().Size.X, room = stage >= 2 ? 12f : 8.6f;
        _name.Mesh = text;
        _name.Scale = Vector3.One * Math.Min(1, room / Math.Max(0.1f, wide));
        _name.Position = new Vector3(stage >= 2 ? -4f : 0f, 3.10f, 0.195f);
    }

    private void Weather()
    {
        MultiMeshInstance3D Cloud(int n, string shader, bool flakes)
        {
            var m = new ShaderMaterial { Shader = GD.Load<Shader>($"res://Shaders/{shader}.gdshader") };
            if (flakes) m.SetShaderParameter("flakes", true);
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Size = flakes ? new Vector2(2, 2) : Vector2.One, Material = m }, InstanceCount = n };
            var rng = new RandomNumberGenerator { Seed = 5 };
            for (int i = 0; i < n; i++) { mm.SetInstanceTransform(i, Transform3D.Identity); mm.SetInstanceCustomData(i, new Color(rng.Randf(), rng.Randf(), rng.Randf(), (i + 0.5f) / n)); }
            var node = new MultiMeshInstance3D { Multimesh = mm, CustomAabb = new Aabb(new Vector3(-60, -5, -30), new Vector3(120, 40, 60)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, SortingOffset = 40 };
            AddChild(node);
            return node;
        }
        _drops = Cloud(2600, "weather", false);
        _flakes = Cloud(3600, "weather", true);
        _splash = Cloud(420, "splash", false);
    }

    /// <summary>Takes our row of houses away for a view from above. They still throw their shadows.</summary>
    public void OpenRoof(bool open)
    {
        _above = open;
        foreach (var n in _row) n.CastShadow = open ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.On;
        _name.Visible = !open;
    }
    private readonly List<GeometryInstance3D> _row = [];
    private MeshInstance3D _slippery = null!;
    private bool _above;

    // ---- every frame

    public void Frame(double delta)
    {
        var s = _g.W.S;
        Day.Frame(s.Clock / 600f, s.Day, Args.Get("weather", s.Weather), delta);
        float dt = (float)delta;
        if (_shown != s.ShopName || _stage != s.Stage) { _shown = s.ShopName; _stage = s.Stage; WriteName(_shown, _stage); _vacant.Visible = _stage < 2; _caught.Clear(); }
        float dark = Day.Dark;
        _letters.EmissionEnergyMultiplier = dark * 2.1f * Mains.Level;
        foreach (var l in _lamps) { l.Visible = dark > 0.03f; l.LightEnergy = dark * 4.2f; }
        foreach (var l in _ways) l.LightEnergy = 0.5f + dark * 0.9f;
        foreach (var b in _bulbs) if (b is BaseMaterial3D m) { m.EmissionEnabled = true; m.Emission = new Color(1f, 0.82f, 0.58f); m.EmissionEnergyMultiplier = dark * 9; }
        bool rain = Day.Rain > 0.01f && !Day.Snowing, snow = Day.Rain > 0.01f && Day.Snowing;
        if (_drops.Visible != rain) { _drops.Visible = _splash.Visible = rain; }
        if (_flakes.Visible != snow) _flakes.Visible = snow;
        if (rain || snow) foreach (var c in new[] { _drops, _flakes, _splash }) if (c.Visible) ((ShaderMaterial)c.Multimesh.Mesh.SurfaceGetMaterial(0)).SetShaderParameter(Names.Of("light"), Day.Drops);
        Life.Frame(delta);
        // When the street is wet somebody puts the yellow sign next to the door.
        bool slippery = Day.Wet > 0.3f && !Day.Snowing;
        if (_slippery.Visible != slippery) _slippery.Visible = slippery;
        MoveDoor(dt);
        TurnTag(dt);
        Eye(dt);
        Catch(delta);
    }

    /// <summary>Eyes get used to the bright street, and to the shop again. From inside the street shines, from outside the shop is dim until evening.</summary>
    private void Eye(float dt)
    {
        if (App.I.Env is not { } env || GetViewport().GetCamera3D() is not { } cam) return;
        float want = _above ? 0 : Mathf.SmoothStep(-1.6f, 1.2f, cam.GlobalPosition.Z);
        _eye = _eye < 0 || Math.Abs(want - _eye) > 0.9f && dt == 0 ? want : Mathf.MoveToward(_eye, want, dt * 0.9f);
        float open = Mathf.Lerp(1 / Daylight.Bright * (1 + 0.35f * (1 - Math.Min(1, Day.Strength))), 1.12f, Day.Dark);
        // In a dark shop they open wide.
        _wide = Mathf.MoveToward(_wide, Mains.Dead ? 1 : 0, dt * (Mains.Dead ? 0.35f : 2f));
        env.TonemapExposure = Args.Num("exposure", 1.1f) * Mathf.Lerp(1 + 0.55f * _wide, open, _eye);
    }

    private bool SomeoneAtDoor()
    {
        static bool Near(float x, float z) => Math.Abs(x - DoorX) < 1.25f && z is > -1.75f and < 1.9f;
        foreach (var c in _g.W.S.Customers) if (Near(c.X, c.Z)) return true;
        foreach (var p in _g.W.S.Staff) if (p.Working && Near(p.X, p.Z)) return true;
        if (Life.AtDoor) return true;
        if (_g.Demo) return false;
        if (_g.P is { } me && Near(me.Position.X, me.Position.Z)) return true;
        for (int i = 1; i <= 4; i++) if (i != _g.S.Me && _g.Friends?.At(i) is { } f && Near(f.Origin.X, f.Origin.Z)) return true;
        return false;
    }

    /// <summary>How far the sliding door is open, 0 to 1.</summary>
    public float DoorOpen => _door;

    private void MoveDoor(float dt)
    {
        float want = SomeoneAtDoor() ? 1 : 0;
        if (want != _doorWant) { _doorWant = want; App.I.Sound.Play("slide", new Vector3(DoorX, 1.2f, 0), want > 0 ? 0 : -4); }
        _door = Mathf.MoveToward(_door, want, dt * (want > 0 ? 1.7f : 0.9f));
        float e = _door * _door * (3 - 2 * _door) * 0.86f;
        _leaves[0].Position = _leaves[0].Position with { X = DoorX - 0.45f - e };
        _leaves[1].Position = _leaves[1].Position with { X = DoorX + 0.45f + e };
    }

    private void TurnTag(float dt)
    {
        bool open = _g.W.S.Phase == Phase.Open;
        if (open != _open && _flip >= 1) _flip = 0;
        if (_flip >= 1) return;
        float before = _flip;
        _flip = Math.Min(1, _flip + dt * 2.2f);
        if (before < 0.5f && _flip >= 0.5f) { _open = open; ShowTag(); }
        _tag.Rotation = new Vector3(0, (_flip < 0.5f ? _flip : _flip - 1) * Mathf.Pi, 0);
    }

    /// <summary>Reflections are pictures of the surroundings. One at a time is taken again when the light has changed enough.</summary>
    private void Catch(double delta)
    {
        // Lamps that go on or off change everything at once.
        var power = (Mains.Level > 0.5f, Mathf.Round(Mains.Party * 2));
        if (power != _power && Mains.Level is 0 or 1) { _power = power; foreach (var p in _g.View.Shell.Probes) _caught.Remove(p); _hurry = _g.View.Shell.Probes.Count; _probeWait = 0; }
        if ((_probeWait -= delta) > 0) return;
        _probeWait = _hurry-- > 0 ? 0.12 : 0.5;
        var all = _g.View.Shell.Probes;
        for (int i = 0; i <= all.Count; i++)
        {
            int k = (_nextProbe + i) % (all.Count + 1);
            var p = k < all.Count ? all[k] : _probe;
            float now = Day.Strength + Day.Dark * 0.6f + Day.Hour * 0.02f;
            if (_caught.TryGetValue(p, out float was) && Math.Abs(was - now) < (k < all.Count ? 0.06f : 0.035f)) continue;
            _caught[p] = now;
            p.Intensity = 1;
            p.UpdateMode = ReflectionProbe.UpdateModeEnum.Always; p.UpdateMode = ReflectionProbe.UpdateModeEnum.Once;
            _nextProbe = k + 1;
            return;
        }
    }

    public void Happened(SimEvent e) => Life.Happened(e);
}
