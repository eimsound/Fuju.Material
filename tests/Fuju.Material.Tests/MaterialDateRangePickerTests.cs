using System.Globalization;
using Fuju;
using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDateRangePickerTests
{
    [TestMethod]
    public void TodayInsideRangeRetainsRangeFillAndOverlaysPrimaryOutlineInLightAndDark()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        foreach (Theme theme in new[] { MaterialTheme.Light, MaterialTheme.Dark })
        {
            var state = new MaterialDateRangePickerState(today.AddDays(-2), today.AddDays(2),
                culture: CultureInfo.InvariantCulture, firstDayOfWeek: DayOfWeek.Sunday);
            state.DisplayedMonth = today;
            Rect bounds, previousBounds, nextBounds;
            Image frame;
            using (var ui = UITest.Mount(() => Column(MaterialDateRangePicker.Create(state)).Theme(theme), new Size(400, 650)))
            {
                string todayName = $"Date in selected range, {today.ToString("D", state.DateFormat)}";
                AccessibleElement todayElement = ui.FindAccessible(SemanticRole.Button, todayName);
                Assert.IsNotNull(todayElement, $"today is exposed with its full date semantics in {theme.Variant}");
                bounds = UITest.BoundsOf(todayElement.Node!);
                AccessibleElement previous = ui.FindAccessible(SemanticRole.Button,
                    $"Date in selected range, {today.AddDays(-1).ToString("D", state.DateFormat)}");
                AccessibleElement next = ui.FindAccessible(SemanticRole.Button,
                    $"Date in selected range, {today.AddDays(1).ToString("D", state.DateFormat)}");
                previousBounds = UITest.BoundsOf(previous.Node!);
                nextBounds = UITest.BoundsOf(next.Node!);
                frame = ui.Capture();
            }
            Pixel expected = Pixel.Of(theme.Get(MaterialColors.Primary));
            int outlinePixels = 0;
            for (int y = (int)bounds.Y; y < (int)bounds.Bottom; y++)
            for (int x = (int)bounds.X; x < (int)bounds.Right; x++)
                if (Pixel.Distance(expected, frame[x, y]) <= 12) outlinePixels++;
            Assert.IsTrue(outlinePixels >= 20, $"today's border uses Primary in {theme.Variant}; found {outlinePixels} matching pixels");
            Pixel fill = frame[(int)(bounds.X + bounds.Width / 2), (int)(bounds.Y + 4)];
            Assert.IsTrue(Pixel.Distance(Pixel.Of(theme.Get(MaterialColors.SecondaryContainer)), fill) <= 1,
                "today inside the range retains the range fill below its outline");

            // Today shares an edge with the day before it only when it is not the first column of its week, and with the
            // day after it only when it is not the last: on a Saturday the next day begins the following row.
            int column = ((int)today.DayOfWeek - (int)DayOfWeek.Sunday + 7) % 7;
            if (column > 0)
            {
                Assert.AreEqual(previousBounds.Right, bounds.X, 0.1f, "previous day and today occupy touching tracks");
                Assert.IsTrue(Pixel.Distance(Pixel.Of(theme.Get(MaterialColors.SecondaryContainer)),
                        frame[(int)bounds.X + 1, (int)bounds.Y + 4]) <= 1,
                    "the range band remains filled at today's left shared edge");
            }

            if (column < 6)
            {
                Assert.AreEqual(bounds.Right, nextBounds.X, 0.1f, "today and next day occupy touching tracks");
                Assert.IsTrue(Pixel.Distance(Pixel.Of(theme.Get(MaterialColors.SecondaryContainer)),
                        frame[(int)bounds.Right - 2, (int)bounds.Y + 4]) <= 1,
                    "the range band remains filled at today's right shared edge");
            }
            Pixel circleCorner = frame[(int)bounds.X + 2, (int)bounds.Y + 2];
            Assert.IsTrue(Pixel.Distance(expected, circleCorner) > 12,
                "the day-state decoration leaves the square cell corner free of the circular Primary stroke");

            var endpointState = new MaterialDateRangePickerState(today, today.AddDays(2),
                culture: CultureInfo.InvariantCulture, firstDayOfWeek: DayOfWeek.Sunday);
            endpointState.DisplayedMonth = today;
            using var endpointUi = UITest.Mount(() => Column(MaterialDateRangePicker.Create(endpointState)).Theme(theme), new Size(400, 650));
            AccessibleElement endpoint = endpointUi.FindAccessible(SemanticRole.Button,
                $"Start date, {today.ToString("D", endpointState.DateFormat)}");
            Rect endpointBounds = UITest.BoundsOf(endpoint.Node!);
            Image endpointFrame = endpointUi.Capture();
            Pixel endpointFill = endpointFrame[(int)(endpointBounds.X + endpointBounds.Width / 2), (int)(endpointBounds.Y + 4)];
            Assert.IsTrue(Pixel.Distance(Pixel.Of(theme.Get(MaterialColors.SecondaryContainer)), endpointFill) <= 1,
                "a today endpoint retains the selected endpoint fill instead of the today outline treatment");
            int endpointPrimaryPixels = 0;
            for (int y = (int)endpointBounds.Y; y < (int)endpointBounds.Bottom; y++)
            for (int x = (int)endpointBounds.X; x < (int)endpointBounds.Right; x++)
                if (Pixel.Distance(expected, endpointFrame[x, y]) <= 1) endpointPrimaryPixels++;
            Assert.IsTrue(endpointPrimaryPixels < 20,
                $"selected endpoint wins over the today's outline in {theme.Variant}; found {endpointPrimaryPixels} Primary pixels");
        }
    }

    [TestMethod]
    public void TodayOutlineTracksRangeEndpointChangesWithoutReplacingTheButton()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        var state = new MaterialDateRangePickerState(today.AddDays(-2), today.AddDays(2),
            culture: CultureInfo.InvariantCulture, firstDayOfWeek: DayOfWeek.Sunday);
        state.DisplayedMonth = today;
        using var ui = UITest.Mount(() => Column(MaterialDateRangePicker.Create(state)).Theme(MaterialTheme.Light), new Size(400, 650));
        AccessibleElement middle = ui.FindAccessible(SemanticRole.Button,
            $"Date in selected range, {today.ToString("D", state.DateFormat)}");
        Node button = middle.Node!;
        Assert.IsTrue(ui.Focus(button));
        Rect bounds = UITest.BoundsOf(button);
        int CountOutline() => CountPrimary(ui.Capture(), bounds, MaterialTheme.Light.Get(MaterialColors.Primary));
        Assert.IsTrue(CountOutline() >= 20, "in-range today has a circular outline");

        state.SetSelection(today, today.AddDays(2));
        ui.RunAnimations();
        Assert.IsTrue(button.IsFocused, "changing the range does not move focus from the day button");
        Assert.IsTrue(CountOutline() < 20, "today as a range endpoint suppresses its outline");

        state.SetSelection(today.AddDays(-2), today.AddDays(2));
        ui.RunAnimations();
        Assert.IsTrue(button.IsFocused);
        Assert.IsTrue(CountOutline() >= 20, "removing today from the endpoint restores its outline reactively");
        ui.Click(button);
        Assert.AreEqual(today, state.SelectedStartDate, "the decoration does not steal the day button's click");
        Assert.IsTrue(button.IsFocused);
    }

    private static int CountPrimary(Image image, Rect bounds, Color color)
    {
        Pixel expected = Pixel.Of(color);
        int count = 0;
        for (int y = (int)bounds.Y; y < (int)bounds.Bottom; y++)
        for (int x = (int)bounds.X; x < (int)bounds.Right; x++)
            if (Pixel.Distance(expected, image[x, y]) <= 12) count++;
        return count;
    }

    [TestMethod]
    public void StateValidatesPairsAndEarlierCalendarChoiceRestartsRange()
    {
        var state = NewState(new DateOnly(2024, 3, 20), new DateOnly(2024, 3, 29));
        Assert.ThrowsExactly<ArgumentException>(() => state.SetSelection(null, new DateOnly(2024, 3, 29)));
        Assert.ThrowsExactly<ArgumentException>(() => state.SetSelection(new DateOnly(2024, 3, 29), new DateOnly(2024, 3, 20)));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => state.SetSelection(new DateOnly(2024, 2, 29), null));
        Assert.AreEqual(new DateOnly(2024, 3, 20), state.SelectedStartDate);
        Assert.AreEqual(new DateOnly(2024, 3, 29), state.SelectedEndDate);

        var empty = NewState();
        Assert.IsTrue(empty.Select(new DateOnly(2024, 3, 30)));
        Assert.IsTrue(empty.Select(new DateOnly(2024, 3, 28)));
        Assert.AreEqual(new DateOnly(2024, 3, 28), empty.SelectedStartDate);
        Assert.IsNull(empty.SelectedEndDate);
        Assert.IsTrue(empty.Select(new DateOnly(2024, 3, 31)));
        Assert.AreEqual(new DateOnly(2024, 3, 31), empty.SelectedEndDate);
    }

    [TestMethod]
    public void CalendarHasContinuousTracksDisabledDatesAndRangeSemantics()
    {
        var state = NewState(isEnabled: d => d.Day != 27);
        state.Select(new DateOnly(2024, 3, 25));
        state.Select(new DateOnly(2024, 3, 29));
        state.DisplayedMonth = new DateOnly(2024, 3, 1);
        using var ui = UITest.Mount(() => Column(MaterialDateRangePicker.Create(state)).Theme(MaterialTheme.Light), new Size(400, 650));
        var start = ui.FindByTestId("range-date-cell-29");
        var middle = ui.FindByTestId("range-date-cell-30");
        var disabled = ui.FindByTestId("range-date-cell-31");
        var end = ui.FindByTestId("range-date-cell-33");
        Rect startBounds = UITest.BoundsOf(start), middleBounds = UITest.BoundsOf(middle), endBounds = UITest.BoundsOf(end);
        Assert.AreEqual(40f, startBounds.Height, 0.1f);
        Assert.AreEqual(startBounds.Width, middleBounds.Width, 0.1f);
        Assert.AreEqual(startBounds.Right, middleBounds.X, 0.1f, "range background tracks meet without horizontal gaps");
        Pixel rangeFill = ui.Capture()[(int)(middleBounds.X + middleBounds.Width / 2), (int)(middleBounds.Y + 4)];
        Assert.IsTrue(Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SecondaryContainer)), rangeFill) <= 1,
            "range interiors use the Material secondary-container token");
        string startName = $"Start date, {new DateOnly(2024, 3, 25).ToString("D", state.DateFormat)}";
        string disabledName = $"Date in selected range, {new DateOnly(2024, 3, 27).ToString("D", state.DateFormat)}";
        Assert.AreEqual(SemanticRole.Button, ui.FindAccessible(SemanticRole.Button, startName).Role);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Button, disabledName).IsDisabled);
        ui.Click(disabled);
        Assert.AreEqual(new DateOnly(2024, 3, 25), state.SelectedStartDate);
        Assert.AreEqual(new DateOnly(2024, 3, 29), state.SelectedEndDate);
        Assert.IsTrue(endBounds.Right > startBounds.Right);
    }

    [TestMethod]
    public void RangeContinuesAcrossMonthAndMirrorsInRtl()
    {
        var state = NewState(new DateOnly(2024, 3, 30));
        state.MoveMonth(1);
        Assert.IsTrue(state.Select(new DateOnly(2024, 4, 3)));
        Assert.AreEqual(new DateOnly(2024, 3, 30), state.SelectedStartDate);
        Assert.AreEqual(new DateOnly(2024, 4, 3), state.SelectedEndDate);
        using var ui = UITest.Mount(() => Column(MaterialDateRangePicker.Create(state)).Direction(LayoutDirection.RightToLeft), new Size(400, 650));
        Rect start = UITest.BoundsOf(ui.FindByTestId("range-date-cell-0"));
        Rect first = UITest.BoundsOf(ui.FindByTestId("range-date-cell-1"));
        Rect second = UITest.BoundsOf(ui.FindByTestId("range-date-cell-2"));
        Rect end = UITest.BoundsOf(ui.FindByTestId("range-date-cell-3"));
        Assert.IsTrue(start.X > end.X, "the range calendar follows RTL start/end placement");
        Assert.AreEqual(start.X, first.Right, 0.1f, "a range carried from the previous month meets its first visible date");
        Assert.AreEqual(second.X, first.X - first.Width, 0.1f, "adjacent range dates occupy touching calendar tracks");
        Assert.AreEqual(end.X, second.X - second.Width, 0.1f, "the cross-month endpoint meets the preceding range track");
        Assert.IsTrue(ui.Focus(ui.FindByTestId("range-date-cell-3")));
        ui.Press(Key.FromNamed(NamedKey.ArrowLeft));
        Assert.AreEqual(new DateOnly(2024, 3, 30), state.SelectedStartDate, "arrow movement preserves the committed range");
        Assert.AreEqual(new DateOnly(2024, 4, 3), state.SelectedEndDate);
        Assert.IsTrue(ui.FindByTestId("range-date-cell-4").IsFocused, "RTL focus advances to the next logical date");
        ui.Press(Key.Enter);
        Assert.AreEqual(new DateOnly(2024, 4, 4), state.SelectedStartDate);
        Assert.IsNull(state.SelectedEndDate);
    }

    [TestMethod]
    public void RangeAcrossTwoWeeksUsesSemanticEndpointsAndContinuousRtlFill()
    {
        var startDate = new DateOnly(2024, 3, 6); // Wednesday.
        var endDate = new DateOnly(2024, 3, 12); // Tuesday of the following week.
        var state = new MaterialDateRangePickerState(startDate, endDate,
            culture: CultureInfo.InvariantCulture, firstDayOfWeek: DayOfWeek.Sunday);
        state.DisplayedMonth = startDate;
        using var ui = UITest.Mount(() => Column(MaterialDateRangePicker.Create(state).Direction(LayoutDirection.RightToLeft)
            .Theme(MaterialTheme.Light)), new Size(400, 650));
        AccessibleElement start = ui.FindAccessible(SemanticRole.Button, $"Start date, {startDate:D}");
        AccessibleElement end = ui.FindAccessible(SemanticRole.Button, $"End date, {endDate:D}");
        AccessibleElement firstWeekTail = ui.FindAccessible(SemanticRole.Button, $"Date in selected range, {new DateOnly(2024, 3, 9):D}");
        AccessibleElement secondWeekStart = ui.FindAccessible(SemanticRole.Button, $"Date in selected range, {new DateOnly(2024, 3, 10):D}");
        Rect startBounds = UITest.BoundsOf(start.Node!), endBounds = UITest.BoundsOf(end.Node!);
        Rect tailBounds = UITest.BoundsOf(firstWeekTail.Node!), secondBounds = UITest.BoundsOf(secondWeekStart.Node!);
        Assert.IsTrue(startBounds.X > tailBounds.X, "RTL reverses the first week's start-to-end direction");
        Assert.IsTrue(secondBounds.X > endBounds.X, "RTL reverses the second week's start-to-end direction");
        Image frame = ui.Capture();
        Pixel band = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SecondaryContainer));
        foreach (Rect bounds in new[] { startBounds, tailBounds, secondBounds, endBounds })
        {
            Pixel sample = frame[(int)(bounds.X + bounds.Width / 2), (int)(bounds.Y + 4)];
            Assert.IsTrue(Pixel.Distance(band, sample) <= 1, $"range fill reaches the semantic day cell at x={bounds.X}, y={bounds.Y}");
        }
        AccessibleElement beforeRange = ui.FindAccessible(SemanticRole.Button, $"Date, {new DateOnly(2024, 3, 5):D}");
        AccessibleElement afterRange = ui.FindAccessible(SemanticRole.Button, $"Date, {new DateOnly(2024, 3, 13):D}");
        foreach (AccessibleElement outside in new[] { beforeRange, afterRange })
        {
            Rect bounds = UITest.BoundsOf(outside.Node!);
            Pixel sample = frame[(int)(bounds.X + bounds.Width / 2), (int)(bounds.Y + 4)];
            Assert.IsTrue(Pixel.Distance(band, sample) > 1, "days outside the selected range have no range fill");
        }
    }

    [TestMethod]
    public void RangeTextEntryRejectsReversedInvalidAndDisabledDatesWithoutMutatingRange()
    {
        var state = NewState(new DateOnly(2024, 3, 10), new DateOnly(2024, 3, 12), d => d.Day != 13);
        Assert.IsFalse(state.TrySetText("03/15/2024", "03/14/2024"));
        Assert.IsFalse(state.TrySetText("02/31/2024", "03/20/2024"));
        Assert.IsFalse(state.TrySetText("03/14/2024", "03/13/2024"));
        Assert.AreEqual(new DateOnly(2024, 3, 10), state.SelectedStartDate);
        Assert.AreEqual(new DateOnly(2024, 3, 12), state.SelectedEndDate);
        Assert.IsTrue(state.TrySetText("03/14/2024", ""));
        Assert.AreEqual(new DateOnly(2024, 3, 14), state.SelectedStartDate);
        Assert.IsNull(state.SelectedEndDate);
    }

    [TestMethod]
    public void RangeKeyboardCrossesMonthWithFocusOnlyAndEnterCompletesTheRange()
    {
        var state = NewState(new DateOnly(2024, 3, 31));
        using var ui = UITest.Mount(() => Column(MaterialDateRangePicker.Create(state)), new Size(400, 650));
        Assert.IsTrue(ui.Focus(ui.FindByTestId("range-date-cell-35")));
        ui.Press(Key.FromNamed(NamedKey.ArrowRight));
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth);
        Assert.AreEqual(new DateOnly(2024, 3, 31), state.SelectedStartDate);
        Assert.IsNull(state.SelectedEndDate);
        ui.RunAnimations();
        Assert.IsTrue(ui.FindByTestId("range-date-cell-1").IsFocused);
        ui.Press(Key.Enter);
        Assert.AreEqual(new DateOnly(2024, 3, 31), state.SelectedStartDate);
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.SelectedEndDate);
    }

    [TestMethod]
    public void RangeInputModeAppliesValidPairAndKeepsInvalidOrderVisible()
    {
        var state = NewState(new DateOnly(2024, 3, 10), new DateOnly(2024, 3, 12));
        using var ui = UITest.Mount(() => Column(MaterialDateRangePicker.Create(state)), new Size(400, 650));
        ui.Click(ui.FindByTestId("range-mode-toggle"));
        var start = (TextEditorNode)ui.FindByTestId("range-start-input");
        var end = (TextEditorNode)ui.FindByTestId("range-end-input");
        start.Text = "03/20/2024";
        end.Text = "03/19/2024";
        ui.Click(ui.FindByTestId("range-apply"));
        Assert.IsNotNull(ui.FindByTestId("range-validation-error"));
        Assert.AreEqual(new DateOnly(2024, 3, 10), state.SelectedStartDate);
        start.Text = "03/20/2024";
        end.Text = "03/25/2024";
        ui.Click(ui.FindByTestId("range-apply"));
        Assert.AreEqual(new DateOnly(2024, 3, 20), state.SelectedStartDate);
        Assert.AreEqual(new DateOnly(2024, 3, 25), state.SelectedEndDate);
    }

    [TestMethod]
    public void RangeYearMenuMovesDisplayedMonthAndKeepsSelection()
    {
        var state = new MaterialDateRangePickerState(new DateOnly(2024, 3, 10), null, new DateOnly(2024, 3, 1), new DateOnly(2025, 12, 31),
            firstDayOfWeek: DayOfWeek.Sunday, dateFormat: new DateTimeFormatInfo { ShortDatePattern = "MM/dd/yyyy", FirstDayOfWeek = DayOfWeek.Sunday });
        using var ui = UITest.Mount(() => Column(MaterialDateRangePicker.Create(state)), new Size(400, 650));
        ui.Click(ui.FindByTestId("range-month"));
        ui.Click(ui.FindByTestId("range-year-2025"));
        Assert.AreEqual(new DateOnly(2025, 3, 1), state.DisplayedMonth);
        Assert.AreEqual(new DateOnly(2024, 3, 10), state.SelectedStartDate);
        Assert.IsNull(state.SelectedEndDate);
    }

    [TestMethod]
    public void RangeTokensResolveInLightDarkAndHighContrastThemes()
    {
        foreach (Theme theme in new[] { MaterialTheme.Light, MaterialTheme.Dark, MaterialTheme.HighContrast })
        {
            var state = new MaterialDateRangePickerState(new DateOnly(2024, 3, 25), new DateOnly(2024, 3, 29),
                new DateOnly(2024, 3, 1), new DateOnly(2024, 3, 31), firstDayOfWeek: DayOfWeek.Sunday,
                dateFormat: new DateTimeFormatInfo { ShortDatePattern = "MM/dd/yyyy", FirstDayOfWeek = DayOfWeek.Sunday });
            using var ui = UITest.Mount(() => Column(MaterialDateRangePicker.Create(state)).Theme(theme), new Size(400, 650));
            Rect cell = UITest.BoundsOf(ui.FindByTestId("range-date-cell-30"));
            Pixel fill = ui.Capture()[(int)(cell.X + cell.Width / 2), (int)(cell.Y + 4)];
            Assert.IsTrue(Pixel.Distance(Pixel.Of(theme.Get(MaterialColors.SecondaryContainer)), fill) <= 1,
                $"range fill resolves SecondaryContainer in {theme.Variant}");
        }
    }

    private static MaterialDateRangePickerState NewState(DateOnly? start = null, DateOnly? end = null, Func<DateOnly, bool>? isEnabled = null) =>
        new(start, end, new DateOnly(2024, 3, 1), new DateOnly(2024, 5, 31), isEnabled,
            firstDayOfWeek: DayOfWeek.Sunday, dateFormat: new DateTimeFormatInfo { ShortDatePattern = "MM/dd/yyyy", FirstDayOfWeek = DayOfWeek.Sunday });
}
