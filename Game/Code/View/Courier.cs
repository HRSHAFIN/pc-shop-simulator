using Godot;
using PCShop.Play;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>
/// The courier who collects parcels at 12:00 and 17:00: arrives with a van, pushes a handcart to the packing table, loads the parcels and leaves.
/// Only for the eye: the rules send the parcels off on the minute. Those the courier has not reached yet stay in sight on the table (PackView.Kept).
/// </summary>
public partial class Courier : Node3D
{
    private enum Step { Away, Arriving, In, Wait, Load, Out, Stow }
    private sealed class Parcel { public Node3D Node = null!; public Transform3D From, To; public float T; public Vector3 Size; }

    private const float Handle = 0.88f, Deck = 0.222f, Pace = 1.25f, DoorZ = 2.3f;
    private Game _g = null!;
    public Van Van { get; private set; } = null!;
    private Person _p = null!;
    private MeshInstance3D _cart = null!;
    private readonly List<Vector3> _path = [];
    private readonly List<Parcel> _load = [];
    private readonly float[] _high = new float[2];
    private readonly HashSet<int> _done = [];
    private Step _step;
    private float _yaw, _timer, _check, _held, _speed;
    private int _table;
    private bool _left;

    /// <summary>The middle of the handcart; the courier walks behind it.</summary>
    private Vector3 _at;
    public bool Outdoors => _step is Step.In or Step.Out && _at.Z > 0.4f;
    public bool AtDoor => _step is Step.In or Step.Out && Math.Abs(_at.X - Nav.DoorX) < 1.3f && _at.Z is > -2.3f and < 2.4f;
    public Vector3 At => _at;
    public Vector3 Feet => _p.Position;

    public void Setup(Game g)
    {
        _g = g;
        AddChild(Van = Van.Make(5.9f, new Color(0.50f, 0.035f, 0.045f), "VanLivery2"));
        AddChild(_cart = new MeshInstance3D { Mesh = Models.Get("Street/Handcart"), Layers = 1 | Outside.StreetLayer, Visible = false });
        AddChild(_p = Person.Create(Person.Courier, 4711).OnStreet());
        _p.Visible = false;
        PackView.Kept.Clear();
    }

    /// <summary>Minutes until parcels are collected today, or a large number when there is nothing to collect.</summary>
    public float Due()
    {
        var s = _g.W.S;
        if (!s.WebOpen || s.Phase is not (Phase.Open or Phase.Closing) || !s.WebOrders.Exists(Mine)) return 999;
        float now = s.Clock / 10f;
        foreach (int m in Sim.World.CourierMinutes) if (m > now) return m - now;
        return 999;
    }

    private bool Mine(WebOrder o) => o.Status == "packed" && _g.W.ByCourier(o);
    private IEnumerable<WebOrder> On(int table) => _g.W.S.WebOrders.Where(o => o.Table == table && (Mine(o) || PackView.Kept.Contains(o.Id)));
    /// <summary>The next packing table with parcels, or 0.</summary>
    private int NextTable() => _g.W.S.Furniture.Find(f => _g.W.Data.F(f.Def).Kind == "packing" && !_done.Contains(f.Id) && On(f.Id).Any())?.Id ?? 0;

    /// <summary>Corner points from here to a place in the shop, moved a little away from furniture because a cart needs more room than a person.</summary>
    private bool Route(float x, float z, float stopShort)
    {
        var nav = _g.W.Nav;
        if (nav.Path(_at.X, _at.Z, x, z) is not { } list) return false;
        for (int i = 0; i < list.Count; i += 2) _path.Add(new Vector3(list[i], 0, list[i + 1]));
        int first = _path.Count - list.Count / 2;
        for (int i = first; i < _path.Count - 1; i++)
        {
            var away = Vector3.Zero;
            for (int k = 0; k < 12; k++) { var d = Vector3.Right.Rotated(Vector3.Up, k * Mathf.Pi / 6); if (!nav.Free(_path[i].X + d.X * 0.36f, _path[i].Z + d.Z * 0.36f)) away -= d; }
            if (away.LengthSquared() < 0.1f) continue;
            var better = _path[i] + away.Normalized() * 0.20f;
            if (nav.Free(better.X, better.Z)) _path[i] = better;
        }
        if (stopShort > 0 && _path.Count > 0)
        {
            var before = _path.Count > 1 ? _path[^2] : _at;
            float last = before.DistanceTo(_path[^1]);
            _path[^1] = last > stopShort + 0.05f ? _path[^1].MoveToward(before, stopShort) : before;
        }
        return true;
    }

    private float Length() { float sum = 0; var p = _at; foreach (var q in _path) { sum += p.DistanceTo(q); p = q; } return sum; }

    private bool ToTable()
    {
        if (_g.W.FurnitureById(_table) is not { } f) return false;
        var spot = _g.W.WorkSpot(f);
        // Someone works there: stay behind them.
        bool taken = !_g.Demo && _g.P != null && Near(_g.P.Position, spot) || _g.W.S.Staff.Exists(s => s.Working && Near(new Vector3(s.X, 0, s.Z), spot));
        return Route(spot.X, spot.Z, taken ? 1.15f : 0.12f);
    }

    private static bool Near(Vector3 p, Sim.World.Spot s) => new Vector2(p.X - s.X, p.Z - s.Z).Length() < 0.8f;

    private void Start()
    {
        _done.Clear(); _path.Clear();
        foreach (var l in _load) l.Node.QueueFree();
        _load.Clear();
        _high[0] = _high[1] = 0;
        _table = NextTable();
        _step = Step.Arriving;
        _left = false;
        Van.Come();
    }

    public void Frame(float dt, IEnumerable<Vector3> people, Van other)
    {
        if (_step == Step.Away && (_check -= dt) < 0)
        {
            _check = 0.5f;
            if (!Van.Visible && Due() is < 60 and var due)
            {
                // How long the way will take, from the corner of the street to the packing table.
                _at = new Vector3(Nav.DoorX, 0, DoorZ); _path.Clear(); _done.Clear();
                _table = NextTable();
                bool way = ToTable();
                float need = Van.Needs + 7.5f + Length() / Pace;
                _path.Clear();
                if (way && due < need && due > need - 25) Start();
            }
        }
        Van.Drive(dt, people, other);
        switch (_step)
        {
            case Step.Arriving:
                if (!Van.Standing) break;
                if ((_timer += dt) < 1.6f) break;
                _timer = 0;
                _at = Van.Rear + new Vector3(-0.2f, 0, 1.5f);
                _yaw = Mathf.Pi;
                _path.Clear();
                _path.Add(Van.Rear + new Vector3(-0.5f, 0, -1.2f));
                _path.Add(new Vector3(Nav.DoorX, 0, DoorZ));
                var keep = _at; _at = _path[^1];
                bool ok = ToTable();
                _at = keep;
                if (!ok) { _step = Step.Stow; break; }
                _step = Step.In;
                _p.Visible = _cart.Visible = true;
                break;
            case Step.In:
                if (Push(dt, people)) { _step = Step.Wait; _timer = 0; }
                break;
            case Step.Wait:
                _timer += dt;
                Stand(dt, "documents_check");
                if (PackView.Kept.Count > 0 && _timer > 0.5f) { _step = Step.Load; _timer = 0; }
                else if (Due() > 60 && _timer > 2) Leave();
                break;
            case Step.Load:
                Stand(dt, null);
                Take(dt);
                break;
            case Step.Out:
                if (Push(dt, people)) { _step = Step.Stow; _timer = 0; }
                break;
            case Step.Stow:
                _p.Visible = _cart.Visible = false;
                foreach (var l in _load) l.Node.QueueFree();
                _load.Clear();
                if ((_timer += dt) > 1.8f) Van.Stay = false;
                if (!Van.Visible) { _step = Step.Away; _timer = 0; }
                break;
        }
        Ride(dt);
        var eye = GetViewport().GetCamera3D()?.GlobalPosition ?? Vector3.Zero;
        _p.Every = _at.DistanceSquaredTo(eye) is var d && d > 700 ? 4 : d > 220 ? 2 : 1;
    }

    /// <summary>Pushes the cart along the way. The cart's middle follows the path and the courier stays at its handle. True when it has arrived.</summary>
    private bool Push(float dt, IEnumerable<Vector3> people)
    {
        while (_path.Count > 0 && _at.DistanceTo(_path[0]) < (_path.Count == 1 ? 0.04f : 0.22f)) _path.RemoveAt(0);
        if (_path.Count == 0) { _speed = 0; return true; }
        var to = _path[0] - _at;
        float yaw = MathF.Atan2(to.X, to.Z), off = Math.Abs(Mathf.AngleDifference(_yaw, yaw));
        _yaw = Mathf.RotateToward(_yaw, yaw, dt * 2.1f);
        // Nobody gets run over: wait for people right in front, but not for ever.
        var ahead = _at + new Vector3(MathF.Sin(_yaw), 0, MathF.Cos(_yaw)) * 0.75f;
        bool wait = false;
        foreach (var p in people) if (p.DistanceSquaredTo(ahead) < 0.36f) wait = true;
        _held = wait ? _held + dt : Math.Max(0, _held - dt * 0.5f);
        float want = wait && _held < 3.5f ? 0 : off > 0.6f ? 0.08f : Math.Min(Pace, 0.35f + to.Length() * 1.6f);
        _speed = Mathf.MoveToward(_speed, want, dt * 3f);
        var before = _p.Position;
        _at += to.Normalized() * Math.Min(to.Length(), _speed * dt);
        Put();
        float feet = before.DistanceTo(_p.Position) / Math.Max(dt, 0.0001f);
        if (feet > 0.12f) _p.Walk("walk_neutral_02", Math.Min(feet, 2.2f)); else _p.Play("idle_neutral_01", 1, 0.35f);
        _p.Hold = (new Vector3(0.20f, 0.985f, 0.35f), new Vector3(-0.20f, 0.985f, 0.35f));
        _p.LookAtPoint = null;
        return false;
    }

    private void Put()
    {
        _cart.Transform = new Transform3D(new Basis(Vector3.Up, _yaw), _at);
        _p.Position = _at - new Vector3(MathF.Sin(_yaw), 0, MathF.Cos(_yaw)) * Handle;
        _p.Rotation = new Vector3(0, _yaw, 0);
    }

    /// <summary>Stands at the packing table, turned towards it.</summary>
    private void Stand(float dt, string? clip)
    {
        if (_g.W.FurnitureById(_table) is { } f) _yaw = Mathf.RotateToward(_yaw, MathF.Atan2(f.X - _at.X, f.Z - _at.Z), dt * 1.6f);
        Put();
        _p.Hold = null;
        _p.Play(clip ?? "work_table", 1, 0.4f);
        if (_g.W.FurnitureById(_table) is { } t) _p.LookAtPoint = new Vector3(t.X, 1.05f, t.Z);
    }

    /// <summary>One parcel after the other goes from the table to the cart, the topmost first.</summary>
    private void Take(float dt)
    {
        if ((_timer -= dt) > 0) return;
        var next = On(_table).LastOrDefault(o => PackView.Kept.Contains(o.Id));
        var view = _g.View.Packing.GetValueOrDefault(_table);
        if (view != null) next = On(_table).Where(o => PackView.Kept.Contains(o.Id)).OrderByDescending(o => view.Height(o.Id)).FirstOrDefault();
        if (next == null)
        {
            _done.Add(_table);
            int more = NextTable();
            if (more != 0) { _table = more; _path.Clear(); if (ToTable()) { _step = Step.In; return; } _done.Add(more); }
            PackView.Kept.Clear();
            foreach (var v in _g.View.Packing) v.Value.Sync(_g.W, v.Key);
            if (_load.All(l => l.T >= 1)) Leave(); else _timer = 0.3f;
            return;
        }
        var size = PackView.Size(_g.W, next);
        var node = PackView.Parcel(_g.W, next);
        AddChild(node);
        var from = view?.Where(next.Id) ?? new Transform3D(Basis.Identity, _at + new Vector3(0, 1, 0));
        // Two piles on the cart, large boxes across both.
        bool wide = size.X > 0.47f, turn = !wide && size.Z > 0.44f;
        int pile = _high[0] <= _high[1] ? 0 : 1;
        float y = wide ? Math.Max(_high[0], _high[1]) : _high[pile];
        var spot = wide ? new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2), new Vector3(0, Deck + y, 0)) : new Transform3D(new Basis(Vector3.Up, (turn ? Mathf.Pi / 2 : 0) + (next.Id % 5 - 2) * 0.02f), new Vector3(0, Deck + y, pile == 0 ? 0.22f : -0.22f));
        if (wide) _high[0] = _high[1] = y + size.Y; else _high[pile] = y + size.Y;
        _load.Add(new Parcel { Node = node, From = from, To = spot, Size = size });
        PackView.Kept.Remove(next.Id);
        view?.Sync(_g.W, _table);
        App.I.Sound.Play("box-take", from.Origin);
        _timer = 0.62f;
    }

    private void Leave()
    {
        _p.LookAtPoint = null;
        _path.Clear();
        _step = Step.Out;
        if (!Route(Nav.DoorX, DoorZ, 0)) { _path.Clear(); _at = new Vector3(Nav.DoorX, 0, DoorZ); }
        _path.Add(Van.Rear + new Vector3(-0.5f, 0, -1.3f));
        _path.Add(Van.Rear + new Vector3(-0.2f, 0, 1.5f));
    }

    /// <summary>Parcels in the air reach their place; the others ride along.</summary>
    private void Ride(float dt)
    {
        foreach (var l in _load)
        {
            var goal = _cart.Transform * l.To;
            if (l.T >= 1) { l.Node.Transform = goal; continue; }
            l.T += dt / 0.5f;
            float t = Math.Min(l.T, 1), e = t * t * (3 - 2 * t);
            l.Node.Transform = new Transform3D(new Basis(l.From.Basis.GetRotationQuaternion().Slerp(goal.Basis.GetRotationQuaternion(), e)), l.From.Origin.Lerp(goal.Origin, e) + new Vector3(0, MathF.Sin(e * Mathf.Pi) * 0.16f, 0));
            if (l.T >= 1) App.I.Sound.Play("box-put", goal.Origin);
        }
    }

    /// <summary>The rules have sent these orders off. If the courier is on the way, their parcels stay in sight until they are picked up.</summary>
    public void Sent(string ids)
    {
        if (_step is not (Step.Arriving or Step.In or Step.Wait) || _left) return;
        foreach (string id in ids.Split(',', StringSplitOptions.RemoveEmptyEntries)) PackView.Kept.Add(int.Parse(id));
        foreach (var v in _g.View.Packing) v.Value.Sync(_g.W, v.Key);
    }
}
