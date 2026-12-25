using Godot;
using PCShop.Sim;

namespace PCShop.UI;

/// <summary>A row in a list. Lights up under the mouse and can be clicked; buttons inside keep working.</summary>
public partial class ClickRow : PanelContainer
{
    private readonly Action? _click;
    private readonly StyleBoxFlat _plain, _hover;

    public ClickRow() : this(Ui.Gap()) { }
    public ClickRow(Control inside, Action? click = null, bool chosen = false, float pad = 8)
    {
        _click = click;
        _plain = Ui.Box(chosen ? new Color("17332f") : Ui.Raised, 8, chosen ? Ui.Teal : Ui.Line, 1, 12, pad);
        _hover = Ui.Box(chosen ? new Color("1a3b36") : Ui.Hover, 8, chosen ? Ui.Teal : new Color("3d4a52"), 1, 12, pad);
        AddThemeStyleboxOverride("panel", _plain);
        AddChild(inside);
        Calm(inside);
        if (click != null) MouseDefaultCursorShape = CursorShape.PointingHand;
    }

    /// <summary>Lets the mouse through to the row everywhere except on things that can be used.</summary>
    private static void Calm(Control c)
    {
        if (c is BaseButton or LineEdit or Godot.Range or Chart) return;
        if (c is CutLabel) c.MouseFilter = MouseFilterEnum.Pass;
        else if (c.TooltipText == "") c.MouseFilter = MouseFilterEnum.Ignore; else c.MouseFilter = MouseFilterEnum.Pass;
        foreach (var k in c.GetChildren().OfType<Control>()) Calm(k);
    }

    public override void _Notification(int what)
    {
        if (_click == null) return;
        if (what == NotificationMouseEnter) AddThemeStyleboxOverride("panel", _hover);
        else if (what == NotificationMouseExit) AddThemeStyleboxOverride("panel", _plain);
    }

    public override void _GuiInput(InputEvent e)
    {
        if (_click == null || e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
        AcceptEvent();
        Press();
    }

    /// <summary>Something happens when it is clicked.</summary>
    public bool Usable => _click != null;

    public void Press() { Ui.Click?.Invoke(); _click?.Invoke(); }
}

/// <summary>Builders for lists with columns.</summary>
public static class Table
{
    /// <summary>Puts cells side by side. A width of 0 takes the space that is left.</summary>
    public static HBoxContainer Cells(params (Control? C, float W)[] cells)
    {
        var r = Ui.Row(12);
        foreach (var (c, w) in cells)
        {
            var x = c ?? Ui.Gap();
            if (w == 0) x.Wide(); else { x.CustomMinimumSize = new Vector2(w, x.CustomMinimumSize.Y); x.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin; }
            if (x is not Chart) x.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            r.AddChild(x);
        }
        return r;
    }

    /// <summary>Column names above a list, in the same widths. Names that start with "&gt;" are aligned to the right.</summary>
    public static Control Heads(int right, params (string Text, float W)[] names)
        => Ui.Pad(Cells([.. names.Select(n => ((Control?)(n.Text.StartsWith('>') ? Ui.Label(n.Text[1..], 14, Ui.Faint).Right() : Ui.Label(n.Text, 14, Ui.Faint)), n.W))]), 13, 0, 13 + right, 0);

    public static Label Num(string text, Color? c = null, bool bold = false, int size = 17) => Ui.Label(text, size, c, bold).Right();
    public static Label Num(Taka amount, Color? c = null, bool bold = false, int size = 17) => Num(Money.Text(amount), c, bold, size);

    /// <summary>A value in the middle with buttons to lower and raise it.</summary>
    public static HBoxContainer Stepper(Label value, Action<int> step, string? less = null, string? more = null)
    {
        value.HorizontalAlignment = HorizontalAlignment.Center;
        return Ui.Row(2, Ui.IconButton("minus", () => step(-1), less ?? T("common.less"), 16), value, Ui.IconButton("plus", () => step(1), more ?? T("common.more"), 16));
    }
}
