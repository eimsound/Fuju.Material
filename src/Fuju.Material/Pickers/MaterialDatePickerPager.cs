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
/// The pages are a lazy list with a fixed extent, so only the months near the one shown exist. The list's own wheel,
/// trackpad and touch scrolling moves the pages; when it rests, the page nearest is brought in on the reference's snap
/// spring. Ours: the published scroller reports neither a fling's velocity nor its end, so the settling starts after a
/// short quiet and goes to the nearest page, where the reference's fling goes to the page in the fling's direction.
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
    private long _quietUntil;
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
        AddChild(_list);
        context.Reveal = Reveal;
        context.Page = Page;
        // Source: DatePickerContent's LaunchedEffect(monthIndex) scrolls to the state's month when no scroll is in
        // progress and another month is first.
        Binding<int>.Start(this, () => _source.MonthRevision, static (node, _) => ((MaterialDatePickerPager)node).OnMonthChanged());
        this.TestId("date-months");
    }

    /// <summary>The page at the list's start. Source: LazyListState.firstVisibleItemIndex.</summary>
    private int CurrentIndex => _pageWidth <= 0
        ? MaterialDatePickerFormat.MonthIndex(_source.DisplayedMonth, _source.FirstYear)
        : Math.Clamp((int)MathF.Floor((_list.ScrollOffset.X + 0.5f) / _pageWidth), 0, _count - 1);

    private bool Busy => _driving || _pendingSnap || _list.IsScrollAnimating;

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
        if (index != CurrentIndex)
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
        _driving = _pendingSnap = _gesture = _laidOut = false;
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
        _source.DisplayedMonth = MaterialDatePickerFormat.MonthAt(CurrentIndex, _source.FirstYear);
    }

    private void OnScroll(ScrollEventArgs e)
    {
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        bool horizontal = MathF.Abs(e.DeltaX) >= .001f || shift && MathF.Abs(e.DeltaY) >= .001f;
        bool ended = e.Phase is ScrollPhase.Ended or ScrollPhase.Cancelled;
        if (!horizontal && !(ended && _gesture))
        {
            return;
        }
        // The list has replaced the settling with this movement.
        StopDriving();
        _focusAfter = null;
        if (e.Phase is ScrollPhase.Began or ScrollPhase.Changed)
        {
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
        // Ours: the published scroller has no scroll-ended notification, so the settling waits for a wheel or a glide
        // to have been quiet for 120 ms.
        _quietUntil = _clock.Now.Ticks + TimeSpan.FromMilliseconds(120).Ticks;
        _pendingSnap = true;
        _clock.Add(this);
    }

    bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
    {
        if (!_pendingSnap)
        {
            return false;
        }
        if (now.Ticks < _quietUntil || _list.IsScrollAnimating || _gesture)
        {
            return true;
        }
        _pendingSnap = false;
        if (_pageWidth > 0)
        {
            float offset = _list.ScrollOffset.X;
            int nearest = Math.Clamp((int)MathF.Round(offset / _pageWidth), 0, _count - 1);
            if (MathF.Abs(offset - nearest * _pageWidth) >= .5f)
            {
                // Source: DatePickerDefaults.rememberSnapFlingBehavior, snapAnimationSpec = MotionSchemeKeyTokens.DefaultEffects.
                AnimateTo(nearest, null, MaterialMotion.EffectsDefault);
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
