using System.Numerics;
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
/// <para>
/// Compose puts a <c>NestedScrollConnection</c> between the content and its parents. Fuju has none, so the behaviour
/// handles the scroller's wheel and trackpad scrolling before the scroller does: while the bar can still move it takes
/// the scroll and marks it handled, as the connection's <c>onPreScroll</c> consumes it, and otherwise leaves it to the
/// content. The content's offset, which the container colour follows, is read from the scroller.
/// </para>
/// <para>
/// Ours: a touch drag, a key and a scroll bar move a Fuju scroller without a scroll event, so they scroll the content
/// and leave the bar's height where it is. The bar's colour follows them, since that is read from the offset.
/// </para>
/// </remarks>
public sealed class MaterialAppBarScrollBehavior : IAnimator
{
    // Ours: Fuju reports no end of a wheel's scrolling, so the bar settles once no scroll has arrived for this long and
    // the scroller's own glide is over. AppBar.kt settles in onPostFling.
    private static readonly TimeSpan SettleDelay = TimeSpan.FromMilliseconds(100);

    private readonly Signal<float> _heightOffset = new(0);
    private readonly Signal<float> _limit = new(0);
    private Track _track;
    private float _target;
    private bool _animating;
    private bool _awaitingSettle;
    private bool _inGesture;
    private TimeSpan _lastScroll;
    private Scroller? _scroller;
    private readonly Signal<Scroller?> _bound = new(null);
    private AnimationClock? _clock;

    private MaterialAppBarScrollBehavior(MaterialAppBarScrollKind kind) => Kind = kind;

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
    public float HeightOffsetLimit => _limit.Value;

    /// <summary>
    /// How far the bar has collapsed, from 0 to <see cref="HeightOffsetLimit"/>: <c>TopAppBarState.heightOffset</c>.
    /// Tracked.
    /// </summary>
    public float HeightOffset => Math.Clamp(_heightOffset.Value, HeightOffsetLimit, 0);

    /// <summary>From 0, expanded, to 1, collapsed: <c>TopAppBarState.collapsedFraction</c>. Tracked.</summary>
    // Source: AppBar.kt, TopAppBarState.collapsedFraction.
    public float CollapsedFraction
    {
        get
        {
            float limit = HeightOffsetLimit;
            return limit != 0 ? HeightOffset / limit : 0;
        }
    }

    /// <summary>
    /// How far the content has scrolled, as a negative number of logical pixels: <c>TopAppBarState.contentOffset</c>.
    /// Tracked.
    /// </summary>
    // Ours: AppBar.kt adds up what the content consumed in onPostScroll; the bound scroller's offset is that sum.
    public float ContentOffset => _bound.Value is { } scroller ? -scroller.ScrollOffset.Y : 0;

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
        _scroller = scroller;
        _bound.Value = scroller;
        var weak = new WeakReference<MaterialAppBarScrollBehavior>(this);
        scroller.OnScroll(e =>
        {
            if (weak.TryGetTarget(out MaterialAppBarScrollBehavior? behavior))
                behavior.OnScroll(scroller, e);
        }, first: true);
        return scroller;
    }

    internal void SetHeightOffsetLimit(float limit) => _limit.Value = MathF.Min(0, limit);

    /// <summary>
    /// Moves the bar by a drag on the bar itself, as AppBar.kt's <c>appBarDragModifier</c> does; a pinned bar does not
    /// move.
    /// </summary>
    internal void DragBy(float delta, AnimationClock? clock)
    {
        if (IsPinned)
            return;
        _clock ??= clock;
        StopAnimation();
        _heightOffset.Value = Math.Clamp(HeightOffset + delta, HeightOffsetLimit, 0);
        _target = _heightOffset.Peek();
    }

    /// <summary>Settles the bar after a drag on it ended.</summary>
    internal void DragEnded(AnimationClock? clock)
    {
        if (IsPinned)
            return;
        _clock ??= clock;
        Settle();
    }

    private void OnScroll(Scroller scroller, ScrollEventArgs e)
    {
        if (!ReferenceEquals(_scroller, scroller))
        {
            _scroller = scroller;
            _bound.Value = scroller;
        }

        if (IsPinned || e.Handled || (scroller.Axes & ScrollAxes.Vertical) == 0)
            return;
        // A wheel turned with Control or Meta zooms, and one turned with Shift scrolls sideways where the scroller can:
        // neither is a vertical scroll of the content.
        if ((e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
            return;
        if ((e.Modifiers & KeyModifiers.Shift) != 0 && !e.IsPrecise && (scroller.Axes & ScrollAxes.Horizontal) != 0)
            return;

        AnimationClock? clock = scroller.WindowHost?.Clock;
        if (clock is not null && !ReferenceEquals(clock, _clock))
        {
            _clock?.Remove(this);
            _clock = clock;
        }

        _lastScroll = _clock?.Now ?? default;
        if (e.Phase is ScrollPhase.MayBegin or ScrollPhase.Began or ScrollPhase.Changed && !e.IsMomentum)
            _inGesture = true;
        else if (e.Phase is ScrollPhase.Ended or ScrollPhase.Cancelled)
            _inGesture = false;

        float dy = e.DeltaY;
        if (dy != 0)
        {
            // Fuju's DeltaY is positive towards the content's end; AppBar.kt's available.y is the negative of it.
            float from = _animating && !_awaitingSettle ? _target : HeightOffset;
            float to = from;
            if (Kind == MaterialAppBarScrollKind.EnterAlways)
            {
                // Source: AppBar.kt, EnterAlwaysScrollBehavior.onPreScroll: the bar takes every scroll it can move by.
                to = Math.Clamp(from - dy, HeightOffsetLimit, 0);
            }
            else if (dy > 0)
            {
                // Source: AppBar.kt, ExitUntilCollapsedScrollBehavior.onPreScroll: the bar collapses before the content
                // scrolls.
                to = Math.Clamp(from - dy, HeightOffsetLimit, 0);
            }
            else if (scroller.ScrollOffset.Y <= 0)
            {
                // Source: AppBar.kt, ExitUntilCollapsedScrollBehavior.onPostScroll: the bar expands by the scroll the
                // content left over, which is all of it once the content is at its start.
                // Ours: Fuju does not report what a scroller left of a delta, so the scroll that brings the content to
                // its start expands nothing; the next one does.
                to = Math.Clamp(from - dy, HeightOffsetLimit, 0);
            }

            if (to != from)
            {
                // Source: AppBar.kt, onPreScroll: a scroll the bar moved by is consumed whole
                // (`available.copy(x = 0f)`), which is what Handled says.
                e.Handled = true;
                MoveTo(to, glide: !e.IsPrecise && e.Phase == ScrollPhase.None && !e.IsMomentum);
            }
        }

        ScheduleSettle();
    }

    private void MoveTo(float to, bool glide)
    {
        _awaitingSettle = false;
        if (glide && _clock is { ReducesMotion: false } clock)
        {
            // Ours: Compose animates a wheel notch and hands the bar a part of it each frame. Fuju delivers the notch
            // whole, so the bar glides over it the way a Fuju scroller glides its content.
            float from = HeightOffset;
            _target = to;
            _track.StartTween(new Vector4(from, 0, 0, 0), new Vector4(to, 0, 0, 0),
                new Motion(Scroller.SmoothScrollDuration(to - from), Scroller.SmoothScrollEasing));
            _animating = true;
            clock.Add(this);
            return;
        }

        StopAnimation();
        _target = to;
        _heightOffset.Value = to;
    }

    private void ScheduleSettle()
    {
        if (_clock is null || IsSettled())
            return;
        _clock.Add(this);
    }

    // Source: AppBar.kt, settleAppBar: a bar that is neither collapsed nor expanded is settled; 0.01 rather than 0
    // "due to float precision with the collapsedFraction calculation".
    private bool IsSettled()
    {
        float limit = HeightOffsetLimit;
        float fraction = limit != 0 ? Math.Clamp(_target, limit, 0) / limit : 0;
        return fraction < 0.01f || fraction == 1f;
    }

    private void Settle()
    {
        float offset = HeightOffset;
        float fraction = CollapsedFraction;
        if (fraction < 0.01f || fraction == 1f)
            return;
        // Source: AppBar.kt, settleAppBar: `if (state.collapsedFraction < 0.5f) 0f else state.heightOffsetLimit`, with
        // TopAppBarDefaults.snapAnimationSpec, which is MotionSchemeKeyTokens.DefaultEffects.
        // Ours: the decay that carries a fling's left-over velocity into the bar first is not done; Fuju reports no
        // velocity.
        float to = fraction < 0.5f ? 0 : HeightOffsetLimit;
        _target = to;
        if (_clock is not { ReducesMotion: false } clock)
        {
            StopAnimation();
            _heightOffset.Value = to;
            return;
        }

        _track.StartSpring(new Vector4(offset, 0, 0, 0), new Vector4(to, 0, 0, 0), MaterialMotion.EffectsDefault);
        _animating = true;
        _awaitingSettle = true;
        clock.Add(this);
    }

    private void StopAnimation()
    {
        if (!_animating)
            return;
        _track.Stop();
        _animating = false;
        _awaitingSettle = false;
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (_animating)
        {
            bool running = _track.Advance(now, reduceMotion);
            _heightOffset.Value = Math.Clamp(_track.Value.X, HeightOffsetLimit, 0);
            if (running)
                return true;
            _animating = false;
            if (_awaitingSettle)
            {
                _awaitingSettle = false;
                return false;
            }

            _lastScroll = now;
        }

        if (IsPinned || IsSettled())
            return false;
        if (_inGesture)
            return false; // The fingers are still down: the gesture's end schedules the settle again.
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
