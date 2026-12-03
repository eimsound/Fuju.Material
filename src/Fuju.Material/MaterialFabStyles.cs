using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>FAB elevation approximations using Fuju's two-layer shadow primitive.</summary>
/// <remarks>Compose FABs use ElevationTokens.Level3 (6 px) at rest and Level4 (8 px) while hovered. Ours: shadow layer offsets and opacity approximate the platform shadow.</remarks>
internal static class MaterialFabStyles
{
    private static readonly Style?[] s_styles = new Style?[4];
    private static readonly Motion ElevationIn = Motion.Milliseconds(120, MaterialMotion.Legacy); // Source: internal/Elevation.kt, DefaultIncomingSpec.
    private static readonly Motion ElevationOut = Motion.Milliseconds(150, Easing.CubicBezier(0.40f, 0, 0.60f, 1)); // Source: internal/Elevation.kt, DefaultOutgoingSpec.

    public static readonly Elevation Level3 = new(
        new Shadow(0, 2, new Color(0, 0, 0, 0.30f)), // Ours: ambient shadow opacity for Fuju's two-layer approximation.
        new Shadow(2, 6, new Color(0, 0, 0, 0.15f))); // Ours: directional shadow opacity for Fuju's approximation.

    public static readonly Elevation Level4 = new(
        new Shadow(0, 3, new Color(0, 0, 0, 0.30f)), // Ours: ambient shadow opacity for Fuju's two-layer approximation.
        new Shadow(3, 8, new Color(0, 0, 0, 0.15f))); // Ours: directional shadow opacity for Fuju's approximation.

    public static Style For(int index)
    {
        if ((uint)index >= (uint)s_styles.Length) throw new ArgumentOutOfRangeException(nameof(index));
        return s_styles[index] ??= Build(index);
    }

    public static MetricToken ShapeFor(int index)
    {
        // Source: FabSmallTokens CornerMedium (12), FabBaselineTokens CornerLarge (16), FabLargeTokens
        // CornerExtraLarge (28), and ExtendedFabPrimaryTokens CornerLarge (16).
        return index switch { 1 => MaterialShapes.Medium, 2 => MaterialShapes.ExtraLarge, _ => MaterialShapes.Large };
    }

    private static Style Build(int index)
    {
        var style = new Style().Background(MaterialColors.PrimaryContainer).Foreground(MaterialColors.OnPrimaryContainer)
            .CornerRadius(ShapeFor(index)).Shadow(Level3)
            .Transition(StyleProperties.Shadow, ElevationOut)
            .Hover(static s => s.Shadow(Level4).Transition(StyleProperties.Shadow, ElevationIn))
            .Pressed(static s => s.Shadow(Level3).Transition(StyleProperties.Shadow, ElevationIn))
            .Disabled(s => s.Opacity(0.38f));
        style.Freeze();
        return style;
    }
}
