using Godot;
using PCShop.Play;
using PCShop.Sim;

namespace PCShop.UI;

/// <summary>What the player sees while running the shop: time, money, goal, messages, and help under the crosshair.</summary>
public partial class Hud(Game g) : Control
{
    private World W => g.W;
    private Label _time = null!, _day = null!, _phase = null!, _cash = null!, _level = null!, _goalTitle = null!, _goalHint = null!, _goalCount = null!, _handName = null!, _handCount = null!, _infoTitle = null!, _infoLine = null!, _refused = null!;
    private PanelContainer _phaseChip = null!, _goal = null!, _hand = null!, _info = null!, _talk = null!;
    private TextureRect _weather = null!, _handPhoto = null!, _infoPhoto = null!;
    private ProgressBar _xp = null!, _goalBar = null!;
    private Control _stars = null!, _top = null!, _dot = null!;
    private VBoxContainer _toasts = null!, _chat = null!, _pops = null!;
    private HBoxContainer _prompts = null!, _keys = null!;
    private LineEdit _say = null!;
    private Control _banner = null!;
    private PanelContainer _picks = null!, _alarm = null!, _always = null!;
    private TextureRect _alarmIcon = null!;
    private Label _alarmTitle = null!, _alarmText = null!;
    private string _alarmNow = "";
    private double _pulse;
    private VBoxContainer _pickList = null!;
    private (int, Phase, string, bool) _now = (-1, Phase.Night, "", false);
    private int _minute = -1;
    private string _promptNow = "", _handNow = "?", _goalNow = "", _starsNow = "", _picksNow = "";
    private double _refuse;
    private double _shownCash;
    private Control _feed = null!;
    private float _side = -1;

    private static PanelContainer Glass(Control inside, float pad = 14, float padY = 10)
    {
        var p = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        p.AddThemeStyleboxOverride("panel", Ui.Box(new Color(0.055f, 0.066f, 0.074f, 0.80f), 12, new Color(1, 1, 1, 0.07f), 1, pad, padY));
        p.AddChild(inside);
        return p;
    }

    public override void _Ready()
    {
        Theme = Ui.Theme;
        MouseFilter = MouseFilterEnum.Ignore;
        Ui.Full(this);
        // Time and goal, top left.
        _weather = Ui.Icon("sun", 34, Ui.Gold);
        _phaseChip = Ui.Chip(T("common.open"), Ui.Good, 15);
        _phase = _phaseChip.GetChild<Label>(0);
        var clock = Glass(Ui.Row(14, _weather, Ui.Col(-2, _time = Ui.Label("", 30, null, true), _day = Ui.Label("", 15, Ui.Soft)), Ui.Gap(4), _phaseChip));
        _goalTitle = Ui.Label("", 18, null, true); _goalHint = Ui.Label("", 15, Ui.Soft, false, true); _goalCount = Ui.Label("", 15, Ui.Teal, true);
        _goalBar = Ui.Bar(0, 1, Ui.Teal, 6);
        _goal = Glass(Ui.Col(5, Ui.Row(8, Ui.Icon("flag", 18, Ui.Teal), _goalTitle.Wide(), _goalCount), _goalHint, _goalBar));
        _goal.CustomMinimumSize = new Vector2(330, 0);
        _pickList = Ui.Col(5);
        _picks = Glass(_pickList); _picks.Visible = false; _picks.CustomMinimumSize = new Vector2(330, 0); _picks.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _alarmIcon = Ui.Icon("alert", 30, Ui.Bad); _alarmTitle = Ui.Label("", 19, null, true); _alarmText = Ui.Label("", 15, Ui.Soft, false, true);
        _alarm = Glass(Ui.Row(13, _alarmIcon, Ui.Col(1, _alarmTitle, _alarmText).Wide())); _alarm.Visible = false; _alarm.CustomMinimumSize = new Vector2(330, 0); _alarm.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        var left = Ui.Col(10, clock, _alarm, _goal, _picks);
        clock.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; _goal.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        left.MouseFilter = MouseFilterEnum.Ignore;
        Ui.At(left, 0, 0, 22, 20, 360, 10);
        AddChild(left);
        // Money, level and rating, top right.
        _cash = Ui.Label("", 30, null, true).Right();
        _level = Ui.Label("", 15, Ui.Soft);
        _xp = Ui.Bar(0, 1, Ui.Blue, 6);
        _stars = Ui.Stars(3, 15);
        var money = Glass(Ui.Col(3, _cash, Ui.Row(8, _level, _xp, _stars)));
        money.CustomMinimumSize = new Vector2(270, 0);
        _pops = Ui.Col(0); _pops.MouseFilter = MouseFilterEnum.Ignore;
        _toasts = Ui.Col(8); _toasts.MouseFilter = MouseFilterEnum.Ignore;
        Ui.At(money, 1, 0, -292, 20, 270, 10);
        AddChild(money);
        _feed = Ui.Col(8, _pops, _toasts);
        _feed.MouseFilter = MouseFilterEnum.Ignore;
        AddChild(_feed);
        PlaceFeed();
        _top = left;
        // Crosshair.
        _dot = new Crosshair(g);
        AddChild(_dot);
        // Help and what the player looks at, bottom centre.
        _infoPhoto = Ui.Photo("ssd-brackwell-1t", 44);
        _infoTitle = Ui.Label("", 18, null, true); _infoLine = Ui.Label("", 15, Ui.Soft);
        _info = Glass(Ui.Row(12, _infoPhoto, Ui.Col(-1, _infoTitle, _infoLine)), 12, 7);
        _info.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _prompts = Ui.Row(10); _prompts.Alignment = BoxContainer.AlignmentMode.Center;
        _refused = Ui.Label("", 18, Ui.Coral, true).Centre();
        _refused.AddThemeConstantOverride("outline_size", 8); _refused.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.75f));
        var help = Ui.Col(9, _refused, _info, _prompts);
        help.MouseFilter = MouseFilterEnum.Ignore;
        help.Alignment = BoxContainer.AlignmentMode.End;
        Ui.At(help, 0.5f, 1, -500, -236, 1000, 176); // ends above the keys in the corner, or long hints would lie on them
        AddChild(help);
        // Hands, bottom left.
        _handPhoto = Ui.Photo("ssd-brackwell-1t", 58);
        _handName = Ui.Label("", 18, null, true); _handCount = Ui.Label("", 15, Ui.Soft);
        _hand = Glass(Ui.Row(12, _handPhoto, Ui.Col(-1, _handName, _handCount)), 12, 8);
        var low = Ui.Col(0, Ui.Spring(), _hand); low.MouseFilter = MouseFilterEnum.Ignore;
        _hand.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        Ui.At(low, 0, 1, 22, -110, 420, 88);
        AddChild(low);
        // Keys that always work, bottom right.
        _keys = Ui.Row(16);
        _always = Glass(_keys, 12, 6); _always.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        var corner = Ui.Row(0, Ui.Spring(), _always); corner.MouseFilter = MouseFilterEnum.Ignore;
        Ui.At(corner, 1, 1, -722, -62, 700, 40);
        AddChild(corner);
        ShowKeys();
        // Chat, for playing together.
        _chat = Ui.Col(2); _chat.Alignment = BoxContainer.AlignmentMode.End; _chat.MouseFilter = MouseFilterEnum.Ignore;
        Ui.At(_chat, 0, 1, 22, -400, 420, 240);
        AddChild(_chat);
        _say = Ui.Typed(new LineEdit { PlaceholderText = T("hud.say-something"), MaxLength = 160, Visible = false });
        Ui.At(_say, 0, 1, 22, -152, 420, 38);
        _say.TextSubmitted += t => { g.S.Net?.Talk(t); EndChat(); };
        AddChild(_say);
        AddChild(_banner = new Control { MouseFilter = MouseFilterEnum.Ignore });
        Ui.Full(_banner);
        _shownCash = W.S.Cash.N;
    }

    public void ShowKeys()
    {
        Ui.Clear(_keys);
        if (!App.I.Settings.Hints) return;
        foreach (var (a, t) in new[] { ("map", T("hud.stock-levels")), ("build", T("hud.move-furniture")), ("computer", T("hud.shop-computer")) }) _keys.AddChild(Ui.Row(7, Cap(a), Ui.Label(t, 15, Ui.Soft)));
    }

    /// <summary>Other keys have to be named now: those of a controller, or those of the keyboard again.</summary>
    public void Relabel() { ShowKeys(); _promptNow = "?"; }

    /// <summary>What to press for an action, as it looks on the keyboard, the mouse or the controller. Faint when it is not possible now.</summary>
    public static Control Cap(string action, bool faint = false)
    {
        string key = Controls.KeyName(action), button = Pad.Active ? Pad.For(action) : "";
        Control cap = button != "" ? new PadCap(button) : key is "LMB" or "RMB" ? Ui.Icon(key == "LMB" ? "mouse-left" : "mouse-right", 24) : Key(key switch { "MMB" => T("hud.wheel-button"), _ => key });
        if (faint) cap.Modulate = new Color(1, 1, 1, 0.4f);
        return cap;
    }

    /// <summary>A key as it looks on the keyboard.</summary>
    public static Control Key(string name)
    {
        var p = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        var b = Ui.Box(new Color("f2f5f6"), 6, new Color("b9c4c9"), 0, 8, 1); b.BorderWidthBottom = 3; b.BorderColor = new Color("a9b5bb");
        p.AddThemeStyleboxOverride("panel", b);
        p.AddChild(Ui.Label(name, 15, new Color("13181b"), true).Centre().Min(12));
        return p;
    }

    /// <summary>Messages appear below the cash. At the till, the workbench and so on that place belongs to a panel, and they appear on the left.</summary>
    private void PlaceFeed()
    {
        float side = g.Mode?.Side ?? 0;
        if (side == _side) return;
        _side = side;
        while (side > 0 && _toasts.GetChildCount() > 3) { var old = _toasts.GetChild(0); _toasts.RemoveChild(old); old.QueueFree(); }
        if (side == 0) Ui.At(_feed, 1, 0, -362, 118, 340, 10); else Ui.At(_feed, 0, 0, 22, 112, 330, 10);
    }

    // ---- every frame

    public void Frame(double delta)
    {
        _top.Visible = _stars.GetParent<Control>().Visible = true;
        ShowTime();
        ShowMoney(delta);
        ShowAlarm(delta);
        ShowGoal();
        ShowHands();
        ShowPicks();
        ShowPrompts(delta);
        PlaceFeed();
        _always.Visible = g.Walking && _keys.GetChildCount() > 0;
        _dot.Visible = g.Walking;
    }

    private void ShowTime()
    {
        if (_minute != W.Minute) { _minute = W.Minute; _time.Text = W.ClockText; }
        var now = (W.S.Day, W.S.Phase, W.S.Weather, W.Minute > 19 * 60 + 30);
        if (now == _now) return;
        _now = now;
        _day.Text = DayText(W.S.Day);
        (string text, var c) = W.S.Phase switch { Phase.Open => (T("common.open"), Ui.Good), Phase.Closing => (T("hud.closing"), Ui.Gold), Phase.Morning => (T("hud.not-open-yet"), Ui.Blue), _ => (T("common.closed"), Ui.Violet) };
        _phase.Text = text; _phase.AddThemeColorOverride("font_color", c.Lightened(0.15f));
        _phaseChip.AddThemeStyleboxOverride("panel", Ui.Box(new Color(c, 0.16f), 6, new Color(c, 0.45f), 1, 8, 2));
        bool dark = W.Minute > 19 * 60 + 30;
        _weather.Texture = Icons.Get(W.S.Weather switch { "rain" or "storm" => "rain", "cloud" or "snow" => "cloud", _ => dark ? "moon" : "sun" });
        _weather.SelfModulate = W.S.Weather is "sun" ? dark ? Ui.Violet : Ui.Gold : new Color("9fc4dc");
    }

    private void ShowMoney(double delta)
    {
        double cashNow = W.S.Cash.N;
        if (_shownCash != cashNow) { _shownCash += (cashNow - _shownCash) * (1 - Math.Exp(-9 * delta)); if (Math.Abs(_shownCash - cashNow) < 1) _shownCash = cashNow; }
        string cash = Money.Text(Taka.Of(_shownCash));
        if (_cash.Text != cash) { _cash.Text = cash; _cash.AddThemeColorOverride("font_color", W.S.Cash < Taka.Zero ? Ui.Bad : Ui.Text); }
        int lv = W.S.Level, from = W.LevelXp[lv], to = lv < World.MaxLevel ? W.LevelXp[lv + 1] : from + 1;
        string stars = $"{lv}|{W.S.Xp}|{W.S.Rating:0.0}";
        if (stars == _starsNow) return;
        _starsNow = stars;
        _level.Text = T("common.level", lv);
        _xp.MaxValue = to - from; _xp.Value = lv < World.MaxLevel ? W.S.Xp - from : 1;
        var row = _stars.GetParent(); int at = _stars.GetIndex();
        _stars.QueueFree(); row.RemoveChild(_stars);
        row.AddChild(_stars = Ui.Stars(W.S.Rating, 15)); row.MoveChild(_stars, at);
    }

    private void ShowGoal()
    {
        _goal.Visible = g.Mode == null && W.S.Goal < W.Economy.Goals.Length;
        if (!_goal.Visible) return;
        var o = W.Economy.Goals[W.S.Goal];
        int have = Math.Min(W.Counted(o.Counter), o.Target);
        string now = $"{W.S.Goal}|{have}";
        if (now == _goalNow) return;
        _goalNow = now;
        _goalTitle.Text = o.Title.ToString(); _goalHint.Text = o.Hint.ToString();
        _goalCount.Text = o.Target > 1 ? $"{have} / {o.Target}" : "";
        _goalBar.Visible = o.Target > 1; _goalBar.MaxValue = o.Target; _goalBar.Value = have;
    }

    /// <summary>What cannot wait: a thief in the shop, or a power cut.</summary>
    private void ShowAlarm(double delta)
    {
        var thief = W.S.Customers.Find(c => c.Spotted && W.HasUnit(c.Stolen));
        string now = thief != null ? "t" + thief.Id : W.S.PowerOut ? "p" : "";
        _alarm.Visible = now != "" && g.Sheets.Count == 0;
        if (now == "") { _alarmNow = ""; return; }
        _pulse = (_pulse + delta) % 1.1;
        var c = thief != null ? Ui.Bad : Ui.Gold;
        ((StyleBoxFlat)_alarm.GetThemeStylebox("panel")).BorderColor = new Color(c, 0.30f + 0.55f * (0.5f + 0.5f * MathF.Cos((float)_pulse / 1.1f * Mathf.Tau)));
        if (now == _alarmNow) return;
        _alarmNow = now;
        _alarmIcon.Texture = Icons.Get(thief != null ? "alert" : "bolt"); _alarmIcon.SelfModulate = c;
        _alarmTitle.Text = thief != null ? T("hud.shoplifter") : T("hud.power-cut");
        _alarmText.Text = thief != null ? T("hud.has-pocketed-stop-them-before", thief.Name, W.Data.P(W.U(thief.Stolen).Product).Model) : T("hud.tills-and-computers-are-dark");
    }

    private void ShowHands()
    {
        var h = W.HandOf(g.S.Me);
        string now = h.Carton != 0 && W.CartonById(h.Carton) is { } k ? $"c{k.Product}|{k.Units.Count}" : h.Units.Count > 0 ? "u" + string.Join(",", h.Units) : "";
        _hand.Visible = now != "" && g.Mode == null;
        if (now == _handNow) return;
        _handNow = now;
        if (now == "") return;
        if (h.Carton != 0)
        {
            var c = W.CartonById(h.Carton)!;
            var p = W.Data.P(c.Product);
            _handPhoto.Texture = Ui.PhotoOf(p.Id);
            _handName.Text = p.Name;
            _handCount.Text = c.Units.Count == 0 ? T("hud.the-carton-is-empty") : T("hud.of-in-the-carton", c.Units.Count, p.PackSize);
            return;
        }
        var top = W.Data.P(W.U(h.Units[^1]).Product);
        _handPhoto.Texture = Ui.PhotoOf(top.Id);
        int kinds = h.Units.Select(u => W.U(u).Product).Distinct().Count(), old = h.Units.Count(u => W.U(u).Used);
        var state = W.U(h.Units[^1]).Condition;
        string marks = old == 0 ? "" : h.Units.TrueForAll(u => W.U(u).Condition == state) ? T("hud.condition", SpecText.State(state)) : T("hud.not-new", old);
        _handName.Text = kinds == 1 && h.Units.Count == 1 ? top.Name : kinds == 1 ? $"{h.Units.Count} × {top.Name}" : T("hud.and-more", top.Name, h.Units.Count - 1);
        _handCount.Text = $"{(W.Load(h) == h.Units.Count ? T("hud.of-in-your-hands", h.Units.Count, World.HandLimit) : W.Load(h) >= World.HandRoom - 1 ? T("hud.in-your-hands-no-room", h.Units.Count) : T("hud.in-your-hands", h.Units.Count))}{marks}";
    }

    /// <summary>The list of things to fetch, ticked off as they are found.</summary>
    private void ShowPicks()
    {
        if (g.Picks is { } done && done.Over(W, g.S.Me)) g.Picks = null;
        string now = g.Picks is { } l && g.Walking ? l.Title + string.Join(",", l.Lines.Select(x => l.Got(W, g.S.Me, x.Product))) + W.StockVersion / 8 : "";
        if (now == _picksNow) return;
        _picksNow = now;
        _picks.Visible = now != "";
        Ui.Clear(_pickList);
        if (g.Picks is not { } p || now == "") return;
        _pickList.AddChild(Ui.Row(8, Ui.Icon("list", 18, Ui.Teal), Ui.Label(p.Title, 17, null, true, true).Wide()));
        foreach (var (product, qty) in p.Lines)
        {
            int got = p.Got(W, g.S.Me, product); bool ok = got >= qty;
            _pickList.AddChild(Ui.Row(9, Ui.Icon(ok ? "check" : "minus", 16, ok ? Ui.Good : Ui.Gold), Ui.Col(-2, Ui.Line1((qty > 1 ? $"{qty} × " : "") + W.Data.P(product).Name, 15, ok ? Ui.Faint : Ui.Text, !ok), ok ? null : Ui.Line1(PickList.Where(W, product), 13, Ui.Soft)).Wide()));
        }
    }

    private void ShowPrompts(double delta)
    {
        if (_refuse > 0) { _refuse -= delta; _refused.Modulate = new Color(1, 1, 1, (float)Math.Clamp(_refuse * 2, 0, 1)); }
        _refused.Visible = _refuse > 0;
        var it = g.Interact;
        _info.Visible = g.Walking && it.Info != null;
        if (it.Info is { } i)
        {
            if (_infoTitle.Text != i.Title) { _infoTitle.Text = i.Title; _infoPhoto.Visible = i.Product != ""; if (i.Product != "") _infoPhoto.Texture = Ui.PhotoOf(i.Product); }
            if (_infoLine.Text != i.Line) _infoLine.Text = i.Line;
        }
        string now = g.Walking ? string.Join("|", it.Prompts.Select(p => p.Action + p.Text + p.No)) : "";
        // In front of a brand-new shop, until the player has walked in: how to move at all.
        bool first = now == "" && g.Walking && W.S.Day == 1 && W.S.Phase == Phase.Morning && g.P.Position.Z > 0.2f && App.I.Settings.Hints;
        if (first) now = "first";
        if (now == _promptNow) return;
        _promptNow = now;
        Ui.Clear(_prompts);
        if (now == "") return;
        if (first)
        {
            var walk = Pad.Active ? Ui.Row(9, Cap("forward")) : Ui.Row(4, Cap("forward"), Cap("left"), Cap("back"), Cap("right"), Ui.Gap(3));
            walk.AddChild(Ui.Label(T("hud.walk"), 17));
            foreach (var part in new Control[] { walk, Ui.Row(9, Pad.Active ? new PadCap("R") : Ui.Icon("mouse", 24), Ui.Label(T("common.look-around"), 17)), Ui.Row(9, Cap("run"), Ui.Label(T("hud.run"), 17)) }) _prompts.AddChild(Glass(part, 11, 6));
        }
        foreach (var p in it.Prompts)
        {
            _prompts.AddChild(Glass(Ui.Row(9, Cap(p.Action, p.No != null), Ui.Label(p.No ?? p.Text, 17, p.No == null ? Ui.Text : Ui.Coral)), 11, 6));
        }
    }

    // ---- messages

    public void Refused(Msg why) => Refused(why.ToString());
    public void Refused(string why) { _refused.Text = why; _refuse = 2.6; App.I.Sound.Play("no"); Pad.Rumble(0.35f, 0, 0.09f); }

    public void Toast(Msg text, string tone, string? icon = null, string? title = null) => Toast(text.ToString(), tone, icon, title);
    public void Toast(string text, string tone, string? icon = null, string? title = null)
    {
        // The same words again: the card that is still there stays longer.
        string key = title + "|" + text;
        foreach (var other in _toasts.GetChildren()) if (other.HasMeta("key") && (string)other.GetMeta("key") == key) { other.QueueFree(); _toasts.RemoveChild(other); break; }
        (string symbol, var c) = tone switch { "good" => ("check", Ui.Good), "bad" => ("alert", Ui.Bad), "warn" => ("alert", Ui.Gold), "news" => ("news", Ui.Violet), "web" => ("globe", Ui.Blue), "star" => ("star", Ui.Gold), _ => ("info", Ui.Blue) };
        var words = Ui.Col(0, title == null ? null : Ui.Label(title, 16, c.Lightened(0.2f), true, true), Ui.Label(text, 16, null, false, true));
        var card = Glass(Ui.Row(11, Ui.Icon(icon ?? symbol, 20, c, icon == "star"), words.Wide()), 13, 9);
        ((StyleBoxFlat)card.GetThemeStylebox("panel")).BorderColor = new Color(c, 0.35f);
        card.SetMeta("key", key);
        _toasts.AddChild(card);
        while (_toasts.GetChildCount() > (_side > 0 ? 3 : 5)) { var old = _toasts.GetChild(0); _toasts.RemoveChild(old); old.QueueFree(); }
        card.Modulate = new Color(1, 1, 1, 0);
        var t = card.CreateTween();
        t.TweenProperty(card, "modulate:a", 1f, 0.18f);
        t.TweenInterval(4.2 + text.Length * 0.035);
        t.TweenProperty(card, "modulate:a", 0f, 0.5f);
        t.TweenCallback(Callable.From(card.QueueFree));
        App.I.Sound.Play(tone is "bad" or "warn" ? "note-bad" : "note");
    }

    /// <summary>A sum that rises beside the cash, such as +৳২,৪৫০.</summary>
    private void Pop(Taka amount)
    {
        var l = Ui.Label(Money.Signed(amount), 20, amount > Taka.Zero ? Ui.Good : Ui.Coral, true).Right();
        l.AddThemeConstantOverride("outline_size", 6); l.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.5f));
        _pops.AddChild(l);
        while (_pops.GetChildCount() > 4) { var old = _pops.GetChild(0); _pops.RemoveChild(old); old.QueueFree(); }
        var t = l.CreateTween();
        t.TweenInterval(1.6); t.TweenProperty(l, "modulate:a", 0f, 0.6f); t.TweenCallback(Callable.From(l.QueueFree));
    }

    /// <summary>Large words across the screen for special moments.</summary>
    public void Banner(string title, string text, string icon, Color c)
    {
        Ui.Clear(_banner);
        var card = Glass(Ui.Row(20, Ui.Icon(icon, 54, c, icon == "star"), Ui.Col(2, Ui.Label(title, 32, null, true), Ui.Label(text, 18, Ui.Soft, false, true).Min(420))), 28, 18);
        ((StyleBoxFlat)card.GetThemeStylebox("panel")).BorderColor = new Color(c, 0.5f);
        var mid = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        mid.SetAnchorsPreset(LayoutPreset.TopWide); mid.OffsetTop = 110; mid.OffsetBottom = 260;
        mid.AddChild(card);
        _banner.AddChild(mid);
        mid.Modulate = new Color(1, 1, 1, 0);
        var t = mid.CreateTween();
        t.TweenProperty(mid, "modulate:a", 1f, 0.25f); t.TweenInterval(5); t.TweenProperty(mid, "modulate:a", 0f, 0.7f); t.TweenCallback(Callable.From(mid.QueueFree));
    }

    public void Happened(SimEvent e)
    {
        if (e.Kind.StartsWith("note:")) { Toast(e.Text, e.Kind[5..]); return; }
        switch (e.Kind)
        {
            case "sale": Pop(e.Amount); break;
            case "news": Toast(e.Text, "news", null, T("common.news")); break;
            case "ordered": Pop(-e.Amount); Toast(T("common.ordered-from", e.Text), "good"); break;
            case "claimed": Pop(e.Amount); Toast(e.B == 1 ? T("hud.takes-the-carton-back-and", e.Text, e.Amount) : T("hud.pays", e.Text, e.Amount), "good", "truck"); break;
            case "weborder": Toast($"{e.Text} · {Money.Text(e.Amount)}", "web", null, T("hud.new-online-order")); break;
            case "review": Toast(e.Text, "star", "star", new string('★', e.A) + new string('☆', 5 - e.A)); break;
            case "job": Toast(W.JobById(e.A) is { } taken ? $"{taken.Customer}: {taken.Title}" : "", "good", "wrench", T("hud.job-accepted")); break;
            case "promoted": Toast(T("hud.is-now", e.Text, W.StaffById(e.A) is { } up ? World.TitleInText(up) : default(Msg)), "good", "medal", T("hud.promotion")); break;
            case "hired": Toast(T("hud.starts-right-away", e.Text), "good", "user", T("hud.welcome-to-the-team")); break;
            case "driver": Toast(T("hud.takes-to-customers-in-town", W.StaffById(e.A) is { } driver ? World.First(driver) : default, e.B == 1 ? T("hud.a-parcel") : T("hud.parcels", e.B)), "good", "truck"); break;
            case "regular": g.Bubbles.Heart(e.B); break;
            case "courier": Toast(T("hud.the-courier-has-picked-up"), "good", "truck"); break;
            case "goal": Banner(T("hud.goal-reached"), e.Text + (e.Amount > Taka.Zero ? $"  ·  {Money.Signed(e.Amount)}" : ""), "flag", Ui.Teal); App.I.Sound.Play("goal"); break;
            case "level": Banner(T("common.level", e.A), T("hud.new", string.Join(", ", W.NewAt(e.A).Take(6))), "star", Ui.Gold); App.I.Sound.Play("level"); break;
            case "help": App.I.Sound.Play("ask", new Vector3(e.X, 1.6f, e.Z)); break;
        }
    }

    // ---- chat

    public void StartChat() { _say.Visible = true; _say.GrabFocus(); g.P.Frozen = true; }
    private void EndChat() { _say.Text = ""; _say.ReleaseFocus(); _say.Visible = false; g.P.Frozen = !g.Walking; }
    public override void _Input(InputEvent e) { if (_say is { Visible: true } && e is InputEventKey { Pressed: true, Keycode: Godot.Key.Escape }) { EndChat(); GetViewport().SetInputAsHandled(); } }

    public void Chat(int who, string text)
    {
        string name = who == 0 ? "" : W.HandOf(who).Name + ": ";
        var l = Ui.Label(name + text, 17, who == 0 ? Ui.Gold : Ui.Text, who == 0, true);
        l.AddThemeConstantOverride("outline_size", 7); l.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.7f));
        _chat.AddChild(l);
        var t = l.CreateTween(); t.TweenInterval(12); t.TweenProperty(l, "modulate:a", 0f, 1f); t.TweenCallback(Callable.From(l.QueueFree));
        App.I.Sound.Play("note");
    }
}

/// <summary>A small dot that opens into a ring when something can be done.</summary>
public partial class Crosshair(Game g) : Control
{
    private float _open;
    public override void _Ready() { Ui.At(this, 0.5f, 0.5f, 0, 0, 0, 0); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Process(double delta)
    {
        float want = g.Interact.Prompts.Count > 0 ? 1 : 0;
        if (Math.Abs(_open - want) < 0.001f) return;
        _open = Mathf.MoveToward(_open, want, (float)delta * 9);
        QueueRedraw();
    }
    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, 3.4f, new Color(0, 0, 0, 0.35f), true, -1, true);
        DrawCircle(Vector2.Zero, 2.2f, new Color(1, 1, 1, 0.92f), true, -1, true);
        if (_open > 0.01f) { DrawArc(Vector2.Zero, 6 + 5 * _open, 0, Mathf.Tau, 40, new Color(0, 0, 0, 0.3f * _open), 3.6f, true); DrawArc(Vector2.Zero, 6 + 5 * _open, 0, Mathf.Tau, 40, new Color(1, 1, 1, 0.9f * _open), 1.8f, true); }
    }
}
