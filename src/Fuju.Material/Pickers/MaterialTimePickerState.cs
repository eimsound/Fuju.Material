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
    public MaterialTimePickerState(TimeOnly initialTime = default, bool use24HourClock = false, CultureInfo? culture = null, DateTimeFormatInfo? timeFormat = null)
    {
        Use24HourClock = use24HourClock;
        Culture = culture ?? CultureInfo.CurrentCulture;
        TimeFormat = CloneTimeFormat(timeFormat ?? Culture.DateTimeFormat);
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
        bool hOk = TryParseDigits(hour, out int h);
        bool mOk = TryParseDigits(minute, out int m);
        int max = Use24HourClock ? 23 : 12, min = Use24HourClock ? 0 : 1;
        _valid.Value = hOk && mOk && h >= min && h <= max && m is >= 0 and <= 59;
        if (_valid.Value)
        {
            int hour24 = Use24HourClock ? h : (h % 12) + (_time.Value.Hour >= 12 ? 12 : 0);
            _time.Value = new TimeOnly(hour24, m);
        }
    }
    internal void SetHour(int hour)
    {
        int h24 = Use24HourClock ? hour : (hour % 12) + (_time.Value.Hour >= 12 ? 12 : 0);
        SetTime(new TimeOnly(h24, _time.Value.Minute));
        if (Segment == MaterialTimePickerPart.Hour) Segment = MaterialTimePickerPart.Minute;
    }
    internal void SetMinute(int minute) => SetTime(new TimeOnly(_time.Value.Hour, Math.Clamp(minute, 0, 59)));
    /// <summary>Toggles between AM and PM without changing the displayed 12-hour value.</summary>
    public void TogglePeriod() => SetTime(_time.Value.AddHours(12));
    /// <summary>Sets AM or PM while retaining the 12-hour clock value.</summary>
    public void SetPeriod(bool pm)
    {
        int hour = _time.Value.Hour % 12 + (pm ? 12 : 0);
        SetTime(new TimeOnly(hour, _time.Value.Minute));
    }
    internal string FormatHour(TimeOnly t) => FormatDigits(Use24HourClock ? t.Hour : (t.Hour % 12 == 0 ? 12 : t.Hour % 12), Use24HourClock ? 2 : 1);
    internal string FormatDigits(int value, int minimumDigits) => FormatWithDigits(value, minimumDigits, Culture.NumberFormat.NativeDigits);
    internal static string FormatWithDigits(int value, int minimumDigits, string[] nativeDigits)
    {
        string ascii = value.ToString(minimumDigits == 2 ? "00" : "0", CultureInfo.InvariantCulture);
        if (nativeDigits.Length != 10 || nativeDigits[0] == "0") return ascii;
        var result = new System.Text.StringBuilder(ascii.Length);
        foreach (char digit in ascii) result.Append(nativeDigits[digit - '0']);
        return result.ToString();
    }
    internal static bool TryParseDigits(string text, out int value)
    {
        value = 0;
        if (text.Length == 0) return false;
        foreach (char digit in text)
        {
            int numeric = (int)char.GetNumericValue(digit);
            if (numeric is < 0 or > 9 || char.GetUnicodeCategory(digit) != UnicodeCategory.DecimalDigitNumber) return false;
            value = value * 10 + numeric;
        }
        return true;
    }
    private static DateTimeFormatInfo CloneTimeFormat(DateTimeFormatInfo format) => (DateTimeFormatInfo)format.Clone();
}
