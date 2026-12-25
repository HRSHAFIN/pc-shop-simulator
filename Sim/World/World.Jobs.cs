namespace PCShop.Sim;

// The workshop: repairs, upgrades, builds, returns.
public sealed partial class World
{
    public const int BuildLevel = 2;
    public const long LabourRepair = 5500, LabourBuild = 9500;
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
            c.Wants.Add(new Want { Category = Data.P(s.Product).Category, Brand = s.Product, Fits = s.Why });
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
    private Pc UsedPc(int job, string owner)
    {
        int lvl = Math.Max(2, S.Level);
        for (int tries = 0; ; tries++)
        {
            var parts = PickUsed(tries < 40 ? lvl : 2);
            if (parts == null) continue;
            var pc = new Pc { Id = NewId(), Job = job, Name = owner + "'s PC", PanelOn = true, Os = "ok", Paste = 1, Dust = _rJobs.Between(0.05, 0.35) };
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
            var u = NewUnit(p.Id, 0, "customer");
            u.Used = true;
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
        var job = new PcJob { Id = NewId(), Kind = "repair", Day = S.Day, DueDay = S.Day + _rJobs.Range(1, 4), Labour = LabourRepair };
        var pc = UsedPc(job.Id, "Customer");
        job.Pc = pc.Id;
        if (S.Level >= 2 && _rJobs.Chance(0.25) && MakeUpgrade(job, pc)) { Offer(job, "repair"); return; }
        job.Kind = "repair"; job.Labour = LabourRepair; job.NeedRam = job.NeedSsd = job.NeedScore = 0;
        Break(job, pc);
        Offer(job, "repair");
    }

    /// <summary>For tests and trials: an accepted repair of a PC with a certain fault, waiting on the job shelf.</summary>
    public Pc BringPc(string fault)
    {
        var job = new PcJob { Id = NewId(), Kind = "repair", Day = S.Day, DueDay = S.Day + 2, Labour = LabourRepair, Customer = "Mina Weber", Female = true, Status = "open" };
        var pc = UsedPc(job.Id, "Customer");
        job.Pc = pc.Id;
        Break(job, pc, fault);
        S.Jobs.Add(job);
        (pc.Shelf, pc.Slot) = FreeJobSlot()!.Value;
        pc.Name = "Mina's PC";
        Say("job", job.Id);
        return pc;
    }

    private bool MakeUpgrade(PcJob job, Pc pc)
    {
        job.Kind = "upgrade";
        job.Labour = 3900;
        switch (_rJobs.Range(0, 3))
        {
            case 0:
                int now = RamOf(pc), want = now < 16 ? 16 : now < 32 ? 32 : 64;
                if (!Data.Products.Any(p => p.Category == "ram" && p.Spec.Mem == PartOf(pc, "motherboard")!.Spec.Mem && p.Spec.SizeGb >= want && Around(p, S.Level))) return false;
                job.NeedRam = want;
                job.Title = $"Upgrade to {want} GB of memory";
                job.Story = $"It gets slow when I have many things open. Could you put in {want} GB of memory?";
                break;
            case 1:
                int size = StorageOf(pc) < 1000 ? 1000 : 2000 + StorageOf(pc) / 1000 * 1000;
                if (size > 4000 || (size > 1000 && S.Level < 3)) return false;
                job.NeedSsd = size;
                job.Title = $"Upgrade to {SizeText(size)} of storage";
                job.Story = $"My drive is always full. I'd like at least {SizeText(size)} in total.";
                break;
            default:
                int score = Simulate(pc).Score;
                var box = PartOf(pc, "case")!;
                var better = Data.Products.Where(p => p.Category == "gpu" && Around(p, S.Level) && p.Spec.LengthMm <= box.Spec.GpuMaxMm && p.Spec.Perf > (PartOf(pc, "gpu")?.Spec.Perf ?? 10) * 1.3).MinBy(p => p.Spec.Perf);
                if (better == null || score == 0) return false;
                double old = PartOf(pc, "gpu")?.Spec.Perf ?? 14;
                job.NeedScore = (int)(score * Det.Pow(better.Spec.Perf / old, 0.62) * 0.95 / 100) * 100;
                job.Title = "Faster graphics";
                job.Story = $"New games stutter. I'd like it to reach {job.NeedScore:N0} points in the benchmark.";
                break;
        }
        job.Budget = 45_000 + 15_000 * S.Level;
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
            job.Title = !r.Lights ? "PC is dead" : !r.Picture ? (r.Code == "A0" ? "Switches itself off" : "No picture") : !r.Boots ? "Does not start up" : pc.Os == "virus" ? "Slow and full of pop-ups" : "Hot and noisy";
            job.Story = !r.Lights ? "Yesterday it worked. Now I press the button and nothing happens at all."
                : r.Code == "A0" ? "It starts for a few seconds and then just goes off again."
                : !r.Picture ? "The fans are spinning, but my screen stays black."
                : !r.Boots ? "It turns on, but it never gets to my desktop."
                : pc.Os == "virus" ? "My nephew installed something. Now there are windows everywhere and it crawls."
                : "It has become really loud and hot, and games slow down after a few minutes.";
            job.Labour = f switch { "virus" or "corrupt" => 4900, "dust" or "paste" => 5900, _ when f.StartsWith("dead") => 6500, _ => 4500 };
            job.Budget = 30_000 + 10_000 * S.Level;
            return;
        }
        pc.Os = "corrupt";
        job.Fault = "corrupt"; job.Title = "Does not start up"; job.Story = "It turns on, but it never gets to my desktop."; job.Labour = 4900; job.Budget = 30_000;
    }

    private void Mend(Pc pc)
    {
        foreach (var p in pc.Parts) { p.Loose = false; U(p.Unit).Defect = Defect.None; }
        pc.PasteOld = false; pc.Paste = 1; pc.Dust = 0.15; pc.Os = "ok";
        foreach (string c in CablesNeeded(pc)) if (!pc.Cables.Contains(c)) pc.Cables.Add(c);
    }

    public static string FaultText(string fault) => fault switch
    {
        "deadpsu" => "The power supply had failed.", "deadram" => "The memory was defective.", "looseram" => "The memory was not pushed in properly.", "deadgpu" => "The graphics card had failed.", "loosegpu" => "The graphics card had come loose.",
        "dust" => "It was choked with dust and the thermal paste had dried out.", "paste" => "The thermal paste had dried out.", "deaddrive" => "The drive had failed.", "corrupt" => "The operating system was damaged.", "virus" => "It was infected with malware.",
        "cable-eps" => "The processor power plug was loose.", "cable-gpu" => "The graphics card had no power.", "cable-drive" => "The drive cable had come off.", "deadcooler" => "The cooler's fan had failed.", "fanplug" => "The fan was not plugged in.",
        "deadbattery" => "The battery was worn out.", "deaddisplay" => "The screen was cracked.", "deadkeyboard" => "The keyboard was ruined by tea.", "cable-screen" => "The screen cable had come off the board.", _ => "",
    };

    private void OfferBuild()
    {
        var job = new PcJob { Id = NewId(), Kind = "build", Day = S.Day, DueDay = S.Day + _rJobs.Range(3, 6), Labour = LabourBuild };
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
        long Cheapest(string cat, Func<ProductDef, bool> ok) => Data.Products.Where(p => p.Category == cat && ok(p) && Around(p, S.Level)).Select(p => _market[p.Id].Price).DefaultIfEmpty(9_000).Min();
        int watts = (int)((45 + gpu.Spec.Watts + cpu.Spec.Watts) * 1.2);
        long parts = _market[gpu.Id].Price + _market[cpu.Id].Price + Cheapest("motherboard", p => p.Spec.Socket == cpu.Spec.Socket) + Cheapest("ram", p => p.Spec.Mem == "DDR5" && p.Spec.SizeGb >= ram) + Cheapest("ssd", p => p.Spec.SizeGb >= ssd)
            + Cheapest("psu", p => p.Spec.Watts >= watts) + Cheapest("case", p => p.Spec.GpuMaxMm >= gpu.Spec.LengthMm) + Cheapest("cooler", p => p.Spec.CoolWatts >= cpu.Spec.Watts * 1.1);
        job.Budget = (long)((parts * _rJobs.Between(1.12, 1.35) + job.Labour) / 5000) * 5000;
        string use = gpu.Spec.Perf switch { < 60 => "everyday things and a little gaming", < 90 => "gaming in the evening", < 130 => "new games at high settings", _ => "gaming without compromises" };
        job.Title = $"Custom PC, {job.NeedScore:N0} points";
        job.Story = $"I'd like a PC for {use}. At least {job.NeedScore:N0} points, {ram} GB of memory and {SizeText(ssd)} of storage{(job.NeedColor != "" ? $", in a {job.NeedColor} case" : "")}. I can spend {Det.Money(job.Budget)}.";
        job.Fault = "none";
        Offer(job, "build");
    }

    private Customer? Visitor(int id, string visit, out string? bad)
    {
        var c = CustomerById(id);
        bad = c == null || c.Visit != visit ? "They have left." : c.Doing != Doing.AtService ? "They are still waiting in line." : null;
        return c;
    }

    private void Served(Customer c, double service)
    {
        c.Service = service;
        LeaveTill(c);
        GoHome(c, "");
    }

    private string? AcceptJob(in Cmd c, bool apply)
    {
        var k = CustomerById(c.A);
        if (k == null || k.Visit is not ("repair" or "build")) return "They have left.";
        if (k.Doing != Doing.AtService) return "They are still waiting in line.";
        var job = JobById(k.JobId)!;
        var slot = FreeJobSlot();
        if (job.Pc != 0 && slot == null) return "There is no free place on a job shelf.";
        if (!apply) return null;
        job.Status = "open";
        job.Day = S.Day;
        if (PcById(job.Pc) is { } pc) { pc.Shelf = slot!.Value.Shelf; pc.Slot = slot.Value.Slot; pc.Name = job.Customer.Split(' ')[0] + (Laptop(pc) ? "'s laptop" : "'s PC"); }
        else { job.Deposit = job.Budget / 5 / 1000 * 1000; EarnTaxed(job.Deposit, "services", "Deposit: " + job.Customer); }
        k.JobId = 0;
        k.Bought = true;
        Speak(k, "Thank you! Call me when it's ready.");
        Say("job", job.Id);
        Count("accepted");
        Served(k, 0.95);
        return null;
    }

    private string? DeclineJob(in Cmd c, bool apply)
    {
        var k = CustomerById(c.A);
        if (k == null || k.Visit is not ("repair" or "build")) return "They have left.";
        if (!apply) return null;
        DropOffer(k);
        Speak(k, "Oh well. I'll ask somewhere else.");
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

    /// <summary>A customer wants to return something. A customer, B: 1 refund, 2 replace, 3 refuse.</summary>
    private string? ReturnChoice(in Cmd c, bool apply)
    {
        var k = Visitor(c.A, "return", out string? bad);
        if (k == null || bad != null) return bad;
        string product = k.Wants[0].Brand;
        var p = Data.P(product);
        bool faulty = !k.Wants[0].Fits.StartsWith("I changed") && !k.Wants[0].Fits.StartsWith("It isn't");
        Unit? fresh = null;
        if (c.B == 2)
        {
            foreach (var u in S.Units) if (u.Product == product && !u.Used && u.Reserved == 0 && u.At is Place.Lane or Place.Carton) { fresh = u; break; }
            if (fresh == null) return $"No other {p.Model} in stock.";
        }
        if (c.B is < 1 or > 3) return "Choose what to do.";
        if (!apply) return null;
        if (c.B == 1) { Pay(k.Offer, "refunds", "Refund: " + p.Name); S.TaxDue -= TaxIn(k.Offer); }
        if (c.B == 2) { S.Today.CostOfGoods += fresh!.Cost; Discard(fresh); }
        if (c.B != 3)
        {
            if (faulty) Earn((long)(_market[product].Price * 0.72), "claims", "Supplier claim: " + p.Name);
            else { var u = NewUnit(product, (long)(_market[product].Price * 0.72), "return"); PutAwaySomewhere(u); }
            k.Bought = true;
            Speak(k, "Thank you, that was easy.");
            AddXp(4);
            Served(k, 1);
            return null;
        }
        if (faulty) AddReview(k.Name, 8, $"Sold me a broken {GameData.One(p.Category).Split(' ', 2)[1]} and refused to take it back!", false);
        Speak(k, faulty ? "This is outrageous!" : "I had to try.");
        Served(k, 0.1);
        return null;
    }

    /// <summary>Gives a finished PC or a web order to the customer who came for it.</summary>
    private string? HandOver(in Cmd c, bool apply)
    {
        var k = CustomerById(c.A);
        if (k == null || k.Visit is not ("collect" or "pickup" or "order")) return "They have left.";
        if (k.Doing != Doing.AtService) return "They are still waiting in line.";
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
            Say("sale", k.Till, k.Id, 0, 0, "", o?.Total ?? 0);
        }
        else if (JobById(k.JobId) is { } job)
        {
            long price = JobPrice(job);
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
            if (!r.Stable) { Note($"{job.Customer}: \"{r.Text}\" They are not happy with your work.", "bad"); AddReview(job.Customer, 18, "Paid for it, and at home: " + r.Text, false); }
            if (pc != null) RemovePc(pc);
        }
        k.Bought = true;
        Speak(k, company != null ? _rJobs.Pick(["Perfect, all there. Thank you!", "Great, my colleagues are waiting for it."]) : k.Visit == "pickup" ? _rJobs.Pick(["Great, thank you!", "That was quick. Thanks!"]) : _rJobs.Pick(["Great, thank you!", "Wonderful, as good as new.", "Thanks! See you."]));
        Served(k, 1);
        return null;
    }

    public long JobPrice(PcJob job)
    {
        long price = job.Labour + job.Parts;
        int late = Math.Max(0, S.Day - job.DueDay);
        if (late > 0) price = price * Math.Max(50, 100 - 15 * late) / 100;
        return job.Kind == "build" ? Math.Min(price, job.Budget) : Math.Min(price, job.Budget + job.Labour);
    }

    // ---- moving PCs

    private string? StartJob(in Cmd c, bool apply)
    {
        if (JobById(c.A) is not { Status: "open", Kind: "build" } job) return "This is not an open build.";
        if (job.Pc != 0) return "This build has already been started.";
        if (FurnitureById(c.B) is not { } f || Data.F(f.Def).Kind != "bench") return "You need a workbench.";
        if (PcOn(c.B) != null) return "There is already a PC on this bench.";
        if (!apply) return null;
        var pc = new Pc { Id = NewId(), Job = job.Id, Name = job.Customer.Split(' ')[0] + "'s new PC", Bench = c.B };
        S.Pcs.Add(pc);
        job.Pc = pc.Id;
        Say("pcmoved", pc.Id);
        return null;
    }

    /// <summary>Moves a PC from the shelf to a bench. A PC, B bench.</summary>
    private string? BenchPc(int actor, in Cmd c, bool apply)
    {
        if (PcById(c.A) is not { } pc) return "That PC is gone.";
        if (FurnitureById(c.B) is not { } f || Data.F(f.Def).Kind != "bench") return "You need a workbench.";
        if (PcOn(c.B) != null) return "There is already a PC on this bench.";
        if (JobById(pc.Job) is { Status: "done" }) return "This job is finished and waits for its owner.";
        if (!apply) return null;
        pc.Bench = c.B; pc.Shelf = 0; pc.Slot = 0;
        Say("pcmoved", pc.Id, actor);
        return null;
    }

    private string? ShelvePc(in Cmd c, bool apply)
    {
        if (PcById(c.A) is not { } pc || pc.Bench == 0) return "That PC is not on a bench.";
        if (pc.Busy != "") return "Wait until it has finished.";
        if (FreeJobSlot() is not { } s) return "There is no free place on a job shelf.";
        if (!apply) return null;
        pc.On = pc.Linked = false;
        pc.Bench = 0; pc.Shelf = s.Shelf; pc.Slot = s.Slot;
        Say("pcmoved", pc.Id);
        return null;
    }

    private string? TrayPut(int actor, in Cmd c, bool apply)
    {
        var h = HandOf(actor);
        if (h.Units.Count == 0) return "Your hands are empty.";
        if (FurnitureById(c.A) is not { } f || Data.F(f.Def).Kind != "bench") return "You need a workbench.";
        if (TrayOf(c.A).Count >= 16) return "The bench is full.";
        if (!apply) return null;
        Move(U(h.Units[^1]), Place.Tray, c.A);
        Say("tray", c.A);
        return null;
    }

    /// <summary>Takes a part from the bench. A bench, B unit, C 1: throw it away (old customer parts).</summary>
    private string? TrayTake(int actor, in Cmd c, bool apply)
    {
        if (!TrayOf(c.A).Contains(c.B)) return "That part is gone.";
        if (c.C == 1)
        {
            var u = U(c.B);
            // A customer's good part may only go when something else has taken its place.
            if (u.Supplier == "customer" && u.Defect == Defect.None && PcOn(c.A) is { } pc && !PcRules.SlotsFor(Data.P(u.Product)).Any(pc.Has)) return "This part works and belongs to the customer. Put it back.";
            if (!apply) return null;
            long scrap = u.Defect == Defect.Dead ? 200 : (long)(_market[u.Product].Price * 0.22);
            if (u.Supplier == "customer" || u.Used || u.Defect == Defect.Dead) Earn(scrap, "scrap", "Recycled " + Data.P(u.Product).Model);
            Discard(u);
            Say("bin", c.B, actor);
            return null;
        }
        var h = HandOf(actor);
        if (h.Carton != 0) return "Put the carton down first.";
        if (!CanCarry(actor, h, Data.P(U(c.B).Product))) return "You cannot carry more.";
        if (U(c.B).Supplier == "customer") return "That is an old customer part. Recycle it.";
        if (apply) Move(U(c.B), Place.Hand, actor);
        return null;
    }

    // ---- working on a PC

    private Pc? Work(int id, bool needOpen, out string? bad)
    {
        var pc = PcById(id);
        bad = pc == null ? "That PC is gone." : pc.Bench == 0 ? "Put the PC on a workbench first." : pc.Busy != "" ? "Wait until it has finished." : needOpen && pc.On ? "Switch it off first." : needOpen && pc.PanelOn ? Laptop(pc) ? "Turn it over and take the bottom cover off first." : "Take the side panel off first." : null;
        return pc;
    }

    /// <summary>The same for one place in it: a laptop's screen and keyboard are reached from above, and nobody works inside while the battery is connected.</summary>
    private Pc? WorkAt(int id, string slot, out string? bad)
    {
        if (PcById(id) is { } it && Laptop(it) && FromAbove(slot))
        {
            var top = Work(id, false, out bad);
            bad ??= it.On ? "Switch it off first." : !it.PanelOn ? "Put the cover back on and turn it over first." : null;
            return top;
        }
        var pc = Work(id, true, out bad);
        if (bad == null && Laptop(pc!) && slot is "ramA" or "m2a" or "cooler" && pc!.Cables.Contains("batt")) bad = "Unplug the battery first.";
        return pc;
    }

    /// <summary>Installs a part lying on the bench. A PC, B unit, S slot (empty: first that fits).</summary>
    private string? Install(in Cmd c, bool apply)
    {
        int unit = c.B;
        var pc = WorkAt(c.A, c.S != "" || !HasUnit(unit) ? c.S : PcRules.SlotsFor(Data.P(U(unit).Product)).FirstOrDefault() ?? "", out string? bad);
        if (pc == null || bad != null) return bad;
        if (!TrayOf(pc.Bench).Contains(c.B)) return "Put the part on the bench first.";
        var u = U(c.B);
        var p = Data.P(u.Product);
        string slot = c.S;
        if (slot == "")
        {
            string? why = null;
            foreach (string s in PcRules.SlotsFor(p)) { string? no = FitProblem(pc, s, p); if (no == null) { slot = s; break; } why ??= no; if (no != "Something is already installed there.") why = no; }
            if (slot == "") return why ?? "This is not a PC part.";
        }
        if (FitProblem(pc, slot, p) is { } problem) return problem;
        if (u.Reserved != 0 && StandIn(u) == null) return "This one is set aside for an order, and there is no other.";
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

    private string? Uninstall(in Cmd c, bool apply)
    {
        var pc = WorkAt(c.A, c.S, out string? bad);
        if (pc == null || bad != null) return bad;
        string slot = c.S;
        if (pc.Part(slot) is not { } part) return "Nothing is installed there.";
        if (slot == "cpu" && pc.Has("cooler")) return "Take the cooler off first.";
        if (slot == "motherboard" && pc.Parts.Exists(p => p.Slot is "cpu" or "cooler" or "gpu" || p.Slot.StartsWith("ram") || p.Slot.StartsWith("m2"))) return "Take the parts off the board first.";
        if (slot == "case" && Laptop(pc)) return "That is the laptop itself.";
        if (slot == "case" && pc.Parts.Count > 1) return "The case still has parts in it.";
        if (part.Screwed && !HasTool("driver")) return "Undo the screws first.";
        string? cable = slot switch { "cooler" => "cpufan", "gpu" => "gpu", "battery" => "batt", _ when slot.StartsWith("drive") || slot.StartsWith("fan") => slot, _ => null };
        if (cable != null && pc.Cables.Contains(cable)) return $"Unplug it first: {PcRules.CableName(cable)}.";
        if (slot is "motherboard" or "psu" && pc.Cables.Exists(x => x is "atx" or "eps" || (slot == "psu" && x == "gpu"))) return "Unplug the power cables first.";
        if (TrayOf(pc.Bench).Count >= 16) return "The bench is full.";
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

    private string? ScrewPart(in Cmd c, bool apply)
    {
        var pc = Work(c.A, true, out string? bad);
        if (pc == null || bad != null) return bad;
        if (pc.Part(c.S) is not { } part) return "Nothing is installed there.";
        if (!PcRules.NeedsScrews(c.S)) return "This part has no screws.";
        if (!apply) return null;
        part.Screwed = !part.Screwed;
        Say("screw", pc.Id, part.Screwed ? 1 : 0, 0, 0, c.S);
        return null;
    }

    private string? CableOp(in Cmd c, bool apply)
    {
        var pc = Work(c.A, true, out string? bad);
        if (pc == null || bad != null) return bad;
        bool plugged = pc.Cables.Contains(c.S);
        if (!plugged && !CablesNeeded(pc).Contains(c.S)) return "There is nothing to connect this to yet.";
        if (!apply) return null;
        if (plugged) pc.Cables.Remove(c.S); else pc.Cables.Add(c.S);
        pc.Tested = false;
        Say("cable", pc.Id, plugged ? 0 : 1, 0, 0, c.S);
        return null;
    }

    /// <summary>Applies thermal paste. A PC, X amount (1 is right).</summary>
    private string? PasteOp(in Cmd c, bool apply)
    {
        var pc = Work(c.A, true, out string? bad);
        if (pc == null || bad != null) return bad;
        if (!pc.Has("cpu") && !Laptop(pc)) return "Install the processor first.";
        if (pc.Has("cooler")) return "Take the cooler off first.";
        if (pc.PasteOld) return "Clean off the old paste first.";
        if (!apply) return null;
        pc.Paste = Math.Clamp(Math.Round(pc.Paste + c.X, 3), 0, 3);
        Say("paste", pc.Id);
        return null;
    }

    private string? CleanPaste(in Cmd c, bool apply)
    {
        var pc = Work(c.A, true, out string? bad);
        if (pc == null || bad != null) return bad;
        if (pc.Has("cooler")) return "Take the cooler off first.";
        if (pc.Paste <= 0) return "There is no paste to clean.";
        if (!apply) return null;
        pc.Paste = 0; pc.PasteOld = false;
        Say("clean", pc.Id);
        return null;
    }

    private string? DustOp(in Cmd c, bool apply)
    {
        var pc = Work(c.A, true, out string? bad);
        if (pc == null || bad != null) return bad;
        if (pc.Dust < 0.02) return "It is already clean.";
        if (!apply) return null;
        pc.Dust = Math.Max(0, pc.Dust - 0.25);
        Say("dust", pc.Id);
        return null;
    }

    private string? PanelOp(in Cmd c, bool apply)
    {
        var pc = Work(c.A, false, out string? bad);
        if (pc == null || bad != null) return bad;
        if (!pc.Has("case")) return "There is no case yet.";
        if (pc.On && Laptop(pc)) return "Switch it off first.";
        if (!apply) return null;
        pc.PanelOn = !pc.PanelOn;
        Say("panel", pc.Id, pc.PanelOn ? 1 : 0);
        return null;
    }

    /// <summary>Plugs the bench's screen, keyboard and power lead into a PC, or pulls them out again.</summary>
    private string? LinkOp(in Cmd c, bool apply)
    {
        var pc = Work(c.A, false, out string? bad);
        if (pc == null || bad != null) return bad;
        if (Laptop(pc)) return "A laptop runs without any leads.";
        if (pc.On) return "Switch it off first.";
        if (!pc.Linked && (!pc.Has("psu") || !pc.Has("motherboard"))) return "It needs at least a board and a power supply.";
        if (!apply) return null;
        pc.Linked = !pc.Linked;
        Say(pc.Linked ? "linked" : "unlinked", pc.Id);
        return null;
    }

    private string? PowerOp(in Cmd c, bool apply)
    {
        var pc = Work(c.A, false, out string? bad);
        if (pc == null || bad != null) return bad;
        if (pc.On) { if (apply) { pc.On = false; pc.Screen = ""; Say("poweroff", pc.Id); } return null; }
        if (S.PowerOut) return NoPower;
        if (Laptop(pc)) { if (!pc.PanelOn) return "Put the bottom cover back on first."; }
        else if (!pc.Has("psu") || !pc.Has("motherboard")) return "It needs at least a board and a power supply.";
        else if (!pc.Linked) return "Connect the screen, the keyboard and the power lead first.";
        if (!apply) return null;
        var r = Simulate(pc);
        pc.On = r.Lights && r.Code != "A0";
        pc.Code = r.Code; pc.Screen = r.Text; pc.CpuTemp = r.CpuTemp; pc.GpuTemp = r.GpuTemp;
        Say(r.Lights ? r.Boots ? "poweron" : "powerbad" : "powerdead", pc.Id, 0, 0, 0, r.Text);
        return null;
    }

    private string? NeedPicture(in Cmd c, out Pc? pc)
    {
        pc = Work(c.A, false, out string? bad);
        if (pc == null || bad != null) return bad;
        if (!pc.On) return "Switch it on first.";
        return Simulate(pc).Picture ? null : "There is no picture.";
    }

    private void Start(Pc pc, string what, double seconds) { pc.Busy = what; pc.BusyTicks = pc.BusyTotal = (int)(seconds * TicksPerSecond * (HasTool("dock") ? 0.5 : 1)); }

    private string? InstallOs(in Cmd c, bool apply)
    {
        if (NeedPicture(c, out var pc) is { } no) return no;
        if (Simulate(pc!).Text.Contains("No boot device")) return "There is no working drive.";
        if (!apply) return null;
        Start(pc!, "Installing the operating system", 9);
        Say("busy", pc!.Id);
        return null;
    }

    private string? CleanOs(in Cmd c, bool apply)
    {
        if (NeedPicture(c, out var pc) is { } no) return no;
        if (!Simulate(pc!).Boots) return "The system does not start.";
        if (!apply) return null;
        Start(pc!, "Scanning for malware", 6);
        Say("busy", pc!.Id);
        return null;
    }

    private string? StressTest(in Cmd c, bool apply)
    {
        if (NeedPicture(c, out var pc) is { } no) return no;
        if (!Simulate(pc!).Boots) return "The system does not start.";
        if (!apply) return null;
        Start(pc!, "Running the benchmark", 7);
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
            if (what.StartsWith("Installing")) { pc.Os = "ok"; pc.Tested = false; }
            if (what.StartsWith("Scanning") && pc.Os == "virus") pc.Os = "ok";
            var r = Simulate(pc);
            pc.CpuTemp = r.CpuTemp; pc.GpuTemp = r.GpuTemp; pc.Code = r.Code;
            pc.Screen = r.Text;
            if (what.StartsWith("Running"))
            {
                pc.Tested = true;
                pc.Score = r.Stable ? r.Score : 0;
                pc.Screen = r.Stable ? $"Passed: {r.Score:N0} points. Processor {r.CpuTemp} °C{(r.GpuTemp > 0 ? $", graphics {r.GpuTemp} °C" : "")}." : r.Text;
                if (!r.Stable && !r.Text.StartsWith("It runs, but gets")) pc.On = false;
            }
            Say("ready", pc.Id, r.Stable ? 1 : 0, 0, 0, pc.Screen);
        }
    }

    private string? FinishJob(in Cmd c, bool apply)
    {
        if (PcById(c.A) is not { } pc || JobById(pc.Job) is not { Status: "open" } job) return "This PC does not belong to an open job.";
        if (pc.Bench == 0) return "Put the PC on a workbench first.";
        if (pc.Busy != "") return "Wait until it has finished.";
        var left = Unfinished(job, pc);
        if (left.Count > 0) return left[0];
        if (FreeJobSlot() is not { } s) return "There is no free place on a job shelf.";
        if (!apply) return null;
        CloseJob(job, pc, s);
        return null;
    }

    private void CloseJob(PcJob job, Pc pc, (int Shelf, int Slot) s)
    {
        job.Parts = 0;
        long cost = 0;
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
        Say("jobdone", job.Id, pc.Id, 0, 0, job.Fault is "none" or "" ? "" : FaultText(job.Fault));
        Note($"Job finished: {job.Title}. {job.Customer} will pick it up.", "good");
    }

    private void JobsMorning()
    {
        foreach (var j in S.Jobs)
        {
            j.Coming = false;
            if (j.Status != "open") continue;
            if (S.Day == j.DueDay) Note($"Due today: {j.Title} for {j.Customer}.", "warn");
            if (S.Day <= j.DueDay + 3) continue;
            j.Status = "cancelled";
            if (j.Deposit > 0) Pay(j.Deposit, "refunds", "Deposit back: " + j.Customer);
            if (PcById(j.Pc) is { } pc)
            {
                // Shop-owned parts go back to stock; the customer takes the rest.
                foreach (var p in pc.Parts.ToArray()) if (U(p.Unit).Supplier != "customer") { pc.Parts.Remove(p); U(p.Unit).At = Place.Lost; PutAwaySomewhere(U(p.Unit)); }
                RemovePc(pc);
            }
            AddReview(j.Customer, 10, "Waited for days and nothing was done.", false);
            Note($"{j.Customer} cancelled: {j.Title}.", "bad");
        }
        S.Jobs.RemoveAll(j => j.Status is "collected" or "cancelled" && j.Day < S.Day - 12);
    }
}
