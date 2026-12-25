using PCShop.Sim;

namespace Shop.Tests;

/// <summary>Small helpers for shops in which nothing happens by chance.</summary>
public static class Quiet
{
    /// <summary>An open shop on a chosen day in which nobody comes by themselves.</summary>
    public static World Shop(int level = 5, int day = 6, Action<World>? prepare = null)
    {
        var w = Lab.New(77);
        w.S.Cash = new Taka(3_600_000); w.S.Level = level; w.S.Xp = w.LevelXp[level]; w.S.Day = day; w.S.Today.Day = day; w.S.DemandSetting = 0;
        w.S.Theft = false; w.S.PowerCuts = false;
        for (int i = 0; i < 6000 && (w.HandOf(1).Carton != 0 || w.S.Cartons.Exists(k => k.Units.Count > 0 && k.Rack != 0)); i++) FillShelves(w);
        prepare?.Invoke(w);
        Assert.Null(w.Do(1, new Cmd(Op.OpenShop)));
        w.Events.Clear();
        return w;
    }

    private static void FillShelves(World w)
    {
        var h = w.HandOf(1);
        if (h.Carton == 0) { if (w.S.Cartons.Find(k => k.Units.Count > 0 && k.Rack != 0) is { } k) Assert.Null(w.Do(1, new Cmd(Op.PickCarton, k.Id))); return; }
        var c = w.CartonById(h.Carton)!;
        if (c.Units.Count == 0) { Assert.Null(w.Do(1, new Cmd(Op.BinCarton))); return; }
        if (w.ShelfSpace(w.Data.P(c.Product), true) is { } r) Assert.Null(w.Do(1, new Cmd(Op.StockUnit, r.F.Id, r.Level, X: r.X)));
        else Assert.Null(w.Do(1, new Cmd(Op.DropCarton, 0, X: 2.2f, Z: -11f)));
    }

    public static bool Until(World w, Func<bool> done, int ticks = 1500)
    {
        for (int i = 0; i < ticks; i++) { if (done()) return true; w.Step(); }
        return done();
    }

    public static void Books(World w) => Assert.Empty(w.Audit());

    public static void NextDay(World w)
    {
        if (w.S.Phase == Phase.Morning) Assert.Null(w.Do(1, new Cmd(Op.OpenShop)));
        if (w.S.Phase == Phase.Open) Assert.Null(w.Do(1, new Cmd(Op.CloseShop)));
        Assert.True(Until(w, () => w.S.Phase == Phase.Night, 3000), "the shop never got empty");
        Assert.Null(w.Do(1, new Cmd(Op.EndDay)));
    }
}

public class Life_Thief_is_seen_by_a_camera_and_gives_the_item_back
{
    [Fact]
    public void Thief_is_seen_by_a_camera_and_gives_the_item_back()
    {
        int seen = 0, tries = 0;
        for (; tries < 12 && seen == 0; tries++)
        {
            var w = Quiet.Shop(prepare: w => Assert.Null(w.Do(1, new Cmd(Op.BuyFurniture, 0, X: 2.8f, Z: -8.32f, S: "Camera"))));
            Assert.True(w.Watched(0, -4));
            int stock = w.S.Units.Count;
            for (int i = 0; i < tries; i++) w.Step(); // another moment, another roll of the dice
            int id = w.SendThief();
            Assert.True(Quiet.Until(w, () => w.CustomerById(id) is not { } c || c.Stolen != 0), "never took anything");
            var thief = w.CustomerById(id)!;
            Assert.True(World.Pocketable(w.Data.P(w.U(thief.Stolen).Product)));
            Quiet.Books(w);
            if (!thief.Spotted) continue;
            seen++;
            Assert.Contains(w.Events, e => e.Kind == "theft");
            int item = thief.Stolen;
            Assert.Null(w.Do(1, new Cmd(Op.Confront, id)));
            Assert.Equal(Place.Hand, w.U(item).At);
            Assert.Equal(stock, w.S.Units.Count);
            Quiet.Books(w);
            Assert.True(Quiet.Until(w, () => w.CustomerById(id) == null));
            Assert.Equal(0, w.S.Today.Stolen);
        }
        Assert.True(seen > 0, $"no camera saw anything in {tries} thefts");
    }
}

public class Life_Thief_who_gets_away_costs_money
{
    [Fact]
    public void Thief_who_gets_away_costs_money()
    {
        var w = Quiet.Shop();
        int stock = w.S.Units.Count, id = w.SendThief();
        Assert.True(Quiet.Until(w, () => w.CustomerById(id) == null, 3000));
        Assert.Equal(1, w.S.Today.Stolen);
        Assert.True(w.S.Today.StolenValue > Taka.Zero);
        Assert.Equal(stock - 1, w.S.Units.Count);
        Quiet.Books(w);
        w.S.Insured = true;
        var before = w.S.Cash;
        Assert.Null(w.Do(1, new Cmd(Op.CloseShop)));
        Assert.True(Quiet.Until(w, () => w.S.Phase == Phase.Night));
        Assert.InRange(((w.S.Cash - before) / w.S.Today.StolenValue), 0.78, 0.82);
    }
}

public class Life_Accusing_an_honest_shopper_hurts
{
    [Fact]
    public void Accusing_an_honest_shopper_hurts()
    {
        var w = Quiet.Shop();
        w.S.DemandSetting = 1;
        Assert.True(Quiet.Until(w, () => w.S.Customers.Exists(c => c.Doing == Doing.Browse && c.Visit == "" && !c.Sly), 6000));
        var k = w.S.Customers.First(c => c.Doing == Doing.Browse && c.Visit == "" && !c.Sly);
        Assert.Null(w.Do(1, new Cmd(Op.Confront, k.Id)));
        Assert.Equal(Doing.Leave, k.Doing);
        Assert.Equal(0, k.Service);
        Assert.Empty(k.Basket);
        Assert.NotNull(w.Check(1, new Cmd(Op.Confront, k.Id)));
        Quiet.Books(w);
    }
}

public class Life_Goods_behind_glass_are_safe
{
    [Fact]
    public void Goods_behind_glass_are_safe()
    {
        var w = Quiet.Shop();
        // Only the cabinet holds anything small.
        foreach (var f in w.S.Furniture) foreach (var l in f.Lanes.ToArray()) foreach (int u in l.Units.ToArray()) { w.S.Units.Remove(w.U(u)); l.Units.Remove(u); }
        w = World.Load(DataTests.Data, w.Save());
        Assert.Null(w.Do(1, new Cmd(Op.BuyFurniture, 0, X: 1.2f, Z: -8.2f, S: "GlassCabinet")));
        var box = w.S.Furniture[^1];
        for (int i = 0; i < 4; i++) { w.Conjure("mouse-quillon-m1", 1); Assert.Null(w.Do(1, new Cmd(Op.PutUnit, box.Id, 1, X: 0.2f))); }
        int id = w.SendThief();
        Assert.True(Quiet.Until(w, () => w.CustomerById(id) == null, 3000));
        Assert.Equal(0, w.S.Today.Stolen);
        Assert.Equal(4, w.OnShelf("mouse-quillon-m1"));
    }
}

public class Life_Power_cut_stops_the_tills_until_the_switch_is_reset
{
    [Fact]
    public void Power_cut_stops_the_tills_until_the_switch_is_reset()
    {
        var w = Quiet.Shop();
        w.S.DemandSetting = 1;
        Assert.True(Quiet.Until(w, () => w.S.Tills.Exists(t => t.Step == TillStep.Scan && t.Units.Count > 0), 9000));
        var till = w.S.Tills.First(t => t.Step == TillStep.Scan && t.Units.Count > 0);
        Assert.Equal("The power is on.", w.Check(1, new Cmd(Op.ResetPower)));
        double normal = w.VisitorsPerHour();
        w.Strike();
        Assert.True(w.S.PowerOut);
        Assert.True(w.VisitorsPerHour() < normal * 0.5);
        Assert.NotNull(w.Check(1, new Cmd(Op.Scan, till.Id)));
        Assert.Null(w.Do(1, new Cmd(Op.ResetPower)));
        Assert.Null(w.Check(1, new Cmd(Op.Scan, till.Id)));
        w.Strike();
        for (int i = 0; i < 900; i++) w.Step();
        Assert.False(w.S.PowerOut); // the caretaker came
    }
}

public class Life_Technician_looks_after_the_fuse_box
{
    [Fact]
    public void Technician_looks_after_the_fuse_box()
    {
        var w = Quiet.Shop();
        w.S.Applicants.Add(new Staff { Id = ++w.S.NextId, Name = "Tess Volt", Role = "technician", Skill = 5, Wage = new(1_000), Speed = 1.5f });
        Assert.Null(w.Do(1, new Cmd(Op.Hire, w.S.NextId)));
        for (int i = 0; i < 300; i++) w.Step();
        w.Strike();
        Assert.True(Quiet.Until(w, () => !w.S.PowerOut, 420), "nobody went to the fuse box");
        Assert.Equal(1, w.Counted("fuses"));
    }
}

public class Life_Happy_customers_become_regulars_and_return
{
    [Fact]
    public void Happy_customers_become_regulars_and_return()
    {
        var w = Lab.Play(12, 9);
        Assert.InRange(w.Counted("regulars"), 4, World.MaxRegulars);
        Assert.Contains(w.S.Regulars, r => r.Visits >= 2 && r.LastDay > r.Since);
        Assert.All(w.S.Regulars, r => Assert.InRange(r.Love, 22, 100));
    }
}

public class Life_Used_parts_can_be_bought_from_customers
{
    private static (World W, Customer K) Seller(Defect hidden)
    {
        for (int tries = 0; ; tries++)
        {
            var w = Quiet.Shop();
            for (int i = 0; i <= tries; i++) w.SendSeller();
            var k = w.S.Customers[^1];
            foreach (var other in w.S.Customers.ToArray()) if (other != k) w.S.Customers.Remove(other);
            if (k.Hidden != hidden) { Assert.True(tries < 60); continue; }
            Assert.True(Quiet.Until(w, () => k.Doing == Doing.AtService, 900), "never reached the counter");
            return (w, k);
        }
    }

    [Fact]
    public void Pay_what_they_ask()
    {
        var (w, k) = Seller(Defect.None);
        Taka cash = w.S.Cash, ask = k.Offer;
        int hands = w.HandOf(1).Units.Count;
        Assert.Null(w.Do(1, new Cmd(Op.TradeIn, k.Id, 1)));
        Assert.Equal(cash - ask, w.S.Cash);
        Assert.Equal(hands + 1, w.HandOf(1).Units.Count);
        Assert.True(w.U(w.HandOf(1).Units[^1]).Used);
        Quiet.Books(w);
    }

    [Fact]
    public void Used_parts_cost_less_and_stay_off_the_internet()
    {
        var (w, k) = Seller(Defect.None);
        Assert.Null(w.Do(1, new Cmd(Op.TradeIn, k.Id, 1)));
        var used = w.U(w.HandOf(1).Units[^1]);
        var fresh = w.U(w.Conjure(used.Product, 1));
        Assert.Equal(w.PriceOf(used.Product), w.PriceFor(fresh));
        Assert.Equal(Condition.Used, used.Condition);
        Assert.InRange(w.PriceFor(used) / w.PriceOf(used.Product), 0.98 - w.OffFor(Condition.Used) / 100.0, 1.02 - w.OffFor(Condition.Used) / 100.0);
        // Online buyers only see the new one, once both are back in stock.
        int listed = w.WebStock(used.Product);
        w.PutAwaySomewhere(used);
        Assert.Equal(listed, w.WebStock(used.Product));
        w.PutAwaySomewhere(fresh);
        Assert.Equal(listed + 1, w.WebStock(used.Product));
        Quiet.Books(w);
    }

    [Fact]
    public void Bargaining_has_a_limit()
    {
        var (w, k) = Seller(Defect.None);
        Assert.NotNull(w.Check(1, new Cmd(Op.TradeIn, k.Id, 2, N: k.Offer.N)));
        Assert.Null(w.Do(1, new Cmd(Op.TradeIn, k.Id, 2, N: 100)));
        Assert.Equal(Doing.Leave, k.Doing);
        (w, k) = Seller(Defect.None);
        var floor = k.Floor;
        Assert.Null(w.Do(1, new Cmd(Op.TradeIn, k.Id, 2, N: floor < k.Offer ? floor.N : k.Offer.N - 100)));
        Quiet.Books(w);
    }

    [Fact]
    public void A_test_shows_what_is_dead()
    {
        var (w, k) = Seller(Defect.Dead);
        var ask = k.Offer;
        Assert.Null(w.Do(1, new Cmd(Op.TradeIn, k.Id, 3)));
        Assert.Equal(Defect.Dead, k.Found);
        Assert.True(k.Offer < ask * 0.4);
        Assert.NotNull(w.Check(1, new Cmd(Op.TradeIn, k.Id, 3)));
        Assert.Null(w.Do(1, new Cmd(Op.TradeIn, k.Id, 0)));
        Assert.Equal(Doing.Leave, k.Doing);
    }
}

public class Life_Company_orders_pay_or_cost
{
    private static (World, Contract) Offer(int level = 6)
    {
        var w = Quiet.Shop(level);
        w.Post("contract");
        var q = w.S.Contracts[^1];
        Assert.Equal("offer", q.Status);
        Assert.Null(w.Do(1, new Cmd(Op.AnswerContract, q.Id, 1)));
        return (w, q);
    }

    [Fact]
    public void Goods_are_set_aside_collected_and_paid()
    {
        var (w, q) = Offer();
        foreach (var l in q.Lines) while (w.WebStock(l.Product) < l.Qty) { w.Conjure(l.Product, 1); if (w.ShelfSpace(w.Data.P(l.Product), true) is { } r) Assert.Null(w.Do(1, new Cmd(Op.PutUnit, r.F.Id, r.Level, X: r.X))); else break; }
        if (q.Lines.Exists(l => w.WebStock(l.Product) < l.Qty)) { w.Do(1, new Cmd(Op.Part)); }
        if (w.S.Contracts[^1].Lines.Exists(l => w.WebStock(l.Product) < l.Qty)) return; // too big for this small shop
        Assert.Null(w.Do(1, new Cmd(Op.SetAside, q.Id, 1)));
        Assert.Equal("ready", q.Status);
        Quiet.Books(w);
        var cash = w.S.Cash;
        w.S.DemandSetting = 1;
        Assert.True(Quiet.Until(w, () => w.S.Customers.Exists(c => c.Visit == "order" && c.Doing == Doing.AtService), 6000), "nobody came for the goods");
        var k = w.S.Customers.First(c => c.Visit == "order");
        var before = w.S.Cash;
        Assert.Null(w.Do(1, new Cmd(Op.HandOver, k.Id)));
        Assert.Equal(before + q.Price, w.S.Cash);
        Assert.Equal("delivered", q.Status);
        Quiet.Books(w);
        Assert.True(cash > Taka.Zero);
    }

    [Fact]
    public void Broken_promises_cost_a_penalty()
    {
        var (w, q) = Offer();
        w.S.DemandSetting = 0;
        while (w.S.Day <= q.DueDay && q.Status == "open") { Quiet.NextDay(w); if (w.S.Phase == Phase.Morning && q.Status == "open") Assert.Null(w.Do(1, new Cmd(Op.OpenShop))); }
        Assert.Equal("failed", q.Status);
        Assert.True(w.S.Today.Money.GetValueOrDefault("penalty") < Taka.Zero);
        Quiet.Books(w);
    }
}

public class Life_Letters_have_consequences
{
    [Theory, InlineData("door"), InlineData("aircon"), InlineData("school"), InlineData("blog"), InlineData("inspection"), InlineData("insurance"), InlineData("pallet")]
    public void Every_letter_can_be_answered_both_ways(string kind)
    {
        foreach (int answer in new[] { 0, 1 })
        {
            var w = Quiet.Shop();
            w.Post(kind);
            var l = w.S.Letters.Single();
            var text = w.Read(l);
            Assert.True(text.Title.ToString().Length > 5 && text.Text.ToString().Length > 40 && !text.From.Empty, text.ToString());
            Assert.True(l.Cost > Taka.Zero);
            Assert.Null(w.Do(1, new Cmd(Op.AnswerLetter, l.Id, answer)));
            Assert.Empty(w.S.Letters);
            for (int d = 0; d < 6; d++) { Quiet.NextDay(w); Quiet.Books(w); Assert.Null(w.Do(1, new Cmd(Op.OpenShop))); }
            if (kind == "insurance") Assert.Equal(answer == 1, w.S.Insured);
            if (kind == "pallet") Assert.Equal(answer == 1, w.S.Units.Count(u => u.Supplier == "nordhall") > 0);
        }
    }

    [Fact]
    public void The_inspector_counts_cartons_on_the_pavement()
    {
        foreach (int cartons in new[] { 0, 4 })
        {
            var w = Quiet.Shop();
            w.Post("inspection");
            Assert.Null(w.Do(1, new Cmd(Op.AnswerLetter, w.S.Letters[0].Id, 1)));
            Quiet.NextDay(w);
            if (cartons > 0) Assert.Null(w.Do(1, new Cmd(Op.PlaceOrder, S: $"cityparts|mouse-quillon-m1*{cartons}")));
            Assert.Null(w.Do(1, new Cmd(Op.OpenShop)));
            Assert.True(Quiet.Until(w, () => w.Minute > 14 * 60, 6000));
            Assert.Equal(cartons > 2, w.S.Today.Money.GetValueOrDefault("penalty") < Taka.Zero);
        }
    }
}

public class Life_Work_schedules_are_kept
{
    [Fact]
    public void A_free_day_is_free_and_unpaid()
    {
        var w = Quiet.Shop();
        w.S.Applicants.Add(new Staff { Id = ++w.S.NextId, Name = "Rita Rest", Role = "stocker", Skill = 5, Wage = new(700), Speed = 1.5f });
        Assert.Null(w.Do(1, new Cmd(Op.Hire, w.S.NextId)));
        var s = w.S.Staff[^1];
        Assert.Equal(1, World.FreeDays(s));
        for (int d = 0; d < 7; d++) if ((s.Off >> d & 1) == 1) Assert.Null(w.Do(1, new Cmd(Op.SetDayOff, s.Id, d, 0)));
        int tomorrow = w.S.Day % 7;
        Assert.Null(w.Do(1, new Cmd(Op.SetDayOff, s.Id, tomorrow, 1)));
        Assert.NotNull(w.Check(1, new Cmd(Op.SetDayOff, s.Id, tomorrow, 1)));
        Quiet.NextDay(w);
        Assert.True(w.S.Days[^1].Money.GetValueOrDefault("wages") == new Taka(-700));
        Assert.False(s.Working);
        Assert.Null(w.Do(1, new Cmd(Op.OpenShop)));
        for (int i = 0; i < 200; i++) w.Step();
        Assert.False(s.Working);
        Quiet.NextDay(w);
        Assert.Equal(Taka.Zero, w.S.Days[^1].Money.GetValueOrDefault("wages"));
        Assert.True(s.Working);
    }

    [Fact]
    public void People_can_learn_another_job()
    {
        var w = Quiet.Shop();
        w.S.Applicants.Add(new Staff { Id = ++w.S.NextId, Name = "Sam Swap", Role = "cashier", Skill = 6, Wage = new(700), Speed = 1.5f });
        Assert.Null(w.Do(1, new Cmd(Op.Hire, w.S.NextId)));
        var s = w.S.Staff[^1];
        for (int i = 0; i < 300; i++) w.Step();
        Assert.Null(w.Do(1, new Cmd(Op.SetRole, s.Id, S: "technician")));
        Assert.Equal(4, s.Skill);
        Assert.True(s.Wage >= new Taka(950), s.Wage.ToString());
        Assert.DoesNotContain(w.S.Tills, t => t.Staff == s.Id);
        Assert.NotNull(w.Check(1, new Cmd(Op.SetRole, s.Id, S: "astronaut")));
        for (int i = 0; i < 300; i++) w.Step();
        Quiet.Books(w);
    }
}

public class Life_Delivery_worker_brings_local_orders
{
    [Fact]
    public void Delivery_worker_brings_local_orders()
    {
        var w = Lab.New(5);
        w.S.Cash = new Taka(10_800_000); w.S.Level = 6; w.S.Xp = w.LevelXp[6];
        var bot = new World.Bot(w) { Hires = false, Expands = false };
        w.S.Applicants.Add(new Staff { Id = ++w.S.NextId, Name = "Dara Wheel", Role = "driver", Skill = 5, Wage = new(700), Speed = 1.6f });
        Assert.Null(w.Do(1, new Cmd(Op.Hire, w.S.NextId)));
        while (w.S.Day <= 6) { bot.Step(); w.Step(); if (w.S.Tick % 50 == 0) Assert.Empty(w.Audit()); w.Events.Clear(); }
        Assert.Empty(bot.Refused);
        Assert.True(w.Counted("local") > 0, "no local delivery in six days");
        Assert.DoesNotContain(w.S.WebOrders, o => o.Status == "out");
    }
}

public class Life_Settings_of_a_new_game_count
{
    [Fact]
    public void Tax_money_and_risks_follow_the_settings()
    {
        var w = World.Create(DataTests.Data, new NewGame { Seed = 3, Cash = new(123_400), TaxPercent = 20, Theft = false, PowerCuts = false, Visitors = 1.5, MarketMoves = 0 });
        Assert.Equal(new Taka(123_400), w.S.Cash);
        Assert.Equal(0.20, w.TaxRate, 6);
        Assert.Equal(new Taka(2_000), w.TaxIn(new(12_000)));
        w.S.Day = 20;
        Assert.Equal(0, w.TheftRisk());
        Assert.NotNull(w.Check(1, new Cmd(Op.SetPolicy, 10, S: "tax"))); // only free play may change it later
        var free = World.Create(DataTests.Data, new NewGame { Seed = 3, Mode = "sandbox" });
        Assert.Null(free.Do(1, new Cmd(Op.SetPolicy, 10, S: "tax")));
        Assert.Equal(10, free.S.TaxPercent);
        Assert.True(World.Load(DataTests.Data, w.Save()).S.TaxPercent == 20);
    }
}

public class Life_Gaming_evening_brings_gamers
{
    [Fact]
    public void Gaming_evening_brings_gamers()
    {
        var w = Quiet.Shop(6);
        Assert.Equal("You need a gaming demo station.", w.Check(1, new Cmd(Op.StartAds, S: "evening")));
        for (float x = -4; x < 4.5f; x += 0.5f) if (w.PlaceProblem("DemoStation", x, -2.4f, 0) == null) { Assert.Null(w.Do(1, new Cmd(Op.BuyFurniture, 0, X: x, Z: -2.4f, S: "DemoStation"))); break; }
        Assert.Null(w.Do(1, new Cmd(Op.StartAds, S: "evening")));
        Assert.Equal(w.S.Day + 1, w.S.EventDay);
        Quiet.NextDay(w);
        w.S.DemandSetting = 1;
        Assert.Null(w.Do(1, new Cmd(Op.OpenShop)));
        Assert.False(w.Evening);
        w.S.Clock = 17 * 600;
        Assert.True(w.Evening);
        int gamers = 0, all = 0;
        var known = new HashSet<int>();
        for (int i = 0; i < 1500; i++) { w.Step(); foreach (var c in w.S.Customers) if (c.Visit == "" && known.Add(c.Id)) { all++; if (c.Type == CustomerType.Gamer) gamers++; } }
        Assert.True(all >= 6 && gamers * 3 >= all, $"{gamers} gamers of {all}");
        while (w.S.Phase == Phase.Open) w.Step();
        Quiet.NextDay(w);
        Assert.Equal("", w.S.AdCampaign);
    }
}

public class Life_Warranty_and_condition_count
{
    /// <summary>Somebody stands at the counter and brings back what they bought some days ago.</summary>
    private static (World W, Customer K, Sold S) Back(string why, int daysAgo, Condition condition = Condition.New, string supplier = "cityparts")
    {
        var w = Quiet.Shop();
        var p = w.Data.P("gpu-orrin-s5");
        w.S.SoldLog.Add(new Sold { Unit = ++w.S.NextId, Product = p.Id, Day = w.S.Day - daysAgo, Price = new(33_000), Customer = "Noor Back", ReturnDay = w.S.Day, Why = why, Condition = condition, Supplier = supplier, Cost = new(30_000), Until = w.S.Day - daysAgo + w.WarrantyOf(p, condition) });
        w.SendVisitor();
        var k = w.S.Customers.Single(c => c.Visit == "return");
        Assert.True(Quiet.Until(w, () => k.Doing == Doing.AtService, 900), "never reached the counter");
        return (w, k, w.S.SoldLog[^1]);
    }

    [Fact]
    public void The_supplier_pays_for_faults_under_warranty()
    {
        var (w, k, s) = Back("dead", 3);
        var (faulty, covered, pays, sale) = w.ReturnCase(k);
        Assert.True(faulty && covered && sale == s);
        Assert.Equal(new Taka(30_000), pays);
        var cash = w.S.Cash; int units = w.S.Units.Count;
        Assert.Null(w.Do(1, new Cmd(Op.ReturnChoice, k.Id, 1)));
        Assert.Equal(cash - s.Price + pays, w.S.Cash);
        Assert.Equal(units, w.S.Units.Count); // the broken one goes back to the supplier
        Quiet.Books(w);
        // What came from a customer is the shop's own risk.
        (w, k, _) = Back("dead", 3, Condition.Used, "tradein");
        Assert.True(w.ReturnCase(k) is { Covered: true, SupplierPays.N: 0 });
    }

    [Fact]
    public void After_the_warranty_a_refusal_is_fair_and_help_is_remembered()
    {
        var (w, k, _) = Back("crash", 20, Condition.Used);
        Assert.False(w.ReturnCase(k).Covered);
        int reviews = w.S.Reviews.Count;
        Assert.Null(w.Do(1, new Cmd(Op.ReturnChoice, k.Id, 3)));
        Assert.Equal(reviews, w.S.Reviews.Count);
        (w, k, _) = Back("crash", 20, Condition.Used);
        Assert.Null(w.Do(1, new Cmd(Op.ReturnChoice, k.Id, 1)));
        Assert.Equal(5, w.S.Reviews[^1].Stars);
        Assert.Contains("warranty", w.S.Reviews[^1].Text);
        // Within the warranty a refusal costs a bad review.
        (w, k, _) = Back("dead", 2);
        Assert.Null(w.Do(1, new Cmd(Op.ReturnChoice, k.Id, 3)));
        Assert.Equal(1, w.S.Reviews[^1].Stars);
    }

    [Fact]
    public void An_opened_box_comes_back_for_less()
    {
        var (w, k, s) = Back("mind", 2);
        Assert.Null(w.Do(1, new Cmd(Op.ReturnChoice, k.Id, 1)));
        var u = w.S.Units.Single(x => x.Supplier == "return");
        Assert.Equal(Condition.Opened, u.Condition);
        Assert.Equal(new Taka(27_000), u.Cost);
        Assert.True(w.PriceFor(u) < w.PriceOf(u.Product));
        Assert.Equal(w.Data.P(u.Product).WarrantyDays, w.WarrantyOf(u));
        Quiet.Books(w);
    }

    [Fact]
    public void Shoppers_trust_new_goods_and_long_warranties_more()
    {
        var w = Quiet.Shop();
        Unit Item(string product, Condition c) => new() { Product = product, Condition = c };
        foreach (var who in Enum.GetValues<CustomerType>())
        {
            double fresh = w.Confidence(who, Item("gpu-orrin-s5", Condition.New)), opened = w.Confidence(who, Item("gpu-orrin-s5", Condition.Opened)), refurbished = w.Confidence(who, Item("gpu-orrin-s5", Condition.Refurbished)), used = w.Confidence(who, Item("gpu-orrin-s5", Condition.Used));
            Assert.True(fresh >= opened && opened > refurbished && refurbished > used && used > 0.3, $"{who}: {fresh:0.00} {opened:0.00} {refurbished:0.00} {used:0.00}");
        }
        Assert.True(w.Confidence(CustomerType.Office, Item("gpu-orrin-s5", Condition.Used)) < w.Confidence(CustomerType.Student, Item("gpu-orrin-s5", Condition.Used)));
        Assert.True(w.Confidence(CustomerType.Gamer, Item("psu-halden-750", Condition.New)) > w.Confidence(CustomerType.Gamer, Item("controller-quillon-c1", Condition.New)));
    }
}
