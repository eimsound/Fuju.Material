using System.Collections.Generic;
using System.Globalization;
using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Caller-owned selection, display month and constraints for a Material date-range picker.</summary>
public sealed class MaterialDateRangePickerState
{
    private readonly Signal<int> _revision = new(0);
    private DateOnly? _start, _end;
    private DateOnly _month;

    /// <summary>Creates range state. An end date requires a start, and an end cannot precede its start.</summary>
    public MaterialDateRangePickerState(DateOnly? selectedStartDate = null, DateOnly? selectedEndDate = null,
        DateOnly? minimumDate = null, DateOnly? maximumDate = null, Func<DateOnly, bool>? isDateEnabled = null,
        CultureInfo? culture = null, DayOfWeek? firstDayOfWeek = null, DateTimeFormatInfo? dateFormat = null)
    {
        if (minimumDate > maximumDate) throw new ArgumentException("The minimum date must not follow the maximum date.");
        MinimumDate = minimumDate;
        MaximumDate = maximumDate;
        IsDateEnabled = isDateEnabled ?? (static _ => true);
        Culture = culture ?? CultureInfo.CurrentCulture;
        DateFormat = dateFormat ?? Culture.DateTimeFormat;
        FirstDayOfWeek = firstDayOfWeek ?? DateFormat.FirstDayOfWeek;
        ValidatePair(selectedStartDate, selectedEndDate);
        _start = selectedStartDate;
        _end = selectedEndDate;
        DateOnly initial = selectedStartDate ?? DateOnly.FromDateTime(DateTime.Today);
        if (MinimumDate is { } min && initial < min) initial = min;
        if (MaximumDate is { } max && initial > max) initial = max;
        _month = new DateOnly(initial.Year, initial.Month, 1);
    }

    /// <summary>The selected range's inclusive start, or null until the first date is chosen.</summary>
    public DateOnly? SelectedStartDate => _start;
    /// <summary>The selected range's inclusive end, or null while a range is incomplete.</summary>
    public DateOnly? SelectedEndDate => _end;
    /// <summary>The first day of the displayed month.</summary>
    public DateOnly DisplayedMonth { get => _month; set { ValidateYear(value); _month = new DateOnly(value.Year, value.Month, 1); _revision.Value++; } }
    /// <summary>Inclusive minimum selectable date.</summary>
    public DateOnly? MinimumDate { get; }
    /// <summary>Inclusive maximum selectable date.</summary>
    public DateOnly? MaximumDate { get; }
    /// <summary>Additional date filter, applied to pointer, keyboard and text selection.</summary>
    public Func<DateOnly, bool> IsDateEnabled { get; }
    /// <summary>Presentation culture.</summary>
    public CultureInfo Culture { get; }
    /// <summary>Date names and parsing/formatting patterns; useful in invariant-globalization deployments.</summary>
    public DateTimeFormatInfo DateFormat { get; }
    /// <summary>First weekday displayed in each calendar row.</summary>
    public DayOfWeek FirstDayOfWeek { get; }
    /// <summary>Raised when a user selection or <see cref="SetSelection"/> changes either endpoint.</summary>
    public event Action<DateOnly?, DateOnly?>? SelectionChanged;
    internal int Revision => _revision.Value;

    /// <summary>Whether a date is within the bounds and custom date filter.</summary>
    public bool IsSelectable(DateOnly date) => (MinimumDate is null || date >= MinimumDate) &&
        (MaximumDate is null || date <= MaximumDate) && IsDateEnabled(date);

    /// <summary>Sets both endpoints atomically. Invalid pairs throw without changing the current range.</summary>
    public void SetSelection(DateOnly? start, DateOnly? end)
    {
        ValidatePair(start, end);
        if (_start == start && _end == end) return;
        _start = start;
        _end = end;
        _revision.Value++;
        SelectionChanged?.Invoke(start, end);
    }

    /// <summary>Selects a day. The first choice starts a range; the next completes it; an earlier day restarts it.</summary>
    public bool Select(DateOnly date)
    {
        if (!IsSelectable(date)) return false;
        if (_start is null || _end is not null) SetSelection(date, null);
        else if (date < _start.Value) SetSelection(date, null);
        else SetSelection(_start, date);
        return true;
    }

    /// <summary>Moves the displayed month, clamped to the months containing the configured date bounds.</summary>
    public void MoveMonth(int months)
    {
        long current = (long)(DisplayedMonth.Year - 1) * 12 + DisplayedMonth.Month - 1;
        long minimum = (long)((MinimumDate?.Year ?? 1) - 1) * 12 + (MinimumDate?.Month ?? 1) - 1;
        long maximum = (long)((MaximumDate?.Year ?? 9999) - 1) * 12 + (MaximumDate?.Month ?? 12) - 1;
        int target = (int)Math.Clamp(current + months, minimum, maximum);
        DisplayedMonth = new DateOnly(target / 12 + 1, target % 12 + 1, 1);
    }

    /// <summary>Changes the displayed year while preserving the month, clamped to bound years.</summary>
    public void ShowYear(int year) => DisplayedMonth = new DateOnly(Math.Clamp(year, MinimumDate?.Year ?? 1, MaximumDate?.Year ?? 9999), DisplayedMonth.Month, 1);

    /// <summary>Parses an incomplete or complete localized range. Invalid/reversed input preserves the existing range.</summary>
    public bool TrySetText(string? startText, string? endText)
    {
        if (!DateOnly.TryParse(startText, DateFormat, DateTimeStyles.AllowWhiteSpaces, out DateOnly start) || !IsSelectable(start)) return false;
        DateOnly? end = null;
        if (!string.IsNullOrWhiteSpace(endText))
        {
            if (!DateOnly.TryParse(endText, DateFormat, DateTimeStyles.AllowWhiteSpaces, out DateOnly parsed) || !IsSelectable(parsed) || parsed < start) return false;
            end = parsed;
        }
        SetSelection(start, end);
        DisplayedMonth = start;
        return true;
    }

    internal bool TryGetCalendarDate(int cell, out DateOnly date)
    {
        int offset = ((int)DisplayedMonth.DayOfWeek - (int)FirstDayOfWeek + 7) % 7;
        int dayNumber = DisplayedMonth.DayNumber - offset + cell;
        if ((uint)dayNumber > (uint)DateOnly.MaxValue.DayNumber) { date = default; return false; }
        date = DateOnly.FromDayNumber(dayNumber);
        return true;
    }

    private void ValidateYear(DateOnly date)
    {
        if ((MinimumDate is { } min && date.Year < min.Year) || (MaximumDate is { } max && date.Year > max.Year))
            throw new ArgumentOutOfRangeException(nameof(date), "Displayed month must fall within the configured date years.");
    }

    private void ValidatePair(DateOnly? start, DateOnly? end)
    {
        if (start is null && end is not null) throw new ArgumentException("An end date requires a start date.");
        if (start is { } s && !IsSelectable(s)) throw new ArgumentOutOfRangeException(nameof(start), "Start date is not selectable.");
        if (end is { } e && !IsSelectable(e)) throw new ArgumentOutOfRangeException(nameof(end), "End date is not selectable.");
        if (start is { } a && end is { } b && b < a) throw new ArgumentException("End date must not precede start date.");
    }
}

/// <summary>Material 3 date-range picker surface with calendar and text-entry modes.</summary>
public static class MaterialDateRangePicker
{
    /// <summary>Creates an embeddable range picker node using caller-owned state.</summary>
    internal static Node Create(MaterialDateRangePickerState state, bool showModeToggle = true)
    {
        ArgumentNullException.ThrowIfNull(state);
        var inputMode = new Signal<bool>(false);
        var yearMode = new Signal<bool>(false);
        var calendarEpoch = new Signal<bool>(false);
        var navigationDirection = new Signal<int>(1);
        var startText = new Signal<string>(state.SelectedStartDate?.ToString("d", state.DateFormat) ?? string.Empty);
        var endText = new Signal<string>(state.SelectedEndDate?.ToString("d", state.DateFormat) ?? string.Empty);
        var error = new Signal<bool>(false);
        var keyboardDate = new Signal<DateOnly?>(state.SelectedEndDate ?? state.SelectedStartDate);
        var calendarCells = new List<Node>(42);
        void Navigate(int direction, Action move)
        {
            DateOnly before = state.DisplayedMonth;
            move();
            if (state.DisplayedMonth != before) { navigationDirection.Value = direction; calendarEpoch.Value = !calendarEpoch.Value; }
        }
        var root = Column().Gap(8).Padding(16).Background(MaterialColors.SurfaceContainerHigh).Foreground(MaterialColors.OnSurface).CornerRadius(28).TestId("range-picker-inline");
        root.Add(Row(
            NavButton(state, "‹", "Previous month", () => Navigate(-1, () => state.MoveMonth(-1)), () => state.MinimumDate is null || state.DisplayedMonth > FirstMonth(state.MinimumDate.Value)),
            NavButton(state, "−", "Previous year", () => Navigate(-1, () => state.ShowYear(state.DisplayedMonth.Year - 1)), () => state.MinimumDate is null || state.DisplayedMonth.Year > state.MinimumDate.Value.Year),
            PickerButton(() => { _ = state.Revision; return state.DisplayedMonth.ToDateTime(TimeOnly.MinValue).ToString("MMMM yyyy", state.DateFormat); }, () => yearMode.Value = !yearMode.Value, () => "Choose year").TestId("range-month"),
            NavButton(state, "+", "Next year", () => Navigate(1, () => state.ShowYear(state.DisplayedMonth.Year + 1)), () => state.MaximumDate is null || state.DisplayedMonth.Year < state.MaximumDate.Value.Year),
            NavButton(state, "›", "Next month", () => Navigate(1, () => state.MoveMonth(1)), () => state.MaximumDate is null || state.DisplayedMonth < FirstMonth(state.MaximumDate.Value))).Gap(4).AlignItems(Align.Center));
        if (showModeToggle)
            root.Add(PickerButton(() => inputMode.Value ? "Show calendar" : "Enter dates", () => { inputMode.Value = !inputMode.Value; error.Value = false; }, () => inputMode.Value ? "Show calendar" : "Enter dates").TestId("range-mode-toggle"));
        Binding<string>.Start(root, () =>
        {
            _ = state.Revision;
            return state.SelectedStartDate?.ToString("d", state.DateFormat) ?? string.Empty;
        }, (_, text) => startText.Value = text);
        Binding<string>.Start(root, () =>
        {
            _ = state.Revision;
            return state.SelectedEndDate?.ToString("d", state.DateFormat) ?? string.Empty;
        }, (_, text) => endText.Value = text);
        root.Add(Show(() => inputMode.Value,
            () => MaterialDatePicker.AnimatedMode(Input(state, inputMode, startText, endText, error), enterFrom: 48, exitTo: 48),
            () => Show(() => yearMode.Value,
                () => MaterialDatePicker.AnimatedMode(YearPicker(state, yearMode), enterFrom: 48, exitTo: -48),
                () => Show(() => calendarEpoch.Value,
                    () => MaterialDatePicker.AnimatedMode(Calendar(state, calendarCells, keyboardDate), enterFrom: navigationDirection.Value * 48, exitTo: -navigationDirection.Value * 48),
                    () => MaterialDatePicker.AnimatedMode(Calendar(state, calendarCells, keyboardDate), enterFrom: navigationDirection.Value * 48, exitTo: -navigationDirection.Value * 48)))));
        root.OnControlKeyDown(e =>
        {
            if (inputMode.Value || yearMode.Value || e.Kind != KeyEventKind.Down || e.Handled) return;
            DateOnly current = keyboardDate.Value ?? state.SelectedStartDate ?? state.DisplayedMonth;
            int delta = e.Key.Named switch
            {
                NamedKey.ArrowLeft => root.IsRightToLeft ? 1 : -1,
                NamedKey.ArrowRight => root.IsRightToLeft ? -1 : 1,
                NamedKey.ArrowUp => -7,
                NamedKey.ArrowDown => 7,
                _ => 0
            };
            if (delta != 0)
            {
                DateOnly candidate = current;
                for (int i = 0; i < 366; i++)
                {
                    try { candidate = candidate.AddDays(delta); } catch (ArgumentOutOfRangeException) { break; }
                    if (!state.IsSelectable(candidate))
                    {
                        if (state.MinimumDate is { } min && candidate < min && delta < 0 || state.MaximumDate is { } max && candidate > max && delta > 0) break;
                        continue;
                    }
                    keyboardDate.Value = candidate;
                    if (candidate.Year != state.DisplayedMonth.Year || candidate.Month != state.DisplayedMonth.Month)
                    {
                        state.DisplayedMonth = candidate;
                        int offset = ((int)state.DisplayedMonth.DayOfWeek - (int)state.FirstDayOfWeek + 7) % 7;
                        int index = candidate.DayNumber - state.DisplayedMonth.DayNumber + offset;
                        if ((uint)index < (uint)calendarCells.Count) { calendarCells[index].IsEnabled = true; calendarCells[index].Focus(); }
                    }
                    else
                    {
                        int offset = ((int)state.DisplayedMonth.DayOfWeek - (int)state.FirstDayOfWeek + 7) % 7;
                        int index = candidate.DayNumber - state.DisplayedMonth.DayNumber + offset;
                        if ((uint)index < (uint)calendarCells.Count) calendarCells[index].Focus();
                    }
                    e.Handled = true;
                    return;
                }
            }
            else if (e.Key.Named is NamedKey.PageUp or NamedKey.PageDown)
            {
                int direction = e.Key.Named == NamedKey.PageUp ? -1 : 1;
                Navigate(direction, () => state.MoveMonth(direction));
                e.Handled = true;
            }
        }, first: true);
        return root;
    }

    private static Node Input(MaterialDateRangePickerState state, Signal<bool> mode, Signal<string> start, Signal<string> end, Signal<bool> error)
    {
        TextEditorNode startField = TextField(() => start.Value, value => { start.Value = value; error.Value = false; }).AccessibleName("Start date").TestId("range-start-input");
        TextEditorNode endField = TextField(() => end.Value, value => { end.Value = value; error.Value = false; }).AccessibleName("End date").TestId("range-end-input");
        startField.PlaceholderText = state.DateFormat.ShortDatePattern;
        endField.PlaceholderText = state.DateFormat.ShortDatePattern;
        return Column(startField, endField,
            Show(() => error.Value, () => Text("Enter a valid start and end date in ascending order").Foreground(MaterialColors.Error).TestId("range-validation-error")),
            PickerButton("Apply range", () => { if (state.TrySetText(start.Value, end.Value)) { error.Value = false; mode.Value = false; } else error.Value = true; }).TestId("range-apply"))
            .Gap(8);
    }

    private static Node Calendar(MaterialDateRangePickerState state, List<Node> cells, Signal<DateOnly?> keyboardDate)
    {
        cells.Clear();
        var weekdays = Grid([Star, Star, Star, Star, Star, Star, Star]).Gap(2);
        for (int i = 0; i < 7; i++)
        {
            int day = ((int)state.FirstDayOfWeek + i) % 7;
            weekdays.Add(Text(state.DateFormat.GetShortestDayName((DayOfWeek)day)).TextStyle(MaterialTypography.LabelSmall)
                .TextAlign(TextAlignment.Center).Foreground(MaterialColors.OnSurfaceVariant).MinHeight(40));
        }
        var dates = Grid([Star, Star, Star, Star, Star, Star, Star]).Gap(0);
        for (int i = 0; i < 42; i++)
        {
            int cell = i;
            Node label = Text(() => { _ = state.Revision; return state.TryGetCalendarDate(cell, out var d) ? d.Day.ToString(state.DateFormat) : string.Empty; })
                .TextStyle(MaterialTypography.LabelLarge).TextAlign(TextAlignment.Center);
            Node todayOutline = Stack().Width(40).Height(40)
                .Style(TodayOutlineStyle)
                .Visible(() =>
                {
                    _ = state.Revision;
                    return state.TryGetCalendarDate(cell, out var d) && d == DateOnly.FromDateTime(DateTime.Today) &&
                        d != state.SelectedStartDate && d != state.SelectedEndDate;
                });
            Node button = Stack(label, todayOutline).MinHeight(40).AlignItems(Align.Center)
                .Clickable(() => { if (state.TryGetCalendarDate(cell, out var d) && d.Month == state.DisplayedMonth.Month) { keyboardDate.Value = d; state.Select(d); } })
                .ClicksOnEnter().Role(SemanticRole.Button)
                .AccessibleName(() =>
                {
                    _ = state.Revision;
                    if (!state.TryGetCalendarDate(cell, out var d)) return "Unavailable date";
                    string prefix = d == state.SelectedStartDate ? "Start date" : d == state.SelectedEndDate ? "End date" : IsInRange(state, d) ? "Date in selected range" : "Date";
                    return $"{prefix}, {d.ToString("D", state.DateFormat)}";
                }).TestId($"range-date-cell-{cell}");
            button.OnFocusChanged(focused => { if (focused && state.TryGetCalendarDate(cell, out var date)) keyboardDate.Value = date; });
            Binding<bool>.Start(button, () =>
            {
                _ = state.Revision;
                return state.TryGetCalendarDate(cell, out var d) && d.Month == state.DisplayedMonth.Month && state.IsSelectable(d);
            }, static (n, enabled) => ((Node)n).IsEnabled = enabled);
            button.Style(() =>
            {
                _ = state.Revision;
                if (!state.TryGetCalendarDate(cell, out var d)) return RangeDayStyle;
                if (d == state.SelectedStartDate || d == state.SelectedEndDate) return RangeEndpointStyle;
                if (IsInRange(state, d)) return RangeFillStyle;
                if (d == DateOnly.FromDateTime(DateTime.Today)) return RangeTodayStyle;
                return d.Month == state.DisplayedMonth.Month ? RangeDayStyle : RangeAdjacentStyle;
            });
            dates.Add(button);
            cells.Add(button);
        }
        return Column(weekdays, dates).Gap(2);
    }

    private static Node YearPicker(MaterialDateRangePickerState state, Signal<bool> yearMode)
    {
        int minimum = Math.Max(1, state.MinimumDate?.Year ?? 1900);
        int maximum = Math.Min(9999, state.MaximumDate?.Year ?? 2100);
        var years = Grid([Star, Star, Star, Star]).Gap(4);
        for (int year = minimum; year <= maximum; year++)
        {
            int selectedYear = year;
            Node button = PickerButton(year.ToString(state.DateFormat), () => { state.ShowYear(selectedYear); yearMode.Value = false; })
                .MinHeight(36).TestId($"range-year-{year}");
            button.Style(() =>
            {
                _ = state.Revision;
                return selectedYear == state.DisplayedMonth.Year ? SelectedYearStyle : YearStyle;
            });
            years.Add(button);
        }
        return ScrollView(years, ScrollAxes.Vertical).MaxHeight(288);
    }

    private static bool IsInRange(MaterialDateRangePickerState state, DateOnly date) =>
        state.SelectedStartDate is { } start && state.SelectedEndDate is { } end && date >= start && date <= end;

    private static DateOnly FirstMonth(DateOnly date) => new(date.Year, date.Month, 1);
    private static Style? s_rangeDay, s_rangeEndpoint, s_rangeAdjacent, s_rangeFill, s_rangeToday, s_year, s_selectedYear;
    private static Style RangeDayStyle => s_rangeDay ??= new Style().Foreground(MaterialColors.OnSurface).CornerRadius(MaterialCorners.Full)
        .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault);
    private static Style RangeAdjacentStyle => s_rangeAdjacent ??= new Style().Foreground(MaterialColors.OnSurfaceVariant).CornerRadius(MaterialCorners.Full)
        .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault);
    private static Style RangeEndpointStyle => s_rangeEndpoint ??= new Style().Background(MaterialColors.SecondaryContainer).Foreground(MaterialColors.OnSecondaryContainer).CornerRadius(MaterialCorners.Full)
        .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault);
    // Source: DatePickerModalTokens.DateTodayContainerOutlineColor/Width and DateTodayLabelTextColor.
    private static Style RangeTodayStyle => s_rangeToday ??= new Style().Foreground(MaterialColors.Primary).CornerRadius(MaterialCorners.Full);
    private static Style? s_todayOutline;
    private static Style TodayOutlineStyle => s_todayOutline ??= new Style().Border(1, MaterialColors.Primary).CornerRadius(MaterialCorners.Full);
    private static Style RangeFillStyle => s_rangeFill ??= new Style().Background(MaterialColors.SecondaryContainer).Foreground(MaterialColors.OnSecondaryContainer).CornerRadius(0)
        .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault);
    private static Style YearStyle => s_year ??= new Style().Foreground(MaterialColors.OnSurfaceVariant).CornerRadius(MaterialCorners.Full);
    private static Style SelectedYearStyle => s_selectedYear ??= new Style().Background(MaterialColors.Primary).Foreground(MaterialColors.OnPrimary).CornerRadius(MaterialCorners.Full)
        .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault);

    private static Node NavButton(MaterialDateRangePickerState state, string text, string name, Action click, Func<bool> enabled)
    {
        Node button = PickerButton(text, click, () => name).TestId($"range-nav-{name.Replace(' ', '-').ToLowerInvariant()}");
        Binding<bool>.Start(button, () => { _ = state.Revision; return enabled(); }, static (n, v) => ((Node)n).IsEnabled = v);
        return button;
    }

    private static Node PickerButton(string text, Action click) => PickerButton(() => text, click, () => text);
    private static Node PickerButton(string text, Action click, Func<string> name) => PickerButton(() => text, click, name);
    /// <summary>
    /// A minimal calendar button: its own geometry, with the package's shared press indication and focus ring rather than
    /// a bare clickable surface, so the range calendar answers a press like every other control.
    /// </summary>
    private static Node PickerButton(Func<string> text, Action click, Func<string> name)
    {
        StackLayout visual = Stack(Text(text).TextStyle(MaterialTypography.LabelLarge).TextAlign(TextAlignment.Center))
            .MinHeight(40).AlignItems(Align.Center).CornerRadius(MaterialCorners.Full);
        var ripple = new MaterialRipple(MaterialColors.OnSurface);
        return ripple.Wrap(visual).Clickable(click).ClicksOnEnter().Role(SemanticRole.Button).AccessibleName(name);
    }

}
