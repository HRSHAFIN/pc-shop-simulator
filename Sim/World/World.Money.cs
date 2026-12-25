namespace PCShop.Sim;

public sealed record Campaign(string Id, string Name, string Text, long Price, int Days, double Visitors, int Level);
public sealed record LoanOffer(string Id, string Name, long Amount, double Interest, int Days, int Level);
public sealed record Goal(string Title, string Hint, string Counter, int Target, long Reward, int Xp);

// Money, the end of the day, levels and goals.
public sealed partial class World
{
    /// <summary>Sales tax on top of the price before tax.</summary>
    public double TaxRate => S.TaxPercent / 100.0;
    /// <summary>The tax contained in an amount that a customer pays.</summary>
    public long TaxIn(long cents) => (long)Math.Round(cents * TaxRate / (1 + TaxRate));
    public static readonly long[] Rent = [0, 9000, 19000, 26000];

    private void Book(long cents, string kind, string note)
    {
        S.Cash += cents;
        S.Today.Money[kind] = S.Today.Money.GetValueOrDefault(kind) + cents;
        S.Ledger.Add(new LedgerEntry { Day = S.Day, Kind = kind, Cents = cents, Note = note });
        if (S.Ledger.Count > 400) S.Ledger.RemoveRange(0, 100);
    }

    private void Pay(long cents, string kind, string note) => Book(-cents, kind, note);
    private void Earn(long cents, string kind, string note) => Book(cents, kind, note);

    /// <summary>Takes money from a customer. Part of it is sales tax, owed at the end of the week.</summary>
    private void EarnTaxed(long cents, string kind, string note)
    {
        Book(cents, kind, note);
        S.TaxDue += TaxIn(cents);
    }

    public static readonly Campaign[] Campaigns =
    [
        new("flyers", "Flyers", "Handed out at the station.", 6_000, 2, 1.18, 1), new("radio", "Local radio", "A cheerful spot every morning.", 22_000, 4, 1.30, 3),
        new("social", "Social media", "Short films from the workshop.", 38_000, 6, 1.38, 4), new("billboard", "Billboard", "You cannot miss it at the ring road.", 90_000, 10, 1.50, 6),
        new("evening", "Gaming evening", "Gamers from all over town come to play at your demo stations from 17:00. They are in the mood to buy.", 20_000, 1, 1.05, 4),
    ];

    private string? StartAds(in Cmd c, bool apply)
    {
        string id = c.S;
        var a = Array.Find(Campaigns, x => x.Id == id);
        if (a == null) return "Unknown campaign.";
        if (S.AdDaysLeft > 0) return "A campaign is already running.";
        if (S.Level < a.Level && !S.Sandbox) return $"Unlocks at level {a.Level}.";
        if (S.Cash < a.Price) return $"You need {Det.Money(a.Price)}.";
        if (id == "evening" && !S.Furniture.Exists(f => Data.F(f.Def).Kind == "demo")) return "You need a gaming demo station.";
        if (!apply) return null;
        Pay(a.Price, "marketing", a.Name);
        S.AdCampaign = a.Id;
        S.AdDaysLeft = a.Days;
        if (id == "evening")
        {
            // Today when the day has not begun, otherwise tomorrow.
            S.EventDay = S.Phase == Phase.Morning ? S.Day : S.Day + 1;
            S.AdDaysLeft = S.EventDay - S.Day + 1;
            Note($"The gaming evening is {(S.EventDay == S.Day ? "today" : "tomorrow")} from 17:00.", "good");
        }
        return null;
    }

    public static readonly LoanOffer[] LoanOffers =
    [
        new("small", "Starter loan", 300_000, 0.08, 14, 1), new("medium", "Business loan", 1_000_000, 0.12, 28, 3), new("large", "Growth loan", 3_000_000, 0.16, 42, 6),
    ];

    private string? TakeLoan(in Cmd c, bool apply)
    {
        string id = c.S;
        var l = Array.Find(LoanOffers, x => x.Id == id);
        if (l == null) return "Unknown loan.";
        if (S.Level < l.Level && !S.Sandbox) return $"Unlocks at level {l.Level}.";
        if (S.Loans.Exists(x => x.Name == l.Name)) return "Pay this loan back first.";
        if (S.Loans.Count >= 2) return "The bank will not lend you more.";
        if (!apply) return null;
        long owed = (long)(l.Amount * (1 + l.Interest));
        S.Loans.Add(new Loan { Name = l.Name, Left = owed, PerDay = owed / l.Days + 1, Rate = l.Interest });
        Earn(l.Amount, "loan", l.Name);
        return null;
    }

    private string? RepayLoan(in Cmd c, bool apply)
    {
        if (c.A < 0 || c.A >= S.Loans.Count) return "No such loan.";
        var l = S.Loans[c.A];
        if (S.Cash < l.Left) return $"You need {Det.Money(l.Left)}.";
        if (!apply) return null;
        Pay(l.Left, "loan", l.Name);
        S.Loans.RemoveAt(c.A);
        return null;
    }

    /// <summary>Electricity, water and internet for one day.</summary>
    public long Utilities()
    {
        return 1500 + (long)(Load() / 1000.0 * 11 * 32);
    }

    // ---- the end of the day

    private string? EndDay(bool apply)
    {
        if (S.Phase == Phase.Open) return "Close the shop first.";
        if (S.Phase == Phase.Closing) return "There are still customers in the shop.";
        if (S.Phase == Phase.Morning) return "The day has not started yet.";
        if (!apply) return null;
        Pay(Rent[S.Stage], "rent", "Rent");
        Pay(Utilities(), "utilities", "Power, water, internet");
        PayStaff();
        if (S.Insured) Pay(InsuranceFee(), "insurance", "Harbourline Insurance");
        for (int i = S.Loans.Count - 1; i >= 0; i--)
        {
            var l = S.Loans[i];
            long due = Math.Min(l.PerDay, l.Left);
            Pay(due, "loan", l.Name);
            l.Left -= due;
            if (l.Left <= 0) { S.Loans.RemoveAt(i); Note($"{l.Name} is paid off.", "good"); }
        }
        if (S.Day % 7 == 0 && S.TaxDue > 0) { Pay(S.TaxDue, "tax", "Sales tax"); S.TaxDue = 0; }
        if (S.AdDaysLeft > 0 && --S.AdDaysLeft == 0) { if (S.AdCampaign != "evening") Note("Your advertising campaign has ended."); S.AdCampaign = ""; }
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
        if (S.Cash >= 0 || S.Sandbox) { S.DebtDays = 0; return; }
        S.DebtDays++;
        Pay(500 + -S.Cash / 400, "loan", "Overdraft interest");
        if (S.DebtDays == 1) Note("Your account is overdrawn. The bank gives you five days.", "bad");
        if (S.DebtDays < 5) return;
        if (!S.Loans.Exists(l => l.Name == "Emergency loan") && Counted("rescued") == 0)
        {
            long amount = -S.Cash + 150_000;
            S.Loans.Add(new Loan { Name = "Emergency loan", Left = (long)(amount * 1.2), PerDay = (long)(amount * 1.2 / 30) + 1, Rate = 0.2 });
            Earn(amount, "loan", "Emergency loan");
            Count("rescued");
            S.DebtDays = 0;
            Note("The bank grants an emergency loan. There will not be a second one.", "warn");
            return;
        }
        Say("bankrupt");
    }

    // ---- experience

    public static readonly int[] LevelXp = [0, 0, 140, 420, 900, 1650, 2800, 4400, 6600, 9600, 13500];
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
    public List<string> NewAt(int level)
    {
        var list = new List<string>();
        foreach (var s in Suppliers) if (s.Level == level) list.Add(s.Name);
        if (level == WebLevel) list.Add("Online store");
        if (level == BuildLevel) list.Add("Custom PC orders");
        if (level == StaffLevel) list.Add("Hiring staff");
        if (level == LoyaltyLevel) list.Add("Loyalty cards");
        if (level == TradeLevel) list.Add("Used parts from customers");
        if (level == ContractLevel) list.Add("Company orders");
        foreach (var e in Expansions) if (e.Level == level) list.Add(e.Name);
        foreach (var t in Tools) if (t.Level == level) list.Add(t.Name);
        foreach (var f in Data.Furniture) if (f.UnlockLevel == level && level > 1) list.Add(f.Name);
        int n = Data.Products.Count(p => p.UnlockLevel == level && Launched(p));
        if (n > 0) list.Insert(Math.Min(1, list.Count), $"{n} new products");
        return list;
    }

    // ---- goals

    public static readonly Goal[] Goals =
    [
        new("Fill the shelves", "Pick up a carton from the stock rack in the back room, carry it to a shelf and click to place the boxes.", "stocked", 12, 5_000, 20),
        new("Check a price", "Use the shop computer in the back room, or click a price tag. Close to the market price sells best.", "priced", 1, 2_000, 10),
        new("Open the shop", "Turn the sign next to the front door.", "opened", 1, 0, 10),
        new("Serve three customers", "Stand at the till, scan every item, then take the money.", "sales", 3, 5_000, 20),
        new("Order new stock", "Open Suppliers on the shop computer. City Parts Depot delivers the same day.", "orders", 1, 5_000, 20),
        new("Help someone choose", "A question mark over a shopper means they need advice. Talk to them.", "advice", 1, 5_000, 20),
        new("Finish the first day", "Close the shop in the evening and end the day on the shop computer.", "days", 1, 10_000, 20),
        new("Repair a PC", "Accept a repair at the counter, take the PC from the job shelf to the workbench, find the fault and fix it.", "repairs", 1, 15_000, 40),
        new("Build a PC to order", "From level 2, customers order complete PCs. Bring the parts to the workbench.", "builds", 1, 20_000, 50),
        new("Open the online store", "From level 3. You will need a packing table.", "webopen", 1, 10_000, 40),
        new("Send three parcels", "Pack orders carefully: right box, padding, tape, label. The courier comes at 12:00 and 17:00.", "shipped", 3, 15_000, 40),
        new("Hire your first employee", "A cashier or a stock clerk gives you time for other things.", "hired", 1, 10_000, 40),
        new("Buy a used part", "From level 3, people come to the service counter to sell parts. Test the part first, then make an offer.", "tradeins", 1, 10_000, 40),
        new("Collect ten five-star reviews", "Fair prices, short queues, good advice and a nice shop make people happy.", "five", 10, 40_000, 80),
        new("Rent the unit next door", "From level 4, on the shop computer under Shop.", "stage", 2, 50_000, 100),
        new("Deliver a company order", "From level 4, on the Companies page: accept an order, set the goods aside, and hand them over at the counter.", "contracts", 1, 50_000, 100),
        new("Win twenty regular customers", "Whoever is really happy comes back. Loyalty cards on the Reviews page help.", "regulars", 20, 60_000, 120),
        new("Promote an employee", "Whoever reaches skill 6 can take on more. Practice and courses help; see Staff on the shop computer.", "promoted", 1, 40_000, 100),
        new("Sell 500 items", "Keep the shelves full and find out what your customers miss.", "sold", 500, 80_000, 150),
        new("Complete twenty workshop jobs", "Repairs and builds bring regular customers.", "jobs", 20, 100_000, 200),
    ];

    private void CheckGoals()
    {
        S.Counters["opened"] = S.Phase == Phase.Open || S.Day > 1 ? 1 : Counted("opened");
        S.Counters["stage"] = S.Stage;
        if (S.Goal >= Goals.Length) return;
        var g = Goals[S.Goal];
        if (Counted(g.Counter) < g.Target) return;
        S.Goal++;
        if (g.Reward > 0) Earn(g.Reward, "reward", g.Title);
        AddXp(g.Xp);
        Say("goal", S.Goal, 0, 0, 0, g.Title, g.Reward);
    }

    private string? SkipGoals(bool apply) { if (apply) S.Goal = Goals.Length; return null; }
}
