using Godot;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>Where every part, plug and screw sits inside a case. Origin: middle of the case's footprint; +X to the front of the PC, +Y up, +Z towards its open side.</summary>
public sealed class PcLayout : MachineLayout
{
    public readonly float W, H, D, Right, Top, Tray;
    /// <summary>Top left corner of the board, on its surface.</summary>
    public readonly Vector3 Board;
    public const float Shroud = 0.0985f;
    private readonly int _style;
    private readonly string _form;
    private readonly bool _big;
    private readonly ProductDef? _boardDef;

    public PcLayout(ProductDef box, ProductDef? board)
    {
        var size = box.Look.GetProperty("Size");
        W = size[0].GetInt32() / 1000f; H = size[1].GetInt32() / 1000f; D = size[2].GetInt32() / 1000f;
        _style = box.Look.GetProperty("Style").GetInt32();
        _big = box.Spec.Forms.Contains("ATX");
        _boardDef = board;
        _form = board?.Spec.Form ?? (_big ? "ATX" : "mATX");
        Top = H - 0.045f; Tray = -(W / 2 - 0.025f); Right = -D / 2 + 0.012f + 0.244f;
        Board = new Vector3(-D / 2 + 0.012f, Top, -(W / 2 - 0.032f));
    }

    private bool Itx => _form == "ITX";
    /// <summary>A point on the board: to the right, down, and out towards the builder.</summary>
    public Vector3 On(float right, float down, float up = 0) => Board + new Vector3(right, -down, up);
    public Vector2 BoardSize => _form switch { "ATX" => new(0.244f, 0.305f), "ITX" => new(0.170f, 0.170f), _ => new(0.244f, 0.244f) };
    public Vector3 Cpu => Itx ? On(0.080f, 0.072f) : On(0.118f, 0.083f);
    public float CardY => Top - (Itx ? 0.158f : 0.180f);
    public override Vector3 Room => new(D, H, W);
    public override Vector3 Paste => Cpu + new Vector3(0.0004f, -0.0006f, 0.0066f);
    public override Vector3? Button => new Vector3(D / 2 - 0.030f, H + 0.004f, W / 2 - 0.030f);

    /// <summary>The middle of the upper face of a radiator.</summary>
    public Vector3 Radiator => new(-0.010f, H - 0.0030f, W / 2 - 0.066f);

    // ---- places of the parts

    /// <summary>Models that make up one part, at their places. Others holds the parts of the same PC, because drives and fans take the first free place.</summary>
    public override List<(string Model, Transform3D At)> Place(string slot, ProductDef p, IReadOnlyList<(string Slot, ProductDef P)> others)
    {
        string id = "Products/" + p.Id;
        switch (slot)
        {
            case "case": return [(id, Transform3D.Identity)];
            case "motherboard": return [(id, T(Board))];
            case "cpu": return [(id, T(Cpu))];
            case "cooler": return p.Spec.RadMm > 0 ? [(id, T(Cpu)), (id + "_rad", T(Radiator))] : [(id, T(Cpu))];
            case "gpu": return [(id, T(new Vector3(-D / 2, CardY, Board.Z)))];
            case "psu": return [(id, T(new Vector3(-D / 2, 0.018f, 0)))];
            case "ramA": case "ramB":
                int[] at = (_boardDef?.Spec.MemSlots ?? 4) < 4 ? [0, 1] : slot == "ramA" ? [1, 3] : [0, 2];
                return [.. at.Select(i => (id, T(On((Itx ? 0.142f : 0.178f) + i * 0.0098f, Itx ? 0.072f : 0.083f))))];
        }
        if (slot.StartsWith("m2")) return [(id, T(M2(slot[2] - 'a')))];
        if (slot.StartsWith("fan"))
        {
            var free = Fans(others.Any(o => o.Slot == "cooler" && o.P.Spec.RadMm > 0)).ToList();
            List<Transform3D> mine = [];
            foreach (var (s, q) in others.Where(o => o.Slot.StartsWith("fan")).Append((Slot: slot, P: p)).DistinctBy(o => o.Slot).OrderBy(o => o.Slot, StringComparer.Ordinal))
            {
                // A pack of three goes to the front as a column, a single fan first to the rear.
                int n = Math.Min(Math.Max(1, q.Spec.Count), free.Count);
                var take = n > 1 && free.Count > n && free[0].Rear ? free.Skip(1).Take(n).ToList() : free.Take(n).ToList();
                foreach (var t in take) free.Remove(t);
                if (s == slot) mine = [.. take.Select(t => t.At)];
            }
            return [.. mine.Select(t => (id, t))];
        }
        var flat = new Basis(Vector3.Right, -Mathf.Pi / 2);
        float mx = (Right + D / 2 - 0.030f) / 2 + 0.004f, bx = D / 2 - 0.100f;
        Transform3D[] plates = [T(new Vector3(mx, Top - 0.075f, Tray)), T(new Vector3(mx, Top - 0.190f, Tray))], bays = [T(new Vector3(bx, 0.0200f, 0.004f)), T(new Vector3(bx, 0.0570f, 0.004f))];
        var ssd = plates.Concat(bays.Select(b => new Transform3D(flat, b.Origin))).ToList();
        var hdd = bays.Concat([new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2), bays[1].Origin + new Vector3(0, 0.05f, 0)), T(bays[1].Origin + new Vector3(-0.12f, 0.05f, 0))]).ToList();
        foreach (var (s, q) in others.Where(o => o.Slot.StartsWith("drive")).Append((Slot: slot, P: p)).DistinctBy(o => o.Slot).OrderBy(o => o.Slot, StringComparer.Ordinal))
        {
            var list = q.Category == "hdd" ? hdd : ssd;
            var t = list[0];
            ssd.RemoveAll(x => x.Origin.DistanceTo(t.Origin) < 0.01f); hdd.RemoveAll(x => x.Origin.DistanceTo(t.Origin) < 0.01f);
            if (s == slot) return [(id, t)];
        }
        return [];
    }

    private Vector3 M2(int i)
    {
        if (Itx) return On(0.085f, 0.134f, i * 0.0075f);
        (float U, float V)[] at = [(0.098f, 0.163f), (0.100f, 0.2045f), (0.100f, 0.2665f), (0.100f, 0.290f)];
        return On(at[Math.Min(i, 3)].U, at[Math.Min(i, 3)].V);
    }

    /// <summary>Places for 12 cm fans: rear, then the front from the top down, then under the lid.</summary>
    private IEnumerable<(Transform3D At, bool Rear)> Fans(bool radiator)
    {
        yield return (T(new Vector3(-D / 2 + 0.0150f, Top - 0.075f, 0.0385f)), true);
        bool open = _style is 1 or 2;
        float x = open ? D / 2 - 0.0192f : D / 2 - 0.0490f, low = open ? 0.034f : Shroud + 0.002f, high = radiator ? H - 0.056f : H - 0.018f;
        for (float y = high - 0.060f; y - 0.060f >= low - 0.004f; y -= 0.1205f) yield return (T(new Vector3(x, y, 0)), false);
        if (radiator) yield break;
        var up = new Basis(Vector3.Back, -Mathf.Pi / 2);
        foreach (float a in new[] { -D / 2 + 0.105f, -D / 2 + 0.228f }) yield return (new Transform3D(up, new Vector3(a, H - 0.0160f, W / 2 - 0.066f)), false);
    }

    // ---- plugs and cables

    private Vector3 Hole(int i) => new(Right + 0.014f, Top - (i == 0 ? 0.060f : i == 1 ? 0.1475f : 0.2375f), Board.Z);
    private Vector3 Floor => new(Right - 0.004f, Shroud, Tray + 0.019f);

    public override Cable? Wire(string id, bool plugged, IReadOnlyList<(string Slot, ProductDef P)> parts)
    {
        var loose = plugged ? Vector3.Zero : new Vector3(0.012f, -0.006f, 0.034f);
        ProductDef? Part(string s) => parts.FirstOrDefault(p => p.Slot == s).P;
        Vector3 behind = new(0, 0, -0.030f), z = Vector3.Back;
        switch (id)
        {
            case "atx":
            {
                var seat = Itx ? On(0.164f, 0.110f, 0.0125f) : On(0.238f, 0.112f, 0.0125f); var end = Hole(1);
                var o = seat + loose;
                return new(id, seat, o, new(0.0100f, 0.0530f, 0.0150f), Fan(11, new(0, 0.048f, 0), a => [o + a + z * 0.012f, o + a * 0.98f + new Vector3(0.008f, 0, 0.024f), end + a * 0.95f + new Vector3(-0.002f, 0, 0.022f), end + a * 0.9f, end + a * 0.9f + behind]), 0.00185f, z);
            }
            case "eps":
            {
                var seat = On(0.030f, 0.007f, 0.0125f); var o = seat + (plugged ? loose : new Vector3(0.010f, 0.012f, 0.032f)); var end = On(0.034f, -0.014f);
                return new(id, seat, o, new(0.0190f, 0.0095f, 0.0140f), Fan(4, new(0.0140f, 0, 0), a => [o + a + z * 0.012f, o + a + new Vector3(0, 0.006f, 0.022f), end + a + new Vector3(0, 0.002f, 0.016f), end + a, end + a + behind]), 0.0018f, z);
            }
            case "front":
            {
                float w = BoardSize.X, h = BoardSize.Y; var seat = On(w - 0.030f, h - 0.006f, 0.0030f); var o = seat + loose; var end = Floor;
                return new(id, seat, o, new(0.0135f, 0.0056f, 0.0130f), Fan(5, new(0.0110f, 0, 0), a => [o + a + z * 0.012f, o + a + new Vector3(0, -0.004f, 0.020f), new Vector3(Mathf.Lerp(o.X, end.X, 0.7f), Mathf.Lerp(o.Y, end.Y, 0.55f), end.Z + 0.010f) + a * 0.7f, end + a * 0.6f, end + a * 0.6f + new Vector3(0, -0.03f, 0)]), 0.0011f, z);
            }
            case "cpufan":
            {
                var seat = On(Itx ? 0.118f : 0.150f, 0.006f, 0.0062f); var o = seat + (plugged ? loose : new Vector3(0.006f, 0.010f, 0.030f));
                var c = Part("cooler"); bool pump = c is { Spec.RadMm: > 0 }; float high = pump ? 0.034f : Math.Min(0.070f, (c?.Spec.HeightMm ?? 80) / 1000f * 0.6f);
                var from = Cpu + (pump ? new Vector3(0.018f, 0.027f, high) : new Vector3(0.0392f, 0.050f, high));
                return new(id, seat, o, new(0.0105f, 0.0050f, 0.0100f), Fan(3, new(0.0050f, 0, 0), a => [o + a + z * 0.008f, o + a + new Vector3(0, 0.003f, 0.016f), (o + from) / 2 + a + new Vector3(0.004f, 0.010f, 0.012f), from + a * 0.5f, from + new Vector3(0, -0.006f, 0)]), 0.0009f, z);
            }
            case "gpu":
            {
                if (Part("gpu") is not { } g) return null;
                float len = g.Spec.LengthMm / 1000f, high = 0.0125f + (g.Look.GetProperty("Fans").GetInt32() == 1 ? 0.112f : g.Spec.Slots == 2 ? 0.118f : 0.130f), thick = 0.0195f * g.Spec.Slots;
                int n = Math.Max(1, g.Spec.Plugs);
                var seat = new Vector3(-D / 2 + len * 0.72f - (n - 1) * 0.011f, CardY - 0.0052f, Board.Z + high);
                var o = seat + (plugged ? loose : new Vector3(0.014f, -0.030f, 0.026f));
                var end = _big ? Hole(2) : Floor; bool up = !_big; float under = CardY - thick - 0.012f;
                return new(id, seat, o, new(0.0205f * n, 0.0105f, 0.0150f), Fan(6 * n, new(0.0205f * n - 0.004f, 0, 0), a =>
                [
                    o + a + z * 0.012f, o + a + new Vector3(0, -0.012f, 0.024f), new Vector3(Mathf.Lerp(o.X, end.X, 0.45f), under + 0.010f, o.Z + 0.012f) + a * 0.8f, new Vector3(end.X, under - 0.006f, Mathf.Lerp(o.Z, end.Z, 0.55f)) + a * 0.45f,
                    end + (up ? a * 0.4f : new Vector3(0, a.X * 0.5f, 0)) + new Vector3(0, up ? 0.012f : 0, 0.012f), end + (up ? a * 0.4f + new Vector3(0, -0.03f, 0) : new Vector3(0, a.X * 0.5f, 0) + behind),
                ]), 0.0017f, z);
            }
        }
        if (id.StartsWith("drive") && Part(id) is { } d && Place(id, d, parts) is [var (_, t), ..])
        {
            bool plate = d.Category != "hdd" && t.Origin.Y > Shroud;
            if (plate)
            {
                var seat = t.Origin + new Vector3(0.010f, -0.0515f, 0.0040f); var o = seat + (plugged ? Vector3.Zero : new Vector3(0.006f, -0.020f, 0.028f)); var end = Hole(_big && t.Origin.Y < Top - 0.15f ? 2 : 1) + new Vector3(0, 0.010f, 0);
                return new(id, seat, o, new(0.0340f, 0.0100f, 0.0062f), Fan(5, new(0.0280f, 0, 0), a => [o + a + new Vector3(0, -0.004f, 0), o + a + new Vector3(0, -0.022f, 0.004f), new Vector3((o.X + end.X) / 2, o.Y - 0.030f, end.Z + 0.022f) + a * 0.5f, end + new Vector3(0, a.X * 0.5f, 0.008f), end + new Vector3(0, a.X * 0.5f, 0) + behind]), 0.0015f, Vector3.Down);
            }
            // Drives in the bay get their cable on the side towards the builder, where it can be reached.
            var near = t.Origin + new Vector3(0.020f, 0.010f, 0.076f); var p = near + (plugged ? Vector3.Zero : new Vector3(0.010f, 0.004f, 0.030f)); var back = new Vector3(t.Origin.X - 0.075f, 0.030f, 0.050f);
            return new(id, near, p, new(0.0360f, 0.0085f, 0.0100f), Fan(5, new(0.0280f, 0, 0), a => [p + a + z * 0.005f, p + a + new Vector3(-0.004f, 0, 0.012f), new Vector3(back.X + 0.02f, p.Y, p.Z) + new Vector3(0, a.X * 0.4f, 0), back + new Vector3(0, a.X * 0.4f, 0), back + new Vector3(-0.02f, a.X * 0.4f, -0.09f)]), 0.0015f, z);
        }
        if (id.StartsWith("fan") && Part(id) is { } f && Place(id, f, parts) is { Count: > 0 } fans)
        {
            var at = fans[0].At.Origin; bool rear = at.X < -D / 2 + 0.03f;
            var seat = rear ? On(0.012f, BoardSize.Y - 0.030f, 0.0062f) : On(BoardSize.X - 0.062f - (id[3] - '1') * 0.013f, BoardSize.Y - 0.006f, 0.0062f);
            var o = seat + loose; var from = at + (rear ? new Vector3(0.010f, -0.052f, -0.050f) : new Vector3(-0.012f, -0.055f, -0.048f));
            return new(id, seat, o, new(0.0105f, 0.0050f, 0.0100f), Fan(3, new(0.0050f, 0, 0), a => rear ? [o + a + z * 0.008f, o + a + new Vector3(-0.002f, 0.010f, 0.014f), new Vector3(o.X - 0.004f, (o.Y + from.Y) / 2, Board.Z + 0.030f) + a, from + a] : [o + a + z * 0.008f, o + a + new Vector3(0, -0.004f, 0.016f), Floor + a + new Vector3(0, 0.014f, 0.010f), new Vector3(from.X - 0.01f, Math.Min(from.Y, Shroud + 0.03f), Tray + 0.012f) + a, from + a]), 0.0009f, z);
        }
        return null;
    }

    /// <summary>Two hoses between pump and radiator.</summary>
    public List<Vector3[]> Hoses(int radMm)
    {
        float end = Radiator.X + (radMm / 120 * 0.120f + 0.034f) / 2 + 0.009f;
        return [.. new[] { 1, -1 }.Select(s => new Vector3[]
        {
            Cpu + new Vector3(0.038f, s * 0.011f, 0.028f), Cpu + new Vector3(0.070f, 0.004f + s * 0.012f, 0.034f), new Vector3(Mathf.Lerp(Cpu.X, end, 0.72f), Cpu.Y + 0.004f + s * 0.012f, Board.Z + 0.062f),
            new Vector3(end + 0.020f - (s > 0 ? 0 : 0.004f), Radiator.Y - 0.085f, Radiator.Z - s * 0.024f), new Vector3(end + 0.018f, Radiator.Y - 0.032f, Radiator.Z - s * 0.022f), new Vector3(end, Radiator.Y - 0.0135f, Radiator.Z - s * 0.022f),
        })];
    }

    public override List<Vector3> Screws(string slot, ProductDef p, IReadOnlyList<(string Slot, ProductDef P)> parts)
    {
        var size = BoardSize;
        switch (slot)
        {
            case "motherboard":
                var holes = new List<Vector3>();
                foreach (var (u, v) in new[] { (0.0065f, 0.0065f), (0.0065f, 0.1635f), (Itx ? 0.1635f : 0.2360f, 0.0065f), (size.X - 0.008f, 0.1635f), (0.0065f, size.Y - 0.0065f), (size.X - 0.008f, size.Y - 0.0065f) })
                    if (v < size.Y && u < size.X && !holes.Exists(h => h.DistanceTo(On(u, v, 0.0012f)) < 0.01f)) holes.Add(On(u, v, 0.0012f));
                return holes;
            case "cooler": float h0 = p.Spec.RadMm > 0 ? 0.0200f : 0.0190f; return [Cpu + new Vector3(-0.039f, 0.039f, h0), Cpu + new Vector3(0.039f, 0.039f, h0), Cpu + new Vector3(0.039f, -0.039f, h0), Cpu + new Vector3(-0.039f, -0.039f, h0)];
            case "gpu": return [new Vector3(-D / 2 + 0.006f, CardY - 0.004f, Board.Z + 0.1205f), new Vector3(-D / 2 + 0.006f, CardY - 0.026f, Board.Z + 0.1205f)];
            case "psu": return [new Vector3(-D / 2 + 0.004f, 0.024f, 0.072f), new Vector3(-D / 2 + 0.004f, 0.098f, 0.072f)];
        }
        if (Place(slot, p, parts) is not [var (_, t), ..]) return [];
        if (slot.StartsWith("m2")) return [t.Origin + new Vector3(0.0405f, 0, 0.0040f)];
        if (slot.StartsWith("fan")) return t.Basis.X.Dot(Vector3.Right) > 0.9f ? [.. new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) }.Select(c => t.Origin + new Vector3(0.0135f, c.Item1 * 0.0525f, c.Item2 * 0.0525f))] : [t.Origin + new Vector3(-0.0525f, -0.0135f, 0.0525f), t.Origin + new Vector3(0.0525f, -0.0135f, 0.0525f)];
        return p.Category == "hdd" ? [t.Origin + new Vector3(-0.045f, 0.012f, 0.0745f), t.Origin + new Vector3(0.045f, 0.012f, 0.0745f)] : [t.Origin + new Vector3(-0.037f, 0.014f, 0.0040f), t.Origin + new Vector3(0.037f, 0.014f, 0.0040f)];
    }
}
