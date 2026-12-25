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
        var answer = Ui.Row(8, Ui.Label(l.EndDay == W.S.Day ? T("computer.answer-today") : T("computer.answer-by", World.WeekdayOf(l.EndDay)), 14, soft).Mid(), Ui.Spring());
        if (l.Kind == "inspection") answer.AddChild(Ui.Button(T("computer.put-it-away"), () => Do(Op.AnswerLetter, l.Id, 1), "main", "check"));
        else { answer.AddChild(Ui.Button(t.No, () => Do(Op.AnswerLetter, l.Id, 0))); answer.AddChild(Ui.Button(t.Yes, () => Do(Op.AnswerLetter, l.Id, 1), "main", "check")); }
        var words = Ui.Col(3, Ui.Label(t.From, 14, soft), Ui.Label(t.Title, 19, ink, true, true), Ui.Label(t.Text, 16, new Color("443f35"), false, true), Ui.Gap(0, 4), answer);
        return Ui.Card(Ui.Row(16, l.Kind == "pallet" ? Ui.Photo(l.About, 76) : Ui.Icon("mail", 34, new Color("b8842c")), words.Wide()), 18, new Color("efe9db"), new Color("cfc5ae"));
    }

    // ---- company orders

    /// <summary>What goods would cost at the cheapest supplier who sells them new.</summary>
    private Taka Costs(string product)
    {
        var best = Taka.Zero;
        foreach (var s in W.Suppliers) if (!s.Used && (s.Level <= W.S.Level || W.S.Sandbox) && W.Offers(s, W.Data.P(product)) && W.SupplierPrice(s, product) is var c && (best == Taka.Zero || c < best)) best = c;
        return best;
    }

    private void Companies()
    {
        if (W.S.Level < World.ContractLevel && !W.S.Sandbox) { NotYet("briefcase", World.ContractLevel, T("computer.deliver-to-companies"), T("computer.offices-schools-and-hotels-order")); return; }
        var all = W.S.Contracts;
        int offers = all.Count(q => q.Status == "offer"), work = all.Count(q => q.Status is "open" or "ready");
        _content.AddChild(Ui.Row(12, Tile(T("computer.offers"), offers.ToString(), offers == 0 ? T("computer.companies-write-now-and-then") : T("computer.waiting-for-your-answer")), Tile(T("computer.in-work-2"), T("computer.of", work, W.ContractLimit), T("computer.at-the-same-time")), Tile(T("computer.delivered"), W.Counted("contracts").ToString(), W.Counted("contractsfailed") is > 0 and var bad ? T("computer.not-delivered-2", bad) : ""),
            Tile(T("computer.earned-in-two-weeks"), Money.Text(W.S.Days.TakeLast(13).Append(W.S.Today).Sum(d => d.Money.GetValueOrDefault("contracts"))), T("computer.from-companies"))));
        var list = Ui.Col(12);
        foreach (var q in all.OrderBy(q => q.Status switch { "offer" => 0, "ready" => 1, "open" => 2, _ => 3 }).ThenBy(q => q.DueDay)) list.AddChild(q.Status is "offer" or "open" or "ready" ? CompanyCard(q) : Closed(q));
        if (all.Count == 0) list.AddChild(Ui.Card(Ui.Col(6, Ui.Label(T("computer.no-company-has-asked-yet"), 19, null, true), Ui.Label(T("computer.new-requests-come-in-the"), 16, Ui.Soft, false, true)), 18));
        Scrolling(list);
    }

    private Control Closed(Contract q) => new ClickRow(Table.Cells((Ui.Icon(q.Status == "delivered" ? "check" : "x", 20, q.Status == "delivered" ? Ui.Good : Ui.Faint), 22), (Ui.Col(-2, Ui.Label(q.Company, 17, null, true), Ui.Label(string.Join(", ", q.Lines.Select(l => $"{l.Qty} × {W.Data.P(l.Product).Model}")), 14, Ui.Soft)), 0),
        (Ui.Label(q.Status switch { "delivered" => T("computer.state-delivered"), "failed" => T("computer.not-delivered"), _ => T("computer.state-declined") }, 15, q.Status == "failed" ? Ui.Coral : Ui.Soft), 130), (Table.Num(q.Status == "delivered" ? Money.Text(q.Price) : "", null, true), 110)), null, false, 8);

    private Control CompanyCard(Contract q)
    {
        bool offer = q.Status == "offer";
        var state = q.Coming ? (T("computer.collecting-it-now"), Ui.Good) : q.Status switch { "offer" => (T("computer.new-request"), Ui.Gold), "ready" => (T("computer.ready-to-collect-2"), Ui.Good), _ => (T("computer.in-work"), Ui.Teal) };
        int days = q.DueDay - W.S.Day;
        string due = days < 0 ? T("computer.too-late") : days == 0 ? T("computer.needed-today") : days == 1 ? T("computer.needed-by-tomorrow") : T("computer.needed-by-in-days", World.WeekdayOf(q.DueDay), days);
        var goods = Ui.Col(8);
        bool some = false, short_ = false;
        foreach (var l in q.Lines)
        {
            var p = W.Data.P(l.Product);
            int aside = W.AsideFor(q.Id, l.Product), have = W.WebStock(l.Product), left = l.Qty - aside, coming = W.Ordered(l.Product);
            some |= left > 0 && have > 0; short_ |= left > have + coming;
            string stock = left <= 0 ? T("computer.all-set-aside") : have >= left ? T("computer.in-stock", have) : have + coming >= left ? T("computer.in-stock-on-the-way", have, coming) : T("computer.in-stock-short", have, coming > 0 ? T("computer.on-the-way-2", coming) : "", left - have - coming);
            Color tone = left <= 0 ? Ui.Good : have >= left ? Ui.Soft : have + coming >= left ? Ui.Blue : Ui.Gold;
            var more = left > have + coming ? Ui.Button(T("computer.order"), () => { _find = p.Name; _group = "all"; Go("suppliers"); }, "", "cart").Tip(T("computer.shows-this-product-on-the")) : null;
            goods.AddChild(Table.Cells((Ui.Photo(p.Id, 44), 46), (Ui.Col(-2, Ui.Line1($"{l.Qty} × {p.Name}", 17, null, true), Ui.Label(T("computer.each", l.Cost), 14, Ui.Soft)), 0),
                (offer ? null : Ui.Row(8, Ui.Bar(aside, l.Qty, left <= 0 ? Ui.Good : Ui.Teal, 8), Ui.Label(T("computer.of", aside, l.Qty), 15, null, true).Min(58).Right()), offer ? 1 : 190), (Ui.Label(stock, 15, tone, false, true), 232), (more, 96)));
        }
        Taka cost = q.Lines.Sum(l => Costs(l.Product) * l.Qty), net = q.Price - W.TaxIn(q.Price) - cost;
        var right = Ui.Col(3, Ui.Label(Money.Text(q.Price), 24, null, true).Right(), Ui.Label(T("computer.about-profit", net), 15, net > Taka.Zero ? Ui.Good : Ui.Bad).Right().Tip(T("computer.the-price-without-sales-tax")), Ui.Label(due, 15, days < 1 ? Ui.Gold : Ui.Soft, days < 1).Right()).Min(210);
        var act = Ui.Row(8);
        if (offer)
        {
            act.AddChild(Ui.Label(q.AnswerBy <= W.S.Day ? T("computer.the-offer-ends-tonight") : T("computer.the-offer-ends-tomorrow-night"), 15, Ui.Soft).Mid()); act.AddChild(Ui.Spring());
            act.AddChild(Ui.Button(T("computer.decline"), () => Do(Op.AnswerContract, q.Id, 0))); act.AddChild(Ui.Button(T("computer.accept-the-order"), () => Do(Op.AnswerContract, q.Id, 1), "main", "check"));
        }
        else
        {
            var penalty = World.Penalty(q);
            if (!q.Coming) act.AddChild(Ui.Button(T("computer.give-up"), () => G.Open(new AskSheet(G, T("computer.give-up-the-order-for", q.Company), T("computer.you-pay-for-the-broken", penalty), T("computer.give-up"), () => Do(Op.AnswerContract, q.Id, 0))), "flat"));
            act.AddChild(Ui.Spring());
            act.AddChild(q.Status == "ready" ? Ui.Label(q.Coming ? T("computer.is-in-the-shop-go", q.Contact) : T("computer.will-come-to-collect-it", q.Contact), 15, Ui.Good).Mid() : Ui.Label(T("computer.if-it-is-not-ready", penalty), 15, Ui.Faint).Mid());
            if (!q.Coming && q.Lines.Any(l => W.AsideFor(q.Id, l.Product) > 0)) act.AddChild(Ui.Button(T("computer.put-it-back"), () => Do(Op.SetAside, q.Id, 0)).Tip(T("computer.releases-everything-that-is-set")));
            if (q.Status == "open") { var b = Ui.Button(T("computer.set-aside-what-is-here"), () => Do(Op.SetAside, q.Id, 1), some ? "main" : "", "box"); b.Disabled = !some; act.AddChild(b); }
        }
        var top = Ui.Row(18, Ui.Col(5, Ui.Row(10, Ui.Icon("briefcase", 22, Ui.Teal), Ui.Label(q.Company, 20, null, true), Ui.Chip(state.Item1, state.Item2, 14)), Ui.Label($"“{q.Story}” {q.Contact}", 16, Ui.Soft, false, true)).Wide(), right);
        return Ui.Card(Ui.Col(14, top, goods, new HSeparator(), act), 18);
    }

    // ---- regular customers

    private Control RegularsCard()
    {
        var all = W.S.Regulars;
        var c = Ui.Col(9, Ui.Row(10, Head(T("computer.regular-customers"), all.Count == 0 ? T("computer.whoever-is-really-happy-comes") : T("computer.again-and-again", all.Count)).Wide(), Ui.Label(all.Count.ToString(), 30, null, true)));
        bool locked = W.S.Level < World.LoyaltyLevel && !W.S.Sandbox;
        var card = Ui.Row(12, Ui.Icon("card", 26, W.S.Loyalty ? Ui.Good : locked ? Ui.Faint : Ui.Teal), Ui.Col(-1, Ui.Label(T("common.loyalty-cards"), 17, locked ? Ui.Faint : null, true), Ui.Label(T("computer.off-for-regular-customers-they", World.LoyaltyDiscount * 100), 15, Ui.Soft, false, true)).Wide());
        if (locked) card.AddChild(Ui.Chip(T("common.level", World.LoyaltyLevel), Ui.Gold).Mid());
        else card.AddChild((W.S.Loyalty ? Ui.Button(T("computer.stop"), () => Do(Op.SetPolicy, 0, s: "loyalty")) : Ui.Button(W.Counted("loyaltycards") > 0 ? T("computer.hand-out-again") : T("computer.start-for", W.Economy.LoyaltyCards), () => Do(Op.SetPolicy, 1, s: "loyalty"), "main")).Mid());
        c.AddChild(Ui.Card(card, 12, Ui.Ink));
        foreach (var r in all.OrderByDescending(r => r.Spent).Take(8))
            c.AddChild(Table.Cells((Ui.Icon("heart", 18, r.Love > 60 ? Ui.Coral : r.Love > 35 ? Ui.Gold : Ui.Faint, r.Love > 60), 20), (Ui.Col(-3, Ui.Line1(r.Name, 16, null, true), Ui.Label(T("computer.since-day-2", r.Since, r.Visits), 14, Ui.Soft)), 0), (Table.Num(Money.Text(r.Spent), null, true), 86)));
        if (all.Count > 8) c.AddChild(Ui.Label(T("computer.and-more-2", all.Count - 8), 15, Ui.Faint));
        return Ui.Card(c, 16);
    }

    // ---- security and insurance

    private Control SecurityCard()
    {
        var c = Ui.Col(10, Head(T("computer.security")));
        int cams = W.Cameras;
        var seen = W.S.Furniture.Where(f => W.Data.F(f.Def).HoldsStock && f.Z > -8.5f).ToList(); // shelves in the sales rooms
        int watched = seen.Count(f => W.Watched(f.X, f.Z));
        c.AddChild(Ui.Row(12, Ui.Icon("eye", 24, cams > 0 && watched == seen.Count ? Ui.Good : cams > 0 ? Ui.Gold : Ui.Faint), Ui.Col(-1, Ui.Label(cams == 0 ? T("computer.no-camera") : T("computer.cameras", cams), 17, null, true),
            Ui.Label(cams == 0 ? T("computer.nobody-sees-it-when-something") : watched == seen.Count ? T("computer.all-shelves-are-watched-you") : T("computer.of-shelves-are-watched-every", watched, seen.Count), 15, Ui.Soft, false, true)).Wide(),
            cams == 0 || watched < seen.Count ? Ui.Button(T("computer.buy-a-camera"), () => { G.CloseAll(); G.Enter(new Play.BuildMode("Camera")); }, "", "hammer").Mid() : null));
        if (W.Counted("stolen") + W.Counted("caught") > 0) c.AddChild(Ui.Label(T("computer.so-far-stolen-thieves-caught", W.Counted("stolen"), W.Counted("caught")), 15, Ui.Soft));
        c.AddChild(new HSeparator());
        c.AddChild(Ui.Row(12, Ui.Icon("shield", 24, W.S.Insured ? Ui.Good : Ui.Faint), Ui.Col(-1, Ui.Label(W.S.Insured ? T("computer.insured-with-harbourline") : T("computer.not-insured"), 17, null, true), Ui.Label(W.S.Insured ? T("computer.pays-80-percent-of-thefts", W.InsuranceFee()) : T("computer.insurance-companies-write-to-shops"), 15, Ui.Soft, false, true)).Wide(),
            W.S.Insured ? Ui.Button(T("common.cancel"), () => Do(Op.SetPolicy, 0, s: "insurance")).Mid() : null));
        return Ui.Card(c, 16);
    }

    // ---- house rules, for free play

    private Control RulesCard()
    {
        var c = Ui.Col(9, Head(T("computer.rules-of-the-game"), T("computer.free-play-lets-you-change")));
        void Step(string name, string rule, int now, int step, string unit) => c.AddChild(Ui.Row(10, Ui.Label(name, 16).Wide().Mid(), Table.Stepper(Ui.Label($"{now}{unit}", 17, null, true).Min(72), d => Do(Op.SetPolicy, now + d * step, s: rule))));
        void Switch(string name, string rule, bool on)
        {
            var sw = new CheckButton { ButtonPressed = on, FocusMode = FocusModeEnum.None };
            sw.Toggled += v => { if (!G.Do(Op.SetPolicy, v ? 1 : 0, s: rule)) sw.SetPressedNoSignal(!v); };
            c.AddChild(Ui.Row(10, Ui.Label(name, 16).Wide().Mid(), sw));
        }
        Step(T("common.sales-tax"), "tax", W.S.TaxPercent, 1, " %");
        Step(T("common.visitors"), "visitors", (int)Math.Round(W.S.DemandSetting * 100), 10, " %");
        Step(T("computer.how-much-market-prices-move"), "market", (int)Math.Round(W.S.VolatilitySetting * 100), 20, " %");
        Switch(T("common.shoplifters"), "theft", W.S.Theft);
        Switch(T("common.power-cuts"), "power", W.S.PowerCuts);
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
            var b = Ui.Button(World.DayShort(d), () => Do(Op.SetDayOff, s.Id, day, c: free ? 0 : 1), "flat").Min(38, 30);
            b.AddThemeFontSizeOverride("font_size", 14);
            b.AddThemeColorOverride("font_color", free ? Ui.Faint : Ui.Text);
            foreach (string look in new[] { "normal", "hover", "pressed" }) b.AddThemeStyleboxOverride(look, Ui.Box(free ? new Color(Ui.Ink, 0.8f) : new Color(Ui.Teal, look == "hover" ? 0.45f : 0.30f), 6, d == today ? Ui.Gold : free ? Ui.Line : new Color(Ui.Teal, 0.6f), d == today ? 2 : 1, 4, 2));
            row.AddChild(b.Tip(T("computer.click-to-change", World.Weekday(d), free ? T("computer.free-without-pay") : "works", d == today ? T("computer.from-next-week-on") : "")));
        }
        return row;
    }
}
