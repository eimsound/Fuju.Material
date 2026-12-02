using Fuju.Styling;

namespace Fuju.Material;

/// <summary>The shared geometry and styles of Material 3 Expressive sliders.</summary>
public static class MaterialSliderStyles
{
    // Source: androidx.compose.material3 1.5.0, tokens/SliderTokens.kt: active and inactive track height, handle width and height, stop size, handle leading space; Slider.kt's minimum interactive component size.
    /// <summary>The active and inactive track height, in logical pixels.</summary>
    public const float TrackHeight = 16;
    /// <summary>The horizontal handle width, in logical pixels.</summary>
    public const float HandleWidth = 4;
    /// <summary>The horizontal handle height, in logical pixels.</summary>
    public const float HandleHeight = 44;
    /// <summary>The handle width while pressed or focused, in logical pixels.</summary>
    public const float FocusHandleWidth = 2;
    /// <summary>The gap between a handle and the track, in logical pixels.</summary>
    public const float ThumbTrackGap = 6;
    /// <summary>The diameter of each stop mark, in logical pixels.</summary>
    public const float StopSize = 4;
    /// <summary>The minimum interactive target height, in logical pixels.</summary>
    public const float TargetHeight = 48;
    /// <summary>The width used when a horizontal slider has no bounded width. Ours: 200 logical pixels.</summary>
    public const float DefaultWidth = 200;

    private static Style? s_root, s_track, s_active, s_thumb;

    // Source: SliderTokens.kt, FocusHandleWidth and PressedHandleWidth (2 dp); HoverHandleWidth and HandleWidth (4 dp).

    /// <summary>The root focus indicator.</summary>
    public static Style Root => s_root ??= Freeze(new Style().CornerRadius(MaterialShapes.Full).FocusVisible(static s => s.FocusVisual()));

    /// <summary>The rounded inactive track.</summary>
    public static Style Track => s_track ??= Freeze(new Style().Background(MaterialSliderTokens.Inactive).CornerRadius(8) // Source: ShapeKeyTokens.CornerFull, half the 16 dp track.
        .Disabled(s => s.Background(MaterialSliderTokens.DisabledInactive)));
    /// <summary>The rounded active segment.</summary>
    public static Style ActiveTrack => s_active ??= Freeze(new Style().Background(MaterialSliderTokens.Active).CornerRadius(8) // Source: ShapeKeyTokens.CornerFull, half the 16 dp track.
        .Disabled(s => s.Background(MaterialSliderTokens.DisabledActive)));
    /// <summary>The thumb focus indicator; the thumb paints its own stateful pill.</summary>
    public static Style Thumb => s_thumb ??= Freeze(new Style()
        .FocusVisible(static s => s.FocusVisual()));

    private static Style Freeze(Style style) { style.Freeze(); return style; }
}
