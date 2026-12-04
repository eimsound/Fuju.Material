using Fuju;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDateRangePickerMotionTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void RangeMonthNavigationHasVisibleMiddleAndSettledFramesAndRespectsReducedMotion()
    {
        var state = new MaterialDateRangePickerState(new DateOnly(2024, 3, 10), new DateOnly(2024, 3, 12));
        using var ui = UITest.Mount(() => Column(MaterialDateRangePicker.Create(state)).Theme(MaterialTheme.Light), new Size(400, 650));
        ui.Click(ui.FindByTestId("range-nav-next-month"));
        Image start = ui.Capture();
        ui.Window.Frame(TimeSpan.FromMilliseconds(48));
        Image middle = ui.Capture();
        ui.RunAnimations();
        Image end = ui.Capture();
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth);
        Assert.IsTrue(DifferentPixels(start, middle) > 0);
        Assert.IsTrue(DifferentPixels(middle, end) > 0);

        AppTheme.ReducesMotion = true;
        ui.Click(ui.FindByTestId("range-nav-previous-month"));
        Image reduced = ui.Capture();
        ui.RunAnimations();
        Assert.AreEqual(0, DifferentPixels(reduced, ui.Capture()));
    }

    [TestMethod]
    public void RangeYearAndCalendarSwitchHasSpatialIntermediateFrame()
    {
        var state = new MaterialDateRangePickerState(new DateOnly(2024, 3, 10), minimumDate: new DateOnly(2024, 1, 1),
            maximumDate: new DateOnly(2025, 12, 31), firstDayOfWeek: DayOfWeek.Sunday);
        using var ui = UITest.Mount(() => Column(MaterialDateRangePicker.Create(state)).Theme(MaterialTheme.Light), new Size(400, 650));
        ui.Click(ui.FindByTestId("range-month"));
        ui.Window.Frame(TimeSpan.FromMilliseconds(40));
        Image middle = ui.Capture();
        ui.RunAnimations();
        Image settled = ui.Capture();
        Assert.IsNotNull(ui.FindByTestId("range-year-2025"));
        Assert.IsTrue(DifferentPixels(middle, settled) > 0);
        ui.Click(ui.FindByTestId("range-month"));
        ui.RunAnimations();
        Assert.IsNotNull(ui.FindByTestId("range-date-cell-14"));
    }

    private static int DifferentPixels(Image first, Image second)
    {
        int count = 0;
        for (int y = 0; y < first.Height; y++)
            for (int x = 0; x < first.Width; x++)
                if (first[x, y] != second[x, y]) count++;
        return count;
    }

    [TestMethod]
    public void RangeEndpointColorHasAVisibleMiddleFrameAndSettledTokenColor()
    {
        var state = new MaterialDateRangePickerState(minimumDate: new DateOnly(2024, 3, 1), maximumDate: new DateOnly(2024, 3, 31),
            firstDayOfWeek: DayOfWeek.Sunday);
        using var ui = UITest.Mount(() => Column(MaterialDateRangePicker.Create(state)).Theme(MaterialTheme.Light), new Size(400, 650));
        Node endpoint = ui.FindByTestId("range-date-cell-29");
        Rect bounds = UITest.BoundsOf(endpoint);
        int x = (int)(bounds.X + bounds.Width / 2), y = (int)(bounds.Y + 4);
        Pixel before = ui.Capture()[x, y];
        ui.Click(endpoint);
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        Pixel middle = ui.Capture()[x, y];
        ui.RunAnimations();
        Pixel end = ui.Capture()[x, y];
        Assert.AreNotEqual(before, middle);
        Assert.AreNotEqual(middle, end);
        Assert.IsTrue(Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SecondaryContainer)), end) <= 1);
    }

    [TestMethod]
    public void RangeEndpointColorSnapsWithReducedMotion()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialDateRangePickerState(minimumDate: new DateOnly(2024, 3, 1), maximumDate: new DateOnly(2024, 3, 31),
            firstDayOfWeek: DayOfWeek.Sunday);
        using var ui = UITest.Mount(() => Column(MaterialDateRangePicker.Create(state)).Theme(MaterialTheme.Light), new Size(400, 650));
        Node endpoint = ui.FindByTestId("range-date-cell-29");
        Rect bounds = UITest.BoundsOf(endpoint);
        ui.Click(endpoint);
        ui.RunUntilIdle();
        Pixel end = ui.Capture()[(int)(bounds.X + bounds.Width / 2), (int)(bounds.Y + 4)];
        Assert.IsTrue(Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SecondaryContainer)), end) <= 1);
    }
}
