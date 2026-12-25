using Godot;
using PCShop.Sim;

namespace PCShop.Play;

public enum Hit { None, Goods, Rack, Furniture, Carton, Person, Sign, Fuse }

/// <summary>What the player looks at. Id is the furniture, carton or person; Level and X say where on a shelf.</summary>
public readonly record struct Aimed(Hit Kind, float Distance, Vector3 Point, int Id = 0, int Level = 0, float X = 0, bool Tag = false, int Slot = 0);

/// <summary>Finds what is under the crosshair by calculation, from the same data the simulation uses.</summary>
public static class Aim
{
    public static readonly Aabb SignBox = new(new Vector3(2.66f, 1.36f, -0.12f), new Vector3(0.44f, 0.30f, 0.16f));

    public static Aimed Find(World w, Vector3 o, Vector3 d, float reach)
    {
        var best = new Aimed(Hit.None, Math.Min(reach, Wall(w, o, d, reach)), o + d * reach);
        void Take(Aimed a) { if (a.Distance < best.Distance && a.Distance > 0) best = a; }
        foreach (var f in w.S.Furniture)
        {
            var def = w.Data.F(f.Def);
            float dx = f.X - o.X, dz = f.Z - o.Z;
            if (dx * dx + dz * dz > (reach + 1.4f) * (reach + 1.4f) || def.Walkable && !def.Wall) continue;
            // Work in the furniture's own space.
            float a = -f.Rot * Mathf.Pi / 2, c = MathF.Cos(a), s = MathF.Sin(a);
            var lo = new Vector3(c * -dx + s * -dz, o.Y - (def.Wall ? def.MountY : 0), -s * -dx + c * -dz);
            var ld = new Vector3(c * d.X + s * d.Z, d.Y, -s * d.X + c * d.Z);
            if (def.HoldsStock || def.Kind == "rack")
                for (int i = 0; i < def.Levels.Count; i++)
                {
                    var v = def.Levels[i];
                    if (ld.Z * v.Side >= -0.0001f) continue;
                    float t = (v.Side * v.Front - lo.Z) / ld.Z;
                    if (t <= 0 || t > best.Distance) continue;
                    var p = lo + ld * t;
                    if (Math.Abs(p.X) > def.UsableWidth / 2 + 0.05f || p.Y < v.Y - 0.055f || p.Y > v.Y + v.Clear) continue;
                    float x = Math.Clamp(v.Side > 0 ? p.X + def.UsableWidth / 2 : def.UsableWidth / 2 - p.X, 0, def.UsableWidth);
                    if (def.Kind == "rack") Take(new Aimed(Hit.Rack, t, o + d * t, f.Id, i, x, false, i * World.SlotsPerLevel + Math.Clamp((int)(x / def.UsableWidth * World.SlotsPerLevel), 0, World.SlotsPerLevel - 1)));
                    else Take(new Aimed(Hit.Goods, t, o + d * t, f.Id, i, x, p.Y < v.Y + 0.006f));
                }
            if (Box(lo, ld, new Vector3(-def.W / 2, 0, -def.D / 2), new Vector3(def.W / 2, def.H, def.D / 2)) is { } hit && (!def.HoldsStock && def.Kind != "rack" || hit < best.Distance - 0.35f)) Take(new Aimed(Hit.Furniture, hit, o + d * hit, f.Id));
        }
        foreach (var k in w.S.Cartons)
        {
            if (k.Holder != 0 || k.Rack != 0) continue;
            var p = w.Data.P(k.Product).Pack;
            float hx = ((k.Rot & 1) == 0 ? p.W : p.D) / 2, hz = ((k.Rot & 1) == 0 ? p.D : p.W) / 2;
            if (Box(o, d, new Vector3(k.X - hx, k.Y, k.Z - hz), new Vector3(k.X + hx, k.Y + p.H, k.Z + hz)) is { } t) Take(new Aimed(Hit.Carton, t, o + d * t, k.Id));
        }
        foreach (var c in w.S.Customers) if (Body(o, d, c.X, c.Z) is { } t) Take(new Aimed(Hit.Person, t, o + d * t, c.Id));
        foreach (var s in w.S.Staff) if (s.Working && Body(o, d, s.X, s.Z) is { } t) Take(new Aimed(Hit.Person, t, o + d * t, s.Id));
        if (Box(o, d, SignBox.Position, SignBox.End) is { } sign) Take(new Aimed(Hit.Sign, sign, o + d * sign));
        if (w.S.PowerOut && w.Data.Building.FixturesAt(1).FirstOrDefault(f => f.Kind == "fusebox") is { } fuse && Box(o, d, new Vector3(fuse.X - 0.30f, 1.10f, fuse.Z - 0.16f), new Vector3(fuse.X + 0.30f, 1.90f, fuse.Z)) is { } at) Take(new Aimed(Hit.Fuse, Math.Max(0.01f, at - 0.05f), o + d * at));
        return best;
    }

    /// <summary>Distance to an upright box, or null.</summary>
    public static float? Box(Vector3 o, Vector3 d, Vector3 a, Vector3 b)
    {
        float lo = 0, hi = float.MaxValue;
        for (int i = 0; i < 3; i++)
        {
            if (Math.Abs(d[i]) < 1e-6f) { if (o[i] < a[i] || o[i] > b[i]) return null; continue; }
            float t0 = (a[i] - o[i]) / d[i], t1 = (b[i] - o[i]) / d[i];
            if (t0 > t1) (t0, t1) = (t1, t0);
            lo = Math.Max(lo, t0); hi = Math.Min(hi, t1);
            if (lo > hi) return null;
        }
        return lo;
    }

    private static float? Body(Vector3 o, Vector3 d, float x, float z)
    {
        const float r = 0.27f;
        float ox = o.X - x, oz = o.Z - z, a = d.X * d.X + d.Z * d.Z, b = ox * d.X + oz * d.Z, c = ox * ox + oz * oz - r * r, q = b * b - a * c;
        if (a < 1e-6f || q < 0) return null;
        float t = (-b - MathF.Sqrt(q)) / a;
        if (t < 0) return null;
        float y = o.Y + d.Y * t;
        return y is > 0 and < 1.85f ? t : null;
    }

    /// <summary>How far one can see before a wall is in the way.</summary>
    public static float Wall(World w, Vector3 o, Vector3 d, float reach)
    {
        var plan = w.Data.Building;
        for (float t = 0.1f; t < reach; t += 0.08f)
        {
            var p = o + d * t;
            if (p.Z > -0.05f) continue;
            bool open = false;
            foreach (var r in plan.RoomsAt(w.S.Stage)) if (p.X > r.X0 && p.X < r.X1 && p.Z > r.Z0 && p.Z < r.Z1) { open = true; break; }
            if (!open)
                foreach (var a in plan.OpeningsAt(w.S.Stage))
                {
                    float along = a.Axis == "x" ? p.X : p.Z, across = a.Axis == "x" ? p.Z : p.X;
                    if (a.Kind != "window" && Math.Abs(across - a.At) < 0.12f && along > a.A0 && along < a.A1 && p.Y > a.Y0 && p.Y < a.Y1) { open = true; break; }
                }
            if (!open) return t;
        }
        return reach;
    }
}
