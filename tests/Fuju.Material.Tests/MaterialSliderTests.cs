using Fuju.Accessibility;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>Regression guards for Material slider quantization, input routing, semantics and ordered range updates.</summary>
[TestClass]
public sealed class MaterialSliderTests
{
    [TestMethod]
    public void DiscreteSliderClampsAndQuantizesPointerKeyboardAndAccessibleValues()
    {
        Signal<double> value = new(0);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, 0, 10, 4, "Volume");
        using var ui = UITest.Mount(() => Column(slider), new Size(240, 80));
        Assert.AreEqual(SemanticRole.Slider, ui.FindAccessible(SemanticRole.Slider, "Volume").Role);

        Assert.IsTrue(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Slider, "Volume"), new SemanticActionRequest(SemanticAction.SetValue) { Number = 3.8 }));
        Assert.AreEqual(4, value.Value, 0.001);
        Assert.IsTrue(ui.Focus(slider));
        ui.Press(Key.FromNamed(NamedKey.ArrowRight));
        Assert.AreEqual(6, value.Value, 0.001);
        slider.Range.SetValue(12);
        Assert.AreEqual(10, value.Value, 0.001);

        slider.Range.SetValue(0);
        ui.RunAnimations();
        Rect thumb = UITest.BoundsOf(slider.Thumb);
        Point start = new(thumb.X + thumb.Width / 2, thumb.Y + thumb.Height / 2);
        Point end = new(UITest.BoundsOf(slider).Right - 1, start.Y);
        ui.Window.Move(start); ui.Window.Down(start); ui.RunUntilIdle();
        ui.Window.Move(end); ui.RunUntilIdle();
        ui.Window.Up(end); ui.RunUntilIdle();
        Assert.AreEqual(10, value.Value, 0.001);

        slider.Range.SetValue(0);
        ui.RunAnimations();
        Rect reset = UITest.BoundsOf(slider.Thumb);
        Point pressed = new(reset.X + reset.Width / 2, reset.Y + reset.Height / 2);
        Point moved = new(pressed.X + 70, pressed.Y);
        ui.Window.Move(pressed); ui.Window.Down(pressed); ui.RunUntilIdle();
        ui.Window.Move(moved); ui.RunUntilIdle();
        double cancelledValue = value.Value;
        ui.Window.Pointer(new PointerEvent(PointerEventKind.Cancel, moved, PointerButton.None));
        ui.RunUntilIdle();
        Assert.AreEqual(cancelledValue, value.Value, 0.001);

        slider.Enabled(false);
        Assert.IsTrue(ui.FindAccessible(SemanticRole.Slider, "Volume").IsDisabled);
        Assert.IsFalse(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Slider, "Volume"), new SemanticActionRequest(SemanticAction.SetValue) { Number = 0 }));
        Assert.AreEqual(cancelledValue, value.Value, 0.001);
    }

    private static SemanticActionRequest Step(bool forward) =>
        new(forward ? SemanticAction.Increment : SemanticAction.Decrement);

    private static SemanticActionRequest SetTo(double value) => new(SemanticAction.SetValue) { Number = value };

    [TestMethod]
    public void AssistiveStepsLandOnTicksCountedFromTheMinimum()
    {
        Signal<double> value = new(1);
        int finished = 0, writes = 0;
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => { writes++; value.Value = v; }, 1, 9, 3, "Level")
            .OnValueChangeFinished(() => finished++);
        Signal<double> signed = new(1);
        MaterialSliderNode balance = MaterialUI.Slider(() => signed.Value, v => signed.Value = v, -5, 5, 4, "Balance");
        using var ui = UITest.Mount(() => Column(slider, balance), new Size(240, 160));
        AccessibleElement level() => ui.FindAccessible(SemanticRole.Slider, "Level");

        Assert.AreEqual(SemanticActions.Increment, level().Actions & (SemanticActions.Increment | SemanticActions.Decrement),
            "at the minimum only an increase is offered");
        Assert.IsTrue(ui.PerformAccessibilityAction(level(), Step(true)));
        Assert.AreEqual(3, value.Value, 1e-9, "1 to 9 with three interior ticks steps 1, 3, 5, 7, 9");
        Assert.AreEqual(1, finished);
        Assert.IsTrue(ui.PerformAccessibilityAction(level(), SetTo(4.2)));
        Assert.AreEqual(5, value.Value, 1e-9, "a set value takes the nearest tick");
        Assert.IsTrue(ui.PerformAccessibilityAction(level(), Step(false)));
        Assert.AreEqual(3, value.Value, 1e-9);
        Assert.IsTrue(ui.PerformAccessibilityAction(level(), SetTo(9)));
        writes = 0;
        Assert.IsFalse(ui.PerformAccessibilityAction(level(), Step(true)), "a step that cannot move reports failure");
        Assert.IsFalse(ui.PerformAccessibilityAction(level(), SetTo(8.5)), "a value that snaps back to the current one too");
        Assert.AreEqual(0, writes, "neither writes the value again");
        Assert.AreEqual(SemanticActions.Decrement, level().Actions & (SemanticActions.Increment | SemanticActions.Decrement));
        Assert.AreEqual(4, finished);

        Assert.IsTrue(ui.PerformAccessibilityAction(ui.FindAccessible(SemanticRole.Slider, "Balance"), Step(false)));
        Assert.AreEqual(-1, signed.Value, 1e-9, "a negative range steps -5, -3, -1, 1, 3, 5");
        Assert.AreEqual(-5, balance.Range.Minimum, "the public range still reports the slider's ends");
    }

    [TestMethod]
    public void EachRangeHandleReportsAndReachesOnlyItsOwnSideOfTheOther()
    {
        Signal<double> low = new(20), high = new(80);
        int finished = 0;
        MaterialRangeSliderNode range = MaterialUI.RangeSlider(() => low.Value, v => low.Value = v, () => high.Value,
            v => high.Value = v, 0, 100, 0, "From", "To").OnValueChangeFinished(() => finished++);
        using var ui = UITest.Mount(() => Column(range), new Size(320, 80));
        AccessibleElement from() => ui.FindAccessible(SemanticRole.Slider, "From");
        AccessibleElement to() => ui.FindAccessible(SemanticRole.Slider, "To");

        Assert.AreEqual((0d, 80d), (from().Minimum, from().Maximum), "the start handle reaches up to the end value");
        Assert.AreEqual((20d, 100d), (to().Minimum, to().Maximum), "the end handle reaches down to the start value");
        Assert.IsTrue(ui.PerformAccessibilityAction(from(), SetTo(94)));
        Assert.AreEqual(80, low.Value, 1e-9, "the start stops at the end value");
        Assert.IsFalse(ui.PerformAccessibilityAction(from(), Step(true)), "and cannot step past it");
        Assert.AreEqual((SemanticActions)0, from().Actions & SemanticActions.Increment);
        Assert.AreEqual((80d, 100d), (to().Minimum, to().Maximum), "the end handle follows the moved start");

        Assert.IsTrue(ui.PerformAccessibilityAction(to(), SetTo(90)));
        Assert.AreEqual(90, from().Maximum, 1e-9, "the start handle follows the moved end");
        Assert.IsTrue(ui.PerformAccessibilityAction(to(), SetTo(80)));
        Assert.IsTrue(ui.PerformAccessibilityAction(from(), Step(false)), "coincident handles still move apart downwards");
        Assert.IsTrue(ui.PerformAccessibilityAction(to(), Step(true)), "and upwards");
        Assert.AreEqual((79d, 81d), (low.Value, high.Value));
        Assert.AreEqual(5, finished);

        // A handle's key change ends on that key's release, not on a modifier's.
        Assert.IsTrue(ui.Focus(to().Node!));
        Key right = Key.FromNamed(NamedKey.ArrowRight), shift = Key.FromNamed(NamedKey.Shift);
        ui.Window.KeyDown(right); ui.Window.KeyDown(shift); ui.Window.KeyUp(shift); ui.RunUntilIdle();
        Assert.AreEqual(5, finished, "a modifier's release finishes nothing");
        ui.Window.KeyUp(right); ui.RunUntilIdle();
        Assert.AreEqual(6, finished);
    }

    [TestMethod]
    public void ValueChangeFinishedRunsOnceAtTheEndOfEachDragTapAndKeyPress()
    {
        Signal<double> value = new(0);
        var log = new List<string>();
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => { value.Value = v; log.Add("value"); }, 0, 10, 9, "Speed")
            .OnValueChangeFinished(() => log.Add("finished"));
        using var ui = UITest.Mount(() => Column(slider), new Size(240, 80));

        Rect bounds = UITest.BoundsOf(slider);
        Rect thumb = UITest.BoundsOf(slider.Thumb);
        Point start = new(thumb.X + thumb.Width / 2, thumb.Y + thumb.Height / 2);
        ui.Window.Move(start); ui.Window.Down(start); ui.RunUntilIdle();
        ui.Window.Move(new Point(start.X + 60, start.Y)); ui.RunUntilIdle();
        ui.Window.Move(new Point(start.X + 120, start.Y)); ui.RunUntilIdle();
        Assert.IsFalse(log.Contains("finished"), "nothing has finished while the drag goes on");
        ui.Window.Up(new Point(start.X + 120, start.Y)); ui.RunUntilIdle();
        Assert.AreEqual("finished", log[^1]);
        Assert.AreEqual(1, log.Count(e => e == "finished"), "a drag finishes once");

        log.Clear();
        Point tap = new(bounds.X + bounds.Width / 4, start.Y);
        ui.Window.Move(tap); ui.Window.Down(tap); ui.Window.Up(tap); ui.RunUntilIdle();
        CollectionAssert.AreEqual(new[] { "value", "finished" }, log, "a tap sets the value, then finishes");

        log.Clear();
        Assert.IsTrue(ui.Focus(slider));
        Key right = Key.FromNamed(NamedKey.ArrowRight);
        ui.Window.KeyDown(right); ui.Window.KeyDown(right, repeat: true); ui.Window.KeyDown(right, repeat: true);
        Assert.IsFalse(log.Contains("finished"), "a held key has not finished");
        ui.Window.KeyUp(right); ui.RunUntilIdle();
        CollectionAssert.AreEqual(new[] { "value", "value", "value", "finished" }, log, "a repeated key finishes once, on release");

        log.Clear();
        ui.Window.KeyDown(Key.FromNamed(NamedKey.Tab)); ui.Window.KeyUp(Key.FromNamed(NamedKey.Tab));
        Assert.IsFalse(log.Contains("finished"), "a key the slider does not take finishes nothing");

        // Source: Slider.kt, slideOnKeyEvents: only the KeyUp of a key the slider takes finishes.
        Assert.IsTrue(ui.Focus(slider));
        log.Clear();
        Key shift = Key.FromNamed(NamedKey.Shift);
        ui.Window.KeyDown(right); ui.Window.KeyDown(shift); ui.Window.KeyUp(shift); ui.RunUntilIdle();
        Assert.IsFalse(log.Contains("finished"), "releasing a modifier while the arrow is held finishes nothing");
        ui.Window.KeyUp(right); ui.RunUntilIdle();
        Assert.AreEqual(1, log.Count(e => e == "finished"), "the arrow's release finishes");
    }

    [TestMethod]
    public void CenteredSliderPaintsFromMidpointToThumbOnEitherSide()
    {
        Signal<double> value = new(0.75);
        MaterialSliderNode slider = MaterialUI.CenteredSlider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light), new Size(240, 80));
        Rect bounds = UITest.BoundsOf(slider);
        float middle = TrackMiddle(bounds);
        float centerX = bounds.X + (bounds.Width / 2);
        float thumbX = UITest.CenterOf(slider.Thumb).X;
        Image shot = ui.Capture();
        Assert.IsTrue(thumbX > centerX);
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active)), shot[(int)centerX + 20, (int)middle], "positive side is active");
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Inactive)), shot[(int)centerX - 20, (int)middle], "opposite side is inactive");

        value.Value = -0.75;
        ui.RunAnimations(); ui.RunUntilIdle();
        shot = ui.Capture();
        thumbX = UITest.CenterOf(slider.Thumb).X;
        Assert.IsTrue(thumbX < centerX);
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active)), shot[(int)centerX - 20, (int)middle], "negative side is active");
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Inactive)), shot[(int)centerX + 20, (int)middle], "opposite side is inactive");
    }

    [TestMethod]
    public void CenteredDiscreteRtlUsesPhysicalMidpointAndHasNoZeroLengthActiveSegment()
    {
        Signal<double> value = new(0.5);
        MaterialSliderNode slider = MaterialUI.CenteredSlider(() => value.Value, v => value.Value = v, minimum: 0, maximum: 1, steps: 3);
        using var ui = UITest.Mount(() => Column(slider).Direction(LayoutDirection.RightToLeft).Theme(MaterialTheme.Light), new Size(240, 80));
        Rect bounds = UITest.BoundsOf(slider);
        float middle = TrackMiddle(bounds);
        float physicalMiddle = bounds.X + (bounds.Width / 2);
        Image shot = ui.Capture();
        Assert.AreEqual(physicalMiddle, UITest.CenterOf(slider.Thumb).X, 1.1f);
        // Scan the horizontal track through its center; omit the thumb gap and the center tick itself.
        Pixel active = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active));
        Pixel inactive = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Inactive));
        AssertSameColour(inactive, shot[(int)physicalMiddle - 20, (int)middle], "left exposed midpoint neighborhood is inactive");
        AssertSameColour(inactive, shot[(int)physicalMiddle + 20, (int)middle], "right exposed midpoint neighborhood is inactive");
        for (int x = (int)physicalMiddle - 36; x <= (int)physicalMiddle + 36; x++)
        {
            if (Math.Abs(x - physicalMiddle) <= 11 || Math.Abs(x - physicalMiddle) <= 3) continue;
            Assert.IsTrue(Pixel.Distance(active, shot[x, (int)middle]) > 3, $"no false active segment near midpoint x={x}");
        }

        value.Value = 0.75;
        ui.RunAnimations(); ui.RunUntilIdle();
        shot = ui.Capture();
        float thumbX = UITest.CenterOf(slider.Thumb).X;
        Assert.IsLessThan(physicalMiddle, thumbX, "RTL maps positive value to the physical left");
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active)), shot[(int)physicalMiddle - 25, (int)middle], "RTL positive interval is active");
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Inactive)), shot[(int)physicalMiddle + 25, (int)middle], "RTL opposite interval is inactive");
    }

    [TestMethod]
    public void CenteredSliderReusesDragKeyboardAndReducedMotionPaths()
    {
        AppTheme.ReducesMotion = true;
        try
        {
            Signal<double> value = new(0.5);
            MaterialSliderNode slider = MaterialUI.CenteredSlider(() => value.Value, v => value.Value = v, minimum: 0, maximum: 1);
            using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light), new Size(240, 80));
            Assert.IsTrue(ui.Focus(slider));
            ui.Press(Key.FromNamed(NamedKey.ArrowRight));
            Assert.AreEqual(0.51, value.Value, 0.001, "keyboard adjustment uses the shared range behavior");
            Point thumb = UITest.CenterOf(slider.Thumb);
            Point moved = new(thumb.X + 20, thumb.Y);
            ui.Window.Move(thumb); ui.Window.Down(thumb); ui.RunUntilIdle();
            ui.Window.Move(moved); ui.RunUntilIdle(); ui.Window.Up(moved); ui.RunUntilIdle();
            Assert.IsGreaterThan(0.51, value.Value, "drag uses the shared pointer behavior");

            Rect bounds = UITest.BoundsOf(slider);
            float target = bounds.X + MaterialSliderMetrics.HandleWidth / 2 + (0.8f * (bounds.Width - MaterialSliderMetrics.HandleWidth));
            Point click = new(target, bounds.Y + bounds.Height - 3);
            ui.Window.Move(click); ui.Window.Down(click); ui.Window.Up(click); ui.RunUntilIdle();
            Assert.AreEqual(0.8, value.Value, 0.01, "reduced motion uses the existing click behavior without a value animation");
        }
        finally { AppTheme.ReducesMotion = null; }
    }

    [TestMethod]
    public void DynamicValuesAndRightToLeftLayoutKeepTheHandleInSync()
    {
        Signal<double> value = new(0.25);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Direction(LayoutDirection.RightToLeft), new Size(240, 80));
        float before = UITest.BoundsOf(slider.Thumb).X;
        value.Value = 0.75;
        ui.RunAnimations();
        float after = UITest.BoundsOf(slider.Thumb).X;
        Assert.IsTrue(after < before, $"value={slider.Range.Value}, before={before}, after={after}");
    }

    [TestMethod]
    public void SingleSliderRtlDragMovesTheValueWithThePhysicalPointer()
    {
        Signal<double> value = new(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Direction(LayoutDirection.RightToLeft), new Size(240, 80));
        Point thumb = UITest.CenterOf(slider.Thumb);
        Point right = new(thumb.X + 24, thumb.Y);
        ui.Window.Move(thumb); ui.Window.Down(thumb); ui.RunUntilIdle();
        ui.Window.Move(right); ui.RunUntilIdle(); ui.Window.Up(right); ui.RunUntilIdle();
        Assert.IsTrue(value.Value < 0.5, $"rightward physical drag should reduce RTL value; actual={value.Value}");

        Point movedThumb = UITest.CenterOf(slider.Thumb);
        Point left = new(movedThumb.X - 24, movedThumb.Y);
        ui.Window.Move(movedThumb); ui.Window.Down(movedThumb); ui.RunUntilIdle();
        ui.Window.Move(left); ui.RunUntilIdle(); ui.Window.Up(left); ui.RunUntilIdle();
        Assert.IsTrue(value.Value > 0.49, $"leftward physical drag should increase RTL value; actual={value.Value}");
    }

    [TestMethod]
    public void SteadyPressedSliderFramesAllocateNothing()
    {
        Signal<double> value = new(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider), new Size(240, 80));
        Point point = UITest.CenterOf(slider.Thumb);
        ui.Window.Move(point); ui.Window.Down(point); ui.RunUntilIdle();

        Allocations.AssertNone(10, _ => ui.Window.Frame(TimeSpan.FromMilliseconds(16)), "steady frames while the slider is pressed");
    }

    [TestMethod]
    public void TrackBreaksOffEightPixelsEitherSideOfTheHandleAndShowsTheSurfaceThroughTheGap()
    {
        Signal<double> value = new(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light), new Size(240, 80));
        Image shot = ui.Capture();
        Rect bounds = UITest.BoundsOf(slider);
        Rect thumb = UITest.BoundsOf(slider.Thumb);
        float middle = TrackMiddle(bounds);
        float centre = thumb.X + (thumb.Width / 2);
        Pixel surface = shot[(int)bounds.X + 1, (int)bounds.Y + 1];

        AssertSameColour(surface, shot[(int)centre - 5, (int)middle], "the gap before the handle shows the surface");
        AssertSameColour(surface, shot[(int)centre + 5, (int)middle], "the gap after the handle shows the surface");
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active)), shot[(int)centre - 11, (int)middle],
            "the active track ends at the gap");
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Inactive)), shot[(int)centre + 11, (int)middle],
            "the inactive track starts at the gap");
    }

    [TestMethod]
    public void TrackKeepsTheFullCornerAtItsOwnEndsAndTheInsideCornerTowardsTheHandle()
    {
        Signal<double> value = new(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light), new Size(240, 80));
        Image shot = ui.Capture();
        Rect bounds = UITest.BoundsOf(slider);
        float top = TrackTop(bounds);
        float left = bounds.X + (MaterialSliderMetrics.HandleWidth / 2);
        float right = bounds.Right - (MaterialSliderMetrics.HandleWidth / 2);
        float gap = (MaterialSliderMetrics.HandleWidth / 2) + MaterialSliderMetrics.ThumbTrackGap;
        float activeEnd = UITest.CenterOf(slider.Thumb).X - gap;

        Pixel surface = shot[(int)bounds.X + 1, (int)bounds.Y + 1];
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active)), shot[(int)activeEnd - 4, (int)top + 2],
            "the end facing the handle keeps the 2 dp inside corner");
        AssertSameColour(surface, shot[(int)left + 1, (int)top + 1], "the track's own start is round");
        AssertSameColour(surface, shot[(int)right - 1, (int)top + 1], "the track's own end is round");
    }

    [TestMethod]
    public void DiscreteSliderPlacesTicksAndItsHandleOnTheInsetGridAndKeepsTheStopMarkOffTheEnd()
    {
        Signal<double> value = new(0.25);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, steps: 3);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light), new Size(240, 80));
        Image shot = ui.Capture();
        Rect bounds = UITest.BoundsOf(slider);
        float middle = TrackMiddle(bounds);
        float inset = MaterialSliderMetrics.For(MaterialSliderSize.XSmall).TrackCorner;
        float left = bounds.X + (MaterialSliderMetrics.HandleWidth / 2);
        float right = bounds.Right - (MaterialSliderMetrics.HandleWidth / 2);
        float travel = (right - left) - (2 * inset);

        Assert.AreEqual(left + inset + (0.25f * travel), UITest.CenterOf(slider.Thumb).X, 0.01f,
            "a discrete handle sits on the grid inset by the track's corner");

        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active));
        Pixel secondary = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Inactive));
        AssertSameColour(secondary, shot[(int)(left + inset), (int)middle],
            "the first stop of a discrete slider is drawn in the role Compose gives a stop on the active track");
        AssertSameColour(primary, shot[(int)(left + inset + (0.5f * travel)), (int)middle],
            "a stop past the handle takes the role Compose gives a stop on the inactive track");
        AssertSameColour(primary, shot[(int)(right - inset), (int)middle], "the stop mark sits one corner inside the end");
        AssertSameColour(secondary, shot[(int)right - 2, (int)middle], "the track's own end carries no stop mark");
    }

    [TestMethod]
    public void VerticalSliderGrowsDownwardsByDefaultAndUpwardsWhenInverted()
    {
        Signal<double> down = new(0.25);
        Signal<double> up = new(0.25);
        MaterialSliderNode topToBottom = MaterialUI.VerticalSlider(() => down.Value, v => down.Value = v, name: "Level");
        MaterialSliderNode bottomToTop = MaterialUI.VerticalSlider(() => up.Value, v => up.Value = v, 0, 1, 0, "Inverted level", topToBottom: false);
        using var ui = UITest.Mount(() => Row(topToBottom, bottomToTop).Gap(24).Theme(MaterialTheme.Light), new Size(160, 200));

        Assert.AreEqual(
            MathF.Max(MaterialSliderMetrics.For(MaterialSliderSize.XSmall).HandleLength, MaterialSliderMetrics.MinimumTarget),
            UITest.BoundsOf(topToBottom).Width, 0.01f, "a vertical slider is at least the minimum target across");
        Assert.AreEqual(Orientation.Vertical, topToBottom.Range.Orientation);
        Rect bounds = UITest.BoundsOf(topToBottom);
        float near = UITest.CenterOf(topToBottom.Thumb).Y;
        Assert.AreEqual(bounds.Y + (MaterialSliderMetrics.HandleWidth / 2) + (0.25f * (bounds.Height - MaterialSliderMetrics.HandleWidth)), near, 0.01f);
        float invertedNear = UITest.CenterOf(bottomToTop.Thumb).Y;
        Assert.IsGreaterThan(near, invertedNear, "the inverted slider puts the same value at the other end");

        down.Value = 0.75;
        up.Value = 0.75;
        ui.RunAnimations();
        Assert.IsGreaterThan(near, UITest.CenterOf(topToBottom.Thumb).Y, "a larger value sits lower by default");
        Assert.IsLessThan(invertedNear, UITest.CenterOf(bottomToTop.Thumb).Y, "and higher when inverted");
    }

    [TestMethod]
    public void VerticalSliderStepsAndDragsAlongItsOwnAxis()
    {
        Signal<double> value = new(0.5);
        MaterialSliderNode slider = MaterialUI.VerticalSlider(() => value.Value, v => value.Value = v, name: "Level");
        using var ui = UITest.Mount(() => Row(slider), new Size(120, 200));
        Assert.IsTrue(ui.Focus(slider));

        ui.Press(Key.FromNamed(NamedKey.ArrowDown));
        Assert.AreEqual(0.51, value.Value, 0.001, "the down arrow raises the value of a top-to-bottom slider");
        ui.Press(Key.FromNamed(NamedKey.ArrowUp));
        Assert.AreEqual(0.5, value.Value, 0.001);
        ui.Press(Key.FromNamed(NamedKey.End));
        Assert.AreEqual(1, value.Value, 0.001, "End reaches the maximum, which is at the bottom");

        value.Value = 0.5;
        ui.RunAnimations();
        Point thumb = UITest.CenterOf(slider.Thumb);
        Point below = new(thumb.X, thumb.Y + 30);
        ui.Window.Move(thumb); ui.Window.Down(thumb); ui.RunUntilIdle();
        ui.Window.Move(below); ui.RunUntilIdle(); ui.Window.Up(below); ui.RunUntilIdle();
        Assert.IsGreaterThan(0.5, value.Value, $"dragging down raises a top-to-bottom value; actual={value.Value}");
    }

    [TestMethod]
    public void RangeSliderBreaksOffTheGapBesideBothThumbsAndRoundsOnlyItsOuterEnds()
    {
        Signal<double> start = new(0.25), end = new(0.75);
        MaterialRangeSliderNode slider = MaterialUI.RangeSlider(() => start.Value, v => start.Value = v,
            () => end.Value, v => end.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light), new Size(240, 80));
        Image shot = ui.Capture();
        Rect bounds = UITest.BoundsOf(slider);
        float middle = TrackMiddle(bounds);
        float left = bounds.X + (MaterialSliderMetrics.HandleWidth / 2);
        float right = bounds.Right - (MaterialSliderMetrics.HandleWidth / 2);
        float lowCentre = UITest.CenterOf(slider.StartThumb).X;
        float highCentre = UITest.CenterOf(slider.EndThumb).X;

        Pixel surface = shot[(int)bounds.X + 1, (int)bounds.Y + 1];
        Pixel primary = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active));
        Pixel secondary = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Inactive));
        AssertSameColour(surface, shot[(int)lowCentre - 5, (int)middle], "the gap before the start thumb shows the surface");
        AssertSameColour(surface, shot[(int)lowCentre + 5, (int)middle], "the gap after the start thumb shows the surface");
        AssertSameColour(secondary, shot[(int)lowCentre - 11, (int)middle], "the inactive track starts at the gap");
        AssertSameColour(primary, shot[(int)lowCentre + 11, (int)middle], "the active track starts at the gap");
        AssertSameColour(primary, shot[(int)highCentre - 11, (int)middle], "the active track ends at the gap");
        AssertSameColour(secondary, shot[(int)highCentre + 11, (int)middle], "the inactive track resumes after the gap");
        AssertSameColour(surface, shot[(int)left + 1, (int)TrackTop(bounds) + 1], "the range's own start is round");
        AssertSameColour(surface, shot[(int)right - 1, (int)TrackTop(bounds) + 1], "the range's own end is round");
    }

    [TestMethod]
    public void RightToLeftMirrorsTheTrackSegmentsAroundTheHandle()
    {
        Signal<double> value = new(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Direction(LayoutDirection.RightToLeft).Theme(MaterialTheme.Light), new Size(240, 80));
        Image shot = ui.Capture();
        Rect bounds = UITest.BoundsOf(slider);
        float middle = TrackMiddle(bounds);
        float centre = UITest.CenterOf(slider.Thumb).X;

        Pixel surface = shot[(int)bounds.X + 1, (int)bounds.Y + 1];
        AssertSameColour(surface, shot[(int)centre - 5, (int)middle], "the gap on the low side shows the surface");
        AssertSameColour(surface, shot[(int)centre + 5, (int)middle], "the gap on the high side shows the surface");
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active)), shot[(int)centre + 11, (int)middle],
            "in right-to-left the active track grows leftwards, so it lies right of the handle");
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Inactive)), shot[(int)centre - 11, (int)middle],
            "and the inactive track lies left of it");
    }

    [TestMethod]
    public void TrackFollowsTheHandleWhenTheValueChangesAndWhileItIsDragged()
    {
        Signal<double> value = new(0.25);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light), new Size(240, 80));
        AssertSingleTrackFollowsHandle(ui, slider, "as mounted");

        value.Value = 0.75;
        ui.RunUntilIdle();
        ui.RunAnimations();
        ui.RunUntilIdle();
        AssertSingleTrackFollowsHandle(ui, slider, "after a programmatic change");

        Point thumb = UITest.CenterOf(slider.Thumb);
        Point left = new(thumb.X - 60, thumb.Y);
        ui.Window.Move(thumb); ui.Window.Down(thumb); ui.RunUntilIdle();
        ui.Window.Move(left); ui.RunUntilIdle();
        AssertSingleTrackFollowsHandle(ui, slider, "while the handle is dragged");
        ui.Window.Up(left); ui.RunUntilIdle();
        AssertSingleTrackFollowsHandle(ui, slider, "after the drag");
    }

    [TestMethod]
    public void RangeTrackFollowsBothHandlesWhenAValueChanges()
    {
        Signal<double> start = new(0.25), end = new(0.75);
        MaterialRangeSliderNode slider = MaterialUI.RangeSlider(() => start.Value, v => start.Value = v,
            () => end.Value, v => end.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light), new Size(240, 80));
        AssertRangeTrackFollowsHandles(ui, slider, "as mounted");

        start.Value = 0.5;
        ui.RunUntilIdle();
        ui.RunAnimations();
        ui.RunUntilIdle();
        AssertRangeTrackFollowsHandles(ui, slider, "after the start value changed");

        end.Value = 0.9;
        ui.RunUntilIdle();
        ui.RunAnimations();
        ui.RunUntilIdle();
        AssertRangeTrackFollowsHandles(ui, slider, "after the end value changed");
    }

    private static void AssertSingleTrackFollowsHandle(UITest ui, MaterialSliderNode slider, string stage)
    {
        Image shot = ui.Capture();
        float middle = TrackMiddle(UITest.BoundsOf(slider));
        float centre = UITest.CenterOf(slider.Thumb).X;
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active)), shot[(int)centre - 11, (int)middle],
            $"{stage}: the active track reaches the gap beside the handle");
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Inactive)), shot[(int)centre + 11, (int)middle],
            $"{stage}: the inactive track starts past the gap beside the handle");
    }

    private static void AssertRangeTrackFollowsHandles(UITest ui, MaterialRangeSliderNode slider, string stage)
    {
        Image shot = ui.Capture();
        float middle = TrackMiddle(UITest.BoundsOf(slider));
        float low = UITest.CenterOf(slider.StartThumb).X;
        float high = UITest.CenterOf(slider.EndThumb).X;
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active)), shot[(int)low + 11, (int)middle],
            $"{stage}: the active track covers the gap above the start thumb");
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active)), shot[(int)high - 11, (int)middle],
            $"{stage}: the active track reaches the gap below the end thumb");
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Inactive)), shot[(int)low - 11, (int)middle],
            $"{stage}: the inactive track ends before the start thumb");
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Inactive)), shot[(int)high + 11, (int)middle],
            $"{stage}: the inactive track resumes after the end thumb");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void APageCanPanAcrossASliderWithoutSettingAValue(bool range)
    {
        // Source: Slider.kt, SliderImpl uses the slider's orientation. A vertical motion in
        // rangeSliderPressDragModifier cancels the press before it captures a thumb.
        var writes = new List<double>();
        Node slider = range
            ? MaterialUI.RangeSlider(() => .2, writes.Add, () => .9, writes.Add)
            : MaterialUI.Slider(() => .2, writes.Add).ValueLabel(() => "20%");
        var page = ScrollView(Column(Stack().Height(90), slider, Stack().Height(600)).AlignItems(Align.Stretch));
        using var ui = UITest.Mount(() => page, new Size(204, 240));
        float y = UITest.CenterOf(slider).Y;
        ui.Window.TouchDown(new Point(62, y));
        ui.Window.TouchMove(new Point(65, y - 60));
        ui.Window.TouchUp(new Point(65, y - 60));
        ui.RunUntilIdle();
        Assert.IsGreaterThan(0f, page.ScrollOffset.Y, "the page took the pan");
        Assert.AreEqual(0, writes.Count);
        Assert.AreEqual(0, ui.Window.Popups.Count);

        page.ScrollTo(0, 0);
        ui.RunUntilIdle();
        ui.Window.TouchDown(new Point(62, y));
        ui.Window.TouchMove(new Point(65, y + 1));
        Assert.AreEqual(0, writes.Count, "small jitters are still a press");
        ui.Window.TouchMove(new Point(92, y + 1));
        Assert.AreEqual(1, writes.Count, "the first movement publishes only its destination");
        // Source: Draggable.kt sends the motion past the threshold. In Slider.kt the range
        // variant includes the whole initial displacement (totalDragOffset).
        Assert.AreEqual(range ? .45 : .41, writes[0], .001);
        ui.Window.TouchUp(new Point(92, y + 1));
        Assert.AreEqual(1, writes.Count, "release does not also tap the press location");
        ui.Window.TouchDown(new Point(32, y));
        ui.Window.TouchUp(new Point(34, y + 1));
        Assert.AreEqual(.15, writes[1], .001, "a tap uses the press location");
    }

    [TestMethod]
    public void AVerticalSliderLeavesHorizontalPenMovementToItsScroller()
    {
        var writes = new List<double>();
        var slider = MaterialUI.VerticalSlider(() => .2, writes.Add).Height(204);
        var page = ScrollView(Row(Stack().Width(90), slider, Stack().Width(600)), ScrollAxes.Horizontal);
        using var ui = UITest.Mount(() => page, new Size(240, 204));
        float x = UITest.CenterOf(slider).X;
        void Pen(PointerEventKind kind, float dx, float y) =>
            ui.Window.Pointer(new PointerEvent(kind, new Point(x + dx, y),
                kind == PointerEventKind.Move ? PointerButton.None : PointerButton.Primary)
                { PointerType = PointerType.Pen, PointerId = 2 });

        Pen(PointerEventKind.Down, 0, 62);
        Pen(PointerEventKind.Move, -55, 63);
        Pen(PointerEventKind.Up, -55, 63);
        ui.RunUntilIdle();
        Assert.IsGreaterThan(0f, page.ScrollOffset.X, "the scroller took the pen's sideways movement");
        Assert.AreEqual(0, writes.Count);
        x = UITest.CenterOf(slider).X;
        Pen(PointerEventKind.Down, 0, 62);
        Pen(PointerEventKind.Move, 1, 122);
        Assert.AreEqual(1, writes.Count);
        Assert.AreEqual(.56, writes[0], .001, "52 pixels past the pen threshold");
        Pen(PointerEventKind.Cancel, 1, 122);
        Assert.AreEqual(1, writes.Count, "a cancellation cannot add a tap");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ACancelledPressDoesNotTapTheTrack(bool range)
    {
        var writes = new List<double>();
        Node slider = range
            ? MaterialUI.RangeSlider(() => .2, writes.Add, () => .8, writes.Add)
            : MaterialUI.Slider(() => .2, writes.Add).ValueLabel(() => "20%");
        using var ui = UITest.Mount(() => Column(slider), new Size(204, 120));
        Point at = UITest.CenterOf(slider);
        ui.Window.Down(at);
        ui.Window.Pointer(new PointerEvent(PointerEventKind.Cancel, at, PointerButton.Primary));
        ui.RunUntilIdle();
        Assert.AreEqual(0, writes.Count);
        Assert.AreEqual(0, ui.Window.Popups.Count);
    }

    [TestMethod]
    [DataRow(LayoutDirection.LeftToRight)]
    [DataRow(LayoutDirection.RightToLeft)]
    public void TouchDirectionPicksBetweenTwoNearbyHandlesWithinFingerSlop(LayoutDirection direction)
    {
        // Source: Slider.kt, rangeSliderPressDragModifier, shouldUpdateCapturedThumb.
        var low = new Signal<double>(.48);
        var high = new Signal<double>(.52);
        int writes = 0;
        var slider = MaterialUI.RangeSlider(() => low.Value, v => { low.Value = v; writes++; },
            () => high.Value, v => { high.Value = v; writes++; });
        using var ui = UITest.Mount(() => Column(slider).Direction(direction), new Size(204, 150));

        float sign = slider.IsRightToLeft ? -1 : 1;
        Point mid = UITest.CenterOf(slider);
        ui.Window.TouchDown(new Point(mid.X + sign, mid.Y));
        ui.Window.TouchMove(new Point(mid.X - (40 * sign), mid.Y));
        Assert.AreEqual(.3, low.Value, .001, "the drag moves away from the nearer end handle");
        Assert.AreEqual(.52, high.Value, .001);
        Assert.AreEqual(1, writes, "the press itself does not publish a spurious value");
        ui.Window.TouchUp(new Point(mid.X - (40 * sign), mid.Y));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void SteppingAcrossTheSameTickPublishesOnlyActualChanges(bool range)
    {
        // Source: Slider.kt, SliderState.dispatchRawDeltaInternal and RangeSliderState.onDrag.
        var value = new Signal<double>(.25);
        var writes = new List<double>();
        void Set(double v) { writes.Add(v); value.Value = v; }
        Node slider = range
            ? MaterialUI.RangeSlider(() => value.Value, Set, () => 1, writes.Add, steps: 3)
            : MaterialUI.Slider(() => value.Value, Set, steps: 3);
        using var ui = UITest.Mount(() => Column(slider), new Size(204, 100));
        float y = UITest.CenterOf(slider).Y;
        ui.Window.Click(new Point(52, y));
        ui.Window.Down(new Point(52, y));
        ui.Window.Move(new Point(54, y));
        ui.Window.Move(new Point(85, y));
        ui.Window.Move(new Point(91, y));
        ui.Window.Move(new Point(101, y));
        ui.Window.Up(new Point(101, y));
        CollectionAssert.AreEqual(new[] { .5 }, writes);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ReleasingAMousePressAcrossTheTrackOutsideTheSliderDoesNotTap(bool range)
    {
        // Source: TapGestureDetector.kt, waitForUpOrCancellation cancels a tap outside
        // the bounds. Slider.kt cancels the range press on a vertical movement.
        var writes = new List<double>();
        Node slider = range
            ? MaterialUI.RangeSlider(() => .2, writes.Add, () => .8, writes.Add)
            : MaterialUI.Slider(() => .2, writes.Add);
        using var ui = UITest.Mount(() => Column(slider), new Size(204, 150));
        Point start = UITest.CenterOf(slider);
        Point outside = new(start.X, start.Y + 80);
        ui.Window.Down(start);
        ui.Window.Move(outside);
        ui.Window.Up(outside);
        Assert.AreEqual(0, writes.Count);
    }

    [TestMethod]
    public void ADragFollowsThePointerFromWhereItWasPressed()
    {
        Signal<double> value = new(0.9);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light).Padding(40), new Size(300, 120));
        Rect bounds = UITest.BoundsOf(slider);
        float travel = bounds.Width - MaterialSliderMetrics.HandleWidth;
        float pressX = bounds.X + (MaterialSliderMetrics.HandleWidth / 2) + (0.2f * travel);
        Point press = new(pressX, bounds.Y + (bounds.Height / 2));

        ui.Window.Move(press); ui.Window.Down(press); ui.RunUntilIdle();
        Assert.AreEqual(0.9, value.Value, 0.01, "a press alone changes nothing");

        ui.Window.Move(new(press.X + 10, press.Y)); ui.RunUntilIdle();
        Assert.AreEqual(0.2 + (10 / travel), value.Value, 0.01, "the drag starts at the press and follows the pointer");

        ui.Window.Move(new(press.X + 40, press.Y)); ui.RunUntilIdle();
        Assert.AreEqual(0.2 + (40 / travel), value.Value, 0.01, "and keeps following it");
        ui.RunAnimations();
        Assert.AreEqual(bounds.X + (MaterialSliderMetrics.HandleWidth / 2) + ((0.2f + (40 / travel)) * travel),
            UITest.CenterOf(slider.Thumb).X, 0.5f, "the handle sits under the pointer");
        ui.Window.Up(new(press.X + 40, press.Y)); ui.RunUntilIdle();

        float released = UITest.CenterOf(slider.Thumb).X;
        value.Value = 0.9;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(64));
        float moving = UITest.CenterOf(slider.Thumb).X;
        Assert.IsTrue(moving > released && moving < bounds.X + 0.9f * travel,
            $"a state update after release should glide from {released}, but was at {moving}");
    }

    [TestMethod]
    public void AClickCommitsTheValueBeforeTheHandleAndTrackGlideToIt()
    {
        Signal<double> value = new(0.2);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light).Padding(40), new Size(300, 120));
        ui.RunUntilIdle();
        ui.Window.TestRenderer!.KeepsPresentedFrame = true;
        Rect bounds = UITest.BoundsOf(slider);
        float travel = bounds.Width - MaterialSliderMetrics.HandleWidth;
        float clickX = bounds.X + (MaterialSliderMetrics.HandleWidth / 2) + (0.8f * travel);
        int row = (int)TrackMiddle(bounds);
        float initial = UITest.CenterOf(slider.Thumb).X;

        Point click = new(clickX, bounds.Y + bounds.Height - 4);
        ui.Window.Move(click); ui.Window.Down(click); ui.Window.Up(click);
        Assert.AreEqual(0.8, value.Value, 0.01, "a click takes the value at once");

        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Frame(TimeSpan.FromMilliseconds(48));
        float moving = PaintedHandleX(ui, row, bounds);
        Assert.IsTrue(moving > initial + 2 && moving < clickX - 2,
            $"the handle should be moving towards {clickX}, but was at {moving}");
        Assert.AreEqual(moving, UITest.CenterOf(slider.Thumb).X, 1f);
        AssertSingleTrackFollowsHandle(ui, slider, "during the click animation");

        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(clickX, PaintedHandleX(ui, row, bounds), 1f, "the handle settles where the click landed");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void AClickThatMovesTheMouseAPixelGlidesTheHandleAsATapDoes(bool range)
    {
        Signal<double> value = new(0.2);
        MaterialSliderNode? single = range ? null : MaterialUI.Slider(() => value.Value, v => value.Value = v);
        MaterialRangeSliderNode? both = range
            ? MaterialUI.RangeSlider(() => value.Value, v => value.Value = v, () => 1, static _ => { }) : null;
        Node slider = single ?? (Node)both!;
        Node thumb = single?.Thumb ?? both!.StartThumb;
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light), new Size(304, 80));
        ui.RunUntilIdle();
        Point from = UITest.CenterOf(thumb);
        Point press = new(from.X + 60, from.Y);
        Point release = new(press.X + 1, press.Y);

        ui.Window.Move(press); ui.Window.Down(press); ui.Window.Move(release); ui.Window.Up(release);
        Assert.AreEqual(0.2 + (61 / 300.0), value.Value, 0.005, "the value is the pointer's at once");
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Frame(TimeSpan.FromMilliseconds(48));
        float moving = UITest.CenterOf(thumb).X;
        Assert.IsTrue(moving > from.X + 2 && moving < release.X - 2,
            $"the handle should be moving from {from.X} to {release.X}, but was at {moving}");

        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(release.X, UITest.CenterOf(thumb).X, 1f);
    }

    [TestMethod]
    public void AHandleGlidingToADragKeepsUpWithThePointer()
    {
        Signal<double> value = new(0);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light), new Size(304, 80));
        Point from = UITest.CenterOf(slider.Thumb);
        Point press = new(from.X + 100, from.Y);
        ui.Window.Move(press); ui.Window.Down(press); ui.Window.Move(new(press.X + 1, press.Y));
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Frame(TimeSpan.FromMilliseconds(48));
        float gliding = UITest.CenterOf(slider.Thumb).X;
        Assert.IsTrue(gliding < press.X - 2);

        ui.Window.Move(new(press.X + 41, press.Y));
        ui.RunUntilIdle();
        Assert.AreEqual(gliding + 40, UITest.CenterOf(slider.Thumb).X, 1f, "the handle moves as far as the pointer does");
        ui.RunAnimations();
        Assert.AreEqual(press.X + 41, UITest.CenterOf(slider.Thumb).X, 1f, "and closes the distance that was left");
        ui.Window.Move(new(press.X + 80, press.Y));
        ui.RunUntilIdle();
        Assert.AreEqual(press.X + 80, UITest.CenterOf(slider.Thumb).X, 1f, "then it is under the pointer");
        ui.Window.Up(new(press.X + 80, press.Y));
    }

    [TestMethod]
    public void ASecondTapAndAStateChangeRetargetTheMovingThumb()
    {
        Signal<double> value = new(0);
        var slider = MaterialUI.VerticalSlider(() => value.Value, v => value.Value = v, steps: 3, topToBottom: false);
        using var ui = UITest.Mount(() => Row(slider), new Size(80, 304));
        Point bottom = UITest.CenterOf(slider.Thumb);
        ui.Window.Click(new Point(bottom.X, 2));
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Frame(TimeSpan.FromMilliseconds(48));
        float moving = UITest.CenterOf(slider.Thumb).Y;
        Assert.IsTrue(moving > 2 && moving < bottom.Y);

        ui.Window.Click(bottom);
        Assert.AreEqual(0, value.Value);
        ui.RunUntilIdle();
        Assert.AreEqual(moving, UITest.CenterOf(slider.Thumb).Y, 1f, "retarget from the displayed position");
        value.Value = 0.5;
        ui.RunUntilIdle();
        Assert.AreEqual(moving, UITest.CenterOf(slider.Thumb).Y, 1f, "a state change also starts at the displayed position");
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(UITest.CenterOf(slider).Y, UITest.CenterOf(slider.Thumb).Y, 1f);
    }

    [TestMethod]
    public void AReducedMotionClickPutsTheHandleAtTheTargetOnTheFirstFrame()
    {
        AppTheme.ReducesMotion = true;
        try
        {
            Signal<double> value = new(0.2);
            MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
            using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light).Padding(40), new Size(300, 120));
            ui.RunUntilIdle();
            Rect bounds = UITest.BoundsOf(slider);
            float travel = bounds.Width - MaterialSliderMetrics.HandleWidth;
            float clickX = bounds.X + (MaterialSliderMetrics.HandleWidth / 2) + (0.8f * travel);

            Point click = new(clickX, bounds.Y + bounds.Height - 4);
            ui.Window.Move(click); ui.Window.Down(click); ui.Window.Up(click);
            ui.Window.Frame(TimeSpan.FromMilliseconds(16));
            Assert.AreEqual(0.8, value.Value, 0.01);
            Assert.AreEqual(clickX, PaintHandle(ui, bounds), 1f, "reduced motion draws the handle where the click landed");
            value.Value = 0.5;
            ui.RunUntilIdle();
            Assert.AreEqual(UITest.CenterOf(slider).X, PaintHandle(ui, bounds), 1f);
        }
        finally
        {
            AppTheme.ReducesMotion = null;
        }
    }

    [TestMethod]
    public void ARangeTapMovesOnlyTheNearerHandleAndADragInterruptsIt()
    {
        Signal<double> start = new(0.1), end = new(0.9);
        var slider = MaterialUI.RangeSlider(() => start.Value, v => start.Value = v, () => end.Value, v => end.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light), new Size(304, 80));
        Point low = UITest.CenterOf(slider.StartThumb);
        Point high = UITest.CenterOf(slider.EndThumb);
        Point tap = new(182, high.Y);
        ui.Window.Click(tap);
        Assert.AreEqual(0.6, end.Value, 0.001);
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Frame(TimeSpan.FromMilliseconds(48));
        Point moving = UITest.CenterOf(slider.EndThumb);
        Assert.IsTrue(moving.X > tap.X && moving.X < high.X, $"expected an intermediate position, got {moving.X}");
        Assert.AreEqual(low, UITest.CenterOf(slider.StartThumb));
        AssertRangeTrackFollowsHandles(ui, slider, "during the click animation");

        Point drag = new(212, high.Y);
        ui.Window.Down(moving);
        ui.Window.Move(drag);
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(drag.X, UITest.CenterOf(slider.EndThumb).X, 1f);
        ui.Window.Up(drag);
        ui.RunAnimations();
        Assert.AreEqual(drag.X, UITest.CenterOf(slider.EndThumb).X, 1f);
    }

    [TestMethod]
    public void ARangePressAwayFromBothHandlesMovesTheNearerOneAndFollowsThePointer()
    {
        Signal<double> start = new(0.1), end = new(0.9);
        MaterialRangeSliderNode slider = MaterialUI.RangeSlider(() => start.Value, v => start.Value = v,
            () => end.Value, v => end.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light).Padding(40), new Size(300, 120));
        Rect bounds = UITest.BoundsOf(slider);
        float travel = bounds.Width - MaterialSliderMetrics.HandleWidth;
        float pressX = bounds.X + (MaterialSliderMetrics.HandleWidth / 2) + (0.4f * travel);
        Point press = new(pressX, bounds.Y + bounds.Height - 4);

        ui.Window.Move(press); ui.Window.Down(press); ui.RunUntilIdle();
        Assert.AreEqual(0.1, start.Value, 0.01, "a press alone changes nothing");
        Assert.AreEqual(0.9, end.Value, 0.001);

        ui.Window.Move(new(press.X + 40, press.Y)); ui.RunUntilIdle();
        Assert.AreEqual(0.4 + (40 / travel), start.Value, 0.01, "the nearer handle follows the pointer from the press");
        Assert.AreEqual(0.9, end.Value, 0.001);
        ui.Window.Up(new(press.X + 40, press.Y)); ui.RunUntilIdle();
    }

    [TestMethod]
    public void AClickOnADiscreteTrackSelectsTheStopUnderThePointer()
    {
        Signal<double> value = new(0);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, 0, 10, 4);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light).Padding(40), new Size(300, 120));
        Rect bounds = UITest.BoundsOf(slider);
        float travel = bounds.Width - MaterialSliderMetrics.HandleWidth;

        // Four interior stops over 0..10: 2, 4, 6 and 8, with 0 and 10 at the ends.
        foreach ((float fraction, int stop) in new[] { (0.2f, 2), (0.6f, 6), (0.8f, 8), (1f, 10), (0f, 0), (0.35f, 4) })
        {
            Point click = new(bounds.X + (MaterialSliderMetrics.HandleWidth / 2) + (fraction * travel), bounds.Y + (bounds.Height / 2));
            ui.Window.Move(click); ui.Window.Down(click); ui.RunUntilIdle();
            ui.Window.Up(click); ui.RunUntilIdle();
            Assert.AreEqual(stop, value.Value, 0.001, $"a click at {fraction:P0} selects {stop}");
        }
    }

    [TestMethod]
    public void TheHandleIsPaintedWithItsTrackAndNarrowsWhilePressed()
    {
        Signal<double> value = new(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light), new Size(240, 80));
        Pixel active = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active));
        int row = (int)TrackMiddle(UITest.BoundsOf(slider));
        int centre = (int)UITest.CenterOf(slider.Thumb).X;

        Assert.AreEqual(4f, RunLength(ui.Capture(), centre, row, active), 0.1f, "the handle is drawn four pixels wide at rest");

        Point thumb = UITest.CenterOf(slider.Thumb);
        ui.Window.Move(thumb); ui.Window.Down(thumb); ui.RunUntilIdle();
        Assert.AreEqual(2f, RunLength(ui.Capture(), centre, row, active), 0.1f, "a pressed handle narrows to two pixels");
        ui.Window.Up(thumb); ui.RunUntilIdle();
        Assert.AreEqual(4f, RunLength(ui.Capture(), centre, row, active), 0.1f, "and widens again on release");
    }

    [TestMethod]
    public void RangeHandlesFollowTheirOwnValuesInRightToLeftToo()
    {
        Signal<double> start = new(0.2), end = new(0.7);
        MaterialRangeSliderNode slider = MaterialUI.RangeSlider(() => start.Value, v => start.Value = v,
            () => end.Value, v => end.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Direction(LayoutDirection.RightToLeft).Theme(MaterialTheme.Light), new Size(240, 80));
        Pixel active = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active));
        int row = (int)TrackMiddle(UITest.BoundsOf(slider));
        int low = (int)UITest.CenterOf(slider.StartThumb).X;
        int high = (int)UITest.CenterOf(slider.EndThumb).X;

        Image shot = ui.Capture();
        Assert.AreEqual(4f, RunLength(shot, low, row, active), 0.1f, "the start handle is drawn where its value is");
        Assert.AreEqual(4f, RunLength(shot, high, row, active), 0.1f, "and so is the end handle");
        Assert.IsGreaterThan(high, low, "right-to-left puts the start value on the right");

        ui.Window.Move(UITest.CenterOf(slider.EndThumb));
        ui.Window.Down(UITest.CenterOf(slider.EndThumb)); ui.RunUntilIdle();
        shot = ui.Capture();
        Assert.AreEqual(2f, RunLength(shot, high, row, active), 0.1f, "the pressed end handle narrows");
        Assert.AreEqual(4f, RunLength(shot, low, row, active), 0.1f, "and the other one keeps its width");
        ui.Window.Up(UITest.CenterOf(slider.EndThumb)); ui.RunUntilIdle();
    }

    [TestMethod]
    public void SliderTokensUseMaterialRolesAndSystemColoursInHighContrast()
    {
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.Primary), MaterialTheme.Light.Get(MaterialSliderTokens.Active));
        Assert.AreEqual(MaterialTheme.Dark.Get(MaterialColors.Primary), MaterialTheme.Dark.Get(MaterialSliderTokens.Active));
        Assert.AreEqual(MaterialTheme.Light.Get(MaterialColors.SecondaryContainer), MaterialTheme.Light.Get(MaterialSliderTokens.Inactive));
        Assert.AreEqual(MaterialTheme.Dark.Get(MaterialColors.SecondaryContainer), MaterialTheme.Dark.Get(MaterialSliderTokens.Inactive));

        var system = new HighContrastColors(
            Color.Rgb(1, 2, 3), Color.Rgb(4, 5, 6), Color.Rgb(7, 8, 9), Color.Rgb(10, 11, 12),
            Color.Rgb(13, 14, 15), Color.Rgb(16, 17, 18), Color.Rgb(19, 20, 21), Color.Rgb(22, 23, 24));
        Theme highContrast = Theme.Create(ThemeVariant.HighContrast, highContrast: system);
        Assert.AreEqual(system.Highlight, highContrast.Get(MaterialSliderTokens.Active));
        Assert.AreEqual(system.ButtonFace, highContrast.Get(MaterialSliderTokens.Inactive));
        Assert.AreEqual(system.GrayText, highContrast.Get(MaterialSliderTokens.DisabledActive));
        Assert.AreEqual(system.GrayText, highContrast.Get(MaterialSliderTokens.DisabledHandle));
        Assert.AreEqual(system.GrayText, highContrast.Get(MaterialSliderTokens.DisabledInactive));
    }

    [TestMethod]
    public void RangeSliderKeepsThumbsOrderedLetsThemMeetAndExposesBothValues()
    {
        Signal<double> start = new(0.25), end = new(0.75);
        MaterialRangeSliderNode slider = MaterialUI.RangeSlider(() => start.Value, v => start.Value = v,
            () => end.Value, v => end.Value = v, 0, 1, 3);
        using var ui = UITest.Mount(() => Column(slider), new Size(240, 80));
        AccessibleElement a = ui.FindAccessible(SemanticRole.Slider, "Start");
        AccessibleElement b = ui.FindAccessible(SemanticRole.Slider, "End");
        Assert.AreEqual(0.25, a.Number, 0.001);
        Assert.AreEqual(0.75, b.Number, 0.001);

        // Slider.kt's RangeSliderState coerces the start value into trackRange.start..endValue: the handles may meet.
        Point startPoint = UITest.CenterOf(slider.StartThumb);
        Point beyondEnd = new(UITest.BoundsOf(slider).Right - 1, startPoint.Y);
        ui.Window.Move(startPoint); ui.Window.Down(startPoint); ui.RunUntilIdle();
        ui.Window.Move(beyondEnd); ui.RunUntilIdle();
        ui.Window.Up(beyondEnd); ui.RunUntilIdle();
        Assert.AreEqual(0.75, start.Value, 0.001, "a discrete start handle reaches the end handle's stop");
        Assert.AreEqual(0.75, end.Value, 0.001);

        start.Value = 0.5;
        ui.RunUntilIdle();
        AccessibleElement startHandle = ui.AccessibleElementOf(slider.StartThumb)!;
        Assert.IsTrue(ui.PerformAccessibilityAction(startHandle, SetTo(0.9)));
        Assert.AreEqual(0.75, start.Value, 0.001, "and never passes it");
        Assert.AreEqual(0.75, end.Value, 0.001);
        start.Value = 0.5;
        ui.RunUntilIdle();
        Assert.IsTrue(ui.PerformAccessibilityAction(ui.AccessibleElementOf(slider.EndThumb)!, SetTo(0.1)));
        Assert.AreEqual(0.5, start.Value, 0.001);
        Assert.AreEqual(0.5, end.Value, 0.001);
    }

    [TestMethod]
    public void ACentredTrackBreaksOffBesideTheHandleAndSixPixelsFromTheCentre()
    {
        // Slider.kt, TrackImpl and drawTrack with isCentered: the end inactive track starts at max(valueEnd, centre) +
        // endGap, the start one ends at min(valueEnd, centre) - startGap, and the gap on the side without the handle is
        // the 6 dp space alone.
        Signal<double> value = new(0.75);
        MaterialSliderNode slider = MaterialUI.CenteredSlider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light), new Size(240, 80));
        Rect bounds = UITest.BoundsOf(slider);
        int row = (int)TrackMiddle(bounds);
        Pixel active = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active));
        Pixel inactive = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Inactive));
        Image shot = ui.Capture();
        Pixel surface = shot[(int)bounds.X + 1, (int)bounds.Y + 1];
        int centre = (int)(bounds.X + (bounds.Width / 2));
        int handle = (int)UITest.CenterOf(slider.Thumb).X;

        AssertSameColour(inactive, shot[centre - 9, row], "the inactive track runs up to 6 px before the centre");
        AssertSameColour(surface, shot[centre - 3, row], "the surface shows in the gap at the centre");
        AssertSameColour(active, shot[centre + 3, row], "the active track starts at the centre");
        AssertSameColour(active, shot[handle - 11, row], "and reaches the gap before the handle");
        AssertSameColour(surface, shot[handle - 5, row], "the surface shows before the handle");
        AssertSameColour(surface, shot[handle + 5, row], "and after it");
        AssertSameColour(inactive, shot[handle + 11, row], "the inactive track starts past the gap after the handle");

        value.Value = -0.75;
        ui.RunAnimations(); ui.RunUntilIdle();
        shot = ui.Capture();
        handle = (int)UITest.CenterOf(slider.Thumb).X;
        AssertSameColour(inactive, shot[handle - 11, row], "mirrored: the inactive track ends before the handle");
        AssertSameColour(surface, shot[handle - 5, row], "mirrored: the gap before the handle");
        AssertSameColour(surface, shot[handle + 5, row], "mirrored: the gap after the handle");
        AssertSameColour(active, shot[handle + 11, row], "mirrored: the active track starts after the handle");
        AssertSameColour(active, shot[centre - 3, row], "mirrored: and ends at the centre");
        AssertSameColour(surface, shot[centre + 3, row], "mirrored: the gap at the centre");
        AssertSameColour(inactive, shot[centre + 9, row], "mirrored: the inactive track starts 6 px after the centre");

        value.Value = 0;
        ui.RunAnimations(); ui.RunUntilIdle();
        shot = ui.Capture();
        AssertSameColour(surface, shot[centre - 6, row], "at the centre the handle has its 8 px gap on both sides");
        AssertSameColour(surface, shot[centre + 6, row], "at the centre the handle has its 8 px gap on both sides");
        AssertSameColour(inactive, shot[centre - 11, row], "and inactive track beyond them");
        AssertSameColour(inactive, shot[centre + 11, row], "and inactive track beyond them");
    }

    [TestMethod]
    public void ATrackSegmentShorterThanTheCornerIsNotDrawn()
    {
        // Slider.kt, drawTrack: inactiveTrackThreshold = sliderEnd - endGap - cornerSize, and the active track is drawn
        // only when it is wider than its start corner.
        Signal<double> value = new(0.95);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light), new Size(240, 80));
        Rect bounds = UITest.BoundsOf(slider);
        int row = (int)TrackMiddle(bounds);
        Image shot = ui.Capture();
        Pixel surface = shot[(int)bounds.X + 1, (int)bounds.Y + 1];
        // The handle is at 226.2; 3.8 px are left past its gap, less than the 8 px corner.
        AssertSameColour(surface, shot[(int)bounds.Right - 4, row], "no sliver of inactive track at the end");

        value.Value = 0.05;
        ui.RunAnimations(); ui.RunUntilIdle();
        shot = ui.Capture();
        AssertSameColour(surface, shot[(int)bounds.X + 4, row], "no sliver of active track at the start");
        AssertSameColour(Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Inactive)), shot[(int)bounds.X + 40, row],
            "while the long inactive track is there");
    }

    [TestMethod]
    public void AFocusedSliderDrawsNothingAroundItselfByDefault()
    {
        // Slider.kt, SliderImpl: focusRingModifier is empty unless the theme configuration is the inset ring.
        Signal<double> value = new(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Padding(20).Theme(MaterialTheme.Light), new Size(280, 120));
        Rect bounds = UITest.BoundsOf(slider);
        Image before = ui.Capture();
        ui.Window.KeyDown(Key.Tab); ui.Window.KeyUp(Key.Tab); ui.RunUntilIdle();
        Image after = ui.Capture();
        int handle = (int)UITest.CenterOf(slider.Thumb).X;
        for (int y = (int)bounds.Y - 6; y <= (int)bounds.Y + 4; y++)
            for (int x = (int)bounds.X - 6; x <= (int)bounds.Right + 5; x++)
                if (Math.Abs(x - handle) > 3) // The handle itself narrows.
                    Assert.IsLessThan(3, Pixel.Distance(before[x, y], after[x, y]), $"nothing is drawn around the slider at {x},{y}");
    }

    [TestMethod]
    public void TheInsetRingGoesAroundAFocusedHandleAndWidensItsGaps()
    {
        // Slider.kt, SliderImpl and TrackImpl: the ring is the handle's, in insetFocusRingPadding (4 dp) around it, and
        // the gap beside a focused handle grows by the same 4 dp.
        using InsetFocusRing ring = InsetFocusRing.Use();
        Signal<double> value = new(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Padding(20).Theme(MaterialTheme.Light), new Size(280, 120));
        Rect bounds = UITest.BoundsOf(slider);
        int row = (int)TrackMiddle(bounds);
        int handle = (int)UITest.CenterOf(slider.Thumb).X;
        Pixel active = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active));
        Pixel secondary = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Secondary));
        Image shot = ui.Capture();
        Pixel surface = shot[(int)bounds.X + 1, (int)bounds.Y + 1];
        AssertSameColour(active, shot[handle - 11, row], "unfocused, the active track reaches 8 px from the handle");

        ui.Window.KeyDown(Key.Tab); ui.Window.KeyUp(Key.Tab); ui.RunUntilIdle();
        shot = ui.Capture();
        AssertSameColour(secondary, shot[handle - 6, row], "the ring's outer stroke is 6 px from the handle's centre");
        AssertSameColour(secondary, shot[handle + 5, row], "on both sides");
        AssertSameColour(surface, shot[handle - 10, row], "the gap is 4 px wider while the handle is ringed");
        AssertSameColour(active, shot[handle - 15, row], "and the active track starts past it");
    }

    [TestMethod]
    public void ADisabledSliderTakesItsColoursFromTheSchemeInUse()
    {
        // Slider.kt, SliderDefaults.defaultSliderColors: OnSurface at 0.38 and 0.12, the handle's composited over surface.
        Theme theme = MaterialTheme.Dynamic(Color.Hex(0x2E7D32), ThemeVariant.Light);
        Color onSurface = theme.Get(MaterialColors.OnSurface);
        Color surface = theme.Get(MaterialColors.Surface);
        Assert.AreNotEqual(MaterialTheme.Light.Get(MaterialColors.OnSurface), onSurface, "the scheme has its own on-surface");
        Signal<double> value = new(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(
            () => Column(slider.Enabled(false)).Background(MaterialColors.Surface).Theme(theme), new Size(240, 80));
        Rect bounds = UITest.BoundsOf(slider);
        int row = (int)TrackMiddle(bounds);
        int handle = (int)UITest.CenterOf(slider.Thumb).X;
        Image shot = ui.Capture();
        static Pixel Over(Color top, float opacity, Color bottom) => Pixel.Of(new Color(
            (top.R * opacity) + (bottom.R * (1 - opacity)), (top.G * opacity) + (bottom.G * (1 - opacity)),
            (top.B * opacity) + (bottom.B * (1 - opacity)), 1));
        AssertSameColour(Over(onSurface, 0.38f, surface), shot[handle - 30, row], "the active track is on-surface at 38 percent");
        AssertSameColour(Over(onSurface, 0.12f, surface), shot[handle + 30, row], "the inactive track at 12 percent");
        AssertSameColour(Over(onSurface, 0.38f, surface), shot[handle, row], "and the handle at 38 percent over the surface");
        // The handle is opaque: where it stands, nothing of what is under it shows, though it is drawn over the track's
        // own row in the same colour as the 38 percent track would have over the surface.
        AssertSameColour(Over(onSurface, 0.38f, surface), shot[handle, (int)bounds.Y + 4], "the handle is the same above the track");
    }

    [TestMethod]
    public void ArrowKeysStepFromTheMinimumAndNeverStickOrSkip()
    {
        // Slider.kt, slideOnKeyEvents: value ± range / (steps + 1), snapped to ticks counted from the range's start.
        Signal<double> value = new(1);
        MaterialSliderNode slider = MaterialUI.CenteredSlider(() => value.Value, v => value.Value = v, steps: 4);
        using var ui = UITest.Mount(() => Column(slider), new Size(240, 80));
        Assert.IsTrue(ui.Focus(slider));
        double[] down = [0.6, 0.2, -0.2, -0.6, -1, -1];
        foreach (double expected in down)
        {
            ui.Press(Key.FromNamed(NamedKey.ArrowLeft));
            Assert.AreEqual(expected, value.Value, 0.0001, "Left moves one stop down from 1 in a -1..1 range");
        }

        double[] up = [-0.6, -0.2, 0.2, 0.6, 1, 1];
        foreach (double expected in up)
        {
            ui.Press(Key.FromNamed(NamedKey.ArrowRight));
            Assert.AreEqual(expected, value.Value, 0.0001, "Right visits every stop");
        }

        // Ours: core's Adjustable takes the arrows across the slider; they move by the same delta.
        ui.Press(Key.FromNamed(NamedKey.ArrowDown));
        Assert.AreEqual(0.6, value.Value, 0.0001, "Down leaves a maximum that is not a multiple of the step");
        ui.Press(Key.FromNamed(NamedKey.ArrowUp));
        Assert.AreEqual(1, value.Value, 0.0001);

        Signal<double> continuous = new(3);
        MaterialSliderNode offGrid = MaterialUI.Slider(() => continuous.Value, v => continuous.Value = v, 3, 10);
        ui.Dispose();
        using var second = UITest.Mount(() => Column(offGrid), new Size(240, 80));
        Assert.IsTrue(second.Focus(offGrid));
        second.Press(Key.FromNamed(NamedKey.ArrowRight));
        Assert.AreEqual(3.07, continuous.Value, 0.0001, "a continuous slider moves by one percent of its range");
        second.Press(Key.FromNamed(NamedKey.ArrowRight));
        Assert.AreEqual(3.14, continuous.Value, 0.0001, "from where it is, not to a multiple of the step counted from zero");
    }

    [TestMethod]
    public void PageKeysMoveATenthOfTheStepsAndHomeAndEndGoToTheEnds()
    {
        // Slider.kt, slideOnKeyEvents: page = (actualSteps / 10).coerceIn(1, 10) deltas.
        Signal<double> value = new(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider), new Size(240, 80));
        Assert.IsTrue(ui.Focus(slider));
        ui.Press(Key.FromNamed(NamedKey.PageUp));
        Assert.AreEqual(0.6, value.Value, 0.0001, "a continuous slider's page is ten percent");
        ui.Press(Key.FromNamed(NamedKey.PageDown));
        ui.Press(Key.FromNamed(NamedKey.PageDown));
        Assert.AreEqual(0.4, value.Value, 0.0001);
        ui.Press(Key.FromNamed(NamedKey.End));
        Assert.AreEqual(1, value.Value, 0.0001);
        ui.Press(Key.FromNamed(NamedKey.Home));
        Assert.AreEqual(0, value.Value, 0.0001);

        Signal<double> stepped = new(0);
        MaterialSliderNode discrete = MaterialUI.Slider(() => stepped.Value, v => stepped.Value = v, 0, 30, 29);
        ui.Dispose();
        using var second = UITest.Mount(() => Column(discrete), new Size(240, 80));
        Assert.IsTrue(second.Focus(discrete));
        second.Press(Key.FromNamed(NamedKey.PageUp));
        Assert.AreEqual(3, stepped.Value, 0.0001, "thirty steps page by three");

        Signal<double> few = new(0);
        MaterialSliderNode coarse = MaterialUI.Slider(() => few.Value, v => few.Value = v, 0, 10, 4);
        second.Dispose();
        using var third = UITest.Mount(() => Column(coarse), new Size(240, 80));
        Assert.IsTrue(third.Focus(coarse));
        third.Press(Key.FromNamed(NamedKey.PageUp));
        Assert.AreEqual(2, few.Value, 0.0001, "and fewer than ten steps page by one");
    }

    [TestMethod]
    public void PageKeysIgnoreRightToLeftOnAHorizontalSliderAndFollowTheArrowsOnAVerticalOne()
    {
        Signal<double> value = new(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Direction(LayoutDirection.RightToLeft), new Size(240, 80));
        Assert.IsTrue(ui.Focus(slider));
        ui.Press(Key.FromNamed(NamedKey.ArrowRight));
        Assert.AreEqual(0.49, value.Value, 0.0001, "Right lowers the value in right-to-left layout");
        ui.Press(Key.FromNamed(NamedKey.PageUp));
        Assert.AreEqual(0.59, value.Value, 0.0001, "Page Up raises it in either direction");

        Signal<double> down = new(0.5);
        MaterialSliderNode vertical = MaterialUI.VerticalSlider(() => down.Value, v => down.Value = v);
        ui.Dispose();
        using var second = UITest.Mount(() => Row(vertical), new Size(80, 240));
        Assert.IsTrue(second.Focus(vertical));
        second.Press(Key.FromNamed(NamedKey.ArrowUp));
        Assert.AreEqual(0.49, down.Value, 0.0001, "Up lowers a top-to-bottom slider");
        second.Press(Key.FromNamed(NamedKey.PageUp));
        Assert.AreEqual(0.39, down.Value, 0.0001, "and Page Up goes the same way");
        second.Press(Key.FromNamed(NamedKey.PageDown));
        Assert.AreEqual(0.49, down.Value, 0.0001);
    }

    [TestMethod]
    public void RangeHandlesStepPageAndStopAtEachOther()
    {
        // Slider.kt, rangeSliderOnKeyEvents: the start handle is coerced into trackRange.start..valueEnd and End takes it
        // to the end value; the end handle into valueStart..trackRange.endInclusive and Home takes it to the start value.
        Signal<double> start = new(1), end = new(9);
        MaterialRangeSliderNode slider = MaterialUI.RangeSlider(() => start.Value, v => start.Value = v,
            () => end.Value, v => end.Value = v, 1, 11, 4);
        using var ui = UITest.Mount(() => Column(slider), new Size(240, 80));
        Assert.IsTrue(ui.Focus(slider.EndThumb));
        ui.Press(Key.FromNamed(NamedKey.ArrowRight));
        Assert.AreEqual(11, end.Value, 0.0001);
        ui.Press(Key.FromNamed(NamedKey.ArrowLeft));
        Assert.AreEqual(9, end.Value, 0.0001, "the end handle leaves a maximum that is not a multiple of the step");
        ui.Press(Key.FromNamed(NamedKey.Home));
        Assert.AreEqual(1, end.Value, 0.0001, "Home takes the end handle to the start value");
        ui.Press(Key.FromNamed(NamedKey.End));
        Assert.AreEqual(11, end.Value, 0.0001);
        end.Value = 7;

        Assert.IsTrue(ui.Focus(slider.StartThumb));
        ui.Press(Key.FromNamed(NamedKey.PageUp));
        Assert.AreEqual(3, start.Value, 0.0001, "five steps page by one");
        ui.Press(Key.FromNamed(NamedKey.End));
        Assert.AreEqual(7, start.Value, 0.0001, "End takes the start handle to the end value");
        ui.Press(Key.FromNamed(NamedKey.ArrowRight));
        Assert.AreEqual(7, start.Value, 0.0001, "and no further");
        Assert.AreEqual(7, end.Value, 0.0001);
    }

    [TestMethod]
    public void RangeHandlesThatMetArePartedByTheDirectionOfTheDrag()
    {
        // Slider.kt, rangeSliderPressDragModifier, shouldUpdateCapturedThumb.
        Signal<double> start = new(0.5), end = new(0.5);
        MaterialRangeSliderNode slider = MaterialUI.RangeSlider(() => start.Value, v => start.Value = v,
            () => end.Value, v => end.Value = v);
        using var ui = UITest.Mount(() => Column(slider), new Size(240, 80));
        Point both = UITest.CenterOf(slider.StartThumb);
        Point right = new(both.X + 40, both.Y);
        ui.Window.Move(both); ui.Window.Down(both); ui.RunUntilIdle();
        ui.Window.Move(right); ui.RunUntilIdle(); ui.Window.Up(right); ui.RunUntilIdle();
        Assert.AreEqual(0.5, start.Value, 0.001, "a drag to the right leaves the start handle");
        Assert.IsGreaterThan(0.6, end.Value, "and takes the end handle");

        end.Value = 0.5;
        ui.RunAnimations(); ui.RunUntilIdle();
        Point left = new(both.X - 40, both.Y);
        ui.Window.Move(both); ui.Window.Down(both); ui.RunUntilIdle();
        ui.Window.Move(left); ui.RunUntilIdle(); ui.Window.Up(left); ui.RunUntilIdle();
        Assert.IsLessThan(0.4, start.Value, "a drag to the left takes the start handle");
        Assert.AreEqual(0.5, end.Value, 0.001);

        start.Value = 0; end.Value = 0;
        ui.RunAnimations(); ui.RunUntilIdle();
        Point atMinimum = UITest.CenterOf(slider.EndThumb);
        Point away = new(atMinimum.X + 60, atMinimum.Y);
        ui.Window.Move(atMinimum); ui.Window.Down(atMinimum); ui.RunUntilIdle();
        ui.Window.Move(away); ui.RunUntilIdle(); ui.Window.Up(away); ui.RunUntilIdle();
        Assert.AreEqual(0, start.Value, 0.001);
        Assert.IsGreaterThan(0.2, end.Value, "two handles at the minimum come apart");
    }

    [TestMethod]
    public void ADiscreteHandleStepsFromStopToStopWhileItIsDragged()
    {
        // Slider.kt, SliderState.dispatchRawDeltaInternal: calculateSnappedValue on every delta.
        Signal<double> value = new(0);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, 0, 10, 4);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light), new Size(240, 80));
        Rect bounds = UITest.BoundsOf(slider);
        Point from = UITest.CenterOf(slider.Thumb);
        float travel = bounds.Width - MaterialSliderMetrics.HandleWidth;
        // 27 percent of the way: between the stops at 20 and 40 percent, nearer the first.
        Point between = new(bounds.X + (MaterialSliderMetrics.HandleWidth / 2) + (0.27f * travel), from.Y);
        ui.Window.Move(from); ui.Window.Down(from); ui.RunUntilIdle();
        ui.Window.Move(between); ui.RunUntilIdle();
        Assert.AreEqual(2, value.Value, 0.001);
        float corner = slider.Metrics.TrackCorner;
        float stop = bounds.X + (MaterialSliderMetrics.HandleWidth / 2) + corner + (0.2f * (travel - (2 * corner)));
        Assert.AreEqual(stop, UITest.CenterOf(slider.Thumb).X, 0.6f, "the handle stands on the stop, not under the pointer");
        Assert.AreEqual(stop, PaintedHandleX(ui, (int)bounds.Y + 6, bounds), 1.1f, "and is painted there");
        ui.Window.Up(between); ui.RunUntilIdle();
    }

    [TestMethod]
    public void TheHandleNarrowsWhileTheSliderHasTheKeyboardFocus()
    {
        // Slider.kt, ThumbContent: a FocusInteraction halves the handle's width.
        Signal<double> value = new(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        Node other = MaterialUI.Switch(() => false, _ => { }, "Other");
        using var ui = UITest.Mount(() => Column(slider, other).Theme(MaterialTheme.Light), new Size(240, 140));
        Rect bounds = UITest.BoundsOf(slider);
        int row = (int)bounds.Y + 6;
        Pixel active = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active));
        int centre = (int)UITest.CenterOf(slider.Thumb).X;
        Assert.AreEqual(4f, RunLength(ui.Capture(), centre, row, active), 0.1f, "at rest the handle is 4 px wide");
        ui.Window.KeyDown(Key.Tab); ui.Window.KeyUp(Key.Tab); ui.RunUntilIdle();
        Assert.AreEqual(2f, RunLength(ui.Capture(), centre, row, active), 0.1f, "with the keyboard focus it is 2 px wide");
        ui.Window.KeyDown(Key.Tab); ui.Window.KeyUp(Key.Tab); ui.RunUntilIdle();
        Assert.AreEqual(4f, RunLength(ui.Capture(), centre, row, active), 0.1f, "and wide again when the focus leaves");
    }

    [TestMethod]
    public void RangeSliderRtlDragsTheThumbUnderThePointerFromBothSides()
    {
        Signal<double> start = new(0.21), end = new(0.68);
        MaterialRangeSliderNode slider = MaterialUI.RangeSlider(() => start.Value, v => start.Value = v,
            () => end.Value, v => end.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Direction(LayoutDirection.RightToLeft), new Size(240, 80));

        // A right-side screen position is the lower logical value in RTL.
        Point right = UITest.CenterOf(slider.StartThumb);
        Point outwardRight = new(right.X + 25, right.Y);
        ui.Window.Move(right); ui.Window.Down(right); ui.RunUntilIdle();
        ui.Window.Move(outwardRight); ui.RunUntilIdle(); ui.Window.Up(outwardRight); ui.RunUntilIdle();
        Assert.IsTrue(start.Value < 0.21, $"right thumb should update start: {start.Value}, {end.Value}");
        Assert.AreEqual(0.68, end.Value, 0.001);

        Point left = UITest.CenterOf(slider.EndThumb);
        Point outwardLeft = new(left.X - 25, left.Y);
        ui.Window.Move(left); ui.Window.Down(left); ui.RunUntilIdle();
        ui.Window.Move(outwardLeft); ui.RunUntilIdle(); ui.Window.Up(outwardLeft); ui.RunUntilIdle();
        Assert.IsTrue(end.Value > 0.68, $"left thumb should update end: {start.Value}, {end.Value}");
    }

    private static float TrackTop(Rect slider) =>
        slider.Y + ((MaterialSliderMetrics.For(MaterialSliderSize.XSmall).TargetHeight
            - MaterialSliderMetrics.For(MaterialSliderSize.XSmall).TrackHeight) / 2);

    private static float TrackMiddle(Rect slider) =>
        TrackTop(slider) + (MaterialSliderMetrics.For(MaterialSliderSize.XSmall).TrackHeight / 2);

    private static void AssertSameColour(Pixel expected, Pixel actual, string message) =>
        Assert.IsLessThan(3, Pixel.Distance(expected, actual), message);

    /// <summary>The width of a handle, whose edges may fall inside pixels.</summary>
    private static float RunLength(Image shot, int centre, int row, Pixel colour)
    {
        Pixel surface = shot[centre - 4, row];
        float width = 0;
        for (int x = centre - 4; x <= centre + 4; x++)
            width += Coverage(shot[x, row], surface, colour);
        return width;
    }

    [TestMethod]
    public void ASliderSharingItsValueGlidesToTheValueAnotherSet()
    {
        Signal<double> shared = new(0.2);
        MaterialSliderNode first = MaterialUI.Slider(() => shared.Value, v => shared.Value = v);
        MaterialSliderNode second = MaterialUI.Slider(() => shared.Value, v => shared.Value = v, name: "Second");
        using var ui = UITest.Mount(() => Column(first, second).Gap(12).Theme(MaterialTheme.Light), new Size(240, 150));
        ui.RunUntilIdle();
        ui.Window.TestRenderer!.KeepsPresentedFrame = true;

        Rect bounds = UITest.BoundsOf(first);
        Rect secondBounds = UITest.BoundsOf(second);
        float travel = bounds.Width - MaterialSliderMetrics.HandleWidth;
        float clickX = bounds.X + (MaterialSliderMetrics.HandleWidth / 2) + (0.8f * travel);
        float oldX = secondBounds.X + (MaterialSliderMetrics.HandleWidth / 2) + (0.2f * travel);
        float targetX = secondBounds.X + (MaterialSliderMetrics.HandleWidth / 2) + (0.8f * travel);
        int row = (int)TrackMiddle(secondBounds);

        Point click = new(clickX, bounds.Y + bounds.Height - 4);
        ui.Window.Move(click); ui.Window.Down(click); ui.Window.Up(click);
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        ui.Window.Frame(TimeSpan.FromMilliseconds(48));
        float moving = PaintedHandleX(ui, row, secondBounds);
        Assert.IsTrue(moving > oldX + 2 && moving < targetX - 2,
            $"the bound slider should move from {oldX} to {targetX}, but was at {moving}");
        Assert.AreEqual(UITest.CenterOf(first.Thumb).X, UITest.CenterOf(second.Thumb).X, 0.01f,
            "the source and follower start on the same frame");
        Assert.AreEqual(moving, UITest.CenterOf(second.Thumb).X, 1f);
        AssertSingleTrackFollowsHandle(ui, second, "following a shared value");
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(targetX, PaintedHandleX(ui, row, secondBounds), 1f, "and it arrives at the shared value");
    }

    [TestMethod]
    public void BothRangeHandlesGlideWhenTheStateChangesAfterADrag()
    {
        Signal<double> low = new(0.1), high = new(0.9);
        var slider = MaterialUI.RangeSlider(() => low.Value, v => low.Value = v, () => high.Value, v => high.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Theme(MaterialTheme.Light), new Size(304, 80));
        Point from = UITest.CenterOf(slider.StartThumb);
        Point to = new(from.X + 30, from.Y);
        ui.Window.Move(from); ui.Window.Down(from); ui.Window.Move(to); ui.Window.Up(to);
        ui.Window.Frame(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(to.X, UITest.CenterOf(slider.StartThumb).X, 1f);

        low.Value = 0.4;
        high.Value = 0.6;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(64));
        float start = UITest.CenterOf(slider.StartThumb).X;
        float end = UITest.CenterOf(slider.EndThumb).X;
        Assert.IsTrue(start > to.X && start < 122 && end > 182 && end < 272, $"moving range: {start} to {end}");
        AssertRangeTrackFollowsHandles(ui, slider, "following a new range");
        ui.RunAnimations();
        ui.RunUntilIdle();
        Assert.AreEqual(122f, UITest.CenterOf(slider.StartThumb).X, 1f);
        Assert.AreEqual(182f, UITest.CenterOf(slider.EndThumb).X, 1f);
    }

    /// <summary>The middle of the painted handle across a row: the only active run with the background on both sides.</summary>
    private static float PaintedHandleX(UITest ui, int row, Rect bounds) => PaintedHandleX(ui.Capture(), row, bounds);

    /// <summary>The same for a slider mounted without the Material theme around it.</summary>
    private static float PaintHandle(UITest ui, Rect bounds) => PaintedHandleX(ui.Capture(), (int)TrackMiddle(bounds), bounds);

    private static float PaintedHandleX(Image shot, int row, Rect bounds)
    {
        Pixel surface = shot[(int)bounds.X + 1, (int)bounds.Y + 1];
        Pixel active = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active));
        for (int x = (int)bounds.X + 2; x < (int)bounds.Right - 6; x++)
        {
            // The first pixel wholly in a handle, whose edges may fall inside the ones before and after it.
            if (Pixel.Distance(active, shot[x, row]) > 2 ||
                Pixel.Distance(active, shot[x - 1, row]) <= 2 ||
                Pixel.Distance(surface, shot[x - 2, row]) > 2 ||
                Pixel.Distance(surface, shot[x + 4, row]) > 2)
                continue;
            float covered = 0, moment = 0;
            for (int i = x - 1; i < x + 4; i++)
            {
                float coverage = Coverage(shot[i, row], surface, active);
                covered += coverage;
                moment += coverage * (i + 0.5f);
            }

            return moment / covered;
        }

        return -1;
    }

    /// <summary>How much of a pixel a colour drawn over another covers.</summary>
    private static float Coverage(Pixel shown, Pixel under, Pixel over) =>
        (float)Pixel.Distance(shown, under) / Pixel.Distance(over, under);

    [TestMethod]
    public void TheSizeScaleSetsTheTrackHandleAndHeight()
    {
        foreach (MaterialSliderSize size in Enum.GetValues<MaterialSliderSize>())
        {
            MaterialSliderMetrics metrics = MaterialSliderMetrics.For(size);
            var value = new Signal<double>(0);
            MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, name: "Volume", size: size);
            using UITest ui = UITest.Mount(
                () => Column(slider).Padding(20).Background(MaterialTheme.Light.Get(MaterialColors.Surface)),
                new Size(320, 200));
            ui.RunUntilIdle();

            Rect bounds = UITest.BoundsOf(slider);
            Rect thumb = UITest.BoundsOf(slider.Thumb);
            Assert.AreEqual(metrics.TargetHeight, bounds.Height, 0.01f, $"{size}: the slider is the size's target height");
            Assert.AreEqual(metrics.HandleLength, thumb.Height, 0.01f, $"{size}: the handle is the size's length");
            Assert.AreEqual(MaterialSliderMetrics.HandleWidth, thumb.Width, 0.01f, $"{size}: the handle stays 4 px thick");

            // The inactive track is painted across the whole slider at the value 0, so a column through it is its thickness.
            Image shot = ui.Capture();
            int band = 0;
            int column = (int)(bounds.X + (bounds.Width / 2));
            for (int y = (int)bounds.Y; y < (int)bounds.Bottom; y++)
                if (Pixel.Distance(shot[column, y], shot[column, (int)bounds.Y]) > 2)
                    continue;
                else
                    band++;
            int painted = (int)bounds.Height - band;
            Assert.AreEqual((int)metrics.TrackHeight, painted, $"{size}: the track is {metrics.TrackHeight} px thick");
        }
    }

    [TestMethod]
    public void AVerticalSliderTakesTheSizeAcrossItsAxis()
    {
        foreach (MaterialSliderSize size in Enum.GetValues<MaterialSliderSize>())
        {
            MaterialSliderMetrics metrics = MaterialSliderMetrics.For(size);
            var value = new Signal<double>(0);
            MaterialSliderNode slider = MaterialUI.VerticalSlider(() => value.Value, v => value.Value = v, name: "Volume", size: size);
            using UITest ui = UITest.Mount(() => Row(slider).Padding(20), new Size(320, 240));
            ui.RunUntilIdle();

            Rect bounds = UITest.BoundsOf(slider);
            Rect thumb = UITest.BoundsOf(slider.Thumb);
            Assert.AreEqual(MathF.Max(metrics.HandleLength, MaterialSliderMetrics.MinimumTarget), bounds.Width, 0.01f,
                $"{size}: a vertical slider is a handle long across, but never under the minimum target");
            Assert.AreEqual(metrics.HandleLength, thumb.Width, 0.01f, $"{size}: the handle runs across it");
            Assert.AreEqual(MaterialSliderMetrics.HandleWidth, thumb.Height, 0.01f, $"{size}: and stays 4 px thick");
        }
    }

    /// <summary>
    /// The icon's box in a slider's own coordinates: 24 px square, the styles' margin in from the leading end (a track's
    /// own end is its node's end) and centred in the track's thickness.
    /// </summary>
    private static Rect IconBox(Rect slider, MaterialSliderMetrics metrics) => new(
        slider.X + MaterialSliderMetrics.InsetIconMargin,
        slider.Y + ((slider.Height - metrics.TrackHeight) / 2) + ((metrics.TrackHeight - 24) / 2),
        24, 24);

    private static Image IconCrop(UITest ui, Rect box) =>
        ui.Capture().Crop((int)box.X, (int)box.Y, (int)box.Width, (int)box.Height);

    [TestMethod]
    public void AnInsetIconSitsInsideTheLeadingEndWithAMargin()
    {
        var value = new Signal<double>(0.75);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, name: "Volume",
            size: MaterialSliderSize.Medium);
        using UITest ui = UITest.Mount(
            () => Column(slider).Padding(20).Background(MaterialTheme.Light.Get(MaterialColors.Surface)),
            new Size(320, 140));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(slider);
        Image plain = ui.Capture().Crop(0, 0, 320, 140);

        slider.InsetIcon(Glyphs.ValidationSuccess);
        ui.RunUntilIdle();
        Image withIcon = ui.Capture().Crop(0, 0, 320, 140);

        // Every changed pixel lies in the icon's box; the track's own margin around it stays painted.
        Rect box = IconBox(bounds, MaterialSliderMetrics.For(MaterialSliderSize.Medium));
        int inBox = 0;
        int stray = 0;
        for (int x = 0; x < 320; x++)
            for (int y = 0; y < 140; y++)
            {
                if (Pixel.Distance(plain[x, y], withIcon[x, y]) <= 2)
                    continue;
                if (x >= box.X && x < box.Right && y >= box.Y && y < box.Bottom)
                    inBox++;
                else
                    stray++;
            }

        Assert.IsGreaterThan(0, inBox, "the icon paints inside its 24 px box");
        Assert.AreEqual(0, stray, "and nothing else changes, so the margin around it and the far stop mark stay");

        // The margin is real: two pixels before the box, the track paints exactly what it painted before the icon.
        int row = (int)(bounds.Y + (bounds.Height / 2));
        Assert.IsTrue(Pixel.Distance(plain[(int)box.X - 2, row], withIcon[(int)box.X - 2, row]) <= 2,
            "the margin between the track's end and the icon keeps the track's own colour");
    }

    [TestMethod]
    public void TheInsetIconDoesNotMoveWhenTheHandlePassesIt()
    {
        var value = new Signal<double>(0.75);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, name: "Volume",
            size: MaterialSliderSize.Medium);
        using UITest ui = UITest.Mount(
            () => Column(slider).Padding(20).Background(MaterialTheme.Light.Get(MaterialColors.Surface)),
            new Size(320, 140));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(slider);
        Rect box = IconBox(bounds, MaterialSliderMetrics.For(MaterialSliderSize.Medium));
        Image Box() => IconCrop(ui, box);

        slider.InsetIcon(Glyphs.ValidationSuccess);
        ui.RunUntilIdle();
        Image away = Box();

        // A value whose handle stands inside the icon's box: the icon stays where it is, over the handle.
        value.Value = 0.06;
        ui.RunAnimations();
        Image overHandle = Box();

        Assert.AreEqual(away.Width, overHandle.Width, "the box is the same either way");
        Pixel inverted = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OnPrimary));
        int ink = 0;
        Image shot = ui.Capture();
        for (int x = (int)box.X; x < (int)box.Right; x++)
            for (int y = (int)box.Y; y < (int)box.Bottom; y++)
                if (Pixel.Distance(shot[x, y], inverted) <= 2)
                    ink++;
        Assert.IsGreaterThan(0, ink, "the icon inverts over the handle rather than moving away");
    }

    [TestMethod]
    public void TheInsetIconChangesWhenTheValueCrossesAStage()
    {
        var value = new Signal<double>(0.25);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, name: "Volume",
                size: MaterialSliderSize.Large)
            .InsetIconForValue(v => v < 0.5 ? Glyphs.Dash : Glyphs.Checkmark);
        using UITest ui = UITest.Mount(
            () => Column(slider).Padding(20).Background(MaterialTheme.Light.Get(MaterialColors.Surface)),
            new Size(320, 180));
        ui.RunUntilIdle();

        Rect box = IconBox(UITest.BoundsOf(slider), MaterialSliderMetrics.For(MaterialSliderSize.Large));
        Image low = IconCrop(ui, box);
        value.Value = 0.75;
        ui.RunAnimations();
        Image high = IconCrop(ui, box);

        CollectionAssert.AreNotEqual(low.Bytes, high.Bytes,
            "the glyph follows the stage the value is in, without the icon moving or going away");
    }

    [TestMethod]
    public void TheInsetIconInvertsOverTheActiveTrack()
    {
        var value = new Signal<double>(0.25);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, name: "Volume",
                size: MaterialSliderSize.Medium)
            .InsetIcon(Glyphs.Checkmark);
        using UITest ui = UITest.Mount(
            () => Column(slider).Padding(20).Background(MaterialTheme.Light.Get(MaterialColors.Surface)),
            new Size(320, 140));
        ui.RunUntilIdle();

        Rect bounds = UITest.BoundsOf(slider);
        Pixel normal = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OnSecondaryContainer));
        Pixel inverted = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OnPrimary));

        value.Value = 0.25;
        ui.RunAnimations();
        Assert.IsGreaterThan(0, Count(ui, bounds, inverted), "the glyph inverts over the active track");

        value.Value = 0;
        ui.RunAnimations();
        Assert.IsGreaterThan(0, Count(ui, bounds, normal),
            "and keeps its own role while it sits on the inactive track");
    }

    /// <summary>How many pixels of the slider's own box carry the given colour.</summary>
    private static int Count(UITest ui, Rect bounds, Pixel expected)
    {
        Image shot = ui.Capture();
        int count = 0;
        for (int x = (int)bounds.X; x < (int)bounds.Right; x++)
            for (int y = (int)bounds.Y; y < (int)bounds.Bottom; y++)
                if (Pixel.Distance(shot[x, y], expected) <= 2)
                    count++;
        return count;
    }

    [TestMethod]
    public void ARangeSliderMarksBothEndsWhereTheTrackIsInactive()
    {
        var start = new Signal<double>(0.2);
        var end = new Signal<double>(0.8);
        MaterialRangeSliderNode slider = MaterialUI.RangeSlider(() => start.Value, v => start.Value = v,
            () => end.Value, v => end.Value = v, startName: "Start", endName: "End");
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface);
        using UITest ui = UITest.Mount(() => Column(slider).Padding(20).Background(surface), new Size(320, 120));
        ui.RunUntilIdle();

        Rect bounds = UITest.BoundsOf(slider);
        Image shot = ui.Capture();
        Pixel active = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active));
        Pixel inactive = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Inactive));
        int row = (int)(bounds.Y + (bounds.Height / 2));

        // Each stop mark is a 4 px dot in the active role, a corner's width inside the track's own end.
        int corner = (int)MaterialSliderMetrics.For(MaterialSliderSize.XSmall).TrackCorner;
        Assert.IsTrue(Pixel.Distance(shot[(int)bounds.X + corner + 2, row], active) <= 2,
            "the near end carries a stop mark in the active role");
        Assert.IsTrue(Pixel.Distance(shot[(int)bounds.Right - 1 - corner - 2, row], active) <= 2,
            "so does the far end");
        Assert.IsTrue(Pixel.Distance(shot[(int)bounds.X + corner + 12, row], inactive) <= 2,
            "between them the track is inactive inside the range's ends");
    }

    [TestMethod]
    public void TheValueLabelAppearsAboveTheHandleWhileTheSliderIsPressed()
    {
        var value = new Signal<double>(0.4);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, name: "Volume")
            .ValueLabel(() =>
                Math.Round(value.Value * 100).ToString(System.Globalization.CultureInfo.InvariantCulture) + "%");
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface);
        using UITest ui = UITest.Mount(
            () => Column(slider).Padding(60).Background(surface), new Size(320, 200));
        ui.RunUntilIdle();

        Rect resting = UITest.BoundsOf(slider);
        Assert.AreEqual(MaterialSliderMetrics.For(MaterialSliderSize.XSmall).TargetHeight, resting.Height, 0.01f);
        Assert.AreEqual(0, ui.Window.Popups.Count, "no label at rest");

        var press = new Point(resting.X + 80, resting.Y + (resting.Height / 2));
        ui.Window.Down(press);
        ui.RunAnimations();

        // Source: Label.kt, Label: the label is a tooltip popup above its anchor, so the slider keeps its box.
        Assert.AreEqual(resting, UITest.BoundsOf(slider), "the label takes no room in the layout");
        Assert.AreEqual(1, ui.Window.Popups.Count, "pressing shows the label");
        Rect popup = ui.Window.Popups[0].Placement.Bounds;
        Assert.AreEqual(UITest.BoundsOf(slider.Thumb).Y - MaterialSliderMetrics.ValueLabelGap, popup.Bottom, 0.51f,
            "the label sits the tooltip's spacing above the handle");
        Assert.AreEqual(press.X, popup.X + (popup.Width / 2), 1.01f, "centred on the handle");

        Image shot = ui.Window.Popups[0].TestRenderer.Capture();
        Pixel expected = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.InverseSurface));
        int painted = 0;
        for (int x = 0; x < shot.Width; x++)
            for (int y = 0; y < shot.Height; y++)
                if (Pixel.Distance(shot[x, y], expected) <= 2)
                    painted++;
        Assert.IsGreaterThan(0, painted, "the label is drawn in the inverse surface role");

        // The label follows the handle while it is dragged.
        ui.Window.Move(new Point(press.X + 60, press.Y));
        ui.RunAnimations();
        Rect moved = ui.Window.Popups[0].Placement.Bounds;
        Assert.AreEqual(press.X + 60, moved.X + (moved.Width / 2), 1.01f, "the label follows the handle");

        // Source: Label.kt, Modifier.handleGestures: the label is dismissed when the press ends.
        ui.Window.Up(new Point(press.X + 60, press.Y));
        ui.RunAnimations();
        Assert.AreEqual(0, ui.Window.Popups.Count, "releasing takes the label away");
    }

    [TestMethod]
    public void TheInsetIconMarginMovesItWithoutShrinkingIt()
    {
        var value = new Signal<double>(0.7);
        Image Shot(MaterialSliderNode slider, UITest ui)
        {
            ui.RunUntilIdle();
            Rect bounds = UITest.BoundsOf(slider);
            return ui.Capture().Crop((int)bounds.X, (int)bounds.Y, (int)bounds.Width, (int)bounds.Height);
        }

        (int Left, int Top, int Right, int Bottom) Ink(Image plain, Image withIcon)
        {
            int left = int.MaxValue, top = int.MaxValue, right = -1, bottom = -1;
            for (int x = 0; x < plain.Width; x++)
                for (int y = 0; y < plain.Height; y++)
                {
                    if (Pixel.Distance(plain[x, y], withIcon[x, y]) <= 2)
                        continue;
                    left = Math.Min(left, x);
                    top = Math.Min(top, y);
                    right = Math.Max(right, x);
                    bottom = Math.Max(bottom, y);
                }
            return (left, top, right, bottom);
        }

        (int Left, int Top, int Right, int Bottom) Measure(float margin)
        {
            MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, name: "Volume",
                size: MaterialSliderSize.Medium);
            using UITest ui = UITest.Mount(
                () => Column(slider).Padding(20).Background(MaterialTheme.Light.Get(MaterialColors.Surface)),
                new Size(320, 140));
            ui.RunUntilIdle();
            Image plain = Shot(slider, ui);
            slider.InsetIcon(Glyphs.ValidationSuccess, margin);
            Image withIcon = Shot(slider, ui);
            return Ink(plain, withIcon);
        }

        (int Left, int Top, int Right, int Bottom) near = Measure(MaterialSliderMetrics.InsetIconMargin);
        (int Left, int Top, int Right, int Bottom) far = Measure(MaterialSliderMetrics.InsetIconMargin + 8);

        Assert.AreEqual(near.Left + 8, far.Left, 1, "a larger margin moves the glyph eight pixels in");
        Assert.AreEqual(near.Right - near.Left, far.Right - far.Left, 1, "and leaves its size alone");
        Assert.AreEqual(near.Top, far.Top, 1, "the vertical margin does not change with it");
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
        {
            MaterialSliderNode slider = MaterialUI.Slider(static () => 0.5, static _ => { }, name: "Volume");
            slider.InsetIcon(Glyphs.ValidationSuccess, margin: -1);
        });
    }

    [TestMethod]
    public void AValueLabelIsOneLineAndLeavesTheSliderItsBox()
    {
        var value = new Signal<double>(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, name: "Volume",
                size: MaterialSliderSize.Medium)
            .ValueLabel(() => "a value label wider than this slider")
            .Width(120);
        using UITest ui = UITest.Mount(
            () => Column(slider).Padding(60).Background(MaterialTheme.Light.Get(MaterialColors.Surface)),
            new Size(400, 240));
        ui.RunUntilIdle();

        Rect resting = UITest.BoundsOf(slider);
        ui.Window.Down(new Point(resting.X + 60, resting.Y + 40));
        ui.RunAnimations();

        Assert.AreEqual(resting, UITest.BoundsOf(slider), "the slider keeps the box it was given");
        Assert.AreEqual(1, ui.Window.Popups.Count);
        Rect popup = ui.Window.Popups[0].Placement.Bounds;
        Assert.IsGreaterThan(120f, popup.Width, "the label is as wide as its text, not as the slider");
        Assert.IsLessThan(40f, popup.Height, "on one line");
    }

    [TestMethod]
    public void AShortValueLabelKeepsAPlainTooltipsLeastSize()
    {
        var value = new Signal<double>(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, name: "Volume")
            .ValueLabel(() => "5");
        using UITest ui = UITest.Mount(
            () => Column(slider).Padding(60).Background(MaterialTheme.Light.Get(MaterialColors.Surface)),
            new Size(320, 200));
        ui.RunUntilIdle();
        Rect resting = UITest.BoundsOf(slider);
        ui.Window.Down(new Point(resting.X + 80, resting.Y + (resting.Height / 2)));
        ui.RunAnimations();

        // Source: Tooltip.kt, PlainTooltip, sizeIn(minWidth = TooltipMinWidth, minHeight = TooltipMinHeight).
        Rect popup = ui.Window.Popups[0].Placement.Bounds;
        Assert.AreEqual(40, popup.Width, 0.01f, "a one-character label is the tooltip's least width");
        Assert.AreEqual(24, popup.Height, 0.01f);
    }

    [TestMethod]
    public void AVerticalSliderShowsItsValueLabelToo()
    {
        var value = new Signal<double>(0.5);
        MaterialSliderNode slider = MaterialUI.VerticalSlider(() => value.Value, v => value.Value = v, name: "Volume")
            .ValueLabel(static () => "50%");
        using UITest ui = UITest.Mount(
            () => Row(slider.Height(160)).Padding(60).Background(MaterialTheme.Light.Get(MaterialColors.Surface)),
            new Size(240, 300));
        ui.RunUntilIdle();

        Rect resting = UITest.BoundsOf(slider);
        ui.Window.Down(new Point(resting.X + (resting.Width / 2), resting.Y + 80));
        ui.RunAnimations();

        Assert.AreEqual(resting, UITest.BoundsOf(slider));
        Assert.AreEqual(1, ui.Window.Popups.Count, "a vertical slider shows the label as a horizontal one does");
        Rect popup = ui.Window.Popups[0].Placement.Bounds;
        Assert.AreEqual(resting.X + (resting.Width / 2), popup.X + (popup.Width / 2), 1.01f);
        Assert.IsLessThan(resting.Y + 80, popup.Bottom, "above the handle");
    }

    [TestMethod]
    public void TheValueLabelShowsForKeyboardFocusToo()
    {
        var value = new Signal<double>(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, name: "Volume")
            .ValueLabel(() => "50%");
        Node elsewhere = UI.Text("somewhere else").Focusable();
        using UITest ui = UITest.Mount(
            () => Column(slider, elsewhere).Padding(60).Background(MaterialTheme.Light.Get(MaterialColors.Surface)),
            new Size(320, 240));
        ui.RunUntilIdle();
        Rect resting = UITest.BoundsOf(slider);

        ui.Tab();
        ui.RunAnimations();
        ui.Press(Key.FromNamed(NamedKey.ArrowRight));
        ui.RunAnimations();

        Assert.IsGreaterThan(0.5, value.Value, "the arrow key moved the value");
        Assert.AreEqual(resting, UITest.BoundsOf(slider));
        Assert.AreEqual(1, ui.Window.Popups.Count,
            "the value label is shown to a keyboard user as well as to the pointer");

        ui.Focus(elsewhere);
        ui.RunAnimations();
        Assert.AreEqual(0, ui.Window.Popups.Count, "and goes when the keyboard focus leaves");

        // A click focuses the slider without the keyboard, so the label leaves with the press.
        ui.Window.Click(new Point(resting.X + 40, resting.Y + (resting.Height / 2)));
        ui.RunAnimations();
        Assert.AreEqual(0, ui.Window.Popups.Count, "a pointer's focus does not keep the label");
    }

    [TestMethod]
    public void TheValueLabelAndInsetIconCanBothBeRemoved()
    {
        var value = new Signal<double>(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, name: "Volume",
            size: MaterialSliderSize.Medium);
        using UITest ui = UITest.Mount(
            () => Column(slider).Padding(20).Background(MaterialTheme.Light.Get(MaterialColors.Surface)),
            new Size(320, 160));
        ui.RunUntilIdle();
        Rect plain = UITest.BoundsOf(slider);
        Image before = ui.Capture().Crop(0, 0, 320, 160);

        slider.InsetIcon(Glyphs.ValidationSuccess).ValueLabel(() => "50%");
        ui.RunUntilIdle();
        slider.ValueLabel(null);
        slider.InsetIcon(null);
        ui.RunUntilIdle();

        Image after = ui.Capture().Crop(0, 0, 320, 160);
        Assert.AreEqual(plain, UITest.BoundsOf(slider), "removing both gives back the slider's own box");
        CollectionAssert.AreEqual(before.Bytes, after.Bytes, "and the picture it had before either was set");
    }

    [TestMethod]
    public void TheLargestSizeCarriesAnIconAndALabel()
    {
        var value = new Signal<double>(0.3);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, name: "Volume",
                size: MaterialSliderSize.XLarge)
            .InsetIcon(Glyphs.ValidationSuccess)
            .ValueLabel(() => "30%");
        using UITest ui = UITest.Mount(
            () => Column(slider).Padding(60).Background(MaterialTheme.Light.Get(MaterialColors.Surface)),
            new Size(400, 300));
        ui.RunUntilIdle();
        MaterialSliderMetrics metrics = MaterialSliderMetrics.For(MaterialSliderSize.XLarge);
        Rect resting = UITest.BoundsOf(slider);

        Assert.AreEqual(metrics.TargetHeight, resting.Height, 0.01f, "the slider is the size's target height");

        ui.Window.Down(new Point(resting.X + 60, resting.Y + 60));
        ui.RunAnimations();
        Assert.AreEqual(1, ui.Window.Popups.Count, "pressing shows the label");

        // The icon keeps its margin from the 96 px track's edges.
        Pixel ink = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OnPrimary));
        Assert.IsGreaterThan(0, Count(ui, UITest.BoundsOf(slider), ink), "the icon inverts over the filled track");
    }

    [TestMethod]
    public void ACallerGeometrySetsTheHandleWithoutTouchingTheTrack()
    {
        MaterialSliderMetrics medium = MaterialSliderMetrics.For(MaterialSliderSize.Medium);
        var value = new Signal<double>(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, name: "Volume",
            metrics: medium.With(handleLength: 60));
        Color surface = MaterialTheme.Light.Get(MaterialColors.Surface);
        using UITest ui = UITest.Mount(() => Column(slider).Padding(20).Background(surface), new Size(320, 140));
        ui.RunUntilIdle();

        Rect bounds = UITest.BoundsOf(slider);
        Assert.AreEqual(60f, UITest.BoundsOf(slider.Thumb).Height, 0.01f, "the handle is the length it was given");
        Assert.AreEqual(60f, bounds.Height, 0.01f, "and the slider is as tall as its handle");
        Assert.AreEqual(medium.TrackHeight, slider.Metrics.TrackHeight, 0.01f, "the track kept the size's thickness");

        // The painted band is still the track's own thickness, not the handle's length.
        Image shot = ui.Capture();
        int column = (int)(bounds.X + (bounds.Width * 0.8f)); // past the handle, so only the track is there
        Pixel outside = Pixel.Of(surface);
        int painted = 0;
        for (int y = (int)bounds.Y; y < (int)bounds.Bottom; y++)
            if (Pixel.Distance(shot[column, y], outside) > 2)
                painted++;
        Assert.AreEqual((int)medium.TrackHeight, painted, "the track is still the size's 40 px thick");
    }

    [TestMethod]
    public void GeometryReplacesTheSizeAndItsMeasurementsAreValidated()
    {
        var value = new Signal<double>(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v, name: "Volume",
            size: MaterialSliderSize.XLarge, metrics: MaterialSliderMetrics.For(MaterialSliderSize.Small));
        using UITest ui = UITest.Mount(() => Column(slider).Padding(20), new Size(320, 240));
        ui.RunUntilIdle();

        Assert.AreEqual(MaterialSliderMetrics.For(MaterialSliderSize.Small), slider.Metrics, "the geometry wins over the size");
        Assert.AreEqual(MaterialSliderMetrics.For(MaterialSliderSize.Small).TargetHeight, UITest.BoundsOf(slider).Height, 0.01f);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new MaterialSliderMetrics(0, 44, 8));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new MaterialSliderMetrics(16, float.NaN, 8));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new MaterialSliderMetrics(16, 44, -1));
    }

    [TestMethod]
    public void ARangeSliderKeepsThumbsOrderedAndTheCallerGeometry()
    {
        var start = new Signal<double>(0.2);
        var end = new Signal<double>(0.8);
        MaterialSliderMetrics geometry = MaterialSliderMetrics.For(MaterialSliderSize.Large).With(handleLength: 72);
        MaterialRangeSliderNode slider = MaterialUI.RangeSlider(() => start.Value, v => start.Value = v,
            () => end.Value, v => end.Value = v, metrics: geometry);
        using UITest ui = UITest.Mount(() => Column(slider).Padding(20), new Size(320, 240));
        ui.RunUntilIdle();

        Assert.AreEqual(72f, UITest.BoundsOf(slider.StartThumb).Height, 0.01f, "both handles take the geometry");
        Assert.AreEqual(72f, UITest.BoundsOf(slider.EndThumb).Height, 0.01f);
        Assert.AreEqual(geometry, slider.Metrics);
    }

    [TestMethod]
    public void TheInsetIconAndTheStopMarkFollowRightToLeftLayout()
    {
        var value = new Signal<double>(0.5);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        slider.InsetIcon(Glyphs.ValidationSuccess);
        using UITest ui = UITest.Mount(
            () => Column(slider.Direction(LayoutDirection.RightToLeft))
                .Padding(20).Background(MaterialTheme.Light.Get(MaterialColors.Surface)),
            new Size(320, 120));
        ui.RunUntilIdle();

        Rect bounds = UITest.BoundsOf(slider);
        Image shot = ui.Capture();
        Pixel active = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active));
        Pixel icon = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.OnPrimary));
        // Right-to-left layout puts the value's own end on the right: the icon sits there, and the stop mark stays at the
        // other end, the one the value grows towards, which is now on the left.
        int middle = (int)(bounds.X + (bounds.Width / 2));
        Assert.IsTrue(Paints(shot, bounds, icon, middle, (int)bounds.Right),
            "the inset icon is painted at the value's own end, on the right, in the ink of what lies under it");
        // The value's other end is inactive track, so the only active-coloured thing in that half is the stop mark itself.
        Assert.IsTrue(Paints(shot, bounds, active, (int)bounds.X, middle - 20),
            "the stop mark keeps the end the value grows towards, on the left");
    }

    /// <summary>The row through the middle of the track: the one carrying the most active-coloured pixels.</summary>
    private static int TrackRow(Image shot, Rect bounds, Pixel active)
    {
        int best = (int)(bounds.Y + (bounds.Height / 2)), most = -1;
        for (int y = (int)bounds.Y; y < (int)bounds.Bottom; y++)
        {
            int count = 0;
            for (int x = (int)bounds.X; x < (int)bounds.Right; x++)
                if (Pixel.Distance(active, shot[x, y]) <= 24)
                    count++;
            if (count > most)
            {
                most = count;
                best = y;
            }
        }

        return best;
    }

    private static bool Paints(Image shot, Rect bounds, Pixel colour, int fromX, int toX)
    {
        for (int x = fromX; x < toX; x++)
            for (int y = (int)bounds.Y; y < (int)bounds.Bottom; y++)
                if (Pixel.Distance(colour, shot[x, y]) < 24)
                    return true;
        return false;
    }

    [TestMethod]
    public void ADisabledSlidersIconTakesTheDisabledContentInk()
    {
        var value = new Signal<double>(0);
        MaterialSliderNode slider = MaterialUI.Slider(() => value.Value, v => value.Value = v);
        slider.InsetIcon(Glyphs.ValidationSuccess);
        using UITest ui = UITest.Mount(
            () => Column(slider.Enabled(false).Padding(20).Background(MaterialTheme.Light.Get(MaterialColors.Surface))),
            new Size(320, 120));
        ui.RunUntilIdle();

        Image shot = ui.Capture();
        Rect bounds = UITest.BoundsOf(slider);
        Rect box = IconBox(bounds, MaterialSliderMetrics.For(MaterialSliderSize.XSmall));
        // The icon is darker than the disabled track it lies on: 38 percent on-surface over 12 percent, not 12 percent.
        int darkest = 255, track = 0;
        for (int x = (int)box.X; x < (int)box.Right; x++)
            for (int y = (int)box.Y; y < (int)box.Bottom; y++)
                darkest = Math.Min(darkest, shot[x, y].R);
        int trackX = (int)box.Right + 30;
        for (int y = (int)box.Y; y < (int)box.Bottom; y++)
            track = Math.Max(track, shot[trackX, y].R);
        Assert.IsLessThan(track - 20, darkest,
            $"a disabled slider's icon keeps the disabled content ink ({darkest}) over the fainter track ({track})");
    }

    [TestMethod]
    public void ACentredSliderWithStepsKeepsItsStopMarks()
    {
        var value = new Signal<double>(0.5);
        MaterialSliderNode slider = MaterialUI.CenteredSlider(() => value.Value, v => value.Value = v, steps: 4);
        using UITest ui = UITest.Mount(
            () => Column(slider.Padding(20).Background(MaterialTheme.Light.Get(MaterialColors.Surface))),
            new Size(320, 120));
        ui.RunUntilIdle();

        Image shot = ui.Capture();
        Rect bounds = UITest.BoundsOf(slider);
        Pixel active = Pixel.Of(MaterialTheme.Light.Get(MaterialSliderTokens.Active));
        int row = TrackRow(shot, bounds, active);
        bool Painted(int x) => Pixel.Distance(shot[x, row], active) <= 24;
        bool start = false, end = false;
        // A track with a step grid is inset by its corner at both ends, so the marks sit a corner and a handle half
        // inside the node.
        for (int x = (int)bounds.X; x < bounds.X + 40; x++)
            start |= Painted(x);
        for (int x = (int)bounds.Right - 40; x < (int)bounds.Right; x++)
            end |= Painted(x);
        Assert.IsTrue(start, "the mark at the value's low end survives the step grid");
        Assert.IsTrue(end, "and so does the mark at its high end");
    }
}
