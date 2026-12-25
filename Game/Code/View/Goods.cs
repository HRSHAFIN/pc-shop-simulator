using Godot;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>One retail box to draw: where its middle is, its size, and which printed sheet it wears.</summary>
public readonly record struct BoxItem(Transform3D At, Vector3 Size, int Layer, bool Worn = false, bool Used = false)
{
    /// <summary>The box of one item in the shop, with the marks that its history has left.</summary>
    public static BoxItem Of(Sim.World w, int unit, Transform3D at)
    {
        var u = w.U(unit); var p = w.Data.P(u.Product);
        return new BoxItem(at, new Vector3(p.W, p.H, p.D), Goods.Layer(p.Id), u.Defect == Defect.Cosmetic, u.Used);
    }
}

/// <summary>Shared mesh and printed sheets for every retail box in the shop.</summary>
public static class Goods
{
    private static readonly Dictionary<string, int> Index = [];
    private static Mesh? _box, _dentBox;
    public static ShaderMaterial Material { get; private set; } = null!;
    public static ShaderMaterial CartonMaterial { get; private set; } = null!;
    public static ShaderMaterial TagMaterial { get; private set; } = null!;

    public static int Layer(string product) => Index[product];

    /// <summary>Joins all printed sheets into one texture array, so any mix of boxes is drawn in one go.</summary>
    public static void Load(GameData data, bool half)
    {
        var images = new Godot.Collections.Array<Image>();
        Index.Clear();
        foreach (var p in data.Products)
        {
            Index[p.Id] = images.Count;
            using var t = GD.Load<Texture2D>($"res://Assets/Textures/Boxes/box_{p.Id}.jpg");
            images.Add(half ? Halved(t.GetImage()) : t.GetImage());
        }
        var sheets = new Texture2DArray();
        sheets.CreateFromImages(images);
        Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/goods.gdshader") };
        Material.SetShaderParameter("sheets", sheets);
        Material.SetShaderParameter("used_sticker", Mats.Tex("Screens/sticker_used.png"));
        CartonMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/carton.gdshader") };
        CartonMaterial.SetShaderParameter("kraft", Mats.Tex("Pbr/kraft_diff.jpg"));
        CartonMaterial.SetShaderParameter("kraft_nor", Mats.Tex("Pbr/kraft_nor.jpg"));
        TagMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/tag.gdshader") };
    }

    /// <summary>Drops the largest detail level of a compressed picture.</summary>
    private static Image Halved(Image i)
    {
        int skip = (int)i.GetMipmapOffset(1);
        return Image.CreateFromData(i.GetWidth() / 2, i.GetHeight() / 2, true, i.GetFormat(), i.GetData()[skip..]);
    }

    /// <summary>A bevelled unit box whose corners are placed by the shader. 44 triangles; the picture never smears over an edge.</summary>
    public static Mesh UnitBox() => _box ??= MakeBox(1);
    /// <summary>The same box with sides fine enough to be dented.</summary>
    public static Mesh DentBox() => _dentBox ??= MakeBox(18);

    private static Mesh MakeBox(int parts)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var ix = new List<int>();
        Vector3[] axes = [Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Back, Vector3.Forward];
        // Picture position of a corner on a face, measured the way someone looking at that face would see it.
        static Vector2 At(Vector3 f, Vector3 s)
        {
            float l = (s.X + 1) / 2, h = (s.Y + 1) / 2, d = (s.Z + 1) / 2;
            if (f.Z != 0) return new Vector2((f.Z > 0 ? l : 1 - l) * 0.75f, (1 - h) * 0.75f);
            if (f.X != 0) return new Vector2(0.75f + (f.X > 0 ? 1 - d : d) * 0.25f, (1 - h) * 0.75f);
            return f.Y > 0 ? new Vector2(l * 0.75f, 0.75f + d * 0.25f) : new Vector2(0.75f + l * 0.25f, 0.75f + (1 - d) * 0.25f);
        }
        int Add(Vector3 s, Vector3 nor, Vector3 face) { v.Add(s * 0.5f); n.Add(nor); uv.Add(At(face, s)); return v.Count - 1; }
        void Tri(int a, int b, int c, Vector3 outward)
        {
            // Wind so that the front faces outward (the engine draws clockwise triangles).
            var cross = Spread(b).Cross(Spread(c));
            Vector3 Spread(int i) => v[i] + n[i] * 0.1f - (v[a] + n[a] * 0.1f);
            if (cross.Dot(outward) > 0) (b, c) = (c, b);
            ix.Add(a); ix.Add(b); ix.Add(c);
        }
        foreach (var f in axes)
        {
            var u = f.X != 0 ? Vector3.Up : Vector3.Right; var w = f.Cross(u);
            for (int i = 0; i < parts; i++)
                for (int j = 0; j < parts; j++)
                {
                    float u0 = 2f * i / parts - 1, u1 = 2f * (i + 1) / parts - 1, w0 = 2f * j / parts - 1, w1 = 2f * (j + 1) / parts - 1;
                    int a = Add(f + u * u0 + w * w0, f, f), b = Add(f + u * u1 + w * w0, f, f), c = Add(f + u * u1 + w * w1, f, f), d = Add(f + u * u0 + w * w1, f, f);
                    if ((i + j & 1) == 0) { Tri(a, b, c, f); Tri(a, c, d, f); } else { Tri(a, b, d, f); Tri(b, c, d, f); }
                }
        }
        for (int i = 0; i < 6; i++)
            for (int j = i + 1; j < 6; j++)
            {
                var (f, g) = (axes[i], axes[j]);
                if (Math.Abs(f.Dot(g)) > 0.5f) continue;
                var along = f.Cross(g);
                var face = f.Y != 0 ? g : f; // edges take the side's colour, not the lid's
                for (int k = 0; k < parts; k++)
                {
                    Vector3 l0 = along * (2f * k / parts - 1), l1 = along * (2f * (k + 1) / parts - 1);
                    int a = Add(f + g + l0, f, face), b = Add(f + g + l1, f, face), c = Add(f + g + l1, g, face), d = Add(f + g + l0, g, face);
                    Tri(a, b, c, f + g); Tri(a, c, d, f + g);
                }
            }
        foreach (float x in new[] { -1f, 1f })
            foreach (float y in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                {
                    var s = new Vector3(x, y, z);
                    Tri(Add(s, new Vector3(x, 0, 0), new Vector3(0, 0, z)), Add(s, new Vector3(0, y, 0), new Vector3(0, 0, z)), Add(s, new Vector3(0, 0, z), new Vector3(0, 0, z)), s);
                }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arrays[(int)Mesh.ArrayType.Normal] = n.ToArray(); arrays[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); arrays[(int)Mesh.ArrayType.Index] = ix.ToArray();
        var m = new ArrayMesh();
        m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return m;
    }

    /// <summary>The boxes of a carton at their places inside it. One bit of worn for each box that took a knock.</summary>
    public static IEnumerable<BoxItem> Inside(ProductDef p, int count, Transform3D carton, bool used = false, ulong worn = 0)
    {
        for (int i = 0; i < count; i++)
        {
            var (x, y, z) = p.Pack.At(i);
            yield return new BoxItem(carton * new Transform3D(PackTurn(p.Pack.Turn), new Vector3(x, y, z)), new Vector3(p.W, p.H, p.D), Layer(p.Id), (worn >> i & 1) != 0, used);
        }
    }

    /// <summary>Turns a box the way the packing says: 0 upright, 1 upright turned, 2 on its back, 3 back turned, 4 on its side, 5 side turned.</summary>
    public static Basis PackTurn(int turn) => turn switch
    {
        0 => Basis.Identity, 1 => new Basis(Vector3.Up, Mathf.Pi / 2), 2 => new Basis(Vector3.Right, -Mathf.Pi / 2),
        3 => new Basis(new Vector3(0, 0, 1), new Vector3(1, 0, 0), new Vector3(0, 1, 0)), // width to z, height to x, front up
        4 => new Basis(Vector3.Back, -Mathf.Pi / 2), _ => new Basis(new Vector3(0, 1, 0), new Vector3(0, 0, 1), new Vector3(1, 0, 0)),
    };
}

/// <summary>Draws many boxes of any size and print with a single draw call.</summary>
public partial class BoxCloud : MultiMeshInstance3D
{
    private float[] _data = [];
    private int _count = -1;

    public BoxCloud() : this(false) { }
    /// <summary>Cartons that were dropped on the way need a finer mesh and are drawn in a cloud of their own.</summary>
    public BoxCloud(bool cartons, bool crushed = false)
    {
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = crushed ? Goods.DentBox() : Goods.UnitBox() };
        MaterialOverride = cartons ? Goods.CartonMaterial : Goods.Material;
    }

    /// <summary>Shows exactly these boxes. The frame says which shelf lights them: its x, z and quarter turn, and the kind of shelf.</summary>
    public void Set(IReadOnlyCollection<BoxItem> items, float frameX = 0, float frameZ = 0, int rot = 0, int kind = 0)
    {
        if (_count != items.Count) { Multimesh.InstanceCount = 0; Multimesh.InstanceCount = _count = items.Count; _data = new float[_count * 20]; }
        Visible = _count > 0;
        if (_count == 0) return;
        int o = 0;
        foreach (var b in items)
        {
            var (m, t) = (b.At.Basis, b.At.Origin);
            _data[o++] = m.X.X; _data[o++] = m.Y.X; _data[o++] = m.Z.X; _data[o++] = t.X;
            _data[o++] = m.X.Y; _data[o++] = m.Y.Y; _data[o++] = m.Z.Y; _data[o++] = t.Y;
            _data[o++] = m.X.Z; _data[o++] = m.Y.Z; _data[o++] = m.Z.Z; _data[o++] = t.Z;
            _data[o++] = b.Size.X; _data[o++] = b.Size.Y; _data[o++] = b.Size.Z; _data[o++] = b.Layer;
            _data[o++] = frameX; _data[o++] = frameZ; _data[o++] = (rot & 3) + 4 * kind; _data[o++] = (b.Worn ? 1 : 0) + (b.Used ? 2 : 0);
        }
        Multimesh.Buffer = _data;
    }
}

/// <summary>Small printed labels (price tags, carton labels) that pick a cell of one drawn sheet.</summary>
public partial class TagCloud : MultiMeshInstance3D
{
    private static QuadMesh? _quad;

    public TagCloud()
    {
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = _quad ??= new QuadMesh { Size = Vector2.One } };
        MaterialOverride = Goods.TagMaterial;
        CastShadow = ShadowCastingSetting.Off;
    }

    public void Set(IReadOnlyList<(Transform3D At, Vector2 Size, Rect2 Cell)> tags, float frameX = 0, float frameZ = 0, int rot = 0, int kind = 0)
    {
        if (Multimesh.InstanceCount != tags.Count) Multimesh.InstanceCount = tags.Count;
        Visible = tags.Count > 0;
        for (int i = 0; i < tags.Count; i++)
        {
            var (at, size, cell) = tags[i];
            Multimesh.SetInstanceTransform(i, new Transform3D(new Basis(at.Basis.X * size.X, at.Basis.Y * size.Y, at.Basis.Z), at.Origin));
            Multimesh.SetInstanceColor(i, new Color(cell.Position.X, cell.Position.Y, cell.Size.X, cell.Size.Y));
            Multimesh.SetInstanceCustomData(i, new Color(frameX, frameZ, (rot & 3) + 4 * kind, 0));
        }
    }
}
