using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The toggle button's container in each state, from ToggleButtonDefaults: the roles and corners a look names.</summary>
public static class MaterialToggleButtonStyles
{
    /// <summary>
    /// The reference's look: the surface container role with on-surface-variant content unchecked, the primary pair
    /// checked, the unselected circle and the size's own square corner, with the size's pressed corner between them.
    /// </summary>
    /// <remarks>
    /// Source: ToggleButton.kt, ToggleButtonDefaults.defaultToggleButtonColors: FilledButtonTokens.UnselectedContainerColor
    /// (surfaceContainer), UnselectedPressedLabelTextColor (onSurfaceVariant), SelectedContainerColor (primary) and
    /// SelectedPressedLabelTextColor (onPrimary).
    /// </remarks>
    public static MaterialToggleButtonLook Look(MaterialButtonSize size, float height)
    {
        MaterialButtonMetrics metrics = MaterialButtonMetrics.For(size);
        return new MaterialToggleButtonLook(
            MaterialColors.SurfaceContainer, MaterialColors.OnSurfaceVariant,
            MaterialColors.Primary, MaterialColors.OnPrimary,
            MathF.Min(height, height) / 2, metrics.SquareCorner, metrics.PressedCorner);
    }

    /// <summary>
    /// The shell every state shares. The colours are painted by the pill itself, which reads them live, so nothing here
    /// depends on a tracked read; what is left is the core's focus visual. The disabled look is the pill's: its content
    /// fades, and the ripple's disabled fill replaces its container.
    /// </summary>
    public static Style Frame { get; } = CreateFrame(elevated: false);

    /// <summary>
    /// <see cref="Frame"/> with the elevation ToggleButtonDefaults.elevation() gives the reference's own look: none at
    /// rest, pressed, focused and disabled, level 1 hovered.
    /// </summary>
    /// <remarks>Source: ToggleButton.kt, ToggleButtonDefaults.elevation, which reads FilledButtonTokens.</remarks>
    internal static Style ElevatedFrame { get; } = CreateFrame(elevated: true);

    private static Style CreateFrame(bool elevated)
    {
        Style frame = new Style().FocusVisible(static s => s.FocusVisual());
        if (elevated)
        {
            MaterialButtonStyles.FilledElevation(frame)
                .Disabled(static s => s.Shadow(default).Transition(StyleProperties.Shadow, Motion.Milliseconds(0))); // Ours: Compose snaps elevation into disabled.
        }

        frame.Freeze();
        return frame;
    }

    /// <summary>The content role of a state, which the shared ripple draws its state layer and ripple in.</summary>
    public static ColorToken Content(MaterialToggleButtonLook look, bool isChecked) =>
        isChecked ? look.CheckedContent : look.UncheckedContent;
}
