using Fuju.Animation;

namespace Fuju.Material;

/// <summary>Whether a search bar is showing its results.</summary>
/// <remarks>The names are the reference's <c>SearchBarValue</c>.</remarks>
public enum MaterialSearchBarValue
{
    /// <summary>The bar is its field alone.</summary>
    Collapsed,

    /// <summary>The bar shows its results.</summary>
    Expanded,
}

/// <summary>
/// A search bar's expansion, as the reference's <c>SearchBarState</c> holds it: a target the caller asks for, the value
/// the bar has reached, the progress between them, and the two moves that change it.
/// </summary>
/// <remarks>
/// The bar animates itself, so this records what was asked for and what the bar reports having reached;
/// <see cref="IsAnimating"/> is true while they differ. Passing one to <see cref="MaterialSearchBar.Create"/> gives the
/// caller that control, and the bar then expands because the state says so rather than when its field is focused.
/// </remarks>
public sealed class MaterialSearchBarState
{
    private MaterialSearchBarValue _target;
    private MaterialSearchBarValue _current;
    private float _progress;

    /// <summary>Creates a state for a bar that starts collapsed.</summary>
    /// <param name="initialValue">The value the bar starts at.</param>
    public MaterialSearchBarState(MaterialSearchBarValue initialValue = MaterialSearchBarValue.Collapsed)
    {
        _target = initialValue;
        _current = initialValue;
        _progress = initialValue == MaterialSearchBarValue.Expanded ? 1 : 0;
    }

    /// <summary>The value the bar is heading for.</summary>
    public MaterialSearchBarValue TargetValue => _target;

    /// <summary>The value the bar has reached.</summary>
    public MaterialSearchBarValue CurrentValue => _current;

    /// <summary>How far the bar is between collapsed (0) and expanded (1), as the bar last drew it.</summary>
    public float Progress => _progress;

    /// <summary>Whether the bar is still on its way to <see cref="TargetValue"/>.</summary>
    public bool IsAnimating => _target != _current;

    /// <summary>Runs whenever the target changes, with whether it is now expanded.</summary>
    internal event Action<bool>? TargetChanged;

    /// <summary>Asks the bar to show its results.</summary>
    public void Expand() => SnapTo(MaterialSearchBarValue.Expanded);

    /// <summary>Asks the bar to collapse to its field.</summary>
    public void Collapse() => SnapTo(MaterialSearchBarValue.Collapsed);

    /// <summary>Asks the bar for the other value.</summary>
    public void Toggle() => SnapTo(_target == MaterialSearchBarValue.Expanded
        ? MaterialSearchBarValue.Collapsed
        : MaterialSearchBarValue.Expanded);

    /// <summary>Asks the bar for a value.</summary>
    /// <param name="value">The value to head for; the bar animates to it unless motion is reduced.</param>
    public void SnapTo(MaterialSearchBarValue value)
    {
        // A pattern, not Enum.IsDefined: that boxes the enum, which a Native AOT binary pays for (FUJU0204).
        if (value is not (MaterialSearchBarValue.Collapsed or MaterialSearchBarValue.Expanded))
            throw new ArgumentOutOfRangeException(nameof(value), "Unknown search bar value.");
        if (_target == value)
            return;
        _target = value;
        TargetChanged?.Invoke(value == MaterialSearchBarValue.Expanded);
    }

    /// <summary>
    /// Moves the bar to a fraction of the way between collapsed and expanded, which is the reference's
    /// <c>SearchBarState.snapTo(fraction)</c>: a fraction below half leaves it heading for collapsed, at or above half for
    /// expanded, since a bar rests on a value rather than part way between them.
    /// </summary>
    /// <param name="fraction">0 at collapsed, 1 at expanded.</param>
    public void SnapTo(float fraction)
    {
        if (!float.IsFinite(fraction))
            throw new ArgumentOutOfRangeException(nameof(fraction), fraction, "The fraction must be a finite number.");
        SnapTo(Math.Clamp(fraction, 0, 1) >= 0.5f ? MaterialSearchBarValue.Expanded : MaterialSearchBarValue.Collapsed);
    }

    /// <summary>Records how far the bar has drawn itself, and settles the value once it arrives.</summary>
    /// <param name="progress">The bar's own progress, from 0 to 1.</param>
    internal void Advance(float progress)
    {
        _progress = Math.Clamp(progress, 0, 1);
        MaterialSearchBarValue reached = _target;
        if (_progress <= 0.001f)
            reached = MaterialSearchBarValue.Collapsed;
        else if (_progress >= 0.999f)
            reached = MaterialSearchBarValue.Expanded;
        else
            return;
        if (_current != reached)
            _current = reached;
    }
}
