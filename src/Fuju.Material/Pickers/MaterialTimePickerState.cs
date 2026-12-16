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
    /// Forces a 24-hour or 12-hour clock. When omitted a mounted picker uses the explicit time format or culture
    /// if supplied, then the user's clock preference.
    /// </param>
    /// <param name="culture">An explicit culture for the digits, day periods and time format.</param>
    /// <param name="timeFormat">An explicit time format, taking precedence over the culture.</param>
    public MaterialTimePickerState(TimeOnly initialTime = default, bool? use24HourClock = null, CultureInfo? culture = null, DateTimeFormatInfo? timeFormat = null)
    {
        Options = new MaterialClockOptions(use24HourClock, culture, timeFormat);
        Culture = culture ?? CultureInfo.CurrentCulture;
        TimeFormat = CloneTimeFormat(timeFormat ?? Culture.DateTimeFormat);
        Use24HourClock = use24HourClock ?? Uses24HourClock(TimeFormat);
        _time = new(initialTime);
        _hourText = new(FormatHour(initialTime));
        _minuteText = new(FormatDigits(initialTime.Minute, 2));
    }
    internal MaterialClockOptions Options { get; }

    // Ours: carry explicit choices into the isolated dialog, leaving defaulted preferences open.
    internal MaterialTimePickerState Draft() =>
        new(Time, Options.Use24, Options.Culture, Options.Format) { Mode = Mode };

    /// <summary>Current selected time, in 24-hour canonical form.</summary>
    public TimeOnly Time { get => _time.Value; set => SetTime(value); }
    /// <summary>The clock used by the state's own input methods. Mounted pickers resolve omitted settings per locale.</summary>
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
    /// <summary>Whether this state's last input is valid. A mounted picker exposes its own <see cref="MaterialTimePickerNode.IsInputValid"/>.</summary>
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
        return MaterialDigits.Localize(ascii, nativeDigits);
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
        if (MaterialDigits.Normalize(text) is not { Length: > 0 } digits)
            return false;
        foreach (char digit in digits)
        {
            if (value > (int.MaxValue - (digit - '0')) / 10)
                return false;
            value = value * 10 + (digit - '0');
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
