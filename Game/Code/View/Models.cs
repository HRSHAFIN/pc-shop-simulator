using Godot;

namespace PCShop.View;

/// <summary>Loads exported models once and hands out copies that share meshes and materials.</summary>
public static class Models
{
    private static readonly Dictionary<string, Mesh> Cache = [];

    public static bool Exists(string path) => ResourceLoader.Exists($"res://Assets/Models/{path}.glb");

    public static Mesh Get(string path)
    {
        if (Cache.TryGetValue(path, out var mesh)) return mesh;
        var scene = GD.Load<PackedScene>($"res://Assets/Models/{path}.glb") ?? throw new FileNotFoundException("Model not found: " + path);
        var root = scene.Instantiate();
        mesh = root.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().First().Mesh;
        root.Free();
        for (int i = 0; i < mesh.GetSurfaceCount(); i++)
            if (mesh.SurfaceGetMaterial(i) is { } own) mesh.SurfaceSetMaterial(i, Mats.For(own.ResourceName, own));
        return Cache[path] = mesh;
    }

    public static MeshInstance3D Spawn(Node parent, string path, Vector3 at, float yawDegrees = 0)
    {
        var n = new MeshInstance3D { Mesh = Get(path), Position = at, RotationDegrees = new Vector3(0, yawDegrees, 0) };
        parent.AddChild(n);
        return n;
    }
}
