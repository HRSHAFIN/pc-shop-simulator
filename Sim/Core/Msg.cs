using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PCShop.Sim;

/// <summary>One value inside a message: a number, an amount, a name or another message.</summary>
public readonly struct Arg
{
    internal readonly string Raw;
    private Arg(string raw) => Raw = raw;
    public static implicit operator Arg(int n) => new("i" + n.ToString(CultureInfo.InvariantCulture));
    public static implicit operator Arg(long n) => new("i" + n.ToString(CultureInfo.InvariantCulture));
    public static implicit operator Arg(double n) => new("d" + n.ToString("R", CultureInfo.InvariantCulture));
    public static implicit operator Arg(float n) => new("d" + ((double)n).ToString("R", CultureInfo.InvariantCulture));
    public static implicit operator Arg(Taka t) => new("t" + t.N.ToString(CultureInfo.InvariantCulture));
    public static implicit operator Arg(string s) => new("s" + s);
    public static implicit operator Arg(Msg m) => new("s" + m.Raw);
}

/// <summary>Something to read, as an id and values instead of words. The rules only pass these around; every computer turns them into its own language with <see cref="Lang"/>.
/// Plain text such as a name is allowed, too, and stays as it is. Messages can be joined and put into each other.</summary>
[JsonConverter(typeof(MsgJson))]
public readonly struct Msg(string? raw) : IEquatable<Msg>
{
    internal const char Open = '\u0001', Next = '\u0002', Close = '\u0003';
    private readonly string? _raw = raw;
    /// <summary>The form in which it is stored and sent.</summary>
    public string Raw => _raw ?? "";
    public bool Empty => string.IsNullOrEmpty(_raw);

    /// <summary>A message with an id from the language tables and the values that belong into it.</summary>
    public static Msg T(string id, params ReadOnlySpan<Arg> args)
    {
        if (args.Length == 0) return new($"{Open}{id}{Close}");
        var t = new StringBuilder(id.Length + 16 * args.Length).Append(Open).Append(id);
        foreach (var a in args) t.Append(Next).Append(a.Raw ?? "s");
        return new(t.Append(Close).ToString());
    }

    /// <summary>Text that is the same in every language, such as a name. Not a conversion that happens by itself: "no message" must never turn into an empty one.</summary>
    public static Msg Plain(string? text) => new(text);
    public static Msg operator +(Msg a, Msg b) => new(a.Raw + b.Raw);
    public static bool operator ==(Msg a, Msg b) => a.Raw == b.Raw;
    public static bool operator !=(Msg a, Msg b) => a.Raw != b.Raw;
    public bool Equals(Msg o) => Raw == o.Raw;
    public override bool Equals(object? o) => o is Msg m && Raw == m.Raw;
    public override int GetHashCode() => Raw.GetHashCode();

    /// <summary>The id of the first message in it, or "".</summary>
    public string Id { get { string r = Raw; if (r.Length == 0 || r[0] != Open) return ""; int e = r.AsSpan(1).IndexOfAny(Next, Close); return e < 0 ? "" : r.Substring(1, e); } }
    /// <summary>Whether it is this message, or one of a group when the name ends with a point: "busy." is every kind of being busy.</summary>
    public bool Is(string id) => id.EndsWith('.') ? Id.StartsWith(id, StringComparison.Ordinal) : Id == id;

    /// <summary>In the language of this computer.</summary>
    public override string ToString() => Lang.Current.Show(this);

    public static Msg Join(string between, IEnumerable<Msg> all) => new(string.Join(between, all.Select(m => m.Raw)));
}

public sealed class MsgJson : JsonConverter<Msg>
{
    public override Msg Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o) => new(r.GetString());
    public override void Write(Utf8JsonWriter w, Msg v, JsonSerializerOptions o) => w.WriteStringValue(v.Raw);
}

/// <summary>One language: every text of the game by its id. In a text {0} is the first value, {0:0.0} a number with a format, {1|item|items} one word or another depending on a number, and {0^} starts with a capital letter.</summary>
public sealed class Lang
{
    private readonly Dictionary<string, string> _texts;
    /// <summary>Where to look when a text has not been translated yet.</summary>
    private readonly Lang? _spare;
    public string Code { get; }
    public string Name => _texts.GetValueOrDefault("language.name", Code);
    /// <summary>Whether amounts are written with Bengali digits. Each player chooses this for themselves.</summary>
    public static bool BengaliDigits { get; set; } = true;
    /// <summary>The language of this computer.</summary>
    public static Lang Current { get; set; } = new("", [], null);

    private Lang(string code, Dictionary<string, string> texts, Lang? spare) { Code = code; _texts = texts; _spare = spare; }

    /// <summary>Reads a language table: groups of texts, in which the names of the groups and of the text form the id.</summary>
    public static Lang Load(string code, string json, Lang? spare = null)
    {
        var all = new Dictionary<string, string>(StringComparer.Ordinal);
        void Add(string at, JsonElement e)
        {
            foreach (var p in e.EnumerateObject())
                if (p.Value.ValueKind == JsonValueKind.Object) Add(at + p.Name + ".", p.Value);
                else if (!all.TryAdd(at + p.Name, p.Value.GetString() ?? "")) throw new InvalidDataException($"The text {at}{p.Name} appears twice in {code}");
        }
        using var d = JsonDocument.Parse(json);
        Add("", d.RootElement);
        return new(code, all, spare);
    }

    /// <summary>Adds a text that stands in another table. A text from the language file has precedence.</summary>
    public void Add(string id, string text) => _texts.TryAdd(id, text);
    public IEnumerable<string> Ids => _texts.Keys;
    public bool Has(string id) => _texts.ContainsKey(id);
    /// <summary>The text as it stands in the table.</summary>
    public string Pattern(string id) => _texts.TryGetValue(id, out var t) ? t : _spare?.Pattern(id) ?? $"[{id}]";
    public string Money(Taka t) => t.Write(BengaliDigits);

    public string Get(string id, params ReadOnlySpan<Arg> args)
    {
        string p = Pattern(id);
        if (args.Length == 0 && !p.Contains('{')) return p;
        var raw = new string[args.Length];
        // A value can be a message itself, such as the name of a weekday.
        for (int i = 0; i < raw.Length; i++) raw[i] = args[i].Raw is not { } r ? "s" : r.IndexOf(Msg.Open) < 0 ? r : "s" + Show(new Msg(r[1..]));
        return Fill(p, raw);
    }

    public string Show(Msg m)
    {
        string r = m.Raw;
        if (r.IndexOf(Msg.Open) < 0) return r;
        int at = 0;
        return Read(r, ref at);
    }

    // Reads plain text and messages until the end or until a value or a message ends.
    private string Read(string r, ref int at)
    {
        var t = new StringBuilder();
        while (at < r.Length && r[at] is not (Msg.Next or Msg.Close))
        {
            if (r[at] != Msg.Open) { t.Append(r[at++]); continue; }
            int from = ++at;
            while (at < r.Length && r[at] is not (Msg.Next or Msg.Close)) at++;
            string id = r[from..at];
            var args = new List<string>();
            while (at < r.Length && r[at] == Msg.Next)
            {
                at++;
                char kind = at < r.Length ? r[at++] : 's';
                args.Add(kind + Read(r, ref at));
            }
            if (at < r.Length) at++;
            t.Append(Fill(Pattern(id), args));
        }
        return t.ToString();
    }

    private string Fill(string p, IReadOnlyList<string> args)
    {
        if (!p.Contains('{')) return p;
        var t = new StringBuilder(p.Length + 24);
        for (int i = 0; i < p.Length; i++)
        {
            int end;
            if (p[i] != '{' || (end = p.IndexOf('}', i)) < 0) { t.Append(p[i]); continue; }
            var inside = p.AsSpan(i + 1, end - i - 1);
            int digits = 0;
            while (digits < inside.Length && char.IsAsciiDigit(inside[digits])) digits++;
            if (digits == 0 || !int.TryParse(inside[..digits], out int n) || n >= args.Count) { t.Append(p, i, end - i + 1); i = end; continue; }
            t.Append(Value(args[n], inside[digits..].ToString()));
            i = end;
        }
        return t.ToString();
    }

    private string Value(string arg, string how)
    {
        string v = arg[1..];
        if (how.StartsWith('|'))
        {
            string[] words = how[1..].Split('|');
            bool one = double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out double k) && k == 1;
            return words[one || words.Length == 1 ? 0 : 1];
        }
        switch (arg[0])
        {
            case 't': v = Money(new Taka(long.Parse(v, CultureInfo.InvariantCulture))); break;
            case 'i': if (how.StartsWith(':')) v = long.Parse(v, CultureInfo.InvariantCulture).ToString(how[1..], CultureInfo.InvariantCulture); break;
            case 'd': v = double.Parse(v, CultureInfo.InvariantCulture).ToString(how.StartsWith(':') ? how[1..] : "0.##", CultureInfo.InvariantCulture); break;
        }
        return how == "^" && v.Length > 0 ? char.ToUpperInvariant(v[0]) + v[1..] : v;
    }
}
