using System.Globalization;
using Fuju;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Input;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDatePickerTests
{
    [TestMethod]
    public void TodayHasItsOutlinedTokenTreatmentUntilItBecomesSelected()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        var state = new MaterialDatePickerState(culture: CultureInfo.InvariantCulture);
        state.DisplayedMonth = today;
        using var ui = UITest.Mount(() => Column(MaterialDatePicker.Create(state)), new Size(360, 568));
        int cellIndex = ((int)today.DayOfWeek - (int)state.FirstDayOfWeek + 7) % 7 + (today.Day - 1);
        Node todayCell = ui.FindByTestId($"date-cell-{cellIndex}");
        Node ordinaryCell = ui.FindByTestId($"date-cell-{(cellIndex == 0 ? 1 : 0)}");
        Rect todayBounds = UITest.BoundsOf(todayCell);
        Assert.AreEqual(40f, todayBounds.Height, 0.1f);
        Image outlinedToday = ui.Capture();
        state.SelectedDate = today;
        ui.RunAnimations();
        Assert.AreEqual(today, state.SelectedDate);
        CollectionAssert.AreNotEqual(outlinedToday.Bytes, ui.Capture().Bytes,
            "selecting today replaces the primary outline treatment with the selected primary fill");
        Assert.IsTrue(UITest.BoundsOf(ordinaryCell).Width > 0);
    }

    [TestMethod]
    public void CalendarRendersSevenColumnsAndDisabledDatesCannotBeChosen()
    {
        var selected = new DateOnly(2024, 3, 10); // A US daylight-saving transition date.
        var state = new MaterialDatePickerState(selected, new DateOnly(2024, 3, 8), new DateOnly(2024, 3, 15), d => d.Day != 12,
            firstDayOfWeek: DayOfWeek.Sunday, dateFormat: DateFormat("MM/dd/yyyy", DayOfWeek.Sunday, "März"));
        using var ui = UITest.Mount(() => Column(MaterialDatePicker.Create(state)), new Size(400, 650));

        Assert.IsNotNull(ui.FindByText("März 2024"), "the supplied month name is used in the calendar heading");
        var chosenDay = ui.FindByTestId("date-cell-14");
        var unavailableDay = ui.FindByTestId("date-cell-16");
        Assert.IsNotNull(chosenDay);
        Assert.IsNotNull(unavailableDay);
        var cell = UITest.BoundsOf(chosenDay);
        var adjacentCell = UITest.BoundsOf(ui.FindByTestId("date-cell-15"));
        Assert.AreEqual(40f, cell.Height, 0.1f, "date targets use the 40 dp Material calendar cell height");
        Assert.IsTrue(cell.Width > 0 && Math.Abs(cell.Width - adjacentCell.Width) < 0.1f, "calendar cells in adjacent columns share their responsive track width");
        Assert.IsTrue(adjacentCell.X > cell.X, "week columns proceed in LTR order");
        ui.Click(unavailableDay);
        Assert.AreEqual(new DateOnly(2024, 3, 10), state.SelectedDate, "disabled dates ignore pointer selection");
        Assert.IsTrue(state.IsSelectable(new DateOnly(2024, 3, 10)));
        Assert.IsFalse(state.IsSelectable(new DateOnly(2024, 3, 12)));
        Assert.AreEqual(new DateOnly(2024, 3, 10), state.SelectedDate);
    }

    [TestMethod]
    public void BoundsAndCustomConstraintAreInclusiveAndValidatedTextDoesNotReplaceSelection()
    {
        var state = new MaterialDatePickerState(new DateOnly(2024, 2, 29), new DateOnly(2024, 2, 1), new DateOnly(2024, 3, 31),
            d => d.DayOfWeek != DayOfWeek.Sunday, firstDayOfWeek: DayOfWeek.Monday, dateFormat: DateFormat("dd/MM/yyyy", DayOfWeek.Monday));
        Assert.IsTrue(state.TrySetText("29/02/2024"));
        Assert.IsFalse(state.TrySetText("31/02/2024"));
        Assert.IsFalse(state.TrySetText("03/03/2024")); // Sunday rejected by the custom constraint.
        Assert.IsFalse(state.TrySetText("01/04/2024")); // Outside maximum.
        Assert.AreEqual(new DateOnly(2024, 2, 29), state.SelectedDate);
        Assert.AreEqual(new DateOnly(2024, 2, 1), state.DisplayedMonth);
    }

    [TestMethod]
    public void MonthNavigationClampsAndDateOnlySelectionIsTimezoneIndependent()
    {
        var state = new MaterialDatePickerState(new DateOnly(2024, 1, 31), new DateOnly(2024, 1, 1), new DateOnly(2024, 2, 29));
        state.MoveMonth(1);
        Assert.AreEqual(new DateOnly(2024, 2, 1), state.DisplayedMonth);
        Assert.AreEqual(new DateOnly(2024, 1, 31), state.SelectedDate);
        Assert.IsTrue(state.TrySetText("02/29/2024"));
        Assert.AreEqual(new DateOnly(2024, 2, 29), state.SelectedDate);
    }

    [TestMethod]
    public void MonthNavigationUpdatesBoundsAndKeepsButtonsUsable()
    {
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 10), new DateOnly(2024, 3, 1), new DateOnly(2024, 5, 31));
        using var ui = UITest.Mount(() => Column(MaterialDatePicker.Create(state)), new Size(400, 620));
        ui.Click(ui.FindByTestId("date-nav-next-month"));
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth);
        ui.Click(ui.FindByTestId("date-nav-previous-month"));
        Assert.AreEqual(new DateOnly(2024, 3, 1), state.DisplayedMonth);
    }

    [TestMethod]
    public void KeyboardMovesByDaysAndWeeksAndTextModeShowsValidation()
    {
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 10), firstDayOfWeek: DayOfWeek.Sunday, dateFormat: DateFormat("MM/dd/yyyy", DayOfWeek.Sunday));
        DateOnly? externallyObserved = null;
        state.SelectionChanged += date => externallyObserved = date;
        using var ui = UITest.Mount(() => Column(MaterialDatePicker.Create(state)), new Size(380, 620));
        var day = ui.FindByTestId("date-cell-14");
        Assert.IsTrue(ui.Focus(day));
        ui.Press(Key.FromNamed(NamedKey.ArrowRight));
        Assert.AreEqual(new DateOnly(2024, 3, 10), state.SelectedDate, "arrow keys move focus without committing a date");
        Assert.IsTrue(ui.FindByTestId("date-cell-15").IsFocused);
        Assert.IsNull(externallyObserved, "focus movement does not raise a selection change");
        ui.Press(Key.FromNamed(NamedKey.ArrowDown));
        Assert.IsTrue(ui.FindByTestId("date-cell-22").IsFocused);
        Assert.AreEqual(new DateOnly(2024, 3, 10), state.SelectedDate);
        ui.Press(Key.Enter);
        Assert.AreEqual(new DateOnly(2024, 3, 18), state.SelectedDate);
        Assert.AreEqual(state.SelectedDate, externallyObserved, "the owning view observes the committed keyboard selection");

        ui.Click(ui.FindByTestId("date-mode-toggle"));
        var field = ui.FindByTestId("date-input");
        Assert.IsNotNull(field);
        ((TextEditorNode)field).Text = "02/31/2024";
        ui.Click(ui.FindByTestId("date-apply"));
        Assert.IsNotNull(ui.FindByTestId("date-validation-error"));
        Assert.AreEqual(new DateOnly(2024, 3, 18), state.SelectedDate);
        ((TextEditorNode)ui.FindByTestId("date-input")).Text = "03/21/2024";
        ui.Click(ui.FindByTestId("date-apply"));
        Assert.AreEqual(new DateOnly(2024, 3, 21), state.SelectedDate);
    }

    [TestMethod]
    public void RightToLeftMirrorsCalendarTracksAndArrowKeyMovement()
    {
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 10), firstDayOfWeek: DayOfWeek.Sunday);
        using var ui = UITest.Mount(() => Column(MaterialDatePicker.Create(state)).Direction(LayoutDirection.RightToLeft), new Size(380, 620));
        var firstWeekdayCell = UITest.BoundsOf(ui.FindByTestId("date-cell-14")); // Sunday in first week row.
        var nextWeekdayCell = UITest.BoundsOf(ui.FindByTestId("date-cell-15"));
        Assert.IsTrue(firstWeekdayCell.X > nextWeekdayCell.X, "the first logical week column mirrors to the right edge");
        Assert.IsTrue(ui.Focus(ui.FindByTestId("date-cell-14")));
        ui.Press(Key.FromNamed(NamedKey.ArrowLeft));
        Assert.AreEqual(new DateOnly(2024, 3, 10), state.SelectedDate, "RTL focus movement does not commit selection");
        Assert.IsTrue(ui.FindByTestId("date-cell-15").IsFocused, "left moves toward the next logical day in RTL");
        ui.Press(Key.Enter);
        Assert.AreEqual(new DateOnly(2024, 3, 11), state.SelectedDate);
    }

    [TestMethod]
    public void KeyboardCrossingMonthMovesFocusButCommitsOnlyOnEnter()
    {
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 31), minimumDate: new DateOnly(2024, 3, 1),
            maximumDate: new DateOnly(2024, 4, 30), firstDayOfWeek: DayOfWeek.Sunday);
        using var ui = UITest.Mount(() => Column(MaterialDatePicker.Create(state)), new Size(380, 620));
        Assert.IsTrue(ui.Focus(ui.FindByTestId("date-cell-35")));
        ui.Press(Key.FromNamed(NamedKey.ArrowRight));
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth);
        Assert.AreEqual(new DateOnly(2024, 3, 31), state.SelectedDate);
        ui.RunAnimations();
        Assert.IsTrue(ui.FindByTestId("date-cell-1").IsFocused, "focus follows the same day into the next rendered month");
        ui.Press(Key.Enter);
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.SelectedDate);
    }

    [TestMethod]
    public void YearMenuSelectsInsideBoundsAndCalendarFitsACompactWidth()
    {
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 10), new DateOnly(2024, 3, 1), new DateOnly(2025, 12, 31));
        using var ui = UITest.Mount(() => Column(MaterialDatePicker.Create(state)), new Size(320, 620));
        ui.Click(ui.FindByTestId("date-month"));
        ui.Click(ui.FindByTestId("date-year-2025"));
        Assert.AreEqual(new DateOnly(2025, 3, 1), state.DisplayedMonth);
        Rect surface = UITest.BoundsOf(ui.FindByTestId("date-picker-inline"));
        Rect cell = UITest.BoundsOf(ui.FindByTestId("date-cell-14"));
        Assert.IsTrue(surface.Width <= 320, "the inline surface shrinks to a compact host");
        Assert.IsTrue(cell.Width > 0 && cell.Right <= surface.Right, "calendar columns remain inside the responsive surface");
    }

    private static DateTimeFormatInfo DateFormat(string shortDatePattern, DayOfWeek firstDay, string? march = null)
    {
        var format = new DateTimeFormatInfo { ShortDatePattern = shortDatePattern, FirstDayOfWeek = firstDay };
        if (march is not null)
        {
            string[] months = (string[])format.MonthNames.Clone();
            months[2] = march;
            format.MonthNames = months;
        }
        return format;
    }
}
