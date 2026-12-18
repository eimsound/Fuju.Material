using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The single picker's months, one to a page, scrolling sideways and settling on a page. Source: DatePicker.kt,
/// HorizontalMonthsList: a LazyRow of every month of the year range, each as wide as the list, with
/// DatePickerDefaults.rememberSnapFlingBehavior.
/// </summary>
/// <remarks>
/// Only the months near the one shown exist. A finger or pen decides the final page by release
/// velocity and position. Ours: wheel and trackpad scroll events carry no release velocity, so
/// after a short quiet the nearest page is brought in on the reference's snap spring.
/// </remarks>
internal sealed class MaterialDatePickerPager : Layout, IAnimator
{
    private readonly MaterialDatePickerCalendarContext _context;
    private readonly IMaterialDatePickerCalendarSource _source;
    private readonly ListNode<int, int> _list;
    private readonly int _count;
    private AnimationClock? _clock;
    private Animated<float>? _scroll;
    private Effect? _driveEffect;
    private Effect? _offsetEffect;
    private float _pageWidth;
    private int _targetIndex;
    private float _motionWidth;
    private bool _driving;
    private bool _pendingSnap;
    private bool _gesture;
    private int _followed = -1;
    private float? _dragPage;
    private int _dragStart;
    private TimeSpan? _quietUntil;
    private bool _laidOut;
    private DateOnly? _focusAfter;

    public MaterialDatePickerPager(MaterialDatePickerCalendarContext context)
    {
        _context = context;
        _source = context.Source;
        _count = MaterialDatePickerFormat.MonthCount(_source.FirstYear, _source.LastYear);
        int[] months = new int[_count];
        for (int i = 0; i < months.Length; i++)
        {
            months[i] = i;
        }
        int firstYear = _source.FirstYear;
        _list = List(() => months, static index => index,
            index => new MaterialDatePickerMonth(context, MaterialDatePickerFormat.MonthAt(index, firstYear)),
            Orientation.Horizontal).ScrollBars(false);
        // Runs after the list's own handler, which has by then moved the pages.
        _list.OnScroll(OnScroll);
        // Source: DatePicker.kt, HorizontalMonthsList. Ours: handle direct horizontal drags on
        // the list itself so a free scroller fling cannot carry the calendar past its snap target.
        _list.Draggable(OnDrag, threshold: DragSlop, axis: Orientation.Horizontal,
            pointers: DragPointers.Touch | DragPointers.Pen);
        AddChild(_list);
        context.Reveal = Reveal;
        context.Page = Page;
        // Source: DatePickerContent's LaunchedEffect(monthIndex) scrolls to the state's month when no scroll is in
        // progress and another month is first.
        Binding<int>.Start(this, () => _source.MonthRevision, static (node, _) => ((MaterialDatePickerPager)node).OnMonthChanged());
        this.TestId("date-months");
    }

    /// <summary>The page that fills most of the list.</summary>
    // Source: DatePickerContent follows LazyListState.firstVisibleItemIndex. Ours: the nearest page, so that a
    // trackpad's sideways jitter at rest does not flip the title to the month a pixel of which shows.
    private int CurrentIndex => _pageWidth <= 0
        ? MaterialDatePickerFormat.MonthIndex(_source.DisplayedMonth, _source.FirstYear)
        : Math.Clamp((int)MathF.Floor((_list.ScrollOffset.X / _pageWidth) + 0.5f), 0, _count - 1);

    private bool Busy => _dragPage.HasValue || _driving || _pendingSnap || _list.IsScrollAnimating;

    /// <summary>Whether a later month exists. Source: DatePickerContent, nextAvailable = monthIndex &lt; totalMonths - 1.</summary>
    public bool NextAvailable => MaterialDatePickerFormat.MonthIndex(_source.DisplayedMonth, _source.FirstYear) < _count - 1;

    /// <summary>Source: DatePickerContent, previousAvailable = monthIndex &gt; 0.</summary>
    public bool PreviousAvailable => MaterialDatePickerFormat.MonthIndex(_source.DisplayedMonth, _source.FirstYear) > 0;

    /// <summary>Source: DatePickerContent's arrows call animateScrollToItem(firstVisibleItemIndex ± 1).</summary>
    public void Page(int direction) => AnimateTo(CurrentIndex + direction, null, ScrollToItemSpring);

    /// <summary>The spring <c>animateScrollToItem</c> moves a lazy list on: stiffness 1500, no bounce.</summary>
    // Source: lazy/layout/LazyLayoutScrollScope.kt, animateScrollToItem: AnimationState.animateTo with its default
    // animationSpec, SuspendAnimation.kt's spring(), which is Spring.StiffnessMedium (1500) at
    // Spring.DampingRatioNoBouncy (1); the seek to the item once it is visible continues at the same velocity.
    internal static readonly Spring ScrollToItemSpring = new(1500, 1);


    /// <summary>Shows a month at once. Source: the year picker's onYearSelected calls scrollToItem.</summary>
    public void JumpTo(DateOnly month)
    {
        _dragPage = null;
        StopDriving();
        _pendingSnap = false;
        _list.ScrollToIndex(Math.Clamp(MaterialDatePickerFormat.MonthIndex(month, _source.FirstYear), 0, _count - 1));
        _source.DisplayedMonth = month;
    }

    /// <summary>Source: DatePicker.kt, goToMonth: the list animates to the neighbouring month and the focus follows.</summary>
    private void Reveal(DateOnly date)
    {
        int index = MaterialDatePickerFormat.MonthIndex(date, _source.FirstYear);
        if (index == CurrentIndex && !Busy)
        {
            _context.CellFor(date)?.Focus();
            return;
        }
        AnimateTo(index, date, ScrollToItemSpring);
    }

    private void AnimateTo(int index, DateOnly? focusAfter, Spring spring)
    {
        index = Math.Clamp(index, 0, _count - 1);
        _dragPage = null;
        _pendingSnap = false;
        _focusAfter = focusAfter;
        if (_scroll is null || _clock is null || _clock.ReducesMotion || _pageWidth <= 0)
        {
            StopDriving();
            _list.ScrollToIndex(index);
            _source.DisplayedMonth = MaterialDatePickerFormat.MonthAt(index, _source.FirstYear);
            FocusAfter();
            return;
        }
        // Ours: animate the remaining distance in the original pixels, relative to a month.
        // A resize changes every page's extent but never the month or the focus destination.
        _targetIndex = index;
        _motionWidth = _pageWidth;
        _scroll.SnapTo(_list.ScrollOffset.X - index * _motionWidth);
        _driving = true;
        if (_scroll.Value == 0)
            Drive(0);
        else
            _ = _scroll.AnimateTo(0, spring);
    }

    private void FocusAfter()
    {
        if (_focusAfter is { } date)
        {
            _focusAfter = null;
            _context.FocusWhenBuilt(date, _clock);
        }
    }

    private void StopDriving()
    {
        if (_driving)
        {
            _driving = false;
            _scroll?.Stop();
        }
    }

    private void OnMonthChanged()
    {
        if (!_laidOut || Busy)
        {
            return;
        }
        int index = MaterialDatePickerFormat.MonthIndex(_source.DisplayedMonth, _source.FirstYear);
        // Source: DatePickerContent's LaunchedEffect(monthIndex) skips the month the list itself reported, as its
        // isScrollInProgress check does. The list may have moved on by the time this runs, and going back to the
        // month it reported would send it a page back.
        if (index != _followed && index != CurrentIndex)
        {
            _list.ScrollToIndex(Math.Clamp(index, 0, _count - 1));
        }
    }

    protected override void OnMount()
    {
        _clock = WindowHost?.Clock;
        _scroll = Animated.Create(0f, _clock);
        _list.ScrollToIndex(Math.Clamp(MaterialDatePickerFormat.MonthIndex(_source.DisplayedMonth, _source.FirstYear), 0, _count - 1));
        _driveEffect = Effect.Start(() =>
        {
            float value = _scroll.Value;
            Reactive.Untracked(() => { Drive(value); return 0; });
        });
        // Source: DatePicker.kt, updateDisplayedMonth: the state's month follows the list's first visible item.
        _offsetEffect = Effect.Start(() =>
        {
            _ = _list.ScrollOffset;
            Reactive.Untracked(() => { FollowOffset(); return 0; });
        });
    }

    protected override void OnUnmount()
    {
        _clock?.Remove(this);
        _driveEffect?.Dispose();
        _offsetEffect?.Dispose();
        _driveEffect = _offsetEffect = null;
        _scroll?.Stop();
        _scroll = null;
        _clock = null;
        _dragPage = null;
        _driving = _pendingSnap = _gesture = _laidOut = false;
        _followed = -1;
    }

    private void Drive(float value)
    {
        if (!_driving)
        {
            return;
        }
        _list.ScrollTo(_targetIndex * _pageWidth + value * (_pageWidth / _motionWidth), 0);
        if (value == 0)
        {
            _driving = false;
            FollowOffset();
            FocusAfter();
        }
    }

    private void FollowOffset()
    {
        if (!_laidOut || _pageWidth <= 0)
        {
            return;
        }
        _followed = CurrentIndex;
        _source.DisplayedMonth = MaterialDatePickerFormat.MonthAt(_followed, _source.FirstYear);
    }

    // Ours: the first event includes Fuju's eight logical pixels of touch slop.
    private const float DragSlop = MaterialPointerSlop.Touch;

    private void OnDrag(DragEventArgs e)
    {
        if (!_laidOut || _pageWidth <= 0)
            return;
        float delta = e.Delta.X;
        if (e.Phase == DragPhase.Started)
        {
            StopDriving();
            _focusAfter = null;
            _pendingSnap = _gesture = false;
            _dragPage = _list.ScrollOffset.X / _pageWidth;
            _dragStart = (int)MathF.Floor(_dragPage.Value + .5f);
            delta -= Math.Clamp(delta, -DragSlop, DragSlop);
        }
        if (_dragPage is not { } page)
            return;
        // X is physical. The lazy list counts months from logical start in either direction.
        float sign = IsRightToLeft ? 1 : -1;
        page = Math.Clamp(page + sign * delta / _pageWidth, 0, _count - 1);
        if (e.Phase is DragPhase.Started or DragPhase.Moved)
        {
            _dragPage = page;
            _list.ScrollTo(page * _pageWidth, 0);
            return;
        }

        // Source: DatePickerDefaults.rememberSnapFlingBehavior uses zero approach. In
        // LazyListSnapLayoutInfoProvider.kt, calculateFinalSnappingItem uses MinFlingVelocityDp
        // (400 dp/s, SnapFlingBehavior.kt). A fast release chooses the next edge in that direction.
        float velocity = sign * e.Velocity.X;
        // Ours: a cancelled gesture restores the page under the initial press.
        int index = e.Phase == DragPhase.Cancelled ? _dragStart :
            velocity >= MaterialFling.PagerVelocity ? (int)MathF.Ceiling(page) :
            velocity <= -MaterialFling.PagerVelocity ? (int)MathF.Floor(page) :
            (int)MathF.Floor(page + .5f);
        AnimateTo(index, null, MaterialMotionTokens.EffectsDefault.At(this));
    }

    private void OnScroll(ScrollEventArgs e)
    {
        bool ended = e.Phase is ScrollPhase.Ended or ScrollPhase.Cancelled;
        // The list has taken the event if it was its own. One that belongs to a page around the calendar, or that
        // cannot move the months, leaves them alone.
        if (!e.Handled && !(ended && _gesture))
        {
            return;
        }
        // The list has replaced the settling with this movement.
        _dragPage = null;
        StopDriving();
        _focusAfter = null;
        if (e.Phase is ScrollPhase.Began or ScrollPhase.Changed)
        {
            // A new phased gesture owns the pages until release. It supersedes
            // a pending wheel snap even if the fingers stay still for a while.
            _pendingSnap = false;
            _gesture = true;
        }
        if (ended)
        {
            _gesture = false;
            ScheduleSnap();
        }
        else if (e.Phase == ScrollPhase.None)
        {
            ScheduleSnap();
        }
    }

    private void ScheduleSnap()
    {
        if (_clock is null)
        {
            return;
        }
        _quietUntil = null;
        _pendingSnap = true;
        _clock.Add(this);
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (!_pendingSnap)
        {
            return false;
        }
        // Ours: wait 120 ms from the frame that presents the wheel movement. The last
        // frame before the gesture can be arbitrarily old.
        _quietUntil ??= now + TimeSpan.FromMilliseconds(120);
        if (now < _quietUntil.Value || _list.IsScrollAnimating)
        {
            return true;
        }
        _pendingSnap = false;
        if (_pageWidth > 0)
        {
            float offset = _list.ScrollOffset.X;
            // Source: SnapFlingBehavior.kt, calculateFinalOffset chooses the upper bound on a tie.
            int nearest = Math.Clamp((int)MathF.Floor(offset / _pageWidth + .5f), 0, _count - 1);
            if (MathF.Abs(offset - nearest * _pageWidth) >= .5f)
            {
                // Source: DatePickerDefaults.rememberSnapFlingBehavior, snapAnimationSpec = MotionSchemeKeyTokens.DefaultEffects.
                AnimateTo(nearest, null, MaterialMotionTokens.EffectsDefault.At(this));
            }
        }
        return false;
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = MaterialDatePickerMonth.WidthFor(constraints);
        float height = MaterialDatePickerTokens.MonthHeight;
        // Source: HorizontalMonthsList gives every month fillParentMaxWidth.
        _pageWidth = width;
        _list.FixedItemExtent = width;
        LayoutChild list = children[0];
        list.Measure(new Constraints(width, width, height, height));
        list.Place(0, 0);
        _laidOut = true;
        return new Size(width, height);
    }
}
