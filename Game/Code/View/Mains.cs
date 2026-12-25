using Godot;

namespace PCShop.View;

/// <summary>
/// Everything in the shop that hangs on the main switch: lamps, shelf strips, signs and screens follow one number, 1 with power and 0 without.
/// When the power goes the lamps flicker and die; when it comes back they start with a stutter.
/// </summary>
public static class Mains
{
    public static float Level { get; private set; } = 1;
    /// <summary>0 on a normal evening, 1 while a gaming evening runs: the lamps go down and the shelf strips take on colours.</summary>
    public static float Party { get; private set; }
    /// <summary>Raised whenever one of the two has changed.</summary>
    public static event Action? Changed;
    public static bool Dead => Level < 0.3f;
    private static bool _on = true;
    private static float _t = 9;
    private static double _hue;

    /// <summary>Goes to a state at once, for a shop that has just been opened.</summary>
    public static void Set(bool on, bool party) { _on = on; _t = 9; Apply(on ? 1 : 0, party ? 1 : 0); }

    public static void Frame(bool on, bool party, double delta)
    {
        if (on != _on) { _on = on; _t = 0; }
        float level = Level;
        if (_t < 2) { _t += (float)delta; level = on ? Start(_t) : Stop(_t); }
        float show = Mathf.MoveToward(Party, party ? 1 : 0, (float)delta * 0.5f);
        if (show > 0) Colour(show, delta);
        else if (Party > 0) RenderingServer.GlobalShaderParameterSet(Names.Of("shelf_party"), new Vector4(0, 0, 0, 0));
        Apply(level, show);
    }

    private static float Stop(float t) => t < 0.05f ? 0.35f : t < 0.11f ? 0.95f : t < 0.19f ? 0.12f : t < 0.25f ? 0.5f : 0;
    private static float Start(float t) => t < 0.12f ? 0 : t < 0.18f ? 0.55f : t < 0.36f ? 0.04f : t < 0.43f ? 0.8f : t < 0.55f ? 0.22f : 1;

    private static void Apply(float level, float party)
    {
        if (level == Level && party == Party) return;
        Level = level; Party = party;
        Mats.Power(level);
        Changed?.Invoke();
    }

    /// <summary>The strips drift through magenta, violet and blue; neighbouring shelves are never quite the same.</summary>
    private static void Colour(float show, double delta)
    {
        _hue = (_hue + delta * 0.11) % 1000;
        RenderingServer.GlobalShaderParameterSet(Names.Of("shelf_party"), new Vector4((float)_hue, 0, 0, show));
    }
}
