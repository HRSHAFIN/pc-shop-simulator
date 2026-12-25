using Godot;

namespace PCShop;

/// <summary>The engine knows actions and shader values by name. Every name is made once and kept: thousands of new ones a minute would
/// make the memory clean-up stop the game for a moment.</summary>
public static class Names
{
    private static readonly Dictionary<string, StringName> Known = [];
    public static StringName Of(string name) => Known.TryGetValue(name, out var n) ? n : Known[name] = name;

    public static bool Held(string action) => Input.IsActionPressed(Of(action));
    public static bool Tapped(string action) => Input.IsActionJustPressed(Of(action));
    /// <summary>Where the walking keys or the stick of a controller point; sticks also give less than full speed.</summary>
    public static Vector2 Direction() { var keys = Input.GetVector(Of("left"), Of("right"), Of("forward"), Of("back")); return Pad.Move.LengthSquared() > keys.LengthSquared() ? Pad.Move : keys; }
}
