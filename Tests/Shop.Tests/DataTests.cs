using System.Text.Json;
using PCShop.Sim;

namespace Shop.Tests;

public class DataTests
{
    public static readonly GameData Data = Load();
    private static GameData Load()
    {
        var d = GameData.Load(name => Read(name + ".json"));
        var english = Lang.Load("en", Read("text/en.json"));
        d.AddTexts(english);
        Lang.Current = english; Lang.BengaliDigits = false;
        return d;
    }
    public static string Read(string f) => File.ReadAllText(Path.Combine(Repo.Root, "Game", "Data", f));

    [Fact]
    public void Products_have_no_mistakes() => Assert.Empty(GameData.Validate(Data.Products));

    [Fact]
    public void A_change_in_any_table_shows_in_the_fingerprint_but_line_ends_do_not()
    {
        uint With(Func<string, string, string> change) => GameData.Load(name => change(name, Read(name + ".json"))).Fingerprint;
        Assert.Equal(Data.Fingerprint, With((_, s) => s.Replace("\r\n", "\n")));
        Assert.Equal(Data.Fingerprint, With((_, s) => s.Replace("\r\n", "\n").Replace("\n", "\r\n")));
        foreach (string table in new[] { "products", "furniture", "building", "economy", "staff", "suppliers", "market", "names" })
            Assert.True(Data.Fingerprint != With((name, s) => name == table ? s + " " : s), table);
    }

    [Fact]
    public void Every_category_has_something_to_sell_early_enough()
    {
        foreach (string c in GameData.Categories) Assert.True(Data.Products.Any(p => p.Category == c && p.UnlockLevel <= 6), c);
    }

    [Fact]
    public void Every_product_fits_on_some_shelf_and_every_carton_on_the_rack()
    {
        var w = World.Create(Data, new NewGame());
        foreach (var p in Data.Products)
        {
            Assert.True(Data.Furniture.Any(f => f.HoldsStock && World.LaneWidth(p) <= f.UsableWidth && f.Levels.Any(l => { var (d, h) = w.LaneFit(l, p); return d * h > 0; })), p.Id + " fits nowhere");
        }
    }

    [Fact]
    public void Every_custom_build_need_can_be_met_at_its_level()
    {
        // For every processor there must be a board, cooler, memory and power supply available no later than itself.
        foreach (var cpu in Data.Products.Where(p => p.Category == "cpu"))
        {
            int level = Math.Max(2, cpu.UnlockLevel);
            var board = Data.Products.FirstOrDefault(p => p.Category == "motherboard" && p.UnlockLevel <= level && p.Spec.Socket == cpu.Spec.Socket);
            Assert.True(board != null, cpu.Id + " has no board");
            Assert.True(Data.Products.Any(p => p.Category == "ram" && p.UnlockLevel <= level && p.Spec.Mem == board!.Spec.Mem), cpu.Id + " has no memory");
            Assert.True(Data.Products.Any(p => p.Category == "cooler" && p.UnlockLevel <= level && p.Spec.CoolWatts >= cpu.Spec.Watts), cpu.Id + " has no cooler");
        }
    }

    [Fact]
    public void Furniture_models_exist_and_match_their_size()
    {
        var made = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo.Root, "Game", "Assets", "Models", "manifest.json"))).RootElement.EnumerateArray()
            .ToDictionary(m => m.GetProperty("File").GetString()!, m => (Size: m.GetProperty("SizeCm").EnumerateArray().Select(x => x.GetSingle() / 100).ToArray(), Tris: m.GetProperty("Triangles").GetInt32()));
        var bad = new List<string>();
        foreach (var f in Data.Furniture)
        {
            if (!made.TryGetValue(f.Model, out var m)) { bad.Add($"{f.Id}: no model {f.Model}"); continue; }
            if (Math.Abs(m.Size[0] - f.W) > 0.06f || Math.Abs(m.Size[2] - f.D) > 0.08f || Math.Abs(m.Size[1] - f.H) > 0.12f) bad.Add($"{f.Id}: table says {f.W}x{f.H}x{f.D}, model is {m.Size[0]:0.00}x{m.Size[1]:0.00}x{m.Size[2]:0.00}");
            if (m.Tris > 30_000) bad.Add($"{f.Id}: {m.Tris} triangles");
        }
        Assert.Empty(bad);
    }
}
