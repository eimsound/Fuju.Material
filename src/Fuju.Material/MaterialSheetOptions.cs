/// <summary>How a sheet measures itself, and how far a drag retracts it before it is thrown away.</summary>
/// <remarks>
/// The peek height is the reference's <c>SheetDefaults.SheetPeekHeight</c>. The two shares are ours: the pinned source
/// settles a released drag on its anchors instead of letting a sheet rest part way open, so this package states its own
/// numbers and lets a caller set them.
/// </remarks>
public readonly struct MaterialSheetOptions : IEquatable<MaterialSheetOptions>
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
    public MaterialSheetOptions(float? peekHeight = null, float? expandedShare = null, float? retractShare = null)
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
    public static MaterialSheetOptions Default { get; } = new(DefaultPeekHeight, DefaultExpandedShare, DefaultRetractShare);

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
    public MaterialSheetOptions With(float? peekHeight = null, float? expandedShare = null, float? retractShare = null) =>
        new(peekHeight ?? PeekHeight, expandedShare ?? ExpandedShare, retractShare ?? RetractShare);

    /// <inheritdoc/>
    public bool Equals(MaterialSheetOptions other) =>
        PeekHeight.Equals(other.PeekHeight) && ExpandedShare.Equals(other.ExpandedShare)
        && RetractShare.Equals(other.RetractShare);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialSheetOptions other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(PeekHeight, ExpandedShare, RetractShare);

    /// <summary>Whether two sets of measurements are the same.</summary>
    public static bool operator ==(MaterialSheetOptions left, MaterialSheetOptions right) => left.Equals(right);

    /// <summary>Whether two sets of measurements differ.</summary>
    public static bool operator !=(MaterialSheetOptions left, MaterialSheetOptions right) => !left.Equals(right);
}
