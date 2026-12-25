using Godot;
using PCShop.Sim;
using PCShop.UI;
using PCShop.View;

namespace PCShop.Play;

/// <summary>Packing online orders: choose an order, bring the goods, pick a box, protect, tape, label.</summary>
public partial class PackMode(int table) : Mode
{
    private VBoxContainer _side = null!;
    private string _now = "";
    public override float Side => 452;
    private Vector3 _at;
    private float _far;
    private static readonly Vector3 View = new Vector3(0.05f, 0.80f, 0.92f).Normalized();

    /// <summary>Looks down at the parcel, which sits in the middle of the area beside the panel.</summary>
    private void Look(Transform3D frame, bool jump)
    {
        const float fov = 50;
        float aside = Side / G.GetViewport().GetVisibleRect().Size.Y * MathF.Tan(Mathf.DegToRad(fov / 2)) * _far;
        Vector3 to = frame * (_at + new Vector3(aside, 0, 0)), eye = frame * (_at + View * _far + new Vector3(aside, 0, 0));
        if (jump) G.P.HoldCamera(eye, to, fov); else G.P.MoveHeld(eye, to);
        Unblock(table, eye, frame * new Vector3(-0.5f, 0.95f, 0.3f), frame * new Vector3(0.7f, 0.95f, 0.3f), frame * new Vector3(0.1f, 1.2f, 0));
    }

    private WebOrder? Current => W.S.WebOrders.Find(o => o.Table == table && o.Status == "packing");

    public override void Enter()
    {
        base.Enter();
        var f = W.FurnitureById(table)!;
        var frame = FurnitureView.At(f, W.Data.F(f.Def));
        var spot = W.WorkSpot(f);
        G.P.Position = new Vector3(spot.X, 0, spot.Z);
        G.P.Yaw = MathF.Atan2(-spot.DirX, -spot.DirZ); G.P.Pitch = -0.3f;
        (_at, _far) = PackView.Focus(Current?.Box ?? "");
        Look(frame, true);
        _side = Ui.Col(12);
        var side = Ui.Card(Ui.Scroll(_side), 20, new Color(Ui.Panel, 0.94f), Ui.Line, 14);
        side.SetAnchorsPreset(Control.LayoutPreset.RightWide);
        side.OffsetLeft = -452; side.OffsetRight = -20; side.OffsetTop = 130; side.OffsetBottom = -24;
        Panel.AddChild(side);
    }

    public override void Input(InputEvent e) { if (e.IsActionPressed("use") || e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Space }) Next(); }

    public override void Again() => _now = "?";

    /// <summary>The next sensible step.</summary>
    private void Next()
    {
        if (Current is not { } o) { if (W.S.WebOrders.Find(x => x.Status == "new") is { } n) G.Do(Op.StartPacking, n.Id, table); return; }
        if (Missing(o).Count > 0) { if (W.HandOf(G.S.Me).Units.Count > 0) PutIn(o); return; }
        if (o.Box == "") { if (Array.Find(World.ShipBoxes, b => W.BoxFits(o, b)) is { } b) G.Do(Op.ChooseBox, o.Id, s: b.Id); return; }
        if (!o.Padding && !o.Taped) { G.Do(Op.AddPadding, o.Id); return; }
        if (!o.Taped) { G.Do(Op.TapeBox, o.Id); return; }
        G.Do(Op.PrintLabel, o.Id);
    }

    private List<(OrderLine Line, int Left)> Missing(WebOrder o) => [.. o.Lines.Select(l => (l, l.Qty - o.Units.Count(u => W.HasUnit(u) && W.U(u).Product == l.Product))).Where(x => x.Item2 > 0)];

    private void PutIn(WebOrder o)
    {
        bool any = false;
        while (W.HandOf(G.S.Me).Units.Count > 0 && W.Check(G.S.Me, new Cmd(Op.PackUnit, o.Id)) == null) { G.Do(Op.PackUnit, o.Id); any = true; if (G.S.Net is { IsHost: false }) break; }
        if (!any) G.Hud.Refused("What you carry is not part of this order.");
    }

    public override void Frame(double delta)
    {
        if (W.FurnitureById(table) is not { } f) { G.LeaveMode(); return; }
        var (at, far) = PackView.Focus(Current?.Box ?? "");
        float k = 1 - MathF.Exp(-5 * (float)delta);
        _at = _at.Lerp(at, k); _far = Mathf.Lerp(_far, far, k);
        Look(FurnitureView.At(f, W.Data.F(f.Def)), false);
        var o = Current;
        string now = o == null ? "list" + string.Join(",", W.S.WebOrders.Select(x => x.Id + x.Status)) : $"{o.Id}|{o.Box}|{o.Units.Count}|{o.Padding}|{o.Paper}|{o.Taped}";
        now += "#" + string.Join(",", W.HandOf(G.S.Me).Units);
        if (now == _now) return;
        _now = now;
        Ui.Clear(_side);
        if (o == null) List(); else Work(o);
    }

    private Control Head(string text) => Ui.Row(10, Ui.Icon("box", 24, Ui.Teal), Ui.Label(text, 22, null, true).Wide(), Ui.IconButton("x", G.LeaveMode, $"Leave ({Controls.Back})", 18, Ui.Soft));

    private void List()
    {
        _side.AddChild(Head("Online orders"));
        var open = W.S.WebOrders.Where(x => x.Status == "new").OrderBy(x => x.ShipBy).ThenBy(x => x.Id).ToList();
        int ready = W.S.WebOrders.Count(x => x.Status == "packed" && x.Method != "pickup");
        if (ready > 0) _side.AddChild(Ui.Label($"{ready} {(ready == 1 ? "parcel waits" : "parcels wait")} for the courier (12:00 and 17:00).", 16, Ui.Good, false, true));
        if (open.Count == 0) { _side.AddChild(Ui.Label(W.S.WebOpen ? "No open orders right now." : "Open the online store on the shop computer to receive orders.", 17, Ui.Soft, false, true)); return; }
        foreach (var o in open)
        {
            var c = Ui.Col(6, Ui.Row(8, Ui.Label(o.Name, 18, null, true).Wide(), Ui.Chip(Array.Find(World.ShipMethods, m => m.Id == o.Method)!.Name, o.Method == "express" ? Ui.Coral : Ui.Blue)));
            foreach (var l in o.Lines) c.AddChild(Ui.Row(10, Ui.Photo(l.Product, 40), Ui.Line1($"{l.Qty} × {W.Data.P(l.Product).Name}", 16)));
            c.AddChild(Ui.Row(8, Ui.Label(o.ShipBy <= W.S.Day ? "Send today" : "Send by tomorrow", 15, o.ShipBy < W.S.Day ? Ui.Bad : o.ShipBy == W.S.Day ? Ui.Gold : Ui.Soft).Wide(), Ui.Button("Pack this", () => G.Do(Op.StartPacking, o.Id, table), "main")));
            _side.AddChild(Ui.Card(c, 12));
        }
    }

    private void Work(WebOrder o)
    {
        _side.AddChild(Head("Parcel for " + o.Name));
        _side.AddChild(Ui.Row(8, Ui.Chip(Array.Find(World.ShipMethods, m => m.Id == o.Method)!.Name, o.Method == "express" ? Ui.Coral : Ui.Blue), Ui.Label(o.Town, 16, Ui.Soft)));
        var missing = Missing(o);
        foreach (var l in o.Lines)
        {
            int left = missing.Find(m => m.Line == l).Left;
            _side.AddChild(Ui.Card(Ui.Row(12, Ui.Photo(l.Product, 46), Ui.Col(0, Ui.Line1($"{l.Qty} × {W.Data.P(l.Product).Name}", 17, null, true), Ui.Label(left == 0 ? "In the parcel" : "Fetch it: " + PickList.Where(W, l.Product), 15, left == 0 ? Ui.Good : Ui.Gold, false, true)).Wide(), Ui.Icon(left == 0 ? "check" : "hand", 22, left == 0 ? Ui.Good : Ui.Gold)), 10));
        }
        if (missing.Count > 0)
        {
            var h = W.HandOf(G.S.Me);
            bool have = h.Units.Exists(u => missing.Exists(m => m.Line.Product == W.U(u).Product));
            if (have) _side.AddChild(Ui.Button($"Put in what you carry ({Controls.Next})", () => PutIn(o), "main", "hand"));
            else
            {
                _side.AddChild(Ui.Label("Take the goods from the shelf or a carton, up to eight at a time, and come back to this table.", 16, Ui.Soft, false, true));
                _side.AddChild(Ui.Button("Go and fetch them", () => { G.Picks = new PickList("Order for " + o.Name, [.. missing.SelectMany(m => Enumerable.Repeat(m.Line.Product, m.Line.Qty))], 0, o.Id); G.LeaveMode(); }, "main", "list"));
            }
        }
        _side.AddChild(Ui.Label("Box", 16, Ui.Soft));
        var boxes = Ui.Row(8);
        foreach (var b in World.ShipBoxes)
        {
            var q = Ui.Button($"{b.Id}\n{Money.Text(b.Cost)}", () => G.Do(Op.ChooseBox, o.Id, s: b.Id)).Wide();
            q.Disabled = o.Taped || !W.BoxFits(o, b); q.TooltipText = $"{b.Name}: {b.W * 100:0} × {b.D * 100:0} × {b.H * 100:0} cm";
            if (o.Box == b.Id) q.AddThemeStyleboxOverride("normal", Ui.Box(new Color("17332f"), 8, Ui.Teal, 2, 10, 8));
            boxes.AddChild(q);
        }
        _side.AddChild(boxes);
        Control Toggle(string text, bool on, Action act, string tip) { var c = new CheckButton { Text = text, ButtonPressed = on, FocusMode = Control.FocusModeEnum.None, Disabled = o.Taped, TooltipText = tip }; c.Pressed += act; return c; }
        _side.AddChild(Toggle("Air cushions, $0.35", o.Padding, () => G.Do(Op.AddPadding, o.Id), "Protects the goods on the way. Without them parcels arrive broken much more often."));
        _side.AddChild(Toggle("Thank-you card, $0.05", o.Paper, () => G.Do(Op.AddPaper, o.Id), "People mention it in their reviews."));
        bool sealer = W.HasTool("sealer") && !o.Taped && !W.S.PowerOut;
        var tape = Ui.Button(o.Taped ? "Taped" : sealer ? "Seal and label" : "Tape it shut", () => G.Do(Op.TapeBox, o.Id), o.Taped ? "" : "main"); tape.Disabled = o.Taped;
        var label = sealer ? null : Ui.Button("Print the label", () => G.Do(Op.PrintLabel, o.Id), o.Taped ? "main" : ""); label?.Disabled = !o.Taped;
        _side.AddChild(Ui.Row(8, tape.Wide(), label?.Wide()));
        _side.AddChild(Ui.Button("Cancel this order", () => G.Do(Op.CancelWeb, o.Id), "flat"));
    }
}
