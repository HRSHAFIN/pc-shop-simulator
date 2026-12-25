using Godot;
using PCShop.Sim;

namespace PCShop;

/// <summary>The game's typefaces. Behind Barlow stand Bengali digits of the same height, and all Bengali letters for names that players type.</summary>
public static class Fonts
{
    public static readonly FontFile Medium = Get("Medium"), Bold = Get("Bold");
    private static FontFile Get(string weight)
    {
        static FontFile File(string name) => GD.Load<FontFile>($"res://Assets/Fonts/{name}.ttf");
        var f = File("Barlow-" + weight);
        f.Fallbacks = [File("BengaliDigits-" + weight), File("AnekBangla-" + weight)];
        return f;
    }

    /// <summary>Shortens a text with an ellipsis so that it fits.</summary>
    public static string Fit(Font f, string text, int size, float width)
    {
        if (f.GetStringSize(text, HorizontalAlignment.Left, -1, size).X <= width) return text;
        while (text.Length > 1 && f.GetStringSize(text + "…", HorizontalAlignment.Left, -1, size).X > width) text = text[..^1];
        return text.TrimEnd() + "…";
    }
}

/// <summary>Texts in the language of this computer.</summary>
public static class Words
{
    /// <summary>The finished text with this id from the language tables.</summary>
    public static string T(string id, params ReadOnlySpan<Arg> args) => Lang.Current.Get(id, args);

    /// <summary>What a computer on the workbench is doing.</summary>
    public static string Busy(Pc pc) => pc.Busy switch { "install" => T("busy.install"), "scan" => T("busy.scan"), "bench" => T("busy.bench"), _ => "" };
    /// <summary>A day with its weekday, such as "Monday, day 8".</summary>
    public static string DayText(int day) => T("common.weekday-day", World.WeekdayOf(day), day);
    /// <summary>A real date with the time, such as "26 December 2026, 19:40".</summary>
    public static string DateText(DateTime t) => T("common.date", t.Day, Lang.Current.Get($"month.{t.Month}"), t.Year.ToString(), t.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture));
}

/// <summary>Amounts of money as text, in the digits this player has chosen.</summary>
public static class Money
{
    public static string Text(Taka t) => Lang.Current.Money(t);
    public static string Signed(Taka t) => (t > Taka.Zero ? "+" : "") + Text(t);
    /// <summary>Reads what a player typed: 1500, 1,500 or ৳১,৫০০. Null when it is not an amount.</summary>
    public static Taka? Parse(string s) => Taka.Read(s);
}

/// <summary>The languages that can be chosen: those of the game, and files that a player has put into the folder "languages" beside the saved games.</summary>
public static class Languages
{
    private const string Own = "res://Data/text/";
    private static string Added => App.Unattended ? "user://test/languages/" : "user://languages/";
    private static string? PathOf(string code) => new[] { Own, Added }.Select(d => d + code + ".json").FirstOrDefault(Godot.FileAccess.FileExists);

    /// <summary>The codes and the names of all languages, English first.</summary>
    public static List<(string Code, string Name)> All()
    {
        var list = new List<(string, string)>();
        foreach (string code in new[] { Own, Added }.SelectMany(d => DirAccess.DirExistsAbsolute(d) ? DirAccess.GetFilesAt(d) : []).Where(f => f.EndsWith(".json")).Select(f => f[..^5]).Distinct().OrderBy(c => c != "en").ThenBy(c => c))
            try { list.Add((code, Load(code).Name)); }
            catch (Exception e) when (e is IOException or InvalidDataException or System.Text.Json.JsonException) { GD.PushWarning($"The language {code} cannot be read: {e.Message}"); }
        return list;
    }

    public static Lang Load(string code, Lang? spare = null) => Lang.Load(code, Godot.FileAccess.GetFileAsString(PathOf(code) ?? throw new IOException("There is no language file " + code)), spare);
}
