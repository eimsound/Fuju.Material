using Fuju.Styling;

namespace Fuju.Material;

/// <summary>
/// The styles a slider's parts share. Every geometric value belongs to <see cref="MaterialSliderMetrics"/>, which one size
/// carries; nothing here repeats those numbers, so a size and the parts that draw it cannot drift apart.
/// </summary>
public static class MaterialSliderStyles
{
    /// <summary>The gap between a value label and the track, in logical pixels.</summary>
    public const float ValueLabelGap = 4;

    /// <summary>
    /// The default margin around an inset icon, in logical pixels: the distance from the track's end.
    /// <c>InsetIcon(..., margin:)</c> overrides it per slider.
    /// </summary>
    public const float InsetIconMargin = 16;

    /// <summary>The extent used when a slider has no bounded length, in logical pixels. Ours: 200.</summary>
    public const float DefaultLength = 200;

    private static Style? s_root, s_thumb, s_valueLabel;

    /// <summary>The root focus indicator.</summary>
    public static Style Root => s_root ??= Freeze(new Style()
        .CornerRadius(MaterialShapes.Full)
        .FocusVisible(static style => style.FocusVisual()));

    /// <summary>The handle's focus indicator; the handle paints its own stateful pill.</summary>
    public static Style Thumb => s_thumb ??= Freeze(new Style()
        .FocusVisible(static style => style.FocusVisual()));

    /// <summary>
    /// The value label a slider shows while it is pressed, dragged or focused: InverseSurface behind InverseOnSurface
    /// text, from the official sliders spec's value-label configuration.
    /// </summary>
    public static Style ValueLabel => s_valueLabel ??= Freeze(new Style()
        .Background(MaterialColors.InverseSurface).Foreground(MaterialColors.InverseOnSurface)
        .CornerRadius(MaterialShapes.Small)
        .Padding(new Insets(8, 4, 8, 4))
        .TextStyle(MaterialTypography.LabelMedium));

    /// <summary>The radius of a track end that faces a handle: Compose's <c>TrackInsideCornerSize</c>.</summary>
    internal static float InsideCornerRadius => MaterialSliderMetrics.InsideCorner;

    private static Style Freeze(Style style)
    {
        style.Freeze();
        return style;
    }
}
