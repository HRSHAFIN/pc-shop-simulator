using static PCShop.Sim.Msg;
using System.Text.RegularExpressions;
using PCShop.Sim;

namespace Shop.Tests;

/// <summary>Every sentence of the game stands in a language table; the code only knows ids.</summary>
public class TextTests
{
    static Lang English => Lang.Load("en", DataTests.Read("text/en.json"));
    static IEnumerable<(string File, string Text)> Code() => new[] { "Sim", Path.Combine("Game", "Code") }.SelectMany(d => Directory.EnumerateFiles(Path.Combine(Repo.Root, d), "*.cs", SearchOption.AllDirectories))
        .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")).Select(f => (Path.GetFileName(f), File.ReadAllText(f)));

    [Fact]
    public void Every_text_in_the_code_exists()
    {
        var all = English; DataTests.Data.AddTexts(all);
        var bad = new List<string>();
        foreach (var (file, text) in Code())
        {
            foreach (Match m in Regex.Matches(text, @"\bT\(""([a-z][\w-]*\.[\w.-]+)""")) if (!all.Has(m.Groups[1].Value)) bad.Add($"{file}: {m.Groups[1].Value}");
            // Ids with a part that is filled in: at least one text must fit.
            foreach (Match m in Regex.Matches(text, @"\bT\(\$""((?:[^""{}]|\{(?>[^{}""]|""[^""]*"")*\})*)"""))
            {
                var fits = new Regex("^" + string.Join(@"[\w.-]+", Regex.Split(m.Groups[1].Value, @"\{(?>[^{}""]|""[^""]*"")*\}").Select(Regex.Escape)) + "$");
                if (!all.Ids.Any(i => fits.IsMatch(i))) bad.Add($"{file}: {m.Groups[1].Value}");
            }
        }
        Assert.Empty(bad);
    }

    [Fact]
    public void A_message_inside_a_text_is_read_too()
    {
        var l = Lang.Load("xx", """{"day":{"name":"Monday"},"line":{"at":"{0}, day {1}","twice":"{0^}: {1}"}}""");
        Assert.Equal("Monday, day 8", l.Get("line.at", T("day.name"), 8));
        Assert.Equal("Monday, day 8", l.Show(T("line.at", T("day.name"), 8)));
        Assert.Equal("Monday, day 8: Monday", l.Get("line.twice", T("line.at", T("day.name"), 8), T("day.name")));
        // Nothing that arrives over a network or stands in a file can make it stumble.
        var rng = new Random(5);
        for (int i = 0; i < 20_000; i++) { string s = string.Concat(Enumerable.Range(0, rng.Next(1, 14)).Select(_ => (char)rng.Next(1, 9) is var c && c > 4 ? "day.name{0}s"[rng.Next(12)] : c)); l.Show(new Msg(s)); _ = new Msg(s).Id; }
    }

    [Fact]
    public void Tables_and_texts_belong_together()
    {
        var d = DataTests.Data; var l = English; d.AddTexts(l);
        var bad = new List<string>();
        void Need(Msg m) { if (m.ToString() is var t && (t.Contains('[') || t.Contains('{') || t == "")) bad.Add(m.Raw.Replace('\u0001', '<').Replace('\u0002', '|').Replace('\u0003', '>') + " -> " + t); }
        var e = d.Economy;
        foreach (var x in e.Loans) Need(x.Name); foreach (var x in e.Campaigns) { Need(x.Name); Need(x.Text); }
        foreach (var x in e.Goals) { Need(x.Title); Need(x.Hint); } foreach (var x in e.Expansions) { Need(x.Name); Need(x.Text); }
        foreach (var x in e.Finishes) Need(x.Name); foreach (var x in e.Tools) { Need(x.Name); Need(x.Text); }
        foreach (var x in e.Boxes) Need(x.Name); foreach (var x in e.Shipping) Need(x.Name);
        foreach (var x in d.Staff.Roles) { Need(x.Name); Need(x.InText); Need(x.Text); foreach (int rank in new[] { 0, 1 }) { var s = new Staff { Role = x.Id, Rank = rank }; Need(World.TitleOf(s)); Need(World.TitleInText(s)); Need(World.Output(s, 1)); Need(World.Output(s, 5)); } }
        foreach (var x in d.Trade.Suppliers) Need(x.Text);
        foreach (var x in d.Stories.News.Append(d.Stories.BigSale)) { Need(T($"news.{x.Id}.title")); Need(T($"news.{x.Id}.text")); }
        foreach (var x in d.Stories.CompanyWishes) Need(x.Text);
        foreach (string c in GameData.Categories) { Need(GameData.CategoryName(c)); Need(GameData.InText(c)); Need(GameData.One(c)); Need(T($"category.{c}.bare")); }
        foreach (var p in d.Products) Need(p.Tagline); foreach (var f in d.Furniture) { Need(f.Name); Need(f.InText); Need(f.Text); }
        foreach (var t in Enum.GetValues<CustomerType>()) Need(T($"customer.{t}")); foreach (var c in Enum.GetValues<Condition>()) Need(T($"condition.{c}"));
        foreach (var o in World.Opinions) for (int i = 0; i < o.Versions; i++) Need(T($"review.{o.Id}.{i}", "a", "b"));
        for (int i = 0; i < 7; i++) Need(World.Weekday(i));
        Assert.Empty(bad);
    }

    [Fact]
    public void Values_in_other_languages_match_the_english_ones()
    {
        // The numbers of the values a text uses must exist in the English text, whatever the order.
        var en = English;
        static HashSet<int> Uses(string t) => [.. Regex.Matches(t, @"\{(\d+)[|:^}]").Select(m => int.Parse(m.Groups[1].Value))];
        var bad = new List<string>();
        foreach (string f in Directory.EnumerateFiles(Path.Combine(Repo.Root, "Game", "Data", "text"), "*.json"))
        {
            var l = Lang.Load(Path.GetFileNameWithoutExtension(f), File.ReadAllText(f));
            foreach (string id in l.Ids) if (!en.Has(id)) bad.Add($"{l.Code}: {id} is not in English"); else if (!Uses(l.Pattern(id)).IsSubsetOf(Uses(en.Pattern(id)))) bad.Add($"{l.Code}: {id} has other values");
        }
        Assert.Empty(bad);
    }
}

/// <summary>Money is written in one way only.</summary>
public class TakaTests
{
    [Theory, InlineData(500, "৳৫০০", "৳500"), InlineData(1_500, "৳১,৫০০", "৳1,500"), InlineData(25_000, "৳২৫,০০০", "৳25,000"), InlineData(100_000, "৳১,০০,০০০", "৳1,00,000"), InlineData(1_000_000, "৳১০,০০,০০০", "৳10,00,000"),
     InlineData(0, "৳০", "৳0"), InlineData(12_345_678, "৳১,২৩,৪৫,৬৭৮", "৳1,23,45,678"), InlineData(-7_250, "−৳৭,২৫০", "−৳7,250")]
    public void Amounts_look_as_in_Bangladesh(long n, string bengali, string latin)
    {
        var t = new Taka(n);
        Assert.Equal(bengali, t.Write()); Assert.Equal(latin, t.Write(false));
        if (n < 0) { Assert.Null(Taka.Read(bengali)); return; } // nobody types a price below zero
        Assert.Equal(t, Taka.Read(bengali)); Assert.Equal(t, Taka.Read(latin)); Assert.Equal(t, Taka.Read(n.ToString()));
    }

    [Theory, InlineData(""), InlineData("abc"), InlineData("12.x"), InlineData("৳")]
    public void Nonsense_is_no_amount(string text) => Assert.Null(Taka.Read(text));

    [Fact]
    public void Prices_are_round()
    {
        foreach (var p in DataTests.Data.Products) Assert.Equal(p.Price, p.Price.Shop());
        Assert.Equal(new Taka(1_990), new Taka(1_987).Shop()); Assert.Equal(new Taka(39_500), new Taka(39_480).Shop()); Assert.Equal(new Taka(10), new Taka(2).Shop());
    }
}
