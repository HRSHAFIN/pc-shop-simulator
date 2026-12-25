namespace PCShop.Sim;

// Laptops on the workbench. A laptop is a Pc whose "case" is a laptop: processor and board are soldered in, everything else can be changed.
// Cover on (PanelOn): it stands open and upright, screen and keyboard can be reached. Cover off: it lies turned over, the inside can be reached.
public sealed partial class World
{
    public const int LaptopLevel = 2;

    public bool Laptop(Pc pc) => PartOf(pc, "case") is { Category: "laptop" };

    /// <summary>Screen and keyboard are changed from above; everything else through the bottom.</summary>
    public static bool FromAbove(string slot) => slot is "display" or "keyboard";

    /// <summary>Whether somebody can put their hands on this place right now, as far as covers are concerned.</summary>
    public bool Reach(Pc pc, string slot) => pc.PanelOn == (Laptop(pc) && FromAbove(slot));

    /// <summary>Flat drives only: a heatsink does not fit under the cover of a laptop.</summary>
    private static bool Flat(ProductDef p) => p.Category == "ssd" && p.Spec.Kind == "M2" && !(p.Look.TryGetProperty("Sink", out var sink) && sink.GetInt32() > 0);

    /// <summary>What a spare part is called in a sentence: "a laptop battery".</summary>
    public static Msg PartWord(ProductDef p) => p.Category != "mobile" ? GameData.One(p.Category) : p.Spec.Kind switch { "SODIMM" => T("laptop.laptop-memory"), "BATTERY" => T("laptop.a-laptop-battery"), "PANEL" => T("laptop.a-laptop-screen"), "KEYS" => T("laptop.a-laptop-keyboard"), _ => T("laptop.a-laptop-fan") };

    private Msg? LaptopFit(Pc pc, string slot, ProductDef p)
    {
        if (p.Category == "ram") return T("laptop.that-is-memory-for-desktop");
        if (p.Category != "mobile" && !(p.Category == "ssd" && p.Spec.Kind == "M2")) return T("laptop.does-not-fit-into-a", p.Model);
        if (p.Category == "ssd" && !Flat(p)) return T("laptop.its-heatsink-is-too-tall");
        if (p.Category == "ssd" && slot != "m2a") return T("laptop.a-laptop-has-only-one");
        return null;
    }

    private PowerResult SimulateLaptop(Pc pc, ProductDef body)
    {
        static PowerResult Dark(string code, Msg text, int temp = 0) => new(true, false, false, false, code, text, temp, 0, 0);
        if (!Alive(pc, "ramA")) return Dark("55", T("laptop.the-power-light-blinks-three"));
        if (!pc.Has("display") || !pc.Cables.Contains("screen")) return Dark("d6", T("laptop.you-can-hear-it-start"));
        if (!pc.Has("cooler") || !Alive(pc, "cooler") || !pc.Cables.Contains("cpufan")) return Dark("A0", T("laptop.it-starts-gets-very-hot"), 104);
        double paste = pc.PasteOld ? 1.45 : pc.Paste < 0.05 ? 2.4 : pc.Paste < 0.6 ? 1.25 : pc.Paste <= 1.6 ? 1.0 : 1.15, load = 0.55 + body.Spec.Perf / 650.0;
        int temp = (int)Math.Min(104, 40 + 46 * load * paste * (1 + pc.Dust * 0.62));
        if (DriveProblem(pc) is { } no) return new(true, true, false, false, "A2", no, temp, 0, 0);
        bool hot = temp > 95;
        int score = (int)(body.Spec.Perf * 44 * Math.Min(1.06, 0.62 + 0.055 * Math.Sqrt(RamOf(pc) * 2)) * (hot ? 0.72 : 1) * (pc.Os == "virus" ? 0.55 : 1));
        bool whole = Alive(pc, "display") && Alive(pc, "keyboard") && Alive(pc, "battery") && pc.Cables.Contains("batt"), shaky = pc.Parts.Exists(p => U(p.Unit).Defect == Defect.Unstable);
        Msg text = pc.Os == "virus" ? T("common.it-starts-but-it-is") : !Alive(pc, "display") ? T("laptop.it-runs-but-the-screen") : !Alive(pc, "keyboard") ? T("laptop.it-runs-but-half-of")
            : !Alive(pc, "battery") || !pc.Cables.Contains("batt") ? T("laptop.it-runs-but-only-while") : shaky ? T("common.it-runs-but-crashes-after") : hot ? T("common.it-runs-but-gets-very", temp) : T("common.everything-works");
        return new(true, true, true, whole && !shaky && !hot && pc.Os != "virus", "FF", text, temp, 0, score, hot && whole && !shaky && pc.Os != "virus");
    }

    // ---- what customers bring

    /// <summary>A working, somewhat used laptop belonging to a customer.</summary>
    private Pc UsedLaptop(int job, string model = "")
    {
        // Small ones are more common than big ones.
        var models = Data.Products.Where(p => p.Category == "laptop").OrderBy(p => p.Price).ToList();
        int draw = _rJobs.Range(0, models.Count * (models.Count + 1) / 2), at = 0;
        while (draw >= models.Count - at) draw -= models.Count - at++;
        var body = model == "" ? models[at] : Data.P(model);
        int level = Math.Max(2, S.Level);
        ProductDef Own(string kind) => Data.Products.First(p => p.Category == "mobile" && p.Spec.Kind == kind);
        var ram = Data.Products.Where(p => p.Category == "mobile" && p.Spec.Kind == "SODIMM" && Around(p, level) && p.Spec.SizeGb <= Math.Max(8, body.Spec.SizeGb)).MaxBy(p => p.Spec.SizeGb)!;
        var ssd = Data.Products.Where(p => Flat(p) && Around(p, level) && p.Spec.SizeGb <= Math.Max(500, body.Spec.Ssd)).MaxBy(p => p.Spec.SizeGb)!;
        var pc = new Pc { Id = NewId(), Job = job, Name = T("laptop.customers-laptop"), PanelOn = true, Os = "ok", Paste = 1, Dust = _rJobs.Between(0.05, 0.30) };
        S.Pcs.Add(pc);
        Equip(pc, [("case", body), ("battery", Own("BATTERY")), ("cooler", Own("FAN")), ("display", Own("PANEL")), ("keyboard", Own("KEYS")), ("m2a", ssd), ("ramA", ram)]);
        return pc;
    }

    private void OfferLaptop()
    {
        var job = new PcJob { Id = NewId(), Day = S.Day, DueDay = S.Day + _rJobs.Range(1, 4) };
        var pc = UsedLaptop(job.Id);
        job.Pc = pc.Id;
        if (!(_rJobs.Chance(0.22) && LaptopUpgrade(job, pc))) BreakLaptop(job, pc, _rJobs.Pick(LaptopFaults));
        Offer(job, "repair");
    }

    /// <summary>For tests and trials: an accepted job for a laptop with a certain fault (or an upgrade), waiting on the job shelf.</summary>
    public Pc BringLaptop(string fault, string model = "")
    {
        var job = new PcJob { Id = NewId(), Day = S.Day, DueDay = S.Day + 2, Customer = "Mina Weber", Female = true, Status = "open" };
        var pc = UsedLaptop(job.Id, model);
        job.Pc = pc.Id;
        if (fault == "upgrade") { while (!LaptopUpgrade(job, pc)) { } } else BreakLaptop(job, pc, fault);
        S.Jobs.Add(job);
        (pc.Shelf, pc.Slot) = FreeJobSlot()!.Value;
        pc.Name = NameFor(job, pc);
        Say("job", job.Id);
        return pc;
    }
    public static IReadOnlyList<string> KnownLaptopFaults => LaptopFaults;

    private bool LaptopUpgrade(PcJob job, Pc pc)
    {
        int ram = RamOf(pc) * 2, ssd = StorageOf(pc) < 1000 ? 1000 : 2000;
        bool memory = _rJobs.Chance(0.5);
        if (!Data.Products.Any(p => Around(p, S.Level) && (memory ? p.Spec.Kind == "SODIMM" && p.Spec.SizeGb >= ram : Flat(p) && p.Spec.SizeGb >= ssd))) return false;
        job.Kind = "upgrade";
        job.Labour = Economy.Labour.Upgrade;
        job.Budget = Economy.Budgets.LaptopUpgrade.At(S.Level);
        job.Fault = "none";
        if (memory) { job.NeedRam = ram; job.Title = T("laptop.laptop-upgrade-to-gb-of", ram); job.Story = T("laptop.with-twenty-tabs-open-it", ram); }
        else { job.NeedSsd = ssd; job.Title = T("laptop.laptop-bigger-drive", SizeText(ssd)); job.Story = T("laptop.its-full-of-photos-and", SizeText(ssd)); }
        return true;
    }

    private static readonly string[] LaptopFaults = ["deadbattery", "deadbattery", "deaddisplay", "deaddisplay", "deadkeyboard", "deadram", "looseram", "deaddrive", "corrupt", "virus", "dust", "paste", "deadcooler", "fanplug", "cable-screen"];

    /// <summary>Breaks one real thing in a laptop. What the customer tells follows from what it does.</summary>
    private void BreakLaptop(PcJob job, Pc pc, string f)
    {
        string slot = f switch { "deadbattery" => "battery", "deaddisplay" => "display", "deadkeyboard" => "keyboard", "deadram" or "looseram" => "ramA", "deaddrive" => "m2a", "deadcooler" or "fanplug" or "paste" => "cooler", _ => "" };
        switch (f)
        {
            case "looseram": pc.Part("ramA")!.Loose = true; break;
            case "corrupt" or "virus": pc.Os = f; break;
            case "dust": pc.Dust = 1; pc.PasteOld = true; break;
            case "paste": pc.PasteOld = true; pc.Paste = 0.3; pc.Dust = 0.65; break;
            case "fanplug": pc.Cables.Remove("cpufan"); break;
            case "cable-screen": pc.Cables.Remove("screen"); break;
            default: U(pc.Part(slot)!.Unit).Defect = Defect.Dead; if (f == "deaddrive") pc.Os = "none"; break;
        }
        var r = Simulate(pc);
        (Msg Title, Msg Story) said = r switch
        {
            { Code: "55" } => (T("laptop.laptop-only-blinks"), T("laptop.the-little-light-blinks-three")),
            { Code: "d6" } => (T("laptop.laptop-without-a-picture"), T("laptop.i-can-hear-it-start")),
            { Code: "A0" } => (T("laptop.laptop-switches-itself-off"), T("laptop.it-gets-so-hot-that")),
            { Boots: false } => (T("laptop.laptop-does-not-start-up"), T("common.it-turns-on-but-it")),
            _ => f switch
            {
                "virus" => (T("laptop.laptop-full-of-pop-ups"), T("laptop.i-only-wanted-a-free")),
                "deaddisplay" => (T("laptop.cracked-laptop-screen"), T("laptop.it-slid-off-the-sofa")),
                "deadkeyboard" => (T("laptop.tea-in-the-keyboard"), T("laptop.my-tea-went-right-over")),
                "deadbattery" => (T("laptop.laptop-dies-without-the-charger"), T("laptop.the-moment-i-pull-the")),
                _ => (T("laptop.hot-and-loud-laptop"), T("laptop.it-sounds-like-a-hair")),
            },
        };
        (job.Title, job.Story) = said;
        job.Kind = "repair";
        job.Fault = f; job.FaultSlot = slot;
        if (slot != "") job.OldPart = U(pc.Part(slot)!.Unit).Product;
        job.Labour = LabourFor(f);
        job.Budget = Economy.Budgets.LaptopRepair.At(S.Level);
    }
}
