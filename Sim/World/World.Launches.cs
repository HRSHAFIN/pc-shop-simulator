namespace PCShop.Sim;

// New hardware. A model is shown a few days before it is sold and can be ordered in advance; on its first days everybody asks for it, and the older model loses value.
public sealed partial class World
{
    /// <summary>So many days before the first sale a new model is shown. From then on suppliers take orders for it.</summary>
    public const int ShownAhead = 4;
    /// <summary>So many days people come and ask for a new model by name.</summary>
    public const int FreshDays = 6;

    /// <summary>The day on which a model goes on sale in this game, or 0 if it has always been there. Differs by up to three days from game to game.</summary>
    public int LaunchDay(ProductDef p) => p.Launch == 0 ? 0 : p.Launch + (int)((((uint)S.Seed ^ (uint)p.Launch * 2654435761u) * 40503u >> 16) % 4);
    public bool Announced(ProductDef p) => p.Launch == 0 || S.Day >= LaunchDay(p) - ShownAhead;
    public bool Launched(ProductDef p) => p.Launch == 0 || S.Day >= LaunchDay(p);
    /// <summary>Came out a few days ago, and everybody still talks about it.</summary>
    public bool Fresh(ProductDef p) => p.Launch > 0 && Launched(p) && S.Day < LaunchDay(p) + FreshDays;
    /// <summary>On sale by now, and open to a shop of this level.</summary>
    private bool Around(ProductDef p, int level) => p.UnlockLevel <= level && Launched(p);

    /// <summary>New models are scarce at first: each shop gets only so many cartons until the first rush is over. 0: as many as you like.</summary>
    public int Allotment(ProductDef p) => p.Launch > 0 && S.Day < LaunchDay(p) + FreshDays && !S.Sandbox ? 2 + S.Level / 3 : 0;

    /// <summary>What a new model costs before the market has had its say: a little more than it is worth.</summary>
    private static long LaunchPrice(ProductDef p) => (long)Math.Round(p.BasePriceCents * 1.05 / 10) * 10;

    /// <summary>A newer model that takes the place of this one and is on sale, or null.</summary>
    public ProductDef? Newer(ProductDef p) { foreach (var q in Data.Products) if (q.Replaces == p.Id && Launched(q)) return q; return null; }

    private static string InSentence(string category) { string one = GameData.One(category); return one[(one.IndexOf(' ') + 1)..]; }

    private void LaunchNews()
    {
        foreach (var p in Data.Products)
        {
            if (p.Launch == 0) continue;
            int day = LaunchDay(p);
            var old = p.Replaces != "" ? Data.P(p.Replaces) : null;
            if (S.Day == day - ShownAhead)
                AddNews(new NewsItem
                {
                    Kind = "soon", Products = p.Replaces, Demand = 0.7, Day = S.Day, EndDay = day - 1, Shows = p.Id, Title = $"{p.Brand} shows the {p.Model}",
                    Text = $"{p.Tagline}. On sale from {Weekdays[(day - 1) % 7]}, day {day}. Suppliers take orders already{(old != null ? $", and many now wait instead of buying the {old.Model}" : "")}.",
                });
            else if (S.Day == day)
                AddNews(new NewsItem
                {
                    Kind = "launch", Products = p.Id, Demand = 1.8, Supply = 0.65, Visitors = p.UnlockLevel <= S.Level + 1 ? 1.12 : 1, Day = S.Day, EndDay = S.Day + FreshDays - 1, Shows = p.Id, Title = $"The {p.Name} is here",
                    Text = $"Everybody asks for the new {InSentence(p.Category)}. There are not enough of them yet, so the price is high at first{(old != null ? $". The {old.Model} gets cheaper" : "")}.",
                });
        }
    }

    /// <summary>Whether a piece of news changes how much people want this product, or how easy it is to get.</summary>
    public static bool Touches(NewsItem n, ProductDef p) =>
        n.Products != "" ? n.Products.Split(',').Contains(p.Id) : n.Kind is not ("soon" or "launch") && (n.Category == "" ? n.Demand != 1 || n.Supply != 1 : n.Category.Split(',').Contains(p.Category)) && (n.Brand == "" || n.Brand == p.Brand);

    /// <summary>How much people want a product and how easy it is to get today, with everything that is in the news. 1 is normal.</summary>
    public (double Demand, double Supply) Pull(ProductDef p, int day)
    {
        var m = _market[p.Id];
        double d = m.Demand, s = m.Supply;
        foreach (var n in S.News) if (n.Day <= day && n.EndDay >= day && Touches(n, p)) { d *= n.Demand; s *= n.Supply; }
        return (d, s);
    }
    public double Wanted(ProductDef p) => Pull(p, S.Day).Demand;
}
