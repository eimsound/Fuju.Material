using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A row that dismisses by being swiped to either side, from SwipeToDismissBox.kt: the content dragged over a background that
/// shows what the swipe will do.
/// </summary>
/// <remarks>
/// <para>
/// A released row goes where AnchoredDraggable.kt's <c>computeTarget</c> sends it: on in the direction it was moving
/// once it is <see cref="MaterialSwipeToDismissBoxState.PositionalThreshold"/> from where that movement started, or
/// whatever the distance when it moved faster than <see cref="MaterialSwipeToDismissBoxDefaults.DismissVelocityThreshold"/>;
/// otherwise back. The settle is the reference's own, AnchoredDraggableDefaults.SnapAnimationSpec's 300 ms tween, and
/// <c>onDismiss</c> runs once, when the row has come to rest dismissed. A dismissed row is not dragged again until it
/// is reset.
/// </para>
/// <para>
/// A horizontal drag takes the row. The surrounding scroller or pull-to-refresh box can take a vertical one.
/// A release at rest settles on the nearest anchor. Fuju reports speed over the pointer's last 150 ms and
/// the row uses the settle tween for a fling as well.
/// </para>
/// <para>
/// Ours: the reference has no keyboard gesture, and neither has this box; its state is scriptable (<see cref="Reset"/>,
/// <see cref="Dismiss"/>) so a caller can offer a button or a menu item beside the swipe.
/// </para>
/// </remarks>
public sealed class MaterialSwipeToDismissBoxNode : Layout
{
    private readonly bool _startToEnd, _endToStart;
    private readonly Action<bool>? _onDismiss;
    private Animated<float>? _offset;
    private Effect? _effect;
    private float _dragBase;
    private long _dragStartTicks;
    private bool _dragging;
    private int _dragDirection; // The drag's last movement, in the reading direction: 1 towards its end, -1 against it.
    private MaterialSwipeToDismissBoxValue _settled;

    internal MaterialSwipeToDismissBoxNode(MaterialSwipeToDismissBoxState state, Node content, Node? background,
        bool enableStartToEnd, bool enableEndToStart, bool gesturesEnabled, Action<bool>? onDismiss)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(content);
        State = state;
        _startToEnd = enableStartToEnd;
        _endToStart = enableEndToStart;
        _onDismiss = onDismiss;
        _settled = state.SettledValue;
        Background = background;
        if (background is not null)
            AddChild(background);
        Content = content;
        AddChild(content);
        if (gesturesEnabled && (enableStartToEnd || enableEndToStart))
        {
            // Source: SwipeToDismissBox.kt, anchoredDraggable with Orientation.Horizontal.
            // Ours: the same mouse slop as a sheet leaves a click to the row. Touch still uses the
            // scroller's minimum pan distance.
            this.Draggable(OnDrag, threshold: 4, axis: Orientation.Horizontal);
        }
    }

    /// <summary>The box's state: where it is, and where it is heading.</summary>
    public MaterialSwipeToDismissBoxState State { get; }

    /// <summary>The row itself, which is what moves.</summary>
    public Node Content { get; }

    /// <summary>What shows beneath the row while it moves, or <see langword="null"/> for the row alone.</summary>
    public Node? Background { get; }

    /// <summary>Asks the box to settle in place.</summary>
    public void Reset() => State.Reset();

    /// <summary>Asks the box to dismiss in the direction given.</summary>
    /// <param name="direction">The direction to dismiss in.</param>
    public void Dismiss(MaterialSwipeToDismissBoxValue direction) => State.Dismiss(direction);

    private void OnTargetChanged(bool animate)
    {
        if (animate)
        {
            Animate(State.TargetValue);
            return;
        }

        if (_offset is null || !IsMounted)
        {
            InvalidateLayout();
            return;
        }

        _offset.SnapTo(PixelsOf(State.TargetValue));
        Settle(State.TargetValue);
    }

    /// <summary>Moves the row to a value's anchor, and records what it came to rest on when it arrives.</summary>
    private void Animate(MaterialSwipeToDismissBoxValue value)
    {
        if (_offset is null || !IsMounted)
        {
            InvalidateLayout();
            return;
        }

        bool reduced = WindowHost?.Clock.ReducesMotion == true;
        Task<bool> settle = _offset.AnimateTo(PixelsOf(value), reduced ? new Motion(TimeSpan.Zero) : SettleMotion);
        _ = Finish(settle, value);
    }

    private async Task Finish(Task<bool> settle, MaterialSwipeToDismissBoxValue value)
    {
        if (await settle)
            Settle(value);
    }

    // Source: SwipeToDismissBox.kt, SwipeToDismissBox: LaunchedEffect(state.settledValue) calls onDismiss when the value
    // the state has settled on changes to a dismissed one.
    private void Settle(MaterialSwipeToDismissBoxValue value)
    {
        bool changed = _settled != value;
        _settled = value;
        Report(_offset?.Value ?? 0);
        if (changed && value != MaterialSwipeToDismissBoxValue.Settled)
            _onDismiss?.Invoke(value == MaterialSwipeToDismissBoxValue.StartToEnd);
    }

    /// <summary>Where a value's anchor sits, in physical pixels: the reading direction's end is to the right in a left-to-right box.</summary>
    private float PixelsOf(MaterialSwipeToDismissBoxValue value)
    {
        float width = Bounds.Width;
        float end = IsRightToLeft ? -width : width;
        return value switch
        {
            MaterialSwipeToDismissBoxValue.StartToEnd => _startToEnd ? end : 0,
            MaterialSwipeToDismissBoxValue.EndToStart => _endToStart ? -end : 0,
            _ => 0,
        };
    }

    private void OnDrag(DragEventArgs e)
    {
        if (_offset is null)
            return;

        if (e.Phase == DragPhase.Started)
        {
            // Source: SwipeToDismissBox.kt, SwipeToDismissBox: anchoredDraggable(enabled = gesturesEnabled &&
            // state.settledValue == SwipeToDismissBoxValue.Settled).
            _dragging = _settled == MaterialSwipeToDismissBoxValue.Settled;
            _dragBase = _offset.Value;
            _dragStartTicks = e.Timestamp.Ticks;
            _dragDirection = 0;
        }

        if (!_dragging)
            return;

        if (e.Phase == DragPhase.Cancelled)
        {
            _dragging = false;
            State.SetTarget(MaterialSwipeToDismissBoxValue.Settled);
            Animate(MaterialSwipeToDismissBoxValue.Settled);
            return;
        }

        // Ours: a finger has already moved when Fuju hands this row the horizontal drag.
        if (e.Phase is DragPhase.Started or DragPhase.Moved)
        {
            float width = MathF.Max(1, Bounds.Width);
            float offset = _dragBase + e.Total.X;
            // A direction that cannot dismiss has no anchor, and the row stops at the last one it has.
            if ((Logical(offset) > 0 && !_startToEnd) || (Logical(offset) < 0 && !_endToStart))
                offset = 0;
            if (e.Delta.X != 0)
                _dragDirection = Logical(e.Delta.X) > 0 ? 1 : -1;
            _offset.SnapTo(Math.Clamp(offset, -width, width));
            State.SetTarget(Closest(Logical(_offset.Value)));
            Report(_offset.Value);
            return;
        }

        _dragging = false;
        // Source: AnchoredDraggable.kt, computeTarget uses release velocity, including its sign.
        // Ours: if all events share a timestamp there is no speed estimate. Keep the last direction
        // and use the positional threshold. A measured stop has no direction.
        float velocity = Logical(e.Velocity.X);
        int direction = velocity == 0 && e.Timestamp.Ticks == _dragStartTicks ? _dragDirection : Math.Sign(velocity);
        MaterialSwipeToDismissBoxValue target = ComputeTarget(Logical(_offset.Value), direction, MathF.Abs(velocity));
        State.SetTarget(target);
        Animate(target);
    }

    private float Logical(float physical) => IsRightToLeft ? -physical : physical;

    // The anchors, in the reading direction: Settled at 0, and a width out each way a dismissal is allowed.
    private float Lowest => _endToStart ? -MathF.Max(1, Bounds.Width) : 0;

    private float Highest => _startToEnd ? MathF.Max(1, Bounds.Width) : 0;

    private MaterialSwipeToDismissBoxValue ValueAt(float anchor) => anchor > 0
        ? MaterialSwipeToDismissBoxValue.StartToEnd
        : anchor < 0 ? MaterialSwipeToDismissBoxValue.EndToStart : MaterialSwipeToDismissBoxValue.Settled;

    /// <summary>The nearest anchor at or past an offset in a direction, or the last one that way.</summary>
    private float AnchorToward(float offset, bool upwards) => upwards
        ? (offset <= Lowest ? Lowest : offset <= 0 ? 0 : Highest)
        : (offset >= Highest ? Highest : offset >= 0 ? 0 : Lowest);

    /// <summary>The value whose anchor is nearest an offset.</summary>
    private MaterialSwipeToDismissBoxValue Closest(float offset)
    {
        float below = AnchorToward(offset, upwards: false), above = AnchorToward(offset, upwards: true);
        return ValueAt(offset - below < above - offset ? below : above);
    }

    // Source: AnchoredDraggable.kt, DraggableAnchors.computeTarget, with SwipeToDismissBoxState's positionalThreshold and
    // SwipeToDismissBox.kt's DismissVelocityThreshold.
    private MaterialSwipeToDismissBoxValue ComputeTarget(float offset, int direction, float speed)
    {
        if (direction == 0)
            return Closest(offset);
        bool forward = direction > 0;
        if (speed >= MaterialSwipeToDismissBoxDefaults.DismissVelocityThreshold)
            return ValueAt(AnchorToward(offset, forward));
        float left = AnchorToward(offset, upwards: false), right = AnchorToward(offset, upwards: true);
        float relative = MathF.Abs((forward ? left : right) - offset);
        bool passed = relative >= State.PositionalThreshold;
        return ValueAt(passed == forward ? right : left);
    }

    /// <summary>Records where the row is, which is what the caller reads and what paints the background's action.</summary>
    private void Report(float offset)
    {
        float logical = Logical(offset);
        // Source: AnchoredDraggable.kt, AnchoredDraggableState.progress: the fraction of the way from the settled
        // value's anchor to the target's, or 1 where they are the same.
        float from = AnchorOf(_settled), to = AnchorOf(State.TargetValue);
        float progress = MathF.Abs(to - from) > 1e-6f ? (logical - from) / (to - from) : 1;
        State.Advance(logical, progress, Closest(logical), _settled);
    }

    private float AnchorOf(MaterialSwipeToDismissBoxValue value) => value switch
    {
        MaterialSwipeToDismissBoxValue.StartToEnd => Highest,
        MaterialSwipeToDismissBoxValue.EndToStart => Lowest,
        _ => 0,
    };

    /// <inheritdoc/>
    protected override void OnMount()
    {
        // The row is put where the state is heading, and listens to it for as long as it shows it.
        _settled = State.TargetValue;
        State.TargetChanged += OnTargetChanged;
        float initial = State.TargetValue == MaterialSwipeToDismissBoxValue.Settled ? 0 : float.NaN;
        _offset = WindowHost?.Clock is { } clock ? Animated.Create(initial, clock) : Animated.Create(initial);
        _effect = Effect.Start(() =>
        {
            if (_offset is null || !IsMounted)
                return;
            if (float.IsNaN(_offset.Value))
                _offset.SnapTo(PixelsOf(State.TargetValue));
            Report(_offset.Value);
            InvalidateLayout();
        });
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _dragging = false;
        State.TargetChanged -= OnTargetChanged;
        _effect?.Dispose();
        _effect = null;
        _offset?.Stop();
        _offset = null;
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = default;
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            if (ReferenceEquals(child.Node, Content))
                size = child.Measure(constraints);
        }

        size = constraints.Constrain(size);
        float offset = _offset is null || float.IsNaN(_offset.Value) ? 0 : _offset.Value;
        for (int i = 0; i < children.Count; i++)
        {
            LayoutChild child = children[i];
            if (ReferenceEquals(child.Node, Content))
                child.Place(offset, 0);
            else
                child.Measure(Constraints.Tight(size));
            if (!ReferenceEquals(child.Node, Content))
                child.Place(0, 0);
        }

        return size;
    }

    private static readonly Motion SettleMotion = Motion.Milliseconds(
        MaterialSwipeToDismissBoxDefaults.SettleMilliseconds, MaterialMotion.Legacy); // Source: AnchoredDraggable.kt, AnchoredDraggableDefaults.SnapAnimationSpec: tween(), 300 ms on FastOutSlowInEasing.
}
