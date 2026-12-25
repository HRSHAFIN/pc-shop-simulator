using PCShop.Sim;

namespace Shop.Tests;

public class PcTests
{
    World w = World.Create(DataTests.Data, new NewGame { Seed = 3, Mode = "sandbox" });
    int Bench => w.S.Furniture.First(f => f.Def == "Workbench").Id;

    void Ok(Op op, int a = 0, int b = 0, int c = 0, string s = "", float x = 0) { var no = w.Do(1, new Cmd(op, a, b, c, x, S: s)); Assert.True(no == null, $"{op} {s}: {no}"); }
    string No(Op op, int a = 0, int b = 0, int c = 0, string s = "", float x = 0) { var no = w.Do(1, new Cmd(op, a, b, c, x, S: s)); Assert.NotNull(no); return no.Value.ToString(); }

    /// <summary>Puts a brand-new item on the bench.</summary>
    int Part(string product, Defect d = Defect.None)
    {
        var u = new Unit { Id = ++w.S.NextId, Product = product, At = Place.Tray, AtId = Bench, Defect = d, Cost = new(100) };
        w.S.Units.Add(u);
        w = World.Load(DataTests.Data, w.Save());
        return u.Id;
    }

    Pc NewBuild()
    {
        var job = new PcJob { Id = ++w.S.NextId, Kind = "build", Status = "open", Customer = "Ada Test", Day = 1, DueDay = 5, Budget = new(600_000), Labour = new(4_000), NeedRam = 16, NeedSsd = 500, NeedScore = 1000 };
        w.S.Jobs.Add(job);
        Ok(Op.StartJob, job.Id, Bench);
        return w.PcById(job.Pc)!;
    }

    static ProductDef First(string cat, Func<ProductDef, bool> ok) => DataTests.Data.Products.First(p => p.Category == cat && ok(p));

    public PcTests() { w.S.Furniture.Count(); }

    [Fact]
    public void A_complete_build_from_empty_case_to_finished_job()
    {
        var cpu = First("cpu", p => p.Spec.Mem == "DDR5" && p.Spec.Igpu);
        var board = First("motherboard", p => p.Spec.Socket == cpu.Spec.Socket);
        var box = First("case", p => p.Spec.Forms.Contains(board.Spec.Form));
        var gpu = First("gpu", p => p.Spec.LengthMm <= box.Spec.GpuMaxMm);
        var cooler = First("cooler", p => p.Spec.CoolWatts >= cpu.Spec.Watts * 1.3 && p.Spec.HeightMm <= box.Spec.CoolerMaxMm && p.Spec.RadMm == 0);
        var psu = First("psu", p => p.Spec.Watts >= 650);
        int id = NewBuild().Id;
        Assert.Contains("Start with the case", No(Op.Install, id, Part(psu.Id)));
        Ok(Op.Install, id, Part(box.Id));
        int c = Part(cooler.Id);
        Assert.Contains("motherboard first", No(Op.Install, id, c));
        Ok(Op.Install, id, Part(board.Id));
        Assert.Contains("processor first", No(Op.Install, id, c));
        Ok(Op.Install, id, Part(cpu.Id));
        Ok(Op.Paste, id, x: 1);
        Ok(Op.Install, id, c);
        Ok(Op.Install, id, Part(First("ram", p => p.Spec.Mem == "DDR5" && p.Spec.SizeGb >= 16).Id));
        Ok(Op.Install, id, Part(First("ssd", p => p.Spec.Kind == "M2" && p.Spec.SizeGb >= 500).Id));
        Ok(Op.Install, id, Part(gpu.Id));
        foreach (int u in w.TrayOf(Bench).ToArray()) if (w.U(u).Product == psu.Id) Ok(Op.Install, id, u);
        var pc = w.PcById(id)!;
        Assert.Equal("Nothing happens. The board gets no power.", w.Simulate(pc).Text);
        foreach (string cable in w.CablesNeeded(pc)) Ok(Op.Cable, id, s: cable);
        Assert.NotNull(w.Check(1, new Cmd(Op.FinishJob, id)));
        foreach (var p in pc.Parts.ToArray()) if (PcRules.NeedsScrews(p.Slot)) Ok(Op.Screw, id, s: p.Slot);
        Ok(Op.Panel, id);
        Assert.Contains("Connect the screen", No(Op.Power, id));
        Ok(Op.Link, id);
        Ok(Op.Power, id);
        Assert.Contains("Switch it off", No(Op.Link, id));
        Assert.Contains("operating system", pc.Screen);
        Ok(Op.InstallOs, id);
        for (int i = 0; i < 100; i++) w.Step();
        Ok(Op.StressTest, id);
        for (int i = 0; i < 100; i++) w.Step();
        Assert.True(pc.Tested && pc.Score > 1000, pc.Screen.ToString());
        Assert.Equal("Switch it off.", No(Op.FinishJob, id));
        Ok(Op.Power, id);
        Ok(Op.FinishJob, id);
        Assert.Equal("done", w.JobById(pc.Job)!.Status);
        Assert.False(pc.Linked);
        Assert.True(w.JobById(pc.Job)!.Parts > Taka.Zero);
        Assert.Empty(w.Audit());
    }

    [Fact]
    public void Parts_that_do_not_match_are_refused_in_plain_words()
    {
        var intel = First("cpu", p => true);
        var other = First("motherboard", p => p.Spec.Socket != intel.Spec.Socket);
        var small = DataTests.Data.Products.Where(p => p.Category == "case").MinBy(p => p.Spec.GpuMaxMm)!;
        var pc = NewBuild();
        Ok(Op.Install, pc.Id, Part(small.Id));
        pc = w.PcById(pc.Id)!;
        var board = First("motherboard", p => small.Spec.Forms.Contains(p.Spec.Form));
        var tooBig = DataTests.Data.Products.FirstOrDefault(p => p.Category == "motherboard" && !small.Spec.Forms.Contains(p.Spec.Form));
        if (tooBig != null) Assert.Contains("too small", w.FitProblem(pc, "motherboard", tooBig));
        Ok(Op.Install, pc.Id, Part(board.Id));
        pc = w.PcById(pc.Id)!;
        Assert.Contains("Wrong socket", w.FitProblem(pc, "cpu", First("cpu", p => p.Spec.Socket != board.Spec.Socket)));
        Assert.Contains("DDR", w.FitProblem(pc, "ramA", First("ram", p => p.Spec.Mem != board.Spec.Mem)));
        var longest = DataTests.Data.Products.Where(p => p.Category == "gpu").MaxBy(p => p.Spec.LengthMm)!;
        if (longest.Spec.LengthMm > small.Spec.GpuMaxMm) Assert.Contains("Too long", w.FitProblem(pc, "gpu", longest));
        Assert.NotNull(other);
    }

    [Fact]
    public void Heat_and_paste_matter()
    {
        var cpu = DataTests.Data.Products.Where(p => p.Category == "cpu").MaxBy(p => p.Spec.Watts)!;
        var board = First("motherboard", p => p.Spec.Socket == cpu.Spec.Socket && p.Spec.MaxCpuWatts >= cpu.Spec.Watts);
        var box = First("case", p => p.Spec.Forms.Contains(board.Spec.Form) && p.Spec.CoolerMaxMm >= 160);
        PowerResult Try(string cooler, double paste)
        {
            var pc = new Pc { Id = ++w.S.NextId, Os = "ok", Paste = paste, Bench = 0 };
            void Put(string slot, string product) { var u = new Unit { Id = ++w.S.NextId, Product = product, At = Place.Pc, AtId = pc.Id }; w.S.Units.Add(u); pc.Parts.Add(new PcPart { Slot = slot, Unit = u.Id, Screwed = true }); }
            Put("case", box.Id); Put("motherboard", board.Id); Put("cpu", cpu.Id); Put("cooler", cooler); Put("ramA", First("ram", p => p.Spec.Mem == board.Spec.Mem).Id); Put("psu", DataTests.Data.Products.Where(p => p.Category == "psu").MaxBy(p => p.Spec.Watts)!.Id);
            Put("gpu", First("gpu", p => true).Id); Put("m2a", First("ssd", p => p.Spec.Kind == "M2").Id);
            w.S.Pcs.Add(pc);
            var fresh = World.Load(DataTests.Data, w.Save());
            var mine = fresh.PcById(pc.Id)!;
            mine.Cables.AddRange(fresh.CablesNeeded(mine));
            return fresh.Simulate(mine);
        }
        var coolers = DataTests.Data.Products.Where(p => p.Category == "cooler" && p.Spec.RadMm <= box.Spec.RadMm).OrderBy(p => p.Spec.CoolWatts).ToList();
        var weak = Try(coolers[0].Id, 1); var strong = Try(coolers[^1].Id, 1); var dry = Try(coolers[^1].Id, 0);
        Assert.True(weak.CpuTemp > strong.CpuTemp + 8, $"weak {weak.CpuTemp}, strong {strong.CpuTemp}");
        Assert.True(dry.CpuTemp > strong.CpuTemp + 15, $"no paste {dry.CpuTemp}, paste {strong.CpuTemp}");
        Assert.True(strong.Stable, strong.Text.ToString());
    }
}

/// <summary>The bot plays with plenty of money; every accepted repair must end with a stable PC. One class per shop, so that they run at the same time.</summary>
/// <summary>Laptops: opened from below, screen and keyboard from above, and never with the battery connected.</summary>
public class LaptopTests
{
    readonly World w = World.Create(DataTests.Data, new NewGame { Seed = 4, Mode = "sandbox" });
    int Bench => w.S.Furniture.First(f => f.Def == "Workbench").Id;
    Msg? Try(Op op, int a = 0, int b = 0, string s = "", float x = 0) => w.Do(1, new Cmd(op, a, b, 0, x, S: s));
    void Ok(Op op, int a = 0, int b = 0, string s = "", float x = 0) { var no = Try(op, a, b, s, x); Assert.True(no == null, $"{op} {s}: {no}"); }
    static ProductDef Mobile(string kind) => DataTests.Data.Products.First(p => p.Category == "mobile" && p.Spec.Kind == kind);
    void Wait(int ticks) { for (int i = 0; i < ticks; i++) w.Step(); }

    Pc OnBench(string fault) { var pc = w.BringLaptop(fault); Ok(Op.BenchPc, pc.Id, Bench); return pc; }

    /// <summary>Puts a brand-new item on the bench.</summary>
    int Part(string product) { w.Conjure(product, 1, Bench); return w.TrayOf(Bench)[^1]; }

    [Fact]
    public void Every_laptop_fault_shows_and_can_be_repaired_by_hand()
    {
        foreach (string fault in World.KnownLaptopFaults.Distinct())
        {
            var pc = OnBench(fault);
            var job = w.JobById(pc.Job)!;
            Assert.False(w.Simulate(pc).Stable, fault);
            // Heat is the one thing a careless owner can overlook; it comes back as a bad review.
            Assert.Equal(fault is "dust" or "paste", w.Unfinished(job, pc).Count == 0);
            Assert.False(job.Title.Empty || job.Story.Empty || World.FaultText(job.Fault).Empty, fault);
            string slot = job.FaultSlot;
            void Open() { if (pc.PanelOn) Ok(Op.Panel, pc.Id); if (pc.Cables.Contains("batt")) Ok(Op.Cable, pc.Id, s: "batt"); }
            void Swap(string s, string product) { if (pc.Part(s)!.Screwed) Ok(Op.Screw, pc.Id, s: s); Ok(Op.Uninstall, pc.Id, s: s); Ok(Op.Install, pc.Id, Part(product), s); if (PcRules.NeedsScrews(s)) Ok(Op.Screw, pc.Id, s: s); }
            switch (fault)
            {
                case "deadbattery": Open(); Swap(slot, job.OldPart); break;
                case "deadram" or "deaddrive": Open(); Swap(slot, job.OldPart); break;
                case "deaddisplay" or "deadkeyboard": Swap(slot, job.OldPart); break;
                case "looseram": Open(); int stick = pc.Part("ramA")!.Unit; Ok(Op.Uninstall, pc.Id, s: "ramA"); Ok(Op.Install, pc.Id, stick, "ramA"); break;
                case "dust" or "paste" or "deadcooler":
                    Open();
                    if (pc.Cables.Contains("cpufan")) Ok(Op.Cable, pc.Id, s: "cpufan");
                    Ok(Op.Screw, pc.Id, s: "cooler");
                    int fan = pc.Part("cooler")!.Unit;
                    Ok(Op.Uninstall, pc.Id, s: "cooler"); Ok(Op.CleanPaste, pc.Id); Ok(Op.Paste, pc.Id, x: 1);
                    Ok(Op.Install, pc.Id, fault == "deadcooler" ? Part(job.OldPart) : fan, "cooler"); Ok(Op.Screw, pc.Id, s: "cooler");
                    while (pc.Dust >= 0.02) Ok(Op.Dust, pc.Id);
                    break;
            }
            if (!pc.PanelOn || w.CablesNeeded(pc).Exists(c => !pc.Cables.Contains(c)))
            {
                Open();
                foreach (string c in w.CablesNeeded(pc)) if (!pc.Cables.Contains(c)) Ok(Op.Cable, pc.Id, s: c);
                Ok(Op.Panel, pc.Id);
            }
            Ok(Op.Power, pc.Id);
            if (pc.Os is "none" or "corrupt") { Ok(Op.InstallOs, pc.Id); Wait(100); }
            if (pc.Os == "virus") { Ok(Op.CleanOs, pc.Id); Wait(80); }
            Ok(Op.StressTest, pc.Id); Wait(90);
            Assert.True(pc.Tested && pc.Score > 0, $"{fault}: {pc.Screen}");
            Ok(Op.Power, pc.Id);
            Ok(Op.FinishJob, pc.Id);
            Assert.Equal("done", job.Status);
            Assert.True(job.Parts > Taka.Zero == fault.StartsWith("dead"), fault);
            foreach (int u in w.TrayOf(Bench).ToArray()) { var no = w.Do(1, new Cmd(Op.TrayTake, Bench, u, 1)); Assert.True(no == null, $"{no}"); }
            Assert.Empty(w.Audit());
            w.S.Pcs.Clear(); w.S.Units.RemoveAll(u => u.At == Place.Pc); // room on the shelf for the next one
        }
    }

    [Fact]
    public void Laptops_have_their_own_rules()
    {
        var pc = OnBench("deadram");
        Assert.Contains("without any leads", Try(Op.Link, pc.Id));
        Assert.Contains("Turn it over", Try(Op.Uninstall, pc.Id, s: "ramA"));
        Ok(Op.Panel, pc.Id);
        Assert.Contains("battery first", Try(Op.Uninstall, pc.Id, s: "ramA"));
        Assert.Contains("cover back on", Try(Op.Power, pc.Id));
        Assert.Contains("turn it over", Try(Op.Uninstall, pc.Id, s: "display"));
        Ok(Op.Cable, pc.Id, s: "batt");
        Ok(Op.Uninstall, pc.Id, s: "ramA");
        Assert.Contains("desktop", Try(Op.Install, pc.Id, Part(DataTests.Data.Products.First(p => p.Category == "ram").Id)));
        Assert.Contains("does not fit", Try(Op.Install, pc.Id, Part(DataTests.Data.Products.First(p => p.Category == "ssd" && p.Spec.Kind == "SATA").Id)));
        Assert.Contains("laptop itself", Try(Op.Uninstall, pc.Id, s: "case"));
        Ok(Op.Install, pc.Id, Part(Mobile("SODIMM").Id));
        Ok(Op.Uninstall, pc.Id, s: "m2a" is var m && pc.Part(m)!.Screwed ? Loosen(pc, m) : "m2a");
        Assert.Contains("too tall", Try(Op.Install, pc.Id, Part(DataTests.Data.Products.First(p => p.Category == "ssd" && p.Spec.SizeGb == 4000).Id)));
        string Loosen(Pc it, string slot) { Ok(Op.Screw, it.Id, s: slot); return slot; }
    }

    [Fact]
    public void Laptop_parts_do_not_fit_into_a_desktop()
    {
        var pc = new Pc { Id = ++w.S.NextId, Bench = Bench };
        w.S.Pcs.Add(pc);
        foreach (string kind in new[] { "SODIMM", "BATTERY", "PANEL", "KEYS", "FAN" }) Assert.Equal("That is a part for laptops.", w.FitProblem(pc, PcRules.SlotsFor(Mobile(kind)).First(), Mobile(kind)));
    }
}

public abstract class Repairs(int seed)
{
    [Fact]
    public void Every_fault_has_a_symptom_and_can_be_repaired()
    {
        var g = World.Create(DataTests.Data, new NewGame { Seed = (ulong)seed + 100 });
        g.S.Cash = new Taka(10_800_000); g.S.Level = 5; g.S.Xp = g.LevelXp[5];
        var bot = new World.Bot(g) { Web = false, Hires = false, Expands = false };
        int done = 0;
        while (g.S.Day <= 6)
        {
            bot.Step(); g.Step();
            foreach (var e in g.Events)
                if (e.Kind == "jobdone")
                {
                    done++;
                    var pc = g.PcById(e.B)!;
                    Assert.True(g.Simulate(pc).Stable, $"{g.JobById(e.A)!.Kind} {g.JobById(e.A)!.Fault}: {g.Simulate(pc).Text}");
                }
            g.Events.Clear();
        }
        Assert.True(done >= 2, $"only {done} jobs in six days; stuck: {bot.Stuck}");
    }
}
public class Repairs_1() : Repairs(1);
public class Repairs_2() : Repairs(2);
public class Repairs_3() : Repairs(3);
public class Repairs_4() : Repairs(4);
public class Repairs_5() : Repairs(5);
public class Repairs_6() : Repairs(6);
