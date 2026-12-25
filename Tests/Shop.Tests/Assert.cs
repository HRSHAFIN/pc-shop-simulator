using PCShop.Sim;

namespace Shop.Tests;

/// <summary>The usual checks, and the same for messages of the game: they are compared as people read them, in English.</summary>
public class Assert : Xunit.Assert
{
    public static void Contains(string part, Msg? text) => Contains(part, text?.ToString() ?? "(nothing)", StringComparison.Ordinal);
    public static void DoesNotContain(string part, Msg? text) => DoesNotContain(part, text?.ToString() ?? "", StringComparison.Ordinal);
    public static void Equal(string expected, Msg? text) => Equal(expected, text?.ToString() ?? "(nothing)", ignoreCase: false);
}
