namespace Fuju.Material;

/// <summary>A standard bottom sheet's measurements: the height it leaves visible at its partially expanded anchor.</summary>
/// <remarks>
/// The peek height is the reference's <c>sheetPeekHeight</c> argument of <c>BottomSheetScaffold</c>. The other anchors are
/// not measurements: an expanded sheet is as tall as its content, and a released drag settles on the thresholds
/// <c>SheetDefaults.kt</c> fixes.
/// </remarks>
public readonly struct MaterialSheetMetrics : IEquatable<MaterialSheetMetrics>
{
    /// <summary>The height a sheet leaves visible at its peek stop, in logical pixels.</summary>
    // Source: SheetDefaults.kt, BottomSheetDefaults.SheetPeekHeight: 56.dp.
    public const float DefaultPeekHeight = 56;

    private readonly float? _peekHeight;

    /// <summary>Builds a set of measurements.</summary>
    /// <param name="peekHeight">The height left visible at the peek stop, in logical pixels; 56 when omitted.</param>
    /// <exception cref="ArgumentOutOfRangeException">The peek height is not a finite, non-negative length.</exception>
    public MaterialSheetMetrics(float? peekHeight = null)
    {
        _peekHeight = peekHeight ?? DefaultPeekHeight;
        if (!float.IsFinite(_peekHeight.Value) || _peekHeight < 0)
            throw new ArgumentOutOfRangeException(nameof(peekHeight), _peekHeight, "The peek height must be a finite, non-negative length.");
    }

    /// <summary>The measurements a sheet uses when a caller names none.</summary>
    public static MaterialSheetMetrics Default { get; } = new(DefaultPeekHeight);

    /// <summary>The height a sheet leaves visible at its peek stop, in logical pixels.</summary>
    public float PeekHeight => _peekHeight ?? DefaultPeekHeight;

    /// <summary>These measurements with the named ones replaced; the rest keep their values.</summary>
    /// <param name="peekHeight">The height left visible at the peek stop, or <see langword="null"/> to keep it.</param>
    public MaterialSheetMetrics With(float? peekHeight = null) => new(peekHeight ?? PeekHeight);

    /// <inheritdoc/>
    public bool Equals(MaterialSheetMetrics other) => PeekHeight.Equals(other.PeekHeight);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialSheetMetrics other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => PeekHeight.GetHashCode();

    /// <summary>Whether two sets of measurements are the same.</summary>
    public static bool operator ==(MaterialSheetMetrics left, MaterialSheetMetrics right) => left.Equals(right);

    /// <summary>Whether two sets of measurements differ.</summary>
    public static bool operator !=(MaterialSheetMetrics left, MaterialSheetMetrics right) => !left.Equals(right);
}
