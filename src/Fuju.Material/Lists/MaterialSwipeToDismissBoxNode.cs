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
/// The row settles in place, or dismisses in the direction it was swiped: past
/// <see cref="MaterialSwipeToDismissBoxState.PositionalThreshold"/>, or faster than
/// <see cref="MaterialSwipeToDismissBoxDefaults.DismissVelocityThreshold"/> whatever the distance. The settle is the
/// reference's own — AnchoredDraggableDefaults.SnapAnimationSpec's 300 ms tween on the legacy curve — and
/// <c>onDismiss</c> runs once, when the row has come to rest dismissed.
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
            this.Draggable(OnDrag);
        State.TargetChanged += OnTargetChanged;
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

    private void OnTargetChanged(bool dismissed) => Animate(State.TargetValue);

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
        if (!await settle)
            return;
        _settled = value;
        Report(_offset?.Value ?? 0);
        if (value != MaterialSwipeToDismissBoxValue.Settled)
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
            _dragBase = _offset.Value;
            _dragStartTicks = WindowHost?.Clock.Now.Ticks ?? 0;
            return;
        }

        if (e.Phase == DragPhase.Cancelled)
        {
            Animate(MaterialSwipeToDismissBoxValue.Settled);
            return;
        }

        if (e.Phase == DragPhase.Moved)
        {
            float width = MathF.Max(1, Bounds.Width);
            float offset = _dragBase + e.Total.X;
            // A direction that cannot dismiss keeps its row in place.
            if ((offset > 0 && !_startToEnd) || (offset < 0 && !_endToStart))
                offset = 0;
            _offset.SnapTo(Math.Clamp(offset, -width, width));
            Report(_offset.Value);
            return;
        }

        // Released: a fast enough drag dismisses whatever the distance, otherwise the distance decides. The speed is the
        // whole drag's, so a slow long drag is judged by its distance and a quick flick by its speed; a drag with no
        // measurable time — a scripted one — has no speed at all.
        long now = WindowHost?.Clock.Now.Ticks ?? _dragStartTicks;
        float seconds = (now - _dragStartTicks) / (float)TimeSpan.TicksPerSecond;
        float velocity = seconds > 0.01f ? e.Total.X / seconds : 0;
        float physical = _offset.Value;
        float towardsEnd = (IsRightToLeft ? -1 : 1) * physical;
        MaterialSwipeToDismissBoxValue target = MaterialSwipeToDismissBoxValue.Settled;
        if (MathF.Abs(velocity) >= MaterialSwipeToDismissBoxDefaults.DismissVelocityThreshold)
            target = velocity * (IsRightToLeft ? -1 : 1) > 0
                ? MaterialSwipeToDismissBoxValue.StartToEnd
                : MaterialSwipeToDismissBoxValue.EndToStart;
        else if (MathF.Abs(physical) >= State.PositionalThreshold)
            target = towardsEnd > 0 ? MaterialSwipeToDismissBoxValue.StartToEnd : MaterialSwipeToDismissBoxValue.EndToStart;
        if (target == MaterialSwipeToDismissBoxValue.StartToEnd && !_startToEnd)
            target = MaterialSwipeToDismissBoxValue.Settled;
        if (target == MaterialSwipeToDismissBoxValue.EndToStart && !_endToStart)
            target = MaterialSwipeToDismissBoxValue.Settled;

        State.SnapTo(target);
        Animate(target);
    }

    /// <summary>Records where the row is, which is what the caller reads and what paints the background's action.</summary>
    private void Report(float offset)
    {
        float width = MathF.Max(1, Bounds.Width);
        float logical = IsRightToLeft ? -offset : offset;
        var current = logical == 0
            ? MaterialSwipeToDismissBoxValue.Settled
            : logical > 0
                ? MaterialSwipeToDismissBoxValue.StartToEnd
                : MaterialSwipeToDismissBoxValue.EndToStart;
        State.Advance(logical, MathF.Abs(logical) / width, current, _settled);
    }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        _offset = Animated.Create(State.TargetValue == MaterialSwipeToDismissBoxValue.Settled ? 0 : float.NaN);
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
        MaterialSwipeToDismissBoxDefaults.SettleMilliseconds, MaterialMotion.Legacy); // Source: AnchoredDraggableDefaults.SnapAnimationSpec, tween().
}
