using Godot;
using PCShop.Play;
using PCShop.Sim;
using PCShop.UI;
using PCShop.View;

namespace PCShop;

/// <summary>The application: settings, game data, and what is on screen right now.</summary>
public partial class App : Node
{
    public static App I { get; private set; } = null!;
    public Settings Settings { get; private set; } = null!;
    public GameData Data { get; private set; } = null!;
    public Sound Sound { get; private set; } = null!;
    public Godot.Environment Env { get; private set; } = null!;
    public Session? Session => IsInstanceValid(Game) ? Game.S : null;
    public Game Game { get; private set; } = null!;
    /// <summary>Automated checks run without catching the mouse.</summary>
    public static readonly bool Unattended = Args.Has("pilot") || Args.Has("shots");
    private Control? _menu;
    /// <summary>The main menu, while it is on the screen.</summary>
    public Control? Menu => _menu;
    private CanvasLayer _front = null!;
    private ColorRect _curtain = null!;

    public override void _Ready()
    {
        I = this;
        GetTree().AutoAcceptQuit = false;
        Settings = Unattended && !Args.Has("own") ? new Settings { Fresh = Args.Has("first") } : Settings.Load();
        if (Args.Has("preset")) Settings.UsePreset(Args.Get("preset"));
        Controls.Setup(Settings);
        AddChild(Sound = new Sound());
        Sound.Apply(Settings);
        Env = Look.MakeEnvironment();
        AddChild(new WorldEnvironment { Environment = Env });
        Settings.Apply(GetViewport(), Env);
        AddChild(new Pad());
        AddChild(_front = new CanvasLayer { Layer = 20 });
        _front.AddChild(_curtain = new ColorRect { Color = Ui.Ink, MouseFilter = Control.MouseFilterEnum.Ignore });
        Ui.Full(_curtain);
        Begin();
    }

    private async void Begin()
    {
        var loading = new Loading();
        _front.AddChild(loading);
        await loading.Run();
        AddChild(new Ahead());
        if (Settings.Fresh) AddChild(new FirstStart());
        if (Args.Has("pilot")) { loading.QueueFree(); _curtain.Color = new Color(Ui.Ink, 0); AddChild(new Dev.Pilot()); return; }
        ToMenu();
        loading.Leave();
        Lift();
    }

    /// <summary>Slowly shows the picture behind a black curtain.</summary>
    public void Lift(float seconds = 0.8f)
    {
        _curtain.Color = Ui.Ink;
        CreateTween().TweenProperty(_curtain, "color:a", 0f, seconds);
    }

    public void LoadData()
    {
        static string Read(string f) => Godot.FileAccess.GetFileAsString("res://Data/" + f);
        Data = GameData.Load(Read("products.json"), Read("furniture.json"), Read("building.json"));
    }

    // ---- screens

    private void Clear()
    {
        _menu?.QueueFree(); _menu = null;
        if (Game != null) { Game.S.Net?.Close(); Game.QueueFree(); Game = null!; }
        Sound.Quiet();
    }

    public void ToMenu(string message = "")
    {
        Clear();
        Show(new Session(Showcase()) { Bot = null }, true);
        _front.AddChild(_menu = new MainMenu(message));
        _front.MoveChild(_menu, 0);
        Sound.Music("music-menu");
        Lift();
    }

    /// <summary>The shop behind the main menu.</summary>
    private World Showcase()
    {
        const string file = "res://Data/showcase.json";
        if (Godot.FileAccess.FileExists(file)) return World.Load(Data, Godot.FileAccess.GetFileAsString(file));
        return World.Create(Data, new NewGame { Seed = 5 });
    }

    public void Play(Session s)
    {
        Clear();
        Show(s, false);
        Lift();
    }

    /// <summary>The host sent its shop again because the two had drifted apart. Goes on in the new one at the same place.</summary>
    public void Swap(World w, int me)
    {
        if (Game is not { } old) return;
        var (at, yaw, pitch) = (old.P.Position, old.P.Yaw, old.P.Pitch);
        var s = new Session(w) { Me = me, Net = old.S.Net, Played = old.S.Played };
        old.S.Net = null; // the connection lives on
        old.QueueFree();
        Show(s, false);
        (Game.P.Position, Game.P.Yaw, Game.P.Pitch) = (at, yaw, pitch);
        Game.Hud.Toast("The shop was matched with your friend's again.", "info");
    }

    private void Show(Session s, bool demo)
    {
        Game = new Game(s, demo);
        AddChild(Game);
        MoveChild(Game, 0);
        Tidy();
    }

    /// <summary>Cleans up memory while nobody can see it: behind the curtain, or when a day is over.</summary>
    public async void Tidy()
    {
        for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
    }

    public void StartNew(NewGame g, bool host = false)
    {
        if (g.Seed <= 1) g.Seed = (ulong)DateTime.Now.Ticks & 0xFFFFFFFFFF;
        g.Player = Settings.PlayerName;
        var s = new Session(World.Create(Data, g));
        if (host && !OpenForFriends(s, out string? error)) { Problem(error!); return; }
        Play(s);
    }

    public bool OpenForFriends(Session s, out string? error)
    {
        (s.Net, error) = Net.Host(Data, Settings.PlayerName);
        return s.Net != null;
    }

    public void Load(Saves.Info i, bool host = false)
    {
        try
        {
            var (w, info) = Saves.Read(Data, i.File);
            var s = new Session(w) { Played = info.Played, File = info.Auto ? null : info.File };
            if (host && !OpenForFriends(s, out string? error)) { Problem(error!); return; }
            Play(s);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or System.Text.Json.JsonException or KeyNotFoundException) { Problem("This save could not be opened: " + e.Message); }
    }

    public void Note(string text) { if (_menu is MainMenu m) m.Note(text); else Game?.Hud.Toast(text, "info"); }
    public void Problem(string text) { if (_menu is MainMenu m) m.Problem(text); else Game?.Hud.Toast(text, "bad"); }

    // ---- leaving

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) Quit();
    }

    public void Quit()
    {
        if (Game is { Demo: false } g && g.S.Net is null or { IsHost: true } && !Unattended) Saves.Write(g.S, true);
        Game?.S.Net?.Close();
        SetProcess(false);
        GetTree().Quit();
    }
}
