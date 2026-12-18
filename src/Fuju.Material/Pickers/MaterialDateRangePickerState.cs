using System.Globalization;

namespace Fuju.Material;

/// <summary>
/// Caller-owned selection, displayed month, display mode and constraints for a Material date-range picker, as
/// DateRangePicker.kt's <c>DateRangePickerState</c>.
/// </summary>
/// <remarks>
/// Ours: dates are <see cref="DateOnly"/> rather than UTC milliseconds, the inclusive bounds are the package's own, and
/// <see cref="SetSelection"/> refuses a pair the reference's <c>setSelection</c> would clear.
/// </remarks>
public sealed class MaterialDateRangePickerState : IMaterialDatePickerCalendarSource
{
    private readonly Signal<int> _selectionRevision = new(0);
    private readonly Signal<int> _monthRevision = new(0);
    private readonly Signal<int> _displayMode;
    private DateOnly? _start, _end;
    private DateOnly _month;

    /// <summary>Creates range state. An end date requires a start, and an end cannot precede its start.</summary>
    /// <param name="selectedStartDate">The range's start at first, or null.</param>
    /// <param name="selectedEndDate">The range's end at first, or null.</param>
    /// <param name="minimumDate">The first selectable date, or null for the start of the year range.</param>
    /// <param name="maximumDate">The last selectable date, or null for the end of the year range.</param>
    /// <param name="isDateEnabled">A further filter on dates, <c>SelectableDates.isSelectableDate</c>.</param>
    /// <param name="culture">An explicit culture for calendar names, patterns and digits. Mounted pickers otherwise follow their locale.</param>
    /// <param name="firstDayOfWeek">Overrides the week's start from the format, culture or region.</param>
    /// <param name="dateFormat">An explicit calendar format, taking precedence over the culture.</param>
    /// <param name="displayMode">The form shown at first.</param>
    /// <param name="firstYear">The first year listed: the minimum date's year, or 1900, when omitted.</param>
    /// <param name="lastYear">The last year listed: the maximum date's year, or 2100, when omitted.</param>
    /// <param name="isYearEnabled">A filter on years, <c>SelectableDates.isSelectableYear</c>.</param>
    /// <param name="dateFormatter">Formats the month, the headline and the dates announced, in place of the
    /// picker's own patterns; <c>DatePickerFormatter</c>.</param>
    public MaterialDateRangePickerState(DateOnly? selectedStartDate = null, DateOnly? selectedEndDate = null,
        DateOnly? minimumDate = null, DateOnly? maximumDate = null, Func<DateOnly, bool>? isDateEnabled = null,
        CultureInfo? culture = null, DayOfWeek? firstDayOfWeek = null, DateTimeFormatInfo? dateFormat = null,
        MaterialDatePickerDisplayMode displayMode = MaterialDatePickerDisplayMode.Picker,
        int? firstYear = null, int? lastYear = null, Func<int, bool>? isYearEnabled = null,
        IMaterialDatePickerFormatter? dateFormatter = null)
    {
        if (minimumDate > maximumDate)
        {
            throw new ArgumentException("The minimum date must not follow the maximum date.");
        }
        MinimumDate = minimumDate;
        MaximumDate = maximumDate;
        // Ours: the bounds narrow the year range, so a bounded picker does not list years it cannot select in.
        FirstYear = firstYear ?? minimumDate?.Year ?? MaterialDatePickerState.DefaultFirstYear;
        LastYear = lastYear ?? maximumDate?.Year ?? MaterialDatePickerState.DefaultLastYear;
        if (FirstYear < 1 || LastYear > 9999 || FirstYear > LastYear)
        {
            throw new ArgumentOutOfRangeException(nameof(firstYear), "The year range must lie within years 1 to 9999 and not be empty.");
        }
        IsDateEnabled = isDateEnabled ?? (static _ => true);
        IsYearEnabled = isYearEnabled ?? (static _ => true);
        Calendar = new MaterialCalendarOptions(culture, dateFormat, firstDayOfWeek, dateFormatter);
        Culture = culture ?? CultureInfo.CurrentCulture;
        DateFormat = dateFormat ?? Culture.DateTimeFormat;
        FirstDayOfWeek = firstDayOfWeek ?? DateFormat.FirstDayOfWeek;
        ValidatePair(selectedStartDate, selectedEndDate);
        _start = selectedStartDate;
        _end = selectedEndDate;
        _displayMode = new Signal<int>((int)displayMode);
        _month = MaterialDatePickerFormat.InitialMonth(selectedStartDate, minimumDate, maximumDate, FirstYear, LastYear);
    }

    /// <summary>The selected range's inclusive start, or null until the first date is chosen.</summary>
    public DateOnly? SelectedStartDate => _start;
    /// <summary>The selected range's inclusive end, or null while a range is incomplete.</summary>
    public DateOnly? SelectedEndDate => _end;

    /// <summary>
    /// The first day of the month at the top of the list. As <c>displayedMonthMillis</c> does, a month outside the year
    /// range is not taken.
    /// </summary>
    public DateOnly DisplayedMonth
    {
        get => _month;
        set
        {
            // Source: DatePicker.kt, BaseDatePickerStateImpl.displayedMonthMillis sets the month only inside yearRange.
            if (value.Year < FirstYear || value.Year > LastYear)
            {
                return;
            }
            var month = new DateOnly(value.Year, value.Month, 1);
            if (month == _month)
            {
                return;
            }
            _month = month;
            _monthRevision.Value++;
        }
    }

    /// <summary>
    /// The form shown: the calendar or text input. Tracked. Setting it shows the start date's month, as
    /// <c>DateRangePickerStateImpl.displayMode</c> does.
    /// </summary>
    public MaterialDatePickerDisplayMode DisplayMode
    {
        get => (MaterialDatePickerDisplayMode)_displayMode.Value;
        set
        {
            // Source: DateRangePicker.kt, DateRangePickerStateImpl.displayMode's setter.
            if (_start is { } start)
            {
                DisplayedMonth = start;
            }
            _displayMode.Value = (int)value;
        }
    }

    /// <summary>Inclusive minimum selectable date.</summary>
    public DateOnly? MinimumDate { get; }
    /// <summary>Inclusive maximum selectable date.</summary>
    public DateOnly? MaximumDate { get; }
    /// <summary>The first year the picker lists; 1900 by default, as DatePickerDefaults.YearRange.</summary>
    public int FirstYear { get; }
    /// <summary>The last year the picker lists; 2100 by default, as DatePickerDefaults.YearRange.</summary>
    public int LastYear { get; }
    /// <summary>Additional date filter, applied to pointer, keyboard and text selection.</summary>
    public Func<DateOnly, bool> IsDateEnabled { get; }
    /// <summary>A filter on years: the days of a year it refuses are disabled.</summary>
    public Func<int, bool> IsYearEnabled { get; }
    /// <summary>The state's construction-time culture, used outside a mounted picker.</summary>
    public CultureInfo Culture { get; }
    /// <summary>The state's construction-time date names and patterns.</summary>
    public DateTimeFormatInfo DateFormat { get; }
    /// <summary>The state's first weekday before a mounted picker resolves its own region.</summary>
    public DayOfWeek FirstDayOfWeek { get; }
    /// <summary>Raised when a user selection or <see cref="SetSelection"/> changes either endpoint.</summary>
    public event Action<DateOnly?, DateOnly?>? SelectionChanged;

    internal int Revision => _selectionRevision.Value + _monthRevision.Value;
    private MaterialCalendarOptions Calendar { get; }
    MaterialCalendarOptions IMaterialDatePickerCalendarSource.Calendar => Calendar;
    int IMaterialDatePickerCalendarSource.SelectionRevision => _selectionRevision.Value;
    int IMaterialDatePickerCalendarSource.MonthRevision => _monthRevision.Value;
    DateOnly? IMaterialDatePickerCalendarSource.Start => _start;
    DateOnly? IMaterialDatePickerCalendarSource.End => _end;
    bool IMaterialDatePickerCalendarSource.IsRange => true;
    bool IMaterialDatePickerCalendarSource.IsYearSelectable(int year) => IsYearEnabled(year);
    void IMaterialDatePickerCalendarSource.Pick(DateOnly date) => Select(date);

    /// <summary>Whether a date is within the bounds, the year range and the custom filters.</summary>
    public bool IsSelectable(DateOnly date) => date.Year >= FirstYear && date.Year <= LastYear &&
        (MinimumDate is null || date >= MinimumDate) && (MaximumDate is null || date <= MaximumDate) &&
        IsYearEnabled(date.Year) && IsDateEnabled(date);

    /// <summary>Sets both endpoints atomically. Invalid pairs throw without changing the current range.</summary>
    public void SetSelection(DateOnly? start, DateOnly? end)
    {
        ValidatePair(start, end);
        if (_start == start && _end == end)
        {
            return;
        }
        _start = start;
        _end = end;
        _selectionRevision.Value++;
        SelectionChanged?.Invoke(start, end);
    }

    /// <summary>Selects a day. The first choice starts a range; the next completes it; an earlier day restarts it.</summary>
    public bool Select(DateOnly date)
    {
        if (!IsSelectable(date))
        {
            return false;
        }
        // Source: DateRangePicker.kt, updateDateSelection.
        if (_start is null || _end is not null)
        {
            SetSelection(date, null);
        }
        else if (date < _start.Value) SetSelection(date, null);
        else SetSelection(_start, date);
        return true;
    }

    /// <summary>Moves the displayed month, clamped to the months containing the configured date bounds.</summary>
    public void MoveMonth(int months) =>
        DisplayedMonth = MaterialDatePickerFormat.MoveMonth(DisplayedMonth, months, MinimumDate, MaximumDate, FirstYear, LastYear);

    /// <summary>Changes the displayed year while preserving the month, clamped to bound years.</summary>
    public void ShowYear(int year) => DisplayedMonth = new DateOnly(
        Math.Clamp(year, Math.Max(FirstYear, MinimumDate?.Year ?? 1), Math.Min(LastYear, MaximumDate?.Year ?? 9999)), DisplayedMonth.Month, 1);

    /// <summary>Parses an incomplete or complete localized range. Invalid/reversed input preserves the existing range.</summary>
    public bool TrySetText(string? startText, string? endText)
    {
        if (!DateOnly.TryParse(startText, DateFormat, DateTimeStyles.AllowWhiteSpaces, out DateOnly start) || !IsSelectable(start))
        {
            return false;
        }
        DateOnly? end = null;
        if (!string.IsNullOrWhiteSpace(endText))
        {
            if (!DateOnly.TryParse(endText, DateFormat, DateTimeStyles.AllowWhiteSpaces, out DateOnly parsed) || !IsSelectable(parsed) || parsed < start)
            {
                return false;
            }
            end = parsed;
        }
        SetSelection(start, end);
        DisplayedMonth = start;
        return true;
    }

    private void ValidatePair(DateOnly? start, DateOnly? end)
    {
        if (start is null && end is not null)
        {
            throw new ArgumentException("An end date requires a start date.");
        }
        if (start is { } s && !IsSelectable(s))
        {
            throw new ArgumentOutOfRangeException(nameof(start), "Start date is not selectable.");
        }
        if (end is { } e && !IsSelectable(e))
        {
            throw new ArgumentOutOfRangeException(nameof(end), "End date is not selectable.");
        }
        if (start is { } a && end is { } b && b < a)
        {
            throw new ArgumentException("End date must not precede start date.");
        }
    }
}
