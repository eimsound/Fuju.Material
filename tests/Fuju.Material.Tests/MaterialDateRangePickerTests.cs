using Fuju;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDateRangePickerTests
{
    private static readonly Size Window = new(360, 568);

    private static MaterialDateRangePickerState March(DateOnly? start = null, DateOnly? end = null,
        MaterialDatePickerDisplayMode mode = MaterialDatePickerDisplayMode.Picker) =>
        new(start, end, dateFormat: MaterialDatePickerTests.UnitedStates(), displayMode: mode, firstYear: 2000, lastYear: 2060)
        {
            DisplayedMonth = new DateOnly(2024, 3, 1),
        };

    private static Node Picker(MaterialDateRangePickerState state) => Stack(MaterialUI.DateRangePicker(state)).Height(568);

    [TestMethod]
    public void ADisabledDayInsideTheRangeIsWrittenInOnSurfaceAtThirtyEightPercent()
    {
        // Source: DatePickerColors.dayContentColor, `inRange && !enabled -> disabledDayContentColor`:
        // DateUnselectedLabelTextColor (OnSurface) at DisabledAlpha, not the in-range role dimmed.
        var refused = new DateOnly(2024, 3, 13);
        var state = new MaterialDateRangePickerState(new DateOnly(2024, 3, 11), new DateOnly(2024, 3, 15),
            isDateEnabled: date => date != refused, dateFormat: MaterialDatePickerTests.UnitedStates(),
            firstYear: 2000, lastYear: 2060) { DisplayedMonth = new DateOnly(2024, 3, 1) };
        using var ui = UITest.Mount(() => Picker(state), Window);
        Image image = ui.Capture();
        Color band = MaterialTheme.Light.Get(MaterialColors.SecondaryContainer);
        Color onSurface = MaterialTheme.Light.Get(MaterialColors.OnSurface);
        Color inRange = MaterialTheme.Light.Get(MaterialColors.OnSecondaryContainer);
        static Pixel Over(Color top, float opacity, Color bottom) => Pixel.Of(new Color(
            top.R * opacity + bottom.R * (1 - opacity),
            top.G * opacity + bottom.G * (1 - opacity),
            top.B * opacity + bottom.B * (1 - opacity),
            1));
        Rect dimmed = UITest.BoundsOf(ui.FindByTestId("range-day-2024-03-13"));
        Assert.IsFalse(ui.FindByTestId("range-day-2024-03-13").IsEnabled);
        float toReference = MaterialDatePickerTests.Closest(image, dimmed, Over(onSurface, 0.38f, band));
        float toDimmedRole = MaterialDatePickerTests.Closest(image, dimmed, Over(inRange, 0.38f, band));
        Assert.IsTrue(toReference <= 2, $"the label's ink is OnSurface at 0.38 over the band: {toReference}");
        Assert.IsTrue(toDimmedRole > toReference, "and not the in-range role at 0.38");
        Rect plain = UITest.BoundsOf(ui.FindByTestId("range-day-2024-03-12"));
        Assert.IsTrue(MaterialDatePickerTests.Closest(image, plain, Pixel.Of(inRange)) <= 12, "an enabled day in the range keeps the in-range role");
    }

    [TestMethod]
    public void MonthsAreAVerticalListUnderAFixedWeekdayRowWithNoNavigationRow()
    {
        MaterialDateRangePickerState state = March();
        using var ui = UITest.Mount(() => Picker(state), Window);
        // Source: DateRangePickerTitlePadding and DateRangePickerHeadlinePadding start at 64.
        Assert.AreEqual(64f, UITest.BoundsOf(ui.FindByText("Select dates")).X, 0.1f);
        Assert.AreEqual(64f, UITest.BoundsOf(ui.FindByText("Start date")).X, 0.1f);
        Assert.IsNotNull(ui.FindByText("End date"));
        Assert.IsNotNull(ui.FindByTestId("range-mode-toggle"));
        foreach (string absent in new[] { "date-month", "date-nav-next-month", "date-nav-previous-month", "range-nav-next-month", "date-years", "range-apply" })
        {
            Assert.ThrowsExactly<UITestException>(() => ui.FindByTestId(absent), $"the range picker has no {absent}");
        }
        Rect picker = UITest.BoundsOf(ui.FindByTestId("range-picker-inline"));
        Assert.AreEqual(568f, picker.Height, 0.1f, "the picker fills the height it is given");
        Rect weekdays = UITest.BoundsOf(ui.FindByTestId("date-weekdays"));
        Rect list = UITest.BoundsOf(ui.FindByTestId("range-months"));
        Assert.AreEqual(weekdays.Y, list.Y, 0.1f);
        Assert.AreEqual(568f, list.Bottom, 0.1f, "the months take the rest of the height");
        Rect march = UITest.BoundsOf(ui.FindByTestId("range-month-2024-03"));
        Rect april = UITest.BoundsOf(ui.FindByTestId("range-month-2024-04"));
        Assert.AreEqual(weekdays.Bottom, march.Y, 0.1f, "the displayed month is first under the weekdays");
        Assert.AreEqual(march.Bottom, april.Y, 0.1f, "the next month follows below");
        Assert.AreEqual(march.X, april.X, 0.1f);
        // Source: CalendarMonthSubheadPadding (start 24, top 20, bottom 8) round a TitleSmall line, over six rows of 48.
        Rect subhead = UITest.BoundsOf(ui.FindByText("March 2024"));
        Assert.AreEqual(12f + 24f, subhead.X, 0.1f);
        Assert.AreEqual(march.Y + 20f, subhead.Y, 0.1f);
        Rect first = UITest.BoundsOf(ui.FindByTestId("range-day-2024-03-01"));
        Assert.AreEqual(subhead.Bottom + 8f, first.Y, 0.1f);
        Assert.AreEqual(12f + 5 * 48f, first.X, 0.1f);
        Assert.AreEqual(48f, first.Width, 0.1f);
        Assert.AreEqual(first.Y + 288f, april.Y, 0.1f);

        ui.Scroll(ui.FindByTestId("range-months"), 0, april.Y - march.Y);
        ui.RunAnimations();
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth, "the state's month is the first one in view");
        Assert.AreEqual(weekdays.Y, UITest.BoundsOf(ui.FindByTestId("date-weekdays")).Y, 0.1f, "the weekdays stay");
        Assert.AreEqual(weekdays.Bottom, UITest.BoundsOf(ui.FindByTestId("range-month-2024-04")).Y, 0.6f);
        state.DisplayedMonth = new DateOnly(2030, 1, 1);
        ui.RunAnimations();
        Assert.AreEqual(weekdays.Bottom, UITest.BoundsOf(ui.FindByTestId("range-month-2030-01")).Y, 0.6f, "the list goes to a month the state is given");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ANarrowRangeCanStartInTheLastColumnAndEndInTheFirst(bool rtl)
    {
        var state = March();
        using var ui = UITest.Mount(() => Picker(state)
            .Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight), new Size(320, 568));
        Rect month = UITest.BoundsOf(ui.FindByTestId("range-month-2024-03"));
        Rect saturday = UITest.BoundsOf(ui.FindByTestId("range-day-2024-03-09"));
        Rect sunday = UITest.BoundsOf(ui.FindByTestId("range-day-2024-03-10"));
        float left = month.X + month.Width / 14;
        float right = month.Right - month.Width / 14;
        ui.Window.Click(new Point(rtl ? left : right, saturday.Y + 24));
        ui.Window.Click(new Point(rtl ? right : left, sunday.Y + 24));
        ui.RunUntilIdle();
        Assert.AreEqual(new DateOnly(2024, 3, 9), state.SelectedStartDate);
        Assert.AreEqual(new DateOnly(2024, 3, 10), state.SelectedEndDate);
        Assert.AreEqual(saturday.Bottom, sunday.Y, .5f);
    }

    [TestMethod]
    public void TwoClicksSelectARangeAndTheHeadlineShowsBothDates()
    {
        MaterialDateRangePickerState state = March();
        using var ui = UITest.Mount(() => Picker(state), Window);
        ui.Click(ui.FindByTestId("range-day-2024-03-12"));
        Assert.AreEqual(new DateOnly(2024, 3, 12), state.SelectedStartDate);
        Assert.IsNull(state.SelectedEndDate);
        ui.Click(ui.FindByTestId("range-day-2024-03-05"));
        Assert.AreEqual(new DateOnly(2024, 3, 5), state.SelectedStartDate, "a day before the start starts again");
        Assert.IsNull(state.SelectedEndDate);
        ui.Click(ui.FindByTestId("range-day-2024-03-21"));
        Assert.AreEqual(new DateOnly(2024, 3, 21), state.SelectedEndDate);
        ui.Window.Move(new Point(350, 560));
        ui.RunAnimations();
        Image image = ui.Capture();
        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        foreach (string day in new[] { "range-day-2024-03-05", "range-day-2024-03-21" })
        {
            Rect cell = UITest.BoundsOf(ui.FindByTestId(day));
            Assert.IsTrue(Pixel.Distance(primary, image[(int)cell.X + 24, (int)cell.Y + 8]) <= 2, $"{day} turns Primary when it is chosen");
        }
        Rect between = UITest.BoundsOf(ui.FindByTestId("range-day-2024-03-13"));
        Assert.IsTrue(Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SecondaryContainer)), image[(int)between.X + 2, (int)between.Y + 24]) <= 2,
            "and the strip is drawn when the range is completed");
        Assert.IsNotNull(ui.FindByText("Mar 5, 2024"));
        Assert.IsNotNull(ui.FindByText("Mar 21, 2024"));
        Assert.AreEqual("Start date: Tuesday, March 5, 2024, End date: Thursday, March 21, 2024",
            ui.AccessibleElementOf(ui.FindByTestId("range-headline"))?.Name);
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Button, "Start date, Tuesday, March 5, 2024"));
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Button, "In range, Sunday, March 10, 2024"));
        Assert.IsNotNull(ui.FindAccessible(SemanticRole.Button, "End date, Thursday, March 21, 2024"));
        ui.Click(ui.FindByTestId("range-day-2024-03-10"));
        Assert.AreEqual(new DateOnly(2024, 3, 10), state.SelectedStartDate, "a click on a complete range starts another");
        Assert.IsNull(state.SelectedEndDate);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void TheHeadlineKeepsClearOfTheModeToggle(bool rightToLeft)
    {
        var state = March(new DateOnly(2024, 9, 25), new DateOnly(2024, 11, 28));
        using var ui = UITest.Mount(() => Picker(state)
            .Direction(rightToLeft ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight), new Size(600, 568));
        Rect Start() => UITest.BoundsOf(ui.FindByTestId("range-headline-start"));
        Rect End() => UITest.BoundsOf(ui.FindByTestId("range-headline-end"));
        Rect first = Start(), last = End();
        // Source: DateRangePickerDefaults.DateRangePickerHeadline, the dates sit in a row with a delimiter.
        Assert.AreEqual(first.Y, last.Y, .1f);
        Assert.IsTrue(rightToLeft ? last.Right <= first.X : last.X >= first.Right);
        // Ours: once there is no room for the pair, preserve each date at its natural width
        // on a separate line. Measuring just the bounds of the old compressed label missed its
        // ink painting across the toggle.
        ui.Window.Resize(Window, 1);
        ui.RunUntilIdle();
        Rect toggle = UITest.BoundsOf(ui.FindByTestId("range-mode-toggle"));
        Rect start = Start(), end = End();
        Assert.AreEqual(first.Width, start.Width, .1f);
        Assert.AreEqual(last.Width, end.Width, .1f);
        Assert.IsTrue(end.Y >= start.Bottom, "the whole end date is on a fresh line");
        foreach (Rect date in new[] { start, end })
        {
            if (rightToLeft)
            {
                Assert.AreEqual(360f - 64f, date.Right, .1f);
                Assert.IsTrue(date.X >= toggle.Right);
            }
            else
            {
                Assert.AreEqual(64f, date.X, .1f);
                Assert.IsTrue(date.Right <= toggle.X);
            }
        }
        Assert.IsTrue(end.Bottom <= UITest.BoundsOf(ui.FindByTestId("date-weekdays")).Y);
        ui.Window.Resize(new Size(600, 568), 1);
        ui.RunUntilIdle();
        Assert.AreEqual(first, Start());
        Assert.AreEqual(last, End());
    }

    [TestMethod]
    public void TheRangeIsAStripBehindPrimaryEndpoints()
    {
        // The 5th, a Tuesday, to the 21st, a Thursday: three rows.
        MaterialDateRangePickerState state = March(new DateOnly(2024, 3, 5), new DateOnly(2024, 3, 21));
        using var ui = UITest.Mount(() => Picker(state), Window);
        Image image = ui.Capture();
        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        Pixel strip = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SecondaryContainer));
        Pixel container = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHigh));
        Rect start = UITest.BoundsOf(ui.FindByTestId("range-day-2024-03-05"));
        Rect end = UITest.BoundsOf(ui.FindByTestId("range-day-2024-03-21"));
        Rect middle = UITest.BoundsOf(ui.FindByTestId("range-day-2024-03-13"));
        Rect list = UITest.BoundsOf(ui.FindByTestId("range-month-2024-03"));
        Assert.AreEqual(12f, list.X, 0.1f, "the months are inside DatePickerHorizontalPadding");
        Assert.AreEqual(348f, list.Right, 0.1f);
        Pixel At(float x, float y) => image[(int)x, (int)y];
        // Source: DateSelectedContainerColor is Primary for both ends of a range, each a 40 circle.
        Assert.IsTrue(Pixel.Distance(primary, At(start.X + 24, start.Y + 8)) <= 2, $"the start is a Primary circle: {At(start.X + 24, start.Y + 8)}");
        Assert.IsTrue(Pixel.Distance(primary, At(end.X + 24, end.Y + 8)) <= 2, "the end is a Primary circle");
        // Source: drawRangeBackground: RangeSelectionActiveIndicatorContainerColor, as tall as the state layer (40), from
        // the start's centre to the row's end, across whole rows between, and from the row's start to the end's centre.
        Assert.IsTrue(Pixel.Distance(strip, At(start.Right - 1, start.Y + 6)) <= 2, "the strip leaves the start's centre");
        Assert.IsTrue(Pixel.Distance(container, At(start.X + 1, start.Y + 6)) <= 1, "and does not reach before it");
        Assert.IsTrue(Pixel.Distance(strip, At(list.Right - 1, start.Y + 24)) <= 2, "it runs to the end of the start's row");
        Assert.IsTrue(Pixel.Distance(strip, At(list.X + 1, middle.Y + 24)) <= 2, "a row between is covered from its start");
        Assert.IsTrue(Pixel.Distance(strip, At(list.Right - 1, middle.Y + 24)) <= 2, "to its end");
        Assert.IsTrue(Pixel.Distance(strip, At(middle.X + 2, middle.Y + 5)) <= 2, "the strip is 40 tall");
        Assert.IsTrue(Pixel.Distance(container, At(middle.X + 2, middle.Y + 2)) <= 1, "inside the 48 row");
        Assert.IsTrue(Pixel.Distance(container, At(middle.X + 2, middle.Bottom - 2)) <= 1);
        Assert.IsTrue(Pixel.Distance(strip, At(list.X + 1, end.Y + 24)) <= 2, "the last row is covered from its start");
        Assert.IsTrue(Pixel.Distance(container, At(list.X - 2, end.Y + 24)) <= 1, "the strip stays inside the padding");
        Assert.IsTrue(Pixel.Distance(strip, At(end.X + 1, end.Y + 6)) <= 2, "to the end's centre");
        Assert.IsTrue(Pixel.Distance(container, At(end.Right - 1, end.Y + 6)) <= 1, "and not past it");
    }

    [TestMethod]
    public void TheStripAndTodaysOutlineResolveInEveryTheme()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        // Today in the middle of its own week's range, so that neither end covers it.
        DateOnly start = today.AddDays(-1), end = today.AddDays(1);
        foreach (Fuju.Theming.Theme theme in new[] { MaterialTheme.Light, MaterialTheme.Dark, MaterialTheme.HighContrast })
        {
            var state = new MaterialDateRangePickerState(start, end, dateFormat: MaterialDatePickerTests.UnitedStates());
            using var ui = UITest.Mount(() => Picker(state).Theme(theme), Window);
            Image image = ui.Capture();
            Rect cell = UITest.BoundsOf(ui.FindByTestId($"range-day-{today:yyyy-MM-dd}"));
            Pixel strip = Pixel.Of(theme.Get(MaterialColors.SecondaryContainer));
            Assert.IsTrue(Pixel.Distance(strip, image[(int)cell.X + 2, (int)cell.Y + 24]) <= 1, $"the strip is SecondaryContainer in {theme.Variant}");
            Assert.IsTrue(Pixel.Distance(strip, image[(int)cell.X + 24, (int)cell.Y + 8]) <= 1, "today inside a range keeps the strip under it");
            Assert.IsTrue(MaterialDatePickerTests.Closest(image, new Rect(cell.X + 23, cell.Y + 3, 2, 3), Pixel.Of(theme.Get(MaterialColors.Primary))) <= 60,
                $"and its Primary outline over it in {theme.Variant}");
            Rect first = UITest.BoundsOf(ui.FindByTestId($"range-day-{start:yyyy-MM-dd}"));
            Assert.IsTrue(Pixel.Distance(Pixel.Of(theme.Get(MaterialColors.Primary)), image[(int)first.X + 24, (int)first.Y + 8]) <= 2, "the start is Primary");
        }
    }

    [TestMethod]
    public void RightToLeftMirrorsTheStrip()
    {
        MaterialDateRangePickerState state = March(new DateOnly(2024, 3, 5), new DateOnly(2024, 3, 7));
        using var ui = UITest.Mount(() => Picker(state).Direction(LayoutDirection.RightToLeft), Window);
        Image image = ui.Capture();
        Pixel strip = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SecondaryContainer));
        Pixel container = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SurfaceContainerHigh));
        Rect start = UITest.BoundsOf(ui.FindByTestId("range-day-2024-03-05"));
        Rect end = UITest.BoundsOf(ui.FindByTestId("range-day-2024-03-07"));
        Assert.IsTrue(end.X < start.X, "the days run right to left");
        Assert.IsTrue(Pixel.Distance(strip, image[(int)start.X + 1, (int)start.Y + 6]) <= 2, "the strip leaves the start leftwards");
        Assert.IsTrue(Pixel.Distance(container, image[(int)start.Right - 1, (int)start.Y + 6]) <= 1);
        Assert.IsTrue(Pixel.Distance(strip, image[(int)end.Right - 1, (int)end.Y + 6]) <= 2, "and reaches the end from the right");
        Assert.IsTrue(Pixel.Distance(container, image[(int)end.X + 1, (int)end.Y + 6]) <= 1);
    }

    [TestMethod]
    public void InputFormIsTwoFieldsInARowThatSelectTheRangeAsItIsTyped()
    {
        MaterialDateRangePickerState state = March(mode: MaterialDatePickerDisplayMode.Input);
        using var ui = UITest.Mount(() => Picker(state), Window);
        Assert.IsNotNull(ui.FindByText("Enter dates"));
        var start = (MaterialTextFieldNode)ui.FindByTestId("range-start-input");
        var end = (MaterialTextFieldNode)ui.FindByTestId("range-end-input");
        Assert.AreEqual("Start date", start.LabelText);
        Assert.AreEqual("End date", end.LabelText);
        Assert.AreEqual("MM/DD/YYYY", start.PlaceholderText);
        Rect startBounds = UITest.BoundsOf(start), endBounds = UITest.BoundsOf(end);
        // Source: DateRangeInputContent: a row in InputTextFieldPadding, the fields of equal weight TextFieldSpacing, 8, apart.
        Assert.AreEqual(24f, startBounds.X, 0.1f);
        Assert.AreEqual(360f - 24f, endBounds.Right, 0.1f);
        Assert.AreEqual(startBounds.Right + 8f, endBounds.X, 0.1f);
        Assert.AreEqual(startBounds.Y, endBounds.Y, 0.1f);
        Assert.AreEqual(startBounds.Width, endBounds.Width, 0.1f);
        Assert.ThrowsExactly<UITestException>(() => ui.FindByTestId("range-apply"));

        ui.Type(start.Editor, "03102024");
        Assert.AreEqual(new DateOnly(2024, 3, 10), state.SelectedStartDate);
        ui.Type(end.Editor, "03052024");
        Assert.AreEqual("Invalid date range input", end.ErrorText, "an end before the start is refused");
        Assert.IsNull(state.SelectedEndDate);
        ui.Focus(end.Editor);
        for (int i = 0; i < 8; i++)
        {
            ui.Press(Key.FromNamed(NamedKey.Backspace));
        }
        ui.Type(end.Editor, "03142024");
        Assert.AreEqual(string.Empty, end.ErrorText ?? string.Empty);
        Assert.AreEqual(new DateOnly(2024, 3, 10), state.SelectedStartDate);
        Assert.AreEqual(new DateOnly(2024, 3, 14), state.SelectedEndDate);
        ui.RunAnimations();
        Assert.IsNotNull(ui.FindByText("Mar 10, 2024"));
        Assert.IsNotNull(ui.FindByText("Mar 14, 2024"));
    }

    [TestMethod]
    public void ArrowKeysMoveTheFocusBetweenDays()
    {
        MaterialDateRangePickerState state = March();
        using var ui = UITest.Mount(() => Picker(state), Window);
        Rect list = UITest.BoundsOf(ui.FindByTestId("range-months"));
        Assert.IsTrue(ui.Focus(ui.FindByTestId("range-day-2024-03-30")));
        ui.Press(Key.FromNamed(NamedKey.ArrowRight));
        Assert.IsTrue(ui.FindByTestId("range-day-2024-03-31").IsFocused);
        Assert.AreEqual(list.Y, UITest.BoundsOf(ui.FindByTestId("range-months")).Y, 0.1f);
        ui.Press(Key.FromNamed(NamedKey.ArrowRight));
        ui.RunAnimations();
        Assert.IsTrue(ui.FindByTestId("range-day-2024-04-01").IsFocused, "the focus crosses into the next month");
        ui.Press(Key.Enter);
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.SelectedStartDate);
    }
}
