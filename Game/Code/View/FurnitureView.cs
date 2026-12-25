using Godot;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>One placed piece of furniture: its model, the things that belong on it, and the goods and price tags it holds.</summary>
public partial class FurnitureView : Node3D
{
    public Furniture F = null!;
    public FurnitureDef D = null!;
    public MeshInstance3D Model = null!;
    private BoxCloud? _goods;
    private TagCloud? _tags;
    private int _stock = -1;
    private Node3D? _hourHand, _minuteHand;
    /// <summary>A chair that turns with whoever sits on it.</summary>
    public Node3D? Chair;
    private readonly List<Node3D> _onTop = [];
    /// <summary>Items and cartons that are still flying to their place.</summary>
    public static readonly HashSet<int> Hidden = [];

    public static int LightKind(string def) => def switch { "WallShelf" => 1, "Gondola" => 2, "JobShelf" => 3, "GlassCabinet" => 4, "DisplayTable" => 5, "BulkShelf" => 6, _ => 0 };

    public static Transform3D At(Furniture f, FurnitureDef d) => new(new Basis(Vector3.Up, f.Rot * Mathf.Pi / 2), new Vector3(f.X, d.Wall ? d.MountY : 0, f.Z));

    public static FurnitureView Create(Furniture f, FurnitureDef d)
    {
        var v = new FurnitureView { F = f, D = d, Name = $"{d.Id}_{f.Id}" };
        v.Model = Models.Spawn(v, d.Model, Vector3.Zero);
        v.Extras();
        return v;
    }

    /// <summary>Puts it where the simulation says it stands.</summary>
    public void Place(Furniture f)
    {
        F = f;
        Transform = At(f, D);
        if (LightKind(D.Id) is var kind and not 0) Lit(Model, kind);
        _stock = -1;
    }

    private void Lit(GeometryInstance3D g, int kind)
    {
        float a = F.Rot * Mathf.Pi / 2;
        g.SetInstanceShaderParameter("shelf_frame", new Vector4(F.X, F.Z, Mathf.Sin(a), Mathf.Cos(a)));
        g.SetInstanceShaderParameter("shelf_kind", kind);
    }

    /// <summary>The hand scanner of a till. It makes room for a better one.</summary>
    public MeshInstance3D? Scanner { get; private set; }

    private MeshInstance3D Put(string model, float x, float y, float z, float yaw = 0, float scale = 1)
    {
        var n = Models.Spawn(this, model, new Vector3(x, y, z), yaw);
        n.Scale = Vector3.One * scale;
        return n;
    }

    /// <summary>A lamp clamped to the edge of a table top. The clamp points away from the table along its +z, and so does the elbow of the arm.</summary>
    private void Lamp(float x, float y, float z, float clamp, float arm)
    {
        Put("Props/DeskLampClamp", x, y, z, clamp);
        var pin = new Vector3(x, y, z) + new Basis(Vector3.Up, Mathf.DegToRad(clamp)) * new Vector3(0, 0.0045f, 0.0115f);
        Put("Props/DeskLamp", pin.X, pin.Y, pin.Z, arm);
    }

    /// <summary>Things that always stand on this kind of furniture.</summary>
    private void Extras()
    {
        switch (D.Id)
        {
            case "Counter":
                Put("Furniture/Till", 0.52f, 1.02f, -0.02f);
                Put("Furniture/CashDrawer", 0.52f, 0.875f, -0.13f);
                Scanner = Put("Furniture/Scanner", 0.24f, 1.02f, -0.17f, 180);
                Put("Furniture/CardTerminal", 0.36f, 1.02f, 0.22f);
                Put("Props/PlantLow", 0.96f, 1.02f, 0.20f, 0, 0.42f);
                Put("Props/Duck", 0.72f, 1.02f, 0.27f, 20);
                break;
            case "ServiceCounter":
                Put("Props/Clipboard", 0.15f, 1.02f, -0.10f, 172);
                Lamp(-0.80f, 1.02f, 0.04f, -90, 8);
                Put("Props/Notepad", 0.50f, 1.02f, -0.20f, 174);
                Put("Props/Stapler", 0.33f, 1.02f, -0.22f, 30);
                break;
            case "OfficeDesk":
                Put("Products/monitor-lumeric-24", -0.12f, 0.74f, -0.14f, 4);
                Put("Products/keyboard-quillon-k1", -0.14f, 0.74f, 0.17f, 2);
                Put("Products/mouse-quillon-m1", 0.20f, 0.74f, 0.17f, -6);
                Lamp(-0.70f, 0.74f, -0.20f, -90, -110);
                Put("Props/Binders", 0.46f, 0.74f, -0.17f, 0, 0.75f);
                Put("Props/Binders", 0.45f, 0.763f, -0.17f, 4, 0.75f);
                Put("Props/Thermos", 0.38f, 0.74f, 0.02f);
                Put("Props/Notepad", -0.50f, 0.74f, 0.16f, 9);
                Put("Props/Stool", -0.10f, 0, 0.42f, 15);
                break;
            case "DemoStation":
                Chair = Put("Props/GamingChair", -0.10f, 0.005f, 0.375f, Mathf.RadToDeg(Crowd.ChairRest));
                break;
            case "Workbench":
                Put("Props/Multimeter", -0.80f, 0.92f, 0.10f, 14);
                Put("Props/Thermos", 0.82f, 0.92f, -0.20f);
                break;
            case "PackingTable":
                Put("Props/TapeMeasure", 0.80f, 0.92f, 0.33f, 30);
                break;
            case "CoffeeTable":
                Put("Props/PlantLow", 0.34f, 0.39f, 0.02f, 0, 0.45f);
                break;
            case "Clock":
                _hourHand = Hand(0.075f, 0.010f, 0.040f);
                _minuteHand = Hand(0.115f, 0.006f, 0.043f);
                break;
            case "Poster2": case "Poster3":
                for (int i = 0; i < Model.Mesh.GetSurfaceCount(); i++)
                    if (Model.Mesh.SurfaceGetMaterial(i) == Mats.For("PosterArt")) Model.SetSurfaceOverrideMaterial(i, Mats.Printed($"Screens/poster{D.Id[^1]}.jpg", 0.55f));
                break;
        }
    }

    private Node3D Hand(float length, float width, float z)
    {
        var pivot = new Node3D { Position = new Vector3(0, D.H / 2, z) };
        pivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(width, length, 0.002f), Material = Mats.For("BlackPlastic") }, Position = new Vector3(0, length * 0.38f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddChild(pivot);
        return pivot;
    }

    public void ShowTime(float minute)
    {
        if (_hourHand == null) return;
        _hourHand.Rotation = new Vector3(0, 0, -minute / 720f * Mathf.Tau);
        _minuteHand!.Rotation = new Vector3(0, 0, -minute / 60f * Mathf.Tau);
    }

    /// <summary>Where box number i of a lane stands, relative to the furniture.</summary>
    public static Transform3D UnitAt(FurnitureDef d, Lane l, ProductDef p, int i, int high, int seed)
    {
        var v = d.Levels[l.Level];
        int row = i / high, up = i % high;
        // Nobody lines boxes up to the millimetre.
        uint h = (uint)seed * 2654435761u;
        float dx = ((h >> 8 & 255) / 255f - 0.5f) * 0.004f, turn = ((h >> 16 & 255) / 255f - 0.5f) * Mathf.DegToRad(1.0f);
        float x = -d.UsableWidth / 2 + l.X + Sim.World.LaneWidth(p) / 2 + dx, z = v.Front - 0.004f - p.D / 2 - row * (p.D + 0.004f);
        return new Transform3D(new Basis(Vector3.Up, turn + (v.Side < 0 ? Mathf.Pi : 0)), new Vector3(v.Side < 0 ? -x : x, v.Y + (up + 0.5f) * p.H + 0.0005f, v.Side < 0 ? -z : z));
    }

    /// <summary>Middle of the price tag of a lane, relative to the furniture, facing the shopper.</summary>
    public static Transform3D TagAt(FurnitureDef d, Lane l, ProductDef p)
    {
        var v = d.Levels[l.Level];
        float x = -d.UsableWidth / 2 + l.X + Math.Min(Sim.World.LaneWidth(p) / 2, 0.075f), y, z;
        (y, z) = d.Id switch
        {
            "GlassCabinet" => (v.Y + Labels.TagSize.Y / 2 + 0.001f, v.Front + 0.010f),
            "DisplayTable" => (v.Y + Labels.TagSize.Y / 2 + 0.001f, v.Front + 0.010f),
            "BulkShelf" => (v.Y - 0.026f, v.Front + 0.0118f),
            "Gondola" => (v.Y - 0.014f, v.Front + 0.0205f),
            _ => (v.Y - 0.014f, v.Front + 0.0178f),
        };
        return new Transform3D(new Basis(Vector3.Up, v.Side < 0 ? Mathf.Pi : 0), new Vector3(v.Side < 0 ? -x : x, y, v.Side < 0 ? -z : z));
    }

    /// <summary>Rebuilds the goods on the shelves when they changed.</summary>
    public void Stock(Sim.World w, Labels labels)
    {
        if (D.Kind == "try") Exhibit(w);
        if (!D.HoldsStock) return;
        var hash = new HashCode();
        foreach (var l in F.Lanes) { hash.Add(l.Id); hash.Add(l.X); foreach (int u in l.Units) { hash.Add(u); if (Hidden.Contains(u)) hash.Add(-1); } }
        int now = hash.ToHashCode();
        if (now == _stock) return;
        _stock = now;
        if (_goods == null) { AddChild(_goods = new BoxCloud()); AddChild(_tags = new TagCloud()); }
        var items = new List<BoxItem>();
        var tags = new List<(Transform3D, Vector2, Rect2)>();
        foreach (var l in F.Lanes)
        {
            var p = w.Data.P(l.Product);
            int high = Math.Max(1, w.LaneFit(D.Levels[l.Level], p).High);
            for (int i = 0; i < l.Units.Count; i++)
                if (!Hidden.Contains(l.Units[i])) items.Add(BoxItem.Of(w, l.Units[i], UnitAt(D, l, p, i, high, l.Units[i])));
            tags.Add((TagAt(D, l, p), Labels.TagSize, labels.TagCell(p.Id)));
        }
        int kind = LightKind(D.Id);
        _goods.Set(items, F.X, F.Z, F.Rot, kind);
        _tags!.Set(tags, F.X, F.Z, F.Rot, kind);
        if (D.Id == "DisplayTable") ShowOnTable(w);
    }

    private string _shown = "";

    /// <summary>The chair to sit in is the best one on the shelves; an empty shop shows the middle one.</summary>
    private void Exhibit(Sim.World w)
    {
        string best = ""; long price = -1;
        foreach (var f in w.S.Furniture) foreach (var l in f.Lanes) if (l.Product != best && w.Data.P(l.Product) is { Category: "chair" } p && p.BasePriceCents > price) { best = p.Id; price = p.BasePriceCents; }
        if (best == "") best = _shown != "" ? _shown : "chair-pellory-p5";
        if (best == _shown) return;
        _shown = best;
        float yaw = Chair?.Rotation.Y ?? Crowd.TryRest;
        Chair?.QueueFree();
        Chair = Put("Products/" + best, 0, 0.012f, 0, Mathf.RadToDeg(yaw));
    }

    /// <summary>A display table shows one opened example of everything it holds.</summary>
    private void ShowOnTable(Sim.World w)
    {
        foreach (var n in _onTop) n.QueueFree();
        _onTop.Clear();
        var what = F.Lanes.Where(l => l.Units.Count > 0).Select(l => l.Product).Distinct().Where(p => Models.Exists("Products/" + p)).ToList();
        float at = -D.W / 2 + 0.05f;
        foreach (string id in what)
        {
            var size = Models.Get("Products/" + id).GetAabb();
            float need = Math.Max(size.Size.X, 0.10f) + 0.05f;
            if (size.Size.Z > 0.66f || size.Size.X > 1.0f || at + need > D.W / 2) continue;
            _onTop.Add(Put("Products/" + id, at + need / 2 - size.GetCenter().X, 0.90f - size.Position.Y, -size.GetCenter().Z + 0.02f));
            at += need;
        }
        // Spread what is there over the whole table.
        float spare = D.W / 2 - at;
        for (int i = 0; i < _onTop.Count; i++) _onTop[i].Position += new Vector3(spare * (i + 0.5f) / _onTop.Count, 0, 0);
    }
}
