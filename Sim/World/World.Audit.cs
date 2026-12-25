namespace PCShop.Sim;

public sealed partial class World
{
    /// <summary>Looks for broken books: items in two places, lost items, wrong lists. Empty when all is well.</summary>
    public List<string> Audit()
    {
        var bad = new List<string>();
        var where = new Dictionary<int, string>();
        void Put(IEnumerable<int> ids, Place at, int holder, string name)
        {
            foreach (int id in ids)
            {
                if (!_units.TryGetValue(id, out var u)) { bad.Add($"{name} lists item {id}, which does not exist"); continue; }
                if (!where.TryAdd(id, name)) bad.Add($"item {id} is in {where[id]} and in {name}");
                if (u.At != at || u.AtId != holder) bad.Add($"item {id} ({u.Product}) is in {name} but says {u.At} {u.AtId}");
            }
        }
        foreach (var f in S.Furniture)
        {
            foreach (var l in f.Lanes) { Put(l.Units, Place.Lane, l.Id, "lane " + l.Id); if (l.Units.Count > Capacity(f, l)) bad.Add($"lane {l.Id} holds {l.Units.Count} of {Capacity(f, l)}"); }
            foreach (var a in f.Lanes) foreach (var b in f.Lanes)
                if (a.Id < b.Id && a.Level == b.Level && a.X < b.X + LaneWidth(Data.P(b.Product)) - 0.002f && b.X < a.X + LaneWidth(Data.P(a.Product)) - 0.002f) bad.Add($"lanes {a.Id} and {b.Id} overlap");
        }
        foreach (var k in S.Cartons)
        {
            Put(k.Units, Place.Carton, k.Id, "carton " + k.Id);
            if (k.Holder != 0 && HandOf(k.Holder).Carton != k.Id) bad.Add($"carton {k.Id} says {k.Holder} holds it");
            if (k.Units.Exists(u => _units.TryGetValue(u, out var x) && x.Product != k.Product)) bad.Add($"carton {k.Id} holds the wrong product");
        }
        foreach (var h in S.Hands) { Put(h.Units, Place.Hand, h.Actor, "hand " + h.Actor); if (h.Carton != 0 && CartonById(h.Carton)?.Holder != h.Actor) bad.Add($"hand {h.Actor} holds a carton that disagrees"); }
        foreach (var c in S.Customers) Put(c.Basket, Place.Basket, c.Id, "basket of " + c.Name);
        foreach (var t in S.Tills) Put(t.Units, Place.Till, t.Id, "till " + t.Id);
        foreach (var o in S.WebOrders) if (o.Status is "new" or "packing" or "packed" or "out") Put(o.Units, Place.Parcel, o.Id, "parcel " + o.Id);
        foreach (var f in S.Furniture) if (Data.F(f.Def).Kind == "bench") Put(TrayOf(f.Id), Place.Tray, f.Id, "tray " + f.Id);
        foreach (var pc in S.Pcs)
        {
            Put(pc.Parts.Select(p => p.Unit), Place.Pc, pc.Id, "PC " + pc.Id);
            if (pc.Parts.Select(p => p.Slot).Distinct().Count() != pc.Parts.Count) bad.Add($"PC {pc.Id} has two parts in one slot");
            if (pc.Bench != 0 && pc.Shelf != 0) bad.Add($"PC {pc.Id} is in two places");
        }
        foreach (var u in S.Units) if (!where.ContainsKey(u.Id)) bad.Add($"item {u.Id} ({u.Product}) is nowhere: {u.At} {u.AtId}");
        foreach (var o in S.WebOrders)
            if (o.Status is "new" or "packing")
                foreach (var l in o.Lines) { int n = S.Units.Count(u => u.Product == l.Product && u.Reserved == o.Id); if (n < l.Qty) bad.Add($"order {o.Id} has {n} of {l.Qty} {l.Product} set aside"); }
        foreach (var q in S.Contracts)
            if (q.Status == "ready") foreach (var l in q.Lines) if (AsideFor(q.Id, l.Product) < l.Qty) bad.Add($"the order for {q.Company} says it is ready, but {l.Product} is short");
        foreach (var o in S.WebOrders) if (o.Status == "out" && StaffById(o.Driver) == null) bad.Add($"order {o.Id} is out with nobody");
        foreach (var c in S.Customers) if (c.Stolen != 0 && !c.Basket.Contains(c.Stolen)) bad.Add($"{c.Name} stole item {c.Stolen}, but does not have it");
        foreach (var u in S.Units) if (u.Reserved != 0 && WebById(u.Reserved) is not { Status: "new" or "packing" or "packed" or "out" } && ContractById(u.Reserved) is not { Status: "open" or "ready" }) bad.Add($"item {u.Id} is set aside for order {u.Reserved}, which is closed");
        foreach (var t in S.Tills) { if (t.Customer != 0 && CustomerById(t.Customer) == null) bad.Add($"till {t.Id} serves nobody"); foreach (int q in t.Queue) if (CustomerById(q) == null) bad.Add($"till {t.Id} queues a ghost"); }
        foreach (var c in S.Customers) if (float.IsNaN(c.X + c.Z)) bad.Add($"{c.Name} is lost in space");
        if (S.Days.Count > 0 && S.Days[^1].Cash + S.Today.Money.Values.Sum() != S.Cash) bad.Add($"the books show {S.Days[^1].Cash + S.Today.Money.Values.Sum()}, the account {S.Cash}");
        return bad;
    }

    /// <summary>For automated checks only: a new item appears on a workbench, or in someone's hands when no bench is given.</summary>
    public int Conjure(string product, int actor, int bench = 0)
    {
        var u = NewUnit(product, Market(product).Price * 0.7, "check");
        if (bench != 0) Move(u, Place.Tray, bench); else Move(u, Place.Hand, actor);
        return u.Id;
    }

    /// <summary>For automated checks: people apply for work today.</summary>
    public void SendApplicants() => NewApplicants();

    /// <summary>For automated checks: a full carton on the floor.</summary>
    public Carton ConjureCarton(string product, float x, float z, int rot = 0)
    {
        var k = new Carton { Id = NewId(), Product = product, Supplier = "cityparts", Rot = rot };
        S.Cartons.Add(k); _cartons.Add(k.Id, k); Stand(k, x, z);
        for (int i = 0; i < Data.P(product).PackSize; i++) Move(NewUnit(product, Market(product).Price * 0.7, "check"), Place.Carton, k.Id);
        return k;
    }

    /// <summary>For automated checks and demonstrations: a finished parcel with one item on the first packing table.</summary>
    public WebOrder ConjureParcel(string product, string method, string box)
    {
        var table = S.Furniture.Find(f => Data.F(f.Def).Kind == "packing") ?? throw new InvalidOperationException("There is no packing table.");
        var o = new WebOrder { Id = NewId(), Day = S.Day, Name = Person(_rWeb).Name, Town = _rWeb.Pick(Data.Names.Streets), Method = method, Status = "packed", Box = box, Padding = true, Taped = true, Table = table.Id, ShipBy = S.Day, Damage = 0.02 };
        o.Label = $"{o.Name}, {o.Town}";
        o.Lines.Add(new OrderLine { Product = product, Qty = 1, Cost = PriceOf(product) });
        o.Total = o.Lines[0].Cost + ShipMethod(method).Charge;
        S.WebOrders.Add(o);
        var u = U(Conjure(product, 1));
        u.Reserved = o.Id;
        Move(u, Place.Parcel, o.Id);
        return o;
    }
}
