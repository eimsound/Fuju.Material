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
        ui.Click(ui.FindByText("March 2024"));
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
