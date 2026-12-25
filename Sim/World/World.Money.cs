namespace PCShop.Sim;

// Money, the end of the day, levels and goals.
public sealed partial class World
{
    /// <summary>Sales tax on top of the price before tax.</summary>
    public double TaxRate => S.TaxPercent / 100.0;
    /// <summary>The tax contained in an amount that a customer pays.</summary>
    public Taka TaxIn(Taka t) => t * (TaxRate / (1 + TaxRate));
    /// <summary>What the shop keeps of an amount that a customer pays.</summary>
    public Taka Net(Taka t) => t - TaxIn(t);
    public Economy Economy => Data.Economy;
    /// <summary>What the rooms cost each day.</summary>
    public Taka Rent => Economy.Rent[S.Stage];

    private void Book(Taka amount, string kind, Msg note)
    {
        S.Cash += amount;
        S.Today.Money[kind] = S.Today.Money.GetValueOrDefault(kind) + amount;
        S.Ledger.Add(new LedgerEntry { Day = S.Day, Kind = kind, Amount = amount, Note = note });
        if (S.Ledger.Count > 400) S.Ledger.RemoveRange(0, 100);
    }

    private void Pay(Taka amount, string kind, Msg note) => Book(-amount, kind, note);
    private void Earn(Taka amount, string kind, Msg note) => Book(amount, kind, note);
    private void Pay(Taka amount, string kind, string who) => Book(-amount, kind, Msg.Plain(who));
    private void Earn(Taka amount, string kind, string who) => Book(amount, kind, Msg.Plain(who));

    /// <summary>Takes money from a customer. Part of it is sales tax, owed at the end of the week.</summary>
    private void EarnTaxed(Taka amount, string kind, Msg note)
    {
        Book(amount, kind, note);
        S.TaxDue += TaxIn(amount);
    }

    private Msg? StartAds(in Cmd c, bool apply)
    {
        string id = c.S;
        var a = Array.Find(Economy.Campaigns, x => x.Id == id);
        if (a == null) return T("money.unknown-campaign");
        if (S.AdDaysLeft > 0) return T("money.a-campaign-is-already-running");
        if (S.Level < a.Level && !S.Sandbox) return T("common.unlocks-at-level", a.Level);
        if (S.Cash < a.Price) return T("common.you-need", a.Price);
        if (id == "evening" && !S.Furniture.Exists(f => Data.F(f.Def).Kind == "demo")) return T("money.you-need-a-gaming-demo");
        if (!apply) return null;
        Pay(a.Price, "marketing", a.Name);
        S.AdCampaign = a.Id;
        S.AdDaysLeft = a.Days;
        if (id == "evening")
        {
            // Today when the day has not begun, otherwise tomorrow.
            S.EventDay = S.Phase == Phase.Morning ? S.Day : S.Day + 1;
            S.AdDaysLeft = S.EventDay - S.Day + 1;
            Note(S.EventDay == S.Day ? T("money.evening-today") : T("money.evening-tomorrow"), "good");
        }
        return null;
    }

    private Msg? TakeLoan(in Cmd c, bool apply)
    {
        string id = c.S;
        var l = Array.Find(Economy.Loans, x => x.Id == id);
        if (l == null) return T("money.unknown-loan");
        if (S.Level < l.Level && !S.Sandbox) return T("common.unlocks-at-level", l.Level);
        if (S.Loans.Exists(x => x.Id == l.Id)) return T("money.pay-this-loan-back-first");
        if (S.Loans.Count >= 2) return T("money.the-bank-will-not-lend");
        if (!apply) return null;
        var owed = l.Amount * (1 + l.Interest);
        S.Loans.Add(new Loan { Id = l.Id, Left = owed, PerDay = owed / l.Days + new Taka(1), Rate = l.Interest });
        Earn(l.Amount, "loan", l.Name);
        return null;
    }

    private Msg? RepayLoan(in Cmd c, bool apply)
    {
        if (c.A < 0 || c.A >= S.Loans.Count) return T("money.no-such-loan");
        var l = S.Loans[c.A];
        if (S.Cash < l.Left) return T("common.you-need", l.Left);
        if (!apply) return null;
        Pay(l.Left, "loan", l.Name);
        S.Loans.RemoveAt(c.A);
        return null;
    }

    /// <summary>Electricity, water and internet for one day.</summary>
    public Taka Utilities() => Economy.Utilities.Base + Taka.Of(Load() / 1000.0 * Economy.Utilities.Hours * Economy.Utilities.PerKwh);

    // ---- the end of the day

    private Msg? EndDay(bool apply)
    {
        if (S.Phase == Phase.Open) return T("money.close-the-shop-first");
        if (S.Phase == Phase.Closing) return T("money.there-are-still-customers-in");
        if (S.Phase == Phase.Morning) return T("money.the-day-has-not-started");
        if (!apply) return null;
        Pay(Rent, "rent", T("money.rent"));
        Pay(Utilities(), "utilities", T("money.power-water-internet"));
        PayStaff();
        if (S.Insured) Pay(InsuranceFee(), "insurance", T("common.harbourline-insurance"));
        for (int i = S.Loans.Count - 1; i >= 0; i--)
        {
            var l = S.Loans[i];
            var due = Taka.Min(l.PerDay, l.Left);
            Pay(due, "loan", l.Name);
            l.Left -= due;
            if (l.Left <= Taka.Zero) { S.Loans.RemoveAt(i); Note(T("money.is-paid-off", l.Name), "good"); }
        }
        if (S.Day % 7 == 0 && S.TaxDue > Taka.Zero) { Pay(S.TaxDue, "tax", T("money.sales-tax")); S.TaxDue = Taka.Zero; }
        if (S.AdDaysLeft > 0 && --S.AdDaysLeft == 0) { if (S.AdCampaign != "evening") Note(T("money.your-advertising-campaign-has-ended")); S.AdCampaign = ""; }
        CheckDebt();
        S.Today.Cash = S.Cash;
        S.Days.Add(S.Today);
        if (S.Days.Count > 120) S.Days.RemoveAt(0);
        Say("dayend", S.Day);

        S.PowerOut = false;
        S.Day++;
        S.Today = new DayStats { Day = S.Day };
        S.Phase = Phase.Morning;
        S.Clock = MorningMinute * 10;
        MakeNews();
        MoveMarket(S.Day);
        S.Weather = NextWeather();
        WebMorning();
        JobsMorning();
        ContractsMorning();
        LettersMorning();
        ClaimsMorning();
        StaffMorning();
        ArriveDeliveries();
        S.SoldLog.RemoveAll(s => s.Day < S.Day - 40 || (s.ReturnDay != 0 && s.ReturnDay < S.Day - 1));
        Count("days");
        Say("morning", S.Day);
        return null;
    }

    private string NextWeather()
    {
        int season = (S.Day - 1) / 28 % 4; // spring, summer, autumn, winter
        double roll = _rMisc.NextDouble();
        return season switch
        {
            1 => roll < 0.62 ? "sun" : roll < 0.84 ? "cloud" : roll < 0.95 ? "rain" : "storm", 2 => roll < 0.28 ? "sun" : roll < 0.62 ? "cloud" : roll < 0.92 ? "rain" : "storm",
            3 => roll < 0.30 ? "sun" : roll < 0.62 ? "cloud" : roll < 0.86 ? "snow" : "rain", _ => roll < 0.46 ? "sun" : roll < 0.76 ? "cloud" : "rain",
        };
    }

    private void CheckDebt()
    {
        if (S.Cash >= Taka.Zero || S.Sandbox) { S.DebtDays = 0; return; }
        S.DebtDays++;
        var debt = Economy.Overdraft;
        Pay(debt.Fee + -S.Cash * debt.Share, "loan", T("money.overdraft-interest"));
        if (S.DebtDays == 1) Note(T("money.your-account-is-overdrawn-the", debt.Days), "bad");
        if (S.DebtDays < debt.Days) return;
        if (!S.Loans.Exists(l => l.Id == "rescue") && Counted("rescued") == 0)
        {
            var amount = -S.Cash + debt.RescueExtra;
            S.Loans.Add(new Loan { Id = "rescue", Left = amount * (1 + debt.RescueInterest), PerDay = amount * (1 + debt.RescueInterest) / debt.RescueDays + new Taka(1), Rate = debt.RescueInterest });
            Earn(amount, "loan", T("money.emergency-loan"));
            Count("rescued");
            S.DebtDays = 0;
            Note(T("money.the-bank-grants-an-emergency"), "warn");
            return;
        }
        Say("bankrupt");
    }

    // ---- experience

    public int[] LevelXp => Economy.LevelXp;
    public const int MaxLevel = 10;

    private void AddXp(int xp)
    {
        S.Xp += xp;
        while (S.Level < MaxLevel && S.Xp >= LevelXp[S.Level + 1])
        {
            S.Level++;
            Say("level", S.Level);
        }
    }

    /// <summary>What becomes available at a level, in words.</summary>
    public List<Msg> NewAt(int level)
    {
        var list = new List<Msg>();
        foreach (var s in Suppliers) if (s.Level == level) list.Add(Msg.Plain(s.Name));
        if (level == WebLevel) list.Add(T("money.online-store"));
        if (level == BuildLevel) list.Add(T("money.custom-pc-orders"));
        if (level == StaffLevel) list.Add(T("money.hiring-staff"));
        if (level == LoyaltyLevel) list.Add(T("common.loyalty-cards"));
        if (level == TradeLevel) list.Add(T("money.used-parts-from-customers"));
        if (level == ContractLevel) list.Add(T("money.company-orders"));
        foreach (var e in Economy.Expansions) if (e.Level == level) list.Add(e.Name);
        foreach (var t in Economy.Tools) if (t.Level == level) list.Add(t.Name);
        foreach (var f in Data.Furniture) if (f.UnlockLevel == level && level > 1) list.Add(f.Name);
        int n = Data.Products.Count(p => p.UnlockLevel == level && Launched(p));
        if (n > 0) list.Insert(Math.Min(1, list.Count), T("money.new-products", n));
        return list;
    }

    // ---- goals

    private void CheckGoals()
    {
        S.Counters["opened"] = S.Phase == Phase.Open || S.Day > 1 ? 1 : Counted("opened");
        S.Counters["stage"] = S.Stage;
        if (S.Goal >= Economy.Goals.Length) return;
        var g = Economy.Goals[S.Goal];
        if (Counted(g.Counter) < g.Target) return;
        S.Goal++;
        if (g.Reward > Taka.Zero) Earn(g.Reward, "reward", g.Title);
        AddXp(g.Xp);
        Say("goal", S.Goal, 0, 0, 0, g.Title, g.Reward);
    }

    private Msg? SkipGoals(bool apply) { if (apply) S.Goal = Economy.Goals.Length; return null; }
}
