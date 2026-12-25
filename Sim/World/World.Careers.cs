namespace PCShop.Sim;

// What employees get done, what they deserve, and how they move up.
public sealed partial class World
{
    public const int SeniorSkill = 6, SeniorDays = 5;
    private double SeniorRaise => Data.Staff.SeniorPay;
    /// <summary>The wage of somebody after becoming a senior.</summary>
    public Taka SeniorWage(Staff s) => (s.Wage * SeniorRaise).To(10);

    public static Msg TitleOf(Staff s) => T($"role.{s.Role}.{(s.Rank == 0 ? "name" : "senior")}");
    /// <summary>The title inside a sentence.</summary>
    public static Msg TitleInText(Staff s) => T($"role.{s.Role}.{(s.Rank == 0 ? "in-text" : "senior-in-text")}");
    /// <summary>What somebody is called after a promotion, inside a sentence.</summary>
    public static Msg NextTitle(Staff s) => T($"role.{s.Role}.senior-in-text");

    /// <summary>What somebody with this job, skill and rank usually earns a day.</summary>
    public Taka FairWage(Staff s) => Data.Staff.Wage(s.Role, s.Skill, s.Rank > 0);

    /// <summary>What a job produces, for one and for many.</summary>
    public static Msg Output(Staff s, int n) => T($"role.{s.Role}.output", n);

    /// <summary>The first name of somebody.</summary>
    public static string First(Mover m) => FirstName(m.Name);
    public static string FirstName(string name) => name.Split(' ', 2)[0];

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
    public (Msg Text, int Tone) Verdict(Staff s)
    {
        var job = RoleOf(s.Role).InText;
        int load = LoadOf(s);
        if (s.Morale < 30) return (T("career.thinks-about-leaving-a-raise"), -1);
        if (s.Streak > 7) return (T("career.has-worked-days-without-a", s.Streak), -1);
        if (s.Wage < FairWage(s) * 0.9) return (T("career.others-with-this-skill-earn", FairWage(s)), -1);
        if (Check(1, new Cmd(Op.Promote, s.Id)) == null) return (T("career.ready-to-become", NextTitle(s)), 1);
        if (load >= 88) return (T("career.can-hardly-keep-up-a", job), -1);
        if (load is >= 0 and < 18 && S.Day > s.HiredDay) return (T("career.has-little-to-do"), 0);
        return s.Skill >= 8 ? (T("career.one-of-the-best-in"), 1) : s.Skill >= 5 ? (T("career.works-well-and-quickly"), 1) : s.Skill >= 3 ? (T("career.does-good-steady-work"), 0) : (T("career.still-learning"), 0);
    }

    /// <summary>Gives somebody more responsibility: faster work, fewer slips, and colleagues in the same job learn twice as quickly. A employee.</summary>
    private Msg? Promote(in Cmd c, bool apply)
    {
        if (StaffById(c.A) is not { } s) return T("common.they-no-longer-work-here");
        if (s.Rank > 0) return T("career.is-already", First(s), TitleInText(s));
        if (s.Skill < SeniorSkill) return T("career.needs-a-skill-of-for", SeniorSkill);
        if (S.Day - s.HiredDay < SeniorDays) return T("career.can-be-promoted-after-days", SeniorDays);
        if (!apply) return null;
        s.Rank = 1;
        s.Wage = SeniorWage(s);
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
    private double Contentment(Staff s)
    {
        double free = FreeDays(s) switch { 0 => 44, 1 => 58, 2 => 66, _ => 69 }, pay = s.Wage / FairWage(s) - 1;
        return free + (pay < 0 ? Math.Max(-14, pay * 60) : Math.Min(6, pay * 30));
    }
}
