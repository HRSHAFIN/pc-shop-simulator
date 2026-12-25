using Godot;
using PCShop.Sim;

namespace PCShop.UI;

// Pages and cards about what happens around the shop: letters, company orders, regular customers, security, house rules, the week of the staff.
public partial class Computer
{
    // ---- letters

    /// <summary>A letter that waits for an answer. It looks like paper, so that nobody takes it for one more row of a list.</summary>
    private Control LetterCard(Letter l)
    {
        var t = W.Read(l);
        Color ink = new("26231d"), soft = new("6b6455");
        var answer = Ui.Row(8, Ui.Label(l.EndDay == W.S.Day ? "Answer today" : $"Answer by {World.Weekdays[(l.EndDay - 1) % 7]}", 14, soft).Mid(), Ui.Spring());
        if (l.Kind == "inspection") answer.AddChild(Ui.Button("Put it away", () => Do(Op.AnswerLetter, l.Id, 1), "main", "check"));
        else { answer.AddChild(Ui.Button(t.No, () => Do(Op.AnswerLetter, l.Id, 0))); answer.AddChild(Ui.Button(t.Yes, () => Do(Op.AnswerLetter, l.Id, 1), "main", "check")); }
        var words = Ui.Col(3, Ui.Label(t.From, 14, soft), Ui.Label(t.Title, 19, ink, true, true), Ui.Label(t.Text, 16, new Color("443f35"), false, true), Ui.Gap(0, 4), answer);
        return Ui.Card(Ui.Row(16, l.Kind == "pallet" ? Ui.Photo(l.About, 76) : Ui.Icon("mail", 34, new Color("b8842c")), words.Wide()), 18, new Color("efe9db"), new Color("cfc5ae"));
    }

    // ---- company orders

    /// <summary>What goods would cost at the cheapest supplier who sells them new.</summary>
    private long Costs(string product)
    {
        long best = 0;
        foreach (var s in World.Suppliers) if (!s.Used && (s.Level <= W.S.Level || W.S.Sandbox) && W.Offers(s, W.Data.P(product)) && W.SupplierPrice(s, product) is var c && (best == 0 || c < best)) best = c;
        return best;
    }

    private void Companies()
    {
        if (W.S.Level < World.ContractLevel && !W.S.Sandbox) { NotYet("briefcase", World.ContractLevel, "Deliver to companies", "Offices, schools and hotels order many things at once. You set the goods aside, and somebody collects them on the day you agreed on."); return; }
        var all = W.S.Contracts;
        int offers = all.Count(q => q.Status == "offer"), work = all.Count(q => q.Status is "open" or "ready");
        _content.AddChild(Ui.Row(12, Tile("Offers", offers.ToString(), offers == 0 ? "Companies write now and then" : "waiting for your answer"), Tile("In work", $"{work} of {W.ContractLimit}", "at the same time"), Tile("Delivered", W.Counted("contracts").ToString(), W.Counted("contractsfailed") is > 0 and var bad ? $"{bad} not delivered" : ""),
            Tile("Earned in two weeks", Money.Round(W.S.Days.TakeLast(13).Append(W.S.Today).Sum(d => d.Money.GetValueOrDefault("contracts"))), "from companies")));
        var list = Ui.Col(12);
        foreach (var q in all.OrderBy(q => q.Status switch { "offer" => 0, "ready" => 1, "open" => 2, _ => 3 }).ThenBy(q => q.DueDay)) list.AddChild(q.Status is "offer" or "open" or "ready" ? CompanyCard(q) : Closed(q));
        if (all.Count == 0) list.AddChild(Ui.Card(Ui.Col(6, Ui.Label("No company has asked yet", 19, null, true), Ui.Label("New requests come in the morning. They pay a little less than the market price for each piece, but they take many at once and need no advice.", 16, Ui.Soft, false, true)), 18));
        Scrolling(list);
    }

    private Control Closed(Contract q) => new ClickRow(Table.Cells((Ui.Icon(q.Status == "delivered" ? "check" : "x", 20, q.Status == "delivered" ? Ui.Good : Ui.Faint), 22), (Ui.Col(-2, Ui.Label(q.Company, 17, null, true), Ui.Label(string.Join(", ", q.Lines.Select(l => $"{l.Qty} × {W.Data.P(l.Product).Model}")), 14, Ui.Soft)), 0),
        (Ui.Label(q.Status switch { "delivered" => "delivered", "failed" => "not delivered", _ => "declined" }, 15, q.Status == "failed" ? Ui.Coral : Ui.Soft), 130), (Table.Num(q.Status == "delivered" ? Money.Text(q.Price) : "", null, true), 110)), null, false, 8);

    private Control CompanyCard(Contract q)
    {
        bool offer = q.Status == "offer";
        var state = q.Coming ? ("collecting it now", Ui.Good) : q.Status switch { "offer" => ("new request", Ui.Gold), "ready" => ("ready to collect", Ui.Good), _ => ("in work", Ui.Teal) };
        int days = q.DueDay - W.S.Day;
        string due = days < 0 ? "too late" : days == 0 ? "needed today" : days == 1 ? "needed by tomorrow" : $"needed by {World.Weekdays[(q.DueDay - 1) % 7]}, in {days} days";
        var goods = Ui.Col(8);
        bool some = false, short_ = false;
        foreach (var l in q.Lines)
        {
            var p = W.Data.P(l.Product);
            int aside = W.AsideFor(q.Id, l.Product), have = W.WebStock(l.Product), left = l.Qty - aside, coming = W.Ordered(l.Product);
            some |= left > 0 && have > 0; short_ |= left > have + coming;
            string stock = left <= 0 ? "all set aside" : have >= left ? $"{have} in stock" : have + coming >= left ? $"{have} in stock, {coming} on the way" : $"{have} in stock, {(coming > 0 ? $"{coming} on the way, " : "")}{left - have - coming} short";
            Color tone = left <= 0 ? Ui.Good : have >= left ? Ui.Soft : have + coming >= left ? Ui.Blue : Ui.Gold;
            var more = left > have + coming ? Ui.Button("Order", () => { _find = p.Name; _group = "All"; Go("Suppliers"); }, "", "cart").Tip("Shows this product on the Suppliers page") : null;
            goods.AddChild(Table.Cells((Ui.Photo(p.Id, 44), 46), (Ui.Col(-2, Ui.Line1($"{l.Qty} × {p.Name}", 17, null, true), Ui.Label($"{Money.Text(l.Cost)} each", 14, Ui.Soft)), 0),
                (offer ? null : Ui.Row(8, Ui.Bar(aside, l.Qty, left <= 0 ? Ui.Good : Ui.Teal, 8), Ui.Label($"{aside} of {l.Qty}", 15, null, true).Min(58).Right()), offer ? 1 : 190), (Ui.Label(stock, 15, tone, false, true), 232), (more, 96)));
        }
        long cost = q.Lines.Sum(l => Costs(l.Product) * l.Qty), net = (long)(q.Price / (1 + W.TaxRate)) - cost;
        var right = Ui.Col(3, Ui.Label(Money.Text(q.Price), 24, null, true).Right(), Ui.Label($"about {Money.Round(net)} profit", 15, net > 0 ? Ui.Good : Ui.Bad).Right().Tip("The price without sales tax, minus what the goods cost at your cheapest supplier"), Ui.Label(due, 15, days < 1 ? Ui.Gold : Ui.Soft, days < 1).Right()).Min(210);
        var act = Ui.Row(8);
        if (offer)
        {
            act.AddChild(Ui.Label(q.AnswerBy <= W.S.Day ? "The offer ends tonight." : "The offer ends tomorrow night.", 15, Ui.Soft).Mid()); act.AddChild(Ui.Spring());
            act.AddChild(Ui.Button("Decline", () => Do(Op.AnswerContract, q.Id, 0))); act.AddChild(Ui.Button("Accept the order", () => Do(Op.AnswerContract, q.Id, 1), "main", "check"));
        }
        else
        {
            long penalty = q.Price * 12 / 100;
            if (!q.Coming) act.AddChild(Ui.Button("Give up", () => G.Open(new AskSheet(G, $"Give up the order for {q.Company}?", $"You pay {Money.Text(penalty)} for the broken contract, and your rating suffers a little.", "Give up", () => Do(Op.AnswerContract, q.Id, 0))), "flat"));
            act.AddChild(Ui.Spring());
            act.AddChild(q.Status == "ready" ? Ui.Label(q.Coming ? $"{q.Contact} is in the shop. Go to the counter." : $"{q.Contact} will come to collect it.", 15, Ui.Good).Mid() : Ui.Label($"If it is not ready in time you pay {Money.Text(penalty)}.", 15, Ui.Faint).Mid());
            if (!q.Coming && q.Lines.Any(l => W.AsideFor(q.Id, l.Product) > 0)) act.AddChild(Ui.Button("Put it back", () => Do(Op.SetAside, q.Id, 0)).Tip("Releases everything that is set aside, so that you can sell it"));
            if (q.Status == "open") { var b = Ui.Button("Set aside what is here", () => Do(Op.SetAside, q.Id, 1), some ? "main" : "", "box"); b.Disabled = !some; act.AddChild(b); }
        }
        var top = Ui.Row(18, Ui.Col(5, Ui.Row(10, Ui.Icon("briefcase", 22, Ui.Teal), Ui.Label(q.Company, 20, null, true), Ui.Chip(state.Item1, state.Item2, 14)), Ui.Label($"“{q.Story}” {q.Contact}", 16, Ui.Soft, false, true)).Wide(), right);
        return Ui.Card(Ui.Col(14, top, goods, new HSeparator(), act), 18);
    }

    // ---- regular customers

    private Control RegularsCard()
    {
        var all = W.S.Regulars;
        var c = Ui.Col(9, Ui.Row(10, Head("Regular customers", all.Count == 0 ? "Whoever is really happy comes back" : $"{all.Count} {(all.Count == 1 ? "person comes" : "people come")} again and again").Wide(), Ui.Label(all.Count.ToString(), 30, null, true)));
        bool locked = W.S.Level < World.LoyaltyLevel && !W.S.Sandbox;
        var card = Ui.Row(12, Ui.Icon("card", 26, W.S.Loyalty ? Ui.Good : locked ? Ui.Faint : Ui.Teal), Ui.Col(-1, Ui.Label("Loyalty cards", 17, locked ? Ui.Faint : null, true), Ui.Label($"{World.LoyaltyDiscount * 100:0} % off for regular customers. They come more often, and more people become regulars.", 15, Ui.Soft, false, true)).Wide());
        if (locked) card.AddChild(Ui.Chip($"Level {World.LoyaltyLevel}", Ui.Gold).Mid());
        else card.AddChild((W.S.Loyalty ? Ui.Button("Stop", () => Do(Op.SetPolicy, 0, s: "loyalty")) : Ui.Button(W.Counted("loyaltycards") > 0 ? "Hand out again" : $"Start for {Money.Round(World.LoyaltyPrice)}", () => Do(Op.SetPolicy, 1, s: "loyalty"), "main")).Mid());
        c.AddChild(Ui.Card(card, 12, Ui.Ink));
        foreach (var r in all.OrderByDescending(r => r.Spent).Take(8))
            c.AddChild(Table.Cells((Ui.Icon("heart", 18, r.Love > 60 ? Ui.Coral : r.Love > 35 ? Ui.Gold : Ui.Faint, r.Love > 60), 20), (Ui.Col(-3, Ui.Line1(r.Name, 16, null, true), Ui.Label($"since day {r.Since} · {r.Visits} {(r.Visits == 1 ? "purchase" : "purchases")}", 14, Ui.Soft)), 0), (Table.Num(Money.Round(r.Spent), null, true), 86)));
        if (all.Count > 8) c.AddChild(Ui.Label($"and {all.Count - 8} more", 15, Ui.Faint));
        return Ui.Card(c, 16);
    }

    // ---- security and insurance

    private Control SecurityCard()
    {
        var c = Ui.Col(10, Head("Security"));
        int cams = W.Cameras;
        var seen = W.S.Furniture.Where(f => W.Data.F(f.Def).HoldsStock && f.Z > -8.5f).ToList(); // shelves in the sales rooms
        int watched = seen.Count(f => W.Watched(f.X, f.Z));
        c.AddChild(Ui.Row(12, Ui.Icon("eye", 24, cams > 0 && watched == seen.Count ? Ui.Good : cams > 0 ? Ui.Gold : Ui.Faint), Ui.Col(-1, Ui.Label(cams == 0 ? "No camera" : $"{cams} {(cams == 1 ? "camera" : "cameras")}", 17, null, true),
            Ui.Label(cams == 0 ? "Nobody sees it when something disappears from a shelf. One camera watches a whole room." : watched == seen.Count ? "All shelves are watched. You hear an alarm when somebody pockets something." : $"{watched} of {seen.Count} shelves are watched. Every room needs its own camera.", 15, Ui.Soft, false, true)).Wide(),
            cams == 0 || watched < seen.Count ? Ui.Button("Buy a camera", () => { G.CloseAll(); G.Enter(new Play.BuildMode("Camera")); }, "", "hammer").Mid() : null));
        if (W.Counted("stolen") + W.Counted("caught") > 0) c.AddChild(Ui.Label($"So far: {W.Counted("stolen")} stolen, {W.Counted("caught")} thieves caught.", 15, Ui.Soft));
        c.AddChild(new HSeparator());
        c.AddChild(Ui.Row(12, Ui.Icon("shield", 24, W.S.Insured ? Ui.Good : Ui.Faint), Ui.Col(-1, Ui.Label(W.S.Insured ? "Insured with Harbourline" : "Not insured", 17, null, true), Ui.Label(W.S.Insured ? $"Pays 80 percent of thefts and repairs. Costs {Money.Text(W.InsuranceFee())} a day." : "Insurance companies write to shops from level 3 on.", 15, Ui.Soft, false, true)).Wide(),
            W.S.Insured ? Ui.Button("Cancel", () => Do(Op.SetPolicy, 0, s: "insurance")).Mid() : null));
        return Ui.Card(c, 16);
    }

    // ---- house rules, for free play

    private Control RulesCard()
    {
        var c = Ui.Col(9, Head("Rules of the game", "Free play lets you change them at any time"));
        void Step(string name, string rule, int now, int step, string unit) => c.AddChild(Ui.Row(10, Ui.Label(name, 16).Wide().Mid(), Table.Stepper(Ui.Label($"{now}{unit}", 17, null, true).Min(72), d => Do(Op.SetPolicy, now + d * step, s: rule))));
        void Switch(string name, string rule, bool on)
        {
            var sw = new CheckButton { ButtonPressed = on, FocusMode = FocusModeEnum.None };
            sw.Toggled += v => { if (!G.Do(Op.SetPolicy, v ? 1 : 0, s: rule)) sw.SetPressedNoSignal(!v); };
            c.AddChild(Ui.Row(10, Ui.Label(name, 16).Wide().Mid(), sw));
        }
        Step("Sales tax", "tax", W.S.TaxPercent, 1, " %");
        Step("Visitors", "visitors", (int)Math.Round(W.S.DemandSetting * 100), 10, " %");
        Step("How much market prices move", "market", (int)Math.Round(W.S.VolatilitySetting * 100), 20, " %");
        Switch("Shoplifters", "theft", W.S.Theft);
        Switch("Power cuts", "power", W.S.PowerCuts);
        return Ui.Card(c, 16);
    }

    // ---- the week of an employee

    /// <summary>Seven small switches, Monday to Sunday: a lit day is a working day.</summary>
    private Control Week(Staff s)
    {
        var row = Ui.Row(4);
        int today = (W.S.Day - 1) % 7;
        for (int d = 0; d < 7; d++)
        {
            int day = d; bool free = (s.Off >> d & 1) == 1;
            var b = Ui.Button(World.Weekdays[d][..2], () => Do(Op.SetDayOff, s.Id, day, c: free ? 0 : 1), "flat").Min(38, 30);
            b.AddThemeFontSizeOverride("font_size", 14);
            b.AddThemeColorOverride("font_color", free ? Ui.Faint : Ui.Text);
            foreach (string look in new[] { "normal", "hover", "pressed" }) b.AddThemeStyleboxOverride(look, Ui.Box(free ? new Color(Ui.Ink, 0.8f) : new Color(Ui.Teal, look == "hover" ? 0.45f : 0.30f), 6, d == today ? Ui.Gold : free ? Ui.Line : new Color(Ui.Teal, 0.6f), d == today ? 2 : 1, 4, 2));
            row.AddChild(b.Tip($"{World.Weekdays[d]}: {(free ? "free, without pay" : "works")}. Click to change{(d == today ? " from next week on" : "")}"));
        }
        return row;
    }
}
