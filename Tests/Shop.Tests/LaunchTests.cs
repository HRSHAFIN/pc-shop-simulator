using PCShop.Sim;

namespace Shop.Tests;

public class Launch_From_the_first_picture_to_the_first_sale
{
    [Fact]
    public void From_the_first_picture_to_the_first_sale()
    {
        var p = DataTests.Data.P("gpu-tesselax-tx160");
        var old = DataTests.Data.P(p.Replaces);
        var w = Quiet.Shop(8, World.Create(DataTests.Data, new NewGame { Seed = 77 }).LaunchDay(p) - World.ShownAhead - 1);
        int day = w.LaunchDay(p);
        string Order(string supplier, int cartons) => $"{supplier}|{p.Id}*{cartons}";
        Assert.False(w.Announced(p));
        Assert.DoesNotContain(World.Suppliers, s => w.Offers(s, p));
        Assert.Contains("does not exist", w.Check(1, new Cmd(Op.PlaceOrder, S: Order("cityparts", 1))));

        Quiet.NextDay(w);
        Assert.True(w.Announced(p) && !w.Launched(p));
        var shown = Assert.Single(w.S.News, n => n.Shows == p.Id);
        Assert.Equal("soon", shown.Kind);
        Assert.True(w.Wanted(old) < 0.85 * w.Market(old.Id).Demand, "people should wait for the new one");
        Assert.Contains("scarce", w.Check(1, new Cmd(Op.PlaceOrder, S: Order("cityparts", w.Allotment(p) + 1))));
        Assert.Null(w.Do(1, new Cmd(Op.PlaceOrder, S: Order("cityparts", w.Allotment(p)))));
        Assert.Contains("scarce", w.Check(1, new Cmd(Op.PlaceOrder, S: Order("cityparts", 1))));
        Assert.Equal(day, w.S.Orders[^1].DueDay);

        while (w.S.Day < day) { Assert.Equal(0, w.Owned(p.Id)); Assert.Null(w.Do(1, new Cmd(Op.OpenShop))); Quiet.NextDay(w); }
        Assert.True(w.Fresh(p));
        Assert.Contains(w.S.News, n => n.Kind == "launch" && n.Shows == p.Id && n.Day == day);
        Assert.True(w.Wanted(p) > 1.5);
        Assert.Null(w.Do(1, new Cmd(Op.OpenShop)));
        Assert.True(Quiet.Until(w, () => w.Owned(p.Id) == w.Data.P(p.Id).PackSize * (2 + w.S.Level / 3), 200), "the cartons should be there in the morning");
        Quiet.Books(w);
    }
}

public class Launch_The_older_model_loses_value
{
    [Fact]
    public void The_older_model_loses_value()
    {
        var p = DataTests.Data.P("cpu-corvane-c5p");
        var w = Quiet.Shop(5, World.Create(DataTests.Data, new NewGame { Seed = 77 }).LaunchDay(p) - 1);
        double before = w.Market(p.Replaces).Price, like = w.Market("cpu-orrin-a6").Price;
        Assert.Null(w.Newer(w.Data.P(p.Replaces)));
        while (w.S.Day < w.LaunchDay(p) + 16) { Quiet.NextDay(w); Assert.Null(w.Do(1, new Cmd(Op.OpenShop))); }
        Assert.Equal(p.Id, w.Newer(w.Data.P(p.Replaces))!.Id);
        double fell = w.Market(p.Replaces).Price / before, others = w.Market("cpu-orrin-a6").Price / like;
        Assert.True(fell < others - 0.10 && fell is > 0.6 and < 0.93, $"old model at {fell:P0}, others at {others:P0}");
        Assert.Equal(0, w.Allotment(p));
        Assert.True(w.Market(p.Id).History.Count == w.S.Day - w.LaunchDay(p) + 1 || w.Market(p.Id).History.Count == w.S.Day - w.LaunchDay(p) + 2, "the price history should begin with the first day of sale");
    }
}

public class Launch_People_come_for_the_new_model
{
    [Fact]
    public void People_come_for_the_new_model()
    {
        var p = DataTests.Data.P("gpu-orrin-s6");
        var w = Quiet.Shop(5, World.Create(DataTests.Data, new NewGame { Seed = 77 }).LaunchDay(p));
        w.S.DemandSetting = 1;
        int asked = 0; var known = new HashSet<int>();
        for (int i = 0; i < World.TicksPerSecond * 60 * 10 && w.S.Phase == Phase.Open; i++)
        {
            w.Step();
            foreach (var c in w.S.Customers)
                foreach (var want in c.Wants.Where(x => x.Product != "" && known.Add(c.Id * 8 + c.Wants.IndexOf(x))))
                {
                    Assert.True(w.Fresh(w.Data.P(want.Product)), $"somebody asks for {want.Product} on day {w.S.Day}");
                    if (want.Product == p.Id) { asked++; Assert.Contains(p.Name, w.Explain(new Customer { Wants = [want] })); }
                }
        }
        Assert.True(asked >= 4, $"only {asked} asked for it");
    }
}

public class Launch_Nothing_exists_before_its_day
{
    [Fact]
    public void Nothing_exists_before_its_day() => Lab.Play(5, 13, (w, _) =>
    {
        if (w.S.Tick % 100 != 0) return;
        void Out(string id, string where) => Assert.True(w.Launched(w.Data.P(id)), $"{id} is in {where} on day {w.S.Day}, but comes out on day {w.LaunchDay(w.Data.P(id))}");
        foreach (var u in w.S.Units) Out(u.Product, "the shop");
        foreach (var o in w.S.WebOrders) foreach (var l in o.Lines) Out(l.Product, "an online order");
        foreach (var c in w.S.Contracts) foreach (var l in c.Lines) Out(l.Product, "a company order");
        foreach (var c in w.S.Customers) foreach (var x in c.Wants) if (x.Product != "") Out(x.Product, "a wish");
    }, true);
}

public class Launch_New_models_are_better_and_have_pictures
{
    [Fact]
    public void New_models_are_better_and_have_pictures()
    {
        var bad = new List<string>();
        foreach (var p in DataTests.Data.Products)
        {
            if (p.Replaces != "" && DataTests.Data.P(p.Replaces) is var old && (p.Spec.Perf < old.Spec.Perf || p.Launch < World.ShownAhead + 1)) bad.Add($"{p.Id} is no step ahead of {old.Id}");
            foreach (string file in new[] { $"Models/Products/{p.Id}.glb", $"Textures/Photos/{p.Id}.webp", $"Textures/Boxes/box_{p.Id}.jpg" })
                if (!File.Exists(Path.Combine(Repo.Root, "Game", "Assets", file))) bad.Add($"{p.Id} lacks {file}");
        }
        Assert.Empty(bad);
    }
}

public class Goods_Hands_hold_one_chair_or_two_monitors
{
    [Fact]
    public void Hands_hold_one_chair_or_two_monitors()
    {
        var w = Quiet.Shop();
        var lane = w.S.Furniture.SelectMany(f => f.Lanes).First();
        string? Take(string id)
        {
            int u = w.Conjure(id, 1);
            w.HandOf(1).Units.Remove(u); lane.Units.Add(u); w.U(u).At = Place.Lane; w.U(u).AtId = lane.Id;
            return w.Check(1, new Cmd(Op.TakeUnit, lane.Id, u)) ?? w.Do(1, new Cmd(Op.TakeUnit, lane.Id, u));
        }
        Assert.Null(Take("monitor-lumeric-24")); Assert.Null(Take("monitor-lumeric-27g")); Assert.Contains("cannot carry", Take("monitor-lumeric-24")!);
        Assert.Null(Take("cable-oakline-hdmi")); Assert.Contains("cannot carry", Take("chair-pellory-p5")!);
        w.HandOf(1).Units.Clear();
        Assert.Null(Take("chair-pellory-p5")); Assert.Contains("cannot carry", Take("mouse-quillon-m1")!);
        w.HandOf(1).Units.Clear();
        for (int i = 0; i < World.HandLimit; i++) Assert.Null(Take("mouse-quillon-m1"));
        Assert.Contains("cannot carry", Take("mouse-quillon-m1")!);
    }
}

public class Goods_Who_wants_a_chair_sits_down_first
{
    [Fact]
    public void Who_wants_a_chair_sits_down_first()
    {
        int bought = 0, sat = 0;
        var w = Quiet.Shop(prepare: w =>
        {
            Assert.Null(w.Do(1, new Cmd(Op.BuyFurniture, 0, X: -1.0f, Z: -2.4f, S: "ChairStand")));
            Assert.Null(w.Do(1, new Cmd(Op.BuyFurniture, 0, X: -2.6f, Z: -8.1f, S: "BulkShelf")));
            int shelf = w.S.Furniture[^1].Id;
            for (int i = 0; i < 4; i++) { w.Conjure("chair-pellory-p5", 1); Assert.Null(w.Do(1, new Cmd(Op.PutUnit, shelf, i / 2, X: 0.42f))); }
            Assert.Null(w.Do(1, new Cmd(Op.SetPrice, S: "chair-pellory-p5", N: w.Market("chair-pellory-p5").Price)));
        });
        for (int i = 0; i < 4; i++)
        {
            int id = w.SendShopper("chair");
            double before = w.CustomerById(id)!.Elasticity;
            Assert.True(Quiet.Until(w, () => w.CustomerById(id) is not { } c || c.Doing == Doing.Demo), "never sat down");
            var k = w.CustomerById(id)!;
            Assert.Equal("ChairStand", w.FurnitureById(k.Target)!.Def);
            Assert.True(k.Elasticity < before * 0.8);
            sat++;
            Assert.True(Quiet.Until(w, () => w.CustomerById(id) is not { } c || c.Basket.Count > 0 || c.Doing == Doing.Leave || c.Doing == Doing.WantHelp, 2000));
            if (w.CustomerById(id) is { Basket.Count: > 0 } b) { bought++; Assert.Equal("chair-pellory-p5", w.U(b.Basket[0]).Product); }
            Quiet.Books(w);
        }
        Assert.True(sat == 4 && bought > 0, $"{sat} sat down, {bought} took a chair");
    }
}
