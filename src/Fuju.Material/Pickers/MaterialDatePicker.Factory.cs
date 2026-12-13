using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Platform;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 calendar and text-entry date picker. Source: DatePicker.kt and DateInput.kt.</summary>
public static class MaterialDatePicker
{
    /// <summary>Creates a date picker for caller-owned state. It may be embedded in a dialog or used inline.</summary>
    internal static Node Create(MaterialDatePickerState state, bool showModeToggle = true)
    {
        ArgumentNullException.ThrowIfNull(state);
        IMaterialDatePickerCalendarSource source = state;
        var content = new MaterialDatePickerModeSwitcher(source, input => input ? Input(state) : Calendar(state), crossfade: false);
        return new MaterialDatePickerContainer(Header(state, showModeToggle), content).TestId("date-picker-inline");
    }

    /// <summary>Source: DatePicker's title, headline and mode toggle, in DateEntryContainer's header.</summary>
    private static Node Header(MaterialDatePickerState state, bool showModeToggle)
    {
        IMaterialDatePickerCalendarSource source = state;
        // Source: DatePickerDefaults.DatePickerTitle in DatePickerTitlePadding (start 24, end 12, top 16);
        // tokens/DatePickerModalTokens.kt, HeaderSupportingTextFont and HeaderSupportingTextColor.
        Node title = Text(() => state.DisplayMode == MaterialDatePickerDisplayMode.Picker
                ? MaterialDatePickerStrings.DatePickerTitle
                : MaterialDatePickerStrings.DateInputTitle)
            .TextStyle(MaterialTypography.LabelLarge)
            .Foreground(MaterialColors.OnSurfaceVariant)
            .TestId("date-title");
        title = Stack(title).AlignItems(Align.Start).Padding(start: 24, top: 16, end: 12, bottom: 0);
        // Source: DatePickerDefaults.DatePickerHeadline in DatePickerHeadlinePadding (start 24, end 12, bottom 12): one
        // line, a polite live region described with the date in full; HeaderHeadlineFont and HeaderHeadlineColor.
        Node headline = Text(() =>
            {
                _ = source.SelectionRevision;
                return state.SelectedDate is { } date
                    ? MaterialDatePickerFormat.Headline(date, state.DateFormat)
                    : state.DisplayMode == MaterialDatePickerDisplayMode.Picker
                        ? MaterialDatePickerStrings.DatePickerHeadline
                        : MaterialDatePickerStrings.DateInputHeadline;
            })
            .TextStyle(MaterialTypography.HeadlineLarge)
            .Foreground(MaterialColors.OnSurfaceVariant)
            .MaxLines(1)
            .LiveRegion()
            .AccessibleName(() =>
            {
                _ = source.SelectionRevision;
                bool picker = state.DisplayMode == MaterialDatePickerDisplayMode.Picker;
                string verbose = state.SelectedDate is { } date
                    ? MaterialDatePickerFormat.Description(date, state.DateFormat)
                    : picker ? MaterialDatePickerStrings.DatePickerNoSelectionDescription : MaterialDatePickerStrings.DateInputNoInputDescription;
                return picker
                    ? MaterialDatePickerStrings.DatePickerHeadlineDescription(verbose)
                    : MaterialDatePickerStrings.DateInputHeadlineDescription(verbose);
            })
            .TestId("date-headline");
        headline = Stack(headline).AlignItems(Align.Start).Padding(start: 24, top: 0, end: 12, bottom: 12);
        Node row = MaterialDatePickerParts.HeadlineRow(headline,
            showModeToggle ? MaterialDatePickerParts.ModeToggle(source, "date") : null);
        return new MaterialDatePickerHeader(title, row, MaterialDatePickerTokens.HeaderMinHeight);
    }

    /// <summary>Source: DatePicker.kt, DatePickerContent: the navigation row over the weekdays and the months, with the years over those.</summary>
    private static Node Calendar(MaterialDatePickerState state)
    {
        IMaterialDatePickerCalendarSource source = state;
        var context = new MaterialDatePickerCalendarContext(source, "date");
        var yearsOpen = new Signal<bool>(false);
        var pager = new MaterialDatePickerPager(context);
        Node days = Column(new MaterialDatePickerWeekDays(source), pager)
            .Padding(MaterialDatePickerTokens.HorizontalPadding, 0);
        var overlay = new MaterialDatePickerYearOverlay(days, () => yearsOpen.Value,
            () => new MaterialDatePickerYears(source, year =>
            {
                // Source: onYearSelected closes the years and scrolls to the same month of the chosen year.
                yearsOpen.Value = false;
                pager.JumpTo(new DateOnly(year, state.DisplayedMonth.Month, 1));
            }));
        return Column(Navigation(state, pager, yearsOpen), overlay);
    }

    /// <summary>Source: DatePicker.kt, MonthsNavigation and YearPickerMenuButton.</summary>
    private static Node Navigation(MaterialDatePickerState state, MaterialDatePickerPager pager, Signal<bool> yearsOpen)
    {
        IMaterialDatePickerCalendarSource source = state;
        string MonthYear()
        {
            _ = source.MonthRevision;
            return MaterialDatePickerFormat.MonthYear(state.DisplayedMonth, state.DateFormat);
        }

        // Source: YearPickerMenuButton: a TextButton (ButtonDefaults.TextButtonContentPadding, 12 by 8; LabelLarge) in a
        // circle, its text, ButtonDefaults.IconSpacing (8) and ArrowDropDown, turned half round while the years are open.
        // The text and the arrows are navigationContentColor, OnSurfaceVariant.
        Node label = Text(MonthYear).TextStyle(MaterialTypography.LabelLarge).LiveRegion().TestId("date-month-label");
        Node arrow = Icon(() => yearsOpen.Value ? MaterialDatePickerIcons.ArrowDropUp : MaterialDatePickerIcons.ArrowDropDown)
            .Width(24).Height(24);
        Node content = Row(label, Spacer().Width(8), arrow).AlignItems(Align.Center)
            .Padding(12, 8).MinHeight(40).Foreground(MaterialColors.OnSurfaceVariant);
        Node yearButton = new MaterialRipple(MaterialColors.OnSurfaceVariant, MaterialCorners.Full).Wrap(content)
            .CornerRadius(MaterialCorners.Full)
            .Clickable(() => yearsOpen.Value = !yearsOpen.Value).ClicksOnEnter()
            .Role(SemanticRole.Button)
            .AccessibleName(() => MonthYear() + ", " + (yearsOpen.Value
                ? MaterialDatePickerStrings.DatePickerSwitchToDaySelection
                : MaterialDatePickerStrings.DatePickerSwitchToYearSelection))
            .Semantics(s => s.Expanded(yearsOpen.Value))
            .TestId("date-month");

        // Source: MonthsNavigation's IconButtonWithTooltip pair, auto-mirrored, enabled while a month lies that way, and
        // composed only while the years are closed.
        Node previous = Arrow(MaterialDatePickerStrings.DatePickerSwitchToPreviousMonth, MaterialDatePickerIcons.KeyboardArrowLeft,
            () => pager.Page(-1), () => { _ = source.MonthRevision; return pager.PreviousAvailable; }, "date-nav-previous-month");
        Node next = Arrow(MaterialDatePickerStrings.DatePickerSwitchToNextMonth, MaterialDatePickerIcons.KeyboardArrowRight,
            () => pager.Page(1), () => { _ = source.MonthRevision; return pager.NextAvailable; }, "date-nav-next-month");
        Node arrows = Row(previous, next).Visible(() => !yearsOpen.Value);

        // Source: MonthsNavigation: a row MonthYearHeight tall in DatePickerHorizontalPadding, arranged SpaceBetween.
        return Row(yearButton, Spacer().Grow(), arrows).AlignItems(Align.Center)
            .Height(MaterialDatePickerTokens.MonthYearHeight)
            .Padding(MaterialDatePickerTokens.HorizontalPadding, 0);
    }

    private static Node Arrow(string name, VectorPath icon, Action onClick, Func<bool> enabled, string testId)
    {
        Node button = MaterialIconButton.Standard(name, icon, onClick).ToolTip(name).TestId(testId);
        Binding<bool>.Start(button, enabled, static (node, value) => ((Node)node).IsEnabled = value);
        return button;
    }

    /// <summary>Source: DateInput.kt, DateInputContent.</summary>
    private static Node Input(MaterialDatePickerState state)
    {
        IMaterialDatePickerCalendarSource source = state;
        var input = new MaterialDatePickerInput(source, MaterialDatePickerStrings.DateInputLabel,
            MaterialDatePickerInput.SingleDate,
            () => { _ = source.SelectionRevision; return state.SelectedDate; },
            date => state.SelectedDate = date,
            "date-input");
        return new MaterialDatePickerInputHost(input);
    }
}
