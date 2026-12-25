using Godot;
using PCShop.Play;
using PCShop.Sim;

namespace PCShop.UI;

/// <summary>Asks before the player accuses somebody. Whoever is wrong here loses a customer and earns a bad review.</summary>
public partial class SuspectSheet(Game g, int customer) : TalkSheet(g, customer)
{
    public static bool Possible(Customer c) => c.Visit == "" && !c.Bought && !c.Checked && c.Z < -0.3f && c.Doing is Doing.Browse or Doing.Walk or Doing.WantHelp or Doing.Leave;
    protected override float Wide => 560;
    protected override bool StillHere(Customer c) => Possible(c);

    protected override void Fill()
    {
        Body.AddChild(Ui.Label(T("dialog.did-they-put-something-in"), 17, Ui.Soft, false, true));
        Body.AddChild(Ui.Row(10, Ui.Button(T("dialog.leave-them-alone"), () => G.Close(this)), Ui.Spring(), Ui.Button(T("dialog.please-show-me-your-pockets"), () => { if (G.Do(Op.Confront, Id)) G.Close(this); }, "danger", "hand")));
    }
}

/// <summary>Somebody wants to sell a used part: test it, haggle, buy it or send them away.</summary>
public partial class TradeSheet(Game g, int customer) : ServiceSheet(g, customer)
{
    protected override float Wide => 760;
    private Taka _bid;
    private Label _bidText = null!;
    private Button _offer = null!;

    protected override void Fill()
    {
        if (C is not { } c || c.Wants.Count == 0) return;
        var p = W.Data.P(c.Wants[0].Brand);
        Body.AddChild(Speech(c.Say.Empty ? W.Explain(c) : c.Say));
        Taka market = W.Market(p.Id).Price, sells = World.Less(W.PriceOf(p.Id), W.OffFor(Condition.Used)), left = W.Net(sells) - c.Offer;
        var state = c.Checked ? c.Found switch { Defect.Dead => (T("dialog.tested-it-does-not-work"), Ui.Bad, "x"), Defect.Unstable => (T("dialog.tested-it-crashes-under-load"), Ui.Coral, "alert"), Defect.Cosmetic => (T("dialog.tested-it-works-with-a"), Ui.Good, "check"), _ => (T("dialog.tested-it-works"), Ui.Good, "check") } : (T("dialog.not-tested"), Ui.Gold, "help");
        var facts = Ui.Col(5, Ui.Row(8, Ui.Label(p.Name, 19, null, true), Ui.Chip(SpecText.State(Condition.Used), Ui.Gold, 13)), Ui.Line1(SpecText.Short(p), 15, Ui.Soft), Ui.Row(7, Ui.Icon(state.Item3, 17, state.Item2), Ui.Label(state.Item1, 16, state.Item2, true)));
        Body.AddChild(Ui.Row(16, Ui.Card(Ui.Photo(p.Id, 92), 8, Ui.Ink), facts.Wide().Mid()));
        if (_bid == Taka.Zero || _bid >= c.Offer) _bid = World.Agreed(c.Offer * 0.85);
        var money = Ui.Col(6, Line(T("dialog.they-ask"), Money.Text(c.Offer), Ui.Gold, true), Line(T("dialog.new-ones-cost-on-the"), Money.Text(market)), Line(T("dialog.sells-in-your-shop-for", W.OffFor(Condition.Used)), Money.Text(sells)));
        money.AddChild(Line(T("dialog.left-for-you-after-tax-2"), Money.Text(left), left > Taka.Zero ? Ui.Good : Ui.Bad));
        Body.AddChild(Ui.Card(money, 14));
        // The offer moves in steps, so that nobody has to type.
        _bidText = Ui.Label("", 22, null, true).Centre().Min(110);
        void Show() { _bidText.Text = Money.Text(_bid); _offer.Text = c.Rounds > 0 ? T("dialog.offer-again") : T("dialog.offer-this"); }
        long step = Math.Max(World.BidStep(c.Offer), World.Agreed(c.Offer * 0.05).N);
        void Move(int by) { _bid = Taka.Max(new(10), Taka.Min(c.Offer - new Taka(World.BidStep(c.Offer)), _bid + new Taka(by * step))); Show(); }
        _offer = Ui.Button("", () => Answer(2, _bid));
        var bid = Ui.Row(6, Ui.IconButton("minus", () => Move(-1), T("common.less"), 18), _bidText, Ui.IconButton("plus", () => Move(1), T("common.more"), 18), _offer);
        Show(); bid.Visible = c.Offer > new Taka(20);
        Body.AddChild(Ui.Row(10, Ui.Button(T("dialog.no-thank-you"), () => Answer(0)), c.Checked ? null : Ui.Button(T("dialog.test-it-first"), () => Answer(3), "", "gauge"), Ui.Spring(), bid, Ui.Button(T("dialog.buy-for", c.Offer), () => Answer(1), "main", "check")));
    }

    private void Answer(int what, Taka bid = default)
    {
        if (!G.Do(Op.TradeIn, Id, what, n: bid.N)) return;
        // Over a network the answer takes a moment; the window follows when it has arrived.
        if (what is 0 or 1) G.Close(this); else Seen();
    }

    private string _seen = "";
    private static string State(Customer c) => $"{c.Offer}|{c.Checked}|{c.Rounds}|{c.Say}";
    private void Seen() { if (C is { } c && StillHere(c) && State(c) != _seen) { _seen = State(c); Refill(); } }

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (_seen == "" && C is { } c) _seen = State(c); else Seen();
    }
}

/// <summary>Somebody from a company comes for everything that was set aside.</summary>
public partial class OrderSheet(Game g, int customer) : ServiceSheet(g, customer)
{
    protected override float Wide => 660;
    protected override void Fill()
    {
        if (C is not { } c || W.ContractById(c.OrderId) is not { } q) return;
        Body.AddChild(Speech(T("dialog.good-day-im-here-for", q.Company)));
        var list = Ui.Col(8);
        foreach (var l in q.Lines) list.AddChild(Ui.Row(14, Ui.Photo(l.Product, 52), Ui.Label($"{l.Qty} × {W.Data.P(l.Product).Name}", 18).Wide(), Ui.Label(Money.Text(l.Cost * l.Qty), 18, null, true)));
        list.AddChild(new HSeparator());
        list.AddChild(Line(T("dialog.they-pay"), Money.Text(q.Price), Ui.Good, true));
        Body.AddChild(Ui.Card(list, 16));
        string? no = W.Check(G.S.Me, new Cmd(Op.HandOver, Id))?.ToString();
        if (no != null) Body.AddChild(Ui.Row(8, Ui.Icon("alert", 18, Ui.Coral), Ui.Label(no, 16, Ui.Coral, false, true).Wide()));
        Body.AddChild(Ui.Row(10, Ui.Spring(), Ui.Button(T("dialog.hand-it-over"), () => { if (G.Do(Op.HandOver, Id)) G.Close(this); }, "main", "check")));
    }
}
