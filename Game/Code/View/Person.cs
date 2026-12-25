using System.Text.Json;
using Godot;

namespace PCShop.View;

/// <summary>One animated character. Movement comes from recorded clips; arms, head and face are adjusted on top.</summary>
public partial class Person : Node3D
{
    public sealed class Who { public string Name { get; set; } = ""; public string Look { get; set; } = ""; public float Height { get; set; } public float Hip { get; set; } public float Eye { get; set; } public int Tris { get; set; } }

    private static Who[]? _all;
    public static Who[] All => _all ??= JsonSerializer.Deserialize<Who[]>(Godot.FileAccess.GetFileAsString("res://Data/people.json"))!;
    private static readonly Dictionary<bool, Who[]> Sexes = [];

    /// <summary>The character for a look number, see <see cref="Sim.World.Looks"/>. The courier has a look of their own.</summary>
    public static Who Pick(bool female, int look)
    {
        if (!Sexes.TryGetValue(female, out var list)) Sexes[female] = list = [.. All.Where(w => w.Look.StartsWith(female ? 'f' : 'm') && !w.Name.StartsWith("Delivery"))];
        return list[(look % list.Length + list.Length) % list.Length];
    }
    /// <summary>What someone with this look number wears: 0, 1 or 2.</summary>
    public static int Outfit(bool female, int look) => Math.Abs(look) / Sim.World.Looks(female) % Sim.World.Outfits;
    public static Person Create(bool female, int look, ulong seed) => Create(Pick(female, look), seed, Outfit(female, look));
    public static Who Courier => All.First(w => w.Name.StartsWith("Delivery"));

    public Who Model { get; private set; } = null!;
    public bool Female { get; private set; }
    public Skeleton3D Skeleton { get; private set; } = null!;
    public float Eye => Model.Eye * Scale.Y;
    private ClipBank _bank = null!;
    private int[] _map = [], _parent = [];
    private Vector3[] _rest = [];
    private Quaternion[] _pose = [], _other = [];
    private int[] _arms = [], _right = [], _left = [];
    private int _pelvis, _spine, _head, _neck, _jaw, _lidL, _lidR, _eyeL, _eyeR;
    private Quaternion _jawRest, _lidLRest, _lidRRest, _eyeLRest, _eyeRRest;
    /// <summary>Where the face points, seen from the head bone.</summary>
    private Vector3 _ahead;
    /// <summary>Bones that make an expression: how far they move for a smile and for a frown. In the head's axes: up, forward, to the left.</summary>
    private (int Bone, Vector3 At, Vector3 Smile, Vector3 Frown)[] _mimics = [];
    /// <summary>From -1, annoyed, to 1, happy.</summary>
    public float Mood;
    private float _mood, _shown = 9, _glance;
    private Vector2 _eyes, _aside;
    private Clip _clip = null!, _from = null!;
    private Clip? _upper;
    private float _time, _fromTime, _fade = 1, _fadeLength = 0.3f, _speed = 1, _upperTime, _upperWeight, _upperGoal;
    private bool _loop = true;
    private int[] _upperBones = [];
    private float _blink = 2, _talk;
    private Vector2 _look;
    /// <summary>What to look at, in world space, or null.</summary>
    public Vector3? LookAtPoint;
    public bool Talking;
    /// <summary>Where the hands hold on, relative to this node, or null for free arms.</summary>
    public (Vector3 Left, Vector3 Right)? Hold;
    /// <summary>How far the upper body leans back against something, in radians.</summary>
    public float Lean;
    private float _lean;
    /// <summary>Something that hangs straight down from the right hand, such as a basket.</summary>
    public Node3D? Hanging;
    public float HangDrop;
    private int _handBone = -1;
    private float _hold;
    private (Vector3 Left, Vector3 Right) _held;
    private RandomNumberGenerator _rng = new();
    /// <summary>How often to refresh: 1 every frame, 2 every other frame and so on. Set from the distance to the viewer.</summary>
    public int Every = 1;
    private int _frame;
    private float _saved;

    public static Person Create(Who who, ulong seed, int outfit = 0)
    {
        var p = new Person { Model = who, Female = who.Look.StartsWith('f') };
        p._rng.Seed = seed;
        var root = GD.Load<PackedScene>($"res://Assets/People/{who.Name}.glb").Instantiate<Node3D>();
        p.AddChild(root);
        p.Skeleton = root.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();
        foreach (var m in root.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++) { string mat = m.Mesh.SurfaceGetMaterial(i).ResourceName; m.SetSurfaceOverrideMaterial(i, Mats.For(outfit > 0 && mat.EndsWith("_body") ? $"{mat}@{outfit}" : mat)); }
            m.ExtraCullMargin = 0.5f;
        }
        p._bank = ClipBank.Of(p.Female);
        var s = p.Skeleton;
        p._map = [.. p._bank.Bones.Select(s.FindBone)];
        p._parent = [.. Enumerable.Range(0, s.GetBoneCount()).Select(s.GetBoneParent)];
        p._rest = [.. Enumerable.Range(0, s.GetBoneCount()).Select(i => s.GetBoneRest(i).Origin)];
        p._pose = new Quaternion[p._map.Length];
        p._other = new Quaternion[p._map.Length];
        int[] Side(string side) => [.. Enumerable.Range(0, p._map.Length).Where(i => p._bank.Bones[i].StartsWith("Bip01 " + side + " ") && !p._bank.Bones[i].Contains("Thigh") && !p._bank.Bones[i].Contains("Calf") && !p._bank.Bones[i].Contains("Foot") && !p._bank.Bones[i].Contains("Toe"))];
        (p._left, p._right) = (Side("L"), Side("R"));
        p._arms = [.. p._left, .. p._right];
        int Clip(string n) => Array.IndexOf(p._bank.Bones, "Bip01 " + n);
        (p._pelvis, p._spine, p._head, p._neck) = (Clip("Pelvis"), Clip("Spine1"), Clip("Head"), Clip("Neck"));
        (p._jaw, p._lidL, p._lidR) = (s.FindBone("Bip01 MJaw"), s.FindBone("Bip01 LEyeBlinkTop"), s.FindBone("Bip01 REyeBlinkTop"));
        Quaternion Rest(int b) => b < 0 ? Quaternion.Identity : s.GetBoneRest(b).Basis.GetRotationQuaternion();
        (p._jawRest, p._lidLRest, p._lidRRest) = (Rest(p._jaw), Rest(p._lidL), Rest(p._lidR));
        (p._eyeL, p._eyeR) = (s.FindBone("Bip01 LEye"), s.FindBone("Bip01 REye"));
        (p._eyeLRest, p._eyeRRest) = (Rest(p._eyeL), Rest(p._eyeR));
        p._ahead = s.GetBoneGlobalRest(s.FindBone("Bip01 Head")).Basis.GetRotationQuaternion().Inverse() * Vector3.Back;
        var mimics = new List<(int, Vector3, Vector3, Vector3)>();
        foreach (int side in new[] { 1, -1 })
            foreach (var (bone, smile, frown) in new[] {
                ("MouthCorner", new Vector3(0.0062f, -0.0022f, 0.0042f), new Vector3(-0.0036f, 0, -0.0006f)),
                ("Cheek", new Vector3(0.0032f, 0.0018f, 0.0008f), Vector3.Zero),
                ("EyeBlinkBottom", new Vector3(0.0009f, 0, 0), new Vector3(0.0005f, 0, 0)),
                ("InnerEyebrow", new Vector3(0.0008f, 0, 0), new Vector3(-0.0040f, 0.0008f, -0.0018f)),
                ("OuterEyebrow", new Vector3(0.0010f, 0, 0), new Vector3(-0.0010f, 0, 0)) })
                if (s.FindBone($"Bip01 {(side > 0 ? "L" : "R")}{bone}") is var at and >= 0)
                    mimics.Add((at, s.GetBoneRest(at).Origin, smile with { Z = smile.Z * side }, frown with { Z = frown.Z * side }));
        p._mimics = [.. mimics];
        p._clip = p._from = p._bank.Get("idle_neutral_01");
        p._time = p._rng.Randf() * 5;
        p._blink = p._rng.Randf() * 4;
        return p;
    }

    /// <summary>Lets street lamps shine on this person too.</summary>
    public Person OnStreet() { foreach (var m in FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) m.Layers = 1 | Outside.StreetLayer; return this; }

    public string Playing => _clip.Name;
    public bool Finished => !_loop && _time >= _clip.Length;
    public bool Has(string clip) => _bank.Clips.ContainsKey(clip);

    /// <summary>Changes the movement with a soft cross-fade. Asking for the running clip only updates its speed.</summary>
    public void Play(string clip, float speed = 1, float fade = 0.3f, bool loop = true)
    {
        _speed = speed;
        if (_clip.Name == clip) return;
        (_from, _fromTime) = (_clip, _time);
        bool walks = _clip.Speed > 0 && _bank.Get(clip).Speed > 0;
        float phase = walks ? _time / _clip.Length % 1 : 0;
        _clip = _bank.Get(clip);
        _time = walks ? phase * _clip.Length : loop && _clip.Speed == 0 ? _rng.Randf() * _clip.Length * 0.8f : 0;
        _loop = loop;
        _fade = 0;
        _fadeLength = fade;
    }

    /// <summary>Walks at a given speed: picks how fast the recorded steps run so that feet do not slide.</summary>
    public void Walk(string clip, float metresPerSecond) => Play(clip, metresPerSecond / Math.Max(0.4f, _bank.Get(clip).Speed * Scale.X), 0.25f);

    /// <summary>Plays another movement on the arms only: "both", "right" or "left". Null returns to the full-body movement.</summary>
    public void Arms(string? clip, string which = "both")
    {
        if (clip == null) { _upperGoal = 0; return; }
        _upperGoal = 1;
        _upperBones = which == "right" ? _right : which == "left" ? _left : _arms;
        if (_upper?.Name == clip) return;
        _upper = _bank.Get(clip);
        _upperTime = _rng.Randf() * _upper.Length;
    }

    public override void _Process(double delta) { Meter.Begin("people"); Every_(delta); Meter.End(); }

    private void Every_(double delta)
    {
        _saved += (float)delta;
        if (++_frame % Every != 0) return;
        float dt = Math.Min(_saved, 0.2f);
        _saved = 0;
        if (IsVisibleInTree()) Animate(dt);
    }

    private void Animate(float dt)
    {
        _time += dt * _speed;
        _bank.Sample(_clip, _time, _loop, _pose, out var hip);
        if (_fade < 1)
        {
            _fade = Math.Min(1, _fade + dt / _fadeLength);
            _fromTime += dt * _speed;
            _bank.Sample(_from, _fromTime, true, _other, out var old);
            float t = _fade * _fade * (3 - 2 * _fade);
            ClipBank.Blend(_pose, _other, 1 - t);
            hip = old.Lerp(hip, t);
        }
        _upperWeight = Mathf.MoveToward(_upperWeight, _upperGoal, dt * 4);
        if (_upperWeight > 0 && _upper != null)
        {
            _upperTime += dt;
            _bank.Sample(_upper, _upperTime, true, _other, out _);
            ClipBank.Blend(_pose, _other, _upperWeight, _upperBones);
        }
        _lean = Mathf.MoveToward(_lean, Lean, dt * 0.5f);
        if (_lean > 0 && _spine >= 0) _pose[_spine] = (Parent(_spine).Inverse() * new Quaternion(Vector3.Right, -_lean) * Global(_spine)).Normalized();
        Turn(dt);
        _hold = Mathf.MoveToward(_hold, Hold != null ? 1 : 0, dt * 4);
        if (Hold is { } h) _held = h;
        // The recorded person has another leg length: scale the height of the hips.
        hip.Y *= Model.Hip / (Female ? 0.919f : 0.895f);
        if (_hold > 0) Reach(hip);
        for (int i = 0; i < _map.Length; i++) if (_map[i] >= 0) Skeleton.SetBonePoseRotation(_map[i], _pose[i]);
        Skeleton.SetBonePosePosition(_map[_pelvis], hip);
        Face(dt);
        if (Hanging != null)
        {
            if (_handBone < 0) _handBone = Skeleton.FindBone("Bip01 R Hand");
            var hand = Skeleton.GetBoneGlobalPose(_handBone);
            // The fingers point along the bone's x axis; things hang from the curled fingers.
            Hanging.Position = hand.Origin + hand.Basis.X.Normalized() * 0.085f + new Vector3(0, -HangDrop, 0);
            Hanging.Rotation = new Vector3(0, Mathf.Pi / 2, 0);
        }
    }

    /// <summary>Turns head and neck toward the point of interest.</summary>
    private void Turn(float dt)
    {
        Vector2 want = Vector2.Zero, target = Vector2.Zero;
        // Where the recorded movement points the head right now.
        var ahead = Global(_head) * _ahead;
        var head = new Vector2(MathF.Atan2(ahead.X, ahead.Z), MathF.Asin(Math.Clamp(ahead.Y, -1, 1)));
        bool aims = false;
        if (LookAtPoint is { } p)
        {
            var d = ToLocal(p) - new Vector3(0, Model.Eye, 0);
            target = new Vector2(MathF.Atan2(d.X, d.Z), MathF.Atan2(d.Y, new Vector2(d.X, d.Z).Length()));
            // Turn the head to the point, but keep a little of its own life. The eyes do the rest.
            if (aims = Math.Abs(target.X) < 1.75f) want = new Vector2(Math.Clamp(target.X, -1.15f, 1.15f), Math.Clamp(target.Y, -0.6f, 0.45f)) - head * 0.8f;
        }
        _look = _look.Lerp(want, 1 - MathF.Exp(-5 * dt));
        // Eyes jump from one point to the next instead of gliding.
        if ((_glance -= dt) < 0)
        {
            _glance = 0.5f + _rng.Randf() * 2.2f;
            _aside = new Vector2(_rng.Randf() - 0.5f, (_rng.Randf() - 0.5f) * 0.5f) * (aims ? 0.07f : 0.34f);
        }
        var eyes = _aside + (aims ? target - head - _look : Vector2.Zero);
        _eyes = _eyes.Lerp(new Vector2(Math.Clamp(eyes.X, -0.42f, 0.42f), Math.Clamp(eyes.Y, -0.32f, 0.24f)), 1 - MathF.Exp(-26 * dt));
        if (_look.LengthSquared() < 0.0004f) return;
        // Work in the character's own axes: undo the parents, turn, and go back.
        var toNeck = Global(_neck);
        var turn = new Quaternion(Vector3.Up, _look.X * 0.4f) * new Quaternion(Vector3.Right, -_look.Y * 0.35f);
        _pose[_neck] = (Parent(_neck).Inverse() * turn * toNeck).Normalized();
        var toHead = Global(_head);
        turn = new Quaternion(Vector3.Up, _look.X * 0.6f) * new Quaternion(Vector3.Right, -_look.Y * 0.65f);
        _pose[_head] = (Parent(_head).Inverse() * turn * toHead).Normalized();
    }

    private int ClipParent(int i) { int p = _parent[_map[i]]; return p < 0 ? -1 : Array.IndexOf(_map, p); }
    private Quaternion Parent(int i) { int p = ClipParent(i); return p < 0 ? Quaternion.Identity : Global(p); }
    /// <summary>Always made exact again: rounding errors along a chain of bones would add up.</summary>
    private Quaternion Global(int i) => (Parent(i) * _pose[i]).Normalized();
    private Vector3 Joint(int i, Vector3 hip) { int p = ClipParent(i); return p < 0 ? hip : Joint(p, hip) + Global(p) * _rest[_map[i]]; }

    /// <summary>Bends both arms so that the hands reach what the person is holding.</summary>
    private void Reach(Vector3 hip)
    {
        foreach (bool left in new[] { true, false })
        {
            string s = left ? "L" : "R";
            int up = Array.IndexOf(_bank.Bones, $"Bip01 {s} UpperArm"), fore = Array.IndexOf(_bank.Bones, $"Bip01 {s} Forearm"), hand = Array.IndexOf(_bank.Bones, $"Bip01 {s} Hand");
            var goal = left ? _held.Left : _held.Right;
            var shoulder = Joint(up, hip);
            var (qu, qf, qh) = (_pose[up], _pose[fore], _pose[hand]);
            float a = _rest[_map[fore]].Length(), b = _rest[_map[hand]].Length();
            var to = goal - shoulder;
            float d = Math.Clamp(to.Length(), 0.12f, (a + b) * 0.995f);
            var dir = to.Normalized();
            // The elbow points down and outward.
            var pole = new Vector3(left ? 0.55f : -0.55f, -1f, -0.35f);
            var side = (pole - dir * pole.Dot(dir)).Normalized();
            float cos = Math.Clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1);
            var elbow = shoulder + dir * (a * cos) + side * (a * MathF.Sqrt(1 - cos * cos));
            var wrist = shoulder + dir * d;
            var parent = Parent(up);
            var axis = _rest[_map[fore]].Normalized();
            var gu = (parent * qu).Normalized();
            gu = (Between(gu * axis, (elbow - shoulder).Normalized()) * gu).Normalized();
            _pose[up] = Mix(qu, parent.Inverse() * gu, _hold);
            var gf = (gu * qf).Normalized();
            gf = (Between(gf * _rest[_map[hand]].Normalized(), (wrist - elbow).Normalized()) * gf).Normalized();
            _pose[fore] = Mix(qf, gu.Inverse() * gf, _hold);
            _pose[hand] = Mix(qh, new Quaternion(Vector3.Right, left ? -1.2f : 1.2f), _hold * 0.6f);
        }
    }

    /// <summary>Blends two rotations; rounding errors in either do no harm.</summary>
    private static Quaternion Mix(Quaternion a, Quaternion b, float t)
    {
        if (a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W < 0) t = -t;
        float r = 1 - Math.Abs(t), x = a.X * r + b.X * t, y = a.Y * r + b.Y * t, z = a.Z * r + b.Z * t, w = a.W * r + b.W * t, l = 1f / MathF.Sqrt(x * x + y * y + z * z + w * w);
        return new Quaternion(x * l, y * l, z * l, w * l);
    }

    private static Quaternion Between(Vector3 a, Vector3 b)
    {
        float d = a.Dot(b);
        if (d > 0.99999f) return Quaternion.Identity;
        if (d < -0.9999f) return new Quaternion(a.Cross(Math.Abs(a.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized(), MathF.PI);
        var c = a.Cross(b);
        return new Quaternion(c.X, c.Y, c.Z, 1 + d).Normalized();
    }

    private void Face(float dt)
    {
        _blink -= dt;
        if (_blink < -0.16f) _blink = 1.5f + _rng.Randf() * 4.5f;
        float shut = _blink < 0 ? 1 - Math.Abs(_blink + 0.08f) / 0.08f : 0;
        // The upper lids follow the eyes up and down.
        float lid = Math.Clamp(0.055f * (1 - shut) + shut * 0.45f + Math.Max(0, -_eyes.Y) * 0.55f * (1 - shut) - Math.Max(0, _eyes.Y) * 0.25f + Math.Max(0, -_mood) * 0.05f * (1 - shut), -0.06f, 0.45f);
        if (_lidL >= 0) { Skeleton.SetBonePoseRotation(_lidL, _lidLRest * new Quaternion(Vector3.Back, -lid)); Skeleton.SetBonePoseRotation(_lidR, _lidRRest * new Quaternion(Vector3.Back, -lid)); }
        if (_eyeL >= 0)
        {
            var turn = new Quaternion(Vector3.Right, _eyes.X) * new Quaternion(Vector3.Back, -_eyes.Y);
            Skeleton.SetBonePoseRotation(_eyeL, turn * _eyeLRest); Skeleton.SetBonePoseRotation(_eyeR, turn * _eyeRRest);
        }
        _mood = Mathf.Lerp(_mood, Mood, 1 - MathF.Exp(-3 * dt));
        if (Math.Abs(_mood - _shown) > 0.02f)
        {
            _shown = _mood;
            foreach (var (bone, rest, smile, frown) in _mimics) Skeleton.SetBonePosePosition(bone, rest + (_mood > 0 ? smile * _mood : frown * -_mood));
        }
        if (_jaw < 0) return;
        _talk = Mathf.MoveToward(_talk, Talking ? 1 : 0, dt * 6);
        float t = Time.GetTicksMsec() * 0.001f + _pelvis, open = _talk * (0.5f + 0.5f * MathF.Sin(t * 13f)) * (0.55f + 0.45f * MathF.Sin(t * 5.3f + 1));
        Skeleton.SetBonePoseRotation(_jaw, _jawRest * new Quaternion(Vector3.Back, -open * 0.14f));
    }

    /// <summary>Attaches a node to a hand so that it moves along.</summary>
    public BoneAttachment3D InHand(bool left, Node3D what)
    {
        var a = new BoneAttachment3D { BoneName = $"Bip01 {(left ? 'L' : 'R')} Hand" };
        Skeleton.AddChild(a);
        a.AddChild(what);
        return a;
    }
}
