using Godot;
using PCShop.Play;
using PCShop.Sim;

namespace PCShop.UI;

/// <summary>Sets the price of one product, with everything that helps to decide.</summary>
public partial class PriceSheet(Game g, ProductDef p) : Sheet(g)
{
    protected override float Wide => 620;
    protected override string Title => T("dialog.price");
    protected override string Symbol => "tag";
    private LineEdit _edit = null!;
    private Label _judge = null!, _profit = null!;
    private HSlider _slider = null!, _sale = null!;
    private Label _saleText = null!;
    private Taka _price, _market, _cost;
    private bool _own;

    protected override void Fill()
    {
        _market = W.Market(p.Id).Price;
        _price = W.S.Prices.TryGetValue(p.Id, out var v) ? v : _market.Shop();
        _cost = Computer.PaidFor(W, p.Id);
        Body.AddChild(Ui.Row(18, Ui.Card(Ui.Photo(p.Id, 104), 8, Ui.Ink), Ui.Col(4, Ui.Label(p.Name, 22, null, true), Ui.Label(p.Tagline, 16, Ui.Soft, false, true).Min(380), Ui.Row(8, Ui.Chip(GameData.CategoryName(p.Category), Ui.Teal), Ui.Label(T("dialog.on-the-shelves-in-total", W.OnShelf(p.Id), W.Owned(p.Id)), 15, Ui.Soft))).Wide()));
        Body.AddChild(Ui.Card(Ui.Col(6, Line(T("dialog.market-price-today"), Money.Text(_market)), Line(T("common.megabyte-market-asks"), Money.Text(W.Market(p.Id).Rival)), Line(T("dialog.you-paid-on-average"), _cost > Taka.Zero ? Money.Text(_cost) : "—")), 14));
        _edit = Ui.Typed(new LineEdit { Text = Money.Text(_price), Alignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(190, 52), SelectAllOnFocus = true });
        _edit.AddThemeFontSizeOverride("font_size", 26); _edit.AddThemeFontOverride("font", Fonts.Bold);
        _edit.SetMeta("digits", true);
        _edit.TextSubmitted += _ => Save();
        _edit.TextChanged += t => { if (Money.Parse(t) is { } c) { _price = c; Show(false); } };
        Body.AddChild(Ui.Row(10, Ui.IconButton("minus", () => Step(-1), T("common.lower")), _edit, Ui.IconButton("plus", () => Step(1), T("common.higher")), Ui.Spring(), Ui.Button(T("common.market-price"), () => Set(_market.Shop())), Ui.Button("−5 %", () => Set((_market * 0.95).Shop())), Ui.Button("+10 %", () => Set((_market * 1.1).Shop()))));
        _slider = new HSlider { MinValue = 60, MaxValue = 160, Step = 1, CustomMinimumSize = new Vector2(0, 26) };
        _slider.ValueChanged += x => { if (_own) return; _price = (_market * (x / 100)).Shop(); Show(true, false); };
        Body.AddChild(_slider);
        Body.AddChild(Ui.Row(10, (_judge = Ui.Label("", 17, null, true)).Wide(), _profit = Ui.Label("", 17, Ui.Soft)));
        _saleText = Ui.Label("", 17);
        _sale = new HSlider { MinValue = 0, MaxValue = 70, Step = 5, Value = W.S.Sale.GetValueOrDefault(p.Id), CustomMinimumSize = new Vector2(240, 26) };
        _sale.ValueChanged += _ => Show(false);
        Body.AddChild(Ui.Row(12, Ui.Icon("percent", 20, Ui.Coral), Ui.Label(T("dialog.special-offer"), 17), _sale.Wide(), _saleText.Min(150).Right()));
        Body.AddChild(Ui.Row(10, Ui.Spring(), Ui.Button(T("common.cancel"), () => G.Close(this)), Ui.Button(T("common.set-the-price"), Save, "main", "check")));
        Show(true);
        if (!App.Unattended && !Pad.Active) _edit.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void Set(Taka price) { _price = price; Show(true); }
    private void Step(int by) => Set(Taka.Max(new(1), _price + new Taka(by * _price.Step)));

    private void Show(bool text, bool slide = true)
    {
        if (text) _edit.Text = Money.Text(_price);
        int off = (int)_sale.Value;
        var pays = World.Less(_price, off);
        double r = pays / _market;
        if (slide) { _own = true; _slider.Value = Math.Clamp(r * 100, 60, 160); _own = false; }
        (_, var c) = SpecText.Judge(r);
        _judge.Text = r switch { < 0.90 => T("dialog.a-bargain-it-will-fly"), < 0.98 => T("dialog.cheaper-than-elsewhere"), < 1.06 => T("dialog.a-fair-price"), < 1.16 => T("dialog.a-little-high"), < 1.30 => T("dialog.expensive-many-will-leave-it"), _ => T("dialog.far-too-expensive") };
        _judge.AddThemeColorOverride("font_color", c);
        _profit.Text = _cost > Taka.Zero ? T("dialog.left-per-item-after-tax", W.Net(pays) - _cost) : "";
        _saleText.Text = off == 0 ? T("dialog.no-offer") : $"−{off} %  →  {Money.Text(pays)}";
    }

    private void Save()
    {
        if (Money.Parse(_edit.Text) is not { } price || price == Taka.Zero) { G.Hud.Refused(T("dialog.type-a-price-such-as", _market.Shop())); return; }
        if (!G.Do(Op.SetPrice, s: p.Id, n: price.N)) return;
        if ((int)_sale.Value != W.S.Sale.GetValueOrDefault(p.Id)) G.Do(Op.SetSale, (int)_sale.Value, s: p.Id);
        G.Close(this);
    }
}

/// <summary>A conversation with one customer. Closes by itself when they leave.</summary>
public abstract partial class TalkSheet(Game g, int customer) : Sheet(g)
{
    protected readonly int Id = customer;
    protected Customer? C => W.CustomerById(Id);
    protected override string Title => C?.Name ?? "";
    protected override string Symbol => "chat";
    protected override float Shade => 0.10f;
    protected override bool Low => true;

    protected Control Speech(Msg text) => Speech(text.ToString());
    protected Control Speech(string text)
    {
        var l = Ui.Label("“" + text + "”", 20, null, false, true);
        return Ui.Card(l.Wide(), 16, new Color("20302f"), new Color("2f5a55"));
    }

    protected abstract bool StillHere(Customer c);

    public override void _Process(double delta)
    {
        if (C is not { } c || !StillHere(c)) { SetProcess(false); G.Close(this); return; }
        if (G.Mode == null) G.P.Face(new Vector3(c.X, 1.16f, c.Z), delta);
    }
}

/// <summary>Advising a shopper: they say what they need, the player recommends something from the shelves.</summary>
public partial class AdviceSheet(Game g, int customer) : TalkSheet(g, customer)
{
    protected override float Wide => 860;
    protected override bool StillHere(Customer c) => c.Doing == Doing.WantHelp && c.Wants.Exists(w => !w.Done);
    private string _pick = "";

    protected override void Fill()
    {
        if (C is not { } c || c.Wants.Find(w => !w.Done) is not { } want) return;
        Body.AddChild(Speech(W.Explain(c)));
        var there = W.Data.Products.Where(p => W.OnShelf(p.Id) > 0).ToList();
        var fits = there.Where(p => p.Category == want.Category).OrderBy(p => W.PriceOf(p.Id)).ToList();
        bool gone = want.Product != "" && !fits.Exists(p => p.Id == want.Product);
        Body.AddChild(Ui.Label(fits.Count > 0 ? gone ? T("dialog.the-is-not-on-your", W.Data.P(want.Product).Model) : T("dialog.on-your-shelves", GameData.CategoryName(want.Category)) : T("dialog.you-have-no-on-the", GameData.InText(want.Category)), 17, Ui.Soft));
        if (fits.Count > 0)
        {
            var list = Ui.Col(6);
            foreach (var p in fits) list.AddChild(Choice(p));
            Body.AddChild(Ui.Scroll(list).Min(0, Math.Min(340, fits.Count * 74 + 4)));
        }
        Body.AddChild(Ui.Row(10, Ui.Button(T("dialog.sorry-we-have-nothing-suitable"), () => Answer("")), Ui.Spring(), fits.Count > 0 ? Ui.Button(T("dialog.recommend-this"), () => { if (_pick == "") G.Hud.Refused(T("dialog.choose-a-product-first")); else Answer(_pick); }, "main", "check") : null));
    }

    private Control Choice(ProductDef p)
    {
        var b = new Button { ToggleMode = true, ButtonPressed = _pick == p.Id, CustomMinimumSize = new Vector2(0, 68), FocusMode = FocusModeEnum.None };
        b.AddThemeStyleboxOverride("pressed", Ui.Box(new Color("17332f"), 8, Ui.Teal, 2, 12, 6));
        var row = Ui.Row(14, Ui.Photo(p.Id, 54), Ui.Col(1, Ui.Label(p.Name, 18, null, true), Ui.Line1(SpecText.Short(p), 15, Ui.Soft)).Wide().Mid(), Ui.Label(T("dialog.there", W.OnShelf(p.Id)), 15, Ui.Soft), Ui.Label(Money.Text(W.PriceOf(p.Id)), 20, Ui.Text, true).Min(110).Right());
        row.MouseFilter = MouseFilterEnum.Ignore;
        var pad = Ui.Pad(row, 12, 5); pad.MouseFilter = MouseFilterEnum.Ignore;
        Ui.Full(pad); b.AddChild(pad);
        b.Pressed += () => { Ui.Click?.Invoke(); _pick = p.Id; foreach (var o in b.GetParent().GetChildren().OfType<Button>()) o.ButtonPressed = o == b; };
        return b;
    }

    private void Answer(string product) { if (G.Do(Op.Advise, Id, s: product)) G.Close(this); }
}

/// <summary>A shopper asks for a lower price.</summary>
public partial class HaggleSheet(Game g, int customer) : TalkSheet(g, customer)
{
    protected override float Wide => 560;
    protected override bool StillHere(Customer c) => c.Doing == Doing.Haggle;

    protected override void Fill()
    {
        if (C is not { } c || !W.HasUnit(c.UnitId)) return;
        var u = W.U(c.UnitId);
        var p = W.Data.P(u.Product);
        Taka price = W.PriceFor(u), net = W.Net(c.Offer);
        Body.AddChild(Speech(T("dialog.would-you-take-for-it", c.Offer)));
        Body.AddChild(Ui.Row(16, Ui.Photo(p.Id, 84), Ui.Col(5, Ui.Label(p.Name, 19, null, true), Line(T("common.your-price"), Money.Text(price)), Line(T("dialog.offer"), $"{Money.Text(c.Offer)}  (−{Math.Round(100 - 100 * (c.Offer / price))} %)", Ui.Gold, true), Line(T("dialog.left-for-you-after-tax"), Money.Text(net - u.Cost), net > u.Cost ? Ui.Good : Ui.Bad)).Wide()));
        Body.AddChild(Ui.Row(10, Ui.Button(T("dialog.no-the-price-is-firm"), () => Answer(0)), Ui.Spring(), Ui.Button(T("dialog.deal"), () => Answer(1), "main", "check")));
    }

    private void Answer(int yes) { if (G.Do(Op.Haggle, Id, yes)) G.Close(this); }
}

/// <summary>Someone with business at the counter: a repair, an order for a PC, a return, or picking something up.</summary>
public abstract partial class ServiceSheet(Game g, int customer) : TalkSheet(g, customer)
{
    protected override bool StillHere(Customer c) => c.Doing == Doing.AtService;
    public static Sheet For(Game g, Customer c) => c.Visit switch { "return" => new ReturnSheet(g, c.Id), "collect" or "pickup" => new HandOverSheet(g, c.Id), "sell" => new TradeSheet(g, c.Id), "order" => new OrderSheet(g, c.Id), _ => new JobSheet(g, c.Id) };
}

public partial class JobSheet(Game g, int customer) : ServiceSheet(g, customer)
{
    protected override float Wide => 700;
    protected override void Fill()
    {
        if (C is not { } c || W.JobById(c.JobId) is not { } job) return;
        Body.AddChild(Speech(job.Story));
        var facts = Ui.Col(6, Line(T("dialog.job"), job.Kind switch { "build" => T("dialog.build-a-new-pc"), "upgrade" => T("common.upgrade"), _ => T("dialog.find-the-fault-and-repair") }, null, true), Line(T("dialog.ready-by"), T("common.weekday-day", World.WeekdayOf(job.DueDay), job.DueDay)));
        if (job.Kind == "build") { facts.AddChild(Line(T("dialog.pays-up-to"), Money.Text(job.Budget), Ui.Good, true)); facts.AddChild(Line(T("dialog.deposit-now"), Money.Text(World.DepositFor(job)))); facts.AddChild(Line(T("dialog.includes-your-work"), Money.Text(job.Labour))); }
        else { facts.AddChild(Line(T("dialog.your-work"), Money.Text(job.Labour), Ui.Good, true)); facts.AddChild(Line(T("dialog.parts-are-paid-extra-up"), Money.Text(job.Budget))); }
        Body.AddChild(Ui.Card(facts, 14));
        if (W.PcById(job.Pc) is { } pc) Body.AddChild(Ui.Card(Ui.Col(4, Ui.Label(W.Laptop(pc) ? T("dialog.the-laptop-they-brought") : T("dialog.the-pc-they-brought"), 15, Ui.Soft), Ui.Label(string.Join(", ", new[] { "case", "cpu", "gpu" }.Select(s => W.PartOf(pc, s)?.Name).Where(n => n != null)) + (W.Laptop(pc) ? T("dialog.gb-3", W.RamOf(pc), World.SizeText(W.StorageOf(pc))) : ""), 17, null, false, true)), 14));
        int open = W.S.Jobs.Count(j => j.Status == "open");
        if (open > 0) Body.AddChild(Ui.Label(T("dialog.you-already-have-open", open), 15, Ui.Soft));
        Body.AddChild(Ui.Row(10, Ui.Button(T("dialog.not-right-now"), () => { if (G.Do(Op.DeclineJob, Id)) G.Close(this); }), Ui.Spring(), Ui.Button(T("dialog.accept-the-job"), () => { if (G.Do(Op.AcceptJob, Id)) G.Close(this); }, "main", "check")));
    }
}

/// <summary>Somebody brings something back. Shows everything that the decision depends on: when it was sold, in what condition, whether it is broken, whether the warranty still runs, and what the supplier pays for it.</summary>
public partial class ReturnSheet(Game g, int customer) : ServiceSheet(g, customer)
{
    protected override float Wide => 720;
    protected override void Fill()
    {
        if (C is not { } c || c.Wants.Count == 0) return;
        var p = W.Data.P(c.Wants[0].Brand);
        var (faulty, covered, pays, sold) = W.ReturnCase(c);
        string why = c.Wants[0].Why switch { "dead" => T("return.dead"), "crash" => T("return.crash"), "scratch" => T("return.scratch"), "unfit" => T("return.unfit"), _ => T("return.mind") };
        Body.AddChild(Speech(T("dialog.id-like-to-return-this", p.Model, why)));
        var facts = Ui.Col(5, Ui.Label(p.Name, 19, null, true), Line(T("dialog.they-paid"), c.Offer));
        if (sold != null)
        {
            facts.AddChild(Line(T("dialog.sold-on"), DayText(sold.Day)));
            facts.AddChild(Line(T("dialog.condition"), SpecText.State(sold.Condition), sold.Condition == Condition.New ? null : Ui.Gold));
            facts.AddChild(Line(T("common.warranty"), covered ? T("dialog.runs-until-day", sold.Until) : T("dialog.ended-on-day", sold.Until), covered ? Ui.Good : Ui.Coral, true));
        }
        if (faulty) facts.AddChild(Line(T("dialog.the-supplier-pays-you"), pays > Taka.Zero ? Money.Text(pays) : T("dialog.nothing"), pays > Taka.Zero ? Ui.Good : null));
        facts.AddChild(Line(T("dialog.more-of-these-in-stock"), W.WebStock(p.Id).ToString()));
        Body.AddChild(Ui.Row(18, Ui.Card(Ui.Photo(p.Id, 104), 8, Ui.Ink).Top(), facts.Wide()));
        var (icon, tone, words) = !faulty ? ("info", Ui.Soft, T("dialog.nothing-is-wrong-with-it")) : covered ? ("alert", Ui.Gold, T("dialog.it-is-faulty-and-under")) : ("info", Ui.Soft, T("dialog.it-is-faulty-but-the"));
        Body.AddChild(Ui.Card(Ui.Row(10, Ui.Icon(icon, 19, tone), Ui.Label(words, 16, null, false, true).Wide()), 12));
        Body.AddChild(Ui.Row(10, Ui.Button(T("dialog.refuse"), () => Choose(3), "danger"), Ui.Spring(), Ui.Button(T("dialog.give-a-new-one"), () => Choose(2)), Ui.Button(T("dialog.refund", c.Offer), () => Choose(1), "main")));
    }
    private void Choose(int what) { if (G.Do(Op.ReturnChoice, Id, what)) G.Close(this); }
}

/// <summary>Something is ready: the invoice or receipt, and what is handed over for it.</summary>
public partial class HandOverSheet(Game g, int customer) : ServiceSheet(g, customer)
{
    protected override float Wide => 760;
    protected override void Fill()
    {
        if (C is not { } c) return;
        var side = Ui.Col(12);
        Slip? paper = null;
        if (c.Visit == "pickup")
        {
            side.AddChild(Speech(T("dialog.hello-i-ordered-something-online")));
            if (W.WebById(c.OrderId) is { } o)
            {
                paper = Slip.Of(W, o, 1.2f);
                foreach (var l in o.Lines) side.AddChild(Ui.Row(14, Ui.Photo(l.Product, 56), Ui.Label($"{l.Qty} × {W.Data.P(l.Product).Name}", 18, null, false, true).Wide()));
            }
        }
        else if (W.JobById(c.JobId) is { } job)
        {
            var pc = W.PcById(job.Pc);
            paper = Slip.Of(W, job, false, 1.2f);
            side.AddChild(Speech(pc != null && W.Laptop(pc) ? T("dialog.hi-you-said-my-laptop") : T("dialog.hi-you-said-my-pc")));
            if (job.Fault is not ("none" or "")) side.AddChild(Ui.Card(Ui.Col(4, Ui.Label(T("dialog.what-was-wrong"), 15, Ui.Soft), Ui.Label(World.FaultText(job.Fault), 17, null, false, true)), 14));
            if (pc != null) side.AddChild(Ui.Row(8, Ui.Icon(pc.Tested ? "check" : "alert", 18, pc.Tested ? Ui.Good : Ui.Gold), Ui.Label(pc.Tested ? T("dialog.tested-everything-works") : T("dialog.nobody-tested-it-after-the"), 16, pc.Tested ? Ui.Soft : Ui.Gold, false, true).Wide()));
            var due = W.JobPrice(job) - job.Deposit;
            side.AddChild(Ui.Row(10, Ui.Label(T("dialog.to-pay-now"), 18, Ui.Soft).Wide(), Ui.Label(Money.Text(due), 26, Ui.Good, true)));
        }
        side.AddChild(Ui.Spring());
        side.AddChild(Ui.Row(10, Ui.Spring(), Ui.Button(T("dialog.hand-it-over"), () => { if (G.Do(Op.HandOver, Id)) G.Close(this); }, "main", "check")));
        Body.AddChild(Ui.Row(22, paper?.Torn(), side.Wide()));
    }
}

/// <summary>Talking to someone who works here.</summary>
public partial class StaffSheet(Game g, int staff) : Sheet(g)
{
    protected override float Wide => 600;
    private Staff? P => W.StaffById(staff);
    protected override string Title => P?.Name ?? "";
    protected override string Symbol => "user";
    protected override float Shade => 0.18f;
    private Label? _now;

    public override void Happened(SimEvent e) { if (e.Kind == "promoted" && e.A == staff) Refill(); }
    public override void _Process(double delta) { base._Process(delta); if (P is { } s && _now != null && IsInstanceValid(_now) && s.Status.ToString() is var now && _now.Text != now) _now.Text = now; }

    protected override void Fill()
    {
        if (P is not { } s) { G.Close(this); return; }
        var role = W.RoleOf(s.Role);
        Body.AddChild(Ui.Row(10, s.Rank > 0 ? Ui.Icon("medal", 22, Ui.Gold) : null, Ui.Chip(World.TitleOf(s), s.Rank > 0 ? Ui.Gold : Ui.Teal, 16), _now = Ui.Label(s.Status, 17, Ui.Soft)));
        Body.AddChild(Ui.Label(role.Text, 16, Ui.Soft, false, true));
        Control Meter(string name, double v, Color c, string text) => Ui.Row(12, Ui.Label(name, 17, Ui.Soft).Min(90), Ui.Bar(v, 100, c, 10), Ui.Label(text, 16).Min(60).Right());
        Body.AddChild(Ui.Card(Ui.Col(8, Meter(T("common.skill"), s.Skill * 10, Ui.Blue, $"{s.Skill} / 10"), Meter(T("common.mood"), s.Morale, s.Morale > 50 ? Ui.Good : s.Morale > 25 ? Ui.Gold : Ui.Bad, $"{s.Morale:0} %"), Meter(T("dialog.energy"), s.Energy, Ui.Gold, $"{s.Energy} %"), Line(T("dialog.wage-per-day"), Money.Text(s.Wage))), 14));
        var (words, tone) = W.Verdict(s);
        var c = tone < 0 ? Ui.Gold : tone > 0 ? Ui.Good : Ui.Soft;
        Body.AddChild(Ui.Col(3, Ui.Label(Results(s), 16, Ui.Soft, false, true), Ui.Row(8, Ui.Icon(tone < 0 ? "alert" : "check", 17, c), Ui.Label(words, 16, c, false, true).Wide())));
        if (s.Role == "cashier")
        {
            var row = Ui.Row(8, Ui.Label(T("dialog.works-at"), 17, Ui.Soft));
            void Post(string text, int id) { var b = Ui.Button(text, () => { G.Do(Op.SetPost, staff, id); Refill(); }); if (s.Post == id) b.AddThemeStyleboxOverride("normal", Ui.Box(new Color("17332f"), 8, Ui.Teal, 2, 14, 8)); row.AddChild(b); }
            Post(T("common.any-counter"), 0);
            int n = 1;
            foreach (var t in W.S.Tills) Post(W.Data.F(W.FurnitureById(t.Id)!.Def).Kind == "service" ? T("common.service-counter") : T("dialog.till", n++), t.Id);
            Body.AddChild(row);
        }
        Body.AddChild(Ui.Row(10, Ui.Button(T("common.let-go"), () => { if (G.Do(Op.Dismiss, staff)) G.Close(this); }, "danger"), Ui.Spring(), W.Check(G.S.Me, new Cmd(Op.Promote, staff)) == null ? Ui.Button(T("dialog.promote"), () => AskPromote(G, s), "", "medal") : null, Ui.Button(T("dialog.raise-8"), () => { G.Do(Op.Raise, staff); Refill(); }), s.Skill < 10 ? Ui.Button(T("dialog.training", W.TrainingCost(s)), () => { G.Do(Op.Train, staff); Refill(); }, "main", "cap") : null));
    }

    /// <summary>What somebody got done, in a line.</summary>
    public static string Results(Staff s)
    {
        if (s.DoneInAll == 0) return T("dialog.no-results-yet");
        int load = World.LoadOf(s);
        bool today = s.Shift >= 12 || s.LastLoad < 0;
        int n = today ? s.Done : s.LastDone;
        return T("dialog.in-all", n, World.Output(s, n), today ? T("common.today") : T("dialog.on-the-last-day"), s.DoneInAll, load < 0 ? "" : load >= 97 ? T("dialog.busy-all-the-time") : T("dialog.busy-of-the-time", load));
    }

    public static void AskPromote(Game g, Staff s)
    {
        var id = World.FirstName(s.Name);
        g.Open(new AskSheet(g, T("dialog.make", id, World.NextTitle(s)), T("dialog.will-work-faster-make-fewer", id, s.Wage, g.W.SeniorWage(s)), T("dialog.promote"), () => g.Do(Op.Promote, s.Id), "main", "medal"));
    }
}

/// <summary>Short technical descriptions of products.</summary>
public static class SpecText
{
    /// <summary>A price compared with the market, in a word and a colour.</summary>
    public static (string Text, Color Color) Judge(double ratio) => ratio switch { < 0.90 => (T("dialog.bargain"), Ui.Good), < 0.98 => (T("dialog.cheap"), Ui.Good), < 1.06 => (T("dialog.fair"), Ui.Teal), < 1.16 => (T("dialog.a-bit-high"), Ui.Gold), < 1.30 => (T("dialog.expensive"), Ui.Coral), _ => (T("dialog.far-too-high"), Ui.Bad) };

    public static string Warranty(int days) => days >= 365 ? T("dialog.years", days / 365) : days > 0 ? T("common.days", days) : T("dialog.none");

    public static string State(Condition c) => c switch { Condition.Opened => T("condition.Opened"), Condition.Refurbished => T("condition.Refurbished"), Condition.Used => T("condition.Used"), _ => T("condition.New") };

    /// <summary>What drives a price right now, in a sentence.</summary>
    public static string Mood(World w, ProductDef p)
    {
        var m = w.Market(p.Id); var (d, s) = w.Pull(p, w.S.Day);
        if (!w.Launched(p)) return T("dialog.comes-out-on-day", World.WeekdayOf(w.LaunchDay(p)), w.LaunchDay(p));
        if (w.Fresh(p)) return T("dialog.just-came-out-everybody-asks");
        if (w.Newer(p) is { } next) return T("dialog.the-has-taken-its-place", next.Model);
        return s < 0.8 ? T("dialog.hard-to-get-at-the") : s > 1.3 ? T("dialog.there-is-too-much-of") : d > 1.3 ? T("dialog.everybody-wants-it") : d < 0.8 ? T("dialog.hardly-anyone-asks-for-it") : m.Life < 0.8 ? T("dialog.getting-old-the-price-keeps") : T("dialog.supply-and-demand-are-in");
    }

    /// <summary>The data sheet of a product, line by line.</summary>
    public static List<(string Name, string Value)> Facts(ProductDef p)
    {
        var s = p.Spec; var l = new List<(string, string)>();
        void Add(string name, string value) => l.Add((name, value));
        void Size(int gb) => Add(T("dialog.capacity"), World.SizeText(gb).ToString());
        switch (p.Category)
        {
            case "cpu": Add(T("dialog.socket"), s.Socket); Add(T("dialog.cores"), $"{s.Cores}"); Add(T("common.memory"), s.Mem); Add(T("dialog.power"), $"{s.Watts} W"); Add(T("common.built-in-graphics"), s.Igpu ? T("dialog.yes") : T("dialog.no")); Add(T("dialog.speed"), T("dialog.points", s.Perf)); break;
            case "gpu": Add(T("dialog.video-memory"), T("dialog.gb", s.Vram)); Add(T("dialog.length"), T("dialog.mm", s.LengthMm)); Add(T("dialog.power"), $"{s.Watts} W"); Add(T("dialog.speed"), T("dialog.points", s.Perf)); break;
            case "motherboard": Add(T("dialog.size"), s.Form); Add(T("dialog.socket"), s.Socket); Add(T("common.memory"), T("dialog.slots", s.Mem, s.MemSlots)); Add(T("dialog.m-2-slots"), $"{s.M2}"); Add(T("dialog.for-processors-up-to"), $"{s.MaxCpuWatts} W"); break;
            case "ram": Add(T("dialog.capacity"), T("dialog.gb-2", World.SizeText(s.SizeGb), s.Sticks, s.SizeGb / Math.Max(1, s.Sticks))); Add(T("dialog.type"), T("dialog.mt-s", s.Mem, s.Speed)); break;
            case "ssd": Size(s.SizeGb); Add(T("dialog.type"), s.Kind == "M2" ? "M.2" : T("dialog.2-5-inch-sata")); if (s.Speed > 0) Add(T("dialog.reads-up-to"), T("dialog.mb-s", s.Speed)); break;
            case "hdd": Size(s.SizeGb); Add(T("dialog.type"), T("dialog.3-5-inch-sata")); break;
            case "psu": Add(T("dialog.power"), $"{s.Watts} W"); Add(T("dialog.efficiency"), $"{s.Efficiency} %"); Add(T("dialog.cables"), s.Modular ? T("dialog.modular") : T("dialog.fixed")); break;
            case "fan": Add(T("dialog.size"), T("dialog.mm", s.SizeMm)); Add(T("dialog.fans-in-the-box"), $"{Math.Max(1, s.Count)}"); break;
            case "case": Add(T("dialog.boards"), string.Join(", ", s.Forms)); Add(T("dialog.graphics-card-up-to"), T("dialog.mm", s.GpuMaxMm)); Add(T("dialog.cooler-up-to"), T("dialog.mm-high", s.CoolerMaxMm)); if (s.RadMm > 0) Add(T("dialog.radiator-up-to"), T("dialog.mm", s.RadMm)); break;
            case "cooler": Add(T("dialog.type"), s.Kind == "Air" ? T("dialog.air") : T("dialog.water")); Add(s.Kind == "Air" ? T("dialog.height") : T("dialog.radiator"), s.Kind == "Air" ? T("dialog.mm", s.HeightMm) : T("dialog.mm", s.RadMm)); Add(T("dialog.cools-up-to"), $"{s.CoolWatts} W"); break;
            case "monitor": Add(T("dialog.size"), T("dialog.inch", s.Inches)); Add(T("dialog.resolution"), s.Res); Add(T("dialog.refresh-rate"), T("dialog.hz", s.Hz)); break;
            case "chair": int kind = p.Look.GetProperty("Style").GetInt32(); Add(T("common.back"), kind == 0 ? T("dialog.mesh") : T("dialog.reclines-to-155-degrees")); Add(T("dialog.arms"), kind == 2 ? T("dialog.move-four-ways") : kind == 1 ? T("dialog.adjustable-height") : T("dialog.fixed")); Add(T("dialog.seat-height"), T("dialog.42-to-52-cm")); Add(T("dialog.carries-up-to"), T("dialog.kg", kind == 0 ? 120 : kind == 1 ? 130 : 160)); break;
            case "laptop": Add(T("common.screen"), T("dialog.inch", s.Inches)); Add(T("common.memory"), T("dialog.gb", s.SizeGb)); Add(T("common.drive"), World.SizeText(s.Ssd).ToString()); break;
            case "mobile": if (s.Kind == "SODIMM") { Add(T("dialog.capacity"), T("dialog.gb-gb", s.SizeGb, s.Sticks, s.SizeGb / Math.Max(1, s.Sticks))); Add(T("dialog.type"), T("dialog.so-dimm", s.Mem)); } Add(T("dialog.fits"), T("dialog.all-laptops-from-14-to")); break;
        }
        return l;
    }

    public static string Short(ProductDef p)
    {
        var s = p.Spec;
        string size = s.SizeGb > 0 ? World.SizeText(s.SizeGb).ToString() : "";
        return p.Category switch
        {
            "cpu" => T("dialog.cores-socket-w", s.Cores, s.Socket, s.Watts, s.Igpu ? T("dialog.graphics-built-in") : ""), "gpu" => T("dialog.gb-video-memory-w-mm", s.Vram, s.Watts, s.LengthMm), "motherboard" => T("dialog.socket-memory-slots-m-2", s.Form, s.Socket, s.Mem, s.MemSlots, s.M2),
            "ram" => T("dialog.gb-mt-s", size, s.Mem, s.Sticks, s.SizeGb / Math.Max(1, s.Sticks), s.Speed), "ssd" => $"{size}, {(s.Kind == "M2" ? T("dialog.m-2-drive") : T("dialog.2-5-inch-sata"))}", "hdd" => T("dialog.hard-drive", size), "psu" => $"{s.Watts} W{(s.Modular ? T("dialog.modular-cables") : "")}",
            "case" => T("dialog.for-cards-up-to-mm", string.Join(", ", s.Forms), s.GpuMaxMm), "cooler" => s.Kind == "Air" ? T("dialog.air-cooler-mm-high-up", s.HeightMm, s.CoolWatts) : T("dialog.water-cooler-mm-radiator-up", s.RadMm, s.CoolWatts), "monitor" => T("dialog.inch-hz", s.Inches, s.Res, s.Hz),
            "mobile" when s.Kind == "SODIMM" => T("dialog.gb-for-laptops-gb", s.SizeGb, s.Mem, s.Sticks, s.SizeGb / Math.Max(1, s.Sticks)),
            _ => p.Tagline.ToString(),
        };
    }
}

/// <summary>Asks before something that cannot be undone.</summary>
public partial class AskSheet(Game g, string title, string text, string yes, Action act, string kind = "danger", string icon = "alert") : Sheet(g)
{
    public override bool Pauses => true;
    protected override float Wide => 480;
    protected override string Title => title;
    protected override string Symbol => icon;
    protected override float Shade => 0.45f;

    protected override void Fill()
    {
        Body.AddChild(Ui.Label(text, 17, Ui.Soft, false, true));
        Body.AddChild(Ui.Row(10, Ui.Spring(), Ui.Button(T("common.cancel"), () => G.Close(this)), Ui.Button(yes, () => { G.Close(this); act(); }, kind)));
    }
}
