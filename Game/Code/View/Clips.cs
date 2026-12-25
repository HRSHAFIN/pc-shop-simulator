using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Godot;

namespace PCShop.View;

/// <summary>One recorded movement.</summary>
public sealed class Clip { public string Name { get; set; } = ""; public int Frames { get; set; } public int At { get; set; } public float Speed { get; set; } public float Hip { get; set; } public float Length => (Frames - 1) / 20f; }

/// <summary>All movements for one sex, decoded on demand. See ArtSource/scripts/clips.py for the file layout.</summary>
public sealed class ClipBank
{
    private sealed class Head { public string[] Bones { get; set; } = []; public List<Clip> Clips { get; set; } = []; }

    private readonly byte[] _data;
    private readonly int _start;
    public readonly string[] Bones;
    public readonly Dictionary<string, Clip> Clips;
    private static readonly ClipBank?[] Loaded = new ClipBank?[2];

    public static ClipBank Of(bool female) => Loaded[female ? 0 : 1] ??= new ClipBank($"res://Assets/People/clips_{(female ? 'f' : 'm')}.bin");

    private ClipBank(string path)
    {
        _data = Godot.FileAccess.GetFileAsBytes(path);
        int n = BitConverter.ToInt32(_data, 0);
        var head = JsonSerializer.Deserialize<Head>(Encoding.UTF8.GetString(_data, 4, n))!;
        _start = 4 + n;
        Bones = head.Bones;
        Clips = head.Clips.ToDictionary(c => c.Name);
    }

    public Clip Get(string name) => Clips.TryGetValue(name, out var c) ? c : Clips["idle_neutral_01"];

    /// <summary>The pose at a moment, blended between recorded frames. Rotations are relative to the parent bone.</summary>
    public void Sample(Clip c, float time, bool loop, Quaternion[] pose, out Vector3 hip)
    {
        float f = time * 20f;
        int last = c.Frames - 1;
        f = loop ? f - MathF.Floor(f / last) * last : Math.Clamp(f, 0, last);
        int a = Math.Min((int)f, last), b = Math.Min(a + 1, last), bones = Bones.Length;
        float t = f - a;
        var all = _data.AsSpan(_start + c.At);
        var q = MemoryMarshal.Cast<byte, short>(all[..(c.Frames * bones * 8)]);
        const float k = 1f / 32767f;
        int ia = a * bones * 4, ib = b * bones * 4;
        for (int i = 0; i < bones; i++, ia += 4, ib += 4)
        {
            float ax = q[ia], ay = q[ia + 1], az = q[ia + 2], aw = q[ia + 3], bx = q[ib], by = q[ib + 1], bz = q[ib + 2], bw = q[ib + 3];
            float s = (ax * bx + ay * by + az * bz + aw * bw < 0 ? -t : t) * k, r = (1 - t) * k;
            float x = ax * r + bx * s, y = ay * r + by * s, z = az * r + bz * s, w = aw * r + bw * s, n = 1f / MathF.Sqrt(x * x + y * y + z * z + w * w);
            pose[i] = new Quaternion(x * n, y * n, z * n, w * n);
        }
        var p = MemoryMarshal.Cast<byte, float>(all.Slice(c.Frames * bones * 8, c.Frames * 12));
        hip = new Vector3(p[a * 3], p[a * 3 + 1], p[a * 3 + 2]).Lerp(new Vector3(p[b * 3], p[b * 3 + 1], p[b * 3 + 2]), t);
    }

    public static void Blend(Quaternion[] a, Quaternion[] b, float t, int[]? only = null)
    {
        int n = only?.Length ?? a.Length;
        for (int j = 0; j < n; j++)
        {
            int i = only != null ? only[j] : j;
            var (p, q) = (a[i], b[i]);
            float s = p.X * q.X + p.Y * q.Y + p.Z * q.Z + p.W * q.W < 0 ? -t : t, r = 1 - t;
            float x = p.X * r + q.X * s, y = p.Y * r + q.Y * s, z = p.Z * r + q.Z * s, w = p.W * r + q.W * s, l = 1f / MathF.Sqrt(x * x + y * y + z * z + w * w);
            a[i] = new Quaternion(x * l, y * l, z * l, w * l);
        }
    }
}
