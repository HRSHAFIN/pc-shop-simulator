using PCShop.Sim;

namespace Shop.Tests;

public class Equipment_Better_tools_save_steps
{
    [Fact]
    public void Better_tools_save_steps()
    {
        var w = Quiet.Shop(3);
        int bench = w.S.Furniture.First(f => f.Def == "Workbench").Id;
        void Ok(Op op, int a = 0, int b = 0, string s = "", float x = 0) { string no = w.Do(1, new Cmd(op, a, b, X: x, S: s))!; Assert.True(no == null, $"{op} {s}: {no}"); }
        Assert.Contains("level 4", w.Do(1, new Cmd(Op.BuyTool, S: "dock")));
        Assert.NotNull(w.Do(1, new Cmd(Op.BuyTool, S: "hammer")));
        long cash = w.S.Cash;
        Ok(Op.BuyTool, s: "driver");
        Assert.Equal(cash - World.Tools[0].Price, w.S.Cash);
        Assert.Contains("already", w.Do(1, new Cmd(Op.BuyTool, S: "driver")));

        // One step out, one step in, and the part is screwed down.
        var pc = w.BringPc("dust");
        Ok(Op.BenchPc, pc.Id, bench);
        Ok(Op.Panel, pc.Id);
        foreach (string c in pc.Cables.Where(c => c is "gpu" or "atx" or "eps").ToArray()) Ok(Op.Cable, pc.Id, s: c);
        Assert.True(pc.Part("psu")!.Screwed);
        int unit = pc.Part("psu")!.Unit;
        Ok(Op.Uninstall, pc.Id, s: "psu");
        Ok(Op.Install, pc.Id, unit);
        Assert.True(pc.Part("psu")!.Screwed);

        // The service drive: half the time for the same work.
        foreach (string c in w.CablesNeeded(pc)) if (!pc.Cables.Contains(c)) Ok(Op.Cable, pc.Id, s: c);
        Ok(Op.Link, pc.Id); Ok(Op.Power, pc.Id); Ok(Op.StressTest, pc.Id);
        int slow = pc.BusyTicks;
        Assert.True(Quiet.Until(w, () => pc.Busy == "", 400));
        w.S.Level = 6;
        Ok(Op.BuyTool, s: "dock"); Ok(Op.BuyTool, s: "scanner"); Ok(Op.BuyTool, s: "sealer"); Ok(Op.BuyTool, s: "tester");
        Ok(Op.StressTest, pc.Id);
        Assert.InRange(pc.BusyTicks, slow / 2 - 1, slow / 2 + 1);
        Assert.Equal(5, World.Load(DataTests.Data, w.Save()).S.Tools.Count);
        Quiet.Books(w);
    }
}

public class Equipment_The_board_tester_names_the_right_part
{
    [Fact]
    public void The_board_tester_names_the_right_part()
    {
        var w = World.Create(DataTests.Data, new NewGame { Seed = 3, Mode = "sandbox" });
        foreach (var (fault, slot) in new[] { ("deadpsu", "psu"), ("deadram", "ramA"), ("looseram", "ramA"), ("deadgpu", "gpu"), ("loosegpu", "gpu"), ("dust", "cooler"), ("paste", "cooler"), ("deaddrive", "m2a|drive0"), ("corrupt", ""), ("virus", ""),
            ("cable-eps", "cpu"), ("cable-gpu", "gpu"), ("cable-drive", "drive0"), ("deadcooler", "cooler"), ("fanplug", "cooler") })
        {
            var pc = w.BringPc(fault);
            // Not every PC can have every fault: a cool processor does not mind old paste, a small card needs no plug. Then we wait for the next one.
            bool Real() => fault switch
            {
                "paste" => pc.PasteOld && pc.Os == "ok", "cable-gpu" => w.CablesNeeded(pc).Contains("gpu") && !pc.Cables.Contains("gpu"), "cable-drive" => pc.Has("drive0") && !pc.Cables.Contains("drive0"),
                "deadgpu" => pc.Part("gpu") is { } g && w.U(g.Unit).Defect == Defect.Dead, "loosegpu" => pc.Part("gpu") is { Loose: true }, _ => true,
            };
            for (int i = 0; i < 60 && !Real(); i++) { w.S.Pcs.Remove(pc); w.S.Jobs.RemoveAll(j => j.Pc == pc.Id); pc = w.BringPc(fault); }
            Assert.True(Real(), $"no PC with the fault {fault} came");
            var said = w.Diagnose(pc);
            Assert.True(said != null && slot.Split('|').Contains(said.Value.Slot), $"{fault}: the tester says {said}");
            w.S.Pcs.Remove(pc); w.S.Jobs.RemoveAll(j => j.Pc == pc.Id);
        }
        foreach (var (fault, slot) in new[] { ("deadbattery", "battery"), ("deaddisplay", "display"), ("deadkeyboard", "keyboard"), ("deadram", "ramA"), ("looseram", "ramA"), ("deaddrive", "m2a"), ("corrupt", ""), ("virus", ""), ("dust", "cooler"), ("paste", "cooler"), ("deadcooler", "cooler"), ("fanplug", "cooler"), ("cable-screen", "display") })
        {
            var pc = w.BringLaptop(fault);
            var said = w.Diagnose(pc);
            Assert.True(said != null && said.Value.Slot == slot, $"laptop, {fault}: the tester says {said}");
            w.S.Pcs.Remove(pc); w.S.Jobs.RemoveAll(j => j.Pc == pc.Id);
        }
    }
}

public class Equipment_One_press_tapes_and_labels
{
    /// <summary>A packing table wherever the store room has a place for it.</summary>
    static void Table(World w)
    {
        for (float x = 0.8f; x < 5; x += 0.3f)
            for (float z = -13; z < -9; z += 0.3f)
                for (int rot = 0; rot < 4; rot++)
                    if (w.PlaceProblem("PackingTable", x, z, rot) == null) { Assert.Null(w.Do(1, new Cmd(Op.BuyFurniture, rot, X: x, Z: z, S: "PackingTable"))); return; }
    }

    [Fact]
    public void One_press_tapes_and_labels()
    {
        foreach (bool sealer in new[] { false, true })
        {
            var w = Quiet.Shop(6, prepare: Table);
            if (sealer) Assert.Null(w.Do(1, new Cmd(Op.BuyTool, S: "sealer")));
            var o = w.ConjureParcel("mouse-quillon-m1", "standard", "S");
            o.Status = "packing"; o.Taped = false; o.Label = "";
            Assert.Null(w.Do(1, new Cmd(Op.TapeBox, o.Id)));
            Assert.Equal(sealer ? "packed" : "packing", o.Status);
            Assert.Equal(sealer, o.Label != "");
        }
    }
}
