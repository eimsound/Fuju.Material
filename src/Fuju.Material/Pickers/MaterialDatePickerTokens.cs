namespace Fuju.Material;

/// <summary>The date pickers' measurements, from DatePicker.kt, DateRangePicker.kt, DateInput.kt and DatePickerModalTokens.kt.</summary>
internal static class MaterialDatePickerTokens
{
    // Source: tokens/DatePickerModalTokens.kt, ContainerWidth; DatePicker.kt, DateEntryContainer's sizeIn(minWidth).
    public const float ContainerWidth = 360;
    // Source: tokens/DatePickerModalTokens.kt, ContainerHeight; DatePickerDialog.android.kt's heightIn(max).
    public const float ContainerHeight = 568;
    // Source: tokens/DatePickerModalTokens.kt, HeaderContainerHeight.
    public const float HeaderMinHeight = 120;
    // Source: DateRangePicker.kt, RangeSelectionHeaderContainerHeight (128) - HeaderHeightOffset (60).
    public const float RangeHeaderMinHeight = 68;
    // Source: DatePicker.kt, RecommendedSizeForAccessibility: a day's and a weekday's cell, and a row's height.
    public const float CellSize = 48;
    // Source: tokens/DatePickerModalTokens.kt, DateContainerWidth/Height and DateStateLayerHeight.
    public const float DaySize = 40;
    // Source: DatePicker.kt, MaxCalendarRows.
    public const int MaxCalendarRows = 6;
    // Source: internal/CalendarModel.kt, DaysInWeek.
    public const int DaysInWeek = 7;
    // Source: DatePicker.kt, Month's requiredHeight(RecommendedSizeForAccessibility * MaxCalendarRows).
    public const float MonthHeight = CellSize * MaxCalendarRows;
    // Source: DatePicker.kt, MonthYearHeight.
    public const float MonthYearHeight = 56;
    // Source: DatePicker.kt, DatePickerHorizontalPadding.
    public const float HorizontalPadding = 12;
    // Source: DatePicker.kt, YearsInRow.
    public const int YearsInRow = 3;
    // Source: DatePicker.kt, YearsVerticalPadding.
    public const float YearsVerticalPadding = 16;
    // Source: tokens/DatePickerModalTokens.kt, SelectionYearContainerWidth/Height.
    public const float YearWidth = 72;
    public const float YearHeight = 36;
    // Source: tokens/DatePickerModalTokens.kt, DateTodayContainerOutlineWidth.
    public const float TodayOutlineWidth = 1;
    // Source: DateRangePicker.kt, CalendarMonthSubheadPadding (start 24, top 20, bottom 8).
    public const float SubheadStart = 24;
    public const float SubheadTop = 20;
    public const float SubheadBottom = 8;
    // Source: TitleSmall's line height, the subhead's text (tokens/DatePickerModalTokens.kt, RangeSelectionMonthSubheadFont).
    public const float SubheadLine = 20;
    // Source: DateInput.kt, InputTextFieldPadding (start 24, end 24, top 10).
    public const float InputHorizontalPadding = 24;
    public const float InputTopPadding = 10;
    // Source: DateInput.kt, InputTextNonErroneousBottomPadding.
    public const float InputBottomPadding = 16;
    // Source: internal/TextFieldImpl.kt, SupportingTopPadding, which DateInputTextField takes off the bottom padding
    // while an error shows (TextFieldDefaults.supportingTextPadding's top; its bottom is 0).
    public const float SupportingTopPadding = 4;
    // Source: DateRangeInput.kt, TextFieldSpacing.
    public const float RangeInputSpacing = 8;
    // Source: DatePicker.kt, SwitchableDateEntryContent's parallaxTarget, -48 dp.
    public const float ModeParallax = 48;
    // Source: DatePickerDialog.android.kt, DialogButtonsPadding (bottom 8, end 6) and DialogButtonsMainAxisSpacing.
    public const float DialogButtonsBottom = 8;
    public const float DialogButtonsEnd = 6;
    public const float DialogButtonsSpacing = 8;
    // Source: tokens/MotionTokens.kt, DurationMedium2: DateInputTextField waits this long before it takes focus.
    public const double InputFocusDelayMilliseconds = 300;
}
