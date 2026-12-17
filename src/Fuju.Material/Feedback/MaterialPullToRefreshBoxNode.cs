// Adapted from PullToRefresh.kt, Copyright 2023 The Android Open Source Project,
// licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).
using Fuju.Input;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A pull-to-refresh box. A downward pull at the top of its content requests a refresh on release.
/// With touch or pen, the same drag can scroll the list to the top and pull the indicator.
/// The caller owns the refreshing flag, so a toolbar action can start the same refresh.
/// </summary>
public sealed class MaterialPullToRefreshBoxNode : Layout
{
    private readonly Func<bool> _isRefreshing;
    private readonly Action _onRefresh;
    private Effect? _watch;
    private float _pulled;
    private Gesture _gesture;

    private enum Gesture : byte { Idle, Pulling, Blocked }

    internal MaterialPullToRefreshBoxNode(Func<bool> isRefreshing, Action onRefresh, Node content,
        MaterialPullToRefreshState? state, Func<MaterialPullToRefreshState, Node>? indicator,
        bool enabled, float threshold, float maxDistance)
    {
        ArgumentNullException.ThrowIfNull(isRefreshing);
        ArgumentNullException.ThrowIfNull(onRefresh);
        ArgumentNullException.ThrowIfNull(content);
        if (!float.IsFinite(threshold) || threshold <= 0)
            throw new ArgumentOutOfRangeException(nameof(threshold), threshold, "The refresh threshold must be finite and positive.");
        if (!float.IsFinite(maxDistance) || maxDistance <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxDistance), maxDistance, "The indicator distance must be finite and positive.");
        _isRefreshing = isRefreshing;
        _onRefresh = onRefresh;
        State = state ?? new MaterialPullToRefreshState();
        Content = content;
        Threshold = threshold;
        // Source: PullToRefreshBox is a Box. Ours: Show and Dynamic can contribute no layout
        // child at all. Keep a content slot even while an empty list is waiting for its first row.
        AddChild(Stack(content).AlignItems(Align.Stretch));
        AddChild(new IndicatorLayer(State, indicator ?? MaterialPullToRefreshDefaults.Indicator, maxDistance));
        if (enabled)
        {
            this.NestedScroll(new PullConnection(this));
            // Ours: keep direct drags for a mouse or content without a scroller. Use the sheet's
            // mouse slop so a small movement still clicks the item under the pointer.
            this.Draggable(Drag, threshold: 4, axis: Orientation.Vertical, direction: DragDirection.Forward);
        }
    }

    /// <summary>The indicator's position and the application's refresh state.</summary>
    public MaterialPullToRefreshState State { get; }

    /// <summary>The content underneath the refresh indicator.</summary>
    public Node Content { get; }

    /// <summary>The distance to pass, after drag resistance, to refresh on release.</summary>
    public float Threshold { get; }

    /// <inheritdoc/>
    protected override void OnMount()
    {
        State.Attach(WindowHost!.Clock, Reactive.Untracked(_isRefreshing));
        _watch = Effect.Start(() =>
        {
            bool refreshing = _isRefreshing();
            if (refreshing && _gesture == Gesture.Pulling)
            {
                // Ours: a refresh from the toolbar ends this pull, even if it finishes before lift.
                _gesture = Gesture.Blocked;
                _pulled = 0;
            }
            State.SetRefreshing(refreshing);
        });
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _watch?.Dispose();
        _watch = null;
        _pulled = 0;
        _gesture = Gesture.Idle;
        State.Detach();
    }

    private void Drag(DragEventArgs e)
    {
        if (e.Phase == DragPhase.Started)
        {
            Point start = e.WindowPosition.Offset(-e.Total.X, -e.Total.Y);
            _gesture = CanPull && AtStart(start) ? Gesture.Pulling : Gesture.Blocked;
        }
        if (e.Phase != DragPhase.Cancelled)
            PullBy(e.Delta.Y);
        if (e.Phase is DragPhase.Ended or DragPhase.Cancelled)
            Release(e.Phase == DragPhase.Ended);
    }

    // Ours: direct drags have no nested scroll pass. Check the panes under the original
    // press once, ignoring siblings and any page that contains this refresh box.
    private bool AtStart(Point press)
    {
        for (Node? node = WindowHost?.HitTest(press); node is not null; node = node.Parent)
        {
            if (node == this)
                return true;
            if (node is Scroller { ScrollOffset.Y: > 0 })
                return false;
        }
        return false;
    }

    private bool CanPull => IsEffectivelyEnabled && !State.IsAnimating && !State.IsRefreshing;

    // Source: PullToRefresh.kt, consumeAvailableOffset, DragMultiplier and calculateVerticalOffset.
    // Count the full drag for consumption, applying resistance only to the visual distance.
    private float PullBy(float delta)
    {
        if (_gesture == Gesture.Blocked || delta == 0 || !CanPull)
            return 0;
        float next = MathF.Max(0, _pulled + delta);
        float used = next - _pulled;
        if (used == 0)
            return 0;

        _gesture = Gesture.Pulling;
        _pulled = next;
        float progress = _pulled * .5f / Threshold;
        State.SnapTo(progress <= 1 ? progress : 1 + MaterialPullToRefreshDefaults.Tension(progress));
        return used;
    }

    private bool Release(bool commit)
    {
        float pulled = _pulled;
        _pulled = 0;
        _gesture = Gesture.Idle;
        if (pulled == 0)
            return false;

        // Source: PullToRefresh.kt, onRelease tests the adjusted distance strictly past the threshold.
        if (commit && pulled * .5f > Threshold && IsEffectivelyEnabled && !Reactive.Untracked(_isRefreshing))
            _onRefresh();
        if (IsMounted)
        {
            State.SetRefreshing(Reactive.Untracked(_isRefreshing));
            if (!State.IsRefreshing)
                State.AnimateToHidden();
        }
        return true;
    }

    // Source: PullToRefresh.kt, PullToRefreshModifierNode. Unwind a pull before the list moves,
    // take a new one only at its top and never start a refresh from the list's inertia.
    private sealed class PullConnection(MaterialPullToRefreshBoxNode box) : NestedScrollConnection
    {
        public override Point OnPreScroll(Point available, NestedScrollSource source) =>
            source == NestedScrollSource.Drag && available.Y < 0 && box._pulled > 0
                ? new Point(0, box.PullBy(available.Y)) : default;

        public override Point OnPostScroll(Point consumed, Point available, NestedScrollSource source) =>
            source == NestedScrollSource.Drag && available.Y > 0
                ? new Point(0, box.PullBy(available.Y)) : default;

        public override Point OnPreFling(Point available) =>
            box.Release(commit: true) && available.Y > 0 ? new Point(0, available.Y) : default;

        public override void OnCancel() => box.Release(commit: false);
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        Size size = constraints.Constrain(children[0].Measure(constraints));
        children[0].Place(0, 0);
        children[1].Measure(Constraints.Tight(size));
        children[1].Place(0, 0);
        return size;
    }

    // Source: PullToRefreshDefaults.IndicatorBox, top-centred and clipped above the content.
    // Ours: keep the layer out of hit testing and translate only its contents. Neither the translation
    // nor the choice of indicator changes the constraints the list receives.
    private sealed class IndicatorLayer : Layout
    {
        public IndicatorLayer(MaterialPullToRefreshState state, Func<MaterialPullToRefreshState, Node> create, float distance)
        {
            this.Clip();
            AddChild(Show(() => state.IsRefreshing || state.DistanceFraction > 0, () =>
                Stack(create(state)).Translate(() => new Point(0, state.DistanceFraction * distance))));
        }

        protected override Node? HitTestChildren(float x, float y) => null;
        protected override bool HitsContent(float x, float y) => false;

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size viewport = constraints.Constrain(default);
            if (children.Count != 0)
            {
                Size size = children[0].Measure(Constraints.Loose(viewport));
                children[0].Place((viewport.Width - size.Width) / 2, -size.Height);
            }
            return viewport;
        }
    }
}
