using System.Globalization;

namespace Fuju.Material;

/// <summary>What the calendar parts read from either picker's state: the months shown, the selection and its rules.</summary>
internal interface IMaterialDatePickerCalendarSource
{
    /// <summary>Changes with the selection; tracked.</summary>
    int SelectionRevision { get; }

    /// <summary>Changes with the displayed month; tracked.</summary>
    int MonthRevision { get; }

    /// <summary>Changes with the display mode; tracked.</summary>
    MaterialDatePickerDisplayMode DisplayMode { get; set; }

    DateTimeFormatInfo DateFormat { get; }

    DayOfWeek FirstDayOfWeek { get; }

    int FirstYear { get; }

    int LastYear { get; }

    DateOnly DisplayedMonth { get; set; }

    /// <summary>The selected date, or a range's start.</summary>
    DateOnly? Start { get; }

    /// <summary>A range's end; always null for a single date.</summary>
    DateOnly? End { get; }

    /// <summary>Whether the state holds a range, which draws the days between its ends.</summary>
    bool IsRange { get; }

    bool IsSelectable(DateOnly date);

    bool IsYearSelectable(int year);

    /// <summary>A day was clicked.</summary>
    void Pick(DateOnly date);
}
