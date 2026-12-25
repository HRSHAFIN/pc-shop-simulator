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
        var left = Ui.Col(0, logo, Ui.Gap(0, 34), _buttons, Ui.Spring(), _note = Ui.Label("", 16, Ui.Gold, false, true), Ui.Gap(0, 8), Ui.Label("Version 1.0", 14, Ui.Faint));
        left.MouseFilter = MouseFilterEnum.Ignore;
        left.SetAnchorsPreset(LayoutPreset.LeftWide); left.OffsetLeft = 78; left.OffsetRight = 78 + 330; left.OffsetTop = 84; left.OffsetBottom = -34;
        AddChild(left);
        Buttons();

        _pageTitle = Ui.Label("", 26, null, true); _pageBody = Ui.Col(14);
        _page = Ui.Card(Ui.Col(18, Ui.Row(10, _pageTitle.Wide(), Ui.IconButton("x", () => Show(""), "Close", 20, Ui.Soft)), _pageBody.Tall()), 28, new Color(Ui.Panel, 0.96f), Ui.Line, 18);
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
        var last = Saves.List().FirstOrDefault();
        if (last != null) B("Continue", "play", () => App.I.Load(last), true, $"{last.Shop} · day {last.Day} · {Money.Round(last.Cash)}");
        B("New game", "plus", () => Show("New game"), last == null);
        if (last != null) B("Load game", "folder", () => Show("Load game"));
        B("Play together", "users", () => Show("Play together"));
        B("Settings", "gear", () => Show("Settings"));
        B("About", "info", () => Show("About"));
        B("Quit", "exit", App.I.Quit);
    }

    private void Show(string page)
    {
        _open = _open == page ? "" : page;
        _note.Text = "";
        _status = null; _found = null; _finder?.Close(); _finder = null;
        _joining?.Close(); _joining = null;
        _page.Visible = _open != "";
        Ui.Clear(_pageBody);
        _pageTitle.Text = _open;
        switch (_open)
        {
            case "New game": NewPage(); break;
            case "Load game": LoadPage(false); break;
            case "Play together": TogetherPage(); break;
            case "Settings": _pageBody.AddChild(new SettingsPage().Tall()); break;
            case "About": AboutPage(); break;
        }
    }

    // ---- new game

    private void NewPage()
    {
        var name = Ui.Typed(new LineEdit { Text = "Testbench", MaxLength = 22, CustomMinimumSize = new Vector2(0, 46) });
        name.AddThemeFontSizeOverride("font_size", 20);
        _pageBody.AddChild(Ui.Col(6, Ui.Label("Name of your shop", 16, Ui.Soft), name));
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
            Card("career", "Career", "Start small with $4,500 and a few cartons. Goals lead you from the first sale to a chain of rooms, staff and an online store.", "flag");
            Card("sandbox", "Free play", "Everything is unlocked and there is $50,000 in the bank. Build the shop you like.", "paint");
        }
        Fill();
        _pageBody.AddChild(Ui.Col(6, Ui.Label("How would you like to play?", 16, Ui.Soft), modes));
        // The rules can stay as they are. Whoever wants to can make life easier or harder.
        var rules = new GridContainer { Columns = 2 }; rules.AddThemeConstantOverride("h_separation", 34); rules.AddThemeConstantOverride("v_separation", 7);
        void Rule(string title, string tip, (string Text, int Value)[] choices, int now, Action<int> set)
        {
            int at = Math.Max(0, Array.FindIndex(choices, c => c.Value == now));
            var value = Ui.Label(choices[at].Text, 17, null, true).Min(136);
            void Step(int d) { at = Math.Clamp(at + d, 0, choices.Length - 1); value.Text = choices[at].Text; set(choices[at].Value); }
            rules.AddChild(Ui.Row(8, Ui.Label(title, 16, Ui.Soft).Wide().Mid(), Table.Stepper(value, Step)).Wide().Tip(tip));
        }
        (string, int)[] yesNo = [("off", 0), ("on", 1)];
        Rule("Starting money", "0 keeps what the way of playing gives", [("as above", 0), ("$2,500", 2_500), ("$10,000", 10_000), ("$25,000", 25_000), ("$100,000", 100_000), ("$500,000", 500_000)], _rules.Money, v => _rules.Money = v);
        Rule("Sales tax", "Part of every sale that goes to the tax office", [("none", 0), ("5 %", 5), ("10 %", 10), ("15 %", 15), ("20 %", 20), ("25 %", 25)], _rules.Tax, v => _rules.Tax = v);
        Rule("Visitors", "How many people come by", [("few", 70), ("normal", 100), ("many", 135)], _rules.Visitors, v => _rules.Visitors = v);
        Rule("Market prices", "How much prices move from day to day", [("calm", 50), ("normal", 100), ("wild", 180)], _rules.Market, v => _rules.Market = v);
        Rule("Shoplifters", "From day 4 on, some visitors do not intend to pay", yesNo, _rules.Theft, v => _rules.Theft = v);
        Rule("Power cuts", "Now and then the main switch trips", yesNo, _rules.Power, v => _rules.Power = v);
        _pageBody.AddChild(Ui.Col(6, Ui.Label("Rules", 16, Ui.Soft), Ui.Card(rules, 16, Ui.Ink)));
        _pageBody.AddChild(Ui.Spring());
        void Start(bool host) => App.I.StartNew(new NewGame
        {
            ShopName = name.Text.Trim() == "" ? "Testbench" : name.Text.Trim(), Mode = _mode, Cash = _rules.Money * 100L, TaxPercent = _rules.Tax, Visitors = _rules.Visitors / 100.0, MarketMoves = _rules.Market / 100.0, Theft = _rules.Theft == 1, PowerCuts = _rules.Power == 1,
        }, host);
        _pageBody.AddChild(Ui.Row(10, Ui.Button("Start and invite friends", () => Start(true), "", "users"), Ui.Spring(), Ui.Button("Start", () => Start(false), "main", "play").Min(180, 48)));
    }

    // ---- load

    private void LoadPage(bool host)
    {
        var list = Ui.Col(8);
        foreach (var i in Saves.List())
        {
            var info = i;
            var words = Ui.Col(0, Ui.Row(8, Ui.Label(i.Shop, 19, null, true), i.Auto ? Ui.Chip("Autosave", Ui.Soft, 13) : null, i.Mode == "sandbox" ? Ui.Chip("Free play", Ui.Violet, 13) : null), Ui.Label($"Day {i.Day} · level {i.Level} · {Money.Round(i.Cash)} · {i.Played / 3600:0.0} h played", 16, Ui.Soft), Ui.Label(i.When.ToString("d MMMM yyyy, HH:mm", System.Globalization.CultureInfo.InvariantCulture), 14, Ui.Faint));
            Button trash = null!;
            trash = Ui.IconButton("trash", () => { if (trash.HasMeta("sure")) { Saves.Delete(info.File); Refresh(); } else { trash.SetMeta("sure", true); trash.Text = "Delete?"; trash.AddThemeColorOverride("font_color", Ui.Bad); } }, "Delete this save", 18, Ui.Soft);
            list.AddChild(Ui.Card(Ui.Row(14, words.Wide(), trash, Ui.Button(host ? "Open for friends" : "Load", () => App.I.Load(info, host), "main")), 14));
        }
        void Refresh() { Ui.Clear(_pageBody); LoadPage(host); Buttons(); }
        if (list.GetChildCount() == 0) list.AddChild(Ui.Label("There are no saved games yet.", 18, Ui.Soft));
        _pageBody.AddChild(Ui.Scroll(list));
    }

    // ---- together

    private void TogetherPage()
    {
        _pageBody.AddChild(Ui.Label("Up to four people run one shop. One of you opens the shop, the others join over the same network, or over the internet if the host's router lets port 27350 (UDP) through.", 17, Ui.Soft, false, true));
        _pageBody.AddChild(Ui.Row(10, Ui.Button("Open a saved shop", () => { Ui.Clear(_pageBody); LoadPage(true); }, "", "folder").Wide(), Ui.Button("Open a new shop", () => Show("New game"), "", "plus").Wide()));
        _pageBody.AddChild(new HSeparator());
        _pageBody.AddChild(Ui.Label("Shops in your network", 19, null, true));
        _pageBody.AddChild(_found = Ui.Col(8));
        _finder = new Finder();
        ShowFound();
        var address = Ui.Typed(new LineEdit { PlaceholderText = "Address, for example 192.168.1.20", CustomMinimumSize = new Vector2(0, 44) });
        address.TextSubmitted += Join;
        _pageBody.AddChild(Ui.Col(6, Ui.Label("Or enter an address", 16, Ui.Soft), Ui.Row(10, address.Wide(), Ui.Button("Join", () => Join(address.Text), "main"))));
        _pageBody.AddChild(_status = Ui.Label("", 17, Ui.Teal, true, true));
    }

    private void ShowFound()
    {
        if (_found == null || _finder == null) return;
        Ui.Clear(_found);
        if (_finder.List.Count == 0) { _found.AddChild(Ui.Label("None found yet. Looking…", 16, Ui.Soft)); return; }
        foreach (var f in _finder.List) { string a = f.Address; _found.AddChild(Ui.Card(Ui.Row(12, Ui.Icon("shop", 24, Ui.Teal), Ui.Col(-2, Ui.Label(f.Shop, 18, null, true), Ui.Label($"Day {f.Day} · {f.Players} of {World.MaxPlayers} players", 15, Ui.Soft)).Wide(), Ui.Button("Join", () => Join(a), "main")), 12)); }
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
        P("The game", "Shop, rules, models, boxes, sounds and music were made for this game. All product and company names are invented; any likeness to real ones is chance.");
        P("People", "Characters and their movements: Microsoft Rocketbox Avatar Library, MIT licence.");
        P("Surfaces and street props", "Photographed materials and some props: Poly Haven, public domain (CC0).");
        P("Sounds", "Recorded sounds from public domain (CC0) collections on OpenGameArt and by Kenney, and sounds computed for this game.");
        P("Lettering", "Barlow by Jeremy Tribby and the lettering on product boxes: SIL Open Font Licence.");
        P("Engine", "Godot Engine, copyright Godot Engine contributors, Juan Linietsky and Ariel Manzur, MIT licence. .NET, copyright .NET Foundation, MIT licence.");
        P("Licence texts", "All of them stand in Licences.txt, in the folder of the game.");
        _pageBody.AddChild(Ui.Scroll(c));
    }
}
