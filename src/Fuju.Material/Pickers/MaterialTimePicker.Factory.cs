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

/// <summary>Material 3 clock dial and validated keyboard time entry.</summary>
public static class MaterialTimePicker
{
    /// <summary>Creates a picker backed by caller-owned observable state.</summary>
    internal static MaterialTimePickerNode Create(MaterialTimePickerState state, string accessibleName = "Select time") => new(state, accessibleName);

    /// <summary>Creates a picker for a dialog that offers the form toggle in its own actions.</summary>
    internal static MaterialTimePickerNode CreateForDialog(MaterialTimePickerState state) =>
        new(state, "Select time", inlineToggles: false);
    /// <summary>Creates a picker backed by caller-owned time getter and setter.</summary>
    internal static MaterialTimePickerNode Create(
        Func<TimeOnly> time, Action<TimeOnly> setTime,
        bool? use24HourClock = null, CultureInfo? culture = null,
        DateTimeFormatInfo? timeFormat = null, string accessibleName = "Select time")
    {
        ArgumentNullException.ThrowIfNull(time); ArgumentNullException.ThrowIfNull(setTime);
        CultureInfo resolvedCulture = culture ?? CultureInfo.CurrentCulture;
        DateTimeFormatInfo resolvedFormat = timeFormat ?? resolvedCulture.DateTimeFormat;
        return new MaterialTimePickerNode(time, setTime, use24HourClock ?? MaterialTimePickerState.Uses24HourClock(resolvedFormat),
            resolvedCulture, resolvedFormat, accessibleName);
    }
}
