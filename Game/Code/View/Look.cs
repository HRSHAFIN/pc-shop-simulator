using Godot;

namespace PCShop.View;

/// <summary>Camera-side picture settings: tone, contact shadows, bounce light, reflections and glow.</summary>
public static class Look
{
    public static Godot.Environment MakeEnvironment()
    {
        var sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = Args.Has("redsky") ? new Color(1, 0, 0) : new Color(0.35f, 0.52f, 0.78f), SkyHorizonColor = Args.Has("redsky") ? new Color(1, 0, 0) : new Color(0.75f, 0.82f, 0.88f), GroundHorizonColor = new Color(0.6f, 0.6f, 0.58f), GroundBottomColor = new Color(0.25f, 0.25f, 0.24f) } };
        return new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = sky, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightSkyContribution = 1, AmbientLightEnergy = 1,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = Args.Num("exposure", 1.1f), TonemapAgxWhite = 6f, TonemapAgxContrast = Args.Num("contrast", 1.15f),
            AdjustmentEnabled = true, AdjustmentSaturation = Args.Num("saturation", 1.16f), AdjustmentContrast = 1.03f,
            SsaoEnabled = true, SsaoRadius = 0.7f, SsaoIntensity = 1.6f, SsaoPower = 1.4f, SsaoDetail = 0.5f, SsaoLightAffect = 0.12f,
            SsilEnabled = !Args.Has("nossil"), SsilRadius = 2.0f, SsilIntensity = 0.55f,
            SsrEnabled = !Args.Has("nossr"), SsrMaxSteps = 64, SsrFadeIn = 0.15f, SsrFadeOut = 2f,
            GlowEnabled = true, GlowIntensity = 0.28f, GlowBloom = 0.0f, GlowHdrThreshold = 1.4f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight,
        };
    }
}
