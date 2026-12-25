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
    public static string PartWord(ProductDef p) => p.Category != "mobile" ? GameData.One(p.Category) : p.Spec.Kind switch { "SODIMM" => "laptop memory", "BATTERY" => "a laptop battery", "PANEL" => "a laptop screen", "KEYS" => "a laptop keyboard", _ => "a laptop fan" };

    private string? LaptopFit(Pc pc, string slot, ProductDef p)
    {
        if (p.Category == "ram") return "That is memory for desktop PCs. Laptops take the short kind.";
        if (p.Category != "mobile" && !(p.Category == "ssd" && p.Spec.Kind == "M2")) return $"{p.Model} does not fit into a laptop.";
        if (p.Category == "ssd" && !Flat(p)) return "Its heatsink is too tall for a laptop.";
        if (p.Category == "ssd" && slot != "m2a") return "A laptop has only one M.2 slot.";
        return null;
    }

    private PowerResult SimulateLaptop(Pc pc, ProductDef body)
    {
        static PowerResult Dark(string code, string text, int temp = 0) => new(true, false, false, false, code, text, temp, 0, 0);
        if (!Alive(pc, "ramA")) return Dark("55", "The power light blinks three times. The screen stays dark.");
        if (!pc.Has("display") || !pc.Cables.Contains("screen")) return Dark("d6", "You can hear it start, but the screen stays dark.");
        if (!pc.Has("cooler") || !Alive(pc, "cooler") || !pc.Cables.Contains("cpufan")) return Dark("A0", "It starts, gets very hot within seconds and switches itself off.", 104);
        double paste = pc.PasteOld ? 1.45 : pc.Paste < 0.05 ? 2.4 : pc.Paste < 0.6 ? 1.25 : pc.Paste <= 1.6 ? 1.0 : 1.15, load = 0.55 + body.Spec.Perf / 650.0;
        int temp = (int)Math.Min(104, 40 + 46 * load * paste * (1 + pc.Dust * 0.62));
        if (DriveProblem(pc) is { } no) return new(true, true, false, false, "A2", no, temp, 0, 0);
        bool hot = temp > 95;
        int score = (int)(body.Spec.Perf * 44 * Math.Min(1.06, 0.62 + 0.055 * Math.Sqrt(RamOf(pc) * 2)) * (hot ? 0.72 : 1) * (pc.Os == "virus" ? 0.55 : 1));
        string text = pc.Os == "virus" ? "It starts, but it is terribly slow and strange windows pop up." : !Alive(pc, "display") ? "It runs, but the screen is cracked." : !Alive(pc, "keyboard") ? "It runs, but half of the keys do nothing."
            : !Alive(pc, "battery") || !pc.Cables.Contains("batt") ? "It runs, but only while the charger is plugged in." : pc.Parts.Exists(p => U(p.Unit).Defect == Defect.Unstable) ? "It runs, but crashes after a while." : hot ? $"It runs, but gets very hot: {temp} °C." : "Everything works.";
        return new(true, true, true, text == "Everything works.", "FF", text, temp, 0, score);
    }

    // ---- what customers bring

    /// <summary>A working, somewhat used laptop belonging to a customer.</summary>
    private Pc UsedLaptop(int job, string model = "")
    {
        // Small ones are more common than big ones.
        var models = Data.Products.Where(p => p.Category == "laptop").OrderBy(p => p.BasePriceCents).ToList();
        int draw = _rJobs.Range(0, models.Count * (models.Count + 1) / 2), at = 0;
        while (draw >= models.Count - at) draw -= models.Count - at++;
        var body = model == "" ? models[at] : Data.P(model);
        int level = Math.Max(2, S.Level);
        ProductDef Own(string kind) => Data.Products.First(p => p.Category == "mobile" && p.Spec.Kind == kind);
        var ram = Data.Products.Where(p => p.Category == "mobile" && p.Spec.Kind == "SODIMM" && Around(p, level) && p.Spec.SizeGb <= Math.Max(8, body.Spec.SizeGb)).MaxBy(p => p.Spec.SizeGb)!;
        var ssd = Data.Products.Where(p => Flat(p) && Around(p, level) && p.Spec.SizeGb <= Math.Max(500, body.Spec.Ssd)).MaxBy(p => p.Spec.SizeGb)!;
        var pc = new Pc { Id = NewId(), Job = job, Name = "Customer's laptop", PanelOn = true, Os = "ok", Paste = 1, Dust = _rJobs.Between(0.05, 0.30) };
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
        pc.Name = "Mina's laptop";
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
        job.Labour = 3900;
        job.Budget = 25_000 + 5_000 * S.Level;
        job.Fault = "none";
        if (memory) { job.NeedRam = ram; job.Title = $"Laptop: upgrade to {ram} GB of memory"; job.Story = $"With twenty tabs open it crawls. Could you put {ram} GB of memory into my laptop?"; }
        else { job.NeedSsd = ssd; job.Title = $"Laptop: bigger drive, {SizeText(ssd)}"; job.Story = $"It's full of photos and I have a backup of everything. I'd like {SizeText(ssd)} in it."; }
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
        (job.Title, job.Story) = r switch
        {
            { Code: "55" } => ("Laptop only blinks", "The little light blinks three times, and that's all it does."),
            { Code: "d6" } => ("Laptop without a picture", "I can hear it start, even the login sound, but the screen stays black."),
            { Code: "A0" } => ("Laptop switches itself off", "It gets so hot that I can't keep it on my lap, and then it just goes off."),
            { Boots: false } => ("Laptop does not start up", "It turns on, but it never gets to my desktop."),
            _ => f switch
            {
                "virus" => ("Laptop full of pop-ups", "I only wanted a free film. Now there are windows everywhere and it crawls."),
                "deaddisplay" => ("Cracked laptop screen", "It slid off the sofa. Somewhere behind the cracks there is still a picture."),
                "deadkeyboard" => ("Tea in the keyboard", "My tea went right over it. Half of the keys do nothing now."),
                "deadbattery" => ("Laptop dies without the charger", "The moment I pull the charger out, it's off."),
                _ => ("Hot and loud laptop", "It sounds like a hair dryer, and it gets slow after a few minutes."),
            },
        };
        job.Kind = "repair";
        job.Fault = f; job.FaultSlot = slot;
        if (slot != "") job.OldPart = U(pc.Part(slot)!.Unit).Product;
        job.Labour = f switch { "virus" or "corrupt" => 4900, "dust" or "paste" => 6500, _ when f.StartsWith("dead") => 6900, _ => 4900 };
        job.Budget = 22_000 + 4_000 * S.Level;
    }
}
