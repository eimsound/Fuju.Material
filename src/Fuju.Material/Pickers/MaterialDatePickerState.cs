using System.Collections.Generic;
using System.Globalization;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Caller-owned selection and constraints for a Material date picker.</summary>
public sealed class MaterialDatePickerState
{
    private readonly Signal<int> _revision = new(0);
    private DateOnly? _selected;
    private DateOnly _displayed;

    /// <summary>Creates state with an optional initially selected date and inclusive bounds.</summary>
    public MaterialDatePickerState(DateOnly? selectedDate = null, DateOnly? minimumDate = null,
        DateOnly? maximumDate = null, Func<DateOnly, bool>? isDateEnabled = null,
        CultureInfo? culture = null, DayOfWeek? firstDayOfWeek = null, DateTimeFormatInfo? dateFormat = null)
    {
        if (minimumDate > maximumDate)
        {
            throw new ArgumentException("The minimum date must not follow the maximum date.");
        }
        MinimumDate = minimumDate;
        MaximumDate = maximumDate;
        IsDateEnabled = isDateEnabled ?? (static _ => true);
        Culture = culture ?? CultureInfo.CurrentCulture;
        DateFormat = dateFormat ?? Culture.DateTimeFormat;
        FirstDayOfWeek = firstDayOfWeek ?? DateFormat.FirstDayOfWeek;
        if (selectedDate is { } initial && !IsSelectable(initial))
            throw new ArgumentOutOfRangeException(nameof(selectedDate), "The selected date must satisfy the configured date constraints.");
        _selected = selectedDate;
        DateOnly initialMonth = selectedDate ?? DateOnly.FromDateTime(DateTime.Today);
        if (MinimumDate is { } minimum && initialMonth < minimum)
        {
            initialMonth = minimum;
        }
        if (MaximumDate is { } maximum && initialMonth > maximum)
        {
            initialMonth = maximum;
        }
        _displayed = new DateOnly(initialMonth.Year, initialMonth.Month, 1);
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
            _revision.Value++;
            SelectionChanged?.Invoke(value);
        }
    }
    /// <summary>Raised after a calendar or valid text entry changes the committed selection.</summary>
    public event Action<DateOnly?>? SelectionChanged;
    /// <summary>The first day of the month currently displayed.</summary>
    public DateOnly DisplayedMonth { get => _displayed; set { _displayed = new DateOnly(value.Year, value.Month, 1); _revision.Value++; } }
    /// <summary>Inclusive minimum selectable date.</summary>
    public DateOnly? MinimumDate { get; }
    /// <summary>Inclusive maximum selectable date.</summary>
    public DateOnly? MaximumDate { get; }
    /// <summary>Additional date filter, used in addition to the inclusive bounds.</summary>
    public Func<DateOnly, bool> IsDateEnabled { get; }
    /// <summary>Presentation and parsing culture.</summary>
    public CultureInfo Culture { get; }
    /// <summary>Culture-specific calendar names and parsing/formatting patterns. Supply this to localize in invariant-globalization deployments.</summary>
    public DateTimeFormatInfo DateFormat { get; }
    /// <summary>First weekday shown in the calendar.</summary>
    public DayOfWeek FirstDayOfWeek { get; }
    internal int Revision => _revision.Value;
    internal bool TryGetCalendarDate(int cell, out DateOnly date)
    {
        int offset = ((int)DisplayedMonth.DayOfWeek - (int)FirstDayOfWeek + 7) % 7;
        int dayNumber = DisplayedMonth.DayNumber - offset + cell;
        if ((uint)dayNumber > (uint)DateOnly.MaxValue.DayNumber) { date = default; return false; }
        date = DateOnly.FromDayNumber(dayNumber);
        return true;
    }
    /// <summary>Whether a date satisfies the bounds and custom constraint.</summary>
    public bool IsSelectable(DateOnly date) => (MinimumDate is null || date >= MinimumDate) &&
        (MaximumDate is null || date <= MaximumDate) && IsDateEnabled(date);
    /// <summary>Moves the visible month while preserving the day selection.</summary>
    public void MoveMonth(int months)
    {
        int month = (DisplayedMonth.Year - 1) * 12 + DisplayedMonth.Month - 1;
        int min = (MinimumDate?.Year - 1 ?? 0) * 12 + (MinimumDate?.Month ?? 1) - 1;
        int max = (MaximumDate?.Year - 1 ?? 9998) * 12 + (MaximumDate?.Month ?? 12) - 1;
        int target = (int)Math.Clamp((long)month + months, min, max);
        DisplayedMonth = new DateOnly(target / 12 + 1, target % 12 + 1, 1);
    }
    /// <summary>Moves the visible month to the given year.</summary>
    public void ShowYear(int year) => DisplayedMonth = new DateOnly(Math.Clamp(year, MinimumDate?.Year ?? 1, MaximumDate?.Year ?? 9999), DisplayedMonth.Month, 1);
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
