namespace Fuju.Material;

/// <summary>
/// The state of a <see cref="MaterialSwipeToDismissBox"/>, from SwipeToDismissBox.kt's <c>SwipeToDismissBoxState</c>: where the
/// row has been dragged to, where it is heading, and what it has settled on.
/// </summary>
/// <remarks>
/// The box animates itself, so this records the target the caller asks for and what the box reports having reached. Ours: the
/// reference's moves are suspending, where these ask the box to move and return; and the reference's deprecated
/// <c>confirmValueChange</c> is not offered.
/// </remarks>
public sealed class MaterialSwipeToDismissBoxState
{
    private MaterialSwipeToDismissBoxValue _target;
    private MaterialSwipeToDismissBoxValue _current;
    private MaterialSwipeToDismissBoxValue _settled;
    private float _offset;
    private float _progress;

    /// <summary>Creates the state of a box that starts in place.</summary>
    /// <param name="initialValue">The value the box starts settled on.</param>
    /// <param name="positionalThreshold">
    /// How far the row has to be dragged before letting go dismisses it, in logical pixels, from
    /// SwipeToDismissBoxDefaults.positionalThreshold's 56 dp.
    /// </param>
    public MaterialSwipeToDismissBoxState(MaterialSwipeToDismissBoxValue initialValue = MaterialSwipeToDismissBoxValue.Settled,
        float positionalThreshold = MaterialSwipeToDismissBoxDefaults.PositionalThreshold)
    {
        if (!float.IsFinite(positionalThreshold) || positionalThreshold < 0)
            throw new ArgumentOutOfRangeException(nameof(positionalThreshold), positionalThreshold,
                "The threshold is a distance and cannot be negative.");
        if (initialValue is not (MaterialSwipeToDismissBoxValue.StartToEnd
            or MaterialSwipeToDismissBoxValue.EndToStart
            or MaterialSwipeToDismissBoxValue.Settled))
        {
            // The enum is not passed to the exception: doing so boxes it, which a Native AOT binary pays for (FUJU0204).
            throw new ArgumentOutOfRangeException(nameof(initialValue), "Unknown dismiss value.");
        }

        _target = _current = _settled = initialValue;
        PositionalThreshold = positionalThreshold;
    }

    /// <summary>How far the row must be dragged before letting go dismisses it.</summary>
    public float PositionalThreshold { get; }

    /// <summary>
    /// The value the box is heading for: the one it was asked for while it animates, and the one nearest the row while it
    /// is dragged.
    /// </summary>
    // Source: AnchoredDraggable.kt, AnchoredDraggableState.targetValue: dragTarget ?: the closest anchor to the offset.
    public MaterialSwipeToDismissBoxValue TargetValue => _target;

    /// <summary>The value nearest where the row is now: it changes half way between two of them.</summary>
    public MaterialSwipeToDismissBoxValue CurrentValue => _current;

    /// <summary>The value the box has come to rest on.</summary>
    public MaterialSwipeToDismissBoxValue SettledValue => _settled;

    /// <summary>How far the row is dragged, in logical pixels, positive towards the reading direction's end.</summary>
    public float Offset => _offset;

    /// <summary>
    /// How much of the way from <see cref="SettledValue"/> to <see cref="TargetValue"/> the row is, from 0 to 1; 1 while
    /// the two are the same, which they are until a drag passes half way. <see cref="Offset"/> is the distance itself.
    /// </summary>
    // Source: AnchoredDraggable.kt, AnchoredDraggableState.progress, which SwipeToDismissBoxState.progress returns.
    public float Progress => _progress;

    /// <summary>
    /// The direction the row is being or has been dragged, or <see cref="MaterialSwipeToDismissBoxValue.Settled"/> while it is
    /// in place; what a background shows its action for.
    /// </summary>
    public MaterialSwipeToDismissBoxValue DismissDirection => _offset == 0
        ? MaterialSwipeToDismissBoxValue.Settled
        : _offset > 0
            ? MaterialSwipeToDismissBoxValue.StartToEnd
            : MaterialSwipeToDismissBoxValue.EndToStart;

    /// <summary>Whether the box is still on its way to <see cref="TargetValue"/>.</summary>
    public bool IsAnimating => _target != _settled;

    /// <summary>Asks the box to settle in place, animating back.</summary>
    // Source: SwipeToDismissBox.kt, SwipeToDismissBoxState.reset: animateTo(Settled).
    public void Reset() => Request(MaterialSwipeToDismissBoxValue.Settled, animate: true);

    /// <summary>Asks the box to dismiss in the direction given, animating out.</summary>
    /// <param name="direction">The direction to dismiss in; <see cref="MaterialSwipeToDismissBoxValue.Settled"/> puts it back.</param>
    // Source: SwipeToDismissBox.kt, SwipeToDismissBoxState.dismiss: animateTo(direction).
    public void Dismiss(MaterialSwipeToDismissBoxValue direction) => Request(direction, animate: true);

    /// <summary>Puts the box on a value at once, without an animation.</summary>
    /// <param name="value">The value to rest on.</param>
    // Source: SwipeToDismissBox.kt, SwipeToDismissBoxState.snapTo: "Set the state without any animation".
    public void SnapTo(MaterialSwipeToDismissBoxValue value) => Request(value, animate: false);

    private void Request(MaterialSwipeToDismissBoxValue value, bool animate)
    {
        // A pattern, not Enum.IsDefined: that boxes the enum, which a Native AOT binary pays for (FUJU0204).
        if (value is not (MaterialSwipeToDismissBoxValue.StartToEnd
            or MaterialSwipeToDismissBoxValue.EndToStart
            or MaterialSwipeToDismissBoxValue.Settled))
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Unknown dismiss value.");
        }

        if (animate && _target == value)
            return;
        _target = value;
        if (TargetChanged is { } changed)
            changed(animate);
        else
            _current = _settled = value; // No box shows the state: it rests where it was asked to.
    }

    /// <summary>The box names the value it heads for itself: the one nearest a dragged row, or the one a release chose.</summary>
    internal void SetTarget(MaterialSwipeToDismissBoxValue value) => _target = value;

    /// <summary>
    /// The caller asked for a change, raised with whether the box animates to it; the box reads <see cref="TargetValue"/>
    /// for which. A delegate does not carry the enum itself, since that boxes it (FUJU0205).
    /// </summary>
    internal event Action<bool>? TargetChanged;

    /// <summary>Records where the box has drawn itself, which the box calls as it moves.</summary>
    internal void Advance(float offset, float progress, MaterialSwipeToDismissBoxValue current,
        MaterialSwipeToDismissBoxValue settled)
    {
        _offset = offset;
        _progress = Math.Clamp(progress, 0, 1);
        _current = current;
        _settled = settled;
    }
}

