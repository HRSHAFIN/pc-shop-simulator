using Godot;
using PCShop.Play;
using PCShop.Sim;

namespace PCShop.UI;

// Pages about goods: prices, ordering and the market.
public partial class Computer
{
    private int Sold(string p, int days) => W.S.Days.TakeLast(days).Sum(d => d.SoldByProduct.GetValueOrDefault(p)) + W.S.Today.SoldByProduct.GetValueOrDefault(p);
    private bool Locked(ProductDef p) => p.UnlockLevel > W.S.Level && !W.S.Sandbox;

    /// <summary>Change of the market price over the last week, in percent.</summary>
    private static double Week(MarketItem m) => m.History.Count < 2 ? 0 : 100.0 * m.History[^1] / m.History[Math.Max(0, m.History.Count - 8)] - 100;
    private static Control Trend(double percent)
    {
        bool up = percent >= 0; string t = Math.Abs(percent) < 0.5 ? T("computer.steady") : $"{Math.Abs(percent):0.#} %";
        return Math.Abs(percent) < 0.5 ? Ui.Row(4, Ui.Spring(), Ui.Label(t, 15, Ui.Faint)) : Ui.Row(4, Ui.Spring(), Ui.Icon(up ? "up" : "down", 14, up ? Ui.Coral : Ui.Good), Ui.Label(t, 15, Ui.Soft)).Tip(up ? T("computer.dearer-than-a-week-ago") : T("computer.cheaper-than-a-week-ago"));
    }

    private Control Named(ProductDef p, string? under = null, float photo = 42, Color? tone = null) => Ui.Row(12, Ui.Photo(p.Id, photo), Ui.Col(-2, Ui.Line1(p.Name, 17, null, true), Ui.Line1(under ?? SpecText.Short(p), 14, tone ?? Ui.Soft)).Wide().Mid(), Age(p)?.Mid());

    /// <summary>Marks models that are new, or not on sale yet.</summary>
    private Control? Age(ProductDef p) => !W.Launched(p) ? Ui.Chip(T("computer.from-day", W.LaunchDay(p)), Ui.Gold, 13).Tip(T("computer.you-can-order-it-already")) : W.Fresh(p) ? Ui.Chip(T("computer.new-model"), Ui.Teal, 13) : null;

    // ---- products and prices

    private void Products()
    {
        var list = Ui.Col(5);
        var count = Ui.Label("", 15, Ui.Faint);
        void Fill()
        {
            Ui.Clear(list);
            var all = W.Data.Products.Where(InGroup).Where(W.Announced).Where(p => _show switch { "stock" => W.Owned(p.Id) > 0, "soldout" => W.Owned(p.Id) == 0 && (W.S.Prices.ContainsKey(p.Id) || Sold(p.Id, 60) > 0), "offer" => W.S.Sale.GetValueOrDefault(p.Id) > 0, _ => true }).ToList();
            count.Text = T("computer.products", all.Count);
            foreach (var p in all) list.AddChild(PriceRow(p));
            if (all.Count == 0) list.AddChild(Ui.Card(Ui.Label(_show == "stock" ? T("computer.you-own-nothing-of-this") : T("computer.nothing-here"), 16, Ui.Soft), 16));
        }
        FillList = Fill;
        var all = Ui.Row(6, Ui.Label(T("computer.all-shown-to"), 15, Ui.Soft));
        foreach (int by in new[] { -5, 0, 5, 10 })
        {
            int percent = by;
            var b = Ui.Button(by == 0 ? T("computer.at-market") : $"{(by > 0 ? "+" : "−")}{Math.Abs(by)} %", () => PriceAll(percent), "flat").Tip(by == 0 ? T("computer.sets-every-price-in-this-2") : by > 0 ? T("computer.sets-every-price-above", by) : T("computer.sets-every-price-below", -by));
            b.AddThemeFontSizeOverride("font_size", 15);
            all.AddChild(b);
        }
        _content.AddChild(Tabs(Groups, _group, x => _group = x));
        _content.AddChild(Ui.Row(12, Search(), Tabs([("stock", T("filter.stock")), ("soldout", T("filter.soldout")), ("offer", T("filter.offer")), ("all", T("filter.all"))], _show, x => _show = x).Wide(), count, all));
        _content.AddChild(Table.Heads(14, (T("computer.product"), 0), (T("computer.head-shelf"), 44), (T("computer.head-store"), 44), (T("computer.head-coming"), 54), (T("computer.sold-7-days"), 78), (T("computer.head-market"), 80), (T("computer.7-days"), 66), (T("common.your-price"), 176), (T("computer.left-each"), 72), ("", 92)));
        Fill();
        Scrolling(list);
    }

    private void PriceAll(int percent)
    {
        int n = 0;
        foreach (var p in W.Data.Products.Where(InGroup).Where(p => _show == "all" ? W.S.Prices.ContainsKey(p.Id) || W.Owned(p.Id) > 0 : _show == "soldout" ? W.Owned(p.Id) == 0 && W.S.Prices.ContainsKey(p.Id) : _show == "offer" ? W.S.Sale.GetValueOrDefault(p.Id) > 0 : W.Owned(p.Id) > 0).ToList())
        {
            var to = (W.Market(p.Id).Price * (1 + percent / 100.0)).Shop();
            if (W.S.Prices.GetValueOrDefault(p.Id) != to && G.Do(Op.SetPrice, s: p.Id, n: to.N)) n++;
        }
        G.Hud.Toast(n == 0 ? T("computer.all-prices-were-right-already") : T("computer.changed", n), n == 0 ? "info" : "good", "tag");
        Again();
    }

    /// <summary>What the shop paid for one of these on average, or nothing when it has none.</summary>
    public static Taka PaidFor(World w, string p) { var mine = w.S.Units.Where(u => u.Product == p && u.Supplier != "customer").ToList(); return mine.Count > 0 ? mine.Sum(u => u.Cost) / mine.Count : Taka.Zero; }

    private Control PriceRow(ProductDef p)
    {
        var m = W.Market(p.Id);
        int shelf = W.OnShelf(p.Id), owned = W.Owned(p.Id), coming = W.Ordered(p.Id);
        var cost = PaidFor(W, p.Id);
        var edit = Ui.Typed(new LineEdit { Alignment = HorizontalAlignment.Right, CustomMinimumSize = new Vector2(104, 34), SelectAllOnFocus = true, PlaceholderText = T("computer.no-price") });
        edit.SetMeta("digits", true);
        var left = Table.Num(""); var chip = Ui.Row(0);
        void Show()
        {
            bool has = W.S.Prices.TryGetValue(p.Id, out var price);
            edit.Text = has ? Money.Text(price) : "";
            Ui.Clear(chip);
            if (!has) { left.Text = "—"; return; }
            Taka pays = W.PriceOf(p.Id), net = pays - W.TaxIn(pays);
            bool known = cost > Taka.Zero;
            left.Text = known ? Money.Text(net - cost) : "—";
            left.AddThemeColorOverride("font_color", known && net < cost ? Ui.Bad : Ui.Text);
            int off = W.S.Sale.GetValueOrDefault(p.Id);
            var (word, col) = SpecText.Judge(pays / m.Price);
            chip.AddChild(off > 0 ? Ui.Chip(T("computer.offer", off), Ui.Coral, 13) : Ui.Chip(word, col, 13));
        }
        void Set(Taka price) { if (price > Taka.Zero && price != W.S.Prices.GetValueOrDefault(p.Id)) G.Do(Op.SetPrice, s: p.Id, n: price.N); Show(); }
        void Step(int by) { var now = W.S.Prices.TryGetValue(p.Id, out var v) ? v : m.Price.Shop(); Set(Taka.Max(new(1), now + new Taka(by * now.Step))); }
        edit.TextSubmitted += t => { Set(Money.Parse(t) ?? Taka.Zero); edit.ReleaseFocus(); };
        edit.FocusExited += () => { if (edit.IsInsideTree()) Set(Money.Parse(edit.Text) ?? Taka.Zero); };
        Show();
        Live.Add(() => { if (!edit.HasFocus()) Show(); });
        var row = Table.Cells((Named(p), 0), (Table.Num(shelf.ToString(), shelf == 0 ? Ui.Faint : null), 44), (Table.Num((owned - shelf).ToString(), owned == shelf ? Ui.Faint : null), 44), (Table.Num(coming.ToString(), coming == 0 ? Ui.Faint : null), 54), (Table.Num(Sold(p.Id, 7).ToString()), 78),
            (Table.Num(Money.Text(m.Price)), 80), (Trend(Week(m)), 66), (Ui.Row(2, Ui.IconButton("minus", () => Step(-1), T("common.lower"), 16), edit, Ui.IconButton("plus", () => Step(1), T("common.higher"), 16)), 176), (left, 72), (chip, 92));
        return new ClickRow(row, () => G.Open(new ProductSheet(G, p)), false, 5);
    }

    // ---- suppliers

    private static string _supplier = "cityparts";
    private VBoxContainer _basket = null!;
    private Dictionary<string, int> Basket => G.Baskets.TryGetValue(_supplier, out var b) ? b : G.Baskets[_supplier] = [];

    public static string Days(Supplier s) => s.DaysMax == 0 ? T("computer.same-day") : s.DaysMin == s.DaysMax ? (s.DaysMin == 1 ? T("computer.next-day") : T("common.days", s.DaysMin)) : T("computer.days", s.DaysMin, s.DaysMax);

    private void SupplierPage()
    {
        if (Closed(W.SupplierById(_supplier))) _supplier = "cityparts";
        var cards = Ui.Row(10);
        foreach (var s in W.Suppliers)
        {
            var to = s;
            bool closed = Closed(s);
            var facts = closed ? Ui.Col(3, Ui.Row(6, Ui.Icon("lock", 15, Ui.Faint), Ui.Label(T("computer.from-level", s.Level), 14, Ui.Faint))) : Ui.Col(1, Ui.Row(6, Ui.Icon("clock", 14, Ui.Soft), Ui.Label(Days(s), 14, Ui.Soft)), Ui.Label(s.MinOrder == Taka.Zero ? T("computer.no-minimum") : T("computer.from", s.MinOrder), 14, Ui.Soft), Ui.Label(T("computer.delivery-2", s.Fee == Taka.Zero ? T("computer.free") : Money.Text(s.Fee)), 14, Ui.Soft));
            var c = new ClickRow(Ui.Col(3, Ui.Line1(s.Name, 16, closed ? Ui.Faint : null, true), facts), () => { if (closed) { G.Hud.Refused(T("computer.works-with-shops-from-level", to.Name, to.Level)); return; } _supplier = to.Id; _scrolled.Remove(_page); Build(); }, s.Id == _supplier, 9).Wide();
            c.TooltipText = s.Text + (s.Faulty >= 0.03 ? T("computer.about-of-100-items-have", s.Faulty * 100) : "") + $"\n{(s.Careless >= 0.05 ? T("computer.cartons-often-arrive-crushed-or") : s.Careless >= 0.015 ? T("computer.now-and-then-a-carton") : T("computer.cartons-are-nearly-always-in"))}; {(s.Pays >= 1 ? T("computer.complaints-are-paid-in-full") : T("computer.complaints-are-paid-at-percent", s.Pays * 100))}";
            cards.AddChild(c);
        }
        var sup = W.SupplierById(_supplier);
        var list = Ui.Col(5);
        void Fill()
        {
            Ui.Clear(list);
            var goods = W.Data.Products.Where(p => W.Offers(sup, p) && InGroup(p)).OrderBy(Locked).ToList();
            foreach (var p in goods) list.AddChild(OrderRow(sup, p));
            if (goods.Count == 0) list.AddChild(Ui.Card(Ui.Label(T("computer.has-nothing-of-this-kind", sup.Name), 16, Ui.Soft), 16));
        }
        FillList = Fill;
        Fill();
        _scroll = Ui.Scroll(Ui.Pad(list, 0, 0, 12, 0));
        if (_scrolled.TryGetValue(_page, out int y) && y > 0) { var s = _scroll; Callable.From(() => { if (IsInstanceValid(s)) s.ScrollVertical = y; }).CallDeferred(); }
        _basket = Ui.Col(10);
        var goodsCol = Ui.Col(9, Ui.Label(sup.Text, 15, Ui.Soft, false, true), Ui.Row(10, Search(), Tabs(Groups, _group, x => _group = x).Wide()), Table.Heads(12, (T("computer.product"), 0), (T("computer.head-stock"), 46), (T("computer.sold-7-d"), 62), (T("computer.head-each"), 76), (T("computer.head-market"), 74), (T("computer.head-pack"), 38), (T("computer.head-cartons"), 104)), _scroll).Wide().Tall();
        _content.AddChild(cards);
        _content.AddChild(Ui.Row(16, goodsCol, Ui.Card(_basket, 16).Min(300).Tall()).Tall());
        ShowBasket();
    }

    private bool Closed(Supplier s) => s.Level > W.S.Level && !W.S.Sandbox;

    private Control OrderRow(Supplier s, ProductDef p)
    {
        bool locked = Locked(p);
        Taka price = W.SupplierPrice(s, p.Id), market = W.Market(p.Id).Price;
        int have = W.Owned(p.Id), coming = W.Ordered(p.Id);
        var n = locked ? null : Ui.Label("", 18, null, true).Min(34);
        void Show() { if (n == null) return; int c = Basket.GetValueOrDefault(p.Id); n.Text = c.ToString(); n.AddThemeColorOverride("font_color", c > 0 ? Ui.Teal : Ui.Faint); }
        void Step(int by)
        {
            int most = W.Allotment(p) is > 0 and var a ? Math.Max(0, a - (W.Ordered(p.Id) + p.PackSize - 1) / p.PackSize) : 40, c = Basket.GetValueOrDefault(p.Id) + by;
            if (c > most && most < 40) G.Hud.Refused(T("computer.the-is-new-and-scarce", p.Model, W.Allotment(p)));
            c = Math.Clamp(c, 0, most); if (c == 0) Basket.Remove(p.Id); else Basket[p.Id] = c; Show(); ShowBasket();
        }
        Show();
        var shelf = locked ? null : W.MissingShelf(p);
        var name = shelf == null ? Named(p) : Named(p, T("computer.needs-a", shelf.InText), 42, Ui.Gold).Tip(T("computer.this-box-is-too-big", p.Category == "case" ? T("computer.for-a-pc-that-you") : ""));
        if (locked) name.Modulate = new Color(1, 1, 1, 0.45f);
        var row = Table.Cells((name, 0), (Table.Num(have + (coming > 0 ? $"+{coming}" : ""), have + coming == 0 ? Ui.Faint : null), 46), (Table.Num(Sold(p.Id, 7).ToString()), 62), (Table.Num(Money.Text(price), null, true), 76), (Table.Num(Money.Text(market), Ui.Soft), 74), (Table.Num(p.PackSize.ToString(), Ui.Soft), 38),
            (n == null ? Ui.Row(6, Ui.Icon("lock", 15, Ui.Faint), Ui.Label(T("common.level", p.UnlockLevel), 15, Ui.Faint)) : Table.Stepper(n, Step, T("computer.one-carton-less"), T("computer.one-more-carton-with", p.PackSize)), 104));
        return new ClickRow(row, () => G.Open(new ProductSheet(G, p)), false, 5);
    }

    private string OrderText => _supplier + "|" + string.Join(",", Basket.Select(b => $"{b.Key}*{b.Value}"));

    private void ShowBasket()
    {
        Ui.Clear(_basket);
        var s = W.SupplierById(_supplier);
        _basket.AddChild(Ui.Row(8, Ui.Icon("cart", 20, Ui.Teal), Ui.Label(T("computer.your-order"), 19, null, true).Wide(), Basket.Count > 0 ? Ui.IconButton("trash", () => { Basket.Clear(); Again(); }, T("computer.empty-the-list"), 17, Ui.Soft) : null));
        Taka goods = Basket.Count == 0 ? Taka.Zero : W.OrderGoods(OrderText), total = goods + s.Fee;
        if (Basket.Count > 0)
        {
            var lines = Ui.Col(6);
            foreach (var (id, n) in Basket.OrderBy(b => b.Key, StringComparer.Ordinal))
            {
                var p = W.Data.P(id);
                lines.AddChild(Ui.Row(8, Ui.Photo(id, 32), Ui.Col(-3, Ui.Line1(p.Name, 15), Ui.Label(T("computer.in", n * p.PackSize, n), 13, Ui.Faint)).Wide().Mid(), Ui.Label(Money.Text(W.SupplierPrice(s, id) * n * p.PackSize), 15).Mid()));
            }
            _basket.AddChild(Ui.Scroll(Ui.Pad(lines, 0, 0, 10, 0)));
            _basket.AddChild(new HSeparator());
            _basket.AddChild(Ui.Col(3, Line(T("computer.goods"), Money.Text(goods)), Line(T("computer.delivery"), s.Fee == Taka.Zero ? T("computer.free") : Money.Text(s.Fee)), Line(T("common.total"), Money.Text(total), W.S.Cash < total ? Ui.Bad : null, true)));
            if (goods < s.MinOrder) _basket.AddChild(Ui.Label(T("computer.more-to-reach-the-minimum", s.MinOrder - goods, s.MinOrder), 15, Ui.Gold, false, true));
            else if (Basket.Keys.Select(W.Data.P).Where(p => !W.Launched(p)).MaxBy(W.LaunchDay) is { } wait) _basket.AddChild(Ui.Label(T("computer.the-comes-out-on-day", wait.Model, World.WeekdayOf(W.LaunchDay(wait)), W.LaunchDay(wait)), 15, Ui.Gold, false, true));
            else _basket.AddChild(Ui.Label(s.DaysMax > 0 ? T("computer.arrives-in-early-in-the", Days(s)) : W.S.Phase == Phase.Morning ? T("computer.arrives-today-soon-after-opening") : W.S.Phase == Phase.Open && W.Minute < 17 * 60 ? T("computer.arrives-in-about-an-hour") : T("computer.arrives-tomorrow-morning"), 15, Ui.Soft, false, true));
            if (Basket.Keys.Select(W.Data.P).FirstOrDefault(p => W.MissingShelf(p) != null) is { } big) _basket.AddChild(Ui.Label(T("computer.the-is-too-big-for", big.Model, W.MissingShelf(big)!.InText), 15, Ui.Gold, false, true));
            _basket.AddChild(Ui.Button(T("computer.place-the-order"), () => { if (G.Do(Op.PlaceOrder, s: OrderText)) { G.Hud.Toast(T("common.ordered-from", s.Name), "good", "truck"); Basket.Clear(); Again(); } }, "main", "check"));
        }
        else
        {
            _basket.AddChild(Ui.Label(T("computer.choose-cartons-on-the-left"), 15, Ui.Soft, false, true));
            _basket.AddChild(Ui.Button(T("computer.fill-up-what-sells"), Suggest, "", "refresh").Tip(T("computer.adds-a-carton-of-everything")));
            _basket.AddChild(Ui.Gap(0, 4));
            var on = W.S.Orders.Where(o => !o.Arrived).OrderBy(o => o.DueDay).ThenBy(o => o.DueMinute).ToList();
            if (W.S.Complaints.Exists(q => q.Found)) _basket.AddChild(Faults());
            _basket.AddChild(Ui.Label(T("computer.on-the-way"), 17, null, true));
            if (on.Count == 0) _basket.AddChild(Ui.Label(T("computer.no-deliveries-expected"), 15, Ui.Faint));
            var ways = Ui.Col(8);
            foreach (var o in on)
            {
                string when = o.DueDay > W.S.Day + 1 ? T("common.weekday-day", World.WeekdayOf(o.DueDay), o.DueDay) : o.DueDay == W.S.Day + 1 ? T("computer.tomorrow-morning") : T("computer.today-about", o.DueMinute / 60, o.DueMinute % 60 / 15 * 15);
                ways.AddChild(Ui.Card(Ui.Col(1, Ui.Row(6, Ui.Line1(W.SupplierById(o.Supplier).Name, 15, null, true), Ui.Label(Money.Text(o.Total), 15)), Ui.Label(T("computer.items", o.Lines.Sum(l => l.Qty), when), 14, Ui.Soft)), 10).Tip(string.Join("\n", o.Lines.Select(l => $"{l.Qty} × {W.Data.P(l.Product).Name}"))));
            }
            _basket.AddChild(Ui.Scroll(ways));
        }
    }

    /// <summary>Crushed and incomplete cartons, and what the supplier offers for them.</summary>
    private Control Faults()
    {
        var all = Ui.Col(8, Ui.Row(8, Ui.Icon("alert", 18, Ui.Coral), Ui.Label(T("computer.something-is-wrong"), 17, null, true)));
        foreach (var q in W.S.Complaints.Where(q => q.Found))
        {
            var p = W.Data.P(q.Product); var s = W.SupplierById(q.Supplier); int id = q.Id;
            string when = q.Day == W.S.Day ? T("computer.until-tomorrow-evening") : T("computer.until-this-evening");
            Msg? stuck = q.Crushed ? W.Check(G.S.Me, new Cmd(Op.Claim, id, 1)) : null;
            void Tell(int back) { if (Do(Op.Claim, id, back)) Again(); }
            var send = q.Crushed ? Ui.Button(T("computer.send-it-back", W.Refund(q, true)), () => Tell(1), "main", "truck") : null;
            if (send != null && stuck != null) { send.Disabled = true; send.TooltipText = stuck.ToString(); }
            all.AddChild(Ui.Card(Ui.Col(6, Ui.Row(8, Ui.Photo(q.Product, 34), Ui.Col(-3, Ui.Line1(p.Name, 15, null, true), Ui.Label(q.Crushed ? T("computer.carton-with-crushed", q.Pieces) : T("computer.missing-in-the-carton", q.Pieces), 14, Ui.Coral)).Wide().Mid()),
                Ui.Label(T("computer.listens", s.Name, when), 14, Ui.Soft, false, true), send, Ui.Button(q.Crushed ? T("computer.keep-it-back", W.Refund(q, false)) : T("computer.report-it-back", W.Refund(q, false)), () => Tell(0), q.Crushed ? "" : "main", "cash")), 10));
        }
        return all;
    }

    /// <summary>Puts a carton of everything into the basket that sells and is running out.</summary>
    private void Suggest()
    {
        var s = W.SupplierById(_supplier);
        int n = 0;
        foreach (var p in W.Data.Products)
        {
            if (Locked(p) || !W.Offers(s, p) || !W.Launched(p)) continue;
            int have = W.Owned(p.Id) + W.Ordered(p.Id), week = Sold(p.Id, 7), days = Math.Clamp(W.S.Days.Count + 1, 1, 7);
            if (week == 0) continue;
            double need = week / (double)days * (Math.Max(1, s.DaysMax) + 3);
            if (have >= need) continue;
            Basket[p.Id] = Math.Clamp((int)Math.Ceiling((need - have) / p.PackSize), 1, 6);
            n++;
        }
        if (n == 0) G.Hud.Toast(T("computer.nothing-that-sells-is-running"), "info", "check");
        Again();
    }

    /// <summary>Opens the supplier page with these products already on the list.</summary>
    public void Order(IEnumerable<string> products)
    {
        var want = products.Where(p => W.Offers(W.SupplierById(_supplier), W.Data.P(p))).ToList();
        if (want.Count < products.Count()) _supplier = "cityparts";
        foreach (string p in products) if (W.Offers(W.SupplierById(_supplier), W.Data.P(p))) Basket[p] = Math.Max(1, Basket.GetValueOrDefault(p));
        Go("suppliers");
    }

    /// <summary>Shows one product on the page of a supplier.</summary>
    public void Offer(Supplier from, ProductDef p) { _supplier = from.Id; _find = p.Name; _group = "all"; Go("suppliers"); }

    // ---- market

    private static string _chosen = "";
    private static string _sort = "rise";

    private void MarketPage()
    {
        var known = W.Data.Products.Where(p => !Locked(p) && W.Launched(p) && InGroup(p)).ToList();
        IEnumerable<ProductDef> sorted = _sort switch { "rise" => known.OrderByDescending(p => Week(W.Market(p.Id))), "fall" => known.OrderBy(p => Week(W.Market(p.Id))), "seller" => known.OrderByDescending(p => Sold(p.Id, 14)), _ => known.OrderBy(p => p.Name, StringComparer.Ordinal) };
        var list = sorted.ToList();
        if (list.Count > 0 && !known.Exists(p => p.Id == _chosen)) _chosen = list[0].Id;
        var left = Ui.Col(5);
        foreach (var p in list)
        {
            var m = W.Market(p.Id); string id = p.Id;
            var spark = new LineChart { Small = true, Values = [.. m.History.TakeLast(30).Select(v => (double)v)], CustomMinimumSize = new Vector2(104, 34), SizeFlagsVertical = SizeFlags.ShrinkCenter, Label = i => Ago(m.History.TakeLast(30).Count() - 1 - i) };
            left.AddChild(new ClickRow(Table.Cells((Named(p, GameData.CategoryName(p.Category).ToString(), 38), 0), (spark, 104), (Table.Num(Money.Text(m.Price), null, true), 78), (Trend(Week(m)), 62)), () => { _chosen = id; Again(); }, p.Id == _chosen, 4));
        }
        var right = Ui.Col(14);
        if (list.Count > 0)
        {
            var p = W.Data.P(_chosen); var m = W.Market(p.Id);
            var chart = new LineChart { Values = [.. m.History.Select(v => (double)v)], Label = i => Ago(m.History.Count - 1 - i), CustomMinimumSize = new Vector2(0, 230), Marks = [(T("computer.megabyte-market"), m.Rival.N)] };
            if (W.S.Prices.ContainsKey(p.Id)) chart.Marks.Add((T("computer.you"), W.PriceOf(p.Id).N));
            right.AddChild(Ui.Card(Ui.Col(8, Ui.Row(12, Ui.Photo(p.Id, 52), Ui.Col(-2, Ui.Label(p.Name, 19, null, true), Ui.Label(T("computer.market-price", m.Price, SpecText.Mood(W, p)), 15, Ui.Soft, false, true)).Wide().Mid(), Ui.Button(T("computer.details"), () => G.Open(new ProductSheet(G, p)))), chart), 14));
        }
        right.AddChild(Ui.Card(NewsList(5), 14));
        _content.AddChild(Ui.Row(10, Tabs(Groups, _group, x => _group = x).Wide()));
        _content.AddChild(Ui.Row(10, Search(), Tabs([("rise", T("sort.rise")), ("fall", T("sort.fall")), ("seller", T("sort.seller")), ("name", T("sort.name"))], _sort, x => _sort = x).Wide()));
        FillList = Again;
        _scroll = Ui.Scroll(Ui.Pad(left, 0, 0, 12, 0));
        if (_scrolled.TryGetValue(_page, out int y) && y > 0) { var s = _scroll; Callable.From(() => { if (IsInstanceValid(s)) s.ScrollVertical = y; }).CallDeferred(); }
        _content.AddChild(Ui.Row(16, _scroll, Ui.Scroll(Ui.Pad(right, 0, 0, 8, 0)).Wide(0.86f)).Tall());
    }

    public static string Ago(int days) => days <= 0 ? T("common.today") : days == 1 ? T("common.yesterday") : T("computer.days-ago", days);
}

/// <summary>Everything about one product: data, prices, stock, sales, demand and where to buy it.</summary>
public partial class ProductSheet(Game g, ProductDef p) : Sheet(g)
{
    protected override float Wide => 1330;
    protected override string Title => p.Name;
    protected override string Symbol => "box";
    protected override float Shade => 0.45f;
    public override bool Pauses => true;

    protected override void Fill()
    {
        var m = W.Market(p.Id);
        bool locked = p.UnlockLevel > W.S.Level && !W.S.Sandbox;
        var least = Ui.Label("", 18, null, true).Min(40);
        void Show() { int v = W.S.AutoOrder.GetValueOrDefault(p.Id); least.Text = v == 0 ? T("common.off") : v.ToString(); }
        void Step(int by) { int v = Math.Clamp(W.S.AutoOrder.GetValueOrDefault(p.Id) + by, 0, 99); if (G.Do(Op.SetAutoOrder, v, s: p.Id)) Show(); }
        Show(); Live.Add(Show);
        var web = new CheckButton { Text = T("computer.sell-online"), ButtonPressed = !W.S.WebHidden.ContainsKey(p.Id), FocusMode = FocusModeEnum.None };
        web.Toggled += on => { if (!G.Do(Op.HideWeb, on ? 0 : 1, s: p.Id)) web.SetPressedNoSignal(!on); };
        Body.AddChild(Ui.Row(20, Picture(locked).Min(270), Ui.Col(12, Stock(), W.Launched(p) ? Market(m) : Soon(m.Price), Sources(locked)).Wide(1.35f), Ui.Card(DataSheet(), 14).Wide()));
        Body.AddChild(Ui.Row(10, Ui.Label(T("common.reorder-below"), 16, Ui.Soft).Tip(T("computer.a-shop-manager-orders-new")), Table.Stepper(least, Step), Ui.Gap(14), web, Ui.Spring(), locked ? null : Ui.Button(T("computer.order"), () => Buy(null), "", "truck"),
            Ui.Button(T("common.set-the-price"), () => { G.Close(this); G.Open(new PriceSheet(G, p)); }, "main", "tag")));
    }

    /// <summary>Opens the page of a supplier with this product, or puts one carton into the current order.</summary>
    private void Buy(Supplier? from)
    {
        G.Close(this);
        if (G.Sheets.LastOrDefault() is not Computer c) { c = new Computer(G); if (!G.Open(c)) return; }
        if (from == null) c.Order([p.Id]); else c.Offer(from, p);
    }

    /// <summary>The thing itself, what kind it is, and what it brings.</summary>
    private Control Picture(bool locked)
    {
        var stage = new Stage { CustomMinimumSize = new Vector2(270, 230) };
        var closer = Ui.IconButton("eye", () => { G.Close(this); G.Open(new LookSheet(G, p, 0, false)); }, T("common.look-closely"), 18, Ui.Soft);
        closer.SetAnchorsPreset(LayoutPreset.BottomRight); closer.GrowHorizontal = GrowDirection.Begin; closer.GrowVertical = GrowDirection.Begin; closer.OffsetRight = closer.OffsetBottom = -4;
        stage.Ready += () => { stage.Show(p); stage.AddChild(closer); };
        Taka paid = Computer.PaidFor(W, p.Id);
        bool priced = W.S.Prices.ContainsKey(p.Id);
        var money = Ui.Col(4, Line(T("common.your-price"), priced ? Money.Text(W.PriceOf(p.Id)) : T("computer.no-price"), null, true), Line(T("dialog.you-paid-on-average"), paid > Taka.Zero ? Money.Text(paid) : "—"));
        if (priced && paid > Taka.Zero) { var left = W.Net(W.PriceOf(p.Id)) - paid; money.AddChild(Line(T("computer.left-for-you-each"), Money.Text(left), left > Taka.Zero ? Ui.Good : Ui.Bad)); }
        return Ui.Col(12, Ui.Card(stage, 0, Ui.Ink), Ui.Row(8, Ui.Chip(GameData.CategoryName(p.Category), Ui.Teal), !W.Launched(p) ? Ui.Chip(T("computer.from-day", W.LaunchDay(p)), Ui.Gold) : locked ? Ui.Chip(T("computer.from-level", p.UnlockLevel), Ui.Gold) : W.Fresh(p) ? Ui.Chip(T("computer.new-model"), Ui.Good) : null), Ui.Label(p.Tagline, 16, Ui.Soft, false, true), Ui.Card(money, 12));
    }

    /// <summary>How many there are and in which condition.</summary>
    private Control Stock()
    {
        int shelf = W.OnShelf(p.Id), owned = W.Owned(p.Id);
        int sold = W.S.Days.TakeLast(14).Append(W.S.Today).Sum(d => d.SoldByProduct.GetValueOrDefault(p.Id));
        var tiles = Ui.Row(10, Small(T("common.on-the-shelves"), shelf.ToString()), Small(T("common.in-store"), (owned - shelf).ToString()), Small(T("computer.on-the-way"), W.Ordered(p.Id).ToString()), Small(T("computer.sold-in-two-weeks"), sold.ToString()));
        if (owned == 0) return tiles;
        var kinds = Ui.Row(8, Ui.Label(T("dialog.condition"), 15, Ui.Soft));
        foreach (var c in Enum.GetValues<Condition>()) if (W.Owned(p.Id, c) is > 0 and var n) kinds.AddChild(Ui.Chip($"{n} × {SpecText.State(c)}", c == Condition.New ? Ui.Teal : Ui.Gold, 14));
        return Ui.Col(8, tiles, kinds);
    }

    /// <summary>What it costs elsewhere, how that changed, and who wants it.</summary>
    private Control Market(MarketItem m)
    {
        var chart = new LineChart { Values = [.. m.History.Select(v => (double)v)], Label = i => Computer.Ago(m.History.Count - 1 - i), CustomMinimumSize = new Vector2(0, 176), Marks = [(T("computer.megabyte-market"), m.Rival.N)] };
        if (W.S.Prices.ContainsKey(p.Id)) chart.Marks.Add((T("computer.you"), W.PriceOf(p.Id).N));
        var (demand, supply) = W.Pull(p, W.S.Day);
        var wanted = demand > 1.15 ? (T("computer.demand-high"), Ui.Good) : demand < 0.85 ? (T("computer.demand-low"), Ui.Coral) : (T("computer.demand-normal"), Ui.Blue);
        var there = W.Allotment(p) > 0 || supply < 0.85 ? (T("computer.supply-scarce"), Ui.Coral) : supply > 1.15 ? (T("computer.supply-plenty"), Ui.Good) : (T("computer.supply-enough"), Ui.Blue);
        return Ui.Card(Ui.Col(6, Ui.Row(10, Ui.Label(T("common.market-price"), 17, null, true), Ui.Label(Money.Text(m.Price), 17, Ui.Teal, true).Wide(), Ui.Chip(wanted.Item1, wanted.Item2, 14), Ui.Chip(there.Item1, there.Item2, 14)), chart, Ui.Label(SpecText.Mood(W, p), 15, Ui.Soft, false, true)), 12);
    }

    /// <summary>Every supplier who has it: price for one, days until it is here, condition.</summary>
    private Control Sources(bool locked)
    {
        var all = W.Suppliers.Where(s => W.Offers(s, p)).Select(s => (Who: s, Each: W.SupplierPrice(s, p.Id))).OrderBy(x => x.Each).ToList();
        var c = Ui.Col(5, Ui.Label(T("computer.where-to-buy"), 17, null, true));
        if (all.Count == 0) c.AddChild(Ui.Label(T("computer.no-supplier-has-it"), 15, Ui.Soft));
        foreach (var (s, each) in all)
        {
            bool closed = locked || s.Level > W.S.Level && !W.S.Sandbox; var who = s;
            c.AddChild(new ClickRow(Table.Cells((Ui.Line1(s.Name, 16, closed ? Ui.Faint : null, true), 0), (s.Used ? Ui.Row(0, Ui.Chip(SpecText.State(Condition.Refurbished), Ui.Gold, 13)) : null, 108), (Ui.Label(closed && !locked ? T("computer.from-level", s.Level) : Computer.Days(s), 15, closed ? Ui.Faint : Ui.Soft), 100), (Table.Num(each, closed ? Ui.Faint : each == all[0].Each ? Ui.Good : null, true, 16), 96)), closed ? null : () => Buy(who), false, 5));
        }
        return Ui.Card(c, 12);
    }

    private Control DataSheet()
    {
        var facts = Ui.Col(4, Line(T("computer.made-by"), p.Brand), Line(T("computer.model"), p.Model), new HSeparator());
        foreach (var (name, value) in SpecText.Facts(p)) facts.AddChild(Line(name, value));
        facts.AddChild(new HSeparator());
        facts.AddChild(Line(T("common.warranty"), SpecText.Warranty(p.WarrantyDays)));
        facts.AddChild(Line(T("common.box"), T("computer.cm", p.BoxSizeCm[0], p.BoxSizeCm[1], p.BoxSizeCm[2])));
        facts.AddChild(Line(T("computer.in-a-carton"), p.PackSize.ToString()));
        facts.AddChild(Ui.Row(10, Ui.Label(T("computer.fits-on"), 17, Ui.Soft).Top(), Ui.Label(Places(), 17, W.MissingShelf(p) != null ? Ui.Gold : null, false, true).Right().Wide()));
        return facts;
    }

    /// <summary>The furniture that has room for the box, in the words of the furniture list.</summary>
    private string Places()
    {
        var all = W.Data.Furniture.Where(d => d.HoldsStock).Select(d => (d.InText, Room: W.LevelsFor(d, p).Length, All: d.Levels.Count)).ToList();
        if (all.All(x => x.Room == x.All)) return T("computer.every-shelf");
        string text = string.Join(", ", all.Where(x => x.Room > 0).Select(x => x.InText + (x.Room < x.All ? T("computer.not-every-board") : "")));
        return W.MissingShelf(p) != null ? T("computer.none-in-your-shop", text) : text;
    }

    /// <summary>What is known about a model that is not out yet; it has no price history to show.</summary>
    private Control Soon(Taka price)
    {
        int day = W.LaunchDay(p);
        var rows = Ui.Col(6, Ui.Row(8, Ui.Icon("calendar", 20, Ui.Gold), Ui.Label(T("computer.comes-out-on-day", World.WeekdayOf(day), day), 17, null, true)), Line(T("computer.expected-price-in-shops"), T("computer.about", price)));
        if (p.Replaces != "") rows.AddChild(Line(T("computer.follows"), T("computer.now", W.Data.P(p.Replaces).Name, W.Market(p.Replaces).Price)));
        if (W.Allotment(p) is > 0 and var most) rows.AddChild(Line(T("computer.scarce-at-first"), T("computer.cartons-for-each-shop", most)));
        rows.AddChild(Ui.Label(T("computer.everybody-asks-for-a-new"), 15, Ui.Soft, false, true));
        return Ui.Card(rows, 14);
    }

    private static Control Small(string name, string value) => Ui.Card(Ui.Col(-2, Ui.Label(name, 14, Ui.Soft), Ui.Label(value, 22, null, true)), 11).Wide();
}
