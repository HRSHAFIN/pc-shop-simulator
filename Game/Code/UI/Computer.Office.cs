using Godot;
using PCShop.Play;
using PCShop.Sim;

namespace PCShop.UI;

// Pages about running the shop: online store, workshop, staff, money, the shop itself, reviews, help.
public partial class Computer
{
    /// <summary>A page that is not open yet, with the reason and what it will bring.</summary>
    private void NotYet(string icon, int level, string title, string text)
        => _content.AddChild(Middle(Ui.Col(12, Ui.Row(0, Ui.Spring(), Ui.Icon(icon, 64, Ui.Faint), Ui.Spring()), Ui.Label(title, 26, null, true).Centre(), Ui.Label(text, 17, Ui.Soft, false, true).Centre().Min(520), Ui.Row(0, Ui.Spring(), Ui.Chip(T("computer.unlocks-at-level", level), Ui.Gold, 16), Ui.Spring()), Ui.Gap(0, 4), Ui.Bar(W.S.Xp - W.LevelXp[W.S.Level], W.LevelXp[Math.Min(level, W.S.Level + 1)] - W.LevelXp[W.S.Level], Ui.Gold))));

    private static CenterContainer Middle(Control inside) { var c = new CenterContainer(); c.AddChild(inside); return c.Tall().Wide(); }

    private Furniture? Free(string kind, Func<Furniture, bool> busy) => W.S.Furniture.Find(f => W.Data.F(f.Def).Kind == kind && !busy(f));

    private static string Due(int day, int today) => day < today ? T("computer.late", today - day) : day == today ? T("computer.due-today-2") : day == today + 1 ? T("computer.due-tomorrow") : T("computer.due", World.WeekdayOf(day));
    private static string Leaves(int day, int today) => day < today ? T("computer.late", today - day) : day == today ? T("computer.leaves-today") : day == today + 1 ? T("computer.leaves-tomorrow") : T("computer.leaves", World.WeekdayOf(day));
    private static Color DueColor(int day, int today) => day < today ? Ui.Bad : day == today ? Ui.Gold : Ui.Soft;

    // ---- online store

    private static string _web = "orders";

    private void Online()
    {
        if (W.S.Level < World.WebLevel && !W.S.Sandbox) { NotYet("globe", World.WebLevel, T("computer.sell-all-over-the-country"), T("computer.the-online-store-offers-everything")); return; }
        bool table = W.S.Furniture.Exists(f => W.Data.F(f.Def).Kind == "packing");
        var state = Ui.Row(14, Ui.Icon("globe", 30, W.S.WebOpen ? Ui.Good : Ui.Faint), Ui.Col(-1, Ui.Label(W.S.WebOpen ? T("computer.your-online-store-is-open") : T("computer.your-online-store-is-closed"), 19, null, true), Ui.Label(W.S.WebOpen ? T("computer.about-orders-a-day-with", W.WebOrdersPerDay()) : table ? T("computer.people-can-order-whatever-you") : T("computer.first-buy-a-packing-table"), 15, Ui.Soft)).Wide(),
            !table ? Ui.Button(T("computer.buy-a-packing-table"), () => { G.CloseAll(); G.Enter(new BuildMode("PackingTable")); }, "main", "hammer") : W.S.WebOpen ? Ui.Button(T("common.close-it"), () => Do(Op.OpenWeb, 0)) : Ui.Button(T("computer.open-the-online-store"), () => Do(Op.OpenWeb, 1), "main", "globe"));
        _content.AddChild(Ui.Card(state, 16));
        var orders = W.S.WebOrders;
        int waiting = orders.Count(o => o.Status is "new" or "packing"), packed = orders.Count(o => o.Status == "packed"), on = orders.Count(o => o.Status is "sent" or "out");
        int next = World.CourierMinutes.FirstOrDefault(m => m > W.Minute);
        _content.AddChild(Ui.Row(12, Tile(T("computer.to-pack-2"), waiting.ToString()), Tile(T("computer.packed"), packed.ToString(), W.HasDriver() ? T("computer.for-the-courier-or-your") : T("computer.waiting-for-the-courier")), Tile(T("computer.on-their-way"), on.ToString()), Tile(T("computer.next-courier"), next == 0 ? "12:00" : $"{next / 60}:{next % 60:00}", next == 0 ? T("common.tomorrow") : T("common.today"))));
        _content.AddChild(Tabs([("orders", T("computer.web-orders")), ("listed", T("computer.web-listed"))], _web, x => _web = x));
        var list = Ui.Col(6);
        if (_web == "orders")
        {
            foreach (var o in orders.OrderBy(o => o.Status switch { "packing" => 0, "new" => 1, "packed" => 2, "out" => 3, "sent" => 3, _ => 4 }).ThenBy(o => o.Status is "new" ? o.ShipBy : -o.Day).Take(60)) list.AddChild(WebRow(o));
            if (orders.Count == 0) list.AddChild(Ui.Card(Ui.Label(W.S.WebOpen ? T("computer.no-orders-yet-they-come") : T("computer.open-the-store-to-receive"), 16, Ui.Soft), 16));
        }
        else
        {
            foreach (var p in W.Data.Products.Where(p => W.S.Prices.ContainsKey(p.Id) && (W.WebStock(p.Id) > 0 || W.S.WebHidden.ContainsKey(p.Id))))
            {
                string id = p.Id;
                var sw = new CheckButton { Text = T("computer.listed"), ButtonPressed = !W.S.WebHidden.ContainsKey(id), FocusMode = FocusModeEnum.None };
                sw.Toggled += v => { if (!G.Do(Op.HideWeb, v ? 0 : 1, s: id)) sw.SetPressedNoSignal(!v); };
                list.AddChild(new ClickRow(Table.Cells((Named(p), 0), (Table.Num(T("computer.available", W.WebStock(id)), Ui.Soft), 130), (Table.Num(Money.Text(W.PriceOf(id)), null, true), 110), (sw, 140)), null, false, 5));
            }
            if (list.GetChildCount() == 0) list.AddChild(Ui.Card(Ui.Label(T("computer.give-your-products-a-price"), 16, Ui.Soft), 16));
        }
        Scrolling(list);
    }

    private Control WebRow(WebOrder o)
    {
        var goods = Ui.Row(4);
        foreach (var l in o.Lines) { var ph = Ui.Photo(l.Product, 38).Tip($"{l.Qty} × {W.Data.P(l.Product).Name}"); goods.AddChild(ph); if (l.Qty > 1) goods.AddChild(Ui.Label("× " + l.Qty, 14, Ui.Soft)); }
        var (word, col) = o.Status switch { "new" => (T("computer.to-pack"), Ui.Gold), "packing" => (T("computer.on-the-table"), Ui.Teal), "packed" => (T("computer.state-packed"), Ui.Blue), "sent" => (T("computer.on-its-way"), Ui.Blue), "out" => (T("computer.with-the-driver"), Ui.Blue), "delivered" => (T("computer.state-delivered"), Ui.Good), "returned" => (T("computer.came-back"), Ui.Coral), _ => (T("computer.state-cancelled"), Ui.Faint) };
        string method = W.ShipMethod(o.Method).Name.ToString();
        bool live = o.Status is "new" or "packing";
        Control? act = null;
        if (live)
        {
            var at = o.Status == "packing" ? W.FurnitureById(o.Table) : Free("packing", f => W.S.WebOrders.Exists(x => x.Table == f.Id && x.Status == "packing"));
            var pack = Ui.Button(o.Status == "packing" ? T("computer.go-on-packing") : T("computer.pack-it"), () =>
            {
                if (at == null) { G.Hud.Refused(T("computer.finish-the-parcel-on-the")); return; }
                if (o.Status == "new" && !G.Do(Op.StartPacking, o.Id, at.Id)) return;
                G.CloseAll(); G.Enter(new PackMode(at.Id));
            }, "main", "box");
            act = Ui.Row(6, pack, Ui.IconButton("trash", () => Do(Op.CancelWeb, o.Id), T("common.cancel-this-order"), 17, Ui.Soft));
        }
        return new ClickRow(Table.Cells((Ui.Col(-2, Ui.Line1(o.Name, 17, null, true), Ui.Line1(T("computer.day-3", o.Method == "pickup" ? T("computer.collects-it-here") : o.Town, o.Day), 14, Ui.Soft)), 200), (goods, 0), (Ui.Label(method, 15, Ui.Soft), 116), (live ? Ui.Label(Leaves(o.ShipBy, W.S.Day), 15, DueColor(o.ShipBy, W.S.Day)) : null, 116), (Table.Num(Money.Text(o.Total), null, true), 96), (Ui.Row(0, Ui.Chip(word, col, 14)), 104), (act, 196)), null, false, 6);
    }

    // ---- workshop

    private void Workshop()
    {
        var open = W.S.Jobs.Where(j => j.Status == "open").OrderBy(j => j.DueDay).ThenBy(j => j.Id).ToList();
        var done = W.S.Jobs.Where(j => j.Status == "done").ToList();
        int racks = W.S.Furniture.Count(f => W.Data.F(f.Def).Kind == "jobs") * 6, used = W.S.Pcs.Count(p => p.Shelf != 0);
        _content.AddChild(Ui.Row(12, Tile(T("computer.open-jobs"), open.Count.ToString(), open.Count == 0 ? T("computer.people-bring-them-to-the") : T("computer.due-today", open.Count(j => j.DueDay <= W.S.Day))), Tile(T("computer.ready-to-collect"), done.Count.ToString(), T("computer.owners-come-by-themselves")), Tile(T("computer.job-shelf"), T("computer.of", used, racks), T("computer.places-taken")), Tile(T("computer.finished-so-far"), W.Counted("jobs").ToString())));
        var list = Ui.Col(10);
        foreach (var j in open) list.AddChild(JobCard(j));
        foreach (var j in done) list.AddChild(new ClickRow(Table.Cells((Ui.Icon("check", 20, Ui.Good), 22), (Ui.Col(-2, Ui.Label(j.Title, 17, null, true), Ui.Label(T("computer.will-collect-it", j.Customer), 14, Ui.Soft)), 0), (Table.Num(Money.Text(W.JobPrice(j)), null, true), 110)), null, false, 8));
        if (open.Count + done.Count == 0) list.AddChild(Ui.Card(Ui.Col(6, Ui.Label(T("computer.no-jobs-right-now"), 19, null, true), Ui.Label(T("computer.during-the-day-people-come", W.S.Level >= World.BuildLevel || W.S.Sandbox ? T("computer.or-order-a-new-one") : ""), 16, Ui.Soft, false, true)), 18));
        Scrolling(list);
    }

    private Control JobCard(PcJob j)
    {
        var pc = W.PcById(j.Pc);
        string where = j.Staff != 0 ? $"{W.StaffById(j.Staff)?.Name ?? T("computer.someone")} {(j.Worked ? T("computer.is-done-but-the-job") : T("computer.is-working-on-it"))}" : j.Kind == "build" && pc == null ? T("computer.not-started") : pc?.Bench != 0 ? T("computer.on-the-workbench") : T("computer.on-the-job-shelf");
        Msg missing = default;
        bool ready = true;
        if (j.Kind == "build" && pc == null) ready = W.PlanBuild(j, out missing) != null;
        var needs = Ui.Row(6);
        if (j.NeedScore > 0) needs.AddChild(Ui.Chip(T("computer.points", j.NeedScore), Ui.Violet));
        if (j.NeedRam > 0) needs.AddChild(Ui.Chip(T("computer.gb-memory", j.NeedRam), Ui.Violet));
        if (j.NeedSsd > 0) needs.AddChild(Ui.Chip(T("computer.storage", World.SizeText(j.NeedSsd)), Ui.Violet));
        if (j.NeedColor != "") needs.AddChild(Ui.Chip(T("computer.case", j.NeedColor), Ui.Violet));
        if (j.Kind != "repair") needs.AddChild(Ui.Chip(T("computer.up-to", j.Budget), Ui.Blue));
        needs.AddChild(Ui.Label(where, 15, Ui.Soft));
        var info = Ui.Col(5, Ui.Row(10, Ui.Icon(j.Kind switch { "build" => "cpu", "upgrade" => "up", _ => "wrench" }, 20, Ui.Teal), Ui.Label(j.Title, 18, null, true), Ui.Label(j.Customer, 15, Ui.Soft)), Ui.Label("“" + j.Story + "”", 16, Ui.Soft, false, true), needs);
        if (!ready) info.AddChild(Ui.Row(7, Ui.Icon("alert", 16, Ui.Gold), Ui.Label(missing.Empty ? T("computer.parts-are-missing") : T("computer.not-in-stock", missing), 15, Ui.Gold, false, true).Wide()));
        var bench = pc is { Bench: not 0 } ? W.FurnitureById(pc.Bench) : Free("bench", f => W.PcOn(f.Id) != null);
        var go = j.Staff != 0 ? null : Ui.Button(pc is { Bench: not 0 } ? T("computer.go-to-the-bench") : j.Kind == "build" && pc == null ? T("common.start-building") : T("computer.to-the-workbench"), () =>
        {
            if (bench == null) { G.Hud.Refused(W.S.Furniture.Exists(f => W.Data.F(f.Def).Kind == "bench") ? T("computer.the-workbench-is-taken-finish") : T("computer.you-need-a-workbench")); return; }
            if (pc == null ? !G.Do(Op.StartJob, j.Id, bench.Id) : pc.Bench == 0 && !G.Do(Op.BenchPc, pc.Id, bench.Id)) return;
            G.CloseAll(); G.Enter(new BenchMode(bench.Id));
        }, "main", "wrench");
        var right = Ui.Col(8, Ui.Label(Due(j.DueDay, W.S.Day), 16, DueColor(j.DueDay, W.S.Day), true).Right(), Ui.Label(T("computer.labour", j.Labour), 15, Ui.Soft).Right(), j.Deposit > Taka.Zero ? Ui.Label(T("computer.paid-ahead", j.Deposit), 15, Ui.Soft).Right() : null, go).Min(190);
        return new ClickRow(Ui.Row(18, info.Wide(), right), null, false, 12);
    }

    // ---- staff

    private void StaffPage()
    {
        if (W.S.Level < World.StaffLevel && !W.S.Sandbox) { NotYet("users", World.StaffLevel, T("computer.hire-a-team"), T("computer.cashiers-stock-clerks-technicians")); return; }
        int most = 3 + 3 * W.S.Stage;
        var wages = W.WagesToday();
        _content.AddChild(Ui.Row(12, Tile(T("computer.team"), T("computer.of", W.S.Staff.Count, most), T("computer.more-space-more-people")), Tile(T("computer.wages-today"), Money.Text(wages), T("computer.for-everybody-who-works-today")), Tile(T("computer.average-mood"), W.S.Staff.Count == 0 ? "—" : $"{W.S.Staff.Average(s => s.Morale):0} %", W.S.Staff.Exists(s => s.Role == "manager") ? T("computer.the-manager-cheers-everyone-up") : "")));
        var list = Ui.Col(8, Head(T("computer.your-team"), W.S.Staff.Count == 0 ? "" : T("computer.choose-who-works-on-which")));
        foreach (var s in W.S.Staff) list.AddChild(StaffRow(s));
        if (W.S.Staff.Count == 0) list.AddChild(Ui.Card(Ui.Label(T("computer.nobody-yet-a-cashier-or"), 16, Ui.Soft), 16));
        list.AddChild(Ui.Gap(0, 6));
        list.AddChild(Head(T("computer.applicants"), T("computer.new-people-apply-every-other")));
        foreach (var a in W.S.Applicants)
        {
            var role = W.RoleOf(a.Role);
            bool locked = role.Level > W.S.Level && !W.S.Sandbox;
            list.AddChild(new ClickRow(Table.Cells((Face(a), 46), (Ui.Col(-2, Ui.Line1(a.Name, 17, null, true), Ui.Line1(role.Name, 15, Ui.Teal)), 190), (Ui.Label(role.Text, 15, Ui.Soft, false, true), 0), (Skill(a.Skill), 176), (Table.Num(T("computer.a-day", a.Wage), null, true), 116),
                (locked ? Ui.Row(6, Ui.Spring(), Ui.Icon("lock", 15, Ui.Faint), Ui.Label(T("common.level", role.Level), 15, Ui.Faint)) : Ui.Button(T("computer.hire"), () => { if (Do(Op.Hire, a.Id)) G.Hud.Toast(T("computer.joins-your-team", a.Name), "good", "user"); }, "main", "plus"), 120)), null, false, 8));
        }
        if (W.S.Applicants.Count == 0) list.AddChild(Ui.Card(Ui.Label(T("computer.nobody-is-applying-right-now"), 16, Ui.Soft), 16));
        Scrolling(list);
    }

    private static Control Face(Staff s)
    {
        string first = string.Concat(s.Name.Split(' ').Select(n => n[..1]).Take(2));
        var c = new Color[] { Ui.TealDark, new("3f5f8a"), new("8a4b3c"), new("6a5a92"), new("7d6a2e"), new("3f6d4a") }[s.Id % 6];
        var p = new PanelContainer { CustomMinimumSize = new Vector2(44, 44), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        p.AddThemeStyleboxOverride("panel", s.Rank > 0 ? Ui.Box(c, 22, Ui.Gold, 2) : Ui.Box(c, 22));
        p.AddChild(Ui.Label(first, 17, Colors.White, true).Centre());
        return p;
    }

    private static Control Skill(int n) => Ui.Row(8, Ui.Label(T("common.skill"), 14, Ui.Faint), Ui.Bar(n, 10, Ui.Teal, 7), Ui.Label(n.ToString(), 16, null, true).Min(20).Right()).Tip(T("computer.skilled-people-work-faster-and"));

    private Control StaffRow(Staff s)
    {
        var role = W.RoleOf(s.Role);
        string id = s.Name.Split(' ')[0];
        var course = W.TrainingCost(s);
        string? notYet = W.Check(G.S.Me, new Cmd(Op.Promote, s.Id))?.ToString();
        Control rise = s.Rank > 0 ? Ui.Gap(35) : Ui.IconButton("medal", () => { if (notYet != null) G.Hud.Refused(notYet); else StaffSheet.AskPromote(G, s); }, notYet ?? T("computer.promote-works-faster-and-teaches", id), 19, notYet == null ? Ui.Gold : Ui.Faint);
        var act = Ui.Row(4, rise, s.Skill < 10 ? Ui.IconButton("cap", () => Do(Op.Train, s.Id), T("computer.send-on-a-course-for", id, course), 19) : null, Ui.IconButton("heart", () => Do(Op.Raise, s.Id), T("computer.raise-the-wage-by-8"), 19), Ui.IconButton("exit", () => G.Open(new AskSheet(G, T("computer.let-go", s.Name), T("computer.gets-a-last-days-pay", id, s.Wage), T("common.let-go"), () => Do(Op.Dismiss, s.Id))), T("common.let-go"), 19, Ui.Soft));
        // The job can change. Jobs that are not open yet are listed with their level.
        var job = Pick(168);
        foreach (var r in W.Roles)
        {
            bool locked = r.Level > W.S.Level && !W.S.Sandbox;
            job.AddItem(locked ? T("computer.level", r.Name, r.Level) : r.Name.ToString());
            if (locked) job.SetItemDisabled(job.ItemCount - 1, true);
            if (r.Id == s.Role) job.Selected = job.ItemCount - 1;
        }
        job.ItemSelected += i =>
        {
            var to = W.Roles[i];
            if (to.Id == s.Role) return;
            var pay = W.WageAs(s, to);
            G.Open(new AskSheet(G, T("computer.as", id, to.InText), T("computer.has-a-lot-to-learn", to.Text, id, s.Skill, Math.Max(1, s.Skill - 2), s.Rank > 0 ? T("computer.and-the-promotion-is-lost") : "", pay != s.Wage ? T("computer.the-wage-rises-to-a", pay) : ""), T("computer.change-the-job"), () => Do(Op.SetRole, s.Id, s: to.Id), "main"));
            Again();
        };
        job.TooltipText = T("computer.give-them-another-job");
        OptionButton? post = null;
        if (s.Role == "cashier" && W.S.Tills.Count > 1)
        {
            post = Pick(150);
            post.AddItem(T("common.any-counter"), 0);
            for (int i = 0; i < W.S.Tills.Count; i++) { var t = W.S.Tills[i]; post.AddItem(W.FurnitureById(t.Id) is { } f && W.Data.F(f.Def).Kind == "service" ? T("common.service-counter") : T("computer.counter", i + 1), t.Id); if (s.Post == t.Id) post.Selected = i + 1; }
            post.ItemSelected += i => G.Do(Op.SetPost, s.Id, post.GetItemId((int)i));
        }
        string now = s.Working ? s.Status.ToString() : World.OffOn(s, W.S.Day) ? T("computer.has-the-day-off") : W.S.Phase is Phase.Night ? T("computer.gone-home") : T("computer.off-duty");
        var bars = Ui.Col(4, Skill(s.Skill), Ui.Row(8, Ui.Label(T("common.mood"), 14, Ui.Faint), Ui.Bar(s.Morale, 100, s.Morale < 30 ? Ui.Bad : s.Morale < 50 ? Ui.Gold : Ui.Good, 7), Ui.Label($"{s.Morale:0}", 16, null, true).Min(20).Right()));
        if (s.Streak > 7) bars.TooltipText = T("computer.has-worked-days-without-a", id, s.Streak);
        var top = Table.Cells((Face(s), 46), (Ui.Col(-2, Ui.Line1(s.Name, 17, null, true), Ui.Line1(T("computer.since-day", World.TitleOf(s), s.HiredDay), 14, s.Rank > 0 ? Ui.Gold : Ui.Teal)), 230), (Ui.Row(7, Ui.Icon(s.Working ? "play" : "moon", 13, s.Working ? Ui.Good : Ui.Faint), Ui.Label(now, 15, Ui.Soft, false, true).Wide()), 0), (bars, 210), (Table.Num(T("computer.a-day", s.Wage), null, true), 116), (act, 156));
        var (words, tone) = W.Verdict(s);
        var results = Ui.Row(10, Ui.Gap(46), Ui.Label(StaffSheet.Results(s), 15, Ui.Soft), Ui.Spring(), Ui.Label(words, 15, tone < 0 ? Ui.Gold : tone > 0 ? Ui.Good : Ui.Soft));
        int free = World.FreeDays(s);
        var week = Ui.Row(10, Ui.Gap(46), Week(s), Ui.Label(free == 0 ? T("computer.no-day-off") : free == 1 ? T("computer.one-day-off") : T("computer.days-off", free), 14, free == 0 ? Ui.Coral : Ui.Faint).Mid(), Ui.Spring(), post, job);
        return new ClickRow(Ui.Col(8, top, results, week), null, false, 10);
    }

    /// <summary>A list to fold out. Arrow buttons start at what is chosen now.</summary>
    private static OptionButton Pick(float width)
    {
        var o = new OptionButton { FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(width, 32), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        o.AddThemeFontSizeOverride("font_size", 15);
        o.GetPopup().AboutToPopup += () => { var list = o.GetPopup(); Callable.From(() => { if (IsInstanceValid(list) && Pad.Active) list.SetFocusedItem(o.Selected); }).CallDeferred(); };
        return o;
    }

    // ---- money

    private static (string Key, string Name)[] IncomeLines => [("sales", T("common.sales-in-the-shop")), ("online", T("common.online-sales")), ("services", T("common.workshop")), ("contracts", T("common.company-orders")), ("claims", T("computer.claims-and-insurance-payments")), ("scrap", T("computer.recycling")), ("reward", T("computer.rewards"))];
    private static (string Key, string Name)[] CostLines => [("wages", T("common.wages")), ("rent", T("common.rent")), ("utilities", T("common.power-water-internet")), ("tax", T("common.sales-tax")), ("marketing", T("computer.advertising")), ("refunds", T("computer.refunds")), ("shipping", T("computer.parcels-after-what-buyers-paid")), ("training", T("computer.training")), ("insurance", T("common.insurance")), ("repairs", T("computer.repairs-to-the-building")), ("penalty", T("computer.fines-and-broken-contracts")), ("till", T("computer.till-differences")), ("loan", T("computer.loans"))];

    private void Finance()
    {
        var days = W.S.Days.TakeLast(14).ToList();
        var week = W.S.Days.TakeLast(7).ToList();
        Taka profit = week.Sum(Profit), debt = W.S.Loans.Sum(l => l.Left);
        var stock = W.S.Units.Where(u => u.At is not (Place.Pc or Place.Basket) && u.Supplier != "customer").Sum(u => u.Cost);
        _content.AddChild(Ui.Row(12, Tile(T("common.in-the-bank"), Money.Text(W.S.Cash), W.S.DebtDays > 0 ? T("computer.overdrawn-for-of-5-days", W.S.DebtDays, W.Economy.Overdraft.Days) : "", W.S.Cash < Taka.Zero ? Ui.Bad : null), Tile(T("computer.profit-last-7-days"), Money.Text(profit), T("computer.after-goods-wages-and-rent")), Tile(T("computer.goods-in-stock"), Money.Text(stock), T("computer.at-what-you-paid")), Tile(T("computer.sales-tax-set-aside"), Money.Text(W.S.TaxDue), T("computer.paid-on-day", (W.S.Day + 6) / 7 * 7)), Tile(T("computer.debts"), Money.Text(debt), W.S.Loans.Count == 0 ? T("computer.none") : T("computer.a-day", W.S.Loans.Sum(l => l.PerDay)))));
        var left = Ui.Col(14);
        left.AddChild(Ui.Card(Ui.Col(6, Head(T("computer.profit-per-day"), T("computer.income-minus-the-cost-of")), new ColumnChart { Values = [.. days.Select(d => (double)Profit(d).N)], Label = i => DayText(days[i].Day), Short = i => days[i].Day.ToString(), CustomMinimumSize = new Vector2(0, 220) }), 14));
        left.AddChild(Ui.Card(Breakdown(week), 14));
        var right = Ui.Col(14);
        // Loans.
        var loans = Ui.Col(8, Head(T("computer.bank-loans"), T("computer.paid-back-a-little-every")));
        for (int i = 0; i < W.S.Loans.Count; i++)
        {
            var l = W.S.Loans[i]; int at = i;
            loans.AddChild(Ui.Row(10, Ui.Col(-2, Ui.Label(l.Name, 16, null, true), Ui.Label(T("computer.a-day", l.PerDay), 14, Ui.Soft)).Wide(), Ui.Label(T("computer.left", l.Left), 16).Mid(), Ui.Button(T("computer.repay"), () => Do(Op.RepayLoan, at))));
        }
        foreach (var o in W.Economy.Loans.Where(o => !W.S.Loans.Exists(l => l.Name == o.Name)))
        {
            bool locked = o.Level > W.S.Level && !W.S.Sandbox;
            loans.AddChild(Ui.Row(10, Ui.Col(-2, Ui.Label($"{o.Name}, {Money.Text(o.Amount)}", 16, locked ? Ui.Faint : null, true), Ui.Label(T("computer.interest-days", o.Interest * 100, o.Days), 14, Ui.Soft)).Wide(), locked ? Ui.Label(T("common.level", o.Level), 15, Ui.Faint).Mid() : Ui.Button(T("computer.take-it"), () => Do(Op.TakeLoan, s: o.Id)).Mid()));
        }
        right.AddChild(Ui.Card(loans, 14));
        // Advertising.
        var ads = Ui.Col(8, Head(T("computer.advertising"), W.S.AdDaysLeft > 0 ? T("computer.is-running-left", Array.Find(W.Economy.Campaigns, a => a.Id == W.S.AdCampaign)?.Name ?? default, W.S.AdDaysLeft) : T("computer.brings-more-people-through-the")));
        foreach (var a in W.Economy.Campaigns)
        {
            bool locked = a.Level > W.S.Level && !W.S.Sandbox, runs = W.S.AdCampaign == a.Id && W.S.AdDaysLeft > 0;
            ads.AddChild(Ui.Row(10, Ui.Col(-2, Ui.Label(a.Name, 16, locked ? Ui.Faint : null, true), Ui.Label(a.Id == "evening" ? a.Text.ToString() : T("computer.visitors-for-days", a.Text, a.Visitors * 100 - 100, a.Days), 14, Ui.Soft, false, true)).Wide(), locked ? Ui.Label(T("common.level", a.Level), 15, Ui.Faint).Mid() : runs ? Ui.Chip(T("computer.running"), Ui.Good) : Ui.Button(Money.Text(a.Price), () => Do(Op.StartAds, s: a.Id)).Mid()));
        }
        right.AddChild(Ui.Card(ads, 14));
        // The last bookings.
        var book = Ui.Col(5, Head(T("computer.latest-bookings")));
        foreach (var e in Enumerable.Reverse(W.S.Ledger).Take(24)) book.AddChild(Ui.Row(8, Ui.Label(e.Day == W.S.Day ? T("common.today") : T("computer.day-2", e.Day), 14, Ui.Faint).Min(54), Ui.Line1(e.Note.Empty ? LineName(e.Kind) : e.Note.ToString(), 15), Ui.Label(Money.Signed(e.Amount), 15, e.Amount < Taka.Zero ? Ui.Soft : null, e.Amount > Taka.Zero)));
        if (W.S.Ledger.Count == 0) book.AddChild(Ui.Label(T("computer.nothing-yet"), 15, Ui.Faint));
        right.AddChild(Ui.Card(book, 14));
        Scrolling(Ui.Row(16, left.Wide(1.3f), right.Wide()));
    }

    /// <summary>What the shop owns afterwards: not a cost of the day.</summary>
    private static (string Key, string Name)[] OwnedLines => [("stock", T("computer.goods-bought")), ("tradein", T("computer.used-goods-bought")), ("furniture", T("computer.furniture")), ("building", T("computer.building-work"))];
    private static string LineName(string kind) => IncomeLines.Concat(CostLines).Concat(OwnedLines).FirstOrDefault(l => l.Key == kind).Name ?? kind;

    /// <summary>Income and costs of some days, line by line, with bars in one common scale.</summary>
    private static Control Breakdown(List<DayStats> days)
    {
        var c = Ui.Col(7, Head(T("computer.where-the-money-went"), days.Count == 0 ? T("computer.fills-up-after-the-first") : days.Count == 1 ? T("computer.yesterday-2") : T("computer.the-last-days", days.Count)));
        if (days.Count == 0) return c;
        Taka Sum(string k) => days.Sum(d => d.Money.GetValueOrDefault(k));
        var rows = new List<(string Name, Taka Amount)>();
        foreach (var (k, n) in IncomeLines) if (Sum(k) is var v && v != Taka.Zero) rows.Add((n, v));
        var goods = days.Sum(d => d.CostOfGoods); if (goods != Taka.Zero) rows.Add((T("computer.cost-of-the-goods-sold"), -goods));
        foreach (var (k, n) in CostLines) if (Sum(k) is var v && v != Taka.Zero) rows.Add((n, v));
        double most = rows.Count == 0 ? 1 : rows.Max(r => (double)r.Amount.Size.N);
        foreach (var (name, v) in rows) c.AddChild(Table.Cells((Ui.Label(name, 15, Ui.Soft), 190), (Ui.Bar(v.Size.N, most, v >= Taka.Zero ? Chart.Up : Chart.Down, 10), 0), (Table.Num(Money.Text(v), null, true, 16), 96)));
        Taka stock = Sum("stock") + Sum("tradein"), build = Sum("furniture") + Sum("building");
        if (stock != Taka.Zero || build != Taka.Zero) c.AddChild(Ui.Label(T("computer.also-paid-these-stay-in", stock != Taka.Zero ? T("computer.for-new-stock", -stock) : "", stock != Taka.Zero && build != Taka.Zero ? T("computer.and") : "", build != Taka.Zero ? T("computer.for-furniture-and-building-work", -build) : ""), 14, Ui.Faint, false, true));
        return c;
    }

    // ---- the shop itself

    private static readonly Dictionary<string, string> Swatches = new() { ["oak"] = "laminate_floor_02_diff.jpg", ["slats"] = "oak_slats_diff.jpg", ["carpet"] = "carpet_tile_diff.jpg", ["brick"] = "brick_wall_006_diff.jpg", ["darkbrick"] = "brick_wall_10_diff.jpg" };
    private static readonly Dictionary<string, Color> Paints = new() { ["walnut"] = new("5d4230"), ["concrete"] = new("9b9a96"), ["terrazzo"] = new("d6d0c4"), ["slate"] = new("4d565a"), ["white"] = new("ece7dc"), ["grey"] = new("b7babb"), ["sand"] = new("d9c6a4"), ["graphite"] = new("4b5155"), ["teal"] = new("1d7f78"), ["navy"] = new("2c456c"), ["terracotta"] = new("b9613f"), ["forest"] = new("36573f"), ["neutral"] = new("f6f4ee"), ["warm"] = new("ffd9a3"), ["cool"] = new("cfe6ff"), ["led"] = new("ffffff") };

    private static readonly Dictionary<string, string> ToolIcons = new() { ["driver"] = "wrench", ["tester"] = "search", ["dock"] = "disc", ["scanner"] = "tag", ["sealer"] = "box" };

    /// <summary>Better tools: one purchase each, for all benches, tills or packing tables of the shop.</summary>
    private Control EquipmentCard()
    {
        var all = Ui.Col(12, Head(T("computer.equipment"), T("computer.bought-once-ready-at-every")));
        foreach (var t in W.Economy.Tools)
        {
            bool have = W.HasTool(t.Id), locked = t.Level > W.S.Level && !W.S.Sandbox; string id = t.Id; var name = t.Name;
            all.AddChild(Ui.Row(14, Ui.Icon(locked ? "lock" : ToolIcons[t.Id], 24, have ? Ui.Good : locked ? Ui.Faint : Ui.Teal), Ui.Col(0, Ui.Label(t.Name, 17, null, true), Ui.Label(t.Text, 15, Ui.Soft, false, true)).Wide(),
                have ? Ui.Chip(T("computer.yours"), Ui.Good) : locked ? Ui.Chip(T("common.level", t.Level), Ui.Gold) : Ui.Button(Money.Text(t.Price), () => { if (Do(Op.BuyTool, s: id)) G.Hud.Toast(T("computer.the-is-ready-to-use", name), "good", "check"); })));
        }
        return Ui.Card(all, 16);
    }

    private void ShopPage()
    {
        var name = Ui.Typed(new LineEdit { Text = W.S.ShopName, MaxLength = 24, CustomMinimumSize = new Vector2(260, 40) });
        void Rename() { if (name.Text.Trim() != "" && name.Text.Trim() != W.S.ShopName && Do(Op.Rename, s: name.Text.Trim())) G.Hud.Toast(T("computer.the-sign-outside-shows-the"), "good", "shop"); }
        name.TextSubmitted += _ => Rename();
        double look = W.Appeal();
        var left = Ui.Col(14);
        left.AddChild(Ui.Card(Ui.Col(10, Head(T("computer.name-of-the-shop")), Ui.Row(10, name.Wide(), Ui.Button(T("computer.rename"), Rename))), 16));
        left.AddChild(Ui.Card(Ui.Col(10, Ui.Row(10, Head(T("computer.atmosphere")).Wide(), Ui.Label(look > 0.85 ? T("computer.beautiful") : look > 0.65 ? T("computer.inviting") : look > 0.45 ? T("computer.decent") : T("computer.a-bit-bare"), 17, Ui.Soft)), Ui.Bar(look, 1, look > 0.65 ? Ui.Good : look > 0.45 ? Ui.Teal : Ui.Gold, 10), Ui.Label(T("computer.plants-seats-pictures-and-good"), 15, Ui.Soft, false, true),
            Ui.Button(T("computer.buy-and-arrange-furniture"), () => { G.CloseAll(); G.Enter(new BuildMode()); }, "main", "hammer")), 16));
        var grow = Ui.Col(10, Head(T("computer.space")));
        foreach (var e in W.Economy.Expansions)
        {
            bool have = W.S.Stage >= e.Stage, next = W.S.Stage == e.Stage - 1, locked = e.Level > W.S.Level && !W.S.Sandbox;
            var more = W.Economy.Rent[e.Stage] - W.Economy.Rent[e.Stage - 1];
            grow.AddChild(Ui.Row(14, Ui.Icon(have ? "check" : locked || !next ? "lock" : "door", 24, have ? Ui.Good : locked || !next ? Ui.Faint : Ui.Teal), Ui.Col(0, Ui.Label(e.Name, 17, null, true), Ui.Label(e.Text, 15, Ui.Soft, false, true), have ? null : Ui.Label(T("computer.rent-rises-by-a-day", more), 14, Ui.Faint)).Wide(),
                have ? Ui.Chip(T("computer.yours"), Ui.Good) : locked ? Ui.Chip(T("common.level", e.Level), Ui.Gold) : !next ? null : Ui.Button(Money.Text(e.Price), () => G.Open(new AskSheet(G, T("computer.rent", e.Name), T("computer.building-work-costs-once-and", e.Price, more), T("computer.rent-it"), () => { if (Do(Op.Expand)) G.CloseAll(); }, "main")), "main").Mid()));
        }
        left.AddChild(Ui.Card(grow, 16));
        left.AddChild(EquipmentCard());
        left.AddChild(SecurityCard());
        if (W.S.Sandbox) left.AddChild(RulesCard());
        var right = Ui.Col(14);
        foreach (var (kind, title, now) in new[] { ("floor", T("computer.floor"), W.S.FloorFinish), ("wall", T("computer.walls"), W.S.WallFinish), ("accent", T("computer.accent-wall-behind-the-shelves"), W.S.AccentFinish), ("light", T("computer.ceiling-lights"), W.S.LightFinish) })
        {
            var grid = new GridContainer { Columns = 3 }; grid.AddThemeConstantOverride("h_separation", 10); grid.AddThemeConstantOverride("v_separation", 10);
            foreach (var f in W.Economy.Finishes.Where(f => f.Kind == kind))
            {
                bool mine = f.Id == now; var price = f.Price * W.S.Stage;
                var sample = new Panel { CustomMinimumSize = new Vector2(46, 46), SizeFlagsVertical = SizeFlags.ShrinkCenter, ClipChildren = ClipChildrenMode.AndDraw };
                sample.AddThemeStyleboxOverride("panel", Ui.Box(Paints.GetValueOrDefault(f.Id, Colors.White), 8));
                if (Swatches.TryGetValue(f.Id, out string? file)) { var t = new TextureRect { Texture = GD.Load<Texture2D>("res://Assets/Textures/Pbr/" + file), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered }; Ui.Full(t); sample.AddChild(t); }
                grid.AddChild(new ClickRow(Ui.Row(10, sample, Ui.Col(-2, Ui.Line1(f.Name, 16, null, true), Ui.Row(10, Ui.Label(mine ? T("computer.in-place") : price == Taka.Zero ? T("computer.free") : Money.Text(price), 14, mine ? Ui.Teal : Ui.Soft), f.Appeal == 0 ? null : Ui.Row(3, Ui.Icon("heart", 12, Ui.Coral, true), Ui.Label("+" + f.Appeal, 13, Ui.Soft)))).Wide().Mid()), mine ? null : () => Do(Op.SetFinish, s: $"{f.Kind}:{f.Id}"), mine, 7).Wide());
            }
            right.AddChild(Ui.Card(Ui.Col(10, Head(title, kind == "light" ? T("computer.led-panels-are-brighter-and") : ""), grid), 14));
        }
        Scrolling(Ui.Row(16, left.Wide(), right.Wide(1.35f)));
    }

    // ---- reviews

    private void Reviews()
    {
        var all = W.S.Reviews;
        var left = Ui.Col(14);
        var bars = Ui.Col(6);
        for (int s = 5; s >= 1; s--) { int n = all.Count(r => r.Stars == s); bars.AddChild(Table.Cells((Ui.Row(4, Ui.Label(s.ToString(), 16).Min(12).Right(), Ui.Icon("star", 15, Ui.Gold, true)), 34), (Ui.Bar(n, Math.Max(1, all.Count), Chart.Up, 10), 0), (Table.Num(n.ToString(), Ui.Soft), 40))); }
        left.AddChild(Ui.Card(Ui.Col(12, Ui.Row(16, Ui.Label($"{W.S.Rating:0.0}", 52, null, true), Ui.Col(4, Ui.Stars(W.S.Rating, 24), Ui.Label(T("computer.reviews", all.Count), 15, Ui.Soft)).Mid()), bars), 18));
        var lost = Lost(W.S.Days.TakeLast(3).Append(W.S.Today)).Take(8).ToList();
        var why = Ui.Col(8, Head(T("computer.why-people-left-without-buying"), T("computer.today-and-the-three-days")));
        if (lost.Count == 0) why.AddChild(Ui.Label(T("computer.nobody-left-disappointed"), 16, Ui.Soft));
        int most = lost.Count == 0 ? 1 : lost.Max(l => l.N);
        foreach (var (reason, cat, n) in lost) why.AddChild(Table.Cells((Ui.Col(-2, Ui.Line1(LostText(reason), 16), cat == "" ? null : Ui.Line1(GameData.CategoryName(cat), 14, Ui.Soft)), 0), (Ui.Bar(n, most, Chart.Down, 10), 120), (Table.Num(n.ToString(), null, true), 34)));
        left.AddChild(Ui.Card(why, 16));
        left.AddChild(RegularsCard());
        var right = Ui.Col(8);
        foreach (var r in Enumerable.Reverse(all).Take(60)) right.AddChild(Ui.Card(Ui.Col(5, Ui.Row(10, Ui.Stars(r.Stars, 16), Ui.Label(r.Name, 16, null, true).Wide(), r.Web ? Ui.Chip(T("computer.from-the-online-store"), Ui.Blue, 13) : null, Ui.Label(r.Day == W.S.Day ? T("common.today") : r.Day == W.S.Day - 1 ? T("common.yesterday") : T("computer.day-2", r.Day), 14, Ui.Faint)), Ui.Label(r.Text, 16, Ui.Soft, false, true)), 12));
        if (all.Count == 0) right.AddChild(Ui.Card(Ui.Label(T("computer.no-reviews-yet-some-customers"), 16, Ui.Soft, false, true), 16));
        Scrolling(Ui.Row(16, left.Wide(0.85f), right.Wide()));
    }

    // ---- handbook

    private static int _topic;
    private static (string Title, string Icon, string Text)[] Topics =>
    [
        (T("handbook.day.title"), "sun", T("handbook.day.text")),
        (T("handbook.stock.title"), "box", T("handbook.stock.text")),
        (T("handbook.faults.title"), "truck", T("handbook.faults.text")),
        (T("handbook.prices.title"), "tag", T("handbook.prices.text")),
        (T("handbook.models.title"), "gift", T("handbook.models.text")),
        (T("handbook.customers.title"), "users", T("handbook.customers.text")),
        (T("handbook.till.title"), "cash", T("handbook.till.text")),
        (T("handbook.repairs.title"), "wrench", T("handbook.repairs.text")),
        (T("handbook.laptops.title"), "laptop", T("handbook.laptops.text")),
        (T("handbook.building.title"), "cpu", T("handbook.building.text")),
        (T("handbook.tools.title"), "hammer", T("handbook.tools.text")),
        (T("handbook.used.title"), "rotate", T("handbook.used.text")),
        (T("handbook.companies.title"), "briefcase", T("handbook.companies.text")),
        (T("handbook.thieves.title"), "eye", T("handbook.thieves.text")),
        (T("handbook.power.title"), "bolt", T("handbook.power.text")),
        (T("handbook.letters.title"), "mail", T("handbook.letters.text")),
        (T("handbook.online.title"), "globe", T("handbook.online.text")),
        (T("handbook.staff.title"), "user", T("handbook.staff.text")),
        (T("handbook.money.title"), "bank", T("handbook.money.text")),
        (T("handbook.together.title"), "heart", T("handbook.together.text")),
    ];

    private void Handbook()
    {
        var names = Ui.Col(3).Min(230);
        for (int i = 0; i < Topics.Length; i++)
        {
            int at = i;
            names.AddChild(new ClickRow(Ui.Row(10, Ui.Icon(Topics[i].Icon, 19, i == _topic ? Ui.Teal : Ui.Soft), Ui.Label(Topics[i].Title, 17, null, i == _topic)), () => { _topic = at; Again(); }, i == _topic, 5.5f));
        }
        var t = Topics[_topic];
        var keys = Ui.Col(6, Head(T("computer.keys")));
        foreach (var (action, _, _) in Controls.All) if (!Pad.Active || Pad.For(action) != "") keys.AddChild(Ui.Row(10, Ui.Label(Controls.NameOf(action), 15, Ui.Soft).Wide(), Hud.Cap(action)));
        _content.AddChild(Ui.Row(18, names, Ui.Card(Ui.Col(14, Ui.Row(12, Ui.Icon(t.Icon, 30, Ui.Teal), Ui.Label(t.Title, 26, null, true)), Ui.Label(t.Text, 18, new Color("cfd8db"), false, true)), 24).Wide().Tall(), Ui.Card(Ui.Scroll(keys), 16).Min(290).Tall()).Tall());
    }
}
