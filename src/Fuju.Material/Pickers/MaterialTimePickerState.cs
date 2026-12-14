using System.Globalization;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Observable, validated time state shared by the clock and keyboard presentations.</summary>
public sealed class MaterialTimePickerState
{
    private readonly Signal<TimeOnly> _time;
    private readonly Signal<int> _segment = new((int)MaterialTimePickerPart.Hour);
    private readonly Signal<int> _mode = new((int)MaterialTimePickerDisplayMode.Picker);
    private readonly Signal<string> _hourText, _minuteText;
    private readonly Signal<bool> _valid = new(true);

    /// <summary>Creates a state with a 24-hour or localized 12-hour display.</summary>
    /// <param name="initialTime">The time the picker starts on.</param>
    /// <param name="use24HourClock">
    /// Whether the clock is a 24-hour one; <see langword="null"/>, the default, takes it from the time format, as
    /// rememberTimePickerState's <c>is24Hour = is24HourFormat</c> takes it from the system.
    /// </param>
    /// <param name="culture">The culture of the digits and the period labels; the current culture by default.</param>
    /// <param name="timeFormat">The time format; the culture's by default.</param>
    public MaterialTimePickerState(TimeOnly initialTime = default, bool? use24HourClock = null, CultureInfo? culture = null, DateTimeFormatInfo? timeFormat = null)
    {
        Culture = culture ?? CultureInfo.CurrentCulture;
        TimeFormat = CloneTimeFormat(timeFormat ?? Culture.DateTimeFormat);
        Use24HourClock = use24HourClock ?? Uses24HourClock(TimeFormat);
        _time = new(initialTime);
        _hourText = new(FormatHour(initialTime));
        _minuteText = new(FormatDigits(initialTime.Minute, 2));
    }
    /// <summary>Current selected time, in 24-hour canonical form.</summary>
    public TimeOnly Time { get => _time.Value; set => SetTime(value); }
    /// <summary>True for a 00–23 dial without AM/PM.</summary>
    public bool Use24HourClock { get; }
    /// <summary>Formatting culture used for input digits and period labels.</summary>
    public CultureInfo Culture { get; }
    /// <summary>AM and PM labels. Empty invariant designators use the explicit English defaults.</summary>
    public DateTimeFormatInfo TimeFormat { get; }
    /// <summary>AM designator with an English fallback when globalization data has no label.</summary>
    public string AmDesignator => string.IsNullOrWhiteSpace(TimeFormat.AMDesignator) ? "AM" : TimeFormat.AMDesignator;
    /// <summary>PM designator with an English fallback when globalization data has no label.</summary>
    public string PmDesignator => string.IsNullOrWhiteSpace(TimeFormat.PMDesignator) ? "PM" : TimeFormat.PMDesignator;
    /// <summary>Selected clock hand.</summary>
    public MaterialTimePickerPart Segment { get => (MaterialTimePickerPart)_segment.Value; set => _segment.Value = (int)value; }
    /// <summary>Clock face or validated text entry.</summary>
    public MaterialTimePickerDisplayMode Mode { get => (MaterialTimePickerDisplayMode)_mode.Value; set => _mode.Value = (int)value; }
    /// <summary>Whether both text fields currently form a valid time.</summary>
    public bool IsInputValid => _valid.Value;
    /// <summary>Hour text, retaining partially typed values.</summary>
    public string HourText => _hourText.Value;
    /// <summary>Minute text, retaining partially typed values.</summary>
    public string MinuteText => _minuteText.Value;

    /// <summary>Sets a canonical time and refreshes its editable representation.</summary>
    public void SetTime(TimeOnly value)
    {
        _time.Value = value;
        _hourText.Value = FormatHour(value);
        _minuteText.Value = FormatDigits(value.Minute, 2);
        _valid.Value = true;
    }
    /// <summary>Updates and validates editable fields; valid values immediately update the canonical time.</summary>
    public void SetInput(string hour, string minute)
    {
        _hourText.Value = hour; _minuteText.Value = minute;
        bool hOk = TryParseHourField(hour, Use24HourClock, out int h);
        bool mOk = TryParseMinuteField(minute, out int m);
        // Source: TimePicker.kt, TimeInputTransformation.transformInput and isValidHour: on a 12-hour clock a typed 0 is the
        // period's own twelve (midnight, or noon in the afternoon), as a typed 12 is, so 0 to 12 are valid.
        int max = Use24HourClock ? 23 : 12, min = 0;
        _valid.Value = hOk && mOk && h >= min && h <= max && m is >= 0 and <= 59;
        if (_valid.Value)
        {
            int hour24 = Use24HourClock ? h : (h % 12) + (_time.Value.Hour >= 12 ? 12 : 0);
            _time.Value = new TimeOnly(hour24, m);
        }
    }
    /// <summary>Toggles between AM and PM without changing the displayed 12-hour value.</summary>
    public void TogglePeriod() => SetPeriod(_time.Value.Hour < 12);
    /// <summary>
    /// Sets AM or PM while retaining the 12-hour clock value. Nothing changes while the hour text holds no valid hour, and
    /// the minute text is left as it is.
    /// </summary>
    // Source: TimePicker.kt, PeriodToggleImpl: onClick = { if (state.isPm && state.isHourInputValid) state.hour -= 12 }, and
    // the reverse for PM.
    public void SetPeriod(bool pm)
    {
        if ((_time.Value.Hour >= 12) == pm)
            return;
        if (!TryParseHourField(_hourText.Value, Use24HourClock, out int typed) || typed < 0 || typed > (Use24HourClock ? 23 : 12))
            return;
        var value = new TimeOnly(_time.Value.Hour % 12 + (pm ? 12 : 0), _time.Value.Minute);
        _time.Value = value;
        _hourText.Value = FormatHour(value);
    }
    // Source: TimePicker.kt shows the hour with toLocalString(minDigits = 2) on either clock, in the readout and the field.
    internal string FormatHour(TimeOnly t) => FormatDigits(Use24HourClock ? t.Hour : (t.Hour % 12 == 0 ? 12 : t.Hour % 12), 2);
    internal string FormatDigits(int value, int minimumDigits) => FormatWithDigits(value, minimumDigits, Culture.NumberFormat.NativeDigits);
    internal static string FormatWithDigits(int value, int minimumDigits, string[] nativeDigits)
    {
        string ascii = value.ToString(minimumDigits == 2 ? "00" : "0", CultureInfo.InvariantCulture);
        if (nativeDigits.Length != 10 || nativeDigits[0] == "0")
        {
            return ascii;
        }
        var result = new System.Text.StringBuilder(ascii.Length);
        foreach (char digit in ascii)
        {
            result.Append(nativeDigits[digit - '0']);
        }
        return result.ToString();
    }
    // Source: TimePicker.kt, TimeInputTransformation.transformInput: a field emptied of its text sets hourInput to 0, or to
    // 12 in the afternoon of a 12-hour clock, and minuteInput to 0, which are valid: an empty hour is midnight or noon and
    // an empty minute is the hour itself.
    internal static bool TryParseHourField(string text, bool use24HourClock, out int value)
    {
        if (text.Length != 0)
            return TryParseDigits(text, out value);
        value = use24HourClock ? 0 : 12;
        return true;
    }

    internal static bool TryParseMinuteField(string text, out int value)
    {
        if (text.Length != 0)
            return TryParseDigits(text, out value);
        value = 0;
        return true;
    }

    internal static bool TryParseDigits(string text, out int value)
    {
        value = 0;
        if (text.Length == 0)
        {
            return false;
        }
        foreach (char digit in text)
        {
            int numeric = (int)char.GetNumericValue(digit);
            if (numeric is < 0 or > 9 || char.GetUnicodeCategory(digit) != UnicodeCategory.DecimalDigitNumber)
            {
                return false;
            }
            value = value * 10 + numeric;
        }
        return true;
    }
    // Source: TimePicker.kt, rememberTimePickerState: is24Hour defaults to is24HourFormat, the system's setting
    // (TimeFormat.android.kt, DateFormat.is24HourFormat).
    // Ours: .NET carries that setting in the short time pattern: an "H" or "k" hour is a 24-hour clock's, "h" or "K" a
    // 12-hour one's. A quoted literal is skipped.
    internal static bool Uses24HourClock(DateTimeFormatInfo format)
    {
        bool quoted = false;
        foreach (char c in format.ShortTimePattern)
        {
            if (c == '\'')
                quoted = !quoted;
            else if (!quoted && c is 'H' or 'k')
                return true;
            else if (!quoted && c is 'h' or 'K')
                return false;
        }

        return false;
    }

    private static DateTimeFormatInfo CloneTimeFormat(DateTimeFormatInfo format) => (DateTimeFormatInfo)format.Clone();
}
