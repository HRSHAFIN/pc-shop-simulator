namespace PCShop.Sim;

// The workshop: repairs, upgrades, builds, returns.
public sealed partial class World
{
    public const int BuildLevel = 2;
    private readonly Dictionary<int, List<int>> _trays = [];

    /// <summary>Loose parts lying on a bench.</summary>
    public List<int> TrayOf(int bench)
    {
        if (_trays.TryGetValue(bench, out var t)) return t;
        t = [];
        foreach (var u in S.Units) if (u.At == Place.Tray && u.AtId == bench) t.Add(u.Id);
        return _trays[bench] = t;
    }

    public Pc? PcOn(int bench) { foreach (var p in S.Pcs) if (p.Bench == bench) return p; return null; }

    /// <summary>First free place on any job shelf: shelf id and slot.</summary>
    public (int Shelf, int Slot)? FreeJobSlot()
    {
        foreach (var f in S.Furniture)
        {
            if (Data.F(f.Def).Kind != "jobs") continue;
            for (int i = 0; i < 6; i++) { int slot = i; if (!S.Pcs.Exists(p => p.Shelf == f.Id && p.Slot == slot)) return (f.Id, i); }
        }
        return null;
    }

    // ---- visitors with business at the counter

    /// <summary>Sends someone who has business at the counter, if anyone does. Returns true when a visitor was sent.</summary>
    private bool ServiceVisitor()
    {
        if (ContractVisitor()) return true;
        // Finished jobs first.
        foreach (var j in S.Jobs)
        {
            if (j.Status != "done" || j.Coming || (j.DoneDay == S.Day && Minute < j.DoneMinute + 20)) continue;
            j.Coming = true;
            var c = Make(Archetypes[1]);
            c.Name = j.Customer; c.Look = j.Look; c.Female = j.Female; c.Type = CustomerType.Visitor; c.Visit = "collect"; c.JobId = j.Id;
            Spawn(c);
            return true;
        }
        foreach (var o in S.WebOrders)
        {
            if (o.Status != "packed" || o.Method != "pickup" || S.Customers.Exists(x => x.OrderId == o.Id)) continue;
            var c = Make(Archetypes[0]);
            c.Name = o.Name; c.Type = CustomerType.Visitor; c.Visit = "pickup"; c.OrderId = o.Id;
            Spawn(c);
            return true;
        }
        foreach (var s in S.SoldLog)
        {
            if (s.ReturnDay == 0 || s.ReturnDay > S.Day || s.Customer == "") continue;
            s.ReturnDay = 0;
            var c = Make(Archetypes[0]);
            c.Name = s.Customer; c.Look = s.Look; c.Female = s.Female; c.Type = CustomerType.Visitor; c.Visit = "return"; c.UnitId = s.Unit; c.Offer = s.Price;
            c.Wants.Add(new Want { Category = Data.P(s.Product).Category, Brand = s.Product, Why = s.Why });
            Spawn(c);
            return true;
        }
        if (S.Day == 1 && Minute < 11 * 60) return false;
        if (S.Level >= TradeLevel && !S.Customers.Exists(c => c.Visit == "sell") && _rLife.Chance(0.055)) { OfferTrade(); return true; }
        int open = S.Jobs.Count(j => j.Status == "open"), waiting = S.Customers.Count(c => c.Visit is "repair" or "build");
        if (open + waiting >= 3 + S.Level || waiting > 0) return false;
        if (S.Level >= BuildLevel && _rJobs.Chance(0.30)) { OfferBuild(); return true; }
        if (_rJobs.Chance(0.50)) { OfferRepair(); return true; }
        return false;
    }

    private void Offer(PcJob job, string visit)
    {
        var c = Make(Archetypes[_rJobs.Range(0, 4)]);
        c.Type = CustomerType.Visitor;
        c.Visit = visit;
        job.Customer = c.Name; job.Look = c.Look; job.Female = c.Female;
        job.Status = "offered";
        c.JobId = job.Id;
        S.Jobs.Add(job);
        Spawn(c);
    }

    private ProductDef? RandomPart(Func<ProductDef, bool> ok, int maxLevel)
    {
        var pool = Data.Products.Where(p => Around(p, maxLevel) && ok(p)).ToList();
        return pool.Count == 0 ? null : _rJobs.Pick(pool);
    }

    /// <summary>A complete, working, somewhat used PC belonging to a customer.</summary>
    private Pc UsedPc(int job)
    {
        int lvl = Math.Max(2, S.Level);
        for (int tries = 0; ; tries++)
        {
            var parts = PickUsed(tries < 40 ? lvl : 2);
            if (parts == null) continue;
            var pc = new Pc { Id = NewId(), Job = job, Name = T("jobs.customers-pc"), PanelOn = true, Os = "ok", Paste = 1, Dust = _rJobs.Between(0.05, 0.35) };
            S.Pcs.Add(pc);
            Equip(pc, parts);
            if (Simulate(pc).Stable) return pc;
            RemovePc(pc);
        }
    }

    /// <summary>Puts a customer's own parts into a machine, screwed in and connected.</summary>
    private void Equip(Pc pc, List<(string Slot, ProductDef P)> parts)
    {
        foreach (var (slot, p) in parts)
        {
            var u = NewUnit(p.Id, Taka.Zero, "customer");
            u.Condition = Condition.Used;
            u.At = Place.Pc; u.AtId = pc.Id;
            pc.Parts.Add(new PcPart { Slot = slot, Unit = u.Id, Screwed = PcRules.NeedsScrews(slot) });
        }
        pc.Cables.AddRange(CablesNeeded(pc));
    }

    /// <summary>A matching set of parts, or null when this draw does not work out.</summary>
    private List<(string Slot, ProductDef P)>? PickUsed(int lvl)
    {
        var board = RandomPart(p => p.Category == "motherboard" && p.Spec.Form != "ITX", lvl);
        var box = board == null ? null : RandomPart(p => p.Category == "case" && p.Spec.Forms.Contains(board.Spec.Form), lvl);
        var cpu = board == null ? null : RandomPart(p => p.Category == "cpu" && p.Spec.Socket == board.Spec.Socket && p.Spec.Watts <= board.Spec.MaxCpuWatts, lvl);
        if (board == null || box == null || cpu == null) return null;
        var gpu = _rJobs.Chance(0.75) || !cpu.Spec.Igpu ? RandomPart(p => p.Category == "gpu" && p.Spec.LengthMm <= box.Spec.GpuMaxMm, lvl) : null;
        var cooler = RandomPart(p => p.Category == "cooler" && p.Spec.Kind == "Air" && p.Spec.HeightMm <= box.Spec.CoolerMaxMm && p.Spec.CoolWatts >= cpu.Spec.Watts * 1.2, 10);
        var ram = RandomPart(p => p.Category == "ram" && p.Spec.Mem == board.Spec.Mem && p.Spec.SizeGb <= 16, lvl) ?? RandomPart(p => p.Category == "ram" && p.Spec.Mem == board.Spec.Mem, 10);
        var psu = Data.Products.Where(p => p.Category == "psu" && p.Spec.Watts >= (45 + cpu.Spec.Watts + (gpu?.Spec.Watts ?? 0)) * 1.25).MinBy(p => p.Spec.Watts);
        bool m2 = _rJobs.Chance(0.7);
        var ssd = m2 ? RandomPart(p => p.Category == "ssd" && p.Spec.Kind == "M2" && p.Spec.SizeGb <= 1000, lvl) : RandomPart(p => p.Category == "ssd" && p.Spec.Kind == "SATA", lvl);
        var hdd = _rJobs.Chance(0.35) ? RandomPart(p => p.Category == "hdd", lvl) : null;
        if (cooler == null || ram == null || psu == null || ssd == null || (gpu == null && !cpu.Spec.Igpu)) return null;
        var list = new List<(string, ProductDef)> { ("case", box), ("motherboard", board), ("cpu", cpu), ("cooler", cooler), ("ramA", ram) };
        if (gpu != null) list.Add(("gpu", gpu));
        list.Add(("psu", psu));
        list.Add((m2 ? "m2a" : "drive0", ssd));
        if (hdd != null) list.Add(("drive1", hdd));
        return list;
    }

    private void OfferRepair()
    {
        if (S.Level >= LaptopLevel && _rJobs.Chance(0.34)) { OfferLaptop(); return; }
        var job = new PcJob { Id = NewId(), Kind = "repair", Day = S.Day, DueDay = S.Day + _rJobs.Range(1, 4), Labour = Economy.Labour.Repair };
        var pc = UsedPc(job.Id);
        job.Pc = pc.Id;
        if (S.Level >= 2 && _rJobs.Chance(0.25) && MakeUpgrade(job, pc)) { Offer(job, "repair"); return; }
        job.Kind = "repair"; job.Labour = Economy.Labour.Repair; job.NeedRam = job.NeedSsd = job.NeedScore = 0;
        Break(job, pc);
        Offer(job, "repair");
    }

    /// <summary>For tests and trials: an accepted repair of a PC with a certain fault, waiting on the job shelf.</summary>
    public Pc BringPc(string fault)
    {
        var job = new PcJob { Id = NewId(), Kind = "repair", Day = S.Day, DueDay = S.Day + 2, Labour = Economy.Labour.Repair, Customer = "Mina Weber", Female = true, Status = "open" };
        var pc = UsedPc(job.Id);
        job.Pc = pc.Id;
        Break(job, pc, fault);
        S.Jobs.Add(job);
        (pc.Shelf, pc.Slot) = FreeJobSlot()!.Value;
        pc.Name = NameFor(job, pc);
        Say("job", job.Id);
        return pc;
    }

    private bool MakeUpgrade(PcJob job, Pc pc)
    {
        job.Kind = "upgrade";
        job.Labour = Economy.Labour.Upgrade;
        switch (_rJobs.Range(0, 3))
        {
            case 0:
                int now = RamOf(pc), want = now < 16 ? 16 : now < 32 ? 32 : 64;
                if (!Data.Products.Any(p => p.Category == "ram" && p.Spec.Mem == PartOf(pc, "motherboard")!.Spec.Mem && p.Spec.SizeGb >= want && Around(p, S.Level))) return false;
                job.NeedRam = want;
                job.Title = T("jobs.upgrade-to-gb-of-memory", want);
                job.Story = T("jobs.it-gets-slow-when-i", want);
                break;
            case 1:
                int size = StorageOf(pc) < 1000 ? 1000 : 2000 + StorageOf(pc) / 1000 * 1000;
                if (size > 4000 || (size > 1000 && S.Level < 3)) return false;
                job.NeedSsd = size;
                job.Title = T("jobs.upgrade-to-of-storage", SizeText(size));
                job.Story = T("jobs.my-drive-is-always-full", SizeText(size));
                break;
            default:
                int score = Simulate(pc).Score;
                var box = PartOf(pc, "case")!;
                var better = Data.Products.Where(p => p.Category == "gpu" && Around(p, S.Level) && p.Spec.LengthMm <= box.Spec.GpuMaxMm && p.Spec.Perf > (PartOf(pc, "gpu")?.Spec.Perf ?? 10) * 1.3).MinBy(p => p.Spec.Perf);
                if (better == null || score == 0) return false;
                double old = PartOf(pc, "gpu")?.Spec.Perf ?? 14;
                job.NeedScore = (int)(score * Det.Pow(better.Spec.Perf / old, 0.62) * 0.95 / 100) * 100;
                job.Title = T("jobs.faster-graphics");
                job.Story = T("jobs.new-games-stutter-id-like", job.NeedScore);
                break;
        }
        job.Budget = Economy.Budgets.Upgrade.At(S.Level);
        job.Fault = "none";
        return true;
    }

    private static readonly string[] Faults = ["deadpsu", "deadram", "looseram", "deadgpu", "loosegpu", "dust", "paste", "deaddrive", "corrupt", "virus", "cable-eps", "cable-gpu", "cable-drive", "deadcooler", "fanplug"];

    /// <summary>Breaks one real thing. What the customer notices follows from it.</summary>
    private void Break(PcJob job, Pc pc, string wanted = "")
    {
        for (int tries = 0; tries < 30; tries++)
        {
            string f = wanted != "" ? wanted : _rJobs.Pick(Faults);
            string drive = pc.Parts.Find(p => p.Slot == "m2a" || p.Slot == "drive0")?.Slot ?? "";
            string? slot = f switch
            {
                "deadpsu" => "psu", "deadram" or "looseram" => "ramA", "deadgpu" or "loosegpu" => pc.Has("gpu") ? "gpu" : null, "cable-gpu" => pc.Cables.Contains("gpu") ? "gpu" : null, "deaddrive" => drive == "" ? null : drive,
                "cable-drive" => drive == "drive0" ? drive : null, "deadcooler" or "paste" or "fanplug" => "cooler", _ => "",
            };
            if (slot == null || (slot != "" && !pc.Has(slot))) continue;
            switch (f)
            {
                case "deadpsu" or "deadram" or "deadgpu" or "deaddrive" or "deadcooler": U(pc.Part(slot)!.Unit).Defect = Defect.Dead; break;
                case "looseram" or "loosegpu": pc.Part(slot)!.Loose = true; break;
                case "dust": pc.Dust = 1; pc.PasteOld = true; break;
                case "paste": pc.PasteOld = true; pc.Paste = 0.2; pc.Dust = 0.5; break;
                case "corrupt": pc.Os = "corrupt"; break;
                case "virus": pc.Os = "virus"; break;
                case "cable-eps": pc.Cables.Remove("eps"); break;
                case "cable-gpu": pc.Cables.Remove("gpu"); break;
                case "cable-drive": pc.Cables.Remove(slot); break;
                case "fanplug": pc.Cables.Remove("cpufan"); break;
            }
            if (f is "deadpsu" or "deadram" or "deadgpu" or "deaddrive") { if (f == "deaddrive") pc.Os = "none"; }
            var r = Simulate(pc);
            if (r.Boots && r.Stable) { Mend(pc); continue; }
            job.Fault = f;
            job.FaultSlot = slot;
            if (slot != "" && pc.Part(slot) is { } broken) job.OldPart = U(broken.Unit).Product;
            job.Title = !r.Lights ? T("jobs.pc-is-dead") : !r.Picture ? (r.Code == "A0" ? T("jobs.switches-itself-off") : T("jobs.no-picture")) : !r.Boots ? T("jobs.does-not-start-up") : pc.Os == "virus" ? T("jobs.slow-and-full-of-pop") : T("jobs.hot-and-noisy");
            job.Story = !r.Lights ? T("jobs.yesterday-it-worked-now-i")
                : r.Code == "A0" ? T("jobs.it-starts-for-a-few")
                : !r.Picture ? T("jobs.the-fans-are-spinning-but")
                : !r.Boots ? T("common.it-turns-on-but-it")
                : pc.Os == "virus" ? T("jobs.my-nephew-installed-something-now")
                : T("jobs.it-has-become-really-loud");
            job.Labour = LabourFor(f);
            job.Budget = Economy.Budgets.Repair.At(S.Level);
            return;
        }
        pc.Os = "corrupt";
        job.Fault = "corrupt"; job.Title = T("jobs.does-not-start-up"); job.Story = T("common.it-turns-on-but-it"); job.Labour = LabourFor("corrupt"); job.Budget = Economy.Budgets.Repair.At(S.Level);
    }

    /// <summary>What the work on a fault costs the customer, parts not included.</summary>
    private Taka LabourFor(string fault) => fault switch { "virus" or "corrupt" => Economy.Labour.Software, "dust" or "paste" => Economy.Labour.Cleaning, _ when fault.StartsWith("dead") => Economy.Labour.Replace, _ => Economy.Labour.Plug };

    /// <summary>What a machine on the bench is called: "Mina's PC".</summary>
    private Msg NameFor(PcJob job, Pc pc) => Laptop(pc) ? T("jobs.s-laptop", FirstName(job.Customer)) : T("jobs.s-pc", FirstName(job.Customer));

    private void Mend(Pc pc)
    {
        foreach (var p in pc.Parts) { p.Loose = false; U(p.Unit).Defect = Defect.None; }
        pc.PasteOld = false; pc.Paste = 1; pc.Dust = 0.15; pc.Os = "ok";
        foreach (string c in CablesNeeded(pc)) if (!pc.Cables.Contains(c)) pc.Cables.Add(c);
    }

    public static Msg FaultText(string fault) => fault switch
    {
        "deadpsu" => T("jobs.the-power-supply-had-failed"), "deadram" => T("jobs.the-memory-was-defective"), "looseram" => T("jobs.the-memory-was-not-pushed"), "deadgpu" => T("jobs.the-graphics-card-had-failed"), "loosegpu" => T("jobs.the-graphics-card-had-come"),
        "dust" => T("jobs.it-was-choked-with-dust"), "paste" => T("jobs.the-thermal-paste-had-dried"), "deaddrive" => T("jobs.the-drive-had-failed"), "corrupt" => T("jobs.the-operating-system-was-damaged"), "virus" => T("jobs.it-was-infected-with-malware"),
        "cable-eps" => T("jobs.the-processor-power-plug-was"), "cable-gpu" => T("jobs.the-graphics-card-had-no"), "cable-drive" => T("jobs.the-drive-cable-had-come"), "deadcooler" => T("jobs.the-coolers-fan-had-failed"), "fanplug" => T("jobs.the-fan-was-not-plugged"),
        "deadbattery" => T("jobs.the-battery-was-worn-out"), "deaddisplay" => T("jobs.the-screen-was-cracked"), "deadkeyboard" => T("jobs.the-keyboard-was-ruined-by"), "cable-screen" => T("jobs.the-screen-cable-had-come"), _ => default,
    };

    private void OfferBuild()
    {
        var job = new PcJob { Id = NewId(), Kind = "build", Day = S.Day, DueDay = S.Day + _rJobs.Range(3, 6), Labour = Economy.Labour.Build };
        // Work backwards from parts that are really available, so every order can be fulfilled.
        var gpus = Data.Products.Where(p => p.Category == "gpu" && Around(p, S.Level)).OrderBy(p => p.Spec.Perf).ToList();
        var gpu = gpus[_rJobs.Range(0, gpus.Count)];
        var cpus = Data.Products.Where(p => p.Category == "cpu" && Around(p, S.Level) && p.Spec.Mem == "DDR5").OrderBy(p => Math.Abs(p.Spec.Perf - gpu.Spec.Perf)).ToList();
        var cpu = cpus[_rJobs.Range(0, Math.Min(2, cpus.Count))];
        int ram = gpu.Spec.Perf > 100 && S.Level >= 2 ? 32 : 16, ssd = gpu.Spec.Perf > 110 && S.Level >= 3 ? 2000 : gpu.Spec.Perf > 60 ? 1000 : 500;
        double g = gpu.Spec.Perf, c = cpu.Spec.Perf, r = Math.Min(1.06, 0.62 + 0.055 * Math.Sqrt(ram * 2));
        job.NeedScore = (int)(Det.Pow(g, 0.62) * Det.Pow(c, 0.38) * 50 * r * 0.94 / 100) * 100;
        job.NeedRam = ram; job.NeedSsd = ssd;
        if (S.Level >= 2 && _rJobs.Chance(0.25)) job.NeedColor = _rJobs.Chance(0.6) ? "white" : "black";
        Taka Cheapest(string cat, Func<ProductDef, bool> ok) => Data.Products.Where(p => p.Category == cat && ok(p) && Around(p, S.Level)).Select(p => _market[p.Id].Price).DefaultIfEmpty(new Taka(11_000)).Min();
        int watts = (int)((45 + gpu.Spec.Watts + cpu.Spec.Watts) * 1.2);
        var parts = _market[gpu.Id].Price + _market[cpu.Id].Price + Cheapest("motherboard", p => p.Spec.Socket == cpu.Spec.Socket) + Cheapest("ram", p => p.Spec.Mem == "DDR5" && p.Spec.SizeGb >= ram) + Cheapest("ssd", p => p.Spec.SizeGb >= ssd)
            + Cheapest("psu", p => p.Spec.Watts >= watts) + Cheapest("case", p => p.Spec.GpuMaxMm >= gpu.Spec.LengthMm) + Cheapest("cooler", p => p.Spec.CoolWatts >= cpu.Spec.Watts * 1.1);
        job.Budget = (parts * _rJobs.Between(1.12, 1.35) + job.Labour).Down(1_000);
        Msg use = gpu.Spec.Perf switch { < 60 => T("jobs.everyday-things-and-a-little"), < 90 => T("jobs.gaming-in-the-evening"), < 130 => T("jobs.new-games-at-high-settings"), _ => T("jobs.gaming-without-compromises") };
        job.Title = T("jobs.custom-pc-points", job.NeedScore);
        job.Story = T("jobs.id-like-a-pc-for", use, job.NeedScore, ram, SizeText(ssd), job.NeedColor != "" ? T("jobs.in-a-case", T($"colour.{job.NeedColor}")) : "", job.Budget);
        job.Fault = "none";
        Offer(job, "build");
    }

    private Customer? Visitor(int id, string visit, out Msg? bad)
    {
        var c = CustomerById(id);
        bad = c == null || c.Visit != visit ? T("common.they-have-left") : c.Doing != Doing.AtService ? T("jobs.they-are-still-waiting-in") : null;
        return c;
    }

    private void Served(Customer c, double service)
    {
        c.Service = service;
        LeaveTill(c);
        GoHome(c, "");
    }

    private Msg? AcceptJob(in Cmd c, bool apply)
    {
        var k = CustomerById(c.A);
        if (k == null || k.Visit is not ("repair" or "build")) return T("common.they-have-left");
        if (k.Doing != Doing.AtService) return T("jobs.they-are-still-waiting-in");
        var job = JobById(k.JobId)!;
        var slot = FreeJobSlot();
        if (job.Pc != 0 && slot == null) return T("jobs.there-is-no-free-place");
        if (!apply) return null;
        job.Status = "open";
        job.Day = S.Day;
        if (PcById(job.Pc) is { } pc) { pc.Shelf = slot!.Value.Shelf; pc.Slot = slot.Value.Slot; pc.Name = NameFor(job, pc); }
        else { job.Deposit = DepositFor(job); EarnTaxed(job.Deposit, "services", T("jobs.deposit", job.Customer)); }
        k.JobId = 0;
        k.Bought = true;
        Speak(k, T("jobs.thank-you-call-me-when"));
        Say("job", job.Id);
        Count("accepted");
        Served(k, 0.95);
        return null;
    }

    private Msg? DeclineJob(in Cmd c, bool apply)
    {
        var k = CustomerById(c.A);
        if (k == null || k.Visit is not ("repair" or "build")) return T("common.they-have-left");
        if (!apply) return null;
        DropOffer(k);
        Speak(k, T("jobs.oh-well-ill-ask-somewhere"));
        LeaveTill(k);
        GoHome(k, "");
        return null;
    }

    /// <summary>Removes a job nobody accepted, with the PC the customer brought.</summary>
    private void DropOffer(Customer k)
    {
        if (JobById(k.JobId) is not { } job || k.Visit is not ("repair" or "build")) return;
        if (PcById(job.Pc) is { } pc) RemovePc(pc);
        S.Jobs.Remove(job);
        k.JobId = 0;
    }

    private void RemovePc(Pc pc)
    {
        foreach (var p in pc.Parts) if (_units.TryGetValue(p.Unit, out var u)) { u.At = Place.Gone; S.Units.Remove(u); _units.Remove(u.Id); }
        S.Pcs.Remove(pc);
        StockVersion++;
    }

    /// <summary>What a customer pays ahead when a new PC is ordered.</summary>
    public static Taka DepositFor(PcJob job) => (job.Budget / 5).Down(500);

    /// <summary>A customer wants to return something. A customer, B: 1 refund, 2 replace, 3 refuse.</summary>
    private Msg? ReturnChoice(in Cmd c, bool apply)
    {
        var k = Visitor(c.A, "return", out Msg? bad);
        if (k == null || bad != null) return bad;
        string product = k.Wants[0].Brand;
        var p = Data.P(product);
        var (faulty, covered, pays, sold) = ReturnCase(k);
        Unit? fresh = null;
        if (c.B == 2)
        {
            foreach (var u in S.Units) if (u.Product == product && !u.Used && u.Reserved == 0 && u.At is Place.Lane or Place.Carton) { fresh = u; break; }
            if (fresh == null) return T("jobs.no-other-in-stock", p.Model);
        }
        if (c.B is < 1 or > 3) return T("common.choose-what-to-do");
        if (!apply) return null;
        if (c.B == 1) { Pay(k.Offer, "refunds", T("jobs.refund", p.Name)); S.TaxDue -= TaxIn(k.Offer); }
        if (c.B == 2) { S.Today.CostOfGoods += fresh!.Cost; Discard(fresh); }
        if (c.B != 3)
        {
            if (pays > Taka.Zero) Earn(pays, "claims", T("jobs.supplier-claim", p.Name));
            if (!faulty)
            {
                // It has been opened, so it is worth less from now on.
                var u = NewUnit(product, (sold?.Cost ?? _market[product].Price * 0.9) * 0.9, "return");
                u.Condition = sold is { Condition: not Condition.New } ? sold.Condition : Condition.Opened;
                PutAwaySomewhere(u);
            }
            k.Bought = true;
            Speak(k, covered || !faulty ? T("jobs.thank-you-that-was-easy") : T("jobs.you-did-not-have-to"));
            if (faulty && !covered) AddReview(k.Name, 96, T("jobs.helped-after-the-warranty", T($"category.{p.Category}.bare")), false);
            AddXp(4);
            Served(k, 1);
            return null;
        }
        if (faulty && covered) AddReview(k.Name, 8, T("jobs.sold-me-a-broken-and", T($"category.{p.Category}.bare")), false);
        Speak(k, !faulty ? T("jobs.i-had-to-try") : covered ? T("jobs.this-is-outrageous") : T("jobs.the-warranty-is-over"));
        k.Visit = "returned"; // they had their answer
        Served(k, !faulty ? 0.3 : covered ? 0.1 : 0.45);
        return null;
    }

    /// <summary>What a return is about: whether the item is broken, whether its warranty still runs, and what the supplier then pays the shop. For the dialog at the counter, too.</summary>
    public (bool Faulty, bool Covered, Taka SupplierPays, Sold? Sale) ReturnCase(Customer k)
    {
        var sold = S.SoldLog.Find(s => s.Unit == k.UnitId);
        bool faulty = Faulty(k.Wants.Count > 0 ? k.Wants[0].Why : ""), covered = sold == null || S.Day <= sold.Until;
        var from = Array.Find(Suppliers, s => s.Id == sold?.Supplier);
        return (faulty, covered, faulty && covered && from != null ? (sold!.Cost * from.Pays).To(10) : Taka.Zero, sold);
    }

    /// <summary>Whether something that is brought back is broken. Otherwise it only did not suit.</summary>
    public static bool Faulty(string why) => why is "dead" or "crash" or "scratch";

    /// <summary>Gives a finished PC or a web order to the customer who came for it.</summary>
    private Msg? HandOver(in Cmd c, bool apply)
    {
        var k = CustomerById(c.A);
        if (k == null || k.Visit is not ("collect" or "pickup" or "order")) return T("common.they-have-left");
        if (k.Doing != Doing.AtService) return T("jobs.they-are-still-waiting-in");
        var company = k.Visit == "order" ? ContractById(k.OrderId) : null;
        if (company != null && OrderProblem(company) is { } missing) return missing;
        if (!apply) return null;
        if (company != null) Collect(k, company);
        else if (k.Visit == "pickup")
        {
            var o = WebById(k.OrderId);
            if (o != null)
            {
                foreach (int id in o.Units.ToArray()) BookSale(U(id), o.Lines.Find(l => l.Product == U(id).Product)!.Cost, null, "online");
                o.Status = "delivered";
                Count("shipped");
            }
            Say("sale", k.Till, k.Id, 0, 0, "", o?.Total ?? default);
        }
        else if (JobById(k.JobId) is { } job)
        {
            var price = JobPrice(job);
            EarnTaxed(price - job.Deposit, "services", job.Title);
            Say("sale", k.Till, k.Id, 0, 0, "", price - job.Deposit);
            job.Status = "collected";
            S.Today.Jobs++;
            Count("jobs");
            Count(job.Kind == "build" ? "builds" : "repairs");
            AddXp(job.Kind == "build" ? 45 : 22);
            int late = Math.Max(0, S.Day - job.DueDay);
            var pc = PcById(job.Pc);
            var r = pc == null ? default : Simulate(pc);
            // Problems nobody noticed show up at home.
            double q = r.Stable ? 0.9 + (pc!.Tested ? 0.1 : 0) : 0.2;
            k.Quality = q; k.Fit = r.Stable ? 1 : 0.3; k.PriceFeel = price > job.Budget * 0.97 ? 0.6 : 0.9; k.Wait = Math.Min(k.Wait, 1 - late * 0.3);
            if (!r.Stable) { Note(T("jobs.they-are-not-happy-with", job.Customer, r.Text), "bad"); AddReview(job.Customer, 18, T("jobs.paid-for-it-and-at", r.Text), false); }
            if (pc != null) RemovePc(pc);
        }
        k.Bought = true;
        Speak(k, company != null ? _rJobs.Pick([T("jobs.perfect-all-there-thank-you"), T("jobs.great-my-colleagues-are-waiting")]) : k.Visit == "pickup" ? _rJobs.Pick([T("common.great-thank-you"), T("jobs.that-was-quick-thanks")]) : _rJobs.Pick([T("common.great-thank-you"), T("jobs.wonderful-as-good-as-new"), T("jobs.thanks-see-you")]));
        Served(k, 1);
        return null;
    }

    public Taka JobPrice(PcJob job)
    {
        var price = job.Labour + job.Parts;
        int late = Math.Max(0, S.Day - job.DueDay);
        if (late > 0) price *= Math.Max(0.50, 1 - 0.15 * late);
        return job.Kind == "build" ? Taka.Min(price, job.Budget) : Taka.Min(price, job.Budget + job.Labour);
    }

    // ---- moving PCs

    private Msg? StartJob(in Cmd c, bool apply)
    {
        if (JobById(c.A) is not { Status: "open", Kind: "build" } job) return T("jobs.this-is-not-an-open");
        if (job.Pc != 0) return T("jobs.this-build-has-already-been");
        if (FurnitureById(c.B) is not { } f || Data.F(f.Def).Kind != "bench") return T("jobs.you-need-a-workbench");
        if (PcOn(c.B) != null) return T("jobs.there-is-already-a-pc");
        if (!apply) return null;
        var pc = new Pc { Id = NewId(), Job = job.Id, Name = T("jobs.s-new-pc", FirstName(job.Customer)), Bench = c.B };
        S.Pcs.Add(pc);
        job.Pc = pc.Id;
        Say("pcmoved", pc.Id);
        return null;
    }

    /// <summary>Moves a PC from the shelf to a bench. A PC, B bench.</summary>
    private Msg? BenchPc(int actor, in Cmd c, bool apply)
    {
        if (PcById(c.A) is not { } pc) return T("jobs.that-pc-is-gone");
        if (FurnitureById(c.B) is not { } f || Data.F(f.Def).Kind != "bench") return T("jobs.you-need-a-workbench");
        if (PcOn(c.B) != null) return T("jobs.there-is-already-a-pc");
        if (JobById(pc.Job) is { Status: "done" }) return T("jobs.this-job-is-finished-and");
        if (!apply) return null;
        pc.Bench = c.B; pc.Shelf = 0; pc.Slot = 0;
        Say("pcmoved", pc.Id, actor);
        return null;
    }

    private Msg? ShelvePc(in Cmd c, bool apply)
    {
        if (PcById(c.A) is not { } pc || pc.Bench == 0) return T("jobs.that-pc-is-not-on");
        if (pc.Busy != "") return T("jobs.wait-until-it-has-finished");
        if (FreeJobSlot() is not { } s) return T("jobs.there-is-no-free-place");
        if (!apply) return null;
        pc.On = pc.Linked = false;
        pc.Bench = 0; pc.Shelf = s.Shelf; pc.Slot = s.Slot;
        Say("pcmoved", pc.Id);
        return null;
    }

    private Msg? TrayPut(int actor, in Cmd c, bool apply)
    {
        var h = HandOf(actor);
        if (h.Units.Count == 0) return T("common.your-hands-are-empty");
        if (FurnitureById(c.A) is not { } f || Data.F(f.Def).Kind != "bench") return T("jobs.you-need-a-workbench");
        if (TrayOf(c.A).Count >= 16) return T("jobs.the-bench-is-full");
        if (!apply) return null;
        Move(U(h.Units[^1]), Place.Tray, c.A);
        Say("tray", c.A);
        return null;
    }

    /// <summary>Takes a part from the bench. A bench, B unit, C 1: throw it away (old customer parts).</summary>
    private Msg? TrayTake(int actor, in Cmd c, bool apply)
    {
        if (!TrayOf(c.A).Contains(c.B)) return T("jobs.that-part-is-gone");
        if (c.C == 1)
        {
            var u = U(c.B);
            // A customer's good part may only go when something else has taken its place.
            if (u.Supplier == "customer" && u.Defect == Defect.None && PcOn(c.A) is { } pc && !PcRules.SlotsFor(Data.P(u.Product)).Any(pc.Has)) return T("jobs.this-part-works-and-belongs");
            if (!apply) return null;
            var scrap = u.Defect == Defect.Dead ? Economy.Scrap : (_market[u.Product].Price * 0.22).To(10);
            if (u.Supplier == "customer" || u.Used || u.Defect == Defect.Dead) Earn(scrap, "scrap", T("jobs.recycled", Data.P(u.Product).Model));
            Discard(u);
            Say("bin", c.B, actor);
            return null;
        }
        var h = HandOf(actor);
        if (h.Carton != 0) return T("common.put-the-carton-down-first");
        if (!CanCarry(actor, h, Data.P(U(c.B).Product))) return T("common.you-cannot-carry-more");
        if (U(c.B).Supplier == "customer") return T("jobs.that-is-an-old-customer");
        if (apply) Move(U(c.B), Place.Hand, actor);
        return null;
    }

    // ---- working on a PC

    private Pc? Work(int id, bool needOpen, out Msg? bad)
    {
        var pc = PcById(id);
        bad = pc == null ? T("jobs.that-pc-is-gone") : pc.Bench == 0 ? T("jobs.put-the-pc-on-a") : pc.Busy != "" ? T("jobs.wait-until-it-has-finished") : needOpen && pc.On ? T("jobs.switch-it-off-first") : needOpen && pc.PanelOn ? Laptop(pc) ? T("jobs.turn-it-over-and-take") : T("jobs.take-the-side-panel-off") : null;
        return pc;
    }

    /// <summary>The same for one place in it: a laptop's screen and keyboard are reached from above, and nobody works inside while the battery is connected.</summary>
    private Pc? WorkAt(int id, string slot, out Msg? bad)
    {
        if (PcById(id) is { } it && Laptop(it) && FromAbove(slot))
        {
            var top = Work(id, false, out bad);
            bad ??= it.On ? T("jobs.switch-it-off-first") : !it.PanelOn ? T("jobs.put-the-cover-back-on") : null;
            return top;
        }
        var pc = Work(id, true, out bad);
        if (bad == null && Laptop(pc!) && slot is "ramA" or "m2a" or "cooler" && pc!.Cables.Contains("batt")) bad = T("jobs.unplug-the-battery-first");
        return pc;
    }

    /// <summary>Installs a part lying on the bench. A PC, B unit, S slot (empty: first that fits).</summary>
    private Msg? Install(in Cmd c, bool apply)
    {
        int unit = c.B;
        var pc = WorkAt(c.A, c.S != "" || !HasUnit(unit) ? c.S : PcRules.SlotsFor(Data.P(U(unit).Product)).FirstOrDefault() ?? "", out Msg? bad);
        if (pc == null || bad != null) return bad;
        if (!TrayOf(pc.Bench).Contains(c.B)) return T("jobs.put-the-part-on-the");
        var u = U(c.B);
        var p = Data.P(u.Product);
        string slot = c.S;
        if (slot == "")
        {
            Msg? why = null;
            foreach (string s in PcRules.SlotsFor(p)) { var no = FitProblem(pc, s, p); if (no == null) { slot = s; break; } why ??= no; if (!pc.Has(s)) why = no; }
            if (slot == "") return why ?? T("jobs.this-is-not-a-pc");
        }
        if (FitProblem(pc, slot, p) is { } problem) return problem;
        if (u.Reserved != 0 && StandIn(u) == null) return T("jobs.this-one-is-set-aside");
        if (!apply) return null;
        if (u.Reserved != 0) { StandIn(u)!.Reserved = u.Reserved; u.Reserved = 0; }
        Move(u, Place.Pc, pc.Id);
        bool screwed = HasTool("driver") && PcRules.NeedsScrews(slot);
        pc.Parts.Add(new PcPart { Slot = slot, Unit = u.Id, Screwed = screwed });
        if (slot == "gpu") pc.Linked = false; // the screen belongs into the graphics card now
        pc.Tested = false;
        if (p.Category is "ssd" or "hdd" && !pc.Parts.Exists(x => x.Unit != u.Id && (x.Slot.StartsWith("m2") || x.Slot.StartsWith("drive")) && U(x.Unit).Defect != Defect.Dead)) pc.Os = "none";
        Say("install", pc.Id, u.Id, 0, 0, slot);
        if (screwed) Say("screw", pc.Id, 1, 0, 0, slot);
        return null;
    }

    private Msg? Uninstall(in Cmd c, bool apply)
    {
        var pc = WorkAt(c.A, c.S, out Msg? bad);
        if (pc == null || bad != null) return bad;
        string slot = c.S;
        if (pc.Part(slot) is not { } part) return T("jobs.nothing-is-installed-there");
        if (slot == "cpu" && pc.Has("cooler")) return T("common.take-the-cooler-off-first");
        if (slot == "motherboard" && pc.Parts.Exists(p => p.Slot is "cpu" or "cooler" or "gpu" || p.Slot.StartsWith("ram") || p.Slot.StartsWith("m2"))) return T("jobs.take-the-parts-off-the");
        if (slot == "case" && Laptop(pc)) return T("jobs.that-is-the-laptop-itself");
        if (slot == "case" && pc.Parts.Count > 1) return T("jobs.the-case-still-has-parts");
        if (part.Screwed && !HasTool("driver")) return T("jobs.undo-the-screws-first");
        string? cable = slot switch { "cooler" => "cpufan", "gpu" => "gpu", "battery" => "batt", _ when slot.StartsWith("drive") || slot.StartsWith("fan") => slot, _ => null };
        if (cable != null && pc.Cables.Contains(cable)) return T("jobs.unplug-it-first", PcRules.CableName(cable));
        if (slot is "motherboard" or "psu" && pc.Cables.Exists(x => x is "atx" or "eps" || (slot == "psu" && x == "gpu"))) return T("jobs.unplug-the-power-cables-first");
        if (TrayOf(pc.Bench).Count >= 16) return T("jobs.the-bench-is-full");
        if (!apply) return null;
        pc.Parts.Remove(part);
        if (part.Screwed) Say("screw", pc.Id, 0, 0, 0, slot);
        if (slot is "psu" or "motherboard" or "gpu") pc.Linked = false; // the leads hang on these parts
        pc.Cables.RemoveAll(x => !CablesNeeded(pc).Contains(x));
        if (slot == "cooler" && pc.Paste > 0) pc.PasteOld = true;
        pc.Tested = false;
        Move(U(part.Unit), Place.Tray, pc.Bench);
        Say("uninstall", pc.Id, part.Unit, 0, 0, slot);
        return null;
    }

    private Msg? ScrewPart(in Cmd c, bool apply)
    {
        var pc = Work(c.A, true, out Msg? bad);
        if (pc == null || bad != null) return bad;
        if (pc.Part(c.S) is not { } part) return T("jobs.nothing-is-installed-there");
        if (!PcRules.NeedsScrews(c.S)) return T("jobs.this-part-has-no-screws");
        if (!apply) return null;
        part.Screwed = !part.Screwed;
        Say("screw", pc.Id, part.Screwed ? 1 : 0, 0, 0, c.S);
        return null;
    }

    private Msg? CableOp(in Cmd c, bool apply)
    {
        var pc = Work(c.A, true, out Msg? bad);
        if (pc == null || bad != null) return bad;
        bool plugged = pc.Cables.Contains(c.S);
        if (!plugged && !CablesNeeded(pc).Contains(c.S)) return T("jobs.there-is-nothing-to-connect");
        if (!apply) return null;
        if (plugged) pc.Cables.Remove(c.S); else pc.Cables.Add(c.S);
        pc.Tested = false;
        Say("cable", pc.Id, plugged ? 0 : 1, 0, 0, c.S);
        return null;
    }

    /// <summary>Applies thermal paste. A PC, X amount (1 is right).</summary>
    private Msg? PasteOp(in Cmd c, bool apply)
    {
        var pc = Work(c.A, true, out Msg? bad);
        if (pc == null || bad != null) return bad;
        if (!pc.Has("cpu") && !Laptop(pc)) return T("common.install-the-processor-first");
        if (pc.Has("cooler")) return T("common.take-the-cooler-off-first");
        if (pc.PasteOld) return T("jobs.clean-off-the-old-paste");
        if (!apply) return null;
        pc.Paste = Math.Clamp(Math.Round(pc.Paste + c.X, 3), 0, 3);
        Say("paste", pc.Id);
        return null;
    }

    private Msg? CleanPaste(in Cmd c, bool apply)
    {
        var pc = Work(c.A, true, out Msg? bad);
        if (pc == null || bad != null) return bad;
        if (pc.Has("cooler")) return T("common.take-the-cooler-off-first");
        if (pc.Paste <= 0) return T("jobs.there-is-no-paste-to");
        if (!apply) return null;
        pc.Paste = 0; pc.PasteOld = false;
        Say("clean", pc.Id);
        return null;
    }

    private Msg? DustOp(in Cmd c, bool apply)
    {
        var pc = Work(c.A, true, out Msg? bad);
        if (pc == null || bad != null) return bad;
        if (pc.Dust < 0.02) return T("jobs.it-is-already-clean");
        if (!apply) return null;
        pc.Dust = Math.Max(0, pc.Dust - 0.25);
        Say("dust", pc.Id);
        return null;
    }

    private Msg? PanelOp(in Cmd c, bool apply)
    {
        var pc = Work(c.A, false, out Msg? bad);
        if (pc == null || bad != null) return bad;
        if (!pc.Has("case")) return T("jobs.there-is-no-case-yet");
        if (pc.On && Laptop(pc)) return T("jobs.switch-it-off-first");
        if (!apply) return null;
        pc.PanelOn = !pc.PanelOn;
        Say("panel", pc.Id, pc.PanelOn ? 1 : 0);
        return null;
    }

    /// <summary>Plugs the bench's screen, keyboard and power lead into a PC, or pulls them out again.</summary>
    private Msg? LinkOp(in Cmd c, bool apply)
    {
        var pc = Work(c.A, false, out Msg? bad);
        if (pc == null || bad != null) return bad;
        if (Laptop(pc)) return T("jobs.a-laptop-runs-without-any");
        if (pc.On) return T("jobs.switch-it-off-first");
        if (!pc.Linked && (!pc.Has("psu") || !pc.Has("motherboard"))) return T("jobs.it-needs-at-least-a");
        if (!apply) return null;
        pc.Linked = !pc.Linked;
        Say(pc.Linked ? "linked" : "unlinked", pc.Id);
        return null;
    }

    private Msg? PowerOp(in Cmd c, bool apply)
    {
        var pc = Work(c.A, false, out Msg? bad);
        if (pc == null || bad != null) return bad;
        if (pc.On) { if (apply) { pc.On = false; pc.Screen = default; Say("poweroff", pc.Id); } return null; }
        if (S.PowerOut) return NoPower;
        if (Laptop(pc)) { if (!pc.PanelOn) return T("jobs.put-the-bottom-cover-back"); }
        else if (!pc.Has("psu") || !pc.Has("motherboard")) return T("jobs.it-needs-at-least-a");
        else if (!pc.Linked) return T("jobs.connect-the-screen-the-keyboard");
        if (!apply) return null;
        var r = Simulate(pc);
        pc.On = r.Lights && r.Code != "A0";
        pc.Code = r.Code; pc.Screen = r.Text; pc.CpuTemp = r.CpuTemp; pc.GpuTemp = r.GpuTemp;
        Say(r.Lights ? r.Boots ? "poweron" : "powerbad" : "powerdead", pc.Id, 0, 0, 0, r.Text);
        return null;
    }

    private Msg? NeedPicture(in Cmd c, out Pc? pc)
    {
        pc = Work(c.A, false, out Msg? bad);
        if (pc == null || bad != null) return bad;
        if (!pc.On) return T("jobs.switch-it-on-first");
        return Simulate(pc).Picture ? null : T("jobs.there-is-no-picture");
    }

    private void Start(Pc pc, string what, double seconds) { pc.Busy = what; pc.BusyTicks = pc.BusyTotal = (int)(seconds * TicksPerSecond * (HasTool("dock") ? 0.5 : 1)); }

    private Msg? InstallOs(in Cmd c, bool apply)
    {
        if (NeedPicture(c, out var pc) is { } no) return no;
        if (!Drive(pc!)) return T("jobs.there-is-no-working-drive");
        if (!apply) return null;
        Start(pc!, "install", 9);
        Say("busy", pc!.Id);
        return null;
    }

    private Msg? CleanOs(in Cmd c, bool apply)
    {
        if (NeedPicture(c, out var pc) is { } no) return no;
        if (!Simulate(pc!).Boots) return T("jobs.the-system-does-not-start");
        if (!apply) return null;
        Start(pc!, "scan", 6);
        Say("busy", pc!.Id);
        return null;
    }

    private Msg? StressTest(in Cmd c, bool apply)
    {
        if (NeedPicture(c, out var pc) is { } no) return no;
        if (!Simulate(pc!).Boots) return T("jobs.the-system-does-not-start");
        if (!apply) return null;
        Start(pc!, "bench", 7);
        Say("busy", pc!.Id);
        return null;
    }

    private void StepPcs()
    {
        foreach (var pc in S.Pcs)
        {
            if (pc.BusyTicks <= 0 || --pc.BusyTicks > 0) continue;
            string what = pc.Busy;
            pc.Busy = "";
            if (what == "install") { pc.Os = "ok"; pc.Tested = false; }
            if (what == "scan" && pc.Os == "virus") pc.Os = "ok";
            var r = Simulate(pc);
            pc.CpuTemp = r.CpuTemp; pc.GpuTemp = r.GpuTemp; pc.Code = r.Code;
            pc.Screen = r.Text;
            if (what == "bench")
            {
                pc.Tested = true;
                pc.Score = r.Stable ? r.Score : 0;
                pc.Screen = r.Stable ? T("jobs.passed-points-processor-c", r.Score, r.CpuTemp, r.GpuTemp > 0 ? T("jobs.graphics-c", r.GpuTemp) : "") : r.Text;
                if (!r.Stable && !r.Hot) pc.On = false;
            }
            Say("ready", pc.Id, r.Stable ? 1 : 0, 0, 0, pc.Screen);
        }
    }

    private Msg? FinishJob(in Cmd c, bool apply)
    {
        if (PcById(c.A) is not { } pc || JobById(pc.Job) is not { Status: "open" } job) return T("jobs.this-pc-does-not-belong");
        if (pc.Bench == 0) return T("jobs.put-the-pc-on-a");
        if (pc.Busy != "") return T("jobs.wait-until-it-has-finished");
        var left = Unfinished(job, pc);
        if (left.Count > 0) return left[0];
        if (FreeJobSlot() is not { } s) return T("jobs.there-is-no-free-place");
        if (!apply) return null;
        CloseJob(job, pc, s);
        return null;
    }

    private void CloseJob(PcJob job, Pc pc, (int Shelf, int Slot) s)
    {
        job.Parts = Taka.Zero;
        var cost = Taka.Zero;
        foreach (var p in pc.Parts)
        {
            var u = U(p.Unit);
            if (u.Supplier == "customer") continue;
            job.Parts += PriceFor(u);
            cost += u.Cost;
            var cat = Data.P(u.Product).Category;
            S.Today.SoldByProduct[u.Product] = S.Today.SoldByProduct.GetValueOrDefault(u.Product) + 1;
            S.Today.SalesByCategory[cat] = S.Today.SalesByCategory.GetValueOrDefault(cat) + PriceFor(u);
        }
        S.Today.CostOfGoods += cost;
        job.Status = "done";
        job.DoneDay = S.Day;
        job.DoneMinute = Minute;
        pc.Bench = 0; pc.Shelf = s.Shelf; pc.Slot = s.Slot; pc.On = pc.Linked = false;
        Say("jobdone", job.Id, pc.Id, 0, 0, job.Fault is "none" or "" ? default : FaultText(job.Fault));
        Note(T("jobs.job-finished-will-pick-it", job.Title, job.Customer), "good");
    }

    private void JobsMorning()
    {
        foreach (var j in S.Jobs)
        {
            j.Coming = false;
            if (j.Status != "open") continue;
            if (S.Day == j.DueDay) Note(T("jobs.due-today-for", j.Title, j.Customer), "warn");
            if (S.Day <= j.DueDay + 3) continue;
            j.Status = "cancelled";
            if (j.Deposit > Taka.Zero) Pay(j.Deposit, "refunds", T("jobs.deposit-back", j.Customer));
            if (PcById(j.Pc) is { } pc)
            {
                // Shop-owned parts go back to stock; the customer takes the rest.
                foreach (var p in pc.Parts.ToArray()) if (U(p.Unit).Supplier != "customer") { pc.Parts.Remove(p); U(p.Unit).At = Place.Lost; PutAwaySomewhere(U(p.Unit)); }
                RemovePc(pc);
            }
            AddReview(j.Customer, 10, T("jobs.waited-for-days-and-nothing"), false);
            Note(T("jobs.cancelled", j.Customer, j.Title), "bad");
        }
        S.Jobs.RemoveAll(j => j.Status is "collected" or "cancelled" && j.Day < S.Day - 12);
    }
}
