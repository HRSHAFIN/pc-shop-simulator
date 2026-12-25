namespace PCShop.Sim;

public sealed class PcPart
{
    /// <summary>case, motherboard, cpu, cooler, ramA, ramB, m2a..m2d, drive0..drive3, gpu, psu, fan0..fan3; in laptops also battery, display, keyboard.</summary>
    public string Slot { get; set; } = "";
    public int Unit { get; set; }
    public bool Screwed { get; set; }
    /// <summary>Not pushed in properly. Cured by taking it out and putting it back.</summary>
    public bool Loose { get; set; }
}

/// <summary>One physical computer, complete or not. When its case is a laptop, it is a laptop (see World.Laptops).</summary>
public sealed class Pc
{
    public int Id { get; set; }
    public int Job { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Workbench or job shelf it stands on, or 0. Slot is the place on the shelf.</summary>
    public int Bench { get; set; }
    public int Shelf { get; set; }
    public int Slot { get; set; }
    public int Holder { get; set; }
    public List<PcPart> Parts { get; set; } = [];
    public List<string> Cables { get; set; } = [];
    /// <summary>0 none, about 1 is right, above 1.6 is a mess.</summary>
    public double Paste { get; set; }
    public bool PasteOld { get; set; }
    public double Dust { get; set; }
    public bool PanelOn { get; set; }
    /// <summary>The screen, the keyboard and the power lead of the workbench are plugged in. Laptops do without.</summary>
    public bool Linked { get; set; }
    public bool On { get; set; }
    /// <summary>none, ok, corrupt or virus.</summary>
    public string Os { get; set; } = "none";
    public bool Tested { get; set; }
    public int Score { get; set; }
    public int CpuTemp { get; set; }
    public int GpuTemp { get; set; }
    public string Code { get; set; } = "";
    public string Screen { get; set; } = "";
    public string Busy { get; set; } = "";
    public int BusyTicks { get; set; }
    public int BusyTotal { get; set; }

    public PcPart? Part(string slot) { foreach (var p in Parts) if (p.Slot == slot) return p; return null; }
    public bool Has(string slot) => Part(slot) != null;
}

public sealed class PcJob
{
    public int Id { get; set; }
    /// <summary>repair, upgrade or build.</summary>
    public string Kind { get; set; } = "";
    /// <summary>open, done, collected or cancelled.</summary>
    public string Status { get; set; } = "open";
    public string Customer { get; set; } = "";
    public int Look { get; set; }
    public bool Female { get; set; }
    public int Day { get; set; }
    public int DueDay { get; set; }
    public int DoneDay { get; set; }
    public int DoneMinute { get; set; }
    public int Pc { get; set; }
    public string Title { get; set; } = "";
    /// <summary>What the customer says.</summary>
    public string Story { get; set; } = "";
    /// <summary>The real cause. Only shown once solved.</summary>
    public string Fault { get; set; } = "";
    public string FaultSlot { get; set; } = "";
    /// <summary>Product id of the broken part, to find an equal replacement.</summary>
    public string OldPart { get; set; } = "";
    public int NeedScore { get; set; }
    public int NeedRam { get; set; }
    public int NeedSsd { get; set; }
    public string NeedColor { get; set; } = "";
    public long Budget { get; set; }
    public long Labour { get; set; }
    public long Deposit { get; set; }
    public long Parts { get; set; }
    public bool Coming { get; set; }
    public int Staff { get; set; }
    /// <summary>An employee has finished the work; the PC only waits for a place on the job shelf.</summary>
    public bool Worked { get; set; }
}

/// <summary>What happens when a PC is switched on.</summary>
public readonly record struct PowerResult(bool Lights, bool Picture, bool Boots, bool Stable, string Code, string Text, int CpuTemp, int GpuTemp, int Score);

/// <summary>Rules of building a PC: what fits, what must be connected, and what happens if something is wrong.</summary>
public static class PcRules
{
    public static string SlotName(string slot) => slot switch
    {
        "case" => "Case", "motherboard" => "Motherboard", "cpu" => "Processor", "cooler" => "CPU cooler", "ramA" => "Memory, slots 2 and 4", "ramB" => "Memory, slots 1 and 3", "gpu" => "Graphics card", "psu" => "Power supply",
        "battery" => "Battery", "display" => "Screen", "keyboard" => "Keyboard",
        _ when slot.StartsWith("m2") => "M.2 slot " + (slot[2] - 'a' + 1), _ when slot.StartsWith("drive") => "Drive bay " + (slot[5] - '0' + 1), _ when slot.StartsWith("fan") => "Case fan " + (slot[3] - '0' + 1), _ => slot,
    };

    public static string CableName(string c) => c switch
    {
        "atx" => "24-pin board power", "eps" => "8-pin processor power", "front" => "Front panel buttons", "cpufan" => "CPU fan plug", "gpu" => "Graphics card power", "batt" => "Battery plug", "screen" => "Screen cable",
        _ when c.StartsWith("drive") => "Power and data for drive bay " + (c[5] - '0' + 1), _ when c.StartsWith("fan") => "Case fan plug " + (c[3] - '0' + 1), _ => c,
    };

    /// <summary>Slots a category can go into, in the order they are filled.</summary>
    public static IEnumerable<string> SlotsFor(ProductDef p) => p.Category switch
    {
        "case" or "motherboard" or "cpu" or "cooler" or "gpu" or "psu" => [p.Category], "ram" => ["ramA", "ramB"], "ssd" when p.Spec.Kind == "M2" => ["m2a", "m2b", "m2c", "m2d"], "ssd" or "hdd" => ["drive0", "drive1", "drive2", "drive3"],
        "fan" => ["fan0", "fan1", "fan2", "fan3"], "mobile" => [p.Spec.Kind switch { "SODIMM" => "ramA", "BATTERY" => "battery", "PANEL" => "display", "KEYS" => "keyboard", _ => "cooler" }], _ => [],
    };

    public static bool NeedsScrews(string slot) => slot is "motherboard" or "psu" or "gpu" or "cooler" or "battery" || slot.StartsWith("m2") || slot.StartsWith("drive") || slot.StartsWith("fan");
}

public sealed partial class World
{
    public ProductDef? PartOf(Pc pc, string slot) => pc.Part(slot) is { } x && _units.TryGetValue(x.Unit, out var u) ? Data.P(u.Product) : null;
    /// <summary>The part is there, pushed in properly and not broken.</summary>
    public bool Works(Pc pc, string slot) => Alive(pc, slot);
    private bool Alive(Pc pc, string slot) => pc.Part(slot) is { Loose: false } x && U(x.Unit).Defect != Defect.Dead;

    /// <summary>Why a part does not fit in this slot, or null.</summary>
    public string? FitProblem(Pc pc, string slot, ProductDef p)
    {
        if (!PcRules.SlotsFor(p).Contains(slot)) return $"{p.Model} does not go there.";
        if (pc.Has(slot)) return "Something is already installed there.";
        if (Laptop(pc)) return LaptopFit(pc, slot, p);
        if (p.Category == "mobile") return "That is a part for laptops.";
        var box = PartOf(pc, "case");
        var board = PartOf(pc, "motherboard");
        if (slot != "case" && box == null) return "Start with the case.";
        if (slot is not ("case" or "psu" or "motherboard") && !slot.StartsWith("fan") && !slot.StartsWith("drive") && board == null) return "Install the motherboard first.";
        switch (p.Category)
        {
            case "motherboard":
                if (!box!.Spec.Forms.Contains(p.Spec.Form)) return $"This case is too small for {p.Spec.Form} boards.";
                break;
            case "cpu":
                if (p.Spec.Socket != board!.Spec.Socket) return $"Wrong socket: the processor is {p.Spec.Socket}, the board is {board.Spec.Socket}.";
                if (pc.Has("cooler")) return "Take the cooler off first.";
                break;
            case "cooler":
                if (!pc.Has("cpu")) return "Install the processor first.";
                if (p.Spec.HeightMm > box!.Spec.CoolerMaxMm) return $"Too tall: {p.Spec.HeightMm} mm, the case allows {box.Spec.CoolerMaxMm} mm.";
                if (p.Spec.RadMm > box.Spec.RadMm) return $"The case has no room for a {p.Spec.RadMm} mm radiator.";
                break;
            case "ram":
                if (p.Spec.Mem != board!.Spec.Mem) return $"This board needs {board.Spec.Mem}, not {p.Spec.Mem}.";
                if (slot == "ramB" && board.Spec.MemSlots < 4) return "This board has only two memory slots.";
                var other = PartOf(pc, slot == "ramA" ? "ramB" : "ramA");
                if (other != null && other.Id != p.Id) return "Use two identical memory kits.";
                break;
            case "ssd" or "hdd":
                if (slot.StartsWith("m2")) { if (slot[2] - 'a' >= board!.Spec.M2) return $"This board has {board.Spec.M2} M.2 {(board.Spec.M2 == 1 ? "slot" : "slots")}."; }
                else if (board != null && slot[5] - '0' >= board.Spec.Sata) return "No free drive connector on this board.";
                break;
            case "gpu":
                if (p.Spec.LengthMm > box!.Spec.GpuMaxMm) return $"Too long: {p.Spec.LengthMm} mm, the case allows {box.Spec.GpuMaxMm} mm.";
                break;
            case "fan":
                if (slot[3] - '0' >= box!.Spec.Fans) return $"This case has room for {box.Spec.Fans} extra {(box.Spec.Fans == 1 ? "fan" : "fans")}.";
                break;
        }
        return null;
    }

    /// <summary>Whether this part could take the place of the one that is there now.</summary>
    public bool FitsInstead(Pc pc, string slot, ProductDef p)
    {
        if (pc.Part(slot) is not { } old) return FitProblem(pc, slot, p) == null;
        int at = pc.Parts.IndexOf(old);
        pc.Parts.RemoveAt(at);
        bool ok = FitProblem(pc, slot, p) == null;
        pc.Parts.Insert(at, old);
        return ok;
    }

    /// <summary>Every connection the installed parts need.</summary>
    public List<string> CablesNeeded(Pc pc)
    {
        var c = new List<string>();
        if (Laptop(pc)) { if (pc.Has("battery")) c.Add("batt"); if (pc.Has("cooler")) c.Add("cpufan"); c.Add("screen"); return c; }
        bool board = pc.Has("motherboard"), psu = pc.Has("psu");
        if (board && psu) { c.Add("atx"); c.Add("eps"); }
        if (board && pc.Has("case")) c.Add("front");
        if (board && pc.Has("cooler")) c.Add("cpufan");
        if (psu && PartOf(pc, "gpu") is { Spec.Plugs: > 0 }) c.Add("gpu");
        foreach (var p in pc.Parts)
        {
            if (p.Slot.StartsWith("drive") && board && psu) c.Add(p.Slot);
            if (p.Slot.StartsWith("fan") && board) c.Add(p.Slot);
        }
        return c;
    }

    public int WattsNeeded(Pc pc)
    {
        int w = 45;
        if (PartOf(pc, "cpu") is { } cpu) w += cpu.Spec.Watts;
        if (PartOf(pc, "gpu") is { } gpu) w += gpu.Spec.Watts;
        return w + pc.Parts.Count(p => p.Slot.StartsWith("drive") || p.Slot.StartsWith("fan")) * 5;
    }

    public int RamOf(Pc pc) => (PartOf(pc, "ramA")?.Spec.SizeGb ?? 0) + (PartOf(pc, "ramB")?.Spec.SizeGb ?? 0);
    public int StorageOf(Pc pc) { int s = 0; foreach (var p in pc.Parts) if (p.Slot.StartsWith("m2") || p.Slot.StartsWith("drive")) s += Data.P(U(p.Unit).Product).Spec.SizeGb; return s; }

    /// <summary>Works out honestly what this PC does when switched on. Symptoms follow from real causes.</summary>
    public PowerResult Simulate(Pc pc)
    {
        static PowerResult Fail(bool lights, string code, string text) => new(lights, false, false, false, code, text, 0, 0, 0);
        if (PartOf(pc, "case") is { Category: "laptop" } body) return SimulateLaptop(pc, body);
        if (!pc.Has("psu") || !Alive(pc, "psu")) return Fail(false, "--", "Nothing happens. No lights, no fans.");
        if (!pc.Has("motherboard") || !pc.Cables.Contains("atx")) return Fail(false, "--", "Nothing happens. The board gets no power.");
        if (!Alive(pc, "motherboard")) return Fail(false, "--", "Nothing happens, although the power supply is fine.");
        if (!pc.Cables.Contains("front")) return Fail(false, "--", "The power button does nothing.");
        if (!pc.Has("cpu") || !Alive(pc, "cpu") || !pc.Cables.Contains("eps")) return Fail(true, "00", "Fans spin, but no picture. The board stops at code 00: processor.");
        if (!(Alive(pc, "ramA") || Alive(pc, "ramB")) || pc.Parts.Exists(p => p.Slot.StartsWith("ram") && (p.Loose || U(p.Unit).Defect == Defect.Dead))) return Fail(true, "55", "Fans spin, three beeps, no picture. Code 55: memory.");
        var cpu = PartOf(pc, "cpu")!;
        var gpu = PartOf(pc, "gpu");
        bool gpuPower = gpu == null || gpu.Spec.Plugs == 0 || pc.Cables.Contains("gpu");
        if (gpu == null ? !cpu.Spec.Igpu : !Alive(pc, "gpu") || !gpuPower) return Fail(true, "d6", "Fans spin, but the screen stays black. Code d6: graphics.");

        // Heat.
        var cooler = PartOf(pc, "cooler");
        double paste = pc.PasteOld ? 1.45 : pc.Paste < 0.05 ? 2.4 : pc.Paste < 0.6 ? 1.25 : pc.Paste <= 1.6 ? 1.0 : 1.15;
        bool fanRuns = cooler != null && pc.Cables.Contains("cpufan") && Alive(pc, "cooler");
        int fans = pc.Parts.Count(p => p.Slot.StartsWith("fan") && pc.Cables.Contains(p.Slot) && Alive(pc, p.Slot));
        double air = 1.12 - 0.05 * Math.Min(4, fans + (PartOf(pc, "case")?.Spec.RadMm >= 280 ? 1 : 0)) + pc.Dust * 0.55;
        double load = cooler == null ? 6 : (double)cpu.Spec.Watts / cooler.Spec.CoolWatts * (fanRuns ? 1 : 3.2);
        int cpuTemp = (int)Math.Min(115, 32 + 46 * load * paste * air);
        int gpuTemp = gpu == null ? 0 : (int)Math.Min(112, 36 + 30 * Math.Sqrt(gpu.Spec.Watts / 220.0) * air + pc.Dust * 22);
        if (cooler == null || cpuTemp >= 113) return new(true, false, false, false, "A0", "It starts, then switches off after a few seconds. The processor overheats.", cpuTemp, gpuTemp, 0);

        if (DriveProblem(pc) is { } no) return new(true, true, false, false, "A2", no, cpuTemp, gpuTemp, 0);

        // Under load.
        bool weak = PartOf(pc, "psu")!.Spec.Watts < WattsNeeded(pc) * 1.12, hot = cpuTemp > 95 || gpuTemp > 92, shaky = pc.Parts.Exists(p => U(p.Unit).Defect == Defect.Unstable);
        double g = gpu?.Spec.Perf ?? 14, c = cpu.Spec.Perf, ram = Math.Min(1.06, 0.62 + 0.055 * Math.Sqrt(RamOf(pc) * 2)), slow = pc.Parts.Exists(p => p.Slot.StartsWith("m2")) ? 1 : 0.95;
        int score = (int)(Det.Pow(g, 0.62) * Det.Pow(c, 0.38) * 50 * ram * slow * (cpuTemp > 95 ? 0.72 : cpuTemp > 88 ? 0.93 : 1) * (gpuTemp > 92 ? 0.8 : 1) * (pc.Os == "virus" ? 0.55 : 1));
        string text = pc.Os == "virus" ? "It starts, but it is terribly slow and strange windows pop up." : weak ? "It runs, but switches off when it has to work hard." : shaky ? "It runs, but crashes after a while." : hot ? $"It runs, but gets very hot: {Math.Max(cpuTemp, gpuTemp)} °C." : "Everything works.";
        return new(true, true, true, !weak && !shaky && !hot && pc.Os == "ok", "FF", text, cpuTemp, gpuTemp, score);
    }

    /// <summary>Why the PC cannot start from its drive, or null.</summary>
    private string? DriveProblem(Pc pc)
    {
        bool drive = pc.Parts.Exists(p => (p.Slot.StartsWith("m2") || (p.Slot.StartsWith("drive") && pc.Cables.Contains(p.Slot))) && !p.Loose && U(p.Unit).Defect != Defect.Dead);
        return !drive ? "There is a picture, but: \"No boot device found\"." : pc.Os == "none" ? "The drive is empty. It needs an operating system." : pc.Os == "corrupt" ? "The system starts to load, then shows a blue error screen. Again and again." : null;
    }

    /// <summary>What still has to be done before a job can be handed back. Empty when it is ready.</summary>
    public List<string> Unfinished(PcJob job, Pc pc)
    {
        var list = new List<string>();
        if (job.Kind == "build")
            foreach (string s in new[] { "case", "motherboard", "cpu", "cooler", "psu" }) if (!pc.Has(s)) list.Add(PcRules.SlotName(s) + " is missing.");
        if (job.Kind == "build" && !pc.Has("ramA") && !pc.Has("ramB")) list.Add("Memory is missing.");
        if (pc.Parts.Exists(p => PcRules.NeedsScrews(p.Slot) && !p.Screwed)) list.Add("Some parts are not screwed in.");
        foreach (string c in CablesNeeded(pc)) if (!pc.Cables.Contains(c)) list.Add("Not connected: " + PcRules.CableName(c) + ".");
        var r = Simulate(pc);
        // While parts or plugs are missing, that is all there is to say.
        if ((!r.Boots || pc.Os != "ok") && !(job.Kind == "build" && list.Count > 0)) list.Add(r.Text);
        if (job.NeedRam > 0 && RamOf(pc) < job.NeedRam) list.Add($"The customer wants {job.NeedRam} GB of memory.");
        if (job.NeedSsd > 0 && StorageOf(pc) < job.NeedSsd) list.Add($"The customer wants {SizeText(job.NeedSsd)} of storage.");
        if (job.NeedScore > 0 && r.Boots && r.Score < job.NeedScore) list.Add($"The customer wants {job.NeedScore:N0} points; this PC reaches {r.Score:N0}.");
        if (job.NeedColor != "" && PartOf(pc, "case") is { } k && k.Look.TryGetProperty("Color", out var col) && col.GetString() != job.NeedColor) list.Add($"The customer wants a {job.NeedColor} case.");
        // A laptop that starts but has a broken battery, screen or keyboard is not repaired.
        if (Laptop(pc) && r.Boots && pc.Os == "ok") foreach (string s in new[] { "battery", "display", "keyboard" }) if (!Alive(pc, s)) { list.Add(r.Text); break; }
        if (!pc.PanelOn) list.Add(Laptop(pc) ? "The bottom cover is off." : "The side panel is open.");
        if (pc.On) list.Add("Switch it off.");
        return list;
    }

    public static string SizeText(int gb) => gb >= 1000 ? gb % 1000 == 0 ? $"{gb / 1000} TB" : $"{gb / 1000.0:0.#} TB" : $"{gb} GB";
}
