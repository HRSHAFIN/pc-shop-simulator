using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PCShop.Sim;

/// <summary>An amount of money in whole Taka. The only type for money, so the compiler finds every place that handles it. How it is written for people is decided in <see cref="Write"/> and nowhere else.</summary>
[JsonConverter(typeof(TakaJson))]
public readonly record struct Taka(long N) : IComparable<Taka>
{
    public static readonly Taka Zero = default;
    public const char Sign = '৳';

    /// <summary>The nearest whole Taka.</summary>
    public static Taka Of(double n) => new((long)Math.Round(n));

    public static Taka operator +(Taka a, Taka b) => new(a.N + b.N);
    public static Taka operator -(Taka a, Taka b) => new(a.N - b.N);
    public static Taka operator -(Taka a) => new(-a.N);
    public static Taka operator *(Taka a, int times) => new(a.N * times);
    /// <summary>A share of an amount, rounded to whole Taka.</summary>
    public static Taka operator *(Taka a, double share) => Of(a.N * share);
    public static Taka operator /(Taka a, int parts) => new(a.N / parts);
    /// <summary>How large one amount is compared with another.</summary>
    public static double operator /(Taka a, Taka b) => (double)a.N / b.N;
    public static bool operator <(Taka a, Taka b) => a.N < b.N;
    public static bool operator >(Taka a, Taka b) => a.N > b.N;
    public static bool operator <=(Taka a, Taka b) => a.N <= b.N;
    public static bool operator >=(Taka a, Taka b) => a.N >= b.N;
    public int CompareTo(Taka o) => N.CompareTo(o.N);

    public static Taka Min(Taka a, Taka b) => a.N < b.N ? a : b;
    public static Taka Max(Taka a, Taka b) => a.N > b.N ? a : b;
    public Taka Size => new(Math.Abs(N));

    /// <summary>The nearest multiple of a step.</summary>
    public Taka To(long step) => new((long)Math.Round((double)N / step) * step);
    /// <summary>The next lower multiple of a step.</summary>
    public Taka Down(long step) => new(N / step * step);

    /// <summary>Rounds an amount the way shops in Bangladesh do: 350, 1,250, 12,500, 1,05,000.</summary>
    public Taka Shop() => Max(new(10), To(Step));
    /// <summary>The smallest amount by which a price of this size is changed.</summary>
    public long Step => N < 2_000 ? 10 : N < 10_000 ? 50 : N < 50_000 ? 100 : 500;

    /// <summary>The one place where money becomes text: ৳১,০০,০০০ or ৳1,00,000. The last three digits stay together, the others go in pairs (lakh and crore).</summary>
    public string Write(bool bengali = true)
    {
        string d = Math.Abs(N).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var t = new StringBuilder(d.Length + 8);
        if (N < 0) t.Append('−');
        t.Append(Sign);
        for (int i = 0; i < d.Length; i++)
        {
            int left = d.Length - i;
            if (i > 0 && (left == 3 || left > 3 && left % 2 == 1)) t.Append(',');
            t.Append(bengali ? (char)('০' + (d[i] - '0')) : d[i]);
        }
        return t.ToString();
    }

    /// <summary>Reads what a person typed: 1500, 1,500, ৳১,৫০০. Null when it is not an amount.</summary>
    public static Taka? Read(string s)
    {
        long n = 0; int digits = 0;
        foreach (char c in s.Trim().TrimStart(Sign))
        {
            if (c is ',' or ' ' or '\u00a0') continue;
            int d = c is >= '0' and <= '9' ? c - '0' : c is >= '০' and <= '৯' ? c - '০' : -1;
            if (d < 0 || ++digits > 10) return null;
            n = n * 10 + d;
        }
        return digits == 0 ? null : new Taka(n);
    }

    public override string ToString() => Write(false);
}

public static class TakaSums
{
    public static Taka Sum(this IEnumerable<Taka> all) { long n = 0; foreach (var t in all) n += t.N; return new(n); }
    public static Taka Sum<T>(this IEnumerable<T> all, Func<T, Taka> of) { long n = 0; foreach (var t in all) n += of(t).N; return new(n); }
}

/// <summary>In files an amount is a plain number.</summary>
public sealed class TakaJson : JsonConverter<Taka>
{
    public override Taka Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o) => new(r.GetInt64());
    public override void Write(Utf8JsonWriter w, Taka v, JsonSerializerOptions o) => w.WriteNumberValue(v.N);
}
