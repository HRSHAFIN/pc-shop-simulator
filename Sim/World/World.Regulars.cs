namespace PCShop.Sim;

// People who come back, loyalty cards, and used parts that customers want to sell.
public sealed partial class World
{
    public const int LoyaltyLevel = 3, TradeLevel = 3, MaxRegulars = 40;
    public const double LoyaltyDiscount = 0.03;

    /// <summary>A regular customer whose day has come, if there is one.</summary>
    private bool RegularVisitor()
    {
        Regular? next = null;
        foreach (var r in S.Regulars)
            if (r.NextDay <= S.Day && (next == null || r.NextDay < next.NextDay) && !S.Customers.Exists(c => c.Regular == r.Id || (c.Female == r.Female && c.Look == r.Look))) next = r;
        if (next == null) return false;
        next.NextDay = S.Day + _rLife.Range(2, S.Loyalty ? 6 : 8);
        var c = MakeShopper(Array.Find(Archetypes, a => a.Type == next.Type) ?? Archetypes[0]);
        c.Name = next.Name; c.Look = next.Look; c.Female = next.Female; c.Regular = next.Id;
        c.PatienceRate *= 0.75;
        c.Elasticity *= 0.85;
        c.Quality = Math.Min(1, c.Quality + 0.06);
        if (S.Loyalty) c.Discount = LoyaltyDiscount;
        Spawn(c);
        return true;
    }

    /// <summary>What somebody takes home from this visit: perhaps the wish to come again, perhaps the opposite.</summary>
    private void Remember(Customer c, double score)
    {
        if (RegularById(c.Regular) is { } r)
        {
            r.LastDay = S.Day;
            if (c.Bought) { r.Visits++; r.Spent += c.Paid; }
            r.Love = Math.Clamp(r.Love + (score - 64) * 0.6, 0, 100);
            if (r.Love >= 22) return;
            S.Regulars.Remove(r);
            Count("lostregulars");
            Note(T("regulars.was-a-regular-customer-after", r.Name), "bad");
            return;
        }
        if (!c.Bought || c.Visit is not ("" or "collect") || score < 73 || S.Regulars.Count >= MaxRegulars || !_rLife.Chance(S.Loyalty ? 0.11 : 0.055) || S.Regulars.Exists(x => x.Name == c.Name)) return;
        S.Regulars.Add(new Regular
        {
            Id = NewId(), Name = c.Name, Look = c.Look, Female = c.Female, Type = c.Type == CustomerType.Visitor ? _rLife.Pick(Archetypes).Type : c.Type,
            Visits = 1, Since = S.Day, LastDay = S.Day, NextDay = S.Day + _rLife.Range(2, 6), Love = Math.Min(80, score - 12), Spent = c.Paid,
        });
        Count("regulars");
        Say("regular", S.Regulars[^1].Id, c.Id, c.X, c.Z, c.Name);
        if (S.Regulars.Count is 1 or 2 or 5 or 10 or 20 or 30 or MaxRegulars) Note(S.Regulars.Count <= 2 ? T("regulars.likes-it-here-and-will", c.Name) : T("regulars.likes-it-here-you-now", c.Name, S.Regulars.Count), "good");
    }

    /// <summary>Switches a house rule. S: loyalty or insurance; in free play also tax, visitors, market, theft and power. A: the value.</summary>
    private Msg? SetPolicy(in Cmd c, bool apply)
    {
        switch (c.S)
        {
            case "loyalty":
                if (c.A == 1 && S.Level < LoyaltyLevel && !S.Sandbox) return T("common.unlocks-at-level", LoyaltyLevel);
                if ((c.A == 1) == S.Loyalty) return S.Loyalty ? T("regulars.the-cards-are-already-in") : T("regulars.there-are-no-loyalty-cards");
                bool first = Counted("loyaltycards") == 0;
                if (c.A == 1 && first && S.Cash < Economy.LoyaltyCards) return T("common.you-need", Economy.LoyaltyCards);
                if (!apply) return null;
                if (c.A == 1 && first) { Pay(Economy.LoyaltyCards, "marketing", T("common.loyalty-cards")); Count("loyaltycards"); }
                S.Loyalty = c.A == 1;
                return null;
            case "insurance":
                if (c.A == 1) return S.Insured ? T("regulars.you-are-insured") : T("regulars.wait-for-the-insurance-company");
                if (!S.Insured) return T("regulars.you-have-no-insurance");
                if (apply) S.Insured = false;
                return null;
        }
        if (!S.Sandbox) return T("regulars.this-is-fixed-for-the");
        switch (c.S)
        {
            case "tax": if (c.A is < 0 or > 25) return T("regulars.choose-0-to-25-percent"); if (apply) S.TaxPercent = c.A; return null;
            case "visitors": if (c.A is < 50 or > 200) return T("regulars.choose-50-to-200-percent"); if (apply) S.DemandSetting = c.A / 100.0; return null;
            case "market": if (c.A is < 0 or > 200) return T("regulars.choose-0-to-200-percent"); if (apply) S.VolatilitySetting = c.A / 100.0; return null;
            case "theft": if (apply) S.Theft = c.A == 1; return null;
            case "power": if (apply) S.PowerCuts = c.A == 1; return null;
        }
        return T("regulars.unknown-rule");
    }

    // ---- used parts

    private static readonly Msg[] TradeSound = [T("regulars.i-bought-a-better-one"), T("regulars.it-was-in-my-old"), T("regulars.a-present-i-never-needed"), T("regulars.im-switching-to-a-laptop"), T("regulars.it-ran-every-evening-for")];
    private static readonly Msg[] TradeDoubtful = [T("regulars.i-think-it-works-i"), T("regulars.it-was-in-a-box"), T("regulars.my-cousin-gave-it-to"), T("regulars.it-got-a-bit-hot"), T("regulars.id-rather-sell-it-today")];

    /// <summary>Somebody brings a used part to sell.</summary>
    private void OfferTrade()
    {
        var pool = Data.Products.Where(p => p.Category is "gpu" or "cpu" or "ram" or "ssd" or "hdd" or "psu" or "monitor" or "keyboard" or "headset" or "motherboard" && Around(p, S.Level) && !Fresh(p) && p.Price.N >= 3_500).ToList();
        var p = _rLife.Pick(pool);
        var c = Make(Archetypes[_rLife.Range(0, 4)]);
        c.Type = CustomerType.Visitor;
        c.Visit = "sell";
        double roll = _rLife.NextDouble();
        c.Hidden = roll < 0.12 ? Defect.Dead : roll < 0.24 ? Defect.Unstable : roll < 0.36 ? Defect.Cosmetic : Defect.None;
        // What they say is often, but not always, a hint.
        bool doubtful = _rLife.Chance(c.Hidden is Defect.Dead or Defect.Unstable ? 0.75 : 0.22);
        var market = _market[p.Id].Price;
        c.Offer = Agreed(market * _rLife.Between(0.40, 0.66));
        c.Floor = Taka.Min(c.Offer, Agreed(c.Offer * _rLife.Between(0.68, 0.94)));
        c.Wants.Add(new Want { Category = p.Category, Brand = p.Id, Story = _rLife.Pick(doubtful ? TradeDoubtful : TradeSound) });
        Spawn(c);
    }

    /// <summary>An amount two people agree on: tens for small things, then fifties and hundreds.</summary>
    public static Taka Agreed(Taka t) => Taka.Max(new(10), t.To(BidStep(t)));
    public static long BidStep(Taka t) => t.N < 1_000 ? 10 : t.N < 5_000 ? 50 : 100;

    /// <summary>Answers somebody who sells a used part. A customer; B: 0 no, 1 pay what they ask, 2 offer N Taka, 3 test it first.</summary>
    private Msg? TradeIn(int actor, in Cmd c, bool apply)
    {
        var k = Visitor(c.A, "sell", out var bad);
        if (k == null || bad != null) return bad;
        var p = Data.P(k.Wants[0].Brand);
        switch (c.B)
        {
            case 0:
                if (!apply) return null;
                Speak(k, _rLife.Pick([T("regulars.all-right-ill-keep-it"), T("regulars.no-problem-ill-ask-around"), T("regulars.pity-bye")]));
                Served(k, 0.7);
                return null;
            case 1:
                if (S.Cash < k.Offer) return T("regulars.you-cannot-pay-that-much");
                if (apply) BuyUsed(actor, k, p, k.Offer);
                return null;
            case 2:
                var bid = new Taka(c.N);
                if (c.N < 10 || bid >= k.Offer) return T("regulars.offer-less-than-they-ask");
                if (S.Cash < bid) return T("regulars.you-cannot-pay-that-much");
                if (!apply) return null;
                if (bid >= k.Floor) { BuyUsed(actor, k, p, bid); return null; }
                if (bid < k.Floor * 0.7 || ++k.Rounds >= 3)
                {
                    Speak(k, bid < k.Floor * 0.7 ? T("regulars.are-you-joking-id-rather") : T("regulars.then-we-have-no-deal"));
                    Served(k, 0.3);
                    return null;
                }
                k.Offer = Taka.Max(k.Floor, Agreed(k.Offer - (k.Offer - k.Floor) * 0.5));
                k.Patience -= 10;
                Speak(k, T("regulars.hmm-i-could-go-down", k.Offer));
                return null;
            case 3:
                if (k.Checked) return T("regulars.you-have-tested-it-already");
                if (S.PowerOut) return NoPower;
                if (!apply) return null;
                k.Checked = true;
                k.Patience -= 14;
                k.Found = k.Hidden == Defect.Unstable && _rLife.Chance(0.35) ? Defect.None : k.Hidden;
                if (k.Found == Defect.Dead) { k.Offer = Agreed(k.Offer * 0.2); k.Floor = Agreed(k.Floor * 0.12); Speak(k, T("regulars.but-last-week-it-worked")); }
                else if (k.Found == Defect.Unstable) { k.Offer = Agreed(k.Offer * 0.55); k.Floor = Agreed(k.Floor * 0.45); Speak(k, T("regulars.oh-id-let-it-go")); }
                else Speak(k, T("regulars.see-it-works"));
                Say("tested", k.Id, (int)k.Found, k.X, k.Z, p.Id);
                return null;
        }
        return T("common.choose-what-to-do");
    }

    private void BuyUsed(int actor, Customer k, ProductDef p, Taka price)
    {
        Pay(price, "tradein", p.Name);
        var u = NewUnit(p.Id, price, "tradein");
        u.Condition = Condition.Used;
        u.Defect = k.Hidden;
        var h = HandOf(actor);
        if (actor <= MaxPlayers && h.Carton == 0 && CanCarry(actor, h, Data.P(u.Product))) Move(u, Place.Hand, actor); else PutAwaySomewhere(u);
        k.Bought = true;
        k.Fit = 0.9; k.PriceFeel = Det.Clamp01(0.55 + price / _market[p.Id].Price * 0.7);
        Speak(k, _rLife.Pick([T("regulars.deal-thank-you"), T("regulars.great-that-pays-for-my"), T("regulars.good-to-know-it-goes")]));
        Say("bought", k.Id, u.Id, k.X, k.Z, p.Id, price);
        Count("tradeins");
        AddXp(6);
        Served(k, 0.9);
    }
}
