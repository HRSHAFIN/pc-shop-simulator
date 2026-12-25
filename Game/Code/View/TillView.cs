using Godot;
using PCShop.Sim;
using PCShop.UI;

namespace PCShop.View;

/// <summary>What happens on a till counter: the goods laid out for scanning, the bag, the cash drawer and the till's own screen.</summary>
public partial class TillView : Node3D
{
    private const float Top = 1.024f, Limit = 0.36f;
    private static readonly Vector3 BagAt = new(-0.62f, Top, 0.10f);
    /// <summary>Goods still to be scanned, in the counter's own space.</summary>
    public readonly Dictionary<int, (Transform3D At, Vector3 Size)> Items = [];
    private readonly BoxCloud _boxes = new();
    private Node3D _bag = null!, _tray = null!;
    private LiveScreen _screen = null!, _reader = null!;
    public readonly SlipPrinter Printer = new() { Position = new Vector3(-0.38f, 1.02f, -0.15f) };
    private string _now = "", _shown = "", _asked = "";
    private float _open;
    private bool _wantOpen;
    private MeshInstance3D? _eye;
    private Decal? _beams;
    private float _flash;

    public override void _Ready()
    {
        AddChild(_boxes);
        _bag = Models.Spawn(this, "Props/PaperBag", BagAt, 90);
        _bag.Position += new Vector3(0, -Models.Get("Props/PaperBag").GetAabb().Position.Y, 0);
        _bag.Visible = false;
        _tray = Models.Spawn(this, "Furniture/CashTray", new Vector3(0.52f, 0.875f, -0.13f));
        AddChild(Printer);
        AddChild(_reader = LiveScreen.Create(Models.Get("Furniture/CardScreen"), new Vector2I(240, 168)));
        _reader.Transform = new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(-76)).Scaled(Vector3.One * 0.84f), new Vector3(0.36f, 1.02f + 0.0563f, 0.22f - 0.018f));
        AddChild(_screen = LiveScreen.Create(Models.Get("Furniture/TillScreen"), new Vector2I(690, 430)));
        var tilt = new Basis(Vector3.Right, Mathf.DegToRad(16));
        _screen.Transform = new Transform3D(tilt * new Basis(Vector3.Up, Mathf.Pi), new Vector3(0.52f, Top - 0.004f + 0.255f, -0.02f) + tilt * new Vector3(0, 0, -0.0108f));
    }

    /// <summary>Paid: the receipt comes out of the printer and goes to the customer.</summary>
    public void Paid(Sim.World w, Till t) { if (w.CustomerById(t.Customer) is { } c) Printer.Print(Slip.Of(w, t, c), Slipped, t.Card ? 0.18f : 0); }
    /// <summary>Where the customer's left hand waits for the receipt.</summary>
    private static readonly Vector3 Slipped = new(-0.15f, 1.14f, 0.36f);

    /// <summary>Banknotes go from the customer into the drawer, or back as change.</summary>
    public void Notes(bool taken, Taka amount)
    {
        if (Banknote.Of(amount) is not { } n) return;
        Vector3 hand = new(0.16f, 1.17f, 0.30f), drawer = new(0.50f, 0.94f, -0.40f);
        AddChild(n);
        void Go(float p) { float e = p * p * (3 - 2 * p); n.Position = (taken ? hand : drawer).Lerp(taken ? drawer : hand, e) + new Vector3(0, 0.05f * MathF.Sin(MathF.PI * e), 0); n.Rotation = new Vector3(0, 1.3f - 0.9f * (taken ? e : 1 - e), 0); }
        Go(0);
        var t = CreateTween();
        t.TweenMethod(Callable.From<float>(Go), 0f, 1f, 0.36f).SetDelay(taken ? 0 : 0.12f);
        t.TweenCallback(Callable.From(n.QueueFree));
    }

    /// <summary>The counter scanner: it watches the goods and draws its light lines over them.</summary>
    private void Better()
    {
        if (GetParent() is FurnitureView { Scanner: { } old }) old.Visible = false;
        _eye = Models.Spawn(this, "Furniture/TableScanner", new Vector3(0.24f, 1.02f, -0.19f), -41);
        AddChild(_beams = new Decal { Position = new Vector3(-0.045f, Top + 0.22f, 0.14f), Size = new Vector3(0.42f, 0.50f, 0.34f), TextureEmission = Lines(), TextureAlbedo = Lines(), AlbedoMix = 0, Modulate = new Color(1f, 0.10f, 0.06f), EmissionEnergy = 1.6f, UpperFade = 0.0001f, LowerFade = 0.0001f, NormalFade = 0.15f, Visible = false });
    }

    /// <summary>One item was read: the lines light up.</summary>
    public void Flash() => _flash = 1;

    private static ImageTexture? _lines;
    private static ImageTexture Lines()
    {
        if (_lines != null) return _lines;
        const int n = 256;
        var img = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1, r = MathF.Sqrt(u * u + v * v), a = 0;
                for (int k = 0; k < 5; k++) { float t = Mathf.DegToRad(36 * k + 10), d = Math.Abs(u * MathF.Sin(t) - v * MathF.Cos(t)) * n / 2; a = Math.Max(a, Math.Clamp(1.9f - d, 0, 1)); }
                a *= Math.Clamp((0.96f - r) * 5, 0, 1);
                img.SetPixel(x, y, new Color(a, a, a, a));
            }
        img.GenerateMipmaps();
        return _lines = ImageTexture.CreateFromImage(img);
    }

    private static bool Big(ProductDef p) => Math.Max(p.W, Math.Max(p.H, p.D)) > Limit;

    /// <summary>Boxes lie on their back with the picture up, readable for the person at the till.</summary>
    private static (Basis Turn, float Wide, float High, float Deep) Lay(ProductDef p)
    {
        var half = new Basis(Vector3.Up, Mathf.Pi);
        return p.D <= p.H * 1.15f ? (half * new Basis(Vector3.Right, -Mathf.Pi / 2), p.W, p.D, p.H) : (half, p.W, p.H, p.D);
    }

    public void Sync(Sim.World w, Till t)
    {
        string now = $"{t.Customer}|{string.Join(",", t.Units)}|{t.Scanned.Count}|{t.Step}|{string.Join(",", t.Units.Where(FurnitureView.Hidden.Contains))}";
        _wantOpen = t.Step == TillStep.Change || t.Step == TillStep.Done && !t.Card;
        if (_eye == null && w.HasTool("scanner")) Better();
        if (_beams != null) _beams.Visible = t.Step == TillStep.Scan && t.Units.Count > t.Scanned.Count && !w.S.PowerOut;
        if (now == _now) return;
        _now = now;
        Items.Clear();
        var list = new List<BoxItem>();
        float left = Top, right = Top, done = Top;
        foreach (int id in t.Units.Where(w.HasUnit))
        {
            var p = w.Data.P(w.U(id).Product);
            var (turn, wide, high, deep) = Lay(p);
            if (t.Scanned.Contains(id))
            {
                if (!Big(p)) continue;
                if (!FurnitureView.Hidden.Contains(id)) list.Add(BoxItem.Of(w, id, new Transform3D(turn, new Vector3(-0.80f, done + high / 2, 0.02f))));
                done += high;
                continue;
            }
            Vector3 at;
            if (wide > 0.24f) { float y = Math.Max(left, right); at = new Vector3(-0.04f, y + high / 2, 0.14f); left = right = y + high; }
            else if (left <= right) { at = new Vector3(-0.17f, left + high / 2, 0.14f); left += high; }
            else { at = new Vector3(0.08f, right + high / 2, 0.14f); right += high; }
            var place = new Transform3D(new Basis(Vector3.Up, (id * 37 % 13 - 6) * 0.02f) * turn, at);
            Items[id] = (place, new Vector3(p.W, p.H, p.D));
            if (!FurnitureView.Hidden.Contains(id)) list.Add(BoxItem.Of(w, id, place));
        }
        _boxes.Set(list);
        _bag.Visible = t.Customer != 0 && t.Units.Any(u => w.HasUnit(u) && !Big(w.Data.P(w.U(u).Product)));
        ShowScreen(w, t);
        ShowReader(w, t);
    }

    /// <summary>The small screen of the card reader, which faces the customer.</summary>
    private void ShowReader(Sim.World w, Till t)
    {
        bool card = t.Card && t.Customer != 0, pay = card && t.Step == TillStep.Pay, done = card && t.Step == TillStep.Done;
        string now = pay ? "pay" + t.Due : done ? "done" : "";
        if (now == _asked) return;
        _asked = now;
        var back = new ColorRect { Color = new Color(done ? "0f6b4f" : pay ? "f2f4f3" : "0d1718") };
        void Text(string s, float y, int size, Color c) { var l = Ui.Label(s, size, c, true); l.HorizontalAlignment = HorizontalAlignment.Center; l.Position = new Vector2(6, y); l.Size = new Vector2(228, size * 1.3f); l.ClipText = true; back.AddChild(l); }
        var ink = new Color("14201f");
        if (pay) { Text(Money.Text(t.Due), 30, 44, ink); Text(T("till.tap-or-insert"), 104, 26, new Color("3f5a56")); }
        else if (done) { Text(T("till.approved"), 54, 42, Colors.White); }
        else Text(w.S.ShopName, 62, 32, Ui.Teal);
        _reader.Show(back);
    }

    /// <summary>Goods travel onto the counter and into the bag.</summary>
    public void Fly(ShopView v, Sim.World w, Till t, int unit, Transform3D from, bool toBag)
    {
        if (!w.HasUnit(unit)) return;
        var p = w.Data.P(w.U(unit).Product);
        if (!toBag) { Sync(w, t); if (!Items.TryGetValue(unit, out var place)) return; FurnitureView.Hidden.Add(unit); v.Flights.Send(p, from, GlobalTransform * place.At, 0.28f, false, () => FurnitureView.Hidden.Remove(unit), 0.08f); return; }
        if (!Items.TryGetValue(unit, out var at)) return;
        var to = Big(p) ? at.At with { Origin = new Vector3(-0.80f, at.At.Origin.Y, 0.02f) } : new Transform3D(at.At.Basis, BagAt + new Vector3(0, 0.10f, 0));
        FurnitureView.Hidden.Add(unit);
        v.Flights.Send(p, GlobalTransform * at.At, GlobalTransform * to, 0.32f, false, () => FurnitureView.Hidden.Remove(unit), 0.24f);
    }

    /// <summary>The item under a line of sight, or 0.</summary>
    public int Pick(Vector3 from, Vector3 dir)
    {
        var inv = GlobalTransform.AffineInverse();
        int best = 0; float near = 5;
        foreach (var (id, (at, size)) in Items)
        {
            var m = (inv.Basis, inv.Origin);
            var local = at.AffineInverse();
            var o = local * (inv * from); var d = local.Basis * (m.Basis * dir);
            if (Play.Aim.Box(o, d, -size / 2, size / 2) is { } hit && hit < near) { near = hit; best = id; }
        }
        return best;
    }

    public override void _Process(double delta) { Meter.Begin("tills"); Every_(delta); Meter.End(); }

    private void Every_(double delta)
    {
        if (_beams is { Visible: true }) { _flash = Math.Max(0, _flash - (float)delta * 5); _beams.EmissionEnergy = 1.3f + 5 * _flash; }
        float want = _wantOpen ? 1 : 0;
        if (Math.Abs(_open - want) < 0.001f) return;
        _open = Mathf.MoveToward(_open, want, (float)delta * 4.5f);
        float e = 1 - (1 - _open) * (1 - _open);
        _tray.Position = new Vector3(0.52f, 0.875f, -0.13f - 0.27f * e);
    }

    private void ShowScreen(Sim.World w, Till t)
    {
        string now = $"{t.Customer}|{t.Scanned.Count}|{t.Step}|{t.Due}|{w.S.ShopName}";
        if (now == _shown) return;
        _shown = now;
        var back = new ColorRect { Color = new Color("0f1416") };
        var bar = new ColorRect { Color = Ui.TealDark }; back.AddChild(bar);
        bar.SetAnchorsPreset(Control.LayoutPreset.TopWide); bar.OffsetBottom = 58;
        void Text(string s, float x, float y, int size, Color c, bool bold = false, bool right = false, float wide = 0)
        {
            if (wide == 0) wide = right ? 300 : 440;
            size = Ui.Shrink(s, size, wide, bold);
            var l = Ui.Label(s, size, c, bold); if (right) l.HorizontalAlignment = HorizontalAlignment.Right;
            l.Position = new Vector2(x, y); l.Size = new Vector2(wide, size * 1.3f); l.ClipText = true; back.AddChild(l);
        }
        Text(w.S.ShopName, 24, 11, 28, Colors.White, true);
        if (t.Customer == 0) { Text(T("till.next-customer-please"), 24, 190, 36, Ui.Soft, true, false, 642); _screen.Show(back); return; }
        int from = Math.Max(0, t.Scanned.Count - 6), y = 76;
        foreach (int id in t.Scanned.Skip(from))
            if (w.HasUnit(id) && w.CustomerById(t.Customer) is { } c) { Text(w.Data.P(w.U(id).Product).Name, 24, y, 25, Ui.Text, false, false, 420); Text(Money.Text(w.UnitPriceFor(c, id)), 456, y, 25, Ui.Text, false, true, 210); y += 39; }
        var line = new ColorRect { Color = Ui.Line, Position = new Vector2(24, 330), Size = new Vector2(642, 2) }; back.AddChild(line);
        Text(t.Step switch { TillStep.Change => T("till.cash", t.Tendered), TillStep.Done => t.Card ? T("till.approved") : T("till.thank-you-2"), TillStep.Pay => !t.Card ? T("common.cash") : w.CustomerById(t.Customer) is { } k && Sim.World.ByPhone(k) ? T("till.phone") : T("till.card"), _ => T("common.total") }, 24, 350, 36, Ui.Soft, true, false, 330);
        Text(Money.Text(t.Due), 366, 340, 50, Ui.Teal, true, true);
        _screen.Show(back);
    }
}
