namespace PCShop.Sim;

public sealed record Role(string Id, string Name, string Text, long Wage, int Level);

// Employees. They walk around and use the same actions as the player, only faster or slower.
public sealed partial class World
{
    public const int StaffLevel = 2;
    public static readonly Role[] Roles =
    [
        new("cashier", "Cashier", "Works a till, takes in repairs and hands over finished PCs.", 7_000, 2), new("stocker", "Stock clerk", "Brings deliveries in, refills the shelves and finds a place for new products.", 6_500, 2),
        new("technician", "Technician", "Repairs and builds PCs with parts from your stock.", 11_000, 3), new("packer", "Packer", "Collects, packs and labels online orders.", 7_000, 3),
        new("adviser", "Sales adviser", "Answers questions on the shop floor and handles haggling.", 9_000, 4), new("driver", "Delivery worker", "Takes local online orders to customers in town on the same day.", 7_500, 4),
        new("manager", "Shop manager", "Reorders stock to your minimums, reports bad deliveries, keeps prices at the market and motivates the team.", 17_000, 6),
    ];

    public static Role RoleOf(string id) => Array.Find(Roles, r => r.Id == id) ?? throw new KeyNotFoundException("Unknown role " + id);

    private void NewApplicants()
    {
        S.Applicants.Clear();
        var open = Roles.Where(r => r.Level <= Math.Max(StaffLevel, S.Level)).ToList();
        for (int i = 0; i < 4; i++)
        {
            var (name, female, look) = Person(_rStaff);
            var role = i < open.Count && i < 2 ? open[(S.Day + i) % open.Count] : _rStaff.Pick(open);
            int skill = Math.Clamp(1 + _rStaff.Range(0, 3 + S.Level / 2) + (_rStaff.Chance(0.15) ? 2 : 0), 1, 9);
            S.Applicants.Add(new Staff { Id = NewId(), Name = name, Female = female, Look = look, Role = role.Id, Skill = skill, Wage = (long)(role.Wage * (0.72 + 0.075 * skill) / 100) * 100, Speed = 1.45f + 0.02f * skill });
        }
    }

    private string? Hire(in Cmd c, bool apply)
    {
        int id = c.A;
        var a = S.Applicants.Find(x => x.Id == id);
        if (a == null) return "This person has found another job.";
        if (S.Level < RoleOf(a.Role).Level && !S.Sandbox) return $"Unlocks at level {RoleOf(a.Role).Level}.";
        if (S.Staff.Count >= 3 + 3 * S.Stage) return "There is no room for more staff. Rent more space first.";
        if (S.Cash < a.Wage) return "You cannot pay their first day.";
        if (!apply) return null;
        S.Applicants.Remove(a);
        a.HiredDay = S.Day;
        // One free day a week, on a quiet day when few others are off.
        int free = new[] { 1, 2, 3, 0 }.MinBy(d => S.Staff.Count(o => (o.Off >> d & 1) == 1));
        a.Off = 1 << free;
        S.Staff.Add(a);
        if (S.Phase != Phase.Night) { a.Streak = 1; ComeIn(a); }
        Count("hired");
        Say("hired", a.Id, 0, 0, 0, a.Name);
        return null;
    }

    private void ComeIn(Staff s)
    {
        s.X = Nav.WayRight; s.Z = Nav.WayZ + s.Id % 4 * 0.8f; s.DirX = 0; s.DirZ = 1;
        s.Working = true;
        s.Task = ""; s.Target = 0; s.Timer = 0; s.Status = "On the way in";
        s.Path.Clear();
    }

    private string? Dismiss(in Cmd c, bool apply)
    {
        if (StaffById(c.A) is not { } s) return "They no longer work here.";
        if (!apply) return null;
        Quit(s);
        Pay(s.Wage, "wages", "Final pay: " + s.Name);
        return null;
    }

    private void Quit(Staff s)
    {
        var h = HandOf(s.Id);
        if (h.Carton != 0 && _cartons.TryGetValue(h.Carton, out var k)) { var (x, z) = Nav.Inside(s.X, s.Z) ? (s.X, s.Z) : FreeDropSpot(Data.P(k.Product)); Stand(k, x, z); }
        foreach (int u in h.Units.ToArray()) PutAwaySomewhere(U(u));
        S.Hands.Remove(h);
        foreach (var t in S.Tills) if (t.Staff == s.Id) t.Staff = 0;
        foreach (var j in S.Jobs) if (j.Staff == s.Id) j.Staff = 0;
        DropOff(s);
        S.Staff.Remove(s);
        StockVersion++;
    }

    private string? SetPost(in Cmd c, bool apply)
    {
        if (StaffById(c.A) is not { } s) return "They no longer work here.";
        if (c.B != 0 && TillById(c.B) == null) return "Choose a counter.";
        if (!apply) return null;
        s.Post = c.B;
        foreach (var t in S.Tills) if (t.Staff == s.Id) t.Staff = 0;
        return null;
    }

    public static long TrainingCost(Staff s) => 12_000 + 6_000 * s.Skill;

    private string? Train(in Cmd c, bool apply)
    {
        if (StaffById(c.A) is not { } s) return "They no longer work here.";
        if (s.Skill >= 10) return "They already know everything.";
        if (S.Cash < TrainingCost(s)) return $"You need {Det.Money(TrainingCost(s))}.";
        if (!apply) return null;
        Pay(TrainingCost(s), "training", s.Name);
        s.Skill++;
        s.Morale = Math.Min(100, s.Morale + 8);
        s.Wage = (long)(s.Wage * 1.06 / 100) * 100;
        return null;
    }

    private string? Raise(in Cmd c, bool apply)
    {
        if (StaffById(c.A) is not { } s) return "They no longer work here.";
        if (!apply) return null;
        s.Wage = (long)(s.Wage * 1.08 / 100) * 100;
        s.Morale = Math.Min(100, s.Morale + 18);
        return null;
    }

    /// <summary>Everybody who worked today gets their wage.</summary>
    private void PayStaff()
    {
        foreach (var s in S.Staff) if (s.Streak > 0) Pay(s.Wage, "wages", s.Name);
    }

    /// <summary>Whether somebody has this day off.</summary>
    public static bool OffOn(Staff s, int day) => (s.Off >> ((day - 1) % 7) & 1) == 1;
    /// <summary>What the wages of this day cost: people are paid for the days they work.</summary>
    public long WagesToday() { long n = 0; foreach (var s in S.Staff) if (s.Streak > 0) n += s.Wage; return n; }
    public static int FreeDays(Staff s) { int n = 0; for (int d = 0; d < 7; d++) n += s.Off >> d & 1; return n; }

    /// <summary>Changes the work schedule. A employee, B weekday from 0 for Monday, C 1 free or 0 work.</summary>
    private string? SetDayOff(in Cmd c, bool apply)
    {
        if (StaffById(c.A) is not { } s) return "They no longer work here.";
        if (c.B is < 0 or > 6) return "Choose a day.";
        bool off = (s.Off >> c.B & 1) == 1;
        if (off == (c.C == 1)) return off ? "They have that day off already." : "They work on that day already.";
        if (!off && FreeDays(s) >= 5) return "They should work at least two days a week.";
        if (apply) s.Off ^= 1 << c.B;
        return null;
    }

    /// <summary>Gives somebody another job in the shop. A employee, S role. They have to learn some things anew.</summary>
    private string? SetRole(in Cmd c, bool apply)
    {
        string id = c.S;
        if (StaffById(c.A) is not { } s) return "They no longer work here.";
        if (Array.Find(Roles, r => r.Id == id) is not { } role) return "Unknown job.";
        if (s.Role == id) return "This is their job already.";
        if (S.Level < role.Level && !S.Sandbox) return $"Unlocks at level {role.Level}.";
        if (s.Task is "leave" or "out") return "They are out with parcels.";
        if (!apply) return null;
        var h = HandOf(s.Id);
        if (h.Carton != 0 && _cartons.TryGetValue(h.Carton, out var k)) { h.Carton = 0; var (x, z) = Nav.Free(s.X, s.Z) ? (s.X, s.Z) : FreeDropSpot(Data.P(k.Product)); Stand(k, x, z); }
        foreach (int u in h.Units.ToArray()) PutAwaySomewhere(U(u));
        foreach (var t in S.Tills) if (t.Staff == s.Id) t.Staff = 0;
        foreach (var j in S.Jobs) if (j.Staff == s.Id) j.Staff = 0;
        double base0 = RoleOf(s.Role).Wage, base1 = role.Wage;
        s.Role = id;
        s.Skill = Math.Max(1, s.Skill - 2);
        s.Xp = 0;
        if (s.Rank > 0) { s.Rank = 0; s.Wage = (long)(s.Wage / SeniorRaise / 100) * 100; }
        s.Done = s.LastDone = s.DoneInAll = s.Shift = s.Busy = 0; s.LastLoad = -1;
        if (base1 > base0) s.Wage = (long)(s.Wage * base1 / base0 / 100) * 100;
        s.Task = ""; s.Target = 0; s.Post = 0; s.Timer = 0; s.Path.Clear();
        return null;
    }

    private void StaffMorning()
    {
        for (int i = S.Staff.Count - 1; i >= 0; i--)
        {
            var s = S.Staff[i];
            bool manager = S.Staff.Exists(x => x.Role == "manager" && x != s), off = OffOn(s, S.Day);
            SumUp(s);
            double content = Contentment(s);
            s.Morale = Math.Clamp(s.Morale + (S.Cash < 0 ? -12 : (manager ? 1.5 : 0) + (off ? 3 : 0) + (content - s.Morale) * 0.03), 0, 100);
            s.Streak = off ? 0 : s.Streak + 1;
            s.Energy = Math.Clamp(100 - 7 * Math.Max(0, s.Streak - 6), 40, 100);
            if (s.Morale < 15) { Note($"{s.Name} has quit.", "bad"); Quit(s); continue; }
            if (s.Skill < 10 && s.Xp >= 120 + 90 * s.Skill) { s.Xp = 0; s.Skill++; Note($"{s.Name} got better at the job (skill {s.Skill}){(Check(1, new Cmd(Op.Promote, s.Id)) == null ? $" and is ready to become {NextTitle(s)}" : "")}.", "good"); }
            if (off) { s.Working = false; s.Moving = false; s.Task = ""; s.Status = "Day off"; s.Path.Clear(); continue; }
            ComeIn(s);
        }
        var away = S.Staff.Where(s => OffOn(s, S.Day)).Select(s => s.Name.Split(' ')[0]).ToList();
        if (away.Count > 0) Note($"Day off today: {(away.Count == 1 ? away[0] : string.Join(", ", away.Take(away.Count - 1)) + " and " + away[^1])}.");
        if (S.Day % 2 == 1) NewApplicants();
        if (S.Staff.Exists(s => s.Role == "manager" && s.Working)) ManagerMorning();
    }

    private void ManagerMorning()
    {
        // Prices follow the market.
        foreach (string id in S.Prices.Keys.ToList()) S.Prices[id] = Det.ShopPrice(_market[id].Price * 1.02);
        // Reorder what is below the minimum, from the best supplier that will take the order.
        foreach (var s in Suppliers.Where(x => !x.Used && (x.Level <= S.Level || S.Sandbox)).OrderBy(x => x.Price * (1 + x.Faulty)).ThenBy(x => x.Id, StringComparer.Ordinal))
        {
            var need = new List<string>();
            foreach (var (id, min) in S.AutoOrder)
            {
                var p = Data.P(id);
                int have = Owned(id) + Ordered(id);
                if (have >= min || !Offers(s, p) || s.DaysMax > 3 || !Launched(p)) continue;
                // New models are rationed.
                int most = Allotment(p) is > 0 and var a ? a - (Ordered(id) + p.PackSize - 1) / p.PackSize : 40;
                if (most > 0) need.Add($"{id}*{Math.Clamp((min - have + p.PackSize - 1) / p.PackSize, 1, most)}");
            }
            if (need.Count == 0) continue;
            var order = new Cmd(Op.PlaceOrder, S: s.Id + "|" + string.Join(",", need));
            if (Do(MaxPlayers + 1, order) == null) { Note($"Your manager ordered stock from {s.Name}."); Worked(S.Staff.Find(x => x.Role == "manager" && x.Working)!); return; }
        }
    }

    // ---- daily work

    private double Pace(Staff s) => (0.72 + 0.055 * s.Skill) * (0.75 + s.Morale / 280) * (s.Energy > 25 ? 1 : 0.8) * (s.Rank > 0 ? 1.1 : 1) * (S.Staff.Exists(m => m.Role == "manager" && m.Working) ? 1.08 : 1);
    private int Ticks(Staff s, double seconds) => Math.Max(1, (int)(seconds * TicksPerSecond / Pace(s)));

    private void StepStaff()
    {
        StepPcs();
        for (int i = S.Staff.Count - 1; i >= 0; i--)
        {
            var s = S.Staff[i];
            if (!s.Working) continue;
            if (S.Phase == Phase.Night) { LeaveWork(s); continue; }
            if (S.Tick % 100 == 0) { s.Energy = Math.Max(0, s.Energy - 1); if (s.Task != "") s.Xp += Mentored(s) ? 2 : 1; if (S.Phase != Phase.Morning) { s.Shift++; if (Occupied(s)) s.Busy++; } }
            if (s.Timer > 0) { s.Timer--; if (s.Timer > 0) { s.Moving = false; continue; } }
            if (S.PowerOut && GoToFuse(s)) continue;
            switch (s.Role)
            {
                case "cashier": Cashier(s); break;
                case "stocker": Stocker(s); break;
                case "technician": Technician(s); break;
                case "packer": Packer(s); break;
                case "adviser": Adviser(s); break;
                case "driver": Driver(s); break;
                default: Office(s); break;
            }
        }
    }

    private void LeaveWork(Staff s)
    {
        if (s.Task is "leave" or "out") { bool away = s.Task == "out"; DropOff(s); s.Task = ""; if (away) { s.Working = false; return; } }
        foreach (var t in S.Tills) if (t.Staff == s.Id) t.Staff = 0;
        if (HandOf(s.Id).Carton is var k and not 0 && _cartons.TryGetValue(k, out var c)) { HandOf(s.Id).Carton = 0; var (x, z) = Nav.Free(s.X, s.Z) ? (s.X, s.Z) : FreeDropSpot(Data.P(c.Product)); Stand(c, x, z); }
        foreach (int u in HandOf(s.Id).Units.ToArray()) PutAwaySomewhere(U(u));
        s.Status = "Going home";
        if (s.Path.Count < 2 && !Send(s, Nav.WayRight, Nav.WayZ)) { s.Working = false; return; }
        if (Walk(s)) s.Working = false;
    }

    /// <summary>Walks to a place; true once there and facing the right way.</summary>
    private bool Be(Staff s, Spot p)
    {
        float dx = p.X - s.X, dz = p.Z - s.Z;
        if (dx * dx + dz * dz < 0.02f) { s.Path.Clear(); s.Moving = false; Turn(s, p.DirX, p.DirZ, 0.4f); return true; }
        if (s.Path.Count < 2 || Math.Abs(s.Path[^2] - p.X) + Math.Abs(s.Path[^1] - p.Z) > 0.05f)
        {
            if (!Send(s, p.X, p.Z)) { s.Status = "Cannot get there"; s.Timer = 20; return false; }
            // The nearest reachable point may differ a little from the wish.
            if (s.Path.Count >= 2) { s.Path[^2] = p.X; s.Path[^1] = p.Z; }
        }
        Walk(s);
        return false;
    }

    private Spot SpotAt(Furniture f) => SpotsOf(f)[0];

    private void Idle(Staff s, string status)
    {
        s.Task = "";
        s.Status = status;
        var home = s.Role switch { "adviser" => new Spot(0.9f, -3.2f, -0.6f, 0.8f), "packer" => new Spot(2.6f, -10.9f, 0, 1), "stocker" => new Spot(1.9f, -11.6f, 0, 1), "technician" => new Spot(-1.4f, -11.2f, 0, 1), _ => new Spot(3.4f, -10.4f, 0, 1) };
        float shift = s.Id % 3 * 0.5f;
        if (Be(s, home with { X = home.X - shift })) s.Timer = 5;
    }

    private void Cashier(Staff s)
    {
        var t = s.Post != 0 ? TillById(s.Post) : null;
        if (t == null)
            foreach (var x in S.Tills)
                if (x.Staff == s.Id || (x.Staff == 0 && !S.Staff.Exists(o => o != s && o.Role == "cashier" && (o.Post == x.Id || o.Target == x.Id)))) { t = x; if (x.Staff == s.Id) break; }
        if (t == null || FurnitureById(t.Id) is not { } f) { Idle(s, "No free till"); return; }
        s.Target = t.Id;
        if (Be(s, WorkSpot(f))) { t.Staff = s.Id; s.Task = "till"; s.Status = t.Customer != 0 ? "Serving" : "Ready at the till"; s.Timer = 3; }
        else if (t.Staff == s.Id) t.Staff = 0;
    }

    /// <summary>The next step for whoever staffs this till.</summary>
    private void StaffTill(Till t, Customer k)
    {
        if (t.Timer > 0 || StaffById(t.Staff) is not { } s) return;
        if (k.Doing == Doing.AtService)
        {
            t.Timer = Ticks(s, 2.5);
            if (t.Tendered == 0) { t.Tendered = 1; return; } // a moment to listen
            t.Tendered = 0;
            switch (k.Visit)
            {
                case "collect" or "pickup": Do(s.Id, new Cmd(Op.HandOver, k.Id)); break;
                case "order": if (Do(s.Id, new Cmd(Op.HandOver, k.Id)) != null) t.Timer = 40; break;
                case "return": if (Do(s.Id, new Cmd(Op.ReturnChoice, k.Id, 2)) != null) Do(s.Id, new Cmd(Op.ReturnChoice, k.Id, 1)); break;
                case "sell":
                    // They test it, and buy what is sound and cheap.
                    if (!k.Checked && Do(s.Id, new Cmd(Op.TradeIn, k.Id, 3)) == null) break;
                    bool good = k.Checked && k.Found is Defect.None or Defect.Cosmetic && k.Offer <= _market[k.Wants[0].Brand].Price * 0.55 && S.Cash > k.Offer * 5;
                    if (!good || Do(s.Id, new Cmd(Op.TradeIn, k.Id, 1)) != null) Do(s.Id, new Cmd(Op.TradeIn, k.Id, 0));
                    break;
                default:
                    bool room = S.Jobs.Count(j => j.Status == "open") < 3 + S.Level / 2;
                    if (!room || Do(s.Id, new Cmd(Op.AcceptJob, k.Id)) != null) Do(s.Id, new Cmd(Op.DeclineJob, k.Id));
                    break;
            }
            return;
        }
        switch (t.Step)
        {
            case TillStep.Scan: if (Do(s.Id, new Cmd(Op.Scan, t.Id)) == null) { t.Timer = Ticks(s, HasTool("scanner") ? 0.45 : 0.9); s.Xp++; } break;
            case TillStep.Pay: Do(s.Id, new Cmd(Op.TakePayment, t.Id)); t.Timer = Math.Max(t.Timer, Ticks(s, 1.0)); break;
            case TillStep.Change: Do(s.Id, new Cmd(Op.GiveChange, t.Id, N: t.Tendered - t.Due)); break;
        }
        k.Service = Math.Max(k.Service, 0.55 + 0.04 * s.Skill);
    }

    private void Stocker(Staff s)
    {
        var h = HandOf(s.Id);
        if (h.Carton != 0)
        {
            var k = _cartons[h.Carton];
            string name = Data.P(k.Product).Model;
            if (k.Units.Count == 0) { Do(s.Id, new Cmd(Op.BinCarton)); s.Timer = 4; return; }
            if (ShelfSpace(Data.P(k.Product), true) is { } to)
            {
                int side = Data.F(to.F.Def).Levels[to.Level].Side;
                var (fx, fz) = Nav.Facing(to.F, side);
                s.Task = "stock"; s.Status = "Stocking " + name;
                if (!Be(s, SpotsOf(to.F).Find(p => p.DirX * fx + p.DirZ * fz < -0.5f))) return;
                Do(s.Id, new Cmd(Op.StockUnit, to.F.Id, to.Level, X: to.X));
                s.Timer = Ticks(s, 0.7);
                return;
            }
            foreach (var r in S.Furniture)
            {
                if (Data.F(r.Def).Kind != "rack") continue;
                for (int slot = 0; slot < Data.F(r.Def).Levels.Count * SlotsPerLevel; slot++)
                {
                    if (Check(s.Id, new Cmd(Op.RackCarton, r.Id, slot)) != null) continue;
                    s.Task = "rack"; s.Status = "Storing " + name;
                    if (Be(s, SpotAt(r))) { Do(s.Id, new Cmd(Op.RackCarton, r.Id, slot)); s.Timer = Ticks(s, 0.8); }
                    return;
                }
            }
            s.Status = "No room for " + name;
            // Leave it in the store room rather than on the street.
            var park = StoreRoomSpot(Data.P(k.Product));
            if (float.IsNaN(park.X)) park = (s.X, s.Z);
            if (s.Task != "park") { s.Task = "park"; s.Target = 0; }
            if (Be(s, new Spot(park.X, park.Z + 0.5f, 0, -1))) { Do(s.Id, new Cmd(Op.DropCarton, 0, X: park.X, Z: park.Z)); s.Timer = 40; }
            return;
        }
        Carton? best = null;
        double value = 0;
        foreach (var k in S.Cartons)
        {
            if (k.Holder != 0 || S.Staff.Exists(o => o != s && o.Role == "stocker" && o.Target == k.Id)) continue;
            bool street = k.Rack == 0 && k.Z > 0;
            double v = street ? 1.0 : 0;
            bool labelled = false;
            if (k.Units.Count > 0)
            {
                foreach (var f in S.Furniture)
                    foreach (var l in f.Lanes)
                        if (l.Product == k.Product) { labelled = true; double full = (double)l.Units.Count / Math.Max(1, Capacity(f, l)); if (full < 0.67) v = Math.Max(v, 2 + (1 - full)); }
                if (!labelled && value < 1.9 && ShelfSpace(Data.P(k.Product), true) != null) v = 1.9;
            }
            if (k.Units.Count == 0) v = Math.Max(v, 0.5);
            if (street && v < 2 && !S.Furniture.Exists(f => Data.F(f.Def).Kind == "rack" && Enumerable.Range(0, Data.F(f.Def).Levels.Count * SlotsPerLevel).Any(i => SlotFree(f.Id, i))) && s.Status.StartsWith("No room")) v = 0;
            if (v > value) { value = v; best = k; }
        }
        if (best == null) { Idle(s, "Everything is stocked"); return; }
        s.Target = best.Id;
        s.Task = "fetch";
        s.Status = "Fetching " + Data.P(best.Product).Model;
        var at = best.Rack != 0 ? SpotAt(_furniture[best.Rack]) : NearCarton(best);
        if (Be(s, at)) { Do(s.Id, new Cmd(Op.PickCarton, best.Id)); s.Timer = Ticks(s, 0.8); }
    }

    private static Spot NearCarton(Carton k) => k.Z > 0 ? new Spot(k.X, k.Z + 0.55f, 0, -1) : new Spot(k.X, k.Z, 0, -1);

    /// <summary>An unreserved item the shop owns that satisfies a condition; the best by a score.</summary>
    private Unit? FromStock(Func<ProductDef, bool> ok, Func<ProductDef, double> score)
    {
        Unit? best = null;
        double top = double.MinValue;
        foreach (var u in S.Units)
        {
            if (u.Reserved != 0 || u.At is not (Place.Lane or Place.Carton) || (u.At == Place.Carton && _cartons[u.AtId].Holder != 0)) continue;
            var p = Data.P(u.Product);
            if (!ok(p)) continue;
            double v = score(p);
            if (v > top) { top = v; best = u; }
        }
        return best;
    }

    /// <summary>Picks parts from stock for a build. Null with a reason when something is missing.</summary>
    public List<(string Slot, Unit U)>? PlanBuild(PcJob job, out string missing)
    {
        missing = "";
        double left = job.Budget - job.Labour;
        List<(string, Unit)>? best = null;
        foreach (var cpuDef in Data.Products.Where(p => p.Category == "cpu").OrderBy(p => p.BasePriceCents))
        {
            if (FromStock(p => p == cpuDef, _ => 1) is not { } cpu) continue;
            foreach (var gpuDef in Data.Products.Where(p => p.Category == "gpu").OrderBy(p => p.BasePriceCents))
            {
                if (FromStock(p => p == gpuDef, _ => 1) is not { } gpu) continue;
                double raw = Det.Pow(gpuDef.Spec.Perf, 0.62) * Det.Pow(cpuDef.Spec.Perf, 0.38) * 50;
                bool Enough(int gb, bool fast) => raw * Math.Min(1.06, 0.62 + 0.055 * Math.Sqrt(gb * 2)) * (fast ? 1 : 0.95) >= job.NeedScore * 1.01;
                if (!Enough(64, true)) continue;
                double cheap(ProductDef p) => -PriceOf(p.Id);
                var box = FromStock(p => p.Category == "case" && p.Spec.GpuMaxMm >= gpuDef.Spec.LengthMm && (job.NeedColor == "" || (p.Look.TryGetProperty("Color", out var c) && c.GetString() == job.NeedColor)), cheap);
                if (box == null) { missing = job.NeedColor == "" ? "a PC case" : $"a {job.NeedColor} case"; continue; }
                var bs = Data.P(box.Product).Spec;
                var board = FromStock(p => p.Category == "motherboard" && p.Spec.Socket == cpuDef.Spec.Socket && bs.Forms.Contains(p.Spec.Form), cheap);
                if (board == null) { missing = $"a {cpuDef.Spec.Socket} motherboard"; continue; }
                var bd = Data.P(board.Product).Spec;
                var ram = FromStock(p => p.Category == "ram" && p.Spec.Mem == bd.Mem && p.Spec.SizeGb >= job.NeedRam && Enough(p.Spec.SizeGb, true), cheap);
                if (ram == null) { missing = $"{job.NeedRam} GB of {bd.Mem} memory"; continue; }
                int gb = Data.P(ram.Product).Spec.SizeGb;
                var ssd = FromStock(p => p.Category == "ssd" && p.Spec.SizeGb >= job.NeedSsd && Enough(gb, p.Spec.Kind == "M2"), cheap);
                if (ssd == null) { missing = $"a {SizeText(job.NeedSsd)} SSD"; continue; }
                var psu = FromStock(p => p.Category == "psu" && p.Spec.Watts >= (55 + cpuDef.Spec.Watts + gpuDef.Spec.Watts) * 1.15, cheap);
                if (psu == null) { missing = "a strong enough power supply"; continue; }
                var cool = FromStock(p => p.Category == "cooler" && p.Spec.CoolWatts >= cpuDef.Spec.Watts * 1.05 && p.Spec.HeightMm <= bs.CoolerMaxMm && p.Spec.RadMm <= bs.RadMm, cheap);
                if (cool == null) { missing = "a CPU cooler"; continue; }
                var list = new List<(string, Unit)> { ("case", box), ("motherboard", board), ("cpu", cpu), ("cooler", cool), ("ramA", ram), (Data.P(ssd.Product).Spec.Kind == "M2" ? "m2a" : "drive0", ssd), ("gpu", gpu), ("psu", psu) };
                if (list.Sum(x => PriceOf(x.Item2.Product)) <= left) return list;
                best ??= list;
            }
        }
        if (best == null && missing == "") missing = "a processor and graphics card that are fast enough";
        return best;
    }

    private string DeadCategory(PcJob j) => j.Fault.StartsWith("dead") ? j.FaultSlot : "";

    /// <summary>A spare part that repairs or upgrades this PC, or null with the reason.</summary>
    public (string Slot, Unit? U)? PlanRepair(PcJob job, Pc pc, out string missing)
    {
        missing = "";
        double cheap(ProductDef p) => -PriceOf(p.Id);
        var board = PartOf(pc, "motherboard");
        if (job.Kind == "upgrade" && Laptop(pc))
        {
            bool memory = job.NeedRam > 0;
            var u = FromStock(p => memory ? p.Category == "mobile" && p.Spec.Kind == "SODIMM" && p.Spec.SizeGb >= job.NeedRam : Flat(p) && p.Spec.SizeGb >= job.NeedSsd, cheap);
            if (u == null) missing = memory ? $"{job.NeedRam} GB of laptop memory" : $"an M.2 SSD of {SizeText(job.NeedSsd)}";
            return (memory ? "ramA" : "m2a", u);
        }
        if (job.Kind == "upgrade")
        {
            if (job.NeedRam > 0) { var u = FromStock(p => p.Category == "ram" && p.Spec.Mem == board!.Spec.Mem && p.Spec.SizeGb >= job.NeedRam, cheap); if (u == null) missing = $"{job.NeedRam} GB of {board!.Spec.Mem} memory"; return ("ramA", u); }
            if (job.NeedSsd > 0) { var u = FromStock(p => p.Category == "ssd" && p.Spec.Kind == "SATA" && p.Spec.SizeGb + StorageOf(pc) >= job.NeedSsd, cheap); if (u == null) missing = $"a SATA SSD of {SizeText(Math.Max(500, job.NeedSsd - StorageOf(pc)))}"; return ("drive2", u); }
            double cpu = PartOf(pc, "cpu")!.Spec.Perf, ram = Math.Min(1.06, 0.62 + 0.055 * Math.Sqrt(RamOf(pc) * 2));
            var g = FromStock(p => p.Category == "gpu" && p.Spec.LengthMm <= PartOf(pc, "case")!.Spec.GpuMaxMm && Det.Pow(p.Spec.Perf, 0.62) * Det.Pow(cpu, 0.38) * 50 * ram * 0.95 >= job.NeedScore, cheap);
            if (g == null) missing = "a faster graphics card";
            return ("gpu", g);
        }
        string slot = DeadCategory(job);
        if (slot == "" || PartOf(pc, slot) == null) return null;
        var fit = PlanRepairFor(job, pc, slot);
        if (fit == null) missing = PartWord(PartOf(pc, slot)!);
        return (slot, fit);
    }

    /// <summary>A spare from stock that can replace the broken part of a repair job, also after the old one was taken out.</summary>
    private Unit? PlanRepairFor(PcJob job, Pc pc, string slot)
    {
        var box = PartOf(pc, "case");
        var board = PartOf(pc, "motherboard");
        var old = PartOf(pc, slot) ?? (job.OldPart != "" ? Data.P(job.OldPart) : null);
        if (old == null) return null;
        if (Laptop(pc)) return FromStock(p => p.Category == old.Category && p.Spec.Kind == old.Spec.Kind && p.Spec.SizeGb >= old.Spec.SizeGb && LaptopFit(pc, slot, p) == null, p => -PriceOf(p.Id));
        return FromStock(p => p.Category == old.Category && slot switch
        {
            "psu" => p.Spec.Watts >= WattsNeeded(pc) * 1.15, "ramA" => p.Spec.Mem == board!.Spec.Mem && p.Spec.SizeGb >= old.Spec.SizeGb, "gpu" => p.Spec.LengthMm <= box!.Spec.GpuMaxMm && p.Spec.Perf >= old.Spec.Perf * 0.85,
            "cooler" => p.Spec.CoolWatts >= PartOf(pc, "cpu")!.Spec.Watts * 1.05 && p.Spec.HeightMm <= box!.Spec.CoolerMaxMm && p.Spec.RadMm == 0, _ => p.Spec.Kind == old.Spec.Kind && p.Spec.SizeGb >= old.Spec.SizeGb,
        }, p => -PriceOf(p.Id));
    }

    private void Technician(Staff s)
    {
        if (s.Task == "work" && JobById(s.Target) is { } now && now.Status == "open" && PcById(now.Pc) is { } mine && mine.Bench != 0 && FurnitureById(mine.Bench) is { } bench)
        {
            if (!Be(s, WorkSpot(bench))) return;
            if (S.PowerOut) { s.Status = "Waiting for the power"; return; }
            if (!now.Worked) s.Status = "Working on: " + now.Title;
            if (--mine.BusyTotal > 0) return; // the technician's own countdown
            Complete(s, now, mine);
            return;
        }
        s.Task = "";
        string waiting = "";
        foreach (var j in S.Jobs.Where(j => j.Status == "open" && (j.Staff == 0 || j.Staff == s.Id)).OrderBy(j => j.DueDay).ThenBy(j => j.Id))
        {
            var pc = PcById(j.Pc);
            if (pc is { Bench: not 0 })
            {
                if (j.Staff != s.Id) continue; // a player is on it
                s.Task = "work"; s.Target = j.Id;
                pc.BusyTotal = Math.Max(pc.BusyTotal, 20);
                return;
            }
            string missing;
            if (j.Kind == "build") { if (PlanBuild(j, out missing) == null) { waiting = missing; continue; } }
            else { var plan = PlanRepair(j, pc!, out missing); if (plan is { U: null }) { waiting = missing; continue; } }
            foreach (var f in S.Furniture)
            {
                if (Data.F(f.Def).Kind != "bench" || PcOn(f.Id) != null) continue;
                j.Staff = s.Id;
                s.Target = j.Id;
                if (pc == null) { Do(s.Id, new Cmd(Op.StartJob, j.Id, f.Id)); pc = PcById(j.Pc)!; } else Do(s.Id, new Cmd(Op.BenchPc, pc.Id, f.Id));
                pc.BusyTotal = Ticks(s, (j.Kind == "build" ? 105 : 55) * BenchTime(j.Kind));
                s.Task = "work";
                return;
            }
            Idle(s, "No free workbench");
            return;
        }
        Idle(s, waiting != "" ? "Waiting for " + waiting : "No open jobs");
    }

    private void Complete(Staff s, PcJob j, Pc pc)
    {
        // The work is done, only a place on the job shelf was missing.
        if (j.Worked) { Shelve(s, j, pc); return; }
        void Put(string slot, Unit u)
        {
            if (pc.Part(slot) is { } old) { pc.Parts.Remove(old); var o = U(old.Unit); o.At = Place.Lost; Discard(o); }
            Move(u, Place.Pc, pc.Id);
            pc.Parts.Add(new PcPart { Slot = slot, Unit = u.Id, Screwed = PcRules.NeedsScrews(slot) });
        }
        if (j.Kind == "build")
        {
            var plan = PlanBuild(j, out _);
            if (plan == null) { Drop(s, j, pc); return; }
            foreach (var (slot, u) in plan) Put(slot, u);
        }
        else if (PlanRepair(j, pc, out _) is { } r)
        {
            if (r.U == null) { Drop(s, j, pc); return; }
            Put(r.Slot, r.U);
        }
        // Skilled people rarely miss anything.
        bool slip = _rStaff.Chance(Math.Max(0, 0.10 - 0.01 * s.Skill - (s.Rank > 0 ? 0.03 : 0)));
        Mend(pc);
        foreach (var p in pc.Parts) p.Screwed = PcRules.NeedsScrews(p.Slot);
        if (slip) pc.PasteOld = true;
        pc.Dust = 0.05; pc.PanelOn = true; pc.Tested = !slip;
        j.Worked = true;
        s.Xp += 12;
        Worked(s);
        Shelve(s, j, pc);
    }

    private void Shelve(Staff s, PcJob j, Pc pc)
    {
        if (FreeJobSlot() is not { } free) { s.Status = "Job shelf is full"; pc.BusyTotal = 20; return; }
        pc.BusyTotal = 0;
        j.Staff = 0;
        CloseJob(j, pc, free);
        s.Task = ""; s.Target = 0;
    }

    private void Drop(Staff s, PcJob j, Pc pc)
    {
        j.Staff = 0;
        s.Task = ""; s.Target = 0;
        if (pc.Parts.Count == 0) { S.Pcs.Remove(pc); j.Pc = 0; return; }
        if (FreeJobSlot() is { } f) { pc.Bench = 0; pc.Shelf = f.Shelf; pc.Slot = f.Slot; }
    }

    private void Packer(Staff s)
    {
        var o = WebById(s.Target);
        if (o == null || o.Status is not ("new" or "packing"))
        {
            s.Target = 0;
            o = S.WebOrders.Where(x => x.Status == "new" && !S.Staff.Exists(p => p != s && p.Role == "packer" && p.Target == x.Id)).OrderBy(x => x.ShipBy).ThenBy(x => x.Id).FirstOrDefault();
            if (o == null) { Idle(s, "No open orders"); return; }
            s.Target = o.Id;
        }
        s.Task = "pack";
        var h = HandOf(s.Id);
        int need = o.Lines.Sum(l => l.Qty);
        if (h.Units.Count + o.Units.Count < need)
        {
            var next = S.Units.Find(u => u.Reserved == o.Id && u.At is Place.Lane or Place.Carton && u.Reserved == o.Id);
            if (next == null) { s.Status = "Cannot find an item"; Unreserve(o.Id); foreach (var l in o.Lines) Reserve(o.Id, l.Product, l.Qty - o.Units.Count(x => U(x).Product == l.Product) - h.Units.Count(x => U(x).Product == l.Product)); s.Timer = 50; return; }
            s.Status = "Collecting " + Data.P(next.Product).Model;
            Spot at;
            if (next.At == Place.Lane) at = SpotAt(_lanes[next.AtId].Unit);
            else { var k = _cartons[next.AtId]; if (k.Holder != 0) { s.Timer = 10; return; } at = k.Rack != 0 ? SpotAt(_furniture[k.Rack]) : NearCarton(k); }
            if (Be(s, at)) { Do(s.Id, new Cmd(Op.TakeUnit, next.AtId, next.Id)); s.Timer = Ticks(s, 0.8); }
            return;
        }
        var table = S.Furniture.Find(f => Data.F(f.Def).Kind == "packing" && (o.Table == f.Id || (o.Table == 0 && !S.WebOrders.Exists(x => x.Table == f.Id && x.Status == "packing"))));
        if (table == null) { Idle(s, "No free packing table"); s.Target = o.Id; return; }
        s.Status = "Packing for " + o.Name;
        if (!Be(s, WorkSpot(table))) return;
        s.Timer = Ticks(s, 1.3);
        if (o.Status == "new") { Do(s.Id, new Cmd(Op.StartPacking, o.Id, table.Id)); return; }
        if (h.Units.Count > 0 && Do(s.Id, new Cmd(Op.PackUnit, o.Id)) == null) return;
        if (o.Box == "") { foreach (var b in ShipBoxes) if (BoxFits(o, b)) { Do(s.Id, new Cmd(Op.ChooseBox, o.Id, S: b.Id)); return; } o.Box = "XL"; return; }
        if (!o.Padding) { Do(s.Id, new Cmd(Op.AddPadding, o.Id)); return; }
        if (!o.Paper && s.Skill >= 4) { Do(s.Id, new Cmd(Op.AddPaper, o.Id)); return; }
        if (!o.Taped) { if (Do(s.Id, new Cmd(Op.TapeBox, o.Id)) != null) s.Timer = 20; return; }
        if (Do(s.Id, new Cmd(Op.PrintLabel, o.Id)) != null) { s.Status = "Waiting for the label printer"; s.Timer = 20; return; }
        s.Target = 0;
        s.Xp += 5;
    }

    private void Adviser(Staff s)
    {
        if (S.Customers.Find(x => x.Spotted && x.Stolen != 0 && x.Z < 0) is { } thief)
        {
            s.Status = "Stopping a thief";
            s.Target = 0;
            float tx = thief.X - s.X, tz = thief.Z - s.Z;
            if (tx * tx + tz * tz < 2.2f) { Do(s.Id, new Cmd(Op.Confront, thief.Id)); s.Task = ""; s.Timer = 10; s.Path.Clear(); return; }
            if (s.Task != "thief" || S.Tick % 8 == 0) { s.Task = "thief"; if (!Send(s, thief.X, thief.Z)) { s.Task = ""; s.Timer = 10; return; } }
            Walk(s);
            return;
        }
        if (s.Task == "thief") { s.Task = ""; s.Path.Clear(); }
        var c = CustomerById(s.Target);
        if (c == null || c.Doing is not (Doing.WantHelp or Doing.Haggle))
        {
            s.Target = 0;
            c = S.Customers.Where(x => x.Doing is Doing.WantHelp or Doing.Haggle && !S.Staff.Exists(o => o != s && o.Role == "adviser" && o.Target == x.Id)).MinBy(x => (x.X - s.X) * (x.X - s.X) + (x.Z - s.Z) * (x.Z - s.Z));
            if (c == null) { Idle(s, "Looking out for shoppers"); return; }
            s.Target = c.Id;
            s.Task = "";
        }
        s.Status = "Helping " + c.Name.Split(' ')[0];
        float dx = s.X - c.X, dz = s.Z - c.Z, d = MathF.Sqrt(dx * dx + dz * dz);
        if (d > 1.3f || s.Path.Count >= 2 && d > 0.95f) { if (s.Path.Count < 2) { if (!Send(s, c.X, c.Z)) { s.Target = 0; s.Timer = 20; return; } } Walk(s); return; }
        s.Path.Clear(); s.Moving = false;
        if (d > 0.01f) Turn(s, -dx / d, -dz / d, 0.5f);
        if (s.Task != "talk") { s.Task = "talk"; c.Timer = Math.Max(c.Timer, 80); s.Timer = Ticks(s, 3.2); return; }
        s.Task = "";
        s.Xp += 3;
        if (c.Doing == Doing.Haggle)
        {
            bool ok = HasUnit(c.UnitId) && c.Offer >= U(c.UnitId).Cost * 1.06;
            Do(s.Id, new Cmd(Op.Haggle, c.Id, ok ? 1 : 0));
            return;
        }
        var w = c.Wants.Find(x => !x.Done);
        string pick = "";
        double top = double.MinValue;
        if (w != null)
            foreach (var p in Data.Products)
            {
                if (p.Category != w.Category || !Suits(p, w) || OnShelf(p.Id) == 0 || PriceOf(p.Id) > w.Budget * 1.1) continue;
                double v = p.Spec.Perf - PriceOf(p.Id) / 4000.0 + _rStaff.Between(0, 20 - 2 * s.Skill);
                if (v > top) { top = v; pick = p.Id; }
            }
        Do(s.Id, new Cmd(Op.Advise, c.Id, S: pick));
    }

    private void Office(Staff s)
    {
        var desk = S.Furniture.Find(f => Data.F(f.Def).Kind == "desk");
        if (desk == null) { Idle(s, "Needs a desk"); return; }
        s.Task = "desk";
        s.Status = "Planning and ordering";
        if (Be(s, WorkSpot(desk))) s.Timer = 20;
    }
}
