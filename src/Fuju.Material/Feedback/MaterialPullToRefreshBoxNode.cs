// Adapted from PullToRefresh.kt, Copyright 2023 The Android Open Source Project,
// licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// A pull-to-refresh box. A downward pull at the top of its content requests a refresh on release.
/// The caller owns the refreshing flag, so a toolbar action can start the same refresh.
/// </summary>
public sealed class MaterialPullToRefreshBoxNode : Layout
{
    private readonly Func<bool> _isRefreshing;
    private readonly Action _onRefresh;
    private Effect? _watch;
    private float _pulled;
    private bool _dragging;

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
            // Source: PullToRefreshModifierNode.onPostScroll consumes downward motion left by the list.
            // Ours: Fuju gives a finger's first drag to the inner scroller if it can move that way.
            // Use the sheet's mouse slop to keep clicks on the content.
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
            if (refreshing)
                _dragging = false;
            State.SetRefreshing(refreshing);
        });
    }

    /// <inheritdoc/>
    protected override void OnUnmount()
    {
        _watch?.Dispose();
        _watch = null;
        _dragging = false;
        State.Detach();
    }

    private void Drag(DragEventArgs e)
    {
        if (e.Phase == DragPhase.Started)
        {
            _dragging = !State.IsAnimating && !State.IsRefreshing && IsEffectivelyEnabled &&
                Content is not Scroller { ScrollOffset.Y: > 0 };
            _pulled = 0;
        }
        if (!_dragging)
            return;

        // Source: PullToRefresh.kt, consumeAvailableOffset, DragMultiplier and calculateVerticalOffset.
        // Backtracking takes the pull away before the content can move.
        _pulled = MathF.Max(0, _pulled + e.Delta.Y);
        float progress = _pulled * .5f / Threshold;
        if (e.Phase is DragPhase.Started or DragPhase.Moved)
        {
            State.SnapTo(progress <= 1 ? progress : 1 + MaterialPullToRefreshDefaults.Tension(progress));
            return;
        }

        // Source: PullToRefresh.kt, onRelease tests the adjusted distance strictly past the threshold.
        _dragging = false;
        if (e.Phase == DragPhase.Ended && progress > 1 && IsEffectivelyEnabled && !Reactive.Untracked(_isRefreshing))
            _onRefresh();
        if (!IsMounted)
            return;
        State.SetRefreshing(Reactive.Untracked(_isRefreshing));
        if (!State.IsRefreshing)
            State.AnimateToHidden();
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
