using Godot;
using PCShop.Play;
using PCShop.Sim;

namespace PCShop.UI;

/// <summary>Holds one product up to the light: the closed box or what is inside, from all sides, with its data and everything the shop knows about it.</summary>
public partial class LookSheet(Game g, ProductDef p, int unit = 0, bool box = true) : Sheet(g)
{
    protected override float Wide => 1260;
    protected override string Title => p.Name;
    protected override string Symbol => "eye";
    protected override float Shade => 0.55f;
    public override bool Pauses => true;
    /// <summary>The right stick turns the product.</summary>
    public override bool Turns => true;

    private readonly Stage _stage = new() { CustomMinimumSize = new Vector2(760, 560) };
    private bool _box = box;
    private HBoxContainer _choice = null!;
    private Unit? It => unit != 0 && W.HasUnit(unit) ? W.U(unit) : null;

    protected override void Fill()
    {
        var u = It;
        var stage = new Control { CustomMinimumSize = _stage.CustomMinimumSize };
        Ui.Full(_stage); stage.AddChild(_stage);
        // Rounds the corners off: a frame in the colour of the window lies over the picture.
        var rim = new Panel { MouseFilter = MouseFilterEnum.Ignore };
        rim.AddThemeStyleboxOverride("panel", new StyleBoxFlat { DrawCenter = false, BorderColor = Ui.Panel, BorderWidthLeft = 10, BorderWidthTop = 10, BorderWidthRight = 10, BorderWidthBottom = 10, CornerRadiusTopLeft = 24, CornerRadiusTopRight = 24, CornerRadiusBottomLeft = 24, CornerRadiusBottomRight = 24, ExpandMarginLeft = 10, ExpandMarginTop = 10, ExpandMarginRight = 10, ExpandMarginBottom = 10 });
        Ui.Full(rim); stage.AddChild(rim);
        _choice = Ui.Row(6);
        var hint = Ui.Label(Pad.Active ? T("look.right-stick-turns-it-and", Pad.Short("RT"), Pad.Short("LT")) : T("look.drag-to-turn-wheel-to"), 15, Ui.Soft).Mid();
        hint.AddThemeConstantOverride("outline_size", 6); hint.AddThemeColorOverride("font_outline_color", new Color(Ui.Ink, 0.8f));
        var foot = Ui.Pad(Ui.Row(12, _choice, Ui.Spring(), hint), 18, 0, 18, 14);
        foot.MouseFilter = MouseFilterEnum.Ignore; foot.SetAnchorsPreset(LayoutPreset.BottomWide); foot.GrowVertical = GrowDirection.Begin;
        stage.AddChild(foot);

        var facts = Ui.Col(3);
        foreach (var (name, value) in SpecText.Facts(p)) facts.AddChild(Line(name, value));
        facts.AddChild(Line(T("common.warranty"), SpecText.Warranty(u != null ? W.WarrantyOf(u) : p.WarrantyDays)));
        facts.AddChild(Line(T("common.box"), T("look.cm", p.BoxSizeCm[0], p.BoxSizeCm[1], p.BoxSizeCm[2])));
        Taka market = W.Market(p.Id).Price, price = u != null ? W.PriceFor(u) : W.PriceOf(p.Id);
        bool priced = W.S.Prices.ContainsKey(p.Id);
        var (_, tone) = SpecText.Judge(price / market);
        int shelf = W.OnShelf(p.Id), owned = W.Owned(p.Id), least = W.S.AutoOrder.GetValueOrDefault(p.Id);
        var shop = Ui.Col(3, u != null ? Line(T("look.you-paid"), Money.Text(u.Cost)) : null, u != null && Array.Find(W.Suppliers, s => s.Id == u.Supplier) is { } from ? Line(T("look.from"), from.Name.ToString()) : u is { Supplier: "customer" } ? Line(T("look.from"), T("look.a-customer")) : null,
            Line(T("common.your-price"), priced ? Money.Text(price) : T("look.not-set-yet"), priced ? tone : Ui.Gold, true), Line(T("common.market-price"), Money.Text(market)), Line(T("common.megabyte-market-asks"), Money.Text(W.Market(p.Id).Rival)),
            Line(T("common.on-the-shelves"), shelf.ToString()), Line(T("common.in-store"), (owned - shelf).ToString()), least > 0 ? Line(T("common.reorder-below"), least.ToString()) : null);
        var right = Ui.Col(12, Ui.Row(8, Ui.Chip(GameData.CategoryName(p.Category), Ui.Teal), u == null ? null : u.Defect == Defect.Cosmetic ? Ui.Chip(T("look.box-damaged"), Ui.Coral) : u.Used ? Ui.Chip(SpecText.State(u.Condition), Ui.Gold) : Ui.Chip(T("look.new-sealed"), Ui.Good)), Ui.Label(p.Tagline, 17, Ui.Soft, false, true),
            Ui.Card(facts, 14), Ui.Card(shop, 14), Ui.Label(SpecText.Mood(W, p), 15, Ui.Soft, false, true), Ui.Spring(),
            Ui.Row(10, Ui.Spring(), Ui.Button(T("look.sales-and-prices"), () => { G.Close(this); G.Open(new ProductSheet(G, p)); }, "", "trend"), Ui.Button(T("common.set-the-price"), () => { G.Close(this); G.Open(new PriceSheet(G, p)); }, "main", "tag"))).Wide();
        Body.AddChild(Ui.Row(22, stage, right));
        Choose(_box);
    }

    private void Choose(bool box)
    {
        _box = box;
        Ui.Clear(_choice);
        foreach (bool b in new[] { true, false })
        {
            bool to = b;
            var button = Ui.Button(b ? T("common.box") : T("look.unpacked"), () => Choose(to), "flat", b ? "box" : "eye");
            if (b == box) button.AddThemeStyleboxOverride("normal", Ui.Box(new Color(Ui.Teal, 0.18f), 8, Ui.Teal, 1, 12, 7));
            _choice.AddChild(button);
        }
        if (box) _stage.ShowBox(p, It?.Defect == Defect.Cosmetic, It?.Condition ?? Condition.New); else _stage.Show(p);
    }

    /// <summary>The wheel works everywhere in the window, so that a controller does not have to aim first.</summary>
    public override void _GuiInput(InputEvent e)
    {
        if (e is not InputEventMouseButton { Pressed: true } b || b.ButtonIndex is not (MouseButton.WheelUp or MouseButton.WheelDown)) return;
        _stage.Zoom(b.ButtonIndex == MouseButton.WheelUp ? 1.12f : 1 / 1.12f);
        AcceptEvent();
    }

    public override void _UnhandledKeyInput(InputEvent e) { if (e.IsActionPressed("rotate")) { Choose(!_box); GetViewport().SetInputAsHandled(); } }
}
