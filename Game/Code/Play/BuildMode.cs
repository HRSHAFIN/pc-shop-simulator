using Godot;
using PCShop.Sim;
using PCShop.UI;
using PCShop.View;

namespace PCShop.Play;

/// <summary>Buying, moving and selling furniture from above, with the ceiling out of the way.</summary>
public partial class BuildMode(string buy = "") : Mode
{
    private string _buy = buy;
    private int _held, _rot, _over;
    private float _x, _z;
    private Msg? _no;
    private (string, float, float, int, int) _checked;
    private Vector3 _eye;
    private float _far = 8.5f, _turn;
    private Vector3 _to;
    private MeshInstance3D _ghost = null!, _mark = null!;
    private ShaderMaterial _good = null!, _bad = null!, _pick = null!;
    private Label _title = null!, _text = null!;
    private VBoxContainer _shop = null!;
    private HBoxContainer _tools = null!;
    private string _group = "", _toolsNow = "";
    private bool _drag;
    public override float Side => 404;

    public override void Enter()
    {
        base.Enter();
        ShaderMaterial Tint(Color c, float fill) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/mark.gdshader") }; m.SetShaderParameter("tint", c); m.SetShaderParameter("fill", fill); return m; }
        _good = Tint(Ui.Teal, 0.22f); _bad = Tint(Ui.Bad, 0.28f); _pick = Tint(Ui.Teal, 0.05f);
        AddChild(_ghost = new MeshInstance3D { Visible = false });
        AddChild(_mark = new MeshInstance3D { Visible = false, Mesh = new BoxMesh { Size = Vector3.One }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        G.View.OpenRoof(true);
        G.Outside.OpenRoof(true);
        _to = G.P.Position with { Y = 0.6f };
        if (_to.Z > -1.5f) _to.Z = -4.5f;
        _turn = 0;
        Look();
        _title = Ui.Label(T("build.furniture"), 22, null, true); _text = Ui.Label("", 16, Ui.Soft, false, true);
        _shop = Ui.Col(8);
        var tabs = new HFlowContainer(); tabs.AddThemeConstantOverride("h_separation", 6); tabs.AddThemeConstantOverride("v_separation", 6);
        foreach (string g in W.Data.Furniture.Select(f => f.Group).Distinct()) { string group = g; tabs.AddChild(Ui.Button(T($"furniture-group.{g}"), () => { _group = group; ShowShop(); }, "flat")); }
        var side = Ui.Card(Ui.Col(12, Ui.Row(10, Ui.Icon("shop", 24, Ui.Teal), _title.Wide(), Ui.IconButton("x", G.LeaveMode, T("build.done", Controls.Back), 18, Ui.Soft)), tabs, Ui.Scroll(_shop)), 18, new Color(Ui.Panel, 0.95f), Ui.Line, 14);
        side.SetAnchorsPreset(Control.LayoutPreset.RightWide);
        side.OffsetLeft = -404; side.OffsetRight = -20; side.OffsetTop = 130; side.OffsetBottom = -24;
        Panel.AddChild(side);
        _tools = Ui.Row(10);
        var bar = Ui.Card(Ui.Row(14, _text.Min(330).Mid(), _tools), 12, new Color(Ui.Panel, 0.95f), Ui.Line, 12);
        var mid = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        mid.SetAnchorsPreset(Control.LayoutPreset.BottomWide); mid.OffsetTop = -110; mid.OffsetBottom = -20; mid.OffsetRight = -404;
        mid.AddChild(bar);
        Panel.AddChild(mid);
        _group = W.Data.Furniture[0].Group;
        ShowShop();
        if (_buy != "") Choose(_buy);
    }

    public override void Leave() { base.Leave(); G.View.OpenRoof(false); G.Outside.OpenRoof(false); foreach (var f in G.View.Furniture.Values) f.Visible = true; }

    private void Look()
    {
        var back = new Basis(Vector3.Up, _turn) * new Vector3(0, _far * 0.86f, _far * 0.56f);
        _eye = _to + back;
        G.P.HoldCamera(_eye, _to, 46);
    }

    private void ShowShop()
    {
        Ui.Clear(_shop);
        foreach (var d in W.Data.Furniture.Where(f => f.Group == _group))
        {
            bool locked = d.UnlockLevel > W.S.Level && !W.S.Sandbox;
            var b = new Button { CustomMinimumSize = new Vector2(0, 82), FocusMode = Control.FocusModeEnum.None, Disabled = locked, TooltipText = d.Text.ToString() };
            if (_buy == d.Id) b.AddThemeStyleboxOverride("normal", Ui.Box(new Color("17332f"), 8, Ui.Teal, 2, 12, 6));
            var words = Ui.Col(1, Ui.Label(d.Name, 18, locked ? Ui.Faint : Ui.Text, true), Ui.Label(d.Text, 14, Ui.Soft, false, true));
            var right = Ui.Col(3, Ui.Label(locked ? T("common.level", d.UnlockLevel) : Money.Text(d.Price), 18, locked ? Ui.Faint : W.S.Cash >= d.Price ? Ui.Text : Ui.Bad, true).Right(), d.Appeal > 0 ? Ui.Row(4, Ui.Spring(), Ui.Icon("heart", 14, Ui.Coral, true), Ui.Label("+" + d.Appeal, 14, Ui.Soft)) : null);
            var row = Ui.Pad(Ui.Row(10, words.Wide().Mid(), right.Mid()), 12, 6);
            foreach (var n in new Control[] { row }) { n.MouseFilter = Control.MouseFilterEnum.Ignore; }
            void Quiet(Control c) { c.MouseFilter = Control.MouseFilterEnum.Ignore; foreach (var k in c.GetChildren().OfType<Control>()) Quiet(k); }
            Quiet(row);
            Ui.Full(row); b.AddChild(row);
            string id = d.Id;
            b.Pressed += () => { Ui.Click?.Invoke(); Choose(id); };
            _shop.AddChild(b);
        }
    }

    private void Choose(string id) { Let(); _buy = id; _rot = 0; _ghost.Mesh = Models.Get(W.Data.F(id).Model); ShowShop(); }

    private void Hold(Furniture f) { _buy = ""; _held = f.Id; _rot = f.Rot; _x = f.X; _z = f.Z; _ghost.Mesh = Models.Get(W.Data.F(f.Def).Model); if (G.View.Furniture.TryGetValue(f.Id, out var v)) v.Visible = false; ShowShop(); }

    /// <summary>Puts down whatever is held without changing anything.</summary>
    private void Let()
    {
        if (_held != 0 && G.View.Furniture.TryGetValue(_held, out var v)) v.Visible = true;
        _held = 0; _buy = ""; _ghost.Visible = false;
    }

    public override void Input(InputEvent e)
    {
        if (e.IsActionPressed("rotate")) { _rot = _rot + 1 & 3; return; }
        if (e.IsActionPressed("build")) { G.LeaveMode(); G.GetViewport().SetInputAsHandled(); return; }
        if (e is InputEventMouseButton { Pressed: true } m)
        {
            if (m.ButtonIndex == MouseButton.WheelUp) { _far = Math.Max(4.2f, _far - 0.6f); Look(); }
            else if (m.ButtonIndex == MouseButton.WheelDown) { _far = Math.Min(15, _far + 0.6f); Look(); }
            else if (m.ButtonIndex == MouseButton.Left) Click();
            else if (m.ButtonIndex == MouseButton.Right) { if (_held != 0 || _buy != "") { Let(); ShowShop(); } else _drag = true; }
        }
        else if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right }) _drag = false;
        else if (e is InputEventMouseMotion mm && _drag) { _to += new Basis(Vector3.Up, _turn) * new Vector3(-mm.Relative.X, 0, -mm.Relative.Y) * _far * 0.0012f; Keep(); Look(); }
    }

    private void Keep() => _to = new Vector3(Math.Clamp(_to.X, W.S.Stage > 1 ? -12.5f : -4.5f, 4.5f), 0.6f, Math.Clamp(_to.Z, -13, 0));

    private void Click()
    {
        if (_buy != "")
        {
            if (_no is { } why) { G.Hud.Refused(why); return; }
            if (!G.Do(Op.BuyFurniture, _rot, x: _x, z: _z, s: _buy)) return;
            if (!Godot.Input.IsKeyPressed(Key.Shift)) { Let(); ShowShop(); }
            return;
        }
        if (_held != 0)
        {
            if (_no is { } why) { G.Hud.Refused(why); return; }
            int id = _held;
            if (!G.Do(Op.MoveFurniture, id, _rot, x: _x, z: _z)) return;
            Let();
            return;
        }
        if (_over != 0 && W.FurnitureById(_over) is { } f) { if (W.Check(G.S.Me, new Cmd(Op.MoveFurniture, f.Id, f.Rot, X: f.X, Z: f.Z)) is { } no && no.Is("layout.customers-are-waiting-here")) G.Hud.Refused(no); else Hold(f); }
    }

    private void Sell()
    {
        if (_held == 0) return;
        int id = _held;
        if (!G.Do(Op.SellFurniture, id)) return;
        _held = 0; Let();
    }

    public override void Frame(double delta)
    {
        // Move the view with the walking keys, turn it with E and Q.
        var go = Names.Direction();
        if (go != Vector2.Zero) { _to += new Basis(Vector3.Up, _turn) * new Vector3(go.X, 0, go.Y) * (float)delta * _far * 0.8f; Keep(); Look(); }
        float spin = (Names.Held("use") ? 1 : 0) - (Names.Held("drop") ? 1 : 0);
        if (spin != 0) { _turn += spin * (float)delta * 1.8f; Look(); }
        var (from, dir) = Pointer();
        string def = _buy != "" ? _buy : _held != 0 ? W.FurnitureById(_held)?.Def ?? "" : "";
        if (_held != 0 && def == "") { Let(); return; }
        if (def != "") Place(W.Data.F(def), from, dir); else Point(from, dir);
        Tools(def);
    }

    private void Place(FurnitureDef d, Vector3 from, Vector3 dir)
    {
        float h = d.Wall ? d.MountY + d.H / 2 : 0;
        if (dir.Y > -0.05f) { _ghost.Visible = false; return; }
        var at = from + dir * ((from.Y - h) / -dir.Y);
        if (d.Wall) (at.X, at.Z, _rot) = OnWall(d, at.X, at.Z);
        else (at.X, at.Z) = Snapped(d, at.X, at.Z);
        (_x, _z) = (at.X, at.Z);
        var now = (d.Id, _x, _z, _rot, W.LayoutVersion + W.StockVersion);
        if (now != _checked) { _checked = now; _no = W.PlaceProblem(d.Id, _x, _z, _rot, _held); if (_buy != "" && d.Price > W.S.Cash) _no ??= Msg.T("common.you-need", d.Price); }
        _ghost.Visible = true;
        _ghost.GlobalTransform = FurnitureView.At(new Furniture { X = MathF.Round(_x * 20) / 20, Z = MathF.Round(_z * 20) / 20, Rot = _rot }, d);
        Mark(_ghost.GlobalTransform * new Vector3(0, d.H / 2, 0), d, _rot, _no == null ? _good : _bad);
    }

    /// <summary>Slides furniture flush against walls and neighbours when it is close.</summary>
    private (float, float) Snapped(FurnitureDef d, float x, float z)
    {
        float hw = ((_rot & 1) == 0 ? d.W : d.D) / 2, hd = ((_rot & 1) == 0 ? d.D : d.W) / 2;
        float bx = x, bz = z, nx = 0.18f, nz = 0.18f;
        void X(float want) { if (Math.Abs(want - x) < nx) { nx = Math.Abs(want - x); bx = want; } }
        void Z(float want) { if (Math.Abs(want - z) < nz) { nz = Math.Abs(want - z); bz = want; } }
        foreach (var r in W.Data.Building.RoomsAt(W.S.Stage)) if (x > r.X0 - 0.3f && x < r.X1 + 0.3f && z > r.Z0 - 0.3f && z < r.Z1 + 0.3f) { X(r.X0 + hw); X(r.X1 - hw); Z(r.Z0 + hd); Z(r.Z1 - hd); }
        foreach (var f in W.S.Furniture)
        {
            if (f.Id == _held) continue;
            var fd = W.Data.F(f.Def); if (fd.Wall || fd.Walkable) continue;
            var (x0, z0, x1, z1) = Nav.Footprint(f, fd);
            if (z + hd > z0 && z - hd < z1) { X(x0 - hw); X(x1 + hw); if (f.Rot == _rot) Z(f.Z); }
            if (x + hw > x0 && x - hw < x1) { Z(z0 - hd); Z(z1 + hd); if (f.Rot == _rot) X(f.X); }
        }
        return (bx, bz);
    }

    /// <summary>Finds the nearest wall and turns the picture to face into the room.</summary>
    private (float, float, int) OnWall(FurnitureDef d, float x, float z)
    {
        float best = 99, bx = x, bz = z; int rot = _rot;
        foreach (var r in W.Data.Building.RoomsAt(W.S.Stage))
        {
            if (x < r.X0 - 0.8f || x > r.X1 + 0.8f || z < r.Z0 - 0.8f || z > r.Z1 + 0.8f) continue;
            float h = d.D / 2, w = d.W / 2, cx = Math.Clamp(x, r.X0 + w, r.X1 - w), cz = Math.Clamp(z, r.Z0 + w, r.Z1 - w);
            foreach (var (a, px, pz, q) in new[] { (Math.Abs(x - r.X0), r.X0 + h, cz, 1), (Math.Abs(r.X1 - x), r.X1 - h, cz, 3), (Math.Abs(z - r.Z0), cx, r.Z0 + h, 0), (Math.Abs(r.Z1 - z), cx, r.Z1 - h, 2) })
                if (a < best) { best = a; bx = px; bz = pz; rot = q; }
        }
        return (bx, bz, rot);
    }

    private void Mark(Vector3 mid, FurnitureDef d, int rot, ShaderMaterial m)
    {
        var size = new Vector3(d.W, Math.Max(d.H, 0.02f), d.D) * 1.01f;
        _mark.Visible = true;
        _mark.GlobalTransform = new Transform3D(new Basis(Vector3.Up, rot * Mathf.Pi / 2).ScaledLocal(size), mid);
        _mark.MaterialOverride = m;
        _mark.SetInstanceShaderParameter(Names.Of("size"), size);
    }

    private void Point(Vector3 from, Vector3 dir)
    {
        _ghost.Visible = false; _mark.Visible = false; _over = 0;
        float near = 99;
        foreach (var f in W.S.Furniture)
        {
            var d = W.Data.F(f.Def);
            var inv = FurnitureView.At(f, d).AffineInverse();
            if (Play.Aim.Box(inv * from, inv.Basis * dir, new Vector3(-d.W / 2, 0, -d.D / 2), new Vector3(d.W / 2, d.H, d.D / 2)) is { } t && t < near - (d.Walkable && !d.Wall ? 0 : 0.02f)) { near = t; _over = f.Id; }
        }
        if (_over == 0) return;
        var o = W.FurnitureById(_over)!; var od = W.Data.F(o.Def);
        Mark(FurnitureView.At(o, od) * new Vector3(0, od.H / 2, 0), od, o.Rot, _pick);
    }

    // For controllers.
    public override bool Turns => true;
    public override bool Hands => true;
    public override bool Grip => _over != 0;
    public override void Again() => _toolsNow = "?";
    /// <summary>A piece of furniture hangs on the pointer.</summary>
    public bool Holding => _held != 0 || _buy != "";

    private void Tools(string def)
    {
        string text = def != "" ? _no?.ToString() ?? (_buy != "" ? T("build.click-to-place-it-here", W.Data.F(def).Name, W.Data.F(def).Price) : T("build.click-to-put-it-down", W.Data.F(def).Name)) : _over != 0 && W.FurnitureById(_over) is { } o ? T("build.click-to-move-it", W.Data.F(o.Def).Name) : T("build.choose-something-to-buy-or");
        if (_text.Text != text) { _text.Text = text; _text.AddThemeColorOverride("font_color", def != "" && _no != null ? Ui.Coral : Ui.Soft); }
        string now = def + "|" + _held;
        if (now == _toolsNow) return;
        _toolsNow = now;
        Ui.Clear(_tools);
        if (def == "")
        {
            _tools.AddChild(Ui.Row(7, Pad.Active ? new PadCap("R", 24) : Hud.Key("WASD"), Ui.Label(T("build.move-the-view"), 15, Ui.Soft)));
            _tools.AddChild(Pad.Active ? Ui.Row(7, new PadCap("LB", 24), new PadCap("RB", 24), Ui.Label(T("common.turn"), 15, Ui.Soft)) : Ui.Row(7, Hud.Key("Q"), Hud.Key("E"), Ui.Label(T("common.turn"), 15, Ui.Soft)));
            return;
        }
        _tools.AddChild(Ui.Button(T("build.turn", Pad.Active ? Pad.Word("X") : Controls.KeyName("rotate")), () => _rot = _rot + 1 & 3, "", "rotate"));
        if (_held != 0) _tools.AddChild(Ui.Button(T("build.sell-for", W.Data.F(def).Price / 2), Sell, "danger"));
        _tools.AddChild(Ui.Button(T("common.cancel"), () => { Let(); ShowShop(); }));
    }
}
