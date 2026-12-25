using Godot;
using PCShop.Play;
using PCShop.Sim;

namespace PCShop.UI;

/// <summary>A window over the running game: title bar, close button and content. Escape closes it.</summary>
public abstract partial class Sheet(Game g) : Control
{
    protected readonly Game G = g;
    protected World W => G.W;
    protected VBoxContainer Body = null!;
    protected PanelContainer Frame = null!;
    protected Label Heading = null!;
    public virtual bool Pauses => false;
    public virtual bool CanClose => true;
    protected virtual float Wide => 640;
    protected virtual string Title => "";
    protected virtual string Symbol => "info";
    /// <summary>How dark the shop behind the window gets, 0 to 1.</summary>
    protected virtual float Shade => 0.35f;
    /// <summary>The right stick of a controller turns something in this window instead of scrolling.</summary>
    public virtual bool Turns => false;
    /// <summary>Sits at the lower edge, so that the person being talked to stays visible.</summary>
    protected virtual bool Low => false;

    public override void _Ready()
    {
        Theme = Ui.Theme;
        Ui.Full(this);
        MouseFilter = MouseFilterEnum.Stop;
        var shade = new ColorRect { Color = new Color(0.02f, 0.03f, 0.035f, Shade), MouseFilter = MouseFilterEnum.Ignore };
        Ui.Full(shade);
        AddChild(shade);
        BoxContainer place = Ui.Col(0);
        place.MouseFilter = MouseFilterEnum.Ignore;
        place.Alignment = Low ? BoxContainer.AlignmentMode.End : BoxContainer.AlignmentMode.Center;
        AddChild(place);
        Body = Ui.Col(14);
        Heading = Ui.Label(Title, 24, null, true);
        var bar = Ui.Row(12, Ui.Icon(Symbol, 26, Ui.Teal), Heading.Wide(), CanClose ? Ui.IconButton("x", () => G.Close(this), T("ui.close", Controls.Back), 20, Ui.Soft) : null);
        var all = Ui.Col(16, bar, Body);
        Frame = Ui.Card(all, 24, Ui.Panel, Ui.Line, 16);
        Frame.CustomMinimumSize = new Vector2(Wide, 0);
        var style = (StyleBoxFlat)Frame.GetThemeStylebox("panel");
        style.ShadowColor = new Color(0, 0, 0, 0.45f); style.ShadowSize = 28;
        Frame.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        place.AddChild(Frame);
        Fill();
        // With large letters or a small screen a big window is drawn smaller, so that nothing is cut off.
        var edge = Low ? new Vector2(G.Mode?.Side ?? 0, 26) : Vector2.Zero;
        void Fit() { if (Size.X > 1) { float k = Ui.FitScale(Frame, Size - edge - new Vector2(16, 16)); place.Scale = Vector2.One * k; place.Size = (Size - edge) / k; } }
        Resized += Fit; Frame.MinimumSizeChanged += Fit; Fit();
        // Comes in with a small movement.
        Modulate = new Color(1, 1, 1, 0);
        Frame.PivotOffsetRatio = new Vector2(0.5f, 0.5f); Frame.Scale = Vector2.One * 0.97f;
        var t = CreateTween().SetParallel();
        t.TweenProperty(this, "modulate:a", 1f, 0.12f);
        t.TweenProperty(Frame, "scale", Vector2.One, 0.16f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }

    protected abstract void Fill();
    /// <summary>Builds the content again after something changed.</summary>
    protected void Refill() { _asked = G.S.Net is { IsHost: false }; Live.Clear(); Ui.Clear(Body); Fill(); }
    /// <summary>Set when the content was built while an action of this player was still on its way to the host.</summary>
    private bool _asked;
    /// <summary>Small parts that show their value again when somebody changed something in the shop.</summary>
    protected readonly List<Action> Live = [];
    /// <summary>Playing together: an action has been carried out, by this player or by a friend.</summary>
    public virtual void Applied(bool mine)
    {
        if (mine && _asked) { Refill(); _asked = false; return; }
        foreach (var show in Live.ToArray()) show();
    }
    public virtual void Happened(SimEvent e) { }

    public virtual void Leave()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        var t = CreateTween();
        t.TweenProperty(this, "modulate:a", 0f, 0.09f);
        t.TweenCallback(Callable.From(QueueFree));
    }

    protected Control Line(string name, Taka value, Color? color = null, bool bold = false) => Line(name, Money.Text(value), color, bold);
    protected Control Line(string name, string value, Color? color = null, bool bold = false) => Ui.Row(10, Ui.Label(name, 17, Ui.Soft).Wide(), Ui.Label(value, 17, color, bold).Right());
}
