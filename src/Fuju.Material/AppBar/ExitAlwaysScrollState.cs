using System.Numerics;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;

namespace Fuju.Material;

/// <summary>
/// The offset an exit-always scroll behaviour keeps, for a bottom app bar (AppBar.kt, ExitAlwaysScrollBehavior and
/// BottomAppBarState) and for a floating toolbar (FloatingToolbar.kt, ExitAlwaysFloatingToolbarScrollBehavior and
/// FloatingToolbarState): it follows what the bound content scrolled, between 0 and a limit, and settles on the nearer
/// of the two once the scrolling has stopped.
/// </summary>
internal sealed class ExitAlwaysScrollState(Spring snap) : IAnimator
{
    // Ours: Fuju reports no end of a scroll, so the offset settles once the content has not moved for this long, no
    // trackpad gesture is under way and the scroller's own glide is over. Compose settles in onPostFling.
    private static readonly TimeSpan SettleDelay = TimeSpan.FromMilliseconds(100);

    /// <summary>How far the pointer moves before a press on the bar or the toolbar becomes a drag of it.</summary>
    // Source: foundation Draggable.kt: a drag starts past the platform's touch slop, so a press on an action stays a
    // click. The threshold is the system's drag threshold where it has one.
    // Ours: 8 where the system reports none.
    internal const float DragThreshold = 8;

    private readonly Signal<float> _offset = new(0);
    private readonly Signal<Scroller?> _bound = new(null);
    private Scroller? _scroller;
    private float _limit;
    private float _lastContent;
    private Track _track;
    private bool _animating, _inGesture;
    private TimeSpan _lastScroll;
    private AnimationClock? _clock;

    /// <summary>Reads the limit before the offset moves, for an owner whose limit depends on where it has been placed.</summary>
    internal Func<float>? LimitSource { get; set; }

    /// <summary>Whether the content's scrolling moves the offset: the behaviours' <c>canScroll</c>.</summary>
    internal Func<bool>? CanScroll { get; set; }

    /// <summary>The furthest the offset goes, zero or negative.</summary>
    internal float Limit
    {
        get => _limit;
        set => _limit = MathF.Min(0, value);
    }

    /// <summary>From 0 to <see cref="Limit"/>. Tracked.</summary>
    // Source: AppBar.kt, BottomAppBarStateImpl.heightOffset and FloatingToolbar.kt, FloatingToolbarStateImpl.offset:
    // `newOffset.coerceIn(minimumValue = limit, maximumValue = 0f)`.
    internal float Offset => Math.Clamp(_offset.Value, _limit, 0);

    /// <summary>From 0, in place, to 1, gone. Tracked.</summary>
    // Source: AppBar.kt, BottomAppBarStateImpl.collapsedFraction; FloatingToolbar.kt, FloatingToolbarState.collapsedFraction.
    internal float CollapsedFraction
    {
        get
        {
            float offset = Offset;
            return _limit != 0 ? offset / _limit : 0;
        }
    }

    /// <summary>How far the bound content has scrolled, as a negative number. Tracked.</summary>
    // Ours: Compose adds up what the content consumed; the bound scroller's offset is that sum.
    internal float ContentOffset => _bound.Value is { } scroller ? -scroller.ScrollOffset.Y : 0;

    internal T Bind<T>(T scroller) where T : Scroller
    {
        ArgumentNullException.ThrowIfNull(scroller);
        if (_scroller is not null && !ReferenceEquals(_scroller, scroller))
            throw new InvalidOperationException("This scroll behaviour is already bound to a scroller.");
        if (_scroller is not null)
            return scroller;
        _scroller = scroller;
        _bound.Value = scroller;
        _lastContent = scroller.ScrollOffset.Y;
        // Source: AppBar.kt, ExitAlwaysScrollBehavior.onPostScroll and FloatingToolbar.kt,
        // ExitAlwaysFloatingToolbarScrollBehavior.onPostScroll: `state.offset += consumed.y`, and nothing is consumed.
        // Ours: Compose is told what the content consumed of each scroll. A Fuju scroll event carries what was asked
        // for, and a touch drag, a key and the scroll bar raise none, so what the content consumed is read from the
        // scroller's offset. A scroll the application makes moves the offset too.
        Binding<Vector2>.Start(scroller, () => new Vector2(scroller.ScrollOffset.Y, scroller.MaxScrollOffset.Y),
            (_, value) => OnContentMoved(value.X, value.Y));
        // The events only say whether a trackpad gesture is under way; they are left to the scroller.
        scroller.OnScroll(e =>
        {
            if (e.Phase is ScrollPhase.MayBegin or ScrollPhase.Began or ScrollPhase.Changed && !e.IsMomentum)
            {
                _inGesture = true;
            }
            else if (e.Phase is ScrollPhase.Ended or ScrollPhase.Cancelled)
            {
                _inGesture = false;
                ScheduleSettle();
            }
        }, first: true);
        return scroller;
    }

    private void OnContentMoved(float content, float max)
    {
        // Ours: a bar that leaves gives its room to the content, whose scroller then has less to scroll and, at its end,
        // comes back by as much. That is the layout's doing, which Compose does not report as a scroll, so the part of
        // a move that only keeps the offset inside its new range is not counted.
        float from = MathF.Min(_lastContent, MathF.Max(0, max));
        _lastContent = content;
        float delta = from - content;
        if (delta == 0 || CanScroll?.Invoke() == false)
            return;
        UseClock(_scroller?.WindowHost?.Clock);
        RefreshLimit();
        StopAnimation();
        _offset.Value = Math.Clamp(Offset + delta, _limit, 0);
        _lastScroll = _clock?.Now ?? default;
        ScheduleSettle();
    }

    /// <summary>Moves the offset by a drag on the bar or the toolbar itself.</summary>
    internal void DragBy(float delta, AnimationClock? clock)
    {
        UseClock(clock);
        RefreshLimit();
        StopAnimation();
        _offset.Value = Math.Clamp(Offset + delta, _limit, 0);
    }

    /// <summary>Settles after a drag on the bar or the toolbar itself has ended.</summary>
    internal void DragEnded(AnimationClock? clock)
    {
        UseClock(clock);
        Settle();
    }

    private void RefreshLimit()
    {
        if (LimitSource is { } source)
            Limit = source();
    }

    private void UseClock(AnimationClock? clock)
    {
        if (clock is null || ReferenceEquals(clock, _clock))
            return;
        _clock?.Remove(this);
        _clock = clock;
    }

    private bool IsSettled()
    {
        // Source: AppBar.kt, settleAppBarBottom and FloatingToolbar.kt, settleFloatingToolbar: nothing to settle when
        // the collapsed fraction is under 0.01 ("we don't check for 0f due to float precision") or is 1.
        float fraction = _limit != 0 ? Math.Clamp(_offset.Peek(), _limit, 0) / _limit : 0;
        return fraction < 0.01f || fraction == 1f;
    }

    private void ScheduleSettle()
    {
        if (_clock is null || IsSettled())
            return;
        _clock.Add(this);
    }

    private void Settle()
    {
        RefreshLimit();
        if (IsSettled())
            return;
        float offset = Math.Clamp(_offset.Peek(), _limit, 0);
        // Source: settleAppBarBottom and settleFloatingToolbar: `if (collapsedFraction < 0.5f) 0f else limit`, with the
        // behaviour's snapAnimationSpec.
        // Ours: the decay that first carries a fling's left-over velocity into the offset is not done; Fuju reports no
        // velocity.
        float to = offset / _limit < 0.5f ? 0 : _limit;
        if (_clock is not { ReducesMotion: false } clock)
        {
            StopAnimation();
            _offset.Value = to;
            return;
        }

        _track.StartSpring(new Vector4(offset, 0, 0, 0), new Vector4(to, 0, 0, 0), snap);
        _animating = true;
        clock.Add(this);
    }

    private void StopAnimation()
    {
        if (!_animating)
            return;
        _track.Stop();
        _animating = false;
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (_animating)
        {
            bool running = _track.Advance(now, reduceMotion);
            _offset.Value = Math.Clamp(_track.Value.X, _limit, 0);
            _animating = running;
            return running;
        }

        if (IsSettled() || _inGesture)
            return false; // While the fingers are down, the gesture's end schedules the settle again.
        if (_scroller is { IsScrollAnimating: true })
        {
            _lastScroll = now;
            return true;
        }

        if (now - _lastScroll < SettleDelay)
            return true;
        Settle();
        return _animating;
    }
}
