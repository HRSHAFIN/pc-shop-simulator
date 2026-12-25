using PCShop.Sim;


namespace Shop.Tests;

public class SeededRandomTests
{
    [Fact]
    public void Matches_the_published_pcg32_reference_sequence()
    {
        var r = new SeededRandom(42, 54);
        uint[] expected = [0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e];
        Assert.Equal(expected, expected.Select(_ => r.NextUInt()).ToArray());
    }

    [Fact]
    public void Restored_generator_continues_the_sequence()
    {
        var a = new SeededRandom(7, 3);
        for (int i = 0; i < 100; i++) a.NextUInt();
        var b = SeededRandom.Restore(a.State, a.Stream);
        for (int i = 0; i < 100; i++) Assert.Equal(a.NextUInt(), b.NextUInt());
    }

    [Fact]
    public void Range_is_even_and_in_bounds()
    {
        var r = new SeededRandom(1, 1); var counts = new int[6];
        for (int i = 0; i < 60_000; i++) counts[r.Range(-2, 4) + 2]++;
        Assert.All(counts, c => Assert.InRange(c, 9_500, 10_500));
    }

    [Fact]
    public void Range_covers_the_full_int_span()
    {
        var r = new SeededRandom(1, 1); bool low = false, high = false;
        for (int i = 0; i < 1000; i++) { int v = r.Range(int.MinValue, int.MaxValue); low |= v < 0; high |= v > 0; }
        Assert.True(low && high);
        Assert.Throws<ArgumentOutOfRangeException>(() => r.Range(3, 3));
    }
}
