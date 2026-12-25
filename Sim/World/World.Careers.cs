namespace PCShop.Sim;

// What employees get done, what they deserve, and how they move up.
public sealed partial class World
{
    public const int SeniorSkill = 6, SeniorDays = 5;
    public const double SeniorRaise = 1.15;

    public static string TitleOf(Staff s) => s.Rank == 0 ? RoleOf(s.Role).Name : s.Role == "manager" ? "General manager" : "Senior " + RoleOf(s.Role).Name.ToLowerInvariant();
    private static string NextTitle(Staff s) => s.Role == "manager" ? "general manager" : "senior " + RoleOf(s.Role).Name.ToLowerInvariant();

    /// <summary>What somebody with this job, skill and rank usually earns a day.</summary>
    public static long FairWage(Staff s) => (long)(RoleOf(s.Role).Wage * (0.72 + 0.075 * s.Skill) * (s.Rank > 0 ? SeniorRaise : 1) / 100) * 100;

    /// <summary>What a job produces, for one and for many.</summary>
    public static string Output(Staff s, int n) => s.Role switch
    {
        "cashier" => n == 1 ? "customer served" : "customers served", "stocker" => n == 1 ? "item put on a shelf" : "items put on shelves", "technician" => n == 1 ? "PC finished" : "PCs finished", "packer" => n == 1 ? "parcel packed" : "parcels packed",
        "adviser" => n == 1 ? "customer advised" : "customers advised", "driver" => n == 1 ? "parcel delivered" : "parcels delivered", _ => n == 1 ? "order placed" : "orders placed",
    };

    private static void Worked(Staff s, int n = 1) { s.Done += n; s.DoneInAll += n; }

    /// <summary>Counts an action of an employee when it finishes a piece of their work.</summary>
    private void Credit(int actor, in Cmd c)
    {
        if (StaffById(actor) is { } s && s.Role switch
        {
            "cashier" => c.Op is Op.TakePayment or Op.HandOver or Op.ReturnChoice or Op.AcceptJob or Op.DeclineJob || c.Op == Op.TradeIn && c.B != 3,
            "stocker" => c.Op == Op.StockUnit, "packer" => c.Op == Op.PrintLabel, "adviser" => c.Op is Op.Advise or Op.Haggle or Op.Confront, _ => false,
        }) Worked(s);
    }

    /// <summary>Whether somebody has something to do right now. Counted every ten seconds.</summary>
    private bool Occupied(Staff s) => s.Role switch { "cashier" => TillById(s.Target) is { Customer: not 0 } t && t.Staff == s.Id, "adviser" => s.Target != 0 || s.Task == "thief", _ => s.Task != "" };

    /// <summary>How much of the working time was spent on work, in percent, or -1 while there is too little to tell. For the manager it means nothing.</summary>
    public static int LoadOf(Staff s) => s.Role == "manager" ? -1 : s.Shift >= 12 ? 100 * s.Busy / s.Shift : s.LastLoad;

    /// <summary>A senior at work teaches everybody who does the same job.</summary>
    private bool Mentored(Staff s) => S.Staff.Exists(o => o != s && o.Rank > 0 && o.Working && o.Role == s.Role && o.Skill > s.Skill);

    /// <summary>An honest judgement in one sentence. Tone: -1 something is wrong, 0 neutral, 1 good.</summary>
    public (string Text, int Tone) Verdict(Staff s)
    {
        string job = RoleOf(s.Role).Name.ToLowerInvariant();
        int load = LoadOf(s);
        if (s.Morale < 30) return ("Thinks about leaving. A raise or more free days would help.", -1);
        if (s.Streak > 7) return ($"Has worked {s.Streak} days without a break and gets tired.", -1);
        if (s.Wage < FairWage(s) * 0.9) return ($"Others with this skill earn {Det.Money(FairWage(s))} a day.", -1);
        if (Check(1, new Cmd(Op.Promote, s.Id)) == null) return ($"Ready to become {NextTitle(s)}.", 1);
        if (load >= 88) return ($"Can hardly keep up. A second {job} would help.", -1);
        if (load is >= 0 and < 18 && S.Day > s.HiredDay) return ("Has little to do.", 0);
        return s.Skill >= 8 ? ("One of the best in town.", 1) : s.Skill >= 5 ? ("Works well and quickly.", 1) : s.Skill >= 3 ? ("Does good, steady work.", 0) : ("Still learning.", 0);
    }

    /// <summary>Gives somebody more responsibility: faster work, fewer slips, and colleagues in the same job learn twice as quickly. A employee.</summary>
    private string? Promote(in Cmd c, bool apply)
    {
        if (StaffById(c.A) is not { } s) return "They no longer work here.";
        if (s.Rank > 0) return $"{s.Name.Split(' ')[0]} is {TitleOf(s).ToLowerInvariant()} already.";
        if (s.Skill < SeniorSkill) return $"Needs a skill of {SeniorSkill} for a promotion.";
        if (S.Day - s.HiredDay < SeniorDays) return $"Can be promoted after {SeniorDays} days in your shop.";
        if (!apply) return null;
        s.Rank = 1;
        s.Wage = (long)(s.Wage * SeniorRaise / 100) * 100;
        s.Morale = Math.Min(100, s.Morale + 22);
        Count("promoted");
        Say("promoted", s.Id, 0, 0, 0, s.Name);
        return null;
    }

    /// <summary>Closes the books of the last day of work.</summary>
    private static void SumUp(Staff s)
    {
        if (s.Shift == 0) return;
        s.LastLoad = 100 * s.Busy / s.Shift; s.LastDone = s.Done;
        s.Done = s.Busy = s.Shift = 0;
    }

    /// <summary>The mood somebody settles at: free time counts most, then whether the pay is right.</summary>
    private static double Contentment(Staff s)
    {
        double free = FreeDays(s) switch { 0 => 44, 1 => 58, 2 => 66, _ => 69 }, pay = (double)s.Wage / FairWage(s) - 1;
        return free + (pay < 0 ? Math.Max(-14, pay * 60) : Math.Min(6, pay * 30));
    }
}
