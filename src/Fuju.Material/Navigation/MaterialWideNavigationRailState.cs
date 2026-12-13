namespace Fuju.Material;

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

    /// <summary>Runs whenever the target changes, with whether it is now expanded and whether the rail animates to it.</summary>
    internal event Action<bool, bool>? TargetChanged;

    /// <summary>Runs when the rail reports the value it has reached.</summary>
    internal event Action? Settled;

    // Source: WideNavigationRailState.kt, WideNavigationRailStateImpl: expand, collapse and toggle animate to the value
    // on the default spatial spring; snapTo sets it with no animation.
    /// <summary>Asks the rail to show its labels; it animates there.</summary>
    public void Expand() => MoveTo(MaterialWideNavigationRailValue.Expanded, animate: true);

    /// <summary>Asks the rail to show its icons alone; it animates there.</summary>
    public void Collapse() => MoveTo(MaterialWideNavigationRailValue.Collapsed, animate: true);

    /// <summary>Asks the rail for the other value; it animates there.</summary>
    public void Toggle() => MoveTo(_target == MaterialWideNavigationRailValue.Expanded
        ? MaterialWideNavigationRailValue.Collapsed
        : MaterialWideNavigationRailValue.Expanded, animate: true);

    /// <summary>Sets the rail to a value at once, with no animation.</summary>
    /// <param name="value">The value the rail takes.</param>
    public void SnapTo(MaterialWideNavigationRailValue value) => MoveTo(value, animate: false);

    private void MoveTo(MaterialWideNavigationRailValue value, bool animate)
    {
        // A pattern, not Enum.IsDefined: that boxes the enum, which a Native AOT binary pays for (FUJU0204).
        if (value is not (MaterialWideNavigationRailValue.Collapsed or MaterialWideNavigationRailValue.Expanded))
            throw new ArgumentOutOfRangeException(nameof(value), "Unknown wide navigation rail value.");
        if (_target == value && (animate || _current == value))
            return;
        _target = value;
        if (TargetChanged is { } changed)
            changed(value == MaterialWideNavigationRailValue.Expanded, animate);
        else
            // No rail is listening: there is nothing to wait for.
            Reach(value);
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
