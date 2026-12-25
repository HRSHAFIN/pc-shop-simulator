using Godot;
using PCShop.Sim;
using PCShop.UI;
using PCShop.View;

namespace PCShop.Play;

/// <summary>One line of help under the crosshair: which key does what. A reason means it is not possible right now.</summary>
public readonly record struct Prompt(string Action, string Text, string? No = null);

/// <summary>Everything the player can do while walking around: carry cartons, fill shelves, talk, use the shop's furniture.</summary>
public partial class Interact(Game g) : Node3D
{
    public readonly List<Prompt> Prompts = [];
    public Aimed At;
    /// <summary>What the player looks at, for the small card above the prompts.</summary>
    public (string Product, string Title, string Line)? Info;
    private readonly MeshInstance3D _mark = new() { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
    private ShaderMaterial _good = null!, _bad = null!;
    private int _turn;
    private double _repeat;
    private Session S => g.S;
    private World W => g.W;
    private int Me => g.S.Me;

    public override void _Ready()
    {
        ShaderMaterial Tint(Color c) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/mark.gdshader") }; m.SetShaderParameter("tint", c); return m; }
        _good = Tint(Ui.Teal); _bad = Tint(Ui.Bad);
        _mark.Mesh = new BoxMesh { Size = Vector3.One };
        AddChild(_mark);
    }

    private static bool Tap(string a) => Names.Tapped(a);

    /// <summary>True on the first press and then again and again while the key is held.</summary>
    private bool Again(string a, double every = 0.13)
    {
        if (Tap(a)) { _repeat = 0.32; return true; }
        if (!Names.Held(a) || _repeat > 0) return false;
        _repeat = every;
        return true;
    }

    private void Mark(Transform3D at, Vector3 size, bool good)
    {
        _mark.Visible = true;
        _mark.GlobalTransform = new Transform3D(at.Basis.Orthonormalized().ScaledLocal(size), at.Origin);
        _mark.MaterialOverride = good ? _good : _bad;
        _mark.SetInstanceShaderParameter(Names.Of("size"), size);
    }

    private void Say(string action, string text, string? no = null) => Prompts.Add(new Prompt(action, text, no));
    private void Say(string action, string text, Msg? no) => Say(action, text, no?.ToString());

    public void Frame(double delta, bool active)
    {
        Prompts.Clear();
        Info = null;
        _mark.Visible = false;
        if (_repeat > 0) _repeat -= delta;
        if (!active) { At = default; return; }
        var eye = g.P.Camera.GlobalPosition;
        var dir = g.P.Forward;
        At = Aim.Find(W, eye, dir, Player.Reach);
        var h = W.HandOf(Me);
        if (Tap("rotate")) _turn = (_turn + 1) & 3;
        _near = 0;
        if (h.Carton != 0 && W.CartonById(h.Carton) is { } k) WithCarton(k, eye, dir);
        else { WithHands(h); Closer(h); }
        Everywhere(h);
        // The main action comes first.
        if (Prompts.Count > 1) { var sorted = Prompts.OrderBy(p => p.Action switch { "take" => 0, "alt" => 1, "use" => 2, "extra" => 3, "rotate" => 4, _ => 5 }).ToList(); Prompts.Clear(); Prompts.AddRange(sorted); }
    }

    // ---- carrying a carton

    private void WithCarton(Carton k, Vector3 eye, Vector3 dir)
    {
        var p = W.Data.P(k.Product);
        if (k.Units.Count == 0)
        {
            Say("extra", T("hands.fold-up-the-empty-carton"));
            if (Tap("extra")) { g.Do(Op.BinCarton); return; }
        }
        if (At.Kind == Hit.Goods && W.FurnitureById(At.Id) is { } f)
        {
            if (Tap("drop")) { DropAhead(p); return; }
            var d = W.Data.F(f.Def);
            var (lane, x, no) = W.FindSpot(f, At.Level, At.X, p);
            if (k.Units.Count == 0) { if (lane != null) LaneInfo(f, lane); return; }
            if (no == null) MarkUnit(f, d, lane ?? new Lane { Level = At.Level, X = x, Product = p.Id }, p, true);
            else Mark(FurnitureView.At(f, d) * ShelfPoint(d), new Vector3(p.W, 0.012f, 0.02f), false);
            Info = (p.Id, p.Name, lane == null ? no != null ? T("hands.no-place-here") : T("hands.new-place-fit-here", W.LaneFit(d.Levels[At.Level], p) switch { var (a, b) => a * b }) : T("hands.of-on-the-shelf", lane.Units.Count, W.Capacity(f, lane)));
            Say("take", T("hands.put-on-the-shelf"), no);
            if (no != null) Say("drop", T("hands.put-the-carton-down"));
            if (Again("take")) g.Do(Op.StockUnit, f.Id, At.Level, 0, At.X);
            return;
        }
        if (At.Kind == Hit.Rack && W.FurnitureById(At.Id) is { } r)
        {
            var no = S.W.Check(Me, new Cmd(Op.RackCarton, r.Id, At.Slot));
            var d = W.Data.F(r.Def);
            if (W.SlotFree(r.Id, At.Slot))
            {
                var t = ShopView.CartonAt(W, new Carton { Id = 0, Product = p.Id, Rack = r.Id, Slot = At.Slot });
                Mark(t.TranslatedLocal(new Vector3(0, p.Pack.H / 2, 0)), new Vector3(p.Pack.W, p.Pack.H, p.Pack.D), no == null);
            }
            Say("take", T("hands.store-the-carton-here"), no);
            if (Tap("take") || Tap("drop")) g.Do(Op.RackCarton, r.Id, At.Slot);
            return;
        }
        // On the floor or on another carton.
        if (DropPlace(p, eye, dir) is { } spot)
        {
            var no = W.DropProblem(p, spot.X, spot.Z, spot.Rot);
            float y = W.StackTop(p, spot.X, spot.Z, spot.Rot);
            Mark(new Transform3D(new Basis(Vector3.Up, spot.Rot * Mathf.Pi / 2), new Vector3(spot.X, y + p.Pack.H / 2, spot.Z)), new Vector3(p.Pack.W, p.Pack.H, p.Pack.D), no == null);
            Say("take", T("hands.put-the-carton-down"), no);
            Say("rotate", T("common.turn"));
            if (Tap("take") || Tap("drop")) { g.Do(Op.DropCarton, spot.Rot, 0, 0, spot.X, spot.Z); return; }
        }
        else
        {
            Say("drop", T("hands.put-the-carton-down"));
            if (Tap("drop")) DropAhead(p);
        }
    }

    /// <summary>The point on the front of the shelf the player aims at, relative to the furniture.</summary>
    private Transform3D ShelfPoint(FurnitureDef d)
    {
        var v = d.Levels[At.Level];
        float x = At.X - d.UsableWidth / 2;
        return new Transform3D(Basis.Identity, new Vector3(v.Side < 0 ? -x : x, v.Y + 0.01f, v.Side * v.Front));
    }

    private void MarkUnit(Furniture f, FurnitureDef d, Lane lane, ProductDef p, bool good)
    {
        int high = Math.Max(1, W.LaneFit(d.Levels[lane.Level], p).High);
        Mark(FurnitureView.At(f, d) * FurnitureView.UnitAt(d, lane, p, lane.Units.Count, high, 0), new Vector3(p.W, p.H, p.D), good);
    }

    private int DropTurn => (int)MathF.Round(g.P.Yaw / (Mathf.Pi / 2)) + _turn & 3;

    private (float X, float Z, int Rot)? DropPlace(ProductDef p, Vector3 eye, Vector3 dir)
    {
        if (At.Kind == Hit.Carton && W.CartonById(At.Id) is { } below)
        {
            // Stack neatly on a carton of the same kind; otherwise where the player points.
            if (below.Product == p.Id || W.Data.P(below.Product).Pack.W >= p.Pack.W && W.Data.P(below.Product).Pack.D >= p.Pack.D) return (below.X, below.Z, below.Rot);
            return (At.Point.X, At.Point.Z, DropTurn);
        }
        if (At.Kind is Hit.Furniture or Hit.Person or Hit.Sign || dir.Y > -0.18f) return null;
        float t = eye.Y / -dir.Y;
        var at = eye + dir * t;
        return t > Player.Reach + 0.5f ? null : (at.X, at.Z, DropTurn);
    }

    private void DropAhead(ProductDef p)
    {
        var f = new Vector3(-MathF.Sin(g.P.Yaw), 0, -MathF.Cos(g.P.Yaw));
        foreach (float far in new[] { 0.75f, 0.95f, 0.6f, 1.2f })
            foreach (float side in new[] { 0f, 0.35f, -0.35f })
            {
                var at = g.P.Position + f * far + new Vector3(-f.Z, 0, f.X) * side;
                foreach (int rot in new[] { DropTurn, DropTurn + 1 & 3 })
                    if (W.DropProblem(p, at.X, at.Z, rot) == null) { g.Do(Op.DropCarton, rot, 0, 0, at.X, at.Z); return; }
            }
        g.Hud.Refused(T("hands.there-is-no-room-to"));
    }

    // ---- empty hands or single boxes

    private void WithHands(Hand h)
    {
        if (At.Kind == Hit.Goods && W.FurnitureById(At.Id) is { } f) { Shelf(h, f); return; }
        if (At.Kind == Hit.Rack && W.FurnitureById(At.Id) is { } r)
        {
            if (W.S.Cartons.Find(c => c.Rack == r.Id && c.Slot == At.Slot) is { } stored) OnCarton(h, stored);
            return;
        }
        if (At.Kind == Hit.Carton && W.CartonById(At.Id) is { } k) { OnCarton(h, k); return; }
        if (At.Kind == Hit.Furniture && W.FurnitureById(At.Id) is { } u) { Use(h, u); return; }
    }

    /// <summary>The box in front of the player, or 0.</summary>
    private int _near;

    /// <summary>The box in the hands, or else the one in front of the player, can be looked at from all sides.</summary>
    private void Closer(Hand h)
    {
        int unit = h.Units.Count > 0 ? h.Units[^1] : _near;
        if (g.Sheets.Count > 0 || !W.HasUnit(unit)) return;
        Say("rotate", T("common.look-closely"));
        if (Tap("rotate")) g.Open(new LookSheet(g, W.Data.P(W.U(unit).Product), unit));
    }

    private void OnCarton(Hand h, Carton k)
    {
        var p = W.Data.P(k.Product);
        if (k.Units.Count > 0) _near = k.Units[^1];
        // The label says how many there should be. Whether that is true shows when somebody picks the carton up.
        var fault = W.S.Complaints.Find(q => q.Carton == k.Id);
        int says = fault is { Found: false } && W.Sealed(k) ? p.PackSize : k.Units.Count;
        Info = (p.Id, p.Name, says == 0 ? T("hands.empty-carton") : T("hands.carton-with", says, k.Crushed ? T("hands.crushed") : fault is { Found: true } ? T("hands.missing", fault.Pieces) : ""));
        Mark(ShopView.CartonAt(W, k).TranslatedLocal(new Vector3(0, p.Pack.H / 2, 0)), new Vector3(p.Pack.W, p.Pack.H, p.Pack.D) * 1.01f, true);
        bool mine = h.Units.Exists(x => W.U(x).Product == k.Product);
        if (mine && k.Units.Count < p.PackSize) { Say("alt", T("hands.put-one-box-in")); if (Again("alt")) g.Do(Op.PutInCarton, k.Id); }
        else if (k.Units.Count > 0) { Say("alt", T("hands.take-one-box"), W.Check(Me, new Cmd(Op.TakeUnit, k.Id))); if (Again("alt", 0.2)) g.Do(Op.TakeUnit, k.Id); }
        if (h.Units.Count == 0)
        {
            Say("take", T("hands.pick-up-the-carton"), W.Check(Me, new Cmd(Op.PickCarton, k.Id)));
            if (Tap("take")) { g.Do(Op.PickCarton, k.Id); return; }
        }
        if (k.Units.Count == 0) { Say("extra", T("hands.fold-it-up")); if (Tap("extra")) { g.Do(Op.BinCarton, k.Id); return; } }
        Say("use", T("common.set-the-price"));
        if (Tap("use")) g.Open(new PriceSheet(g, p));
    }

    private void LaneInfo(Furniture f, Lane l)
    {
        var p = W.Data.P(l.Product);
        int off = W.S.Sale.GetValueOrDefault(p.Id);
        Info = (p.Id, p.Name, T("hands.market-of-here", W.PriceOf(p.Id), off > 0 ? $" (−{off} %)" : "", W.Market(p.Id).Price, l.Units.Count, W.Capacity(f, l)));
    }

    private void Shelf(Hand h, Furniture f)
    {
        var d = W.Data.F(f.Def);
        // The label under the crosshair, or the one nearby.
        var lane = f.Lanes.Where(l => l.Level == At.Level && At.X > l.X - 0.02f && At.X < l.X + World.LaneWidth(W.Data.P(l.Product)) + 0.02f).OrderBy(l => Math.Abs(l.X + W.Data.P(l.Product).W / 2 - At.X)).FirstOrDefault();
        if (h.Units.Count > 0)
        {
            var mine = W.Data.P(W.U(h.Units[^1]).Product);
            var (to, x, no) = W.FindSpot(f, At.Level, At.X, mine);
            if (no == null) MarkUnit(f, d, to ?? new Lane { Level = At.Level, X = x, Product = mine.Id }, mine, true);
            Say("take", T("hands.put-here", mine.Model), no);
            if (Again("take")) { g.Do(Op.PutUnit, f.Id, At.Level, 0, At.X); return; }
            if (lane is { Units.Count: > 0 }) { LaneInfo(f, lane); Say("alt", T("hands.take-one"), W.Check(Me, new Cmd(Op.TakeUnit, lane.Id))); if (Again("alt", 0.2)) g.Do(Op.TakeUnit, lane.Id); }
        }
        else if (lane != null)
        {
            LaneInfo(f, lane);
            var p = W.Data.P(lane.Product);
            int high = Math.Max(1, W.LaneFit(d.Levels[lane.Level], p).High);
            if (lane.Units.Count > 0)
            {
                _near = lane.Units[^1];
                Mark(FurnitureView.At(f, d) * FurnitureView.UnitAt(d, lane, p, lane.Units.Count - 1, high, 0), new Vector3(p.W, p.H, p.D) * 1.01f, true);
                Say("take", T("hands.take-one"), W.Check(Me, new Cmd(Op.TakeUnit, lane.Id)));
                if (Again("take", 0.2)) { g.Do(Op.TakeUnit, lane.Id); return; }
            }
            else
            {
                Mark(FurnitureView.At(f, d) * FurnitureView.TagAt(d, lane, p), new Vector3(Labels.TagSize.X, Labels.TagSize.Y, 0.01f) * 1.1f, true);
                Say("extra", T("hands.remove-the-label"));
                if (Tap("extra")) { g.Do(Op.ClearLane, lane.Id); return; }
            }
            Say("use", T("common.set-the-price"));
            if (Tap("use")) g.Open(new PriceSheet(g, p));
        }
        else Info = null;
    }

    /// <summary>Furniture the player can work at.</summary>
    private void Use(Hand h, Furniture f)
    {
        var d = W.Data.F(f.Def);
        switch (d.Kind)
        {
            case "counter": case "service":
                var t = W.TillById(f.Id);
                Say("use", d.Kind == "counter" ? T("hands.work-at-the-till") : T("hands.help-customers-here"), t is { Staff: > 0 } ? T("hands.is-working-here", W.StaffById(t.Staff)?.Name.Split(' ')[0]) : null);
                if (Tap("use") && t is not { Staff: > 0 }) g.Enter(new TillMode(f.Id));
                break;
            case "bench":
                if (h.Units.Count > 0) { Say("take", T("hands.put-the-part-on-the"), W.Check(Me, new Cmd(Op.TrayPut, f.Id))); if (Again("take", 0.2)) g.Do(Op.TrayPut, f.Id); }
                Say("use", W.PcOn(f.Id) is { } pc ? T("hands.work-on", pc.Name) : T("hands.use-the-workbench"));
                if (Tap("use")) g.Enter(new BenchMode(f.Id));
                break;
            case "packing": Say("use", T("hands.pack-online-orders")); if (Tap("use")) g.Enter(new PackMode(f.Id)); break;
            case "jobs": Say("use", T("hands.look-at-the-jobs")); if (Tap("use")) g.Open(new Computer(g, "workshop")); break;
            case "desk": Say("use", T("hands.use-the-shop-computer")); if (Tap("use")) g.Open(new Computer(g)); break;
        }
    }

    // ---- people and the sign

    private void Everywhere(Hand h)
    {
        if (At.Kind == Hit.Sign)
        {
            var (text, op) = g.SignAction;
            Say("use", text, op == Op.None ? T("hands.the-last-customers-are-still") : null);
            if (Tap("use") && op != Op.None) { if (op == Op.EndDay) g.Open(new EndDaySheet(g)); else g.Do(op); }
        }
        if (At.Kind == Hit.Fuse) { Info = ("", T("common.fuse-box"), T("hands.the-main-switch-has-tripped")); Say("use", T("hands.switch-the-power-back-on")); if (Tap("use")) g.Do(Op.ResetPower); return; }
        if (At.Kind != Hit.Person) return;
        if (W.StaffById(At.Id) is { } s)
        {
            Info = ("", s.Name, $"{World.TitleOf(s)} · {s.Status}");
            Say("use", T("hands.talk")); if (Tap("use")) g.Open(new StaffSheet(g, s.Id));
            return;
        }
        if (W.CustomerById(At.Id) is not { } c) return;
        Info = ("", c.Name, CustomerLine(W, c));
        if (c.Spotted)
        {
            Info = ("", c.Name, W.HasUnit(c.Stolen) ? T("hands.has-in-a-pocket", W.Data.P(W.U(c.Stolen).Product).Model) : "");
            Say("use", T("hands.stop-them"), W.Check(Me, new Cmd(Op.Confront, c.Id)));
            if (Tap("use")) g.Do(Op.Confront, c.Id);
            return;
        }
        switch (c.Doing)
        {
            case Doing.WantHelp: Say("use", T("hands.give-advice")); if (Tap("use")) { g.Do(Op.Greet, c.Id); g.Open(new AdviceSheet(g, c.Id)); } break;
            case Doing.Haggle: Say("use", T("hands.answer-the-offer")); if (Tap("use")) g.Open(new HaggleSheet(g, c.Id)); break;
            case Doing.AtService: Say("use", T("hands.help-at-the-counter")); if (Tap("use")) g.Open(ServiceSheet.For(g, c)); break;
            case Doing.Browse when c.Visit == "" && c.Wants.Exists(w => !w.Done): Say("use", T("hands.offer-help")); if (Tap("use") && g.Do(Op.Greet, c.Id)) g.Open(new AdviceSheet(g, c.Id)); break;
        }
        // Whoever pays attention sees things that no camera has seen.
        if (W.S.Theft && W.S.Day >= 4 && SuspectSheet.Possible(c)) { Say("extra", T("hands.ask-about-their-pockets")); if (Tap("extra")) g.Open(new SuspectSheet(g, c.Id)); }
    }

    public static string CustomerLine(World w, Customer c)
    {
        string who = w.RegularById(c.Regular) is { } r ? T("hands.regular-customer-bought-here", r.Visits == 1 ? T("hands.once") : T("hands.times", r.Visits)) : c.Visit == "order" && w.ContractById(c.OrderId) is { } q ? q.Company : c.Visit == "sell" ? T("hands.has-something-to-sell") : Array.Find(World.Archetypes, a => a.Type == c.Type) is { } kind ? kind.Name.ToString() : T("common.customer");
        return who + " · " + c.Doing switch
        {
            Doing.WantHelp => T("hands.would-like-some-advice"), Doing.Haggle => T("hands.made-an-offer"), Doing.Queue => c.Patience > 60 ? T("hands.waiting-in-line") : c.Patience > 30 ? T("hands.getting-impatient") : T("hands.about-to-leave"), Doing.AtTill => T("hands.paying"),
            Doing.AtService => T("hands.waiting-at-the-counter"), Doing.Sit => T("hands.taking-a-break"), Doing.Demo => w.FurnitureById(c.Target)?.Def == "ChairStand" ? T("hands.trying-a-chair") : T("hands.trying-the-demo-pc"), Doing.Leave => c.Bought ? T("hands.going-home-happy") : T("hands.leaving"), Doing.Arrive => T("hands.coming-in"), _ => T("hands.looking-around"),
        };
    }
}
