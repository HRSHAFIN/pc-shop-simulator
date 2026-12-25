using Godot;
using PCShop.Play;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>Passers-by, café guests, the delivery van and the courier. Only for the eye: the rules of the shop know nothing about them.</summary>
public partial class StreetLife : Node3D
{
    private sealed class Walker
    {
        public Person P = null!;
        public readonly List<Vector3> Path = [];
        public float Speed = 1.2f, Pause, Away, Yaw;
        public string Clip = "walk_neutral_02";
        public Node3D? Umbrella;
        public Vector3? Window;
        public bool Active, Wet, Female;
        public int Kind, Look;
    }

    private Game _g = null!;
    private Outside _o = null!;
    private readonly List<Walker> _all = [];
    private readonly List<Person> _guests = [];
    private readonly RandomNumberGenerator _rng = new() { Seed = 77 };
    private double _next;
    private bool _first = true;

    public void Setup(Game g, Outside o)
    {
        _g = g; _o = o;
        int most = App.I.Settings.Crowd switch { 0 => 4, 1 => 7, _ => 11 };
        for (int i = 0; i < most; i++)
        {
            bool female = i % 2 == 0;
            // Everybody is somebody else, in other clothes than most customers wear.
            int look = (female ? (i / 2 * 5 + 1) % 12 : (i / 2 * 4 + 3) % 15) + World.Looks(female) * (1 + i / 2 % 2);
            var w = new Walker { P = Person.Create(female, look, (ulong)i * 131 + 7), Kind = i, Female = female, Look = look };
            w.P.Scale = Vector3.One * (0.965f + i * 17 % 13 * 0.005f);
            w.Speed = 1.05f + i * 29 % 10 * 0.055f;
            w.Clip = (i % 4) switch { 0 => "walk_neutral_01", 1 => "walk_neutral_02", 2 => "walk_neutral_03", _ => "walk_neutral_02" };
            w.P.OnStreet();
            w.P.Visible = false;
            AddChild(w.P);
            if (i % 5 == 3) { var bag = new MeshInstance3D { Mesh = Models.Get("Props/PaperBag"), Layers = 1 | Outside.StreetLayer }; w.P.AddChild(bag); w.P.Hanging = bag; w.P.HangDrop = 0.02f; w.P.Arms(female ? "hold_bag_idle_01" : "hold_bag_idle", "right"); }
            _all.Add(w);
        }
        // Guests in front of the café.
        foreach (var (x, z, yaw, female, look) in new[] { (1.75f - 0.60f, 13.35f, 90f, true, 12), (1.75f + 0.60f, 13.35f, -90f, false, 29), (5.45f + 0.60f, 13.30f, -85f, true, 31) })
        {
            var p = Person.Create(female, look, (ulong)look * 77);
            p.Position = new Vector3(x, 0, z); p.RotationDegrees = new Vector3(0, yaw, 0);
            p.OnStreet();
            AddChild(p);
            p.Play(look % 2 == 0 ? "sit_chair_idle_neutral_01" : "sit_chair_idle_neutral_02");
            _guests.Add(p);
        }
        AddChild(_van = Van.Make(VanStop));
        AddChild(_courier = new Courier());
        _courier.Setup(g);
    }

    // ---- passers-by

    /// <summary>How many people are out at this hour and in this weather.</summary>
    private int Busy()
    {
        float h = _o.Day.Hour, by = h < 8 ? 0.4f : h < 11 ? 0.75f : h < 18.5f ? 1f : h < 20 ? 0.8f : h < 21.5f ? 0.45f : 0.2f;
        return (int)MathF.Round(_all.Count * by * (_o.Day.Snowing ? 0.65f : 1 - 0.5f * _o.Day.Rain));
    }

    private static readonly float[] Lanes = [6.9f, 10.5f, 11.3f, 12.1f, 5.0f, 11.8f];

    /// <summary>Is somebody with the same face in the shop right now?</summary>
    private bool Inside(Walker w)
    {
        int n = World.Looks(w.Female);
        return _g.W.S.Customers.Exists(c => c.Female == w.Female && c.Look % n == w.Look % n) || _g.W.S.Staff.Exists(s => s.Female == w.Female && s.Look % n == w.Look % n);
    }

    /// <summary>A route from one cross street to the other, sometimes with a stop at a shop window.</summary>
    private void Route(Walker w, bool anywhere)
    {
        bool right = _rng.Randf() < 0.5f;
        int s = right ? 1 : -1;
        float lane = Lanes[_rng.RandiRange(0, Lanes.Length - 1)] + _rng.RandfRange(-0.25f, 0.25f), x0 = -s * (35.2f + _rng.Randf() * 2.2f), x1 = s * (35.2f + _rng.Randf() * 2.2f), z0 = _rng.Randf() < 0.5f ? -4 : 20, z1 = _rng.Randf() < 0.5f ? -4 : 20;
        w.Path.Clear();
        w.Window = null;
        w.Pause = 0;
        var start = new Vector3(x0, 0, z0);
        w.Path.Add(new Vector3(x0, 0, lane));
        if (lane > 9.7f && _rng.Randf() < 0.45f)
        {
            float x = _rng.RandfRange(-21, 21);
            if (x is > -0.5f and < 7.6f) x += 9;
            w.Path.Add(new Vector3(x - s * 1.5f, 0, lane));
            w.Window = new Vector3(x, 0, 14.75f);
            w.Path.Add(w.Window.Value);
            w.Path.Add(new Vector3(x + s * 1.5f, 0, lane));
        }
        w.Path.Add(new Vector3(x1, 0, lane));
        w.Path.Add(new Vector3(x1, 0, z1));
        if (anywhere)
        {
            float x = _rng.RandfRange(-30, 30);
            w.Path.RemoveAll(p => (p.X - x) * s < 0 && Math.Abs(p.X) < 34);
            w.Path.RemoveAt(0);
            if (w.Window is { } v && (v.X - x) * s < 0) w.Window = null;
            start = new Vector3(x, 0, lane);
        }
        w.P.Position = start;
        var d = w.Path[0] - start;
        w.Yaw = MathF.Atan2(d.X, d.Z);
        w.Active = true;
        w.P.Visible = true;
    }

    private void Walk(Walker w, float dt)
    {
        var p = w.P;
        var at = p.Position;
        if (w.Pause > 0)
        {
            w.Pause -= dt;
            w.Yaw = Mathf.LerpAngle(w.Yaw, 0, 1 - MathF.Exp(-4 * dt));
            p.Rotation = new Vector3(0, w.Yaw, 0);
            p.LookAtPoint = at + new Vector3(MathF.Sin((float)w.Pause * 0.6f) * 0.8f, 1.35f, 1.4f);
            if (w.Pause <= 0) p.LookAtPoint = null;
            return;
        }
        if (w.Path.Count == 0) { w.Active = false; p.Visible = false; w.Away = 4 + _rng.Randf() * 20; return; }
        var to = w.Path[0] - at;
        float dist = to.Length();
        if (dist < 0.35f)
        {
            bool stop = w.Window is { } v && v.IsEqualApprox(w.Path[0]);
            w.Path.RemoveAt(0);
            if (stop) { w.Window = null; w.Pause = 5 + _rng.Randf() * 9; p.Play(w.Kind % 3 == 0 ? "idle_neutral_04" : "idle_neutral_02", 1, 0.4f); }
            return;
        }
        var dir = to / dist;
        // Step aside for people and things that are close ahead.
        float push = 0;
        var side = new Vector3(dir.Z, 0, -dir.X);
        void Avoid(Vector3 o, float r)
        {
            var d = o - at;
            float ahead = d.Dot(dir), off = d.Dot(side);
            if (ahead is < -0.1f or > 2.6f || Math.Abs(off) > r + 0.45f) return;
            push += (off > 0 ? -1 : 1) * (1 - Math.Abs(off) / (r + 0.45f)) * (1.2f - ahead * 0.35f);
        }
        foreach (var other in _all) if (other != w && other.Active) Avoid(other.P.Position, 0.35f);
        if (!_g.Demo && _g.P != null && _g.P.Position.Z > 0.3f) Avoid(_g.P.Position, 0.45f);
        foreach (var (x, z, r) in _o.Solids) if (Math.Abs(x - at.X) < 3.5f && Math.Abs(z - at.Z) < 1.6f) Avoid(new Vector3(x, 0, z), r + 0.1f);
        float slow = 1;
        foreach (var van in new[] { _van, _courier.Van })
        {
            if (!van.Visible || Math.Abs(van.Position.X - at.X) > 6 || Math.Abs(van.Position.Z - at.Z) > 3) continue;
            for (int i = -2; i <= 2; i++) Avoid(van.Position + van.Basis.Z * i * 1.2f, 1.25f);
            if (van.Speed > 0.3f && at.DistanceTo(van.Position) < 4.5f) slow = 0.25f;
        }
        if (_courier.Outdoors) Avoid(_courier.At, 0.7f);
        dir = (dir + side * Math.Clamp(push, -0.9f, 0.9f)).Normalized();
        w.Yaw = Mathf.LerpAngle(w.Yaw, MathF.Atan2(dir.X, dir.Z), 1 - MathF.Exp(-4.5f * dt));
        float speed = w.Speed * (_o.Day.Rain > 0.3f && !_o.Day.Snowing ? 1.18f : 1) * slow;
        p.Position = at + new Vector3(MathF.Sin(w.Yaw), 0, MathF.Cos(w.Yaw)) * speed * dt;
        p.Rotation = new Vector3(0, w.Yaw, 0);
        p.Walk(speed > 1.42f ? "walk_fast_01" : w.Clip, speed);
    }

    /// <summary>Gives everybody an umbrella when it rains and takes it away again.</summary>
    private void Dress(Walker w)
    {
        bool wet = _o.Day.Rain > 0.25f && !_o.Day.Snowing && w.Kind % 6 != 5;
        if (w.Wet == wet) return;
        w.Wet = wet;
        if (w.Kind % 5 == 3) return; // hands full
        if (wet)
        {
            w.Umbrella ??= new MeshInstance3D { Mesh = Models.Get("Street/Umbrella" + (w.Kind % 3 + 1)), Layers = 1 | Outside.StreetLayer };
            if (w.Umbrella.GetParent() == null) w.P.AddChild(w.Umbrella);
            w.Umbrella.Visible = true;
            w.P.Hanging = w.Umbrella; w.P.HangDrop = 0;
            w.P.Arms("umbrella_idle_01", "right");
        }
        else { if (w.Umbrella != null) w.Umbrella.Visible = false; w.P.Hanging = null; w.P.Arms(null); }
    }

    // ---- delivery van

    private const float VanStop = -1.2f;
    private Van _van = null!;
    private Courier _courier = null!;
    public Courier Post => _courier;
    private float _vanWait;
    private bool _unload;
    private readonly List<(int Carton, float Wait)> _toThrow = [];
    /// <summary>True while the courier is in the doorway.</summary>
    public bool AtDoor => _courier.AtDoor;

    /// <summary>Minutes until the next van of a supplier is due today, or a large number.</summary>
    public float Due()
    {
        var s = _g.W.S;
        float now = s.Clock / 10f, best = 999;
        foreach (var o in s.Orders) if (!o.Arrived && o.DueDay == s.Day && o.DueMinute > now) best = Math.Min(best, o.DueMinute - now);
        return best;
    }

    /// <summary>Everybody a van or the courier has to wait for.</summary>
    private List<Vector3> Around()
    {
        var list = new List<Vector3>();
        if (!_g.Demo && _g.P != null) list.Add(_g.P.Position);
        foreach (var w in _all) if (w.Active) list.Add(w.P.Position);
        foreach (var c in _g.W.S.Customers) list.Add(new Vector3(c.X, 0, c.Z));
        foreach (var s in _g.W.S.Staff) if (s.Working) list.Add(new Vector3(s.X, 0, s.Z));
        return list;
    }

    private void DriveVan(float dt, List<Vector3> people)
    {
        if (!_van.Visible)
        {
            if (_g.W.S.Phase is Phase.Open or Phase.Closing && Due() is var due && due < _van.Needs && due > 0.5f) { _van.Come(); _unload = true; _vanWait = 0; }
            else return;
        }
        if (_van.Standing)
        {
            if (_unload && Due() > 25) { _unload = false; _vanWait = 4.5f; }
            else if (_toThrow.Count == 0 && !_unload && (_vanWait -= dt) <= 0) _van.Stay = false;
        }
        if (_courier.Outdoors) people = [.. people, _courier.At];
        _van.Drive(dt, people, _courier.Van);
    }

    /// <summary>Cartons leave the van one after another and land in front of the shop.</summary>
    private void Unload(float dt)
    {
        for (int i = _toThrow.Count - 1; i >= 0; i--)
        {
            var (id, wait) = _toThrow[i];
            if (wait > dt) { _toThrow[i] = (id, wait - dt); continue; }
            _toThrow.RemoveAt(i);
            FurnitureView.Hidden.Remove(id);
            _g.View.FlyCarton(id, new Transform3D(Basis.Identity, _van.Position + new Vector3(-0.6f, 1.05f, -1.0f)), 0.55f, 0.45f);
            App.I.Sound.Play("carton-put", _van.Position, -3);
        }
    }

    public void Happened(SimEvent e)
    {
        if (e.Kind == "courier") _courier.Sent(e.Text.Raw);
        if (e.Kind != "delivery" || !_van.Visible || !_van.Stay || _van.ToStop > 9) return;
        // The simulation has already put the cartons down; the picture catches up.
        var list = _g.W.S.Cartons.Where(k => k.Rack == 0 && k.Holder == 0 && k.Z > 0).OrderByDescending(k => k.Id).Take(e.B).OrderBy(k => k.Y).ThenBy(k => k.Id).ToList();
        float each = Math.Min(0.30f, 6f / Math.Max(1, list.Count)), wait = Math.Max(0, _van.ToStop / 4f) + 0.5f;
        foreach (var k in list) { FurnitureView.Hidden.Add(k.Id); _toThrow.Add((k.Id, wait)); wait += each; }
        _g.View.Touch();
        _unload = false;
        _vanWait = 3.5f;
    }

    // ---- every frame

    public void Frame(double delta)
    {
        float dt = Math.Min((float)delta, 0.1f);
        int want = Busy(), out_ = _all.Count(w => w.Active);
        if (_first) { _first = false; foreach (var w in _all.Take(want)) Route(w, true); }
        foreach (var w in _all) w.Away -= dt;
        if ((_next -= dt) < 0) { _next = 1.5 + _rng.Randf() * 3; if (out_ < want && (_all.Find(w => !w.Active && w.Away <= 0 && !Inside(w)) ?? _all.Find(w => !w.Active && w.Away <= 0)) is { } free) Route(free, false); }
        var eye = GetViewport().GetCamera3D()?.GlobalPosition ?? new Vector3(0, 1.6f, 0);
        foreach (var w in _all)
        {
            if (!w.Active) continue;
            Dress(w);
            Walk(w, dt);
            float d = w.P.Position.DistanceSquaredTo(eye);
            w.P.Every = d > 700 ? 4 : d > 220 ? 2 : 1;
        }
        bool sit = _o.Day.Rain < 0.1f && _o.Day.Hour is > 8.4f and < 21.5f;
        foreach (var p in _guests) { if (p.Visible != sit) p.Visible = sit; p.Every = 2; }
        var people = Around();
        DriveVan(dt, people);
        _courier.Frame(dt, people, _van);
        Unload(dt);
    }

    /// <summary>Round obstacles that move: the vans and the courier.</summary>
    public IEnumerable<(float X, float Z, float R)> Moving()
    {
        foreach (var van in new[] { _van, _courier.Van })
            if (van.Visible) for (int i = -2; i <= 2; i++) { var p = van.Position + van.Basis.Z * (i * 0.95f); yield return (p.X, p.Z, 1.0f); }
        if (_courier.Outdoors) { yield return (_courier.At.X, _courier.At.Z, 0.42f); yield return (_courier.Feet.X, _courier.Feet.Z, 0.25f); }
    }
}
