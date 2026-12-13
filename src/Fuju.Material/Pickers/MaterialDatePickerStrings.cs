namespace Fuju.Material;

/// <summary>
/// The date pickers' user-visible text: the English values of androidx.compose.material3 1.5.0's string resources
/// (material3-android-1.5.0.aar, res/values/values.xml), named as internal/Strings.kt names them.
/// </summary>
internal static class MaterialDatePickerStrings
{
    // Source: m3c_date_picker_title.
    public const string DatePickerTitle = "Select date";
    // Source: m3c_date_picker_headline.
    public const string DatePickerHeadline = "Selected date";
    // Source: m3c_date_picker_year_picker_pane_title.
    public const string DatePickerYearPickerPaneTitle = "Year picker visible";
    // Source: m3c_date_picker_switch_to_year_selection.
    public const string DatePickerSwitchToYearSelection = "Activate to change the year";
    // Source: m3c_date_picker_switch_to_day_selection.
    public const string DatePickerSwitchToDaySelection = "Activate to change month and date";
    // Source: m3c_date_picker_switch_to_next_month.
    public const string DatePickerSwitchToNextMonth = "Change to next month";
    // Source: m3c_date_picker_switch_to_previous_month.
    public const string DatePickerSwitchToPreviousMonth = "Change to previous month";
    // Source: m3c_date_picker_navigate_to_year_description, "Navigate to year %1$s".
    public static string DatePickerNavigateToYear(string year) => $"Navigate to year {year}";
    // Source: m3c_date_picker_headline_description, "Current selection: %1$s".
    public static string DatePickerHeadlineDescription(string date) => $"Current selection: {date}";
    // Source: m3c_date_picker_no_selection_description.
    public const string DatePickerNoSelectionDescription = "None";
    // Source: m3c_date_picker_today_description.
    public const string DatePickerTodayDescription = "Today";
    // Source: m3c_date_input_title.
    public const string DateInputTitle = "Select date";
    // Source: m3c_date_input_headline.
    public const string DateInputHeadline = "Entered date";
    // Source: m3c_date_input_label.
    public const string DateInputLabel = "Date";
    // Source: m3c_date_input_headline_description, "Entered date: %1$s".
    public static string DateInputHeadlineDescription(string date) => $"Entered date: {date}";
    // Source: m3c_date_input_no_input_description.
    public const string DateInputNoInputDescription = "None";
    // Source: m3c_date_input_invalid_not_allowed, "Date not allowed: %1$s".
    public static string DateInputInvalidNotAllowed(string date) => $"Date not allowed: {date}";
    // Source: m3c_date_input_invalid_for_pattern, "Date does not match expected pattern: %1$s".
    public static string DateInputInvalidForPattern(string pattern) => $"Date does not match expected pattern: {pattern}";
    // Source: m3c_date_input_invalid_year_range, "Date out of expected year range %1$s - %2$s".
    public static string DateInputInvalidYearRange(string first, string last) => $"Date out of expected year range {first} - {last}";
    // Source: m3c_date_picker_switch_to_calendar_mode.
    public const string DatePickerSwitchToCalendarMode = "Switch to calendar input mode";
    // Source: m3c_date_picker_switch_to_input_mode.
    public const string DatePickerSwitchToInputMode = "Switch to text input mode";
    // Source: m3c_date_range_picker_title.
    public const string DateRangePickerTitle = "Select dates";
    // Source: m3c_date_range_picker_start_headline.
    public const string DateRangePickerStartHeadline = "Start date";
    // Source: m3c_date_range_picker_end_headline.
    public const string DateRangePickerEndHeadline = "End date";
    // Source: m3c_date_range_picker_scroll_to_next_month.
    public const string DateRangePickerScrollToShowNextMonth = "Scroll to show the next month";
    // Source: m3c_date_range_picker_scroll_to_previous_month.
    public const string DateRangePickerScrollToShowPreviousMonth = "Scroll to show the previous month";
    // Source: m3c_date_range_picker_day_in_range.
    public const string DateRangePickerDayInRange = "In range";
    // Source: m3c_date_range_input_title.
    public const string DateRangeInputTitle = "Enter dates";
    // Source: m3c_date_range_input_invalid_range_input.
    public const string DateRangeInputInvalidRangeInput = "Invalid date range input";
    // Source: DateRangePicker.kt, DateRangePickerDefaults.DateRangePickerHeadline's datesDelimiter.
    public const string DateRangeDelimiter = "-";
    // Ours: the dialogs' own actions; the reference leaves the buttons and their text to the caller.
    public const string DialogConfirm = "OK";
    // Ours: as above.
    public const string DialogDismiss = "Cancel";
}
