using System.Globalization;
using Godot;
using PCShop.Play;
using PCShop.Sim;
using PCShop.UI;

namespace PCShop.Dev;

/// <summary>
/// Plays a written script for automated checks: --pilot=file --shots=folder. One command per line; # starts a comment.
/// The game never uses this by itself.
/// </summary>
public partial class Pilot : Node
{
    private readonly Queue<string> _lines = new(), _repeat = new();
    private readonly string _out = Args.Get("shots", "user://shots").TrimEnd('/');
    private double _wait, _gpu, _cpu;
    private int _frames, _measured;
    private string? _shot;
    private Action? _let;
    private Reader? _reader;
    private Camera3D? _cam;
    private AudioEffectRecord? _tape;
    private Game G => App.I.Game;
    private World W => G.W;
    private World.Bot? _botNow;
    private World? _botWorld;
    private World.Bot _bot { get { if (_botWorld != W) (_botWorld, _botNow) = (W, new World.Bot(W)); return _botNow!; } }

    public override void _Ready()
    {
        foreach (string raw in System.IO.File.ReadAllLines(Args.Get("pilot")))
            foreach (string part in raw.Split('#')[0].Split(';')) if (part.Trim() != "") _lines.Enqueue(part.Trim());
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        ProcessPriority = -10;
        if (Args.Has("words") || Args.Has("fits")) _reader = new Reader(GetTree());
        if (Args.Has("fast")) Engine.TimeScale = F(Args.Get("fast"));
    }

    private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    private static int I(string s) => int.Parse(s, CultureInfo.InvariantCulture);

    public override void _Process(double delta)
    {
        _reader?.Look(IsInstanceValid(G) ? G : null);
        if (_reader is { Shaping: true }) return;
        if (_shot != null)
        {
            var rid = GetViewport().GetViewportRid();
            if (_frames < 14) { _gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid); _cpu += RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid); _measured++; }
            if (--_frames > 0) return;
            GetViewport().GetTexture().GetImage().SavePng($"{_out}/{_shot}.png");
            GD.Print($"SHOT {_shot} gpu {_gpu / _measured:F2} ms cpu {_cpu / _measured:F2} ms script {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:F2} ms fps {Engine.GetFramesPerSecond()} draws {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} tris {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame):N0} video memory {Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / 1e6:0} MB (pictures {Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed) / 1e6:0})");
            _shot = null;
        }
        if ((_wait -= delta) > 0) return;
        if (_let != null) { _let(); _let = null; }
        for (int i = 0; i < 100 && _lines.Count + _repeat.Count > 0; i++)
        {
            string line = (_repeat.Count > 0 ? _repeat : _lines).Dequeue();
            if (line.Contains('@')) line = System.Text.RegularExpressions.Regex.Replace(line, "@([a-z]+)", m => (W.S.Staff.Find(s => s.Role == m.Groups[1].Value)?.Id ?? 0).ToString()); // @packer: the number of the first packer
            string[] a = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string rest = line[a[0].Length..].Trim();
            try { if (Run(a, rest)) return; }
            catch (Exception e) { GD.PrintErr($"PILOT {line}: {e.GetType().Name} {e.Message}\n{e.StackTrace}"); }
        }
        if (_lines.Count + _repeat.Count == 0 && _shot == null) { _reader?.Write(); GD.Print("PILOT done"); SetProcess(false); App.I.Quit(); }
    }

    private static void Button(string name, bool down)
    {
        int b = Array.IndexOf(["A", "B", "X", "Y", "Back", "Guide", "Start", "L3", "R3", "LB", "RB", "Up", "Down", "Left", "Right"], name);
        if (b >= 0) Input.ParseInputEvent(new InputEventJoypadButton { Device = Pad.Virtual, ButtonIndex = (JoyButton)b, Pressed = down });
        else Input.ParseInputEvent(new InputEventJoypadMotion { Device = Pad.Virtual, Axis = name == "LT" ? JoyAxis.TriggerLeft : JoyAxis.TriggerRight, AxisValue = down ? 1 : 0 });
    }

    private static void Stick(string which, float x, float y)
    {
        Input.ParseInputEvent(new InputEventJoypadMotion { Device = Pad.Virtual, Axis = which == "L" ? JoyAxis.LeftX : JoyAxis.RightX, AxisValue = x });
        Input.ParseInputEvent(new InputEventJoypadMotion { Device = Pad.Virtual, Axis = which == "L" ? JoyAxis.LeftY : JoyAxis.RightY, AxisValue = y });
    }

    private static void Press(string action, bool down) => Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = down, Strength = down ? 1 : 0 });

    /// <summary>Carries out one command. Returns true when time has to pass before the next one.</summary>
    /// <summary>Damages the newest saved game of the test folder, to see what the menu makes of it: half, empty, noise, bit or text.</summary>
    private static void Spoil(string how)
    {
        string dir = ProjectSettings.GlobalizePath("user://test/saves"), file = new DirectoryInfo(dir).GetFiles("*.shop").MaxBy(f => f.LastWriteTimeUtc)!.FullName;
        byte[] b = File.ReadAllBytes(file);
        switch (how)
        {
            case "half": b = b[..(b.Length / 2)]; break;
            case "empty": b = []; break;
            case "noise": new Random(1).NextBytes(b); break;
            case "bit": b[^200] ^= 1; break;
            case "text": b = System.Text.Encoding.UTF8.GetBytes("This is not a saved game."); break;
        }
        File.WriteAllBytes(file, b);
        GD.Print($"PILOT spoiled {Path.GetFileName(file)}: {how}");
    }

    private bool Run(string[] a, string rest)
    {
        switch (a[0])
        {
            case "wait": _wait = F(a[1]); return true;
            case "say": GD.Print("PILOT " + rest); return false;
            case "quit": _lines.Clear(); return false;
            case "menu": App.I.ToMenu(rest); _wait = 0.5; return true;
            // eye X Y Z  X Y Z: the camera behind the menu stands there and looks at that point.
            // cam X Y Z TOX TOY TOZ FOV: a camera of its own anywhere in the shop; cam off: back to the eyes of the player.
            case "cam":
                if (a[1] == "off") { _cam?.QueueFree(); _cam = null; G.P.Camera.MakeCurrent(); return false; }
                if (!IsInstanceValid(_cam)) { _cam = new Camera3D { Near = 0.02f, Far = 400 }; G.AddChild(_cam); }
                _cam!.LookAtFromPosition(new Vector3(F(a[1]), F(a[2]), F(a[3])), new Vector3(F(a[4]), F(a[5]), F(a[6]))); _cam.Fov = a.Length > 7 ? F(a[7]) : 60; _cam.MakeCurrent(); _wait = 0.4; return true;
            case "eye": G._demoLook = (new Vector3(F(a[1]), F(a[2]), F(a[3])), new Vector3(F(a[4]), F(a[5]), F(a[6]))); _wait = 0.7; return true;
            case "view": G._demoTime = F(a[1]) * 14; _wait = 1.6; return true;
            case "start": Start(a); _wait = 0.4; return true;
            case "spoil": Spoil(a[1]); return false;
            case "save": File.WriteAllText(rest.Replace("res://", ProjectSettings.GlobalizePath("res://")), W.Save()); return false;
            case "load" when rest.EndsWith(".shop"): App.I.Play(Saves.Open(App.I.Data, new SaveInfo { File = rest.Replace("res://", ProjectSettings.GlobalizePath("res://")) })); _wait = 0.4; return true;
            case "load": App.I.Play(new Session(World.Load(App.I.Data, File.ReadAllText(rest.Replace("res://", ProjectSettings.GlobalizePath("res://")))))); _wait = 0.4; return true;
            case "uiscale": App.I.Settings.UiScale = a[1].ToFloat(); App.I.Settings.Apply(GetViewport(), App.I.Env); _wait = 0.2; return true;
            case "preset": App.I.Settings.UsePreset(a[1]); App.I.Settings.Apply(GetViewport(), App.I.Env); _wait = 0.3; return true;
            // Walking and looking.
            case "at": G.P.Position = new Vector3(F(a[1]), 0, F(a[2])); if (a.Length > 3) G.P.Yaw = Mathf.DegToRad(F(a[3])); if (a.Length > 4) G.P.Pitch = Mathf.DegToRad(F(a[4])); return false;
            case "look":
                var d = new Vector3(F(a[1]), F(a[2]), F(a[3])) - (G.P.Position + new Vector3(0, Player.Stand, 0));
                G.P.Yaw = MathF.Atan2(-d.X, -d.Z); G.P.Pitch = MathF.Atan2(d.Y, new Vector2(d.X, d.Z).Length());
                return false;
            case "tap": Press(a[1], true); _let = () => Press(a[1], false); _wait = 0.06; return true;
            case "press": Press(a[1], true); return false;
            case "release": Press(a[1], false); return false;
            case "hold": Press(a[1], true); _let = () => Press(a[1], false); _wait = F(a[2]); return true;
            // A controller: pad BUTTON [SECONDS], stick L|R X Y SECONDS (from -1 to 1, down is positive), maker Xbox|Sony|Nintendo.
            case "pad": Button(a[1], true); _let = () => Button(a[1], false); _wait = a.Length > 2 ? F(a[2]) : 0.08; return true;
            case "stick": Stick(a[1], F(a[2]), F(a[3])); _let = () => Stick(a[1], 0, 0); _wait = F(a[4]); return true;
            case "maker": Pad.Pretend(Enum.Parse<Pad.Family>(a[1])); return false;
            case "key": var k = Enum.Parse<Key>(a[1]); Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = true }); Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = false }); _wait = 0.05; return true;
            case "click": Mouse(new Vector2(F(a[1]), F(a[2])), a.Length > 3 && a[3] == "right" ? MouseButton.Right : MouseButton.Left); _wait = 0.05; return true;
            case "move": Input.ParseInputEvent(new InputEventMouseMotion { Position = Screen(new Vector2(F(a[1]), F(a[2]))), GlobalPosition = Screen(new Vector2(F(a[1]), F(a[2]))) }); return false;
            case "point": Mode.Pointed = a.Length > 2 ? new Vector2(F(a[1]), F(a[2])) : null; _wait = 0.05; return true;
            // Windows and modes.
            case "ui": UiPress(rest); _wait = 0.1; return true;
            case "row": RowPress(rest); _wait = 0.1; return true;
            case "page": G.Open(new Computer(G, rest)); _wait = 0.35; return true;
            case "sheet": G.Open(rest switch { "endday" => new EndDaySheet(G), "day" => new DaySummary(G), "bankrupt" => new Bankrupt(G), "pause" => new PauseMenu(G), _ when a[1] == "staff" => new StaffSheet(G, I(a[2])), _ when W.Data.HasProduct(rest) => new ProductSheet(G, W.Data.P(rest)), _ => throw new ArgumentException("no sheet " + rest) }); _wait = 0.35; return true;
            case "price": G.Open(new PriceSheet(G, W.Data.P(rest))); _wait = 0.35; return true;
            case "closer": G.Open(new LookSheet(G, W.Data.P(a[1]), 0, a.Length > 2 && a[2] == "box")); _wait = 0.9; return true;
            case "spin": foreach (var st in GetTree().Root.FindChildren("*", "Control", true, false).OfType<Stage>()) { st.Turn(F(a[1]), F(a[2])); if (a.Length > 3) st.Zoom(F(a[3])); } _wait = 0.8; return true; // turns the thing in the photo studio
            case "close": G.CloseAll(); _wait = 0.2; return true;
            case "mode":
                if (a[1] == "off") { G.LeaveMode(); _wait = 0.6; return true; }
                int id = a.Length > 2 && int.TryParse(a[2], out int n) ? n : 0;
                int At(params string[] kinds) => id != 0 ? id : (kinds[0] == "service" ? W.S.Customers.Find(c => c.Doing == Doing.AtService)?.Till : 0) is > 0 and int where ? where : W.S.Furniture.First(f => kinds.Contains(W.Data.F(f.Def).Kind)).Id;
                if (a[1] is "till" or "service") NoCashier();
                G.Enter(a[1] switch { "till" => new TillMode(At("counter")), "service" => new TillMode(At("service")), "bench" => new BenchMode(At("bench")), "pack" => new PackMode(At("packing")), "build" => new BuildMode(a.Length > 2 ? a[2] : ""), _ => throw new ArgumentException("no mode " + a[1]) });
                _wait = 0.9; return true;
            // The shop.
            case "do": Do(a); return false;
            case "alone": foreach (var s in W.S.Staff.ToArray()) W.Do(1, new Cmd(Op.Dismiss, s.Id)); return false; // lets everybody go
            case "cash": W.S.Cash = new Taka(long.Parse(a[1])); return false;
            case "level": W.S.Level = I(a[1]); W.S.Xp = W.LevelXp[W.S.Level]; return false;
            case "sky": G.Outside.Day.Force = a.Length > 1 ? a[1].ToFloat() : null; return false;
            case "weather": W.S.Weather = a[1]; return false;
            case "ticks": Ticks(I(a[1])); return false;
            // furniture: lists everything in the shop.
            case "furniture": foreach (var f in W.S.Furniture) GD.Print($"FURNITURE {f.Id} {f.Def} x {f.X:0.00} z {f.Z:0.00} rot {f.Rot} lanes {f.Lanes.Count}"); return false;
            case "hour": var bot = new World.Bot(W); for (int i = 0; i < 20000 && W.Minute < F(a[1]) * 60; i++) { bot.Step(); G.S.StepOnce(); } return false;
            case "days": int to = W.S.Day + I(a[1]); var b2 = new World.Bot(W); for (int i = 0; i < 400000 && W.S.Day < to; i++) { b2.Step(); G.S.StepOnce(); } return false;
            case "give": Give(a); return false;
            // make PRODUCT [COUNT]: new items in the player's hands. part PRODUCT …: new parts on the first workbench.
            case "make": for (int i = 0; i < (a.Length > 2 ? I(a[2]) : 1); i++) W.Conjure(a[1], G.S.Me); return false;
            case "bin": foreach (int u in W.HandOf(G.S.Me).Units.ToArray()) W.Do(G.S.Me, new Cmd(Op.PutInCarton, 0, u)); W.HandOf(G.S.Me).Units.Clear(); return false; // empty hands
            case "used": case "opened": case "refurbished": Run(["make", .. a.Skip(1)], rest); foreach (int u in W.HandOf(G.S.Me).Units) W.U(u).Condition = Enum.Parse<Condition>(a[0], true); return false;
            case "usedall": foreach (var u in W.S.Units) u.Condition = a.Length > 1 ? (Condition)(1 + u.Id % 3) : Condition.Used; return false; // everything in the shop is second-hand; with "mixed": in every condition
            case "part": foreach (string p in a.Skip(1)) W.Conjure(p, G.S.Me, W.S.Furniture.First(f => W.Data.F(f.Def).Kind == "bench").Id); return false;
            case "space": for (int i = 1; i < I(a[1]); i++) { _repeat.Enqueue("key Space"); _repeat.Enqueue("wait " + (a.Length > 2 ? a[2] : "0.4")); } goto case "next";
            case "next": Run(["key", "Space"], ""); return true;
            case "bench": (G.Mode as BenchMode)?.ViewFrom(F(a[1]), F(a[2]), F(a[3])); return false;
            case "service": // someone who comes for a repair, build, return, pickup or collect; the bot deals with everyone before
                NoCashier();
                for (int i = 0; i < 60000 && !W.S.Customers.Exists(c => c.Visit == a[1] && c.Doing == Doing.AtService); i++) { if (!W.S.Customers.Exists(c => c.Visit == a[1] && c.Doing != Doing.Leave)) _bot.Step(); G.S.StepOnce(); }
                return false;
            case "cashpay": foreach (var t in W.S.Tills) t.Card = false; return false;
            case "run": for (int i = I(a[1]); i > 0; i--) G.S.StepOnce(); return false;
            case "until": // goods at the till, someone who wants help or haggles
                for (int i = 0; i < 20000 && !(a[1] switch { "till" => W.S.Tills.Exists(t => t.Customer != 0 && t.Units.Count > 0), "paycard" or "payphone" or "paycash" => W.S.Tills.Exists(t => { if (t.Step == TillStep.Scan && t.Units.Count > t.Scanned.Count) W.Do(G.S.Me, new Cmd(Op.Scan, t.Id)); return t.Step == TillStep.Pay && W.CustomerById(t.Customer) is { } k && a[1][3..] == (!t.Card ? "cash" : World.ByPhone(k) ? "phone" : "card") || t.Step == TillStep.Pay && W.Do(G.S.Me, new Cmd(Op.TakePayment, t.Id)) != null || t.Step == TillStep.Change && W.Do(G.S.Me, new Cmd(Op.GiveChange, t.Id, N: (t.Tendered - t.Due).N)) != null; }), "order" or "pickup" or "collect" or "return" or "sell" => W.S.Tills.Exists(t => W.CustomerById(t.Customer) is { } k && k.Doing == Doing.AtService && k.Visit == a[1]), "help" => W.S.Customers.Exists(c => c.Doing == Doing.WantHelp), "van" => G.Outside.Life.Due() < 12, "night" => W.S.Phase == Phase.Night, "driver" => W.S.WebOrders.Exists(o => o.Status == "out"), "street" => W.S.Staff.Exists(s => s.Role == "driver" && s.Z > 1.5f), "post" => G.Outside.Life.Post.Due() < (a.Length > 2 ? F(a[2]) : 45), "sit" => W.S.Customers.Exists(c => c.Doing == Doing.Sit && !c.Moving), "walk" => W.S.Customers.Exists(c => { var d = G.P.GlobalPosition - new Vector3(c.X, G.P.GlobalPosition.Y, c.Z); return c.Moving && d.Length() is > 1.7f and < 2.6f && d.Normalized().Dot(new Vector3(c.DirX, 0, c.DirZ)) > 0.985f; }), "demo" => W.S.Customers.Exists(c => c.Doing == Doing.Demo && !c.Moving), _ => W.S.Customers.Exists(c => c.Doing == Doing.Haggle) }); i++) { if (a.Length > 2 && i < I(a[2])) _bot.Step(); G.S.StepOnce(); }
                return false;
            case "show": case "hide": Toggle(a[1], a[0] == "show"); return false;
            case "census": Census(); return false;
            case "memory": // what the game holds right now; twice the same place with more each time is a leak
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                double Has(Performance.Monitor m) => Performance.GetMonitor(m);
                using (var me = System.Diagnostics.Process.GetCurrentProcess())
                    GD.Print($"MEMORY {rest,-8} day {W.S.Day} {W.ClockText} private {me.PrivateMemorySize64 / 1048576} working {me.WorkingSet64 / 1048576} managed {GC.GetTotalMemory(false) / 1048576} engine {Has(Performance.Monitor.MemoryStatic) / 1048576:0} video {Has(Performance.Monitor.RenderVideoMemUsed) / 1048576:0} objects {Has(Performance.Monitor.ObjectCount)} resources {Has(Performance.Monitor.ObjectResourceCount)} nodes {Has(Performance.Monitor.ObjectNodeCount)} orphans {Has(Performance.Monitor.ObjectOrphanNodeCount)}");
                if (rest == "orphans") Node.PrintOrphanNodes();
                return false;
            case "textures": Textures("res://Assets"); return false;
            case "mattwalls": foreach (var m in GetTree().Root.FindChildren("Shell", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++) if (m.Mesh.SurfaceGetMaterial(i).ResourceName.StartsWith("Wall") && m.GetSurfaceOverrideMaterial(i) is ShaderMaterial w) w.Shader = new Shader { Code = w.Shader.Code.Replace("specular_schlick_ggx", "specular_disabled") }; return false;
            case "lampenergy": foreach (var l in GetTree().Root.FindChildren("*", "AreaLight3D", true, false).OfType<AreaLight3D>()) l.LightEnergy *= F(a[1]); return false;
            case "lamprange": foreach (var l in GetTree().Root.FindChildren("*", "AreaLight3D", true, false).OfType<AreaLight3D>()) l.AreaRange = F(a[1]); return false;
            case "sun": // sun 4 0.3 1: quality of its shadow edges, the angle that makes them wide, blur
                RenderingServer.DirectionalSoftShadowFilterSetQuality((RenderingServer.ShadowQuality)I(a[1]));
                foreach (var l in GetTree().Root.FindChildren("*", "DirectionalLight3D", true, false).OfType<DirectionalLight3D>()) (l.LightAngularDistance, l.ShadowBlur) = (F(a[2]), a.Length > 3 ? F(a[3]) : 1);
                _wait = 0.2; return true;
            case "softness": RenderingServer.PositionalSoftShadowFilterSetQuality((RenderingServer.ShadowQuality)I(a[1])); return false;
            // Walks up to the person who wants advice or made an offer; waits for an online order; brings what an order needs.
            // courier DISTANCE TURN: looks at the courier from that far away, turned round him by so many degrees.
            case "courier": { var post = G.Outside.Life.Post; var back = post.Feet - post.At; G.P.Position = post.At + (back.Normalized() * F(a[1])).Rotated(Vector3.Up, Mathf.DegToRad(F(a[2]))); return Run(["look", post.At.X.ToString(CultureInfo.InvariantCulture), "0.95", post.At.Z.ToString(CultureInfo.InvariantCulture)], ""); }
            // record: starts to write down everything that can be heard; record NAME saves it as a WAV file.
            case "record":
                if (_tape == null) { AudioServer.AddBusEffect(0, _tape = new AudioEffectRecord()); }
                if (a.Length == 1)
                {
                    ulong from = Time.GetTicksMsec();
                    App.I.Sound.Heard = (n, at, db) => GD.Print($"HEARD {(Time.GetTicksMsec() - from) / 1000.0:0.00} {n} {db:0.#} dB {(at is { } p ? $"{p.DistanceTo(GetViewport().GetCamera3D().GlobalPosition):0.0} m" : "no place")}");
                    _tape.SetRecordingActive(true); return false;
                }
                App.I.Sound.Heard = null;
                var heard = _tape.GetRecording(); _tape.SetRecordingActive(false); heard?.SaveToWav($"{_out}/{a[1]}.wav"); return false;
            case "music": App.I.Sound.Music(rest); return false;
            case "volume": // volume music 0: hear one part alone
            {
                var v = App.I.Settings; float loud = F(a[2]);
                switch (a[1]) { case "music": v.Music = loud; break; case "effects": v.Effects = loud; break; case "ambience": v.Ambience = loud; break; default: v.Master = loud; break; }
                App.I.Sound.Apply(v); return false;
            }
            // meter 5: write down frames slower than 5 ms; meter: say where the time went.
            case "meter": if (a.Length > 1) Meter.Record(F(a[1])); else GD.Print("METER " + Meter.Report()); return false;
            case "sound": App.I.Sound.Play(a[1]); return false;
            case "tidy": foreach (var bench in W.S.Furniture.Where(f => f.Def == "Workbench")) foreach (int u in W.TrayOf(bench.Id).ToArray()) W.Do(1, new Cmd(Op.TrayTake, bench.Id, u, 1)); return false;
            case "helpat":
                if (W.S.Customers.Find(c => a.Length > 1 ? a[1] == "thief" ? c.Stolen != 0 : c.Doing == (a[1] == "sit" ? Doing.Sit : Doing.Demo) && !c.Moving : c.Doing is Doing.WantHelp or Doing.Haggle) is not { } asks) { GD.PrintErr("PILOT nobody asks"); return false; }
                foreach (float turn in new[] { 0f, 0.8f, -0.8f, 1.6f, -1.6f, 2.4f, 3.1f }) { var step = new Vector3(asks.DirX, 0, asks.DirZ).Rotated(Vector3.Up, turn) * 1.15f; var spot = new Vector3(asks.X, 0, asks.Z) + step; if (G.P.Solve(spot).DistanceTo(spot) < 0.05f) { G.P.Position = spot; break; } }
                return Run(["look", asks.X.ToString(CultureInfo.InvariantCulture), "1.5", asks.Z.ToString(CultureInfo.InvariantCulture)], "");
            case "weborder": for (int i = 0; i < 12000 && !W.S.WebOrders.Exists(o => o.Status == "new"); i++) G.S.StepOnce(); return false;
            case "fetch": foreach (var o in W.S.WebOrders.Where(o => o.Status == "packing").Take(1)) foreach (var l in o.Lines) for (int i = 0; i < l.Qty; i++) W.Conjure(l.Product, G.S.Me); return false;
            // Things that otherwise happen by chance. strike: a power cut; thief [seen|hidden]: somebody comes in and pockets something, noticed or not; seller; post KIND: a letter, or contract; evening: a gaming evening today.
            case "strike": W.Strike(); return false;
            case "thief":
                int thief = W.SendThief();
                for (int i = 0; i < 4000 && W.CustomerById(thief) is { Stolen: 0 }; i++) G.S.StepOnce();
                if (W.CustomerById(thief) is { Stolen: not 0 } t1) { if (a.Length > 1) t1.Spotted = a[1] == "seen"; } else GD.PrintErr("PILOT nothing was stolen");
                return false;
            case "seller": W.SendSeller(); return false;
            // laptop FAULT: a laptop with this fault (or "upgrade") stands on the workbench.
            // laptop FAULT [MODEL]: on a free workbench; laptop FAULT shelf: it waits on the job shelf.
            case "repair": // repair deadgpu: machines without the part that should be broken go home again
                Pc sick;
                for (int i = 0; ; i++)
                {
                    sick = W.BringPc(a.Length > 1 ? a[1] : "");
                    if (a.Length < 2 || i > 30 || W.S.Jobs[^1].Fault == a[1]) break;
                    W.S.Jobs.RemoveAt(W.S.Jobs.Count - 1); W.S.Pcs.Remove(sick);
                }
                if (W.Do(G.S.Me, new Cmd(Op.BenchPc, sick.Id, W.S.Furniture.First(f => W.Data.F(f.Def).Kind == "bench").Id)) is { } notNow) GD.PrintErr("PILOT repair: " + notNow);
                return false;
            case "laptop": { var pc = W.BringLaptop(a[1], a.Length > 2 && a[2] != "shelf" ? a[2] : ""); if (a[^1] != "shelf") W.Do(G.S.Me, new Cmd(Op.BenchPc, pc.Id, W.S.Furniture.First(f => W.Data.F(f.Def).Kind == "bench" && W.PcOn(f.Id) == null).Id)); return false; }
            case "post": W.Post(a[1]); return false;
            // contract: accepts the newest company order and puts everything it needs aside, so that somebody comes for it.
            case "contract":
                var deal = W.S.Contracts.Last(q => q.Status == "offer");
                W.Do(G.S.Me, new Cmd(Op.AnswerContract, deal.Id, 1));
                foreach (var l in deal.Lines) for (int i = 0; i < l.Qty; i++) W.U(W.Conjure(l.Product, G.S.Me)).Reserved = deal.Id;
                foreach (var u in W.S.Units.Where(u => u.Reserved == deal.Id && u.At == Place.Hand).ToList()) W.PutAwaySomewhere(u);
                deal.Status = "ready"; deal.ReadyDay = 0;
                return false;
            case "hire":
                var one = W.S.Applicants.Find(s => s.Role == a[1]) ?? W.S.Applicants.FirstOrDefault();
                if (one == null) { GD.PrintErr("PILOT nobody to hire"); return false; }
                one.Role = a[1];
                if (W.Do(G.S.Me, new Cmd(Op.Hire, one.Id)) is { } no) GD.PrintErr("PILOT " + no);
                return false;
            // local N: so many finished parcels for customers in town. follow ROLE DISTANCE TURN: looks at an employee from there, turned round them by that many radians.
            case "local": for (int i = 0; i < I(a[1]); i++) W.ConjureParcel(new[] { "headset-sondry-h5", "ssd-brackwell-1t", "keyboard-quillon-k5" }[i % 3], "local", new[] { "M", "S", "M" }[i % 3]); return false;
            case "follow":
                if (W.S.Staff.Find(s => s.Role == a[1] && s.Working) is not { } who) { GD.PrintErr("PILOT nobody to follow"); return false; }
                G.P.Position = new Vector3(who.X, 0, who.Z) + new Vector3(who.DirX, 0, who.DirZ).Rotated(Vector3.Up, F(a[3])) * F(a[2]);
                return Run(["look", who.X.ToString(CultureInfo.InvariantCulture), "1.2", who.Z.ToString(CultureInfo.InvariantCulture)], "");
            case "evening": W.S.EventDay = W.S.Day; return false;
            case "speed": G.S.Speed = F(a[1]); return false;
            case "autoplay": G.S.Bot = a.Length > 1 && a[1] == "off" ? null : new World.Bot(W, G.S.Me) { Send = c => G.S.Apply(G.S.Me, c) }; return false;
            // Playing together, on this computer only: host; join; tick (prints the time and the checksum of the shop); chat TEXT.
            case "host": if (App.I.OpenForFriends(G.S, out string? closed)) G.Connect(); else GD.PrintErr("PILOT " + closed); return false;
            case "tick": GD.Print($"PILOT {rest} tick {W.S.Tick} day {W.S.Day} {W.ClockText} checksum {W.Checksum():x8} cash {W.S.Cash} me {G.S.Me} friends {string.Join(",", G.S.Net?.Friends.Values.Select(f => $"{f.Name}@{f.At.X:0.0},{f.At.Z:0.0}") ?? [])}"); return false;
            case "chat": G.S.Net?.Talk(rest); return false;
            case "type": if (Visible<LineEdit>(GetTree().Root).FirstOrDefault() is { } box) { box.Text = rest; box.EmitSignal(LineEdit.SignalName.TextChanged, rest); } else GD.PrintErr("PILOT nothing to type in"); return false;
            // grab: takes the next carton; stock N: puts N items from it on shelves, one after the other. Both like a player, so friends see it.
            case "grab": if (W.S.Cartons.Find(k => k.Holder == 0 && G.S.Do(Op.PickCarton, k.Id) == null) == null) GD.PrintErr("PILOT no carton"); return false;
            // carton PRODUCT X Z [ROT] [crushed|short]: a full carton on the floor, or one from a careless supplier.
            case "carton": { var made = W.ConjureCarton(a[1], F(a[2]), F(a[3]), a.Length > 4 && int.TryParse(a[4], out int r) ? r : 0); if (a[^1] is "crushed" or "short") W.Spoil(made, a[^1] == "crushed"); return false; }
            case "cartons": foreach (var full in W.S.Cartons) GD.Print($"CARTON {full.Id} {full.Product} {full.Units.Count} x {full.X:0.00} y {full.Y:0.00} z {full.Z:0.00} rack {full.Rack}{(full.Crushed ? " crushed" : "")}{(W.Sealed(full) ? "" : " open")}"); return false;
            case "tools": foreach (var t in W.Economy.Tools) if (a.Length < 2 || a.Contains(t.Id)) { if (!W.HasTool(t.Id)) W.S.Tools.Add(t.Id); } return false;
            case "basket": (G.Baskets.TryGetValue("cityparts", out var order) ? order : G.Baskets["cityparts"] = [])[a[1]] = I(a[2]); return false; // PRODUCT CARTONS, at the first supplier
            case "applicants": W.SendApplicants(); return false;
            case "buytool": if (W.Do(G.S.Me, new Cmd(Op.BuyTool, S: a[1])) is { } why) GD.PrintErr("PILOT " + why); return false;
            case "shopper": W.SendShopper(a[1]); return false; // somebody who wants one thing of this category
            case "stock":
                for (int i = 1; i < (a.Length > 1 ? I(a[1]) : 1); i++) { _repeat.Enqueue("stock"); _repeat.Enqueue("wait 0.35"); }
                foreach (var f in W.S.Furniture) for (int level = 0; level < W.Data.F(f.Def).Levels.Count; level++) for (float x = -W.Data.F(f.Def).W / 2; x < W.Data.F(f.Def).W / 2; x += 0.1f) if (W.Check(G.S.Me, new Cmd(Op.StockUnit, f.Id, level, 0, x)) == null) { G.S.Do(Op.StockUnit, f.Id, level, 0, x); return false; }
                GD.PrintErr("PILOT no room on the shelves"); return false;
            case "shot": if (_reader is { Quick: true }) return false; // only the texts are read
                if (_reader != null) { _reader.Shape(); return true; }
                _shot = a[1]; _frames = a.Length > 2 ? I(a[2]) : 24; _gpu = _cpu = 0; _measured = 0; return true;
            case "aim": GD.Print($"PILOT aim {G.Interact.At} walking {G.Walking} eye {G.P.Camera.GlobalPosition} dir {G.P.Forward} prompts: {string.Join(" | ", G.Interact.Prompts.Select(p => p.Action + " " + p.Text + (p.No == null ? "" : " NO " + p.No)))}"); return false;
            case "list": foreach (var c in Visible<Control>(GetTree().Root)) if (c is Button { Text.Length: > 0 } b) GD.Print($"BUTTON '{b.Text}' {b.GetGlobalRect()}"); return false;
            default: throw new ArgumentException("unknown command");
        }
    }

    private void Start(string[] a)
    {
        string Get(string key, string otherwise) => a.FirstOrDefault(x => x.StartsWith(key + "="))?[(key.Length + 1)..] ?? otherwise;
        var w = World.Create(App.I.Data, new NewGame { Seed = ulong.Parse(Get("seed", "5")), Mode = Get("mode", "career"), ShopName = Get("name", "Testbench").Replace('_', ' ') });
        int days = I(Get("days", "0")), ticks = I(Get("ticks", "0"));
        var bot = new World.Bot(w);
        while (w.S.Day <= days) { bot.Step(); w.Step(); w.Events.Clear(); }
        for (int i = 0; i < ticks; i++) { bot.Step(); w.Step(); w.Events.Clear(); }
        App.I.Play(new Session(w));
    }

    /// <summary>Switches kinds of things off and on to see what they cost.</summary>
    private void Toggle(string what, bool on)
    {
        IEnumerable<T> All<T>() where T : Node => GetTree().Root.FindChildren("*", typeof(T).Name, true, false).OfType<T>();
        switch (what)
        {
            case "people": G.View.Crowd.Visible = on; break;
            case "goods": foreach (var m in GetTree().Root.FindChildren("*", "MultiMeshInstance3D", true, false).OfType<MultiMeshInstance3D>()) m.Layers = on ? 1u : 0u; break;
            case "sun": foreach (var l in All<DirectionalLight3D>()) l.Visible = on; break;
            case "lamps": foreach (var l in GetTree().Root.FindChildren("*", "AreaLight3D", true, false).OfType<Light3D>()) l.Visible = on; break;
            case "lampshadows": foreach (var l in GetTree().Root.FindChildren("*", "AreaLight3D", true, false).OfType<Light3D>()) l.ShadowEnabled = on; break;
            case "sunshadow": foreach (var l in All<DirectionalLight3D>()) l.ShadowEnabled = on; break;
            case "ssao": App.I.Env.SsaoEnabled = on; break;
            case "ssil": App.I.Env.SsilEnabled = on; break;
            case "ssr": App.I.Env.SsrEnabled = on; break;
            case "glow": App.I.Env.GlowEnabled = on; break;
            case "fog": App.I.Env.VolumetricFogEnabled = on; break;
            case "shadows": foreach (var m in GetTree().Root.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>()) m.CastShadow = on ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off; break;
            case "hud": G.Layer.Visible = on; break;
            default: throw new ArgumentException("cannot hide " + what);
        }
    }

    /// <summary>Lists what is drawn: how many objects and surfaces of each mesh, and how many of them cast shadows.</summary>
    private void Census()
    {
        var rows = new Dictionary<string, (int Nodes, int Surfaces, int Shadow, long Tris)>();
        foreach (var g in GetTree().Root.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>())
        {
            if (!g.IsVisibleInTree()) continue;
            var mesh = g is MeshInstance3D m ? m.Mesh : g is MultiMeshInstance3D mm ? mm.Multimesh?.Mesh : null;
            if (mesh == null) continue;
            string name = (g is MultiMeshInstance3D ? "many " : "") + (mesh.ResourcePath is { Length: > 0 } p ? p.GetFile() : mesh.GetClass() + " in " + (g.GetParent()?.GetType().Name ?? "?"));
            int s = mesh.GetSurfaceCount(); long t = 0;
            for (int i = 0; i < s; i++) t += mesh is ArrayMesh a ? a.SurfaceGetArrayIndexLen(i) / 3 : 0;
            var r = rows.GetValueOrDefault(name);
            rows[name] = (r.Nodes + 1, r.Surfaces + s, r.Shadow + (g.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off ? 0 : s), r.Tris + t);
        }
        foreach (var (n, r) in rows.OrderByDescending(r => r.Value.Shadow).Take(45)) GD.Print($"CENSUS {n,-44} nodes {r.Nodes,4} surfaces {r.Surfaces,4} shadow {r.Shadow,4} triangles {r.Tris,9:n0}");
        GD.Print($"CENSUS all: nodes {rows.Sum(r => r.Value.Nodes)} surfaces {rows.Sum(r => r.Value.Surfaces)} shadow {rows.Sum(r => r.Value.Shadow)}");
    }

    /// <summary>Lists the pictures that are in memory right now, largest first, and what each folder adds up to.</summary>
    private static void Textures(string folder)
    {
        var all = new List<(string Path, long Bytes, string Size)>();
        void Look(string dir)
        {
            foreach (string d in DirAccess.GetDirectoriesAt(dir)) Look(dir + "/" + d);
            foreach (string f in DirAccess.GetFilesAt(dir))
            {
                if (!f.EndsWith(".import")) continue;
                string p = dir + "/" + f[..^7];
                if (!ResourceLoader.HasCached(p) || GD.Load(p) is not Texture2D t) continue;
                var i = t.GetImage(); // compressed, with its smaller copies
                all.Add((p, i.GetDataSize(), $"{t.GetWidth()}x{t.GetHeight()} {i.GetFormat()}"));
            }
        }
        Look(folder);
        foreach (var g in all.GroupBy(a => a.Path[..a.Path.LastIndexOf('/')]).OrderByDescending(g => g.Sum(a => a.Bytes))) GD.Print($"TEXTURES {g.Key,-50} {g.Count(),4} files {g.Sum(a => a.Bytes) / 1048576.0,7:0.0} MB");
        foreach (var a in all.OrderByDescending(a => a.Bytes).Take(70)) GD.Print($"TEXTURE {a.Bytes / 1048576.0,6:0.0} MB {a.Size,-22} {a.Path}");
        GD.Print($"TEXTURES all {all.Sum(a => a.Bytes) / 1048576.0:0} MB in {all.Count} files");
    }

    private void Ticks(int n) { var bot = new World.Bot(W); for (int i = 0; i < n; i++) { bot.Step(); G.S.StepOnce(); } }

    private void Do(string[] a)
    {
        // do OP key=value …, for example: do PlaceOrder s=cityparts|gpu-orrin-s5*2
        int A = 0, B = 0, C = 0; float X = 0, Z = 0; string S = ""; long N = 0;
        foreach (string p in a.Skip(2))
        {
            string[] kv = p.Split('=', 2);
            switch (kv[0]) { case "a": A = I(kv[1]); break; case "b": B = I(kv[1]); break; case "c": C = I(kv[1]); break; case "x": X = F(kv[1]); break; case "z": Z = F(kv[1]); break; case "s": S = kv[1].Replace('_', ' '); break; case "n": N = long.Parse(kv[1]); break; }
        }
        var no = G.S.Do(Enum.Parse<Op>(a[1]), A, B, C, X, Z, S, N);
        if (no != null) GD.Print($"PILOT {string.Join(' ', a)} -> {no}");
    }

    /// <summary>Puts items of a product straight into the player's hands: give PRODUCT [COUNT].</summary>
    private void Give(string[] a)
    {
        for (int i = 0; i < (a.Length > 2 ? I(a[2]) : 1); i++)
        {
            var f = W.S.Furniture.SelectMany(x => x.Lanes).FirstOrDefault(l => l.Product == a[1] && l.Units.Count > 0);
            var k = W.S.Cartons.Find(x => x.Product == a[1] && x.Units.Count > 0);
            var no = f != null ? G.S.Do(Op.TakeUnit, f.Id) : k != null ? G.S.Do(Op.TakeUnit, k.Id) : Msg.Plain("not in stock");
            if (no != null) GD.Print($"PILOT give {a[1]} -> {no}");
        }
    }

    private Vector2 Screen(Vector2 v) => GetViewport().GetFinalTransform() * v;
    private void Mouse(Vector2 at, MouseButton b)
    {
        var s = Screen(at);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = s, GlobalPosition = s });
        Input.ParseInputEvent(new InputEventMouseButton { Position = s, GlobalPosition = s, ButtonIndex = b, Pressed = true });
        Input.ParseInputEvent(new InputEventMouseButton { Position = s, GlobalPosition = s, ButtonIndex = b, Pressed = false });
    }

    private static IEnumerable<T> Visible<T>(Node n) where T : Control
    {
        foreach (var c in n.GetChildren()) { if (c is Control { Visible: false } or CanvasLayer { Visible: false }) continue; if (c is T t) yield return t; foreach (var k in Visible<T>(c)) yield return k; }
    }

    /// <summary>Nobody works at the counters, so that the player can.</summary>
    private void NoCashier() { foreach (var s in W.S.Staff.Where(s => s.Role == "cashier").ToArray()) W.Do(1, new Cmd(Op.Dismiss, s.Id)); }

    // ---- other languages

    private static Lang? _english;
    /// <summary>An English text of a play script in the language of the game: the first part of a text up to a value is enough.</summary>
    private static IEnumerable<string> Local(string english)
    {
        yield return english;
        if (App.I.Settings.Language == "en") yield break;
        if (_english == null) { _english = Languages.Load("en"); App.I.Data.AddTexts(_english); }
        static string Start(string t) => t.Split('{')[0].Trim();
        foreach (string id in _english.Ids) if (_english.Pattern(id).Contains(english) && Start(Lang.Current.Pattern(id)) is { Length: > 2 } t) yield return t;
    }

    private void UiPress(string text)
    {
        if (Local(text).FirstOrDefault(t => Visible<Button>(GetTree().Root).Any(b => !b.Disabled && (b.Text.Contains(t) || b.TooltipText.Contains(t) || Visible<Label>(b).Any(l => l.Text.Contains(t))))) is { } here) text = here;
        var b = Visible<Button>(GetTree().Root).LastOrDefault(b => !b.Disabled && b.Text.Contains(text)) ?? Visible<Button>(GetTree().Root).LastOrDefault(b => !b.Disabled && b.TooltipText.Contains(text)) ?? Visible<Button>(GetTree().Root).LastOrDefault(b => !b.Disabled && Visible<Label>(b).Any(l => l.Text.Contains(text)));
        if (b == null) { GD.PrintErr($"PILOT no button '{text}'"); return; }
        if (b.ToggleMode) b.ButtonPressed = !b.ButtonPressed;
        b.EmitSignal(BaseButton.SignalName.Pressed);
    }

    private void RowPress(string text)
    {
        if (Local(text).FirstOrDefault(t => Visible<ClickRow>(GetTree().Root).Any(r => Visible<Label>(r).Any(l => l.Text.Contains(t)))) is { } here) text = here;
        var r = Visible<ClickRow>(GetTree().Root).FirstOrDefault(r => Visible<Label>(r).Any(l => l.Text.Contains(text)));
        if (r == null) GD.PrintErr($"PILOT no row '{text}'"); else r.Press();
    }
}
