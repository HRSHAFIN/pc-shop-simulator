namespace PCShop.Sim;

/// <summary>Repeatable random numbers (PCG32). The same seed gives the same shop on every machine, and the state is saved with the game.</summary>
public sealed class SeededRandom
{
    private const ulong Multiplier = 6364136223846793005UL;
    private readonly ulong _increment;

    public ulong State { get; private set; }
    public ulong Stream => _increment >> 1;

    public SeededRandom(ulong seed, ulong stream)
    {
        _increment = (stream << 1) | 1UL;
        State = 0;
        NextUInt();
        State = unchecked(State + seed);
        NextUInt();
    }

    private SeededRandom(ulong state, ulong stream, bool _)
    {
        _increment = (stream << 1) | 1UL;
        State = state;
    }

    public static SeededRandom Restore(ulong state, ulong stream) => new(state, stream, true);

    public uint NextUInt()
    {
        unchecked
        {
            ulong old = State;
            State = old * Multiplier + _increment;
            uint x = (uint)(((old >> 18) ^ old) >> 27);
            int r = (int)(old >> 59);
            return (x >> r) | (x << (-r & 31));
        }
    }

    /// <summary>A whole number from min up to, but not including, max. Every value is equally likely.</summary>
    public int Range(int min, int max)
    {
        if (max <= min) throw new ArgumentOutOfRangeException(nameof(max), "max must be greater than min");
        uint span = (uint)((long)max - min);
        uint threshold = unchecked((uint)-(int)span) % span;
        uint roll;
        do roll = NextUInt(); while (roll < threshold);
        return (int)(min + (long)(roll % span));
    }

    /// <summary>A fraction from 0 up to, but not including, 1.</summary>
    public double NextDouble() => NextUInt() / 4294967296.0;

    public double Between(double min, double max) => min + (max - min) * NextDouble();

    public bool Chance(double probability) => NextDouble() < probability;

    public T Pick<T>(IReadOnlyList<T> items) => items[Range(0, items.Count)];

    /// <summary>Picks an index in proportion to its weight. Returns -1 when every weight is zero.</summary>
    public int PickWeighted(ReadOnlySpan<double> weights)
    {
        double total = 0;
        foreach (double w in weights) total += Math.Max(0, w);
        if (total <= 0) return -1;
        double roll = NextDouble() * total;
        int last = -1;
        for (int i = 0; i < weights.Length; i++)
        {
            if (weights[i] <= 0) continue;
            last = i;
            roll -= weights[i];
            if (roll < 0) return i;
        }
        return last;
    }
}
