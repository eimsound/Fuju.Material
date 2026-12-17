
namespace Fuju.Material;

/// <summary>
/// A search bar's expansion, as the reference's <c>SearchBarState</c> holds it: the value it is heading for, the value it
/// has reached, the progress between them, and the moves that change it.
/// </summary>
/// <remarks>
/// <para>
/// Source: SearchBar.kt, SearchBarState. <see cref="Expand"/> and <see cref="Collapse"/> are its
/// <c>animateToExpanded</c> and <c>animateToCollapsed</c>, <see cref="SnapTo(float)"/> its <c>snapTo</c>;
/// <see cref="CurrentValue"/> turns to expanded once the progress passes 0.02, the tolerance the reference allows a
/// spring, and the expanded surface is on screen exactly while it is.
/// </para>
/// <para>
/// Ours: the springs belong to the bar's form rather than to the state (the reference passes them to
/// <c>rememberSearchBarState</c>, <c>rememberSearchBarWithGapState</c> and <c>rememberContainedSearchBarState</c>), so one
/// kind of state serves every form. The properties are tracked, so a binding that reads them follows the bar. A state
/// drives one mounted bar at a time; with none it takes each value at once.
/// </para>
/// </remarks>
public sealed class MaterialSearchBarState
{
    // Source: SearchBar.kt, SearchBarState.currentValue, "tolerance for spring anim".
    internal const float ExpandedThreshold = 0.02f;

    // A flag rather than the enum: a Signal of an enum boxes it (FUJU0204).
    private readonly Signal<bool> _expanding;
    private readonly Signal<float> _progress;
    private readonly Signal<float> _rest;

    /// <summary>Creates a state.</summary>
    /// <param name="initialValue">The value the bar starts at.</param>
    public MaterialSearchBarState(MaterialSearchBarValue initialValue = MaterialSearchBarValue.Collapsed)
    {
        Validate(initialValue);
        _rest = new Signal<float>(initialValue == MaterialSearchBarValue.Expanded ? 1 : 0);
        _expanding = new Signal<bool>(initialValue == MaterialSearchBarValue.Expanded);
        _progress = new Signal<float>(_rest.Peek());
    }

    /// <summary>The value the bar is heading for.</summary>
    public MaterialSearchBarValue TargetValue => _expanding.Value
        ? MaterialSearchBarValue.Expanded
        : MaterialSearchBarValue.Collapsed;

    /// <summary>
    /// The value the bar has reached: expanded as soon as its progress is past 0.02, collapsed at or below it.
    /// </summary>
    public MaterialSearchBarValue CurrentValue => _progress.Value <= ExpandedThreshold
        ? MaterialSearchBarValue.Collapsed
        : MaterialSearchBarValue.Expanded;

    /// <summary>How far the bar is between collapsed (0) and expanded (1).</summary>
    public float Progress => Math.Clamp(_progress.Value, 0, 1);

    /// <summary>Whether the bar is still on its way to where it was last sent.</summary>
    public bool IsAnimating => _progress.Value != _rest.Value;

    /// <summary>Whether the target is expanded, read without tracking.</summary>
    internal bool TargetsExpanded => _expanding.Peek();

    /// <summary>The progress as the spring has it, which may pass either end, read without tracking.</summary>
    internal float RawProgress => _progress.Peek();

    /// <summary>The mounted bar's answer to <see cref="Expand"/> and <see cref="Collapse"/>.</summary>
    internal Action<bool>? Animate { get; set; }

    /// <summary>The mounted bar's answer to <see cref="SnapTo(float)"/>.</summary>
    internal Action<float>? Snap { get; set; }

    /// <summary>Animates the bar to its expanded surface.</summary>
    public void Expand() => AnimateTo(MaterialSearchBarValue.Expanded);

    /// <summary>Animates the bar back to its field.</summary>
    public void Collapse() => AnimateTo(MaterialSearchBarValue.Collapsed);

    /// <summary>Animates the bar to the other value.</summary>
    public void Toggle() => AnimateTo(TargetsExpanded ? MaterialSearchBarValue.Collapsed : MaterialSearchBarValue.Expanded);

    /// <summary>Puts the bar at a value at once, without animating.</summary>
    /// <param name="value">The value to rest on.</param>
    public void SnapTo(MaterialSearchBarValue value)
    {
        Validate(value);
        SnapTo(value == MaterialSearchBarValue.Expanded ? 1f : 0f);
    }

    /// <summary>
    /// Puts the bar at a fraction of the way between collapsed and expanded at once, and leaves it there, which is the
    /// reference's <c>SearchBarState.snapTo(fraction)</c>.
    /// </summary>
    /// <param name="fraction">0 at collapsed, 1 at expanded.</param>
    public void SnapTo(float fraction)
    {
        if (!float.IsFinite(fraction))
            throw new ArgumentOutOfRangeException(nameof(fraction), fraction, "The fraction must be a finite number.");
        fraction = Math.Clamp(fraction, 0, 1);
        _rest.Value = fraction;
        // Source: SearchBar.kt, SearchBarState.targetValue: expanded only when the animation's target is exactly 1.
        _expanding.Value = fraction >= 1;
        if (Snap is { } bar)
            bar(fraction);
        else
            _progress.Value = fraction;
    }

    /// <summary>Records how far the bar has drawn itself.</summary>
    /// <param name="progress">The bar's own progress, as its spring has it.</param>
    internal void Advance(float progress) => _progress.Value = progress;

    // Ours: the window owns the springs. When the bar leaves mid-animation no clock will
    // advance this value again. Keep its destination, including a caller's fractional snap.
    internal void Detach()
    {
        Animate = null;
        Snap = null;
        _progress.Value = _rest.Peek();
    }

    private void AnimateTo(MaterialSearchBarValue value)
    {
        _rest.Value = value == MaterialSearchBarValue.Expanded ? 1 : 0;
        _expanding.Value = value == MaterialSearchBarValue.Expanded;
        if (Animate is { } bar)
            bar(value == MaterialSearchBarValue.Expanded);
        else
            _progress.Value = _rest.Peek();
    }

    private static void Validate(MaterialSearchBarValue value)
    {
        // A pattern, not Enum.IsDefined: that boxes the enum, which a Native AOT binary pays for (FUJU0204).
        if (value is not (MaterialSearchBarValue.Collapsed or MaterialSearchBarValue.Expanded))
            throw new ArgumentOutOfRangeException(nameof(value), "Unknown search bar value.");
    }
}
