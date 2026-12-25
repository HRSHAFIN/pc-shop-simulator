using Godot;
using PCShop.Sim;
using PCShop.UI;

namespace PCShop.View;

/// <summary>Money in 3D: a few notes as a fan, or a bundle when it is much. They hang down a little at their end.</summary>
public static partial class Banknote
{
    /// <summary>Size of one print in the picture that <see cref="Labels"/> draws: all notes below each other, then the edge of a bundle.</summary>
    public const int W = 512, H = 226;
    public static readonly int Rows = Cash.Notes.Length + 1;
    public static readonly ImageTexture Print = new();
    private const float Wide = 0.150f, Deep = 0.066f, Sag = 0.020f;
    private static StandardMaterial3D? _paper;
    private static readonly Dictionary<(int Value, int Count), ArrayMesh> Meshes = [];

    /// <summary>The notes that make up most of an amount, or null when it is only coins.</summary>
    public static MeshInstance3D? Of(Taka amount)
    {
        int value = Cash.Notes.FirstOrDefault(n => n <= amount.N);
        if (value == 0) return null;
        int count = (int)Math.Min(100, amount.N / value);
        if (count > 5) count = count < 15 ? 10 : count < 35 ? 20 : count < 75 ? 50 : 100;
        if (!Meshes.TryGetValue((value, count), out var m)) Meshes[(value, count)] = m = Build(Array.IndexOf(Cash.Notes, value), count);
        return new MeshInstance3D { Mesh = m, MaterialOverride = _paper ??= new StandardMaterial3D { AlbedoTexture = Print, Roughness = 0.85f, MetallicSpecular = 0.3f, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic } };
    }

    private static ArrayMesh Build(int row, int count)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        if (count <= 5) for (int i = 0; i < count; i++) Sheet(st, row, 0.0005f * i, 0.00025f, (i - (count - 1) / 2f) * -0.11f);
        else Sheet(st, row, 0, 0.00022f * count, 0);
        st.GenerateNormals();
        return st.Commit();
    }

    /// <summary>One note or a bundle of the given height, turned around the end that is held.</summary>
    private static void Sheet(SurfaceTool st, int row, float y, float thick, float turn)
    {
        const int n = 12;
        var grip = new Vector3(-Wide / 2, 0, 0);
        Vector3 P(float t, float z, float up) { var p = new Vector3(Wide * t, y + up - Sag * t * t, z * Deep / 2); return p.Rotated(Vector3.Up, turn) + grip; }
        Vector2 At(float u, float v, int r) => new(u, (r + 0.012f + v * 0.976f) / Rows);
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud) { foreach (var (p, uv) in ((Vector3, Vector2)[])[(a, ua), (b, ub), (c, uc), (a, ua), (c, uc), (d, ud)]) { st.SetSmoothGroup(uint.MaxValue); st.SetUV(uv); st.AddVertex(p); } }
        int edge = Rows - 1;
        for (int i = 0; i < n; i++)
        {
            float t0 = i / (float)n, t1 = (i + 1f) / n;
            Quad(P(t0, -1, thick), P(t1, -1, thick), P(t1, 1, thick), P(t0, 1, thick), At(t0, 0, row), At(t1, 0, row), At(t1, 1, row), At(t0, 1, row));
            Quad(P(t0, 1, 0), P(t1, 1, 0), P(t1, -1, 0), P(t0, -1, 0), At(1 - t0, 1, row), At(1 - t1, 1, row), At(1 - t1, 0, row), At(1 - t0, 0, row));
            Quad(P(t0, 1, thick), P(t1, 1, thick), P(t1, 1, 0), P(t0, 1, 0), At(t0, 0, edge), At(t1, 0, edge), At(t1, 1, edge), At(t0, 1, edge));
            Quad(P(t0, -1, 0), P(t1, -1, 0), P(t1, -1, thick), P(t0, -1, thick), At(t0, 1, edge), At(t1, 1, edge), At(t1, 0, edge), At(t0, 0, edge));
        }
        Quad(P(1, 1, thick), P(1, -1, thick), P(1, -1, 0), P(1, 1, 0), At(0, 0, edge), At(0.44f, 0, edge), At(0.44f, 1, edge), At(0, 1, edge));
        Quad(P(0, -1, thick), P(0, 1, thick), P(0, 1, 0), P(0, -1, 0), At(0, 0, edge), At(0.44f, 0, edge), At(0.44f, 1, edge), At(0, 1, edge));
    }

    /// <summary>The picture with all prints.</summary>
    public partial class Drawing : Control
    {
        public override void _Draw()
        {
            for (int i = 0; i < Cash.Notes.Length; i++) { DrawRect(new Rect2(0, i * H, W, H), new Color("efe9da")); Cash.Note(this, new Rect2(0, i * H, W, H), Cash.Notes[i]); }
            float y = Cash.Notes.Length * H;
            DrawRect(new Rect2(0, y, W, H), new Color("e6e0d0"));
            for (int k = 1; k < 24; k++) DrawRect(new Rect2(0, y + k * H / 24f, W, 2.5f), new Color(0.35f, 0.32f, 0.26f, k % 3 == 0 ? 0.55f : 0.30f));
        }
    }
}
