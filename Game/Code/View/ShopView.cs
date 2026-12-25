using Godot;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>Shows a running shop in 3D and keeps the picture in step with the simulation.</summary>
public partial class ShopView : Node3D
{
    public Sim.World W { get; private set; } = null!;
    public ShopShell Shell { get; private set; } = null!;
    public Labels Labels { get; private set; } = null!;
    public readonly Dictionary<int, FurnitureView> Furniture = [];
    public readonly Dictionary<int, TillView> Tills = [];
    /// <summary>Receipt printers on service counters. Those on tills belong to the till.</summary>
    public readonly Dictionary<int, SlipPrinter> Printers = [];
    public SlipPrinter? Printer(int counter) => Tills.TryGetValue(counter, out var t) ? t.Printer : Printers.GetValueOrDefault(counter);
    public readonly Dictionary<int, PackView> Packing = [];
    public readonly Dictionary<int, PcStand> Stands = [];
    private readonly Dictionary<int, OpenCarton> _open = [];
    public Crowd Crowd { get; private set; } = null!;
    public Flights Flights { get; private set; } = null!;
    private BoxCloud _cartons = null!, _crushed = null!;
    private int _layout = -1, _stock = -1, _stage = -1;
    private string _finish = "";

    public void Show(Sim.World w)
    {
        W = w;
        AddChild(Labels = new Labels());
        Labels.Setup(w);
        AddChild(_cartons = new BoxCloud(true) { Name = "Cartons" }); AddChild(_crushed = new BoxCloud(true, true) { Name = "Crushed" });
        AddChild(Crowd = new Crowd { Name = "Crowd" });
        AddChild(Flights = new Flights { Name = "Flights" });
        FurnitureView.Hidden.Clear();
        Crowd.Setup(w);
        Crowd.ChairOf = id => Furniture.TryGetValue(id, out var v) ? v.Chair : null;
        Sync();
        Tick(); Tick();
    }

    /// <summary>Call after every step of the simulation.</summary>
    public void Tick()
    {
        Crowd.Tick();
        foreach (var t in W.S.Tills) if (Tills.TryGetValue(t.Id, out var v)) v.Sync(W, t);
        foreach (var (id, v) in Packing) v.Sync(W, id);
        foreach (var (id, v) in Stands) v.Sync(W, id);
    }

    /// <summary>Shows shelves and cartons again although the simulation did not change, for example when a flying box has landed.</summary>
    public void Touch() => _stock = -1;

    /// <summary>A box that was just put on a shelf travels there from someone's hands.</summary>
    public void FlyToShelf(int lane, Transform3D from)
    {
        if (W.LaneById(lane) is not { } l || l.Lane.Units.Count == 0) return;
        int i = l.Lane.Units.Count - 1, unit = l.Lane.Units[i];
        var d = W.Data.F(l.Unit.Def);
        var p = W.Data.P(l.Lane.Product);
        FurnitureView.Hidden.Add(unit);
        Flights.Send(p, from, FurnitureView.At(l.Unit, d) * FurnitureView.UnitAt(d, l.Lane, p, i, Math.Max(1, W.LaneFit(d.Levels[l.Lane.Level], p).High), unit), 0.2f, false, () => { FurnitureView.Hidden.Remove(unit); Touch(); }, 0.05f);
    }

    /// <summary>A carton that was just put down travels to its place.</summary>
    public void FlyCarton(int carton, Transform3D from, float seconds = 0.24f, float arc = 0.03f)
    {
        if (W.CartonById(carton) is not { Holder: 0 } k) return;
        var p = W.Data.P(k.Product);
        FurnitureView.Hidden.Add(carton);
        Flights.Send(p, from, CartonAt(W, k).TranslatedLocal(new Vector3(0, p.Pack.H / 2, 0)), seconds, true, () => { FurnitureView.Hidden.Remove(carton); Touch(); }, arc, k.Crushed);
    }

    /// <summary>Applies everything that changed since the last call.</summary>
    public void Sync()
    {
        string finish = $"{W.S.FloorFinish}|{W.S.WallFinish}|{W.S.AccentFinish}|{W.S.LightFinish}";
        if (_stage != W.S.Stage) { _stage = W.S.Stage; _finish = finish; RebuildShell(); }
        else if (_finish != finish) { _finish = finish; Shell.SetFinish(W.S); }
        if (_layout != W.LayoutVersion) { _layout = W.LayoutVersion; SyncFurniture(); _stock = -1; }
        if (_stock != W.StockVersion)
        {
            _stock = W.StockVersion;
            foreach (var f in Furniture.Values) f.Stock(W, Labels);
            SyncCartons();
        }
    }

    private void RebuildShell()
    {
        Shell?.QueueFree();
        AddChild(Shell = new ShopShell { Name = "Shell", LampEnergy = Args.Num("lamp", 4.3f) });
        Shell.Build(W.Data.Building, _stage);
        Shell.SetFinish(W.S);
        if (_roof) Shell.OpenRoof(true);
    }

    private bool _roof;
    /// <summary>Takes the ceiling away for the view from above. A shell that is built meanwhile stays open too.</summary>
    public void OpenRoof(bool open) { _roof = open; Shell.OpenRoof(open); }

    private void SyncFurniture()
    {
        var seen = new HashSet<int>();
        foreach (var f in W.S.Furniture)
        {
            seen.Add(f.Id);
            if (!Furniture.TryGetValue(f.Id, out var v))
            {
                Furniture[f.Id] = v = FurnitureView.Create(f, W.Data.F(f.Def));
                AddChild(v);
                if (v.D.Kind == "counter") v.AddChild(Tills[f.Id] = new TillView());
                if (v.D.Kind == "service") v.AddChild(Printers[f.Id] = new SlipPrinter { Position = new Vector3(-0.32f, 1.02f, -0.14f) });
                if (v.D.Kind == "packing") v.AddChild(Packing[f.Id] = new PackView());
                if (v.D.Kind is "bench" or "jobs") v.AddChild(Stands[f.Id] = new PcStand(v.D.Kind == "bench"));
            }
            v.Place(f);
        }
        foreach (int gone in Furniture.Keys.Where(k => !seen.Contains(k)).ToList()) { Furniture[gone].QueueFree(); Furniture.Remove(gone); Tills.Remove(gone); Printers.Remove(gone); Packing.Remove(gone); Stands.Remove(gone); }
    }

    /// <summary>Where a carton stands: on a rack, or on the floor or a stack. The origin is the middle of its underside.</summary>
    public static Transform3D CartonAt(Sim.World w, Carton k)
    {
        if (k.Rack != 0 && w.FurnitureById(k.Rack) is { } f)
        {
            var d = w.Data.F(f.Def);
            var v = d.Levels[k.Slot / Sim.World.SlotsPerLevel];
            var p = w.Data.P(k.Product).Pack;
            float x = (k.Slot % Sim.World.SlotsPerLevel - 1) * Sim.World.RackSlotWidth, z = Math.Min(v.Front - 0.01f - p.W / 2, Math.Max(0, p.W / 2 - d.D / 2 + 0.02f));
            return FurnitureView.At(f, d) * new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2 + ((k.Id * 37 % 11) - 5) * 0.004f), new Vector3(x, v.Y, z));
        }
        return new Transform3D(new Basis(Vector3.Up, k.Rot * Mathf.Pi / 2 + ((k.Id * 37 % 11) - 5) * 0.006f), new Vector3(k.X, k.Y, k.Z));
    }

    private void SyncCartons()
    {
        var closed = new List<BoxItem>(); var crushed = new List<BoxItem>();
        var open = new HashSet<int>();
        foreach (var k in W.S.Cartons)
        {
            if (k.Holder != 0 || FurnitureView.Hidden.Contains(k.Id)) continue;
            var p = W.Data.P(k.Product);
            var at = CartonAt(W, k);
            if (!W.Sealed(k))
            {
                open.Add(k.Id);
                if (!_open.TryGetValue(k.Id, out var o)) AddChild(_open[k.Id] = o = new OpenCarton());
                o.Transform = at;
                o.Show(W, k);
            }
            else (k.Crushed ? crushed : closed).Add(new BoxItem(at.TranslatedLocal(new Vector3(0, p.Pack.H / 2, 0)), new Vector3(p.Pack.W, p.Pack.H, p.Pack.D), Goods.Layer(p.Id), k.Crushed));
        }
        _cartons.Set(closed); _crushed.Set(crushed);
        foreach (int gone in _open.Keys.Where(k => !open.Contains(k)).ToList()) { _open[gone].QueueFree(); _open.Remove(gone); }
    }

    public override void _Process(double delta) { Meter.Begin("shop view"); Every_(delta); Meter.End(); }

    private void Every_(double delta)
    {
        if (W == null) return;
        foreach (var f in Furniture.Values) f.ShowTime(W.S.Clock / 10f);
    }
}
