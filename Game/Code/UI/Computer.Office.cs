using Godot;
using PCShop.Play;
using PCShop.Sim;

namespace PCShop.UI;

// Pages about running the shop: online store, workshop, staff, money, the shop itself, reviews, help.
public partial class Computer
{
    /// <summary>A page that is not open yet, with the reason and what it will bring.</summary>
    private void NotYet(string icon, int level, string title, string text)
        => _content.AddChild(Middle(Ui.Col(12, Ui.Row(0, Ui.Spring(), Ui.Icon(icon, 64, Ui.Faint), Ui.Spring()), Ui.Label(title, 26, null, true).Centre(), Ui.Label(text, 17, Ui.Soft, false, true).Centre().Min(520), Ui.Row(0, Ui.Spring(), Ui.Chip($"Unlocks at level {level}", Ui.Gold, 16), Ui.Spring()), Ui.Gap(0, 4), Ui.Bar(W.S.Xp - World.LevelXp[W.S.Level], World.LevelXp[Math.Min(level, W.S.Level + 1)] - World.LevelXp[W.S.Level], Ui.Gold))));

    private static CenterContainer Middle(Control inside) { var c = new CenterContainer(); c.AddChild(inside); return c.Tall().Wide(); }

    private Furniture? Free(string kind, Func<Furniture, bool> busy) => W.S.Furniture.Find(f => W.Data.F(f.Def).Kind == kind && !busy(f));

    private static string Due(int day, int today) => day < today ? $"{today - day} {(today - day == 1 ? "day" : "days")} late" : day == today ? "due today" : day == today + 1 ? "due tomorrow" : $"due {World.Weekdays[(day - 1) % 7]}";
    private static Color DueColor(int day, int today) => day < today ? Ui.Bad : day == today ? Ui.Gold : Ui.Soft;

    // ---- online store

    private static string _web = "Orders";

    private void Online()
    {
        if (W.S.Level < World.WebLevel && !W.S.Sandbox) { NotYet("globe", World.WebLevel, "Sell all over the country", "The online store offers everything you have in stock. You pack the parcels, the courier fetches them at 12:00 and 17:00. A delivery worker of your own takes orders from town to the door."); return; }
        bool table = W.S.Furniture.Exists(f => W.Data.F(f.Def).Kind == "packing");
        var state = Ui.Row(14, Ui.Icon("globe", 30, W.S.WebOpen ? Ui.Good : Ui.Faint), Ui.Col(-1, Ui.Label(W.S.WebOpen ? "Your online store is open" : "Your online store is closed", 19, null, true), Ui.Label(W.S.WebOpen ? $"About {W.WebOrdersPerDay():0.#} orders a day with what is listed now" : table ? "People can order whatever you have in stock." : "First buy a packing table and place it in the back room.", 15, Ui.Soft)).Wide(),
            !table ? Ui.Button("Buy a packing table", () => { G.CloseAll(); G.Enter(new BuildMode("PackingTable")); }, "main", "hammer") : W.S.WebOpen ? Ui.Button("Close it", () => Do(Op.OpenWeb, 0)) : Ui.Button("Open the online store", () => Do(Op.OpenWeb, 1), "main", "globe"));
        _content.AddChild(Ui.Card(state, 16));
        var orders = W.S.WebOrders;
        int waiting = orders.Count(o => o.Status is "new" or "packing"), packed = orders.Count(o => o.Status == "packed"), on = orders.Count(o => o.Status is "sent" or "out");
        int next = World.CourierMinutes.FirstOrDefault(m => m > W.Minute);
        _content.AddChild(Ui.Row(12, Tile("To pack", waiting.ToString()), Tile("Packed", packed.ToString(), W.HasDriver() ? "for the courier or your driver" : "waiting for the courier"), Tile("On their way", on.ToString()), Tile("Next courier", next == 0 ? "12:00" : $"{next / 60}:{next % 60:00}", next == 0 ? "tomorrow" : "today")));
        _content.AddChild(Tabs(["Orders", "What is listed"], _web, x => _web = x));
        var list = Ui.Col(6);
        if (_web == "Orders")
        {
            foreach (var o in orders.OrderBy(o => o.Status switch { "packing" => 0, "new" => 1, "packed" => 2, "out" => 3, "sent" => 3, _ => 4 }).ThenBy(o => o.Status is "new" ? o.ShipBy : -o.Day).Take(60)) list.AddChild(WebRow(o));
            if (orders.Count == 0) list.AddChild(Ui.Card(Ui.Label(W.S.WebOpen ? "No orders yet. They come in over the day." : "Open the store to receive orders.", 16, Ui.Soft), 16));
        }
        else
        {
            foreach (var p in W.Data.Products.Where(p => W.S.Prices.ContainsKey(p.Id) && (W.WebStock(p.Id) > 0 || W.S.WebHidden.ContainsKey(p.Id))))
            {
                string id = p.Id;
                var sw = new CheckButton { Text = "Listed", ButtonPressed = !W.S.WebHidden.ContainsKey(id), FocusMode = FocusModeEnum.None };
                sw.Toggled += v => { if (!G.Do(Op.HideWeb, v ? 0 : 1, s: id)) sw.SetPressedNoSignal(!v); };
                list.AddChild(new ClickRow(Table.Cells((Named(p), 0), (Table.Num($"{W.WebStock(id)} available", Ui.Soft), 130), (Table.Num(Money.Text(W.PriceOf(id)), null, true), 110), (sw, 140)), null, false, 5));
            }
            if (list.GetChildCount() == 0) list.AddChild(Ui.Card(Ui.Label("Give your products a price first. Everything with a price and stock can be listed.", 16, Ui.Soft), 16));
        }
        Scrolling(list);
    }

    private Control WebRow(WebOrder o)
    {
        var goods = Ui.Row(4);
        foreach (var l in o.Lines) { var ph = Ui.Photo(l.Product, 38).Tip($"{l.Qty} × {W.Data.P(l.Product).Name}"); goods.AddChild(ph); if (l.Qty > 1) goods.AddChild(Ui.Label("× " + l.Qty, 14, Ui.Soft)); }
        var (word, col) = o.Status switch { "new" => ("to pack", Ui.Gold), "packing" => ("on the table", Ui.Teal), "packed" => ("packed", Ui.Blue), "sent" => ("on its way", Ui.Blue), "out" => ("with the driver", Ui.Blue), "delivered" => ("delivered", Ui.Good), "returned" => ("came back", Ui.Coral), _ => ("cancelled", Ui.Faint) };
        string method = Array.Find(World.ShipMethods, m => m.Id == o.Method)?.Name ?? o.Method;
        bool live = o.Status is "new" or "packing";
        Control? act = null;
        if (live)
        {
            var at = o.Status == "packing" ? W.FurnitureById(o.Table) : Free("packing", f => W.S.WebOrders.Exists(x => x.Table == f.Id && x.Status == "packing"));
            var pack = Ui.Button(o.Status == "packing" ? "Go on packing" : "Pack it", () =>
            {
                if (at == null) { G.Hud.Refused("Finish the parcel on the packing table first."); return; }
                if (o.Status == "new" && !G.Do(Op.StartPacking, o.Id, at.Id)) return;
                G.CloseAll(); G.Enter(new PackMode(at.Id));
            }, "main", "box");
            act = Ui.Row(6, pack, Ui.IconButton("trash", () => Do(Op.CancelWeb, o.Id), "Cancel this order", 17, Ui.Soft));
        }
        return new ClickRow(Table.Cells((Ui.Col(-2, Ui.Line1(o.Name, 17, null, true), Ui.Line1($"{(o.Method == "pickup" ? "collects it here" : o.Town)} · day {o.Day}", 14, Ui.Soft)), 200), (goods, 0), (Ui.Label(method, 15, Ui.Soft), 116), (live ? Ui.Label(Due(o.ShipBy, W.S.Day).Replace("due", "leaves"), 15, DueColor(o.ShipBy, W.S.Day)) : null, 116), (Table.Num(Money.Text(o.Total), null, true), 96), (Ui.Row(0, Ui.Chip(word, col, 14)), 104), (act, 196)), null, false, 6);
    }

    // ---- workshop

    private void Workshop()
    {
        var open = W.S.Jobs.Where(j => j.Status == "open").OrderBy(j => j.DueDay).ThenBy(j => j.Id).ToList();
        var done = W.S.Jobs.Where(j => j.Status == "done").ToList();
        int racks = W.S.Furniture.Count(f => W.Data.F(f.Def).Kind == "jobs") * 6, used = W.S.Pcs.Count(p => p.Shelf != 0);
        _content.AddChild(Ui.Row(12, Tile("Open jobs", open.Count.ToString(), open.Count == 0 ? "People bring them to the counter" : $"{open.Count(j => j.DueDay <= W.S.Day)} due today"), Tile("Ready to collect", done.Count.ToString(), "Owners come by themselves"), Tile("Job shelf", $"{used} of {racks}", "places taken"), Tile("Finished so far", W.Counted("jobs").ToString())));
        var list = Ui.Col(10);
        foreach (var j in open) list.AddChild(JobCard(j));
        foreach (var j in done) list.AddChild(new ClickRow(Table.Cells((Ui.Icon("check", 20, Ui.Good), 22), (Ui.Col(-2, Ui.Label(j.Title, 17, null, true), Ui.Label($"{j.Customer} will collect it", 14, Ui.Soft)), 0), (Table.Num(Money.Text(W.JobPrice(j)), null, true), 110)), null, false, 8));
        if (open.Count + done.Count == 0) list.AddChild(Ui.Card(Ui.Col(6, Ui.Label("No jobs right now", 19, null, true), Ui.Label($"During the day people come to the counter with broken PCs and laptops{(W.S.Level >= World.BuildLevel || W.S.Sandbox ? " or order a new one" : "")}. Accept the job there; the PC then waits on the job shelf in the workshop.", 16, Ui.Soft, false, true)), 18));
        Scrolling(list);
    }

    private Control JobCard(PcJob j)
    {
        var pc = W.PcById(j.Pc);
        string where = j.Staff != 0 ? $"{W.StaffById(j.Staff)?.Name ?? "Someone"} {(j.Worked ? "is done, but the job shelf is full" : "is working on it")}" : j.Kind == "build" && pc == null ? "Not started" : pc?.Bench != 0 ? "On the workbench" : "On the job shelf";
        string missing = "";
        bool ready = true;
        if (j.Kind == "build" && pc == null) ready = W.PlanBuild(j, out missing) != null;
        var needs = Ui.Row(6);
        if (j.NeedScore > 0) needs.AddChild(Ui.Chip($"{j.NeedScore:N0} points", Ui.Violet));
        if (j.NeedRam > 0) needs.AddChild(Ui.Chip($"{j.NeedRam} GB memory", Ui.Violet));
        if (j.NeedSsd > 0) needs.AddChild(Ui.Chip($"{World.SizeText(j.NeedSsd)} storage", Ui.Violet));
        if (j.NeedColor != "") needs.AddChild(Ui.Chip($"{j.NeedColor} case", Ui.Violet));
        if (j.Kind != "repair") needs.AddChild(Ui.Chip($"up to {Money.Round(j.Budget)}", Ui.Blue));
        needs.AddChild(Ui.Label(where, 15, Ui.Soft));
        var info = Ui.Col(5, Ui.Row(10, Ui.Icon(j.Kind switch { "build" => "cpu", "upgrade" => "up", _ => "wrench" }, 20, Ui.Teal), Ui.Label(j.Title, 18, null, true), Ui.Label(j.Customer, 15, Ui.Soft)), Ui.Label("“" + j.Story + "”", 16, Ui.Soft, false, true), needs);
        if (!ready) info.AddChild(Ui.Row(7, Ui.Icon("alert", 16, Ui.Gold), Ui.Label(missing == "" ? "Parts are missing." : $"Not in stock: {missing}", 15, Ui.Gold, false, true).Wide()));
        var bench = pc is { Bench: not 0 } ? W.FurnitureById(pc.Bench) : Free("bench", f => W.PcOn(f.Id) != null);
        var go = j.Staff != 0 ? null : Ui.Button(pc is { Bench: not 0 } ? "Go to the bench" : j.Kind == "build" && pc == null ? "Start building" : "To the workbench", () =>
        {
            if (bench == null) { G.Hud.Refused(W.S.Furniture.Exists(f => W.Data.F(f.Def).Kind == "bench") ? "The workbench is taken. Finish the PC on it, or put it back on the job shelf." : "You need a workbench."); return; }
            if (pc == null ? !G.Do(Op.StartJob, j.Id, bench.Id) : pc.Bench == 0 && !G.Do(Op.BenchPc, pc.Id, bench.Id)) return;
            G.CloseAll(); G.Enter(new BenchMode(bench.Id));
        }, "main", "wrench");
        var right = Ui.Col(8, Ui.Label(Due(j.DueDay, W.S.Day), 16, DueColor(j.DueDay, W.S.Day), true).Right(), Ui.Label($"Labour {Money.Round(j.Labour)}", 15, Ui.Soft).Right(), j.Deposit > 0 ? Ui.Label($"Paid ahead {Money.Round(j.Deposit)}", 15, Ui.Soft).Right() : null, go).Min(190);
        return new ClickRow(Ui.Row(18, info.Wide(), right), null, false, 12);
    }

    // ---- staff

    private void StaffPage()
    {
        if (W.S.Level < World.StaffLevel && !W.S.Sandbox) { NotYet("users", World.StaffLevel, "Hire a team", "Cashiers, stock clerks, technicians, packers, advisers, a driver and a manager work on their own once you hire them."); return; }
        int most = 3 + 3 * W.S.Stage;
        long wages = W.WagesToday();
        _content.AddChild(Ui.Row(12, Tile("Team", $"{W.S.Staff.Count} of {most}", "More space, more people"), Tile("Wages today", Money.Round(wages), "for everybody who works today"), Tile("Average mood", W.S.Staff.Count == 0 ? "—" : $"{W.S.Staff.Average(s => s.Morale):0} %", W.S.Staff.Exists(s => s.Role == "manager") ? "The manager cheers everyone up" : "")));
        var list = Ui.Col(8, Head("Your team", W.S.Staff.Count == 0 ? "" : "Choose who works on which days. Whoever never has a day off gets tired and unhappy."));
        foreach (var s in W.S.Staff) list.AddChild(StaffRow(s));
        if (W.S.Staff.Count == 0) list.AddChild(Ui.Card(Ui.Label("Nobody yet. A cashier or a stock clerk gives you time for other things.", 16, Ui.Soft), 16));
        list.AddChild(Ui.Gap(0, 6));
        list.AddChild(Head("Applicants", "New people apply every other day."));
        foreach (var a in W.S.Applicants)
        {
            var role = World.RoleOf(a.Role);
            bool locked = role.Level > W.S.Level && !W.S.Sandbox;
            list.AddChild(new ClickRow(Table.Cells((Face(a), 46), (Ui.Col(-2, Ui.Line1(a.Name, 17, null, true), Ui.Line1(role.Name, 15, Ui.Teal)), 190), (Ui.Label(role.Text, 15, Ui.Soft, false, true), 0), (Skill(a.Skill), 176), (Table.Num(Money.Round(a.Wage) + " a day", null, true), 116),
                (locked ? Ui.Row(6, Ui.Spring(), Ui.Icon("lock", 15, Ui.Faint), Ui.Label($"Level {role.Level}", 15, Ui.Faint)) : Ui.Button("Hire", () => { if (Do(Op.Hire, a.Id)) G.Hud.Toast($"{a.Name} joins your team.", "good", "user"); }, "main", "plus"), 120)), null, false, 8));
        }
        if (W.S.Applicants.Count == 0) list.AddChild(Ui.Card(Ui.Label("Nobody is applying right now.", 16, Ui.Soft), 16));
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

    private static Control Skill(int n) => Ui.Row(8, Ui.Label("Skill", 14, Ui.Faint), Ui.Bar(n, 10, Ui.Teal, 7), Ui.Label(n.ToString(), 16, null, true).Min(20).Right()).Tip("Skilled people work faster and make fewer mistakes");

    private Control StaffRow(Staff s)
    {
        var role = World.RoleOf(s.Role);
        string id = s.Name.Split(' ')[0];
        long course = World.TrainingCost(s);
        string? notYet = W.Check(G.S.Me, new Cmd(Op.Promote, s.Id));
        Control rise = s.Rank > 0 ? Ui.Gap(35) : Ui.IconButton("medal", () => { if (notYet != null) G.Hud.Refused(notYet); else StaffSheet.AskPromote(G, s); }, notYet ?? $"Promote {id}. Works faster and teaches colleagues in the same job, wage +15 %", 19, notYet == null ? Ui.Gold : Ui.Faint);
        var act = Ui.Row(4, rise, s.Skill < 10 ? Ui.IconButton("cap", () => Do(Op.Train, s.Id), $"Send {id} on a course for {Money.Round(course)}. Skill +1, wage +6 %", 19) : null, Ui.IconButton("heart", () => Do(Op.Raise, s.Id), "Raise the wage by 8 %. Lifts the mood", 19), Ui.IconButton("exit", () => G.Open(new AskSheet(G, $"Let {s.Name} go?", $"{id} gets a last day's pay of {Money.Round(s.Wage)}.", "Let go", () => Do(Op.Dismiss, s.Id))), "Let go", 19, Ui.Soft));
        // The job can change. Jobs that are not open yet are listed with their level.
        var job = Pick(168);
        foreach (var r in World.Roles)
        {
            bool locked = r.Level > W.S.Level && !W.S.Sandbox;
            job.AddItem(locked ? $"{r.Name} (level {r.Level})" : r.Name);
            if (locked) job.SetItemDisabled(job.ItemCount - 1, true);
            if (r.Id == s.Role) job.Selected = job.ItemCount - 1;
        }
        job.ItemSelected += i =>
        {
            var to = World.Roles[i];
            if (to.Id == s.Role) return;
            long pay = to.Wage > role.Wage ? (long)(s.Wage * (double)to.Wage / role.Wage / 100) * 100 : s.Wage;
            G.Open(new AskSheet(G, $"{id} as {to.Name.ToLowerInvariant()}?", $"{to.Text} {id} has a lot to learn: skill {s.Skill} becomes {Math.Max(1, s.Skill - 2)}{(s.Rank > 0 ? ", and the promotion is lost" : "")}.{(pay != s.Wage ? $" The wage rises to {Money.Round(pay)} a day." : "")}", "Change the job", () => Do(Op.SetRole, s.Id, s: to.Id), "main"));
            Again();
        };
        job.TooltipText = "Give them another job";
        OptionButton? post = null;
        if (s.Role == "cashier" && W.S.Tills.Count > 1)
        {
            post = Pick(150);
            post.AddItem("Any counter", 0);
            for (int i = 0; i < W.S.Tills.Count; i++) { var t = W.S.Tills[i]; post.AddItem(W.FurnitureById(t.Id) is { } f && W.Data.F(f.Def).Kind == "service" ? "Service counter" : $"Counter {i + 1}", t.Id); if (s.Post == t.Id) post.Selected = i + 1; }
            post.ItemSelected += i => G.Do(Op.SetPost, s.Id, post.GetItemId((int)i));
        }
        string now = s.Working ? s.Status : World.OffOn(s, W.S.Day) ? "Has the day off" : W.S.Phase is Phase.Night ? "Gone home" : "Off duty";
        var bars = Ui.Col(4, Skill(s.Skill), Ui.Row(8, Ui.Label("Mood", 14, Ui.Faint), Ui.Bar(s.Morale, 100, s.Morale < 30 ? Ui.Bad : s.Morale < 50 ? Ui.Gold : Ui.Good, 7), Ui.Label($"{s.Morale:0}", 16, null, true).Min(20).Right()));
        if (s.Streak > 7) bars.TooltipText = $"{id} has worked {s.Streak} days without a break and gets tired.";
        var top = Table.Cells((Face(s), 46), (Ui.Col(-2, Ui.Line1(s.Name, 17, null, true), Ui.Line1($"{World.TitleOf(s)}, since day {s.HiredDay}", 14, s.Rank > 0 ? Ui.Gold : Ui.Teal)), 230), (Ui.Row(7, Ui.Icon(s.Working ? "play" : "moon", 13, s.Working ? Ui.Good : Ui.Faint), Ui.Label(now, 15, Ui.Soft, false, true).Wide()), 0), (bars, 210), (Table.Num(Money.Round(s.Wage) + " a day", null, true), 116), (act, 156));
        var (words, tone) = W.Verdict(s);
        var results = Ui.Row(10, Ui.Gap(46), Ui.Label(StaffSheet.Results(s), 15, Ui.Soft), Ui.Spring(), Ui.Label(words, 15, tone < 0 ? Ui.Gold : tone > 0 ? Ui.Good : Ui.Soft));
        int free = World.FreeDays(s);
        var week = Ui.Row(10, Ui.Gap(46), Week(s), Ui.Label(free == 0 ? "no day off" : free == 1 ? "one day off" : $"{free} days off", 14, free == 0 ? Ui.Coral : Ui.Faint).Mid(), Ui.Spring(), post, job);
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

    private static readonly (string Key, string Name)[] IncomeLines = [("sales", "Sales in the shop"), ("online", "Online sales"), ("services", "Workshop"), ("contracts", "Company orders"), ("claims", "Claims and insurance payments"), ("scrap", "Recycling"), ("reward", "Rewards")];
    private static readonly (string Key, string Name)[] CostLines = [("wages", "Wages"), ("rent", "Rent"), ("utilities", "Power, water, internet"), ("tax", "Sales tax"), ("marketing", "Advertising"), ("refunds", "Refunds"), ("shipping", "Parcels, after what buyers paid"), ("training", "Training"), ("insurance", "Insurance"), ("repairs", "Repairs to the building"), ("penalty", "Fines and broken contracts"), ("till", "Till differences"), ("loan", "Loans")];

    private void Finance()
    {
        var days = W.S.Days.TakeLast(14).ToList();
        var week = W.S.Days.TakeLast(7).ToList();
        long profit = week.Sum(Profit), debt = W.S.Loans.Sum(l => l.Left);
        long stock = W.S.Units.Where(u => u.At is not (Place.Pc or Place.Basket) && u.Supplier != "customer").Sum(u => u.Cost);
        _content.AddChild(Ui.Row(12, Tile("In the bank", Money.Round(W.S.Cash), W.S.DebtDays > 0 ? $"Overdrawn for {W.S.DebtDays} of 5 days" : "", W.S.Cash < 0 ? Ui.Bad : null), Tile("Profit, last 7 days", Money.Round(profit), "after goods, wages and rent"), Tile("Goods in stock", Money.Round(stock), "at what you paid"), Tile("Sales tax set aside", Money.Round(W.S.TaxDue), $"paid on day {(W.S.Day + 6) / 7 * 7}"), Tile("Debts", Money.Round(debt), W.S.Loans.Count == 0 ? "None" : $"{Money.Round(W.S.Loans.Sum(l => l.PerDay))} a day")));
        var left = Ui.Col(14);
        left.AddChild(Ui.Card(Ui.Col(6, Head("Profit per day", "Income minus the cost of the goods sold and the running costs of the day"), new ColumnChart { Values = [.. days.Select(d => (double)Profit(d))], Label = i => $"{World.Weekdays[(days[i].Day - 1) % 7]}, day {days[i].Day}", Short = i => days[i].Day.ToString(), CustomMinimumSize = new Vector2(0, 220) }), 14));
        left.AddChild(Ui.Card(Breakdown(week), 14));
        var right = Ui.Col(14);
        // Loans.
        var loans = Ui.Col(8, Head("Bank loans", "Paid back a little every evening"));
        for (int i = 0; i < W.S.Loans.Count; i++)
        {
            var l = W.S.Loans[i]; int at = i;
            loans.AddChild(Ui.Row(10, Ui.Col(-2, Ui.Label(l.Name, 16, null, true), Ui.Label($"{Money.Round(l.PerDay)} a day", 14, Ui.Soft)).Wide(), Ui.Label(Money.Round(l.Left) + " left", 16).Mid(), Ui.Button("Repay", () => Do(Op.RepayLoan, at))));
        }
        foreach (var o in World.LoanOffers.Where(o => !W.S.Loans.Exists(l => l.Name == o.Name)))
        {
            bool locked = o.Level > W.S.Level && !W.S.Sandbox;
            loans.AddChild(Ui.Row(10, Ui.Col(-2, Ui.Label($"{o.Name}, {Money.Round(o.Amount)}", 16, locked ? Ui.Faint : null, true), Ui.Label($"{o.Interest * 100:0} % interest, {o.Days} days", 14, Ui.Soft)).Wide(), locked ? Ui.Label($"Level {o.Level}", 15, Ui.Faint).Mid() : Ui.Button("Take it", () => Do(Op.TakeLoan, s: o.Id)).Mid()));
        }
        right.AddChild(Ui.Card(loans, 14));
        // Advertising.
        var ads = Ui.Col(8, Head("Advertising", W.S.AdDaysLeft > 0 ? $"{Array.Find(World.Campaigns, a => a.Id == W.S.AdCampaign)?.Name} is running, {W.S.AdDaysLeft} {(W.S.AdDaysLeft == 1 ? "day" : "days")} left" : "Brings more people through the door"));
        foreach (var a in World.Campaigns)
        {
            bool locked = a.Level > W.S.Level && !W.S.Sandbox, runs = W.S.AdCampaign == a.Id && W.S.AdDaysLeft > 0;
            ads.AddChild(Ui.Row(10, Ui.Col(-2, Ui.Label(a.Name, 16, locked ? Ui.Faint : null, true), Ui.Label(a.Id == "evening" ? a.Text : $"{a.Text} +{a.Visitors * 100 - 100:0} % visitors for {a.Days} days", 14, Ui.Soft, false, true)).Wide(), locked ? Ui.Label($"Level {a.Level}", 15, Ui.Faint).Mid() : runs ? Ui.Chip("running", Ui.Good) : Ui.Button(Money.Round(a.Price), () => Do(Op.StartAds, s: a.Id)).Mid()));
        }
        right.AddChild(Ui.Card(ads, 14));
        // The last bookings.
        var book = Ui.Col(5, Head("Latest bookings"));
        foreach (var e in Enumerable.Reverse(W.S.Ledger).Take(24)) book.AddChild(Ui.Row(8, Ui.Label(e.Day == W.S.Day ? "today" : "day " + e.Day, 14, Ui.Faint).Min(54), Ui.Line1(e.Note == "" ? e.Kind : e.Note, 15), Ui.Label(Money.Signed(e.Cents), 15, e.Cents < 0 ? Ui.Soft : null, e.Cents > 0)));
        if (W.S.Ledger.Count == 0) book.AddChild(Ui.Label("Nothing yet.", 15, Ui.Faint));
        right.AddChild(Ui.Card(book, 14));
        Scrolling(Ui.Row(16, left.Wide(1.3f), right.Wide()));
    }

    /// <summary>Income and costs of some days, line by line, with bars in one common scale.</summary>
    private static Control Breakdown(List<DayStats> days)
    {
        var c = Ui.Col(7, Head($"Where the money went", days.Count == 0 ? "Fills up after the first day" : days.Count == 1 ? "Yesterday" : $"The last {days.Count} days"));
        if (days.Count == 0) return c;
        long Sum(string k) => days.Sum(d => d.Money.GetValueOrDefault(k));
        var rows = new List<(string Name, long Cents)>();
        foreach (var (k, n) in IncomeLines) if (Sum(k) is var v && v != 0) rows.Add((n, v));
        long goods = days.Sum(d => d.CostOfGoods); if (goods != 0) rows.Add(("Cost of the goods sold", -goods));
        foreach (var (k, n) in CostLines) if (Sum(k) is var v && v != 0) rows.Add((n, v));
        double most = rows.Count == 0 ? 1 : rows.Max(r => Math.Abs((double)r.Cents));
        foreach (var (name, v) in rows) c.AddChild(Table.Cells((Ui.Label(name, 15, Ui.Soft), 190), (Ui.Bar(Math.Abs((double)v), most, v >= 0 ? Chart.Up : Chart.Down, 10), 0), (Table.Num(Money.Round(v), null, true, 16), 96)));
        long stock = Sum("stock") + Sum("tradein"), build = Sum("furniture") + Sum("building");
        if (stock != 0 || build != 0) c.AddChild(Ui.Label($"Also paid: {(stock != 0 ? Money.Round(-stock) + " for new stock" : "")}{(stock != 0 && build != 0 ? " and " : "")}{(build != 0 ? Money.Round(-build) + " for furniture and building work" : "")}. These stay in the shop as value and do not count as a loss.", 14, Ui.Faint, false, true));
        return c;
    }

    // ---- the shop itself

    private static readonly Dictionary<string, string> Swatches = new() { ["oak"] = "laminate_floor_02_diff.jpg", ["slats"] = "oak_slats_diff.jpg", ["carpet"] = "carpet_tile_diff.jpg", ["brick"] = "brick_wall_006_diff.jpg", ["darkbrick"] = "brick_wall_10_diff.jpg" };
    private static readonly Dictionary<string, Color> Paints = new() { ["walnut"] = new("5d4230"), ["concrete"] = new("9b9a96"), ["terrazzo"] = new("d6d0c4"), ["slate"] = new("4d565a"), ["white"] = new("ece7dc"), ["grey"] = new("b7babb"), ["sand"] = new("d9c6a4"), ["graphite"] = new("4b5155"), ["teal"] = new("1d7f78"), ["navy"] = new("2c456c"), ["terracotta"] = new("b9613f"), ["forest"] = new("36573f"), ["neutral"] = new("f6f4ee"), ["warm"] = new("ffd9a3"), ["cool"] = new("cfe6ff"), ["led"] = new("ffffff") };

    private static readonly Dictionary<string, string> ToolIcons = new() { ["driver"] = "wrench", ["tester"] = "search", ["dock"] = "disc", ["scanner"] = "tag", ["sealer"] = "box" };

    /// <summary>Better tools: one purchase each, for all benches, tills or packing tables of the shop.</summary>
    private Control EquipmentCard()
    {
        var all = Ui.Col(12, Head("Equipment", "Bought once, ready at every workplace of the shop"));
        foreach (var t in World.Tools)
        {
            bool have = W.HasTool(t.Id), locked = t.Level > W.S.Level && !W.S.Sandbox; string id = t.Id, name = t.Name;
            all.AddChild(Ui.Row(14, Ui.Icon(locked ? "lock" : ToolIcons[t.Id], 24, have ? Ui.Good : locked ? Ui.Faint : Ui.Teal), Ui.Col(0, Ui.Label(t.Name, 17, null, true), Ui.Label(t.Text, 15, Ui.Soft, false, true)).Wide(),
                have ? Ui.Chip("yours", Ui.Good) : locked ? Ui.Chip($"Level {t.Level}", Ui.Gold) : Ui.Button(Money.Round(t.Price), () => { if (Do(Op.BuyTool, s: id)) G.Hud.Toast($"The {name.ToLowerInvariant()} is ready to use.", "good", "check"); })));
        }
        return Ui.Card(all, 16);
    }

    private void ShopPage()
    {
        var name = Ui.Typed(new LineEdit { Text = W.S.ShopName, MaxLength = 24, CustomMinimumSize = new Vector2(260, 40) });
        void Rename() { if (name.Text.Trim() != "" && name.Text.Trim() != W.S.ShopName && Do(Op.Rename, s: name.Text.Trim())) G.Hud.Toast("The sign outside shows the new name.", "good", "shop"); }
        name.TextSubmitted += _ => Rename();
        double look = W.Appeal();
        var left = Ui.Col(14);
        left.AddChild(Ui.Card(Ui.Col(10, Head("Name of the shop"), Ui.Row(10, name.Wide(), Ui.Button("Rename", Rename))), 16));
        left.AddChild(Ui.Card(Ui.Col(10, Ui.Row(10, Head("Atmosphere").Wide(), Ui.Label(look > 0.85 ? "Beautiful" : look > 0.65 ? "Inviting" : look > 0.45 ? "Decent" : "A bit bare", 17, Ui.Soft)), Ui.Bar(look, 1, look > 0.65 ? Ui.Good : look > 0.45 ? Ui.Teal : Ui.Gold, 10), Ui.Label("Plants, seats, pictures and good materials bring more visitors and happier customers. Bigger shops need more of them.", 15, Ui.Soft, false, true),
            Ui.Button("Buy and arrange furniture", () => { G.CloseAll(); G.Enter(new BuildMode()); }, "main", "hammer")), 16));
        var grow = Ui.Col(10, Head("Space"));
        foreach (var e in World.Expansions)
        {
            bool have = W.S.Stage >= e.Stage, next = W.S.Stage == e.Stage - 1, locked = e.Level > W.S.Level && !W.S.Sandbox;
            long more = World.Rent[e.Stage] - World.Rent[e.Stage - 1];
            grow.AddChild(Ui.Row(14, Ui.Icon(have ? "check" : locked || !next ? "lock" : "door", 24, have ? Ui.Good : locked || !next ? Ui.Faint : Ui.Teal), Ui.Col(0, Ui.Label(e.Name, 17, null, true), Ui.Label(e.Text, 15, Ui.Soft, false, true), have ? null : Ui.Label($"Rent rises by {Money.Round(more)} a day", 14, Ui.Faint)).Wide(),
                have ? Ui.Chip("yours", Ui.Good) : locked ? Ui.Chip($"Level {e.Level}", Ui.Gold) : !next ? null : Ui.Button(Money.Round(e.Price), () => G.Open(new AskSheet(G, $"Rent “{e.Name}”?", $"Building work costs {Money.Text(e.Price)} once, and the rent rises by {Money.Text(more)} a day. The walls come down at once.", "Rent it", () => { if (Do(Op.Expand)) G.CloseAll(); }, "main")), "main").Mid()));
        }
        left.AddChild(Ui.Card(grow, 16));
        left.AddChild(EquipmentCard());
        left.AddChild(SecurityCard());
        if (W.S.Sandbox) left.AddChild(RulesCard());
        var right = Ui.Col(14);
        foreach (var (kind, title, now) in new[] { ("floor", "Floor", W.S.FloorFinish), ("wall", "Walls", W.S.WallFinish), ("accent", "Accent wall behind the shelves", W.S.AccentFinish), ("light", "Ceiling lights", W.S.LightFinish) })
        {
            var grid = new GridContainer { Columns = 3 }; grid.AddThemeConstantOverride("h_separation", 10); grid.AddThemeConstantOverride("v_separation", 10);
            foreach (var f in World.Finishes.Where(f => f.Kind == kind))
            {
                bool mine = f.Id == now; long price = f.Price * W.S.Stage;
                var sample = new Panel { CustomMinimumSize = new Vector2(46, 46), SizeFlagsVertical = SizeFlags.ShrinkCenter, ClipChildren = ClipChildrenMode.AndDraw };
                sample.AddThemeStyleboxOverride("panel", Ui.Box(Paints.GetValueOrDefault(f.Id, Colors.White), 8));
                if (Swatches.TryGetValue(f.Id, out string? file)) { var t = new TextureRect { Texture = GD.Load<Texture2D>("res://Assets/Textures/Pbr/" + file), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered }; Ui.Full(t); sample.AddChild(t); }
                grid.AddChild(new ClickRow(Ui.Row(10, sample, Ui.Col(-2, Ui.Line1(f.Name, 16, null, true), Ui.Row(10, Ui.Label(mine ? "in place" : price == 0 ? "free" : Money.Round(price), 14, mine ? Ui.Teal : Ui.Soft), f.Appeal == 0 ? null : Ui.Row(3, Ui.Icon("heart", 12, Ui.Coral, true), Ui.Label("+" + f.Appeal, 13, Ui.Soft)))).Wide().Mid()), mine ? null : () => Do(Op.SetFinish, s: $"{f.Kind}:{f.Id}"), mine, 7).Wide());
            }
            right.AddChild(Ui.Card(Ui.Col(10, Head(title, kind == "light" ? "LED panels are brighter and need less power" : ""), grid), 14));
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
        left.AddChild(Ui.Card(Ui.Col(12, Ui.Row(16, Ui.Label($"{W.S.Rating:0.0}", 52, null, true), Ui.Col(4, Ui.Stars(W.S.Rating, 24), Ui.Label($"{all.Count} {(all.Count == 1 ? "review" : "reviews")}", 15, Ui.Soft)).Mid()), bars), 18));
        var lost = Lost(W.S.Days.TakeLast(3).Append(W.S.Today)).Take(8).ToList();
        var why = Ui.Col(8, Head("Why people left without buying", "Today and the three days before"));
        if (lost.Count == 0) why.AddChild(Ui.Label("Nobody left disappointed.", 16, Ui.Soft));
        int most = lost.Count == 0 ? 1 : lost.Max(l => l.N);
        foreach (var (reason, cat, n) in lost) why.AddChild(Table.Cells((Ui.Col(-2, Ui.Line1(reason, 16), cat == "" ? null : Ui.Line1(GameData.CategoryName(cat), 14, Ui.Soft)), 0), (Ui.Bar(n, most, Chart.Down, 10), 120), (Table.Num(n.ToString(), null, true), 34)));
        left.AddChild(Ui.Card(why, 16));
        left.AddChild(RegularsCard());
        var right = Ui.Col(8);
        foreach (var r in Enumerable.Reverse(all).Take(60)) right.AddChild(Ui.Card(Ui.Col(5, Ui.Row(10, Ui.Stars(r.Stars, 16), Ui.Label(r.Name, 16, null, true).Wide(), r.Web ? Ui.Chip("online", Ui.Blue, 13) : null, Ui.Label(r.Day == W.S.Day ? "today" : r.Day == W.S.Day - 1 ? "yesterday" : $"day {r.Day}", 14, Ui.Faint)), Ui.Label(r.Text, 16, Ui.Soft, false, true)), 12));
        if (all.Count == 0) right.AddChild(Ui.Card(Ui.Label("No reviews yet. Some customers write one after their visit.", 16, Ui.Soft, false, true), 16));
        Scrolling(Ui.Row(16, left.Wide(0.85f), right.Wide()));
    }

    // ---- handbook

    private static int _topic;
    private static readonly (string Title, string Icon, string Text)[] Topics =
    [
        ("Your day", "sun", "In the morning the shop is closed and the clock stands still: fill the shelves, set prices, order goods. Turn the sign at the front door to open.\n\nThe shop is open from 9:00 to 20:00. After closing time the last customers finish their shopping. Then end the day at the sign, or with the button on the lower left of this computer. Rent, power, wages and loans are paid when the day ends."),
        ("Stock and shelves", "box", "Deliveries stand on the pavement in front of the shop. Carry a carton to a shelf and place the boxes one by one, or put the carton on a stock rack for later.\n\nEach shelf shows the price of what lies on it. Big boxes, such as large cases, complete PCs and chairs, need a bulk shelf.\n\nYou can take single boxes in your hands as well, for the workbench or the packing table. Empty cartons fold up and go away."),
        ("Bad deliveries", "truck", "Now and then a carton was dropped on the way, or a few pieces are missing. A crushed carton you can see from outside; missing pieces show when somebody lifts the carton.\n\nTell the supplier on the Suppliers page, at the latest on the evening of the next day. Missing goods are paid back. A crushed carton you can send back, or keep and get part of the money: some things in it may be scratched or broken, and customers bring those back. A shop manager reports all this alone.\n\nWhoever sells cheap packs badly: with import goods it happens far more often than with the depot in town."),
        ("Prices", "tag", "Every product has a market price that moves with news, supply and demand. Shoppers compare: at the market price most of them buy, ten percent above it only some.\n\nAccessories bring good margins, big parts such as graphics cards very small ones. A special offer lowers the price for a while and catches the eye."),
        ("New models", "gift", "Every week or so a maker shows a new model: a graphics card, a processor, a mouse. The news tells you four days before it goes on sale. From then on you can order it; the cartons arrive on the first day of sale.\n\nIn the first week people come and ask for exactly this model, and there is not enough of it: each shop gets only a few cartons at a time. The model it replaces is hard to sell from then on and loses value quickly, so clear your shelves in time."),
        ("Customers", "users", "Everybody comes with a plan and a budget. A question mark means someone wants advice: listen to what they need and recommend something that fits. A percent sign means they would like to haggle.\n\nWhoever is really happy becomes a regular customer and comes back every few days. Loyalty cards on the Reviews page bring them back sooner. Long queues, empty shelves, high prices and a bare shop make people leave; the Reviews page shows why."),
        ("The till", "cash", "Scan every item, then take the payment. With cash you count out the change: big notes first. Too much or too little change ends up in your books.\n\nA second counter, a service counter for repairs, or a cashier shortens the queue."),
        ("Repairs", "wrench", "People bring PCs with one real fault. Put the PC on the workbench, connect the screen, the keyboard and the power lead, press the power button and watch: no lights at all means no power, fans without a picture point to memory, graphics or processor. The small display on the board shows a code.\n\nFind the cause: switch it off, take off the side panel, replace or fix the part, test it, close the case and mark the job as done."),
        ("Laptops", "laptop", "From level 2 people bring laptops too. Switch the laptop on and look: a cracked screen or a keyboard full of tea can be changed from above, right where it stands.\n\nEverything else is under the bottom cover. Switch it off, turn it over and unplug the battery before you touch anything inside. Laptops take their own short memory, flat M.2 drives without a heatsink, and spare parts from the group Laptop parts. Three blinks of the power light mean the memory."),
        ("Building PCs", "cpu", "From level 2 people order whole PCs. The parts must fit together: processor socket, type of memory, board size, length of the graphics card, height of the cooler and enough power.\n\nThe order: board into the case, processor, thermal paste, cooler, memory, drive, graphics card, power supply, cables. Connect the screen, the keyboard and the power lead, switch it on, install the system and run the benchmark; the customer asked for a certain number of points."),
        ("Better tools", "hammer", "On the Shop page you can buy equipment. Each piece is bought once and helps everybody who works at that place, employees too.\n\nThe electric screwdriver saves the screwing on the workbench. The board tester names the broken part as soon as the PC has been switched on. The service drive halves the wait for systems, scans and benchmarks. The counter scanner reads all goods on the counter in one go, and the box sealer tapes and labels in one step.\n\nThere you also choose floors, walls and ceiling lights. Bright LED panels cost more, but people like them and they need less power, so the main switch trips less often."),
        ("Used parts", "rotate", "From level 3 people come to the service counter to sell parts they no longer need. Test the part before you pay: some are dead, some crash under load. You can offer less than they ask.\n\nWhat you buy gets an orange sticker and sells for a fifth less than a new one. Online buyers and companies only want new goods, but in repairs a used part does its job."),
        ("Company orders", "briefcase", "From level 4 companies ask for many things at once. Accept an order on the Companies page only if you can get the goods in time.\n\nOrder what is missing, then set the goods aside: they wait in your stock and cannot be sold to others. When everything is there, somebody comes to the service counter to pay and collect it. Broken contracts cost money and stars."),
        ("Thieves", "eye", "Some visitors do not intend to pay. They look around a lot, take something small and leave. A security camera raises the alarm, and advisers sometimes notice it too.\n\nWalk up to the thief before they reach the door and stop them. You can ask anybody to show their pockets, but whoever is innocent will be offended. Without power the cameras are blind."),
        ("Power cuts", "bolt", "Now and then the main switch trips, more often when many devices are running. Lamps, tills, computers and cameras go dark, and waiting customers lose their patience.\n\nGo to the fuse box in the store room, next to the door, and switch the power back on. Your phone gives you some light on the way. PCs that were running on a workbench have to be started again."),
        ("Letters", "mail", "Letters arrive in the morning. Some want something from you, some offer something: a repair before it gets expensive, a sponsorship, a bargain, an inspection. Answer them on the Overview page.\n\nNo answer counts as a no. Not every risk comes true, and not every offer is worth its price."),
        ("Online store", "globe", "From level 3 you can sell online. Fetch the goods for an order, choose a box that fits, add padding, tape it and stick the label on. The courier comes at 12:00 and 17:00.\n\nParcels without padding often arrive damaged, and that costs money and stars."),
        ("Staff", "user", "Every employee has one job and does it alone: cashiers work the till, stock clerks bring in deliveries and fill shelves, technicians repair and build, packers send parcels, advisers help shoppers, a delivery worker brings orders to people in town, and a manager orders stock and keeps prices at the market.\n\nYou decide who works on which days; days off are not paid. Training makes people faster. The Staff page shows what everybody got done, how much of the day they were busy, and what they need. From skill 6 you can promote somebody: seniors work faster, make fewer mistakes and teach colleagues in the same job.\n\nToo much work or too little pay spoils the mood, and whoever is unhappy for long quits."),
        ("Money", "bank", "Buy low, sell at a fair price and keep an eye on fixed costs. Part of each sale is sales tax; it is set aside and paid every seventh day.\n\nIf the account stays below zero for five days, the bank helps once. After that the shop is lost."),
        ("Playing together", "heart", "Up to four people can run the shop together. Open the pause menu and let friends in, or choose “Play together” in the main menu to join.\n\nEveryone can do everything. Press the chat key to talk."),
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
        var keys = Ui.Col(6, Head("Keys"));
        foreach (var (action, name, _, _) in Controls.All) if (!Pad.Active || Pad.For(action) != "") keys.AddChild(Ui.Row(10, Ui.Label(name, 15, Ui.Soft).Wide(), Hud.Cap(action)));
        _content.AddChild(Ui.Row(18, names, Ui.Card(Ui.Col(14, Ui.Row(12, Ui.Icon(t.Icon, 30, Ui.Teal), Ui.Label(t.Title, 26, null, true)), Ui.Label(t.Text, 18, new Color("cfd8db"), false, true)), 24).Wide().Tall(), Ui.Card(Ui.Scroll(keys), 16).Min(290).Tall()).Tall());
    }
}
