namespace Fuju.Material;

/// <summary>
/// The Material 3 Expressive slider size scale. The pinned Compose 1.5.0 source ships one size — the 16 dp track with a
/// 44 by 4 dp handle — which is <see cref="XSmall"/> here; the larger sizes follow the official sliders spec's
/// Expressive track heights 16/24/40/56/96 dp, handle heights 44/44/52/68/108 dp and track corner radii 8/8/12/16/28 dp.
/// </summary>
public enum MaterialSliderSize : byte
{
    /// <summary>The default: a 16 dp track, a 44 dp handle and an 8 dp track corner.</summary>
    XSmall = 0,

    /// <summary>A 24 dp track, a 44 dp handle and an 8 dp track corner.</summary>
    Small = 1,

    /// <summary>A 40 dp track, a 52 dp handle and a 12 dp track corner.</summary>
    Medium = 2,

    /// <summary>A 56 dp track, a 68 dp handle and a 16 dp track corner.</summary>
    Large = 3,

    /// <summary>A 96 dp track, a 108 dp handle and a 28 dp track corner: a hero control.</summary>
    XLarge = 4,
}

/// <summary>One size's slider geometry, in logical pixels.</summary>
public readonly struct MaterialSliderMetrics
{
    /// <summary>The width of a handle across the track, and its narrow pressed or focused width.</summary>
    public const float HandleWidth = 4;

    /// <summary>The handle's width while pressed, focused or dragged.</summary>
    public const float FocusHandleWidth = 2;

    /// <summary>The gap between a handle and the track, from <c>SliderTokens.ActiveHandleLeadingSpace</c>.</summary>
    public const float ThumbTrackGap = 6;

    /// <summary>The diameter of a stop mark, from <c>SliderTokens.StopSize</c>.</summary>
    public const float StopSize = 4;

    /// <summary>The radius of a track end that faces a handle, from <c>Slider.kt</c>'s <c>TrackInsideCornerSize</c>.</summary>
    public const float InsideCorner = 2;

    /// <summary>The minimum interactive height of a horizontal slider.</summary>
    public const float MinimumTarget = 48;

    private MaterialSliderMetrics(float trackHeight, float handleLength, float trackCorner)
    {
        TrackHeight = trackHeight;
        HandleLength = handleLength;
        TrackCorner = trackCorner;
    }

    /// <summary>The track's thickness across the slider.</summary>
    public float TrackHeight { get; }

    /// <summary>The handle's length along the track.</summary>
    public float HandleLength { get; }

    /// <summary>The track's own corner radius at an end that faces away from a handle.</summary>
    public float TrackCorner { get; }

    /// <summary>The slider's height, horizontal: the handle must fit inside the minimum target.</summary>
    public float TargetHeight => MathF.Max(MinimumTarget, HandleLength);

    /// <summary>The metrics of a size.</summary>
    public static MaterialSliderMetrics For(MaterialSliderSize size) => size switch
    {
        MaterialSliderSize.Small => new MaterialSliderMetrics(24, 44, 8),
        MaterialSliderSize.Medium => new MaterialSliderMetrics(40, 52, 12),
        MaterialSliderSize.Large => new MaterialSliderMetrics(56, 68, 16),
        MaterialSliderSize.XLarge => new MaterialSliderMetrics(96, 108, 28),
        _ => new MaterialSliderMetrics(16, 44, 8),
    };
}
