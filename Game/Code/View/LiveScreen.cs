using Godot;

namespace PCShop.View;

/// <summary>A screen in the shop that shows a real interface. It is only drawn again when something changed.</summary>
public partial class LiveScreen : MeshInstance3D
{
    private SubViewport _view = null!;
    private float _energy;
    public Control Root { get; private set; } = null!;

    public static LiveScreen Create(Mesh quad, Vector2I pixels, float energy = 1.1f)
    {
        var s = new LiveScreen { Mesh = quad, CastShadow = ShadowCastingSetting.Off, _energy = energy };
        s._view = new SubViewport { Size = pixels, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, Disable3D = true, TransparentBg = false, OwnWorld3D = true, GuiDisableInput = true };
        s.Root = new Control { Size = pixels, Theme = UI.Ui.Theme };
        s._view.AddChild(s.Root);
        s.AddChild(s._view);
        s.MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoTexture = s._view.GetTexture(), AlbedoColor = new Color(energy, energy, energy), TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic };
        return s;
    }

    public override void _EnterTree() { Mains.Changed += Power; Power(); }
    public override void _ExitTree() => Mains.Changed -= Power;
    private void Power() { float k = _energy * Mains.Level; ((StandardMaterial3D)MaterialOverride).AlbedoColor = new Color(k, k, k); }

    /// <summary>Replaces what the screen shows.</summary>
    public void Show(Control content)
    {
        UI.Ui.Clear(Root);
        UI.Ui.Full(content);
        Root.AddChild(content);
        _view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }

    public void Again() => _view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
}
