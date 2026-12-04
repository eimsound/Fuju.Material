namespace Fuju.Material;

/// <summary>
/// A standard sheet's state: the stop it rests at (<see cref="MaterialSheetValue"/>), how far it is between its peek
/// height and its expanded stop, and whether it is out of the way.
/// </summary>
public sealed class MaterialBottomSheetState
{
    private float _fraction;
    private bool _hidden;

    /// <summary>Creates the state of a standard sheet.</summary>
    /// <param name="allowHidden">
    /// Whether the sheet may be <see cref="MaterialSheetValue.Hidden"/>, which the reference calls
    /// <c>skipHiddenState</c> the other way round: <see langword="true"/> unless a sheet is never out of the way.
    /// </param>
    public MaterialBottomSheetState(bool allowHidden = true) => AllowHidden = allowHidden;

    /// <summary>Whether <see cref="MaterialSheetValue.Hidden"/> is one of this sheet's stops.</summary>
    public bool AllowHidden { get; }

    /// <summary>Where the sheet rests: hidden, somewhere between its peek height and its expanded stop, or fully open.</summary>
    public MaterialSheetValue Value =>
        _hidden ? MaterialSheetValue.Hidden
        : _fraction >= 1 - 0.0005f ? MaterialSheetValue.Expanded
        : MaterialSheetValue.PartiallyExpanded;

    /// <summary>
    /// How far the sheet is between its peek stop (0) and its expanded stop (1). A drag leaves it wherever it is
    /// released, so this is not always 0 or 1.
    /// </summary>
    public float Fraction => _fraction;

    /// <summary>Whether the sheet is nearer its expanded stop than its peek stop, which decides what a tap does.</summary>
    public bool IsExpanded => !_hidden && _fraction >= 0.5f;

    /// <summary>Runs whenever <see cref="Fraction"/> changes, for the height the sheet draws while it is dragged.</summary>
    internal event Action<float>? FractionChanged;

    /// <summary>Runs when the sheet leaves for, or returns from, being out of the way.</summary>
    internal event Action<bool>? HiddenChanged;

    /// <summary>Moves the sheet to a fraction of the way between its stops, which is how a drag resizes it.</summary>
    /// <param name="fraction">0 at the peek stop, 1 at the expanded one.</param>
    public void SetFraction(float fraction)
    {
        fraction = Math.Clamp(fraction, 0, 1);
        if (MathF.Abs(fraction - _fraction) < 0.0005f)
            return;
        _fraction = fraction;
        FractionChanged?.Invoke(fraction);
    }

    /// <summary>
    /// Moves the sheet to a named stop: hidden takes it out of the way, partially expanded returns it to its peek height,
    /// and expanded opens it fully. Each is animated, and the stops are the anchors the reference names.
    /// </summary>
    /// <param name="value">The stop to rest at.</param>
    /// <returns><see langword="false"/> when the stop is hidden and <see cref="AllowHidden"/> is false.</returns>
    public bool SetValue(MaterialSheetValue value)
    {
        switch (value)
        {
            case MaterialSheetValue.Hidden:
                if (!AllowHidden)
                    return false;
                SetHidden(true);
                return true;
            case MaterialSheetValue.Expanded:
                SetHidden(false);
                SetFraction(1);
                return true;
            default:
                SetHidden(false);
                SetFraction(0);
                return true;
        }
    }

    /// <summary>Changes the selected stop.</summary>
    /// <param name="expanded">Whether the sheet settles at its expanded stop.</param>
    public void SetExpanded(bool expanded) => SetValue(expanded ? MaterialSheetValue.Expanded : MaterialSheetValue.PartiallyExpanded);

    /// <summary>Switches between the peek and expanded stops, returning a hidden sheet to its expanded stop.</summary>
    public void Toggle() => SetExpanded(_hidden || !IsExpanded);

    private void SetHidden(bool hidden)
    {
        if (_hidden == hidden)
            return;
        _hidden = hidden;
        HiddenChanged?.Invoke(hidden);
    }
}
