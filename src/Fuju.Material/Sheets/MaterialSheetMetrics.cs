/// <summary>
/// A sheet's measurements: the height it leaves visible at its peek stop, the share of the height its expanded stop
/// takes, and the share of it a drag must retract before it is thrown away.
/// </summary>
/// <remarks>
/// Measurements, in the same sense as <c>MaterialSliderMetrics</c>, not switches: everything here is a length or a share
/// of the sheet's own size, so a caller changes how the sheet measures itself without changing what it does. The peek height is
/// the reference's <c>SheetDefaults.SheetPeekHeight</c>; the two shares are ours, because the pinned source settles a
/// released drag on its anchors instead of letting a sheet rest part way open.
/// </remarks>
public readonly struct MaterialSheetMetrics : IEquatable<MaterialSheetMetrics>
{
    /// <summary>The height a sheet leaves visible at its peek stop, in logical pixels, from <c>SheetPeekHeight</c>.</summary>
    public const float DefaultPeekHeight = 56;

    /// <summary>The share of the height a standard sheet takes at its expanded stop.</summary>
    public const float DefaultExpandedShare = .9f;

    /// <summary>The share of a modal sheet that a drag must retract before it is dismissed.</summary>
    public const float DefaultRetractShare = .65f;

    private readonly float _peekHeight;
    private readonly float _expandedShare;
    private readonly float _retractShare;

    /// <summary>Builds a set of measurements, all of which default to the Material ones.</summary>
    /// <param name="peekHeight">The height left visible at the peek stop, in logical pixels.</param>
    /// <param name="expandedShare">The share of the height the expanded stop takes, from .1 to 1.</param>
    /// <param name="retractShare">The share of a modal sheet a drag must retract to dismiss it, from .1 to 1.</param>
    /// <exception cref="ArgumentOutOfRangeException">A measurement is not a finite length, or a share is outside .1 to 1.</exception>
    public MaterialSheetMetrics(float? peekHeight = null, float? expandedShare = null, float? retractShare = null)
    {
        _peekHeight = peekHeight ?? DefaultPeekHeight;
        _expandedShare = expandedShare ?? DefaultExpandedShare;
        _retractShare = retractShare ?? DefaultRetractShare;
        if (!float.IsFinite(_peekHeight) || _peekHeight < 0)
            throw new ArgumentOutOfRangeException(nameof(peekHeight), _peekHeight, "The peek height must be a finite, non-negative length.");
        if (!IsShare(_expandedShare))
            throw new ArgumentOutOfRangeException(nameof(expandedShare), _expandedShare, "The expanded share must be from .1 to 1.");
        if (!IsShare(_retractShare))
            throw new ArgumentOutOfRangeException(nameof(retractShare), _retractShare, "The retract share must be from .1 to 1.");
    }

    /// <summary>The measurements a sheet uses when a caller names none.</summary>
    public static MaterialSheetMetrics Default { get; } = new(DefaultPeekHeight, DefaultExpandedShare, DefaultRetractShare);

    /// <summary>The height a sheet leaves visible at its peek stop, in logical pixels.</summary>
    public float PeekHeight => _peekHeight;

    /// <summary>The share of the height a standard sheet takes at its expanded stop.</summary>
    public float ExpandedShare => _expandedShare;

    /// <summary>The share of a modal sheet that a drag must retract before it is dismissed.</summary>
    public float RetractShare => _retractShare;

    private static bool IsShare(float value) => float.IsFinite(value) && value is >= .1f and <= 1;

    /// <summary>These measurements with the named ones replaced; the rest keep their values.</summary>
    /// <param name="peekHeight">The height left visible at the peek stop, or <see langword="null"/> to keep it.</param>
    /// <param name="expandedShare">The share of the height the expanded stop takes, or <see langword="null"/> to keep it.</param>
    /// <param name="retractShare">The share a drag must retract, or <see langword="null"/> to keep it.</param>
    public MaterialSheetMetrics With(float? peekHeight = null, float? expandedShare = null, float? retractShare = null) =>
        new(peekHeight ?? PeekHeight, expandedShare ?? ExpandedShare, retractShare ?? RetractShare);

    /// <inheritdoc/>
    public bool Equals(MaterialSheetMetrics other) =>
        PeekHeight.Equals(other.PeekHeight) && ExpandedShare.Equals(other.ExpandedShare)
        && RetractShare.Equals(other.RetractShare);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialSheetMetrics other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(PeekHeight, ExpandedShare, RetractShare);

    /// <summary>Whether two sets of measurements are the same.</summary>
    public static bool operator ==(MaterialSheetMetrics left, MaterialSheetMetrics right) => left.Equals(right);

    /// <summary>Whether two sets of measurements differ.</summary>
    public static bool operator !=(MaterialSheetMetrics left, MaterialSheetMetrics right) => !left.Equals(right);
}
