using Godot;
using PCShop.Play;

namespace PCShop;

/// <summary>
/// On the very first start nobody knows how strong the computer is. The game measures how long the graphics card needs for the shop on the
/// screen and picks the quality by that. It happens once, and never against a choice of the player.
/// </summary>
public partial class FirstStart : Node
{
    private readonly List<double> _times = [];
    private double _since;
    private Game? _game;
    private Rid _view;

    public override void _Ready()
    {
        _view = GetViewport().GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(_view, true);
    }

    public override void _ExitTree() => RenderingServer.ViewportSetMeasureRenderTime(_view, false);

    public override void _Process(double delta)
    {
        if (!App.I.Settings.Fresh) { QueueFree(); return; } // somebody has been in the settings
        if (App.I.Game != _game) { _game = App.I.Game; _since = 0; _times.Clear(); }
        if (_game == null || DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Minimized) return;
        // The first seconds are no measure, shaders are still being prepared.
        if ((_since += delta) < 2.5) return;
        _times.Add(RenderingServer.ViewportGetMeasuredRenderTimeGpu(_view));
        if (_since < 4.5 || _times.Count < 8) return;
        _times.Sort();
        double ms = _times[_times.Count / 4];
        App.I.Settings.Suit(ms);
        App.I.Settings.Apply(GetViewport(), App.I.Env);
        App.I.Settings.Save();
        GD.Print($"First start: {ms:0.0} ms for a picture at High, quality {App.I.Settings.Preset}");
        if (App.I.Settings.Preset != "High") App.I.Note($"The picture quality was set to {App.I.Settings.Preset} to suit your graphics card. You can change it in the settings.");
        QueueFree();
    }
}
