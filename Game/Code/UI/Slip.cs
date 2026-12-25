using Godot;
using PCShop.Sim;

namespace PCShop.UI;

/// <summary>What the small printer on the counter puts on paper: a receipt or a service invoice. The shop shows it as a strip of paper, a dialog shows it larger.</summary>
public partial class Slip : Control
{
    /// <summary>Size of the paper in pixels at normal scale. The end of a long strip stays blank.</summary>
    public const int Wide = 288, Tall = 700;
    private const int Edge = 15, Items = 9;
    private enum Row { Name, Middle, Pair, Strong, Total, Rule, Bars, Gap }
    private readonly List<(Row Kind, string Left, string Right)> _rows = [];
    private readonly float _k;
    private int _number;
    private bool _torn;
    private static readonly Color Paper = new("f2f0e8"), Ink = new("2b2833");

    private Slip(float k) { _k = k; MouseFilter = MouseFilterEnum.Ignore; }
    private static int High(Row r) => r switch { Row.Name => 36, Row.Total => 36, Row.Rule => 13, Row.Bars => 48, Row.Gap => 9, _ => 21 };
    /// <summary>How long the printed part is, in pixels at normal scale.</summary>
    public int Used => Math.Min(Tall, 2 * Edge + _rows.Sum(r => High(r.Kind)));

    /// <summary>All that is printed on it, for checks.</summary>
    public IEnumerable<string> Words => _rows.SelectMany(r => new[] { r.Left, r.Right });

    private void Add(Row kind, string left = "", string right = "") => _rows.Add((kind, left, right));
    private void Sum(string name, Taka amount) => Add(Row.Pair, name, Money.Text(amount));

    private static Slip Head(World w, string what, int number, string who, float k)
    {
        var s = new Slip(k) { _number = number };
        s.Add(Row.Name, w.S.ShopName);
        s.Add(Row.Middle, T("slip.computers-parts-and-repairs"));
        s.Add(Row.Gap);
        s.Add(Row.Pair, DayText(w.S.Day), w.ClockText);
        s.Add(Row.Pair, what, T("slip.no", number));
        if (who != "") s.Add(Row.Pair, T("common.customer"), who);
        s.Add(Row.Rule);
        return s;
    }

    private Slip End(World w, Taka taxed, string words)
    {
        Add(Row.Pair, T("slip.incl-sales-tax", w.S.TaxPercent), Money.Text(w.TaxIn(taxed)));
        Add(Row.Gap);
        Add(Row.Middle, words);
        Add(Row.Bars);
        CustomMinimumSize = new Vector2(Wide, Used) * _k;
        return this;
    }

    /// <summary>For a dialog: only as long as the text, with a torn edge.</summary>
    public Slip Torn() { _torn = true; SizeFlagsHorizontal = SizeFlags.ShrinkBegin; SizeFlagsVertical = SizeFlags.ShrinkBegin; return this; }

    private void List(List<(string Name, Taka Amount)> goods)
    {
        int show = goods.Count > Items ? Items - 1 : goods.Count;
        foreach (var (name, amount) in goods.Take(show)) Sum(name, amount);
        if (goods.Count > show) Sum(T("slip.more-items", goods.Count - show), goods.Skip(show).Sum(g => g.Amount));
    }

    private static string Times(int n, string name) => n > 1 ? $"{n} × {name}" : name;

    /// <summary>The receipt for what lies on a till, paid.</summary>
    public static Slip Of(World w, Till t, Customer c, float k = 1)
    {
        var s = Head(w, T("slip.receipt"), w.Counted("sales") + 1, "", k);
        var units = t.Units.Where(w.HasUnit).Select(w.U).ToList();
        s.List([.. units.GroupBy(u => (u.Product, u.Condition)).Select(g => (Times(g.Count(), w.Data.P(g.Key.Product).Name + (g.Key.Condition == Condition.New ? "" : " (" + SpecText.State(g.Key.Condition) + ")")), g.Sum(w.PriceFor)))]);
        var full = units.Sum(w.PriceFor);
        if (full > t.Due) s.Sum(T("slip.discount"), t.Due - full);
        s.Add(Row.Rule);
        s.Add(Row.Total, T("slip.total"), Money.Text(t.Due));
        if (t.Card) s.Sum(World.ByPhone(c) ? T("slip.paid-by-phone") : T("slip.paid-by-card"), t.Due);
        else { s.Sum(T("common.cash"), t.Tendered); if (t.Tendered > t.Due) s.Sum(T("slip.change"), t.Tendered - t.Due); }
        return s.End(w, t.Due, T("slip.thank-you-for-your-visit"));
    }

    /// <summary>The service invoice for a finished job.</summary>
    public static Slip Of(World w, PcJob job, bool paid, float k = 1)
    {
        var s = Head(w, T("slip.service-invoice"), job.Id, job.Customer, k);
        Taka price = w.JobPrice(job), sum = job.Labour + job.Parts;
        s.Add(Row.Strong, job.Title.ToString());
        s.Sum(job.Kind == "build" ? T("slip.building-and-testing") : T("slip.work"), job.Labour);
        if (job.Parts > Taka.Zero) s.Sum(T("slip.parts"), job.Parts);
        if (price < sum) s.Sum(w.S.Day > job.DueDay ? T("slip.reduction-it-took-too-long") : T("slip.reduction-agreed-limit"), price - sum);
        if (job.Deposit > Taka.Zero) s.Sum(T("slip.deposit-already-paid"), -job.Deposit);
        s.Add(Row.Rule);
        s.Add(Row.Total, paid ? T("slip.paid") : T("slip.to-pay"), Money.Text(price - job.Deposit));
        return s.End(w, price, T("slip.thank-you-for-your-trust"));
    }

    /// <summary>The receipt for an online order that is collected in the shop.</summary>
    public static Slip Of(World w, WebOrder o, float k = 1)
    {
        var s = Head(w, T("slip.online-order"), o.Id, o.Name, k);
        s.List([.. o.Lines.Select(l => (Times(l.Qty, w.Data.P(l.Product).Name), l.Cost * l.Qty))]);
        s.Add(Row.Rule);
        s.Add(Row.Total, T("slip.paid"), Money.Text(o.Lines.Sum(l => l.Cost * l.Qty)));
        return s.End(w, o.Lines.Sum(l => l.Cost * l.Qty), T("slip.thank-you-for-your-order"));
    }

    /// <summary>The invoice for a company order.</summary>
    public static Slip Of(World w, Contract q, float k = 1)
    {
        var s = Head(w, T("slip.invoice"), q.Id, q.Company, k);
        s.List([.. q.Lines.Select(l => (Times(l.Qty, w.Data.P(l.Product).Name), l.Cost * l.Qty))]);
        s.Add(Row.Rule);
        s.Add(Row.Total, T("slip.total"), Money.Text(q.Price));
        return s.End(w, q.Price, T("slip.thank-you-for-your-order"));
    }

    /// <summary>What was just handed over at a counter, or null when nothing gets a receipt.</summary>
    public static Slip? For(World w, Customer c) => c.Visit switch
    {
        "order" => w.ContractById(c.OrderId) is { } q ? Of(w, q) : null,
        "pickup" => w.WebById(c.OrderId) is { } o ? Of(w, o) : null,
        "collect" => w.JobById(c.JobId) is { } job ? Of(w, job, true) : null,
        _ => null,
    };

    public override void _Draw()
    {
        // Torn off at the lower end when it is shown on its own.
        const int teeth = 36;
        float low = Size.Y, step = Size.X / teeth, cut = _torn ? step * 0.7f : 0;
        var edge = new List<Vector2> { new(0, 0), new(Size.X, 0) };
        for (int i = teeth; i >= 0; i--) { edge.Add(new Vector2(i * step, low - cut)); if (i > 0) edge.Add(new Vector2((i - 0.5f) * step, low)); }
        DrawColoredPolygon([.. edge], Paper);
        float y = Edge * _k, left = Edge * _k, wide = (Wide - 2 * Edge) * _k;
        foreach (var (kind, a, b) in _rows)
        {
            float high = High(kind) * _k;
            void Write(string text, Font f, float size, HorizontalAlignment to)
            {
                int px = (int)MathF.Round(size * _k);
                DrawString(f, new Vector2(left, y + high / 2 + px * 0.36f), text, to, wide, px, Ink);
            }
            switch (kind)
            {
                case Row.Name: Write(Fonts.Fit(Fonts.Bold, a, (int)(29 * _k), wide), Fonts.Bold, 29, HorizontalAlignment.Center); break;
                case Row.Middle: Write(a, Fonts.Medium, 16, HorizontalAlignment.Center); break;
                case Row.Strong: Write(Fonts.Fit(Fonts.Bold, a, (int)(17 * _k), wide), Fonts.Bold, 17, HorizontalAlignment.Left); break;
                case Row.Total: Write(a, Fonts.Bold, 25, HorizontalAlignment.Left); Write(b, Fonts.Bold, 25, HorizontalAlignment.Right); break;
                case Row.Pair:
                    int px = (int)MathF.Round(16 * _k);
                    float room = Fonts.Medium.GetStringSize(b, HorizontalAlignment.Left, -1, px).X;
                    Write(Fonts.Fit(Fonts.Medium, a, px, wide - room - 9 * _k), Fonts.Medium, 16, HorizontalAlignment.Left);
                    Write(b, Fonts.Medium, 16, HorizontalAlignment.Right);
                    break;
                case Row.Rule: DrawDashedLine(new Vector2(left, y + high / 2), new Vector2(left + wide, y + high / 2), Ink, 1.4f * _k, 5 * _k); break;
                case Row.Bars:
                    // A made-up bar code: bars and gaps of one to three units, always the same for the same number.
                    float unit = 1.9f * _k, x = left + wide * 0.13f, end = left + wide * 0.87f;
                    uint code = (uint)_number * 2654435761u ^ 0x5bd1e995u;
                    for (int i = 0; x < end; i++)
                    {
                        code ^= code << 13; code ^= code >> 17; code ^= code << 5;
                        float bar = (1 + code % 3) * unit;
                        if (i % 2 == 0) DrawRect(new Rect2(x, y + 10 * _k, Math.Min(bar, end - x), high - 12 * _k), Ink);
                        x += bar;
                    }
                    break;
            }
            y += high;
        }
    }
}
