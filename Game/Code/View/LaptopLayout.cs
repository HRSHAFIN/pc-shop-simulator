using Godot;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>A laptop in one of three poses: standing open, turned over with the bottom cover off, or shut. The numbers belong to the models made by ArtSource/scripts/laptops.py.
/// Turned over, x points right, y away from the builder (towards the hinge) and z up, so a laptop is worked on like a PC that lies on its back.</summary>
public sealed class LaptopLayout : MachineLayout
{
    public enum Pose { Open, Turned, Shut }
    private const float LidThick = 0.0062f, Hinge = 72;
    /// <summary>Size of a 15 inch picture; other screens are scaled.</summary>
    public static readonly Vector2 Picture = new(15 * 0.0254f / 1.8868f * 1.6f, 15 * 0.0254f / 1.8868f);
    private readonly float _w, _d, _h, _picture, _inch, _top, _deck, _floor, _board;
    private readonly string _id;
    public Pose Now { get; }

    public LaptopLayout(ProductDef body, Pose pose)
    {
        Now = pose; _id = "Products/" + body.Id;
        _inch = body.Spec.Inches / 15f; _picture = Picture.Y * _inch;
        _w = Picture.X * _inch + 0.014f; _d = _picture + 0.024f; _h = body.Look.GetProperty("Style").GetInt32() == 1 ? 0.021f : 0.0145f;
        _top = _d / 2; _deck = _h - 0.0042f; _floor = _h - 0.0078f; _board = _h - 0.0062f;
    }

    private static readonly Basis Flat = new(Vector3.Right, -Mathf.Pi / 2);
    /// <summary>From the space of the turned laptop to that of the standing one: rolled over sideways, the hinge stays at the back.</summary>
    public static readonly Transform3D Rolled = new(new Basis(Vector3.Left, Vector3.Forward, Vector3.Down), Vector3.Zero);
    /// <summary>The direction the open screen faces.</summary>
    public static readonly Basis Leaning = new(Vector3.Right, Mathf.DegToRad(Hinge - 90));
    private Vector3 Cpu => new(-0.012f, _top - 0.054f, _board);
    public override Vector3 Room => new(_w, Now == Pose.Open ? 0.215f : _h + LidThick, _d);
    public override Vector3 Paste => Cpu + new Vector3(0, 0, 0.0019f);
    public override float Drop => 0.62f;
    public override Vector3? Button => Now == Pose.Open ? new Vector3(_w / 2 - 0.024f, _h + 0.0005f, -(_top - 0.013f)) : null;
    public override Basis Stand => Now == Pose.Turned ? Flat : Basis.Identity;
    /// <summary>The bare processor and its surroundings, for pointing at it.</summary>
    public (Vector3 At, Vector3 Size) Chip => (Cpu + new Vector3(0, 0, 0.0010f), new Vector3(0.034f, 0.028f, 0.0040f));

    /// <summary>The lid, opened by an angle: 180 is shut.</summary>
    public Transform3D Lid(float degrees) => T(new Vector3(0, _h - 0.001f, -(_top - 0.004f))) * new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(degrees)), Vector3.Zero) * T(new Vector3(0, -LidThick, 0));
    private Transform3D Screen(float degrees)
    {
        float l = _d - 0.006f, c = l - (l - _picture) * 0.35f - _picture / 2;
        return Lid(degrees) * new Transform3D(Flat.Scaled(Vector3.One * _inch), new Vector3(0, LidThick - 0.0033f, -c));
    }
    /// <summary>How the screen sits in the lid, in the lid's own space.</summary>
    public Transform3D InLid => Lid(Hinge).AffineInverse() * Screen(Hinge);
    /// <summary>The laptop's body while it is rolled over: 0 stands, 1 lies on its lid.</summary>
    public Transform3D Rolling(float s) => new(new Basis(Vector3.Back, Mathf.Pi * s), new Vector3(0, MathF.Sin(Mathf.Pi * s) * _w / 2 + s * (_h + LidThick - 0.001f), 0));
    /// <summary>The bottom cover in the space of the standing laptop.</summary>
    public static Transform3D Cover => Rolled * T(new Vector3(0, 0, -0.0048f));
    /// <summary>Where the lead of the charger goes in.</summary>
    public Vector3 Charge => new(-_w / 2, _h * 0.58f, 0.020f);
    public static float Angle => Hinge;
    /// <summary>The surface of the screen's picture.</summary>
    public Transform3D Glass => Screen(Hinge) * T(new Vector3(0, 0, 0.0030f));

    /// <summary>Body, cover and lid. When it stands open, the lid is a piece of its own.</summary>
    public List<(string Model, Transform3D At)> Body(float? lid)
    {
        var list = new List<(string, Transform3D)> { (_id + "_deck", Transform3D.Identity), (_id + "_panel", Cover) };
        if (lid is { } a) list.Add((_id + "_lid", Lid(a)));
        return list;
    }

    public override List<(string Model, Transform3D At)> Place(string slot, ProductDef p, IReadOnlyList<(string Slot, ProductDef P)> others)
    {
        string id = "Products/" + p.Id;
        if (Now == Pose.Shut) return slot == "case" ? Body(180) : [];
        if (Now == Pose.Open)
            return slot switch
            {
                "case" => [(_id + "_lid", Lid(Hinge))], "display" => [(id, Screen(Hinge))],
                "keyboard" => [(id, new Transform3D(Flat.Scaled(Vector3.One * (_w / 0.34f)), new Vector3(0, _deck + 0.0002f, -0.040f)))], _ => [],
            };
        return slot switch
        {
            "case" => [(_id + "_under", Transform3D.Identity)], "battery" => [(id, T(new Vector3(0, -_top + 0.047f, _floor)))], "cooler" => [(id, T(Cpu))], "m2a" => [(id, T(new Vector3(0.068f, _top - 0.1035f, _board + 0.0012f)))],
            "ramA" => [.. new[] { 0.038f, 0.073f }.Take(Math.Max(1, p.Spec.Sticks)).Select(down => (id, T(new Vector3(0.074f, _top - down, _board))))], _ => [],
        };
    }

    public override Cable? Wire(string id, bool plugged, IReadOnlyList<(string Slot, ProductDef P)> parts)
    {
        if (Now != Pose.Turned) return null;
        var z = Vector3.Back;
        switch (id)
        {
            case "batt":
            {
                var seat = new Vector3(-0.050f, -_top + 0.0945f, _board + 0.0012f); var o = seat + (plugged ? Vector3.Zero : new Vector3(0.006f, -0.014f, 0.016f)); var end = new Vector3(-0.034f, -_top + 0.0800f, _floor + 0.0040f);
                return new(id, seat, o, new(0.0135f, 0.0056f, 0.0052f), Fan(6, new(0.0100f, 0, 0), a => [o + a + new Vector3(0, -0.002f, 0.0030f), o + a + new Vector3(0.001f, -0.006f, 0.0036f), (o + end) / 2 + a + new Vector3(0.002f, 0, 0.0030f), end + a * 1.2f + new Vector3(0, 0.002f, 0.001f), end + a * 1.2f]), 0.00075f, z);
            }
            case "cpufan":
            {
                var seat = new Vector3(-0.046f, _top - 0.0915f, _board + 0.0008f); var o = seat + (plugged ? Vector3.Zero : new Vector3(0.006f, -0.010f, 0.015f)); var end = Cpu + new Vector3(-0.084f + 0.020f, -0.002f - 0.0262f, 0.0010f);
                return new(id, seat, o, new(0.0066f, 0.0042f, 0.0046f), Fan(4, new(0.0040f, 0, 0), a => [o + a + new Vector3(0, 0, 0.0030f), o + a + new Vector3(-0.003f, 0.001f, 0.0040f), (o + end) / 2 + a + new Vector3(0, -0.002f, 0.0030f), end + a, end + a + new Vector3(0, 0.004f, 0)]), 0.0005f, z);
            }
            case "screen":
            {
                var seat = new Vector3(0.022f, _top - 0.0175f, _board + 0.0006f); var o = seat + (plugged ? Vector3.Zero : new Vector3(0.014f, -0.004f, 0.017f)); var end = new Vector3(_w * 0.32f - 0.020f, _top - 0.0080f, _board + 0.0030f);
                return new(id, seat, o, new(0.0180f, 0.0046f, 0.0040f), Fan(9, new(0, 0.0036f, 0), a => [o + a + new Vector3(0.007f, 0.001f, 0.0024f), o + a + new Vector3(0.014f, 0.002f, 0.0026f), (o + end) / 2 + a + new Vector3(0, 0.003f, 0.0022f), end + a, end + a * 0.6f + new Vector3(0.014f, 0.001f, 0.001f)]), 0.00042f, z);
            }
        }
        return null;
    }

    public override List<Vector3> Screws(string slot, ProductDef p, IReadOnlyList<(string Slot, ProductDef P)> parts)
    {
        if (Now != Pose.Turned) return [];
        return slot switch
        {
            "battery" => [.. new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) }.Select(c => new Vector3(c.Item1 * 0.1130f, -_top + 0.047f + c.Item2 * 0.0310f, _floor + 0.0017f))],
            "cooler" => [.. new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) }.Select(c => Cpu + new Vector3(c.Item1 * 0.0205f, c.Item2 * 0.0175f, 0.0049f))],
            "m2a" => [new Vector3(0.068f + 0.0405f, _top - 0.1035f, _board + 0.0034f)], _ => [],
        };
    }
}
