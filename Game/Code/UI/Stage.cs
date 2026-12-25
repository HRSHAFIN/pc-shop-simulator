using Godot;
using PCShop.Sim;
using PCShop.View;

namespace PCShop.UI;

/// <summary>
/// A small photo studio inside a window: one thing on its own, softly lit, that can be turned with the mouse or the right stick and brought closer
/// with the wheel. It is a world of its own, so nothing in the shop can stand in the way of the camera or change the light.
/// </summary>
public partial class Stage : Control
{
    private const float Lens = 22, Lift = 14.5f;
    private readonly SubViewport _view = new() { OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, HandleInputLocally = false, PositionalShadowAtlasSize = 1024 };
    private readonly TextureRect _picture = new() { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore };
    private readonly Camera3D _camera = new() { Fov = Lens, Near = 0.05f, Far = 30 };
    private readonly Node3D _turn = new();
    private Basis _pose = Basis.Identity;
    private Vector3 _size = Vector3.One;
    private float _yaw, _pitch, _zoom = 1, _toYaw, _toPitch, _toZoom = 1;
    private int _fresh;
    private static Sky? _sky;

    public override void _Ready()
    {
        ClipContents = true;
        MouseDefaultCursorShape = CursorShape.Drag;
        // A pool of light behind the thing and a soft shadow below it.
        AddChild(Pool(new Color("3a464c"), new Color("14191c"), 0.5f, 0.44f, 0.74f));
        AddChild(_view);
        _picture.Texture = _view.GetTexture();
        Ui.Full(_picture);
        AddChild(_picture);
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.ClearColor, Sky = _sky ??= Tent(), AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 0.75f, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.15f, TonemapAgxWhite = 6f, TonemapAgxContrast = 1.15f, AdjustmentEnabled = true, AdjustmentSaturation = 1.16f, AdjustmentContrast = 1.03f,
            SsaoEnabled = true, SsaoRadius = 0.12f, SsaoIntensity = 1.6f, SsaoPower = 1.4f, SsaoLightAffect = 0.15f,
        };
        _view.AddChild(new WorldEnvironment { Environment = env });
        _view.AddChild(_camera);
        _view.AddChild(_turn);
        // The main lamp from the upper left, a cooler one from the right, and a strip from behind for the edges.
        Lamp(new Vector3(-1.5f, 1.9f, 1.9f), new Vector2(1.1f, 1.1f), 2.6f, new Color(1, 0.97f, 0.92f), true);
        Lamp(new Vector3(2.1f, 0.6f, 1.3f), new Vector2(0.7f, 1.4f), 0.9f, new Color(0.86f, 0.93f, 1), false);
        Lamp(new Vector3(0.5f, 1.7f, -1.9f), new Vector2(1.6f, 0.5f), 2.2f, Colors.White, false);
        Resized += Fit;
        Fit();
    }

    private void Lamp(Vector3 at, Vector2 size, float energy, Color color, bool shadow)
    {
        var l = new AreaLight3D { AreaSize = size, AreaRange = 8, AreaAttenuation = 1.2f, AreaNormalizeEnergy = true, LightEnergy = energy, LightColor = color, ShadowEnabled = shadow, ShadowBias = 0.02f, ShadowNormalBias = 0.6f, Position = at };
        _view.AddChild(l);
        l.LookAtFromPosition(at, Vector3.Zero, Vector3.Up);
    }

    /// <summary>What shiny things mirror: a dim room with a wide lamp above, a tall one on the left and a narrow one on the right.</summary>
    private static Sky Tent()
    {
        const int w = 256, h = 128;
        var data = new float[w * h * 3];
        static float Soft(float v, float a, float b, float edge) => Mathf.SmoothStep(a - edge, a + edge, v) * (1 - Mathf.SmoothStep(b - edge, b + edge, v));
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float up = 90 - (y + 0.5f) / h * 180, round = (x + 0.5f) / w * 360 - 180; // round 0: straight ahead of the camera, behind the thing
                float back = Mathf.Abs(round) - 180; // 0: behind the camera
                float v = Mathf.Lerp(0.07f, 0.34f, Mathf.SmoothStep(-40, 60, up));
                v += 0.9f * Mathf.SmoothStep(58, 76, up);
                v += 3.4f * Soft(round, -150, -112, 5) * Soft(up, -8, 52, 6);
                v += 4.2f * Soft(round, 108, 122, 3) * Soft(up, -14, 56, 6);
                v += 0.5f * Soft(back, -40, 40, 16) * Soft(up, 4, 40, 10);
                v += 1.7f * Soft(round, -46, 46, 10) * Soft(up, 22, 40, 5);
                int o = (y * w + x) * 3; float cool = round > 0 ? 0.05f : -0.03f;
                data[o] = v * (1 - cool); data[o + 1] = v; data[o + 2] = v * (1 + cool);
            }
        var bytes = new byte[data.Length * 4];
        Buffer.BlockCopy(data, 0, bytes, 0, bytes.Length);
        return new Sky { SkyMaterial = new PanoramaSkyMaterial { Panorama = ImageTexture.CreateFromImage(Image.CreateFromData(w, h, false, Image.Format.Rgbf, bytes)) }, RadianceSize = Sky.RadianceSizeEnum.Size256 };
    }

    private static TextureRect Pool(Color inside, Color outside, float x, float y, float reach)
    {
        var g = new Gradient { Offsets = [0, 0.45f, 1], Colors = [inside, inside.Lerp(outside, 0.62f), outside] };
        var r = new TextureRect { Texture = new GradientTexture2D { Gradient = g, Width = 256, Height = 256, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(x, y), FillTo = new Vector2(x + reach, y) }, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore };
        Ui.Full(r);
        return r;
    }

    private void Fit()
    {
        if (Size.X < 8 || Size.Y < 8) return;
        // Drawn at twice the size and shrunk again: fine edges and small print stay calm while it turns.
        var k = GetViewport().GetStretchTransform().Scale * 2;
        float most = Math.Min(1, 3000 / Math.Max(Size.X * k.X, Size.Y * k.Y));
        _view.Size = new Vector2I(Math.Max(8, (int)(Size.X * k.X * most)), Math.Max(8, (int)(Size.Y * k.Y * most)));
        Place();
    }

    // ---- what stands in it

    /// <summary>Shows the product as it comes out of its box.</summary>
    public void Show(ProductDef p) { var (node, size) = ProductModel.Make(p); Set(node, size, ProductModel.Pose(p)); }

    /// <summary>Shows a closed box, with the marks its history has left on it.</summary>
    public void ShowBox(ProductDef p, bool worn = false, Condition state = Condition.New)
    {
        var size = new Vector3(p.W, p.H, p.D);
        var box = new BoxCloud();
        box.Set([new BoxItem(Transform3D.Identity, size, Goods.Layer(p.Id), worn, state)]);
        Set(box, size, new Basis(Vector3.Up, Mathf.DegToRad(-32)));
    }

    private void Set(Node3D node, Vector3 size, Basis pose)
    {
        Ui.Clear(_turn);
        // Everything is shown at the same size, from a stick of memory to a case.
        float k = 1 / Math.Max(0.01f, size.Length());
        node.Scale = Vector3.One * k;
        Smooth(node);
        _turn.AddChild(node);
        _size = size * k; _pose = pose;
        _toYaw = 0; _toPitch = 0; _toZoom = _zoom = 1;
        _yaw = -70; _pitch = 0; // it turns into view
        Place();
    }

    private static readonly Dictionary<Material, BaseMaterial3D> Finer = [];

    /// <summary>Perforated metal is drawn in dots that the shop's picture smooths over time. A single still picture needs it blended.</summary>
    private static void Smooth(Node n)
    {
        if (n is MeshInstance3D m)
            for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++)
            {
                if (m.Mesh.SurfaceGetMaterial(i) is not BaseMaterial3D { Transparency: BaseMaterial3D.TransparencyEnum.AlphaHash } own) continue;
                if (!Finer.TryGetValue(own, out var fine)) { Finer[own] = fine = (BaseMaterial3D)own.Duplicate(); fine.Transparency = BaseMaterial3D.TransparencyEnum.AlphaDepthPrePass; }
                m.SetSurfaceOverrideMaterial(i, fine);
            }
        foreach (var c in n.GetChildren()) Smooth(c);
    }

    /// <summary>Turns by angles in degrees.</summary>
    public void Turn(float yaw, float pitch) { _toYaw += yaw; _toPitch = Math.Clamp(_toPitch + pitch, -100, 75); }
    public void Zoom(float by) => _toZoom = Math.Clamp(_toZoom * by, 0.75f, 3.2f);

    private Basis Now(float yaw, float pitch) => new Basis(Vector3.Right, Mathf.DegToRad(Lift + pitch)) * new Basis(Vector3.Up, Mathf.DegToRad(yaw)) * _pose;

    private void Place()
    {
        _turn.Basis = Now(_yaw, _pitch);
        // As near as the thing in its first position allows.
        var b = Now(0, 0);
        float w = Reach(b, 0), h = Reach(b, 1), tall = MathF.Tan(Mathf.DegToRad(Lens / 2)), wide = tall * (Size.Y > 1 ? Size.X / Size.Y : 1);
        float far = Math.Max(w / (0.84f * wide), h / (0.80f * tall)) + Reach(b, 2) * 0.55f;
        _camera.Position = new Vector3(0, 0, far / _zoom);
        _fresh = 3;
    }

    /// <summary>How far the turned thing extends along one direction of the picture, from its middle.</summary>
    private float Reach(Basis b, int axis) => (Math.Abs(b.X[axis]) * _size.X + Math.Abs(b.Y[axis]) * _size.Y + Math.Abs(b.Z[axis]) * _size.Z) / 2;

    // ---- moving it

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion m && (m.ButtonMask & (MouseButtonMask.Left | MouseButtonMask.Right)) != 0) { Turn(m.Relative.X * 0.42f, m.Relative.Y * 0.36f); AcceptEvent(); }
        else if (e is InputEventMouseButton { Pressed: true } b)
        {
            if (b.ButtonIndex == MouseButton.WheelUp) Zoom(1.12f); else if (b.ButtonIndex == MouseButton.WheelDown) Zoom(1 / 1.12f); else return;
            AcceptEvent();
        }
    }

    public override void _Process(double delta)
    {
        float dt = Math.Min((float)delta, 0.05f);
        var stick = Pad.Move;
        if (stick != default) Turn(stick.X * 170 * dt, stick.Y * 130 * dt);
        float k = 1 - MathF.Exp(-dt * 11);
        if (Math.Abs(_toYaw - _yaw) + Math.Abs(_toPitch - _pitch) > 0.02f || Math.Abs(_toZoom - _zoom) > 0.001f)
        {
            _yaw = Mathf.Lerp(_yaw, _toYaw, k); _pitch = Mathf.Lerp(_pitch, _toPitch, k); _zoom = Mathf.Lerp(_zoom, _toZoom, k);
            Place();
        }
        // Drawn only while something moves.
        _view.RenderTargetUpdateMode = _fresh > 0 ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        if (_fresh > 0) _fresh--;
    }
}
