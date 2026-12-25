using System.Diagnostics;

namespace PCShop;

/// <summary>Shows where the time of slow frames goes. For development only: the calls are left out of the finished game.</summary>
public static class Meter
{
    private static readonly List<(string Part, long Start, long Bytes)> Open = [];
    private static readonly Dictionary<string, long> Bytes = [];
    private static readonly Dictionary<string, long> Now = [];
    private static readonly Dictionary<string, (double Sum, double Max, int Count)> All = [];
    private static readonly List<string> Slow = [];
    private static bool _on;
    private static double _limit;
    private static int _frames;
    private static long _total;
    private static (int A, int B, int C, TimeSpan Pause) _gc;

    private static (int, int, int, TimeSpan) Gc() => (GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2), GC.GetTotalPauseDuration());

    /// <summary>Starts measuring; frames that take longer than the limit in milliseconds are written down.</summary>
    public static void Record(double limit) { _on = true; _limit = limit; _frames = 0; All.Clear(); Bytes.Clear(); Slow.Clear(); Now.Clear(); _gc = Gc(); }

    [Conditional("DEBUG")] public static void Begin(string part) { if (_on) Open.Add((part, Stopwatch.GetTimestamp(), GC.GetAllocatedBytesForCurrentThread())); }

    [Conditional("DEBUG")]
    public static void End()
    {
        if (!_on || Open.Count == 0) return;
        var (part, start, bytes) = Open[^1];
        Bytes[part] = Bytes.GetValueOrDefault(part) + GC.GetAllocatedBytesForCurrentThread() - bytes;
        Open.RemoveAt(Open.Count - 1);
        long took = Stopwatch.GetTimestamp() - start;
        Now[part] = Now.GetValueOrDefault(part) + took;
        if (Open.Count == 0) _total += took;
    }

    /// <summary>Call once at the start of every frame.</summary>
    [Conditional("DEBUG")]
    public static void Frame()
    {
        if (!_on) return;
        Open.Clear();
        _frames++;
        double k = 1000.0 / Stopwatch.Frequency, all = _total * k;
        var gc = Gc();
        if (all > _limit && Slow.Count < 60) Slow.Add($"{all:0.0} ms: " + string.Join(", ", Now.Where(p => p.Key != "game" && p.Value * k > 0.3).OrderByDescending(p => p.Value).Select(p => $"{p.Key} {p.Value * k:0.0}")) + (gc.Item4 > _gc.Pause ? $" | cleaning up {(gc.Item4 - _gc.Pause).TotalMilliseconds:0.0} ({gc.Item1 - _gc.A}/{gc.Item2 - _gc.B}/{gc.Item3 - _gc.C}), {Memory()}" : ""));
        _gc = gc;
        foreach (var (part, t) in Now) { var a = All.GetValueOrDefault(part); All[part] = (a.Sum + t * k, Math.Max(a.Max, t * k), a.Count + 1); }
        Now.Clear();
        _total = 0;
    }

    private static string Memory()
    {
        var m = GC.GetGCMemoryInfo(GCKind.Any);
        return $"kept {m.PromotedBytes / 1e6:0.0} MB of {m.HeapSizeBytes / 1e6:0.0} MB, waiting for a finalizer {m.FinalizationPendingCount}, pinned {m.PinnedObjectsCount}";
    }

    public static string Report()
    {
        _on = false;
        return $"{_frames} frames\n" + string.Join("\n", All.OrderByDescending(p => p.Value.Sum).Select(p => $"  {p.Key,-16} mean {p.Value.Sum / Math.Max(1, _frames):0.00} ms, worst {p.Value.Max:0.0}, {Bytes.GetValueOrDefault(p.Key) / Math.Max(1, _frames)} bytes a frame")) + "\nslow frames:\n  " + string.Join("\n  ", Slow);
    }
}
