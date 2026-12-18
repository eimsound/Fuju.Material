using System.Globalization;

namespace Fuju.Material;

/// <summary>Formats the dates a date picker shows and announces, in place of its own patterns.</summary>
/// <remarks>
/// Source: DatePicker.kt, <c>DatePickerFormatter</c>: <c>formatMonthYear</c> for the month above the days and the
/// months of a range, and <c>formatDate</c> for the headline and, for assistive technology, the headline and each
/// day. Ours: the formatter is given to the state, beside the culture and the format, and gets the Gregorian
/// <see cref="DateTimeFormatInfo"/> the picker is shown in; its text is used as it is, without the picker's own digit
/// substitution.
/// </remarks>
public interface IMaterialDatePickerFormatter
{
    /// <summary>The month and year of a month, as the month shown above the days.</summary>
    /// <param name="month">The first day of the month.</param>
    /// <param name="format">The format the picker is shown in.</param>
    string FormatMonthYear(DateOnly month, DateTimeFormatInfo format);

    /// <summary>A date, as the headline shows it or as assistive technology announces it.</summary>
    /// <param name="date">The date.</param>
    /// <param name="format">The format the picker is shown in.</param>
    /// <param name="forAccessibility">Whether the text is announced rather than shown; the source's default for it
    /// is the date in full, with the day of the week.</param>
    string FormatDate(DateOnly date, DateTimeFormatInfo format, bool forAccessibility);
}
