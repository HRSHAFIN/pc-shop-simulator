using Godot;

namespace PCShop.View;

/// <summary>A delivery van: comes round the corner, stops in front of the shop, waits there and drives on.</summary>
public partial class Van : Node3D
{
    private const float From = -52, To = 52, Top = 7f, Brake = 2.2f;
    private float _stop, _time;
    private MeshInstance3D[] _blink = [];
    private AudioStreamPlayer3D? _engine;
    /// <summary>How far along its way it is; the shop's middle is near 0.</summary>
    public float Way { get; private set; }
    public float Speed { get; private set; }
    /// <summary>True as long as it has something to do at the shop.</summary>
    public bool Stay;
    public bool Standing => Visible && Stay && _stop - Way <= 0.06f;
    public float ToStop => _stop - Way;
    /// <summary>Seconds from the corner to the stop.</summary>
    public float Needs => (_stop - From) / Top + Top / (2 * Brake) + Top / 5f + 1.0f;
    /// <summary>Behind the van, where goods go in and out.</summary>
    public Vector3 Rear => new(_stop - 3.3f, 0, Outside.LaneZ);

    public static Van Make(float stop, Color? paint = null, string livery = "VanLivery")
    {
        var v = new Van { _stop = stop, Visible = false };
        var body = new MeshInstance3D { Mesh = Models.Get("Street/Van"), Layers = 1 | Outside.StreetLayer };
        v.AddChild(body);
        if (paint is { } c)
            for (int i = 0; i < body.Mesh.GetSurfaceCount(); i++)
            {
                string name = body.Mesh.SurfaceGetMaterial(i).ResourceName;
                if (name == "VanLivery") body.SetSurfaceOverrideMaterial(i, Mats.For(livery));
                else if (name == "VanPaint") { var m = (StandardMaterial3D)Mats.For("VanPaint").Duplicate(); m.AlbedoColor = c; body.SetSurfaceOverrideMaterial(i, m); }
            }
        var lamp = new SphereMesh { Radius = 0.045f, Height = 0.09f, RadialSegments = 12, Rings = 6, Material = Mats.Glow(new Color(1f, 0.55f, 0.08f), 5) };
        v._blink = [.. new[] { new Vector3(0.86f, 0.80f, 2.62f), new Vector3(-0.86f, 0.80f, 2.62f), new Vector3(0.90f, 1.10f, -2.70f), new Vector3(-0.90f, 1.10f, -2.70f) }.Select(at => { var m = new MeshInstance3D { Mesh = lamp, Position = at, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; v.AddChild(m); return m; })];
        return v;
    }

    public void Come() { Visible = true; Stay = true; Way = From; Speed = Top * 0.8f; }

    /// <summary>Place and direction on its way: round the corner, along the lane, and away round the other corner.</summary>
    private static (Vector3 At, float Yaw) Lane(float t)
    {
        const float corner = 32.5f, r = 6f, z = Outside.LaneZ;
        float side = Math.Sign(t), a = Math.Abs(t);
        if (a <= corner) return (new Vector3(t, 0, z), Mathf.Pi / 2);
        float arc = r * Mathf.Pi / 2;
        if (a <= corner + arc) { float g = (a - corner) / r; return (new Vector3(side * (corner + MathF.Sin(g) * r), 0, z - (1 - MathF.Cos(g)) * r), side > 0 ? Mathf.Pi / 2 + g : Mathf.Pi / 2 - g); }
        return (new Vector3(side * (corner + r), 0, z - r - (a - corner - arc)), side > 0 ? Mathf.Pi : 0);
    }

    /// <summary>Drives on for a moment. It waits for people in its way and keeps its distance from the other van.</summary>
    public void Drive(float dt, IEnumerable<Vector3> people, Van other)
    {
        if (!Visible) return;
        float left = (Stay ? _stop : To) - Way, want = Stay ? Math.Min(Top, MathF.Sqrt(Math.Max(0, 2 * Brake * (left - 0.05f)))) : Top;
        if (other.Visible && other.Way > Way) want = Math.Min(want, MathF.Sqrt(Math.Max(0, 2 * Brake * (other.Way - Way - 6.2f))));
        foreach (var p in people) if (p.X - Position.X is > 1.5f and < 6.5f && Math.Abs(p.Z - Position.Z) < 1.5f) { want = 0; break; }
        Speed = Mathf.MoveToward(Speed, want, dt * (want < Speed ? 6f : 2.4f));
        if (left > 0.04f) Way += Math.Min(left, Speed * dt);
        if (Stay && left <= 0.06f) Speed = 0;
        if (Way >= To - 0.1f) { Visible = false; Speed = 0; foreach (var b in _blink) b.Visible = false; Engine(); return; }
        (Position, float yaw) = Lane(Way);
        Rotation = new Vector3(0, yaw, 0);
        _time += dt;
        bool on = Stay && Way > _stop - 15 && _time % 0.9f < 0.45f;
        foreach (var b in _blink) if (b.Visible != on) b.Visible = on;
        Engine();
    }

    /// <summary>The engine idles while the van stands and gets louder and higher with its speed.</summary>
    private void Engine()
    {
        if (!Visible) { if (_engine is { Playing: true }) _engine.Stop(); return; }
        _engine ??= App.I.Sound.Attach("van", this, new Vector3(0, 0.8f, 1.6f));
        if (_engine == null) return;
        if (!_engine.Playing) _engine.Play();
        float f = Speed / Top;
        _engine.PitchScale = 0.92f + f * 0.75f;
        _engine.VolumeDb = App.I.Sound.Db("van") - App.I.Sound.Hush + (Standing ? -5 : Mathf.Lerp(-3, 1, f));
    }
}
