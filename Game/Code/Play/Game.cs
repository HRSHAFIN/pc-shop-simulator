using Godot;
using PCShop.Sim;
using PCShop.UI;
using PCShop.View;

namespace PCShop.Play;

/// <summary>A running shop with the player in it. Ties simulation, picture, interface and controls together.</summary>
public partial class Game(Session session, bool demo) : Node3D
{
    public readonly Session S = session;
    /// <summary>The shop behind the main menu: it runs by itself and nobody walks in it.</summary>
    public readonly bool Demo = demo;
    public World W => S.W;
    public ShopView View { get; private set; } = null!;
    public Outside Outside { get; private set; } = null!;
    public Player P { get; private set; } = null!;
    public HandsView Hands { get; private set; } = null!;
    public Interact Interact { get; private set; } = null!;
    public Hud Hud { get; private set; } = null!;
    public Bubbles Bubbles { get; private set; } = null!;
    public FriendsView Friends { get; private set; } = null!;
    private Soundscape _noise = null!;
    public Camera3D Camera => Demo ? _demoCam : P.Camera;
    public Mode? Mode { get; private set; }
    /// <summary>The open window, such as the shop computer or a dialog. The last one is on top.</summary>
    public readonly List<Sheet> Sheets = [];
    public CanvasLayer Layer { get; private set; } = null!;
    /// <summary>What the player went to fetch, shown on screen.</summary>
    public PickList? Picks;
    /// <summary>Goods chosen at each supplier but not ordered yet.</summary>
    public readonly Dictionary<string, Dictionary<string, int>> Baskets = [];
    private Net? _net;
    private Camera3D _demoCam = null!;
    /// <summary>Set by automated checks to see a certain view of the menu.</summary>
    public double _demoTime = 2;
    private ColorRect _dim = null!;
    public (Vector3 Eye, Vector3 To)? _demoLook;
    private bool _cursor = true;

    /// <summary>True while the player walks around freely.</summary>
    public bool Walking => !Demo && Mode == null && Sheets.Count == 0;

    public override void _Ready()
    {
        App.I.Sound.Place = this; App.I.Sound.Hush = Demo ? 9 : 0;
        _noise = new Soundscape(this);
        Mains.Set(!W.S.PowerOut, W.Evening);
        AddChild(Outside = new Outside());
        AddChild(View = new ShopView { Name = "Shop" });
        View.Show(W);
        Outside.Setup(this);
        S.Stepped += OnStep;
        S.Happened += OnEvent;
        S.Applied += OnApplied;
        if (Demo)
        {
            AddChild(_demoCam = new Camera3D { Near = 0.05f, Far = 260, Fov = 52, Current = true });
            var under = new CanvasLayer { Layer = -1 };
            AddChild(under);
            under.AddChild(_dim = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore });
            _dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            return;
        }
        AddChild(P = new Player());
        P.Setup(W, App.I.Settings);
        P.Street = Outside.Solids;
        P.Traffic = Outside.Life.Moving;
        if (!Demo && (W.S.Day > 1 || W.S.Phase != Phase.Morning)) P.GoInside(); else P.Arrive(S.Me);
        P.Stepped += () => App.I.Sound.Play(P.Position.Z > 0.2f ? "step-street" : P.Position.Z < -8.6f ? "step-hard" : W.S.FloorFinish switch { "carpet" => "step-carpet", "concrete" or "terrazzo" or "slate" => "step-hard", _ => "step-wood" }, P.Position, P.Running ? 2 : 0);
        AddChild(Hands = new HandsView());
        AddChild(Interact = new Interact(this));
        AddChild(Friends = new FriendsView(this));
        AddChild(Layer = new CanvasLayer { Layer = 5 });
        Layer.AddChild(Bubbles = new Bubbles(this));
        Layer.AddChild(Hud = new Hud(this));
        Connect();
        SetCursor(false);
        Pad.Switched += Relabel;
    }

    /// <summary>The player took up a controller, or went back to the keyboard: everything that names keys shows the other ones.</summary>
    private void Relabel() { Hud.Relabel(); Mode?.Again(); }

    public override void _ExitTree()
    {
        S.Stepped -= OnStep;
        S.Happened -= OnEvent;
        S.Applied -= OnApplied;
        if (_net is { } net) { net.Said -= OnSaid; net.NotDone -= OnRefused; net.Ended -= OnEnded; net.Ready -= OnFresh; }
        Pad.Switched -= Relabel;
        Pad.Mouse(true);
    }

    /// <summary>Together with friends the shop changes under open windows, and what this player asked for happens a moment later.</summary>
    private void OnApplied(int actor) { if (S.Net != null) foreach (var s in Sheets.ToArray()) s.Applied(actor == S.Me); }

    private void OnStep() { Meter.Begin("view tick"); View.Tick(); Meter.End(); }

    /// <summary>Listens to friends. Called at the start, and again when the shop is opened for friends later.</summary>
    public void Connect()
    {
        if (S.Net is not { } net || net == _net) return;
        _net = net;
        net.Said += OnSaid; net.NotDone += OnRefused; net.Ended += OnEnded; net.Ready += OnFresh;
    }

    private void OnSaid(int who, string text) => Hud.Chat(who, text);
    private void OnRefused(string no) => Hud.Refused(no);
    private void OnEnded(string why) => App.I.ToMenu(why);
    private void OnFresh(World w, int me) => App.I.Swap(w, me);

    // ---- actions of this player

    /// <summary>Tries something and tells the player when it is not possible.</summary>
    public bool Do(Cmd c, bool quiet = false)
    {
        var no = S.Do(c);
        if (no is { } why && !quiet) Hud.Refused(why);
        return no == null;
    }
    public bool Do(Op op, int a = 0, int b = 0, int c = 0, float x = 0, float z = 0, string s = "", long n = 0) => Do(new Cmd(op, a, b, c, x, z, s, n));

    // ---- windows and modes

    /// <summary>Shows a window. False when it cannot open now; the window is gone then.</summary>
    public bool Open(Sheet s)
    {
        if (s is Computer && W.S.PowerOut) { s.Free(); Hud.Refused(T("game.the-computer-has-no-power")); return false; }
        Sheets.Add(s);
        Layer.AddChild(s);
        App.I.Sound.Play("open");
        Cursor();
        return true;
    }

    public void Close(Sheet? s = null)
    {
        s ??= Sheets.Count > 0 ? Sheets[^1] : null;
        if (s == null || !Sheets.Remove(s)) return;
        s.Leave();
        App.I.Sound.Play("close");
        Cursor();
    }

    public void CloseAll() { while (Sheets.Count > 0) Close(); }

    public void Enter(Mode m)
    {
        LeaveMode();
        Mode = m;
        m.G = this;
        AddChild(m);
        P.Frozen = true;
        m.Enter();
        Cursor();
    }

    public void LeaveMode()
    {
        if (Mode is not { } m) return;
        Mode = null;
        m.Leave();
        m.QueueFree();
        P.ReleaseCamera();
        Cursor();
    }

    private void Cursor() { P.Frozen = !Walking; SetCursor(!Walking); }

    private void SetCursor(bool show)
    {
        _cursor = show;
        Pad.Mouse(show);
    }

    /// <summary>Playing alone, the clock can stand still while the shop computer or the pause menu is open.</summary>
    private void SetPause() => S.Paused = !Demo && S.Net == null && Sheets.Exists(s => s.Pauses);

    // ---- input

    /// <summary>Escape comes here before the interface sees it, because the engine would use it up to hide a tooltip. Only a text that is being written goes first.</summary>
    public override void _Input(InputEvent e)
    {
        if (!Demo && e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape } && GetViewport().GuiGetFocusOwner() is not LineEdit) Escape();
    }

    private void Escape()
    {
        if (Sheets.Count > 0) { if (Sheets[^1].CanClose) Close(); }
        else if (Mode != null) LeaveMode();
        else Open(new PauseMenu(this));
        GetViewport().SetInputAsHandled();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Demo) return;
        if (e is InputEventMouseMotion m && Walking && !App.Unattended) { P.Turn(m.Relative); return; }
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }) { Escape(); return; }
        if (Sheets.Count > 0)
        {
            if (e.IsActionPressed("computer") && Sheets[^1] is Computer) Close();
            return;
        }
        if (e.IsActionPressed("computer")) { Open(new Computer(this)); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed("chat") && S.Net != null) { Hud.StartChat(); GetViewport().SetInputAsHandled(); return; }
        if (Mode != null) { Mode.Input(e); return; }
        if (e.IsActionPressed("build")) { Enter(new BuildMode()); GetViewport().SetInputAsHandled(); }
    }

    // ---- every frame

    public override void _Process(double delta)
    {
        Meter.Frame();
        Meter.Begin("game");
        Part(delta);
        Meter.End();
    }

    private void Part(double delta)
    {
        SetPause();
        Meter.Begin("session"); S.Frame(delta); Meter.End();
        Mains.Frame(!W.S.PowerOut, W.Evening, delta);
        Meter.Begin("sync"); View.Sync(); Meter.End();
        Meter.Begin("outside"); Outside.Frame(delta); Meter.End();
        Meter.Begin("noise"); _noise.Frame(delta); Meter.End();
        if (Demo) { FlyAround(delta); View.Crowd.Eye = _demoCam.Position; View.Crowd.Player = true; View.Crowd.Silent = true; View.Crowd.Frame(S.Alpha, delta); return; }
        View.Crowd.Eye = P.Eye;
        View.Crowd.Player = true;
        View.Crowd.Silent = S.Paused;
        Meter.Begin("crowd"); View.Crowd.Frame(S.Alpha, delta); Meter.End();
        S.Net?.ShowMe(delta, S.Me, P.Position, P.Yaw, P.Pitch, P.Moving);
        Meter.Begin("interact"); Interact.Frame(delta, Walking); Meter.End();
        Mode?.Frame(delta);
        Hands.Visible = Mode == null;
        Meter.Begin("hands"); Hands.Show(W, W.HandOf(S.Me)); Meter.End();
        Hands.Follow(P.Camera, P.Moving ? P.Speed : 0, delta);
        Meter.Begin("hud"); Hud.Frame(delta); Meter.End();
    }

    /// <summary>The views of the main menu: from, to, looking from, looking to.</summary>
    private static readonly (Vector3 A, Vector3 B, Vector3 To, Vector3 To2)[] Views =
    [
        (new(2.5f, 1.62f, -6.7f), new(1.7f, 1.60f, -7.3f), new(-1.9f, 0.9f, -3.2f), new(-2.6f, 0.9f, -3.3f)),
        (new(-10.2f, 1.75f, 8.8f), new(-8.7f, 1.72f, 8.7f), new(-3.6f, 2.0f, 0), new(-2.6f, 1.95f, 0)),
        (new(-5.6f, 1.70f, -2.0f), new(-6.7f, 1.66f, -2.9f), new(-11.0f, 0.95f, -6.6f), new(-11.4f, 0.95f, -6.0f)),
        (new(-9.9f, 1.40f, -2.6f), new(-9.4f, 1.36f, -2.1f), new(-7.4f, 0.95f, -0.5f), new(-7.3f, 0.95f, -0.5f)),
        (new(0.8f, 1.65f, -1.6f), new(0.3f, 1.62f, -2.6f), new(1.6f, 1.0f, -8.0f), new(2.3f, 1.0f, -8.0f)),
        (new(-6.2f, 1.65f, -4.8f), new(-7.3f, 1.58f, -4.3f), new(-11.2f, 0.8f, -0.9f), new(-11.3f, 0.75f, -0.8f)),
        (new(-8.5f, 1.60f, -6.4f), new(-9.4f, 1.55f, -6.4f), new(-11.8f, 1.05f, -5.7f), new(-12.4f, 1.0f, -5.9f)),
    ];

    /// <summary>The camera of the main menu drifts between a few views. It never gets late in that shop.</summary>
    private void FlyAround(double delta)
    {
        if (W.S.Phase == Phase.Open && W.Minute >= 17 * 60) W.S.Clock -= 6 * 600;
        _demoTime += delta;
        const double each = 14;
        float t = (float)(_demoTime % each / each), s = t * t * (3 - 2 * t);
        // From one view to the next through a short darkness.
        double at = _demoTime % each;
        _dim.Color = new Color(0.02f, 0.025f, 0.03f, _demoLook != null ? 0 : 1 - (float)Math.Clamp(Math.Min(at, each - at) / 0.7, 0, 1));
        var v = Views[(int)(_demoTime / each) % Views.Length];
        if (_demoLook is { } fix) _demoCam.LookAtFromPosition(fix.Eye, fix.To); else _demoCam.LookAtFromPosition(v.A.Lerp(v.B, s), v.To.Lerp(v.To2, s));
    }

    // ---- events of the shop

    private Transform3D HandsAt(int actor)
    {
        if (!Demo && actor == S.Me) return Hands.GlobalTransform.TranslatedLocal(new Vector3(0, 0.25f, 0)).Orthonormalized();
        if (View.Crowd.Bodies.TryGetValue(actor, out var b)) return b.P.GlobalTransform.TranslatedLocal(new Vector3(0, 1.05f, 0.4f));
        if (!Demo && Friends.At(actor) is { } f) return f.TranslatedLocal(new Vector3(0, 1.05f, 0.4f));
        return new Transform3D(Basis.Identity, new Vector3(0, 1, -6));
    }

    private void OnEvent(SimEvent e)
    {
        var sound = App.I.Sound;
        Vector3 On(int furniture, float y = 1) => W.FurnitureById(furniture) is { } f ? new Vector3(f.X, y, f.Z) : new Vector3(0, 1, -4);
        void Receipt(int till) { if (W.TillById(till) is { Step: TillStep.Done } t && View.Tills.TryGetValue(till, out var v)) v.Paid(W, t); }
        Vector3 Pc(int id) => W.PcById(id) is { } pc ? On(pc.Bench != 0 ? pc.Bench : pc.Shelf) : On(0);
        Vector3 Parcel(int id) => On(W.WebById(id)?.Table ?? 0); // employees and friends pack as well, so it has to come from the table
        switch (e.Kind)
        {
            case "stock": View.FlyToShelf(e.A, HandsAt(e.B)); if (W.LaneById(e.A) is { } l) sound.Play("box-put", On(l.Unit.Id, 1.1f)); break;
            case "take": sound.Play("box-take", HandsAt(e.B).Origin); break;
            case "pick": sound.Play("carton-pick", HandsAt(e.B).Origin); break;
            case "drop": if (W.CartonById(e.A) is { } k) { View.FlyCarton(e.A, HandsAt(e.B)); sound.Play("carton-put", ShopView.CartonAt(W, k).Origin); } break;
            case "bin": sound.Play("fold", HandsAt(e.B).Origin); break;
            case "price": View.Labels.PricesChanged(); View.Touch(); if (!Demo) sound.Play("label"); break;
            case "beep": sound.Play("beep", On(e.A)); View.Tills.GetValueOrDefault(e.A)?.Flash(); if (W.TillById(e.A) is { } b && View.Tills.TryGetValue(e.A, out var bv)) bv.Fly(View, W, b, e.B, default, true); break;
            case "lay": sound.Play("box-put", On(e.A)); if (W.TillById(e.A) is { Units.Count: > 0 } y && View.Tills.TryGetValue(e.A, out var yv)) yv.Fly(View, W, y, y.Units[^1], HandsAt(e.B), false); break;
            case "card": sound.Play("card", On(e.A)); Receipt(e.A); break;
            case "cash": sound.Play("cash", On(e.A)); View.Tills.GetValueOrDefault(e.A)?.Notes(true, W.TillById(e.A)?.Tendered ?? e.Amount); Receipt(e.A); break;
            case "change": sound.Play("drawer", On(e.A)); View.Tills.GetValueOrDefault(e.A)?.Notes(false, e.Amount); Receipt(e.A); break;
            case "wrong": sound.Play("wrong", On(e.A)); break;
            case "sale": sound.Play("sale", On(e.A)); if (W.CustomerById(e.B) is { Visit: not "" } guest && Slip.For(W, guest) is { } slip) View.Printer(e.A)?.Print(slip, new Vector3(0.05f, 1.14f, 0.40f)); break;
            case "enter": sound.Play("doorbell", new Vector3(1.6f, 2.2f, -0.2f)); break;
            case "service": sound.Play("deskbell", On(e.A)); break;
            case "delivery": sound.Play("delivery", new Vector3(-1.5f, 1, 1.4f)); break;
            case "courier": sound.Play("delivery", new Vector3(1.6f, 1, 1.4f)); break;
            case "tray": sound.Play("part-put", On(e.A)); break;
            case "install": sound.Play(e.Text.Raw is "ramA" or "ramB" or "gpu" || e.Text.Raw.StartsWith("m2") ? "part-click" : "part-put", Pc(e.A)); break;
            case "uninstall": sound.Play("part-take", Pc(e.A)); break;
            case "screw": sound.Play("screw", Pc(e.A)); if (W.HasTool("driver") && W.PcById(e.A) is { Bench: > 0 and var on }) View.Stands.GetValueOrDefault(on)?.Drive(); break;
            case "cable": sound.Play("plug", Pc(e.A)); break;
            case "paste": case "clean": sound.Play("wipe", Pc(e.A)); break;
            case "dust": sound.Play("air", Pc(e.A)); break;
            case "panel": sound.Play("panel", Pc(e.A)); break;
            case "poweron": sound.Play("poweron", Pc(e.A)); break;
            case "powerbad": sound.Play("powerbad", Pc(e.A)); break;
            case "powerdead": sound.Play("switch", Pc(e.A)); break;
            case "poweroff": sound.Play("switch", Pc(e.A)); break;
            case "busy": sound.Play("mouse", Pc(e.A)); break;
            case "ready": sound.Play("ready", Pc(e.A)); break;
            case "pcmoved": sound.Play("carton-put", Pc(e.A)); break;
            case "pack": sound.Play("box-put", Parcel(e.A)); break;
            case "box": sound.Play("fold", Parcel(e.A)); break;
            case "padding": sound.Play("bubble", Parcel(e.A)); break;
            case "paper": sound.Play("paper", Parcel(e.A)); break;
            case "tape": sound.Play("tape", Parcel(e.A)); break;
            case "label": sound.Play("printer", Parcel(e.A)); break;
            case "built": case "moved": sound.Play("furniture", new Vector3(e.X, 0.5f, e.Z)); break;
            case "sold-furniture": case "expanded": case "finish": sound.Play("furniture"); break;
            case "open": sound.Play("sign", new Vector3(2.9f, 1.5f, 0)); break;
            case "close": sound.Play("sign", new Vector3(2.9f, 1.5f, 0)); break;
            case "powercut": sound.Play("power-out", FuseBox); if (!Demo) sound.Play("power-down"); break;
            case "powerback": sound.Play("power-back", FuseBox); break;
            case "pocket": sound.Play("pocket", new Vector3(e.X, 1, e.Z)); View.Crowd.Pocket(e.A, e.Text.Raw); break;
            case "theft": if (!Demo) sound.Play("alarm"); break;
            case "caught": sound.Play("caught", new Vector3(e.X, 1.2f, e.Z)); break;
            case "bought": sound.Play("cash", new Vector3(e.X, 1.2f, e.Z)); break;
            case "tested": sound.Play(e.B == 0 ? "ready" : "wrong", new Vector3(e.X, 1.2f, e.Z)); break;
            case "fault": sound.Play("wrong", HandsAt(e.B).Origin); break;
            case "claimed": if (!Demo) sound.Play("cash"); break;
            case "tool": if (!Demo) sound.Play("sale"); break;
            case "letter": case "contract": if (!Demo) sound.Play("letter"); break;
        }
        Outside.Happened(e);
        if (Demo) return;
        Tremble(e);
        if (e.Kind == "powercut") foreach (var s in Sheets.OfType<Computer>().ToList()) Close(s);
        Hud.Happened(e);
        Mode?.Happened(e);
        foreach (var s in Sheets.ToArray()) s.Happened(e);
        if (e.Kind == "morning") MorningCame();
        if (e.Kind == "bankrupt") Open(new Bankrupt(this));
    }

    /// <summary>What the player feels in the controller.</summary>
    private void Tremble(SimEvent e)
    {
        switch (e.Kind)
        {
            case "stock" or "take" when e.B == S.Me: Pad.Rumble(0.22f, 0, 0.05f); break;
            case "pick" or "drop" when e.B == S.Me: Pad.Rumble(0.10f, 0.40f, 0.10f); break;
            case "beep" when Mode is TillMode: Pad.Rumble(0.18f, 0, 0.05f); break;
            case "install" or "uninstall" or "cable" or "screw" when Mode is BenchMode: Pad.Rumble(0.28f, 0.08f, 0.06f); break;
            case "theft": Pad.Rumble(0.5f, 0.5f, 0.45f); break;
            case "powercut": Pad.Rumble(0.2f, 0.8f, 0.5f); break;
        }
    }

    private void MorningCame()
    {
        if (Mode != null) LeaveMode();
        CloseAll();
        if (S.Net is null or { IsHost: true } && !App.Unattended && Saves.Write(S, true) is { } bad) Hud.Toast(bad, "bad");
        if (W.S.Days.Count > 0) Open(new DaySummary(this));
        App.I.Tidy();
    }

    /// <summary>The front of the fuse box in the store room.</summary>
    public Vector3 FuseBox { get { var f = W.Data.Building.FixturesAt(1).First(f => f.Kind == "fusebox"); return new Vector3(f.X, 1.5f, f.Z - 0.13f); } }

    /// <summary>What the sign beside the door does right now.</summary>
    public (string Text, Op Op) SignAction => W.S.Phase switch { Phase.Morning => (T("game.open-the-shop"), Op.OpenShop), Phase.Open => (T("game.close-the-shop"), Op.CloseShop), Phase.Closing => (T("common.closed"), Op.None), _ => (T("common.end-the-day"), Op.EndDay) };
}
