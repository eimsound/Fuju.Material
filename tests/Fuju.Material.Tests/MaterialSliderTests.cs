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
        MaterialSliderNode slider = MaterialSlider.Create(() => value.Value, v => value.Value = v, 0, 10, 4, "Volume");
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
        ui.RunUntilIdle();
        Rect thumb = UITest.BoundsOf(slider.Thumb);
        Point start = new(thumb.X + thumb.Width / 2, thumb.Y + thumb.Height / 2);
        Point end = new(UITest.BoundsOf(slider).Right - 1, start.Y);
        ui.Window.Move(start); ui.Window.Down(start); ui.RunUntilIdle();
        ui.Window.Move(end); ui.RunUntilIdle();
        ui.Window.Up(end); ui.RunUntilIdle();
        Assert.AreEqual(10, value.Value, 0.001);

        slider.Range.SetValue(0);
        ui.RunUntilIdle();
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

    [TestMethod]
    public void DynamicValuesAndRightToLeftLayoutKeepTheHandleInSync()
    {
        Signal<double> value = new(0.25);
        MaterialSliderNode slider = MaterialSlider.Create(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider).Direction(LayoutDirection.RightToLeft), new Size(240, 80));
        float before = UITest.BoundsOf(slider.Thumb).X;
        value.Value = 0.75;
        ui.RunUntilIdle();
        float after = UITest.BoundsOf(slider.Thumb).X;
        Assert.IsTrue(slider.IsRightToLeft);
        Assert.IsTrue(after < before, $"value={slider.Range.Value}, before={before}, after={after}");
    }

    [TestMethod]
    public void SingleSliderRtlDragMovesTheValueWithThePhysicalPointer()
    {
        Signal<double> value = new(0.5);
        MaterialSliderNode slider = MaterialSlider.Create(() => value.Value, v => value.Value = v);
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
        MaterialSliderNode slider = MaterialSlider.Create(() => value.Value, v => value.Value = v);
        using var ui = UITest.Mount(() => Column(slider), new Size(240, 80));
        Point point = UITest.CenterOf(slider.Thumb);
        ui.Window.Move(point); ui.Window.Down(point); ui.RunUntilIdle();

        long bytes = 0;
        for (int pass = 0; pass < 3; pass++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++)
                ui.Window.Frame(TimeSpan.FromMilliseconds(16));
            bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        }

        Assert.AreEqual(0, bytes, "steady frames while the slider is pressed");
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
    public void RangeSliderKeepsThumbsOrderedAndSeparatedAndExposesBothValues()
    {
        Signal<double> start = new(0.25), end = new(0.75);
        MaterialRangeSliderNode slider = MaterialSlider.Range(() => start.Value, v => start.Value = v,
            () => end.Value, v => end.Value = v, 0, 1, 3);
        using var ui = UITest.Mount(() => Column(slider), new Size(240, 80));
        AccessibleElement a = ui.FindAccessible(SemanticRole.Slider, "Start");
        AccessibleElement b = ui.FindAccessible(SemanticRole.Slider, "End");
        Assert.AreEqual(0.25, a.Number, 0.001);
        Assert.AreEqual(0.75, b.Number, 0.001);

        Point startPoint = UITest.CenterOf(slider.StartThumb);
        Point beyondEnd = new(UITest.BoundsOf(slider).Right - 1, startPoint.Y);
        ui.Window.Move(startPoint); ui.Window.Down(startPoint); ui.RunUntilIdle();
        ui.Window.Move(beyondEnd); ui.RunUntilIdle();
        ui.Window.Up(beyondEnd); ui.RunUntilIdle();
        Assert.AreEqual(0.5, start.Value, 0.001);
        Assert.AreEqual(0.75, end.Value, 0.001);

        RangeBehaviour startRange = (RangeBehaviour)slider.StartThumb.SemanticBehaviour!;
        startRange.SetValue(0.9);
        Assert.AreEqual(0.5, start.Value, 0.001);
        Assert.AreEqual(0.75, end.Value, 0.001);
        ((RangeBehaviour)slider.EndThumb.SemanticBehaviour!).SetValue(0.1);
        Assert.AreEqual(0.5, start.Value, 0.001);
        Assert.AreEqual(0.75, end.Value, 0.001);
    }

    [TestMethod]
    public void RangeSliderRtlDragsTheThumbUnderThePointerFromBothSides()
    {
        Signal<double> start = new(0.21), end = new(0.68);
        MaterialRangeSliderNode slider = MaterialSlider.Range(() => start.Value, v => start.Value = v,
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
}
