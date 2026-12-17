using System.Numerics;
using Fuju.Animation;
using Fuju.Input;

namespace Fuju.Material;

/// <summary>Bottom bars and floating toolbars follow the movement the content actually consumed.</summary>
internal sealed class ExitAlwaysScrollState : IAnimator
{
    // Source: foundation Draggable.kt. Start past the platform slop so a press on an action stays a click.
    // Ours: 8 where the system reports none.
    internal const float DragThreshold = 8;

    private readonly Signal<ScrollBinding?> _bound = new(null);
    private readonly AppBarMotion _motion;
    private float _lastContent;

    internal ExitAlwaysScrollState(Spring snap) => _motion = new AppBarMotion(this, snap);

    /// <summary>Reads the limit before the offset moves, for a toolbar whose limit depends on its placement.</summary>
    internal Func<float>? LimitSource { get; set; }

    /// <summary>Whether the content's scrolling moves the offset.</summary>
    internal Func<bool>? CanScroll { get; set; }

    internal float Limit
    {
        get => _motion.Limit;
        set => _motion.Limit = value;
    }

    internal float Offset => _motion.Offset;
    internal float CollapsedFraction => _motion.Fraction;
    internal float ContentOffset => _bound.Value?.ContentOffset ?? 0;
    private Scroller? Scroller => _bound.Peek()?.Scroller;

    internal T Bind<T>(T scroller) where T : Scroller
    {
        ArgumentNullException.ThrowIfNull(scroller);
        if (Scroller is { } bound)
        {
            if (!ReferenceEquals(bound, scroller))
                throw new InvalidOperationException("This scroll behaviour is already bound to a scroller.");
            return scroller;
        }
        var binding = new ScrollBinding(scroller, this);
        _bound.Value = binding;
        _lastContent = scroller.ScrollOffset.Y;
        scroller.NestedScroll(binding);
        scroller.OnScroll(e => _motion.Wheel(e, scroller.WindowHost?.Clock), first: true);
        // Ours: follow the bound viewport once for all inputs, including the delayed layout
        // of a virtual list, keys, the scrollbar and scrolls the application requests.
        Binding<Vector2>.Start(scroller, () => new Vector2(scroller.ScrollOffset.Y, scroller.MaxScrollOffset.Y),
            (_, value) => OnContentMoved(value.X, value.Y));
        return scroller;
    }

    private void OnContentMoved(float content, float max)
    {
        // Ours: hiding a bar enlarges the viewport. Do not count a layout clamping its old
        // position to the new end as a scroll back.
        float from = MathF.Min(_lastContent, MathF.Max(0, max));
        _lastContent = content;
        float delta = from - content;
        if (delta == 0 || CanScroll?.Invoke() == false)
            return;
        RefreshLimit();
        _motion.Follow(delta, Scroller?.WindowHost?.Clock);
    }

    private sealed class ScrollBinding(Scroller scroller, ExitAlwaysScrollState owner) : AppBarContent(scroller)
    {
        public override Point OnPreScroll(Point available, NestedScrollSource source)
        {
            base.OnPreScroll(available, source);
            if (available.Y != 0 && owner.CanScroll?.Invoke() != false)
            {
                owner.RefreshLimit();
                owner._motion.Hold(Scroller.WindowHost?.Clock);
            }
            return default;
        }

        // Source: AppBar.kt, ExitAlwaysScrollBehavior.onPostScroll and FloatingToolbar.kt,
        // ExitAlwaysFloatingToolbarScrollBehavior.onPostScroll. Follow the content without taking its scroll.
        protected override void OnChildMoved(float delta)
        {
            if (owner._motion.Held)
                owner._motion.MoveBy(delta);
        }

        public override Point OnPostFling(Point consumed, Point available) => new(0, owner._motion.Release(available.Y));

        public override void OnCancel() => owner._motion.Release(0);
    }

    internal void Drag(DragEventArgs e, AnimationClock? clock, bool horizontal, bool reverse)
    {
        if (e.Phase == DragPhase.Started)
        {
            RefreshLimit();
            _motion.Hold(clock);
        }
        else if (e.Phase == DragPhase.Moved)
            _motion.MoveBy(Along(e.Delta));
        else
            _motion.Release(e.Phase == DragPhase.Ended ? Along(e.Velocity) : 0);

        // Ours: map the release to the same edge as the drag, including mirrored toolbars.
        float Along(Point value) => (horizontal ? value.X : value.Y) * (reverse ? -1 : 1);
    }

    private void RefreshLimit()
    {
        if (LimitSource is { } source)
            Limit = source();
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion) => _motion.Tick(now, reduceMotion, Scroller);
}
