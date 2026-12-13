using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

/// <summary>FAB elevation approximations using Fuju's two-layer shadow primitive.</summary>
/// <remarks>Compose FABs use ElevationTokens.Level3 (6 px) at rest and Level4 (8 px) while hovered. Ours: shadow layer offsets and opacity approximate the platform shadow.</remarks>
public static class MaterialFabStyles
{
    private static readonly Style?[] s_styles = new Style?[21];
    private static Style? s_shaped;
    private static readonly Motion ElevationIn = Motion.Milliseconds(120, MaterialMotion.Legacy); // Source: internal/Elevation.kt, DefaultIncomingSpec.
    private static readonly Motion ElevationOut =
        Motion.Milliseconds(150, Easing.CubicBezier(0.40f, 0, 0.60f, 1)); // Source: internal/Elevation.kt, DefaultOutgoingSpec.

    /// <summary>The level-3 shadow (6 dp) a resting FAB casts.</summary>
    public static readonly Elevation Level3 = new(
        new Shadow(0, 2, new Color(0, 0, 0, 0.30f)), // Ours: ambient shadow opacity for Fuju's two-layer approximation.
        new Shadow(2, 6, new Color(0, 0, 0, 0.15f))); // Ours: directional shadow opacity for Fuju's approximation.

    /// <summary>The level-4 shadow (8 dp) a pressed or hovered FAB casts.</summary>
    public static readonly Elevation Level4 = new(
        new Shadow(0, 3, new Color(0, 0, 0, 0.30f)), // Ours: ambient shadow opacity for Fuju's two-layer approximation.
        new Shadow(3, 8, new Color(0, 0, 0, 0.15f))); // Ours: directional shadow opacity for Fuju's approximation.

    /// <summary>The content role of a preset: on its container.</summary>
    public static Fuju.Theming.ColorToken ContentFor(MaterialFab.ColorPreset preset) => preset switch
    {
        MaterialFab.ColorPreset.Primary => MaterialColors.OnPrimaryContainer,
        MaterialFab.ColorPreset.Secondary => MaterialColors.OnSecondaryContainer,
        MaterialFab.ColorPreset.Tertiary => MaterialColors.OnTertiaryContainer,
        _ => throw new ArgumentOutOfRangeException(nameof(preset)),
    };

    /// <summary>The container role of a preset: the primary, secondary or tertiary container.</summary>
    public static Fuju.Theming.ColorToken ContainerFor(MaterialFab.ColorPreset preset) => preset switch
    {
        MaterialFab.ColorPreset.Primary => MaterialColors.PrimaryContainer,
        MaterialFab.ColorPreset.Secondary => MaterialColors.SecondaryContainer,
        MaterialFab.ColorPreset.Tertiary => MaterialColors.TertiaryContainer,
        _ => throw new ArgumentOutOfRangeException(nameof(preset)),
    };

    /// <summary>The style of one FAB form and preset.</summary>
    /// <param name="index">The form, 0–6.</param>
    /// <param name="preset">The colour preset.</param>
    public static Style For(int index, MaterialFab.ColorPreset preset)
    {
        if ((uint)index >= 7)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }
        if (!Enum.IsDefined(preset))
        {
            throw new ArgumentOutOfRangeException(nameof(preset));
        }
        int key = (int)preset * 7 + index;
        return s_styles[key] ??= Build(index, preset);
    }

    /// <summary>
    /// The style a shaped FAB's container takes: the disabled opacity, with no background, corner or shadow of its own,
    /// because the polygon is what the FAB paints and what casts its shadow (<see cref="ShapedElevations"/>).
    /// </summary>
    public static Style Shaped(MaterialPolygon shape)
    {
        ArgumentNullException.ThrowIfNull(shape);
        return s_shaped ??= MaterialStyle.Freeze(new Style().Disabled(static s => s.Opacity(0.38f)));
    }

    /// <summary>
    /// The elevations a shaped FAB casts its polygon's shadow at: FabPrimaryContainerTokens' Level 3 at rest, focused
    /// and pressed, and Level 4 hovered, as <see cref="For"/>'s style casts them.
    /// </summary>
    internal static MaterialShapeElevations ShapedElevations => new(Level3, Level4, Level3, Level3, Level3);


    /// <summary>The corner token a FAB form uses.</summary>
    /// <param name="index">
    /// The form: 0 standard, 1 small, 2 large, 3 extended and small extended, 4 medium extended, 5 large extended, 6 medium.
    /// </param>
    public static MetricToken ShapeFor(int index)
    {
        // Source: FloatingActionButton.kt, FloatingActionButtonDefaults: shape and extendedFabShape/smallExtendedFabShape
        // are CornerLarge (16), smallShape CornerMedium (12), largeShape and largeExtendedFabShape CornerExtraLarge (28),
        // and mediumShape and mediumExtendedFabShape are ShapeDefaults.LargeIncreased (20).
        return index switch
        {
            1 => MaterialCorners.Medium,
            2 or 5 => MaterialCorners.ExtraLarge,
            4 or 6 => MaterialCorners.LargeIncreased,
            _ => MaterialCorners.Large,
        };
    }

    private static Style Build(int index, MaterialFab.ColorPreset preset)
    {
        var style = new Style().Background(ContainerFor(preset)).Foreground(ContentFor(preset))
            .CornerRadius(ShapeFor(index)).Shadow(Level3)
            .Transition(StyleProperties.Shadow, ElevationOut)
            .Hover(static s => s.Shadow(Level4).Transition(StyleProperties.Shadow, ElevationIn))
            .Pressed(static s => s.Shadow(Level3).Transition(StyleProperties.Shadow, ElevationIn))
            .Disabled(s => s.Opacity(0.38f));
        style.Freeze();
        return style;
    }
}
