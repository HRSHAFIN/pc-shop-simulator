using Godot;
using PCShop.Play;
using PCShop.Sim;

namespace PCShop.UI;

/// <summary>Asks before the day ends and lists what is still open.</summary>
public partial class EndDaySheet(Game g) : Sheet(g)
{
    public override bool Pauses => true;
    protected override float Wide => 600;
    protected override string Title => T("report.end-day", W.S.Day);
    protected override string Symbol => "moon";
    protected override float Shade => 0.5f;

    protected override void Fill()
    {
        var s = W.S;
        Taka loans = s.Loans.Sum(l => Taka.Min(l.PerDay, l.Left)), tax = s.Day % 7 == 0 ? Taka.Max(Taka.Zero, s.TaxDue) : Taka.Zero;
        var after = s.Cash - W.Rent - W.Utilities() - W.WagesToday() - loans - (s.Insured ? W.InsuranceFee() : Taka.Zero) - tax;
        var bill = Ui.Col(5, Line(T("common.rent"), Money.Text(W.Rent)), Line(T("common.power-water-internet"), Money.Text(W.Utilities())));
        int workers = s.Staff.Count(x => x.Streak > 0);
        if (workers > 0) bill.AddChild(Line(T("report.wages-for", workers), Money.Text(W.WagesToday())));
        if (s.Insured) bill.AddChild(Line(T("common.insurance"), Money.Text(W.InsuranceFee())));
        if (s.Loans.Count > 0) bill.AddChild(Line(T("report.loan-payments"), Money.Text(loans)));
        if (tax > Taka.Zero) bill.AddChild(Line(T("report.sales-tax-for-the-week"), Money.Text(tax)));
        bill.AddChild(new HSeparator());
        bill.AddChild(Line(T("report.in-the-bank-afterwards"), Money.Text(after), after < Taka.Zero ? Ui.Bad : null, true));
        Body.AddChild(Ui.Card(bill, 16));
        var open = new List<(string Icon, string Text)>();
        int parcels = s.WebOrders.Count(o => o.Status is "new" or "packing" && o.ShipBy <= s.Day), jobs = s.Jobs.Count(j => j.Status == "open" && j.DueDay <= s.Day), outside = s.Cartons.Count(k => k.Holder == 0 && k.Rack == 0 && k.Z > 0 && k.Units.Count > 0);
        if (parcels > 0) open.Add(("globe", T("report.online-promised-for-today", parcels)));
        if (jobs > 0) open.Add(("wrench", T("report.workshop-due-today-tomorrow-the", jobs)));
        foreach (var q in s.Contracts.Where(q => q.Status == "open" && q.DueDay <= s.Day)) open.Add(("briefcase", T("report.the-order-for-is-not", q.Company, World.Penalty(q))));
        foreach (var l in s.Letters.Where(l => l.EndDay <= s.Day && l.Kind != "inspection")) open.Add(("mail", T("report.has-no-answer-yet", W.Read(l).Title)));
        if (outside > 0) open.Add(("box", T("report.on-the-pavement", outside)));
        if (open.Count > 0)
        {
            var list = Ui.Col(8);
            foreach (var (icon, text) in open) list.AddChild(Ui.Row(10, Ui.Icon(icon, 19, Ui.Gold), Ui.Label(text, 16, null, false, true).Wide()));
            Body.AddChild(Ui.Card(list, 14, new Color("2b2719"), new Color("5b4d22")));
        }
        Body.AddChild(Ui.Row(10, Ui.Spring(), Ui.Button(T("report.not-yet"), () => G.Close(this)), Ui.Button(T("common.end-the-day"), () => G.Do(Op.EndDay), "main", "moon")));
    }
}

/// <summary>What yesterday brought, shown in the morning.</summary>
public partial class DaySummary(Game g) : Sheet(g)
{
    public override bool Pauses => true;
    protected override float Wide => 1120;
    protected override string Title => T("report.day-is-done", W.S.Days[^1].Day);
    protected override string Symbol => "trend";
    protected override float Shade => 0.6f;

    protected override void Fill()
    {
        var d = W.S.Days[^1];
        var before = W.S.Days.Count > 1 ? W.S.Days[^2] : null;
        Taka income = Computer.Income(d), profit = Computer.Profit(d);
        string Than(Taka now, Taka was) => before == null ? "" : now >= was ? T("report.more-than-the-day-before") : T("report.less-than-the-day-before");
        Body.AddChild(Ui.Row(12,
            Tile(T("report.income"), Money.Text(income), before == null ? T("common.your-first-day") : Than(income, Computer.Income(before))),
            Tile(T("report.profit"), Money.Text(profit), profit >= Taka.Zero ? T("report.after-goods-and-running-costs") : T("report.costs-were-higher-than-income"), profit >= Taka.Zero ? Ui.Good : Ui.Bad),
            Tile(T("common.visitors"), d.Visitors.ToString(), d.Visitors == 0 ? "" : T("report.bought-something", d.Buyers, 100 * d.Buyers / Math.Max(1, d.Visitors))),
            Tile(T("report.items-sold"), d.UnitsSold.ToString(), d.WebOrders > 0 ? T("report.and-online-orders", d.WebOrders) : ""),
            Tile(T("report.happy-customers"), d.Rated == 0 ? "—" : $"{d.Satisfaction / d.Rated:0} %", "")));
        var left = Ui.Col(10, Ui.Label(T("report.money"), 18, null, true));
        void Add(string name, Taka amount) { if (amount != Taka.Zero) left.AddChild(Line(name, Money.Text(amount), amount < Taka.Zero ? Ui.Soft : null)); }
        Taka M(string k) => d.Money.GetValueOrDefault(k);
        Add(T("common.sales-in-the-shop"), M("sales")); Add(T("common.online-sales"), M("online")); Add(T("common.workshop"), M("services")); Add(T("common.company-orders"), M("contracts")); Add(T("report.cost-of-the-goods"), -d.CostOfGoods); Add(T("report.rent-power-internet"), M("rent") + M("utilities")); Add(T("common.wages"), M("wages")); Add(T("report.repairs-fines-insurance"), M("repairs") + M("penalty") + M("insurance") + M("claims")); Add(T("report.everything-else"), M("shipping") + M("refunds") + M("scrap") + M("tax") + M("marketing") + M("till"));
        left.AddChild(new HSeparator());
        left.AddChild(Line(T("report.profit"), Money.Text(profit), profit >= Taka.Zero ? Ui.Good : Ui.Bad, true));
        if (d.Stolen > 0) left.AddChild(Ui.Label(T("report.stolen-the-loss-of-is", d.Stolen == 1 ? T("report.one-item-was") : T("report.items-were", d.Stolen), d.StolenValue), 14, Ui.Coral, false, true));
        var bought = M("stock") + M("tradein");
        if (bought != Taka.Zero) left.AddChild(Ui.Label(T("report.new-stock-for-was-paid", -bought), 14, Ui.Faint, false, true));
        left.AddChild(Line(T("common.in-the-bank"), Money.Text(d.Cash), d.Cash < Taka.Zero ? Ui.Bad : null, true));
        var mid = Ui.Col(8, Ui.Label(T("report.best-sellers"), 18, null, true));
        foreach (var (id, n) in d.SoldByProduct.OrderByDescending(x => x.Value).ThenByDescending(x => W.Data.P(x.Key).Price).Take(5)) mid.AddChild(Ui.Row(10, Ui.Photo(id, 40), Ui.Line1(W.Data.P(id).Name, 16), Ui.Label("× " + n, 17, null, true)));
        if (d.SoldByProduct.Count == 0) mid.AddChild(Ui.Label(T("report.nothing-was-sold"), 16, Ui.Soft));
        var right = Ui.Col(8, Ui.Label(T("report.what-could-be-better"), 18, null, true));
        var lost = Computer.Lost([d]).Take(4).ToList();
        foreach (var (reason, cat, n) in lost) right.AddChild(Ui.Row(10, Ui.Label(n.ToString(), 20, Ui.Coral, true).Min(26).Right(), Ui.Col(-3, Ui.Line1(Computer.LostText(reason), 16), cat == "" ? null : Ui.Line1(GameData.CategoryName(cat), 14, Ui.Soft)).Wide()));
        if (lost.Count == 0) right.AddChild(Ui.Label(T("report.nobody-left-disappointed-well-done"), 16, Ui.Soft, false, true));
        foreach (var r in W.S.Reviews.Where(r => r.Day == d.Day).Reverse().Take(2)) right.AddChild(Ui.Card(Ui.Col(4, Ui.Row(8, Ui.Stars(r.Stars, 14), Ui.Line1(r.Name, 14, Ui.Soft)), Ui.Label(r.Text, 15, null, false, true)), 10));
        Body.AddChild(Ui.Row(14, Ui.Card(left, 16).Wide(), Ui.Card(mid, 16).Wide(), Ui.Card(right, 16).Wide()));
        var today = Ui.Row(14, Ui.Icon(W.S.Weather switch { "sun" => "sun", "snow" => "cloud", "rain" or "storm" => "rain", _ => "cloud" }, 26, Ui.Gold));
        var news = W.S.News.Where(n => n.Day == W.S.Day).OrderBy(n => n.Shows == "").ToList();
        int arriving = W.S.Orders.Count(o => !o.Arrived && o.DueDay == W.S.Day);
        if (news.Count > 0 && news[0].Shows != "") today.AddChild(Ui.Photo(news[0].Shows, 58));
        today.AddChild(Ui.Col(0, Ui.Label(T("report.day", World.WeekdayOf(W.S.Day), W.S.Day, W.S.Weather switch { "sun" => T("report.sunny"), "cloud" => T("report.cloudy"), "rain" => T("report.rainy"), "storm" => T("report.stormy"), _ => T("report.snow") }, arriving > 0 ? T("report.expected", arriving) : ""), 17, null, true), news.Count > 0 ? Ui.Label(T("report.news", news[0].Title, news[0].Text), 15, Ui.Soft, false, true) : Ui.Label(T("report.the-clock-stands-still-until"), 15, Ui.Soft)).Wide());
        today.AddChild(Ui.Button(T("report.start-the-day"), () => G.Close(this), "main", "sun").Mid());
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
    protected override string Title => T("report.the-shop-has-to-close");
    protected override string Symbol => "sad";
    protected override float Shade => 0.8f;

    protected override void Fill()
    {
        Body.AddChild(Ui.Label(T("report.could-not-pay-its-bills", W.S.ShopName, W.S.Day, W.Economy.Overdraft.Days), 18, Ui.Soft, false, true));
        Body.AddChild(Ui.Card(Ui.Col(6, Line(T("report.items-sold"), W.Counted("sold").ToString("N0")), Line(T("report.workshop-jobs"), W.Counted("jobs").ToString("N0")), Line(T("common.rating"), T("report.stars", W.S.Rating)), Line(T("report.level-reached"), W.S.Level.ToString())), 16));
        Body.AddChild(Ui.Label(T("report.an-older-save-still-has"), 16, Ui.Soft, false, true));
        Body.AddChild(Ui.Row(10, Ui.Spring(), Ui.Button(T("report.to-the-main-menu"), () => App.I.ToMenu(), "main", "home")));
    }
}
