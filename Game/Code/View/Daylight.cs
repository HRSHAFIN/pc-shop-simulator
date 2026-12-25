using Godot;

namespace PCShop.View;

/// <summary>Sun, sky and weather by the clock of the shop, and all the light that follows from them.</summary>
public partial class Daylight : Node3D
{
    /// <summary>One moment of a clear day. Colours are linear; Sky is how much light the sky gives, Dark how far the street lamps are on.</summary>
    private readonly record struct Moment(float Hour, Vector3 Zenith, Vector3 Horizon, Vector3 Sun, float Energy, float Sky, float Dark);
    private readonly record struct Air(float Cover, float Sun, float Grey, float Dim, float Haze, float Rain, float Wind, float Dark);

    private static readonly Moment[] Clear =
    [
        new(5.5f, new(0.020f, 0.030f, 0.075f), new(0.16f, 0.12f, 0.14f), new(1f, 0.42f, 0.20f), 0f, 0.06f, 1f),
        new(7.0f, new(0.10f, 0.19f, 0.42f), new(0.72f, 0.50f, 0.36f), new(1f, 0.60f, 0.34f), 1.4f, 0.55f, 0.25f),
        new(8.5f, new(0.115f, 0.255f, 0.60f), new(0.60f, 0.64f, 0.68f), new(1f, 0.82f, 0.62f), 2.7f, 0.88f, 0f),
        new(11f, new(0.10f, 0.255f, 0.66f), new(0.50f, 0.64f, 0.80f), new(1f, 0.94f, 0.85f), 3.4f, 1f, 0f),
        new(15f, new(0.10f, 0.25f, 0.65f), new(0.52f, 0.64f, 0.78f), new(1f, 0.92f, 0.80f), 3.4f, 1f, 0f),
        new(17.5f, new(0.115f, 0.235f, 0.53f), new(0.72f, 0.60f, 0.48f), new(1f, 0.74f, 0.46f), 2.9f, 0.86f, 0f),
        new(19f, new(0.095f, 0.145f, 0.33f), new(0.84f, 0.50f, 0.33f), new(1f, 0.52f, 0.26f), 2.0f, 0.52f, 0.35f),
        new(20f, new(0.045f, 0.066f, 0.17f), new(0.40f, 0.245f, 0.235f), new(1f, 0.36f, 0.18f), 0.2f, 0.22f, 0.90f),
        new(20.8f, new(0.016f, 0.024f, 0.064f), new(0.105f, 0.080f, 0.125f), new(1f, 0.32f, 0.18f), 0f, 0.07f, 1f),
        new(22f, new(0.008f, 0.012f, 0.030f), new(0.030f, 0.034f, 0.062f), new(1f, 0.3f, 0.2f), 0f, 0.03f, 1f),
        new(26f, new(0.008f, 0.012f, 0.030f), new(0.030f, 0.034f, 0.062f), new(1f, 0.3f, 0.2f), 0f, 0.03f, 1f),
    ];

    private static Air Of(string weather) => weather switch
    {
        "cloud" => new(0.62f, 0.30f, 0.50f, 0.95f, 0.06f, 0f, 0.35f, 0f),
        "rain" => new(0.95f, 0.03f, 0.92f, 0.60f, 0.40f, 0.75f, 0.35f, 0.40f),
        "storm" => new(1f, 0f, 1f, 0.34f, 0.55f, 1f, 1f, 0.80f),
        "snow" => new(0.93f, 0.05f, 0.95f, 0.92f, 0.55f, 0.85f, 0.25f, 0.20f),
        _ => new(0.10f, 1f, 0f, 1f, 0f, 0f, 0.2f, 0f),
    };

    /// <summary>Shows this hour instead of the real one, for checks.</summary>
    public float? Force;
    public const float Bright = 1.75f;
    private const double Round = 12500; // seconds after which the clouds are back where they were
    private DirectionalLight3D _sun = null!;
    private ShaderMaterial _sky = null!;
    private Godot.Environment? _env;
    private Air _air = Of("sun");
    private float _wet, _snow, _flash;
    private double _seconds, _sinceSky = 9, _bolt = 6;
    private int _day = -1;
    private readonly RandomNumberGenerator _rng = new();

    public float Hour { get; private set; } = 9;
    /// <summary>0 in daylight, 1 at night: street lamps, windows and signs follow it.</summary>
    public float Dark { get; private set; }
    public float Rain => _air.Rain;
    public bool Snowing { get; private set; }
    /// <summary>Brightness of the sky, for anything that wants to know how much light there is outside.</summary>
    public float Strength { get; private set; } = 1;
    /// <summary>Colour of falling rain and snow.</summary>
    public Vector3 Drops { get; private set; }

    public override void _Ready()
    {
        _env = App.I?.Env;
        _sky = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/sky.gdshader") };
        _sky.SetShaderParameter("noise", Mats.Tex("Screens/street_noise.png"));
        if (_env != null)
        {
            _env.Sky = new Sky { SkyMaterial = _sky, ProcessMode = Sky.ProcessModeEnum.Incremental, RadianceSize = Sky.RadianceSizeEnum.Size256 };
            _env.FogMode = Godot.Environment.FogModeEnum.Depth;
            _env.FogDepthBegin = 14; _env.FogDepthEnd = 95; _env.FogDepthCurve = 1.0f; _env.FogSkyAffect = 0;
        }
        AddChild(_sun = new DirectionalLight3D
        {
            ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, DirectionalShadowMaxDistance = 62, DirectionalShadowSplit1 = 0.07f, DirectionalShadowSplit2 = 0.2f, DirectionalShadowSplit3 = 0.48f,
            DirectionalShadowBlendSplits = true, DirectionalShadowFadeStart = 0.9f, ShadowBias = 0.05f, ShadowNormalBias = 1.4f, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly,
        });
        Tune();
    }

    /// <summary>How wet the street is, from 0 to 1. It dries slowly after the rain.</summary>
    public float Wet => _wet;

    public override void _EnterTree() => Settings.Changed += Tune;
    public override void _ExitTree() => Settings.Changed -= Tune;

    /// <summary>The lowest quality draws the shadows of the sun in two steps instead of four and not as far.</summary>
    private void Tune()
    {
        if (_sun is null) return; // the settings may change before this is set up
        bool low = App.I?.Settings.Shadows <= 0;
        _sun.DirectionalShadowMode = low ? DirectionalLight3D.ShadowMode.Parallel2Splits : DirectionalLight3D.ShadowMode.Parallel4Splits;
        _sun.DirectionalShadowMaxDistance = low ? 40 : 62; _sun.DirectionalShadowSplit1 = low ? 0.22f : 0.07f; _sun.DirectionalShadowBlendSplits = !low;
        // No LightAngularDistance: the engine works out the width of the edge from the distance to the start of the shadow map, and houses
        // beyond that start get an endless edge. A low sun then shines through them. The blur keeps the edge about as wide in every quality.
        _sun.ShadowBlur = App.I?.Settings.Shadows switch { <= 1 => 1, 2 => 1.5f, _ => 2.5f };
    }

    private static Vector3 Mix(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
    private static Color Srgb(Vector3 v) { float m = Math.Max(Math.Max(v.X, v.Y), Math.Max(v.Z, 1e-4f)); return new Color(v.X / m, v.Y / m, v.Z / m).LinearToSrgb(); }

    private static Moment At(float hour)
    {
        int i = 0;
        while (i < Clear.Length - 2 && Clear[i + 1].Hour <= hour) i++;
        var (a, b) = (Clear[i], Clear[i + 1]);
        float t = Math.Clamp((hour - a.Hour) / (b.Hour - a.Hour), 0, 1);
        return new Moment(hour, Mix(a.Zenith, b.Zenith, t), Mix(a.Horizon, b.Horizon, t), Mix(a.Sun, b.Sun, t), Mathf.Lerp(a.Energy, b.Energy, t), Mathf.Lerp(a.Sky, b.Sky, t), Mathf.Lerp(a.Dark, b.Dark, t));
    }

    private static readonly (float Hour, float Side)[] Way = [(5, 170), (9, 131), (13, 88), (15, 60), (17, 34), (19, 8), (21, -16), (26, -60)];

    /// <summary>Where the sun stands. The shop looks west: in the morning the houses opposite are lit, in the late afternoon the sun shines into the shop and sets behind the roofs.</summary>
    public static Vector3 SunAt(float hour)
    {
        int i = 0;
        while (i < Way.Length - 2 && Way[i + 1].Hour <= hour) i++;
        float up = Mathf.DegToRad(57f) * MathF.Sin(MathF.PI * (hour - 5.6f) / 14.8f), side = Mathf.DegToRad(Mathf.Lerp(Way[i].Side, Way[i + 1].Side, Math.Clamp((hour - Way[i].Hour) / (Way[i + 1].Hour - Way[i].Hour), 0, 1)));
        return new Vector3(MathF.Sin(side) * MathF.Cos(up), MathF.Sin(up), MathF.Cos(side) * MathF.Cos(up)).Normalized();
    }

    /// <summary>Moves on to the given time and weather. A new day starts at once, everything else changes slowly.</summary>
    public void Frame(float hour, int day, string weather, double delta)
    {
        float dt = (float)delta;
        bool jump = day != _day || Math.Abs(hour - Hour) > 0.4f;
        _day = day;
        Hour = jump ? hour : Mathf.MoveToward(Hour, hour, dt * 0.05f);
        var want = Of(weather);
        float k = jump ? 1 : 1 - MathF.Exp(-dt * 0.5f);
        float L(float a, float b) => a + (b - a) * k;
        _air = new Air(L(_air.Cover, want.Cover), L(_air.Sun, want.Sun), L(_air.Grey, want.Grey), L(_air.Dim, want.Dim), L(_air.Haze, want.Haze), L(_air.Rain, want.Rain), L(_air.Wind, want.Wind), L(_air.Dark, want.Dark));
        Snowing = weather == "snow";
        bool raining = weather is "rain" or "storm";
        _wet = jump ? raining ? 1 : 0 : Mathf.MoveToward(_wet, raining ? 1 : 0, dt * (raining ? 0.05f : 0.008f));
        _snow = jump ? Snowing ? 1 : 0 : Mathf.MoveToward(_snow, Snowing ? 1 : 0, dt * 0.03f);
        Lightning(weather == "storm", dt);

        if (Force is { } f) Hour = f;
        var m = At(Hour);
        // Daylight is much stronger than lamps; the eye makes up for it outside, see Outside.Eye.
        float bright = Mathf.Lerp(Bright, 1, m.Dark);
        m = m with { Zenith = m.Zenith * bright, Horizon = m.Horizon * bright, Energy = m.Energy * bright };
        float lum = m.Horizon.Dot(new Vector3(0.21f, 0.70f, 0.09f)) * 0.55f + m.Zenith.Dot(new Vector3(0.21f, 0.70f, 0.09f)) * 0.75f;
        var grey = new Vector3(0.94f, 0.99f, 1.07f) * lum;
        var zenith = Mix(m.Zenith, grey * 0.92f, _air.Grey) * _air.Dim;
        var horizon = Mix(m.Horizon, grey * 1.18f, _air.Grey) * _air.Dim;
        Dark = Math.Max(m.Dark, _air.Dark * (1 - m.Dark) + m.Dark);
        Strength = m.Sky * _air.Dim * (1 - 0.12f * _air.Grey);
        Drops = horizon * (Snowing ? 1.15f : 0.95f) + new Vector3(0.10f, 0.095f, 0.09f) * Dark;

        // Sun, or the moon once it is dark.
        var dir = SunAt(Hour);
        float energy = m.Energy * _air.Sun * Mathf.SmoothStep(-0.01f, 0.09f, dir.Y);
        var colour = m.Sun;
        if (energy < 0.012f && m.Dark > 0.9f) { dir = new Vector3(-0.34f, 0.60f, 0.72f).Normalized(); energy = 0.055f * _air.Sun; colour = new Vector3(0.55f, 0.70f, 1f); }
        if (_flash > 0.01f) { dir = new Vector3(0.35f, 0.75f, 0.55f).Normalized(); energy = _flash * 2.4f; colour = new Vector3(0.75f, 0.83f, 1f); }
        _sun.Visible = energy > 0.004f;
        if (_sun.Visible) { _sun.LightEnergy = energy; _sun.LightColor = Srgb(colour); _sun.GlobalBasis = Basis.LookingAt(-dir, Vector3.Up); }

        _seconds = (_seconds + delta) % Round;
        RenderingServer.GlobalShaderParameterSet(Names.Of("street"), new Vector4((float)_seconds, _wet, _snow, Dark));
        RenderingServer.GlobalShaderParameterSet(Names.Of("street2"), new Vector4(_air.Rain, Hour, _air.Wind, _flash));
        var tone = Mix(horizon, zenith, 0.45f);
        float top = Math.Max(tone.X, Math.Max(tone.Y, tone.Z)) + 1e-4f;
        var tint = Mix(tone / top, Vector3.One, 0.45f);
        float bounce = energy * Math.Max(0, dir.Z) * Math.Max(0, dir.Y) * 0.10f; // sun on the pavement shines back in
        RenderingServer.GlobalShaderParameterSet(Names.Of("skylight"), new Color(tint.X, tint.Y, tint.Z).LinearToSrgb() with { A = Strength * 1.2f + bounce + _flash * 0.8f });

        // The sky lights everything, so its picture is only computed again now and then.
        _sinceSky += delta;
        if (!jump && _sinceSky < 0.7 && _flash < 0.01f) return;
        _sinceSky = 0;
        _sky.SetShaderParameter(Names.Of("zenith"), zenith);
        _sky.SetShaderParameter(Names.Of("horizon"), horizon);
        _sky.SetShaderParameter(Names.Of("horizon_away"), Mix(Mix(zenith, horizon, 0.42f), horizon, _air.Grey) * 1.08f);
        _sky.SetShaderParameter(Names.Of("ground"), horizon * 0.30f);
        _sky.SetShaderParameter(Names.Of("sun_dir"), SunAt(Hour));
        _sky.SetShaderParameter(Names.Of("sun_colour"), m.Sun * (0.5f + 0.8f * Math.Min(1.4f, m.Energy)) * Math.Min(1, m.Energy * 4));
        _sky.SetShaderParameter(Names.Of("cover"), _air.Cover);
        _sky.SetShaderParameter(Names.Of("cloud_light"), Mix(horizon * 0.65f + m.Sun * Math.Min(1.9f, m.Energy * 0.33f), grey * 1.35f * _air.Dim, _air.Grey));
        _sky.SetShaderParameter(Names.Of("cloud_dark"), Mix(Mix(zenith, horizon, 0.6f) * 0.82f, grey * 0.70f * _air.Dim, _air.Grey));
        _sky.SetShaderParameter(Names.Of("stars"), Mathf.SmoothStep(0.85f, 1f, m.Dark) * (1 - _air.Grey));
        _sky.SetShaderParameter(Names.Of("flash"), _flash);
        if (_env == null) return;
        _env.FogEnabled = _air.Haze > 0.02f;
        _env.FogDensity = _air.Haze;
        _env.FogLightColor = Srgb(horizon);
        _env.FogLightEnergy = Math.Max(horizon.X, Math.Max(horizon.Y, horizon.Z));
    }

    /// <summary>Two or three quick flashes, then thunder a moment later.</summary>
    private void Lightning(bool storm, float dt)
    {
        _bolt -= dt;
        if (!storm && _bolt < 0) { _flash = 0; _bolt = 4; return; }
        float t = -(float)_bolt;
        _flash = t < 0 ? 0 : t < 0.07f ? 1 : t < 0.15f ? 0.1f : t < 0.24f ? 0.75f : t < 0.55f ? 0.75f * (0.55f - t) / 0.31f : 0;
        if (t < 0.6f) return;
        _bolt = 7 + _rng.Randf() * 16;
        float wait = 0.4f + _rng.Randf() * 2.2f;
        GetTree().CreateTimer(wait).Timeout += () => App.I?.Sound.Play("thunder", null, -wait * 3);
    }
}
