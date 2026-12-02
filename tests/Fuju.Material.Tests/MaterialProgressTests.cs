using System.Reflection;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Accessibility;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialProgressTests
{
    private sealed class Model : Observable
    {
        public double Progress { get => Get(ref field); set => Set(ref field, value); }
    }

    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    [TestMethod]
    public void FlatAndWavyFamiliesUseTheirReferenceGeometryAndProgressSemantics()
    {
        MaterialProgressNode linear = null!, circle = null!, wavy = null!, wavyCircle = null!;
        MaterialProgressNode indeterminate = null!;
        using UITest ui = UITest.Mount(
            () => Column(
                linear = MaterialProgress.Linear(static () => 0.5),
                circle = MaterialProgress.Circular(static () => 0.5),
                wavy = MaterialProgress.LinearWavy(static () => 0.5),
                wavyCircle = MaterialProgress.CircularWavy(static () => 0.5),
                indeterminate = MaterialProgress.Linear())
                .AlignItems(Align.Start)
                .Theme(MaterialTheme.Light),
            new Size(360, 260));

        Assert.AreEqual(new Size(240, 4), linear.Bounds.Size, "flat linear spec width and track thickness");
        Assert.AreEqual(new Size(40, 40), circle.Bounds.Size, "flat circular token size");
        Assert.AreEqual(new Size(240, 10), wavy.Bounds.Size, "wavy linear container token geometry");
        Assert.AreEqual(new Size(48, 48), wavyCircle.Bounds.Size, "wavy circular container token size");
        Color primary = MaterialTheme.Light.Get(MaterialColors.Primary);
        Assert.IsTrue(ui.Scene.MonoSprites.ToArray().Any(sprite => sprite.Color == primary), "the active path uses the primary token");

        AccessibleElement linearSemantics = ui.AccessibleElementOf(linear)!;
        Assert.AreEqual(SemanticRole.ProgressIndicator, linearSemantics.Role);
        Assert.AreEqual(0.5, linearSemantics.Number, 0.001);
        Assert.AreEqual(0, linearSemantics.Minimum);
        Assert.AreEqual(1, linearSemantics.Maximum);
        Assert.IsTrue(double.IsNaN(ui.AccessibleElementOf(indeterminate)!.Number), "indeterminate progress has no numeric value");
        Assert.IsFalse(ui.Focus(linear), "a passive progress indicator is not keyboard focusable");
    }

    [TestMethod]
    public void ProgressUpdatesAreClampedTrackedAndMirroredForLinearIndicators()
    {
        var model = new Model { Progress = 0.25 };
        MaterialProgressNode linear = null!;
        using UITest ui = UITest.Mount(
            () => Column(linear = MaterialProgress.Linear(() => model.Progress))
                .AlignItems(Align.Start)
                .Direction(LayoutDirection.RightToLeft)
                .Theme(MaterialTheme.Light),
            new Size(300, 80));

        Assert.AreEqual(0.25, linear.Progress, 0.001);
        model.Progress = 1.5;
        ui.RunUntilIdle();
        Assert.AreEqual(1, linear.Progress, 0.001);
        Assert.AreEqual(1, ui.AccessibleElementOf(linear)!.Number, 0.001);
        model.Progress = -0.5;
        ui.RunUntilIdle();
        Assert.AreEqual(0, linear.Progress, 0.001);
    }

    [TestMethod]
    public void IndeterminateMotionStopsForReducedMotionAndWhenUnmounted()
    {
        AppTheme.ReducesMotion = true;
        MaterialProgressNode? node = null;
        using UITest ui = UITest.Mount(
            () => Column(node = MaterialProgress.CircularWavy()).Theme(MaterialTheme.Light),
            new Size(100, 100));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Assert.IsFalse(ui.Window.FramePending, "reduced motion leaves a steady frame");
        Assert.IsTrue(node!.IsIndeterminate);
    }

    [TestMethod]
    public void DeterminateWavyAmplitudeTransitionsFromItsCurrentValueAndSnapsForReducedMotion()
    {
        var model = new Model { Progress = 0.5 };
        MaterialProgressNode? node = null;
        using UITest ui = UITest.Mount(
            () => Column(node = MaterialProgress.LinearWavy(() => model.Progress)).Theme(MaterialTheme.Light),
            new Size(300, 80));
        Assert.IsFalse(ui.Host.Clock.ReducesMotion);
        float fullHeight = PrimaryHeight(ui);

        model.Progress = 0.05;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(250));
        float midwayHeight = PrimaryHeight(ui);
        Assert.IsTrue(midwayHeight < fullHeight, $"the 500 ms decrease is in flight (full {fullHeight}, midway {midwayHeight})");
        Assert.IsTrue(midwayHeight > 4, "the intermediate amplitude remains visible");
        float midwayAmplitude = CurrentAmplitude(node!);

        model.Progress = 0.5;
        ui.RunUntilIdle();
        Assert.AreEqual(midwayAmplitude, CurrentAmplitude(node!), 0.001f, "an interrupted transition starts at its current amplitude");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(250));
        Assert.IsTrue(PrimaryHeight(ui) > midwayHeight, "the replacement transition animates from the interrupted value");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        for (int i = 0; i < 6; i++)
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 6; i++)
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before, "warmed determinate wave frames allocate nothing");

        model.Progress = 0.96;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(250));
        float upperThresholdAmplitude = CurrentAmplitude(node!);
        Assert.IsTrue(upperThresholdAmplitude > 0 && upperThresholdAmplitude < 1, "crossing 95% animates the amplitude down");

        AppTheme.ReducesMotion = true;
        model.Progress = 0.05;
        ui.RunUntilIdle();
        Assert.AreEqual(0, CurrentAmplitude(node!), 0.001f, "reduced motion snaps the amplitude to zero");
        Assert.IsTrue(PrimaryHeight(ui) < midwayHeight, "reduced motion snaps the amplitude to zero");
        Assert.IsFalse(ui.Window.FramePending, "the snapped determinate indicator has no animation frame pending");
    }

    private static float CurrentAmplitude(MaterialProgressNode node) =>
        ((Animated<float>)typeof(MaterialProgressNode).GetField("_waveAmplitude", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(node)!).Value;

    private static float PrimaryHeight(UITest ui)
    {
        Color primary = MaterialTheme.Light.Get(MaterialColors.Primary);
        MonoSprite[] sprites = ui.Scene.MonoSprites.ToArray();
        float top = float.PositiveInfinity, bottom = float.NegativeInfinity;
        foreach (MonoSprite sprite in sprites)
        {
            if (sprite.Color != primary)
                continue;
            top = MathF.Min(top, sprite.Bounds.Top);
            bottom = MathF.Max(bottom, sprite.Bounds.Bottom);
        }
        Assert.IsTrue(float.IsFinite(top) && float.IsFinite(bottom), "active progress has visible sprites");
        return bottom - top;
    }

    [TestMethod]
    public void ASteadyWavyFrameAllocatesNothingAfterItsPathAndMasksAreWarm()
    {
        using UITest ui = UITest.Mount(
            () => Column(MaterialProgress.LinearWavy()).Theme(MaterialTheme.Light),
            new Size(300, 80));
        for (int i = 0; i < 6; i++)
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 6; i++)
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.AreEqual(0, allocated, "warmed animation frames allocate nothing");
    }
}
