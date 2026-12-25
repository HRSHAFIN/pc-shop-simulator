using Godot;

namespace PCShop.UI;

/// <summary>All settings on tabs. Changes work at once and are saved when the page is closed.</summary>
public partial class SettingsPage : VBoxContainer, IPaged
{
    private static Settings S => App.I.Settings;
    private static string _tab = "picture";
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

    private static (string Id, string Name)[] Tabs => [("picture", T("settings.picture")), ("sound", T("settings.sound")), ("play", T("settings.play")), ("controls", T("settings.controls"))];
    public void Leaf(int by) { var all = Tabs; _tab = all[(Array.FindIndex(all, t => t.Id == _tab) + by + all.Length) % all.Length].Id; Ui.Click?.Invoke(); Fill(); }

    private void Fill()
    {
        Ui.Clear(_tabs); Ui.Clear(_body);
        foreach (var (tab, name) in Tabs)
        {
            var b = Ui.Button(name, () => { _tab = tab; Fill(); }, "flat");
            if (tab == _tab) b.AddToGroup("start");
            if (tab == _tab) b.AddThemeStyleboxOverride("normal", Ui.Box(new Color(Ui.Teal, 0.18f), 8, Ui.Teal, 1, 14, 7));
            _tabs.AddChild(b);
        }
        switch (_tab) { case "picture": Picture(); break; case "sound": Sounds(); break; case "play": Play(); break; default: Keys(); break; }
    }

    // ---- rows

    private void Line(string name, Control c, string tip = "")
    {
        var l = Ui.Label(name, 17).Wide(); if (tip != "") l.Tip(tip);
        _body.AddChild(Ui.Row(16, l, c).Min(0, 38));
    }

    private void Choice<T>(string name, (T Value, string Text)[] options, T now, Action<T> set, string tip = "")
    {
        var row = Ui.Row(4);
        foreach (var (value, text) in options)
        {
            var b = Ui.Button(text, () => { set(value); Apply(); Fill(); });
            b.AddThemeFontSizeOverride("font_size", 15);
            if (EqualityComparer<T>.Default.Equals(value, now)) b.AddThemeStyleboxOverride("normal", Ui.Box(new Color("17332f"), 8, Ui.Teal, 2, 14, 7));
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
        Choice(T("settings.quality"), [.. Settings.Presets.Select(p => (p, Settings.NameOf(p)))], S.Preset, p => S.UsePreset(p), T("settings.sets-everything-below-to-values"));
        Choice(T("settings.window"), [("Fullscreen", T("settings.fullscreen")), ("Borderless", T("settings.borderless")), ("Window", T("settings.windowed"))], S.Window, v => S.Window = v);
        Choice(T("settings.size-of-texts-and-windows"), [(0.88f, T("settings.size-small")), (1, T("settings.size-normal")), (1.12f, T("settings.size-large")), (1.25f, T("settings.size-largest"))], S.UiScale switch { < 0.95f => 0.88f, < 1.05f => 1, < 1.18f => 1.12f, _ => 1.25f }, v => S.UiScale = v);
        Switch(T("settings.vertical-sync"), S.VSync, v => S.VSync = v, T("settings.prevents-torn-pictures"));
        Choice(T("settings.frame-limit"), [(0, T("settings.off")), .. new[] { 60, 90, 120, 144 }.Select(n => (n, n.ToString()))], S.FpsCap, v => S.FpsCap = v);
        Slide(T("settings.field-of-view"), S.Fov, 50, 95, 1, v => $"{v:0}°", v => S.Fov = v);
        Slide(T("settings.brightness"), S.Brightness, 0.7f, 1.4f, 0.02f, Percent, v => S.Brightness = v);
        void Own() { S.Preset = "Own"; }
        Slide(T("settings.picture-detail"), S.RenderScale, 0.5f, 1, 0.01f, Percent, v => { S.RenderScale = v; Own(); }, true, T("settings.lower-values-are-drawn-smaller"));
        Choice(T("settings.smooth-edges"), [("Off", T("settings.off")), .. new[] { "FXAA", "SMAA", "TAA + SMAA", "MSAA" }.Select(n => (n, n))], S.AntiAliasing, v => { S.AntiAliasing = v; Own(); });
        Choice(T("settings.shadows"), [.. Settings.Presets.Select((p, i) => (i, Settings.NameOf(p)))], Math.Clamp(S.Shadows, 0, 3), v => { S.Shadows = v; Own(); });
        Switch(T("settings.contact-shadows"), S.AmbientOcclusion, v => { S.AmbientOcclusion = v; Own(); }, T("settings.darkens-corners-and-gaps"));
        Switch(T("settings.bounced-light"), S.BounceLight, v => { S.BounceLight = v; Own(); });
        Switch(T("settings.reflections"), S.Reflections, v => { S.Reflections = v; Own(); });
        Switch(T("settings.glow"), S.Glow, v => { S.Glow = v; Own(); });
        Choice(T("settings.boxes-and-labels"), [(false, T("settings.half")), (true, T("settings.full"))], S.FullTextures, v => { S.FullTextures = v; Own(); }, T("settings.sharpness-of-printed-boxes-works"));
        Choice(T("settings.people-in-the-street"), [(0, T("settings.few")), (1, T("settings.some")), (2, T("settings.many"))], Math.Clamp(S.Crowd, 0, 2), v => { S.Crowd = v; Own(); });
    }

    private void Sounds()
    {
        void Volume(string name, float now, Action<float> set) => Slide(name, now, 0, 1, 0.01f, Percent, v => { set(v); App.I.Sound.Apply(S); }, false);
        Volume(T("settings.everything"), S.Master, v => S.Master = v); Volume(T("settings.music"), S.Music, v => S.Music = v); Volume(T("settings.effects"), S.Effects, v => S.Effects = v); Volume(T("settings.surroundings"), S.Ambience, v => S.Ambience = v);
    }

    private void Play()
    {
        var name = Ui.Typed(new LineEdit { Text = S.PlayerName, MaxLength = 18, CustomMinimumSize = new Vector2(270, 38) });
        name.TextChanged += t => S.PlayerName = t.Trim() == "" ? Settings.DefaultName : t.Trim();
        Line(T("settings.your-name"), name, T("settings.friends-see-it-when-you"));
        Slide(T("settings.mouse-speed"), S.Sensitivity, 0.2f, 3, 0.05f, Percent, v => S.Sensitivity = v, false);
        Slide(T("settings.stick-speed"), S.StickSpeed, 0.3f, 2.5f, 0.05f, Percent, v => S.StickSpeed = v, false, T("settings.how-fast-you-turn-with"));
        Switch(T("settings.up-looks-down"), S.InvertY, v => S.InvertY = v, T("settings.mouse-and-stick-work-the"));
        Switch(T("settings.controller-trembles"), S.Rumble, v => { S.Rumble = v; Pad.Rumble(0.4f, 0.2f, 0.15f); });
        Switch(T("settings.head-movement"), S.HeadBob, v => S.HeadBob = v, T("settings.the-view-moves-slightly-while"));
        Switch(T("settings.key-hints"), S.Hints, v => { S.Hints = v; App.I.Game?.Hud?.ShowKeys(); });
        Choice(T("settings.digits-of-amounts"), [(true, new Sim.Taka(125_000).Write(true)), (false, new Sim.Taka(125_000).Write(false))], S.BengaliDigits, v => { if (S.BengaliDigits == v) return; S.BengaliDigits = v; Callable.From(App.I.Reword).CallDeferred(); });
        if (Languages.All() is { Count: > 1 } all) Choice(T("settings.language"), [.. all], S.Language, v => { if (S.Language == v) return; S.Language = v; Callable.From(App.I.Reword).CallDeferred(); });
        Switch(T("settings.help-with-change"), S.ChangeHelp, v => S.ChangeHelp = v, T("settings.shows-how-much-change-is"));
    }

    private void Keys()
    {
        _body.AddChild(Ui.Row(16, Ui.Label(T("settings.click-a-key-to-change"), 15, Ui.Soft).Wide(), Ui.Label(T("settings.controller"), 15, Ui.Soft).Centre().Min(80)));
        Control Caps(params string[] all) { var r = Ui.Row(5); r.Alignment = BoxContainer.AlignmentMode.Center; r.CustomMinimumSize = new Vector2(80, 0); foreach (string c in all) if (c != "") r.AddChild(new PadCap(c)); return r; }
        foreach (var (id, _, _) in Controls.All)
        {
            var b = Ui.Button(Controls.KeyName(id) switch { "LMB" => T("settings.left-mouse-button"), "RMB" => T("settings.right-mouse-button"), "MMB" => T("settings.middle-mouse-button"), var k => k }, () => { }).Min(210);
            string action = id;
            b.Pressed += () => { if (_waitButton != null) Fill(); _waiting = action; _waitButton = b; b.Text = T("settings.press-a-key"); };
            Line(Controls.NameOf(id), Ui.Row(16, b, Caps(Pad.For(id))));
        }
        _body.AddChild(Ui.Row(Ui.Spring(), Ui.Button(T("settings.back-to-standard-keys"), () => { S.Keys.Clear(); Controls.Setup(S); Fill(); })));
        _body.AddChild(Ui.Label(T("settings.controller-in-windows-at-the"), 17, null, true));
        foreach (var (what, caps) in new (string, string[])[]
        {
            (T("settings.move-the-pointer"), ["L"]), (T("settings.jump-to-the-next-button"), ["Up", "Left"]), (T("settings.press-type-into-a-field"), ["A"]), (T("common.back"), ["B"]), (T("common.next-step"), ["Y"]), (T("settings.take-a-part-out-turn"), ["X"]),
            (T("settings.scroll-look-around"), ["R"]), (T("settings.turn-pages"), ["LB", "RB"]), (T("settings.further-away-closer"), ["LT", "RT"]),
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
            foreach (var (id, _, _) in Controls.All) if (id != _waiting && Controls.Bound(S, id) == bound) S.Keys[id] = had;
            S.Keys[_waiting] = bound;
            Controls.Setup(S);
            App.I.Game?.Hud?.ShowKeys();
        }
        _waiting = null; _waitButton = null;
        GetViewport().SetInputAsHandled();
        Fill();
    }
}
