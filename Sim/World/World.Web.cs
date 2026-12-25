namespace PCShop.Sim;

public sealed record ShipBox(string Id, string Name, float W, float H, float D, long Cost);
public sealed record ShipMethod(string Id, string Name, long Charge, long Cost, int DaysMin, int DaysMax);

// The online store: orders, packing, courier, delivery.
public sealed partial class World
{
    public const int WebLevel = 3;
    public static readonly int[] CourierMinutes = [12 * 60, 17 * 60];
    public static readonly ShipBox[] ShipBoxes = [new("S", "Small", 0.26f, 0.12f, 0.20f, 40), new("M", "Medium", 0.42f, 0.24f, 0.32f, 90), new("L", "Large", 0.60f, 0.34f, 0.46f, 180), new("XL", "Extra large", 0.96f, 0.56f, 0.56f, 350)];
    public static readonly ShipMethod[] ShipMethods = [new("standard", "Standard", 590, 450, 2, 4), new("express", "Express", 1290, 950, 1, 1), new("pickup", "Pick-up in shop", 0, 0, 0, 0), new("local", "Local delivery", LocalCharge, 450, 1, 1)];
    private static readonly string[] Streets = ["Elm Street", "Station Road", "Mill Lane", "Park Row", "Canal Street", "Church Square", "Tanner's Yard", "Rosewood Avenue", "Market Street", "Bridge Street"];
    private static readonly string[] Towns = ["Ashford", "Briar Hill", "Cinderford", "Dunmoor", "Eastwick", "Fernley", "Glenrock", "Harrowgate", "Ivybridge", "Kingsmere", "Larkfield", "Marlow", "Northwell", "Oakhaven", "Penrose", "Ridgeway", "Stonebridge", "Thornbury", "Westbrook"];

    private string? OpenWeb(in Cmd c, bool apply)
    {
        if (S.WebOpen && c.A == 1) return "The online store is already open.";
        if (c.A == 1 && S.Level < WebLevel && !S.Sandbox) return $"Unlocks at level {WebLevel}.";
        if (c.A == 1 && !S.Furniture.Exists(f => Data.F(f.Def).Kind == "packing")) return "You need a packing table first.";
        if (!apply) return null;
        S.WebOpen = c.A == 1;
        S.NextWeb = 0.4;
        if (S.WebOpen) { Count("webopen"); Note("Your online store is live.", "good"); }
        return null;
    }

    private string? HideWeb(in Cmd c, bool apply)
    {
        if (!Data.HasProduct(c.S)) return "Unknown product.";
        if (apply) { if (c.A == 1) S.WebHidden[c.S] = true; else S.WebHidden.Remove(c.S); }
        return null;
    }

    /// <summary>Items that can be sold online right now: owned, not reserved, not in someone's hands.</summary>
    public int WebStock(string product) { int n = 0; foreach (var u in S.Units) if (u.Product == product && !u.Used && u.Reserved == 0 && u.At is Place.Lane or Place.Carton) n++; return n; }

    public double WebOrdersPerDay()
    {
        if (!S.WebOpen) return 0;
        int listed = 0;
        foreach (var p in Data.Products) if (!S.WebHidden.ContainsKey(p.Id) && S.Prices.ContainsKey(p.Id) && WebStock(p.Id) > 0) listed++;
        return (1.2 + listed * 0.12) * (0.35 + S.Rating * 0.17) * (1 + 0.16 * (S.Level - WebLevel)) * (S.AdDaysLeft > 0 ? 1.25 : 1) * S.DemandSetting;
    }

    private void WebMinute()
    {
        if (!S.WebOpen) return;
        S.NextWeb -= WebOrdersPerDay() / (CloseMinute - OpenMinute);
        if (S.NextWeb > 0) return;
        S.NextWeb += -Det.Ln(1 - _rWeb.NextDouble() * 0.98);
        MakeWebOrder();
    }

    private void MakeWebOrder()
    {
        var pool = Data.Products.Where(p => !S.WebHidden.ContainsKey(p.Id) && S.Prices.ContainsKey(p.Id) && WebStock(p.Id) > 0).ToList();
        if (pool.Count == 0) return;
        var w = new double[pool.Count];
        for (int i = 0; i < w.Length; i++) w[i] = Wanted(pool[i]) * Det.Pow((double)PriceOf(pool[i].Id) / _market[pool[i].Id].Price, -3.2) / (1 + pool[i].BasePriceCents / 60000.0);
        var o = new WebOrder { Id = NewId(), Day = S.Day, Name = Person(_rWeb).Name, Town = _rWeb.Pick(Towns), Method = _rWeb.Chance(0.22) ? "express" : _rWeb.Chance(0.15) ? "pickup" : HasDriver() && _rWeb.Chance(0.5) ? "local" : "standard" };
        if (o.Method == "local") o.Town = _rWeb.Pick(Streets);
        int lines = _rWeb.Chance(0.28) ? 2 : 1;
        for (int i = 0; i < lines; i++)
        {
            var p = pool[_rWeb.PickWeighted(w)];
            if (o.Lines.Exists(l => l.Product == p.Id)) continue;
            // Shoppers online see the price at once; a high one means no order.
            if (!_rWeb.Chance(Math.Min(1, Det.Pow((double)PriceOf(p.Id) / _market[p.Id].Price, -3.2) * 1.05))) continue;
            int qty = p.BasePriceCents < 2000 && _rWeb.Chance(0.3) ? 2 : 1;
            qty = Math.Min(qty, WebStock(p.Id));
            if (qty == 0) continue;
            o.Lines.Add(new OrderLine { Product = p.Id, Qty = qty, Cost = PriceOf(p.Id) });
            Reserve(o.Id, p.Id, qty);
        }
        if (o.Lines.Count == 0) return;
        var m = Array.Find(ShipMethods, x => x.Id == o.Method)!;
        o.Total = o.Lines.Sum(l => l.Cost * l.Qty) + m.Charge;
        o.ShipBy = o.Method is "express" or "local" ? (Minute < 15 * 60 + 30 ? S.Day : S.Day + 1) : S.Day + 1;
        S.WebOrders.Add(o);
        S.Today.WebOrders++;
        Say("weborder", o.Id, 0, 0, 0, o.Name, o.Total);
    }

    private void Reserve(int order, string product, int qty)
    {
        foreach (var place in new[] { Place.Lane, Place.Carton })
            foreach (var u in S.Units)
                if (qty > 0 && u.Product == product && !u.Used && u.Reserved == 0 && u.At == place) { u.Reserved = order; qty--; }
        StockVersion++;
    }

    /// <summary>Another item of the same kind that is free to take the place of one that was set aside, or null.</summary>
    private Unit? StandIn(Unit u) { foreach (var x in S.Units) if (x != u && x.Product == u.Product && !x.Used && x.Reserved == 0 && x.At is (Place.Lane or Place.Carton)) return x; return null; }

    private void Unreserve(int order) { foreach (var u in S.Units) if (u.Reserved == order) u.Reserved = 0; StockVersion++; }

    // ---- packing

    private WebOrder? Packing(int id, out string? bad)
    {
        var o = WebById(id);
        bad = o == null ? "That order is gone." : o.Status != "packing" ? "This order is not on the packing table." : null;
        return o;
    }

    private string? StartPacking(in Cmd c, bool apply)
    {
        if (WebById(c.A) is not { } o || o.Status != "new") return "This order is not waiting.";
        if (FurnitureById(c.B) is not { } f || Data.F(f.Def).Kind != "packing") return "You need a packing table.";
        int table = c.B;
        if (S.WebOrders.Exists(x => x.Table == table && x.Status == "packing")) return "Finish the parcel on this table first.";
        if (apply) { o.Status = "packing"; o.Table = c.B; Say("packing", o.Id, c.B); }
        return null;
    }

    /// <summary>Puts an item from the hand into the parcel. A order, B unit (0: whatever fits).</summary>
    private string? PackUnit(int actor, in Cmd c, bool apply)
    {
        var o = Packing(c.A, out string? bad);
        if (o == null || bad != null) return bad;
        if (o.Taped) return "The box is already taped.";
        var h = HandOf(actor);
        int unit = 0;
        foreach (int id in h.Units)
            if ((c.B == 0 || c.B == id) && !U(id).Used && o.Lines.Exists(l => l.Product == U(id).Product && o.Units.Count(x => U(x).Product == l.Product) < l.Qty)) { unit = id; break; }
        if (unit == 0) return h.Units.Count == 0 ? "Fetch the items first." : h.Units.Exists(id => U(id).Used && o.Lines.Exists(l => l.Product == U(id).Product)) ? "They ordered a new one, not a used one." : "That is not part of this order.";
        if (!apply) return null;
        var u = U(unit);
        // Taking a different box of the same product frees the one that was reserved.
        if (u.Reserved != o.Id)
        {
            int theirs = u.Reserved;
            var mine = S.Units.Find(x => x.Reserved == o.Id && x.Product == u.Product && x.At != Place.Parcel);
            if (mine != null) mine.Reserved = theirs;
            u.Reserved = o.Id;
        }
        Move(u, Place.Parcel, o.Id);
        Say("pack", o.Id, unit);
        return null;
    }

    public bool BoxFits(WebOrder o, ShipBox b)
    {
        double volume = 0;
        float[] inside = [b.W, b.H, b.D];
        Array.Sort(inside);
        foreach (var l in o.Lines)
        {
            var p = Data.P(l.Product);
            float[] s = [p.W, p.H, p.D];
            Array.Sort(s);
            if (s[0] > inside[0] || s[1] > inside[1] || s[2] > inside[2]) return false;
            volume += (double)p.W * p.H * p.D * l.Qty;
        }
        return volume <= b.W * b.H * b.D * 0.92;
    }

    private string? ChooseBox(in Cmd c, bool apply)
    {
        var o = Packing(c.A, out string? bad);
        if (o == null || bad != null) return bad;
        if (o.Taped) return "The box is already taped.";
        string id = c.S;
        var b = Array.Find(ShipBoxes, x => x.Id == id);
        if (b == null) return "Unknown box.";
        if (!BoxFits(o, b)) return "The items do not fit in this box.";
        if (apply) { o.Box = b.Id; Say("box", o.Id); }
        return null;
    }

    private string? AddPadding(in Cmd c, bool apply)
    {
        var o = Packing(c.A, out string? bad);
        if (o == null || bad != null) return bad;
        if (o.Box == "") return "Choose a box first.";
        if (o.Taped) return "The box is already taped.";
        if (apply) { o.Padding = !o.Padding; Say("padding", o.Id); }
        return null;
    }

    private string? AddPaper(in Cmd c, bool apply)
    {
        var o = Packing(c.A, out string? bad);
        if (o == null || bad != null) return bad;
        if (o.Taped) return "The box is already taped.";
        if (apply) { o.Paper = !o.Paper; Say("paper", o.Id); }
        return null;
    }

    private string? TapeBox(int actor, in Cmd c, bool apply)
    {
        var o = Packing(c.A, out string? bad);
        if (o == null || bad != null) return bad;
        if (o.Box == "") return "Choose a box first.";
        if (o.Taped) return "It is already taped.";
        int need = o.Lines.Sum(l => l.Qty);
        if (o.Units.Count < need) return $"{need - o.Units.Count} {(need - o.Units.Count == 1 ? "item is" : "items are")} still missing.";
        if (!apply) return null;
        o.Taped = true;
        Say("tape", o.Id);
        if (HasTool("sealer")) Do(actor, new Cmd(Op.PrintLabel, o.Id));
        return null;
    }

    private string? PrintLabel(in Cmd c, bool apply)
    {
        var o = Packing(c.A, out string? bad);
        if (o == null || bad != null) return bad;
        if (!o.Taped) return "Tape the box first.";
        if (S.PowerOut) return "The label printer has no power.";
        if (!apply) return null;
        o.Label = $"{o.Name}, {o.Town}";
        o.Status = "packed";
        var b = Array.Find(ShipBoxes, x => x.Id == o.Box)!;
        double fill = o.Lines.Sum(l => (double)Data.P(l.Product).W * Data.P(l.Product).H * Data.P(l.Product).D * l.Qty) / (b.W * b.H * b.D);
        o.Damage = o.Padding ? 0.008 : 0.07 + 0.16 * (1 - Math.Min(1, fill));
        if (o.Lines.Exists(l => Data.P(l.Product).Category is "monitor" or "case" or "hdd" or "laptop" or "desktop")) o.Damage *= 1.7;
        Pay(b.Cost + (o.Padding ? 35 : 0) + (o.Paper ? 5 : 0), "shipping", "Packaging");
        Say("label", o.Id);
        AddXp(4);
        return null;
    }

    private string? CancelWeb(in Cmd c, bool apply)
    {
        if (WebById(c.A) is not { } o || o.Status is not ("new" or "packing")) return "This order can no longer be cancelled.";
        if (!apply) return null;
        foreach (int id in o.Units.ToArray()) PutAwaySomewhere(U(id));
        Unreserve(o.Id);
        o.Status = "cancelled";
        AddReview(o.Name, 30, "My order was cancelled.", true);
        return null;
    }

    // ---- courier and delivery

    private void CourierMinute()
    {
        if (!S.WebOpen || !CourierMinutes.Contains(Minute) || !S.WebOrders.Exists(o => o.Status == "packed" && ByCourier(o))) return;
        var sent = S.WebOrders.Where(o => o.Status == "packed" && ByCourier(o)).Select(o => o.Id).ToList();
        Say("courier", sent.Count, 0, 0, 0, string.Join(',', sent));
        foreach (var o in S.WebOrders)
        {
            if (o.Status != "packed" || !ByCourier(o)) continue;
            var m = Array.Find(ShipMethods, x => x.Id == o.Method)!;
            o.Status = "sent";
            o.ArriveDay = S.Day + _rWeb.Range(m.DaysMin, m.DaysMax + 1) + (_rWeb.Chance(0.03) ? 1 : 0);
            Pay(m.Cost, "shipping", "Courier");
            EarnTaxed(o.Total - o.Lines.Sum(l => l.Cost * l.Qty), "shipping", "Delivery charge");
            foreach (int id in o.Units.ToArray())
            {
                var u = U(id);
                if (u.Defect == Defect.Dead) o.Damage = Math.Max(o.Damage, 0.95);
                BookSale(u, o.Lines.Find(l => l.Product == u.Product)!.Cost, null, "online");
            }
            Count("shipped");
        }
    }

    private void WebMorning()
    {
        foreach (var o in S.WebOrders)
        {
            if (o.Status == "sent" && o.ArriveDay <= S.Day)
            {
                bool late = o.ArriveDay - o.Day > (o.Method == "express" ? 2 : 5), broken = _rWeb.Chance(o.Damage);
                long goods = o.Lines.Sum(l => l.Cost * l.Qty);
                if (broken)
                {
                    o.Status = "returned";
                    Pay(goods, "refunds", "Damaged in transit: " + o.Name);
                    Note($"A parcel for {o.Name} arrived damaged. You refunded {Det.Money(goods)}.", "bad");
                    AddReview(o.Name, 22, Words(o.Padding ? WebBroken : WebLoose, o.Id), true);
                }
                else
                {
                    o.Status = "delivered";
                    AddXp(6);
                    double ratio = o.Lines.Average(l => (double)l.Cost / _market[l.Product].Price);
                    double score = 62 + (o.Paper ? 8 : 0) + (o.Padding ? 6 : -6) + (late ? -30 : 8) + (1 - ratio) * 60;
                    if (_rWeb.Chance(0.34)) AddReview(o.Name, score, Words(late ? WebLate : o.Paper ? WebCard : WebGood, o.Id, Data.P(o.Lines[0].Product).Category), true);
                }
            }
            else if (o.Status is "new" or "packing" && S.Day > o.ShipBy)
            {
                if (S.Day > o.ShipBy + 2) { foreach (int id in o.Units.ToArray()) PutAwaySomewhere(U(id)); Unreserve(o.Id); o.Status = "cancelled"; AddReview(o.Name, 12, Words(WebNever, o.Id), true); Note($"{o.Name} cancelled an online order that was never sent.", "bad"); }
                else Note($"The online order for {o.Name} is late.", "warn");
            }
            else if (o.Status == "packed" && o.Method == "pickup" && S.Day > o.Day + 6)
            {
                foreach (int id in o.Units.ToArray()) PutAwaySomewhere(U(id));
                Unreserve(o.Id);
                o.Status = "cancelled";
            }
        }
        S.WebOrders.RemoveAll(o => o.Status is "delivered" or "returned" or "cancelled" && o.Day < S.Day - 8 && o.Status is "delivered" or "returned" or "cancelled");
    }
}
