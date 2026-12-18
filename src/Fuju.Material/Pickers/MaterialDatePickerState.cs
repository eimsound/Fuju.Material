using System.Globalization;

namespace Fuju.Material;

/// <summary>
/// Caller-owned selection, displayed month, display mode and constraints for a Material date picker, as DatePicker.kt's
/// <c>DatePickerState</c>: <see cref="SelectedDate"/> is its <c>selectedDateMillis</c>, <see cref="DisplayedMonth"/> its
/// <c>displayedMonthMillis</c>, <see cref="DisplayMode"/> its <c>displayMode</c>, <see cref="FirstYear"/> and
/// <see cref="LastYear"/> its <c>yearRange</c>, and <see cref="IsDateEnabled"/> with <see cref="IsYearEnabled"/> its
/// <c>selectableDates</c>.
/// </summary>
/// <remarks>
/// Ours: dates are <see cref="DateOnly"/> rather than UTC milliseconds, the inclusive <see cref="MinimumDate"/> and
/// <see cref="MaximumDate"/> are bounds the reference expresses through <c>selectableDates</c>, and a date that is not
/// selectable is refused with an exception where the reference stores null.
/// </remarks>
public sealed class MaterialDatePickerState : IMaterialDatePickerCalendarSource
{
    /// <summary>Source: DatePicker.kt, DatePickerDefaults.YearRange.</summary>
    internal const int DefaultFirstYear = 1900;

    /// <summary>Source: DatePicker.kt, DatePickerDefaults.YearRange.</summary>
    internal const int DefaultLastYear = 2100;

    private readonly Signal<int> _selectionRevision = new(0);
    private readonly Signal<int> _monthRevision = new(0);
    private readonly Signal<int> _displayMode;
    private DateOnly? _selected;
    private DateOnly _displayed;

    /// <summary>Creates state with an optional initially selected date and inclusive bounds.</summary>
    /// <param name="selectedDate">The date selected at first, or null.</param>
    /// <param name="minimumDate">The first selectable date, or null for the start of the year range.</param>
    /// <param name="maximumDate">The last selectable date, or null for the end of the year range.</param>
    /// <param name="isDateEnabled">A further filter on dates, <c>SelectableDates.isSelectableDate</c>.</param>
    /// <param name="culture">An explicit culture for calendar names, patterns and digits. Mounted pickers otherwise follow their locale.</param>
    /// <param name="firstDayOfWeek">Overrides the week's start from the format, culture or region.</param>
    /// <param name="dateFormat">An explicit calendar format, taking precedence over the culture.</param>
    /// <param name="displayMode">The form shown at first.</param>
    /// <param name="firstYear">
    /// The first year the picker pages to and lists: the minimum date's year, or 1900, when omitted.
    /// </param>
    /// <param name="lastYear">The last year: the maximum date's year, or 2100, when omitted.</param>
    /// <param name="isYearEnabled">A filter on years, <c>SelectableDates.isSelectableYear</c>.</param>
    /// <param name="dateFormatter">Formats the month, the headline and the dates announced, in place of the
    /// picker's own patterns; <c>DatePickerFormatter</c>.</param>
    public MaterialDatePickerState(DateOnly? selectedDate = null, DateOnly? minimumDate = null,
        DateOnly? maximumDate = null, Func<DateOnly, bool>? isDateEnabled = null,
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
        // Ours: the bounds narrow the year range, so a bounded picker does not page through years it cannot select in.
        FirstYear = firstYear ?? minimumDate?.Year ?? DefaultFirstYear;
        LastYear = lastYear ?? maximumDate?.Year ?? DefaultLastYear;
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
        if (selectedDate is { } initial && !IsSelectable(initial))
            throw new ArgumentOutOfRangeException(nameof(selectedDate), "The selected date must satisfy the configured date constraints.");
        _selected = selectedDate;
        _displayMode = new Signal<int>((int)displayMode);
        _displayed = MaterialDatePickerFormat.InitialMonth(selectedDate, minimumDate, maximumDate, FirstYear, LastYear);
    }

    /// <summary>The committed date, or null before a choice has been made.</summary>
    public DateOnly? SelectedDate
    {
        get => _selected;
        set
        {
            if (value is { } d && !IsSelectable(d))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Date is outside the selectable range.");
            }
            if (_selected == value)
            {
                return;
            }
            _selected = value;
            _selectionRevision.Value++;
            SelectionChanged?.Invoke(value);
        }
    }

    /// <summary>Raised after a calendar or valid text entry changes the committed selection.</summary>
    public event Action<DateOnly?>? SelectionChanged;

    /// <summary>
    /// The first day of the month currently displayed. As <c>displayedMonthMillis</c> does, a month outside the year range
    /// is not taken.
    /// </summary>
    public DateOnly DisplayedMonth
    {
        get => _displayed;
        set
        {
            // Source: DatePicker.kt, BaseDatePickerStateImpl.displayedMonthMillis sets the month only inside yearRange.
            if (value.Year < FirstYear || value.Year > LastYear)
            {
                return;
            }
            var month = new DateOnly(value.Year, value.Month, 1);
            if (month == _displayed)
            {
                return;
            }
            _displayed = month;
            _monthRevision.Value++;
        }
    }

    /// <summary>
    /// The form shown: the calendar or text input. Tracked. Setting it shows the selected date's month, as
    /// <c>DatePickerStateImpl.displayMode</c> does.
    /// </summary>
    public MaterialDatePickerDisplayMode DisplayMode
    {
        get => (MaterialDatePickerDisplayMode)_displayMode.Value;
        set
        {
            // Source: DatePicker.kt, DatePickerStateImpl.displayMode's setter.
            if (_selected is { } selected)
            {
                DisplayedMonth = selected;
            }
            _displayMode.Value = (int)value;
        }
    }

    /// <summary>Inclusive minimum selectable date.</summary>
    public DateOnly? MinimumDate { get; }
    /// <summary>Inclusive maximum selectable date.</summary>
    public DateOnly? MaximumDate { get; }
    /// <summary>The first year the picker pages to and lists; 1900 by default, as DatePickerDefaults.YearRange.</summary>
    public int FirstYear { get; }
    /// <summary>The last year the picker pages to and lists; 2100 by default, as DatePickerDefaults.YearRange.</summary>
    public int LastYear { get; }
    /// <summary>Additional date filter, used in addition to the inclusive bounds.</summary>
    public Func<DateOnly, bool> IsDateEnabled { get; }
    /// <summary>A filter on years: a year it refuses is disabled in the year list, and so are its days.</summary>
    public Func<int, bool> IsYearEnabled { get; }
    /// <summary>The state's construction-time culture, used outside a mounted picker.</summary>
    public CultureInfo Culture { get; }
    /// <summary>The state's construction-time date names and patterns.</summary>
    public DateTimeFormatInfo DateFormat { get; }
    /// <summary>The state's first weekday before a mounted picker resolves its own region.</summary>
    public DayOfWeek FirstDayOfWeek { get; }

    internal int Revision => _selectionRevision.Value + _monthRevision.Value;
    private MaterialCalendarOptions Calendar { get; }
    MaterialCalendarOptions IMaterialDatePickerCalendarSource.Calendar => Calendar;
    int IMaterialDatePickerCalendarSource.SelectionRevision => _selectionRevision.Value;
    int IMaterialDatePickerCalendarSource.MonthRevision => _monthRevision.Value;
    DateOnly? IMaterialDatePickerCalendarSource.Start => _selected;
    DateOnly? IMaterialDatePickerCalendarSource.End => null;
    bool IMaterialDatePickerCalendarSource.IsRange => false;
    bool IMaterialDatePickerCalendarSource.IsYearSelectable(int year) => IsYearEnabled(year);
    void IMaterialDatePickerCalendarSource.Pick(DateOnly date)
    {
        if (IsSelectable(date))
        {
            SelectedDate = date;
        }
    }

    /// <summary>Whether a date satisfies the bounds, the year range and the custom constraints.</summary>
    public bool IsSelectable(DateOnly date) => date.Year >= FirstYear && date.Year <= LastYear &&
        (MinimumDate is null || date >= MinimumDate) && (MaximumDate is null || date <= MaximumDate) &&
        IsYearEnabled(date.Year) && IsDateEnabled(date);

    /// <summary>Moves the visible month while preserving the day selection, within the months the bounds and the year range leave.</summary>
    public void MoveMonth(int months) =>
        DisplayedMonth = MaterialDatePickerFormat.MoveMonth(DisplayedMonth, months, MinimumDate, MaximumDate, FirstYear, LastYear);

    /// <summary>Moves the visible month to the given year.</summary>
    public void ShowYear(int year) => DisplayedMonth = new DateOnly(
        Math.Clamp(year, Math.Max(FirstYear, MinimumDate?.Year ?? 1), Math.Min(LastYear, MaximumDate?.Year ?? 9999)), DisplayedMonth.Month, 1);

    /// <summary>Attempts an explicit culture-aware text entry; invalid or disabled dates leave selection intact.</summary>
    public bool TrySetText(string? text)
    {
        if (!DateOnly.TryParse(text, DateFormat, DateTimeStyles.AllowWhiteSpaces, out var date) || !IsSelectable(date))
        {
            return false;
        }
        SelectedDate = date;
        DisplayedMonth = date;
        return true;
    }
}
