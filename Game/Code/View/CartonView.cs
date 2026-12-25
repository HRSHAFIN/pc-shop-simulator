using Godot;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>An opened carton: board walls, flaps folded outward and the boxes that are left inside.</summary>
public partial class OpenCarton : Node3D
{
    private static readonly Dictionary<string, Mesh> Meshes = [];
    private readonly BoxCloud _boxes = new();
    private readonly MeshInstance3D _shell = new();
    private (string Product, int Count, bool Crushed, ulong Worn) _now;

    public override void _Ready() { AddChild(_shell); AddChild(_boxes); }

    public void Show(Sim.World w, Carton k)
    {
        var p = w.Data.P(k.Product);
        ulong worn = 0;
        for (int i = 0; i < k.Units.Count && i < 64; i++) if (w.U(k.Units[i]).Defect == Defect.Cosmetic) worn |= 1ul << i;
        var now = (p.Id, k.Units.Count, k.Crushed, worn);
        if (_now == now) return;
        _now = now;
        _shell.Mesh = Shell(p, k.Crushed);
        _boxes.Set(Goods.Inside(p, k.Units.Count, Transform3D.Identity, w.StateOf(k), worn).ToArray());
    }

    /// <summary>The corner that took the blow when a carton was dropped, and how far the damage reaches. The shader of closed cartons does the same.</summary>
    private static (Vector3 Side, float Reach) Blow(ProductDef p)
    {
        float seed = Goods.Layer(p.Id) * 0.137f % 1;
        return (new Vector3(seed < 0.5f ? 1 : -1, 1, seed * 7 % 1 < 0.5f ? 1 : -1), Math.Clamp(0.62f * Math.Min(p.Pack.W, Math.Min(p.Pack.H, p.Pack.D)), 0.10f, 0.24f));
    }

    private static Mesh Shell(ProductDef p, bool crushed)
    {
        string name = p.Id + (crushed ? "!" : "");
        if (Meshes.TryGetValue(name, out var mesh)) return mesh;
        var k = p.Pack;
        const float t = 0.004f;
        var points = new List<Vector3>(); var normals = new List<Vector3>(); var index = new List<int>();
        void Board(Vector3 size, Transform3D at)
        {
            for (int axis = 0; axis < 3; axis++)
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 n = Vector3.Zero, u = Vector3.Zero, v = Vector3.Zero;
                    n[axis] = side; u[(axis + 1) % 3] = side; v[(axis + 2) % 3] = 1;
                    int first = points.Count;
                    foreach (var (a, b) in new[] { (-1, -1), (-1, 1), (1, 1), (1, -1) }) { points.Add(at * ((n + u * a + v * b) * size / 2)); normals.Add(at.Basis * n); }
                    index.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
                }
        }
        float hw = k.W / 2, hd = k.D / 2;
        Board(new Vector3(k.W, t, k.D), new Transform3D(Basis.Identity, new Vector3(0, t / 2, 0)));
        foreach (int s in new[] { -1, 1 })
        {
            Board(new Vector3(k.W, k.H, t), new Transform3D(Basis.Identity, new Vector3(0, k.H / 2, s * (hd - t / 2))));
            Board(new Vector3(t, k.H, k.D - 2 * t), new Transform3D(Basis.Identity, new Vector3(s * (hw - t / 2), k.H / 2, 0)));
            // Flaps hang outward: the long ones a little lower than the short ones.
            float flap = Math.Min(hd, 0.20f), a = Mathf.DegToRad(118), c = Mathf.DegToRad(100);
            var along = new Basis(Vector3.Right, s * a);
            Board(new Vector3(k.W - 0.006f, flap, t * 0.8f), new Transform3D(along, new Vector3(0, k.H, s * (hd - t / 2)) + along * new Vector3(0, flap / 2, 0)));
            var across = new Basis(Vector3.Back, -s * c);
            Board(new Vector3(t * 0.8f, flap, k.D - 0.012f), new Transform3D(across, new Vector3(s * (hw - t / 2), k.H, 0) + across * new Vector3(0, flap / 2, 0)));
        }
        if (crushed)
        {
            var (side, reach) = Blow(p);
            var corner = new Vector3(side.X * hw, k.H, side.Z * hd);
            for (int i = 0; i < points.Count; i++) { float far = points[i].DistanceTo(corner) / reach; points[i] -= side * MathF.Exp(-far * far * 1.6f) * reach * 0.34f; }
        }
        var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex] = points.ToArray(); data[(int)Mesh.ArrayType.Normal] = normals.ToArray(); data[(int)Mesh.ArrayType.Index] = index.ToArray();
        var m = new ArrayMesh();
        m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data);
        m.SurfaceSetMaterial(0, Kraft());
        return Meshes[name] = m;
    }

    private static StandardMaterial3D? _board;
    private static StandardMaterial3D Kraft() => _board ??= new StandardMaterial3D
    {
        AlbedoTexture = Mats.Tex("Pbr/kraft_diff.jpg"), NormalEnabled = true, NormalTexture = Mats.Tex("Pbr/kraft_nor.jpg"), Roughness = 0.86f, MetallicSpecular = 0.35f, Uv1Triplanar = true, Uv1Scale = Vector3.One * 2f,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
    };
}
