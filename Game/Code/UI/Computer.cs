using Godot;
using PCShop.Play;
using PCShop.Sim;

namespace PCShop.UI;

/// <summary>The shop computer: everything one can plan, order and look up. One page per subject.</summary>
public partial class Computer(Game g, string page = "") : Sheet(g), IPaged
{
    private static string _last = "Overview";
    private string _page = page == "" ? _last : page;
    private VBoxContainer _nav = null!, _content = null!;
    private Label _money = null!, _date = null!;
    private bool _dirty;
    private double _wait;
    private readonly Dictionary<string, int> _scrolled = [];
    private ScrollContainer? _scroll;

    private static readonly (string Name, string Icon)[] Pages =
    [
        ("Overview", "home"), ("Products", "tag"), ("Suppliers", "truck"), ("Market", "trend"), ("Online store", "globe"), ("Companies", "briefcase"), ("Workshop", "wrench"), ("Staff", "users"), ("Finance", "bank"), ("Shop", "shop"), ("Reviews", "star"), ("Handbook", "book"),
    ];

    public override bool Pauses => true;
    protected override float Wide => 1500;
    protected override string Title => _page;
    protected override string Symbol => Pages.First(p => p.Name == _page).Icon;
    protected override float Shade => 0.55f;

    protected override void Fill()
    {
        _nav = Ui.Col(4).Min(196);
        _content = Ui.Col(14).Wide().Tall();
        _money = Ui.Label("", 20, null, true).Right(); _date = Ui.Label("", 16, Ui.Soft).Right();
        Body.AddChild(Ui.Row(22, _nav, new VSeparator(), _content).Min(0, 716));
        // Date and money sit in the title bar.
        var bar = Heading.GetParent(); if (_date.GetParent() == null) { bar.AddChild(_date); bar.AddChild(Ui.Gap(8)); bar.AddChild(_money); bar.MoveChild(_date, 2); bar.MoveChild(bar.GetChild(bar.GetChildCount() - 2), 3); bar.MoveChild(_money, 4); }
        Build();
    }

    public void Go(string to) { Remember(); _page = _last = to; Heading.Text = to; ((TextureRect)Heading.GetParent().GetChild(0)).Texture = Icons.Get(Symbol); Build(); }

    private bool Locked(string name) => !W.S.Sandbox && W.S.Level < name switch { "Online store" => World.WebLevel, "Staff" => World.StaffLevel, "Companies" => World.ContractLevel, _ => 0 };

    /// <summary>The next page that is open already, for the shoulder buttons of a controller.</summary>
    public void Leaf(int by)
    {
        int at = Array.FindIndex(Pages, p => p.Name == _page);
        do at = (at + by + Pages.Length) % Pages.Length; while (Locked(Pages[at].Name));
        Ui.Click?.Invoke();
        Go(Pages[at].Name);
    }

    private void Remember() { if (_scroll != null && IsInstanceValid(_scroll)) _scrolled[_page] = _scroll.ScrollVertical; }

    /// <summary>Builds the page again, at the same place.</summary>
    private void Again() { Remember(); Build(); }

    private bool Do(Op op, int a = 0, int b = 0, float x = 0, float z = 0, string s = "", long n = 0, int c = 0) { bool ok = G.Do(op, a, b, c, x, z, s, n); if (ok) Again(); return ok; }

    private void Build()
    {
        _last = _page; _dirty = false; _wait = 1.2; _scroll = null; Live.Clear();
        _money.Text = Money.Full(W.S.Cash); _money.AddThemeColorOverride("font_color", W.S.Cash < 0 ? Ui.Bad : Ui.Text);
        _date.Text = $"{W.Weekday}, day {W.S.Day} · {W.ClockText}";
        Ui.Clear(_nav);
        foreach (var (name, icon) in Pages)
        {
            int n = name switch { "Overview" => W.S.Letters.Count, "Suppliers" => W.S.Complaints.Count(q => q.Found), "Companies" => W.S.Contracts.Count(q => q.Status == "offer"), "Online store" => W.S.WebOrders.Count(o => o.Status is "new" or "packing"), "Workshop" => W.S.Jobs.Count(j => j.Status == "open"), _ => 0 };
            bool locked = Locked(name);
            string to = name;
            var b = Ui.Button("", () => Go(to), "flat").Min(196, 44);
            if (name == _page) b.AddToGroup("start");
            if (name == _page) b.AddThemeStyleboxOverride("normal", Ui.Box(new Color(Ui.Teal, 0.16f), 8, new Color(Ui.Teal, 0.5f), 1, 10, 6));
            var row = Ui.Pad(Ui.Row(12, Ui.Icon(locked ? "lock" : icon, 20, name == _page ? Ui.Teal : locked ? Ui.Faint : Ui.Soft), Ui.Label(name, 17, locked ? Ui.Faint : null, name == _page).Wide(), n > 0 ? Ui.Chip(n.ToString(), Ui.Gold, 14) : null), 12, 4);
            Quiet(row); Ui.Full(row); b.AddChild(row);
            _nav.AddChild(b);
        }
        _nav.AddChild(Ui.Spring());
        var (text, op) = G.SignAction;
        if (W.S.Phase == Phase.Closing) _nav.AddChild(Ui.Label("The last customers are still in the shop.", 14, Ui.Soft, false, true));
        else _nav.AddChild(Ui.Button(text, () => { if (op == Op.EndDay) G.Open(new EndDaySheet(G)); else Do(op); }, op == Op.CloseShop ? "" : "main", op == Op.EndDay ? "moon" : op == Op.OpenShop ? "door" : "lock"));
        Ui.Clear(_content);
        switch (_page)
        {
            case "Overview": Overview(); break; case "Products": Products(); break; case "Suppliers": SupplierPage(); break; case "Market": MarketPage(); break; case "Online store": Online(); break; case "Companies": Companies(); break; case "Workshop": Workshop(); break;
            case "Staff": StaffPage(); break; case "Finance": Finance(); break; case "Shop": ShopPage(); break; case "Reviews": Reviews(); break; default: Handbook(); break;
        }
    }

    private static void Quiet(Control c) { c.MouseFilter = MouseFilterEnum.Ignore; foreach (var k in c.GetChildren().OfType<Control>()) Quiet(k); }

    public override void Happened(SimEvent e) { if (e.Kind is "sale" or "delivery" or "weborder" or "job" or "jobdone" or "review" or "courier" or "hired" or "open" or "close" or "night" or "ordered" or "stock" or "take" or "letter" or "contract" or "regular" or "bought" or "driver" or "inspection") _dirty = true; }

    public override void Applied(bool mine) { base.Applied(mine); _dirty = true; if (mine) _wait = 0; }

    public override void _Process(double delta)
    {
        _wait -= delta;
        if (!_dirty || _wait > 0 || GetViewport().GuiGetFocusOwner() is LineEdit || Input.IsMouseButtonPressed(MouseButton.Left)) return;
        Again();
    }

    // ---- pieces used on many pages

    /// <summary>A scrolling area that stays where it was when the page is built again.</summary>
    private void Scrolling(Control inside)
    {
        _scroll = Ui.Scroll(Ui.Pad(inside, 0, 0, 14, 0));
        _content.AddChild(_scroll);
        if (_scrolled.TryGetValue(_page, out int y) && y > 0) { var s = _scroll; Callable.From(() => { if (IsInstanceValid(s)) s.ScrollVertical = y; }).CallDeferred(); }
    }

    private static PanelContainer Tile(string label, string value, string under = "", Color? tone = null)
        => Ui.Card(Ui.Col(1, Ui.Label(label, 15, Ui.Soft), Ui.Label(value, 28, tone, true), under == "" ? null : Ui.Label(under, 14, Ui.Faint)), 16).Wide();

    private static Control Head(string text, string under = "") => Ui.Col(-1, Ui.Label(text, 19, null, true), under == "" ? null : Ui.Label(under, 15, Ui.Soft, false, true));

    /// <summary>Buttons to filter by group of products.</summary>
    private Control Tabs(IEnumerable<string> names, string now, Action<string> set)
    {
        var f = new HFlowContainer(); f.AddThemeConstantOverride("h_separation", 4); f.AddThemeConstantOverride("v_separation", 4);
        foreach (string n in names)
        {
            string to = n;
            var b = Ui.Button(n, () => { set(to); _scrolled.Remove(_page); if (_scroll != null) _scroll.ScrollVertical = 0; Again(); }, "flat");
            b.AddThemeFontSizeOverride("font_size", 15);
            if (n == now) b.AddThemeStyleboxOverride("normal", Ui.Box(new Color(Ui.Teal, 0.18f), 8, Ui.Teal, 1, 10, 5));
            f.AddChild(b);
        }
        return f;
    }

    private static readonly (string Name, string[] Categories)[] Groups =
    [
        ("All", []), ("Processors", ["cpu"]), ("Graphics", ["gpu"]), ("Boards", ["motherboard"]), ("Memory", ["ram"]), ("Drives", ["ssd", "hdd"]), ("Power, cases, cooling", ["psu", "case", "cooler", "fan", "paste"]),
        ("Screens, PCs", ["monitor", "laptop", "desktop"]), ("Laptop parts", ["mobile"]), ("Input, sound", ["keyboard", "mouse", "mousepad", "headset", "speaker", "microphone", "webcam", "controller"]), ("Chairs", ["chair"]), ("Cables, network", ["cable", "adapter", "networking", "ups", "accessory", "tool", "software"]),
    ];
    private static string _group = "All", _find = "", _show = "In stock";

    private bool InGroup(ProductDef p)
    {
        if (_find != "" && !p.Name.Contains(_find, StringComparison.OrdinalIgnoreCase) && !GameData.CategoryName(p.Category).Contains(_find, StringComparison.OrdinalIgnoreCase)) return false;
        if (_group == "All") return true;
        var own = Groups.First(x => x.Name == _group).Categories;
        return own.Contains(p.Category) || _group == Groups[^1].Name && !Groups.Any(x => x.Categories.Contains(p.Category));
    }

    private LineEdit Search()
    {
        var e = Ui.Typed(new LineEdit { Text = _find, PlaceholderText = "Search", CustomMinimumSize = new Vector2(190, 38), ClearButtonEnabled = true, SizeFlagsVertical = SizeFlags.ShrinkBegin });
        e.TextChanged += t => { _find = t.Trim(); _scrolled.Remove(_page); FillList?.Invoke(); };
        return e;
    }
    /// <summary>Fills only the list of the current page, so that typing in the search box is not interrupted.</summary>
    private Action? FillList;

    // ---- overview

    private void Overview()
    {
        var t = W.S.Today;
        long sales = Income(t), before = W.S.Days.Count > 0 ? Income(W.S.Days[^1]) : 0;
        _content.AddChild(Ui.Row(12,
            Tile("Sales today", Money.Round(sales), W.S.Days.Count > 0 ? $"Yesterday {Money.Round(before)}" : "Your first day"),
            Tile("Visitors today", t.Visitors.ToString(), $"{t.Buyers} bought something"),
            Tile("In the bank", Money.Round(W.S.Cash), $"Fixed costs about {Money.Round(Fixed())} a day", W.S.Cash < 0 ? Ui.Bad : null),
            Tile("Rating", $"{W.S.Rating:0.0}", $"{W.S.Reviews.Count} reviews")));
        var left = Ui.Col(8);
        foreach (var l in W.S.Letters.ToList()) left.AddChild(LetterCard(l));
        if (W.S.Letters.Count > 0) left.AddChild(Ui.Gap(0, 6));
        left.AddChild(Head("What needs you"));
        var todo = Todo();
        foreach (var (icon, tone, text, action, act) in todo.Take(8))
            left.AddChild(Ui.Card(Ui.Row(12, Ui.Icon(icon, 20, tone), Ui.Label(text, 16, null, false, true).Wide(), action == "" ? null : Ui.Button(action, act)), 10));
        if (todo.Count == 0) left.AddChild(Ui.Card(Ui.Row(12, Ui.Icon("check", 20, Ui.Good), Ui.Label("Nothing urgent. A good moment to look after customers.", 16, null, false, true).Wide()), 12));
        var days = W.S.Days.TakeLast(14).ToList();
        var chart = new ColumnChart { Values = [.. days.Select(d => (double)Income(d))], Label = i => $"{World.Weekdays[(days[i].Day - 1) % 7]}, day {days[i].Day}", Short = i => days[i].Day.ToString(), CustomMinimumSize = new Vector2(0, 210) };
        var right = Ui.Col(12, Ui.Card(Ui.Col(6, Head("Sales per day", "The last two weeks"), chart), 14), Ui.Card(NewsList(3), 14));
        var row = Ui.Row(16, left.Wide(), right.Wide(1.15f));
        Scrolling(row);
    }

    public static long Income(DayStats d) { long n = 0; foreach (string k in new[] { "sales", "online", "services", "contracts" }) if (d.Money.GetValueOrDefault(k) is > 0 and var v) n += v; return n; }
    /// <summary>What a day earned after the goods sold and all running costs. Buying stock, furniture and loans are not costs of the day.</summary>
    public static long Profit(DayStats d)
    {
        long n = -d.CostOfGoods;
        foreach (var (k, v) in d.Money) if (k is not ("stock" or "tradein" or "furniture" or "building" or "loan" or "reward" or "training")) n += v;
        return n;
    }
    private long Fixed() => World.Rent[W.S.Stage] + W.Utilities() + W.WagesToday() + W.S.Loans.Sum(l => l.PerDay) + (W.S.Insured ? W.InsuranceFee() : 0);

    private List<(string Icon, Color Tone, string Text, string Action, Action Act)> Todo()
    {
        var l = new List<(string, Color, string, string, Action)>();
        void Page(string icon, Color c, string text, string to) => l.Add((icon, c, text, "Open", () => Go(to)));
        if (W.S.Cash < 0) Page("alert", Ui.Bad, "Your account is overdrawn. Sell stock, or ask the bank for a loan.", "Finance");
        int late = W.S.WebOrders.Count(o => o.Status is "new" or "packing" && o.ShipBy <= W.S.Day), due = W.S.Jobs.Count(j => j.Status == "open" && j.DueDay <= W.S.Day);
        if (late > 0) Page("globe", Ui.Gold, $"{late} online {(late == 1 ? "order has" : "orders have")} to leave today.", "Online store");
        if (due > 0) Page("wrench", Ui.Gold, $"{due} workshop {(due == 1 ? "job is" : "jobs are")} due today.", "Workshop");
        int bad = W.S.Complaints.Count(q => q.Found);
        if (bad > 0) Page("truck", Ui.Coral, bad == 1 ? "Something is wrong with a delivery. Tell the supplier in time." : $"{bad} cartons were not as they should be. Tell the supplier in time.", "Suppliers");
        foreach (var q in W.S.Contracts)
        {
            if (q.Status == "offer") Page("briefcase", Ui.Gold, $"{q.Company} would like to order for {Money.Text(q.Price)}.", "Companies");
            else if (q.Status == "open" && q.DueDay <= W.S.Day + 1) Page("briefcase", Ui.Gold, $"The order for {q.Company} has to be complete {(q.DueDay <= W.S.Day ? "today" : "tomorrow")}.", "Companies");
        }
        int outside = W.S.Cartons.Count(k => k.Holder == 0 && k.Rack == 0 && k.Z > 0 && k.Units.Count > 0);
        if (outside > 0) l.Add(("box", Ui.Gold, $"{outside} {(outside == 1 ? "carton stands" : "cartons stand")} on the pavement. Bring {(outside == 1 ? "it" : "them")} inside.", "", () => { }));
        var known = W.S.Prices.Keys.Where(W.Data.HasProduct).ToList();
        var gone = known.Where(p => W.Owned(p) == 0 && W.Ordered(p) == 0 && W.S.Days.TakeLast(7).Any(d => d.SoldByProduct.ContainsKey(p))).ToList();
        if (gone.Count > 0) Page("cart", Ui.Coral, $"Sold out: {string.Join(", ", gone.Take(3).Select(p => W.Data.P(p).Name))}{(gone.Count > 3 ? $" and {gone.Count - 3} more" : "")}.", "Suppliers");
        var hidden = W.S.Units.Where(u => u.At == Place.Carton && u.Reserved == 0).Select(u => u.Product).Distinct().Where(p => W.OnShelf(p) == 0).ToList();
        var homeless = hidden.Select(W.Data.P).Where(p => W.MissingShelf(p) != null).ToList();
        hidden.RemoveAll(id => homeless.Exists(p => p.Id == id));
        if (homeless.Count > 0 && W.MissingShelf(homeless[0]) is { } shelf) l.Add(("hammer", Ui.Blue, $"{homeless[0].Name} is too big for your shelves. To sell it you need a {shelf.Name.ToLowerInvariant()}.", "Buy one", () => { G.CloseAll(); G.Enter(new Play.BuildMode(shelf.Id)); }));
        if (hidden.Count > 0) l.Add(("tag", Ui.Blue, $"In the store room but not on a shelf: {string.Join(", ", hidden.Take(3).Select(p => W.Data.P(p).Name))}{(hidden.Count > 3 ? $" and {hidden.Count - 3} more" : "")}.", "", () => { }));
        var unhappy = W.S.Staff.Where(s => s.Morale < 30).ToList();
        if (unhappy.Count > 0) Page("sad", Ui.Coral, $"{unhappy[0].Name} is unhappy and may quit.", "Staff");
        var lost = Lost(W.S.Days.TakeLast(1).Append(W.S.Today)).FirstOrDefault();
        if (lost.N >= 3) Page("info", Ui.Blue, $"{lost.N} shoppers left lately: {lost.Reason.ToLowerInvariant()}{(lost.Category == "" ? "" : ", " + GameData.InText(lost.Category))}.", "Products");
        return l;
    }

    /// <summary>Why people left without buying, most common first.</summary>
    public static List<(string Reason, string Category, int N)> Lost(IEnumerable<DayStats> days) => [.. days.SelectMany(d => d.Lost).GroupBy(x => x.Key).Select(x => { string[] k = x.Key.Split('|'); return (k[0], k.Length > 1 ? k[1] : "", x.Sum(v => v.Value)); }).OrderByDescending(x => x.Item3).ThenBy(x => x.Item1, StringComparer.Ordinal)];

    private Control NewsList(int most)
    {
        var c = Ui.Col(10, Head("News"));
        var list = W.S.News.Where(n => n.EndDay >= W.S.Day).OrderByDescending(n => n.Day).Take(most).ToList();
        if (list.Count == 0) c.AddChild(Ui.Label("A quiet week. No news that would move prices.", 16, Ui.Soft, false, true));
        foreach (var n in list)
        {
            var chips = Ui.Row(6);
            void Chip(string text, Color col) => chips.AddChild(Ui.Chip(text, col, 13));
            string what = n.Category == "" ? "" : string.Join(", ", n.Category.Split(',').Take(3).Select(x => GameData.CategoryName(x))) + ": ";
            if (n.Products != "") what = n.Shows == n.Products ? "" : W.Data.P(n.Products.Split(',')[0]).Model + ": ";
            if (n.Demand > 1.01) Chip(what + "more demand", Ui.Good); if (n.Demand < 0.99) Chip(what + "less demand", Ui.Coral); if (n.Supply < 0.99) Chip(what + "scarce, dearer", Ui.Coral); if (n.Supply > 1.01) Chip(what + "cheaper", Ui.Blue);
            if (n.Visitors > 1.01) Chip("more visitors", Ui.Good); if (n.Visitors < 0.99) Chip("fewer visitors", Ui.Coral);
            var item = Ui.Col(3, Ui.Row(8, Ui.Label(n.Title, 17, null, true, true).Wide(), Ui.Label(n.Kind == "soon" ? "" : n.Day > W.S.Day ? "from tomorrow" : n.EndDay == W.S.Day ? "last day" : $"{n.EndDay - W.S.Day + 1} more days", 14, Ui.Faint)), Ui.Label(n.Text, 15, Ui.Soft, false, true), chips);
            if (n.Shows == "") { c.AddChild(item); continue; }
            var shown = W.Data.P(n.Shows);
            c.AddChild(new ClickRow(Ui.Row(12, Ui.Photo(shown.Id, 64), item.Wide()), () => G.Open(new ProductSheet(G, shown)), false, 8));
        }
        return c;
    }
}
