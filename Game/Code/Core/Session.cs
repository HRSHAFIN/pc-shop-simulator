using Godot;
using PCShop.Sim;

namespace PCShop;

/// <summary>A running game. All changes go through <see cref="Do"/>, alone or together with friends.</summary>
public sealed class Session(World w)
{
    public World W = w;
    /// <summary>This player's number, 1 to 4.</summary>
    public int Me = 1;
    public Net? Net;
    public bool Paused;
    /// <summary>Extra speed for waiting, only when playing alone.</summary>
    public float Speed = 1;
    /// <summary>How far the picture is between the last two steps, 0 to 1.</summary>
    public float Alpha { get; private set; }
    public event Action<SimEvent>? Happened;
    public event Action? Stepped;
    /// <summary>An action of this player or a friend has been carried out here. For a guest that is a moment after asking for it.</summary>
    public event Action<int>? Applied;
    public World.Bot? Bot;
    public double Played;
    /// <summary>The place among the saves where saving by hand puts this game. Null until it has one.</summary>
    public string? Slot;
    private double _due;

    /// <summary>Tries an action. Returns null when it is done (or on its way to the host), or the reason why not.</summary>
    public Msg? Do(Cmd c)
    {
        if (Net is { IsHost: false } net)
        {
            if (W.Check(Me, c) is { } no) return no;
            net.Send(c);
            return null;
        }
        return Apply(Me, c);
    }

    public Msg? Do(Op op, int a = 0, int b = 0, int c = 0, float x = 0, float z = 0, string s = "", long n = 0) => Do(new Cmd(op, a, b, c, x, z, s, n));

    /// <summary>Runs an action here and, as host, tells everybody.</summary>
    public Msg? Apply(int actor, Cmd c)
    {
        var no = W.Do(actor, c);
        if (no == null) Net?.Record(actor, c);
        Drain();
        if (no == null) Echo(actor);
        return no;
    }

    public void Frame(double delta)
    {
        Played += delta;
        Net?.Poll(this, delta);
        if (Net is { IsHost: false } net) { net.Follow(this, delta); Alpha = net.Alpha; return; }
        if (Paused && Net == null) return;
        const double step = 1.0 / World.TicksPerSecond;
        _due = Math.Min(_due + delta * (Net == null ? Speed : 1), 0.5);
        while (_due >= step)
        {
            _due -= step;
            StepOnce();
        }
        Alpha = (float)(_due / step);
    }

    public void StepOnce()
    {
        Meter.Begin("bot"); Bot?.Step(); Meter.End();
        Meter.Begin("rules"); W.Step(); Meter.End();
        Net?.EndTick(W);
        Meter.Begin("events"); Drain(); Meter.End();
        Moved();
    }

    public void Echo(int actor) => Applied?.Invoke(actor);

    /// <summary>Tells the view that everybody moved one step.</summary>
    public void Moved() => Stepped?.Invoke();

    public void Drain()
    {
        if (W.Events.Count == 0) return;
        var list = W.Events.ToArray();
        W.Events.Clear();
        foreach (var e in list) Happened?.Invoke(e);
    }
}
