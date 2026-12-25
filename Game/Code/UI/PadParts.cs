using Godot;

namespace PCShop.UI;

/// <summary>The pointer a controller moves: a ring that closes around what can be pressed.</summary>
public partial class PadPointer : Control
{
    private float _on, _press;

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public void Set(bool grip, bool pressed, float dt)
    {
        float on = Mathf.MoveToward(_on, grip ? 1 : 0, dt * 9), press = Mathf.MoveToward(_press, pressed ? 1 : 0, dt * 12);
        if (on == _on && press == _press) return;
        (_on, _press) = (on, press);
        QueueRedraw();
    }

    public override void _Draw()
    {
        float r = 15 - 4 * _on - 3 * _press;
        var c = Colors.White.Lerp(Ui.Teal, _on);
        DrawCircle(Vector2.Zero, r + 1.5f, new Color(0, 0, 0, 0.16f), true, -1, true);
        DrawArc(Vector2.Zero, r, 0, Mathf.Tau, 40, new Color(0, 0, 0, 0.55f), 5, true);
        DrawArc(Vector2.Zero, r, 0, Mathf.Tau, 40, c, 2.6f, true);
        DrawCircle(Vector2.Zero, 3.4f, new Color(0, 0, 0, 0.6f), true, -1, true);
        DrawCircle(Vector2.Zero, 2.4f, Colors.White, true, -1, true);
    }
}

/// <summary>A button as it looks on the controller in the player's hands.</summary>
public partial class PadCap(string button, float size = 26) : Control
{
    private static readonly Color Light = new("eef2f3"), Dark = new("171d20");
    private bool Wide => button is "LB" or "RB" or "LT" or "RT" or "Back" or "Start";

    public PadCap() : this("A") { }

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(Wide ? size * 1.42f : size, size);
        SizeFlagsVertical = SizeFlags.ShrinkCenter; SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        var mid = CustomMinimumSize / 2;
        float r = size / 2 - 0.5f;
        switch (button)
        {
            case "A" or "B" or "X" or "Y": Face(mid, r); break;
            case "LB" or "RB" or "LT" or "RT":
                float h = size * 0.80f;
                var box = Ui.Box(Light, 0, new Color("a9b5bb"));
                int top = (int)(h * (button[1] == 'T' ? 0.52f : 0.42f)), low = (int)(h * 0.2f);
                (box.CornerRadiusTopLeft, box.CornerRadiusTopRight, box.CornerRadiusBottomLeft, box.CornerRadiusBottomRight) = button[0] == 'L' ? (top, low, low, low) : (low, top, low, low);
                box.BorderWidthBottom = 3;
                DrawStyleBox(box, new Rect2(0, mid.Y - h / 2, CustomMinimumSize.X, h));
                Word(Pad.Short(button), mid + new Vector2(0, -0.5f), size * 0.56f, Dark);
                break;
            case "Back" or "Start": Middle(mid); break;
            case "L" or "R" or "L3" or "R3":
                DrawCircle(mid, r, new Color(Light, 0.28f), true, -1, true);
                DrawArc(mid, r - 0.8f, 0, Mathf.Tau, 40, Light, 1.6f, true);
                DrawCircle(mid, r * 0.68f, Light, true, -1, true);
                Word(button[..1], mid, size * 0.52f, Dark);
                if (button.Length > 1) DrawColoredPolygon([mid + new Vector2(-r * 0.36f, r * 0.80f), mid + new Vector2(r * 0.36f, r * 0.80f), mid + new Vector2(0, r * 1.16f)], Ui.Teal);
                break;
            default: Cross(mid, r); break;
        }
    }

    private void Word(string text, Vector2 mid, float high, Color c)
    {
        int s = (int)MathF.Round(high);
        var f = Fonts.Bold;
        DrawString(f, new Vector2(mid.X - f.GetStringSize(text, HorizontalAlignment.Left, -1, s).X / 2, mid.Y + (f.GetAscent(s) - f.GetDescent(s)) / 2 - s * 0.045f), text, HorizontalAlignment.Left, -1, s, c);
    }

    private void Face(Vector2 mid, float r)
    {
        if (Pad.Kind != Pad.Family.Sony)
        {
            var fill = Pad.Kind == Pad.Family.Nintendo ? Light : button switch { "A" => new Color("77c74c"), "B" => new Color("f0655c"), "X" => new Color("58a6f2"), _ => new Color("f6c343") };
            DrawCircle(mid, r, fill, true, -1, true);
            DrawArc(mid, r - 0.8f, 0, Mathf.Tau, 40, new Color(1, 1, 1, 0.35f), 1.2f, true);
            Word(Pad.Word(button), mid, size * 0.66f, Dark);
            return;
        }
        DrawCircle(mid, r, new Color("20272c"), true, -1, true);
        DrawArc(mid, r - 0.8f, 0, Mathf.Tau, 40, new Color(1, 1, 1, 0.55f), 1.3f, true);
        float a = r * 0.44f, w = size * 0.095f;
        switch (button)
        {
            case "A": var blue = new Color("8fb7ee"); DrawLine(mid + new Vector2(-a, -a), mid + new Vector2(a, a), blue, w, true); DrawLine(mid + new Vector2(a, -a), mid + new Vector2(-a, a), blue, w, true); break;
            case "B": DrawArc(mid, a * 1.12f, 0, Mathf.Tau, 32, new Color("f2726f"), w, true); break;
            case "X": Path(new Color("e19bd0"), w, new(-a, -a), new(a, -a), new(a, a), new(-a, a)); break;
            default: Path(new Color("6fd3b4"), w, new(0, -a * 1.18f), new(a * 1.12f, a * 0.78f), new(-a * 1.12f, a * 0.78f)); break;
        }
        void Path(Color c, float width, params Vector2[] p) => DrawPolyline([.. p.Append(p[0]).Append(p[1]).Select(v => mid + v)], c, width, true);
    }

    /// <summary>The two small buttons in the middle; every maker draws something else on them.</summary>
    private void Middle(Vector2 mid)
    {
        float h = size * 0.66f, w = size * 1.12f, u = size * 0.12f;
        DrawStyleBox(Ui.Box(Light, h / 2, new Color("a9b5bb")), new Rect2(mid - new Vector2(w, h) / 2, new Vector2(w, h)));
        if (Pad.Kind == Pad.Family.Nintendo) { DrawLine(mid - new Vector2(u * 1.6f, 0), mid + new Vector2(u * 1.6f, 0), Dark, 2.2f); if (button == "Start") DrawLine(mid - new Vector2(0, u * 1.6f), mid + new Vector2(0, u * 1.6f), Dark, 2.2f); }
        else if (button == "Start") for (int i = -1; i <= 1; i++) DrawLine(mid + new Vector2(-u * 1.7f, i * u * 1.15f), mid + new Vector2(u * 1.7f, i * u * 1.15f), Dark, 1.7f);
        else if (Pad.Kind == Pad.Family.Sony) foreach (float x in new[] { -1.5f, 0, 1.5f }) DrawLine(mid + new Vector2(x * u, u * 0.9f), mid + new Vector2(x * u * 1.5f, -u * 1.1f), Dark, 1.7f, true);
        else { DrawRect(new Rect2(mid + new Vector2(-u * 1.7f, -u * 1.5f), new Vector2(u * 2.3f, u * 1.8f)), Dark, false, 1.5f); DrawRect(new Rect2(mid + new Vector2(-u * 0.6f, -u * 0.4f), new Vector2(u * 2.3f, u * 1.8f)), Light); DrawRect(new Rect2(mid + new Vector2(-u * 0.6f, -u * 0.4f), new Vector2(u * 2.3f, u * 1.8f)), Dark, false, 1.5f); }
    }

    /// <summary>The arrow buttons, with the one that is meant in colour.</summary>
    private void Cross(Vector2 mid, float r)
    {
        float t = r * 0.38f;
        var to = button switch { "Up" => Vector2.Up, "Down" => Vector2.Down, "Left" => Vector2.Left, "Right" => Vector2.Right, _ => Vector2.Zero };
        var rest = to == Vector2.Zero ? Light : new Color("8a979d");
        DrawStyleBox(Ui.Box(rest, 3), new Rect2(mid.X - t, mid.Y - r, 2 * t, 2 * r));
        DrawStyleBox(Ui.Box(rest, 3), new Rect2(mid.X - r, mid.Y - t, 2 * r, 2 * t));
        if (to == Vector2.Zero) return;
        // The arm that is meant is white and carries an arrow.
        var tip = mid + to * r * 0.62f; var half = new Vector2(to.X == 0 ? t + 1 : r * 0.42f, to.X == 0 ? r * 0.42f : t + 1);
        DrawStyleBox(Ui.Box(Colors.White, 3), new Rect2(tip - half, half * 2));
        var side = new Vector2(-to.Y, to.X);
        DrawColoredPolygon([mid + to * r * 0.92f, mid + to * r * 0.42f + side * t * 0.86f, mid + to * r * 0.42f - side * t * 0.86f], new Color("0b7d70"));
    }
}

/// <summary>A keyboard on the screen, for typing with a controller.</summary>
public partial class ScreenKeys(LineEdit edit, Action<string> press, Action done) : PanelContainer
{
    public LineEdit Field => edit;
    private bool _big;
    private VBoxContainer _rows = null!;
    /// <summary>Fields for prices and counts only need digits.</summary>
    private bool Digits => edit.HasMeta("digits");

    public override void _Ready()
    {
        Theme = Ui.Theme;
        var style = Ui.Box(new Color(Ui.Panel, 0.98f), 16, Ui.Line, 1, 18, 16);
        style.ShadowColor = new Color(0, 0, 0, 0.5f); style.ShadowSize = 26;
        AddThemeStyleboxOverride("panel", style);
        AddChild(_rows = Ui.Col(8));
        _big = edit.Text == "";
        edit.TextChanged += Written;
        Fill();
        // Below the field, or above it when there is no room.
        var room = GetViewport().GetVisibleRect().Size; var at = edit.GetGlobalRect(); var size = GetCombinedMinimumSize();
        float y = at.End.Y + 14 + size.Y < room.Y - 10 ? at.End.Y + 14 : Math.Max(at.Position.Y - 14 - size.Y, 10);
        Position = new Vector2(Math.Clamp(at.GetCenter().X - size.X / 2, 12, room.X - size.X - 12), y);
    }

    public override void _ExitTree() { if (IsInstanceValid(edit)) edit.TextChanged -= Written; }

    /// <summary>The first letter of a word is large, the rest small.</summary>
    private void Written(string t) { if (_big && t.Length > 0 && t[^1] != ' ') Shift(); }

    public void Shift() { if (Digits) return; _big = !_big; Fill(); }

    private void Fill()
    {
        Ui.Clear(_rows);
        Button Key(string text, Action act, float w = 50, string kind = "") { var b = Ui.Button(text, act, kind); b.CustomMinimumSize = new Vector2(w, 46); b.AddThemeFontSizeOverride("font_size", 20); return b; }
        Button Letter(string s) => Key(s, () => press(s));
        void Line(string letters, float inset = 0) { var r = Ui.Row(6); if (inset > 0) r.AddChild(Ui.Gap(inset)); foreach (char c in letters) r.AddChild(Letter(c.ToString())); _rows.AddChild(r); }
        if (Digits)
        {
            foreach (string s in new[] { "789", "456", "123" }) Line(s);
            _rows.AddChild(Ui.Row(6, Letter("0"), Letter("."), Key(T("pad.del"), () => press("Delete"))));
            _rows.AddChild(Key(T("pad.done"), () => press("Done"), 162, "main"));
        }
        else
        {
            Line("1234567890");
            foreach (var (row, inset) in new[] { ("qwertyuiop", 0f), ("asdfghjkl", 24f), ("zxcvbnm,.-", 0f) }) Line(_big ? row.ToUpperInvariant() : row, inset);
            _rows.AddChild(Ui.Row(6, Key(_big ? "abc" : "ABC", Shift, 78), Letter("'"), Letter("&"), Letter("!"), Key(T("pad.space"), () => press(" "), 140), Key(T("pad.delete"), () => press("Delete"), 84), Key(T("pad.done"), () => press("Done"), 90, "main")));
        }
        var help = Ui.Row(8, new PadCap("X", 20), Ui.Label(T("pad.delete"), 14, Ui.Soft), new PadCap("B", 20), Ui.Label(T("pad.close"), 14, Ui.Soft));
        if (!Digits) { help.AddChild(new PadCap("Y", 20)); help.AddChild(Ui.Label(T("pad.space"), 14, Ui.Soft)); help.AddChild(new PadCap("LB", 20)); help.AddChild(Ui.Label(T("pad.capitals"), 14, Ui.Soft)); }
        _rows.AddChild(help);
    }

    /// <summary>Escape on a real keyboard closes it as well.</summary>
    public override void _UnhandledInput(InputEvent e) { if (e is InputEventKey { Pressed: true, Keycode: Key.Escape }) { GetViewport().SetInputAsHandled(); done(); } }
}
