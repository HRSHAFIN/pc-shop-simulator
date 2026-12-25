using System.Text.Json;
using Godot;

namespace PCShop;

/// <summary>Plays effects, background noise and music. Which file belongs to which name is listed in Data/sounds.json.</summary>
public partial class Sound : Node
{
    public sealed class Entry { public string[] Files { get; set; } = []; public float Db { get; set; } public float Pitch { get; set; } = 1; public float Spread { get; set; } = 0.05f; public float Reach { get; set; } = 14; public string Bus { get; set; } = "Effects"; }

    private Dictionary<string, Entry> _list = [];
    private readonly Dictionary<string, AudioStream> _streams = [];
    private readonly HashSet<string> _missing = [];
    private readonly RandomNumberGenerator _rng = new();
    private readonly Dictionary<string, (AudioStreamPlayer P, float Want)> _loops = [];
    private AudioStreamPlayer _music = null!, _last = null!;
    private string _tune = "";
    private float _fade = 1;
    /// <summary>Shop windows let only the low sounds of the street through.</summary>
    private readonly AudioEffectLowPassFilter _wall = new() { CutoffHz = 18000, Resonance = 0.4f };
    /// <summary>Set by the running game: where 3D sounds are added.</summary>
    public Node3D? Place;
    /// <summary>How far the noises of the shop step back. In the main menu they belong behind the music.</summary>
    public float Hush;
    /// <summary>Told about every sound that starts, for checking the mix.</summary>
    public Action<string, Vector3?, float>? Heard;
    /// <summary>When and where each sound was started last. The same one twice at the same moment is only louder, not better.</summary>
    private readonly Dictionary<string, (ulong At, Vector3 Where)> _lately = [];

    public override void _Ready()
    {
        foreach (string b in new[] { "Music", "Effects", "Ambience", "Street" })
        {
            AudioServer.AddBus();
            int i = AudioServer.BusCount - 1;
            AudioServer.SetBusName(i, b);
            AudioServer.SetBusSend(i, b == "Street" ? "Ambience" : "Master");
            if (b == "Street") AudioServer.AddBusEffect(i, _wall);
            if (b == "Effects") AudioServer.AddBusEffect(i, new AudioEffectReverb { RoomSize = 0.28f, Damping = 0.65f, Wet = 0.09f, Dry = 1f, Spread = 0.7f, Hipass = 0.15f });
        }
        AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { PreGainDb = 13, CeilingDb = -0.6f, Release = 0.12f });
        AddChild(_music = new AudioStreamPlayer { Bus = "Music" });
        AddChild(_last = new AudioStreamPlayer { Bus = "Music" });
        if (Godot.FileAccess.FileExists("res://Data/sounds.json")) _list = JsonSerializer.Deserialize<Dictionary<string, Entry>>(Godot.FileAccess.GetFileAsString("res://Data/sounds.json"))!;
        UI.Ui.Click = () => Play("click");
    }

    public void Apply(Settings s)
    {
        // Effects stay well above the music and the background. The volume of a bus comes after its effects, so the gain of the whole mix
        // sits in the limiter on the master bus, which catches the peaks; the volume of that bus only turns the result down.
        void Set(string bus, float v, float db) { int i = AudioServer.GetBusIndex(bus); AudioServer.SetBusVolumeDb(i, Mathf.LinearToDb(Math.Max(0.0001f, v * v)) + db); AudioServer.SetBusMute(i, v < 0.005f); }
        Set("Master", s.Master, 0); Set("Music", s.Music, 3); Set("Effects", s.Effects, 5); Set("Ambience", s.Ambience, 4);
    }

    /// <summary>Reads all short sounds, so that the first time one is heard does not hold up the picture.</summary>
    public void Load() { foreach (var e in _list.Values) if (e.Bus != "Music") foreach (string f in e.Files) _streams.TryAdd(f, GD.Load<AudioStream>("res://Assets/Audio/" + f)); }

    private AudioStream? Stream(string name, out Entry e)
    {
        if (!_list.TryGetValue(name, out e!) || e.Files.Length == 0) { if (_missing.Add(name)) GD.PushWarning("No sound called " + name); e = new Entry(); return null; }
        string file = e.Files[_rng.RandiRange(0, e.Files.Length - 1)];
        if (!_streams.TryGetValue(file, out var s)) _streams[file] = s = GD.Load<AudioStream>("res://Assets/Audio/" + file);
        return s;
    }

    /// <summary>Plays a sound once: at a place in the shop, or without a place for the interface.</summary>
    public void Play(string name, Vector3? at = null, float db = 0, float pitch = 1)
    {
        if (Stream(name, out var e) is not { } s) return;
        var spot = at ?? Vector3.Zero; ulong now = Time.GetTicksMsec();
        if (_lately.TryGetValue(name, out var l) && now - l.At < 40 && l.Where.DistanceSquaredTo(spot) < 1) return;
        _lately[name] = (now, spot);
        Heard?.Invoke(name, at, e.Db + db);
        float p = e.Pitch * pitch * (1 + _rng.RandfRange(-e.Spread, e.Spread));
        if (at is { } where && Place != null && IsInstanceValid(Place))
        {
            var n = new AudioStreamPlayer3D { Stream = s, VolumeDb = e.Db + db - Hush, PitchScale = p, Bus = e.Bus, UnitSize = 3.2f, MaxDb = 0, MaxDistance = e.Reach, AttenuationFilterCutoffHz = 9000, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance };
            Place.AddChild(n);
            n.GlobalPosition = where;
            n.Finished += n.QueueFree;
            n.Play();
            return;
        }
        var q = new AudioStreamPlayer { Stream = s, VolumeDb = e.Db + db, PitchScale = p, Bus = e.Bus };
        AddChild(q);
        q.Finished += q.QueueFree;
        q.Play();
    }

    /// <summary>A sound that goes on and on and moves with a thing, or null when there is no such sound.</summary>
    public AudioStreamPlayer3D? Attach(string name, Node3D to, Vector3 at)
    {
        if (Stream(name, out var e) is not { } s) return null;
        var n = new AudioStreamPlayer3D { Stream = s, VolumeDb = e.Db - Hush, PitchScale = e.Pitch, Bus = e.Bus, UnitSize = 4.5f, MaxDb = 0, MaxDistance = e.Reach, AttenuationFilterCutoffHz = 7000, Position = at };
        to.AddChild(n);
        if (s is AudioStreamOggVorbis o) o.Loop = true;
        return n;
    }
    public float Db(string name) => _list.TryGetValue(name, out var e) ? e.Db : 0;

    /// <summary>Sets how loud a background noise should be, 0 to 1. It fades there by itself.</summary>
    public void Loop(string name, float volume)
    {
        if (!_loops.TryGetValue(name, out var l))
        {
            if (volume <= 0 || Stream(name, out var e) is not { } s) return;
            var p = new AudioStreamPlayer { Stream = s, Bus = e.Bus, VolumeDb = -60 };
            AddChild(p);
            if (s is AudioStreamOggVorbis o) o.Loop = true;
            p.Play((float)(_rng.Randf() * s.GetLength() * 0.8));
            l.P = p;
        }
        _loops[name] = (l.P, volume);
    }

    /// <summary>How much of the street comes through: the highest pitch that can still be heard.</summary>
    public void Muffle(float hz) { if (Math.Abs(_wall.CutoffHz - hz) > hz * 0.02f) _wall.CutoffHz = hz; }

    public void Quiet() { foreach (string k in _loops.Keys.ToList()) Loop(k, 0); }

    /// <summary>Changes the music with a soft cross-fade. An empty name fades to silence.</summary>
    public void Music(string name)
    {
        if (_tune == name) return;
        _tune = name;
        (_music, _last) = (_last, _music);
        _fade = 0;
        if (name == "" || Stream(name, out var e) is not { } s) { _music.Stop(); return; }
        _music.Stream = s;
        _music.VolumeDb = -60;
        _music.SetMeta("db", e.Db);
        _music.Play();
    }

    /// <summary>The music breaks off, as when the loudspeakers lose their power.</summary>
    public void Cut() { _tune = ""; _music.Stop(); _last.Stop(); }

    public bool MusicOver => _tune != "" && !_music.Playing;
    public string Tune => _tune;

    public override void _Process(double delta) { Meter.Begin("sound"); Every_(delta); Meter.End(); }

    private void Every_(double delta)
    {
        float dt = (float)delta;
        if (_fade < 1)
        {
            _fade = Math.Min(1, _fade + dt / 2.5f);
            static float Full(AudioStreamPlayer p) => p.HasMeta("db") ? (float)p.GetMeta("db") : 0;
            _music.VolumeDb = Full(_music) + Mathf.LinearToDb(Math.Max(0.001f, _fade));
            _last.VolumeDb = Full(_last) + Mathf.LinearToDb(Math.Max(0.001f, 1 - _fade));
            if (_fade >= 1) _last.Stop();
        }
        foreach (var (name, (p, want)) in _loops)
        {
            float full = _list[name].Db, now = Mathf.DbToLinear(p.VolumeDb - full);
            now = Mathf.MoveToward(now, want, dt * 0.6f);
            p.VolumeDb = full + Mathf.LinearToDb(Math.Max(0.0005f, now));
            if (now <= 0.001f && p.Playing) p.StreamPaused = true; else if (now > 0.001f && p.StreamPaused) p.StreamPaused = false;
        }
    }
}
