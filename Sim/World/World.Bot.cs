namespace PCShop.Sim;

public sealed partial class World
{
    /// <summary>Runs the shop by itself with the same actions a person has. Used for tests, balancing and demonstrations.</summary>
    public sealed class Bot(World w, int me = 1)
    {
        /// <summary>1 is a quick, attentive player.</summary>
        public double Pace = 1;
        /// <summary>Only plans and orders; the employees do the rest.</summary>
        public bool HandsOff;
        public bool EagerToHire, Hires = true, Expands = true, Furnishes = true, Web = true, Workshop = true;
        /// <summary>Refusals the bot did not expect. A healthy game has none.</summary>
        public readonly SortedDictionary<string, int> Refused = new(StringComparer.Ordinal);
        /// <summary>Id of the furniture or carton the last action was about, for showing where the bot is.</summary>
        public int Focus;
        /// <summary>The last PC the bot could not get running, in words.</summary>
        public string Stuck = "";
        private int _wait, _lastPlan = -1, _parkVersion = -1, _fuse;
        private bool _loose;
        private readonly HashSet<int> _parked = [];
        private readonly Dictionary<int, int> _later = [];

        public void Step()
        {
            if (_wait-- > 0) return;
            _wait = (int)(Act() * Pace);
        }

        /// <summary>Carries out an action some other way, for example so that friends hear of it. Null: directly in the shop.</summary>
        public Func<Cmd, Msg?>? Send;

        private bool Do(Op op, int a = 0, int b = 0, int c = 0, float x = 0, float z = 0, string s = "", long n = 0)
        {
            var cmd = new Cmd(op, a, b, c, x, z, s, n);
            var no = Send != null ? Send(cmd) : w.Do(me, cmd);
            if (no is { } why) { string key = $"{op}: {why}"; Refused[key] = Refused.GetValueOrDefault(key) + 1; }
            return no == null;
        }

        private int Act()
        {
            switch (w.S.Phase)
            {
                case Phase.Night:
                    if (!HandsOff && Stock() is var t and > 0) return t;
                    Do(Op.EndDay);
                    return 10;
                case Phase.Morning:
                    if (_lastPlan != w.S.Day) { _lastPlan = w.S.Day; Plan(); return 20; }
                    if (!HandsOff && Stock() is var m and > 0) return m;
                    Do(Op.OpenShop);
                    return 10;
            }
            if (w.S.PowerOut && !HandsOff)
            {
                // It takes a moment to walk to the fuse box.
                if (_fuse++ < 8) return 10;
                _fuse = 0;
                Do(Op.ResetPower);
                return 20;
            }
            Orders();
            if (HandsOff) return 20;
            // Something got back from a thief or bought from a customer: away with it before other work.
            if (_loose) { if (w.HandOf(me).Units.Count > 0) return Stock(); _loose = false; }
            if (w.S.Customers.Find(c => c.Spotted && c.Stolen != 0 && c.Z < -0.5f) is { } thief && w.Check(me, new Cmd(Op.Confront, thief.Id)) == null) { Do(Op.Confront, thief.Id); _loose = true; return 30; }
            int d = Tills();
            if (d > 0) return d;
            d = Help();
            if (d > 0) return d;
            if (Web) { d = Pack(); if (d > 0) return d; }
            if (Workshop) { d = Bench(); if (d > 0) return d; }
            d = Stock();
            return d > 0 ? d : 5;
        }

        // ---- the counter

        private int Tills()
        {
            foreach (var t in w.S.Tills)
            {
                if (t.Customer == 0 || t.Staff != 0 || w.CustomerById(t.Customer) is not { } k) continue;
                Focus = t.Id;
                if (k.Doing == Doing.AtService)
                {
                    switch (k.Visit)
                    {
                        case "collect" or "pickup": Do(Op.HandOver, k.Id); break;
                        case "order": if (w.Check(me, new Cmd(Op.HandOver, k.Id)) != null) continue; Do(Op.HandOver, k.Id); break;
                        case "sell":
                            // Tests it, bargains once, and buys what is sound.
                            var market = w.Market(k.Wants[0].Brand).Price;
                            if (!k.Checked) Do(Op.TradeIn, k.Id, 3);
                            else if (k.Found is Defect.Dead or Defect.Unstable || w.S.Cash < k.Offer * 4) Do(Op.TradeIn, k.Id, 0);
                            else if (k.Offer > market * 0.45 && k.Rounds == 0) Do(Op.TradeIn, k.Id, 2, n: Math.Max(10, (k.Offer * 0.85).To(10).N));
                            else Do(Op.TradeIn, k.Id, k.Offer <= market * 0.6 ? 1 : 0);
                            _loose = true;
                            break;
                        case "return": if (w.Check(me, new Cmd(Op.ReturnChoice, k.Id, 2)) == null) Do(Op.ReturnChoice, k.Id, 2); else Do(Op.ReturnChoice, k.Id, 1); break;
                        default:
                            bool can = Workshop && w.S.Jobs.Count(j => j.Status == "open") < 4 && w.Check(me, new Cmd(Op.AcceptJob, k.Id)) == null;
                            Do(can ? Op.AcceptJob : Op.DeclineJob, k.Id);
                            break;
                    }
                    return 25;
                }
                switch (t.Step)
                {
                    case TillStep.Scan: if (w.Check(me, new Cmd(Op.Scan, t.Id)) == null) { Do(Op.Scan, t.Id); return 9; } return 2;
                    case TillStep.Pay: Do(Op.TakePayment, t.Id); return 12;
                    case TillStep.Change: Do(Op.GiveChange, t.Id, n: (t.Tendered - t.Due).N); return 15;
                }
                return 3;
            }
            return 0;
        }

        private int Help()
        {
            foreach (var c in w.S.Customers)
            {
                if (c.Doing == Doing.Haggle)
                {
                    bool ok = w.HasUnit(c.UnitId) && c.Offer > w.U(c.UnitId).Cost * 1.03;
                    Do(Op.Haggle, c.Id, ok ? 1 : 0);
                    return 30;
                }
                if (c.Doing != Doing.WantHelp || c.Wants.Find(x => !x.Done) is not { } want) continue;
                var pick = w.Data.Products.Where(p => p.Category == want.Category && Suits(p, want) && w.OnShelf(p.Id) > 0 && w.PriceOf(p.Id) <= want.Budget * 1.1).OrderByDescending(p => p.Spec.Perf).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault();
                Do(Op.Advise, c.Id, s: pick?.Id ?? "");
                return 35;
            }
            return 0;
        }

        // ---- stock

        private (Furniture F, int Level, float X)? Room(ProductDef p, bool newLane) => w.ShelfSpace(p, newLane);

        private int Stock()
        {
            var h = w.HandOf(me);
            if (h.Units.Count > 0)
            {
                var p = w.Data.P(w.U(h.Units[^1]).Product);
                if (Room(p, true) is { } r) { Do(Op.PutUnit, r.F.Id, r.Level, x: r.X); return 6; }
                w.PutAwaySomewhere(w.U(h.Units[^1]));
                return 6;
            }
            if (h.Carton != 0)
            {
                var k = w._cartons[h.Carton];
                if (k.Units.Count == 0) { Do(Op.BinCarton); return 5; }
                if (Room(w.Data.P(k.Product), true) is { } r) { Focus = r.F.Id; Do(Op.StockUnit, r.F.Id, r.Level, x: r.X); return 5; }
                _parked.Add(k.Id);
                foreach (var f in w.S.Furniture)
                    if (w.Data.F(f.Def).Kind == "rack")
                        for (int s = 0; s < w.Data.F(f.Def).Levels.Count * SlotsPerLevel; s++)
                            if (w.Check(me, new Cmd(Op.RackCarton, f.Id, s)) == null) { Do(Op.RackCarton, f.Id, s); return 12; }
                var spot = w.StoreRoomSpot(w.Data.P(k.Product));
                if (float.IsNaN(spot.X)) spot = w.FreeDropSpot(w.Data.P(k.Product));
                Do(Op.DropCarton, x: spot.X, z: spot.Z);
                return 12;
            }
            // Forget which cartons did not fit once something was sold.
            int lanes = w.S.Furniture.Sum(f => f.Lanes.Sum(l => l.Units.Count));
            if (lanes != _parkVersion) { _parkVersion = lanes; _parked.Clear(); }
            foreach (var k in w.S.Cartons)
            {
                if (k.Holder != 0 || _parked.Contains(k.Id)) continue;
                if (k.Units.Count > 0 && Room(w.Data.P(k.Product), true) == null && (k.Rack != 0 || k.Z < 0)) continue;
                Focus = k.Rack != 0 ? k.Rack : k.Id;
                Do(Op.PickCarton, k.Id);
                return 14;
            }
            return 0;
        }

        /// <summary>Letters and company orders: decided at the desk, whenever there is something new.</summary>
        private void Orders()
        {
            var s = w.S;
            foreach (var q in s.Complaints.ToArray()) if (q.Found) Do(Op.Claim, q.Id, w.Check(me, new Cmd(Op.Claim, q.Id, 1)) == null ? 1 : 0);
            if (s.Letters.Count > 0)
            {
                var l = s.Letters[0];
                bool yes = l.Kind switch { "door" or "aircon" or "insurance" or "inspection" => true, "pallet" => s.Cash > l.Cost * 6, _ => s.Cash > l.Cost * 12 } && w.Check(me, new Cmd(Op.AnswerLetter, l.Id, 1)) == null;
                Do(Op.AnswerLetter, l.Id, yes ? 1 : 0);
            }
            foreach (var q in s.Contracts.ToArray())
            {
                if (q.Status == "offer") Do(Op.AnswerContract, q.Id, s.Contracts.Count(x => x.Status is "open" or "ready") < 1 && q.Price < s.Cash * 2 ? 1 : 0);
                else if (q.Status == "open" && s.Tick % 50 < 25 && w.Check(me, new Cmd(Op.SetAside, q.Id, 1)) == null) Do(Op.SetAside, q.Id, 1);
            }
        }

        /// <summary>The morning's decisions: goods, furniture, people, space.</summary>
        private void Plan()
        {
            Orders();
            var s = w.S;
            if (s.Level >= LoyaltyLevel && !s.Loyalty && s.Cash.N > 180_000) Do(Op.SetPolicy, 1, s: "loyalty");
            if (Furnishes && w.Cameras == 0 && s.Level >= 3 && s.Cash.N > 120_000) TryPlace("Camera", 1);
            if (s.AdDaysLeft == 0 && s.Level >= 4 && s.Day % 9 == 0 && s.Cash.N > 400_000 && w.Check(me, new Cmd(Op.StartAds, S: "evening")) == null) Do(Op.StartAds, s: "evening");
            int packing = w.Data.Furniture.Count(f => f.Kind == "packing");
            foreach (var t in w.Economy.Tools) if (s.Cash > t.Price * 12 && w.Check(me, new Cmd(Op.BuyTool, S: t.Id)) == null) Do(Op.BuyTool, s: t.Id);
            if (Expands && s.Stage < 3)
                foreach (var e in w.Economy.Expansions)
                    if (e.Stage == s.Stage + 1 && s.Level >= e.Level && s.Cash > e.Price * 1.4) Do(Op.Expand);
            // More shelves when what we own no longer fits.
            int free = s.Furniture.Sum(f => w.Data.F(f.Def).HoldsStock ? w.Data.F(f.Def).Levels.Count(l => true) * 2 - Math.Min(f.Lanes.Count, w.Data.F(f.Def).Levels.Count * 2) : 0);
            if (Furnishes && free < 6 && s.Cash.N > 130_000) TryPlace("Gondola", 1);
            if (s.Level >= 3 && Web && !s.Furniture.Exists(f => w.Data.F(f.Def).Kind == "packing") && s.Cash.N > 90_000) TryPlace("PackingTable", 2);
            if (s.Level >= WebLevel && Web && !s.WebOpen && s.Furniture.Exists(f => w.Data.F(f.Def).Kind == "packing")) Do(Op.OpenWeb, 1);
            if (s.Day == 1) Do(Op.SetPrice, s: "mouse-quillon-m1", n: w.Market("mouse-quillon-m1").Price.Shop().N);
            foreach (var p in s.Staff.ToArray()) if (w.Check(me, new Cmd(Op.Promote, p.Id)) == null) Do(Op.Promote, p.Id);
            if (Hires && s.Cash.N > (EagerToHire ? 40_000 : 200_000))
                foreach (string role in new[] { "cashier", "stocker", "technician", "packer", "adviser", "driver", "manager" })
                {
                    if (role is "packer" or "driver" && !s.WebOpen) continue;
                    if (s.Staff.Count(x => x.Role == role) >= (EagerToHire && s.Stage > 1 && role is "cashier" or "stocker" && EagerToHire ? 2 : 1) || s.Applicants.Find(x => x.Role == role) is not { } a) continue;
                    if (w.Check(me, new Cmd(Op.Hire, a.Id)) == null && (EagerToHire || (s.Staff.Sum(x => x.Wage) + a.Wage) / Taka.Of(Income() + 1) < 0.45)) { Do(Op.Hire, a.Id); break; }
                }
            Order();
        }

        private double Income() => w.S.Days.Count == 0 ? 0 : w.S.Days.TakeLast(3).Average(d => (double)(d.Money.GetValueOrDefault("sales") + d.Money.GetValueOrDefault("online") + d.Money.GetValueOrDefault("services") - d.CostOfGoods).N);

        private void TryPlace(string def, int zone)
        {
            foreach (var r in w.Data.Building.RoomsAt(w.S.Stage))
            {
                if ((zone == 1) != (r.Zone == "sales")) continue;
                for (int rot = 0; rot < 4; rot++)
                    for (float z = r.Z0 + 0.6f; z < r.Z1; z += 0.6f)
                        for (float x = r.X0 + 0.6f; x < r.X1; x += 0.6f)
                            if (w.PlaceProblem(def, x, z, rot) == null) { Do(Op.BuyFurniture, rot, x: x, z: z, s: def); return; }
            }
        }

        private void Order()
        {
            var s = w.S;
            var budget = s.Cash - new Taka(40_000) - s.Staff.Sum(x => x.Wage);
            // Fast movers first: what earns the most for the money tied up, judged by the last days.
            var wish = new List<(ProductDef P, int Cartons, double Worth)>();
            // What companies are waiting for comes first.
            foreach (var q in s.Contracts)
                if (q.Status == "open")
                    foreach (var l in q.Lines)
                    {
                        int short_ = l.Qty - w.AsideFor(q.Id, l.Product) - w.Ordered(l.Product);
                        if (short_ > 0) wish.Add((w.Data.P(l.Product), (short_ + w.Data.P(l.Product).PackSize - 1) / w.Data.P(l.Product).PackSize, 1000));
                    }
            foreach (var p in w.Data.Products)
            {
                if (!w.Around(p, s.Level) || p.Price > budget / 3 || wish.Exists(x => x.P == p)) continue;
                double daily = s.Days.TakeLast(5).Sum(d => d.SoldByProduct.GetValueOrDefault(p.Id)) / (double)Math.Max(1, Math.Min(5, s.Days.Count));
                int lost = s.Days.TakeLast(2).Sum(d => d.Lost.GetValueOrDefault("soldout|" + p.Category) + d.Lost.GetValueOrDefault("stock|" + p.Category));
                int floor = p.Price.N switch { < 3_600 => 8, < 11_000 => 5, < 30_000 => 3, < 84_000 => 2, _ => 1 };
                int want = floor + (int)(daily * 4) + Math.Min(3, lost / 6), have = w.Owned(p.Id) + w.Ordered(p.Id);
                if (have > want * 0.5 || (have == 0 && Room(p, true) == null)) continue;
                wish.Add((p, Math.Max(1, (want - have) / p.PackSize), (have == 0 ? 2 : 1) * (1 + daily * 2 + lost * 0.2) * w.Wanted(p) / Math.Sqrt(p.Price.N)));
            }
            // New models are ordered in advance, a carton of each.
            foreach (var p in w.Data.Products)
            {
                if (w.Launched(p) || !w.Announced(p) || p.UnlockLevel > s.Level || w.Ordered(p.Id) > 0) continue;
                foreach (var supplier in w.Suppliers.Where(x => !x.Used && x.DaysMax <= 2 && x.Level <= s.Level && w.Offers(x, p)).OrderBy(x => x.Price))
                {
                    var cost = w.SupplierPrice(supplier, p.Id) * p.PackSize;
                    if (cost < supplier.MinOrder || cost + supplier.Fee > budget / 3 || !Do(Op.PlaceOrder, s: $"{supplier.Id}|{p.Id}*1")) continue;
                    budget -= cost + supplier.Fee;
                    break;
                }
            }
            foreach (var supplier in w.Suppliers.Where(x => !x.Used && x.DaysMax <= 2 && x.Level <= s.Level).OrderBy(x => x.Price))
            {
                var lines = new List<string>();
                var total = supplier.Fee;
                foreach (var (p, cartons, _) in wish.OrderByDescending(x => x.Worth).ThenBy(x => x.P.Id, StringComparer.Ordinal).ToList())
                {
                    if (!w.Offers(supplier, p)) continue;
                    var cost = w.SupplierPrice(supplier, p.Id) * p.PackSize * cartons;
                    if (total + cost > budget) continue;
                    total += cost;
                    lines.Add($"{p.Id}*{cartons}");
                }
                if (total - supplier.Fee < Taka.Max(new(1), supplier.MinOrder) || !Do(Op.PlaceOrder, s: supplier.Id + "|" + string.Join(",", lines))) continue;
                budget -= total;
                wish.RemoveAll(x => lines.Exists(l => l.StartsWith(x.P.Id + "*")));
            }
        }

        // ---- online orders

        private int Fetch(Unit u)
        {
            var h = w.HandOf(me);
            if (h.Carton != 0) { var p = w.Data.P(w._cartons[h.Carton].Product); var at = w.StoreRoomSpot(p); if (float.IsNaN(at.X)) at = w.FreeDropSpot(p); Do(Op.DropCarton, x: at.X, z: at.Z); return 8; }
            if (u.At == Place.Carton && w._cartons[u.AtId].Holder != 0) return 10;
            Do(Op.TakeUnit, u.AtId, u.Id);
            return 14;
        }

        private int Pack()
        {
            var o = w.S.WebOrders.Find(x => x.Status == "packing" && !w.S.Staff.Exists(s => s.Target == x.Id && s.Role == "packer"));
            if (o == null)
            {
                if (w.S.Staff.Exists(x => x.Role == "packer")) return 0;
                o = w.S.WebOrders.Where(x => x.Status == "new").OrderBy(x => x.ShipBy).ThenBy(x => x.Id).FirstOrDefault();
                var table = w.S.Furniture.Find(f => w.Data.F(f.Def).Kind == "packing");
                if (o == null || table == null || w.HandOf(me).Units.Count > 0) return 0;
                if (w.Check(me, new Cmd(Op.StartPacking, o.Id, table.Id)) != null) return 0;
                Do(Op.StartPacking, o.Id, table.Id);
                return 10;
            }
            Focus = o.Table;
            if (o.Units.Count < o.Lines.Sum(l => l.Qty))
            {
                if (w.HandOf(me).Units.Count > 0) { Do(Op.PackUnit, o.Id); return 8; }
                var u = w.S.Units.Find(x => x.Reserved == o.Id && x.At is Place.Lane or Place.Carton && x.Reserved == o.Id);
                return u == null ? 0 : Fetch(u);
            }
            if (o.Box == "") { foreach (var b in w.ShipBoxes) if (w.BoxFits(o, b)) { Do(Op.ChooseBox, o.Id, s: b.Id); return 10; } Do(Op.CancelWeb, o.Id); return 10; }
            // A colleague may have closed the box already.
            if (!o.Taped && !o.Padding) { Do(Op.AddPadding, o.Id); return 8; }
            if (!o.Taped && !o.Paper) { Do(Op.AddPaper, o.Id); return 6; }
            if (!o.Taped) { Do(Op.TapeBox, o.Id); return 10; }
            Do(Op.PrintLabel, o.Id);
            return 10;
        }

        // ---- workshop

        private int Bench()
        {
            foreach (var pc in w.S.Pcs)
                if (pc.Bench != 0 && w.JobById(pc.Job) is { Status: "open", Staff: 0 } job)
                {
                    Focus = pc.Bench;
                    return Work(pc, job);
                }
            if (w.S.Staff.Exists(s => s.Role == "technician")) return 0;
            var bench = w.S.Furniture.Find(f => w.Data.F(f.Def).Kind == "bench" && w.PcOn(f.Id) == null);
            if (bench == null || w.HandOf(me).Units.Count > 0) return 0;
            foreach (var j in w.S.Jobs.Where(j => j.Status == "open" && j.Staff == 0 && _later.GetValueOrDefault(j.Id) != w.S.Day).OrderBy(j => j.DueDay).ThenBy(j => j.Id))
            {
                if (j.Kind == "build" && j.Pc == 0) { if (w.PlanBuild(j, out _) == null) continue; Do(Op.StartJob, j.Id, bench.Id); return 20; }
                if (j.Kind != "build" && w.PlanRepair(j, w.PcById(j.Pc)!, out _) is { U: null }) continue;
                Do(Op.BenchPc, j.Pc, bench.Id);
                return 20;
            }
            return 0;
        }

        private int Get(Pc pc, Unit u)
        {
            if (w.TrayOf(pc.Bench).Contains(u.Id)) return 0;
            if (w.HandOf(me).Units.Count > 0) { Do(Op.TrayPut, pc.Bench); return 6; }
            return Fetch(u);
        }

        private int Work(Pc pc, PcJob job)
        {
            if (pc.Busy != "") return 5;
            foreach (int id in w.TrayOf(pc.Bench).ToArray()) if (w.U(id).Supplier == "customer" && w.Check(me, new Cmd(Op.TrayTake, pc.Bench, id, 1)) == null) { Do(Op.TrayTake, pc.Bench, id, 1); return 5; }
            if (w.HandOf(me).Units.Count > 0) { Do(Op.TrayPut, pc.Bench); return 6; }
            // Makes a place reachable: switched off, cover off or (screen and keyboard of a laptop) on, and no battery connected.
            bool Open(string at = "")
            {
                if (pc.On) { Do(Op.Power, pc.Id); return true; }
                if (!w.Reach(pc, at)) { Do(Op.Panel, pc.Id); return true; }
                if (w.Laptop(pc) && at is "ramA" or "m2a" or "cooler" && pc.Cables.Contains("batt")) { Do(Op.Cable, pc.Id, s: "batt"); return true; }
                return false;
            }

            // Take out what is dead, loose or too small.
            string swap = "";
            foreach (var p in pc.Parts) if (p.Loose || w.U(p.Unit).Defect is Defect.Dead or Defect.Unstable) swap = p.Slot;
            var plan = job.Kind == "upgrade" && (w.RamOf(pc) < job.NeedRam || w.StorageOf(pc) < job.NeedSsd || (job.NeedScore > 0 && w.Simulate(pc) is { Boots: true } r0 && r0.Score < job.NeedScore)) ? w.PlanRepair(job, pc, out _) : null;
            if (swap == "" && plan is { } up && pc.Has(up.Slot)) swap = up.Slot;
            if (swap == "" && pc.PasteOld && pc.Has("cooler")) swap = "cooler";
            if (swap != "")
            {
                if (Open(swap)) return 8;
                foreach (string c in pc.Cables.ToArray())
                    if (c == swap || (swap == "cooler" && c == "cpufan") || (swap == "battery" && c == "batt") || (swap is "psu" or "motherboard" && c is "atx" or "eps" || (swap == "psu" && c == "gpu"))) { Do(Op.Cable, pc.Id, s: c); return 5; }
                if (pc.Part(swap)!.Screwed) { Do(Op.Screw, pc.Id, s: swap); return 8; }
                Do(Op.Uninstall, pc.Id, s: swap);
                return 8;
            }
            if (pc.Dust > 0.3) { if (Open()) return 8; Do(Op.Dust, pc.Id); return 8; }

            // Put in what is missing.
            string[] order = ["case", "motherboard", "cpu", "cooler", "ramA", "m2a", "drive0", "drive2", "gpu", "psu", "battery", "display", "keyboard"];
            var tray = w.TrayOf(pc.Bench);
            if (job.Kind == "build" && pc.Parts.Count + tray.Count == 0)
            {
                // Fetch everything in one round, before a shopper buys a part.
                if (w.PlanBuild(job, out _) is not { } parts || w.HandOf(me).Carton != 0) { Do(Op.ShelvePc, pc.Id); return 20; }
                foreach (var (_, u) in parts) Do(Op.TakeUnit, u.AtId, u.Id);
                while (w.HandOf(me).Units.Count > 0) Do(Op.TrayPut, pc.Bench);
                return 120;
            }
            foreach (int id in tray.ToArray())
            {
                var p = w.Data.P(w.U(id).Product);
                if (w.U(id).Defect == Defect.Dead) { Do(Op.TrayTake, pc.Bench, id, 1); return 5; }
                if (plan != null && w.U(id).Supplier == "customer") continue; // the old part that is being replaced
                if (PcRules.SlotsFor(p).FirstOrDefault(s => !pc.Has(s) && order.Contains(s) && w.FitProblem(pc, s, p) == null) is not { } slot) continue;
                if (job.Kind == "upgrade" && plan is { } u2 && u2.U != null && u2.Slot.StartsWith("drive")) slot = u2.Slot;
                if (Open(slot)) return 8;
                if (slot == "cooler" && pc.PasteOld) { Do(Op.CleanPaste, pc.Id); return 10; }
                if (slot == "cooler" && pc.Paste < 0.6) { Do(Op.Paste, pc.Id, x: 1); return 10; }
                Do(Op.Install, pc.Id, id, s: slot);
                return 9;
            }
            if (job.Kind == "build")
                foreach (string slot in new[] { "case", "motherboard", "cpu", "cooler", "ramA", "gpu", "psu", "m2a" })
                {
                    if (pc.Has(slot) || (slot == "m2a" && pc.Has("drive0"))) continue;
                    var spare = w.FromStock(p => PcRules.SlotsFor(p).Contains(slot) && w.FitProblem(pc, slot, p) == null && slot switch
                    {
                        "ramA" => p.Spec.SizeGb >= job.NeedRam, "m2a" => p.Spec.SizeGb >= job.NeedSsd, "psu" => p.Spec.Watts >= w.WattsNeeded(pc) * 1.15, "cooler" => p.Spec.CoolWatts >= w.PartOf(pc, "cpu")!.Spec.Watts * 1.05,
                        "cpu" => (w.PartOf(pc, "psu") is not { } s1 || s1.Spec.Watts >= (w.WattsNeeded(pc) + p.Spec.Watts) * 1.15) && (w.PartOf(pc, "cooler") is not { } s2 || s2.Spec.CoolWatts >= p.Spec.Watts * 1.05),
                        "gpu" => w.PartOf(pc, "psu") is not { } supply || supply.Spec.Watts >= (w.WattsNeeded(pc) + p.Spec.Watts) * 1.15, _ => true,
                    }, p => slot is "cpu" or "gpu" ? p.Spec.Perf : -w.PriceOf(p.Id).N);
                    if (spare != null) return Get(pc, spare) is var t and > 0 ? t : 5;
                    _later[job.Id] = w.S.Day;
                    Do(Op.ShelvePc, pc.Id);
                    return 20;
                }
            if (plan is { U: { } wanted }) { int t = Get(pc, wanted); return t > 0 ? t : 5; }
            if (job.Kind == "repair" && w.DeadCategory(job) is var dead and not "" && !pc.Has(dead))
            {
                if (Spare(pc, job, dead) is { } spare) return Get(pc, spare) is var t and > 0 ? t : 5;
                Do(Op.ShelvePc, pc.Id);
                return 20;
            }
            foreach (var p in pc.Parts) if (PcRules.NeedsScrews(p.Slot) && !p.Screwed) { if (Open()) return 8; Do(Op.Screw, pc.Id, s: p.Slot); return 7; }
            foreach (string c in w.CablesNeeded(pc)) if (!pc.Cables.Contains(c)) { if (Open()) return 8; Do(Op.Cable, pc.Id, s: c); return 6; }
            if (!pc.PanelOn) { Do(Op.Panel, pc.Id); return 8; }
            if (pc.Os != "ok" || !pc.Tested)
            {
                if (!pc.Linked && !w.Laptop(pc)) { Do(Op.Link, pc.Id); return 13; }
                if (!pc.On) { Do(Op.Power, pc.Id); return 15; }
                if (!w.Simulate(pc).Picture) { Stuck = $"{job.Kind} {job.Fault}/{job.FaultSlot}: {pc.Screen} parts {string.Join(" ", pc.Parts.Select(p => p.Slot + (p.Loose ? "(loose)" : "") + (w.U(p.Unit).Defect != Defect.None ? "(" + w.U(p.Unit).Defect + ")" : "")))} cables {string.Join(",", pc.Cables)}"; Do(Op.ShelvePc, pc.Id); job.Status = "cancelled"; return 30; }
                Do(pc.Os == "virus" ? Op.CleanOs : pc.Os != "ok" ? Op.InstallOs : Op.StressTest, pc.Id);
                return 10;
            }
            if (pc.On) { Do(Op.Power, pc.Id); return 8; }
            if (w.Check(me, new Cmd(Op.FinishJob, pc.Id)) is { } full && full.Is("jobs.there-is-no-free-place")) return 0;
            if (w.Check(me, new Cmd(Op.FinishJob, pc.Id)) is { } not) { Stuck = not.ToString(); _later[job.Id] = w.S.Day; Do(Op.ShelvePc, pc.Id); return 30; }
            Do(Op.FinishJob, pc.Id);
            return 15;
        }

        private Unit? Spare(Pc pc, PcJob job, string slot)
        {
            foreach (int id in w.TrayOf(pc.Bench)) if (PcRules.SlotsFor(w.Data.P(w.U(id).Product)).Contains(slot)) return w.U(id);
            return w.PlanRepairFor(job, pc, slot);
        }
    }
}
