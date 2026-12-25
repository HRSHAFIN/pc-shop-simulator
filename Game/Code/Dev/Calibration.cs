using Godot;

namespace PCShop.Dev;

/// <summary>Measures how bright an engine area light is, so live light and baked light use the same units. Start the game with -- --calib.</summary>
public partial class Calibration : Node3D
{
    private int _frame;
    public override void _Ready()
    {
        var env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black, AmbientLightSource = Godot.Environment.AmbientSource.Disabled, ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled, TonemapMode = Godot.Environment.ToneMapper.Linear };
        AddChild(new WorldEnvironment { Environment = env });
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(12, 12) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.735f, 0.735f, 0.735f), Roughness = 1, MetallicSpecular = 0 } });
        var l = new AreaLight3D { AreaSize = new Vector2(.56f, .56f), AreaRange = 12, AreaAttenuation = Args.Num("att", 2), LightEnergy = Args.Num("energy", 1), AreaNormalizeEnergy = Args.Num("norm", 1) > 0, Position = new Vector3(0, 3, 0), RotationDegrees = new Vector3(-90, 0, 0) };
        AddChild(l);
        AddChild(new Camera3D { Position = new Vector3(0, 6, 0), RotationDegrees = new Vector3(-90, 0, 0), Current = true, CullMask = 1 });
    }
    public override void _Process(double delta)
    {
        if (++_frame < 12) return;
        var img = GetViewport().GetTexture().GetImage();
        float cx = img.GetWidth() / 2f, cy = img.GetHeight() / 2f, perM = img.GetHeight() / (2 * 6 * Mathf.Tan(Mathf.DegToRad(37.5f)));
        foreach (float d in new[] { 0f, 1f, 2f, 3f, 4f })
            GD.Print($"CALIB d={d} linear={img.GetPixel((int)(cx + d * perM), (int)cy).SrgbToLinear().R:F4}");
        GetTree().Quit();
    }
}
