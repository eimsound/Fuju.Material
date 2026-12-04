using Fuju;

namespace Fuju.Material;

/// <summary>The calendar's own mode icons: what the picker's display-mode toggle draws in each mode.</summary>
/// <remarks>
/// DatePicker.kt's <c>DisplayModeToggleButton</c> draws <c>Icons.Filled.DateRange</c> to return to the calendar and
/// <c>Icons.Filled.Edit</c> to enter a date by hand; the calendar comes from the core's glyphs and the input mode from the
/// keyboard affordance the time picker already carries.
/// </remarks>
internal static class MaterialDatePickerIcons
{
    /// <summary>The calendar month glyph, from the core's <see cref="Glyphs.Calendar"/>.</summary>
    public static VectorPath Calendar => Glyphs.Calendar;

    /// <summary>The keyboard glyph, the input-mode affordance the pickers share.</summary>
    public static VectorPath Input => MaterialTimePickerIcons.Keyboard;
}
