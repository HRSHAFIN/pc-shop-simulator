using Godot;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>Products as they come out of their boxes, turned so that their best side faces the viewer.</summary>
public static class ProductModel
{
    private static Basis X(float degrees) => new(Vector3.Right, Mathf.DegToRad(degrees));
    private static Basis Y(float degrees) => new(Vector3.Up, Mathf.DegToRad(degrees));
    private static Basis Z(float degrees) => new(Vector3.Back, Mathf.DegToRad(degrees));
    private static Transform3D At(Basis b, float x = 0, float y = 0, float z = 0) => new(b, new Vector3(x, y, z));

    /// <summary>How the product is held up to the light at first.</summary>
    public static Basis Pose(ProductDef p) => p.Category switch
    {
        "case" => Y(38), "cpu" => Y(20) * X(24), "motherboard" => Y(24) * X(14), "ram" => Y(24), "hdd" => Y(28) * X(48), "gpu" => Y(-20) * X(-68), "psu" => X(46) * Y(-52), "fan" => Y(56),
        "ssd" => p.Spec.Kind == "M2" ? Y(22) * Z(-18) * X(8) : Y(22) * X(16), "cooler" => p.Spec.RadMm > 0 ? Y(-16) * X(6) : Y(38) * X(-62),
        "mobile" => p.Spec.Kind switch { "SODIMM" => X(48) * Y(-20), "BATTERY" => X(52) * Y(-16), "PANEL" => X(62) * Y(-14), "KEYS" => X(40) * Y(-18), _ => X(50) * Y(-18) },
        "monitor" => Y(-16), "keyboard" => X(34) * Y(-18), "mouse" => X(26) * Y(146), "mousepad" => X(26) * Y(p.BoxSizeCm[0] > 40 ? 0 : -20), "headset" => Y(-32), "speaker" => Y(-20), "microphone" => Y(-14),
        "webcam" => X(6) * Y(-20), "controller" => X(50) * Y(12), "networking" => X(12) * Y(-24), "ups" or "desktop" => Y(-34), "cable" => X(40) * Y(-20), "adapter" => X(28) * Y(-24), "laptop" => X(6) * Y(-26),
        "accessory" => p.Look.TryGetProperty("Kind", out var k) && k.GetString() == "air" ? Y(-22) : X(24) * Y(-22), "chair" => Y(-34), _ => Y(-30),
    };

    /// <summary>The product around its own middle. Size is what it measures in its own directions.</summary>
    public static (Node3D Node, Vector3 Size) Make(ProductDef p)
    {
        string id = "Products/" + p.Id;
        var parts = new List<(Mesh Mesh, Transform3D At)>();
        void Add(string model, Transform3D at) => parts.Add((Models.Get(model), at));
        switch (p.Category)
        {
            case "case": Add(id, Transform3D.Identity); Add(id + "_panel", Transform3D.Identity); break;
            case "ram":
                var up = new Basis(new Vector3(0, 0, 1), new Vector3(1, 0, 0), new Vector3(0, 1, 0));
                for (int i = 0; i < Math.Clamp(p.Spec.Sticks, 1, 2); i++) Add(id, At(up, 0.012f * i, -0.004f, -0.032f * i));
                break;
            case "fan": for (int i = 0; i < Math.Clamp(p.Spec.Count, 1, 3); i++) Add(id, At(Basis.Identity, -0.030f * i, 0, -0.070f * i)); break;
            case "cooler" when p.Spec.RadMm > 0:
                Add(id + "_rad", At(X(-90), 0, 0.10f, -0.02f)); Add(id, At(Basis.Identity, -0.02f, -0.02f, 0.13f));
                float end = p.Spec.RadMm / 2000f;
                parts.Add((Tube.Make(new[] { -1, 1 }.Select(s => new Vector3[] { new(0.016f, -0.02f + s * 0.011f, 0.158f), new(0.07f, -0.03f + s * 0.012f, 0.16f), new(end + 0.06f, 0.02f + s * 0.02f, 0.10f), new(end + 0.05f, 0.10f + s * 0.022f, -0.006f), new(end + 0.012f, 0.10f + s * 0.022f, -0.006f) }),
                    0.0058f, PcModel.HoseMat, 14, 14), Transform3D.Identity));
                break;
            case "mobile":
                Add(id, At(X(-90)));
                if (p.Spec.Kind == "SODIMM" && p.Spec.Sticks > 1) Add(id, At(X(-90), 0.012f, 0, -0.035f));
                break;
            default: Add(id, Transform3D.Identity); break;
        }
        Aabb box = default;
        for (int i = 0; i < parts.Count; i++) { var b = parts[i].At * parts[i].Mesh.GetAabb(); box = i == 0 ? b : box.Merge(b); }
        var root = new Node3D();
        foreach (var (mesh, at) in parts) root.AddChild(new MeshInstance3D { Mesh = mesh, Transform = at.Translated(-box.GetCenter()) });
        return (root, box.Size);
    }
}
