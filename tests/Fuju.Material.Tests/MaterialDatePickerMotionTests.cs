using Fuju;
using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDatePickerMotionTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void DateSelectionColorTransitionHasAnIntermediateAndSettledFrame()
    {
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 24));
        using var ui = UITest.Mount(() => Column(MaterialDatePicker.Create(state)).Theme(MaterialTheme.Light), new Size(400, 650));
        Node next = ui.FindByTestId("date-cell-29"); // March 25.
        Rect bounds = UITest.BoundsOf(next);
        int x = (int)(bounds.X + bounds.Width / 2);
        int y = (int)(bounds.Y + 4);
        Pixel before = ui.Capture()[x, y];
        ui.Click(next);
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        Pixel middle = ui.Capture()[x, y];
        ui.Window.Move(new Point(4, 4));
        ui.RunAnimations();
        Pixel settled = ui.Capture()[x, y];
        Assert.AreNotEqual(before, middle, "the selected-container token begins transitioning in the first frame");
        Assert.AreNotEqual(middle, settled, "a middle transition frame differs from the settled frame");
        Assert.IsTrue(Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary)), settled) <= 1);
    }

    [TestMethod]
    public void ReducedMotionSnapsSelectionFeedbackToItsTarget()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 24));
        using var ui = UITest.Mount(() => Column(MaterialDatePicker.Create(state)).Theme(MaterialTheme.Light), new Size(400, 650));
        Node next = ui.FindByTestId("date-cell-29");
        Rect bounds = UITest.BoundsOf(next);
        ui.Click(next);
        ui.Window.Move(new Point(4, 4));
        ui.RunUntilIdle();
        Pixel selected = ui.Capture()[(int)(bounds.X + bounds.Width / 2), (int)(bounds.Y + 4)];
        Assert.IsTrue(Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary)), selected) <= 1,
            "with the pointer away, the selected cell shows the primary container alone");
    }

    [TestMethod]
    public void CalendarInputTransitionHasARealMiddleFrameAndSettles()
    {
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 10));
        using var ui = UITest.Mount(() => Column(MaterialDatePicker.Create(state)).Theme(MaterialTheme.Light), new Size(400, 650));
        ui.Click(ui.FindByTestId("date-mode-toggle"));
        Image middle = ui.Capture();
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        Image later = ui.Capture();
        ui.RunAnimations();
        Image end = ui.Capture();
        Assert.IsNotNull(ui.FindByTestId("date-input"));
        Assert.IsTrue(DifferentPixels(middle, end) > 0, "the in-flight crossfade/slide differs from the settled input mode");
        Assert.IsTrue(DifferentPixels(later, end) > 0, "a second sampled transition frame still differs from the end frame");
    }

    [TestMethod]
    public void CalendarInputTransitionSnapsWhenReducedMotionIsEnabled()
    {
        AppTheme.ReducesMotion = true;
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 10));
        using var ui = UITest.Mount(() => Column(MaterialDatePicker.Create(state)).Theme(MaterialTheme.Light), new Size(400, 650));
        ui.Click(ui.FindByTestId("date-mode-toggle"));
        Image settled = ui.Capture();
        ui.RunAnimations();
        Image afterAnimationPump = ui.Capture();
        Assert.AreEqual(0, DifferentPixels(settled, afterAnimationPump), "reduced motion skips the mode transition");
    }

    [TestMethod]
    public void MonthNavigationSlidesOutgoingAndIncomingCalendarThroughAnIntermediateFrame()
    {
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 10));
        using var ui = UITest.Mount(() => Column(MaterialDatePicker.Create(state)).Theme(MaterialTheme.Light), new Size(400, 650));
        Image before = ui.Capture();
        ui.Click(ui.FindByTestId("date-nav-next-month"));
        Image start = ui.Capture();
        ui.Window.Frame(TimeSpan.FromMilliseconds(48));
        Image middle = ui.Capture();
        ui.RunAnimations();
        Image end = ui.Capture();
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth);
        Assert.IsTrue(DifferentPixels(before, end) > 0, "the month and calendar geometry change at rest");
        Assert.IsTrue(DifferentPixels(start, middle) > 0, "the entering month moves during the transition");
        Assert.IsTrue(DifferentPixels(middle, end) > 0, "the mid-transition frame differs from its settled layout");
        Assert.IsNotNull(ui.FindByTestId("date-cell-0"));
    }

    [TestMethod]
    public void YearSelectorCalendarTransitionIncludesMiddleFrameAndReducedMotionSettlesImmediately()
    {
        var state = new MaterialDatePickerState(new DateOnly(2024, 3, 10));
        using var ui = UITest.Mount(() => Column(MaterialDatePicker.Create(state)).Theme(MaterialTheme.Light), new Size(400, 650));
        ui.Click(ui.FindByTestId("date-month"));
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        Image middle = ui.Capture();
        ui.RunAnimations();
        Image years = ui.Capture();
        Assert.IsTrue(DifferentPixels(middle, years) > 0, "year list entry settles after a spatial transition");

        AppTheme.ReducesMotion = true;
        ui.Click(ui.FindByTestId("date-month"));
        Image calendar = ui.Capture();
        ui.RunAnimations();
        Assert.AreEqual(0, DifferentPixels(calendar, ui.Capture()), "reduced motion snaps year/calendar switching");
    }

    private static int DifferentPixels(Image first, Image second)
    {
        int different = 0;
        for (int y = 0; y < first.Height; y++)
            for (int x = 0; x < first.Width; x++)
                if (first[x, y] != second[x, y]) different++;
        return different;
    }
}
