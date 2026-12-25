namespace PCShop.Sim;

/// <summary>A better tool. Bought once, it lies ready at every place where that work is done.</summary>
public sealed record Tool(string Id, string Name, string Text, long Price, int Level);

// Equipment that makes work quicker, for players and employees alike.
public sealed partial class World
{
    public static readonly Tool[] Tools =
    [
        new("driver", "Electric screwdriver", "For the workbench. Parts are screwed down as you put them in, and come loose as you take them out.", 13_000, 2),
        new("tester", "Board tester", "For the workbench. When a PC or a laptop has a fault, it names the part and says what is wrong with it.", 24_000, 3),
        new("dock", "Service drive", "For the workbench. Installing the system, malware scans and benchmarks take half the time.", 36_000, 4),
        new("scanner", "Counter scanner", "For every till. It reads all the goods on the counter in one go.", 58_000, 4),
        new("sealer", "Box sealer", "For the packing table. It tapes the box and sticks the label on in one step.", 45_000, 5),
    ];

    public bool HasTool(string id) => S.Tools.Contains(id);

    private string? BuyTool(in Cmd c, bool apply)
    {
        string id = c.S;
        if (Array.Find(Tools, t => t.Id == id) is not { } t) return "Unknown tool.";
        if (HasTool(id)) return "You already have this.";
        if (S.Level < t.Level && !S.Sandbox) return $"Unlocks at level {t.Level}.";
        if (S.Cash < t.Price) return $"You need {Det.Money(t.Price)}.";
        if (!apply) return null;
        S.Tools.Add(id);
        Pay(t.Price, "furniture", t.Name);
        Count("tools");
        Say("tool", 0, 0, 0, 0, id);
        return null;
    }

    /// <summary>How long bench work takes an employee, compared with plain tools.</summary>
    private double BenchTime(string kind) => (HasTool("driver") ? 0.90 : 1) * (HasTool("dock") ? 0.85 : 1) * (kind != "build" && HasTool("tester") ? 0.80 : 1);

    /// <summary>What the board tester says: the part to blame and what is wrong with it. Slot "" means the software. Null when it finds nothing.</summary>
    public (string Slot, string Why)? Diagnose(Pc pc)
    {
        bool Plug(string cable) => pc.Cables.Contains(cable);
        if (Laptop(pc))
        {
            foreach (var p in pc.Parts) if (p.Loose) return (p.Slot, "does not sit in its socket");
            foreach (var p in pc.Parts) if (U(p.Unit).Defect == Defect.Dead) return (p.Slot, "is broken");
            if (pc.Has("display") && !Plug("screen")) return ("display", "is not plugged in");
            if (pc.Has("cooler") && !Plug("cpufan")) return ("cooler", "is not plugged in");
            if (pc.Has("battery") && !Plug("batt")) return ("battery", "is not plugged in");
        }
        else
        {
            if (pc.Has("psu") && U(pc.Part("psu")!.Unit).Defect == Defect.Dead) return ("psu", "gives no power");
            if (pc.Has("motherboard"))
            {
                if (pc.Has("psu") && !Plug("atx")) return ("motherboard", "gets no power: the 24-pin plug is out");
                if (pc.Has("case") && !Plug("front")) return ("case", "has its power button unplugged");
                if (pc.Has("psu") && !Plug("eps")) return ("cpu", "gets no power: the 8-pin plug is out");
            }
            foreach (var p in pc.Parts) if (p.Loose) return (p.Slot, "does not sit in its socket");
            foreach (var p in pc.Parts) if (U(p.Unit).Defect == Defect.Dead) return (p.Slot, "is broken");
            foreach (string c in CablesNeeded(pc)) if (!Plug(c)) return (c == "cpufan" ? "cooler" : c, "is not plugged in");
            if (pc.Has("psu") && PartOf(pc, "psu")!.Spec.Watts < WattsNeeded(pc) * 1.12) return ("psu", "is too weak for these parts");
        }
        foreach (var p in pc.Parts) if (U(p.Unit).Defect == Defect.Unstable) return (p.Slot, "makes errors when it has to work hard");
        // Heat comes first when it is what stops the PC; otherwise a little dust is only worth a word when all else is well.
        var r = Simulate(pc);
        if ((r.Code == "A0" || r.CpuTemp > 95 || r.GpuTemp > 92) && Heat(pc) is { } hot) return hot;
        return pc.Os switch { "none" => ("", "The drive is empty"), "corrupt" => ("", "The system on the drive is damaged"), "virus" => ("", "There is malware on the drive"), _ => Heat(pc) };
    }

    private (string Slot, string Why)? Heat(Pc pc) => !pc.Has("cooler") ? null
        : pc.PasteOld ? ("cooler", pc.Dust > 0.3 ? "sits on dried paste, and there is dust everywhere" : "sits on dried paste")
        : pc.Dust > 0.3 ? ("cooler", "is full of dust") : pc.Has("cpu") && pc.Paste < 0.05 ? ("cooler", "has no thermal paste") : null;
}
