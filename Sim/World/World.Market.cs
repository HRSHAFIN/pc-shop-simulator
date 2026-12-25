namespace PCShop.Sim;

// Prices, news, suppliers and deliveries.
public sealed partial class World
{
    public Supplier[] Suppliers => Data.Trade.Suppliers;
    public Supplier SupplierById(string id) => Data.Trade.Supplier(id);

    public bool Offers(Supplier s, ProductDef p) => (s.Only == null || s.Only.Contains(p.Category)) && (!s.Premium || p.UnlockLevel >= 4) && (p.Launch == 0 || S.Day >= LaunchDay(p) + (s.Used ? 20 : -ShownAhead)) && (!s.Used || p.UnlockLevel <= S.Level);

    /// <summary>Price for one item from this supplier today.</summary>
    public Taka SupplierPrice(Supplier s, string product)
    {
        double trust = 1 - 0.05 * Math.Min(100, S.SupplierTrust.GetValueOrDefault(s.Id)) / 100;
        return Taka.Max(new(5), Fine(_market[product].Price * (s.Price * trust * Wholesale(Data.P(product).Category))));
    }

    /// <summary>Prices in lists and on the market move in small steps: 5 Taka for small things, 10 for all others.</summary>
    private static Taka Fine(Taka t) => t.To(t.N < 1_000 ? 5 : 10);

    /// <summary>What shops pay compared with the price in the window.</summary>
    public double Wholesale(string category) => Data.Trade.Wholesale.GetValueOrDefault(category, 0.9);

    /// <summary>Reads "supplier|product*cartons,product*cartons".</summary>
    private (Supplier? S, List<(ProductDef P, int Cartons)> Lines, Msg? Bad) ReadOrder(string text)
    {
        var lines = new List<(ProductDef, int)>();
        string[] half = text.Split('|');
        var sup = half.Length == 2 ? Array.Find(Suppliers, x => x.Id == half[0]) : null;
        if (sup == null) return (null, lines, T("market.unknown-supplier"));
        foreach (string part in half[1].Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] q = part.Split('*');
            if (q.Length != 2 || !Data.HasProduct(q[0]) || !int.TryParse(q[1], out int n) || n is < 1 or > 40) return (sup, lines, T("market.the-order-could-not-be"));
            lines.Add((Data.P(q[0]), n));
        }
        return (sup, lines, lines.Count == 0 ? T("market.the-order-is-empty") : null);
    }

    public Taka OrderGoods(string text) { var (s, lines, bad) = ReadOrder(text); return bad != null || s == null ? Taka.Zero : lines.Sum(l => SupplierPrice(s, l.P.Id) * l.P.PackSize * l.Cartons); }

    private Msg? PlaceOrder(in Cmd c, bool apply)
    {
        var (s, lines, bad) = ReadOrder(c.S);
        if (bad != null || s == null) return bad;
        if (S.Level < s.Level && !S.Sandbox) return T("market.works-with-shops-from-level", s.Name, s.Level);
        foreach (var (p, _) in lines)
        {
            if (p.UnlockLevel > S.Level && !S.Sandbox) return T("market.unlocks-at-level", p.Name, p.UnlockLevel);
            if (!Announced(p)) return T("market.the-does-not-exist-yet", p.Name);
            if (!Offers(s, p)) return T("market.does-not-carry", s.Name, p.Name);
            int most = Allotment(p) * p.PackSize, more = Ordered(p.Id) + lines.Where(l => l.P == p).Sum(l => l.Cartons) * p.PackSize;
            if (most > 0 && more > most) return T("market.the-is-new-and-scarce", p.Model, Allotment(p));
        }
        Taka goods = OrderGoods(c.S), total = goods + s.Fee;
        if (goods < s.MinOrder) return T("market.minimum-order-is", s.MinOrder);
        if (total > S.Cash) return T("common.you-need", total);
        if (!apply) return null;
        var o = new PurchaseOrder { Id = NewId(), Supplier = s.Id, Total = total, Day = S.Day };
        double share = 1 + s.Fee / goods;
        foreach (var (p, n) in lines) o.Lines.Add(new OrderLine { Product = p.Id, Qty = n * p.PackSize, Cost = SupplierPrice(s, p.Id) * share });
        int days = _rMarket.Range(s.DaysMin, s.DaysMax + 1);
        o.DueDay = S.Day + days;
        o.DueMinute = MorningMinute;
        if (days == 0)
        {
            if (S.Phase == Phase.Morning) o.DueMinute = OpenMinute + 25;
            else if (S.Phase == Phase.Open && Minute < 17 * 60) o.DueMinute = Minute + _rMarket.Range(50, 80);
            else o.DueDay++;
        }
        if (_rMarket.Chance(s.Late)) o.DueDay++;
        // Ordered in advance: nothing leaves the warehouse before the first day of sale.
        int first = lines.Max(l => LaunchDay(l.P));
        if (first > S.Day && first >= o.DueDay) { o.DueDay = first; o.DueMinute = MorningMinute; }
        S.Orders.Add(o);
        Pay(total, "stock", s.Name);
        S.SupplierTrust[s.Id] = Math.Min(100, S.SupplierTrust.GetValueOrDefault(s.Id) + (int)Math.Min(10, 1 + total.N / 120_000));
        Count("orders");
        Say("ordered", o.Id, 0, 0, 0, s.Name, total);
        return null;
    }

    private Msg? SetAutoOrder(in Cmd c, bool apply)
    {
        if (!Data.HasProduct(c.S)) return T("common.unknown-product");
        if (c.A is < 0 or > 99) return T("market.choose-0-to-99");
        if (apply) { if (c.A == 0) S.AutoOrder.Remove(c.S); else S.AutoOrder[c.S] = c.A; }
        return null;
    }

    private void ArriveDeliveries()
    {
        foreach (var o in S.Orders)
        {
            if (o.Arrived || o.DueDay > S.Day || (o.DueDay == S.Day && o.DueMinute > Minute)) continue;
            o.Arrived = true;
            var s = SupplierById(o.Supplier);
            int count = 0;
            foreach (var l in o.Lines)
            {
                var p = Data.P(l.Product);
                for (int left = l.Qty; left > 0; left -= p.PackSize)
                {
                    var (x, z) = FreeDropSpot(p);
                    var k = new Carton { Id = NewId(), Product = p.Id, Supplier = s.Id };
                    S.Cartons.Add(k);
                    _cartons.Add(k.Id, k);
                    Stand(k, x, z);
                    int pieces = Math.Min(left, p.PackSize);
                    pieces -= Mishap(s, k, pieces, l.Cost);
                    for (int i = 0; i < pieces; i++)
                    {
                        var u = NewUnit(p.Id, l.Cost, s.Id);
                        if (s.Used) u.Condition = Condition.Refurbished;
                        if (_rMarket.Chance(s.Faulty)) u.Defect = _rMarket.Chance(0.45) ? Defect.Dead : _rMarket.Chance(0.5) ? Defect.Unstable : Defect.Cosmetic;
                        else if (k.Crushed) u.Defect = Bruise();
                        Move(u, Place.Carton, k.Id);
                    }
                    count++;
                }
            }
            Say("delivery", o.Id, count, 0, 0, s.Name);
            Note(T("market.delivered-to-the-front-of", s.Name, count), "good");
        }
        S.Orders.RemoveAll(o => o.Arrived && o.Day < S.Day - 14);
    }

    // ---- market

    private void MoveMarket(int day)
    {
        foreach (var m in S.Market)
        {
            var p = Data.P(m.Product);
            int launch = LaunchDay(p);
            if (launch >= Math.Max(1, day)) { m.Price = m.Rival = LaunchPrice(p); m.Life = 1; m.History.Clear(); m.History.Add((int)m.Price.N); if (launch != day) continue; }
            m.Demand += (1 - m.Demand) * 0.10;
            m.Supply += (1 - m.Supply) * 0.10;
            m.Noise = Math.Clamp(m.Noise * 0.82 + _rMarket.Between(-0.016, 0.016) * S.VolatilitySetting, -0.07, 0.07);
            // Everything gets old slowly, and quickly once something newer is on sale.
            int since = Newer(p) is { } next ? day - LaunchDay(next) : -1;
            if (day > 0) m.Life = since is >= 0 and < 15 ? Math.Max(0.50, m.Life - 0.014) : Math.Max(Math.Min(m.Life, 0.62), m.Life - 0.0011);
            var (d, s) = Pull(p, day);
            double target = p.Price.N * m.Life * Det.Pow(d / s, 0.35 * S.VolatilitySetting) * (1 + m.Noise);
            // Prices drift towards their target over a few days instead of jumping.
            m.Price = Fine(Taka.Of(m.Price.N + (target - m.Price.N) * 0.45));
            m.Rival = Fine(Taka.Of(m.Rival.N + (m.Price.N * _rMarket.Between(0.93, 1.05) - m.Rival.N) * 0.35));
            m.History.Add((int)m.Price.N);
            if (m.History.Count > 60) m.History.RemoveAt(0);
        }
    }

    private void MakeNews()
    {
        S.News.RemoveAll(n => n.EndDay < S.Day - 10);
        LaunchNews();
        int week = (S.Day - 1) % 28;
        if (week == 23) AddNews(Data.Stories.BigSale, Data.Stories.BigSale.Days, 1);
        int running = S.News.Count(n => n.EndDay >= S.Day && n.Kind is not ("sale" or "soon" or "launch"));
        if (S.Day < 3 || running >= 2 || !_rMarket.Chance(running == 0 ? 0.42 : 0.16)) return;
        for (int tries = 0; tries < 8; tries++)
        {
            var e = _rMarket.Pick(Data.Stories.News);
            if (S.News.Exists(n => n.Story == e.Id)) continue;
            AddNews(e, e.Days + _rMarket.Range(-1, 2), _rMarket.Chance(0.6) ? 1 : 0);
            return;
        }
    }

    private void AddNews(NewsStory e, int days, int ahead) => AddNews(new NewsItem
    {
        Story = e.Id, Kind = e.Kind, Category = e.Category, Brand = e.Brand, Demand = e.Demand, Supply = e.Supply, Visitors = e.Visitors, Day = S.Day + ahead, EndDay = S.Day + ahead + Math.Max(1, days) - 1,
        Title = T($"news.{e.Id}.title"), Text = T($"news.{e.Id}.text"),
    });

    private void AddNews(NewsItem n)
    {
        n.Id = NewId();
        S.News.Add(n);
        Say("news", n.Id, 0, 0, 0, n.Title);
    }
}
