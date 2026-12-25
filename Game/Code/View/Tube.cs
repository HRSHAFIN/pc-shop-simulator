using Godot;

namespace PCShop.View;

/// <summary>Cables and hoses: smooth round tubes through a few points.</summary>
public static class Tube
{
    /// <summary>One mesh for a bundle of wires.</summary>
    public static ArrayMesh Make(IEnumerable<Vector3[]> lines, float radius, Material m, int sides = 7, int per = 7)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var ix = new List<int>();
        foreach (var line in lines) Add(v, n, ix, Smooth(line, per), radius, sides);
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex] = v.ToArray(); a[(int)Mesh.ArrayType.Normal] = n.ToArray(); a[(int)Mesh.ArrayType.Index] = ix.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
        mesh.SurfaceSetMaterial(0, m);
        return mesh;
    }

    /// <summary>A curve through all points (Catmull-Rom).</summary>
    public static List<Vector3> Smooth(Vector3[] p, int per)
    {
        var r = new List<Vector3>();
        for (int i = 0; i + 1 < p.Length; i++)
        {
            Vector3 a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)];
            for (int k = 0; k < per; k++)
            {
                float t = k / (float)per, t2 = t * t, t3 = t2 * t;
                r.Add(0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3));
            }
        }
        r.Add(p[^1]);
        return r;
    }

    private static void Add(List<Vector3> v, List<Vector3> n, List<int> ix, List<Vector3> p, float r, int sides)
    {
        int first = v.Count;
        var way = (p[1] - p[0]).Normalized();
        var up = Math.Abs(way.Y) < 0.9f ? Vector3.Up : Vector3.Right;
        var side = way.Cross(up).Normalized();
        for (int i = 0; i < p.Count; i++)
        {
            var next = (p[Math.Min(p.Count - 1, i + 1)] - p[Math.Max(0, i - 1)]).Normalized();
            // Carries the frame along the curve without twisting.
            side = (side - next * side.Dot(next)).Normalized();
            var other = next.Cross(side);
            for (int k = 0; k < sides; k++)
            {
                float a = k * Mathf.Tau / sides;
                var d = side * MathF.Cos(a) + other * MathF.Sin(a);
                v.Add(p[i] + d * r); n.Add(d);
            }
            if (i == 0) continue;
            int b0 = first + (i - 1) * sides, b1 = first + i * sides;
            for (int k = 0; k < sides; k++) { int j = (k + 1) % sides; ix.AddRange([b0 + k, b1 + j, b0 + j, b0 + k, b1 + k, b1 + j]); } // clockwise from outside
        }
    }
}
