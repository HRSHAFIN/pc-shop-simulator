namespace PCShop.Sim;

public sealed record LetterText(string From, string Title, string Text, string Yes, string No);

// Letters that ask for a decision, and what follows from the answer.
public sealed partial class World
{
    /// <summary>Whether something that lasts for some days is going on: door, stuffy, school, blog or inspection.</summary>
    public bool Active(string effect) { foreach (var e in S.Effects) if (e.Kind == effect && e.From <= S.Day && e.Until >= S.Day) return true; return false; }

    /// <summary>What the insurance costs each day.</summary>
    public long InsuranceFee() => 900 + 600 * S.Stage;

    /// <summary>A letter in words.</summary>
    public LetterText Read(Letter l) => l.Kind switch
    {
        "door" => new("Halden Building Service", "Your sliding door is wearing out", $"At our check-up the motor made a bad noise. We can replace it for {Det.Money(l.Cost)}. If it jams one day, shoppers will walk past until it is repaired.", "Replace it", "Wait and see"),
        "aircon" => new("Halden Building Service", "The air conditioning is dripping", $"A service costs {Det.Money(l.Cost)}. Without it the system may stop, and nobody likes to stand in line in stuffy air.", "Order the service", "Wait and see"),
        "school" => new("Northgate School", "Would you sponsor our coding club?", $"With {Det.Money(l.Cost)} we could buy ten small computers. We would gladly tell our students and their parents who helped us.", "Sponsor the club", "Not this time"),
        "blog" => new("Pixelpost, the hardware blog", "We would like to write about you", $"We visit small shops that deserve it. For a test package worth {Det.Money(l.Cost)} our readers will hear about you. We cannot promise that the story will be printed.", "Send the package", "No, thank you"),
        "inspection" => new("City fire department", "Fire safety inspection tomorrow", $"We will come by tomorrow at 14:00. No more than two cartons may stand on the pavement in front of your shop. Otherwise the fine is {Det.Money(l.Cost)}.", "All right", "All right"),
        "insurance" => new("Harbourline Insurance", "Is your shop covered?", $"For {Det.Money(l.Cost)} a day we pay 80 percent of stolen goods and of repairs to the building. You can cancel on any day.", "Insure the shop", "No insurance"),
        "pallet" => new(SupplierById("nordhall").Name, "Remaining stock, today only", $"We have {l.Amount} cartons of {Data.P(l.About).Name} left, {l.Amount * Data.P(l.About).PackSize} pieces. You can have them for {Det.Money(l.Cost)}, which is {Det.Money(l.Cost / Math.Max(1, l.Amount * Data.P(l.About).PackSize))} each. Delivery is tomorrow morning.", "Buy them all", "No, thank you"),
        _ => new("", l.Kind, "", "Yes", "No"),
    };

    private void LettersMorning()
    {
        foreach (var e in S.Effects.ToArray())
        {
            if (e.From == S.Day)
            {
                string start = e.Kind switch
                {
                    "door" => "The sliding door is stuck half open. Shoppers hesitate to come in until it is repaired.", "stuffy" => "The air conditioning has stopped. People lose their patience faster until it is repaired.",
                    "school" => "Northgate School thanks you in its newsletter. More students are on their way.", "blog" => "Pixelpost has written about your shop! Many readers want to see it.", "noblog" => "Pixelpost has printed a story about another shop. Bad luck.",
                    "inspection" => "The fire department comes today at 14:00. Keep the pavement clear.", _ => "",
                };
                if (start != "") Note(start, e.Kind is "school" or "blog" ? "good" : e.Kind == "inspection" ? "warn" : "bad");
            }
            if (e.Until == S.Day - 1 && e.Kind is "door" or "stuffy" && e.Until == S.Day - 1)
            {
                long own = S.Insured ? e.Cost / 5 : e.Cost;
                Pay(own, "repairs", e.Kind == "door" ? "Sliding door" : "Air conditioning");
                Note($"{(e.Kind == "door" ? "The sliding door" : "The air conditioning")} works again. The emergency repair cost {Det.Money(own)}{(S.Insured ? ", the insurance paid the rest" : "")}.");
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
            case "door": l.Cost = Rounded(24_000 * size); break;
            case "aircon": l.Cost = Rounded(16_000 * size); break;
            case "school": l.Cost = Rounded(12_000 * size); break;
            case "blog": l.Cost = Rounded(9_000 * size); break;
            case "insurance": l.Cost = InsuranceFee(); break;
            case "inspection": l.Cost = Rounded(12_000 * size); S.Effects.Add(new Effect { Kind = kind, From = S.Day + 1, Until = S.Day + 1, Cost = l.Cost }); break;
            case "pallet":
                var pool = Data.Products.Where(p => Around(p, S.Level) && p.BasePriceCents is >= 1_500 and < 40_000 && Sells(p.Category)).ToList();
                if (pool.Count == 0) return;
                var p = _rLife.Pick(pool);
                l.About = p.Id;
                l.Amount = Math.Clamp((int)(_rLife.Between(60_000, 160_000) * size / (_market[p.Id].Price * p.PackSize * 0.5)), 2, 8);
                l.Cost = Rounded(SupplierPrice(SupplierById("nordhall"), p.Id) * p.PackSize * l.Amount * _rLife.Between(0.68, 0.80));
                break;
        }
        S.Letters.Add(l);
        S.LetterLog.Add(kind);
        if (S.LetterLog.Count > 4) S.LetterLog.RemoveAt(0);
        var text = Read(l);
        Say("letter", l.Id, 0, 0, 0, text.Title);
        Note($"A letter from {text.From}: \"{text.Title}\". Read it on the shop computer.");
    }

    /// <summary>Answers a letter. A letter, B 1 yes or 0 no.</summary>
    private string? AnswerLetter(in Cmd c, bool apply)
    {
        int id = c.A;
        if (S.Letters.Find(x => x.Id == id) is not { } l) return "This letter has been answered.";
        if (c.B == 1 && l.Kind is not ("insurance" or "inspection") && S.Cash < l.Cost) return $"You need {Det.Money(l.Cost)}.";
        if (!apply) return null;
        S.Letters.Remove(l);
        Resolve(l, c.B == 1);
        return null;
    }

    private void Resolve(Letter l, bool yes)
    {
        void Later(string kind, int from, int days, long cost = 0) => S.Effects.Add(new Effect { Kind = kind, From = from, Until = from + days - 1, Cost = cost });
        switch (l.Kind)
        {
            case "door":
                if (yes) { Pay(l.Cost, "repairs", "Sliding door"); AddXp(4); }
                else if (_rLife.Chance(0.55)) Later("door", S.Day + _rLife.Range(1, 4), 3, l.Cost * 16 / 10);
                break;
            case "aircon":
                if (yes) { Pay(l.Cost, "repairs", "Air conditioning"); AddXp(4); }
                else if (_rLife.Chance(0.5)) Later("stuffy", S.Day + _rLife.Range(1, 3), 4, l.Cost * 16 / 10);
                break;
            case "school":
                if (!yes) break;
                Pay(l.Cost, "marketing", "Northgate School");
                Later("school", S.Day + 1, 7);
                S.Rating = Math.Min(5, S.Rating + 0.04);
                AddXp(10);
                break;
            case "blog":
                if (!yes) break;
                Pay(l.Cost, "marketing", "Test package for Pixelpost");
                if (_rLife.Chance(0.65)) Later("blog", S.Day + _rLife.Range(1, 3), 4); else Later("noblog", S.Day + 3, 1);
                break;
            case "insurance": if (yes) { S.Insured = true; Note("Your shop is insured from today.", "good"); } break;
            case "pallet":
                if (!yes) break;
                var p = Data.P(l.About);
                var o = new PurchaseOrder { Id = NewId(), Supplier = "nordhall", Total = l.Cost, Day = S.Day, DueDay = S.Day + 1, DueMinute = MorningMinute };
                o.Lines.Add(new OrderLine { Product = p.Id, Qty = l.Amount * p.PackSize, Cost = l.Cost / (l.Amount * p.PackSize) });
                S.Orders.Add(o);
                Pay(l.Cost, "stock", "Remaining stock");
                break;
        }
    }

    private void LetterMinute()
    {
        if (Minute != 14 * 60 || S.Effects.Find(e => e.Kind == "inspection" && e.From == S.Day) is not { } visit) return;
        int outside = S.Cartons.Count(k => k.Holder == 0 && k.Rack == 0 && k.Z > 0);
        if (outside > 2)
        {
            Pay(visit.Cost, "penalty", "Fire safety");
            Note($"Fire inspection: {outside} cartons stand on the pavement. The fine is {Det.Money(visit.Cost)}.", "bad");
        }
        else
        {
            Note("Fire inspection: everything is in order. The inspector recommends your shop.", "good");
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
