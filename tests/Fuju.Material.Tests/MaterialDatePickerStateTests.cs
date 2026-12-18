using System.Globalization;
using Fuju;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDatePickerStateTests
{
    [TestMethod]
    public void YearRangeIsTheReferencesUnlessGivenAndBoundsNarrowIt()
    {
        var plain = new MaterialDatePickerState(culture: CultureInfo.InvariantCulture);
        // Source: DatePickerDefaults.YearRange, 1900..2100.
        Assert.AreEqual(1900, plain.FirstYear);
        Assert.AreEqual(2100, plain.LastYear);
        Assert.AreEqual(MaterialDatePickerDisplayMode.Picker, plain.DisplayMode);
        Assert.IsFalse(plain.IsSelectable(new DateOnly(1899, 12, 31)));
        Assert.IsTrue(plain.IsSelectable(new DateOnly(1900, 1, 1)));
        Assert.IsFalse(plain.IsSelectable(new DateOnly(2101, 1, 1)));

        var bounded = new MaterialDatePickerState(minimumDate: new DateOnly(2024, 3, 8), maximumDate: new DateOnly(2025, 6, 15),
            culture: CultureInfo.InvariantCulture);
        Assert.AreEqual(2024, bounded.FirstYear);
        Assert.AreEqual(2025, bounded.LastYear);
        Assert.IsFalse(bounded.IsSelectable(new DateOnly(2024, 3, 7)));
        Assert.IsTrue(bounded.IsSelectable(new DateOnly(2025, 6, 15)));

        var years = new MaterialDatePickerState(firstYear: 2020, lastYear: 2030, isYearEnabled: year => year != 2025,
            isDateEnabled: date => date.DayOfWeek != DayOfWeek.Sunday, culture: CultureInfo.InvariantCulture);
        Assert.IsFalse(years.IsSelectable(new DateOnly(2025, 3, 10)), "SelectableDates.isSelectableYear");
        Assert.IsFalse(years.IsSelectable(new DateOnly(2024, 3, 10)), "SelectableDates.isSelectableDate: a Sunday");
        Assert.IsTrue(years.IsSelectable(new DateOnly(2024, 3, 11)));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => years.SelectedDate = new DateOnly(2025, 3, 11));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new MaterialDatePickerState(firstYear: 2030, lastYear: 2020));
    }

    [TestMethod]
    public void DisplayedMonthStaysInsideTheYearRangeAndTheDisplayModeShowsTheSelection()
    {
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 10), firstYear: 2020, lastYear: 2030, culture: CultureInfo.InvariantCulture);
        Assert.AreEqual(new DateOnly(2024, 3, 1), state.DisplayedMonth);
        state.DisplayedMonth = new DateOnly(2026, 7, 19);
        Assert.AreEqual(new DateOnly(2026, 7, 1), state.DisplayedMonth);
        // Source: BaseDatePickerStateImpl.displayedMonthMillis ignores a month outside yearRange.
        state.DisplayedMonth = new DateOnly(2031, 1, 1);
        Assert.AreEqual(new DateOnly(2026, 7, 1), state.DisplayedMonth);
        state.DisplayMode = MaterialDatePickerDisplayMode.Input;
        Assert.AreEqual(MaterialDatePickerDisplayMode.Input, state.DisplayMode);
        Assert.AreEqual(new DateOnly(2024, 3, 1), state.DisplayedMonth, "DatePickerStateImpl.displayMode's setter shows the selection's month");

        var range = new MaterialDateRangePickerState(new DateOnly(2024, 3, 10), new DateOnly(2024, 4, 2), firstYear: 2020, lastYear: 2030,
            culture: CultureInfo.InvariantCulture);
        range.DisplayedMonth = new DateOnly(2019, 12, 1);
        Assert.AreEqual(new DateOnly(2024, 3, 1), range.DisplayedMonth, "a month outside the year range is ignored, not refused");
        range.DisplayedMonth = new DateOnly(2028, 2, 1);
        range.DisplayMode = MaterialDatePickerDisplayMode.Input;
        Assert.AreEqual(new DateOnly(2024, 3, 1), range.DisplayedMonth, "the range's form shows the start's month");
        Assert.IsTrue(range.Select(new DateOnly(2024, 5, 1)));
        Assert.AreEqual(new DateOnly(2024, 5, 1), range.SelectedStartDate);
        Assert.IsNull(range.SelectedEndDate);
        Assert.IsFalse(range.Select(new DateOnly(2031, 5, 1)));
        Assert.ThrowsExactly<ArgumentException>(() => range.SetSelection(null, new DateOnly(2024, 5, 2)));
        Assert.ThrowsExactly<ArgumentException>(() => range.SetSelection(new DateOnly(2024, 5, 2), new DateOnly(2024, 5, 1)));
    }

    [TestMethod]
    public void BoundsAndCustomConstraintAreInclusiveAndValidatedTextDoesNotReplaceSelection()
    {
        var format = new DateTimeFormatInfo { ShortDatePattern = "dd/MM/yyyy", FirstDayOfWeek = DayOfWeek.Monday };
        var state = new MaterialDatePickerState(new DateOnly(2024, 2, 29), new DateOnly(2024, 2, 1), new DateOnly(2024, 3, 31),
            d => d.DayOfWeek != DayOfWeek.Sunday, firstDayOfWeek: DayOfWeek.Monday, dateFormat: format);
        Assert.IsTrue(state.TrySetText("29/02/2024"));
        Assert.IsFalse(state.TrySetText("31/02/2024"));
        Assert.IsFalse(state.TrySetText("03/03/2024")); // Sunday rejected by the custom constraint.
        Assert.IsFalse(state.TrySetText("01/04/2024")); // Outside maximum.
        Assert.AreEqual(new DateOnly(2024, 2, 29), state.SelectedDate);
        Assert.AreEqual(new DateOnly(2024, 2, 1), state.DisplayedMonth);
        Assert.IsTrue(state.IsSelectable(new DateOnly(2024, 2, 1)), "the minimum is inclusive");
        Assert.IsTrue(state.IsSelectable(new DateOnly(2024, 3, 30)), "the day before the maximum, a Saturday");
        Assert.IsFalse(state.IsSelectable(new DateOnly(2024, 1, 31)));
    }

    [TestMethod]
    public void MonthAndYearNavigationClampToTheBoundsAndKeepTheSelection()
    {
        var format = new DateTimeFormatInfo { ShortDatePattern = "MM/dd/yyyy" };
        var state = new MaterialDatePickerState(new DateOnly(2024, 1, 31), new DateOnly(2024, 1, 1), new DateOnly(2024, 2, 29), dateFormat: format);
        state.MoveMonth(1);
        Assert.AreEqual(new DateOnly(2024, 2, 1), state.DisplayedMonth);
        state.MoveMonth(1);
        Assert.AreEqual(new DateOnly(2024, 2, 1), state.DisplayedMonth, "no month after the maximum's");
        state.MoveMonth(-5);
        Assert.AreEqual(new DateOnly(2024, 1, 1), state.DisplayedMonth, "nor before the minimum's");
        Assert.AreEqual(new DateOnly(2024, 1, 31), state.SelectedDate);
        Assert.IsTrue(state.TrySetText("02/29/2024"));
        Assert.AreEqual(new DateOnly(2024, 2, 29), state.SelectedDate);

        var years = new MaterialDatePickerState(new DateOnly(2024, 3, 10), firstYear: 2020, lastYear: 2030, culture: CultureInfo.InvariantCulture);
        years.ShowYear(2027);
        Assert.AreEqual(new DateOnly(2027, 3, 1), years.DisplayedMonth);
        years.ShowYear(2050);
        Assert.AreEqual(new DateOnly(2030, 3, 1), years.DisplayedMonth, "a year past the range is the range's last");
        years.MoveMonth(24);
        Assert.AreEqual(new DateOnly(2030, 12, 1), years.DisplayedMonth);

        var range = new MaterialDateRangePickerState(new DateOnly(2024, 3, 10), minimumDate: new DateOnly(2024, 3, 1),
            maximumDate: new DateOnly(2024, 4, 30), culture: CultureInfo.InvariantCulture);
        range.MoveMonth(3);
        Assert.AreEqual(new DateOnly(2024, 4, 1), range.DisplayedMonth);
        range.ShowYear(2030);
        Assert.AreEqual(new DateOnly(2024, 4, 1), range.DisplayedMonth);
        Assert.AreEqual(new DateOnly(2024, 3, 10), range.SelectedStartDate);
    }

    [TestMethod]
    public void RangeStateValidatesPairsAndTextAndAnEarlierChoiceRestartsTheRange()
    {
        var format = new DateTimeFormatInfo { ShortDatePattern = "MM/dd/yyyy", FirstDayOfWeek = DayOfWeek.Sunday };
        MaterialDateRangePickerState New(DateOnly? start = null, DateOnly? end = null, Func<DateOnly, bool>? enabled = null) =>
            new(start, end, new DateOnly(2024, 3, 1), new DateOnly(2024, 4, 30), enabled, dateFormat: format);
        MaterialDateRangePickerState state = New(new DateOnly(2024, 3, 20), new DateOnly(2024, 3, 29));
        Assert.ThrowsExactly<ArgumentException>(() => state.SetSelection(null, new DateOnly(2024, 3, 29)));
        Assert.ThrowsExactly<ArgumentException>(() => state.SetSelection(new DateOnly(2024, 3, 29), new DateOnly(2024, 3, 20)));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => state.SetSelection(new DateOnly(2024, 2, 29), null));
        Assert.AreEqual(new DateOnly(2024, 3, 20), state.SelectedStartDate);
        Assert.AreEqual(new DateOnly(2024, 3, 29), state.SelectedEndDate);

        MaterialDateRangePickerState empty = New();
        Assert.IsTrue(empty.Select(new DateOnly(2024, 3, 30)));
        Assert.IsTrue(empty.Select(new DateOnly(2024, 3, 28)));
        Assert.AreEqual(new DateOnly(2024, 3, 28), empty.SelectedStartDate);
        Assert.IsNull(empty.SelectedEndDate);
        Assert.IsTrue(empty.Select(new DateOnly(2024, 3, 31)));
        Assert.AreEqual(new DateOnly(2024, 3, 31), empty.SelectedEndDate);

        MaterialDateRangePickerState text = New(new DateOnly(2024, 3, 10), new DateOnly(2024, 3, 12), d => d.Day != 13);
        Assert.IsFalse(text.TrySetText("03/15/2024", "03/14/2024"));
        Assert.IsFalse(text.TrySetText("02/31/2024", "03/20/2024"));
        Assert.IsFalse(text.TrySetText("03/14/2024", "03/13/2024"));
        Assert.AreEqual(new DateOnly(2024, 3, 10), text.SelectedStartDate);
        Assert.AreEqual(new DateOnly(2024, 3, 12), text.SelectedEndDate);
        Assert.IsTrue(text.TrySetText("03/14/2024", ""));
        Assert.AreEqual(new DateOnly(2024, 3, 14), text.SelectedStartDate);
        Assert.IsNull(text.SelectedEndDate);
    }

    [TestMethod]
    public void TheCultureGivesTheFirstDayOfTheWeekTheNamesAndThePattern()
    {
        // A culture written out, as the tests run without culture data: Monday first, day before month, German names.
        var format = new DateTimeFormatInfo
        {
            ShortDatePattern = "dd.MM.yyyy", LongDatePattern = "dddd, d. MMMM yyyy", YearMonthPattern = "MMMM yyyy",
            FirstDayOfWeek = DayOfWeek.Monday,
            DayNames = ["Sonntag", "Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag"],
            AbbreviatedDayNames = ["So", "Mo", "Di", "Mi", "Do", "Fr", "Sa"],
            ShortestDayNames = ["So", "Mo", "Di", "Mi", "Do", "Fr", "Sa"],
        };
        string[] months = (string[])format.MonthNames.Clone();
        months[2] = "März";
        format.MonthNames = months;
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 10), dateFormat: format, firstYear: 2000, lastYear: 2060);
        Assert.AreEqual(DayOfWeek.Monday, state.FirstDayOfWeek);
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), new Size(360, 620));
        Assert.IsNotNull(ui.FindByText("März 2024"), "the month and year come from the culture");
        // March 1st 2024, a Friday, is the fifth column when the week starts on Monday.
        Assert.AreEqual(12f + 4 * 48f, UITest.BoundsOf(ui.FindByTestId("date-day-2024-03-01")).X, 0.1f);
        Node weekdays = ui.FindByTestId("date-weekdays");
        Rect friday = UITest.BoundsOf(ui.FindByText("F"));
        Assert.IsTrue(friday.X >= 12f + 4 * 48f && friday.Right <= 12f + 5 * 48f, "the narrow weekday is the name's first letter, over its column");
        Assert.AreEqual("Montag", ui.AccessibleElementOf(weekdays.Children[0])?.Name, "and is read as the whole name");
        ui.Click(ui.FindByTestId("date-mode-toggle"));
        ui.RunAnimations();
        var field = (MaterialTextFieldNode)ui.FindByTestId("date-input");
        Assert.AreEqual("DD.MM.YYYY", field.PlaceholderText, "the input pattern is the culture's short date, two digits a part");
        Assert.AreEqual("10.03.2024", ShownText.Of(ui, field));
    }

    [TestMethod]
    public void PartsAreNamedAsTheReferenceNamesThem()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        var state = new MaterialDatePickerState(dateFormat: MaterialDatePickerTests.UnitedStates());
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), new Size(360, 620));
        string full = today.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture);
        // Source: the 1.5.0 resources: date_picker_headline_description, date_picker_no_selection_description,
        // date_picker_today_description, date_picker_switch_to_year_selection and the month arrows' descriptions.
        Assert.AreEqual("Current selection: None", ui.AccessibleElementOf(ui.FindByTestId("date-headline"))?.Name);
        AccessibleElement day = ui.FindAccessible(SemanticRole.Button, $"Today, {full}");
        Assert.IsFalse(day.Selected);
        ui.Click(day.Node!);
        ui.RunAnimations();
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, $"Today, {full}").Selected, "the chosen day is selected for assistive technology");
        Assert.AreEqual($"Current selection: {full}", ui.AccessibleElementOf(ui.FindByTestId("date-headline"))?.Name);
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Button, "Change to next month"));
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Button, "Change to previous month"));
        string monthYear = today.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
        Node menu = ui.FindByTestId("date-month");
        Assert.AreEqual($"{monthYear}, Activate to change the year", ui.AccessibleElementOf(menu)?.Name);
        ui.Click(menu);
        ui.RunAnimations();
        Assert.AreEqual($"{monthYear}, Activate to change month and date", ui.AccessibleElementOf(menu)?.Name);
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Group, "Year picker visible"));
        AccessibleElement year = ui.FindAccessible(SemanticRole.Button, $"Navigate to year {today.Year}");
        Assert.IsTrue(year.Selected);
        // Source: SelectionYearSelectedContainerColor, Primary, in the 72 by 36 pill.
        Rect pill = UITest.BoundsOf(year.Node!);
        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        Assert.IsTrue(Pixel.Distance(primary, ui.Capture()[(int)pill.X + 36, (int)pill.Y + 4]) <= 2, "the displayed year is a Primary pill");
    }

    [TestMethod]
    public void TheCurrentYearIsOutlinedWhenAnotherYearIsDisplayed()
    {
        int current = DateTime.Today.Year;
        var state = new MaterialDatePickerState(dateFormat: MaterialDatePickerTests.UnitedStates(), firstYear: current - 20, lastYear: current + 20)
        {
            DisplayedMonth = new DateOnly(current + 1, 3, 1),
        };
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), new Size(360, 620));
        ui.Click(ui.FindByTestId("date-month"));
        ui.RunAnimations();
        Image image = ui.Capture();
        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        Pixel container = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHigh));
        // Source: Year: the current year, when it is not the selected one, has the today outline (1, Primary) and no fill.
        Rect outlined = UITest.BoundsOf(ui.FindByTestId($"date-year-{current}"));
        Assert.IsTrue(MaterialDatePickerTests.Closest(image, new Rect(outlined.X + 34, outlined.Y, 4, 2), primary) <= 40, "the current year has a Primary outline");
        Assert.IsTrue(Pixel.Distance(container, image[(int)outlined.X + 36, (int)outlined.Y + 4]) <= 1, "and no fill");
        Rect displayed = UITest.BoundsOf(ui.FindByTestId($"date-year-{current + 1}"));
        Assert.IsTrue(Pixel.Distance(primary, image[(int)displayed.X + 36, (int)displayed.Y + 4]) <= 2, "the displayed year is filled");
        Rect plain = UITest.BoundsOf(ui.FindByTestId($"date-year-{current + 2}"));
        Assert.IsTrue(MaterialDatePickerTests.Closest(image, new Rect(plain.X + 34, plain.Y, 4, 2), primary) > 40, "another year has neither");
    }
}
