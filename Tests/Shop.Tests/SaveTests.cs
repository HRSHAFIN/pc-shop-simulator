using System.IO.Compression;
using PCShop.Sim;

namespace Shop.Tests;

/// <summary>
/// Saves/before-laptops.shop was written by an earlier version: no laptops, launches, careers, equipment or plugs, and one random stream less.
/// Whoever changes the saved state must keep it playable; when the format changes again, add a file of that time next to it.
/// </summary>
public class Save_An_older_game_goes_on
{
    private static World Open()
    {
        using var r = new StreamReader(new GZipStream(File.OpenRead(Path.Combine(Repo.Root, "Tests", "Shop.Tests", "Saves", "before-laptops.shop")), CompressionMode.Decompress));
        r.ReadLine(); // the description for the list of saves
        return World.Load(DataTests.Data, r.ReadToEnd());
    }

    [Fact]
    public void An_older_game_goes_on()
    {
        var w = Open();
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
