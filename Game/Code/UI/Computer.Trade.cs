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
        bool up = percent >= 0; string t = Math.Abs(percent) < 0.5 ? "steady" : $"{Math.Abs(percent):0.#} %";
        return Math.Abs(percent) < 0.5 ? Ui.Row(4, Ui.Spring(), Ui.Label(t, 15, Ui.Faint)) : Ui.Row(4, Ui.Spring(), Ui.Icon(up ? "up" : "down", 14, up ? Ui.Coral : Ui.Good), Ui.Label(t, 15, Ui.Soft)).Tip(up ? "Dearer than a week ago" : "Cheaper than a week ago");
    }

    private Control Named(ProductDef p, string? under = null, float photo = 42) => Ui.Row(12, Ui.Photo(p.Id, photo), Ui.Col(-2, Ui.Line1(p.Name, 17, null, true), Ui.Line1(under ?? SpecText.Short(p), 14, Ui.Soft)).Wide().Mid(), Age(p)?.Mid());

    /// <summary>Marks models that are new, or not on sale yet.</summary>
    private Control? Age(ProductDef p) => !W.Launched(p) ? Ui.Chip($"from day {W.LaunchDay(p)}", Ui.Gold, 13).Tip("You can order it already. It arrives on the first day of sale.") : W.Fresh(p) ? Ui.Chip("new", Ui.Teal, 13) : null;

    // ---- products and prices

    private void Products()
    {
        var list = Ui.Col(5);
        var count = Ui.Label("", 15, Ui.Faint);
        void Fill()
        {
            Ui.Clear(list);
            var all = W.Data.Products.Where(InGroup).Where(W.Announced).Where(p => _show switch { "In stock" => W.Owned(p.Id) > 0, "Sold out" => W.Owned(p.Id) == 0 && (W.S.Prices.ContainsKey(p.Id) || Sold(p.Id, 60) > 0), "On offer" => W.S.Sale.GetValueOrDefault(p.Id) > 0, _ => true }).ToList();
            count.Text = all.Count == 1 ? "1 product" : $"{all.Count} products";
            foreach (var p in all) list.AddChild(PriceRow(p));
            if (all.Count == 0) list.AddChild(Ui.Card(Ui.Label(_show == "In stock" ? "You own nothing of this kind yet. The Suppliers page has it." : "Nothing here.", 16, Ui.Soft), 16));
        }
        FillList = Fill;
        var all = Ui.Row(6, Ui.Label("All shown to", 15, Ui.Soft));
        foreach (int by in new[] { -5, 0, 5, 10 })
        {
            int percent = by;
            var b = Ui.Button(by == 0 ? "market" : $"{(by > 0 ? "+" : "−")}{Math.Abs(by)} %", () => PriceAll(percent), "flat").Tip(by == 0 ? "Sets every price in this list to today's market price" : $"Sets every price in this list to {Math.Abs(by)} % {(by > 0 ? "above" : "below")} the market");
            b.AddThemeFontSizeOverride("font_size", 15);
            all.AddChild(b);
        }
        _content.AddChild(Tabs(Groups.Select(x => x.Name), _group, x => _group = x));
        _content.AddChild(Ui.Row(12, Search(), Tabs(["In stock", "Sold out", "On offer", "Everything"], _show, x => _show = x).Wide(), count, all));
        _content.AddChild(Table.Heads(14, ("Product", 0), (">Shelf", 52), (">Store", 52), (">Coming", 58), (">Sold, 7 days", 88), (">Market", 92), (">7 days", 76), ("Your price", 190), (">Left each", 86), ("", 104)));
        Fill();
        Scrolling(list);
    }

    private void PriceAll(int percent)
    {
        int n = 0;
        foreach (var p in W.Data.Products.Where(InGroup).Where(p => _show == "Everything" ? W.S.Prices.ContainsKey(p.Id) || W.Owned(p.Id) > 0 : _show == "Sold out" ? W.Owned(p.Id) == 0 && W.S.Prices.ContainsKey(p.Id) : _show == "On offer" ? W.S.Sale.GetValueOrDefault(p.Id) > 0 : W.Owned(p.Id) > 0).ToList())
        {
            long to = Det.ShopPrice(W.Market(p.Id).Price * (100 + percent) / 100);
            if (W.S.Prices.GetValueOrDefault(p.Id) != to && G.Do(Op.SetPrice, s: p.Id, n: to)) n++;
        }
        G.Hud.Toast(n == 0 ? "All prices were right already." : $"{n} {(n == 1 ? "price" : "prices")} changed.", n == 0 ? "info" : "good", "tag");
        Again();
    }

    private long PaidFor(string p) { var mine = W.S.Units.Where(u => u.Product == p && u.Supplier != "customer").ToList(); return mine.Count > 0 ? (long)mine.Average(u => u.Cost) : 0; }

    private Control PriceRow(ProductDef p)
    {
        var m = W.Market(p.Id);
        int shelf = W.OnShelf(p.Id), owned = W.Owned(p.Id), coming = W.Ordered(p.Id);
        long cost = PaidFor(p.Id);
        var edit = Ui.Typed(new LineEdit { Alignment = HorizontalAlignment.Right, CustomMinimumSize = new Vector2(104, 34), SelectAllOnFocus = true, PlaceholderText = "no price" });
        edit.SetMeta("digits", true);
        var left = Table.Num(""); var chip = Ui.Row(0);
        void Show()
        {
            bool has = W.S.Prices.TryGetValue(p.Id, out long price);
            edit.Text = has ? Money.Full(price) : "";
            Ui.Clear(chip);
            if (!has) { left.Text = "—"; return; }
            long pays = W.PriceOf(p.Id), net = (long)(pays / (1 + W.TaxRate));
            left.Text = cost > 0 ? Money.Round(net - cost) : "—";
            left.AddThemeColorOverride("font_color", cost > 0 && net < cost ? Ui.Bad : Ui.Text);
            int off = W.S.Sale.GetValueOrDefault(p.Id);
            var (word, col) = SpecText.Judge((double)pays / m.Price);
            chip.AddChild(off > 0 ? Ui.Chip($"−{off} % offer", Ui.Coral, 13) : Ui.Chip(word, col, 13));
        }
        void Set(long cents) { if (cents > 0 && cents != W.S.Prices.GetValueOrDefault(p.Id) && G.Do(Op.SetPrice, s: p.Id, n: cents)) Show(); else Show(); }
        void Step(int by) { long now = W.S.Prices.TryGetValue(p.Id, out long v) ? v : Det.ShopPrice(m.Price); Set(Math.Max(1, now + by * (now < 2000 ? 50 : now < 20000 ? 500 : 1000))); }
        edit.TextSubmitted += t => { Set(Money.Parse(t) ?? 0); edit.ReleaseFocus(); };
        edit.FocusExited += () => { if (edit.IsInsideTree()) Set(Money.Parse(edit.Text) ?? 0); };
        Show();
        Live.Add(() => { if (!edit.HasFocus()) Show(); });
        var row = Table.Cells((Named(p), 0), (Table.Num(shelf.ToString(), shelf == 0 ? Ui.Faint : null), 52), (Table.Num((owned - shelf).ToString(), owned == shelf ? Ui.Faint : null), 52), (Table.Num(coming.ToString(), coming == 0 ? Ui.Faint : null), 58), (Table.Num(Sold(p.Id, 7).ToString()), 88),
            (Table.Num(Money.Round(m.Price)), 92), (Trend(Week(m)), 76), (Ui.Row(2, Ui.IconButton("minus", () => Step(-1), "Lower", 16), edit, Ui.IconButton("plus", () => Step(1), "Higher", 16)), 190), (left, 86), (chip, 104));
        return new ClickRow(row, () => G.Open(new ProductSheet(G, p)), false, 5);
    }

    // ---- suppliers

    private static string _supplier = "cityparts";
    private VBoxContainer _basket = null!;
    private Dictionary<string, int> Basket => G.Baskets.TryGetValue(_supplier, out var b) ? b : G.Baskets[_supplier] = [];

    private static string Days(Supplier s) => s.DaysMax == 0 ? "same day" : s.DaysMin == s.DaysMax ? (s.DaysMin == 1 ? "next day" : $"{s.DaysMin} days") : $"{s.DaysMin}–{s.DaysMax} days";

    private void SupplierPage()
    {
        if (Closed(World.SupplierById(_supplier))) _supplier = "cityparts";
        var cards = Ui.Row(10);
        foreach (var s in World.Suppliers)
        {
            var to = s;
            bool closed = Closed(s);
            var facts = closed ? Ui.Col(3, Ui.Row(6, Ui.Icon("lock", 15, Ui.Faint), Ui.Label($"From level {s.Level}", 14, Ui.Faint))) : Ui.Col(1, Ui.Row(6, Ui.Icon("clock", 14, Ui.Soft), Ui.Label(Days(s), 14, Ui.Soft)), Ui.Label(s.MinOrder == 0 ? "no minimum" : $"from {Money.Round(s.MinOrder)}", 14, Ui.Soft), Ui.Label($"delivery {(s.Fee == 0 ? "free" : Money.Round(s.Fee))}", 14, Ui.Soft));
            var c = new ClickRow(Ui.Col(3, Ui.Line1(s.Name, 16, closed ? Ui.Faint : null, true), facts), () => { if (closed) { G.Hud.Refused($"{to.Name} works with shops from level {to.Level}."); return; } _supplier = to.Id; _scrolled.Remove(_page); Build(); }, s.Id == _supplier, 9).Wide();
            c.TooltipText = s.Text + (s.Faulty >= 0.03 ? $"\nAbout {s.Faulty * 100:0} of 100 items have a fault." : "") + $"\n{(s.Careless >= 0.05 ? "Cartons often arrive crushed or incomplete" : s.Careless >= 0.015 ? "Now and then a carton is crushed or incomplete" : "Cartons are nearly always in order")}; {(s.Pays >= 1 ? "complaints are paid in full." : $"complaints are paid at {s.Pays * 100:0} percent.")}";
            cards.AddChild(c);
        }
        var sup = World.SupplierById(_supplier);
        var list = Ui.Col(5);
        void Fill()
        {
            Ui.Clear(list);
            var goods = W.Data.Products.Where(p => W.Offers(sup, p) && InGroup(p)).OrderBy(Locked).ToList();
            foreach (var p in goods) list.AddChild(OrderRow(sup, p));
            if (goods.Count == 0) list.AddChild(Ui.Card(Ui.Label($"{sup.Name} has nothing of this kind.", 16, Ui.Soft), 16));
        }
        FillList = Fill;
        Fill();
        _scroll = Ui.Scroll(Ui.Pad(list, 0, 0, 12, 0));
        if (_scrolled.TryGetValue(_page, out int y) && y > 0) { var s = _scroll; Callable.From(() => { if (IsInstanceValid(s)) s.ScrollVertical = y; }).CallDeferred(); }
        _basket = Ui.Col(10);
        var goodsCol = Ui.Col(9, Ui.Label(sup.Text, 15, Ui.Soft, false, true), Ui.Row(10, Search(), Tabs(Groups.Select(x => x.Name), _group, x => _group = x).Wide()), Table.Heads(12, ("Product", 0), (">Stock", 54), (">Sold, 7 d", 70), (">Each", 82), (">Market", 82), (">Pack", 46), ("  Cartons", 116)), _scroll).Wide().Tall();
        _content.AddChild(cards);
        _content.AddChild(Ui.Row(16, goodsCol, Ui.Card(_basket, 16).Min(300).Tall()).Tall());
        ShowBasket();
    }

    private bool Closed(Supplier s) => s.Level > W.S.Level && !W.S.Sandbox;

    private Control OrderRow(Supplier s, ProductDef p)
    {
        bool locked = Locked(p);
        long price = W.SupplierPrice(s, p.Id), market = W.Market(p.Id).Price;
        int have = W.Owned(p.Id), coming = W.Ordered(p.Id);
        var n = locked ? null : Ui.Label("", 18, null, true).Min(34);
        void Show() { if (n == null) return; int c = Basket.GetValueOrDefault(p.Id); n.Text = c.ToString(); n.AddThemeColorOverride("font_color", c > 0 ? Ui.Teal : Ui.Faint); }
        void Step(int by)
        {
            int most = W.Allotment(p) is > 0 and var a ? Math.Max(0, a - (W.Ordered(p.Id) + p.PackSize - 1) / p.PackSize) : 40, c = Basket.GetValueOrDefault(p.Id) + by;
            if (c > most && most < 40) G.Hud.Refused($"The {p.Model} is new and scarce. You get {W.Allotment(p)} cartons at a time.");
            c = Math.Clamp(c, 0, most); if (c == 0) Basket.Remove(p.Id); else Basket[p.Id] = c; Show(); ShowBasket();
        }
        Show();
        var name = Named(p); if (locked) name.Modulate = new Color(1, 1, 1, 0.45f);
        if (!locked && W.MissingShelf(p) is { } shelf) name.AddChild(Ui.Chip($"needs a {shelf.Name.ToLowerInvariant()}", Ui.Gold, 13).Mid().Tip("This box is too big for the shelves in your shop." + (p.Category == "case" ? "\nFor a PC that you build, it can stay in its carton." : "")));
        var row = Table.Cells((name, 0), (Table.Num(have + (coming > 0 ? $"+{coming}" : ""), have + coming == 0 ? Ui.Faint : null), 54), (Table.Num(Sold(p.Id, 7).ToString()), 70), (Table.Num(Money.Text(price), null, true), 82), (Table.Num(Money.Round(market), Ui.Soft), 82), (Table.Num(p.PackSize.ToString(), Ui.Soft), 46),
            (n == null ? Ui.Row(6, Ui.Icon("lock", 15, Ui.Faint), Ui.Label($"Level {p.UnlockLevel}", 15, Ui.Faint)) : Table.Stepper(n, Step, "One carton less", $"One more carton with {p.PackSize}"), 116));
        return new ClickRow(row, () => G.Open(new ProductSheet(G, p)), false, 5);
    }

    private string OrderText => _supplier + "|" + string.Join(",", Basket.Select(b => $"{b.Key}*{b.Value}"));

    private void ShowBasket()
    {
        Ui.Clear(_basket);
        var s = World.SupplierById(_supplier);
        _basket.AddChild(Ui.Row(8, Ui.Icon("cart", 20, Ui.Teal), Ui.Label("Your order", 19, null, true).Wide(), Basket.Count > 0 ? Ui.IconButton("trash", () => { Basket.Clear(); Again(); }, "Empty the list", 17, Ui.Soft) : null));
        long goods = Basket.Count == 0 ? 0 : W.OrderGoods(OrderText), total = goods + s.Fee;
        if (Basket.Count > 0)
        {
            var lines = Ui.Col(6);
            foreach (var (id, n) in Basket.OrderBy(b => b.Key, StringComparer.Ordinal))
            {
                var p = W.Data.P(id);
                lines.AddChild(Ui.Row(8, Ui.Photo(id, 32), Ui.Col(-3, Ui.Line1(p.Name, 15), Ui.Label($"{n * p.PackSize} {(n * p.PackSize == 1 ? "item" : "items")} in {n} {(n == 1 ? "carton" : "cartons")}", 13, Ui.Faint)).Wide().Mid(), Ui.Label(Money.Round(W.SupplierPrice(s, id) * n * p.PackSize), 15).Mid()));
            }
            _basket.AddChild(Ui.Scroll(Ui.Pad(lines, 0, 0, 10, 0)));
            _basket.AddChild(new HSeparator());
            _basket.AddChild(Ui.Col(3, Line("Goods", Money.Text(goods)), Line("Delivery", s.Fee == 0 ? "free" : Money.Text(s.Fee)), Line("Total", Money.Text(total), W.S.Cash < total ? Ui.Bad : null, true)));
            if (goods < s.MinOrder) _basket.AddChild(Ui.Label($"{Money.Round(s.MinOrder - goods)} more to reach the minimum order of {Money.Round(s.MinOrder)}.", 15, Ui.Gold, false, true));
            else if (Basket.Keys.Select(W.Data.P).Where(p => !W.Launched(p)).MaxBy(W.LaunchDay) is { } wait) _basket.AddChild(Ui.Label($"The {wait.Model} comes out on {World.Weekdays[(W.LaunchDay(wait) - 1) % 7]}, day {W.LaunchDay(wait)}. The whole order arrives that morning at the earliest.", 15, Ui.Gold, false, true));
            else _basket.AddChild(Ui.Label(s.DaysMax > 0 ? $"Arrives in {Days(s)}, early in the morning." : W.S.Phase == Phase.Morning ? "Arrives today, soon after opening." : W.S.Phase == Phase.Open && W.Minute < 17 * 60 ? "Arrives in about an hour." : "Arrives tomorrow morning.", 15, Ui.Soft, false, true));
            if (Basket.Keys.Select(W.Data.P).FirstOrDefault(p => W.MissingShelf(p) != null) is { } big) _basket.AddChild(Ui.Label($"The {big.Model} is too big for your shelves. To sell it you need a {W.MissingShelf(big)!.Name.ToLowerInvariant()}.", 15, Ui.Gold, false, true));
            _basket.AddChild(Ui.Button("Place the order", () => { if (G.Do(Op.PlaceOrder, s: OrderText)) { G.Hud.Toast($"Ordered from {s.Name}.", "good", "truck"); Basket.Clear(); Again(); } }, "main", "check"));
        }
        else
        {
            _basket.AddChild(Ui.Label("Choose cartons on the left. Delivered cartons stand in front of the shop.", 15, Ui.Soft, false, true));
            _basket.AddChild(Ui.Button("Fill up what sells", Suggest, "", "refresh").Tip("Adds a carton of everything that has sold in the last week and is running low"));
            _basket.AddChild(Ui.Gap(0, 4));
            var on = W.S.Orders.Where(o => !o.Arrived).OrderBy(o => o.DueDay).ThenBy(o => o.DueMinute).ToList();
            if (W.S.Complaints.Exists(q => q.Found)) _basket.AddChild(Faults());
            _basket.AddChild(Ui.Label("On the way", 17, null, true));
            if (on.Count == 0) _basket.AddChild(Ui.Label("No deliveries expected.", 15, Ui.Faint));
            var ways = Ui.Col(8);
            foreach (var o in on)
            {
                string when = o.DueDay > W.S.Day + 1 ? $"{World.Weekdays[(o.DueDay - 1) % 7]}, day {o.DueDay}" : o.DueDay == W.S.Day + 1 ? "tomorrow morning" : $"today, about {o.DueMinute / 60}:{o.DueMinute % 60 / 15 * 15:00}";
                ways.AddChild(Ui.Card(Ui.Col(1, Ui.Row(6, Ui.Line1(World.SupplierById(o.Supplier).Name, 15, null, true), Ui.Label(Money.Round(o.Total), 15)), Ui.Label($"{o.Lines.Sum(l => l.Qty)} items, {when}", 14, Ui.Soft)), 10).Tip(string.Join("\n", o.Lines.Select(l => $"{l.Qty} × {W.Data.P(l.Product).Name}"))));
            }
            _basket.AddChild(Ui.Scroll(ways));
        }
    }

    /// <summary>Crushed and incomplete cartons, and what the supplier offers for them.</summary>
    private Control Faults()
    {
        var all = Ui.Col(8, Ui.Row(8, Ui.Icon("alert", 18, Ui.Coral), Ui.Label("Something is wrong", 17, null, true)));
        foreach (var q in W.S.Complaints.Where(q => q.Found))
        {
            var p = W.Data.P(q.Product); var s = World.SupplierById(q.Supplier); int id = q.Id;
            string when = q.Day == W.S.Day ? "until tomorrow evening" : "until this evening";
            string? stuck = q.Crushed ? W.Check(G.S.Me, new Cmd(Op.Claim, id, 1)) : null;
            void Tell(int back) { if (Do(Op.Claim, id, back)) Again(); }
            var send = q.Crushed ? Ui.Button($"Send it back, {Money.Text(W.Refund(q, true))}", () => Tell(1), "main", "truck") : null;
            if (send != null && stuck != null) { send.Disabled = true; send.TooltipText = stuck; }
            all.AddChild(Ui.Card(Ui.Col(6, Ui.Row(8, Ui.Photo(q.Product, 34), Ui.Col(-3, Ui.Line1(p.Name, 15, null, true), Ui.Label(q.Crushed ? $"Carton with {q.Pieces}, crushed" : $"{q.Pieces} missing in the carton", 14, Ui.Coral)).Wide().Mid()),
                Ui.Label($"{s.Name} listens {when}.", 14, Ui.Soft, false, true), send, Ui.Button(q.Crushed ? $"Keep it, {Money.Text(W.Refund(q, false))} back" : $"Report it, {Money.Text(W.Refund(q, false))} back", () => Tell(0), q.Crushed ? "" : "main", "cash")), 10));
        }
        return all;
    }

    /// <summary>Puts a carton of everything into the basket that sells and is running out.</summary>
    private void Suggest()
    {
        var s = World.SupplierById(_supplier);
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
        if (n == 0) G.Hud.Toast("Nothing that sells is running low.", "info", "check");
        Again();
    }

    /// <summary>Opens the supplier page with these products already on the list.</summary>
    public void Order(IEnumerable<string> products)
    {
        var want = products.Where(p => W.Offers(World.SupplierById(_supplier), W.Data.P(p))).ToList();
        if (want.Count < products.Count()) _supplier = "cityparts";
        foreach (string p in products) if (W.Offers(World.SupplierById(_supplier), W.Data.P(p))) Basket[p] = Math.Max(1, Basket.GetValueOrDefault(p));
        Go("Suppliers");
    }

    // ---- market

    private static string _chosen = "";
    private static string _sort = "Biggest rise";

    private void MarketPage()
    {
        var known = W.Data.Products.Where(p => !Locked(p) && W.Launched(p) && InGroup(p)).ToList();
        IEnumerable<ProductDef> sorted = _sort switch { "Biggest rise" => known.OrderByDescending(p => Week(W.Market(p.Id))), "Biggest fall" => known.OrderBy(p => Week(W.Market(p.Id))), "Best seller" => known.OrderByDescending(p => Sold(p.Id, 14)), _ => known.OrderBy(p => p.Name, StringComparer.Ordinal) };
        var list = sorted.ToList();
        if (list.Count > 0 && !known.Exists(p => p.Id == _chosen)) _chosen = list[0].Id;
        var left = Ui.Col(5);
        foreach (var p in list)
        {
            var m = W.Market(p.Id); string id = p.Id;
            var spark = new LineChart { Small = true, Values = [.. m.History.TakeLast(30).Select(v => (double)v)], CustomMinimumSize = new Vector2(120, 34), SizeFlagsVertical = SizeFlags.ShrinkCenter, Label = i => Ago(m.History.TakeLast(30).Count() - 1 - i) };
            left.AddChild(new ClickRow(Table.Cells((Named(p, GameData.CategoryName(p.Category), 38), 0), (spark, 120), (Table.Num(Money.Round(m.Price), null, true), 84), (Trend(Week(m)), 74)), () => { _chosen = id; Again(); }, p.Id == _chosen, 4));
        }
        var right = Ui.Col(14);
        if (list.Count > 0)
        {
            var p = W.Data.P(_chosen); var m = W.Market(p.Id);
            var chart = new LineChart { Values = [.. m.History.Select(v => (double)v)], Label = i => Ago(m.History.Count - 1 - i), CustomMinimumSize = new Vector2(0, 230), Marks = [("MegaByte Market", m.Rival)] };
            if (W.S.Prices.ContainsKey(p.Id)) chart.Marks.Add(("You", W.PriceOf(p.Id)));
            right.AddChild(Ui.Card(Ui.Col(8, Ui.Row(12, Ui.Photo(p.Id, 52), Ui.Col(-2, Ui.Label(p.Name, 19, null, true), Ui.Label($"Market price {Money.Text(m.Price)}. {SpecText.Mood(W, p)}", 15, Ui.Soft, false, true)).Wide().Mid(), Ui.Button("Details", () => G.Open(new ProductSheet(G, p)))), chart), 14));
        }
        right.AddChild(Ui.Card(NewsList(5), 14));
        _content.AddChild(Ui.Row(10, Tabs(Groups.Select(x => x.Name), _group, x => _group = x).Wide()));
        _content.AddChild(Ui.Row(10, Search(), Tabs(["Biggest rise", "Biggest fall", "Best seller", "Name"], _sort, x => _sort = x).Wide()));
        FillList = Again;
        _scroll = Ui.Scroll(Ui.Pad(left, 0, 0, 12, 0));
        if (_scrolled.TryGetValue(_page, out int y) && y > 0) { var s = _scroll; Callable.From(() => { if (IsInstanceValid(s)) s.ScrollVertical = y; }).CallDeferred(); }
        _content.AddChild(Ui.Row(16, _scroll, Ui.Scroll(Ui.Pad(right, 0, 0, 8, 0)).Wide(0.92f)).Tall());
    }

    private static string Ago(int days) => days <= 0 ? "today" : days == 1 ? "yesterday" : $"{days} days ago";
}

/// <summary>Everything about one product: data, price history, stock and sales.</summary>
public partial class ProductSheet(Game g, ProductDef p) : Sheet(g)
{
    protected override float Wide => 980;
    protected override string Title => p.Name;
    protected override string Symbol => "box";
    protected override float Shade => 0.45f;
    public override bool Pauses => true;

    protected override void Fill()
    {
        var m = W.Market(p.Id);
        bool locked = p.UnlockLevel > W.S.Level && !W.S.Sandbox;
        int shelf = W.OnShelf(p.Id), owned = W.Owned(p.Id), coming = W.Ordered(p.Id);
        var facts = Ui.Col(4);
        foreach (var (name, value) in SpecText.Facts(p)) facts.AddChild(Line(name, value));
        facts.AddChild(Line("Warranty", SpecText.Warranty(p)));
        facts.AddChild(Line("Box", $"{p.BoxSizeCm[0]:0.#} × {p.BoxSizeCm[1]:0.#} × {p.BoxSizeCm[2]:0.#} cm, {p.PackSize} in a carton"));
        facts.AddChild(Line("Fits on", Places(), W.MissingShelf(p) != null ? Ui.Gold : null));
        var stage = new Stage { CustomMinimumSize = new Vector2(262, 236) };
        var closer = Ui.IconButton("eye", () => { G.Close(this); G.Open(new LookSheet(G, p, 0, false)); }, "Look closely", 18, Ui.Soft);
        closer.SetAnchorsPreset(LayoutPreset.BottomRight); closer.GrowHorizontal = GrowDirection.Begin; closer.GrowVertical = GrowDirection.Begin; closer.OffsetRight = closer.OffsetBottom = -4;
        stage.Ready += () => { stage.Show(p); stage.AddChild(closer); };
        var left = Ui.Col(12, Ui.Card(stage, 0, Ui.Ink), Ui.Row(8, Ui.Chip(GameData.CategoryName(p.Category), Ui.Teal), !W.Launched(p) ? Ui.Chip($"from day {W.LaunchDay(p)}", Ui.Gold) : locked ? Ui.Chip($"From level {p.UnlockLevel}", Ui.Gold) : W.Fresh(p) ? Ui.Chip("new", Ui.Good) : null), Ui.Label(p.Tagline, 16, Ui.Soft, false, true)).Min(262);
        var chart = !W.Launched(p) ? null : new LineChart { Values = [.. m.History.Select(v => (double)v)], Label = i => m.History.Count - 1 - i is var d && d == 0 ? "today" : d == 1 ? "yesterday" : $"{d} days ago", CustomMinimumSize = new Vector2(0, 190), Marks = [("MegaByte Market", m.Rival)] };
        if (W.S.Prices.ContainsKey(p.Id)) chart?.Marks.Add(("You", W.PriceOf(p.Id)));
        var days = W.S.Days.TakeLast(14).Append(W.S.Today).ToList();
        int sold = days.Sum(d => d.SoldByProduct.GetValueOrDefault(p.Id));
        var tiles = Ui.Row(10, Small("On the shelves", shelf.ToString()), Small("In store", (owned - shelf).ToString()), Small("On the way", coming.ToString()), Small("Sold in two weeks", sold.ToString()));
        var least = Ui.Label("", 18, null, true).Min(40);
        void Show() { int v = W.S.AutoOrder.GetValueOrDefault(p.Id); least.Text = v == 0 ? "off" : v.ToString(); }
        void Step(int by) { int v = Math.Clamp(W.S.AutoOrder.GetValueOrDefault(p.Id) + by, 0, 99); if (G.Do(Op.SetAutoOrder, v, s: p.Id)) Show(); }
        Show(); Live.Add(Show);
        var web = new CheckButton { Text = "Sell online", ButtonPressed = !W.S.WebHidden.ContainsKey(p.Id), FocusMode = FocusModeEnum.None };
        web.Toggled += on => { if (!G.Do(Op.HideWeb, on ? 0 : 1, s: p.Id)) web.SetPressedNoSignal(!on); };
        var right = Ui.Col(12, tiles, chart != null ? Ui.Card(Ui.Col(6, Ui.Label("Market price", 17, null, true), chart), 12) : Soon(m.Price), Ui.Card(facts, 14), Ui.Row(12, Ui.Label("Reorder below", 16, Ui.Soft).Tip("A shop manager orders new stock when fewer than this are left"), Table.Stepper(least, Step), Ui.Spring(), web)).Wide();
        Body.AddChild(Ui.Row(20, left, right));
        Body.AddChild(Ui.Row(10, Ui.Spring(), locked ? null : Ui.Button("Order", () => { G.Close(this); if (G.Sheets.LastOrDefault() is Computer c) c.Order([p.Id]); else { var n = new Computer(G); if (G.Open(n)) n.Order([p.Id]); } }, "", "truck"), Ui.Button("Set the price", () => { G.Close(this); G.Open(new PriceSheet(G, p)); }, "main", "tag")));
    }

    /// <summary>The furniture that has room for the box, in the words of the furniture list.</summary>
    private string Places()
    {
        var all = W.Data.Furniture.Where(d => d.HoldsStock).Select(d => (d.Name, Room: W.LevelsFor(d, p).Length, All: d.Levels.Count)).ToList();
        if (all.All(x => x.Room == x.All)) return "every shelf";
        string text = string.Join(", ", all.Where(x => x.Room > 0).Select(x => x.Name.ToLowerInvariant() + (x.Room < x.All ? " (not every board)" : "")));
        return W.MissingShelf(p) != null ? $"{text}; none in your shop" : text;
    }

    /// <summary>What is known about a model that is not out yet; it has no price history to show.</summary>
    private Control Soon(long price)
    {
        int day = W.LaunchDay(p);
        var rows = Ui.Col(6, Ui.Row(8, Ui.Icon("calendar", 20, Ui.Gold), Ui.Label($"Comes out on {World.Weekdays[(day - 1) % 7]}, day {day}", 17, null, true)), Line("Expected price in shops", $"about {Money.Round(price)}"));
        if (p.Replaces != "") rows.AddChild(Line("Follows", $"{W.Data.P(p.Replaces).Name}, now {Money.Round(W.Market(p.Replaces).Price)}"));
        if (W.Allotment(p) is > 0 and var most) rows.AddChild(Line("Scarce at first", $"{most} cartons for each shop"));
        rows.AddChild(Ui.Label("Everybody asks for a new model on its first days. Order now, and it arrives that morning at the earliest.", 15, Ui.Soft, false, true));
        return Ui.Card(rows, 14);
    }

    private static Control Small(string name, string value) => Ui.Card(Ui.Col(-2, Ui.Label(name, 14, Ui.Soft), Ui.Label(value, 22, null, true)), 11).Wide();
}
