using Godot;
using PCShop.UI;

namespace PCShop.View;

/// <summary>The receipt printer on a counter. The slip comes out line by line, is torn off and goes to the customer.</summary>
public partial class SlipPrinter : Node3D
{
    private const float Broad = 0.078f, Metre = Broad / Slip.Wide, Rest = 0.007f, Feeding = 0.72f, Tear = 0.82f, Given = 1.18f;
    /// <summary>Where the paper leaves the printer.</summary>
    private static readonly Vector3 Mouth = new(0, 0.1285f, -0.044f);
    private static ArrayMesh? _strip;
    private readonly SubViewport _view = new() { Size = new Vector2I(Slip.Wide, Slip.Tall), RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, Disable3D = true, OwnWorld3D = true, GuiDisableInput = true };
    private MeshInstance3D _slip = null!, _stub = null!;
    private float _time, _wait, _full;
    private Vector3 _to;
    private bool _heard;

    public override void _Ready()
    {
        Models.Spawn(this, "Props/ReceiptPrinter", Vector3.Zero, 180);
        AddChild(_view);
        var paper = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/receipt.gdshader") };
        paper.SetShaderParameter("slip", _view.GetTexture());
        paper.SetShaderParameter("tall", Slip.Tall * Metre);
        MeshInstance3D Strip() { var m = new MeshInstance3D { Mesh = _strip ??= Paper(), MaterialOverride = paper, Position = Mouth }; AddChild(m); return m; }
        _stub = Strip(); _slip = Strip();
        _stub.SetInstanceShaderParameter("fed", Rest);
        _slip.SetInstanceShaderParameter("printed", 1f);
        _slip.Visible = false;
        SetProcess(false);
    }

    /// <summary>A flat strip that the shader bends. The reader's left is at +x.</summary>
    private static ArrayMesh Paper()
    {
        const int n = 30;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i <= n; i++) foreach (int side in new[] { 0, 1 }) { st.SetUV(new Vector2(side, i / (float)n)); st.SetNormal(Vector3.Forward); st.AddVertex(new Vector3((0.5f - side) * Broad, 0, 0)); }
        for (int i = 0; i < n; i++) foreach (int v in new[] { 0, 1, 2, 1, 3, 2 }) st.AddIndex(i * 2 + v);
        var m = st.Commit();
        m.CustomAabb = new Aabb(new Vector3(-Broad / 2, -0.01f, -0.02f), new Vector3(Broad, 0.21f, 0.16f));
        return m;
    }

    /// <summary>Prints a slip and hands it to someone who stands at a place in the counter's own space.</summary>
    public void Print(Slip slip, Vector3 to, float wait = 0)
    {
        Ui.Clear(_view);
        slip.Size = new Vector2(Slip.Wide, Slip.Tall);
        _view.AddChild(slip);
        _view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        (_time, _wait, _full, _to, _heard) = (0, wait, slip.Used * Metre, to - Position, false);
        SetProcess(true);
        Move(0);
    }

    public override void _Process(double delta) => Move(_time += (float)delta);

    private void Move(float time)
    {
        float t = time - _wait, fed = Math.Clamp(t / Feeding, 0, 1), p = Math.Clamp((t - Tear) / (Given - Tear), 0, 1);
        p = p * p * (3 - 2 * p);
        if (t >= 0 && !_heard) { _heard = true; App.I.Sound.Play("receipt", GlobalPosition); }
        _slip.Visible = t > 0 && p < 1;
        _stub.Visible = t <= 0 || p > 0;
        _slip.SetInstanceShaderParameter("fed", Math.Max(0.001f, fed * _full));
        // Torn off with a short pull to the side, then over the counter.
        float pull = Math.Clamp((t - Feeding) / (Tear - Feeding), 0, 1);
        _slip.Transform = new Transform3D(new Basis(Vector3.Back, 0.10f * pull * (1 - p)) * new Basis(Vector3.Right, -0.55f * p), Mouth.Lerp(_to, p) + new Vector3(0, 0.004f * pull + 0.07f * MathF.Sin(MathF.PI * p), 0));
        if (p >= 1) SetProcess(false);
    }
}
