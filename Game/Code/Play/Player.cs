using Godot;
using PCShop.Sim;

namespace PCShop.Play;

/// <summary>First-person walking with collision against walls, furniture, cartons and people.</summary>
public partial class Player : Node3D
{
    public const float Radius = 0.23f, Stand = 1.66f, Low = 1.05f, Reach = 2.7f;
    public Camera3D Camera { get; private set; } = null!;
    public float Yaw, Pitch;
    public bool Frozen;
    public bool Moving { get; private set; }
    public bool Running { get; private set; }
    public float Speed { get; private set; }
    /// <summary>Raised with every footstep.</summary>
    public event Action? Stepped;
    private World _w = null!;
    private Settings _s = null!;
    private Vector3 _velocity;
    private float _eye = Stand, _bob, _bobWeight;
    // A mode such as the till can move the camera somewhere else for a while.
    private Transform3D _held;
    private float _holdFov;
    private float _away;
    private bool _hold;

    public void Setup(World w, Settings s)
    {
        _w = w; _s = s;
        AddChild(Camera = new Camera3D { Near = 0.035f, Far = 260, Fov = s.Fov, TopLevel = true, Current = true });
        Position = new Vector3(1.6f, 0, 1.6f);
        Camera.GlobalTransform = Look();
        AddChild(_torch = new SpotLight3D { TopLevel = true, LightColor = new Color(1f, 0.96f, 0.90f), LightEnergy = 0, SpotRange = 16, SpotAngle = 31, SpotAngleAttenuation = 0.85f, SpotAttenuation = 0.45f, ShadowEnabled = true, ShadowBias = 0.04f, LightSpecular = 0.5f, Visible = false });
    }

    /// <summary>The light of the player's phone. It comes on by itself when the power is out.</summary>
    private SpotLight3D _torch = null!;
    private Quaternion _beam = Quaternion.Identity;

    private void Torch(float dt)
    {
        bool on = View.Mains.Dead && Position.Z < 0.4f;
        _torch.LightEnergy = Mathf.MoveToward(_torch.LightEnergy, on ? 1.7f : 0, dt * (on ? 3 : 6));
        _torch.Visible = _torch.LightEnergy > 0.01f;
        // The hand follows the eyes a little late.
        var eyes = Camera.GlobalBasis.GetRotationQuaternion();
        _beam = _torch.Visible ? _beam.Slerp(eyes, 1 - MathF.Exp(-9 * dt)).Normalized() : eyes;
        if (_torch.Visible) _torch.GlobalTransform = new Transform3D(new Basis(_beam), Camera.GlobalTransform * new Vector3(0.20f, -0.22f, -0.05f));
    }

    public Vector3 Eye => Position + new Vector3(0, _eye, 0);

    /// <summary>A new shop begins on the street: the own name over the door, and straight ahead the way in. Friends stand side by side.</summary>
    public void Arrive(int me) { Position = new Vector3(1.6f + 0.8f * (me - 1), 0, 6.0f); Yaw = 0; Pitch = 0.085f; Camera.GlobalTransform = Look(); }

    /// <summary>Whoever goes on with a saved shop starts behind the door, not in front of it.</summary>
    public void GoInside()
    {
        foreach (var (x, z) in new[] { (1.6f, -1.3f), (0.2f, -1.3f), (3.0f, -1.3f), (-1.4f, -1.3f), (1.6f, -2.4f), (0.2f, -2.4f), (3.0f, -2.4f) })
        {
            var spot = new Vector3(x, 0, z);
            if (Solve(spot).DistanceTo(spot) < 0.04f) { Position = spot; return; }
        }
    }
    public Transform3D Look() => new(new Basis(Vector3.Up, Yaw) * new Basis(Vector3.Right, Pitch), Eye);
    public Vector3 Forward => -Camera.GlobalBasis.Z;

    /// <summary>Moves the camera to a fixed place, such as behind the till. The player's body stays where it is.</summary>
    public void HoldCamera(Vector3 from, Vector3 to, float fov) { _hold = true; _held = new Transform3D(Basis.LookingAt(to - from, Vector3.Up), from); _holdFov = fov; }
    public void MoveHeld(Vector3 from, Vector3 to) => _held = new Transform3D(Basis.LookingAt(to - from, Vector3.Up), from);
    public void ReleaseCamera() => _hold = false;

    public void Turn(Vector2 mouse)
    {
        if (Frozen) return;
        float k = 0.0021f * _s.Sensitivity * Camera.Fov / 62f;
        Yaw = Mathf.Wrap(Yaw - mouse.X * k, -Mathf.Pi, Mathf.Pi);
        Pitch = Math.Clamp(Pitch + (_s.InvertY ? mouse.Y : -mouse.Y) * k, -1.45f, 1.40f);
    }

    /// <summary>Turns by angles, for the stick of a controller.</summary>
    public void TurnBy(float yaw, float pitch)
    {
        if (Frozen) return;
        Yaw = Mathf.Wrap(Yaw + yaw, -Mathf.Pi, Mathf.Pi);
        Pitch = Math.Clamp(Pitch + (_s.InvertY ? -pitch : pitch), -1.45f, 1.40f);
    }

    /// <summary>Turns smoothly towards a point, for example the person the player is talking to.</summary>
    public void Face(Vector3 at, double delta)
    {
        var d = at - Eye;
        float k = 1 - MathF.Exp(-7 * (float)delta);
        Yaw = Mathf.LerpAngle(Yaw, MathF.Atan2(-d.X, -d.Z), k);
        Pitch = Mathf.Lerp(Pitch, MathF.Atan2(d.Y, new Vector2(d.X, d.Z).Length()), k);
    }

    public override void _Process(double delta) { Meter.Begin("player"); Every_(delta); Meter.End(); }

    private void Every_(double delta)
    {
        if (_w == null) return;
        float dt = Math.Min((float)delta, 0.05f);
        var input = Frozen ? Vector2.Zero : Names.Direction();
        bool low = !Frozen && Names.Held("crouch");
        Running = !Frozen && Names.Held("run") && input.Y < 0.3f && !low;
        bool loaded = _w.HandOf(App.I.Session!.Me).Carton != 0;
        float top = low ? 1.1f : Running ? (loaded ? 2.9f : 3.7f) : loaded ? 1.95f : 2.2f;
        var want = new Basis(Vector3.Up, Yaw) * new Vector3(input.X, 0, input.Y) * top;
        _velocity = _velocity.Lerp(want, 1 - MathF.Exp(-(want.LengthSquared() > 0.01f ? 11 : 14) * dt));
        var from = Position;
        if (_velocity.LengthSquared() > 0.0004f) Position = Solve(Position + _velocity * dt);
        Speed = (Position - from).Length() / Math.Max(dt, 0.001f);
        Moving = Speed > 0.35f;
        _eye = Mathf.Lerp(_eye, low ? Low : Stand, 1 - MathF.Exp(-10 * dt));
        // Footsteps and a light sway of the head.
        float before = _bob;
        if (Moving) _bob += dt * (Running ? 2.55f : 1.75f) * Math.Clamp(Speed / top, 0.4f, 1.1f);
        _bobWeight = Mathf.MoveToward(_bobWeight, Moving ? 1 : 0, dt * 5);
        if (MathF.Floor(before) != MathF.Floor(_bob)) Stepped?.Invoke();
        var look = Look();
        if (_s.HeadBob) look = look.TranslatedLocal(new Vector3(MathF.Sin(_bob * Mathf.Pi) * 0.012f, -Math.Abs(MathF.Cos(_bob * Mathf.Pi)) * (Running ? 0.030f : 0.018f), 0) * _bobWeight);
        _away = Mathf.MoveToward(_away, _hold ? 1 : 0, dt * 2.8f);
        float t = _away * _away * (3 - 2 * _away);
        Camera.GlobalTransform = t <= 0 ? look : t >= 1 ? _held : look.InterpolateWith(_held, t);
        float fov = _s.Fov + (Running && Moving ? 3 : 0);
        Camera.Fov = Mathf.Lerp(Camera.Fov, t > 0 ? Mathf.Lerp(fov, _holdFov, t) : fov, 1 - MathF.Exp(-9 * dt));
        Torch(dt);
    }

    // ---- where one can stand

    private static float Clamp(float v, float a, float b) => a > b ? (a + b) / 2 : Math.Clamp(v, a, b);

    /// <summary>Keeps the player inside rooms, doorways and the street, and out of everything solid.</summary>
    public Vector3 Solve(Vector3 p)
    {
        for (int i = 0; i < 3; i++) { p = Inside(p); p = Outside(p); }
        return Inside(p);
    }

    private Vector3 Inside(Vector3 p)
    {
        var best = p;
        float near = float.MaxValue;
        void Try(float x0, float x1, float z0, float z1)
        {
            float x = Clamp(p.X, x0, x1), z = Clamp(p.Z, z0, z1), d = (x - p.X) * (x - p.X) + (z - p.Z) * (z - p.Z);
            if (d < near) { near = d; best = new Vector3(x, 0, z); }
        }
        const float r = Radius;
        var plan = _w.Data.Building;
        int stage = _w.S.Stage;
        foreach (var o in plan.RoomsAt(stage)) Try(o.X0 + r, o.X1 - r, o.Z0 + r, o.Z1 - r);
        foreach (var o in plan.OpeningsAt(stage))
            if (o.Kind is "doorway" or "wideopening")
                if (o.Axis == "x") Try(o.A0 + r, o.A1 - r, o.At - 0.45f, o.At + 0.45f); else Try(o.At - 0.45f, o.At + 0.45f, o.A0 + r, o.A1 - r);
        Try(0.7f + r, 2.5f - r, -0.5f, 0.7f);
        Try(-View.Outside.WalkX, View.Outside.WalkX, 0.32f + r, View.Outside.WalkZ - r);
        return best;
    }

    private Vector3 Outside(Vector3 p)
    {
        void Push(float x0, float z0, float x1, float z1)
        {
            float cx = Math.Clamp(p.X, x0, x1), cz = Math.Clamp(p.Z, z0, z1), dx = p.X - cx, dz = p.Z - cz, d2 = dx * dx + dz * dz;
            if (d2 >= Radius * Radius) return;
            if (d2 > 1e-6f) { float d = MathF.Sqrt(d2), k = (Radius - d) / d; p += new Vector3(dx * k, 0, dz * k); return; }
            // The middle is inside: leave by the shortest way.
            float l = p.X - x0, t = x1 - p.X, u = p.Z - z0, v = z1 - p.Z, m = Math.Min(Math.Min(l, t), Math.Min(u, v));
            if (m == l) p.X = x0 - Radius; else if (m == t) p.X = x1 + Radius; else if (m == u) p.Z = z0 - Radius; else p.Z = z1 + Radius;
        }
        foreach (var f in _w.S.Furniture)
        {
            var d = _w.Data.F(f.Def);
            if (d.Walkable) continue;
            var (x0, z0, x1, z1) = Nav.Footprint(f, d);
            Push(x0, z0, x1, z1);
        }
        foreach (var k in _w.S.Cartons)
        {
            if (k.Holder != 0 || k.Rack != 0 || k.Y > 0) continue;
            var s = _w.Data.P(k.Product).Pack;
            float hx = ((k.Rot & 1) == 0 ? s.W : s.D) / 2, hz = ((k.Rot & 1) == 0 ? s.D : s.W) / 2;
            Push(k.X - hx + 0.03f, k.Z - hz + 0.03f, k.X + hx - 0.03f, k.Z + hz - 0.03f);
        }
        if (p.Z > 0) { foreach (var o in Street) Round(o); if (Traffic != null) foreach (var o in Traffic()) Round(o); }
        void Round((float X, float Z, float R) o) { float dx = p.X - o.X, dz = p.Z - o.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (d < o.R + Radius && d > 0.001f) p += new Vector3(dx, 0, dz) * ((o.R + Radius - d) / d); }
        // People give way a little, so nobody gets stuck.
        foreach (var c in _w.S.Customers) Soft(c.X, c.Z);
        foreach (var s in _w.S.Staff) if (s.Working) Soft(s.X, s.Z);
        void Soft(float x, float z) { float dx = p.X - x, dz = p.Z - z, d = MathF.Sqrt(dx * dx + dz * dz); if (d is < 0.40f and > 0.001f) p += new Vector3(dx, 0, dz) * ((0.40f - d) / d * 0.25f); }
        return p;
    }

    /// <summary>Round obstacles outside: x, z and radius. Filled by the street.</summary>
    public List<(float X, float Z, float R)> Street = [];
    /// <summary>Obstacles that move, such as the delivery van.</summary>
    public Func<IEnumerable<(float X, float Z, float R)>>? Traffic;
}
