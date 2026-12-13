using System.Globalization;
using System.Text.RegularExpressions;

namespace Fuju.Material;

/// <summary>A date typed as digits: its pattern with and without delimiters, as internal/CalendarModel.kt's DateInputFormat.</summary>
internal sealed class MaterialDateInputFormat(string patternWithDelimiters, char delimiter)
{
    public string PatternWithDelimiters { get; } = patternWithDelimiters;

    public char Delimiter { get; } = delimiter;

    public string PatternWithoutDelimiters { get; } = patternWithDelimiters.Replace(delimiter.ToString(), "");
}

/// <summary>The date pickers' month arithmetic and text: what the reference takes from its CalendarModel.</summary>
internal static partial class MaterialDatePickerFormat
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    public static DateOnly FirstOfMonth(DateOnly date) => new(date.Year, date.Month, 1);

    /// <summary>Source: internal/CalendarModel.kt, CalendarMonth.indexIn.</summary>
    public static int MonthIndex(DateOnly month, int firstYear) => (month.Year - firstYear) * 12 + month.Month - 1;

    public static DateOnly MonthAt(int index, int firstYear) => new(firstYear + index / 12, index % 12 + 1, 1);

    /// <summary>Source: DatePicker.kt, numberOfMonthsInRange.</summary>
    public static int MonthCount(int firstYear, int lastYear) => (lastYear - firstYear + 1) * 12;

    /// <summary>Source: internal/CalendarModel.kt, CalendarMonth.daysFromStartOfWeekToFirstOfMonth.</summary>
    public static int DaysFromStartOfWeek(DateOnly month, DayOfWeek firstDayOfWeek) =>
        ((int)month.DayOfWeek - (int)firstDayOfWeek + 7) % 7;

    /// <summary>
    /// The month shown at first. Source: DatePicker.kt, BaseDatePickerStateImpl: the selected date's month, or today's.
    /// Ours: brought inside the bounds and the year range, so the first month shown is one a date can be chosen in.
    /// </summary>
    public static DateOnly InitialMonth(DateOnly? selected, DateOnly? minimum, DateOnly? maximum, int firstYear, int lastYear)
    {
        DateOnly initial = selected ?? Today;
        if (minimum is { } min && initial < min)
        {
            initial = min;
        }
        if (maximum is { } max && initial > max)
        {
            initial = max;
        }
        if (initial.Year < firstYear)
        {
            initial = new DateOnly(firstYear, 1, 1);
        }
        if (initial.Year > lastYear)
        {
            initial = new DateOnly(lastYear, 12, 1);
        }
        return FirstOfMonth(initial);
    }

    public static DateOnly MoveMonth(DateOnly displayed, int months, DateOnly? minimum, DateOnly? maximum, int firstYear, int lastYear)
    {
        long current = (long)displayed.Year * 12 + displayed.Month - 1;
        long min = Math.Max((long)firstYear * 12, minimum is { } a ? (long)a.Year * 12 + a.Month - 1 : long.MinValue);
        long max = Math.Min((long)lastYear * 12 + 11, maximum is { } b ? (long)b.Year * 12 + b.Month - 1 : long.MaxValue);
        long target = Math.Clamp(current + months, min, max);
        return new DateOnly((int)(target / 12), (int)(target % 12) + 1, 1);
    }

    /// <summary>
    /// The month and year over a month: the reference's "yMMMM" skeleton (DatePickerDefaults.YearMonthSkeleton).
    /// Ours: .NET has no skeleton formatter, so this is the culture's own year-month pattern.
    /// </summary>
    public static string MonthYear(DateOnly month, DateTimeFormatInfo format) =>
        month.ToString(format.YearMonthPattern, format);

    /// <summary>
    /// The headline's date: the reference's "yMMMd" skeleton (DatePickerDefaults.YearAbbrMonthDaySkeleton).
    /// Ours: .NET has no skeleton formatter, so this is the culture's long date without its weekday and with the month
    /// abbreviated.
    /// </summary>
    public static string Headline(DateOnly date, DateTimeFormatInfo format) => date.ToString(HeadlinePattern(format), format);

    internal static string HeadlinePattern(DateTimeFormatInfo format)
    {
        string pattern = WeekdayInPattern().Replace(format.LongDatePattern, "");
        pattern = pattern.Replace("MMMM", "MMM").Trim(' ', ',', '.', '/', '-');
        return pattern.Length == 0 ? format.ShortDatePattern : pattern;
    }

    // The weekday with the separators that tie it to the rest: "dddd, " at the start, ", dddd" or " dddd" at the end.
    [GeneratedRegex(@"^\s*d{3,4}\s*[,.]?\s*|\s*[,.]?\s*d{3,4}\s*$|d{3,4}")]
    private static partial Regex WeekdayInPattern();

    /// <summary>
    /// A date read out: the reference's "yMMMMEEEEd" skeleton (DatePickerDefaults.YearMonthWeekdayDaySkeleton), the
    /// culture's long date here.
    /// </summary>
    public static string Description(DateOnly date, DateTimeFormatInfo format) => date.ToString("D", format);

    /// <summary>A number in the culture's digits, as the reference's toLocalString.</summary>
    public static string Number(int value, DateTimeFormatInfo format) => value.ToString(format);

    /// <summary>
    /// A weekday's letter. Source: internal/CalendarModel.kt, weekdayNames pairs the full name with the narrow one.
    /// Ours: .NET has no narrow weekday names, so this is the first text element of the culture's shortest name.
    /// </summary>
    public static string NarrowWeekday(DayOfWeek day, DateTimeFormatInfo format)
    {
        string shortest = format.GetShortestDayName(day);
        return shortest.Length == 0 ? shortest : StringInfo.GetNextTextElement(shortest);
    }

    /// <summary>Source: internal/CalendarModel.kt, datePatternAsInputFormat, applied to the culture's short date pattern.</summary>
    public static MaterialDateInputFormat InputFormat(DateTimeFormatInfo format)
    {
        string pattern = NotPatternCharacter().Replace(format.ShortDatePattern, "");
        pattern = Days().Replace(pattern, "dd");
        pattern = Months().Replace(pattern, "MM");
        pattern = Years().Replace(pattern, "yyyy");
        pattern = pattern.Replace("My", "M/y");
        if (pattern.EndsWith('.'))
        {
            pattern = pattern[..^1];
        }
        Match delimiter = DelimiterCharacter().Match(pattern);
        // Ours: the reference fails on a pattern without a delimiter; a .NET culture may have one, and takes ISO order.
        if (!delimiter.Success || pattern.Replace(delimiter.Value, "").Length != 8)
        {
            return new MaterialDateInputFormat("yyyy-MM-dd", '-');
        }
        return new MaterialDateInputFormat(pattern, delimiter.Value[0]);
    }

    [GeneratedRegex(@"[^dMy/\-.]")]
    private static partial Regex NotPatternCharacter();
    [GeneratedRegex("d{1,2}")]
    private static partial Regex Days();
    [GeneratedRegex("M{1,2}")]
    private static partial Regex Months();
    [GeneratedRegex("y{1,4}")]
    private static partial Regex Years();
    [GeneratedRegex(@"[/\-.]")]
    private static partial Regex DelimiterCharacter();

    /// <summary>Digits typed for a date, in the input format; null when they are not a date.</summary>
    public static DateOnly? ParseInput(string digits, MaterialDateInputFormat format) =>
        DateOnly.TryParseExact(digits, format.PatternWithoutDelimiters, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date)
            ? date
            : null;

    /// <summary>A date as the digits typed for it.</summary>
    public static string InputDigits(DateOnly date, MaterialDateInputFormat format) =>
        date.ToString(format.PatternWithoutDelimiters, CultureInfo.InvariantCulture);

    /// <summary>Source: DateInput.kt, DateOutputTransformation: the delimiters appear as soon as their place is reached.</summary>
    public static string WithDelimiters(string digits, MaterialDateInputFormat format)
    {
        int first = format.PatternWithDelimiters.IndexOf(format.Delimiter);
        int second = format.PatternWithDelimiters.LastIndexOf(format.Delimiter);
        string text = digits;
        if (first >= 0 && first <= text.Length)
        {
            text = text.Insert(first, format.Delimiter.ToString());
        }
        if (second > first && second <= text.Length)
        {
            text = text.Insert(second, format.Delimiter.ToString());
        }
        return text;
    }
}
