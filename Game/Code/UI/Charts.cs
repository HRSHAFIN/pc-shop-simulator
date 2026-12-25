using Godot;

namespace PCShop.UI;

/// <summary>Shared look of all charts: thin marks, quiet axes, values on hover.</summary>
public abstract partial class Chart : Control
{
    public static readonly Color Up = new("17a392"), Down = new("e0623f"), Grid = new("2c363c");
    protected int Over = -1;
    protected const float Low = 24, High = 14;
    /// <summary>Room for the longest amount beside the axis. Known once the chart has been drawn.</summary>
    protected float LeftPad = 58;
    /// <summary>All that is written in it, for checks.</summary>
    public readonly List<string> Written = [];
    public Func<double, string> Money = v => PCShop.Money.Text(Sim.Taka.Of(v));

    protected Chart() { MouseFilter = MouseFilterEnum.Pass; TextureFilter = TextureFilterEnum.LinearWithMipmaps; }
    protected abstract int IndexAt(float x);
    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseMotion m && IndexAt(m.Position.X) is var i && i != Over) { Over = i; QueueRedraw(); } }
    public override void _Notification(int what) { if (what == NotificationMouseExit) { Over = -1; QueueRedraw(); } }

    /// <summary>A round number near a quarter of the range.</summary>
    protected static double Step(double range)
    {
        double raw = Math.Max(range, 1e-6) / 3, p = Math.Pow(10, Math.Floor(Math.Log10(raw))), m = raw / p;
        return (m < 1.5 ? 1 : m < 3.5 ? 2 : m < 7.5 ? 5 : 10) * p;
    }

    /// <summary>The amounts at the axis, and the room they need.</summary>
    protected List<double> Axis(double lo, double hi)
    {
        double step = Step(hi - lo);
        var at = new List<double>();
        for (double v = Math.Ceiling(lo / step) * step; v <= hi + step * 0.01; v += step) at.Add(v);
        LeftPad = at.Count == 0 ? 12 : at.Max(v => Fonts.Medium.GetStringSize(Money(v), HorizontalAlignment.Left, -1, 14).X) + 14;
        return at;
    }

    protected void Words(string t, float x, float y, HorizontalAlignment how, float w, int size = 14, Color? c = null, bool bold = false) { Written.Add(t); DrawString(bold ? Fonts.Bold : Fonts.Medium, new Vector2(x, y), t, how, w, size, c ?? Ui.Soft); }
}

/// <summary>One value per day as a line, with optional reference lines such as "Your price".</summary>
public partial class LineChart : Chart
{
    public IReadOnlyList<double> Values = [];
    public List<(string Name, double Value)> Marks = [];
    /// <summary>What the point at an index is called, for example "3 days ago".</summary>
    public Func<int, string> Label = _ => "";
    public bool Small;

    private Rect2 Area => Small ? new Rect2(4, 5, Size.X - 12, Size.Y - 10) : new Rect2(LeftPad, High, Size.X - LeftPad - 14, Size.Y - High - Low);
    protected override int IndexAt(float x) => Values.Count < 2 ? -1 : Math.Clamp((int)Math.Round((x - Area.Position.X) / Area.Size.X * (Values.Count - 1)), 0, Values.Count - 1);
    public override string _GetTooltip(Vector2 at) => IndexAt(at.X) is >= 0 and var i ? $"{Label(i)}\n{Money(Values[i])}" + string.Concat(Marks.Select(m => $"\n{m.Name}: {Money(m.Value)}")) : "";

    public override void _Draw()
    {
        Written.Clear();
        if (Values.Count < 2) return;
        double lo = Values.Concat(Marks.Select(m => m.Value)).Min(), hi = Values.Concat(Marks.Select(m => m.Value)).Max();
        double pad = Math.Max((hi - lo) * 0.12, hi * 0.01); lo -= pad; hi += pad;
        var axis = Small ? [] : Axis(lo, hi);
        var a = Area;
        float Y(double v) => a.End.Y - (float)((v - lo) / (hi - lo)) * a.Size.Y;
        float X(int i) => a.Position.X + a.Size.X * i / (Values.Count - 1);
        if (!Small)
        {
            foreach (double v in axis) { DrawLine(new Vector2(a.Position.X, Y(v)), new Vector2(a.End.X, Y(v)), Grid, 1); Words(Money(v), 0, Y(v) + 5, HorizontalAlignment.Right, LeftPad - 8); }
            Words(Label(0), a.Position.X, Size.Y - 5, HorizontalAlignment.Left, 160); Words(Label(Values.Count - 1), a.End.X - 160, Size.Y - 5, HorizontalAlignment.Right, 160);
        }
        var line = Values.Select((v, i) => new Vector2(X(i), Y(v))).ToArray();
        var c = Small ? Values[^1] >= Values[0] ? Up : Down : Up;
        if (a.End.Y - line.Max(p => p.Y) > 0.5f || line.Max(p => p.Y) - line.Min(p => p.Y) > 1) DrawColoredPolygon([.. line, new Vector2(line[^1].X, a.End.Y), new Vector2(line[0].X, a.End.Y)], new Color(c, 0.10f));
        DrawPolyline(line, c, 2, true);
        float last = -100;
        foreach (var (name, v) in Marks.OrderBy(m => Y(m.Value)))
        {
            float y = Y(v);
            for (float x = a.Position.X; x < a.End.X; x += 10) DrawLine(new Vector2(x, y), new Vector2(Math.Min(x + 6, a.End.X), y), Ui.Soft, 1.5f);
            float ty = Math.Max(y - 5, last + 17); last = ty;
            Words($"{name} {Money(v)}", a.Position.X + 6, ty, HorizontalAlignment.Left, 300, 14, Ui.Text);
        }
        int at = Over >= 0 ? Over : Values.Count - 1;
        if (Over >= 0) DrawLine(new Vector2(X(at), a.Position.Y), new Vector2(X(at), a.End.Y), new Color(Ui.Soft, 0.5f), 1);
        DrawCircle(line[at], Small ? 4.5f : 6.5f, Ui.Raised, true, -1, true); DrawCircle(line[at], Small ? 3 : 4.5f, c, true, -1, true);
    }
}

/// <summary>One column per day. Values below zero hang down in a second colour.</summary>
public partial class ColumnChart : Chart
{
    public IReadOnlyList<double> Values = [];
    public Func<int, string> Label = _ => "";
    public Func<int, string> Short = _ => "";

    private Rect2 Area => new(LeftPad, High + 8, Size.X - LeftPad - 6, Size.Y - High - Low - 8);
    protected override int IndexAt(float x) => Values.Count == 0 || x < LeftPad ? -1 : Math.Clamp((int)((x - Area.Position.X) / Area.Size.X * Values.Count), 0, Values.Count - 1);
    public override string _GetTooltip(Vector2 at) => IndexAt(at.X) is >= 0 and var i ? $"{Label(i)}\n{Money(Values[i])}" : "";

    public override void _Draw()
    {
        Written.Clear();
        if (Values.Count == 0) { Words(T("ui.nothing-to-show-yet-come"), LeftPad, Size.Y / 2, HorizontalAlignment.Left, -1, 16); return; }
        double lo = Math.Min(0, Values.Min()), hi = Math.Max(0, Values.Max()); if (hi - lo < 1) hi = lo + 1_000;
        var axis = Axis(lo, hi);
        var a = Area;
        float Y(double v) => a.End.Y - (float)((v - lo) / (hi - lo)) * a.Size.Y;
        foreach (double v in axis) { DrawLine(new Vector2(a.Position.X, Y(v)), new Vector2(a.End.X, Y(v)), Math.Abs(v) < 1e-6 ? new Color("4a575e") : Grid, 1); Words(Money(v), 0, Y(v) + 5, HorizontalAlignment.Right, LeftPad - 8); }
        float band = a.Size.X / Values.Count, w = Math.Min(24, band - 4);
        int top = -1; for (int i = 0; i < Values.Count; i++) if (top < 0 || Values[i] > Values[top]) top = i;
        for (int i = 0; i < Values.Count; i++)
        {
            float x = a.Position.X + band * (i + 0.5f) - w / 2, y = Y(Values[i]), zero = Y(0);
            bool up = Values[i] >= 0;
            var c = up ? Up : Down; if (i == Over) c = c.Lightened(0.25f);
            var box = new StyleBoxFlat { BgColor = c, AntiAliasing = true };
            int r = Math.Abs(zero - y) > 5 ? 4 : 0;
            if (up) { box.CornerRadiusTopLeft = box.CornerRadiusTopRight = r; } else { box.CornerRadiusBottomLeft = box.CornerRadiusBottomRight = r; }
            if (Math.Abs(zero - y) >= 1) DrawStyleBox(box, new Rect2(x, Math.Min(y, zero), w, Math.Abs(zero - y)));
            if (i == top && Values[i] > 0 || i == Values.Count - 1 && band > 40 && (i - top) * band > 78) Words(Money(Values[i]), x + w / 2 - 50, (up ? y - 6 : y + 16), HorizontalAlignment.Center, 100, 14, Ui.Text, true);
            if (Values.Count <= 14 || i % 2 == 1) Words(Short(i), x + w / 2 - 30, Size.Y - 5, HorizontalAlignment.Center, 60);
        }
    }
}
