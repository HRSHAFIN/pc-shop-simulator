namespace PCShop.Sim;

/// <summary>Finds walking routes on a 25 cm grid covering the shop and the pavement in front of it.</summary>
public sealed class Nav(Building plan)
{
    public const float Cell = 0.25f, OriginX = -14f, OriginZ = -14f, Body = 0.20f;
    public const int W = 82, H = 73;
    /// <summary>The pavement strip people walk along.</summary>
    public const float StreetZ = 2.3f, DoorX = 1.6f;
    /// <summary>The covered ways left and right of the shop, where people come from and go to. They lie outside the grid.</summary>
    public const float WayLeft = -17.02f, WayRight = 11.08f, WayZ = -4.4f;

    private readonly byte[] _block = new byte[W * H]; // 1 wall, 2 furniture
    private readonly byte[] _soft = new byte[W * H]; // extra cost: cartons on the floor. People walk around them when they can.
    private readonly int[] _cost = new int[W * H], _from = new int[W * H], _stamp = new int[W * H];
    private readonly (int F, int N)[] _heap = new (int, int)[W * H * 8];
    private int _run, _heapCount;

    private static float Cx(int i) => OriginX + (i + 0.5f) * Cell;
    private static float Cz(int j) => OriginZ + (j + 0.5f) * Cell;
    private static int Ix(float x) => (int)Math.Floor((x - OriginX) / Cell);
    private static int Iz(float z) => (int)Math.Floor((z - OriginZ) / Cell);

    public bool Inside(float x, float z) { int i = Ix(x), j = Iz(z); return i >= 0 && j >= 0 && i < W && j < H && _block[j * W + i] != 1; }
    public bool Free(float x, float z) { int i = Ix(x), j = Iz(z); return i >= 0 && j >= 0 && i < W && j < H && _block[j * W + i] == 0; }

    /// <summary>The rectangle a piece of furniture covers.</summary>
    public static (float X0, float Z0, float X1, float Z1) Footprint(Furniture f, FurnitureDef d)
    {
        float w = (f.Rot & 1) == 0 ? d.W : d.D, h = (f.Rot & 1) == 0 ? d.D : d.W;
        return (f.X - w / 2, f.Z - h / 2, f.X + w / 2, f.Z + h / 2);
    }

    /// <summary>Turns a point given relative to furniture (right, forward) into shop coordinates.</summary>
    public static (float X, float Z) Local(Furniture f, float right, float front) => (f.Rot & 3) switch
    {
        0 => (f.X + right, f.Z + front), 1 => (f.X + front, f.Z - right), 2 => (f.X - right, f.Z - front), _ => (f.X - front, f.Z + right),
    };

    public static (float X, float Z) Facing(Furniture f, int side = 1) => (f.Rot & 3) switch { 0 => (0, side), 1 => (side, 0), 2 => (0, -side), _ => (-side, 0) };

    public void Rebuild(ShopState s, GameData data) => Rebuild(s, data, null);

    /// <summary>Rebuilds the map. A trial piece can be added to test a layout before allowing it.</summary>
    public void Rebuild(ShopState s, GameData data, Furniture? trial, int without = 0)
    {
        for (int j = 0; j < H; j++)
            for (int i = 0; i < W; i++) _block[j * W + i] = (byte)(Walkable(Cx(i), Cz(j), s.Stage) ? 0 : 1);
        foreach (var f in s.Furniture) if (f.Id != without) Stamp(f, data);
        if (trial != null) Stamp(trial, data);
    }

    /// <summary>Marks cartons that stand in the way.</summary>
    public void MarkCartons(ShopState s, GameData data)
    {
        Array.Clear(_soft);
        foreach (var k in s.Cartons)
        {
            if (k.Holder != 0 || k.Rack != 0 || k.Y > 0) continue;
            var p = data.P(k.Product).Pack;
            float hx = ((k.Rot & 1) == 0 ? p.W : p.D) / 2 + Body, hz = ((k.Rot & 1) == 0 ? p.D : p.W) / 2 + Body;
            for (int j = Math.Max(0, Iz(k.Z - hz)); j <= Math.Min(H - 1, Iz(k.Z + hz)); j++)
                for (int i = Math.Max(0, Ix(k.X - hx)); i <= Math.Min(W - 1, Ix(k.X + hx)); i++)
                    if (Math.Abs(Cx(i) - k.X) < hx && Math.Abs(Cz(j) - k.Z) < hz) _soft[j * W + i] = 80;
        }
    }

    private void Stamp(Furniture f, GameData data)
    {
        var d = data.F(f.Def);
        if (d.Walkable) return;
        var (x0, z0, x1, z1) = Footprint(f, d);
        for (int j = Math.Max(0, Iz(z0 - Body)); j <= Math.Min(H - 1, Iz(z1 + Body)); j++)
            for (int i = Math.Max(0, Ix(x0 - Body)); i <= Math.Min(W - 1, Ix(x1 + Body)); i++)
                if (Cx(i) > x0 - Body && Cx(i) < x1 + Body && Cz(j) > z0 - Body && Cz(j) < z1 + Body && _block[j * W + i] == 0) _block[j * W + i] = 2;
    }

    private bool Walkable(float x, float z, int stage)
    {
        if (z > 0.22f) return z < 3.6f;
        foreach (var r in plan.RoomsAt(stage))
            if (x > r.X0 + Body && x < r.X1 - Body && z > r.Z0 + Body && z < r.Z1 - Body) return true;
        if (x > 0.7f + Body && x < 2.5f - Body && z > -0.3f) return true; // the sliding door
        foreach (var o in plan.OpeningsAt(stage))
        {
            if (o.Kind is not ("doorway" or "wideopening")) continue;
            float along = o.Axis == "x" ? x : z, across = o.Axis == "x" ? z : x;
            if (along > o.A0 + Body && along < o.A1 - Body && Math.Abs(across - o.At) < 0.42f) return true;
        }
        return false;
    }

    private (int I, int J) Nearest(float x, float z)
    {
        int i = Math.Clamp(Ix(x), 0, W - 1), j = Math.Clamp(Iz(z), 0, H - 1);
        if (_block[j * W + i] == 0) return (i, j);
        for (int r = 1; r < 8; r++)
        {
            (int, int) best = (-1, -1);
            float d = float.MaxValue;
            for (int b = Math.Max(0, j - r); b <= Math.Min(H - 1, j + r); b++)
                for (int a = Math.Max(0, i - r); a <= Math.Min(W - 1, i + r); a++)
                {
                    if (_block[b * W + a] != 0) continue;
                    float dd = (Cx(a) - x) * (Cx(a) - x) + (Cz(b) - z) * (Cz(b) - z);
                    if (dd < d) { d = dd; best = (a, b); }
                }
            if (best.Item1 >= 0) return best;
        }
        return (-1, -1);
    }

    private void Push(int f, int n)
    {
        int i = _heapCount++;
        while (i > 0) { int p = (i - 1) / 2; if (_heap[p].F <= f) break; _heap[i] = _heap[p]; i = p; }
        _heap[i] = (f, n);
    }

    private int Pop()
    {
        int n = _heap[0].N;
        var last = _heap[--_heapCount];
        int i = 0;
        while (true)
        {
            int c = 2 * i + 1;
            if (c >= _heapCount) break;
            if (c + 1 < _heapCount && _heap[c + 1].F < _heap[c].F) c++;
            if (_heap[c].F >= last.F) break;
            _heap[i] = _heap[c];
            i = c;
        }
        _heap[i] = last;
        return n;
    }

    /// <summary>Corner points from one place to another, or null when there is no way.</summary>
    public List<float>? Path(float x0, float z0, float x1, float z1)
    {
        var (si, sj) = Nearest(x0, z0);
        var (ti, tj) = Nearest(x1, z1);
        if (si < 0 || ti < 0) return null;
        int start = sj * W + si, goal = tj * W + ti;
        _run++;
        _heapCount = 0;
        _cost[start] = 0; _from[start] = -1; _stamp[start] = _run;
        Push(0, start);
        bool found = false;
        while (_heapCount > 0)
        {
            int n = Pop();
            if (n == goal) { found = true; break; }
            int i = n % W, j = n / W, g = _cost[n];
            for (int b = -1; b <= 1; b++)
                for (int a = -1; a <= 1; a++)
                {
                    if (a == 0 && b == 0) continue;
                    int ni = i + a, nj = j + b;
                    if (ni < 0 || nj < 0 || ni >= W || nj >= H || _block[nj * W + ni] != 0) continue;
                    if (a != 0 && b != 0 && (_block[j * W + ni] != 0 || _block[nj * W + i] != 0)) continue;
                    int m = nj * W + ni, cost = g + (a != 0 && b != 0 ? 14 : 10) + Tight(ni, nj) + _soft[m];
                    if (_stamp[m] == _run && _cost[m] <= cost) continue;
                    _stamp[m] = _run; _cost[m] = cost; _from[m] = n;
                    int dx = Math.Abs(ni - ti), dz = Math.Abs(nj - tj);
                    Push(cost + 10 * Math.Max(dx, dz) + 4 * Math.Min(dx, dz), m);
                }
        }
        if (!found) return null;
        var cells = new List<int>();
        for (int n = goal; n != -1; n = _from[n]) cells.Add(n);
        cells.Reverse();
        // Keep only the corners that are needed to walk in straight lines.
        var path = new List<float>();
        float cx = x0, cz = z0;
        int k = 0;
        while (k < cells.Count - 1)
        {
            int far = k + 1;
            for (int t = Math.Min(cells.Count - 1, k + 40); t > k + 1; t--)
                if (Clear(cx, cz, Cx(cells[t] % W), Cz(cells[t] / W))) { far = t; break; }
            k = far;
            cx = Cx(cells[k] % W); cz = Cz(cells[k] / W);
            path.Add(cx); path.Add(cz);
        }
        if (Free(x1, z1)) { if (path.Count >= 2) { path[^2] = x1; path[^1] = z1; } else { path.Add(x1); path.Add(z1); } }
        return path;
    }

    /// <summary>Walking close to furniture costs a little more, so people keep to the middle of an aisle.</summary>
    private int Tight(int i, int j)
    {
        int n = 0;
        if (i > 0 && _block[j * W + i - 1] != 0) n += 3;
        if (i < W - 1 && _block[j * W + i + 1] != 0) n += 3;
        if (j > 0 && _block[(j - 1) * W + i] != 0) n += 3;
        if (j < H - 1 && _block[(j + 1) * W + i] != 0) n += 3;
        return n;
    }

    private bool Clear(float x0, float z0, float x1, float z1)
    {
        float dx = x1 - x0, dz = z1 - z0;
        int n = (int)(MathF.Sqrt(dx * dx + dz * dz) / 0.08f) + 1;
        for (int i = 1; i <= n; i++)
        {
            float x = x0 + dx * i / n, z = z0 + dz * i / n;
            if (!Free(x, z) || _soft[Iz(z) * W + Ix(x)] != 0) return false;
        }
        return true;
    }

    public bool CanReach(float x, float z)
    {
        var (i, j) = Nearest(x, z);
        if (i < 0 || Math.Abs(Cx(i) - x) > 0.45f || Math.Abs(Cz(j) - z) > 0.45f) return false;
        return Path(DoorX, 1.2f, x, z) != null;
    }
}
