using Godot;
using PCShop.Sim;
using PCShop.View;

namespace PCShop.Play;

/// <summary>Shows the other players as people who walk, look around and carry things.</summary>
public partial class FriendsView(Game g) : Node3D
{
    private sealed class Shown { public Crowd.Body Body = null!; public Friend F = null!; public float Speed; }
    private readonly Dictionary<int, Shown> _all = [];

    public override void _Process(double delta)
    {
        var friends = g.S.Net?.Friends;
        foreach (int gone in _all.Keys.Where(k => friends == null || !friends.ContainsKey(k)).ToList()) { _all[gone].Body.P.QueueFree(); _all.Remove(gone); }
        if (friends == null) return;
        float dt = (float)delta;
        foreach (var f in friends.Values)
        {
            if (!_all.TryGetValue(f.Actor, out var s))
            {
                // The same friend always looks the same, and no two friends look alike.
                int look = (f.Name.Aggregate(7, (h, c) => h * 31 + c) & 0x7fffff) * 8 + f.Actor * 2 + (f.Name.Length & 1);
                s = _all[f.Actor] = new Shown { F = f, Body = new Crowd.Body { Id = -f.Actor, P = Person.Create(look % 2 == 0, look / 2, (ulong)look) } };
                AddChild(s.Body.P);
                s.Body.P.Position = f.At;
            }
            s.F = f;
            var p = s.Body.P;
            var before = p.Position;
            p.Position = before.DistanceSquaredTo(f.At) > 16 ? f.At : before.Lerp(f.At, 1 - MathF.Exp(-11 * dt));
            s.Speed = Mathf.Lerp(s.Speed, (p.Position - before).Length() / Math.Max(dt, 0.001f), 1 - MathF.Exp(-8 * dt));
            p.Rotation = new Vector3(0, Mathf.LerpAngle(p.Rotation.Y, f.Yaw + Mathf.Pi, 1 - MathF.Exp(-10 * dt)), 0);
            p.LookAtPoint = p.Position + new Vector3(0, p.Eye, 0) + new Basis(Vector3.Up, f.Yaw) * new Basis(Vector3.Right, f.Pitch) * Vector3.Forward * 3;
            g.View.Crowd.CarryCarton(s.Body, g.W.HandOf(f.Actor));
            if (s.Speed > 0.3f) p.Walk(s.Speed > 2.9f ? "jog_neutral_01" is var j && p.Has(j) ? j : "walk_fast_01" : s.Speed > 1.9f ? "walk_fast_01" : "walk_neutral_01", s.Speed);
            else p.Play(AtWork(f.At) ? "work_table" : "idle_neutral_02", 1, 0.35f);
            p.Every = p.Position.DistanceSquaredTo(g.P.Position) > 200 ? 2 : 1;
        }
    }

    /// <summary>True when somebody stands where one works at a till, bench or packing table.</summary>
    private bool AtWork(Vector3 at)
    {
        foreach (var f in g.W.S.Furniture)
        {
            if (g.W.Data.F(f.Def).Kind is not ("counter" or "service" or "bench" or "packing")) continue;
            var s = g.W.WorkSpot(f);
            if (Math.Abs(s.X - at.X) < 0.12f && Math.Abs(s.Z - at.Z) < 0.12f) return true;
        }
        return false;
    }

    /// <summary>Where a friend stands, or null when there is nobody with this number.</summary>
    public Transform3D? At(int actor) => _all.TryGetValue(actor, out var s) ? s.Body.P.GlobalTransform : null;

    /// <summary>Names and head positions, for the labels above them.</summary>
    public IEnumerable<(string Name, Vector3 At)> Names() => _all.Values.Select(s => (s.F.Name, s.Body.P.Position + new Vector3(0, s.Body.P.Eye + 0.32f, 0)));
}
