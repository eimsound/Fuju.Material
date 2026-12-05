namespace Fuju.Material;

/// <summary>
/// The state of a <see cref="MaterialSwipeToDismissBox"/>, from SwipeToDismissBox.kt's <c>SwipeToDismissBoxState</c>: where the
/// row has been dragged to, where it is heading, and what it has settled on.
/// </summary>
/// <remarks>
/// The box animates itself, so this records the target the caller asks for and what the box reports having reached. Ours: the
/// reference's moves are suspending, where these ask the box to start its own animation and return.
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

    /// <summary>The value the box is heading for.</summary>
    public MaterialSwipeToDismissBoxValue TargetValue => _target;

    /// <summary>The value nearest where the row is now.</summary>
    public MaterialSwipeToDismissBoxValue CurrentValue => _current;

    /// <summary>The value the box has come to rest on.</summary>
    public MaterialSwipeToDismissBoxValue SettledValue => _settled;

    /// <summary>How far the row is dragged, in logical pixels, positive towards the reading direction's end.</summary>
    public float Offset => _offset;

    /// <summary>How much of the way from settled to dismissed the row is, from 0 to 1.</summary>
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
    public void Reset() => SnapTo(MaterialSwipeToDismissBoxValue.Settled);

    /// <summary>Asks the box to dismiss in the direction given, animating out.</summary>
    /// <param name="direction">The direction to dismiss in; <see cref="MaterialSwipeToDismissBoxValue.Settled"/> puts it back.</param>
    public void Dismiss(MaterialSwipeToDismissBoxValue direction) => SnapTo(direction);

    /// <summary>Asks the box for a value, which the box animates to unless motion is reduced.</summary>
    /// <param name="value">The value to head for.</param>
    public void SnapTo(MaterialSwipeToDismissBoxValue value)
    {
        // A pattern, not Enum.IsDefined: that boxes the enum, which a Native AOT binary pays for (FUJU0204).
        if (value is not (MaterialSwipeToDismissBoxValue.StartToEnd
            or MaterialSwipeToDismissBoxValue.EndToStart
            or MaterialSwipeToDismissBoxValue.Settled))
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Unknown dismiss value.");
        }

        if (_target == value)
            return;
        _target = value;
        TargetChanged?.Invoke(value != MaterialSwipeToDismissBoxValue.Settled);
    }

    /// <summary>
    /// The caller asked for a change, raised with whether it is a dismissal rather than a reset; the box reads
    /// <see cref="TargetValue"/> for which. A delegate does not carry the enum itself, since that boxes it (FUJU0205).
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

/// <summary>Default values for <see cref="MaterialSwipeToDismissBox"/>, from SwipeToDismissBoxDefaults.</summary>
public static class MaterialSwipeToDismissBoxDefaults
{
    /// <summary>
    /// How far a row has to be dragged before letting go dismisses it, from SwipeToDismissBoxDefaults.positionalThreshold:
    /// 56 dp.
    /// </summary>
    public const float PositionalThreshold = 56;

    /// <summary>
    /// How fast a drag has to be, in logical pixels per second, to dismiss whatever its distance, from SwipeToDismissBox.kt's
    /// <c>DismissVelocityThreshold</c>: 125 dp per second.
    /// </summary>
    public const float DismissVelocityThreshold = 125;

    /// <summary>The settle's duration, from AnchoredDraggableDefaults.SnapAnimationSpec's <c>tween()</c>: 300 ms.</summary>
    // Source: compose foundation AnchoredDraggableDefaults.SnapAnimationSpec, tween()'s default 300 ms.
    public const float SettleMilliseconds = 300;
}
