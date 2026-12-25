using Godot;
using PCShop.Play;
using PCShop.UI;

namespace PCShop;

/// <summary>A window or page with several pages that a controller can leaf through with its shoulder buttons.</summary>
public interface IPaged { void Leaf(int by); }

/// <summary>
/// Game controllers. While walking, the buttons carry out the game's own actions and the sticks walk and look. Wherever a mouse is needed,
/// in menus and at the workplaces, the left stick moves a pointer and the buttons act as the mouse, so every screen works with a controller
/// without knowing about it. The arrow buttons jump from one thing that can be pressed to the next.
/// </summary>
public partial class Pad : CanvasLayer
{
    public enum Family { Xbox, Sony, Nintendo }

    private static Pad _i = null!;
    /// <summary>A controller was used last, not the keyboard or the mouse.</summary>
    public static bool Active { get; private set; }
    /// <summary>Raised when the player changes between controller and keyboard, for everything that shows key names.</summary>
    public static event Action? Switched;
    /// <summary>The left stick while walking; the right stick at workplaces where it turns the view.</summary>
    public static Vector2 Move { get; private set; }
    /// <summary>Where the pointer is on the interface, while a controller moves it.</summary>
    public static Vector2? At => Active && _i._pointing ? _i._at : null;
    public static Family Kind { get; private set; }

    /// <summary>The buttons in the order of the engine's numbers, and the two triggers behind them.</summary>
    private static readonly string[] Buttons = ["A", "B", "X", "Y", "Back", "Guide", "Start", "L3", "R3", "LB", "RB", "Up", "Down", "Left", "Right", "LT", "RT"];

    /// <summary>What the buttons do while walking. The first button of an action is the one that is shown.</summary>
    private static readonly (string Button, string Action)[] Walking =
    [
        ("A", "use"), ("RT", "take"), ("LT", "alt"), ("B", "drop"), ("Y", "extra"), ("X", "rotate"), ("LB", "map"), ("RB", "run"), ("R3", "crouch"), ("Up", "computer"), ("Back", "computer"), ("Down", "build"),
    ];

    /// <summary>The button for an action, or an empty text.</summary>
    public static string For(string action) => action is "forward" or "back" or "left" or "right" ? "L" : Array.Find(Walking, w => w.Action == action).Button ?? "";

    /// <summary>A button in words, for sentences and labels.</summary>
    public static string Word(string button) => (Kind, button) switch
    {
        (Family.Sony, "A") => T("pad.cross"), (Family.Sony, "B") => T("pad.circle"), (Family.Sony, "X") => T("pad.square"), (Family.Sony, "Y") => T("pad.triangle"),
        (Family.Nintendo, "A") => "B", (Family.Nintendo, "B") => "A", (Family.Nintendo, "X") => "Y", (Family.Nintendo, "Y") => "X",
        _ => Short(button),
    };

    /// <summary>What is printed on a button.</summary>
    public static string Short(string button) => (Kind, button) switch
    {
        (Family.Sony, "LB") => "L1", (Family.Sony, "RB") => "R1", (Family.Sony, "LT") => "L2", (Family.Sony, "RT") => "R2",
        (Family.Nintendo, "LB") => "L", (Family.Nintendo, "RB") => "R", (Family.Nintendo, "LT") => "ZL", (Family.Nintendo, "RT") => "ZR",
        _ => button,
    };

    private const int Own = 77; // marks the events made here, so that they are not taken for a real mouse
    /// <summary>The make-believe controller of the automated checks. They do not listen to real ones, which may lie on the table in somebody's hands.</summary>
    public const int Virtual = 9;
    private readonly bool[] _now = new bool[Buttons.Length], _down = new bool[Buttons.Length];
    /// <summary>What has to be let go: when the button comes up, and when a stick is pressed a second time.</summary>
    private readonly Dictionary<string, Action> _up = [], _stay = [];
    private readonly List<int> _devices = [];
    private int _device;
    private static bool _free = true;

    public override void _Ready()
    {
        _i = this;
        Layer = 90;
        ProcessPriority = -100; // before everything that asks for the pointer or the sticks
        Input.IgnoreJoypadOnUnfocusedApplication = !App.Unattended;
        Input.JoyConnectionChanged += Plugged;
        FindDevices();
        AddChild(_ring = new PadPointer { Visible = false });
    }

    public override void _ExitTree() => Input.JoyConnectionChanged -= Plugged;

    private void Plugged(long device, bool here)
    {
        FindDevices();
        if (here || device != _device || !Active) return;
        LetGo();
        Use(false);
        // Out of battery in the middle of a sale: the game waits.
        if (App.I.Game is { Walking: true } g) { g.Hud.Toast(T("pad.controller-gone"), "warn"); if (g.S.Net == null) g.Open(new PauseMenu(g)); }
    }

    private void FindDevices()
    {
        _devices.Clear();
        if (App.Unattended) { _devices.Add(Virtual); return; }
        foreach (int d in Input.GetConnectedJoypads()) if (Input.IsJoyKnown(d)) _devices.Add(d);
    }

    public override void _Notification(int what) { if (what == NotificationApplicationFocusOut) LetGo(); }

    // ---- which device is in use

    private double _moved;
    private float _way;

    public override void _Input(InputEvent e)
    {
        // The engine would move a focus of its own through the windows.
        if (e is InputEventJoypadButton or InputEventJoypadMotion) { GetViewport().SetInputAsHandled(); return; }
        if (!Active || e.Device == Own || e is InputEventAction) return;
        if (e is InputEventKey && _typed > 0) { _typed--; return; }
        if (e is InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true }) { LetGo(); Use(false); return; }
        if (e is not InputEventMouseMotion m) return;
        // Someone bumps the table: a small push of the mouse does not count yet.
        double t = Time.GetTicksMsec() / 1000.0;
        if (t - _moved > 0.4) _way = 0;
        _moved = t; _way += m.Relative.Length();
        if (_way > 40) { LetGo(); Use(false); }
    }

    private void Use(bool pad, int device = 0)
    {
        if (pad) { _device = device; Kind = NameKind(Input.GetJoyName(device)); }
        if (Active == pad) return;
        Active = pad; _way = 0;
        if (!pad) { Move = default; Show(false); }
        _root = 0;
        ShowMouse();
        Switched?.Invoke();
    }

    /// <summary>Used by the automated checks to see the symbols of other makers.</summary>
    public static void Pretend(Family f) { Kind = f; Switched?.Invoke(); }

    private static Family NameKind(string name)
    {
        if (App.Unattended) return Kind;
        bool Has(params string[] words) => Array.Exists(words, w => name.Contains(w, StringComparison.OrdinalIgnoreCase));
        return Has("PS3", "PS4", "PS5", "DualShock", "DualSense", "Sony", "PlayStation") ? Family.Sony : Has("Nintendo", "Switch", "Joy-Con") ? Family.Nintendo : Family.Xbox;
    }

    /// <summary>The mouse is caught while walking. In windows it can be seen, unless a controller moves its own pointer.</summary>
    public static void Mouse(bool free) { _free = free; ShowMouse(); }

    private static void ShowMouse()
    {
        if (App.Unattended) return;
        var want = !_free ? Input.MouseModeEnum.Captured : Active ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible;
        if (Input.MouseMode != want) Input.MouseMode = want;
    }

    /// <summary>A short tremble of the controller.</summary>
    public static void Rumble(float light, float heavy, float seconds)
    {
        if (Active && App.I.Settings.Rumble && !App.Unattended) Input.StartJoyVibration(_i._device, light, heavy, seconds);
    }

    // ---- every frame

    public override void _Process(double delta)
    {
        float dt = Math.Min((float)delta, 0.05f);
        _typed = 0; // all events of the last frame have come by
        var (left, right) = Read();
        if (!Active) return;
        var g = App.I.Game;
        bool walking = g is { Walking: true }, folded = !walking && List();
        if (_type != null && (_done > 0 && --_done == 0 || !IsInstanceValid(_type.Field) || !_type.Field.IsVisibleInTree())) EndType();
        Show(!walking && !folded);
        for (int i = 0; i < Buttons.Length; i++)
        {
            if (_now[i] == _down[i]) continue;
            _down[i] = _now[i];
            // Lists that are folded out move with the arrow buttons by themselves, but only keys choose or close.
            if (_now[i]) { if (!folded) Press(Buttons[i], g, walking); else if (Buttons[i] == "A") Tap(Key.Enter); else if (Buttons[i] is "B" or "Start") Tap(Key.Escape); }
            else if (_up.Remove(Buttons[i], out var up)) up();
        }
        Again(dt);
        if (walking)
        {
            Move = left;
            if (left == default && _stay.Remove("L3", out var stop)) stop(); // stands still: the next step is a normal one again
            Turn(right, dt, g!);
            return;
        }
        var mode = Work(g);
        bool turns = g is { Demo: false, Sheets.Count: > 0 } ? g.Sheets[^1].Turns : mode is { Turns: true };
        Move = turns && !folded ? right : default;
        if (folded) return;
        Follow();
        Point(left, dt);
        if (!turns) Scroll(right, dt);
    }

    /// <summary>The workplace that listens right now.</summary>
    private static Mode? Work(Game? g) => g is { Demo: false, Sheets.Count: 0 } ? g.Mode : null;

    private (Vector2 Left, Vector2 Right) Read()
    {
        Array.Clear(_now);
        Vector2 left = default, right = default;
        int used = -1;
        foreach (int d in _devices)
        {
            Vector2 l = new(Input.GetJoyAxis(d, JoyAxis.LeftX), Input.GetJoyAxis(d, JoyAxis.LeftY)), r = new(Input.GetJoyAxis(d, JoyAxis.RightX), Input.GetJoyAxis(d, JoyAxis.RightY));
            if (l.LengthSquared() > left.LengthSquared()) left = l;
            if (r.LengthSquared() > right.LengthSquared()) right = r;
            for (int b = 0; b < 15; b++) if (Input.IsJoyButtonPressed(d, (JoyButton)b)) { _now[b] = true; used = d; }
            for (int t = 0; t < 2; t++) if (Input.GetJoyAxis(d, t == 0 ? JoyAxis.TriggerLeft : JoyAxis.TriggerRight) > (_down[15 + t] ? 0.30f : 0.50f)) { _now[15 + t] = true; used = d; }
            if (used < 0 && Math.Max(l.Length(), r.Length()) > 0.5f) used = d; // worn sticks never rest quite in the middle
        }
        if (used >= 0 && (!Active || used != _device)) Use(true, used);
        return (Round(left), Round(right));
    }

    /// <summary>Takes out the play around the middle and lets the stick reach its full value a little before its edge.</summary>
    private static Vector2 Round(Vector2 v)
    {
        float len = v.Length();
        return len < 0.17f ? default : v / len * Math.Min((len - 0.17f) / 0.78f, 1);
    }

    private void LetGo()
    {
        foreach (var up in _up.Values.Concat(_stay.Values).ToArray()) up();
        _up.Clear(); _stay.Clear();
        Array.Clear(_down);
        _again = null;
    }

    // ---- walking

    private float _edge;

    private void Turn(Vector2 stick, float dt, Game g)
    {
        float len = stick.Length();
        _edge = len > 0.95f ? Math.Min(_edge + dt * 2.0f, 1) : 0; // turning gets faster while the stick stays at its edge
        if (len <= 0) return;
        // Slower while something is in reach of the hands, so that a small box on a shelf is easy to hit.
        float near = g.Interact.At.Kind is Hit.None ? 1 : 0.55f, speed = (135 + 120 * _edge) * near * App.I.Settings.StickSpeed;
        var v = stick / len * MathF.Pow(len, 1.9f) * Mathf.DegToRad(speed) * dt;
        g.P.TurnBy(-v.X, -v.Y * 0.62f);
    }

    // ---- buttons

    private string? _again;
    private double _wait;

    private void Press(string b, Game? g, bool walking)
    {
        _again = b; _wait = 0.36;
        if (_type != null && Typing(b)) return;
        if (walking)
        {
            _again = null;
            if (b == "Start") { Tap(Key.Escape); return; }
            if (b is "L3" or "R3")
            {
                // Sticks stay pressed: run until standing still, crouch until pressed again.
                if (_stay.Remove(b, out var end)) end();
                else { Hold(b, b == "L3" ? "run" : "crouch"); _up.Remove(b, out var let); _stay[b] = let!; }
                return;
            }
            if (Array.Find(Walking, w => w.Button == b).Action is { } action) Hold(b, action);
            return;
        }
        if (Work(g) is BuildMode build)
            switch (b)
            {
                case "X": Hold(b, "rotate"); return;
                case "LB": Hold(b, "drop"); return;
                case "RB": Hold(b, "use"); return;
                case "B" when build.Holding: Click(MouseButton.Right, true); Click(MouseButton.Right, false); return;
            }
        switch (b)
        {
            case "A":
                var field = GetViewport().GuiGetHoveredControl() as LineEdit;
                Click(MouseButton.Left, true);
                _up[b] = () => { Click(MouseButton.Left, false); if (field is { Editable: true } && IsInstanceValid(field)) Type(field); };
                break;
            case "X": Click(MouseButton.Right, true); _up[b] = () => Click(MouseButton.Right, false); break;
            case "Y": Tap(Key.Space); break;
            case "B" or "Start": Tap(Key.Escape); break;
            case "Back": Hold(b, "computer"); break;
            case "LB" or "RB": if (Below<IPaged>(Root()) is { } paged) { paged.Leaf(b == "LB" ? -1 : 1); _hover = 3; } break;
            case "LT" or "RT": Click(b == "LT" ? MouseButton.WheelDown : MouseButton.WheelUp, true); Click(b == "LT" ? MouseButton.WheelDown : MouseButton.WheelUp, false); break;
            case "Up": Jump(Vector2.Up); break;
            case "Down": Jump(Vector2.Down); break;
            case "Left": Jump(Vector2.Left); break;
            case "Right": Jump(Vector2.Right); break;
        }
    }

    /// <summary>Arrow buttons and triggers go on while they are held.</summary>
    private void Again(float dt)
    {
        if (_again is not ("Up" or "Down" or "Left" or "Right" or "LT" or "RT" or "X") || _again == "X" && _type == null) return;
        if (!_down[Array.IndexOf(Buttons, _again)]) { _again = null; return; }
        if ((_wait -= dt) > 0) return;
        string b = _again;
        Press(b, App.I.Game, App.I.Game is { Walking: true });
        _wait = b is "LT" or "RT" ? 0.06 : 0.10;
    }

    private void Hold(string b, string action)
    {
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = true, Strength = 1, Device = Own });
        _up[b] = () => Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = false, Device = Own });
    }

    /// <summary>Key events made here that have not come by yet. The engine's text fields only listen to the first keyboard, so these cannot carry a mark.</summary>
    private int _typed;

    private static void Tap(Key k, long letter = 0)
    {
        _i._typed += 2;
        Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Unicode = letter, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Unicode = letter, Pressed = false });
    }

    private Vector2 Screen(Vector2 v) => GetViewport().GetFinalTransform() * v;

    private void Click(MouseButton b, bool down)
    {
        var s = Screen(_at);
        if (b == MouseButton.Left) _pressed = down;
        Input.ParseInputEvent(new InputEventMouseButton { Position = s, GlobalPosition = s, ButtonIndex = b, Pressed = down, ButtonMask = down && b == MouseButton.Left ? MouseButtonMask.Left : 0, Device = Own });
        _hover = 3;
    }

    // ---- the pointer

    private PadPointer _ring = null!;
    private bool _pointing, _pressed;
    private Vector2 _at = new(800, 450);
    private ulong _root;
    private int _settle, _hover;
    /// <summary>The player has not moved the pointer in this window yet, and no likely button has been found.</summary>
    private bool _open;

    private void Show(bool on) { if (_pointing == on) return; _pointing = on; _ring.Visible = on; if (on) _hover = 3; }

    /// <summary>The window, panel or menu that is in front.</summary>
    private Control? Root()
    {
        if (_type != null) return _type;
        if (App.I.Game is { Demo: false } g) return g.Sheets.Count > 0 ? g.Sheets[^1] : g.Mode?.Area;
        return (App.I.Menu as MainMenu)?.Front;
    }

    /// <summary>Starts at the most likely button whenever a new window opens.</summary>
    private void Follow()
    {
        var root = Root();
        ulong id = root?.GetInstanceId() ?? 0;
        if (id != _root) { _root = id; _settle = 4; _open = false; }
        if (_settle > 0 && --_settle == 0 && root != null && !_pressed)
        {
            var spots = Spots(root).Where(s => s.C != null).ToList();
            var mode = Work(App.I.Game);
            var first = mode is { Hands: true } ? default : spots.Find(s => s.C!.IsInGroup("start")) is { C: not null } a ? a : spots.Find(s => s.C!.IsInGroup("main")) is { C: not null } b ? b : default;
            bool again = _open; // looked before, and the pointer already waits in the middle
            _open = first.C == null && mode is { Hands: false };
            if (first.C == null && mode == null) first = spots.Find(s => s.C is not Button { Text: "" }) is { C: not null } c ? c : spots.FirstOrDefault();
            var size = GetViewport().GetVisibleRect().Size;
            if (first.C != null) _at = Rest(first.Box, first.C);
            else if (!again) _at = new Vector2((size.X - (mode?.Side ?? 0)) / 2, size.Y * 0.52f);
            if (!again || first.C != null) _hover = 3;
        }
        if (_open && _settle == 0) _settle = 12; // a customer comes to the till: then there is something to press
        if (_hover > 0) { _hover--; Moved(default); }
    }

    private void Point(Vector2 stick, float dt)
    {
        var over = GetViewport().GuiGetHoveredControl();
        bool grip = !_pressed && (Usable(over) || Work(App.I.Game) is { Grip: true });
        _ring.Position = _at; _ring.Set(grip, _pressed, dt);
        float len = stick.Length();
        if (len <= 0) return;
        var way = stick / len * MathF.Pow(len, 1.7f) * (grip ? 620 : 1280) * dt;
        var size = GetViewport().GetVisibleRect().Size;
        _at = (_at + way).Clamp(new Vector2(4, 4), size - new Vector2(4, 4));
        _open = false;
        _ring.Position = _at;
        Moved(way);
    }

    private void Moved(Vector2 way)
    {
        var s = Screen(_at);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = s, GlobalPosition = s, Relative = way, ButtonMask = _pressed ? MouseButtonMask.Left : 0, Device = Own });
    }

    private static bool Usable(Control? c) => c is BaseButton { Disabled: false } or ClickRow { Usable: true } or LineEdit { Editable: true } or Slider or MoneyButton;

    private bool List()
    {
        foreach (var w in GetTree().Root.GetEmbeddedSubwindows()) if (w is PopupMenu { Visible: true }) return true;
        return false;
    }

    private float _rest;

    private void Scroll(Vector2 stick, float dt)
    {
        if (stick == default) { _rest = 0; return; }
        if (Area() is not { } area) return;
        bool wide = area.VerticalScrollMode == ScrollContainer.ScrollMode.Disabled;
        float v = wide ? stick.X : stick.Y;
        _rest += MathF.Sign(v) * v * v * 1700 * dt;
        int whole = (int)_rest;
        if (whole == 0) return;
        _rest -= whole;
        if (wide) area.ScrollHorizontal += whole; else area.ScrollVertical += whole;
        _hover = 2;
    }

    /// <summary>What the right stick scrolls: the list under the pointer, or else the largest one.</summary>
    private ScrollContainer? Area()
    {
        for (Node? n = GetViewport().GuiGetHoveredControl(); n != null; n = n.GetParent()) if (n is ScrollContainer s) return s;
        return Root() is { } root ? All<ScrollContainer>(root).MaxBy(s => s.Size.X * s.Size.Y) : null;
    }

    private static IEnumerable<T> All<T>(Node n) where T : class
    {
        if (n is T me) yield return me;
        foreach (var c in n.GetChildren()) { if (c is Control { Visible: false } or CanvasLayer { Visible: false }) continue; foreach (var k in All<T>(c)) yield return k; }
    }

    private static T? Below<T>(Node? n) where T : class => n == null ? null : All<T>(n).FirstOrDefault();

    // ---- jumping

    private readonly record struct Spot(Rect2 Box, Control? C);

    /// <summary>Everything that can be pressed: controls, and things on the table at a workplace.</summary>
    private IEnumerable<Spot> Spots(Control root)
    {
        foreach (var c in All<Control>(root)) if (Usable(c) && !c.IsInGroup("skip")) yield return new Spot(c.GetGlobalRect(), c);
        if (_type == null && Work(App.I.Game) is { } mode) foreach (var p in mode.Spots()) yield return new Spot(new Rect2(p - new Vector2(7, 7), new Vector2(14, 14)), null);
    }

    /// <summary>Where the pointer stops on a control: in the corner of buttons, so that it does not cover what is written on them.</summary>
    private static Vector2 Rest(Rect2 box, Control? c) => c is Button ? box.End - new Vector2(Math.Min(12, box.Size.X * 0.22f), Math.Min(9, box.Size.Y * 0.22f)) : box.GetCenter();

    /// <summary>Looks for the best place to start again, because the work at a table has changed.</summary>
    public static void Restart() => _i._root = 0;

    private void Jump(Vector2 to)
    {
        if (Root() is not { } root) return;
        _open = false;
        // Left and right move a slider.
        if (to.X != 0 && GetViewport().GuiGetHoveredControl() is Slider slider) { slider.Value += to.X * Math.Max(slider.Step, Math.Round((slider.MaxValue - slider.MinValue) / 40 / slider.Step) * slider.Step); return; }
        Spot best = default; float least = float.MaxValue;
        bool tall = to.X == 0;
        foreach (var s in Spots(root))
        {
            if (s.Box.HasPoint(_at)) continue;
            float along = tall ? to.Y > 0 ? s.Box.Position.Y - _at.Y : _at.Y - s.Box.End.Y : to.X > 0 ? s.Box.Position.X - _at.X : _at.X - s.Box.End.X;
            var mid = s.Box.GetCenter();
            if ((mid - _at).Dot(to) < 3 || along < -8) continue;
            float aside = tall ? Math.Max(0, Math.Max(s.Box.Position.X - _at.X, _at.X - s.Box.End.X)) : Math.Max(0, Math.Max(s.Box.Position.Y - _at.Y, _at.Y - s.Box.End.Y));
            float cost = Math.Max(along, 0) + 2.4f * aside + 0.04f * (tall ? Math.Abs(mid.X - _at.X) : Math.Abs(mid.Y - _at.Y));
            if (cost < least) { least = cost; best = s; }
        }
        if (least == float.MaxValue)
        {
            // Nothing there: a text can still be scrolled, and at a workplace the pointer takes a step.
            if (Work(App.I.Game) != null) { _at = (_at + to * 44).Clamp(new Vector2(20, 20), GetViewport().GetVisibleRect().Size - new Vector2(20, 20)); _hover = 3; }
            else if (tall && Area() is { } area) { area.ScrollVertical += (int)(to.Y * 90); _hover = 3; }
            return;
        }
        var box = best.Box;
        if (best.C != null)
            for (Node? n = best.C.GetParent(); n != null; n = n.GetParent())
                if (n is ScrollContainer s)
                {
                    var was = new Vector2(s.ScrollHorizontal, s.ScrollVertical);
                    s.EnsureControlVisible(best.C);
                    box.Position += was - new Vector2(s.ScrollHorizontal, s.ScrollVertical);
                    var seen = box.Intersection(s.GetGlobalRect());
                    if (seen.HasArea()) box = seen;
                    break;
                }
        // Long rows are entered straight from above, so that one stays in the same column.
        _at = tall && box.Size.X > 420 ? new Vector2(Math.Clamp(_at.X, box.Position.X + 26, box.End.X - 26), box.GetCenter().Y) : Rest(box, best.C);
        _hover = 4;
        App.I.Sound.Play("label");
    }

    // ---- typing

    private ScreenKeys? _type;
    private int _done;

    private void Type(LineEdit field)
    {
        if (_type != null) return;
        field.GrabFocus();
        if (!field.IsEditing()) field.Edit();
        AddChild(_type = new ScreenKeys(field, Letter, EndType));
        MoveChild(_ring, -1);
    }

    private static void Letter(string key)
    {
        if (key == "Delete") Tap(Key.Backspace);
        else if (key == "Done") { Tap(Key.Enter); _i._done = 3; } // the field hears about it first
        else Tap(Key.None, char.ConvertToUtf32(key, 0));
    }

    private void EndType()
    {
        _type?.QueueFree(); _type = null; _done = 0;
        if (GetViewport().GuiGetFocusOwner() is LineEdit e) e.ReleaseFocus();
    }

    /// <summary>Buttons with another meaning while the keyboard is on the screen.</summary>
    private bool Typing(string b)
    {
        switch (b)
        {
            case "B": EndType(); return true;
            case "X": Letter("Delete"); return true;
            case "Y": Letter(" "); return true;
            case "Start": Letter("Done"); return true;
            case "LB" or "RB" or "LT" or "RT": _type!.Shift(); return true;
            default: return false;
        }
    }
}
