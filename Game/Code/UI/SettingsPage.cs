using Godot;

namespace PCShop.UI;

/// <summary>All settings on tabs. Changes work at once and are saved when the page is closed.</summary>
public partial class SettingsPage : VBoxContainer, IPaged
{
    private static Settings S => App.I.Settings;
    private static string _tab = "Picture";
    private VBoxContainer _body = null!;
    private HBoxContainer _tabs = null!;
    private string? _waiting;
    private Button? _waitButton;

    public override void _Ready()
    {
        S.Fresh = false;
        AddThemeConstantOverride("separation", 14);
        AddChild(_tabs = Ui.Row(6));
        _body = Ui.Col(9);
        AddChild(Ui.Scroll(Ui.Pad(_body, 0, 0, 14, 0)));
        Fill();
    }

    public override void _ExitTree() => S.Save();

    private static void Apply() => S.Apply(App.I.GetViewport(), App.I.Env);

    private static readonly string[] Tabs = ["Picture", "Sound", "Play", "Controls"];
    public void Leaf(int by) { _tab = Tabs[(Array.IndexOf(Tabs, _tab) + by + Tabs.Length) % Tabs.Length]; Ui.Click?.Invoke(); Fill(); }

    private void Fill()
    {
        Ui.Clear(_tabs); Ui.Clear(_body);
        foreach (string t in Tabs)
        {
            string tab = t;
            var b = Ui.Button(t, () => { _tab = tab; Fill(); }, "flat");
            if (t == _tab) b.AddToGroup("start");
            if (t == _tab) b.AddThemeStyleboxOverride("normal", Ui.Box(new Color(Ui.Teal, 0.18f), 8, Ui.Teal, 1, 14, 7));
            _tabs.AddChild(b);
        }
        switch (_tab) { case "Picture": Picture(); break; case "Sound": Sounds(); break; case "Play": Play(); break; default: Keys(); break; }
    }

    // ---- rows

    private void Line(string name, Control c, string tip = "")
    {
        var l = Ui.Label(name, 17).Wide(); if (tip != "") l.Tip(tip);
        _body.AddChild(Ui.Row(16, l, c).Min(0, 38));
    }

    private void Choice(string name, string[] options, string now, Action<string> set, string tip = "")
    {
        var row = Ui.Row(4);
        foreach (string o in options)
        {
            var b = Ui.Button(o, () => { set(o); Apply(); Fill(); });
            b.AddThemeFontSizeOverride("font_size", 15);
            if (o == now) b.AddThemeStyleboxOverride("normal", Ui.Box(new Color("17332f"), 8, Ui.Teal, 2, 14, 7));
            row.AddChild(b);
        }
        Line(name, row, tip);
    }

    private void Slide(string name, float now, float from, float to, float step, Func<float, string> text, Action<float> set, bool apply = true, string tip = "")
    {
        var value = Ui.Label(text(now), 16, Ui.Soft).Right().Min(74);
        var s = new HSlider { MinValue = from, MaxValue = to, Step = step, Value = now, CustomMinimumSize = new Vector2(270, 26), SizeFlagsVertical = SizeFlags.ShrinkCenter, FocusMode = FocusModeEnum.None };
        s.ValueChanged += v => { set((float)v); value.Text = text((float)v); if (apply) Apply(); };
        Line(name, Ui.Row(10, s, value), tip);
    }

    private void Switch(string name, bool now, Action<bool> set, string tip = "")
    {
        var c = new CheckButton { ButtonPressed = now, FocusMode = FocusModeEnum.None };
        c.Toggled += v => { Ui.Click?.Invoke(); set(v); Apply(); };
        Line(name, c, tip);
    }

    private static string Percent(float v) => $"{Math.Round(v * 100)} %";

    // ---- tabs

    private void Picture()
    {
        Choice("Quality", Settings.Presets, S.Preset, p => S.UsePreset(p), "Sets everything below to values that fit together");
        Choice("Window", ["Fullscreen", "Borderless", "Window"], S.Window, v => S.Window = v);
        Choice("Size of texts and windows", ["Small", "Normal", "Large", "Very large"], S.UiScale switch { < 0.95f => "Small", < 1.05f => "Normal", < 1.18f => "Large", _ => "Very large" }, v => S.UiScale = v switch { "Small" => 0.88f, "Normal" => 1, "Large" => 1.12f, _ => 1.25f });
        Switch("Vertical sync", S.VSync, v => S.VSync = v, "Prevents torn pictures");
        Choice("Frame limit", ["Off", "60", "90", "120", "144"], S.FpsCap == 0 ? "Off" : S.FpsCap.ToString(), v => S.FpsCap = v == "Off" ? 0 : int.Parse(v));
        Slide("Field of view", S.Fov, 50, 95, 1, v => $"{v:0}°", v => S.Fov = v);
        Slide("Brightness", S.Brightness, 0.7f, 1.4f, 0.02f, Percent, v => S.Brightness = v);
        void Own() { S.Preset = "Own"; }
        Slide("Picture detail", S.RenderScale, 0.5f, 1, 0.01f, Percent, v => { S.RenderScale = v; Own(); }, true, "Lower values are drawn smaller and enlarged again. Faster, a little softer.");
        Choice("Smooth edges", ["Off", "FXAA", "SMAA", "TAA + SMAA", "MSAA"], S.AntiAliasing, v => { S.AntiAliasing = v; Own(); });
        Choice("Shadows", ["Low", "Medium", "High", "Ultra"], new[] { "Low", "Medium", "High", "Ultra" }[Math.Clamp(S.Shadows, 0, 3)], v => { S.Shadows = Array.IndexOf(["Low", "Medium", "High", "Ultra"], v); Own(); });
        Switch("Contact shadows", S.AmbientOcclusion, v => { S.AmbientOcclusion = v; Own(); }, "Darkens corners and gaps");
        Switch("Bounced light", S.BounceLight, v => { S.BounceLight = v; Own(); });
        Switch("Reflections", S.Reflections, v => { S.Reflections = v; Own(); });
        Switch("Glow", S.Glow, v => { S.Glow = v; Own(); });
        Choice("Boxes and labels", ["Half", "Full"], S.FullTextures ? "Full" : "Half", v => { S.FullTextures = v == "Full"; Own(); }, "Sharpness of printed boxes. Works from the next start.");
        Choice("People in the street", ["Few", "Some", "Many"], new[] { "Few", "Some", "Many" }[Math.Clamp(S.Crowd, 0, 2)], v => { S.Crowd = Array.IndexOf(["Few", "Some", "Many"], v); Own(); });
    }

    private void Sounds()
    {
        void Volume(string name, float now, Action<float> set) => Slide(name, now, 0, 1, 0.01f, Percent, v => { set(v); App.I.Sound.Apply(S); }, false);
        Volume("Everything", S.Master, v => S.Master = v); Volume("Music", S.Music, v => S.Music = v); Volume("Effects", S.Effects, v => S.Effects = v); Volume("Surroundings", S.Ambience, v => S.Ambience = v);
    }

    private void Play()
    {
        var name = Ui.Typed(new LineEdit { Text = S.PlayerName, MaxLength = 18, CustomMinimumSize = new Vector2(270, 38) });
        name.TextChanged += t => S.PlayerName = t.Trim() == "" ? "Owner" : t.Trim();
        Line("Your name", name, "Friends see it when you play together");
        Slide("Mouse speed", S.Sensitivity, 0.2f, 3, 0.05f, Percent, v => S.Sensitivity = v, false);
        Slide("Stick speed", S.StickSpeed, 0.3f, 2.5f, 0.05f, Percent, v => S.StickSpeed = v, false, "How fast you turn with a controller");
        Switch("Up looks down", S.InvertY, v => S.InvertY = v, "Mouse and stick work the other way round");
        Switch("Controller trembles", S.Rumble, v => { S.Rumble = v; Pad.Rumble(0.4f, 0.2f, 0.15f); });
        Switch("Head movement", S.HeadBob, v => S.HeadBob = v, "The view moves slightly while walking");
        Switch("Key hints", S.Hints, v => { S.Hints = v; App.I.Game?.Hud?.ShowKeys(); });
        Switch("Help with change", S.ChangeHelp, v => S.ChangeHelp = v, "Shows how much change is due and can count it for you");
    }

    private void Keys()
    {
        _body.AddChild(Ui.Row(16, Ui.Label("Click a key to change it. Escape cancels.", 15, Ui.Soft).Wide(), Ui.Label("Controller", 15, Ui.Soft).Centre().Min(80)));
        Control Caps(params string[] all) { var r = Ui.Row(5); r.Alignment = BoxContainer.AlignmentMode.Center; r.CustomMinimumSize = new Vector2(80, 0); foreach (string c in all) if (c != "") r.AddChild(new PadCap(c)); return r; }
        foreach (var (id, text, _, _) in Controls.All)
        {
            var b = Ui.Button(Controls.KeyName(id) switch { "LMB" => "Left mouse button", "RMB" => "Right mouse button", "MMB" => "Middle mouse button", var k => k }, () => { }).Min(210);
            string action = id;
            b.Pressed += () => { if (_waitButton != null) Fill(); _waiting = action; _waitButton = b; b.Text = "Press a key…"; };
            Line(text, Ui.Row(16, b, Caps(Pad.For(id))));
        }
        _body.AddChild(Ui.Row(Ui.Spring(), Ui.Button("Back to standard keys", () => { S.Keys.Clear(); Controls.Setup(S); Fill(); })));
        _body.AddChild(Ui.Label("Controller in windows, at the till and at the workbench", 17, null, true));
        foreach (var (what, caps) in new (string, string[])[]
        {
            ("Move the pointer", ["L"]), ("Jump to the next button, move a slider", ["Up", "Left"]), ("Press, type into a field", ["A"]), ("Back", ["B"]), ("Next step", ["Y"]), ("Take a part out, turn furniture", ["X"]),
            ("Scroll, look around", ["R"]), ("Turn pages", ["LB", "RB"]), ("Further away, closer", ["LT", "RT"]),
        }) Line(what, Caps(caps));
    }

    public override void _Input(InputEvent e)
    {
        if (_waiting == null) return;
        string? bound = null;
        if (e is InputEventKey { Pressed: true } k) bound = k.PhysicalKeycode == Key.Escape ? "" : k.PhysicalKeycode.ToString();
        else if (e is InputEventMouseButton { Pressed: true } m && m.ButtonIndex is not (MouseButton.WheelUp or MouseButton.WheelDown)) bound = "Mouse " + (int)m.ButtonIndex;
        if (bound == null) return;
        if (bound != "")
        {
            // A key can only do one thing: the action that had it before gets the old key of this one.
            string had = Controls.Bound(S, _waiting);
            foreach (var (id, _, _, _) in Controls.All) if (id != _waiting && Controls.Bound(S, id) == bound) S.Keys[id] = had;
            S.Keys[_waiting] = bound;
            Controls.Setup(S);
            App.I.Game?.Hud?.ShowKeys();
        }
        _waiting = null; _waitButton = null;
        GetViewport().SetInputAsHandled();
        Fill();
    }
}
