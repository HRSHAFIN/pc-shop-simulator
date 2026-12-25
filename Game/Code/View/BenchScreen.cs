using Godot;
using PCShop.Sim;
using PCShop.UI;

namespace PCShop.View;

/// <summary>What the monitor on the workbench shows: start-up messages, errors, the desktop, installing, scanning and benchmark runs. Laptops show the same on their own, taller screen.</summary>
public partial class BenchScreen(LiveScreen screen, bool laptop = false) : Node
{
    /// <summary>Height of the picture, and how far things in its middle move down on the taller one.</summary>
    private readonly float _h = laptop ? 600 : 540, _dy = laptop ? 30 : 0;
    private string _state = "";
    private double _since, _redraw;
    private Pc? _pc;
    private ProgressBar? _bar;
    private Label? _barText;
    private Control? _moving;
    private bool _on;
    /// <summary>Nothing to see: the screen is as dark as when it is off.</summary>
    public bool Dark => _state is "off" or "";

    public void Tick(Sim.World w, Pc? pc)
    {
        _pc = pc;
        bool on = pc is { On: true };
        if (on != _on) { _on = on; _since = 0; _state = ""; }
        string next = !on ? "off" : pc!.Busy != "" ? pc.Busy : pc.Code is "00" or "55" or "d6" ? _since < 5 && !laptop ? "nosignal" : "off" : _since < 1.8 ? "logo" : pc.Code == "A2" ? "stop" + pc.Screen : pc.Screen.StartsWith("Passed") ? pc.Screen : "desk" + pc.Os;
        bool cracked = laptop && on && pc!.Part("display") is { } d && w.HasUnit(d.Unit) && w.U(d.Unit).Defect == Defect.Dead;
        if (cracked) next += "+cracked";
        if (next == _state) return;
        _state = next;
        _bar = null; _barText = null; _moving = null;
        var picture = Make(w, pc, cracked ? next[..^8] : next);
        if (cracked) { var over = new Cracked(); Ui.Full(over); picture.AddChild(over); }
        screen.Show(picture);
    }

    public override void _Process(double delta)
    {
        if (!_on) return;
        _since += delta; _redraw += delta;
        if (_redraw < 0.1 || _bar == null && _moving == null) return;
        _redraw = 0;
        if (_bar != null && _pc is { BusyTotal: > 0 } p)
        {
            double done = 1 - (double)p.BusyTicks / p.BusyTotal;
            _bar.Value = done;
            if (_barText != null) _barText.Text = $"{done * 100:0} %";
        }
        _moving?.QueueRedraw();
        screen.Again();
    }

    private static ColorRect Back(Color c) => new() { Color = c };
    private static Control Put(Control on, Control c, float x, float y, float w, float h) { c.Position = new Vector2(x, y); c.Size = new Vector2(w, h); on.AddChild(c); return c; }
    private static TextureRect Wall(string name) => new() { Texture = Mats.Tex($"Screens/wall_{name}.jpg"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered };

    private Control Make(Sim.World w, Pc? pc, string state)
    {
        if (state == "off" || pc == null) return Back(new Color("040506"));
        if (state == "nosignal") { var b = Back(new Color("06080a")); Put(b, Ui.Card(Ui.Label("No signal", 40, Colors.White, true).Centre(), 24, new Color("1b2126")), 330, 220, 300, 100); return b; }
        var board = w.PartOf(pc, laptop ? "case" : "motherboard");
        string cpu = laptop ? "" : w.PartOf(pc, "cpu")?.Name + "   ·   ";
        if (state == "logo")
        {
            var b = Back(new Color("050607"));
            var name = Ui.Label((board?.Brand ?? "").ToUpperInvariant(), 96, new Color("e9eef0"), true).Centre();
            Put(b, name, 0, 170 + _dy, 960, 120);
            Put(b, new ColorRect { Color = new Color(board?.AccentHex ?? "1fc2af") }, 380, 300 + _dy, 200, 6);
            Put(b, Ui.Label($"{board?.Model}   ·   {cpu}{w.RamOf(pc)} GB", 28, Ui.Soft).Centre(), 0, 330 + _dy, 960, 40);
            Put(b, Ui.Label("Press DEL for setup", 22, Ui.Faint), 24, _h - 46, 400, 30);
            return b;
        }
        if (state.StartsWith("stop"))
        {
            if (pc.Os == "corrupt" && !pc.Screen.Contains("No boot"))
            {
                var b = Back(new Color("17488c"));
                Put(b, Ui.Label(":(", 130, Colors.White, true), 70, 40, 300, 170);
                Put(b, Ui.Label($"The system files on this drive are damaged.\n{(laptop ? "The laptop" : "The PC")} will start again.", 34, Colors.White, false, true), 74, 220, 780, 110);
                Put(b, Ui.Label("Stop code: SYSTEM_FILE_LOST", 26, new Color("bcd2f2")), 74, 380, 700, 40);
                return b;
            }
            bool none = pc.Screen.Contains("No boot");
            var t = Back(new Color("050607"));
            string text = none ? $"Start-up device ............ not found\n\nNo working drive with an operating system.\nCheck the drive{(laptop ? "" : " and its cables")}, then start again." : "Start-up device ............ found, empty\n\nNo operating system on this drive.\nInstall one to continue.";
            Put(t, Ui.Label($"{board?.Name}  setup utility\n\n{(laptop ? "Battery .................... " + (w.Works(pc, "battery") ? "charging" : "not found") : "Processor .................. " + w.PartOf(pc, "cpu")?.Name)}\nMemory ..................... {w.RamOf(pc)} GB\nStorage .................... {(none ? "none" : World.SizeText(w.StorageOf(pc)))}\nTemperature ................ {pc.CpuTemp} °C\n{text}", 28, new Color("c8d4d2")), 40, 30, 880, 470);
            return t;
        }
        // The desktop, with whatever is running on it.
        var desk = Wall(pc.Os == "virus" ? "ember" : (pc.Id % 3) switch { 0 => "teal", 1 => "dawn", _ => "silk" });
        var full = new Control { ClipContents = true };
        Ui.Full(desk); full.AddChild(desk);
        Put(full, new ColorRect { Color = new Color(0.03f, 0.04f, 0.05f, 0.82f) }, 0, _h - 46, 960, 46);
        Put(full, new ColorRect { Color = Ui.Teal }, 14, _h - 37, 28, 28);
        for (int i = 0; i < 4; i++) Put(full, new ColorRect { Color = new Color[] { Ui.Blue, Ui.Gold, Ui.Coral, Ui.Violet }[i] }, 58 + i * 40, _h - 35, 24, 24);
        Put(full, Ui.Label(w.ClockText, 24, Colors.White).Right(), 780, _h - 42, 164, 36);
        if (laptop) { bool full_ = w.Works(pc, "battery") && pc.Cables.Contains("batt"); Put(full, Ui.Label(full_ ? "Charging  84 %" : "No battery", 22, full_ ? Ui.Soft : Ui.Gold).Right(), 600, _h - 40, 210, 34); }
        if (pc.Busy != "")
        {
            bool bench = pc.Busy.StartsWith("Running");
            var body = Ui.Col(14, Ui.Label(pc.Busy, 32, null, true));
            if (bench) { _moving = new Tunnel { CustomMinimumSize = new Vector2(700, 250), ClipContents = true }; body.AddChild(_moving); }
            else body.AddChild(Ui.Label(pc.Busy.StartsWith("Installing") ? "Copying files, setting up devices, installing drivers" : laptop ? "Checking every file on this laptop" : "Checking every file on this PC", 24, Ui.Soft));
            _barText = Ui.Label("0 %", 26, null, true).Right();
            _bar = Ui.Bar(0, 1, Ui.Teal, 18);
            body.AddChild(Ui.Row(16, _bar.Mid(), _barText.Min(90)));
            float h = bench ? 400 : 210;
            Put(full, Ui.Card(body, 26, new Color("14181bf5")), 110, 247 + _dy - h / 2, 740, h);
            return full;
        }
        if (state.StartsWith("Passed"))
        {
            string score = state[(state.IndexOf(':') + 2)..state.IndexOf(" points", StringComparison.Ordinal)];
            Put(full, Ui.Card(Ui.Col(8, Ui.Label("Benchmark passed", 30, Ui.Good, true).Centre(), Ui.Label(score, 104, Colors.White, true).Centre(), Ui.Label("points", 28, Ui.Soft).Centre(), Ui.Label($"Processor {pc.CpuTemp} °C{(pc.GpuTemp > 0 ? $"   ·   Graphics {pc.GpuTemp} °C" : "")}", 26, Ui.Soft).Centre()), 26, new Color("14181bf5")), 210, 70 + _dy, 540, 350);
            return full;
        }
        if (pc.Os == "virus")
        {
            (string, string, Color)[] ads = [("YOU WON!!!", "Click here to claim your prize", new Color("d8a21a")), ("Your PC is slow", "Download SpeedyClean now", new Color("c23b42")), ("Hot offer", "Only today: free coins", new Color("7a3fc0"))];
            for (int i = 0; i < 3; i++) Put(full, Ui.Card(Ui.Col(6, Ui.Label(ads[i].Item1, 34, Colors.White, true), Ui.Label(ads[i].Item2, 24, Colors.White)), 22, ads[i].Item3, Colors.White), 90 + i * 210, 60 + i * 120, 420, 140);
            return full;
        }
        string said = !laptop ? pc.Screen : pc.Screen switch { var s when s.Contains("cracked") => "", var s when s.Contains("keys") => "Keyboard test: 41 of 87 keys do not answer.", var s when s.Contains("charger") => "No battery found. Running from the charger only.", var s => s };
        bool trouble = !said.StartsWith("Everything") && said != "";
        Put(full, Ui.Card(Ui.Col(6, Ui.Label(pc.Name, 30, null, true), Ui.Label((laptop ? $"{board?.Name}, {board?.Spec.Inches} inch" : $"{w.PartOf(pc, "cpu")?.Name}\n{w.PartOf(pc, "gpu")?.Name ?? "Built-in graphics"}") + $"\n{w.RamOf(pc)} GB memory, {World.SizeText(w.StorageOf(pc))} storage", 25, Ui.Soft)), 24, new Color("14181bee")), 40, 40, 480, 200);
        Put(full, Ui.Card(Ui.Col(6, Ui.Label($"Processor  {pc.CpuTemp} °C", 26, pc.CpuTemp > 90 ? Ui.Bad : Ui.Good, true), pc.GpuTemp > 0 ? Ui.Label($"Graphics  {pc.GpuTemp} °C", 26, pc.GpuTemp > 90 ? Ui.Bad : Ui.Good, true) : null), 22, new Color("14181bee")), 600, 40, 320, pc.GpuTemp > 0 ? 120 : 78);
        if (trouble) Put(full, Ui.Card(Ui.Label(said, 27, Ui.Gold, true, true), 22, new Color("14181bf5"), Ui.Gold), 150, 330 + _dy, 660, 120);
        return full;
    }

    /// <summary>What is left of the picture behind broken glass: dead lines and black ink around the impact. The cracks themselves lie on the glass.</summary>
    private partial class Cracked : Control
    {
        public Cracked() { MouseFilter = MouseFilterEnum.Ignore; }
        public override void _Draw()
        {
            var r = new Random(7); float w = Size.X, h = Size.Y; var hit = new Vector2(w * 0.30f, h * 0.36f);
            Color[] c = [new("22e08a"), new("f04cc8"), new("f5f5f5"), new("3aa0ff"), new("101010"), new("ffe04a")];
            for (int i = 0; i < 26; i++) { float x = hit.X + (float)(r.NextDouble() - 0.35) * w * 0.42f; DrawRect(new Rect2(x, 0, 1 + r.Next(3), h), new Color(c[r.Next(c.Length)], 0.35f + (float)r.NextDouble() * 0.6f)); }
            DrawRect(new Rect2(w * 0.655f, 0, w * 0.05f, h), new Color(0, 0, 0, 0.82f));
            void Ink(Vector2 at, float size) { var p = new Vector2[36]; for (int k = 0; k < p.Length; k++) { float a = k * Mathf.Tau / p.Length; p[k] = at + new Vector2(MathF.Cos(a), MathF.Sin(a)) * size * (0.72f + 0.20f * MathF.Sin(a * 3 + size) + 0.16f * MathF.Sin(a * 5 + size * 0.7f)); } DrawColoredPolygon(p, new Color("020203")); }
            Ink(hit, 118); Ink(hit + new Vector2(70, 120), 62); Ink(new Vector2(w - 30, h - 20), 120); Ink(new Vector2(0, h * 0.95f), 70);
        }
    }

    /// <summary>The benchmark's moving picture: a flight through coloured rings.</summary>
    private partial class Tunnel : Control
    {
        public override void _Draw()
        {
            float t = Time.GetTicksMsec() / 1000f;
            DrawRect(new Rect2(Vector2.Zero, Size), new Color("05070c"));
            var mid = Size / 2 + new Vector2(MathF.Sin(t * 0.9f) * 60, MathF.Cos(t * 1.3f) * 26);
            for (int i = 14; i >= 0; i--)
            {
                float z = (i - t * 3 % 1) / 14f; if (z <= 0.01f) continue;
                float r = 26 / (z * z * 1.5f + 0.045f); float a = t * 0.8f + i * 0.35f;
                var c = Color.FromHsv(Mathf.PosMod(i * 0.045f + t * 0.06f, 1), 0.65f, 1, Math.Min(1, (1 - z) * 1.2f));
                var p = new Vector2[8];
                for (int k = 0; k < 8; k++) p[k] = mid.Lerp(Size / 2, 1 - z) + new Vector2(MathF.Cos(a + k % 7 * Mathf.Tau / 7), MathF.Sin(a + k % 7 * Mathf.Tau / 7) * 0.8f) * r;
                DrawPolyline(p, c, 2 + (1 - z) * 9, true);
            }
            DrawString(Fonts.Bold, new Vector2(16, Size.Y - 18), $"{128 + MathF.Sin(t * 3) * 19:0} fps", HorizontalAlignment.Left, -1, 26, Colors.White);
        }
    }
}
