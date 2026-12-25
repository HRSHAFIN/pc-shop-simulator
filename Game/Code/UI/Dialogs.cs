using Godot;
using PCShop.Play;
using PCShop.Sim;

namespace PCShop.UI;

/// <summary>Sets the price of one product, with everything that helps to decide.</summary>
public partial class PriceSheet(Game g, ProductDef p) : Sheet(g)
{
    protected override float Wide => 620;
    protected override string Title => "Price";
    protected override string Symbol => "tag";
    private LineEdit _edit = null!;
    private Label _judge = null!, _profit = null!;
    private HSlider _slider = null!, _sale = null!;
    private Label _saleText = null!;
    private long _price, _market, _cost;
    private bool _own;

    protected override void Fill()
    {
        _market = W.Market(p.Id).Price;
        _price = W.S.Prices.TryGetValue(p.Id, out long v) ? v : Det.ShopPrice(_market);
        var mine = W.S.Units.Where(u => u.Product == p.Id && u.Supplier != "customer").ToList();
        _cost = mine.Count > 0 ? (long)mine.Average(u => u.Cost) : 0;
        Body.AddChild(Ui.Row(18, Ui.Card(Ui.Photo(p.Id, 104), 8, Ui.Ink), Ui.Col(4, Ui.Label(p.Name, 22, null, true), Ui.Label(p.Tagline, 16, Ui.Soft, false, true).Min(380), Ui.Row(8, Ui.Chip(GameData.CategoryName(p.Category), Ui.Teal), Ui.Label($"{W.OnShelf(p.Id)} on the shelves, {W.Owned(p.Id)} in total", 15, Ui.Soft))).Wide()));
        Body.AddChild(Ui.Card(Ui.Col(6, Line("Market price today", Money.Text(_market)), Line("MegaByte Market asks", Money.Text(W.Market(p.Id).Rival)), Line("You paid on average", _cost > 0 ? Money.Text(_cost) : "—")), 14));
        _edit = Ui.Typed(new LineEdit { Text = Money.Full(_price), Alignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(190, 52), SelectAllOnFocus = true });
        _edit.AddThemeFontSizeOverride("font_size", 26); _edit.AddThemeFontOverride("font", Fonts.Bold);
        _edit.SetMeta("digits", true);
        _edit.TextSubmitted += _ => Save();
        _edit.TextChanged += t => { if (Money.Parse(t) is { } c) { _price = c; Show(false); } };
        Body.AddChild(Ui.Row(10, Ui.IconButton("minus", () => Step(-1), "Lower"), _edit, Ui.IconButton("plus", () => Step(1), "Higher"), Ui.Spring(), Ui.Button("Market price", () => Set(Det.ShopPrice(_market))), Ui.Button("−5 %", () => Set(Det.ShopPrice(_market * 95 / 100))), Ui.Button("+10 %", () => Set(Det.ShopPrice(_market * 110 / 100)))));
        _slider = new HSlider { MinValue = 60, MaxValue = 160, Step = 1, CustomMinimumSize = new Vector2(0, 26) };
        _slider.ValueChanged += x => { if (_own) return; _price = Det.ShopPrice((long)(_market * x / 100)); Show(true, false); };
        Body.AddChild(_slider);
        Body.AddChild(Ui.Row(10, (_judge = Ui.Label("", 17, null, true)).Wide(), _profit = Ui.Label("", 17, Ui.Soft)));
        _saleText = Ui.Label("", 17);
        _sale = new HSlider { MinValue = 0, MaxValue = 70, Step = 5, Value = W.S.Sale.GetValueOrDefault(p.Id), CustomMinimumSize = new Vector2(240, 26) };
        _sale.ValueChanged += _ => Show(false);
        Body.AddChild(Ui.Row(12, Ui.Icon("percent", 20, Ui.Coral), Ui.Label("Special offer", 17), _sale.Wide(), _saleText.Min(150).Right()));
        Body.AddChild(Ui.Row(10, Ui.Spring(), Ui.Button("Cancel", () => G.Close(this)), Ui.Button("Set the price", Save, "main", "check")));
        Show(true);
        if (!App.Unattended && !Pad.Active) _edit.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void Set(long cents) { _price = cents; Show(true); }
    private void Step(int by) => Set(Math.Max(1, _price + by * (_price < 2000 ? 50 : _price < 20000 ? 500 : 1000)));

    private void Show(bool text, bool slide = true)
    {
        if (text) _edit.Text = Money.Full(_price);
        int off = (int)_sale.Value;
        long pays = _price * (100 - off) / 100;
        double r = (double)pays / _market;
        if (slide) { _own = true; _slider.Value = Math.Clamp(r * 100, 60, 160); _own = false; }
        (_, var c) = SpecText.Judge(r);
        _judge.Text = r switch { < 0.90 => "A bargain. It will fly off the shelf.", < 0.98 => "Cheaper than elsewhere", < 1.06 => "A fair price", < 1.16 => "A little high", < 1.30 => "Expensive. Many will leave it.", _ => "Far too expensive" };
        _judge.AddThemeColorOverride("font_color", c);
        long net = (long)(pays / (1 + W.TaxRate));
        _profit.Text = _cost > 0 ? $"{Money.Text(net - _cost)} left per item after tax" : "";
        _saleText.Text = off == 0 ? "none" : $"−{off} %  →  {Money.Text(pays)}";
    }

    private void Save()
    {
        if (Money.Parse(_edit.Text) is not { } cents || cents < 1) { G.Hud.Refused("Type a price such as 249.90."); return; }
        if (!G.Do(Op.SetPrice, s: p.Id, n: cents)) return;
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
        Body.AddChild(Ui.Label(fits.Count > 0 ? gone ? $"The {W.Data.P(want.Product).Model} is not on your shelves. You could suggest something else, but most wait for it." : $"{GameData.CategoryName(want.Category)} on your shelves" : $"You have no {GameData.CategoryName(want.Category).ToLowerInvariant()} on the shelves.", 17, Ui.Soft));
        if (fits.Count > 0)
        {
            var list = Ui.Col(6);
            foreach (var p in fits) list.AddChild(Choice(p));
            Body.AddChild(Ui.Scroll(list).Min(0, Math.Min(340, fits.Count * 74 + 4)));
        }
        Body.AddChild(Ui.Row(10, Ui.Button("Sorry, we have nothing suitable", () => Answer("")), Ui.Spring(), fits.Count > 0 ? Ui.Button("Recommend this", () => { if (_pick == "") G.Hud.Refused("Choose a product first."); else Answer(_pick); }, "main", "check") : null));
    }

    private Control Choice(ProductDef p)
    {
        var b = new Button { ToggleMode = true, ButtonPressed = _pick == p.Id, CustomMinimumSize = new Vector2(0, 68), FocusMode = FocusModeEnum.None };
        b.AddThemeStyleboxOverride("pressed", Ui.Box(new Color("17332f"), 8, Ui.Teal, 2, 12, 6));
        var row = Ui.Row(14, Ui.Photo(p.Id, 54), Ui.Col(1, Ui.Label(p.Name, 18, null, true), Ui.Line1(SpecText.Short(p), 15, Ui.Soft)).Wide().Mid(), Ui.Label($"{W.OnShelf(p.Id)} there", 15, Ui.Soft), Ui.Label(Money.Text(W.PriceOf(p.Id)), 20, Ui.Text, true).Min(110).Right());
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
        long price = W.PriceFor(u), net = (long)(c.Offer / (1 + W.TaxRate));
        Body.AddChild(Speech($"Would you take {Money.Text(c.Offer)} for it?"));
        Body.AddChild(Ui.Row(16, Ui.Photo(p.Id, 84), Ui.Col(5, Ui.Label(p.Name, 19, null, true), Line("Your price", Money.Text(price)), Line("Offer", $"{Money.Text(c.Offer)}  (−{Math.Round(100 - 100.0 * c.Offer / price)} %)", Ui.Gold, true), Line("Left for you after tax and cost", Money.Text(net - u.Cost), net > u.Cost ? Ui.Good : Ui.Bad)).Wide()));
        Body.AddChild(Ui.Row(10, Ui.Button("No, the price is firm", () => Answer(0)), Ui.Spring(), Ui.Button("Deal", () => Answer(1), "main", "check")));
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
        var facts = Ui.Col(6, Line("Job", job.Kind switch { "build" => "Build a new PC", "upgrade" => "Upgrade", _ => "Find the fault and repair it" }, null, true), Line("Ready by", $"{World.Weekdays[(job.DueDay - 1) % 7]}, day {job.DueDay}"));
        if (job.Kind == "build") { facts.AddChild(Line("Pays up to", Money.Text(job.Budget), Ui.Good, true)); facts.AddChild(Line("Deposit now", Money.Text(job.Budget / 5 / 1000 * 1000))); facts.AddChild(Line("Includes your work", Money.Text(job.Labour))); }
        else { facts.AddChild(Line("Your work", Money.Text(job.Labour), Ui.Good, true)); facts.AddChild(Line("Parts are paid extra, up to", Money.Text(job.Budget))); }
        Body.AddChild(Ui.Card(facts, 14));
        if (W.PcById(job.Pc) is { } pc) Body.AddChild(Ui.Card(Ui.Col(4, Ui.Label(W.Laptop(pc) ? "The laptop they brought" : "The PC they brought", 15, Ui.Soft), Ui.Label(string.Join(", ", new[] { "case", "cpu", "gpu" }.Select(s => W.PartOf(pc, s)?.Name).Where(n => n != null)) + (W.Laptop(pc) ? $", {W.RamOf(pc)} GB, {World.SizeText(W.StorageOf(pc))}" : ""), 17, null, false, true)), 14));
        int open = W.S.Jobs.Count(j => j.Status == "open");
        if (open > 0) Body.AddChild(Ui.Label($"You already have {open} open {(open == 1 ? "job" : "jobs")}.", 15, Ui.Soft));
        Body.AddChild(Ui.Row(10, Ui.Button("Not right now", () => { if (G.Do(Op.DeclineJob, Id)) G.Close(this); }), Ui.Spring(), Ui.Button("Accept the job", () => { if (G.Do(Op.AcceptJob, Id)) G.Close(this); }, "main", "check")));
    }
}

public partial class ReturnSheet(Game g, int customer) : ServiceSheet(g, customer)
{
    protected override void Fill()
    {
        if (C is not { } c || c.Wants.Count == 0) return;
        var p = W.Data.P(c.Wants[0].Brand);
        string why = c.Wants[0].Fits;
        bool faulty = !why.StartsWith("I changed") && !why.StartsWith("It isn't");
        Body.AddChild(Speech($"I'd like to return this {p.Model}. {why}"));
        Body.AddChild(Ui.Row(16, Ui.Photo(p.Id, 84), Ui.Col(5, Ui.Label(p.Name, 19, null, true), Line("They paid", Money.Text(c.Offer)), Line("More of these in stock", W.WebStock(p.Id).ToString()), Ui.Label(faulty ? "It is faulty. The law is on their side, and your supplier pays most of it back." : "Nothing is wrong with it. You may refuse, but kindness gets around.", 15, Ui.Soft, false, true)).Wide()));
        Body.AddChild(Ui.Row(10, Ui.Button("Refuse", () => Choose(3), "danger"), Ui.Spring(), Ui.Button("Give a new one", () => Choose(2)), Ui.Button($"Refund {Money.Text(c.Offer)}", () => Choose(1), "main")));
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
            side.AddChild(Speech("Hello, I ordered something online and would like to pick it up."));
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
            side.AddChild(Speech(pc != null && W.Laptop(pc) ? "Hi, you said my laptop is ready?" : "Hi, you said my PC is ready?"));
            if (job.Fault is not ("none" or "")) side.AddChild(Ui.Card(Ui.Col(4, Ui.Label("What was wrong", 15, Ui.Soft), Ui.Label(World.FaultText(job.Fault), 17, null, false, true)), 14));
            if (pc != null) side.AddChild(Ui.Row(8, Ui.Icon(pc.Tested ? "check" : "alert", 18, pc.Tested ? Ui.Good : Ui.Gold), Ui.Label(pc.Tested ? "Tested, everything works." : "Nobody tested it after the work.", 16, pc.Tested ? Ui.Soft : Ui.Gold, false, true).Wide()));
            long due = W.JobPrice(job) - job.Deposit;
            side.AddChild(Ui.Row(10, Ui.Label("To pay now", 18, Ui.Soft).Wide(), Ui.Label(Money.Text(due), 26, Ui.Good, true)));
        }
        side.AddChild(Ui.Spring());
        side.AddChild(Ui.Row(10, Ui.Spring(), Ui.Button("Hand it over", () => { if (G.Do(Op.HandOver, Id)) G.Close(this); }, "main", "check")));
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
    public override void _Process(double delta) { base._Process(delta); if (P is { } s && _now != null && IsInstanceValid(_now) && _now.Text != s.Status) _now.Text = s.Status; }

    protected override void Fill()
    {
        if (P is not { } s) { G.Close(this); return; }
        var role = World.RoleOf(s.Role);
        Body.AddChild(Ui.Row(10, s.Rank > 0 ? Ui.Icon("medal", 22, Ui.Gold) : null, Ui.Chip(World.TitleOf(s), s.Rank > 0 ? Ui.Gold : Ui.Teal, 16), _now = Ui.Label(s.Status, 17, Ui.Soft)));
        Body.AddChild(Ui.Label(role.Text, 16, Ui.Soft, false, true));
        Control Meter(string name, double v, Color c, string text) => Ui.Row(12, Ui.Label(name, 17, Ui.Soft).Min(90), Ui.Bar(v, 100, c, 10), Ui.Label(text, 16).Min(60).Right());
        Body.AddChild(Ui.Card(Ui.Col(8, Meter("Skill", s.Skill * 10, Ui.Blue, $"{s.Skill} / 10"), Meter("Mood", s.Morale, s.Morale > 50 ? Ui.Good : s.Morale > 25 ? Ui.Gold : Ui.Bad, $"{s.Morale:0} %"), Meter("Energy", s.Energy, Ui.Gold, $"{s.Energy} %"), Line("Wage per day", Money.Text(s.Wage))), 14));
        var (words, tone) = W.Verdict(s);
        var c = tone < 0 ? Ui.Gold : tone > 0 ? Ui.Good : Ui.Soft;
        Body.AddChild(Ui.Col(3, Ui.Label(Results(s), 16, Ui.Soft, false, true), Ui.Row(8, Ui.Icon(tone < 0 ? "alert" : "check", 17, c), Ui.Label(words, 16, c, false, true).Wide())));
        if (s.Role == "cashier")
        {
            var row = Ui.Row(8, Ui.Label("Works at", 17, Ui.Soft));
            void Post(string text, int id) { var b = Ui.Button(text, () => { G.Do(Op.SetPost, staff, id); Refill(); }); if (s.Post == id) b.AddThemeStyleboxOverride("normal", Ui.Box(new Color("17332f"), 8, Ui.Teal, 2, 14, 8)); row.AddChild(b); }
            Post("Any counter", 0);
            int n = 1;
            foreach (var t in W.S.Tills) Post(W.Data.F(W.FurnitureById(t.Id)!.Def).Kind == "service" ? "Service counter" : $"Till {n++}", t.Id);
            Body.AddChild(row);
        }
        Body.AddChild(Ui.Row(10, Ui.Button("Let go", () => { if (G.Do(Op.Dismiss, staff)) G.Close(this); }, "danger"), Ui.Spring(), W.Check(G.S.Me, new Cmd(Op.Promote, staff)) == null ? Ui.Button("Promote", () => AskPromote(G, s), "", "medal") : null, Ui.Button("Raise +8 %", () => { G.Do(Op.Raise, staff); Refill(); }), s.Skill < 10 ? Ui.Button($"Training {Money.Text(World.TrainingCost(s))}", () => { G.Do(Op.Train, staff); Refill(); }, "main", "cap") : null));
    }

    /// <summary>What somebody got done, in a line.</summary>
    public static string Results(Staff s)
    {
        if (s.DoneInAll == 0) return "No results yet";
        int load = World.LoadOf(s);
        bool today = s.Shift >= 12 || s.LastLoad < 0;
        int n = today ? s.Done : s.LastDone;
        return $"{n:N0} {World.Output(s, n)} {(today ? "today" : "on the last day")} · {s.DoneInAll:N0} in all{(load < 0 ? "" : load >= 97 ? " · busy all the time" : $" · busy {load} % of the time")}";
    }

    public static void AskPromote(Game g, Staff s)
    {
        string id = s.Name.Split(' ')[0], next = s.Role == "manager" ? "general manager" : "senior " + World.RoleOf(s.Role).Name.ToLowerInvariant();
        g.Open(new AskSheet(g, $"Make {id} {next}?", $"{id} will work faster, make fewer mistakes, and teach colleagues in the same job. The wage rises from {Money.Round(s.Wage)} to {Money.Round((long)(s.Wage * World.SeniorRaise / 100) * 100)} a day.", "Promote", () => g.Do(Op.Promote, s.Id), "main", "medal"));
    }
}

/// <summary>Short technical descriptions of products.</summary>
public static class SpecText
{
    /// <summary>A price compared with the market, in a word and a colour.</summary>
    public static (string Text, Color Color) Judge(double ratio) => ratio switch { < 0.90 => ("bargain", Ui.Good), < 0.98 => ("cheap", Ui.Good), < 1.06 => ("fair", Ui.Teal), < 1.16 => ("a bit high", Ui.Gold), < 1.30 => ("expensive", Ui.Coral), _ => ("far too high", Ui.Bad) };

    public static string Warranty(ProductDef p) => p.WarrantyDays >= 365 ? $"{p.WarrantyDays / 365} {(p.WarrantyDays < 730 ? "year" : "years")}" : $"{p.WarrantyDays} days";

    /// <summary>What drives a price right now, in a sentence.</summary>
    public static string Mood(World w, ProductDef p)
    {
        var m = w.Market(p.Id); var (d, s) = w.Pull(p, w.S.Day);
        if (!w.Launched(p)) return $"Comes out on {World.Weekdays[(w.LaunchDay(p) - 1) % 7]}, day {w.LaunchDay(p)}.";
        if (w.Fresh(p)) return "Just came out. Everybody asks for it.";
        if (w.Newer(p) is { } next) return $"The {next.Model} has taken its place; it keeps getting cheaper.";
        return s < 0.8 ? "Hard to get at the moment." : s > 1.3 ? "There is too much of it around." : d > 1.3 ? "Everybody wants it." : d < 0.8 ? "Hardly anyone asks for it." : m.Life < 0.8 ? "Getting old; the price keeps sinking." : "Supply and demand are in balance.";
    }

    /// <summary>The data sheet of a product, line by line.</summary>
    public static List<(string Name, string Value)> Facts(ProductDef p)
    {
        var s = p.Spec; var l = new List<(string, string)>();
        void Add(string name, string value) => l.Add((name, value));
        switch (p.Category)
        {
            case "cpu": Add("Socket", s.Socket); Add("Cores", $"{s.Cores}"); Add("Memory", s.Mem); Add("Power", $"{s.Watts} W"); Add("Built-in graphics", s.Igpu ? "yes" : "no"); Add("Speed", $"{s.Perf} points"); break;
            case "gpu": Add("Video memory", $"{s.Vram} GB"); Add("Length", $"{s.LengthMm} mm"); Add("Power", $"{s.Watts} W"); Add("Speed", $"{s.Perf} points"); break;
            case "motherboard": Add("Size", s.Form); Add("Socket", s.Socket); Add("Memory", $"{s.Mem}, {s.MemSlots} slots"); Add("M.2 slots", $"{s.M2}"); Add("For processors up to", $"{s.MaxCpuWatts} W"); break;
            case "ram": Add("Capacity", $"{World.SizeText(s.SizeGb)} ({s.Sticks} × {s.SizeGb / Math.Max(1, s.Sticks)} GB)"); Add("Type", $"{s.Mem}, {s.Speed} MT/s"); break;
            case "ssd": Add("Capacity", World.SizeText(s.SizeGb)); Add("Type", s.Kind == "M2" ? "M.2" : "2.5 inch SATA"); if (s.Speed > 0) Add("Reads up to", $"{s.Speed:N0} MB/s"); break;
            case "hdd": Add("Capacity", World.SizeText(s.SizeGb)); Add("Type", "3.5 inch SATA"); break;
            case "psu": Add("Power", $"{s.Watts} W"); Add("Efficiency", $"{s.Efficiency} %"); Add("Cables", s.Modular ? "modular" : "fixed"); break;
            case "fan": Add("Size", $"{s.SizeMm} mm"); Add("Fans in the box", $"{Math.Max(1, s.Count)}"); break;
            case "case": Add("Boards", string.Join(", ", s.Forms)); Add("Graphics card up to", $"{s.GpuMaxMm} mm"); Add("Cooler up to", $"{s.CoolerMaxMm} mm high"); if (s.RadMm > 0) Add("Radiator up to", $"{s.RadMm} mm"); break;
            case "cooler": Add("Type", s.Kind == "Air" ? "air" : "water"); Add(s.Kind == "Air" ? "Height" : "Radiator", s.Kind == "Air" ? $"{s.HeightMm} mm" : $"{s.RadMm} mm"); Add("Cools up to", $"{s.CoolWatts} W"); break;
            case "monitor": Add("Size", $"{s.Inches} inch"); Add("Resolution", s.Res); Add("Refresh rate", $"{s.Hz} Hz"); break;
            case "chair": int kind = p.Look.GetProperty("Style").GetInt32(); Add("Back", kind == 0 ? "mesh" : "reclines to 155 degrees"); Add("Arms", kind == 2 ? "move four ways" : kind == 1 ? "adjustable height" : "fixed"); Add("Seat height", "42 to 52 cm"); Add("Carries up to", $"{(kind == 0 ? 120 : kind == 1 ? 130 : 160)} kg"); break;
            case "laptop": Add("Screen", $"{s.Inches} inch"); Add("Memory", $"{s.SizeGb} GB"); Add("Drive", World.SizeText(s.Ssd)); break;
            case "mobile": if (s.Kind == "SODIMM") { Add("Capacity", $"{s.SizeGb} GB ({s.Sticks} × {s.SizeGb / Math.Max(1, s.Sticks)} GB)"); Add("Type", $"{s.Mem} SO-DIMM"); } Add("Fits", "all laptops from 14 to 16 inch"); break;
        }
        return l;
    }

    public static string Short(ProductDef p)
    {
        var s = p.Spec;
        string size = s.SizeGb > 0 ? World.SizeText(s.SizeGb) : "";
        return p.Category switch
        {
            "cpu" => $"{s.Cores} cores, socket {s.Socket}, {s.Watts} W{(s.Igpu ? ", graphics built in" : "")}", "gpu" => $"{s.Vram} GB video memory, {s.Watts} W, {s.LengthMm} mm long", "motherboard" => $"{s.Form}, socket {s.Socket}, {s.Mem}, {s.MemSlots} memory slots, {s.M2} × M.2",
            "ram" => $"{size} {s.Mem} ({s.Sticks} × {s.SizeGb / Math.Max(1, s.Sticks)} GB), {s.Speed} MT/s", "ssd" => $"{size}, {(s.Kind == "M2" ? "M.2 drive" : "2.5 inch SATA")}", "hdd" => $"{size} hard drive", "psu" => $"{s.Watts} W{(s.Modular ? ", modular cables" : "")}",
            "case" => $"for {string.Join(", ", s.Forms)}; cards up to {s.GpuMaxMm} mm", "cooler" => s.Kind == "Air" ? $"air cooler, {s.HeightMm} mm high, up to {s.CoolWatts} W" : $"water cooler, {s.RadMm} mm radiator, up to {s.CoolWatts} W", "monitor" => $"{s.Inches} inch, {s.Res}, {s.Hz} Hz",
            "mobile" when s.Kind == "SODIMM" => $"{s.SizeGb} GB {s.Mem} for laptops ({s.Sticks} × {s.SizeGb / Math.Max(1, s.Sticks)} GB)",
            _ => p.Tagline,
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
        Body.AddChild(Ui.Row(10, Ui.Spring(), Ui.Button("Cancel", () => G.Close(this)), Ui.Button(yes, () => { G.Close(this); act(); }, kind)));
    }
}
