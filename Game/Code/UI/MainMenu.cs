using Godot;
using PCShop.Sim;

namespace PCShop.UI;

/// <summary>The first screen: continue, new game, load, play together, settings. A running shop is visible behind it.</summary>
public partial class MainMenu(string message) : Control
{
    private PanelContainer _page = null!;
    private VBoxContainer _pageBody = null!;
    private Label _pageTitle = null!, _note = null!;
    private VBoxContainer _buttons = null!;
    private string _open = "";
    private Net? _joining;
    private Label? _status;
    private Finder? _finder;
    private VBoxContainer? _found;
    private string _mode = "career";
    private (int Money, int Tax, int Visitors, int Market, int Theft, int Power) _rules = (0, 5, 100, 100, 1, 1);

    public override void _Ready()
    {
        Theme = Ui.Theme;
        Ui.Full(this);
        MouseFilter = MouseFilterEnum.Ignore;
        // Dark towards the left, so that text stays readable over the picture.
        var g = new Gradient(); g.SetColor(0, new Color(0.02f, 0.028f, 0.032f, 0.94f)); g.SetColor(1, new Color(0.02f, 0.028f, 0.032f, 0));
        var shade = new TextureRect { Texture = new GradientTexture2D { Gradient = g, Width = 256, Height = 4, FillTo = new Vector2(1, 0) }, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(LayoutPreset.LeftWide); shade.OffsetRight = 900; AddChild(shade);

        var logo = Loading.Logo(1.15f); logo.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _buttons = Ui.Col(8);
        var left = Ui.Col(0, logo, Ui.Gap(0, 34), _buttons, Ui.Spring(), _note = Ui.Label("", 16, Ui.Gold, false, true), Ui.Gap(0, 8), Ui.Label(T("menu.version", App.Version), 14, Ui.Faint));
        left.MouseFilter = MouseFilterEnum.Ignore;
        left.SetAnchorsPreset(LayoutPreset.LeftWide); left.OffsetLeft = 78; left.OffsetRight = 78 + 330; left.OffsetTop = 84; left.OffsetBottom = -34;
        AddChild(left);
        Buttons();

        _pageTitle = Ui.Label("", 26, null, true); _pageBody = Ui.Col(14);
        _page = Ui.Card(Ui.Col(18, Ui.Row(10, _pageTitle.Wide(), Ui.IconButton("x", () => Show(""), T("menu.close"), 20, Ui.Soft)), _pageBody.Tall()), 28, new Color(Ui.Panel, 0.96f), Ui.Line, 18);
        _page.SetAnchorsPreset(LayoutPreset.VcenterWide);
        _page.AnchorLeft = 0; _page.AnchorRight = 0; _page.AnchorTop = 0; _page.AnchorBottom = 1;
        _page.OffsetLeft = 470; _page.OffsetRight = 470 + 760; _page.OffsetTop = 84; _page.OffsetBottom = -84;
        _page.Visible = false;
        AddChild(_page);
        void Fit() => _page.Scale = Vector2.One * Ui.FitScale(_page, new Vector2(Size.X - 470 - 10, Size.Y - 84 - 20));
        Resized += Fit; _page.MinimumSizeChanged += Fit; Fit();
        if (message != "") Problem(message);
    }

    public override void _ExitTree() { _finder?.Close(); }

    /// <summary>What a controller moves around in: the open page, or the list of pages.</summary>
    public Control Front => _page.Visible ? _page : this;

    /// <summary>Opens one of the pages.</summary>
    public void Go(string page) { if (_open != page) Show(page); }
    public void Note(string text) => _note.Text = text;
    public void Problem(string text) { _note.Text = text; App.I.Sound.Play("no"); }

    private void Buttons()
    {
        Ui.Clear(_buttons);
        void B(string text, string icon, Action act, bool main = false, string under = "")
        {
            var b = Ui.Button("", act, main ? "main" : "flat");
            b.CustomMinimumSize = new Vector2(330, under == "" ? 48 : 66);
            var words = Ui.Col(-3, Ui.Label(text, 21, null, true), under == "" ? null : Ui.Line1(under, 15, new Color(1, 1, 1, 0.8f)));
            var row = Ui.Pad(Ui.Row(15, Ui.Icon(icon, 23, main ? Colors.White : Ui.Teal), words.Wide().Mid()), 16, 4);
            void Quiet(Control c) { c.MouseFilter = MouseFilterEnum.Ignore; foreach (var k in c.GetChildren().OfType<Control>()) Quiet(k); }
            Quiet(row); Ui.Full(row); b.AddChild(row);
            _buttons.AddChild(b);
        }
        var all = Saves.List();
        var last = all.FirstOrDefault(i => i.Is == SaveState.Good || i.Copy != null);
        if (last is { Is: SaveState.Good }) B(T("menu.continue"), "play", () => App.I.Load(last), true, T("menu.day", last.Shop, last.Day, last.Cash));
        else if (last != null) B(T("menu.continue"), "play", () => Show("load"), true, T("menu.the-last-save-is-damaged"));
        B(T("menu.new-game"), "plus", () => Show("new"), last == null);
        if (all.Count > 0) B(T("menu.load-game"), "folder", () => Show("load"));
        B(T("menu.play-together"), "users", () => Show("together"));
        B(T("menu.settings"), "gear", () => Show("settings"));
        B(T("menu.about"), "info", () => Show("about"));
        B(T("menu.quit"), "exit", App.I.Quit);
    }

    private void Show(string page)
    {
        _open = _open == page ? "" : page;
        _note.Text = "";
        _status = null; _found = null; _finder?.Close(); _finder = null;
        _joining?.Close(); _joining = null;
        _page.Visible = _open != "";
        Ui.Clear(_pageBody);
        _pageTitle.Text = _open switch { "new" => T("menu.new-game"), "load" => T("menu.load-game"), "together" => T("menu.play-together"), "settings" => T("menu.settings"), "about" => T("menu.about"), _ => "" };
        switch (_open)
        {
            case "new": NewPage(); break;
            case "load": LoadPage(false); break;
            case "together": TogetherPage(); break;
            case "settings": _pageBody.AddChild(new SettingsPage().Tall()); break;
            case "about": AboutPage(); break;
        }
    }

    // ---- new game

    private const string DefaultName = "Testbench";

    private void NewPage()
    {
        var name = Ui.Typed(new LineEdit { Text = DefaultName, MaxLength = 22, CustomMinimumSize = new Vector2(0, 46) });
        name.AddThemeFontSizeOverride("font_size", 20);
        _pageBody.AddChild(Ui.Col(6, Ui.Label(T("menu.name-of-your-shop"), 16, Ui.Soft), name));
        var modes = Ui.Row(12);
        void Fill()
        {
            Ui.Clear(modes);
            void Card(string id, string title, string text, string icon)
            {
                var b = new Button { FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 170), MouseDefaultCursorShape = CursorShape.PointingHand }.Wide();
                if (_mode == id) b.AddThemeStyleboxOverride("normal", Ui.Box(new Color("17332f"), 12, Ui.Teal, 2, 12, 6));
                var mark = Ui.Icon(icon, 34, Ui.Teal).Min(34, 34); mark.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
                var c = Ui.Pad(Ui.Col(7, mark, Ui.Label(title, 21, null, true), Ui.Label(text, 16, Ui.Soft, false, true)), 18, 16);
                void Quiet(Control k) { k.MouseFilter = MouseFilterEnum.Ignore; foreach (var n in k.GetChildren().OfType<Control>()) Quiet(n); }
                Quiet(c); Ui.Full(c); b.AddChild(c);
                b.Pressed += () => { Ui.Click?.Invoke(); _mode = id; Fill(); };
                modes.AddChild(b);
            }
            Card("career", T("menu.career"), T("menu.start-small-with-and-a", App.I.Data.Economy.StartCash.Career), "flag");
            Card("sandbox", T("menu.free-play"), T("menu.everything-is-unlocked-and-there", App.I.Data.Economy.StartCash.Sandbox), "paint");
        }
        Fill();
        _pageBody.AddChild(Ui.Col(6, Ui.Label(T("menu.how-would-you-like-to"), 16, Ui.Soft), modes));
        // The rules can stay as they are. Whoever wants to can make life easier or harder.
        var rules = new GridContainer { Columns = 2 }; rules.AddThemeConstantOverride("h_separation", 34); rules.AddThemeConstantOverride("v_separation", 7);
        void Rule(string title, string tip, (string Text, int Value)[] choices, int now, Action<int> set)
        {
            int at = Math.Max(0, Array.FindIndex(choices, c => c.Value == now));
            var value = Ui.Label(choices[at].Text, 17, null, true).Min(136);
            void Step(int d) { at = Math.Clamp(at + d, 0, choices.Length - 1); value.Text = choices[at].Text; set(choices[at].Value); }
            rules.AddChild(Ui.Row(8, Ui.Label(title, 16, Ui.Soft).Wide().Mid(), Table.Stepper(value, Step)).Wide().Tip(tip));
        }
        (string, int)[] yesNo = [(T("common.off"), 0), (T("common.on"), 1)];
        Rule(T("menu.starting-money"), T("menu.0-keeps-what-the-way"), [(T("menu.as-above"), 0), .. new[] { 2_50_000, 5_00_000, 10_00_000, 25_00_000, 1_00_00_000 }.Select(n => (Money.Text(new Taka(n)), n))], _rules.Money, v => _rules.Money = v);
        Rule(T("common.sales-tax"), T("menu.part-of-every-sale-that"), [(T("menu.no-tax"), 0), ("5 %", 5), ("10 %", 10), ("15 %", 15), ("20 %", 20), ("25 %", 25)], _rules.Tax, v => _rules.Tax = v);
        Rule(T("common.visitors"), T("menu.how-many-people-come-by"), [(T("menu.visitors-few"), 70), (T("menu.normal"), 100), (T("menu.visitors-many"), 135)], _rules.Visitors, v => _rules.Visitors = v);
        Rule(T("menu.market-prices"), T("menu.how-much-prices-move-from"), [(T("menu.market-calm"), 50), (T("menu.normal"), 100), (T("menu.market-wild"), 180)], _rules.Market, v => _rules.Market = v);
        Rule(T("common.shoplifters"), T("menu.from-day-4-on-some"), yesNo, _rules.Theft, v => _rules.Theft = v);
        Rule(T("common.power-cuts"), T("menu.now-and-then-the-main"), yesNo, _rules.Power, v => _rules.Power = v);
        _pageBody.AddChild(Ui.Col(6, Ui.Label(T("menu.rules"), 16, Ui.Soft), Ui.Card(rules, 16, Ui.Ink)));
        _pageBody.AddChild(Ui.Spring());
        void Start(bool host) => App.I.StartNew(new NewGame
        {
            ShopName = name.Text.Trim() == "" ? DefaultName : name.Text.Trim(), Mode = _mode, Cash = new Taka(_rules.Money), TaxPercent = _rules.Tax, Visitors = _rules.Visitors / 100.0, MarketMoves = _rules.Market / 100.0, Theft = _rules.Theft == 1, PowerCuts = _rules.Power == 1,
        }, host);
        _pageBody.AddChild(Ui.Row(10, Ui.Button(T("menu.start-and-invite-friends"), () => Start(true), "", "users"), Ui.Spring(), Ui.Button(T("menu.start"), () => Start(false), "main", "play").Min(180, 48)));
    }

    // ---- load

    private void LoadPage(bool host)
    {
        var list = Ui.Col(8);
        foreach (var i in Saves.List())
        {
            var info = i; var open = i.Is == SaveState.Good ? i : i.Copy;
            var words = Ui.Col(0, Ui.Row(8, Ui.Label(i.Shop == "" ? i.Slot : i.Shop, 19, null, true), i.Auto ? Ui.Chip(T("menu.autosave"), Ui.Soft, 13) : null, i.Mode == "sandbox" ? Ui.Chip(T("menu.free-play"), Ui.Violet, 13) : null), i.Shop == "" ? null : Ui.Label(T("menu.day-level-h-played", i.Day, i.Level, i.Cash, i.Played / 3600), 16, Ui.Soft), Ui.Label(DateText(i.When), 14, Ui.Faint));
            if (i.Is != SaveState.Good) words.AddChild(Ui.Row(8, Ui.Icon("alert", 17, Ui.Gold), Ui.Label(Trouble(i), 15, Ui.Gold, false, true).Wide()));
            var earlier = Ui.Col(6); earlier.Visible = false;
            Button trash = null!;
            trash = Ui.IconButton("trash", () => { if (trash.HasMeta("sure")) { Saves.Delete(info); Refresh(); } else { trash.SetMeta("sure", true); trash.Text = T("menu.delete"); trash.AddThemeColorOverride("font_color", Ui.Bad); } }, T("menu.delete-this-save"), 18, Ui.Soft);
            var back = Ui.IconButton("rotate", () => { if (earlier.GetChildCount() == 0) Earlier(earlier, info, host); earlier.Visible = !earlier.Visible; }, T("menu.go-back-to-an-earlier"), 18, Ui.Soft);
            var go = open == null ? null : Ui.Button(open != i ? T("menu.open-the-copy") : host ? T("menu.open-for-friends") : T("menu.load"), () => App.I.Load(open, host), "main");
            list.AddChild(Ui.Card(Ui.Col(8, Ui.Row(14, words.Wide(), trash, back, go), earlier), 14));
        }
        void Refresh() { Ui.Clear(_pageBody); LoadPage(host); Buttons(); }
        if (list.GetChildCount() == 0) list.AddChild(Ui.Label(T("menu.there-are-no-saved-games"), 18, Ui.Soft));
        _pageBody.AddChild(Ui.Scroll(list));
    }

    /// <summary>What is wrong with a save, and what can be done about it.</summary>
    private static string Trouble(SaveInfo i)
    {
        if (i.Is == SaveState.Newer) return T("game.this-save-is-newer");
        if (i.Is == SaveState.Locked) return T("menu.another-program-is-using-this");
        string what = i.Is == SaveState.Missing ? T("menu.the-file-is-gone") : i.Why switch { "empty" => T("menu.damaged-empty"), "cut" => T("menu.damaged-cut"), _ => T("menu.damaged-changed") };
        return what + " " + (i.Copy is { } c ? T("menu.the-copy-from-day-is", c.Day, World.Time(c.Minute)) : T("menu.there-is-no-copy-that"));
    }

    /// <summary>The copies the game has kept of one save, for going back a little.</summary>
    private static void Earlier(VBoxContainer to, SaveInfo i, bool host)
    {
        var all = Saves.CopiesOf(i);
        to.AddChild(Ui.Label(all.Count == 0 ? T("menu.there-are-no-earlier-copies") : T("menu.earlier-copies-of-this-save"), 15, Ui.Soft));
        foreach (var c in all) to.AddChild(Ui.Row(12, Ui.Label(T("menu.day-at", c.Day, World.Time(c.Minute), c.Cash), 16).Wide(), Ui.Label(DateText(c.When), 14, Ui.Faint), Ui.Button(T("menu.go-back-to-this"), () => App.I.Load(c, host), "flat")));
    }

    // ---- together

    private void TogetherPage()
    {
        _pageBody.AddChild(Ui.Label(T("menu.up-to-four-people-run"), 17, Ui.Soft, false, true));
        _pageBody.AddChild(Ui.Row(10, Ui.Button(T("menu.open-a-saved-shop"), () => { Ui.Clear(_pageBody); LoadPage(true); }, "", "folder").Wide(), Ui.Button(T("menu.open-a-new-shop"), () => Show("new"), "", "plus").Wide()));
        _pageBody.AddChild(new HSeparator());
        _pageBody.AddChild(Ui.Label(T("menu.shops-in-your-network"), 19, null, true));
        _pageBody.AddChild(_found = Ui.Col(8));
        _finder = new Finder();
        ShowFound();
        var address = Ui.Typed(new LineEdit { PlaceholderText = T("menu.address-for-example-192-168"), CustomMinimumSize = new Vector2(0, 44) });
        address.TextSubmitted += Join;
        _pageBody.AddChild(Ui.Col(6, Ui.Label(T("menu.or-enter-an-address"), 16, Ui.Soft), Ui.Row(10, address.Wide(), Ui.Button(T("menu.join"), () => Join(address.Text), "main"))));
        _pageBody.AddChild(_status = Ui.Label("", 17, Ui.Teal, true, true));
    }

    private void ShowFound()
    {
        if (_found == null || _finder == null) return;
        Ui.Clear(_found);
        if (_finder.List.Count == 0) { _found.AddChild(Ui.Label(T("menu.none-found-yet-looking"), 16, Ui.Soft)); return; }
        foreach (var f in _finder.List) { string a = f.Address; _found.AddChild(Ui.Card(Ui.Row(12, Ui.Icon("shop", 24, Ui.Teal), Ui.Col(-2, Ui.Label(f.Shop, 18, null, true), Ui.Label(T("menu.day-of-players", f.Day, f.Players, World.MaxPlayers), 15, Ui.Soft)).Wide(), Ui.Button(T("menu.join"), () => Join(a), "main")), 12)); }
    }

    private void Join(string address)
    {
        _joining?.Close(); _joining = null;
        var (net, error) = Net.Join(App.I.Data, App.I.Settings.PlayerName, address);
        if (net == null) { Problem(error!); return; }
        _joining = net;
        net.Ready += (w, me) => { if (_joining != net) return; _joining = null; App.I.Play(new Session(w) { Me = me, Net = net }); };
        net.Ended += why => { if (_joining != net) return; _joining = null; if (_status != null) _status.Text = ""; Problem(why); };
    }

    public override void _Process(double delta)
    {
        if (_finder != null && _finder.Poll(delta)) ShowFound();
        if (_joining is { } n) { if (_status != null) _status.Text = n.Status + "…"; n.Poll(null, delta); }
    }

    public override void _Input(InputEvent e) { if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape } && _open != "" && GetViewport().GuiGetFocusOwner() is not LineEdit) { Show(""); GetViewport().SetInputAsHandled(); } }

    // ---- about

    private void AboutPage()
    {
        var c = Ui.Col(12);
        void P(string title, string text) => c.AddChild(Ui.Col(2, Ui.Label(title, 18, null, true), Ui.Label(text, 16, Ui.Soft, false, true)));
        P(T("menu.the-game"), T("menu.shop-rules-models-boxes-sounds"));
        P(T("menu.people"), T("menu.characters-and-their-movements-microsoft"));
        P(T("menu.surfaces-and-street-props"), T("menu.photographed-materials-and-some-props"));
        P(T("menu.sounds"), T("menu.recorded-sounds-from-public-domain"));
        P(T("menu.lettering"), T("menu.barlow-by-jeremy-tribby-and"));
        P(T("menu.engine"), T("menu.godot-engine-copyright-godot-engine"));
        P(T("menu.licence-texts"), T("menu.all-of-them-stand-in"));
        _pageBody.AddChild(Ui.Scroll(c));
    }
}
