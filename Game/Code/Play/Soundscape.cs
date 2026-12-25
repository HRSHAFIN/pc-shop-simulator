using Godot;
using PCShop.Sim;

namespace PCShop.Play;

/// <summary>Background noise and music: what one hears depends on the place, the hour, the weather and how busy the shop is.</summary>
public sealed class Soundscape(Game g)
{
    private static readonly string[] Day = ["music-day1", "music-day2", "music-day3"];
    private readonly Dictionary<int, AudioStreamPlayer3D> _fans = [];
    private readonly RandomNumberGenerator _rng = new();
    private double _rest = 3, _look;
    private string _mood = "", _before = "";

    public void Frame(double delta)
    {
        Noise();
        if (!g.Demo) Tunes(delta);
        if ((_look -= delta) < 0) { _look = 0.25; Fans(); }
    }

    /// <summary>The street comes through the glass dull and quiet, and clearer while the door is open.</summary>
    private void Noise()
    {
        var sound = App.I.Sound; var sky = g.Outside.Day; float all = Mathf.DbToLinear(-sound.Hush);
        var ear = g.Demo ? g.Camera.GlobalPosition : g.P.Position;
        float outside = Mathf.SmoothStep(-0.8f, 0.9f, ear.Z), far = new Vector2(ear.X - Nav.DoorX, ear.Z).Length();
        float door = g.Outside.DoorOpen * Mathf.Clamp(1.25f - far * 0.13f, 0, 1), deep = Mathf.Clamp(1 + ear.Z * 0.075f, 0.28f, 1);
        float street = Mathf.Lerp((0.30f + 0.34f * door) * deep, 1, outside), dry = 1 - sky.Rain * (sky.Snowing ? 0.5f : 0.7f);
        sound.Loop("street", all * street * (1 - 0.9f * sky.Dark) * dry);
        sound.Loop("night", all * street * sky.Dark * dry);
        sound.Loop("rain", sky.Snowing ? 0 : all * sky.Rain * street);
        // Without power there is no air conditioning, no fridge and no transformer: it gets very quiet.
        sound.Loop("room", all * (1 - outside) * 0.9f * Mathf.Lerp(0.08f, 1, View.Mains.Level));
        int people = 0;
        foreach (var c in g.W.S.Customers) if (c.Z < 0) people++;
        sound.Loop("crowd", people < 3 ? 0 : all * Math.Min(1, (people - 1) / 13f) * Mathf.Lerp(ear.Z < -8.6f ? 0.30f : 1, 0.12f, outside));
        sound.Muffle(Mathf.Lerp(Mathf.Lerp(900, 4200, door), 18000, outside));
    }

    /// <summary>One piece after another with a pause in between; others in the evening and after closing time.</summary>
    private void Tunes(double delta)
    {
        var sound = App.I.Sound; var s = g.W.S;
        if (s.PowerOut) { if (sound.Tune != "") sound.Cut(); _rest = 5; return; }
        string mood = g.W.Evening ? "party" : s.Phase == Phase.Open ? s.Clock >= 18 * 600 ? "evening" : "day" : s.Phase == Phase.Closing ? "evening" : s.Phase == Phase.Morning ? "morning" : "quiet";
        if (mood != _mood)
        {
            bool fits = (_mood, mood) is ("day", "evening") or ("morning", "day"); // a piece of the day may play to its end
            _mood = mood;
            if (!fits && sound.Tune != "") { sound.Music(""); _rest = 3; }
            if (mood == "party") _rest = 0.5;
        }
        if (sound.Tune != "" && !sound.MusicOver) return;
        if (sound.Tune != "") { sound.Music(""); _rest = mood == "party" ? 2 : 14 + _rng.Randf() * 26; }
        if ((_rest -= delta) > 0) return;
        string next = mood switch { "party" => "music-party", "evening" => "music-evening", "quiet" => "music-night", _ => Day[_rng.RandiRange(0, Day.Length - 1)] };
        if (next == _before && mood is "day" or "morning") next = Day[(Array.IndexOf(Day, next) + 1) % Day.Length];
        _before = next;
        sound.Music(next);
    }

    /// <summary>PCs that run on a workbench can be heard.</summary>
    private void Fans()
    {
        foreach (var pc in g.W.S.Pcs)
        {
            bool on = pc.On && pc.Bench != 0;
            if (!_fans.TryGetValue(pc.Id, out var p))
            {
                if (!on || g.W.FurnitureById(pc.Bench) is not { } f || App.I.Sound.Attach("pcfan", g, new Vector3(f.X, 1.1f, f.Z)) is not { } made) continue;
                _fans[pc.Id] = p = made;
            }
            if (on && !p.Playing) p.Play(); else if (!on && p.Playing) p.Stop();
        }
        foreach (int gone in _fans.Keys.Where(k => g.W.PcById(k) == null).ToList()) { _fans[gone].QueueFree(); _fans.Remove(gone); }
    }
}
