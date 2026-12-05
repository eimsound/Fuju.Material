using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The toggle button's container in each state, from ToggleButtonDefaults: the roles and corners a look names.</summary>
public static class MaterialToggleButtonStyles
{
    /// <summary>
    /// The reference's look: the surface container role with on-surface content unchecked, the primary pair checked, the
    /// unselected circle and the size's own square corner, with the size's pressed corner between them.
    /// </summary>
    public static MaterialToggleButtonLook Look(MaterialButtonSize size, float height)
    {
        MaterialButtonMetrics metrics = MaterialButtonMetrics.For(size);
        return new MaterialToggleButtonLook(
            MaterialColors.SurfaceContainer, MaterialColors.OnSurface,
            MaterialColors.Primary, MaterialColors.OnPrimary,
            MathF.Min(height, height) / 2, metrics.SquareCorner, metrics.PressedCorner);
    }

    /// <summary>
    /// The shell every state shares. The colours are painted by the pill itself, which reads them live, so nothing here
    /// depends on a tracked read; what is left is the inset focus ring and the disabled opacity.
    /// </summary>
    public static Style Frame { get; } = CreateFrame();

    private static Style CreateFrame()
    {
        Style frame = new Style()
            .Disabled(static s => s.Opacity(MaterialStateLayer.Disabled))
            .FocusVisible(static s => s.FocusVisual());
        frame.Freeze();
        return frame;
    }

    /// <summary>The content role of a state, which the shared ripple draws its state layer and ripple in.</summary>
    public static ColorToken Content(MaterialToggleButtonLook look, bool isChecked) =>
        isChecked ? look.CheckedContent : look.UncheckedContent;
}
