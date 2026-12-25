using PCShop.Sim;

namespace Shop.Tests;

public class Career_Results_are_counted_and_judged
{
    internal static Staff Hire(World w, string role, int skill, long wage = 0)
    {
        w.S.Applicants.Add(new Staff { Id = ++w.S.NextId, Name = "Rowan Test", Role = role, Skill = skill, Wage = new(wage), Speed = 1.5f });
        if (wage == 0) w.S.Applicants[^1].Wage = w.FairWage(w.S.Applicants[^1]);
        Assert.Null(w.Do(1, new Cmd(Op.Hire, w.S.NextId)));
        return w.S.Staff[^1];
    }

    [Fact]
    public void Results_are_counted_and_judged()
    {
        var w = Lab.New(5);
        w.S.Cash = new Taka(10_800_000); w.S.Level = 6; w.S.Xp = w.LevelXp[6];
        var bot = new World.Bot(w) { Hires = false, Expands = false, HandsOff = true };
        var till = Hire(w, "cashier", 4); var clerk = Hire(w, "stocker", 4); var tech = Hire(w, "technician", 7); var packer = Hire(w, "packer", 4); var adviser = Hire(w, "adviser", 4); var boss = Hire(w, "manager", 4);
        while (w.S.Day <= 5) { bot.Step(); w.Step(); w.Events.Clear(); }
        Assert.Empty(bot.Refused);
        foreach (var s in new[] { till, clerk, packer, adviser })
        {
            Assert.True(s.DoneInAll > 0, $"{s.Role} has done nothing in five days");
            Assert.InRange(World.LoadOf(s), 0, 100);
            Assert.False(w.Verdict(s).Text.Empty);
        }
        Assert.True(clerk.DoneInAll > till.DoneInAll / 3, $"{clerk.DoneInAll} shelved, {till.DoneInAll} served");
        Assert.Equal(-1, World.LoadOf(boss));
        // The books of a day close in the morning; the day's figures start again at zero.
        Assert.True(clerk.LastDone + till.LastDone > 0 && clerk.Shift < 20);
        Assert.True(World.Load(DataTests.Data, w.Save()).S.Staff.Find(s => s.Id == clerk.Id)!.DoneInAll == clerk.DoneInAll);
    }

    [Fact]
    public void Low_pay_and_no_free_time_are_noticed()
    {
        var w = Quiet.Shop();
        var poor = Hire(w, "stocker", 7, 540); var fair = Hire(w, "stocker", 7);
        Assert.Contains("earn", w.Verdict(poor).Text);
        Assert.Equal(-1, w.Verdict(poor).Tone);
        Assert.NotEqual(-1, w.Verdict(fair).Tone);
        for (int i = 0; i < 12; i++) Quiet.NextDay(w);
        Assert.True(poor.Morale < fair.Morale - 2, $"underpaid {poor.Morale:0.0}, paid well {fair.Morale:0.0}");
        for (int i = 0; i < 6; i++) Assert.Null(w.Do(1, new Cmd(Op.Raise, poor.Id)));
        Assert.DoesNotContain("earn", w.Verdict(poor).Text);
    }
}

public class Career_Who_is_good_can_become_senior
{
    [Fact]
    public void Who_is_good_can_become_senior()
    {
        var w = Quiet.Shop();
        var one = Career_Results_are_counted_and_judged.Hire(w, "cashier", World.SeniorSkill - 1); var other = Career_Results_are_counted_and_judged.Hire(w, "cashier", 2);
        Assert.Contains("skill", w.Do(1, new Cmd(Op.Promote, one.Id))!);
        Assert.Null(w.Do(1, new Cmd(Op.Train, one.Id)));
        Assert.Contains("days", w.Do(1, new Cmd(Op.Promote, one.Id))!);
        for (int i = 0; i < World.SeniorDays; i++) Quiet.NextDay(w);
        Assert.Contains("Ready", w.Verdict(one).Text);
        var wage = one.Wage; double mood = one.Morale;
        Assert.Null(w.Do(1, new Cmd(Op.Promote, one.Id)));
        Assert.Equal("Senior cashier", World.TitleOf(one));
        Assert.True(one.Wage > wage && one.Morale > mood && one.Wage >= w.FairWage(one) * 0.9);
        Assert.NotNull(w.Check(1, new Cmd(Op.Promote, one.Id)));
        // Another job starts at the bottom again, with the pay of an ordinary employee.
        Assert.Null(w.Do(1, new Cmd(Op.SetRole, one.Id, S: "stocker")));
        Assert.Equal(("Stock clerk", 0), (World.TitleOf(one).ToString(), one.DoneInAll));
        Assert.True(one.Wage < wage * 1.1);
        Assert.Equal("Cashier", World.TitleOf(other));
    }

    [Fact]
    public void Colleagues_learn_twice_as_fast_from_a_senior()
    {
        int Learnt(int rank)
        {
            var w = Lab.New(9);
            w.S.Level = 5; w.S.Cash = new Taka(10_800_000);
            var senior = Career_Results_are_counted_and_judged.Hire(w, "stocker", 8); var young = Career_Results_are_counted_and_judged.Hire(w, "stocker", 2);
            senior.Rank = rank;
            Assert.Null(w.Do(1, new Cmd(Op.PlaceOrder, S: "cityparts|mouse-quillon-m1*6,cable-oakline-hdmi*6")));
            Assert.Null(w.Do(1, new Cmd(Op.OpenShop)));
            for (int i = 0; i < 4000; i++) w.Step();
            return young.Xp;
        }
        int alone = Learnt(0), taught = Learnt(1);
        Assert.True(taught > alone * 1.5, $"{taught} with a senior, {alone} without");
    }
}

public class Career_Technicians_wait_for_a_place_on_the_job_shelf
{
    [Fact]
    public void Technicians_wait_for_a_place_on_the_job_shelf()
    {
        var w = Quiet.Shop();
        var s = Career_Results_are_counted_and_judged.Hire(w, "technician", 9);
        // A dead battery, three spare ones, and a job shelf that fills up meanwhile.
        var job = w.JobById(w.BringLaptop("deadbattery").Job)!;
        string spare = w.U(w.PcById(job.Pc)!.Part(job.FaultSlot)!.Unit).Product;
        var lane = w.S.Furniture.SelectMany(f => f.Lanes).First();
        for (int i = 0; i < 3; i++) { int u = w.Conjure(spare, 1); w.HandOf(1).Units.Remove(u); lane.Units.Add(u); w.U(u).At = Place.Lane; w.U(u).AtId = lane.Id; }
        Assert.True(Quiet.Until(w, () => w.PcById(job.Pc)!.Bench != 0, 3000), "never started");
        var blockers = new List<Pc>();
        while (w.FreeJobSlot() is { } free) { var p = new Pc { Id = ++w.S.NextId, Shelf = free.Shelf, Slot = free.Slot }; w.S.Pcs.Add(p); blockers.Add(p); }
        Assert.True(Quiet.Until(w, () => s.Status.Is("staff.job-shelf-is-full"), 6000), "never finished: " + s.Status.ToString());
        for (int i = 0; i < 1500; i++) w.Step();
        Assert.Equal("open", job.Status);
        Assert.Equal(2, lane.Units.Count(u => w.U(u).Product == spare)); // one spare part, not one every few seconds
        Assert.Equal(1, s.DoneInAll);
        foreach (var p in blockers) w.S.Pcs.Remove(p);
        Assert.True(Quiet.Until(w, () => job.Status == "done", 200), "never put on the shelf");
        Quiet.Books(w);
    }
}
