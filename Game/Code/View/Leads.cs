using Godot;

namespace PCShop.View;

/// <summary>The workbench's own screen, keyboard and power leads. They wait behind the PC, and run round its back into the right sockets when it is connected.</summary>
public partial class Leads : Node3D
{
    private sealed class Lead
    {
        public string Plug = "", Cover = "";
        public float Thick, Tail, Delay, Done, Rest, Roll;
        public List<Vector3> Line = [];
        public float[] Far = [];
        public MeshInstance3D Cable = null!, End = null!;
    }

    private readonly Lead[] _all =
    [
        new() { Plug = "PlugPower", Cover = "Rubber", Thick = 0.0036f, Tail = 0.052f, Delay = 0 }, new() { Plug = "PlugScreen", Cover = "Rubber", Thick = 0.0029f, Tail = 0.042f, Delay = 0.34f }, new() { Plug = "PlugUsb", Cover = "Rubber", Thick = 0.0019f, Tail = 0.031f, Delay = 0.68f },
    ];
    private const float Top = 0.925f, Slow = 0.62f;
    private string _now = "?";
    private bool _in;
    private float _time;
    /// <summary>How long it takes until everything is plugged in.</summary>
    public const float Seconds = 0.68f + Slow;
    public bool Moving { get; private set; }

    public override void _Ready()
    {
        foreach (var l in _all)
        {
            AddChild(l.Cable = new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.On });
            l.End = Models.Spawn(this, "Props/" + l.Plug, Vector3.Zero);
        }
        SetProcess(false);
    }

    /// <summary>Which PC stands there and whether it is connected. The first time everything is where it belongs at once.</summary>
    public void Set(PcLayout? pc, bool card, bool connected)
    {
        string now = pc == null ? "" : $"{pc.W} {pc.H} {pc.D} {pc.CardY} {card}";
        bool first = _now == "?";
        if (now == _now && connected == _in) return;
        // When the PC is taken away the leads slip back on the way they came.
        if (now != _now && (pc != null || first)) Lay(pc, card);
        _now = now;
        if (connected != _in && !first) { _time = 0; Moving = true; SetProcess(true); if (!connected) App.I.Sound.Play("part-take", _all[1].End.GlobalPosition, -3); }
        _in = connected;
        if (first || !Moving) foreach (var l in _all) { l.Done = _in ? 1 : 0; Show(l); }
    }

    /// <summary>The way of every lead, from where it comes from to its socket.</summary>
    private void Lay(PcLayout? pc, bool card)
    {
        float w = pc?.W ?? 0.21f, d = pc?.D ?? 0.42f;
        var at = PcStand.PcAt;
        float back = at.Z - w / 2, left = at.X - d / 2, right = at.X + d / 2, mid = (left + right) / 2;
        // Sockets, seen from the bench: power supply, picture (graphics card before board), and one of the upper USB sockets.
        var power = at + new Vector3(-d / 2, 0.044f, 0.047f);
        var picture = at + (pc == null ? new Vector3(-d / 2, 0.25f, 0) : card ? new Vector3(-d / 2, pc.CardY - 0.004f, pc.Board.Z + 0.026f) : pc.On(-0.0042f, 0.016f, 0.0112f));
        var usb = at + (pc?.On(-0.0042f, 0.0360f, 0.0045f) ?? new Vector3(-d / 2, 0.30f, 0));
        _all[1].Roll = card ? 0 : Mathf.Pi / 2; _all[2].Roll = Mathf.Pi / 2;
        void Way(Lead l, float lane, float rest, Vector3 socket, params Vector3[] start)
        {
            float y = Top + l.Thick, z = back - lane, bow = 0.050f + l.Tail;
            Vector3[] p =
            [
                .. start, new(right + 0.05f, y, z), new(mid, y, z), new(left - 0.02f, y, z + 0.004f), new(left - bow * 0.86f, Mathf.Lerp(y, socket.Y, 0.22f), Mathf.Lerp(z, socket.Z, 0.30f)),
                new(left - bow, Mathf.Lerp(y, socket.Y, 0.80f), Mathf.Lerp(z, socket.Z, 0.82f)), new(socket.X - l.Tail - 0.016f, socket.Y - 0.001f, socket.Z), new(socket.X - l.Tail, socket.Y, socket.Z), socket,
            ];
            l.Line = Tube.Smooth(p, 9);
            l.Far = new float[l.Line.Count];
            for (int i = 1; i < l.Far.Length; i++) l.Far[i] = l.Far[i - 1] + l.Line[i].DistanceTo(l.Line[i - 1]);
            // At rest the plug lies behind the PC, a little way along.
            l.Rest = l.Far[(start.Length) * 9] + rest;
        }
        Way(_all[0], 0.062f, 0.02f, power, new(right + 0.13f, Top - 0.06f, -0.392f), new(right + 0.12f, Top + 0.018f, -0.370f), new(right + 0.10f, Top + 0.006f, -0.300f));
        Way(_all[1], 0.040f, -0.02f, picture, new(0.500f, 1.215f, -0.262f), new(0.488f, 1.140f, -0.330f), new(0.420f, 1.010f, -0.335f), new(0.330f, Top + 0.004f, -0.265f));
        Way(_all[2], 0.024f, -0.05f, usb, new(0.572f, Top + 0.010f, -0.135f), new(0.560f, Top + 0.004f, -0.175f), new(0.470f, Top + 0.002f, -0.215f), new(0.300f, Top + 0.002f, -0.195f));
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        Moving = false;
        foreach (var l in _all)
        {
            float was = l.Done, t = _in ? Math.Clamp((_time - l.Delay) / Slow, 0, 1) : Math.Clamp(1 - _time / 0.4f, 0, was);
            Moving |= _in ? t < 1 : t > 0;
            if (t == was) continue;
            l.Done = t;
            Show(l);
            if (_in && t >= 1) App.I.Sound.Play("plug", l.End.GlobalPosition);
        }
        if (!Moving) SetProcess(false);
    }

    /// <summary>Draws a lead as far as it has come, with its plug at the end.</summary>
    private static void Show(Lead l)
    {
        float t = l.Done * l.Done * (3 - 2 * l.Done), all = l.Far[^1], end = Mathf.Lerp(l.Rest, all, t);
        (Vector3 At, int I) On(float s) { int i = 1; while (i < l.Far.Length - 1 && l.Far[i] < s) i++; float k = (s - l.Far[i - 1]) / Math.Max(1e-5f, l.Far[i] - l.Far[i - 1]); return (l.Line[i - 1].Lerp(l.Line[i], Math.Clamp(k, 0, 1)), i); }
        var tip = On(end).At; var (tail, n) = On(end - l.Tail);
        var points = l.Line.Take(n).Where(p => p.DistanceTo(tail) > 0.004f).Append(tail).ToArray();
        l.Cable.Mesh = Tube.Make([points], l.Thick, Mats.For(l.Cover), 8, 1);
        var x = (tip - tail).Normalized(); var y = (Vector3.Up - x * x.Y).Normalized(); var z = x.Cross(y);
        l.End.Transform = new Transform3D(new Basis(x, y, z) * new Basis(Vector3.Right, l.Roll * t), tip);
    }
}
