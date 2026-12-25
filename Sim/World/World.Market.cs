namespace PCShop.Sim;

public sealed record Supplier(string Id, string Name, string Text, double Price, int DaysMin, int DaysMax, long MinOrder, long Fee, double Faulty, double Late, double Careless, double Pays, int Level, bool Used, bool Premium, string[]? Only);

// Prices, news, suppliers and deliveries.
public sealed partial class World
{
    public static readonly Supplier[] Suppliers =
    [
        new("cityparts", "City Parts Depot", "Around the corner. Same-day delivery, no minimum, but you pay for the comfort.", 0.78, 0, 0, 0, 1200, 0.010, 0.01, 0.012, 1.0, 1, false, false, null),
        new("nordhall", "Nordhall Distribution", "The national wholesaler. Solid prices, next-day trucks.", 0.70, 1, 2, 30_000, 2500, 0.015, 0.03, 0.020, 1.0, 2, false, false, null),
        new("secondlife", "Second Life Refurb", "Tested used parts at half price. Some surprises included.", 0.42, 2, 3, 20_000, 2000, 0.090, 0.04, 0.030, 0.8, 3, true, false, ["cpu", "gpu", "ram", "ssd", "hdd", "monitor", "laptop", "psu"]),
        new("farport", "Farport Import", "Straight from the container. Very cheap, slow, and not everything survives the trip.", 0.60, 4, 6, 80_000, 6000, 0.060, 0.12, 0.065, 0.6, 4, false, false, null),
        new("signature", "Signature Partners", "Official partner of the premium brands. The best parts at good terms, for respected shops.", 0.64, 2, 2, 100_000, 0, 0.004, 0.01, 0.005, 1.0, 6, false, true, null),
    ];

    public static Supplier SupplierById(string id) => Array.Find(Suppliers, s => s.Id == id) ?? throw new KeyNotFoundException("Unknown supplier " + id);

    public bool Offers(Supplier s, ProductDef p) => (s.Only == null || s.Only.Contains(p.Category)) && (!s.Premium || p.UnlockLevel >= 4) && (p.Launch == 0 || S.Day >= LaunchDay(p) + (s.Used ? 20 : -ShownAhead)) && (!s.Used || p.UnlockLevel <= S.Level);

    /// <summary>Price for one item from this supplier today.</summary>
    public long SupplierPrice(Supplier s, string product)
    {
        double trust = 1 - 0.05 * Math.Min(100, S.SupplierTrust.GetValueOrDefault(s.Id)) / 100;
        return Math.Max(50, (long)Math.Round(_market[product].Price * s.Price * trust * Wholesale(Data.P(product).Category) / 10) * 10);
    }

    /// <summary>Big-ticket parts leave little profit, small accessories a lot. Just like in real shops.</summary>
    public static double Wholesale(string category) => category switch
    {
        "gpu" or "cpu" or "laptop" or "desktop" => 0.98, "motherboard" or "ram" or "ssd" or "hdd" or "monitor" => 0.94, "psu" or "case" or "cooler" or "networking" or "ups" => 0.89,
        "keyboard" or "mouse" or "headset" or "speaker" or "microphone" or "webcam" or "controller" or "chair" => 0.82, _ => 0.64,
    };

    /// <summary>Reads "supplier|product*cartons,product*cartons".</summary>
    private (Supplier? S, List<(ProductDef P, int Cartons)> Lines, string? Bad) ReadOrder(string text)
    {
        var lines = new List<(ProductDef, int)>();
        string[] half = text.Split('|');
        var sup = half.Length == 2 ? Array.Find(Suppliers, x => x.Id == half[0]) : null;
        if (sup == null) return (null, lines, "Unknown supplier.");
        foreach (string part in half[1].Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] q = part.Split('*');
            if (q.Length != 2 || !Data.HasProduct(q[0]) || !int.TryParse(q[1], out int n) || n is < 1 or > 40) return (sup, lines, "The order could not be read.");
            lines.Add((Data.P(q[0]), n));
        }
        return (sup, lines, lines.Count == 0 ? "The order is empty." : null);
    }

    public long OrderGoods(string text) { var (s, lines, bad) = ReadOrder(text); return bad != null || s == null ? 0 : lines.Sum(l => SupplierPrice(s, l.P.Id) * l.P.PackSize * l.Cartons); }

    private string? PlaceOrder(in Cmd c, bool apply)
    {
        var (s, lines, bad) = ReadOrder(c.S);
        if (bad != null || s == null) return bad;
        if (S.Level < s.Level && !S.Sandbox) return $"{s.Name} works with shops from level {s.Level}.";
        foreach (var (p, _) in lines)
        {
            if (p.UnlockLevel > S.Level && !S.Sandbox) return $"{p.Name} unlocks at level {p.UnlockLevel}.";
            if (!Announced(p)) return $"The {p.Name} does not exist yet.";
            if (!Offers(s, p)) return $"{s.Name} does not carry {p.Name}.";
            int most = Allotment(p) * p.PackSize, more = Ordered(p.Id) + lines.Where(l => l.P == p).Sum(l => l.Cartons) * p.PackSize;
            if (most > 0 && more > most) return $"The {p.Model} is new and scarce. Each shop gets {Allotment(p)} cartons at a time.";
        }
        long goods = OrderGoods(c.S), total = goods + s.Fee;
        if (goods < s.MinOrder) return $"Minimum order is {Det.Money(s.MinOrder)}.";
        if (total > S.Cash) return $"You need {Det.Money(total)}.";
        if (!apply) return null;
        var o = new PurchaseOrder { Id = NewId(), Supplier = s.Id, Total = total, Day = S.Day };
        double share = 1 + (double)s.Fee / goods;
        foreach (var (p, n) in lines) o.Lines.Add(new OrderLine { Product = p.Id, Qty = n * p.PackSize, Cost = (long)(SupplierPrice(s, p.Id) * share) });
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
        S.SupplierTrust[s.Id] = Math.Min(100, S.SupplierTrust.GetValueOrDefault(s.Id) + (int)Math.Min(10, 1 + total / 100_000));
        Count("orders");
        Say("ordered", o.Id, 0, 0, 0, s.Name, total);
        return null;
    }

    private string? SetAutoOrder(in Cmd c, bool apply)
    {
        if (!Data.HasProduct(c.S)) return "Unknown product.";
        if (c.A is < 0 or > 99) return "Choose 0 to 99.";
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
                        u.Used = s.Used;
                        if (_rMarket.Chance(s.Faulty)) u.Defect = _rMarket.Chance(0.45) ? Defect.Dead : _rMarket.Chance(0.5) ? Defect.Unstable : Defect.Cosmetic;
                        else if (k.Crushed) u.Defect = Bruise();
                        Move(u, Place.Carton, k.Id);
                    }
                    count++;
                }
            }
            Say("delivery", o.Id, count, 0, 0, s.Name);
            Note($"{s.Name} delivered {count} {(count == 1 ? "carton" : "cartons")} to the front of the shop.", "good");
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
            if (launch >= Math.Max(1, day)) { m.Price = m.Rival = LaunchPrice(p); m.Life = 1; m.History.Clear(); m.History.Add((int)m.Price); if (launch != day) continue; }
            m.Demand += (1 - m.Demand) * 0.10;
            m.Supply += (1 - m.Supply) * 0.10;
            m.Noise = Math.Clamp(m.Noise * 0.82 + _rMarket.Between(-0.016, 0.016) * S.VolatilitySetting, -0.07, 0.07);
            // Everything gets old slowly, and quickly once something newer is on sale.
            int since = Newer(p) is { } next ? day - LaunchDay(next) : -1;
            if (day > 0) m.Life = since is >= 0 and < 15 ? Math.Max(0.50, m.Life - 0.014) : Math.Max(Math.Min(m.Life, 0.62), m.Life - 0.0011);
            var (d, s) = Pull(p, day);
            double target = p.BasePriceCents * m.Life * Det.Pow(d / s, 0.35 * S.VolatilitySetting) * (1 + m.Noise);
            // Prices drift towards their target over a few days instead of jumping.
            m.Price = (long)Math.Round((m.Price + (target - m.Price) * 0.45) / 10) * 10;
            m.Rival = (long)Math.Round((m.Rival + (m.Price * _rMarket.Between(0.93, 1.05) - m.Rival) * 0.35) / 10) * 10;
            m.History.Add((int)m.Price);
            if (m.History.Count > 60) m.History.RemoveAt(0);
        }
    }

    private static readonly (string Kind, string Cat, string Brand, double Demand, double Supply, double Visitors, int Days, string Title, string Text)[] NewsPool =
    [
        ("shortage", "ram", "", 1.0, 0.45, 1, 9, "Memory plant halts production", "A power failure stopped one of the big memory plants. Memory will be scarce for a while."),
        ("shortage", "gpu", "", 1.15, 0.50, 1, 8, "Graphics chips delayed", "Shipping problems keep graphics cards off the shelves nationwide."),
        ("shortage", "ssd,hdd", "", 1.0, 0.55, 1, 7, "Flash prices climb", "Phone makers are buying up flash storage. Drives get dearer."),
        ("shortage", "cpu,motherboard", "", 1.0, 0.60, 1, 7, "Chip factory maintenance", "Processors and boards arrive slowly this week."),
        ("glut", "monitor", "", 1.0, 1.9, 1, 8, "Warehouses full of monitors", "Makers overproduced. Monitor prices are falling."),
        ("glut", "ssd", "", 1.0, 2.0, 1, 8, "Storage gets cheap", "Too many drives, too few buyers. A good time to stock up."),
        ("glut", "gpu", "Orrin", 1.0, 1.8, 1, 7, "Orrin clears its warehouses", "The next generation is near, so Orrin cards are sold off."),
        ("hype", "gpu,monitor,ram", "", 1.75, 1, 1.12, 6, "Starfall Harbor breaks records", "The new game everyone talks about needs serious hardware."),
        ("hype", "headset,controller,mouse,keyboard,mousepad", "", 1.8, 1, 1.12, 5, "Esports finals in town", "Fans want to play like their heroes."),
        ("hype", "microphone,webcam,headset", "", 1.9, 1, 1.05, 6, "Everybody starts streaming", "Cameras and microphones are suddenly in demand."),
        ("hype", "laptop,monitor,networking,webcam", "", 1.6, 1, 1.05, 7, "Offices go flexible", "Companies let people work from home again."),
        ("school", "laptop,accessory,adapter,mouse,ssd", "", 1.6, 1, 1.15, 8, "Term starts soon", "Students are shopping for equipment."),
        ("fair", "", "", 1, 1, 1.35, 2, "Street festival", "Music and food stalls bring crowds to our street."),
        ("rival", "", "", 1, 1, 0.84, 3, "MegaByte Market holds a sale", "The chain store at the ring road is luring shoppers away."),
        ("roadworks", "", "", 1, 1, 0.78, 3, "Roadworks on our street", "The council is replacing pipes. Fewer people will pass by."),
        ("heat", "cooler,fan,paste", "", 2.1, 0.9, 1, 5, "Heatwave", "PCs all over town are overheating."),
        ("storm", "ups,networking", "", 2.0, 0.9, 0.95, 4, "Power cuts after storms", "People want to protect their equipment."),
    ];

    private void MakeNews()
    {
        S.News.RemoveAll(n => n.EndDay < S.Day - 10);
        LaunchNews();
        int week = (S.Day - 1) % 28;
        if (week == 23) AddNews("sale", "", "", 1.25, 1, 1.65, 3, "Big Friday weekend", "The busiest shopping days of the month. Stock up and set your offers.", 1);
        int running = S.News.Count(n => n.EndDay >= S.Day && n.Kind is not ("sale" or "soon" or "launch"));
        if (S.Day < 3 || running >= 2 || !_rMarket.Chance(running == 0 ? 0.42 : 0.16)) return;
        for (int tries = 0; tries < 8; tries++)
        {
            var e = _rMarket.Pick(NewsPool);
            if (S.News.Exists(n => n.Title == e.Title)) continue;
            AddNews(e.Kind, e.Cat, e.Brand, e.Demand, e.Supply, e.Visitors, e.Days + _rMarket.Range(-1, 2), e.Title, e.Text, _rMarket.Chance(0.6) ? 1 : 0);
            return;
        }
    }

    private void AddNews(string kind, string cat, string brand, double demand, double supply, double visitors, int days, string title, string text, int ahead)
    {
        AddNews(new NewsItem { Kind = kind, Category = cat, Brand = brand, Demand = demand, Supply = supply, Visitors = visitors, Day = S.Day + ahead, EndDay = S.Day + ahead + Math.Max(1, days) - 1, Title = title, Text = text });
    }

    private void AddNews(NewsItem n)
    {
        n.Id = NewId();
        S.News.Add(n);
        Say("news", n.Id, 0, 0, 0, n.Title);
    }
}
