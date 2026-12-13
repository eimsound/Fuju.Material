using Fuju.Styling;
using static Fuju.Material.MaterialStyle;

namespace Fuju.Material;

/// <summary>
/// The styles a slider's parts share. Every geometric value belongs to <see cref="MaterialSliderMetrics"/>, which one size
/// carries; nothing here repeats those numbers, so a size and the parts that draw it cannot drift apart.
/// </summary>
public static class MaterialSliderStyles
{
    private static Style? s_root, s_thumb, s_valueLabel;

    // Source: Slider.kt, SliderImpl: a slider draws no focus indication of its own around itself. Its handle narrows
    // while it has the focus, and under the inset-ring theme configuration the ring goes around the handle; the track
    // node draws both.
    /// <summary>The slider's own style: its shape, and no focus visual.</summary>
    public static Style Root => s_root ??= Freeze(new Style()
        .CornerRadius(MaterialCorners.Full));

    /// <summary>The handle's style; the track node paints the handle's pill and its focus ring.</summary>
    public static Style Thumb => s_thumb ??= Freeze(new Style());

    /// <summary>
    /// The value label a slider shows while it is pressed, dragged or focused by the keyboard: a plain tooltip's
    /// surface, InverseSurface behind InverseOnSurface text.
    /// </summary>
    // Source: Tooltip.kt, PlainTooltip, PlainTooltipContentPadding; PlainTooltipTokens.kt, ContainerShape,
    // SupportingTextFont. SliderTokens.kt's ValueIndicator tokens are read by no component.
    public static Style ValueLabel => s_valueLabel ??= Freeze(new Style()
        .Background(MaterialColors.InverseSurface).Foreground(MaterialColors.InverseOnSurface)
        .CornerRadius(MaterialCorners.ExtraSmall)
        .Padding(new Insets(8, 4, 8, 4))
        .TextStyle(MaterialTypography.BodySmall));

}
