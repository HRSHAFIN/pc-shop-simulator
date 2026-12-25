namespace PCShop.Sim;

// Queues and paying.
public sealed partial class World
{
    private Till? TillFor(Customer c)
    {
        Till? best = null;
        bool service = c.Visit != "", desk = S.Furniture.Exists(f => Data.F(f.Def).Kind == "service");
        foreach (var t in S.Tills)
        {
            bool isDesk = Data.F(_furniture[t.Id].Def).Kind == "service";
            if (desk && isDesk != service) continue;
            if (best == null || t.Queue.Count < best.Queue.Count) best = t;
        }
        return best;
    }

    private void JoinQueue(Customer c)
    {
        var t = TillFor(c);
        if (t == null || t.Queue.Count >= QueueSpots(t.Id).Count) { Lost(c, "queue", c.Basket.Count > 0 ? Data.P(U(c.Basket[0]).Product).Category : "service"); c.Wait = 0.1; DropBasket(c); GoHome(c, "queue"); return; }
        t.Queue.Add(c.Id);
        c.Till = t.Id;
        c.Spot = -1;
        c.Doing = Doing.Queue;
    }

    private void StepQueue(Customer c)
    {
        var t = TillById(c.Till);
        if (t == null) { JoinQueue(c); return; }
        var spots = QueueSpots(t.Id);
        int place = Math.Min(t.Queue.IndexOf(c.Id), spots.Count - 1);
        if (place != c.Spot && place >= 0) { c.Spot = place; Send(c, spots[place].X, spots[place].Z); }
        if (Walk(c)) Turn(c, spots[c.Spot].DirX, spots[c.Spot].DirZ, 0.3f);
        LosePatience(c, 1);
        if (c.Doing == Doing.Queue && S.Tick % 20 == c.Id % 20 && t.Queue.IndexOf(c.Id) >= 2 && c.Basket.Count <= 4) SitDown(c);
    }

    /// <summary>Further back in the line people take a free seat. They keep their place.</summary>
    private void SitDown(Customer c)
    {
        foreach (var f in S.Furniture)
        {
            var d = Data.F(f.Def);
            if (d.Kind != "seat") continue;
            var (fx, fz) = Nav.Facing(f);
            int places = d.W > 1.5f ? 2 : 1;
            for (int i = 0; i < places; i++)
            {
                if (S.Customers.Exists(o => o != c && o.Doing == Doing.Sit && o.Target == f.Id && o.Spot == i)) continue;
                float side = places == 1 ? 0 : (i - 0.5f) * 0.74f, front = d.D / 2 + 0.42f;
                if (!Send(c, f.X + fx * front + fz * side, f.Z + fz * front - fx * side)) continue;
                c.Doing = Doing.Sit; c.Target = f.Id; c.Spot = i;
                return;
            }
        }
    }

    private void StepSeat(Customer c)
    {
        var t = TillById(c.Till);
        if (t == null || t.Queue.IndexOf(c.Id) < 2 || FurnitureById(c.Target) is not { } f)
        {
            c.Doing = Doing.Queue; c.Target = 0; c.Spot = -1;
            return;
        }
        bool there = Walk(c);
        if (there) { var (fx, fz) = Nav.Facing(f); Turn(c, fx, fz, 0.35f); }
        LosePatience(c, there ? 0.35 : 1);
    }

    private double _comfort;
    private int _comfortAt = -1;

    private void LosePatience(Customer c, double rate)
    {
        if (_comfortAt != LayoutVersion)
        {
            _comfortAt = LayoutVersion;
            _comfort = 1;
            foreach (var f in S.Furniture) _comfort *= f.Def == "WaterCooler" ? 0.88 : 1;
            _comfort = Math.Max(0.55, _comfort);
        }
        c.Patience -= rate * c.PatienceRate * _comfort * 1.15 * (S.PowerOut ? 1.35 : 1) * (Active("stuffy") ? 1.3 : 1) / TicksPerSecond;
        c.Wait = Det.Clamp01(c.Patience / 88);
        if (c.Patience > 0) { if (c.Patience is < 30 and > 29.8) Speak(c, _rCust.Pick([T("till.is-anyone-serving"), T("till.this-is-taking-a-while"), T("till.hello")])); return; }
        Speak(c, T("till.i-dont-have-time-for"));
        Lost(c, "queue", c.Basket.Count > 0 ? Data.P(U(c.Basket[0]).Product).Category : "service");
        LeaveTill(c);
        DropBasket(c);
        GoHome(c, "queue");
    }

    private void LeaveTill(Customer c)
    {
        if (TillById(c.Till) is not { } t) return;
        t.Queue.Remove(c.Id);
        if (t.Customer != c.Id) return;
        foreach (int u in t.Units.ToArray()) PutAwaySomewhere(U(u));
        ClearTill(t);
    }

    /// <summary>Paid. The receipt comes out of the printer, is torn off and handed over.</summary>
    private static void Print(Till t) { t.Step = TillStep.Done; t.Timer = 13; }

    /// <summary>Does this customer hold a phone to the card reader instead of a card?</summary>
    public static bool ByPhone(Customer c) => ((uint)c.Id * 2654435761u >> 9) % 100 < 40;

    private static void ClearTill(Till t) { t.Customer = 0; t.Units.Clear(); t.Scanned.Clear(); t.Step = TillStep.Idle; t.Due = t.Tendered = Taka.Zero; t.Timer = 0; }

    private void DropBasket(Customer c) { foreach (int u in c.Basket.ToArray()) PutAwaySomewhere(U(u)); }

    private void StepTills()
    {
        foreach (var t in S.Tills)
        {
            if (t.Timer > 0) t.Timer--;
            if (t.Customer == 0)
            {
                if (t.Queue.Count == 0 || CustomerById(t.Queue[0]) is not { } c || c.Path.Count > 0 || c.Spot != 0) continue;
                t.Customer = c.Id;
                t.Card = _rCust.Chance(0.66);
                c.Doing = c.Visit != "" ? Doing.AtService : Doing.AtTill;
                t.Step = c.Visit != "" ? TillStep.Idle : TillStep.Scan;
                t.Timer = 5;
                if (c.Visit != "") Say("service", t.Id, c.Id, c.X, c.Z, c.Visit);
                continue;
            }
            var k = CustomerById(t.Customer);
            if (k == null) { ClearTill(t); continue; }
            if (t.Step == TillStep.Scan && k.Basket.Count > 0 && t.Timer == 0)
            {
                Move(U(k.Basket[0]), Place.Till, t.Id);
                t.Timer = 4;
                Say("lay", t.Id, k.Id);
            }
            else if (t.Step == TillStep.Done && t.Timer == 0) FinishSale(t, k);
            if (t.Staff != 0) StaffTill(t, k);
        }
    }

    public Taka UnitPriceFor(Customer c, int unit) => PriceFor(U(unit)) * (1 - c.Discount);

    /// <summary>Scans one item lying on the counter. A till, B unit (0: any).</summary>
    private Msg? Scan(in Cmd c, bool apply)
    {
        if (TillById(c.A) is not { } t || t.Customer == 0 || t.Step != TillStep.Scan) return T("till.nothing-to-scan");
        var k = CustomerById(t.Customer)!;
        int unit = c.B != 0 ? c.B : t.Units.Find(u => !t.Scanned.Contains(u));
        if (unit == 0 || !t.Units.Contains(unit)) return T("till.nothing-to-scan");
        if (t.Scanned.Contains(unit)) return T("till.already-scanned");
        if (S.PowerOut) return NoPower;
        if (!apply) return null;
        t.Scanned.Add(unit);
        var price = UnitPriceFor(k, unit);
        t.Due += price;
        Say("beep", t.Id, unit, 0, 0, Data.P(U(unit).Product).Name, price);
        if (k.Basket.Count == 0 && t.Scanned.Count == t.Units.Count)
        {
            t.Step = TillStep.Pay;
            Speak(k, t.Card ? _rCust.Pick<Msg>(ByPhone(k) ? [T("till.with-my-phone-please"), T("till.ill-pay-by-phone")] : [T("till.card-please"), T("till.ill-pay-by-card")]) : _rCust.Pick([T("till.cash-please"), T("till.i-have-cash")]));
            Say("pay", t.Id, t.Card ? 1 : 0);
        }
        return null;
    }

    private Msg? TakePayment(in Cmd c, bool apply)
    {
        if (TillById(c.A) is not { } t || t.Customer == 0 || t.Step != TillStep.Pay) return T("till.nobody-is-ready-to-pay");
        if (t.Card && S.PowerOut) return T("till.the-card-reader-has-no");
        if (!apply) return null;
        if (t.Card) { Print(t); Say("card", t.Id, 0, 0, 0, "", t.Due); return null; }
        t.Tendered = CashOffered(t.Due);
        t.Step = TillStep.Change;
        Say("cash", t.Id, 0, 0, 0, "", t.Tendered);
        if (t.Tendered == t.Due) Print(t);
        return null;
    }

    /// <summary>What somebody puts on the counter: the exact sum now and then, otherwise the next round sum in the notes people carry.</summary>
    private Taka CashOffered(Taka due)
    {
        if (_rCust.Chance(0.12)) return due;
        int step = due.N switch { < 100 => _rCust.Pick([50, 100]), < 500 => _rCust.Pick([100, 500]), < 2_000 => _rCust.Pick([100, 500, 1000]), _ => _rCust.Pick([500, 1000]) };
        return (due + new Taka(step - 1)).Down(step);
    }

    /// <summary>Hands back change. A till, N Taka.</summary>
    private Msg? GiveChange(in Cmd c, bool apply)
    {
        if (TillById(c.A) is not { } t || t.Step != TillStep.Change) return T("till.no-change-is-owed");
        Taka owed = t.Tendered - t.Due, given = new(c.N);
        if (c.N < 0) return T("till.choose-an-amount");
        if (!apply) return null;
        var k = CustomerById(t.Customer)!;
        if (given < owed)
        {
            k.Service = Math.Max(0, k.Service - 0.15);
            Speak(k, T("till.excuse-me-i-should-get", owed));
            Say("wrong", t.Id);
            return null;
        }
        if (given > owed)
        {
            Pay(given - owed, "till", T("till.too-much-change"));
            Note(T("till.you-gave-too-much-change", given - owed), "warn");
            k.Service = 1;
        }
        Print(t);
        Say("change", t.Id, 0, 0, 0, "", given);
        return null;
    }

    private void FinishSale(Till t, Customer c)
    {
        var total = Taka.Zero;
        foreach (int id in t.Units.ToArray())
        {
            var u = U(id);
            var price = UnitPriceFor(c, id);
            total += price;
            BookSale(u, price, c);
        }
        S.Today.Buyers++;
        Count("sales");
        c.Paid = total;
        c.Bought = true;
        c.Service = Math.Max(c.Service, 0.7);
        t.Queue.Remove(c.Id);
        Say("sale", t.Id, c.Id, 0, 0, "", total);
        AddXp((int)Math.Min(60, 2 + total.N / 3_000));
        if (_rCust.Chance(0.3)) Speak(c, _rCust.Pick([T("till.thanks-bye"), T("till.have-a-nice-day"), T("till.thank-you")]));
        ClearTill(t);
        GoHome(c, "");
    }

    /// <summary>Books one sold item: money, statistics, and whether it will come back.</summary>
    private void BookSale(Unit u, Taka price, Customer? c, string kind = "sales")
    {
        var p = Data.P(u.Product);
        EarnTaxed(price, kind, Msg.Plain(p.Name));
        S.Today.UnitsSold++;
        S.Today.CostOfGoods += u.Cost;
        S.Today.SalesByCategory[p.Category] = S.Today.SalesByCategory.GetValueOrDefault(p.Category) + price;
        S.Today.SoldByProduct[p.Id] = S.Today.SoldByProduct.GetValueOrDefault(p.Id) + 1;
        _market[p.Id].Demand = Math.Max(0.6, _market[p.Id].Demand - 0.004);
        Count("sold");
        double back = u.Defect switch { Defect.Dead => 0.95, Defect.Unstable => 0.75, Defect.Cosmetic => 0.25, _ => c is { Fit: < 0.5 } ? 0.22 : 0.018 };
        var s = new Sold { Unit = u.Id, Product = p.Id, Day = S.Day, Price = price, Customer = c?.Name ?? "", Look = c?.Look ?? 0, Female = c?.Female ?? false, Condition = u.Condition, Supplier = u.Supplier, Cost = u.Cost, Until = S.Day + WarrantyOf(u) };
        if (_rCust.Chance(back))
        {
            // What is dead shows at once; what is unstable may take weeks.
            s.ReturnDay = S.Day + (u.Defect == Defect.Unstable ? _rCust.Range(2, 26) : _rCust.Range(1, 6));
            s.Why = u.Defect switch { Defect.Dead => "dead", Defect.Unstable => "crash", Defect.Cosmetic => "scratch", _ => c is { Fit: < 0.5 } ? "unfit" : "mind" };
        }
        S.SoldLog.Add(s);
        Discard(u);
    }
}
