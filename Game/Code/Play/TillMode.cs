using Godot;
using PCShop.Sim;
using PCShop.UI;
using PCShop.View;

namespace PCShop.Play;

/// <summary>Standing behind a counter: scan goods, take money, give change, and talk to people who bring or collect something.</summary>
public partial class TillMode(int counter) : Mode
{
    private Furniture F => W.FurnitureById(counter)!;
    private Till? T => W.TillById(counter);
    private bool Service => W.Data.F(F.Def).Kind == "service";
    private Label _who = null!, _total = null!, _line = null!, _hint = null!, _given = null!, _owed = null!;
    private VBoxContainer _list = null!, _actions = null!;
    private ProgressBar _patience = null!;
    private Control _money = null!;
    private HFlowContainer _chosen = null!;
    private readonly List<int> _change = [];
    private readonly MeshInstance3D _mark = new() { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, Mesh = new BoxMesh { Size = Vector3.One } };
    private string _now = "";
    private int _spokeTo, _over;
    private Vector2 _look;
    public override float Side => 392;
    private static readonly int[] Notes = [1000, 500, 200, 100, 50, 20, 10], Coins = [5, 2, 1];

    public override void Enter()
    {
        base.Enter();
        var f = F;
        var (x, z) = Nav.Local(f, 0, -0.74f);
        G.P.Position = new Vector3(x, 0, z);
        var (fx, fz) = Nav.Facing(f);
        G.P.Yaw = MathF.Atan2(-fx, -fz); G.P.Pitch = -0.25f;
        Aim(Vector2.Zero);
        AddChild(_mark);
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/mark.gdshader") };
        m.SetShaderParameter("tint", Ui.Teal);
        _mark.MaterialOverride = m;

        _who = Ui.Label("", 22, null, true); _hint = Ui.Label("", 16, Ui.Soft, false, true);
        _patience = Ui.Bar(1, 1, Ui.Good, 7);
        _list = Ui.Col(4); _actions = Ui.Col(8);
        _total = Ui.Label("", 38, null, true).Right(); _line = Ui.Label("", 15, Ui.Soft);
        var side = Ui.Card(Ui.Col(12, Ui.Row(10, Ui.Icon(Service ? "wrench" : "cart", 24, Ui.Teal), _who.Wide(), Ui.IconButton("x", G.LeaveMode, T("common.leave", Controls.Back), 18, Ui.Soft)), _patience, _hint, new HSeparator(), Ui.Scroll(_list), new HSeparator(), Ui.Row(8, Ui.Label(T("common.total"), 20, Ui.Soft).Wide(), _total), _actions, _line), 20, new Color(Ui.Panel, 0.94f), Ui.Line, 14);
        side.SetAnchorsPreset(Control.LayoutPreset.RightWide);
        side.OffsetLeft = -392; side.OffsetRight = -20; side.OffsetTop = 130; side.OffsetBottom = -24;
        Panel.AddChild(side);
        _money = BuildMoney();
        Panel.AddChild(_money);
    }

    private void Aim(Vector2 look)
    {
        var f = F; var d = W.Data.F(f.Def);
        var frame = FurnitureView.At(f, d);
        var from = frame * new Vector3(-0.20f, 1.62f, -0.90f);
        G.P.HoldCamera(from, frame * new Vector3(-0.20f - look.X * 0.35f, 1.14f - look.Y * 0.18f, 0.42f), 64);
    }

    private Control BuildMoney()
    {
        _given = Ui.Label("", 17, Ui.Soft); _owed = Ui.Label("", 26, Ui.Gold, true);
        var notes = Ui.Row(8); foreach (int v in Notes) notes.AddChild(new MoneyButton(v, () => Add(v)));
        var coins = Ui.Row(8); foreach (int v in Coins) coins.AddChild(new MoneyButton(v, () => Add(v)));
        coins.Alignment = BoxContainer.AlignmentMode.Center;
        _chosen = new HFlowContainer { CustomMinimumSize = new Vector2(0, 50) };
        _chosen.AddThemeConstantOverride("h_separation", 5);
        var count = _count = Ui.Button(T("till.count-it-for-me", Controls.Next), CountExact, "", "check"); count.Visible = App.I.Settings.ChangeHelp;
        var card = Ui.Card(Ui.Col(12, Ui.Row(16, _given.Wide(), _owed), Ui.Row(12, notes, coins), Ui.Card(_chosen, 8, Ui.Ink), Ui.Row(10, Ui.Button(T("till.start-again"), () => { _change.Clear(); ShowChange(); }), count, Ui.Spring(), Ui.Button(T("till.give-the-change"), Give, "main"))), 18, new Color(Ui.Panel, 0.95f), Ui.Line, 14);
        card.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        card.OffsetLeft = 24; card.OffsetRight = -420; card.OffsetTop = card.OffsetBottom = -24; card.GrowVertical = Control.GrowDirection.Begin;
        card.Visible = false;
        return card;
    }

    private void Add(int value) { if (_change.Count >= 40) return; _change.Add(value); App.I.Sound.Play(value >= 10 ? "note-money" : "coin"); ShowChange(); }
    /// <summary>What lies ready to be given back.</summary>
    private Taka Counted => new(_change.Sum());

    private void ShowChange()
    {
        Ui.Clear(_chosen);
        for (int i = 0; i < _change.Count; i++) { int at = i; _chosen.AddChild(new MoneyButton(_change[i], () => { _change.RemoveAt(at); ShowChange(); }, 0.62f)); }
        _owed.Text = Money.Text(Counted);
        if (T is { } t && t.Tendered > Taka.Zero) _owed.AddThemeColorOverride("font_color", App.I.Settings.ChangeHelp && Counted == t.Tendered - t.Due ? Ui.Good : Ui.Gold);
    }

    private void CountExact()
    {
        if (T is not { Step: TillStep.Change } t) return;
        _change.Clear();
        long left = (t.Tendered - t.Due).N;
        foreach (int v in Notes.Concat(Coins)) while (left >= v && _change.Count < 60) { _change.Add(v); left -= v; }
        App.I.Sound.Play("note-money");
        ShowChange();
    }

    private void Give() { if (_change.Count == 0) CountExact(); if (T is { Step: TillStep.Change }) G.Do(Op.GiveChange, counter, n: Counted.N); }

    public override void Input(InputEvent e)
    {
        if (e is InputEventMouseMotion { } move) { var s = G.GetViewport().GetVisibleRect().Size; _look = new Vector2(move.Position.X / s.X - 0.5f, move.Position.Y / s.Y - 0.5f); Aim(_look); return; }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { Click(); return; }
        if (e.IsActionPressed("use") || e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Space }) Next();
    }

    private TillView? View => G.View.Tills.GetValueOrDefault(counter);

    private void Click()
    {
        var (from, dir) = Pointer();
        if (T is not { } t) return;
        if (t.Step == TillStep.Scan && View?.Pick(from, dir) is > 0 and var unit) { if (W.HasTool("scanner")) Scan(t); else G.Do(Op.Scan, counter, unit); return; }
        if (t.Step == TillStep.Pay) { TakeMoney(); return; }
    }

    private int _sweep;
    private double _sweepWait;

    /// <summary>Scans the next item, or with the counter scanner all of them, one after the other.</summary>
    private void Scan(Till t)
    {
        int left = t.Units.Count - t.Scanned.Count;
        if (left <= 0) return;
        if (!W.HasTool("scanner")) { G.Do(Op.Scan, counter); return; }
        if (_sweep == 0) { _sweep = left; _sweepWait = 0; }
    }

    private void Sweep(double delta)
    {
        if (_sweep == 0 || (_sweepWait -= delta) > 0) return;
        _sweepWait = 0.14;
        _sweep = T is { Step: TillStep.Scan } t && t.Units.Count > t.Scanned.Count && G.Do(Op.Scan, counter) ? _sweep - 1 : 0;
    }

    /// <summary>The obvious next step, for people who like the keyboard.</summary>
    private void Next()
    {
        if (T is not { } t || t.Customer == 0) return;
        if (W.CustomerById(t.Customer) is { Visit: not "" } c) { Talk(c); return; }
        switch (t.Step)
        {
            case TillStep.Scan: Scan(t); break;
            case TillStep.Pay: TakeMoney(); break;
            case TillStep.Change: if (_change.Count == 0 && App.I.Settings.ChangeHelp) CountExact(); else Give(); break;
        }
    }

    /// <summary>Makes room for the cashier, who wants to stand where the player stands.</summary>
    private void StepAside()
    {
        foreach (var (x, z) in new[] { (0.85f, -0.95f), (-0.85f, -0.95f), (0f, -1.55f), (1.25f, -0.6f), (-1.25f, -0.6f) })
        {
            var (a, b) = Nav.Local(F, x, z);
            var spot = new Vector3(a, 0, b);
            if (G.P.Solve(spot).DistanceTo(spot) < 0.04f) { G.P.Position = spot; return; }
        }
    }

    private void TakeMoney() { _change.Clear(); G.Do(Op.TakePayment, counter); ShowChange(); }
    private void Talk(Customer c) { _spokeTo = c.Id; G.Open(ServiceSheet.For(G, c)); }

    public override void Frame(double delta)
    {
        if (W.FurnitureById(counter) == null || T is not { } t) { G.LeaveMode(); return; }
        if (t.Staff != 0) { StepAside(); G.Hud.Toast(T("till.your-cashier-takes-over-here"), "info"); G.LeaveMode(); return; }
        var c = W.CustomerById(t.Customer);
        if (c is { Visit: not "" } && c.Doing == Doing.AtService && _spokeTo != c.Id && G.Sheets.Count == 0) Talk(c);
        Sweep(delta);
        // Lights up what the pointer is over.
        _over = 0;
        if (t.Step == TillStep.Scan && View is { } v) { var (from, dir) = Pointer(); _over = v.Pick(from, dir); }
        _mark.Visible = _over != 0;
        if (_over != 0) { var (at, size) = View!.Items[_over]; var w = View.GlobalTransform * at; _mark.GlobalTransform = new Transform3D(w.Basis.Orthonormalized().ScaledLocal(size * 1.015f), w.Origin); _mark.SetInstanceShaderParameter("size", size); }
        if (c != null) { _patience.Value = c.Patience / 100; _patience.AddThemeStyleboxOverride("fill", Ui.Box(c.Patience > 50 ? Ui.Good : c.Patience > 25 ? Ui.Gold : Ui.Bad, 3)); }
        _patience.Visible = c != null;
        _money.Visible = t.Step == TillStep.Change;
        string now = $"{t.Customer}|{t.Units.Count}|{t.Scanned.Count}|{t.Step}|{t.Queue.Count}|{t.Due}|{W.S.PowerOut}";
        if (now == _now) return;
        _now = now;
        Refresh(t, c);
    }

    private void Refresh(Till t, Customer? c)
    {
        _who.Text = c?.Name ?? (Service ? T("common.service-counter") : T("till.till"));
        int waiting = t.Queue.Count - (t.Customer != 0 ? 1 : 0);
        _line.Text = waiting > 0 ? T("till.more-in-line", waiting) : T("till.nobody-else-in-line");
        _total.Text = Money.Text(t.Due);
        Ui.Clear(_list); Ui.Clear(_actions);
        if (W.S.PowerOut && (c == null || c.Visit == "")) { _hint.Text = T("till.there-is-no-power-so"); _actions.AddChild(Ui.Button(T("till.leave-the-till", Controls.Back), G.LeaveMode, "main", "bolt")); return; }
        if (c == null) { _hint.Text = W.S.Phase == Phase.Open ? T("till.nobody-is-here-yet-customers") : T("till.the-shop-is-closed"); return; }
        if (c.Visit != "") { _hint.Text = c.Visit switch { "repair" => W.JobById(c.JobId) is { } r && W.PcById(r.Pc) is { } sick && W.Laptop(sick) ? T("till.has-a-problem-with-a-2") : T("till.has-a-problem-with-a"), "build" => T("till.would-like-a-new-pc"), "return" => T("till.wants-to-return-something"), "pickup" => T("till.collects-an-online-order"), "sell" => T("till.would-like-to-sell-a"), "order" => T("till.collects-a-company-order"), _ => T("till.collects-a-finished-pc") }; _actions.AddChild(Ui.Button(T("till.talk-to-them-space"), () => Talk(c), "main", "chat")); return; }
        foreach (int id in t.Scanned.Where(W.HasUnit))
        {
            var p = W.Data.P(W.U(id).Product);
            _list.AddChild(Ui.Row(10, Ui.Photo(p.Id, 38), Ui.Line1(p.Name, 17), W.U(id).Used ? Ui.Chip(SpecText.State(W.U(id).Condition), Ui.Gold, 13) : null, Ui.Label(Money.Text(W.UnitPriceFor(c, id)), 17, null, true)));
        }
        int left = t.Units.Count + c.Basket.Count - t.Scanned.Count;
        switch (t.Step)
        {
            case TillStep.Scan: _hint.Text = W.HasTool("scanner") ? T("till.to-go-the-scanner-reads", left) : T("till.click-the-goods-to-scan", left); _actions.AddChild(Ui.Button($"{(W.HasTool("scanner") ? T("till.scan-everything") : T("till.scan-the-next-one"))} ({Controls.Next})", () => { if (T is { } now) Scan(now); }, "main")); break;
            case TillStep.Pay: _hint.Text = !t.Card ? T("till.they-want-to-pay-cash") : Sim.World.ByPhone(c) ? T("till.they-want-to-pay-with") : T("till.they-want-to-pay-by"); _actions.AddChild(Ui.Button((!t.Card ? T("till.take-the-cash") : Sim.World.ByPhone(c) ? T("till.phone-payment") : T("till.card-payment")) + $" ({Controls.Next})", TakeMoney, "main", t.Card ? "card" : "cash")); break;
            case TillStep.Change:
                _hint.Text = T("till.give-back-the-right-change");
                _given.Text = App.I.Settings.ChangeHelp ? T("till.they-gave-you-give-back", t.Tendered, t.Tendered - t.Due) : T("till.they-gave-you-for", t.Tendered, t.Due);
                ShowChange();
                break;
            default: _hint.Text = T("till.paid-the-receipt-is-printing"); break;
        }
    }

    public override void Happened(SimEvent e) { if (e.Kind == "service" && e.A == counter) _spokeTo = 0; }

    // ---- controllers

    private Button _count = null!;
    public override bool Grip => _over != 0;
    public override void Again() { _now = "?"; _count.Text = T("till.count-it-for-me", Controls.Next); }

    /// <summary>The goods that still have to be scanned.</summary>
    public override IEnumerable<Vector2> Spots()
    {
        if (T is not { Step: TillStep.Scan } || View is not { } v) yield break;
        foreach (var (unit, (at, size)) in v.Items) if (Seen(v.GlobalTransform * at, size, (from, dir) => v.Pick(from, dir) == unit) is { } p) yield return p;
    }
}

/// <summary>A banknote or coin that can be clicked.</summary>
public partial class MoneyButton(int value, Action click, float scale = 1) : Control
{
    private bool _over;
    private bool Coin => value < 10;
    public override void _Ready()
    {
        CustomMinimumSize = (Coin ? new Vector2(62, 62) * (value switch { 5 => 1f, 2 => 0.9f, _ => 0.8f }) : new Vector2(98, 58)) * scale;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        MouseEntered += () => { _over = true; QueueRedraw(); }; MouseExited += () => { _over = false; QueueRedraw(); };
    }
    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { AcceptEvent(); click(); } }

    public override void _Draw()
    {
        if (Size.X < 4) return; // not laid out yet
        string text = Money.Text(new Taka(value));
        var f = Fonts.Bold;
        if (Coin)
        {
            float r = Size.X / 2; var mid = Size / 2;
            var c = value == 1 ? new Color("c9a35a") : new Color("b9c2c8");
            DrawCircle(mid, r, c.Darkened(0.35f), true, -1, true); DrawCircle(mid, r - 2 * scale, _over ? c.Lightened(0.25f) : c, true, -1, true); DrawArc(mid, r - 6 * scale, 0, Mathf.Tau, 40, c.Darkened(0.2f), 1.5f, true);
            int s = (int)(19 * scale * Size.X / 62 / scale + 0.5f);
            DrawString(f, new Vector2(0, mid.Y + s * 0.36f), text, HorizontalAlignment.Center, Size.X, s, new Color("20262a"));
            return;
        }
        var n = value switch { 1000 => new Color("8a6fa6"), 500 => new Color("6b9478"), 200 => new Color("b98a4a"), 100 => new Color("5f8fb0"), 50 => new Color("a3764f"), 20 => new Color("7f9a55"), _ => new Color("b0708a") };
        if (_over) n = n.Lightened(0.16f);
        DrawStyleBox(Ui.Box(n, 5 * scale, n.Darkened(0.35f), 2), new Rect2(Vector2.Zero, Size));
        DrawStyleBox(Ui.Box(new Color(1, 1, 1, 0.13f), 3 * scale, new Color(1, 1, 1, 0.35f), 1), new Rect2(Size * 0.09f, Size * 0.82f));
        DrawCircle(new Vector2(Size.X * 0.72f, Size.Y / 2), Size.Y * 0.27f, new Color(1, 1, 1, 0.22f), true, -1, true);
        int z = Ui.Shrink(text, (int)(24 * scale), Size.X - 26 * scale, true);
        DrawString(f, new Vector2(12 * scale, Size.Y / 2 + z * 0.36f), text, HorizontalAlignment.Left, -1, z, new Color(1, 1, 1, 0.96f));
    }
}
