namespace Fuju.Material;

/// <summary>Whether a wide navigation rail is showing its labels or its icons alone.</summary>
/// <remarks>The names are the reference's <c>WideNavigationRailValue</c>.</remarks>
public enum MaterialWideNavigationRailValue
{
    /// <summary>The rail is 96 pixels wide and stands on the surface role.</summary>
    Collapsed,

    /// <summary>The rail spans 220 to 360 pixels, on the surface-container role with a large corner.</summary>
    Expanded,
}

/// <summary>
/// A wide navigation rail's expand and collapse, as the reference's <c>WideNavigationRailState</c> holds it: a target
/// the caller asks for and a value the rail has reached.
/// </summary>
/// <remarks>
/// The rail animates between the two itself, so this object only records what was asked for and what the rail has
/// settled on; <see cref="IsAnimating"/> is true while they differ.
/// </remarks>
public sealed class MaterialWideNavigationRailState
{
    private MaterialWideNavigationRailValue _target;
    private MaterialWideNavigationRailValue _current;

    /// <summary>Creates a state for a rail that starts collapsed.</summary>
    /// <param name="value">The value the rail starts at.</param>
    public MaterialWideNavigationRailState(MaterialWideNavigationRailValue value = MaterialWideNavigationRailValue.Collapsed)
    {
        _target = value;
        _current = value;
    }

    /// <summary>The value the rail is heading for.</summary>
    public MaterialWideNavigationRailValue TargetValue => _target;

    /// <summary>The value the rail has reached.</summary>
    public MaterialWideNavigationRailValue CurrentValue => _current;

    /// <summary>Whether the rail is still on its way to <see cref="TargetValue"/>.</summary>
    public bool IsAnimating => _target != _current;

    /// <summary>Runs whenever the target changes, with whether it is now expanded.</summary>
    internal event Action<bool>? TargetChanged;

    /// <summary>Runs when the rail reports the value it has reached.</summary>
    internal event Action? Settled;

    /// <summary>Asks the rail to show its labels.</summary>
    public void Expand() => SnapTo(MaterialWideNavigationRailValue.Expanded);

    /// <summary>Asks the rail to show its icons alone.</summary>
    public void Collapse() => SnapTo(MaterialWideNavigationRailValue.Collapsed);

    /// <summary>Asks the rail for the other value.</summary>
    public void Toggle() => SnapTo(_target == MaterialWideNavigationRailValue.Expanded
        ? MaterialWideNavigationRailValue.Collapsed
        : MaterialWideNavigationRailValue.Expanded);

    /// <summary>Asks the rail for a value.</summary>
    /// <param name="value">The value to head for; the rail animates to it unless motion is reduced.</param>
    public void SnapTo(MaterialWideNavigationRailValue value)
    {
        // A pattern, not Enum.IsDefined: that boxes the enum, which a Native AOT binary pays for (FUJU0204).
        if (value is not (MaterialWideNavigationRailValue.Collapsed or MaterialWideNavigationRailValue.Expanded))
            throw new ArgumentOutOfRangeException(nameof(value), "Unknown wide navigation rail value.");
        if (_target == value)
            return;
        _target = value;
        TargetChanged?.Invoke(value == MaterialWideNavigationRailValue.Expanded);
    }

    /// <summary>Records the value the rail has reached.</summary>
    /// <param name="value">The value the rail settled on.</param>
    internal void Reach(MaterialWideNavigationRailValue value)
    {
        if (_current == value)
            return;
        _current = value;
        Settled?.Invoke();
    }
}
