namespace PCShop.Sim;

/// <summary>What customers write about the shop. Many versions of each opinion, so that the reviews do not repeat themselves.</summary>
public sealed partial class World
{
    /// <summary>So many versions of one opinion, numbered from 0. The sentences are in the language tables: in them {0} is the thing people came for, such as "a graphics card", and {1} its kind, such as "graphics cards".</summary>
    public readonly record struct Opinion(string Id, int Versions);

    public static readonly Opinion
        FitGood = new("fit-good", 9),
        FitBad = new("fit-bad", 8),
        PriceGood = new("price-good", 8),
        PriceBad = new("price-bad", 7),
        WaitGood = new("wait-good", 7),
        WaitBad = new("wait-bad", 7),
        HelpGood = new("help-good", 8),
        HelpBad = new("help-bad", 6),
        LookGood = new("look-good", 7),
        LookBad = new("look-bad", 6),
        JobGood = new("job-good", 7),
        JobBad = new("job-bad", 4),
        WebLate = new("web-late", 4),
        WebLocal = new("web-local", 4),
        Insulted = new("insulted", 3),
        TradeGood = new("trade-good", 3),
        OrderGood = new("order-good", 2),
        WebCard = new("web-card", 4),
        WebGood = new("web-good", 5),
        WebBroken = new("web-broken", 2),
        WebLoose = new("web-loose", 2),
        WebNever = new("web-never", 2);
    /// <summary>All opinions, for checking the language tables.</summary>
    public static readonly Opinion[] Opinions = [FitGood, FitBad, PriceGood, PriceBad, WaitGood, WaitBad, HelpGood, HelpBad, LookGood, LookBad, JobGood, JobBad, WebLate, WebLocal, Insulted, TradeGood, OrderGood, WebCard, WebGood, WebBroken, WebLoose, WebNever];

    /// <summary>Picks a sentence that is not among the latest reviews. Uses no random stream, so words never change the course of the game.</summary>
    private Msg Words(Opinion about, int seed, string category = "")
    {
        int start = (int)((uint)(seed * 7919 + S.Day * 31 + S.Reviews.Count) % (uint)about.Versions);
        Msg One(int n) => T($"review.{about.Id}.{n}", category == "" ? T("category.none.one") : GameData.One(category), category == "" ? T("category.none.in-text") : GameData.InText(category));
        for (int i = 0; i < about.Versions; i++)
        {
            var t = One((start + i) % about.Versions);
            if (!S.Reviews.Take(24).Any(r => r.Text.Raw.Contains(t.Raw))) return t;
        }
        return One(start);
    }

    private Msg WhyText(Customer c, double score)
    {
        if (c.Visit == "sell") return Words(TradeGood, c.Id, c.Wants[0].Category);
        if (c.Visit == "order") return Words(OrderGood, c.Id);
        if (c.Visit == "collect") return c.Wait < 0.75 ? Words(JobBad, c.Id) : Words(JobGood, c.Id);
        string cat = (c.Wants.Find(w => w.Done == c.Bought) ?? c.Wants.FirstOrDefault())?.Category ?? "";
        (double V, Opinion Good, Opinion Bad)[] parts = [(c.Fit, FitGood, FitBad), (c.PriceFeel, PriceGood, PriceBad), (c.Wait, WaitGood, WaitBad), (c.Service, HelpGood, HelpBad), (c.Quality, LookGood, LookBad)];
        // Several things may have been equally good: people do not all mention the same one.
        var high = parts.Where(p => p.V >= parts.Max(x => x.V) - 0.12).ToList();
        var best = high[(int)((uint)(c.Id * 13 + S.Day) % (uint)high.Count)];
        var worst = parts.MinBy(p => p.V);
        Msg good = Words(best.Good, c.Id, cat), bad = Words(worst.Bad, c.Id + 5, cat);
        return score >= 78 && worst.V >= 0.45 ? good : score >= 55 ? good + Msg.Plain(" ") + bad : bad;
    }
}
