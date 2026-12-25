using Godot;
using PCShop.Sim;

namespace PCShop.UI;

/// <summary>Colours, theme and small builders shared by all screens.</summary>
public static class Ui
{
    public static readonly Color Ink = new("0d1012"), Panel = new("14181b"), Raised = new("1c2226"), Hover = new("263036"), Line = new("2c363c"), Text = new("eef2f3"), Soft = new("9fadb3"), Faint = new("66747b"),
        Teal = new("1fc2af"), TealDark = new("0f6f66"), Coral = new("ff7a59"), Gold = new("ffc44d"), Good = new("4cd08a"), Bad = new("ff5d62"), Blue = new("5aa9ff"), Violet = new("a98bff");

    private static Theme? _theme;

    public static StyleBoxFlat Box(Color fill, float radius = 8, Color? border = null, int width = 1, float pad = 0, float padY = -1)
    {
        var b = new StyleBoxFlat { BgColor = fill, AntiAliasing = true, AntiAliasingSize = 0.8f };
        b.SetCornerRadiusAll((int)radius);
        if (border is { } c) { b.BorderColor = c; b.SetBorderWidthAll(width); }
        b.ContentMarginLeft = b.ContentMarginRight = pad;
        b.ContentMarginTop = b.ContentMarginBottom = padY < 0 ? pad : padY;
        return b;
    }

    public static Theme Theme
    {
        get
        {
            if (_theme != null) return _theme;
            var t = new Theme { DefaultFont = Fonts.Medium, DefaultFontSize = 17 };
            t.SetColor("font_color", "Label", Text);
            foreach (string type in new[] { "Button", "OptionButton", "MenuButton" })
            {
                t.SetStylebox("normal", type, Box(Raised, 8, Line, 1, 16, 9)); t.SetStylebox("hover", type, Box(Hover, 8, new Color("3d4a52"), 1, 16, 9)); t.SetStylebox("pressed", type, Box(new Color("101416"), 8, Teal, 1, 16, 9));
                t.SetStylebox("disabled", type, Box(new Color("161b1e"), 8, new Color("20272b"), 1, 16, 9)); t.SetStylebox("focus", type, new StyleBoxEmpty());
                t.SetColor("font_color", type, Text); t.SetColor("font_hover_color", type, Colors.White); t.SetColor("font_pressed_color", type, Teal); t.SetColor("font_disabled_color", type, Faint); t.SetColor("font_focus_color", type, Text);
                t.SetFont("font", type, Fonts.Bold); t.SetFontSize("font_size", type, 17);
            }
            t.SetStylebox("normal", "LineEdit", Box(Ink, 8, Line, 1, 12, 8)); t.SetStylebox("focus", "LineEdit", Box(new Color(0, 0, 0, 0), 8, Teal, 2, 12, 8)); t.SetColor("font_color", "LineEdit", Text); t.SetColor("font_placeholder_color", "LineEdit", Faint); t.SetColor("caret_color", "LineEdit", Teal); t.SetColor("selection_color", "LineEdit", TealDark);
            t.SetStylebox("panel", "PanelContainer", Box(Panel, 12, Line, 1, 18)); t.SetStylebox("panel", "PopupMenu", Box(Raised, 8, Line, 1, 8)); t.SetStylebox("hover", "PopupMenu", Box(TealDark, 6)); t.SetColor("font_color", "PopupMenu", Text); t.SetConstant("v_separation", "PopupMenu", 8);
            t.SetStylebox("panel", "TooltipPanel", Box(new Color("0a0d0f"), 8, new Color("3a464d"), 1, 12, 8)); t.SetColor("font_color", "TooltipLabel", Text); t.SetFontSize("font_size", "TooltipLabel", 16);
            foreach (string bar in new[] { "VScrollBar", "HScrollBar" })
            {
                t.SetStylebox("scroll", bar, Box(new Color(0, 0, 0, 0.18f), 4, null, 0, 4)); t.SetStylebox("grabber", bar, Box(new Color("3a464d"), 4, null, 0, 4)); t.SetStylebox("grabber_highlight", bar, Box(new Color("51626b"), 4, null, 0, 4)); t.SetStylebox("grabber_pressed", bar, Box(Teal, 4, null, 0, 4));
            }
            t.SetStylebox("slider", "HSlider", Box(new Color("2a3338"), 3, null, 0, 0, 3)); t.SetStylebox("grabber_area", "HSlider", Box(Teal, 3, null, 0, 0, 3)); t.SetStylebox("grabber_area_highlight", "HSlider", Box(Teal, 3, null, 0, 0, 3));
            t.SetIcon("grabber", "HSlider", Knob(20, Colors.White)); t.SetIcon("grabber_highlight", "HSlider", Knob(22, Colors.White)); t.SetIcon("grabber_disabled", "HSlider", Knob(18, Faint));
            t.SetStylebox("background", "ProgressBar", Box(new Color("263036"), 4)); t.SetStylebox("fill", "ProgressBar", Box(Teal, 4)); t.SetFontSize("font_size", "ProgressBar", 13);
            t.SetIcon("checked", "CheckButton", Switch(true)); t.SetIcon("unchecked", "CheckButton", Switch(false)); t.SetIcon("checked_disabled", "CheckButton", Switch(true, 0.4f)); t.SetIcon("unchecked_disabled", "CheckButton", Switch(false, 0.4f));
            foreach (string s in new[] { "normal", "hover", "pressed", "disabled", "focus", "hover_pressed" }) t.SetStylebox(s, "CheckButton", new StyleBoxEmpty());
            t.SetColor("font_color", "CheckButton", Text); t.SetColor("font_hover_color", "CheckButton", Colors.White); t.SetColor("font_pressed_color", "CheckButton", Text);
            t.SetConstant("separation", "HBoxContainer", 10); t.SetConstant("separation", "VBoxContainer", 10);
            t.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = Line, Thickness = 1 });
            return _theme = t;
        }
    }

    private static ImageTexture Svg(string svg, float scale = 2)
    {
        var i = new Image();
        i.LoadSvgFromString(svg, scale);
        var t = ImageTexture.CreateFromImage(i);
        t.SetSizeOverride(new Vector2I((int)(i.GetWidth() / scale), (int)(i.GetHeight() / scale)));
        return t;
    }
    private static Texture2D Knob(int d, Color c) => Svg($"<svg xmlns='http://www.w3.org/2000/svg' width='{d}' height='{d}'><circle cx='{d / 2f}' cy='{d / 2f}' r='{d / 2f - 2}' fill='#{c.ToHtml(false)}' stroke='#0d1012' stroke-width='1.5'/></svg>");
    private static Texture2D Switch(bool on, float alpha = 1) => Svg($"<svg xmlns='http://www.w3.org/2000/svg' width='46' height='26' opacity='{alpha.ToString(System.Globalization.CultureInfo.InvariantCulture)}'><rect x='1' y='1' width='44' height='24' rx='12' fill='#{(on ? Teal : new Color("39444a")).ToHtml(false)}'/><circle cx='{(on ? 33 : 13)}' cy='13' r='9' fill='#fff'/></svg>");

    // ---- builders

    public static Label Label(string text, int size = 17, Color? color = null, bool bold = false, bool wrap = false)
    {
        var l = Dress(new Label { Text = text, VerticalAlignment = VerticalAlignment.Center }, size, color, bold);
        if (wrap) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new Vector2(60, 0); }
        return l;
    }

    private static Label Dress(Label l, int size, Color? color, bool bold)
    {
        l.AddThemeFontSizeOverride("font_size", size);
        if (color is { } c) l.AddThemeColorOverride("font_color", c);
        if (bold) l.AddThemeFontOverride("font", Fonts.Bold);
        return l;
    }

    public static Label Label(Msg text, int size = 17, Color? color = null, bool bold = false, bool wrap = false) => Label(text.ToString(), size, color, bold, wrap);

    /// <summary>One line that ends in "…" when there is no room. The whole text then appears under the mouse.</summary>
    public static Label Line1(string text, int size = 17, Color? color = null, bool bold = false)
    {
        var l = Dress(new CutLabel { Text = text, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Pass }, size, color, bold);
        l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return l;
    }

    public static Label Line1(Msg text, int size = 17, Color? color = null, bool bold = false) => Line1(text.ToString(), size, color, bold);

    public static Button Button(Msg text, Action click, string kind = "", string? icon = null) => Button(text.ToString(), click, kind, icon);
    public static Button Button(string text, Action click, string kind = "", string? icon = null)
    {
        var b = new Button { Text = text, FocusMode = Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        if (kind == "main") b.AddToGroup("main"); // where the pointer of a controller starts
        if (kind == "main") Paint(b, new Color("17a392"), new Color("1fc2af"), Colors.White);
        else if (kind == "danger") Paint(b, new Color("7a2a30"), new Color("a5343c"), Colors.White);
        else if (kind == "warm") Paint(b, new Color("d95f40"), new Color("ff7a59"), Colors.White);
        else if (kind == "flat")
        {
            b.AddThemeStyleboxOverride("normal", Box(new Color(1, 1, 1, 0), 8, null, 0, 10, 6)); b.AddThemeStyleboxOverride("hover", Box(new Color(1, 1, 1, 0.07f), 8, null, 0, 10, 6)); b.AddThemeStyleboxOverride("pressed", Box(new Color(1, 1, 1, 0.12f), 8, null, 0, 10, 6)); b.AddThemeStyleboxOverride("disabled", Box(new Color(1, 1, 1, 0), 8, null, 0, 10, 6));
        }
        if (icon != null) { b.Icon = Icons.Get(icon); b.ExpandIcon = false; b.AddThemeConstantOverride("icon_max_width", 20); b.AddThemeConstantOverride("h_separation", 8); }
        b.Pressed += () => { Click?.Invoke(); click(); };
        return b;
    }

    /// <summary>Raised for every button press, for the click sound.</summary>
    public static Action? Click;

    private static void Paint(Button b, Color fill, Color hover, Color text)
    {
        b.AddThemeStyleboxOverride("normal", Box(fill, 8, null, 0, 18, 10)); b.AddThemeStyleboxOverride("hover", Box(hover, 8, null, 0, 18, 10)); b.AddThemeStyleboxOverride("pressed", Box(fill.Darkened(0.25f), 8, null, 0, 18, 10));
        b.AddThemeColorOverride("font_color", text); b.AddThemeColorOverride("font_hover_color", text); b.AddThemeColorOverride("font_pressed_color", text);
    }

    public static Button IconButton(string icon, Action click, string tip = "", int size = 20, Color? color = null)
    {
        var b = Button("", click, "flat", icon);
        b.TooltipText = tip;
        b.AddThemeConstantOverride("icon_max_width", size);
        b.CustomMinimumSize = new Vector2(size + 16, size + 14);
        if (color is { } c) foreach (string s in new[] { "icon_normal_color", "icon_hover_color", "icon_pressed_color" }) b.AddThemeColorOverride(s, s == "icon_normal_color" ? c : c.Lightened(0.25f));
        return b;
    }

    /// <summary>A text field whose keys can be heard.</summary>
    public static LineEdit Typed(LineEdit e) { e.TextChanged += _ => App.I.Sound.Play("key", null, -5); return e; }

    public static TextureRect Icon(string name, int size = 20, Color? color = null, bool filled = false) => new()
    {
        Texture = Icons.Get(name, filled), CustomMinimumSize = new Vector2(size, size), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SelfModulate = color ?? Text,
        MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
    };

    /// <summary>The picture of a product alone, for an element that is already there.</summary>
    public static Texture2D PhotoOf(string product) => GD.Load<Texture2D>($"res://Assets/Textures/Photos/{product}.webp");
    public static TextureRect Photo(string product, float size) => new()
    {
        Texture = PhotoOf(product), CustomMinimumSize = new Vector2(size, size), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
    };

    public static HBoxContainer Row(params Control?[] items) => Row(10, items);
    public static HBoxContainer Row(int gap, params Control?[] items)
    {
        var r = new HBoxContainer();
        r.AddThemeConstantOverride("separation", gap);
        foreach (var i in items) if (i != null) r.AddChild(i);
        return r;
    }

    public static VBoxContainer Col(params Control?[] items) => Col(10, items);
    public static VBoxContainer Col(int gap, params Control?[] items)
    {
        var c = new VBoxContainer();
        c.AddThemeConstantOverride("separation", gap);
        foreach (var i in items) if (i != null) c.AddChild(i);
        return c;
    }

    public static Control Gap(float w = 0, float h = 0) => new() { CustomMinimumSize = new Vector2(w, h), MouseFilter = Control.MouseFilterEnum.Ignore };
    public static Control Spring() => new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
    public static T Wide<T>(this T c, float ratio = 1) where T : Control { c.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; c.SizeFlagsStretchRatio = ratio; return c; }
    public static T Tall<T>(this T c) where T : Control { c.SizeFlagsVertical = Control.SizeFlags.ExpandFill; return c; }
    public static T Mid<T>(this T c) where T : Control { c.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; return c; }
    public static T Top<T>(this T c) where T : Control { c.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin; return c; }
    public static T Min<T>(this T c, float w, float h = 0) where T : Control { c.CustomMinimumSize = new Vector2(w, h); return c; }
    public static T Tip<T>(this T c, string text) where T : Control { c.TooltipText = text; if (c.MouseFilter == Control.MouseFilterEnum.Ignore) c.MouseFilter = Control.MouseFilterEnum.Pass; return c; }
    public static Label Right(this Label l) { l.HorizontalAlignment = HorizontalAlignment.Right; return l; }
    public static Label Centre(this Label l) { l.HorizontalAlignment = HorizontalAlignment.Center; return l; }

    public static PanelContainer Card(Control inside, float pad = 18, Color? fill = null, Color? border = null, float radius = 12)
    {
        var p = new PanelContainer();
        p.AddThemeStyleboxOverride("panel", Box(fill ?? Raised, radius, border ?? Line, 1, pad));
        p.AddChild(inside);
        return p;
    }

    public static MarginContainer Pad(Control inside, int left, int top = -1, int right = -1, int bottom = -1)
    {
        var m = new MarginContainer();
        if (top < 0) top = left;
        m.AddThemeConstantOverride("margin_left", left); m.AddThemeConstantOverride("margin_top", top); m.AddThemeConstantOverride("margin_right", right < 0 ? left : right); m.AddThemeConstantOverride("margin_bottom", bottom < 0 ? top : bottom);
        m.AddChild(inside);
        return m;
    }

    public static ScrollContainer Scroll(Control inside)
    {
        var s = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        inside.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        s.AddChild(inside);
        return s;
    }

    public static PanelContainer Chip(Msg text, Color color, int size = 14) => Chip(text.ToString(), color, size);
    /// <summary>A short coloured label such as "Level 4" or "Late".</summary>
    public static PanelContainer Chip(string text, Color color, int size = 14)
    {
        var p = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        p.AddThemeStyleboxOverride("panel", Box(new Color(color, 0.16f), 6, new Color(color, 0.45f), 1, 8, 2));
        p.AddChild(Label(text, size, color.Lightened(0.15f), true));
        return p;
    }

    public static ProgressBar Bar(double value, double max, Color color, float height = 8)
    {
        var b = new ProgressBar { MinValue = 0, MaxValue = Math.Max(max, 0.0001), Value = value, ShowPercentage = false, CustomMinimumSize = new Vector2(40, height), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        b.AddThemeStyleboxOverride("background", Box(new Color(1, 1, 1, 0.09f), height / 2)); b.AddThemeStyleboxOverride("fill", Box(color, height / 2));
        return b;
    }

    /// <summary>Five stars, partly filled.</summary>
    public static HBoxContainer Stars(double rating, int size = 16)
    {
        var r = Row(2);
        for (int i = 1; i <= 5; i++) r.AddChild(Icon("star", size, rating >= i - 0.25 ? Gold : rating >= i - 0.75 ? new Color(Gold, 0.55f) : new Color("48545a"), true));
        return r;
    }

    public static void Clear(Node n) { foreach (var c in n.GetChildren()) { n.RemoveChild(c); c.QueueFree(); } }
    /// <summary>A letter size at which a text fits into a width.</summary>
    public static int Shrink(string text, int size, float wide, bool bold = false) { float w = (bold ? Fonts.Bold : Fonts.Medium).GetMultilineStringSize(text, HorizontalAlignment.Left, -1, size).X; return w <= wide ? size : Math.Max(8, (int)(size * wide / w)); }
    /// <summary>How much smaller something has to be drawn to fit into this room: 1 when it fits as it is.</summary>
    public static float FitScale(Control c, Vector2 room) { var need = c.GetCombinedMinimumSize(); return Math.Clamp(Math.Min(room.X / Math.Max(1, need.X), room.Y / Math.Max(1, need.Y)), 0.55f, 1); }

    public static void Full(Control c, float margin = 0) { c.SetAnchorsPreset(Control.LayoutPreset.FullRect); c.OffsetLeft = c.OffsetTop = margin; c.OffsetRight = c.OffsetBottom = -margin; }
    public static void At(Control c, float ax, float ay, float x, float y, float w, float h)
    {
        c.AnchorLeft = c.AnchorRight = ax; c.AnchorTop = c.AnchorBottom = ay;
        c.OffsetLeft = x; c.OffsetTop = y; c.OffsetRight = x + w; c.OffsetBottom = y + h;
    }
}

/// <summary>A line that may be cut. Under the mouse it shows the whole text, but only when something is missing.</summary>
public partial class CutLabel : Label
{
    public bool Cut => GetThemeFont("font").GetStringSize(Text, HorizontalAlignment.Left, -1, GetThemeFontSize("font_size")).X > Size.X + 1;
    public override string _GetTooltip(Vector2 at) => TooltipText != "" ? TooltipText : Cut ? Text : "";
}
