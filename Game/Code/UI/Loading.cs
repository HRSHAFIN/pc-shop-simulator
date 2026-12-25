using Godot;
using PCShop.View;

namespace PCShop.UI;

/// <summary>Shown while pictures and models are read. Loads in small steps, so the window stays alive.</summary>
public partial class Loading : Control
{
    private Label _what = null!;
    private ProgressBar _bar = null!;

    public override void _Ready()
    {
        Theme = Ui.Theme;
        Ui.Full(this);
        var back = new ColorRect { Color = Ui.Ink }; Ui.Full(back); AddChild(back);
        var mid = new CenterContainer(); Ui.Full(mid); AddChild(mid);
        _what = Ui.Label(T("menu.opening-the-boxes"), 17, Ui.Soft).Centre();
        _bar = Ui.Bar(0, 1, Ui.Teal, 6);
        _bar.CustomMinimumSize = new Vector2(420, 6);
        mid.AddChild(Ui.Col(22, Logo(1.1f), _bar, _what));
    }

    /// <summary>The name of the game as a drawing.</summary>
    public static Control Logo(float k = 1)
    {
        var a = Ui.Label("PC SHOP", (int)(78 * k), Colors.White, true); a.AddThemeConstantOverride("line_spacing", 0);
        var b = Ui.Label("SIMULATOR", (int)(29 * k), Ui.Teal, true);
        var f = new FontVariation { BaseFont = Fonts.Bold, SpacingGlyph = (int)(11 * k) };
        b.AddThemeFontOverride("font", f);
        var c = Ui.Col((int)(-14 * k), a, b);
        c.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        return c;
    }

    private async Task Step(string text, double done, Action work)
    {
        _what.Text = text; _bar.Value = done;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        work();
    }

    public async Task Run()
    {
        await Step(T("menu.reading-the-catalogue"), 0.05, App.I.LoadData);
        await Step(T("menu.printing-the-boxes"), 0.15, () => Goods.Load(App.I.Data, !App.I.Settings.FullTextures));
        var names = App.I.Data.Furniture.Select(f => f.Model).Concat(App.I.Data.Products.Select(p => "Products/" + p.Id).Where(Models.Exists)).Distinct().ToList();
        for (int i = 0; i < names.Count; i += 12) { int from = i; await Step(T("menu.setting-up-the-shop"), 0.3 + 0.6 * i / names.Count, () => { foreach (string n in names.Skip(from).Take(12)) Models.Get(n); }); }
        await Step(T("menu.switching-on-the-lights"), 0.95, App.I.Sound.Load);
    }

    public void Leave()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        var t = CreateTween();
        t.TweenProperty(this, "modulate:a", 0f, 0.5f);
        t.TweenCallback(Callable.From(QueueFree));
    }
}
