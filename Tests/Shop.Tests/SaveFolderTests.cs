using PCShop.Sim;

namespace Shop.Tests;

/// <summary>What happens to saved games when the disk, a crash or somebody else damages them.</summary>
public sealed class SaveFolderTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("pcshop-saves-").FullName;
    private SaveFolder F => new(_dir);
    public void Dispose() => Directory.Delete(_dir, true);
    private string Main(string slot = "game_1") => Path.Combine(_dir, slot + ".shop");
    private static readonly DateTime Start = new(2026, 12, 26, 9, 0, 0);

    /// <summary>Saves the same shop again and again, a little later each time.</summary>
    private void Save(int n, int day, string slot = "game_1", string? state = null) =>
        F.Write(slot, new SaveInfo { Shop = "Testbench", Mode = "career", Day = day, Minute = 9 * 60 + n, Level = 2, Stage = 1, Cash = new(250_000 + n), Rating = 4.5, Played = 100 * n, When = Start.AddMinutes(n) }, state ?? $"state {n}");

    [Fact]
    public void What_was_written_is_read()
    {
        var w = Lab.New();
        for (int i = 0; i < 300; i++) w.Step();
        F.Write("game_1", new SaveInfo { Shop = "Rahman & Söhne ৳", Day = 3, Cash = w.S.Cash, When = Start }, w.Save());
        var i1 = Assert.Single(F.List());
        Assert.Equal((SaveState.Good, "Rahman & Söhne ৳", 3, w.S.Cash, Upgrade.Now, "game_1"), (i1.Is, i1.Shop, i1.Day, i1.Cash, i1.State, i1.Slot));
        Assert.Equal(w.Checksum(), World.Load(DataTests.Data, SaveFolder.Read(i1.File).State).Checksum());
        Assert.False(File.Exists(Main() + ".part"));
    }

    [Theory, InlineData("empty"), InlineData("half"), InlineData("flipped"), InlineData("header"), InlineData("other"), InlineData("longer"), InlineData("zeros")]
    public void A_damaged_save_is_noticed_and_its_copy_is_fine(string damage)
    {
        Save(1, 4); Save(2, 5);
        byte[] b = File.ReadAllBytes(Main());
        File.WriteAllBytes(Main(), damage switch
        {
            "empty" => [], "half" => b[..(b.Length / 2)], "flipped" => Changed(b, b.Length - 12), "header" => Changed(b, 20), "other" => "<html>not a save</html>"u8.ToArray(), "longer" => [.. b, 1, 2, 3], _ => new byte[b.Length],
        });
        var i = Assert.Single(F.List());
        Assert.Equal(SaveState.Damaged, i.Is);
        Assert.Contains(i.Why, new[] { "empty", "cut", "changed", "strange" });
        Assert.Throws<InvalidDataException>(() => SaveFolder.Read(i.File));
        // The one before is offered, with its description.
        Assert.Equal(("Testbench", 4, "game_1", SaveState.Good), (i.Shop, i.Copy!.Day, i.Copy.Slot, i.Copy.Is));
        Assert.Equal("state 1", SaveFolder.Read(i.Copy.File).State);
        // Playing on from there makes the save whole again, and what was damaged is not thrown away.
        Save(3, 4);
        Assert.Equal((SaveState.Good, 4), (F.List()[0].Is, F.List()[0].Day));
        Assert.True(File.Exists(Path.Combine(_dir, "copies", "game_1~damaged.bak")));
        Assert.Contains(F.CopiesOf("game_1"), c => SaveFolder.Read(c.File).State == "state 1");
    }

    private static byte[] Changed(byte[] b, int at) { var c = (byte[])b.Clone(); c[at] ^= 0x10; return c; }

    [Fact]
    public void Every_single_changed_byte_is_noticed()
    {
        Save(1, 1);
        byte[] b = File.ReadAllBytes(Main());
        for (int i = 0; i < b.Length; i++)
        {
            File.WriteAllBytes(Main(), Changed(b, i));
            var e = Record.Exception(() => SaveFolder.Read(Main()));
            Assert.True(e is InvalidDataException or NotSupportedException, $"byte {i}: {e}");
        }
    }

    [Fact]
    public void A_save_that_is_gone_comes_back_from_its_copy()
    {
        Save(1, 4); Save(2, 5);
        File.Delete(Main());
        var i = Assert.Single(F.List());
        Assert.Equal((SaveState.Missing, 4, "state 1"), (i.Is, i.Day, SaveFolder.Read(i.Copy!.File).State));
        F.Delete("game_1");
        Assert.Empty(F.List());
        Assert.Empty(Directory.GetFiles(_dir, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public void Three_copies_and_the_start_of_three_days_are_kept()
    {
        int n = 0;
        for (int day = 1; day <= 6; day++) for (int k = 0; k < 5; k++) Save(++n, day);
        var all = F.CopiesOf("game_1");
        // 30 was the last save, so 29, 28 and 27 are the latest copies; days 6, 5 and 4 began with 26, 21 and 16.
        Assert.Equal(["state 29", "state 28", "state 27", "state 26", "state 21", "state 16"], all.Select(c => SaveFolder.Read(c.File).State));
        Assert.Equal("state 30", SaveFolder.Read(Main()).State);
        // Another game has its own copies.
        Save(1, 1, "auto_5"); Save(2, 1, "auto_5");
        Assert.Equal(6, F.CopiesOf("game_1").Count); Assert.Single(F.CopiesOf("auto_5"));
        F.Delete("auto_5");
        Assert.Equal(6, F.CopiesOf("game_1").Count); Assert.Single(F.List());
    }

    [Fact]
    public void A_save_of_version_1_0_is_listed_and_kept()
    {
        // As version 1.0 wrote it: everything compressed, the description in the first line, amounts in cents.
        using (var o = new StreamWriter(new System.IO.Compression.GZipStream(File.Create(Main()), System.IO.Compression.CompressionLevel.Fastest)))
        {
            o.WriteLine("""{"Shop":"Pixel Corner","Mode":"career","Day":10,"Level":4,"Stage":2,"Cash":1234567,"Rating":4.4,"Played":3600.5,"When":"2026-12-20T18:30:00.1234567+06:00","Auto":true}""");
            o.Write(Save_An_older_game_goes_on.Text("version-1-0.shop"));
        }
        var i = Assert.Single(F.List());
        Assert.Equal((SaveState.Good, 1, "Pixel Corner", 10, 2, true, new Taka(14_81_480)), (i.Is, i.State, i.Shop, i.Day, i.Stage, i.Auto, i.Cash));
        Assert.Equal(Upgrade.Now, World.Load(DataTests.Data, SaveFolder.Read(i.File).State).S.Version);
        byte[] first = File.ReadAllBytes(Main());
        for (int n = 1; n < 12; n++) Save(n, n);
        Assert.Equal(first, File.ReadAllBytes(Path.Combine(_dir, "copies", "game_1~v1.shop")));
        // Half of an old file is noticed, too.
        File.WriteAllBytes(Main("game_2"), first[..(first.Length / 2)]);
        Assert.Equal(SaveState.Damaged, F.List().Single(x => x.Slot == "game_2").Is);
    }

    [Fact]
    public void A_save_of_a_newer_game_is_left_alone()
    {
        Save(1, 1);
        string text = System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(Main())).Replace("PCSHOP 2 ", "PCSHOP 3 ");
        File.WriteAllBytes(Main(), System.Text.Encoding.Latin1.GetBytes(text));
        var i = Assert.Single(F.List());
        Assert.Equal(SaveState.Newer, i.Is); Assert.Null(i.Copy);
        Assert.Throws<NotSupportedException>(() => SaveFolder.Read(i.File));
    }

    [Fact]
    public void A_crash_while_saving_costs_nothing()
    {
        Save(1, 1);
        // The program ended before the new save had taken its place.
        File.WriteAllBytes(Main() + ".part", [1, 2, 3]);
        Assert.Equal("state 1", SaveFolder.Read(Assert.Single(F.List()).File).State);
        Save(2, 1);
        Assert.Equal("state 2", SaveFolder.Read(Assert.Single(F.List()).File).State);
        // Somebody else holds the file: the error is reported, the old save stays.
        using (new FileStream(Main(), FileMode.Open, FileAccess.Read, FileShare.Read)) Assert.ThrowsAny<Exception>(() => Save(3, 1));
        Assert.Equal("state 2", SaveFolder.Read(Main()).State);
    }

    [Theory, InlineData("../game"), InlineData("a/b"), InlineData(""), InlineData("a~b")]
    public void Only_plain_names_are_saved(string slot) => Assert.Throws<ArgumentException>(() => Save(1, 1, slot));
}
