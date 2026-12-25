namespace PCShop.Sim;

// Walking.
public sealed partial class World
{
    private const float Dt = 1f / TicksPerSecond;

    /// <summary>Sends someone to a place. The street outside the mapped area is reached in a straight line, and the covered ways beside the shop round their corner.</summary>
    private bool Send(Mover m, float x, float z)
    {
        m.Path.Clear();
        m.Stuck = 0;
        float sx = Math.Clamp(m.X, -13.4f, 5.9f), ex = Math.Clamp(x, -13.4f, 5.9f), lane = Nav.StreetZ + (m.Id % 5 - 2) * 0.17f;
        var route = Nav.Path(sx, sx == m.X ? m.Z : lane, ex, ex == x ? z : lane);
        if (route == null) return false;
        if (sx != m.X)
        {
            if (m.Z < 0.5f) { m.Path.Add(m.X); m.Path.Add(lane); }
            m.Path.Add(sx); m.Path.Add(lane);
        }
        m.Path.AddRange(route);
        if (ex != x)
        {
            if (z < 0.5f) { m.Path.Add(x); m.Path.Add(lane); }
            m.Path.Add(x); m.Path.Add(z);
        }
        return true;
    }

    /// <summary>One tick of walking. Returns true on arrival.</summary>
    private bool Walk(Mover m)
    {
        if (m.Path.Count < 2) { m.Moving = false; return true; }
        float dx = m.Path[0] - m.X, dz = m.Path[1] - m.Z, dist = MathF.Sqrt(dx * dx + dz * dz), step = m.Speed * Dt;
        // Give way to someone close ahead; after a while, squeeze past.
        if (dist > 0.01f && m.Stuck < 14)
        {
            float ux = dx / dist, uz = dz / dist;
            if (Ahead(m, ux, uz)) { step *= 0.25f; m.Stuck++; }
            else if (m.Stuck > 0) m.Stuck--;
        }
        else if (m.Stuck > 0 && S.Tick % 3 == 0) m.Stuck--;
        m.Moving = true;
        while (step > 0)
        {
            if (dist <= step)
            {
                m.X = m.Path[0]; m.Z = m.Path[1];
                m.Path.RemoveRange(0, 2);
                if (m.Path.Count < 2) { m.Moving = false; return true; }
                step -= dist;
                dx = m.Path[0] - m.X; dz = m.Path[1] - m.Z; dist = MathF.Sqrt(dx * dx + dz * dz);
                continue;
            }
            m.X += dx / dist * step; m.Z += dz / dist * step;
            Turn(m, dx / dist, dz / dist, 0.35f);
            step = 0;
        }
        return false;
    }

    private static void Turn(Mover m, float dx, float dz, float share)
    {
        float x = m.DirX + (dx - m.DirX) * share, z = m.DirZ + (dz - m.DirZ) * share, n = MathF.Sqrt(x * x + z * z);
        if (n < 0.05f) { m.DirX = dx; m.DirZ = dz; } else { m.DirX = x / n; m.DirZ = z / n; }
    }

    private bool Ahead(Mover m, float ux, float uz)
    {
        bool Near(Mover o)
        {
            if (o == m) return false;
            float x = o.X - m.X, z = o.Z - m.Z, d2 = x * x + z * z;
            if (d2 > 0.42f || d2 < 0.0001f) return false;
            float front = x * ux + z * uz;
            if (front < 0.15f || Math.Abs(x * uz - z * ux) > 0.30f) return false;
            // When two people meet, the one with the lower number goes first.
            return !o.Moving || o.Id < m.Id;
        }
        foreach (var c in S.Customers) if (Near(c)) return true;
        foreach (var s in S.Staff) if (s.Working && Near(s)) return true;
        return false;
    }
}
