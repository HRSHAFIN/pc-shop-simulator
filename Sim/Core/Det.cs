namespace PCShop.Sim;

/// <summary>Maths that gives exactly the same bits on every computer. The system versions of these functions may differ, which would break co-op.</summary>
public static class Det
{
    private const double Ln2 = 0.693147180559945309417;

    public static double Exp(double x)
    {
        if (x < -700) return 0;
        if (x > 700) x = 700;
        double k = Math.Floor(x / Ln2 + 0.5), r = x - k * Ln2, term = 1, sum = 1;
        for (int i = 1; i <= 14; i++) { term *= r / i; sum += term; }
        return sum * BitConverter.Int64BitsToDouble(((long)k + 1023) << 52);
    }

    public static double Ln(double x)
    {
        if (!(x > 0)) throw new ArgumentOutOfRangeException(nameof(x), "Logarithm needs a positive number");
        long bits = BitConverter.DoubleToInt64Bits(x);
        int e = (int)((bits >> 52) & 0x7FF) - 1023;
        double m = BitConverter.Int64BitsToDouble((bits & 0xFFFFFFFFFFFFFL) | 0x3FF0000000000000L);
        if (m > 1.4142135623730951) { m /= 2; e++; }
        double t = (m - 1) / (m + 1), t2 = t * t, term = t, sum = 0;
        for (int i = 1; i <= 25; i += 2) { sum += term / i; term *= t2; }
        return 2 * sum + e * Ln2;
    }

    public static double Pow(double a, double b) => a <= 0 ? 0 : Exp(b * Ln(a));

    public static double Clamp01(double v) => v < 0 ? 0 : v > 1 ? 1 : v;

    /// <summary>Rounds a price the way shops do: 4.99, 12.99, 549, 1499.</summary>
    public static long ShopPrice(double cents)
    {
        if (cents < 2000) return Math.Max(99, (long)Math.Round(cents / 100) * 100 - 1);
        if (cents < 10000) return (long)Math.Round(cents / 100) * 100 - 1;
        if (cents < 50000) return (long)Math.Round(cents / 500) * 500 - 100;
        return (long)Math.Round(cents / 1000) * 1000 - 100;
    }

    /// <summary>Money for people to read: $1,249 or $4.99.</summary>
    public static string Money(long cents)
    {
        string sign = cents < 0 ? "-" : "";
        long a = Math.Abs(cents);
        string whole = (a / 100).ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
        return a % 100 == 0 ? $"{sign}${whole}" : $"{sign}${whole}.{a % 100:00}";
    }
}
