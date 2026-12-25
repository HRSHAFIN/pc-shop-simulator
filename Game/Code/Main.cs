using Godot;

namespace PCShop;

/// <summary>Entry point. Builds everything in code.</summary>
public partial class Main : Node
{
    public override void _Ready()
    {
        if (Args.Has("calib")) { AddChild(new Dev.Calibration()); return; }
        AddChild(new App());
    }
}

/// <summary>Command line options after "--", such as --pilot=file. Used by the automated checks.</summary>
public static class Args
{
    private static readonly Dictionary<string, string> Values = OS.GetCmdlineUserArgs().Where(a => a.StartsWith("--"))
        .Select(a => a[2..].Split('=', 2)).ToDictionary(a => a[0], a => a.Length > 1 ? a[1] : "");
    public static bool Has(string key) => Values.ContainsKey(key);
    public static string Get(string key, string fallback = "") => Values.TryGetValue(key, out var v) ? v : fallback;
    public static float Num(string key, float fallback) => Values.TryGetValue(key, out var v) ? v.ToFloat() : fallback;
}
