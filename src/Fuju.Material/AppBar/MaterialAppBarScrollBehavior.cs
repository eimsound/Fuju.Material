using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;

namespace Fuju.Material;

/// <summary>What a top app bar does while the content under it scrolls.</summary>
public enum MaterialAppBarScrollKind : byte
{
    /// <summary>The bar keeps its height and only changes its container colour: <c>pinnedScrollBehavior</c>.</summary>
    Pinned,

    /// <summary>The bar leaves as the content scrolls down and returns as soon as it scrolls up: <c>enterAlwaysScrollBehavior</c>.</summary>
    EnterAlways,

    /// <summary>
    /// The bar collapses before the content scrolls and expands only once the content is back at its start:
    /// <c>exitUntilCollapsedScrollBehavior</c>.
    /// </summary>
    ExitUntilCollapsed,
}

/// <summary>
/// The state a top app bar and the scrolling content under it share, and the three behaviours AppBar.kt's
/// <c>TopAppBarDefaults</c> offers for it. Give it to the bar and bind it to the content's scroller with
/// <see cref="Bind{T}(T)"/>.
/// </summary>
/// <remarks>
/// A touch or pen drag and its inertia share the vertical movement with the content. The wheel
/// and trackpad move the bar before scrolling. Keys and scrollbar changes affect the overlap colour.
/// </remarks>
public sealed class MaterialAppBarScrollBehavior : IAnimator
{
    private readonly AppBarMotion _motion;
    private readonly AppBarContent _content = new();

    private MaterialAppBarScrollBehavior(MaterialAppBarScrollKind kind)
    {
        Kind = kind;
        // Source: AppBar.kt, TopAppBarDefaults.snapAnimationSpec, DefaultEffects.
        _motion = new AppBarMotion(this, MaterialMotion.EffectsDefault);
    }

    /// <summary>The bar keeps its height; its container takes the scrolled colour while content is under it.</summary>
    public static MaterialAppBarScrollBehavior Pinned() => new(MaterialAppBarScrollKind.Pinned);

    /// <summary>The bar leaves as the content scrolls down and comes back as soon as it scrolls up.</summary>
    public static MaterialAppBarScrollBehavior EnterAlways() => new(MaterialAppBarScrollKind.EnterAlways);

    /// <summary>The bar collapses before the content scrolls and expands once the content is back at its start.</summary>
    public static MaterialAppBarScrollBehavior ExitUntilCollapsed() => new(MaterialAppBarScrollKind.ExitUntilCollapsed);

    /// <summary>Which of the three behaviours this is.</summary>
    public MaterialAppBarScrollKind Kind { get; }

    /// <summary>Whether the bar keeps its height: <c>TopAppBarScrollBehavior.isPinned</c>.</summary>
    public bool IsPinned => Kind == MaterialAppBarScrollKind.Pinned;

    /// <summary>
    /// How far the bar may collapse, as a negative number of logical pixels: <c>TopAppBarState.heightOffsetLimit</c>.
    /// Tracked, so the overlap of content already scrolled is updated when the row is measured or resized.
    /// </summary>
    public float HeightOffsetLimit => _motion.Limit;

    /// <summary>
    /// How far the bar has collapsed, from 0 to <see cref="HeightOffsetLimit"/>: <c>TopAppBarState.heightOffset</c>.
    /// Tracked.
    /// </summary>
    public float HeightOffset => _motion.Offset;

    /// <summary>From 0, expanded, to 1, collapsed: <c>TopAppBarState.collapsedFraction</c>. Tracked.</summary>
    // Source: AppBar.kt, TopAppBarState.collapsedFraction.
    public float CollapsedFraction => _motion.Fraction;

    /// <summary>
    /// How far the content has scrolled, as a negative number of logical pixels: <c>TopAppBarState.contentOffset</c>.
    /// Tracked.
    /// </summary>
    public float ContentOffset => _content.ContentOffset;

    /// <summary>
    /// How much of the bar the content has gone under, from 0 to 1: <c>TopAppBarState.overlappedFraction</c>. Tracked.
    /// </summary>
    // Source: AppBar.kt, TopAppBarState.overlappedFraction. Its isScrollingContentAtStart branch covers a content
    // offset the state has not been told about, which reading the scroller's offset leaves no room for.
    public float OverlappedFraction
    {
        get
        {
            float limit = HeightOffsetLimit;
            return limit != 0 ? 1 - (Math.Clamp(limit - ContentOffset, limit, 0) / limit) : 0;
        }
    }

    // Source: SearchBar.kt, AppBarWithSearchImpl and AppBar.kt, SingleRowTopAppBar. The two
    // surfaces change roles at the same point, even if the row itself stays pinned.
    internal bool IsOverlapped => OverlappedFraction > 0.01f;

    /// <summary>Binds the behaviour to the scroller whose content the bar sits over, and returns the scroller.</summary>
    /// <param name="scroller">A vertically scrolling container: a <c>ScrollView</c> or a list.</param>
    public T Bind<T>(T scroller) where T : Scroller
    {
        ArgumentNullException.ThrowIfNull(scroller);
        if (ReferenceEquals(scroller, _content.Scroller))
            return scroller;
        _content.Use(scroller);
        var link = new ScrollBinding(scroller, new WeakReference<MaterialAppBarScrollBehavior>(this));
        scroller.NestedScroll(link);
        scroller.OnScroll(link.Wheel, first: true);
        return scroller;
    }

    internal void SetHeightOffsetLimit(float limit) => _motion.Limit = limit;

    // Source: AppBar.kt, appBarDragModifier. A drag on the bar itself uses the same
    // height offset and release as scrolling the content.
    internal void Drag(DragEventArgs e, AnimationClock? clock)
    {
        if (e.Phase == DragPhase.Started)
            _motion.Hold(clock);
        if (e.Phase == DragPhase.Moved)
            _motion.MoveBy(e.Delta.Y);
        if (e.Phase is DragPhase.Ended or DragPhase.Cancelled)
            _motion.Release(e.Phase == DragPhase.Ended ? e.Velocity.Y : 0);
    }

    // Source: AppBar.kt, EnterAlwaysScrollBehavior and ExitUntilCollapsedScrollBehavior.
    // A move that changes the bar in pre-scroll consumes that entire vertical step.
    // Only exit-until-collapsed waits for unused downward motion after scrolling.
    private sealed class ScrollBinding(Scroller scroller, WeakReference<MaterialAppBarScrollBehavior> owner)
        : NestedScrollConnection
    {
        internal void Wheel(ScrollEventArgs e)
        {
            if (owner.TryGetTarget(out var bar))
                bar.OnScroll(scroller, e);
        }

        public override Point OnPreScroll(Point available, NestedScrollSource source)
        {
            if (!owner.TryGetTarget(out var bar) || (scroller.Axes & ScrollAxes.Vertical) == 0)
                return default;
            bar._content.Use(scroller);
            bar._content.OnPreScroll(available, source);
            if (bar.IsPinned || available.Y == 0)
                return default;
            bar._motion.Hold(scroller.WindowHost?.Clock);
            if (available.Y > 0 && bar.Kind == MaterialAppBarScrollKind.ExitUntilCollapsed)
                return default;
            return bar._motion.MoveBy(available.Y) != 0 ? new Point(0, available.Y) : default;
        }

        public override Point OnPostScroll(Point consumed, Point available, NestedScrollSource source)
        {
            if (!owner.TryGetTarget(out var bar) || !ReferenceEquals(bar._content.Scroller, scroller))
                return default;
            bar._content.OnPostScroll(consumed, available, source);
            if (bar.Kind != MaterialAppBarScrollKind.ExitUntilCollapsed || available.Y <= 0)
                return default;
            return new Point(0, bar._motion.MoveBy(available.Y));
        }

        public override Point OnPostFling(Point consumed, Point available) => End(available.Y);

        public override void OnCancel() => End(0);

        private Point End(float velocity) =>
            owner.TryGetTarget(out var bar) && ReferenceEquals(bar._content.Scroller, scroller)
                ? new Point(0, bar._motion.Release(velocity)) : default;
    }

    private void OnScroll(Scroller scroller, ScrollEventArgs e)
    {
        _content.Use(scroller);
        if (IsPinned || e.Handled || (scroller.Axes & ScrollAxes.Vertical) == 0)
            return;
        // Ignore zoom and a wheel shifted onto the other axis.
        if ((e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
            return;
        if ((e.Modifiers & KeyModifiers.Shift) != 0 && !e.IsPrecise && (scroller.Axes & ScrollAxes.Horizontal) != 0)
            return;

        _motion.Wheel(e, scroller.WindowHost?.Clock);
        // Ours: wheel events precede a scroll and report no remainder. Expand on the next
        // notch at the top. DeltaY points towards the content's end, opposite a finger.
        if (e.DeltaY == 0 || (e.DeltaY < 0 && Kind == MaterialAppBarScrollKind.ExitUntilCollapsed && scroller.ScrollOffset.Y > 0))
            return;
        float from = _motion.WheelTarget;
        float to = Math.Clamp(from - e.DeltaY, HeightOffsetLimit, 0);
        if (to == from)
            return;
        e.Handled = true;
        _motion.WheelTo(to, glide: !e.IsPrecise && e.Phase == ScrollPhase.None && !e.IsMomentum);
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion) => _motion.Tick(now, reduceMotion, _content.Scroller);
}
