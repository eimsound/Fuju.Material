using Fuju.Styling;

namespace Fuju.Material;

/// <summary>The shared geometry and styles of Material 3 Expressive sliders.</summary>
public static class MaterialSliderStyles
{
    // Source: androidx.compose.material3 1.5.0, tokens/SliderTokens.kt: active and inactive track height, handle width and height, stop size, handle leading space; Slider.kt's minimum interactive component size, TrackInsideCornerSize and the corner size the track reports as half its height.
    /// <summary>The active and inactive track height, in logical pixels.</summary>
    public const float TrackHeight = 16;
    /// <summary>The horizontal handle width, in logical pixels: the handle's thickness.</summary>
    public const float HandleWidth = 4;
    /// <summary>The handle's length, in logical pixels.</summary>
    public const float HandleHeight = 44;
    /// <summary>The handle width while pressed or focused, in logical pixels.</summary>
    public const float FocusHandleWidth = 2;
    /// <summary>The gap between a handle and the track, in logical pixels.</summary>
    public const float ThumbTrackGap = 6;
    /// <summary>The diameter of each stop mark, in logical pixels.</summary>
    public const float StopSize = 4;
    /// <summary>The minimum interactive target height of a horizontal slider, in logical pixels.</summary>
    public const float TargetHeight = 48;
    /// <summary>The radius of the track's own ends, in logical pixels: half its height, <c>ShapeKeyTokens.CornerFull</c>.</summary>
    public const float TrackCornerRadius = TrackHeight / 2;
    /// <summary>The radius of a track end that faces a handle, in logical pixels: Compose's <c>TrackInsideCornerSize</c>.</summary>
    public const float InsideCornerRadius = 2;
    /// <summary>The extent used when a slider has no bounded length, in logical pixels. Ours: 200.</summary>
    public const float DefaultLength = 200;

    /// <summary>The gap between a value label and the track, in logical pixels.</summary>
    public const float ValueLabelGap = 4;

    /// <summary>
    /// The default margin around an inset icon, in logical pixels: the distance from the track's end and from the track's
    /// edges. <c>InsetIcon(..., margin:)</c> overrides it per slider; a larger margin shrinks the glyph to keep it inside
    /// the track.
    /// </summary>
    public const float InsetIconMargin = 8;

    private static Style? s_root, s_thumb, s_valueLabel;

    // Source: SliderTokens.kt, FocusHandleWidth and PressedHandleWidth (2 dp); HoverHandleWidth and HandleWidth (4 dp).

    /// <summary>The root focus indicator.</summary>
    public static Style Root => s_root ??= Freeze(new Style().CornerRadius(MaterialShapes.Full).FocusVisible(static s => s.FocusVisual()));

    /// <summary>The thumb focus indicator; the thumb paints its own stateful pill.</summary>
    public static Style Thumb => s_thumb ??= Freeze(new Style()
        .FocusVisible(static s => s.FocusVisual()));

    /// <summary>
    /// The value label a slider shows while it is pressed, dragged or focused: InverseSurface behind InverseOnSurface
    /// text, from the official sliders spec's value-label configuration.
    /// </summary>
    public static Style ValueLabel => s_valueLabel ??= Freeze(new Style()
        .Background(MaterialColors.InverseSurface).Foreground(MaterialColors.InverseOnSurface)
        .CornerRadius(MaterialShapes.Small)
        .Padding(new Insets(8, 4, 8, 4))
        .TextStyle(MaterialTypography.LabelMedium));

    // The track itself is painted by the slider node, which draws its segments, stop marks and ticks with the corner
    // radii Compose's default track uses; there is no single style for a shape that changes per segment.

    private static Style Freeze(Style style) { style.Freeze(); return style; }
}
