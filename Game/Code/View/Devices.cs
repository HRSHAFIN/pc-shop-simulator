using Godot;
using PCShop.Sim;
using PCShop.UI;

namespace PCShop.View;

/// <summary>Bought devices on a workbench: the screwdriver in its charger, the board tester with its little screen, and the service drive.</summary>
public partial class BenchDevices : Node3D
{
    private const float Top = 0.922f;
    private static readonly Vector3 TesterAt = new(-0.555f, Top, -0.045f), DockAt = new(0.665f, Top, -0.262f), DriverAt = new(0.225f, Top, -0.262f);
    private string _have = "", _shown = "?";
    private LiveScreen? _screen;
    private StandardMaterial3D? _light;
    private MeshInstance3D? _driver;
    private bool _busy, _ready;
    private double _time;
    private float _out;

    public void Sync(Sim.World w, Pc? pc)
    {
        string have = string.Join(",", w.S.Tools);
        if (have != _have) { _have = have; Build(w); }
        _busy = pc is { Busy: not "" } && w.HasTool("dock");
        _ready = w.HasTool("dock") && !w.S.PowerOut;
        if (_screen == null) return;
        // It knows nothing until the PC was switched on once. After that it follows every part that is changed.
        bool on = pc is { Code: not "" };
        var found = on ? w.Diagnose(pc!) : null;
        bool fine = on && found == null && w.Simulate(pc!).Boots;
        string now = pc == null ? "none" : !on ? "wait" : $"{pc.Code}|{found?.Slot}|{fine}";
        if (now == _shown) return;
        _shown = now;
        _screen.Show(Picture(pc, on, found, fine));
    }

    private void Build(Sim.World w)
    {
        Ui.Clear(this); _screen = null; _light = null; _driver = null; _shown = "?";
        if (w.HasTool("driver")) _driver = Models.Spawn(this, "Props/PowerDriver", DriverAt, 6);
        if (w.HasTool("tester"))
        {
            var at = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(10)), TesterAt);
            Models.Spawn(this, "Props/BoardTester", TesterAt, 10);
            AddChild(_screen = LiveScreen.Create(Models.Get("Props/TesterScreen"), new Vector2I(496, 352), 1.15f));
            _screen.Transform = at;
        }
        if (w.HasTool("dock"))
        {
            Models.Spawn(this, "Props/ServiceDrive", DockAt, -5);
            _light = new StandardMaterial3D { AlbedoColor = new Color(0.05f, 0.06f, 0.06f), EmissionEnabled = true, Emission = new Color(0.12f, 0.85f, 0.70f), Roughness = 0.3f };
            var turn = new Basis(Vector3.Up, Mathf.DegToRad(-5));
            AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.0085f, 0.0030f, 0.0010f), Material = _light }, Transform = new Transform3D(turn, DockAt + turn * new Vector3(0.043f, 0.013f, 0.0401f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
    }

    /// <summary>The screwdriver was used: it lifts out of the charger for a moment.</summary>
    public void Drive() { if (_driver != null) _out = 1; }

    public override void _Process(double delta)
    {
        _time += delta;
        // A drive that is being read flickers; at rest its light stays on.
        if (_light != null) _light.EmissionEnergyMultiplier = !_ready ? 0 : _busy ? (Mathf.PosMod((float)(_time * 7.3 + MathF.Sin((float)_time * 11) * 0.7f), 1) < 0.55f ? 5 : 0.3f) : 1.4f;
        if (_driver == null || _out <= 0) return;
        _out = Math.Max(0, _out - (float)delta * 2.6f);
        float up = MathF.Sin(_out * MathF.PI);
        _driver.Scale = Vector3.One; _driver.Position = DriverAt + new Vector3(0, 0, up * 0.004f);
    }

    /// <summary>What the tester shows: the code of the board large, below it the part it blames.</summary>
    private static Control Picture(Pc? pc, bool on, (string Slot, Msg Why)? found, bool fine)
    {
        var back = new ColorRect { Color = new Color(on && !fine ? "3a1712" : on ? "0b3a31" : "0c1a1c") };
        void Text(string s, float y, int size, Color c, bool bold = true) { size = Ui.Shrink(s, size, 464, bold); var l = Ui.Label(s, size, c, bold, true); l.HorizontalAlignment = HorizontalAlignment.Center; l.Position = new Vector2(16, y); l.Size = new Vector2(464, size * 1.3f); back.AddChild(l); }
        if (!on) { Text(T("bench.tester-ready"), 96, 88, Ui.Teal); Text(pc == null ? T("bench.no-pc-on-the-bench") : T("bench.switch-the-pc-on"), 224, 42, Ui.Soft, false); return back; }
        string code = pc!.Code is "" ? "--" : pc.Code.ToUpperInvariant();
        Text(code, 22, 148, fine ? new Color("7df0c8") : new Color("ff9a7a"));
        Text(found is { } f ? f.Slot == "" ? T("bench.software") : Short(f.Slot) : fine ? T("bench.all-good") : T("bench.part-missing"), 214, 62, Colors.White);
        return back;
    }

    private static string Short(string slot) => slot switch
    {
        "motherboard" => T("bench.motherboard"), "cpu" => T("bench.processor-2"), "cooler" => T("bench.cooling"), "gpu" => T("bench.graphics"), "psu" => T("bench.power-supply"), "case" => T("bench.power-button"), "display" => T("common.screen"), "keyboard" => T("bench.keyboard"), "battery" => T("bench.battery-2"),
        _ => slot.StartsWith("ram") ? T("common.memory") : slot.StartsWith("m2") || slot.StartsWith("drive") ? T("common.drive") : slot.StartsWith("fan") ? T("bench.fan") : T("bench.part")
    };
}
