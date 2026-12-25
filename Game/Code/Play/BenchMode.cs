using Godot;
using PCShop.Sim;
using PCShop.UI;
using PCShop.View;

namespace PCShop.Play;

/// <summary>Working on a PC at the workbench: parts go in and out by hand, with screws, cables and thermal paste. What is wrong shows in what the PC does.</summary>
public partial class BenchMode(int bench) : Mode
{
    private Pc? Pc => W.PcOn(bench);
    private PcStand? Stand => G.View.Stands.GetValueOrDefault(bench);
    private PcModel? Model => Stand?.Model;
    private Transform3D _frame;
    private float _yaw = 0.20f, _pitch = 0.24f, _far = 1.12f;
    private Vector3 _to, _toNow, _eyeNow;
    private Vector2 _look;
    private bool _drag;
    /// <summary>The loose part chosen for installing, or 0.</summary>
    private int _pick;
    private (string Kind, string Id) _over;
    private bool _air;
    private double _wait, _gauge;
    private readonly List<MeshInstance3D> _marks = [];
    private ShaderMaterial _good = null!, _warn = null!, _part = null!, _ring = null!;
    private VBoxContainer _side = null!;
    private HBoxContainer _tray = null!;
    private PanelContainer _trayCard = null!, _tip = null!;
    private Label _tipName = null!, _tipLeft = null!, _tipRight = null!;
    private Control _tipLeftRow = null!, _tipRightRow = null!;
    private PasteGauge _paste = null!;
    private string _sideNow = "", _trayNow = "";
    public override float Side => 424;

    public override void Enter()
    {
        base.Enter();
        var f = W.FurnitureById(bench)!;
        _frame = FurnitureView.At(f, W.Data.F(f.Def));
        var spot = W.WorkSpot(f);
        G.P.Position = new Vector3(spot.X, 0, spot.Z);
        G.P.Yaw = MathF.Atan2(-spot.DirX, -spot.DirZ); G.P.Pitch = -0.3f;
        ShaderMaterial Tint(Color c, float fill) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/mark.gdshader"), RenderPriority = 5 }; m.SetShaderParameter("tint", c); m.SetShaderParameter("fill", fill); return m; }
        _good = Tint(Ui.Teal, 0.22f); _warn = Tint(Ui.Gold, 0.10f); _part = Tint(Colors.White, 0.05f); _ring = Tint(Ui.Teal, 0.55f);
        _to = _toNow = Middle; _eyeNow = Eye;
        G.P.HoldCamera(_eyeNow, _toNow, Fov);

        _side = Ui.Col(12);
        var side = Ui.Card(Ui.Scroll(_side), 20, new Color(Ui.Panel, 0.94f), Ui.Line, 14);
        side.SetAnchorsPreset(Control.LayoutPreset.RightWide);
        side.OffsetLeft = -424; side.OffsetRight = -20; side.OffsetTop = 130; side.OffsetBottom = -24;
        Panel.AddChild(side);
        _tray = Ui.Row(8);
        var scroll = new ScrollContainer { VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(0, 112) };
        scroll.AddChild(_tray);
        _trayCard = Ui.Card(Ui.Col(6, Ui.Label(T("bench.parts-on-the-bench"), 15, Ui.Soft), scroll), 12, new Color(Ui.Panel, 0.92f), Ui.Line, 12);
        _trayCard.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        _trayCard.OffsetLeft = 22; _trayCard.OffsetRight = -444; _trayCard.OffsetTop = -186; _trayCard.OffsetBottom = -24;
        Panel.AddChild(_trayCard);
        _tipName = Ui.Label("", 18, null, true); _tipLeft = Ui.Label("", 15); _tipRight = Ui.Label("", 15);
        _tip = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _tip.AddThemeStyleboxOverride("panel", Ui.Box(new Color(0.03f, 0.038f, 0.043f, 0.93f), 9, new Color(1, 1, 1, 0.13f), 1, 12, 7));
        _tip.AddChild(Ui.Col(3, _tipName, _tipLeftRow = Ui.Row(7, Ui.Icon("mouse-left", 20), _tipLeft), _tipRightRow = Ui.Row(7, Ui.Icon("mouse-right", 20), _tipRight)));
        Panel.AddChild(_tip);
        Panel.AddChild(_paste = new PasteGauge { Visible = false });
        TipKeys();
    }

    public override void Leave() { base.Leave(); _air = false; }

    // ---- controllers

    public override bool Turns => true;
    public override bool Hands => Pc != null;
    public override bool Grip => _over.Kind != "";
    public override void Again() { _sideNow = _trayNow = "?"; TipKeys(); }

    private void TipKeys()
    {
        foreach (var (row, button, icon) in new[] { (_tipLeftRow, "A", "mouse-left"), (_tipRightRow, "X", "mouse-right") })
        {
            var old = row.GetChild(0); row.RemoveChild(old); old.QueueFree();
            Control key = Pad.Active ? new PadCap(button, 20) : Ui.Icon(icon, 20);
            row.AddChild(key); row.MoveChild(key, 0);
        }
    }

    /// <summary>Everything on the bench that can be reached from here: sockets for the chosen part, or parts, plugs, the panel and the button.</summary>
    public override IEnumerable<Vector2> Spots()
    {
        if (Stand is not { } stand) yield break;
        var pc = Pc; var model = Model;
        foreach (var (unit, g) in stand.Tray) if (Seen(g.Node.GlobalTransform, g.Size, (from, dir) => stand.PickLoose(from, dir) == unit) is { } p) yield return p;
        if (pc == null || model?.Layout is not { } l) yield break;
        if (_pick != 0)
        {
            foreach (var (_, at, _) in Sockets(pc, model)) { var o = at.Origin; if (!G.P.Camera.IsPositionBehind(o)) yield return G.P.Camera.UnprojectPosition(o); }
            yield break;
        }
        foreach (var (id, piece) in model.Parts) if (id != "case" && Seen(piece.Node.GlobalTransform, piece.Size, (from, dir) => model.Pick(from, dir)?.Id == id) is { } p) yield return p;
        if (!pc.PanelOn) foreach (var (id, plug) in model.Plugs) if (Seen(plug.Node.GlobalTransform, plug.Size, (from, dir) => model.Pick(from, dir) is { Kind: "plug" } hit && hit.Id == id) is { } p) yield return p;
        if (stand.Panel is { } leaning && Seen(leaning.Node.GlobalTransform, leaning.Size, (_, _) => true) is { } q) yield return q;
        if (l.Button is { } button) yield return G.P.Camera.UnprojectPosition(model.GlobalTransform * button);
    }

    // ---- camera

    private const float Fov = 44;
    /// <summary>Corners of the place where the work happens; nothing may stand in front of them.</summary>
    private static readonly Vector3[] Watch = [new(-0.70f, 0.95f, 0.36f), new(0.62f, 0.95f, 0.36f), new(-0.60f, 1.45f, 0.10f), new(0.50f, 1.45f, 0.10f), new(-0.1f, 1.1f, 0.1f)];

    private LaptopLayout.Pose? Lap => Model?.Laptop?.Now;
    /// <summary>The work lies flat on the table: a laptop that is turned over.</summary>
    private bool Lying => Lap == LaptopLayout.Pose.Turned;
    /// <summary>The PC, and the monitor beside it while the PC is running. A laptop has its own.</summary>
    private Vector3 Middle => _frame * (PcStand.PcAt + (Lap is { } pose ? new Vector3(0.04f, pose == LaptopLayout.Pose.Turned ? 0.01f : 0.095f, 0.02f) : new Vector3(Pc is { On: true } ? 0.29f : 0.06f, Model is { Layout: not null } m ? m.Size.Y * 0.47f : 0.12f, 0)));
    /// <summary>How far away one stands to see all of it.</summary>
    private float Back => Lap switch { LaptopLayout.Pose.Turned => 0.62f, LaptopLayout.Pose.Open => 0.76f, _ => Pc is { On: true } ? 1.26f : 1.12f };
    private string _poseNow = "";
    /// <summary>Bends over a laptop that lies on its back, and sits up again when it stands.</summary>
    private void Bend()
    {
        string pose = Lap?.ToString() ?? "";
        if (pose == _poseNow) return;
        if (Lap == LaptopLayout.Pose.Turned) _pitch = 0.98f; else if (Lap == LaptopLayout.Pose.Open) _pitch = 0.40f; else if (_poseNow != "") _pitch = 0.24f;
        if (Lap != null || _poseNow != "") { _to = Middle; _far = Back; _yaw = Lap == null ? 0.20f : 0.10f; }
        _poseNow = pose;
    }
    private Vector3 Eye => _to + _frame.Basis * (new Basis(Vector3.Up, _yaw + _look.X * -0.10f) * new Basis(Vector3.Right, -_pitch + _look.Y * 0.05f) * new Vector3(0, 0, _far));

    /// <summary>Used by the automated checks: looks at the work from a certain side.</summary>
    public void ViewFrom(float yaw, float pitch, float far) { (_yaw, _pitch, _far) = (yaw, pitch, far); _to = Middle; }

    private const float Low = 1.22f;
    /// <summary>Looks at the back of the PC while the leads go in; then the view returns to where it was.</summary>
    private double _peek;
    private (float Yaw, float Pitch, float Far, Vector3 To) _before;
    private void Peek(double seconds)
    {
        if (_peek <= 0) _before = (_yaw, _pitch, _far, _to);
        _peek = seconds;
        (_yaw, _pitch, _far) = (-1.02f, 0.34f, 0.92f); _to = _frame * (PcStand.PcAt + new Vector3(-0.17f, 0.17f, -0.02f));
    }
    private void PeekOver() { if (_peek <= 0) return; _peek = 0; (_yaw, _pitch, _far, _to) = _before; }

    private void Move(double delta)
    {
        if (_peek > 0) { if (_peek <= delta) PeekOver(); else _peek -= delta; }
        Bend();
        float k = 1 - MathF.Exp(-9 * (float)delta);
        var go = Names.Direction() * (float)delta;
        float turn = go.X, up = -go.Y;
        if (turn != 0 || up != 0) PeekOver();
        if (_peek <= 0) _yaw = Math.Clamp(_yaw + turn * 1.3f, -0.95f, 1.0f); _pitch = Math.Clamp(_pitch + up * 1.0f, -0.05f, Low);
        _toNow = _toNow.Lerp(_to, k); _eyeNow = _eyeNow.Lerp(Eye, k);
        // The panel covers the right side: slide the camera so that the work sits in the middle of what is left.
        float half = MathF.Tan(Mathf.DegToRad(Fov / 2));
        var right = (_toNow - _eyeNow).Cross(Vector3.Up).Normalized() * (Side / G.GetViewport().GetVisibleRect().Size.Y * half * _eyeNow.DistanceTo(_toNow));
        G.P.MoveHeld(_eyeNow + right, _toNow + right);
        Unblock(bench, _eyeNow + right, [.. Watch.Select(w => _frame * w)]);
    }

    private void Zoom(float by)
    {
        float was = _far;
        float close = Lap != null ? 0.20f : 0.34f;
        _far = Math.Clamp(_far * (1 + by), close, 1.35f);
        if (by < 0 && !OverPanel())
        {
            // Closer to what is under the pointer.
            var (from, dir) = Pointer();
            var plane = Table(-0.03f);
            if (plane.IntersectsRay(from, dir) is { } hit) { var local = _frame.AffineInverse() * hit; local = new Vector3(Math.Clamp(local.X, -0.75f, 0.75f), Math.Clamp(local.Y, 0.93f, 1.42f), Math.Clamp(local.Z, -0.2f, 0.3f)); _to = _to.Lerp(_frame * local, 1 - _far / was); }
        }
        else _to = _to.Lerp(Middle, Math.Clamp((_far - close) / (Back - close), 0, 1) * 0.5f);
    }

    /// <summary>The plane one works on: the open side of a PC, or the table for a laptop that is turned over.</summary>
    private Plane Table(float deep) => Lying ? new Plane(Vector3.Up, _frame * (PcStand.PcAt + new Vector3(0, 0.015f, 0))) : new Plane(_frame.Basis.Z.Normalized(), _frame * new Vector3(0, 0, deep));

    // ---- mouse

    public override void Input(InputEvent e)
    {
        if (e is InputEventMouseMotion move)
        {
            var s = G.GetViewport().GetVisibleRect().Size;
            if (_drag) { PeekOver(); _yaw = Math.Clamp(_yaw - move.Relative.X * 0.005f, -0.95f, 1.0f); _pitch = Math.Clamp(_pitch + move.Relative.Y * 0.004f, -0.05f, Low); }
            _look = new Vector2(move.Position.X / s.X - 0.5f, move.Position.Y / s.Y - 0.5f) * 2;
            return;
        }
        if (e is InputEventMouseButton b)
        {
            if (b.ButtonIndex == MouseButton.Middle) { _drag = b.Pressed; return; }
            if (!b.Pressed) { if (b.ButtonIndex == MouseButton.Left) _wait = 0; return; }
            if (b.ButtonIndex == MouseButton.WheelUp) Zoom(-0.12f);
            else if (b.ButtonIndex == MouseButton.WheelDown) Zoom(0.13f);
            else if (b.ButtonIndex == MouseButton.Left) Click(false);
            else if (b.ButtonIndex == MouseButton.Right) Click(true);
            return;
        }
        if (e.IsActionPressed("use") || e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Space }) Next();
    }

    private bool Do(Op op, int a = 0, int b = 0, string s = "", float x = 0) => G.Do(op, a, b, 0, x, 0, s);

    private void Click(bool right)
    {
        if (Pc is not { } pc) { if (_over.Kind == "loose" && !right) Choose(int.Parse(_over.Id)); return; }
        if (_pick != 0)
        {
            if (right) { _pick = 0; return; }
            if (_over.Kind == "slot") { Install(_over.Id); return; }
            if (_over.Kind == "loose") { int u = int.Parse(_over.Id); if (u == _pick) Install(""); else Choose(u); return; }
            if (_over.Kind == "") return;
            _pick = 0;
        }
        switch (_over.Kind)
        {
            case "loose": if (right) Away(int.Parse(_over.Id)); else Choose(int.Parse(_over.Id)); break;
            case "panel": Do(Op.Panel, pc.Id); break;
            case "power": Switch(pc); break;
            case "plug": Do(Op.Cable, pc.Id, s: _over.Id); break;
            case "part":
                if (_air) return;
                string slot = _over.Id;
                if (pc.Part(slot) is not { } part) return;
                if (right) TakeOut(pc, slot, part);
                else if (slot == "cpu" && !pc.Has("cooler")) { if (pc.PasteOld) Do(Op.CleanPaste, pc.Id); }
                else if (PcRules.NeedsScrews(slot) && !part.Screwed) Do(Op.Screw, pc.Id, s: slot);
                break;
        }
    }

    /// <summary>The power button. Before it does anything, the PC needs a screen, a keyboard and power.</summary>
    private void Switch(Pc pc) => Do(Connected(pc) ? Op.Power : Op.Link, pc.Id);
    private bool Connected(Pc pc) => pc.Linked || W.Laptop(pc);

    /// <summary>One step towards taking a part out: pull its plug, undo its screws, lift it out.</summary>
    private void TakeOut(Pc pc, string slot, PcPart part)
    {
        if (slot == "cpu" && !pc.Has("cooler") && pc.Paste > 0) { Do(Op.CleanPaste, pc.Id); return; }
        // In a laptop the battery is unplugged before anything else inside is touched.
        if (W.Laptop(pc) && slot is "ramA" or "m2a" or "cooler" && pc.Cables.Contains("batt")) { Do(Op.Cable, pc.Id, s: "batt"); return; }
        foreach (string c in pc.Cables.ToArray())
            if (c == slot || slot == "cooler" && c == "cpufan" || slot == "battery" && c == "batt" || slot == "gpu" && c == "gpu" || slot is "psu" or "motherboard" && c is "atx" or "eps" || slot == "psu" && c == "gpu") { Do(Op.Cable, pc.Id, s: c); return; }
        if (part.Screwed && PcRules.NeedsScrews(slot) && !W.HasTool("driver")) { Do(Op.Screw, pc.Id, s: slot); return; }
        Do(Op.Uninstall, pc.Id, s: slot);
    }

    /// <summary>Turns a laptop so that the place for this part can be reached: screen and keyboard from above, everything else from below.</summary>
    private void TurnFor(Pc pc, int unit)
    {
        if (!W.Laptop(pc) || pc.Busy != "" || W.Data.P(W.U(unit).Product) is not { } p || PcRules.SlotsFor(p).FirstOrDefault() is not { } slot || W.Reach(pc, slot) || W.FitProblem(pc, slot, p) != null) return;
        if (pc.On) Do(Op.Power, pc.Id);
        Do(Op.Panel, pc.Id);
    }

    private void Choose(int unit)
    {
        if (_pick == unit) { Install(""); return; }
        _pick = unit; _air = false;
        App.I.Sound.Play("part-take");
        if (Pc is { } pc) TurnFor(pc, unit);
    }

    private void Install(string slot)
    {
        if (Pc is not { } pc || _pick == 0) return;
        if (Do(Op.Install, pc.Id, _pick, slot)) _pick = 0;
    }

    /// <summary>Takes a loose part along, or recycles a customer's old one.</summary>
    private void Away(int unit)
    {
        if (!W.HasUnit(unit)) return;
        G.Do(Op.TrayTake, bench, unit, W.U(unit).Supplier == "customer" || W.U(unit).Defect == Defect.Dead ? 1 : 0);
        if (_pick == unit) _pick = 0;
    }

    /// <summary>The obvious next step for people who like the keyboard.</summary>
    private void Next()
    {
        if (Pc is not { } pc) return;
        if (_pick != 0) { Install(""); return; }
        if (pc.Busy != "") return;
        if (Swap(pc) is { } makesRoom)
        {
            if (pc.On) Do(Op.Power, pc.Id); else if (!W.Reach(pc, makesRoom)) Do(Op.Panel, pc.Id); else TakeOut(pc, makesRoom, pc.Part(makesRoom)!);
            return;
        }
        if (W.Laptop(pc) && pc.PanelOn && Wanted(pc) is > 0 and var above && World.FromAbove(PcRules.SlotsFor(W.Data.P(W.U(above).Product)).First())) { if (pc.On) Do(Op.Power, pc.Id); else Choose(above); return; }
        if (pc.Has("case") && pc.PanelOn && Wanted(pc) != 0) { if (pc.On) Do(Op.Power, pc.Id); else Do(Op.Panel, pc.Id); return; }
        if (!pc.PanelOn && !pc.On)
        {
            if (pc.Parts.Find(p => PcRules.NeedsScrews(p.Slot) && !p.Screwed) is { } loose) { Do(Op.Screw, pc.Id, s: loose.Slot); return; }
            if (Wanted(pc) is > 0 and var part)
            {
                string slot = PcRules.SlotsFor(W.Data.P(W.U(part).Product)).First();
                if (slot == "cooler" && pc.PasteOld) Do(Op.CleanPaste, pc.Id);
                else if (slot == "cooler" && pc.Paste < 0.6) { Do(Op.Paste, pc.Id, x: 1); _gauge = 1.2; }
                else if (W.Laptop(pc) && slot is "ramA" or "m2a" or "cooler" && pc.Cables.Contains("batt")) Do(Op.Cable, pc.Id, s: "batt");
                else Choose(part);
                return;
            }
            if (W.CablesNeeded(pc).Find(c => !pc.Cables.Contains(c)) is { } cable) { Do(Op.Cable, pc.Id, s: cable); return; }
            Do(Op.Panel, pc.Id);
            return;
        }
        // Everything is in: does it run?
        if (!pc.On) { if (pc.Tested && W.Check(G.S.Me, new Cmd(Op.FinishJob, pc.Id)) == null) Do(Op.FinishJob, pc.Id); else Switch(pc); return; }
        if (pc.Code is "A2" or "FF" && pc.Os is "none" or "corrupt") { Do(Op.InstallOs, pc.Id); return; }
        if (pc.Code == "FF" && pc.Os == "virus") { Do(Op.CleanOs, pc.Id); return; }
        if (pc.Code == "FF" && !pc.Tested) { Do(Op.StressTest, pc.Id); return; }
        if (pc.Code == "FF" && W.JobById(pc.Job) is { } job && W.Unfinished(job, pc).TrueForAll(t => t.Is("pc.switch-it-off"))) { Do(Op.Power, pc.Id); return; }
        G.Hud.Toast(Meaning(pc)?.Text is { Length: > 0 } hint ? hint : T("bench.look-for-the-fault-the"), "info");
    }

    /// <summary>The loose part to build in next, or 0. New parts come before a customer's old ones, and nobody wants extras in a PC that only needs a repair.</summary>
    private int Wanted(Pc pc) => W.TrayOf(bench).Where(u => Fits(pc, u).Count > 0 && (W.JobById(pc.Job) is not { } job || job.Kind == "build" || W.Data.P(W.U(u).Product).Category switch
    {
        "fan" => false, "ram" => !pc.Has("ramA") || job.NeedRam > W.RamOf(pc), "mobile" => true, "ssd" or "hdd" => W.StorageOf(pc) == 0 || job.NeedSsd > W.StorageOf(pc), _ => true,
    })).OrderBy(u => W.U(u).Supplier == "customer" ? 1 : 0).FirstOrDefault();

    /// <summary>A customer's part that has to make room for a new one lying ready on the bench, or null.</summary>
    private string? Swap(Pc pc)
    {
        if (W.JobById(pc.Job) is not { Kind: not "build" }) return null;
        foreach (int u in W.TrayOf(bench))
        {
            if (W.U(u).Supplier == "customer" || Fits(pc, u).Count > 0) continue;
            var p = W.Data.P(W.U(u).Product);
            foreach (string s in PcRules.SlotsFor(p)) if (pc.Part(s) is { } old && W.HasUnit(old.Unit) && W.U(old.Unit).Supplier == "customer" && W.FitsInstead(pc, s, p)) return s;
        }
        return null;
    }

    /// <summary>Slots this part could go into right now.</summary>
    private List<string> Fits(Pc pc, int unit) { var p = W.Data.P(W.U(unit).Product); return [.. PcRules.SlotsFor(p).Where(s => W.FitProblem(pc, s, p) == null)]; }

    // ---- every frame

    public override void Frame(double delta)
    {
        if (W.FurnitureById(bench) == null) { G.LeaveMode(); return; }
        if (Stand is not { } stand) return;
        Move(delta);
        if (_pick != 0 && !W.TrayOf(bench).Contains(_pick)) _pick = 0;
        foreach (var m in _marks) m.Visible = false;
        int used = 0;
        void Mark(Transform3D at, Vector3 size, ShaderMaterial look)
        {
            if (used >= _marks.Count) { var n = new MeshInstance3D { Mesh = new BoxMesh { Size = Vector3.One }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(n); _marks.Add(n); }
            var k = _marks[used++];
            k.Visible = true; k.MaterialOverride = look;
            k.GlobalTransform = new Transform3D(at.Basis.Orthonormalized().ScaledLocal(size), at.Origin);
            k.SetInstanceShaderParameter(Names.Of("size"), size);
        }
        var (from, dir) = Pointer();
        _over = ("", "");
        var pc = Pc; var model = Model;
        bool free = !OverPanel() && !stand.Turning;
        if (free)
        {
            if (_pick != 0 && pc != null && model?.Layout != null) Slots(pc, model, from, dir, Mark);
            else if (_pick != 0 && pc != null && Fits(pc, _pick).Contains("case")) { _over = ("slot", "case"); Mark(_frame * new Transform3D(Basis.Identity, PcStand.PcAt + new Vector3(0, 0.005f, 0)), new Vector3(0.46f, 0.01f, 0.24f), _good); }
            int loose = stand.PickLoose(from, dir);
            float far = loose != 0 ? from.DistanceTo(stand.Tray[loose].Node.GlobalPosition) : float.MaxValue;
            if (_over.Kind == "" && model?.Pick(from, dir) is { } hit && hit.Far < far) _over = (hit.Kind, hit.Id);
            else if (_over.Kind == "" && loose != 0) _over = ("loose", loose.ToString());
            if (_over.Kind == "" && stand.Panel is { } leaning) { var inv = leaning.Node.GlobalTransform.AffineInverse(); if (Aim.Box(inv * from, inv.Basis * dir, -leaning.Size / 2, leaning.Size / 2) != null) { _over = ("panel", ""); Mark(leaning.Node.GlobalTransform, leaning.Size + Vector3.One * 0.004f, _part); } }
            if (model?.Layout is { Button: { } at })
            {
                // The power button: on top of the case, or above the keyboard of a laptop.
                var button = model.GlobalTransform * new Transform3D(Basis.Identity, at);
                var inv = button.AffineInverse(); var reach = Lap != null ? new Vector3(0.011f, 0.004f, 0.008f) : new Vector3(0.017f, 0.012f, 0.017f);
                if (_pick == 0 && Aim.Box(inv * from, inv.Basis * dir, -reach, reach) != null) { _over = ("power", ""); Mark(button, reach * 1.6f, _ring); }
            }
        }
        // What the pointer is over, and sockets that still wait for a plug.
        if (_over.Kind == "part" && model!.Parts.TryGetValue(_over.Id, out var piece) && _over.Id != "case") Mark(piece.Node.GlobalTransform, piece.Size + Vector3.One * 0.004f, _part);
        if (_over.Kind == "loose" && stand.Tray.TryGetValue(int.Parse(_over.Id), out var item)) Mark(item.Node.GlobalTransform, item.Size + Vector3.One * 0.006f, _part);
        if (_pick != 0 && stand.Tray.TryGetValue(_pick, out var chosen)) Mark(chosen.Node.GlobalTransform, chosen.Size + Vector3.One * 0.008f, _good);
        if (_over.Kind == "panel" && model!.Parts.TryGetValue("panel", out var closed)) Mark(closed.Node.GlobalTransform, closed.Size + Vector3.One * 0.004f, _part);
        if (_over.Kind == "plug" && model!.Plugs.TryGetValue(_over.Id, out var plug)) Mark(plug.Node.GlobalTransform, plug.Size, _ring);
        if (pc is { PanelOn: false, On: false } && model?.Layout != null && _pick == 0)
            foreach (string c in W.CablesNeeded(pc))
                if (!pc.Cables.Contains(c) && model.Seat(c) is { } seat) Mark(model.GlobalTransform * new Transform3D(Basis.Identity, seat), _over == ("plug", c) ? new Vector3(0.022f, 0.022f, 0.004f) : Lying ? new Vector3(0.020f, 0.010f, 0.003f) : new Vector3(0.016f, 0.016f, 0.003f), _warn);
        Hold(delta, pc, free);
        ShowTip(pc);
        ShowSide(pc);
        ShowTray(pc);
    }

    private void Slots(Pc pc, PcModel model, Vector3 from, Vector3 dir, Action<Transform3D, Vector3, ShaderMaterial> mark)
    {
        float near = float.MaxValue;
        var boxes = Sockets(pc, model);
        foreach (var (s, t, size) in boxes)
        {
            var inv = t.AffineInverse();
            var grow = size / 2 + Vector3.One * 0.006f;
            if (Aim.Box(inv * from, inv.Basis * dir, -grow, grow) is { } far && far < near) { near = far; _over = ("slot", s); }
        }
        foreach (var (s, t, size) in boxes) mark(t, size, _over == ("slot", s) ? _good : _warn);
    }

    /// <summary>The places in the case where the chosen part could go.</summary>
    private List<(string Slot, Transform3D At, Vector3 Size)> Sockets(Pc pc, PcModel model)
    {
        var p = W.Data.P(W.U(_pick).Product);
        var boxes = new List<(string, Transform3D, Vector3)>();
        foreach (string s in Fits(pc, _pick))
        {
            Aabb box = default; bool first = true;
            var frame = new Transform3D(Lap != null && s == "display" ? LaptopLayout.Leaning : Basis.Identity, Vector3.Zero); var back = frame.AffineInverse();
            foreach (var (m, at) in model.Layout!.Place(s, p, model.Have)) { var a = back * at * Models.Get(m).GetAabb(); box = first ? a : box.Merge(a); first = false; }
            if (!first) boxes.Add((s, model.GlobalTransform * frame * new Transform3D(Basis.Identity, box.GetCenter()), box.Size + Vector3.One * 0.004f));
        }
        return boxes;
    }

    private bool OverPanel()
    {
        if (Pointed != null) return false;
        return G.GetViewport().GuiGetHoveredControl() is { } c && c != Panel && Panel.IsAncestorOf(c) && c.MouseFilter != Control.MouseFilterEnum.Ignore;
    }

    /// <summary>Things done while the button is held: thermal paste and compressed air.</summary>
    private void Hold(double delta, Pc? pc, bool free)
    {
        bool down = Godot.Input.IsMouseButtonPressed(MouseButton.Left) || _holding;
        bool onCpu = pc != null && _over == ("part", "cpu") && !pc.Has("cooler") && !pc.PasteOld && !pc.PanelOn && !pc.On && _pick == 0 && !_air;
        if (_wait > 0) _wait -= delta;
        if (onCpu && down && _wait <= 0) { Do(Op.Paste, pc!.Id, x: 0.12f); _wait = 0.12; }
        if (onCpu) _gauge = 1.2; else if (_gauge > 0) _gauge -= delta;
        _paste.Visible = _gauge > 0 && pc != null && (pc.Has("cpu") || Lying) && !pc.Has("cooler") && Model?.Layout != null;
        if (_paste.Visible) { _paste.Amount = (float)pc!.Paste; _paste.Old = pc.PasteOld; _paste.QueueRedraw(); var c = G.P.Camera.UnprojectPosition(Model!.GlobalTransform * Model.Layout!.Paste); _paste.Position = c + new Vector2(60, -90); }
        if (_air && down && free && pc != null && _wait <= 0)
        {
            _wait = 0.30;
            if (pc.PanelOn || pc.On) { Do(Op.Dust, pc.Id); _wait = 1.2; return; }
            App.I.Sound.Play("air", Model?.GlobalPosition);
            var (from, dir) = Pointer();
            var plane = Table(0.04f);
            if (plane.IntersectsRay(from, dir) is { } hit) Stand!.Puff(_frame.AffineInverse() * hit);
            if (pc.Dust >= 0.02) G.Do(Op.Dust, pc.Id); else { _air = false; _sideNow = ""; G.Hud.Toast(T("bench.it-is-clean"), "good", "wind"); }
        }
    }
    /// <summary>Set by automated checks to hold the button down.</summary>
    private bool _holding = false;

    // ---- words

    private string NameOf(string slot, Pc pc) => W.PartOf(pc, slot)?.Name ?? PcRules.SlotName(slot).ToString();

    private void ShowTip(Pc? pc)
    {
        string name = "", left = "", right = "";
        switch (_over.Kind)
        {
            case "slot": name = PcRules.SlotName(_over.Id).ToString(); left = T("bench.install", W.Data.P(W.U(_pick).Product).Model); right = T("bench.not-this-part"); break;
            case "loose":
                int unit = int.Parse(_over.Id);
                if (!W.HasUnit(unit)) break;
                var u = W.U(unit); name = W.Data.P(u.Product).Name;
                left = pc == null ? "" : _pick == unit ? T("bench.install-it-in-the-first") : T("bench.choose-it"); right = u.Supplier == "customer" ? T("bench.recycle-it") : T("bench.take-it-along");
                break;
            case "panel" when Lap != null: name = pc is { PanelOn: true } ? W.PartOf(pc, "case")!.Name : T("bench.bottom-cover"); left = pc is { PanelOn: true } ? pc.On ? "" : T("bench.turn-it-over-and-open") : T("bench.put-it-back-on-and"); right = pc is { PanelOn: true, On: true } ? T("bench.switch-it-off-first") : ""; break;
            case "panel": name = T("bench.side-panel"); left = pc is { PanelOn: true } ? T("bench.take-it-off") : T("bench.put-it-back-on"); break;
            case "power": name = T("bench.power-button"); left = pc is { On: true } ? T("bench.switch-off") : pc != null && !Connected(pc) ? T("bench.connect-screen-keyboard-and-power") : T("bench.switch-on"); break;
            case "plug": name = PcRules.CableName(_over.Id).ToString(); left = pc!.Cables.Contains(_over.Id) ? T("bench.unplug-2") : T("bench.plug-in"); break;
            case "part" when pc != null && _air: name = T("bench.compressed-air"); left = T("bench.hold-to-blow-the-dust"); break;
            case "part" when pc?.Part(_over.Id) is { } part:
                string slot = _over.Id;
                name = NameOf(slot, pc);
                if (part.Loose) name += T("bench.looks-loose");
                if (W.HasUnit(part.Unit) && W.U(part.Unit).Defect == Defect.Dead && W.PartOf(pc, slot) is { Category: "mobile" } worn) name += worn.Spec.Kind switch { "PANEL" => T("bench.cracked"), "KEYS" => T("bench.tea-all-over-it"), "BATTERY" => T("bench.swollen"), _ => "" };
                if (!W.Reach(pc, slot)) break;
                if (W.Laptop(pc) && pc.On) { right = T("bench.switch-it-off-first"); break; }
                if (slot == "cpu" && !pc.Has("cooler")) { left = pc.PasteOld ? T("bench.wipe-off-the-old-paste") : T("bench.hold-to-apply-thermal-paste"); right = pc.Paste > 0 ? T("bench.wipe-off-the-paste") : T("bench.take-it-out"); break; }
                if (PcRules.NeedsScrews(slot) && !part.Screwed) left = T("bench.tighten-the-screws");
                if (W.Laptop(pc) && slot is "ramA" or "m2a" or "cooler" && pc.Cables.Contains("batt")) { right = T("bench.unplug-the-battery-first"); break; }
                string? plugged = pc.Cables.Find(c => c == slot || slot == "cooler" && c == "cpufan" || slot == "battery" && c == "batt" || slot is "psu" or "motherboard" && c is "atx" or "eps" || slot == "psu" && c == "gpu");
                right = slot == "case" && (pc.Parts.Count > 1 || Lap != null) ? "" : plugged != null ? T("bench.unplug", PcRules.CableName(plugged)) : part.Screwed && PcRules.NeedsScrews(slot) && !W.HasTool("driver") ? T("bench.undo-the-screws") : T("bench.take-it-out");
                break;
        }
        _tip.Visible = name != "" && !_drag;
        if (!_tip.Visible) return;
        if (_tipName.Text != name) _tipName.Text = name;
        if (_tipLeft.Text != left) _tipLeft.Text = left;
        if (_tipRight.Text != right) _tipRight.Text = right;
        _tipLeftRow.Visible = left != ""; _tipRightRow.Visible = right != "";
        _tip.ResetSize();
        var at = At + new Vector2(22, 18);
        var room = G.GetViewport().GetVisibleRect().Size;
        _tip.Position = new Vector2(Math.Min(at.X, room.X - _tip.Size.X - 12), Math.Min(at.Y, room.Y - _tip.Size.Y - 12));
    }

    private void ShowTray(Pc? pc)
    {
        var units = W.TrayOf(bench).Where(W.HasUnit).ToList();
        string now = string.Join(",", units) + "|" + _pick + "|" + string.Join(",", pc?.Parts.Select(p => p.Slot) ?? []);
        if (now == _trayNow) return;
        _trayNow = now;
        _trayCard.Visible = units.Count > 0;
        Ui.Clear(_tray);
        foreach (int u in units)
        {
            var p = W.Data.P(W.U(u).Product);
            bool old = W.U(u).Supplier == "customer", fits = pc != null && Fits(pc, u).Count > 0;
            var b = new Button { CustomMinimumSize = new Vector2(132, 104), FocusMode = Control.FocusModeEnum.None, TooltipText = p.Name + "\n" + SpecText.Short(p) + (old ? (pc != null && W.Laptop(pc) ? T("bench.taken-out-of-the-laptop") : T("bench.taken-out-of-the-pc")) : "") };
            if (u == _pick) b.AddThemeStyleboxOverride("normal", Ui.Box(new Color("17332f"), 8, Ui.Teal, 2, 8, 6));
            var photo = Ui.Photo(p.Id, 58); photo.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            var col = Ui.Col(2, photo, Ui.Line1(p.Model, 14, fits || pc == null ? Ui.Text : Ui.Faint, true).Centre()); col.MouseFilter = Control.MouseFilterEnum.Ignore;
            var pad = Ui.Pad(col, 8, 6); pad.MouseFilter = Control.MouseFilterEnum.Ignore; Ui.Full(pad); b.AddChild(pad);
            var away = Ui.IconButton(old ? "trash" : "hand", () => Away(u), old ? T("bench.recycle-it") : T("bench.take-it-along"), 15, Ui.Soft);
            away.SetAnchorsPreset(Control.LayoutPreset.TopRight); away.OffsetLeft = -31; away.OffsetRight = -1; away.OffsetTop = 1; away.OffsetBottom = 29;
            b.AddChild(away);
            away.AddToGroup("skip"); // with a controller: the second button on the part itself
            b.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) Away(u); };
            int unit = u;
            b.Pressed += () => { if (pc != null) Choose(unit); };
            _tray.AddChild(b);
        }
    }

    private Control Head(string text) => Ui.Row(10, Ui.Icon("wrench", 24, Ui.Teal), Ui.Label(text, 22, null, true, true).Wide(), Ui.IconButton("x", G.LeaveMode, T("common.leave", Controls.Back), 18, Ui.Soft));

    private void ShowSide(Pc? pc)
    {
        var h = W.HandOf(G.S.Me);
        string now = pc == null ? "none|" + string.Join(",", W.S.Jobs.Select(j => j.Id + j.Status + j.Pc + j.Staff)) + string.Join(",", W.S.Pcs.Select(p => p.Bench)) : $"{pc.Id}|{pc.On}|{pc.Linked}|{pc.PanelOn}|{pc.Busy}|{pc.Screen}|{pc.Os}|{pc.Tested}|{pc.Dust:0.0}|{_air}|{string.Join(",", pc.Cables)}|{string.Join(",", pc.Parts.Select(p => p.Slot + p.Unit + p.Screwed + p.Loose))}|{pc.PasteOld}{pc.Paste:0.0}";
        now += "#" + string.Join(",", h.Units) + "#" + W.StockVersion / 4;
        if (now == _sideNow) return;
        if (_sideNow.StartsWith("none") != (pc == null)) Pad.Restart(); // a PC came onto the bench or left it
        _sideNow = now;
        Ui.Clear(_side);
        if (h.Units.Count > 0) _side.AddChild(Ui.Button(T("bench.put-down-what-you-carry", h.Units.Count), () => { while (W.HandOf(G.S.Me).Units.Count > 0 && G.Do(Op.TrayPut, bench)) if (G.S.Net is { IsHost: false }) break; }, "main", "hand"));
        if (pc == null) { Jobs(); return; }
        var job = W.JobById(pc.Job);
        _side.AddChild(Head(pc.Name.ToString()));
        if (job != null)
        {
            bool late = job.DueDay < W.S.Day;
            _side.AddChild(Ui.Row(8, Ui.Chip(job.Kind switch { "build" => T("bench.new-pc"), "upgrade" => T("common.upgrade"), _ => T("bench.repair") }, Ui.Teal), Ui.Chip(late ? T("bench.late") : job.DueDay == W.S.Day ? T("bench.ready-by-today") : T("bench.ready-by-day", job.DueDay), late ? Ui.Bad : job.DueDay == W.S.Day ? Ui.Gold : Ui.Soft)));
            _side.AddChild(Ui.Label("“" + job.Story + "”", 16, new Color("d6dfe2"), false, true));
        }
        if (pc.Busy != "") { _side.AddChild(Ui.Card(Ui.Label(Busy(pc) + "…", 17, Ui.Teal, true, true), 12)); }
        else if (pc.On || !pc.Screen.Empty) _side.AddChild(Ui.Card(Ui.Col(6, Ui.Row(8, Ui.Icon("monitor", 18, pc.On ? Ui.Teal : Ui.Faint), Ui.Label(pc.On ? T("bench.running") : T("bench.what-it-did-last"), 15, Ui.Soft), Ui.Spring(), pc.Code is "" or "--" || W.Laptop(pc) ? null : Ui.Label(T("bench.code", pc.Code), 15, Ui.Gold, true)), Ui.Label(pc.Screen, 17, null, false, true), Meaning(pc)), 12));
        Buttons(pc);
        if (job != null) Left(job, pc);
        var low = Ui.Row(8, Ui.Button(T("bench.back-on-the-shelf"), () => { if (Do(Op.ShelvePc, pc.Id)) _pick = 0; }).Wide(), job != null ? Ui.Button(T("bench.finish"), () => Do(Op.FinishJob, pc.Id), "main", "check").Wide() : null);
        _side.AddChild(low);
        _side.AddChild(Pad.Active ? Ui.Row(7, new PadCap("LT", 19), new PadCap("RT", 19), Ui.Label(T("bench.closer"), 14, Ui.Faint), new PadCap("R", 19), Ui.Label(T("common.look-around"), 14, Ui.Faint), new PadCap("Y", 19), Ui.Label(T("common.next-step"), 14, Ui.Faint))
            : Ui.Label(T("bench.wheel-closer-middle-button-or"), 14, Ui.Faint, false, true));
    }

    /// <summary>What the code on the board means, like the card in the manual.</summary>
    private Label? Meaning(Pc pc)
    {
        bool Bad(string slot) => !W.Works(pc, slot);
        if (W.HasTool("tester") && W.Diagnose(pc) is { } said)
            return Ui.Label(T("bench.tester", said.Slot == "" ? said.Why : $"{NameOf(said.Slot, pc)} {said.Why}"), 15, Ui.Teal, false, true);
        if (W.HasTool("tester") && !pc.On && W.Simulate(pc).Boots) return Ui.Label(T("bench.tester-no-more-faults-switch"), 15, Ui.Teal, false, true);
        string t = W.Laptop(pc) ? pc.Code switch
        {
            "55" => T("bench.three-blinks-mean-memory-take"), "d6" => T("bench.it-starts-but-no-picture"), "A0" => T("bench.its-fan-does-not-turn"),
            "A2" when !W.Drive(pc) => T("bench.check-the-drive"), "A2" => T("bench.install-the-operating-system"), "FF" when pc.Os == "virus" => T("bench.run-a-malware-scan"), "FF" when Bad("display") => T("bench.the-screen-has-to-be"), "FF" when Bad("keyboard") => T("bench.the-keyboard-has-to-be"),
            "FF" when Bad("battery") || !pc.Cables.Contains("batt") => T("bench.look-at-the-battery-inside"), "FF" when pc.CpuTemp > 95 => T("bench.too-hot-dust-or-old"), "FF" when !pc.Tested => T("bench.run-the-benchmark-to-be"), _ => "",
        } : pc.Code switch
        {
            "--" => T("bench.no-power-check-the-big"), "00" => T("bench.check-the-8-pin-processor"), "55" => T("bench.take-the-memory-out-and"),
            "d6" => T("bench.check-the-graphics-card-pushed"), "A0" => T("bench.is-the-cooler-mounted-with"), "A2" when !W.Drive(pc) => T("bench.check-the-drive-and-its"), "A2" => T("bench.install-the-operating-system"),
            "FF" when pc.Os == "virus" => T("bench.run-a-malware-scan"), "FF" when pc.CpuTemp > 95 => T("bench.too-hot-dust-old-paste"), "FF" when !pc.Tested => T("bench.run-the-benchmark-to-be"), _ => "",
        };
        return t == "" ? null : Ui.Label(t, 15, Ui.Teal, false, true);
    }

    private void Buttons(Pc pc)
    {
        Button B(string text, string icon, Action act, bool can, bool main = false, string tip = "") { var b = Ui.Button(text, act, main ? "main" : "", icon).Wide(); b.Disabled = !can; b.TooltipText = tip; b.Alignment = HorizontalAlignment.Left; b.AddThemeFontSizeOverride("font_size", 16); return b; }
        bool idle = pc.Busy == "", picture = pc.On && idle && pc.Code is "A2" or "FF", runs = pc.On && idle && pc.Code == "FF";
        _side.AddChild(Ui.Row(8, Connected(pc) ? B(pc.On ? T("bench.switch-off") : T("bench.switch-on"), "power", () => Do(Op.Power, pc.Id), idle) : B(T("bench.connect"), "plug", () => Do(Op.Link, pc.Id), idle, pc.Has("case") && pc.PanelOn && !pc.Tested, T("bench.plug-in-the-screen-the")), B(pc.PanelOn ? W.Laptop(pc) ? T("bench.turn-over") : T("bench.open-it") : T("common.close-it"), "door", () => Do(Op.Panel, pc.Id), idle && pc.Has("case") && !(pc.On && W.Laptop(pc)), false, W.Laptop(pc) ? pc.On ? T("bench.switch-it-off-first") : T("bench.laptops-are-opened-from-below") : "")));
        _side.AddChild(Ui.Row(8, B(T("bench.install-system"), "disc", () => Do(Op.InstallOs, pc.Id), picture, pc.Os is "none" or "corrupt" && picture), B(T("bench.malware-scan"), "shield", () => Do(Op.CleanOs, pc.Id), runs, pc.Os == "virus" && runs)));
        var air = B(_air ? W.Laptop(pc) ? T("bench.air-hold-on-it") : T("bench.air-hold-on-pc") : T("bench.compressed-air"), "wind", () => { _air = !_air; _pick = 0; _sideNow = ""; }, idle);
        if (_air) air.AddThemeStyleboxOverride("normal", Ui.Box(new Color("17332f"), 8, Ui.Teal, 2, 14, 8));
        _side.AddChild(Ui.Row(8, B(T("bench.benchmark"), "gauge", () => Do(Op.StressTest, pc.Id), runs, runs && pc.Os == "ok" && !pc.Tested, T("bench.shows-points-and-temperatures-and")), air));
    }

    private void Left(PcJob job, Pc pc)
    {
        if (job.Kind != "repair")
        {
            var needs = Ui.Col(5, Ui.Label(T("bench.the-customer-wants"), 15, Ui.Soft));
            void Need(string text, bool ok) => needs.AddChild(Ui.Row(8, Ui.Icon(ok ? "check" : "minus", 16, ok ? Ui.Good : Ui.Faint), Ui.Label(text, 16, ok ? Ui.Text : Ui.Soft, false, true).Wide()));
            var r = W.Simulate(pc);
            if (job.NeedScore > 0) Need(T("bench.points-2", job.NeedScore, r.Boots ? T("bench.now", r.Score) : ""), r.Boots && r.Score >= job.NeedScore);
            if (job.NeedRam > 0) Need(T("bench.gb-of-memory", job.NeedRam), W.RamOf(pc) >= job.NeedRam);
            if (job.NeedSsd > 0) Need(T("bench.of-storage", World.SizeText(job.NeedSsd)), W.StorageOf(pc) >= job.NeedSsd);
            if (job.NeedColor != "") Need(T("bench.need-case", job.NeedColor == "white" ? T("colour.white") : T("colour.black")), W.PartOf(pc, "case") is { } k && k.Look.TryGetProperty("Color", out var col) && col.GetString() == job.NeedColor);
            var parts = pc.Parts.Where(p => W.HasUnit(p.Unit) && W.U(p.Unit).Supplier != "customer").Sum(p => W.PriceFor(W.U(p.Unit)));
            var room = job.Kind == "build" ? job.Budget - job.Labour : job.Budget;
            Need(T("bench.parts-for-up-to-now", room, parts), parts <= room);
            _side.AddChild(Ui.Card(needs, 12));
        }
        var todo = Ui.Col(5, Ui.Label(job.Kind == "repair" ? T("bench.before-you-hand-it-back") : T("bench.still-to-do"), 15, Ui.Soft));
        var list = W.Unfinished(job, pc);
        // For repairs the cause is not given away: only things one can see are listed.
        if (job.Kind == "repair") { list = [.. list.Where(t => t.Id is "pc.some-parts-are-not-screwed" or "pc.the-side-panel-is-open" or "pc.the-bottom-cover-is-off" or "pc.switch-it-off" || !pc.PanelOn && t.Is("pc.not-connected"))]; if (!W.Simulate(pc).Stable) list.Insert(0, Msg.T("bench.find-out")); else if (!pc.Tested) list.Insert(0, Msg.T("bench.test-it")); }
        foreach (var t in list.Take(8)) todo.AddChild(Ui.Row(8, Ui.Icon("minus", 16, Ui.Gold), Ui.Label(t, 16, null, false, true).Wide()));
        if (list.Count == 0) todo.AddChild(Ui.Row(8, Ui.Icon("check", 16, Ui.Good), Ui.Label(pc.Tested ? T("bench.everything-is-done") : T("bench.ready-a-benchmark-run-would"), 16, Ui.Good, false, true).Wide()));
        _side.AddChild(Ui.Card(todo, 12));
        Parts(job, pc);
    }

    /// <summary>Suggests parts from the shop's own stock and says where they are.</summary>
    private void Parts(PcJob job, Pc pc)
    {
        List<(string Slot, Unit U)> list = []; Msg missing = default;
        if (job.Kind == "build") { if (pc.Parts.Count + W.TrayOf(bench).Count < 8) list = W.PlanBuild(job, out missing) ?? []; }
        else if (job.Kind == "upgrade" && W.PlanRepair(job, pc, out missing) is { U: { } u } r) list = [(r.Slot, u)];
        list = [.. list.Where(x => !pc.Has(x.Slot) || job.Kind == "upgrade")];
        if (list.Count > 0 && !(job.Kind == "upgrade" && W.Unfinished(job, pc).All(t => !t.Is("pc.the-customer-wants"))))
        {
            var col = Ui.Col(6, Ui.Label(T("bench.parts-you-have-that-would"), 15, Ui.Soft));
            foreach (var (slot, unit) in list) { var p = W.Data.P(unit.Product); col.AddChild(Ui.Row(8, Ui.Photo(p.Id, 34), Ui.Col(-2, Ui.Line1(p.Name, 15, null, true), Ui.Line1(PickList.Where(W, p.Id), 13, Ui.Soft)).Wide())); }
            var goods = list.Select(x => x.U.Product).ToList();
            col.AddChild(Ui.Button(T("bench.take-this-list-along"), () => { G.Picks = new PickList(T("bench.parts-for", pc.Name), goods, bench, 0); G.LeaveMode(); }, "main", "list"));
            _side.AddChild(Ui.Card(col, 12));
        }
        else if (!missing.Empty) _side.AddChild(Ui.Card(Ui.Label(T("bench.not-in-stock-order-it", missing), 16, Ui.Gold, false, true), 12));
    }

    /// <summary>Nothing on the bench: choose a job.</summary>
    private void Jobs()
    {
        _side.AddChild(Head(T("bench.workbench")));
        var open = W.S.Jobs.Where(j => j.Status == "open" && j.Staff == 0 && (j.Pc == 0 || W.PcById(j.Pc) is { Bench: 0 })).OrderBy(j => j.DueDay).ThenBy(j => j.Id).ToList();
        if (open.Count == 0) { _side.AddChild(Ui.Label(T("bench.no-open-jobs-customers-bring"), 17, Ui.Soft, false, true)); return; }
        foreach (var j in open)
        {
            bool late = j.DueDay < W.S.Day;
            var c = Ui.Col(6, Ui.Row(8, Ui.Label(j.Customer, 18, null, true).Wide(), Ui.Chip(late ? T("bench.late") : j.DueDay == W.S.Day ? T("bench.today") : T("bench.day", j.DueDay), late ? Ui.Bad : j.DueDay == W.S.Day ? Ui.Gold : Ui.Soft)), Ui.Label(j.Title, 16, Ui.Teal, true, true), Ui.Label(j.Story, 15, Ui.Soft, false, true));
            c.AddChild(j.Kind == "build" && j.Pc == 0 ? Ui.Button(T("common.start-building"), () => G.Do(Op.StartJob, j.Id, bench), "main", "wrench") : Ui.Button(T("bench.put-it-on-the-bench"), () => G.Do(Op.BenchPc, j.Pc, bench), "main", "hand"));
            _side.AddChild(Ui.Card(c, 14));
        }
    }

    public override void Happened(SimEvent e)
    {
        if (e.Kind == "linked" && Pc?.Id == e.A) Peek(Leads.Seconds + 0.40);
        if (e.Kind is "poweron" or "powerbad" or "powerdead" or "pcmoved" or "jobdone") PeekOver();
        if (e.Kind == "pcmoved") { _to = Middle; _far = Back; _pick = 0; }
        if (e.Kind is "poweron" or "powerbad" or "poweroff" && Pc is { } pc && pc.Id == e.A && Lap == null && _far > 0.8f) { _to = Middle; _far = Back; }
        if (e.Kind == "jobdone" && !e.Text.Empty) G.Hud.Toast(e.Text, "good", "wrench", T("bench.solved"));
    }
}

/// <summary>Shows how much thermal paste is on the processor.</summary>
public partial class PasteGauge : Control
{
    public float Amount;
    public bool Old;
    public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; Size = new Vector2(230, 64); }
    public override void _Draw()
    {
        DrawStyleBox(Ui.Box(new Color(0.03f, 0.038f, 0.043f, 0.93f), 9, new Color(1, 1, 1, 0.13f)), new Rect2(0, 0, 230, 64));
        string t = Old ? T("bench.old-dry-paste") : Amount < 0.05f ? T("bench.no-paste-yet") : Amount < 0.6f ? T("bench.too-little") : Amount <= 1.6f ? T("bench.just-right") : T("bench.too-much");
        var c = Old || Amount < 0.6f ? Ui.Gold : Amount <= 1.6f ? Ui.Good : Ui.Bad;
        DrawString(Fonts.Bold, new Vector2(14, 25), t, HorizontalAlignment.Left, -1, 17, c);
        float X(float v) => 14 + Math.Min(v, 3) / 3 * 202;
        DrawStyleBox(Ui.Box(new Color(1, 1, 1, 0.13f), 5), new Rect2(14, 38, 202, 11));
        DrawStyleBox(Ui.Box(new Color(Ui.Good, 0.45f), 3), new Rect2(X(0.6f), 38, X(1.6f) - X(0.6f), 11));
        if (!Old) DrawCircle(new Vector2(X(Amount), 43.5f), 8, Colors.White, true, -1, true);
    }
}
