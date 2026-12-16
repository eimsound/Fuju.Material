using System.Globalization;

namespace Fuju.Material;

/// <summary>Explicit choices shared by a state, its pickers and their dialog drafts.</summary>
internal sealed class MaterialClockOptions
{
    internal MaterialClockOptions(bool? use24, CultureInfo? culture, DateTimeFormatInfo? format)
    {
        Culture = culture;
        if ((format ?? culture?.DateTimeFormat) is { } custom)
            Format = DateTimeFormatInfo.ReadOnly((DateTimeFormatInfo)custom.Clone());
        // Source: TimePicker.kt, rememberTimePickerState defaults to is24HourFormat.
        // Ours: an explicit .NET time format supplies its own clock unless the caller specified one.
        Use24 = use24 ?? (Format is null ? null : MaterialTimePickerState.Uses24HourClock(Format));
        Digits = culture?.NumberFormat.NativeDigits;
    }

    internal bool? Use24 { get; }
    internal CultureInfo? Culture { get; }
    internal DateTimeFormatInfo? Format { get; }
    internal string[]? Digits { get; }
}
