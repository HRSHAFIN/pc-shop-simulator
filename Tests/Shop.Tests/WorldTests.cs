using PCShop.Sim;

namespace Shop.Tests;

/// <summary>Shared helpers. Each test sits in its own class, because classes run at the same time.</summary>
public static class Lab
{
    public static World New(ulong seed = 7, string mode = "career") => World.Create(DataTests.Data, new NewGame { Seed = seed, Mode = mode, Player = "Tester" });

    public static World Play(ulong seed, int days, Action<World, World.Bot>? each = null, bool staffed = false)
    {
        var w = Lab.New(seed);
        if (staffed) { w.S.Cash += new Taka(2_400_000); w.S.Level = 6; w.S.Xp = w.LevelXp[6]; }
        var bot = new World.Bot(w) { EagerToHire = staffed };
        while (w.S.Day <= days) { bot.Step(); w.Step(); each?.Invoke(w, bot); w.Events.Clear(); }
        Assert.True(bot.Refused.Count == 0, string.Join("; ", bot.Refused.Select(r => r.Value + "x " + r.Key)));
        return w;
    }
}

public class World_Books_stay_correct_for_eight_days_1
{
    [Theory, InlineData(1ul, false)]
    public void Books_stay_correct_for_eight_days(ulong seed, bool staffed) =>
        Lab.Play(seed, 8, (w, _) => { if (w.S.Tick % 50 == 0) Assert.Empty(w.Audit()); }, staffed);
}

public class World_Books_stay_correct_for_eight_days_2
{
    [Theory, InlineData(2ul, false)]
    public void Books_stay_correct_for_eight_days(ulong seed, bool staffed) =>
        Lab.Play(seed, 8, (w, _) => { if (w.S.Tick % 50 == 0) Assert.Empty(w.Audit()); }, staffed);
}

public class World_Books_stay_correct_for_eight_days_3
{
    [Theory, InlineData(3ul, true)]
    public void Books_stay_correct_for_eight_days(ulong seed, bool staffed) =>
        Lab.Play(seed, 8, (w, _) => { if (w.S.Tick % 50 == 0) Assert.Empty(w.Audit()); }, staffed);
}

public class World_Books_stay_correct_for_eight_days_4
{
    [Theory, InlineData(4ul, true)]
    public void Books_stay_correct_for_eight_days(ulong seed, bool staffed) =>
        Lab.Play(seed, 8, (w, _) => { if (w.S.Tick % 50 == 0) Assert.Empty(w.Audit()); }, staffed);
}

public class World_Every_box_has_a_shelf
{
    [Fact]
    public void Furniture_for_every_product_is_sold_no_later_than_the_product()
    {
        var w = Lab.New();
        foreach (var p in w.Data.Products.Where(p => p.Category != "part"))
        {
            var homes = w.Data.Furniture.Where(d => w.LevelsFor(d, p).Length > 0).ToList();
            Assert.True(homes.Exists(d => d.UnlockLevel <= p.UnlockLevel), $"{p.Id} fits on no furniture that is sold when it is");
            foreach (var d in homes) Assert.Contains(0, w.LevelsFor(d, p)); // "The lowest one has room" is only true then
        }
    }

    [Fact]
    public void A_big_box_says_what_it_needs_until_the_shop_has_it()
    {
        var w = Lab.New(mode: "sandbox");
        ProductDef small = w.Data.P("case-pellory-one"), big = w.Data.P("case-pellory-flow");
        Furniture wall = w.S.Furniture.First(f => f.Def == "WallShelf"), island = w.S.Furniture.First(f => f.Def == "Gondola");
        Assert.Null(w.MissingShelf(small));
        Assert.Equal("BulkShelf", w.MissingShelf(big)?.Id);
        Assert.Contains("The lowest one has room", w.FindSpot(wall, 1, 0, small).Refusal);
        Assert.Contains("fits on a wall shelf", w.FindSpot(island, 1, 0, small).Refusal);
        Assert.Contains("fits on a bulk shelf", w.FindSpot(wall, 0, 0, big).Refusal);
        Assert.Null(w.Do(1, new Cmd(Op.BuyFurniture, 0, X: -2.6f, Z: -8.1f, S: "BulkShelf")));
        Assert.Null(w.MissingShelf(big));
        Assert.Null(w.FindSpot(w.S.Furniture.First(f => f.Def == "BulkShelf"), 0, 0, big).Refusal);
    }
}

public class World_Good_play_earns_money_levels_and_stars
{
    [Fact]
    public void Good_play_earns_money_levels_and_stars()
    {
        // Everything the shop owns at what it cost.
        static Taka Worth(World w) => w.S.Cash + w.S.Units.Where(u => u.Supplier != "customer").Sum(u => u.Cost) + w.S.Furniture.Sum(f => w.Data.F(f.Def).Price) + w.S.Orders.Where(o => !o.Arrived).Sum(o => o.Total)
            + w.Economy.Expansions.Where(e => e.Stage <= w.S.Stage).Sum(e => e.Price) + w.Economy.Tools.Where(t => w.S.Tools.Contains(t.Id)).Sum(t => t.Price) - w.S.Loans.Sum(l => l.Left);
        var begin = Worth(Lab.New(5));
        var w = Lab.Play(5, 12);
        Assert.True(Worth(w) > begin * 1.2, $"the shop was worth {begin} and is worth {Worth(w)} after 12 days");
        Assert.InRange(w.S.Level, 4, 8);
        Assert.InRange(w.S.Rating, 3.6, 5);
    }
}

public class World_Same_start_and_same_actions_give_the_same_shop
{
    [Fact]
    public void Same_start_and_same_actions_give_the_same_shop()
    {
        var a = Task.Run(() => Lab.Play(9, 4, staffed: true));
        var b = Task.Run(() => Lab.Play(9, 4, staffed: true));
        Assert.Equal(a.Result.Checksum(), b.Result.Checksum());
        Assert.Equal(a.Result.Save(), b.Result.Save());
    }
}

public class World_Loading_a_save_continues_exactly_where_it_was_1
{
    [Theory, InlineData(3000)]
    public void Loading_a_save_continues_exactly_where_it_was(int tick)
    {
        var a = Lab.New(21);
        a.S.Cash += new Taka(2_400_000); a.S.Level = 6; a.S.Xp = a.LevelXp[6];
        var bot = new World.Bot(a) { EagerToHire = true };
        while (a.S.Tick < tick) { bot.Step(); a.Step(); a.Events.Clear(); }
        var b = World.Load(DataTests.Data, a.Save());
        Assert.Empty(b.Audit());
        for (int i = 0; i < 2500; i++) { a.Step(); b.Step(); a.Events.Clear(); b.Events.Clear(); if (i % 100 == 0) Assert.Equal(a.Checksum(), b.Checksum()); }
        Assert.Equal(a.Save(), b.Save());
    }
}

public class World_Loading_a_save_continues_exactly_where_it_was_2
{
    [Theory, InlineData(9100)]
    public void Loading_a_save_continues_exactly_where_it_was(int tick)
    {
        var a = Lab.New(21);
        a.S.Cash += new Taka(2_400_000); a.S.Level = 6; a.S.Xp = a.LevelXp[6];
        var bot = new World.Bot(a) { EagerToHire = true };
        while (a.S.Tick < tick) { bot.Step(); a.Step(); a.Events.Clear(); }
        var b = World.Load(DataTests.Data, a.Save());
        Assert.Empty(b.Audit());
        for (int i = 0; i < 2500; i++) { a.Step(); b.Step(); a.Events.Clear(); b.Events.Clear(); if (i % 100 == 0) Assert.Equal(a.Checksum(), b.Checksum()); }
        Assert.Equal(a.Save(), b.Save());
    }
}

public class World_Loading_a_save_continues_exactly_where_it_was_3
{
    [Theory, InlineData(15555)]
    public void Loading_a_save_continues_exactly_where_it_was(int tick)
    {
        var a = Lab.New(21);
        a.S.Cash += new Taka(2_400_000); a.S.Level = 6; a.S.Xp = a.LevelXp[6];
        var bot = new World.Bot(a) { EagerToHire = true };
        while (a.S.Tick < tick) { bot.Step(); a.Step(); a.Events.Clear(); }
        var b = World.Load(DataTests.Data, a.Save());
        Assert.Empty(b.Audit());
        for (int i = 0; i < 2500; i++) { a.Step(); b.Step(); a.Events.Clear(); b.Events.Clear(); if (i % 100 == 0) Assert.Equal(a.Checksum(), b.Checksum()); }
        Assert.Equal(a.Save(), b.Save());
    }
}

public class World_Refused_actions_change_nothing
{
    [Fact]
    public void Refused_actions_change_nothing()
    {
        var w = Lab.New();
        var rng = new SeededRandom(3, 1);
        var ops = Enum.GetValues<Op>();
        var ids = w.S.Units.Select(u => u.Id).Concat(w.S.Furniture.Select(f => f.Id)).Concat(w.S.Cartons.Select(c => c.Id)).Append(0).Append(-5).Append(99999).ToList();
        string[] texts = ["", "gpu-orrin-s5", "nonsense", "cityparts|gpu-orrin-s5*1", "cityparts|x*9", "Gondola", "psu", "floor:walnut", "small"];
        for (int i = 0; i < 6000; i++)
        {
            var c = new Cmd(rng.Pick(ops), rng.Pick(ids), rng.Range(-1, 9), rng.Range(-1, 4), (float)rng.Between(-14, 6), (float)rng.Between(-14, 3), rng.Pick(texts), rng.Range(-10, 90000));
            string before = w.Save();
            var no = w.Check(1, c);
            Assert.Equal(before, w.Save());
            if (no == null && w.Do(1, c) is { } late) Assert.Fail($"{c} was allowed, then refused: {late}");
            if (i % 40 == 0) { w.Step(); Assert.Empty(w.Audit()); }
            w.Events.Clear();
        }
    }
}

public class World_People_never_walk_through_furniture
{
    [Fact]
    public void People_never_walk_through_furniture()
    {
        int inside = 0, seen = 0;
        Lab.Play(6, 3, (w, _) =>
        {
            if (w.S.Tick % 5 != 0) return;
            foreach (var m in w.S.Customers.Cast<Mover>().Concat(w.S.Staff.Where(s => s.Working)))
            {
                seen++;
                foreach (var f in w.S.Furniture)
                {
                    var d = w.Data.F(f.Def);
                    if (d.Walkable || d.Wall) continue;
                    var (x0, z0, x1, z1) = Nav.Footprint(f, d);
                    if (m.X > x0 + 0.04f && m.X < x1 - 0.04f && m.Z > z0 + 0.04f && m.Z < z1 - 0.04f) { inside++; break; }
                }
            }
        }, staffed: true);
        Assert.True(seen > 5000);
        Assert.True(inside == 0, $"{inside} of {seen} positions were inside furniture");
    }
}

public class World_Entrance_and_counter_cannot_be_blocked
{
    [Fact]
    public void Entrance_and_counter_cannot_be_blocked()
    {
        var w = Lab.New();
        w.S.Cash = new Taka(12_000_000); w.S.Level = 10;
        Assert.NotNull(w.PlaceProblem("Gondola", 1.6f, -0.6f, 0));
        var counter = w.S.Furniture.First(f => f.Def == "Counter");
        var spot = w.WorkSpot(counter);
        Assert.NotNull(w.PlaceProblem("Gondola", spot.X, spot.Z, 0));
        Assert.NotNull(w.PlaceProblem("WallShelf", -4.75f, -6.2f, 1));
        Assert.NotNull(w.PlaceProblem("Poster1", 0, -4, 0));
        Assert.Null(w.PlaceProblem("Gondola", 0.8f, -4.6f, 1));
    }
}

public class World_Prices_steer_demand
{
    [Fact]
    public void Prices_steer_demand()
    {
        int Sold(double factor)
        {
            var w = Lab.New(31);
            foreach (var p in w.Data.Products) w.S.Prices[p.Id] = p.Price * factor;
            var bot = new World.Bot(w) { Workshop = false };
            while (w.S.Day <= 3) { bot.Step(); w.Step(); w.Events.Clear(); }
            return w.S.Days.Sum(d => d.UnitsSold);
        }
        var cheap = Task.Run(() => Sold(0.9)); var fair = Task.Run(() => Sold(1.0)); var dear = Task.Run(() => Sold(1.35));
        Assert.True(cheap.Result > dear.Result * 2, $"cheap {cheap.Result}, fair {fair.Result}, dear {dear.Result}");
        Assert.True(fair.Result > dear.Result, $"fair {fair.Result}, dear {dear.Result}");
    }
}


public class World_A_save_from_before_a_product_existed
{
    [Fact]
    public void Gets_the_new_products_and_goes_on()
    {
        var a = Lab.New(8);
        var bot = new World.Bot(a);
        while (a.S.Tick < 4000) { bot.Step(); a.Step(); a.Events.Clear(); }
        foreach (var p in DataTests.Data.Products.Where(p => p.Category is "mobile" or "ups")) if (a.S.Units.TrueForAll(u => u.Product != p.Id)) a.S.Market.RemoveAll(m => m.Product == p.Id);
        Assert.NotEqual(DataTests.Data.Products.Count, a.S.Market.Count);
        var b = World.Load(DataTests.Data, a.Save());
        Assert.All(DataTests.Data.Products, p => Assert.InRange(b.Market(p.Id).Price.N, 1, p.Price.N * 3));
        bot = new World.Bot(b) { EagerToHire = true };
        for (int i = 0; i < 9000; i++) { bot.Step(); b.Step(); b.Events.Clear(); }
        Assert.Empty(b.Audit());
    }

    [Fact]
    public void The_shop_behind_the_menu_still_runs()
    {
        var w = World.Load(DataTests.Data, DataTests.Read("showcase.json"));
        for (int i = 0; i < 3000; i++) { w.Step(); w.Events.Clear(); }
        Assert.Empty(w.Audit());
        Assert.All(DataTests.Data.Products, p => Assert.True(w.Market(p.Id).Price > Taka.Zero));
    }
}
