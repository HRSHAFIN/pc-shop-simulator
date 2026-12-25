namespace PCShop.Sim;

public sealed record LetterText(Msg From, Msg Title, Msg Text, Msg Yes, Msg No);

// Letters that ask for a decision, and what follows from the answer.
public sealed partial class World
{
    /// <summary>Whether something that lasts for some days is going on: door, stuffy, school, blog or inspection.</summary>
    public bool Active(string effect) { foreach (var e in S.Effects) if (e.Kind == effect && e.From <= S.Day && e.Until >= S.Day) return true; return false; }

    /// <summary>What the insurance costs each day.</summary>
    public Taka InsuranceFee() => Economy.Insurance.Base + Economy.Insurance.PerStage * S.Stage;

    /// <summary>A letter in words.</summary>
    public LetterText Read(Letter l) => l.Kind switch
    {
        "door" => new(T("letters.halden-building-service"), T("letters.your-sliding-door-is-wearing"), T("letters.at-our-check-up-the", l.Cost), T("letters.replace-it"), T("letters.wait-and-see")),
        "aircon" => new(T("letters.halden-building-service"), T("letters.the-air-conditioning-is-dripping"), T("letters.a-service-costs-without-it", l.Cost), T("letters.order-the-service"), T("letters.wait-and-see")),
        "school" => new(T("letters.northgate-school"), T("letters.would-you-sponsor-our-coding"), T("letters.with-we-could-buy-ten", l.Cost), T("letters.sponsor-the-club"), T("letters.not-this-time")),
        "blog" => new(T("letters.pixelpost-the-hardware-blog"), T("letters.we-would-like-to-write"), T("letters.we-visit-small-shops-that", l.Cost), T("letters.send-the-package"), T("letters.no-thank-you")),
        "inspection" => new(T("letters.city-fire-department"), T("letters.fire-safety-inspection-tomorrow"), T("letters.we-will-come-by-tomorrow", l.Cost), T("letters.all-right"), T("letters.all-right")),
        "insurance" => new(T("common.harbourline-insurance"), T("letters.is-your-shop-covered"), T("letters.for-a-day-we-pay", l.Cost, (int)Math.Round(Economy.Insurance.Pays * 100)), T("letters.insure-the-shop"), T("letters.no-insurance")),
        "pallet" => new(Msg.Plain(SupplierById("nordhall").Name), T("letters.remaining-stock-today-only"), T("letters.we-have-cartons-of-left", l.Amount, Data.P(l.About).Name, l.Amount * Data.P(l.About).PackSize, l.Cost, l.Cost / Math.Max(1, l.Amount * Data.P(l.About).PackSize)), T("letters.buy-them-all"), T("letters.no-thank-you")),
        _ => throw new InvalidOperationException("Unknown letter " + l.Kind),
    };

    private void LettersMorning()
    {
        foreach (var e in S.Effects.ToArray())
        {
            if (e.From == S.Day)
            {
                Msg start = e.Kind switch
                {
                    "door" => T("letters.the-sliding-door-is-stuck"), "stuffy" => T("letters.the-air-conditioning-has-stopped"),
                    "school" => T("letters.northgate-school-thanks-you-in"), "blog" => T("letters.pixelpost-has-written-about-your"), "noblog" => T("letters.pixelpost-has-printed-a-story"),
                    "inspection" => T("letters.the-fire-department-comes-today"), _ => default,
                };
                if (!start.Empty) Note(start, e.Kind is "school" or "blog" ? "good" : e.Kind == "inspection" ? "warn" : "bad");
            }
            if (e.Until == S.Day - 1 && e.Kind is "door" or "stuffy" && e.Until == S.Day - 1)
            {
                var own = S.Insured ? e.Cost * (1 - Economy.Insurance.Pays) : e.Cost;
                Pay(own, "repairs", e.Kind == "door" ? T("letters.sliding-door") : T("letters.air-conditioning"));
                Note(T("letters.works-again-the-emergency-repair", e.Kind == "door" ? T("letters.the-sliding-door") : T("letters.the-air-conditioning"), own, S.Insured ? T("letters.the-insurance-paid-the-rest") : ""));
            }
        }
        S.Effects.RemoveAll(e => e.Until < S.Day);
        foreach (var l in S.Letters.Where(l => l.EndDay < S.Day).ToList()) { S.Letters.Remove(l); Resolve(l, false); }
        if (S.Day < 4 || S.Letters.Count > 1 || !_rLife.Chance(0.40)) return;
        MakeLetter();
    }

    private void MakeLetter()
    {
        var kinds = new List<string>();
        void May(string kind, bool ok) { if (ok && !S.LetterLog.Contains(kind) && !S.Effects.Exists(e => e.Kind == kind)) kinds.Add(kind); }
        May("door", S.Day >= 6); May("aircon", S.Day >= 5 && !Active("stuffy")); May("school", S.Level >= 2); May("blog", S.Level >= 3); May("inspection", true); May("insurance", S.Level >= 3 && !S.Insured); May("pallet", S.Level >= 2);
        if (kinds.Count == 0) return;
        WriteLetter(_rLife.Pick(kinds));
    }

    private void WriteLetter(string kind)
    {
        var l = new Letter { Id = NewId(), Kind = kind, Day = S.Day, EndDay = S.Day };
        double size = 0.8 + 0.2 * S.Level;
        switch (kind)
        {
            case "door": l.Cost = Rounded(Economy.Letters.Door * size); break;
            case "aircon": l.Cost = Rounded(Economy.Letters.Aircon * size); break;
            case "school": l.Cost = Rounded(Economy.Letters.School * size); break;
            case "blog": l.Cost = Rounded(Economy.Letters.Blog * size); break;
            case "insurance": l.Cost = InsuranceFee(); break;
            case "inspection": l.Cost = Rounded(Economy.Letters.Fine * size); S.Effects.Add(new Effect { Kind = kind, From = S.Day + 1, Until = S.Day + 1, Cost = l.Cost }); break;
            case "pallet":
                var pool = Data.Products.Where(p => Around(p, S.Level) && p.Price.N is >= 1_500 and < 48_000 && Sells(p.Category)).ToList();
                if (pool.Count == 0) return;
                var p = _rLife.Pick(pool);
                l.About = p.Id;
                l.Amount = Math.Clamp((int)(_rLife.Between(72_000, 192_000) * size / (_market[p.Id].Price.N * p.PackSize * 0.75)), 2, 8);
                l.Cost = Rounded(SupplierPrice(SupplierById("nordhall"), p.Id) * p.PackSize * l.Amount * _rLife.Between(0.82, 0.90));
                break;
        }
        S.Letters.Add(l);
        S.LetterLog.Add(kind);
        if (S.LetterLog.Count > 4) S.LetterLog.RemoveAt(0);
        var text = Read(l);
        Say("letter", l.Id, 0, 0, 0, text.Title);
        Note(T("letters.a-letter-from-read-it", text.From, text.Title));
    }

    /// <summary>Answers a letter. A letter, B 1 yes or 0 no.</summary>
    private Msg? AnswerLetter(in Cmd c, bool apply)
    {
        int id = c.A;
        if (S.Letters.Find(x => x.Id == id) is not { } l) return T("letters.this-letter-has-been-answered");
        if (c.B == 1 && l.Kind is not ("insurance" or "inspection") && S.Cash < l.Cost) return T("common.you-need", l.Cost);
        if (!apply) return null;
        S.Letters.Remove(l);
        Resolve(l, c.B == 1);
        return null;
    }

    private void Resolve(Letter l, bool yes)
    {
        void Later(string kind, int from, int days, Taka cost = default) => S.Effects.Add(new Effect { Kind = kind, From = from, Until = from + days - 1, Cost = cost });
        switch (l.Kind)
        {
            case "door":
                if (yes) { Pay(l.Cost, "repairs", T("letters.sliding-door")); AddXp(4); }
                else if (_rLife.Chance(0.55)) Later("door", S.Day + _rLife.Range(1, 4), 3, l.Cost * 1.6);
                break;
            case "aircon":
                if (yes) { Pay(l.Cost, "repairs", T("letters.air-conditioning")); AddXp(4); }
                else if (_rLife.Chance(0.5)) Later("stuffy", S.Day + _rLife.Range(1, 3), 4, l.Cost * 1.6);
                break;
            case "school":
                if (!yes) break;
                Pay(l.Cost, "marketing", T("letters.northgate-school"));
                Later("school", S.Day + 1, 7);
                S.Rating = Math.Min(5, S.Rating + 0.04);
                AddXp(10);
                break;
            case "blog":
                if (!yes) break;
                Pay(l.Cost, "marketing", T("letters.test-package-for-pixelpost"));
                if (_rLife.Chance(0.65)) Later("blog", S.Day + _rLife.Range(1, 3), 4); else Later("noblog", S.Day + 3, 1);
                break;
            case "insurance": if (yes) { S.Insured = true; Note(T("letters.your-shop-is-insured-from"), "good"); } break;
            case "pallet":
                if (!yes) break;
                var p = Data.P(l.About);
                var o = new PurchaseOrder { Id = NewId(), Supplier = "nordhall", Total = l.Cost, Day = S.Day, DueDay = S.Day + 1, DueMinute = MorningMinute };
                o.Lines.Add(new OrderLine { Product = p.Id, Qty = l.Amount * p.PackSize, Cost = l.Cost / (l.Amount * p.PackSize) });
                S.Orders.Add(o);
                Pay(l.Cost, "stock", T("letters.remaining-stock"));
                break;
        }
    }

    private void LetterMinute()
    {
        if (Minute != 14 * 60 || S.Effects.Find(e => e.Kind == "inspection" && e.From == S.Day) is not { } visit) return;
        int outside = S.Cartons.Count(k => k.Holder == 0 && k.Rack == 0 && k.Z > 0);
        if (outside > 2)
        {
            Pay(visit.Cost, "penalty", T("letters.fire-safety"));
            Note(T("letters.fire-inspection-cartons-stand-on", outside, visit.Cost), "bad");
        }
        else
        {
            Note(T("letters.fire-inspection-everything-is-in"), "good");
            S.Rating = Math.Min(5, S.Rating + 0.03);
            AddXp(15);
        }
        Say("inspection", outside > 2 ? 0 : 1);
    }

    /// <summary>For automated checks and demonstrations: a letter of this kind arrives now, or a company order.</summary>
    public void Post(string kind) { if (kind == "contract") MakeContract(); else WriteLetter(kind); }
    /// <summary>For automated checks and demonstrations: somebody comes to sell a used part.</summary>
    public int SendSeller() { OfferTrade(); return S.Customers[^1].Id; }
}
