using Godot;
using PCShop.Play;
using PCShop.Sim;

namespace PCShop.UI;

/// <summary>Asks before the day ends and lists what is still open.</summary>
public partial class EndDaySheet(Game g) : Sheet(g)
{
    public override bool Pauses => true;
    protected override float Wide => 600;
    protected override string Title => $"End day {W.S.Day}?";
    protected override string Symbol => "moon";
    protected override float Shade => 0.5f;

    protected override void Fill()
    {
        var s = W.S;
        long fixedCosts = World.Rent[s.Stage] + W.Utilities() + W.WagesToday() + s.Loans.Sum(l => Math.Min(l.PerDay, l.Left)) + (s.Insured ? W.InsuranceFee() : 0), tax = s.Day % 7 == 0 ? Math.Max(0, s.TaxDue) : 0;
        var bill = Ui.Col(5, Line("Rent", Money.Text(World.Rent[s.Stage])), Line("Power, water, internet", Money.Text(W.Utilities())));
        int workers = s.Staff.Count(x => x.Streak > 0);
        if (workers > 0) bill.AddChild(Line($"Wages for {workers}", Money.Text(W.WagesToday())));
        if (s.Insured) bill.AddChild(Line("Insurance", Money.Text(W.InsuranceFee())));
        if (s.Loans.Count > 0) bill.AddChild(Line("Loan payments", Money.Text(s.Loans.Sum(l => Math.Min(l.PerDay, l.Left)))));
        if (tax > 0) bill.AddChild(Line("Sales tax for the week", Money.Text(tax)));
        bill.AddChild(new HSeparator());
        bill.AddChild(Line("In the bank afterwards", Money.Text(s.Cash - fixedCosts - tax), s.Cash - fixedCosts - tax < 0 ? Ui.Bad : null, true));
        Body.AddChild(Ui.Card(bill, 16));
        var open = new List<(string Icon, string Text)>();
        int parcels = s.WebOrders.Count(o => o.Status is "new" or "packing" && o.ShipBy <= s.Day), jobs = s.Jobs.Count(j => j.Status == "open" && j.DueDay <= s.Day), outside = s.Cartons.Count(k => k.Holder == 0 && k.Rack == 0 && k.Z > 0 && k.Units.Count > 0);
        if (parcels > 0) open.Add(("globe", $"{parcels} online {(parcels == 1 ? "order was" : "orders were")} promised for today."));
        if (jobs > 0) open.Add(("wrench", $"{jobs} workshop {(jobs == 1 ? "job is" : "jobs are")} due today. Tomorrow the owner gets a discount."));
        foreach (var q in s.Contracts.Where(q => q.Status == "open" && q.DueDay <= s.Day)) open.Add(("briefcase", $"The order for {q.Company} is not complete. Tomorrow it is too late, and you pay {Money.Text(q.Price * 12 / 100)}."));
        foreach (var l in s.Letters.Where(l => l.EndDay <= s.Day && l.Kind != "inspection")) open.Add(("mail", $"“{W.Read(l).Title}” has no answer yet."));
        if (outside > 0) open.Add(("box", $"{outside} {(outside == 1 ? "carton still stands" : "cartons still stand")} on the pavement."));
        if (open.Count > 0)
        {
            var list = Ui.Col(8);
            foreach (var (icon, text) in open) list.AddChild(Ui.Row(10, Ui.Icon(icon, 19, Ui.Gold), Ui.Label(text, 16, null, false, true).Wide()));
            Body.AddChild(Ui.Card(list, 14, new Color("2b2719"), new Color("5b4d22")));
        }
        Body.AddChild(Ui.Row(10, Ui.Spring(), Ui.Button("Not yet", () => G.Close(this)), Ui.Button("End the day", () => G.Do(Op.EndDay), "main", "moon")));
    }
}

/// <summary>What yesterday brought, shown in the morning.</summary>
public partial class DaySummary(Game g) : Sheet(g)
{
    public override bool Pauses => true;
    protected override float Wide => 1120;
    protected override string Title => $"Day {W.S.Days[^1].Day} is done";
    protected override string Symbol => "trend";
    protected override float Shade => 0.6f;

    protected override void Fill()
    {
        var d = W.S.Days[^1];
        var before = W.S.Days.Count > 1 ? W.S.Days[^2] : null;
        long income = Computer.Income(d), profit = Computer.Profit(d);
        string Than(double now, double was) => before == null ? "" : now >= was ? "more than the day before" : "less than the day before";
        Body.AddChild(Ui.Row(12,
            Tile("Income", Money.Round(income), before == null ? "Your first day" : Than(income, Computer.Income(before))),
            Tile("Profit", Money.Round(profit), profit >= 0 ? "after goods and running costs" : "Costs were higher than income", profit >= 0 ? Ui.Good : Ui.Bad),
            Tile("Visitors", d.Visitors.ToString(), d.Visitors == 0 ? "" : $"{d.Buyers} bought something ({100 * d.Buyers / Math.Max(1, d.Visitors)} %)"),
            Tile("Items sold", d.UnitsSold.ToString(), d.WebOrders > 0 ? $"and {d.WebOrders} online orders" : ""),
            Tile("Happy customers", d.Rated == 0 ? "—" : $"{d.Satisfaction / d.Rated:0} %", "")));
        var left = Ui.Col(10, Ui.Label("Money", 18, null, true));
        void Add(string name, long cents) { if (cents != 0) left.AddChild(Line(name, Money.Round(cents), cents < 0 ? Ui.Soft : null)); }
        long M(string k) => d.Money.GetValueOrDefault(k);
        Add("Sales in the shop", M("sales")); Add("Online sales", M("online")); Add("Workshop", M("services")); Add("Company orders", M("contracts")); Add("Cost of the goods", -d.CostOfGoods); Add("Rent, power, internet", M("rent") + M("utilities")); Add("Wages", M("wages")); Add("Repairs, fines, insurance", M("repairs") + M("penalty") + M("insurance") + M("claims")); Add("Everything else", M("shipping") + M("refunds") + M("scrap") + M("tax") + M("marketing") + M("till"));
        left.AddChild(new HSeparator());
        left.AddChild(Line("Profit", Money.Round(profit), profit >= 0 ? Ui.Good : Ui.Bad, true));
        if (d.Stolen > 0) left.AddChild(Ui.Label($"{(d.Stolen == 1 ? "One item was" : $"{d.Stolen} items were")} stolen. The loss of {Money.Round(d.StolenValue)} is part of the cost of the goods.", 14, Ui.Coral, false, true));
        long bought = M("stock") + M("tradein");
        if (bought != 0) left.AddChild(Ui.Label($"New stock for {Money.Round(-bought)} was paid as well.", 14, Ui.Faint, false, true));
        left.AddChild(Line("In the bank", Money.Round(d.Cash), d.Cash < 0 ? Ui.Bad : null, true));
        var mid = Ui.Col(8, Ui.Label("Best sellers", 18, null, true));
        foreach (var (id, n) in d.SoldByProduct.OrderByDescending(x => x.Value).ThenByDescending(x => W.Data.P(x.Key).BasePriceCents).Take(5)) mid.AddChild(Ui.Row(10, Ui.Photo(id, 40), Ui.Line1(W.Data.P(id).Name, 16), Ui.Label("× " + n, 17, null, true)));
        if (d.SoldByProduct.Count == 0) mid.AddChild(Ui.Label("Nothing was sold.", 16, Ui.Soft));
        var right = Ui.Col(8, Ui.Label("What could be better", 18, null, true));
        var lost = Computer.Lost([d]).Take(4).ToList();
        foreach (var (reason, cat, n) in lost) right.AddChild(Ui.Row(10, Ui.Label(n.ToString(), 20, Ui.Coral, true).Min(26).Right(), Ui.Col(-3, Ui.Line1(reason, 16), cat == "" ? null : Ui.Line1(GameData.CategoryName(cat), 14, Ui.Soft)).Wide()));
        if (lost.Count == 0) right.AddChild(Ui.Label("Nobody left disappointed. Well done!", 16, Ui.Soft, false, true));
        foreach (var r in W.S.Reviews.Where(r => r.Day == d.Day).Reverse().Take(2)) right.AddChild(Ui.Card(Ui.Col(4, Ui.Row(8, Ui.Stars(r.Stars, 14), Ui.Line1(r.Name, 14, Ui.Soft)), Ui.Label(r.Text, 15, null, false, true)), 10));
        Body.AddChild(Ui.Row(14, Ui.Card(left, 16).Wide(), Ui.Card(mid, 16).Wide(), Ui.Card(right, 16).Wide()));
        var today = Ui.Row(14, Ui.Icon(W.S.Weather switch { "sun" => "sun", "snow" => "cloud", "rain" or "storm" => "rain", _ => "cloud" }, 26, Ui.Gold));
        var news = W.S.News.Where(n => n.Day == W.S.Day).OrderBy(n => n.Shows == "").ToList();
        int arriving = W.S.Orders.Count(o => !o.Arrived && o.DueDay == W.S.Day);
        if (news.Count > 0 && news[0].Shows != "") today.AddChild(Ui.Photo(news[0].Shows, 58));
        today.AddChild(Ui.Col(0, Ui.Label($"{W.Weekday}, day {W.S.Day}: {W.S.Weather switch { "sun" => "sunny", "cloud" => "cloudy", "rain" => "rainy", "storm" => "stormy", _ => "snow" }}{(arriving > 0 ? $", {arriving} {(arriving == 1 ? "delivery" : "deliveries")} expected" : "")}", 17, null, true), news.Count > 0 ? Ui.Label($"News: {news[0].Title}. {news[0].Text}", 15, Ui.Soft, false, true) : Ui.Label("The clock stands still until you open the shop.", 15, Ui.Soft)).Wide());
        today.AddChild(Ui.Button("Start the day", () => G.Close(this), "main", "sun").Mid());
        Body.AddChild(Ui.Card(today, 16, new Color("17272a"), new Color("2b4b4c")));
    }

    private static Control Tile(string label, string value, string under, Color? tone = null) => Ui.Card(Ui.Col(-1, Ui.Label(label, 15, Ui.Soft), Ui.Label(value, 28, tone, true), Ui.Label(under, 13, Ui.Faint, false, true)), 14).Wide();
}

/// <summary>The end of a career without money.</summary>
public partial class Bankrupt(Game g) : Sheet(g)
{
    public override bool Pauses => true;
    public override bool CanClose => false;
    protected override float Wide => 620;
    protected override string Title => "The shop has to close";
    protected override string Symbol => "sad";
    protected override float Shade => 0.8f;

    protected override void Fill()
    {
        Body.AddChild(Ui.Label($"{W.S.ShopName} could not pay its bills for five days in a row, and the bank will not help again. After {W.S.Day} days the lights go out.", 18, Ui.Soft, false, true));
        Body.AddChild(Ui.Card(Ui.Col(6, Line("Items sold", W.Counted("sold").ToString("N0")), Line("Workshop jobs", W.Counted("jobs").ToString("N0")), Line("Rating", $"{W.S.Rating:0.0} stars"), Line("Level reached", W.S.Level.ToString())), 16));
        Body.AddChild(Ui.Label("An older save still has the shop running. It may help to order less, or to raise some prices.", 16, Ui.Soft, false, true));
        Body.AddChild(Ui.Row(10, Ui.Spring(), Ui.Button("To the main menu", () => App.I.ToMenu(), "main", "home")));
    }
}
