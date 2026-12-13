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
        Assert.AreEqual("10.03.2024", field.Editor.Text);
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
}
