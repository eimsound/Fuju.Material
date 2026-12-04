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

/// <summary>
/// One slider's geometry, in logical pixels: the track's thickness, the handle's length and the track's corner. A size
/// gives one whole set (<see cref="For"/>); a slider that needs a measurement of its own takes a copy with that value
/// changed, <c>MaterialSliderMetrics.For(MaterialSliderSize.Medium).With(handleLength: 60)</c>, so every other part keeps
/// following the size it started from.
/// </summary>
public readonly struct MaterialSliderMetrics : IEquatable<MaterialSliderMetrics>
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

    /// <summary>The gap between a value label and the track, in logical pixels.</summary>
    public const float ValueLabelGap = 4;

    /// <summary>
    /// The margin around an inset icon, in logical pixels: its distance from the track's end.
    /// <c>InsetIcon(..., margin:)</c> overrides it per slider.
    /// </summary>
    public const float InsetIconMargin = 16;

    /// <summary>The extent used when a slider has no bounded length, in logical pixels. Ours: 200.</summary>
    public const float DefaultLength = 200;

    /// <summary>Builds a geometry from its three measurements.</summary>
    /// <param name="trackHeight">The track's thickness across the slider.</param>
    /// <param name="handleLength">The handle's length along the track.</param>
    /// <param name="trackCorner">The track's corner radius at an end that faces away from a handle.</param>
    /// <exception cref="ArgumentOutOfRangeException">A measurement is not a finite, positive length.</exception>
    public MaterialSliderMetrics(float trackHeight, float handleLength, float trackCorner)
    {
        if (!IsLength(trackHeight))
            throw new ArgumentOutOfRangeException(nameof(trackHeight), trackHeight, "The track height must be a finite, positive length.");
        if (!IsLength(handleLength))
            throw new ArgumentOutOfRangeException(nameof(handleLength), handleLength, "The handle length must be a finite, positive length.");
        if (!float.IsFinite(trackCorner) || trackCorner < 0)
            throw new ArgumentOutOfRangeException(nameof(trackCorner), trackCorner, "The track corner must be a finite, non-negative length.");
        TrackHeight = trackHeight;
        HandleLength = handleLength;
        TrackCorner = trackCorner;
    }

    /// <summary>The track's thickness across the slider.</summary>
    public float TrackHeight { get; init; }

    /// <summary>The handle's length along the track.</summary>
    public float HandleLength { get; init; }

    /// <summary>The track's own corner radius at an end that faces away from a handle.</summary>
    public float TrackCorner { get; init; }

    /// <summary>The slider's height, horizontal: the handle must fit inside the minimum target.</summary>
    public float TargetHeight => MathF.Max(MinimumTarget, HandleLength);

    private static bool IsLength(float value) => float.IsFinite(value) && value > 0;

    /// <summary>This geometry with the measurements named replaced; the rest keep their values.</summary>
    /// <param name="trackHeight">The track's thickness across the slider, or <see langword="null"/> to keep it.</param>
    /// <param name="handleLength">The handle's length along the track, or <see langword="null"/> to keep it.</param>
    /// <param name="trackCorner">The track's corner radius, or <see langword="null"/> to keep it.</param>
    public MaterialSliderMetrics With(float? trackHeight = null, float? handleLength = null, float? trackCorner = null) =>
        new(trackHeight ?? TrackHeight, handleLength ?? HandleLength, trackCorner ?? TrackCorner);

    /// <inheritdoc/>
    public bool Equals(MaterialSliderMetrics other) =>
        TrackHeight.Equals(other.TrackHeight) && HandleLength.Equals(other.HandleLength)
        && TrackCorner.Equals(other.TrackCorner);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialSliderMetrics other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(TrackHeight, HandleLength, TrackCorner);

    /// <summary>Whether two geometries are the same measurements.</summary>
    public static bool operator ==(MaterialSliderMetrics left, MaterialSliderMetrics right) => left.Equals(right);

    /// <summary>Whether two geometries differ in any measurement.</summary>
    public static bool operator !=(MaterialSliderMetrics left, MaterialSliderMetrics right) => !left.Equals(right);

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
