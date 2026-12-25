namespace PCShop.Sim;

// Equipment that makes work quicker, for players and employees alike.
public sealed partial class World
{
    public bool HasTool(string id) => S.Tools.Contains(id);

    private Msg? BuyTool(in Cmd c, bool apply)
    {
        string id = c.S;
        if (Array.Find(Economy.Tools, t => t.Id == id) is not { } t) return T("tools.unknown-tool");
        if (HasTool(id)) return T("common.you-already-have-this");
        if (S.Level < t.Level && !S.Sandbox) return T("common.unlocks-at-level", t.Level);
        if (S.Cash < t.Price) return T("common.you-need", t.Price);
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
    public (string Slot, Msg Why)? Diagnose(Pc pc)
    {
        bool Plug(string cable) => pc.Cables.Contains(cable);
        if (Laptop(pc))
        {
            foreach (var p in pc.Parts) if (p.Loose) return (p.Slot, T("tools.does-not-sit-in-its"));
            foreach (var p in pc.Parts) if (U(p.Unit).Defect == Defect.Dead) return (p.Slot, T("tools.is-broken"));
            if (pc.Has("display") && !Plug("screen")) return ("display", T("tools.is-not-plugged-in"));
            if (pc.Has("cooler") && !Plug("cpufan")) return ("cooler", T("tools.is-not-plugged-in"));
            if (pc.Has("battery") && !Plug("batt")) return ("battery", T("tools.is-not-plugged-in"));
        }
        else
        {
            if (pc.Has("psu") && U(pc.Part("psu")!.Unit).Defect == Defect.Dead) return ("psu", T("tools.gives-no-power"));
            if (pc.Has("motherboard"))
            {
                if (pc.Has("psu") && !Plug("atx")) return ("motherboard", T("tools.gets-no-power-the-24"));
                if (pc.Has("case") && !Plug("front")) return ("case", T("tools.has-its-power-button-unplugged"));
                if (pc.Has("psu") && !Plug("eps")) return ("cpu", T("tools.gets-no-power-the-8"));
            }
            foreach (var p in pc.Parts) if (p.Loose) return (p.Slot, T("tools.does-not-sit-in-its"));
            foreach (var p in pc.Parts) if (U(p.Unit).Defect == Defect.Dead) return (p.Slot, T("tools.is-broken"));
            foreach (string c in CablesNeeded(pc)) if (!Plug(c)) return (c == "cpufan" ? "cooler" : c, T("tools.is-not-plugged-in"));
            if (pc.Has("psu") && PartOf(pc, "psu")!.Spec.Watts < WattsNeeded(pc) * 1.12) return ("psu", T("tools.is-too-weak-for-these"));
        }
        foreach (var p in pc.Parts) if (U(p.Unit).Defect == Defect.Unstable) return (p.Slot, T("tools.makes-errors-when-it-has"));
        // Heat comes first when it is what stops the PC; otherwise a little dust is only worth a word when all else is well.
        var r = Simulate(pc);
        if ((r.Code == "A0" || r.CpuTemp > 95 || r.GpuTemp > 92) && Heat(pc) is { } hot) return hot;
        return pc.Os switch { "none" => ("", T("tools.the-drive-is-empty")), "corrupt" => ("", T("tools.the-system-on-the-drive")), "virus" => ("", T("tools.there-is-malware-on-the")), _ => Heat(pc) };
    }

    private (string Slot, Msg Why)? Heat(Pc pc) => !pc.Has("cooler") ? null
        : pc.PasteOld ? ("cooler", pc.Dust > 0.3 ? T("tools.sits-on-dried-paste-and") : T("tools.sits-on-dried-paste"))
        : pc.Dust > 0.3 ? ("cooler", T("tools.is-full-of-dust")) : pc.Has("cpu") && pc.Paste < 0.05 ? ("cooler", T("tools.has-no-thermal-paste")) : null;
}
