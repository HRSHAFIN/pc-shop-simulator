using System.Text.Json;
using Godot;

namespace PCShop;

/// <summary>Everything a player can change in the settings screen. Stored in user://settings.json.</summary>
public sealed class Settings
{
    public string Preset { get; set; } = "High";
    // Picture
    public string Window { get; set; } = "Borderless";
    public bool VSync { get; set; } = true;
    public int FpsCap { get; set; }
    public float RenderScale { get; set; } = 1;
    public float Fov { get; set; } = 62;
    public float Brightness { get; set; } = 1;
    public string AntiAliasing { get; set; } = "SMAA";
    public int Shadows { get; set; } = 2;
    public bool AmbientOcclusion { get; set; } = true;
    public bool BounceLight { get; set; } = true;
    public bool Reflections { get; set; } = true;
    public bool Glow { get; set; } = true;
    public bool FullTextures { get; set; } = true;
    public int Crowd { get; set; } = 2;
    // Sound
    public float Master { get; set; } = 0.8f;
    public float Music { get; set; } = 0.45f;
    public float Effects { get; set; } = 0.8f;
    public float Ambience { get; set; } = 0.6f;
    // Play
    public float Sensitivity { get; set; } = 1;
    public float StickSpeed { get; set; } = 1;
    public bool InvertY { get; set; }
    public bool Rumble { get; set; } = true;
    public bool HeadBob { get; set; } = true;
    public bool Hints { get; set; } = true;
    public bool ChangeHelp { get; set; } = true;
    public float UiScale { get; set; } = 1;
    public string PlayerName { get; set; } = DefaultName;
    /// <summary>The name of a language file, without its ending.</summary>
    public string Language { get; set; } = "en";
    /// <summary>Amounts as ৳১,২৫০ instead of ৳1,250.</summary>
    public bool BengaliDigits { get; set; } = true;
    public Dictionary<string, string> Keys { get; set; } = [];

    /// <summary>True until the player or the game has chosen a picture quality for the first time.</summary>
    public bool Fresh;

    private const string File = "user://settings.json";
    public static readonly string[] Presets = ["Low", "Medium", "High", "Ultra"];
    /// <summary>What the player is called until they choose a name.</summary>
    public const string DefaultName = "Owner";
    /// <summary>A quality in words.</summary>
    public static string NameOf(string preset) => preset switch { "Low" => T("settings.low"), "Medium" => T("settings.medium"), "High" => T("settings.high"), "Ultra" => T("settings.ultra"), _ => preset };

    public static Settings Load()
    {
        if (!Godot.FileAccess.FileExists(File)) return new Settings { Fresh = true };
        try { return JsonSerializer.Deserialize<Settings>(Godot.FileAccess.GetFileAsString(File)) ?? new Settings(); }
        catch (JsonException e) { GD.PushWarning("Settings could not be read and were reset: " + e.Message); return new Settings(); }
    }

    public void Save()
    {
        Fresh = false;
        if (App.Unattended) return; // checks must not touch the player's settings
        using var f = Godot.FileAccess.Open(File, Godot.FileAccess.ModeFlags.Write);
        if (f == null) { GD.PushWarning("Settings could not be saved: " + Godot.FileAccess.GetOpenError()); return; }
        f.StoreString(JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }

    public void UsePreset(string p)
    {
        Preset = p;
        int q = Array.IndexOf(Presets, p);
        Shadows = q; AmbientOcclusion = q >= 1; BounceLight = q >= 2; Reflections = q >= 2; Glow = q >= 1; FullTextures = q >= 1; Crowd = Math.Min(q, 2);
        AntiAliasing = q switch { 0 => "FXAA", 1 => "SMAA", 2 => "SMAA", _ => "TAA + SMAA" };
        RenderScale = q == 0 ? 0.77f : 1;
    }

    /// <summary>
    /// Picks the quality for a graphics card that needs this many milliseconds for a picture at High. Low, Medium and Ultra cost about
    /// 0.27, 0.6 and 1.5 times as much; the aim is 60 pictures a second with some room for a fuller shop.
    /// </summary>
    public void Suit(double ms)
    {
        UsePreset(ms switch { <= 5 => "Ultra", <= 13 => "High", <= 22 => "Medium", _ => "Low" });
        if (ms > 55) RenderScale = 0.6f;
    }

    /// <summary>Raised after the picture settings were applied, for lights that set themselves up by them.</summary>
    public static event Action? Changed;

    /// <summary>
    /// How far a ceiling lamp reaches and how much stronger it is for that. Every point asks each lamp in reach for its light and shadow, and
    /// that is the dearest part of the picture: a shorter reach asks fewer lamps, and a little more strength gives back what is lost.
    /// </summary>
    public (float Reach, float Gain) Lamps => Shadows switch { <= 0 => (4.6f, 1.09f), 1 => (5.1f, 1.06f), 2 => (5.5f, 1.04f), _ => (6.5f, 1f) };

    /// <summary>Applies picture settings to the window and the 3D view.</summary>
    public void Apply(Viewport v, Godot.Environment? env)
    {
        if (!Args.Has("shots") && !Args.Has("keepwindow"))
        {
            DisplayServer.WindowSetMode(Window switch { "Fullscreen" => DisplayServer.WindowMode.ExclusiveFullscreen, "Borderless" => DisplayServer.WindowMode.Fullscreen, _ => DisplayServer.WindowMode.Windowed });
            DisplayServer.WindowSetVsyncMode(VSync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
            Engine.MaxFps = FpsCap;
        }
        if (v is Window w) w.ContentScaleFactor = Math.Clamp(UiScale, 0.8f, 1.3f);
        // The better enlarger also smooths edges over time, but it has a price of its own; the lowest quality uses the simple one.
        v.Scaling3DMode = RenderScale > 0.99f ? Viewport.Scaling3DModeEnum.Bilinear : Shadows <= 0 && Args.Get("fsr", "1") == "1" ? Viewport.Scaling3DModeEnum.Fsr : Viewport.Scaling3DModeEnum.Fsr2;
        v.Scaling3DScale = RenderScale;
        v.UseTaa = AntiAliasing.StartsWith("TAA") && RenderScale >= 0.99f;
        v.ScreenSpaceAA = AntiAliasing.Contains("SMAA") ? Viewport.ScreenSpaceAAEnum.Smaa : AntiAliasing == "FXAA" ? Viewport.ScreenSpaceAAEnum.Fxaa : Viewport.ScreenSpaceAAEnum.Disabled;
        v.Msaa3D = AntiAliasing == "MSAA" ? Viewport.Msaa.Msaa4X : Viewport.Msaa.Disabled;
        int s = Math.Clamp(Shadows, 0, 3);
        v.PositionalShadowAtlasSize = s switch { 0 => 2048, 1 => 4096, 2 => 6144, _ => 8192 };
        RenderingServer.DirectionalShadowAtlasSetSize(s switch { 0 => 2048, 1 => 2048, 2 => 4096, _ => 8192 }, true);
        var soft = s switch { 0 => RenderingServer.ShadowQuality.SoftVeryLow, 1 => RenderingServer.ShadowQuality.SoftLow, 2 => RenderingServer.ShadowQuality.SoftMedium, _ => RenderingServer.ShadowQuality.SoftHigh };
        RenderingServer.PositionalSoftShadowFilterSetQuality(soft);
        RenderingServer.DirectionalSoftShadowFilterSetQuality(s switch { 0 => RenderingServer.ShadowQuality.SoftLow, 1 => RenderingServer.ShadowQuality.SoftMedium, _ => RenderingServer.ShadowQuality.SoftHigh });
        v.MeshLodThreshold = s switch { 0 => 4, 1 => 2, 2 => 1, _ => 0.7f };
        Changed?.Invoke();
        if (env == null) return;
        env.SsaoEnabled = AmbientOcclusion; env.SsilEnabled = BounceLight; env.SsrEnabled = Reflections; env.GlowEnabled = Glow;
        env.AdjustmentBrightness = Brightness;
    }
}

/// <summary>Keyboard and mouse actions with their default keys. Players can change every key.</summary>
public static class Controls
{
    public static readonly (string Id, Key Key, MouseButton Mouse)[] All =
    [
        ("forward", Key.W, 0), ("back", Key.S, 0), ("left", Key.A, 0), ("right", Key.D, 0), ("run", Key.Shift, 0), ("crouch", Key.Ctrl, 0),
        ("use", Key.E, 0), ("take", Key.None, MouseButton.Left), ("alt", Key.None, MouseButton.Right), ("drop", Key.Q, 0), ("extra", Key.X, 0),
        ("rotate", Key.R, 0), ("computer", Key.Tab, 0), ("build", Key.B, 0), ("map", Key.F, 0), ("chat", Key.T, 0),
    ];

    /// <summary>What an action does, in words.</summary>
    public static string NameOf(string action) => action switch
    {
        "forward" => T("keys.forward"), "back" => T("keys.back"), "left" => T("keys.left"), "right" => T("keys.right"), "run" => T("keys.run"), "crouch" => T("keys.crouch"), "use" => T("keys.use"), "take" => T("keys.take"), "alt" => T("keys.alt"), "drop" => T("keys.drop"), "extra" => T("keys.extra"), "rotate" => T("keys.rotate"), "computer" => T("keys.computer"), "build" => T("keys.build"), "map" => T("keys.map"), "chat" => T("keys.chat"), _ => action,
    };

    public static void Setup(Settings s)
    {
        foreach (var (id, key, mouse) in All)
        {
            if (!InputMap.HasAction(id)) InputMap.AddAction(id);
            InputMap.ActionEraseEvents(id);
            string bound = s.Keys.GetValueOrDefault(id, "");
            if (bound.StartsWith("Mouse ") && int.TryParse(bound[6..], out int b)) InputMap.ActionAddEvent(id, new InputEventMouseButton { ButtonIndex = (MouseButton)b });
            else if (bound != "" && Enum.TryParse<Key>(bound, out var k)) InputMap.ActionAddEvent(id, new InputEventKey { PhysicalKeycode = k });
            else if (mouse != 0) InputMap.ActionAddEvent(id, new InputEventMouseButton { ButtonIndex = mouse });
            else InputMap.ActionAddEvent(id, new InputEventKey { PhysicalKeycode = key });
        }
    }

    /// <summary>What an action is bound to right now, as it is written in the settings.</summary>
    public static string Bound(Settings s, string action)
    {
        if (s.Keys.TryGetValue(action, out string? own) && own != "") return own;
        var (_, key, mouse) = Array.Find(All, a => a.Id == action);
        return mouse != 0 ? "Mouse " + (int)mouse : key.ToString();
    }

    /// <summary>The key for "next step" and the one that leads back, for labels on buttons.</summary>
    public static string Next => Pad.Active ? Pad.Word("Y") : T("keys.space");
    public static string Back => Pad.Active ? Pad.Word("B") : T("keys.esc");

    /// <summary>The key as printed on this keyboard, for prompts.</summary>
    public static string KeyName(string action)
    {
        foreach (var e in InputMap.ActionGetEvents(action))
        {
            if (e is InputEventMouseButton m) return m.ButtonIndex switch { MouseButton.Left => "LMB", MouseButton.Right => "RMB", MouseButton.Middle => "MMB", _ => T("keys.mouse", (int)m.ButtonIndex) };
            if (e is InputEventKey k) return OS.GetKeycodeString(DisplayServer.KeyboardGetKeycodeFromPhysical(k.PhysicalKeycode)) is { Length: > 0 } n ? n : k.PhysicalKeycode.ToString();
        }
        return "?";
    }
}
