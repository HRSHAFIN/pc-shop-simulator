using System.Globalization;
using Godot;

namespace PCShop;

/// <summary>The game's typefaces.</summary>
public static class Fonts
{
    public static readonly FontFile Medium = GD.Load<FontFile>("res://Assets/Fonts/Barlow-Medium.ttf"), Bold = GD.Load<FontFile>("res://Assets/Fonts/Barlow-Bold.ttf");

    /// <summary>Shortens a text with an ellipsis so that it fits.</summary>
    public static string Fit(Font f, string text, int size, float width)
    {
        if (f.GetStringSize(text, HorizontalAlignment.Left, -1, size).X <= width) return text;
        while (text.Length > 1 && f.GetStringSize(text + "…", HorizontalAlignment.Left, -1, size).X > width) text = text[..^1];
        return text.TrimEnd() + "…";
    }
}

/// <summary>Amounts of money as text. All amounts are whole cents.</summary>
public static class Money
{
    private static readonly CultureInfo C = CultureInfo.InvariantCulture;
    /// <summary>$1,249.99, or $1,250 when there are no cents.</summary>
    public static string Text(long cents) => (cents < 0 ? "−$" : "$") + (Math.Abs(cents) % 100 == 0 ? (Math.Abs(cents) / 100).ToString("N0", C) : (Math.Abs(cents) / 100m).ToString("N2", C));
    public static string Full(long cents) => (cents < 0 ? "−$" : "$") + (Math.Abs(cents) / 100m).ToString("N2", C);
    /// <summary>Rounded to whole dollars.</summary>
    public static string Round(long cents) => (cents <= -50 ? "−$" : "$") + ((Math.Abs(cents) + 50) / 100).ToString("N0", C);
    public static string Signed(long cents) => (cents > 0 ? "+" : "") + Text(cents);

    /// <summary>Reads what a player typed: 249, 249.9, 1,249.99 or $249. Null when it is not an amount.</summary>
    public static long? Parse(string s)
    {
        s = s.Trim().TrimStart('$').Replace(",", "").Replace(" ", "");
        return decimal.TryParse(s, NumberStyles.AllowDecimalPoint, C, out var d) && d is >= 0 and < 100_000_000 ? (long)Math.Round(d * 100, MidpointRounding.AwayFromZero) : null;
    }
}
