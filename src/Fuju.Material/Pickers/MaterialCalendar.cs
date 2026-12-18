using System.Globalization;

namespace Fuju.Material;

/// <summary>Only choices the caller made. The state's standalone parsing API keeps its construction-time defaults.</summary>
internal sealed class MaterialCalendarOptions(CultureInfo? culture, DateTimeFormatInfo? format, DayOfWeek? firstDay,
    IMaterialDatePickerFormatter? formatter = null)
{
    internal IMaterialDatePickerFormatter? Formatter { get; } = formatter;

    internal DateTimeFormatInfo? Format { get; } = Gregorian(format ?? culture?.DateTimeFormat);
    internal DayOfWeek? FirstDay { get; } = firstDay;
    internal string[]? Digits { get; } = culture?.NumberFormat.NativeDigits;

    // Source: CalendarModelImpl.android.kt, getMonth(year, month) constructs an ISO LocalDate.
    // Ours: a .NET culture may default to a different calendar. Change the copy, leaving the caller's
    // culture and the standalone state alone. The month title and every day must describe the same grid.
    private static DateTimeFormatInfo? Gregorian(DateTimeFormatInfo? source)
    {
        if (source is null)
            return null;
        DateTimeFormatInfo display = (DateTimeFormatInfo)source.Clone();
        if (display.Calendar is not GregorianCalendar)
            display.Calendar = new GregorianCalendar();
        return DateTimeFormatInfo.ReadOnly(display);
    }

    // Ours: the same selection can be presented under two different providers. Read at the consuming
    // node, never in the state constructor or from the thread's culture during a UI event.
    internal MaterialCalendar Current => new(this, UiLocale.Current);
}

/// <summary>A Gregorian presentation for one binding or edit.</summary>
internal readonly struct MaterialCalendar(MaterialCalendarOptions options, UiLocale locale)
{
    internal DateTimeFormatInfo Format => options.Format ?? locale.Dates.Format;

    // Source: CalendarModelImpl.android.kt, firstDayOfWeek and weekdayNames.
    internal DayOfWeek FirstDay => options.FirstDay ?? Format.FirstDayOfWeek;
    private DayOfWeek Weekday(int index) => (DayOfWeek)(((int)FirstDay + index) % MaterialDatePickerTokens.DaysInWeek);
    internal string Name(int index) => Format.GetDayName(Weekday(index));
    internal string NarrowName(int index) => options.Format is null
        ? locale.Dates.NarrowDayName(Weekday(index))
        : MaterialDatePickerFormat.NarrowWeekday(Weekday(index), Format);

    // Source: DatePicker.kt, DatePickerDefaults.YearMonthSkeleton, YearAbbrMonthDaySkeleton and YearMonthWeekdayDaySkeleton.
    // A formatter's text is used as it is.
    internal string MonthYear(DateOnly month) => options.Formatter is { } formatter
        ? formatter.FormatMonthYear(month, Format)
        : Digits(MaterialDatePickerFormat.MonthYear(month, Format));
    internal string Headline(DateOnly date) => options.Formatter is { } formatter
        ? formatter.FormatDate(date, Format, forAccessibility: false)
        : Digits(options.Format is null
            ? date.ToString(locale.Dates.AbbreviatedDatePattern, Format)
            : MaterialDatePickerFormat.Headline(date, Format));
    internal string Description(DateOnly date) => options.Formatter is { } formatter
        ? formatter.FormatDate(date, Format, forAccessibility: true)
        : Digits(MaterialDatePickerFormat.Description(date, Format));
    internal string Number(int value) => Digits(value.ToString(CultureInfo.InvariantCulture));

    internal string Digits(string text) => options.Digits is { } digits
        ? MaterialDigits.Localize(text, digits)
        : locale.Dates.LocalizeDigits(text);
}
