using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using PCShop.Sim;

namespace Shop.Tests;

/// <summary>
/// Real saves of earlier versions. before-laptops: no laptops, launches, careers, equipment or plugs, and one random stream less. version-1-0: dollars, and states written as English sentences.
/// Whoever changes the saved state must keep them playable; when the format changes again, add a file of that time next to them.
/// </summary>
public class Save_An_older_game_goes_on
{
    internal static string Text(string file)
    {
        using var r = new StreamReader(new GZipStream(File.OpenRead(Path.Combine(Repo.Root, "Tests", "Shop.Tests", "Saves", file)), CompressionMode.Decompress));
        r.ReadLine(); // the description for the list of saves
        return r.ReadToEnd();
    }

    [Fact]
    public void An_older_game_goes_on()
    {
        var w = World.Load(DataTests.Data, Text("before-laptops.shop"));
        Assert.Equal(2, w.S.Day);
        foreach (var p in DataTests.Data.Products) Assert.Single(w.S.Market, m => m.Product == p.Id);
        var bot = new World.Bot(w);
        for (int i = 0; i < 60000 && w.S.Day < 5; i++) { bot.Step(); w.Step(); Assert.Equal("", bot.Stuck); }
        Assert.Equal(5, w.S.Day);
        Assert.All(w.S.Days.TakeLast(2), d => Assert.True(d.UnitsSold > 5));
        Quiet.Books(w);
        // Saved again it is a game like any other.
        var again = World.Load(DataTests.Data, w.Save());
        for (int i = 0; i < 500; i++) { w.Step(); again.Step(); }
        Assert.Equal(w.Checksum(), again.Checksum());
    }
}

public class Save_A_shop_of_version_1_0_goes_on
{
    [Fact]
    public void A_shop_of_version_1_0_goes_on()
    {
        string text = Save_An_older_game_goes_on.Text("version-1-0.shop");
        var old = JsonNode.Parse(text)!;
        var w = World.Load(DataTests.Data, text);
        Assert.Equal(Upgrade.Now, w.S.Version);
        Assert.Empty(w.Audit());
        // One dollar became 120 Taka, everywhere.
        static Taka Then(JsonNode? cents) => Taka.Of(cents!.GetValue<double>() * 1.2);
        Assert.InRange(w.S.Cash.N - Then(old["Cash"]).N, -20, 20);
        for (int i = 0; i < w.S.Days.Count; i++) Assert.Equal(Then(old["Days"]![i]!["Cash"]), w.S.Days[i].Cash);
        Assert.Equal(Then(old["Ledger"]![5]!["Cents"]), w.S.Ledger[5].Amount);
        Assert.All(w.S.Units.Zip((JsonArray)old["Units"]!), u => { Assert.Equal(Then(u.Second!["Cost"]), u.First.Cost); Assert.Equal(u.Second["Used"]!.GetValue<bool>(), u.First.Used); });
        Assert.All(w.S.Market, m => { Assert.InRange(m.Price / w.Data.P(m.Product).Price, 0.4, 2.5); Assert.InRange(m.History[^1] / (double)m.Price.N, 0.6, 1.6); Assert.Equal(m.Price, m.Price.Shop()); });
        // Reasons and states are names now, and people earn the new wages.
        string[] reasons = ["stock", "soldout", "unsuitable", "budget", "price", "looking", "nohelp", "advice", "queue"];
        Assert.All(w.S.Days.SelectMany(d => d.Lost.Keys), k => Assert.Contains(k.Split('|')[0], reasons));
        Assert.All(w.S.SoldLog, s => { Assert.True(s.Why is "" or "dead" or "crash" or "scratch" or "unfit" or "mind", s.Why); Assert.True(s.Until > s.Day); });
        Assert.All(w.S.Pcs, p => Assert.True(p.Busy is "" or "install" or "scan" or "bench", p.Busy));
        Assert.All(w.S.Staff, s => Assert.Equal(w.FairWage(s), s.Wage));
        Assert.True(w.WagesToday() > Taka.Zero);
        // And it is played on like any other shop.
        var bot = new World.Bot(w) { EagerToHire = true };
        int day = w.S.Day;
        for (int i = 0; i < 60000 && w.S.Day < day + 4; i++) { bot.Step(); w.Step(); w.Events.Clear(); if (w.S.Tick % 100 == 0) Assert.Empty(w.Audit()); }
        Assert.Equal(day + 4, w.S.Day);
        Assert.All(w.S.Days.TakeLast(3), d => Assert.True(d.UnitsSold > 5 && d.Satisfaction / d.Rated > 55));
        Assert.True(w.S.Cash > Taka.Zero);
        Assert.Equal(w.Save(), World.Load(DataTests.Data, w.Save()).Save());
    }

    [Fact]
    public void Saves_from_the_future_are_refused()
    {
        var w = Lab.New();
        w.S.Version = Upgrade.Now + 1;
        Assert.Throws<NotSupportedException>(() => World.Load(DataTests.Data, w.Save()));
    }

    [Fact]
    public void Names_of_old_states_are_understood()
    {
        var w = Lab.New();
        var o = JsonNode.Parse(w.Save())!.AsObject();
        o["Version"] = 1;
        o["Loans"] = new JsonArray(new JsonObject { ["Name"] = "Business loan", ["Left"] = 100_000, ["PerDay"] = 5_000, ["Rate"] = 0.1 }, new JsonObject { ["Name"] = "Emergency loan", ["Left"] = 100, ["PerDay"] = 10 });
        o["Customers"] = new JsonArray(new JsonObject { ["Id"] = 901, ["Visit"] = "return", ["Reason"] = "", ["Offer"] = 10_000, ["Wants"] = new JsonArray(new JsonObject { ["Brand"] = "gpu-orrin-s5", ["Category"] = "gpu", ["Fits"] = "It keeps crashing.", ["Budget"] = 50_000 }) },
            new JsonObject { ["Id"] = 902, ["Visit"] = "sell", ["Reason"] = "Queue too long", ["Wants"] = new JsonArray(new JsonObject { ["Category"] = "gpu", ["Fits"] = "It was in my old PC." }) });
        o["Pcs"] = new JsonArray(new JsonObject { ["Id"] = 950, ["Busy"] = "Installing the operating system" }, new JsonObject { ["Id"] = 951, ["Busy"] = "Running the benchmark" });
        o["SoldLog"] = new JsonArray(new JsonObject { ["Unit"] = 1, ["Product"] = "gpu-orrin-s5", ["Day"] = 1, ["Price"] = 30_000, ["Why"] = "I changed my mind." });
        var s = JsonSerializer.Deserialize<ShopState>(Upgrade.Bring(o.ToJsonString(), DataTests.Data))!;
        Assert.Equal(("medium", new Taka(120_000), "rescue"), (s.Loans[0].Id, s.Loans[0].Left, s.Loans[1].Id));
        Assert.Equal(("crash", "", new Taka(60_000)), (s.Customers[0].Wants[0].Why, s.Customers[0].Wants[0].Fits, s.Customers[0].Wants[0].Budget));
        Assert.Equal(("queue", "It was in my old PC."), (s.Customers[1].Reason, s.Customers[1].Wants[0].Story.ToString()));
        Assert.Equal(("install", "bench", "mind"), (s.Pcs[0].Busy, s.Pcs[1].Busy, s.SoldLog[0].Why));
    }
}
