namespace PCShop.Sim;

// Companies that order many things at once.
public sealed partial class World
{
    public const int ContractLevel = 4;
    private static readonly string[] Companies =
    [
        "Harbour & Lane Architects", "Northgate School", "Silver Pine Hotel", "Cobalt Logistics", "Ashford Public Library", "Mertens Dental Practice", "Willow Street Clinic", "Fernley Insurance Office", "Blue Kettle Call Centre", "Riverside Coworking",
        "Tannhill Engineering", "Marlow Town Hall", "Quarry Lane Studios", "Oakhaven Vocational College", "Lantern Film Company", "Dunmoor Bakery Group",
    ];
    private static readonly (string A, int MinA, int MaxA, string B, int MinB, int MaxB, string Story)[] CompanyWishes =
    [
        ("laptop", 2, 6, "mouse", 2, 6, "We are hiring, and new colleagues need equipment."), ("monitor", 4, 12, "cable", 4, 12, "Our staff squint at tiny screens. That has to change."), ("keyboard", 6, 16, "mouse", 6, 16, "Two whole rooms get new keyboards and mice."),
        ("desktop", 2, 6, "monitor", 2, 6, "We are setting up a new office."), ("headset", 6, 16, "webcam", 6, 16, "Half of our meetings are online now."), ("ups", 3, 8, "networking", 3, 8, "The last power cut cost us a day of work."),
        ("ssd", 8, 24, "ram", 8, 24, "Our old PCs are slow. We would rather upgrade them than buy new ones."), ("speaker", 3, 8, "microphone", 3, 8, "We are building rooms for recording lessons."),
    ];

    private int OpenContracts => S.Contracts.Count(c => c.Status is "open" or "ready");
    public int ContractLimit => S.Level >= 7 ? 3 : 2;

    private void ContractsMorning()
    {
        foreach (var q in S.Contracts)
        {
            q.Coming = false;
            if (q.Status == "offer" && S.Day > q.AnswerBy) q.Status = "declined";
            if (q.Status == "open" && S.Day == q.DueDay) Note($"Due today: the order for {q.Company}.", "warn");
            if (q.Status == "open" && S.Day > q.DueDay) FailContract(q, "was not ready in time");
        }
        S.Contracts.RemoveAll(q => q.Status is "delivered" or "failed" or "declined" && q.DueDay < S.Day - 14);
        if (S.Level < ContractLevel || S.Contracts.Exists(q => q.Status == "offer") || !_rLife.Chance(0.36)) return;
        MakeContract();
    }

    private void MakeContract()
    {
        for (int tries = 0; tries < 12; tries++)
        {
            var (a, minA, maxA, b, minB, maxB, story) = _rLife.Pick(CompanyWishes);
            var pa = Data.Products.Where(p => p.Category == a && Around(p, Math.Min(S.Level, 6))).ToList();
            var pb = Data.Products.Where(p => p.Category == b && Around(p, Math.Min(S.Level, 6))).ToList();
            if (pa.Count == 0 || pb.Count == 0) continue;
            var one = _rLife.Pick(pa);
            var two = _rLife.Pick(pb);
            long limit = 130_000 + 95_000 * (S.Level - ContractLevel + 1);
            int n = _rLife.Range(minA, maxA + 1);
            bool same = minA == minB && maxA == maxB, both = _rLife.Chance(0.7);
            while (n > minA && _market[one.Id].Price * n + (both ? _market[two.Id].Price * n : 0) > limit) n--;
            int m = !both ? 0 : same ? n : _rLife.Range(minB, maxB + 1);
            if (_market[one.Id].Price * n + _market[two.Id].Price * m > limit * 1.25) continue;
            string company = _rLife.Pick(Companies);
            if (S.Contracts.Exists(q => q.Company == company)) continue;
            double rate = _rLife.Between(0.89, 0.97);
            var (name, female, look) = Person(_rLife);
            var c = new Contract { Id = NewId(), Company = company, Contact = name, Female = female, Look = look, Story = story, Day = S.Day, AnswerBy = S.Day + 1, DueDay = S.Day + _rLife.Range(3, 7) };
            c.Lines.Add(new OrderLine { Product = one.Id, Qty = n, Cost = Rounded(_market[one.Id].Price * rate) });
            if (m > 0) c.Lines.Add(new OrderLine { Product = two.Id, Qty = m, Cost = Rounded(_market[two.Id].Price * rate) });
            c.Price = c.Lines.Sum(l => l.Cost * l.Qty);
            if (c.Price < 30_000 + 10_000 * S.Level) continue;
            S.Contracts.Add(c);
            Say("contract", c.Id, 0, 0, 0, company, c.Price);
            Note($"{company} would like to order {c.Lines.Sum(l => l.Qty)} items for {Det.Money(c.Price)}. See the shop computer.");
            return;
        }
    }

    /// <summary>How many items of a company order are set aside.</summary>
    public int AsideFor(int contract, string product) { int n = 0; foreach (var u in S.Units) if (u.Reserved == contract && u.Product == product) n++; return n; }

    /// <summary>Accepts or turns down an offer, or gives up an accepted order. A contract, B 1 yes or 0 no.</summary>
    private string? AnswerContract(in Cmd c, bool apply)
    {
        if (ContractById(c.A) is not { } q || q.Status is not ("offer" or "open" or "ready")) return "This order is closed.";
        if (c.B == 1)
        {
            if (q.Status != "offer") return "You have accepted this order already.";
            if (OpenContracts >= ContractLimit) return $"You can work on {ContractLimit} company orders at a time.";
            if (!apply) return null;
            q.Status = "open";
            Count("contractsaccepted");
            return null;
        }
        if (q.Coming) return "Their driver is already on the way.";
        if (!apply) return null;
        if (q.Status == "offer") q.Status = "declined"; else FailContract(q, "was cancelled");
        return null;
    }

    private void FailContract(Contract q, string why)
    {
        Unreserve(q.Id);
        q.Status = "failed";
        long penalty = q.Price * 12 / 100;
        Pay(penalty, "penalty", q.Company);
        S.Rating = Math.Max(1, S.Rating - 0.06);
        Note($"The order for {q.Company} {why}. You pay {Det.Money(penalty)} for the broken contract.", "bad");
        Count("contractsfailed");
    }

    /// <summary>Puts goods aside for a company order: whatever is in stock now. A contract, B 1 set aside or 0 release.</summary>
    private string? SetAside(in Cmd c, bool apply)
    {
        if (ContractById(c.A) is not { } q || q.Status is not ("open" or "ready")) return "This order is closed.";
        if (c.B == 0)
        {
            if (q.Coming) return "Their driver is already on the way.";
            if (!S.Units.Exists(u => u.Reserved == q.Id)) return "Nothing is set aside.";
            if (apply) { Unreserve(q.Id); q.Status = "open"; }
            return null;
        }
        if (q.Status == "ready") return "Everything is set aside.";
        bool any = false;
        foreach (var l in q.Lines) any |= AsideFor(q.Id, l.Product) < l.Qty && WebStock(l.Product) > 0;
        if (!any) return "Nothing they need is in stock.";
        if (!apply) return null;
        bool full = true;
        foreach (var l in q.Lines)
        {
            int left = l.Qty - AsideFor(q.Id, l.Product);
            // Cartons first, so that the shelves stay full.
            foreach (var place in new[] { Place.Carton, Place.Lane })
                foreach (var u in S.Units)
                    if (left > 0 && u.Product == l.Product && !u.Used && u.Reserved == 0 && u.At == place) { u.Reserved = q.Id; left--; }
            full &= left <= 0;
        }
        StockVersion++;
        if (!full) return null;
        q.Status = "ready";
        q.ReadyDay = S.Day;
        q.ReadyMinute = Minute;
        Note($"Everything for {q.Company} is set aside. Somebody will come for it.", "good");
        return null;
    }

    /// <summary>Sends the person who collects a finished company order.</summary>
    private bool ContractVisitor()
    {
        foreach (var q in S.Contracts)
        {
            if (q.Status != "ready" || q.Coming || (q.ReadyDay == S.Day && Minute < q.ReadyMinute + 25)) continue;
            q.Coming = true;
            var c = Make(Array.Find(Archetypes, a => a.Type == CustomerType.Office)!);
            c.Name = q.Contact; c.Look = q.Look; c.Female = q.Female; c.Type = CustomerType.Visitor; c.Visit = "order"; c.OrderId = q.Id;
            c.PatienceRate *= 0.7;
            Spawn(c);
            return true;
        }
        return false;
    }

    private string? OrderProblem(Contract q)
    {
        int missing = q.Lines.Sum(l => Math.Max(0, l.Qty - AsideFor(q.Id, l.Product)));
        return missing == 0 ? null : $"{missing} {(missing == 1 ? "item is" : "items are")} missing.";
    }

    private void Collect(Customer k, Contract q)
    {
        foreach (var l in q.Lines)
            foreach (var u in S.Units.Where(u => u.Reserved == q.Id && u.Product == l.Product).Take(l.Qty).ToList()) BookSale(u, l.Cost, null, "contracts");
        Unreserve(q.Id);
        q.Status = "delivered";
        Say("sale", k.Till, k.Id, 0, 0, "", q.Price);
        Count("contracts");
        AddXp(30 + (int)Math.Min(90, q.Price / 5_000));
        S.Rating = Math.Min(5, S.Rating + 0.03);
        Note($"{q.Company} paid {Det.Money(q.Price)}.", "good");
        k.Fit = 1; k.PriceFeel = 0.9;
    }
}
