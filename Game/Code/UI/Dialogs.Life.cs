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
        Body.AddChild(Ui.Label("Did they put something in a pocket? If you are right, you get it back. If you are wrong, they leave offended and tell others about it.", 17, Ui.Soft, false, true));
        Body.AddChild(Ui.Row(10, Ui.Button("Leave them alone", () => G.Close(this)), Ui.Spring(), Ui.Button("Please show me your pockets", () => { if (G.Do(Op.Confront, Id)) G.Close(this); }, "danger", "hand")));
    }
}

/// <summary>Somebody wants to sell a used part: test it, haggle, buy it or send them away.</summary>
public partial class TradeSheet(Game g, int customer) : ServiceSheet(g, customer)
{
    protected override float Wide => 760;
    private long _bid;
    private Label _bidText = null!;
    private Button _offer = null!;

    private static string Kind(string category) => category switch { "gpu" => "graphics card", "cpu" => "processor", "ram" => "memory", "ssd" or "hdd" => "drive", "psu" => "power supply", "mobile" => "laptop part", _ => GameData.CategoryName(category).ToLowerInvariant().TrimEnd('s') };

    protected override void Fill()
    {
        if (C is not { } c || c.Wants.Count == 0) return;
        var p = W.Data.P(c.Wants[0].Brand);
        Body.AddChild(Speech(c.Say != "" ? c.Say : $"Hi! Would you buy this {Kind(p.Category)}? {c.Wants[0].Fits}"));
        long market = W.Market(p.Id).Price, sells = Math.Max(1, (long)Math.Round(W.PriceOf(p.Id) * (100 - World.UsedOff) / 100.0));
        var state = c.Checked ? c.Found switch { Defect.Dead => ("Tested: it does not work", Ui.Bad, "x"), Defect.Unstable => ("Tested: it crashes under load", Ui.Coral, "alert"), Defect.Cosmetic => ("Tested: it works, with a few scratches", Ui.Good, "check"), _ => ("Tested: it works", Ui.Good, "check") } : ("Not tested", Ui.Gold, "help");
        var facts = Ui.Col(5, Ui.Row(8, Ui.Label(p.Name, 19, null, true), Ui.Chip("used", Ui.Gold, 13)), Ui.Line1(SpecText.Short(p), 15, Ui.Soft), Ui.Row(7, Ui.Icon(state.Item3, 17, state.Item2), Ui.Label(state.Item1, 16, state.Item2, true)));
        Body.AddChild(Ui.Row(16, Ui.Card(Ui.Photo(p.Id, 92), 8, Ui.Ink), facts.Wide().Mid()));
        if (_bid <= 0 || _bid >= c.Offer) _bid = Step(c.Offer * 0.85, c.Offer);
        var money = Ui.Col(6, Line("They ask", Money.Text(c.Offer), Ui.Gold, true), Line("New ones cost on the market", Money.Text(market)), Line($"Sells in your shop for ({World.UsedOff} % off)", Money.Text(sells)));
        money.AddChild(Line("Left for you after tax, if you pay what they ask", Money.Text((long)(sells / (1 + W.TaxRate)) - c.Offer), (long)(sells / (1 + W.TaxRate)) > c.Offer ? Ui.Good : Ui.Bad));
        Body.AddChild(Ui.Card(money, 14));
        // The offer moves in steps, so that nobody has to type.
        _bidText = Ui.Label("", 22, null, true).Centre().Min(110);
        void Show() { _bidText.Text = Money.Text(_bid); _offer.Text = c.Rounds > 0 ? "Offer again" : "Offer this"; }
        void Move(double k) { _bid = Math.Clamp(Step(_bid + c.Offer * k, c.Offer), 100, Math.Max(100, c.Offer - 100)); Show(); }
        _offer = Ui.Button("", () => Answer(2, _bid));
        var bid = Ui.Row(6, Ui.IconButton("minus", () => Move(-0.05), "Less", 18), _bidText, Ui.IconButton("plus", () => Move(0.05), "More", 18), _offer);
        Show(); bid.Visible = c.Offer > 200;
        Body.AddChild(Ui.Row(10, Ui.Button("No, thank you", () => Answer(0)), c.Checked ? null : Ui.Button("Test it first", () => Answer(3), "", "gauge"), Ui.Spring(), bid, Ui.Button($"Buy for {Money.Text(c.Offer)}", () => Answer(1), "main", "check")));
    }

    private static long Step(double cents, long ask) { long step = ask > 20_000 ? 500 : ask > 4_000 ? 100 : 50; return Math.Max(100, (long)Math.Round(cents / step) * step); }

    private void Answer(int what, long bid = 0)
    {
        if (!G.Do(Op.TradeIn, Id, what, n: bid)) return;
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
        Body.AddChild(Speech($"Good day! I'm here for {q.Company}. You have something ready for us?"));
        var list = Ui.Col(8);
        foreach (var l in q.Lines) list.AddChild(Ui.Row(14, Ui.Photo(l.Product, 52), Ui.Label($"{l.Qty} × {W.Data.P(l.Product).Name}", 18).Wide(), Ui.Label(Money.Text(l.Cost * l.Qty), 18, null, true)));
        list.AddChild(new HSeparator());
        list.AddChild(Line("They pay", Money.Text(q.Price), Ui.Good, true));
        Body.AddChild(Ui.Card(list, 16));
        string? no = W.Check(G.S.Me, new Cmd(Op.HandOver, Id));
        if (no != null) Body.AddChild(Ui.Row(8, Ui.Icon("alert", 18, Ui.Coral), Ui.Label(no, 16, Ui.Coral, false, true).Wide()));
        Body.AddChild(Ui.Row(10, Ui.Spring(), Ui.Button("Hand it over", () => { if (G.Do(Op.HandOver, Id)) G.Close(this); }, "main", "check")));
    }
}
