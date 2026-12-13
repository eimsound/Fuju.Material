using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 date-range picker with calendar and text-entry modes. Source: DateRangePicker.kt and DateRangeInput.kt.</summary>
public static class MaterialDateRangePicker
{
    /// <summary>Creates an embeddable range picker node using caller-owned state.</summary>
    internal static Node Create(MaterialDateRangePickerState state, bool showModeToggle = true)
    {
        ArgumentNullException.ThrowIfNull(state);
        IMaterialDatePickerCalendarSource source = state;
        var content = new MaterialDatePickerModeSwitcher(source, input => input ? Input(state) : new MaterialDateRangeMonths(state), crossfade: true);
        return new MaterialDatePickerContainer(Header(state, showModeToggle), content).TestId("range-picker-inline");
    }

    /// <summary>Source: DateRangePicker's title, headline and mode toggle, in DateEntryContainer's header.</summary>
    private static Node Header(MaterialDateRangePickerState state, bool showModeToggle)
    {
        IMaterialDatePickerCalendarSource source = state;
        // Source: DateRangePickerDefaults.DateRangePickerTitle in DateRangePickerTitlePadding (start 64, end 12).
        Node title = Text(() => state.DisplayMode == MaterialDatePickerDisplayMode.Picker
                ? MaterialDatePickerStrings.DateRangePickerTitle
                : MaterialDatePickerStrings.DateRangeInputTitle)
            .TextStyle(MaterialTypography.LabelLarge)
            .Foreground(MaterialColors.OnSurfaceVariant)
            .TestId("range-title");
        title = Stack(title).AlignItems(Align.Start).Padding(start: 64, top: 0, end: 12, bottom: 0);

        string Start()
        {
            _ = source.SelectionRevision;
            return state.SelectedStartDate is { } date
                ? MaterialDatePickerFormat.Headline(date, state.DateFormat)
                : MaterialDatePickerStrings.DateRangePickerStartHeadline;
        }
        string End()
        {
            _ = source.SelectionRevision;
            return state.SelectedEndDate is { } date
                ? MaterialDatePickerFormat.Headline(date, state.DateFormat)
                : MaterialDatePickerStrings.DateRangePickerEndHeadline;
        }
        string Verbose(DateOnly? date) => date is { } value
            ? MaterialDatePickerFormat.Description(value, state.DateFormat)
            : state.DisplayMode == MaterialDatePickerDisplayMode.Picker
                ? MaterialDatePickerStrings.DatePickerNoSelectionDescription
                : MaterialDatePickerStrings.DateInputNoInputDescription;

        // Source: DateRangePickerDefaults.DateRangePickerHeadline in DateRangePickerHeadlinePadding (start 64, end 12,
        // bottom 12): the start, "-" and the end, 4 apart; RangeSelectionHeaderHeadlineFont (TitleLarge); a polite live
        // region described with both dates in full.
        Node headline = new MaterialDateRangeHeadline(
                Text(Start).TextStyle(MaterialTypography.TitleLarge).AccessibilityHidden().TestId("range-headline-start"),
                Text(MaterialDatePickerStrings.DateRangeDelimiter).TextStyle(MaterialTypography.TitleLarge).AccessibilityHidden(),
                Text(End).TextStyle(MaterialTypography.TitleLarge).AccessibilityHidden().TestId("range-headline-end"))
            .Foreground(MaterialColors.OnSurfaceVariant)
            .LiveRegion()
            .AccessibleName(() =>
            {
                _ = source.SelectionRevision;
                return $"{MaterialDatePickerStrings.DateRangePickerStartHeadline}: {Verbose(state.SelectedStartDate)}, " +
                    $"{MaterialDatePickerStrings.DateRangePickerEndHeadline}: {Verbose(state.SelectedEndDate)}";
            })
            .TestId("range-headline");
        headline = Stack(headline).AlignItems(Align.Start).Padding(start: 64, top: 0, end: 12, bottom: 12);
        Node row = MaterialDatePickerParts.HeadlineRow(headline,
            showModeToggle ? MaterialDatePickerParts.ModeToggle(source, "range") : null);
        return new MaterialDatePickerHeader(title, row, MaterialDatePickerTokens.RangeHeaderMinHeight);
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
        var start = new MaterialDatePickerInput(source, MaterialDatePickerStrings.DateRangePickerStartHeadline,
            MaterialDatePickerInput.StartDate,
            () => { _ = source.SelectionRevision; return state.SelectedStartDate; },
            date => Set(date, state.SelectedEndDate),
            "range-start-input");
        var end = new MaterialDatePickerInput(source, MaterialDatePickerStrings.DateRangePickerEndHeadline,
            MaterialDatePickerInput.EndDate,
            () => { _ = source.SelectionRevision; return state.SelectedEndDate; },
            date => Set(state.SelectedStartDate, date),
            "range-end-input");
        return new MaterialDatePickerInputHost(start, end);
    }
}

/// <summary>
/// The range headline's row: each text is offered the width the ones before it left, so a headline too long for the
/// header wraps its last text and never reaches the mode toggle. Source: DateRangePickerDefaults.DateRangePickerHeadline,
/// a Row centred vertically and spaced by 4, inside DateEntryContainer's weighted box.
/// </summary>
internal sealed class MaterialDateRangeHeadline : Layout
{
    private const float Spacing = 4;

    public MaterialDateRangeHeadline(params Node[] texts)
    {
        foreach (Node text in texts)
        {
            AddChild(text);
        }
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float remaining = constraints.MaxWidth;
        float used = 0, height = 0;
        Span<float> heights = stackalloc float[children.Count];
        Span<float> starts = stackalloc float[children.Count];
        for (int i = 0; i < children.Count; i++)
        {
            Size size = children[i].Measure(new Constraints(0, MathF.Max(0, remaining), 0, float.PositiveInfinity));
            starts[i] = used;
            heights[i] = size.Height;
            height = MathF.Max(height, size.Height);
            used += size.Width + Spacing;
            remaining -= size.Width + Spacing;
        }
        for (int i = 0; i < children.Count; i++)
        {
            children[i].Place(starts[i], (height - heights[i]) / 2);
        }
        float width = MathF.Max(0, used - Spacing);
        return new Size(float.IsFinite(constraints.MaxWidth) ? MathF.Min(width, constraints.MaxWidth) : width, height);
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
        Node subhead = Text(MaterialDatePickerFormat.MonthYear(month, _source.DateFormat))
            .TextStyle(MaterialTypography.TitleSmall)
            .Foreground(MaterialColors.OnSurfaceVariant)
            .MaxLines(1)
            .Height(MaterialDatePickerTokens.SubheadLine)
            .AccessibleAction(MaterialDatePickerStrings.DateRangePickerScrollToShowPreviousMonth, () => ScrollBy(-1))
            .AccessibleAction(MaterialDatePickerStrings.DateRangePickerScrollToShowNextMonth, () => ScrollBy(1));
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
