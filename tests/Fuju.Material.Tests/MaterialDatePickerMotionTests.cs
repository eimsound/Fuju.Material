using Fuju;
using Fuju.Graphics;
using Fuju.Testing;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialDatePickerMotionTests
{
    private static readonly Size Window = new(360, 620);

    [TestCleanup]
    public void Cleanup() => Fuju.Theming.AppTheme.ReducesMotion = null;

    private static MaterialDatePickerState State() =>
        new(new DateOnly(2024, 3, 10), dateFormat: MaterialDatePickerTests.UnitedStates(), firstYear: 2000, lastYear: 2060);

    [TestMethod]
    public void SwitchingTheModeSlidesAndFadesTheFormsAndAnimatesTheHeight()
    {
        MaterialDatePickerState state = State();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Node picker = ui.FindByTestId("date-picker-inline");
        float calendarHeight = UITest.BoundsOf(picker).Height;
        Assert.AreEqual(120f + 56f + 48f + 288f, calendarHeight, 0.6f);
        ui.Click(ui.FindByTestId("date-mode-toggle"));
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Frame(TimeSpan.FromMilliseconds(80));
        // Source: SwitchableDateEntryContent: both forms are composed while the AnimatedContent runs: the field slides
        // up from below, the calendar slides 48 up and fades out, and the size follows.
        Rect field = UITest.BoundsOf(ui.FindByTestId("date-input"));
        Rect months = UITest.BoundsOf(ui.FindByTestId("date-months"));
        float middle = UITest.BoundsOf(picker).Height;
        Assert.IsTrue(field.Y > 130.5f, $"the field is still below its place: {field.Y}");
        Assert.IsTrue(months.Y < 120f + 56f + 48f - 0.5f && months.Y > 120f + 56f, $"the calendar is on its way 48 up: {months.Y}");
        ui.RunAnimations();
        float inputHeight = UITest.BoundsOf(picker).Height;
        Assert.IsTrue(inputHeight < calendarHeight - 100f, "the input form is shorter than the calendar");
        Assert.IsTrue(middle < calendarHeight && middle > inputHeight, $"the height is between the two: {middle}");
        Assert.AreEqual(130f, UITest.BoundsOf(ui.FindByTestId("date-input")).Y, 0.1f);
        Assert.ThrowsExactly<UITestException>(() => ui.FindByTestId("date-months"), "the calendar leaves when the change is over");

        ui.Click(ui.FindByTestId("date-mode-toggle"));
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Frame(TimeSpan.FromMilliseconds(80));
        float nav = UITest.BoundsOf(ui.FindByTestId("date-month")).Y;
        Assert.IsTrue(nav < 128f - 0.5f && nav > 128f - 48f, $"the calendar comes down from 48 above: {nav}");
        Assert.IsTrue(UITest.BoundsOf(ui.FindByTestId("date-input")).Y > 130.5f, "the field leaves downwards");
        ui.RunAnimations();
        Assert.AreEqual(calendarHeight, UITest.BoundsOf(picker).Height, 0.1f);
        Assert.ThrowsExactly<UITestException>(() => ui.FindByTestId("date-input"));
    }

    [TestMethod]
    public void ANewlySelectedDayFadesToPrimary()
    {
        MaterialDatePickerState state = State();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Node next = ui.FindByTestId("date-day-2024-03-25");
        Rect bounds = UITest.BoundsOf(next);
        int x = (int)bounds.X + 24, y = (int)bounds.Y + 8;
        Pixel before = ui.Capture()[x, y];
        ui.Click(next);
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        Pixel middle = ui.Capture()[x, y];
        ui.Window.Move(new Point(4, 4));
        ui.RunAnimations();
        Pixel settled = ui.Capture()[x, y];
        // Source: DatePickerColors.dayContainerColor animates a selected day's container on DefaultEffects.
        Assert.AreNotEqual(before, middle, "the container starts towards Primary in the first frame");
        Assert.AreNotEqual(middle, settled, "and is not there yet");
        Assert.IsTrue(Pixel.Distance(Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary)), settled) <= 1, $"{settled} {before} {middle}");
    }

    [TestMethod]
    public void TheYearsGrowDownOverTheDaysAndShrinkBack()
    {
        MaterialDatePickerState state = State();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Image days = ui.Capture();
        ui.Click(ui.FindByTestId("date-month"));
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Frame(TimeSpan.FromMilliseconds(48));
        // Source: expandVertically clips the years to a growing height and keeps them at its bottom edge.
        Rect growing = UITest.BoundsOf(ui.FindByTestId("date-years"));
        Assert.IsTrue(growing.Y < 176f - 1f && growing.Bottom > 176f + 1f, $"the years are part of the way down: {growing.Y}");
        Image middle = ui.Capture();
        Assert.AreEqual(days[100, 500], middle[100, 500], "the last week still shows below the years' edge");
        Assert.IsTrue(ui.FindByTestId("date-day-2024-03-10").IsEffectivelyVisible, "the days stay until the years cover them");
        ui.RunAnimations();
        Assert.AreEqual(176f, UITest.BoundsOf(ui.FindByTestId("date-years")).Y, 0.1f);
        Assert.IsFalse(ui.FindByTestId("date-day-2024-03-10").IsEffectivelyVisible, "the covered days are out of the way");

        ui.Click(ui.FindByTestId("date-month"));
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Frame(TimeSpan.FromMilliseconds(48));
        Rect shrinking = UITest.BoundsOf(ui.FindByTestId("date-years"));
        Assert.IsTrue(shrinking.Y < 176f - 1f && shrinking.Bottom > 176f, $"the years are part of the way back: {shrinking.Y}");
        Assert.IsTrue(ui.FindByTestId("date-day-2024-03-10").IsEffectivelyVisible);
        ui.RunAnimations();
        Assert.ThrowsExactly<UITestException>(() => ui.FindByTestId("date-years"));
    }

    [TestMethod]
    public void AnArrowMovesTheMonthsOnTheLazyListsScrollSpring()
    {
        MaterialDatePickerState state = State();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        Node day = ui.FindByTestId("date-day-2024-03-10");
        float start = UITest.BoundsOf(day).X;
        float page = UITest.BoundsOf(ui.FindByTestId("date-months")).Width;
        ui.Click(ui.FindByTestId("date-nav-next-month"));
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Frame(TimeSpan.FromMilliseconds(50));
        float moved = start - UITest.BoundsOf(day).X;
        // Source: lazy/layout/LazyLayoutScrollScope.kt, animateScrollToItem animates on AnimationState.animateTo's
        // default spring(): stiffness 1500 with no bounce, a critically damped spring 66 ms into its run here. The
        // snap fling's DefaultEffects spring (1600) would be 5 px further on.
        double wt = Math.Sqrt(1500) * 0.066;
        double expected = page * (1 - (1 + wt) * Math.Exp(-wt));
        Assert.AreEqual(expected, moved, 1.5, "the months are where the stiffness-1500 spring puts them");
    }

    [TestMethod]
    public void ReducedMotionChangesFormsMonthsAndYearsAtOnce()
    {
        Fuju.Theming.AppTheme.ReducesMotion = true;
        MaterialDatePickerState state = State();
        using var ui = UITest.Mount(() => Column(MaterialUI.DatePicker(state)), Window);
        ui.Click(ui.FindByTestId("date-nav-next-month"));
        Assert.AreEqual(new DateOnly(2024, 4, 1), state.DisplayedMonth);
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(12f + 48f, UITest.BoundsOf(ui.FindByTestId("date-day-2024-04-01")).X, 0.1f);
        ui.Click(ui.FindByTestId("date-month"));
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(176f, UITest.BoundsOf(ui.FindByTestId("date-years")).Y, 0.1f);
        ui.Click(ui.FindByTestId("date-month"));
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        Assert.ThrowsExactly<UITestException>(() => ui.FindByTestId("date-years"));
        ui.Click(ui.FindByTestId("date-mode-toggle"));
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        Assert.ThrowsExactly<UITestException>(() => ui.FindByTestId("date-months"));
        Assert.AreEqual(130f, UITest.BoundsOf(ui.FindByTestId("date-input")).Y, 0.1f);
    }
}
