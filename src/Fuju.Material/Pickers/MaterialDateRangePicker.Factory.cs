using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 date-range picker with calendar and text-entry modes. Source: DateRangePicker.kt and DateRangeInput.kt.</summary>
public static class MaterialDateRangePicker
{
    /// <summary>Creates an embeddable range picker node using caller-owned state.</summary>
    internal static Node Create(MaterialDateRangePickerState state, bool showModeToggle = true,
        MaterialDatePickerSlots slots = default)
    {
        ArgumentNullException.ThrowIfNull(state);
        IMaterialDatePickerCalendarSource source = state;
        var content = new MaterialDatePickerModeSwitcher(source, input => input ? Input(state) : new MaterialDateRangeMonths(state), crossfade: true);
        return new MaterialDatePickerContainer(Header(state, showModeToggle, slots) ?? Stack(), content)
            .TestId("range-picker-inline");
    }

    /// <summary>Source: DateRangePicker's title, headline and mode toggle, in DateEntryContainer's header.</summary>
    private static Node? Header(MaterialDateRangePickerState state, bool showModeToggle, MaterialDatePickerSlots slots)
    {
        IMaterialDatePickerCalendarSource source = state;
        Node? toggle = showModeToggle ? MaterialDatePickerParts.ModeToggle(source, "range") : null;
        return MaterialDatePickerHeader.Create(
            slots.Title is { } title ? slots.TitleOf(title) : DefaultTitle(state),
            slots.Headline is { } headline ? slots.HeadlineOf(headline, MaterialTypography.TitleLarge) : DefaultHeadline(state),
            toggle, range: true);
    }

    private static Node DefaultTitle(MaterialDateRangePickerState state)
    {
        // Source: DateRangePickerDefaults.DateRangePickerTitle in DateRangePickerTitlePadding (start 64, end 12).
        Node title = Text(() => state.DisplayMode == MaterialDatePickerDisplayMode.Picker
                ? MaterialText.DateRangePickerTitle
                : MaterialText.DateRangeInputTitle)
            .TextStyle(MaterialTypography.LabelLarge).Wrap()
            .Foreground(MaterialColors.OnSurfaceVariant)
            .TestId("range-title");
        return Stack(title).AlignItems(Align.Start).Padding(start: 64, top: 0, end: 12, bottom: 0);
    }

    private static Node DefaultHeadline(MaterialDateRangePickerState state)
    {
        IMaterialDatePickerCalendarSource source = state;

        string Start()
        {
            _ = source.SelectionRevision;
            return state.SelectedStartDate is { } date
                ? source.Calendar.Current.Headline(date)
                : MaterialText.DateRangePickerStartHeadline;
        }
        string End()
        {
            _ = source.SelectionRevision;
            return state.SelectedEndDate is { } date
                ? source.Calendar.Current.Headline(date)
                : MaterialText.DateRangePickerEndHeadline;
        }
        string Verbose(DateOnly? date) => date is { } value
            ? source.Calendar.Current.Description(value)
            : state.DisplayMode == MaterialDatePickerDisplayMode.Picker
                ? MaterialText.DatePickerNoSelectionDescription
                : MaterialText.DateInputNoInputDescription;

        // Source: DateRangePickerDefaults.DateRangePickerHeadline in DateRangePickerHeadlinePadding (start 64, end 12,
        // bottom 12): the start, "-" and the end, 4 apart; RangeSelectionHeaderHeadlineFont (TitleLarge); a polite live
        // region described with both dates in full.
        Node headline = new MaterialDateRangeHeadline(
                Text(Start).Wrap().TextStyle(MaterialTypography.TitleLarge).AccessibilityHidden().TestId("range-headline-start"),
                Text("-").TextStyle(MaterialTypography.TitleLarge).AccessibilityHidden(),
                Text(End).Wrap().TextStyle(MaterialTypography.TitleLarge).AccessibilityHidden().TestId("range-headline-end"))
            .Foreground(MaterialColors.OnSurfaceVariant)
            .LiveRegion()
            .AccessibleName(() =>
            {
                _ = source.SelectionRevision;
                return $"{MaterialText.DateRangePickerStartHeadline}: {Verbose(state.SelectedStartDate)}, " +
                    $"{MaterialText.DateRangePickerEndHeadline}: {Verbose(state.SelectedEndDate)}";
            })
            .TestId("range-headline");
        return Stack(headline).AlignItems(Align.Start).Padding(start: 64, top: 0, end: 12, bottom: 12);
    }

    /// <summary>
    /// Source: DateRangeInput.kt, DateRangeInputContent: both dates go through the state's setSelection, which clears a
    /// pair without a start or with its end before its start.
    /// </summary>
    private static Node Input(MaterialDateRangePickerState state)
    {
        IMaterialDatePickerCalendarSource source = state;
        void Set(DateOnly? start, DateOnly? end)
        {
            if (start is { } s && (end is not { } e || s <= e))
            {
                state.SetSelection(start, end);
            }
            else
            {
                state.SetSelection(null, null);
            }
        }
        var start = new MaterialDatePickerInput(source, static () => MaterialText.DateRangePickerStartHeadline,
            MaterialDatePickerInput.StartDate,
            () => { _ = source.SelectionRevision; return state.SelectedStartDate; },
            date => Set(date, state.SelectedEndDate),
            "range-start-input");
        var end = new MaterialDatePickerInput(source, static () => MaterialText.DateRangePickerEndHeadline,
            MaterialDatePickerInput.EndDate,
            () => { _ = source.SelectionRevision; return state.SelectedEndDate; },
            date => Set(state.SelectedStartDate, date),
            "range-end-input");
        return new MaterialDatePickerInputHost(start, end);
    }
}

/// <summary>The two dates and their separator beside the range picker's mode toggle.</summary>
internal sealed class MaterialDateRangeHeadline : Layout
{
    // Source: DateRangePicker.kt, DateRangePickerDefaults.DateRangePickerHeadline, a centred row spaced by 4.
    private const float Spacing = 4;

    public MaterialDateRangeHeadline(Node start, Node separator, Node end)
    {
        AddChild(start);
        AddChild(separator);
        AddChild(end);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        // Ours: a long localised end date can otherwise draw across the edit button in the
        // few pixels left after the start. Measure each once, giving the end a whole line if needed.
        var loose = new Constraints(0, constraints.MaxWidth, 0, float.PositiveInfinity);
        Size separator = children[1].Measure(loose);
        float gap = Math.Min(Spacing, Math.Max(0, constraints.MaxWidth - separator.Width));
        float reserved = gap + separator.Width;
        Size start = children[0].Measure(new Constraints(0, Math.Max(0, constraints.MaxWidth - reserved), 0, float.PositiveInfinity));
        Size end = children[2].Measure(loose);
        float first = start.Width + reserved;
        float total = first + Spacing + end.Width;
        bool stacked = total > constraints.MaxWidth;
        float line = Math.Max(start.Height, separator.Height);
        if (!stacked)
            line = Math.Max(line, end.Height);
        children[0].Place(0, (line - start.Height) / 2);
        children[1].Place(start.Width + gap, (line - separator.Height) / 2);
        if (stacked)
        {
            children[2].Place(0, line);
            return new Size(Math.Max(first, end.Width), line + end.Height);
        }
        children[2].Place(first + Spacing, (line - end.Height) / 2);
        return new Size(total, line);
    }
}

/// <summary>
/// The range picker's months, one under another under a fixed row of weekdays, each under its month and year.
/// Source: DateRangePicker.kt, DateRangePickerContent and VerticalMonthsList.
/// </summary>
internal sealed class MaterialDateRangeMonths : Layout
{
    /// <summary>
    /// Ours: the reference's LazyColumn needs a bounded height from its caller; without one, the list here is as tall as
    /// one month with its subhead.
    /// </summary>
    private const float UnboundedListHeight = ItemHeight;

    // Source: CalendarMonthSubheadPadding around a TitleSmall line, over a month's six rows.
    private const float ItemHeight = MaterialDatePickerTokens.SubheadTop + MaterialDatePickerTokens.SubheadLine +
        MaterialDatePickerTokens.SubheadBottom + MaterialDatePickerTokens.MonthHeight;

    private readonly MaterialDatePickerCalendarContext _context;
    private readonly IMaterialDatePickerCalendarSource _source;
    private readonly ListNode<int, int> _list;
    private readonly int _count;
    private Effect? _offsetEffect;
    private bool _laidOut;

    public MaterialDateRangeMonths(MaterialDateRangePickerState state)
    {
        _source = state;
        _context = new MaterialDatePickerCalendarContext(_source, "range") { Reveal = Reveal };
        _count = MaterialDatePickerFormat.MonthCount(_source.FirstYear, _source.LastYear);
        int[] months = new int[_count];
        for (int i = 0; i < months.Length; i++)
        {
            months[i] = i;
        }
        _list = List(() => months, static index => index, Item, Orientation.Vertical).ScrollBars(false);
        _list.FixedItemExtent = ItemHeight;
        AddChild(new MaterialDatePickerWeekDays(_source));
        AddChild(_list);
        // Source: DateRangePickerContent's LaunchedEffect(monthIndex) scrolls to the state's month when another is first.
        Binding<int>.Start(this, () => _source.MonthRevision, static (node, _) => ((MaterialDateRangeMonths)node).OnMonthChanged());
        this.TestId("range-months");
    }

    private Node Item(int index)
    {
        DateOnly month = MaterialDatePickerFormat.MonthAt(index, _source.FirstYear);
        // Source: VerticalMonthsList: the month and year in RangeSelectionMonthSubheadFont (TitleSmall) and
        // RangeSelectionMonthSubheadColor, with the custom actions that scroll a month either way.
        Node subhead = Text(() => _source.Calendar.Current.MonthYear(month))
            .TextStyle(MaterialTypography.TitleSmall)
            .Foreground(MaterialColors.OnSurfaceVariant)
            .MaxLines(1)
            .Height(MaterialDatePickerTokens.SubheadLine)
            .AccessibleAction(static () => MaterialText.DateRangePickerScrollToShowPreviousMonth, () => ScrollBy(-1))
            .AccessibleAction(static () => MaterialText.DateRangePickerScrollToShowNextMonth, () => ScrollBy(1));
        Node padded = Stack(subhead).AlignItems(Align.Start).Padding(start: MaterialDatePickerTokens.SubheadStart,
            top: MaterialDatePickerTokens.SubheadTop, end: 0, bottom: MaterialDatePickerTokens.SubheadBottom);
        return Column(padded, new MaterialDatePickerMonth(_context, month)).TestId($"range-month-{month:yyyy-MM}");
    }

    private int CurrentIndex => Math.Clamp((int)MathF.Floor((_list.ScrollOffset.Y + 0.5f) / ItemHeight), 0, _count - 1);

    private void ScrollBy(int months) => _list.ScrollToIndex(Math.Clamp(CurrentIndex + months, 0, _count - 1));

    private void OnMonthChanged()
    {
        if (!_laidOut)
        {
            return;
        }
        int index = MaterialDatePickerFormat.MonthIndex(_source.DisplayedMonth, _source.FirstYear);
        if (index != CurrentIndex)
        {
            _list.ScrollToIndex(Math.Clamp(index, 0, _count - 1));
        }
    }

    private void Reveal(DateOnly date)
    {
        if (_context.CellFor(date) is { } cell)
        {
            cell.Focus();
            Scroller.BringIntoView(cell);
            return;
        }
        _list.ScrollToIndex(Math.Clamp(MaterialDatePickerFormat.MonthIndex(date, _source.FirstYear), 0, _count - 1));
        _context.FocusWhenBuilt(date, WindowHost?.Clock);
    }

    protected override void OnMount()
    {
        _list.ScrollToIndex(Math.Clamp(MaterialDatePickerFormat.MonthIndex(_source.DisplayedMonth, _source.FirstYear), 0, _count - 1));
        // Source: DatePicker.kt, updateDisplayedMonth: the state's month follows the list's first visible item.
        _offsetEffect = Effect.Start(() =>
        {
            _ = _list.ScrollOffset;
            Reactive.Untracked(() =>
            {
                if (_laidOut)
                {
                    _source.DisplayedMonth = MaterialDatePickerFormat.MonthAt(CurrentIndex, _source.FirstYear);
                }
                return 0;
            });
        });
    }

    protected override void OnUnmount()
    {
        _offsetEffect?.Dispose();
        _offsetEffect = null;
        _laidOut = false;
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.MaxWidth;
        // Source: DateRangePickerContent's padding(horizontal = DatePickerHorizontalPadding).
        float padding = MaterialDatePickerTokens.HorizontalPadding;
        float inner = MathF.Max(0, width - padding * 2);
        Size weekdays = children[0].Measure(new Constraints(inner, inner, 0, float.PositiveInfinity));
        float listHeight = float.IsFinite(constraints.MaxHeight)
            ? MathF.Max(0, constraints.MaxHeight - weekdays.Height)
            : UnboundedListHeight;
        children[1].Measure(new Constraints(inner, inner, listHeight, listHeight));
        children[0].Place(padding, 0);
        children[1].Place(padding, weekdays.Height);
        _laidOut = true;
        return new Size(width, weekdays.Height + listHeight);
    }
}
