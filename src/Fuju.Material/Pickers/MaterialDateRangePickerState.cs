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
        ValidatePair(selectedStartDate, selectedEndDate);
        _start = selectedStartDate;
        _end = selectedEndDate;
        DateOnly initial = selectedStartDate ?? DateOnly.FromDateTime(DateTime.Today);
        if (MinimumDate is { } min && initial < min)
        {
            initial = min;
        }
        if (MaximumDate is { } max && initial > max)
        {
            initial = max;
        }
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
        if (_start == start && _end == end)
        {
            return;
        }
        _start = start;
        _end = end;
        _revision.Value++;
        SelectionChanged?.Invoke(start, end);
    }

    /// <summary>Selects a day. The first choice starts a range; the next completes it; an earlier day restarts it.</summary>
    public bool Select(DateOnly date)
    {
        if (!IsSelectable(date))
        {
            return false;
        }
        if (_start is null || _end is not null)
        {
            SetSelection(date, null);
        }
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
