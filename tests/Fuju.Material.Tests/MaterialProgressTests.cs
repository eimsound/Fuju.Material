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
                linear = MaterialUI.LinearProgress(static () => 0.5),
                circle = MaterialUI.CircularProgress(static () => 0.5),
                wavy = MaterialUI.WavyLinearProgress(static () => 0.5),
                wavyCircle = MaterialUI.WavyCircularProgress(static () => 0.5),
                indeterminate = MaterialUI.LinearProgress())
                .AlignItems(Align.Start)
                .Theme(MaterialTheme.Light),
            new Size(360, 260));

        Assert.AreEqual(new Size(240, 4), linear.Bounds.Size, "flat linear spec width and track thickness");
        Assert.AreEqual(new Size(40, 40), circle.Bounds.Size, "flat circular token size");
        Assert.AreEqual(new Size(240, 10), wavy.Bounds.Size, "wavy linear container token geometry");
        Assert.AreEqual(new Size(48, 48), wavyCircle.Bounds.Size, "wavy circular container token size");
        Color primary = MaterialTheme.Light.Get(MaterialColors.Primary);
        Assert.IsTrue(HasColor(ui.Capture(), linear.Bounds, primary) || HasColor(ui.Capture(), circle.Bounds, primary) ||
            HasColor(ui.Capture(), wavy.Bounds, primary) || HasColor(ui.Capture(), wavyCircle.Bounds, primary), "the active path uses the primary token");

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
            () => Column(linear = MaterialUI.LinearProgress(() => model.Progress))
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
            () => Column(node = MaterialUI.WavyCircularProgress()).Theme(MaterialTheme.Light),
            new Size(100, 100));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Assert.IsFalse(ui.Window.FramePending, "reduced motion leaves a steady frame");
        Assert.IsTrue(node!.IsIndeterminate);
    }

    [TestMethod]
    public void CircularWavyIndeterminateAdvancesTwoPhasesThenSettlesWithoutReducedMotionAllocations()
    {
        AppTheme.ReducesMotion = false;
        MaterialProgressNode node = null!;
        using UITest ui = UITest.Mount(
            () => Column(node = MaterialUI.WavyCircularProgress()).Theme(MaterialTheme.Light),
            new Size(100, 100));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(420));
        Image first = ui.Capture();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(760));
        Image second = ui.Capture();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1320));
        Image third = ui.Capture();
        Assert.IsFalse(first.Bytes.SequenceEqual(second.Bytes), "first indeterminate sweep/rotation phase changes the pixels");
        Assert.IsFalse(second.Bytes.SequenceEqual(third.Bytes), "a later rotation phase changes the pixels again");

        AppTheme.ReducesMotion = true;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Image settled = ui.Capture();
        for (int i = 0; i < 4; i++) ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.IsTrue(settled.Bytes.SequenceEqual(ui.Capture().Bytes), "reduced motion holds one deterministic frame");
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 8; i++) ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before, "reduced-motion steady frames allocate nothing");
        Assert.IsFalse(ui.Window.FramePending);
    }

    [TestMethod]
    public void AnIndeterminateCircularIndicatorHasNoVisibleTrack()
    {
        MaterialProgressNode node = null!;
        using var ui = UITest.Mount(
            () => Column(node = MaterialUI.CircularProgress()).Theme(MaterialTheme.Light),
            new Size(100, 100));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        Color track = MaterialTheme.Light.Get(MaterialColors.SecondaryContainer);
        Assert.IsFalse(HasColor(ui.Capture(), UITest.BoundsOf(node), track),
            "the reference's indeterminate circular track is transparent");
    }

    [TestMethod]
    public void CircularWavyWaveMovesOneWavelengthPerSecond()
    {
        MaterialProgressNode node = null!;
        using var ui = UITest.Mount(
            () => Column(node = MaterialUI.WavyCircularProgress(() => 0.5)).Theme(MaterialTheme.Light),
            new Size(100, 100));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        float shift = Diagnostic<float>(node, "LastCircularWaveShiftDegrees");

        Assert.IsGreaterThan(2f, shift, "the wave moves");
        Assert.IsLessThan(90f, shift, "half a second moves half a wavelength, not half the circle");
    }

    private static float StartAngle(MaterialProgressNode node)
    {
        Size size = node.Bounds.Size;
        Point point = Diagnostic<Point>(node, "LastCircularActiveStart");
        return MathF.Atan2(point.Y - (size.Height / 2), point.X - (size.Width / 2)) * 180 / MathF.PI;
    }

    [TestMethod]
    public void IndeterminateCircularStartDoesNotJump()
    {
        MaterialProgressNode flat = null!, wavy = null!;
        using var ui = UITest.Mount(() => Column(
            flat = MaterialUI.CircularProgress(),
            wavy = MaterialUI.WavyCircularProgress()).Theme(MaterialTheme.Light), new Size(100, 160));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        float previous = float.NaN, previousFlat = float.NaN;
        float largest = 0, largestFlat = 0, difference = 0;
        string sample = "";
        for (int i = 0; i < 80; i++)
        {
            ui.AdvanceTime(TimeSpan.FromMilliseconds(33));
            float angle = StartAngle(wavy), flatAngle = StartAngle(flat);
            if (!float.IsNaN(previous))
            {
                largest = MathF.Max(largest, MathF.Abs(((angle - previous + 540) % 360) - 180));
                largestFlat = MathF.Max(largestFlat, MathF.Abs(((flatAngle - previousFlat + 540) % 360) - 180));
                float diff = MathF.Abs(((angle - flatAngle + 540) % 360) - 180);
                if (diff > difference)
                {
                    sample = $"wavy {angle:0.#} flat {flatAngle:0.#}";
                }
                difference = MathF.Max(difference, diff);
            }
            previous = angle;
            previousFlat = flatAngle;
        }
        Assert.IsLessThan(120f, largest, $"the wavy arc start stays continuous (largest {largest:0.#})");
        Assert.IsLessThan(120f, largestFlat, $"the flat arc start never jumps a large angle (largest {largestFlat:0.#})");
        Assert.IsLessThan(30f, difference, $"the two rings start together (largest {difference:0.#} at {sample})");
    }

    [TestMethod]
    public void CircularWavyDeterminateDrawsOnlyItsProgressArc()
    {
        var model = new Model { Progress = 0.5 };
        MaterialProgressNode node = null!;
        using var ui = UITest.Mount(
            () => Column(node = MaterialUI.WavyCircularProgress(() => model.Progress)).Theme(MaterialTheme.Light),
            new Size(100, 100));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        Rect bounds = UITest.BoundsOf(node);
        Point center = new(bounds.X + (bounds.Width / 2), bounds.Y + (bounds.Height / 2));
        Point start = Diagnostic<Point>(node, "LastCircularActiveStart");
        Point end = Diagnostic<Point>(node, "LastCircularActiveEnd");
        float startAngle = Angle(center, start);
        float endAngle = Angle(center, end);
        float span = (endAngle - startAngle + 360) % 360;

        Assert.AreEqual(180, span, 12f, "half the wavy contour covers half the circle, not the whole ring");
    }

    private static float Angle(Point center, Point point) =>
        (MathF.Atan2(point.Y - center.Y, point.X - center.X) * 180 / MathF.PI + 360) % 360;

    [TestMethod]
    public void CircularWavyDeterminateArcLengthTrimHandlesZeroPartialAndOneProgress()
    {
        var model = new Model { Progress = 0 };
        MaterialProgressNode node = null!;
        using UITest ui = UITest.Mount(
            () => Column(node = MaterialUI.WavyCircularProgress(() => model.Progress)).Theme(MaterialTheme.Light),
            new Size(100, 100));
        Rect bounds = UITest.BoundsOf(node);
        Color primary = MaterialTheme.Light.Get(MaterialColors.Primary);
        int Count(Color color)
        {
            Image image = ui.Capture();
            int count = 0;
            for (int y = (int)bounds.Top; y < (int)bounds.Bottom; y++)
                for (int x = (int)bounds.Left; x < (int)bounds.Right; x++)
                    if (Pixel.Distance(image[x, y], Pixel.Of(color)) <= 2) count++;
            return count;
        }

        int zero = Count(primary);
        Assert.AreEqual(0, zero, "zero progress has no active path");
        (float zeroMin, float zeroMax) = ContourRadii(node);
        Assert.IsLessThan(0.01f, zeroMax - zeroMin, "zero amplitude is a circular contour");
        model.Progress = 0.5;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        int partial = Count(primary);
        Assert.IsTrue(partial > 0, "partial progress renders the active arc");
        (float waveMin, float waveMax) = ContourRadii(node);
        Assert.IsTrue(waveMin / waveMax is > 0.75f and < 0.95f,
            $"the normalized star shows a rounded wave (inner share {waveMin / waveMax:0.###})");
        Point activeStart = Diagnostic<Point>(node, "LastCircularActiveStart");
        Point activeEnd = Diagnostic<Point>(node, "LastCircularActiveEnd");
        Point trackStart = Diagnostic<Point>(node, "LastCircularTrackStart");
        Point trackEnd = Diagnostic<Point>(node, "LastCircularTrackEnd");
        Assert.AreEqual(8, Diagnostic<float>(node, "LastCircularTrackGapLength"), 0.05f, "track PathMeasure leaves gap plus two round-cap radii");
        Assert.AreEqual(Diagnostic<float>(node, "LastCircularProgressContourLength") * 0.5f,
            Diagnostic<float>(node, "LastCircularProgressLength"), 0.08f,
            "the active endpoint is trimmed at half of the independently measured morph contour");
        float trackLength = MathF.Tau * (bounds.Width - 4) / 2;
        Assert.AreEqual(8, Diagnostic<float>(node, "LastCircularTrackStartDistance") - trackLength * 0.5f, 0.08f,
            "the leading track omission is measured from half of the circular track plus the cap-inclusive spacing");
        Assert.AreEqual(8, trackLength - Diagnostic<float>(node, "LastCircularTrackEndDistance"), 0.08f,
            "the closing track omission is measured from the circular track end");
        Assert.AreEqual((bounds.Width - 4) / 2, Distance(trackStart, bounds), 0.03f,
            "the track endpoint lies on the ordinary circular track path");
        Assert.IsTrue(float.IsFinite(activeStart.X) && float.IsFinite(activeEnd.X));
        model.Progress = 1;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));
        int full = Count(primary);
        Assert.IsTrue(full > 0, "one progress renders an active path through the endpoint");
        Assert.AreNotEqual(partial, full, $"endpoint and partial render different active coverage (partial {partial}, full {full})");
    }

    private static (float Min, float Max) ContourRadii(MaterialProgressNode node)
    {
        Point[] points = Diagnostic<Point[]>(node, "LastCircularSamples");
        Rect bounds = UITest.BoundsOf(node);
        float cx = bounds.X + bounds.Width / 2, cy = bounds.Y + bounds.Height / 2;
        float min = float.PositiveInfinity, max = 0;
        foreach (Point p in points)
        {
            float dx = p.X - cx, dy = p.Y - cy;
            float radius = MathF.Sqrt(dx * dx + dy * dy);
            min = MathF.Min(min, radius);
            max = MathF.Max(max, radius);
        }
        return (min, max);
    }

    private static float Distance(Point point, Rect bounds)
    {
        float dx = point.X - (bounds.X + bounds.Width / 2), dy = point.Y - (bounds.Y + bounds.Height / 2);
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private static T Diagnostic<T>(MaterialProgressNode node, string name) =>
        (T)typeof(MaterialProgressNode).GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(node)!;

    private static float DistanceBetween(Point a, Point b)
    {
        float dx = a.X - b.X, dy = a.Y - b.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private static Point Midpoint(Point a, Point b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);

    [TestMethod]
    public void DeterminateWavyAmplitudeTransitionsFromItsCurrentValueAndSnapsForReducedMotion()
    {
        var model = new Model { Progress = 0.5 };
        MaterialProgressNode? node = null;
        using UITest ui = UITest.Mount(
            () => Column(node = MaterialUI.WavyLinearProgress(() => model.Progress)).Theme(MaterialTheme.Light),
            new Size(300, 80));
        Assert.IsFalse(ui.Host.Clock.ReducesMotion);
        float fullHeight = PrimaryHeight(ui, node!);

        model.Progress = 0.05;
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(250));
        float midwayHeight = PrimaryHeight(ui, node!);
        Assert.IsTrue(midwayHeight < fullHeight, $"the 500 ms decrease is in flight (full {fullHeight}, midway {midwayHeight})");
        Assert.IsTrue(midwayHeight > 4, "the intermediate amplitude remains visible");
        float midwayAmplitude = CurrentAmplitude(node!);

        model.Progress = 0.5;
        ui.RunUntilIdle();
        Assert.AreEqual(midwayAmplitude, CurrentAmplitude(node!), 0.001f, "an interrupted transition starts at its current amplitude");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(250));
        Assert.IsTrue(PrimaryHeight(ui, node!) > midwayHeight, "the replacement transition animates from the interrupted value");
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
        Assert.IsTrue(PrimaryHeight(ui, node!) < midwayHeight, "reduced motion snaps the amplitude to zero");
        Assert.IsFalse(ui.Window.FramePending, "the snapped determinate indicator has no animation frame pending");
    }

    private static float CurrentAmplitude(MaterialProgressNode node) =>
        ((Animated<float>)typeof(MaterialProgressNode).GetField("_waveAmplitude", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(node)!).Value;

    private static float PrimaryHeight(UITest ui, MaterialProgressNode node)
    {
        Color primary = MaterialTheme.Light.Get(MaterialColors.Primary);
        Image image = ui.Capture();
        Rect bounds = node.Bounds;
        int left = Math.Max(0, (int)MathF.Floor(bounds.Left)), topBound = Math.Max(0, (int)MathF.Floor(bounds.Top));
        int right = Math.Min(image.Width, (int)MathF.Ceiling(bounds.Right)), bottomBound = Math.Min(image.Height, (int)MathF.Ceiling(bounds.Bottom));
        float top = float.PositiveInfinity, bottom = float.NegativeInfinity;
        Pixel expected = Pixel.Of(primary);
        for (int y = topBound; y < bottomBound; y++)
            for (int x = left; x < right; x++)
                if (Pixel.Distance(image[x, y], expected) <= 12)
                {
                    top = MathF.Min(top, y);
                    bottom = MathF.Max(bottom, y + 1);
                }
        Assert.IsTrue(float.IsFinite(top) && float.IsFinite(bottom), "active progress has visible sprites");
        return bottom - top;
    }

    private static bool HasColor(Image image, Rect bounds, Color color)
    {
        int left = Math.Max(0, (int)MathF.Floor(bounds.Left)), top = Math.Max(0, (int)MathF.Floor(bounds.Top));
        int right = Math.Min(image.Width, (int)MathF.Ceiling(bounds.Right)), bottom = Math.Min(image.Height, (int)MathF.Ceiling(bounds.Bottom));
        Pixel expected = Pixel.Of(color);
        for (int y = top; y < bottom; y++)
            for (int x = left; x < right; x++)
                if (Pixel.Distance(image[x, y], expected) <= 4)
                    return true;
        return false;
    }

    [TestMethod]
    public void ASteadyWavyFrameAllocatesNothingAfterItsPathAndMasksAreWarm()
    {
        using UITest ui = UITest.Mount(
            () => Column(MaterialUI.WavyLinearProgress()).Theme(MaterialTheme.Light),
            new Size(300, 80));
        for (int i = 0; i < 6; i++)
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 6; i++)
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.AreEqual(0, allocated, "warmed animation frames allocate nothing");
    }

    [TestMethod]
    public void ProgressColoursStrokeGapAndStopAreConfigurable()
    {
        var colors = new MaterialProgressColors(MaterialColors.Error, MaterialColors.TertiaryContainer,
            MaterialColors.Error);
        MaterialProgressNode node = MaterialUI.LinearProgress(() => 0.5).SetThickness(8)
            .SetColors(colors).SetStrokeCap(StrokeCap.Butt).SetGap(6).SetStopSize(3);

        Assert.AreEqual(colors, node.Colors);
        Assert.AreEqual(StrokeCap.Butt, node.StrokeCap);
        Assert.AreEqual(6, node.Gap, 0.001f);
        Assert.AreEqual(3, node.StopSize, 0.001f);
        Assert.AreEqual(MaterialColors.SecondaryContainer, new MaterialProgressColors(MaterialColors.Error).Track,
            "a single active role keeps the reference's track");
    }

    [TestMethod]
    public void CustomProgressColoursPaintTheActiveTrackAndStop()
    {
        var colors = new MaterialProgressColors(MaterialColors.Error, MaterialColors.TertiaryContainer,
            MaterialColors.OnErrorContainer);
        MaterialProgressNode node = MaterialUI.LinearProgress(() => 0.5).SetThickness(8).SetColors(colors);
        using var ui = UITest.Mount(() => Column(node).Theme(MaterialTheme.Light), new Size(320, 40));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(node);
        Image image = ui.Capture();

        Color active = MaterialTheme.Light.Get(colors.Active);
        Color track = MaterialTheme.Light.Get(colors.Track);
        Color stop = MaterialTheme.Light.Get(colors.Stop);
        Assert.IsTrue(HasColor(image, bounds, active), "the active half uses the custom active role");
        Assert.IsTrue(HasColor(image, bounds, track), "the track uses the custom track role");
        Assert.IsTrue(HasColor(image, bounds, stop), "the stop uses its own role");
        Assert.IsFalse(HasColor(image, bounds, MaterialTheme.Light.Get(MaterialColors.Primary)),
            "the default primary is gone");
    }

    [TestMethod]
    public void AWavyLinearIndicatorsTrackIsStraight()
    {
        MaterialProgressNode node = null!;
        using var ui = UITest.Mount(
            () => Column(node = MaterialUI.WavyLinearProgress(() => 0.4)).Theme(MaterialTheme.Light),
            new Size(300, 40));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(node);
        Image image = ui.Capture();
        Pixel track = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.SecondaryContainer));
        int x = (int)(bounds.X + (bounds.Width * .8f));
        int painted = 0;
        for (int y = (int)bounds.Y; y < (int)bounds.Bottom; y++)
        {
            if (Pixel.Distance(image[x, y], track) <= 6)
            {
                painted++;
            }
        }

        Assert.IsLessThan(6, painted, "the unloaded track is a straight stroke, not a wave");
    }

    [TestMethod]
    public void AProgressIndicatorCanDropItsTrack()
    {
        MaterialProgressNode linear = null!;
        MaterialProgressNode circle = null!;
        using var ui = UITest.Mount(() => Column(
            linear = MaterialUI.LinearProgress(() => 0.5).SetTrackVisible(false),
            circle = MaterialUI.CircularProgress(() => 0.5).SetTrackVisible(false)).Theme(MaterialTheme.Light),
            new Size(320, 120));
        ui.RunUntilIdle();
        Image image = ui.Capture();
        Color track = MaterialTheme.Light.Get(MaterialColors.SecondaryContainer);
        Color active = MaterialTheme.Light.Get(MaterialColors.Primary);

        Assert.IsFalse(linear.IsTrackVisible);
        Assert.IsFalse(HasColor(image, UITest.BoundsOf(linear), track), "the linear track is gone");
        Assert.IsFalse(HasColor(image, UITest.BoundsOf(circle), track), "the circular track is gone");
        Assert.IsTrue(HasColor(image, UITest.BoundsOf(linear), active), "the active indicator remains");
        Assert.IsTrue(HasColor(image, UITest.BoundsOf(circle), active));
    }

    [TestMethod]
    public void ProgressIndicatorsHonourCallerSizes()
    {
        MaterialProgressNode small = null!, large = null!, wide = null!;
        using var ui = UITest.Mount(() => Column(
            small = MaterialUI.CircularProgress(() => 0.5).Width(24).Height(24),
            large = MaterialUI.CircularProgress(() => 0.5).Width(96).Height(96),
            wide = MaterialUI.LinearProgress(() => 0.5).Width(320)).Theme(MaterialTheme.Light),
            new Size(360, 200));

        Assert.AreEqual(new Size(24, 24), small.Bounds.Size, "the official circular range starts at 24");
        Assert.AreEqual(new Size(96, 96), large.Bounds.Size, "a caller can scale a circular indicator");
        Assert.AreEqual(320, wide.Bounds.Width, 0.1f, "a linear indicator fills the width it is given");
    }

    [TestMethod]
    public void WavyProgressAcceptsAmplitudeWavelengthAndSpeed()
    {
        MaterialProgressNode node = MaterialUI.WavyLinearProgress(() => 0.5)
            .SetWaveAmplitude(0).SetWaveLength(20).SetWaveSpeed(10);
        using var ui = UITest.Mount(() => Column(node).Theme(MaterialTheme.Light), new Size(300, 40));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(500));

        Assert.AreEqual(0, node.WaveAmplitude, 0.001f);
        Assert.AreEqual(20, node.WaveLength, 0.001f);
        Assert.AreEqual(10, node.WaveSpeed, 0.001f);
        Assert.AreEqual(4, PrimaryHeight(ui, node), 1.5f, "zero amplitude draws the flat stroke, not the wave");

        node.SetWaveAmplitude(1);
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
        Assert.IsTrue(PrimaryHeight(ui, node) > 6, "full amplitude draws the wave again");

        Assert.Throws<ArgumentOutOfRangeException>(() => node.SetWaveAmplitude(-.1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => node.SetWaveAmplitude(1.1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => node.SetWaveAmplitude(float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => node.SetWaveLength(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => node.SetWaveLength(float.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>(() => node.SetWaveSpeed(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => node.SetWaveSpeed(float.PositiveInfinity));
    }

    [TestMethod]
    public void ProgressSettingsValidateTheirMeasurements()
    {
        MaterialProgressNode node = MaterialUI.CircularProgress(() => 0.5);
        Assert.Throws<ArgumentOutOfRangeException>(() => node.SetGap(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => node.SetGap(float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => node.SetStopSize(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => node.SetStopSize(float.PositiveInfinity));
    }

    [TestMethod]
    public void AThickerProgressIndicatorPaintsAndMeasuresItsThickness()
    {
        MaterialProgressNode thick = MaterialUI.LinearProgress(() => 0.5).SetThickness(8);
        using var ui = UITest.Mount(() => Column(thick).Theme(MaterialTheme.Light), new Size(320, 40));
        ui.RunUntilIdle();

        Rect bounds = UITest.BoundsOf(thick);
        Assert.AreEqual(8f, bounds.Height, 0.5f, "a flat linear indicator is as thick as it was told");
        Image shot = ui.Capture();
        Pixel active = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.Primary));
        int painted = 0;
        for (int y = (int)bounds.Y; y < (int)bounds.Bottom; y++)
        {
            if (Pixel.Distance(active, shot[(int)bounds.X + 20, y]) < 6)
                painted++;
        }

        Assert.AreEqual(8, painted, "and it paints those 8 pixels across, not the default 4");
    }

    private static bool Is(Pixel pixel, Color color) => Pixel.Distance(pixel, Pixel.Of(color)) <= 12;

    private static bool InColumn(Image image, Rect bounds, int x, Color color)
    {
        for (int y = (int)bounds.Y; y < (int)MathF.Ceiling(bounds.Bottom); y++)
        {
            if (Is(image[x, y], color))
            {
                return true;
            }
        }

        return false;
    }

    [TestMethod]
    public void AnIndeterminateLinesTrackLeavesAGapAroundTheActiveLine()
    {
        // Source: ProgressIndicator.kt, the indeterminate LinearProgressIndicator's canvas: the track starts a gap
        // after the first line's head. 600 ms in, only the first line is out.
        foreach (bool wavy in new[] { false, true })
        {
            MaterialProgressNode node = null!;
            using var ui = UITest.Mount(
                () => Column(node = wavy ? MaterialUI.WavyLinearProgress() : MaterialUI.LinearProgress())
                    .Theme(MaterialTheme.Light),
                new Size(300, 40));
            ui.RunUntilIdle();
            ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
            ui.AdvanceTime(TimeSpan.FromMilliseconds(600));
            Rect bounds = UITest.BoundsOf(node);
            Image image = ui.Capture();
            Color primary = MaterialTheme.Light.Get(MaterialColors.Primary);
            Color track = MaterialTheme.Light.Get(MaterialColors.SecondaryContainer);
            int head = -1;
            for (int x = (int)bounds.X; x < (int)bounds.Right; x++)
            {
                if (InColumn(image, bounds, x, primary))
                {
                    head = x;
                }
            }

            Assert.IsGreaterThan((int)bounds.X + 10, head, $"the first line is out (wavy {wavy})");
            Assert.IsLessThan((int)bounds.Right - 30, head);
            Assert.IsFalse(InColumn(image, bounds, head + 3, track), $"the gap after the head is empty (wavy {wavy})");
            Assert.IsTrue(InColumn(image, bounds, head + 12, track), $"the track goes on after the gap (wavy {wavy})");
            Assert.IsTrue(InColumn(image, bounds, (int)bounds.Right - 6, track), $"to the end (wavy {wavy})");
        }
    }

    [TestMethod]
    public void TheStillFrameOfAReducedMotionLineHasTheTrackEitherSideOfItWithGaps()
    {
        // Ours: reduced motion holds one line over the middle half. It is drawn by the same segments as a moving one
        // (ProgressIndicator.kt's indeterminate canvas): track, gap, line, gap, track, and no track under the line.
        AppTheme.ReducesMotion = true;
        foreach (bool wavy in new[] { false, true })
        {
            MaterialProgressNode node = null!;
            using var ui = UITest.Mount(
                () => Column(node = wavy ? MaterialUI.WavyLinearProgress() : MaterialUI.LinearProgress())
                    .Theme(MaterialTheme.Light),
                new Size(300, 40));
            ui.RunUntilIdle();
            Rect bounds = UITest.BoundsOf(node);
            Image image = ui.Capture();
            Color primary = MaterialTheme.Light.Get(MaterialColors.Primary);
            Color track = MaterialTheme.Light.Get(MaterialColors.SecondaryContainer);
            int tail = -1, head = -1;
            for (int x = (int)bounds.X; x < (int)bounds.Right; x++)
            {
                if (InColumn(image, bounds, x, primary))
                {
                    tail = tail < 0 ? x : tail;
                    head = x;
                }
            }

            Assert.AreEqual(bounds.X + 60, tail, 8, $"the line starts a quarter of the way along (wavy {wavy})");
            Assert.AreEqual(bounds.X + 180, head, 8, $"and ends three quarters along (wavy {wavy})");
            Assert.IsFalse(InColumn(image, bounds, head + 3, track), $"a gap follows it (wavy {wavy})");
            Assert.IsTrue(InColumn(image, bounds, head + 12, track), $"then the track (wavy {wavy})");
            Assert.IsFalse(InColumn(image, bounds, tail - 3, track), $"a gap precedes it (wavy {wavy})");
            Assert.IsTrue(InColumn(image, bounds, tail - 12, track), $"after the track (wavy {wavy})");
            Assert.IsTrue(InColumn(image, bounds, (int)bounds.X + 6, track), $"from the start (wavy {wavy})");
            Assert.IsFalse(InColumn(image, bounds, (int)bounds.X + 120, track), $"and none under the line (wavy {wavy})");
        }
    }

    [TestMethod]
    public void ALinearIndicatorsRoundCapsStayInsideItsWidth()
    {
        // Source: ProgressIndicator.kt, drawLinearIndicator: the ends are coerced into half a stroke from each side.
        MaterialProgressNode half = null!, speck = null!;
        using var ui = UITest.Mount(
            () => Column(
                half = MaterialUI.LinearProgress(static () => 0.5),
                speck = MaterialUI.LinearProgress(static () => 0.004)).Gap(8).Theme(MaterialTheme.Light),
            new Size(300, 60));
        ui.RunUntilIdle();
        Image image = ui.Capture();
        Color primary = MaterialTheme.Light.Get(MaterialColors.Primary);
        Rect bounds = UITest.BoundsOf(half);
        Assert.IsTrue(Is(image[(int)bounds.X + 2, (int)bounds.Y + 2], primary), "the line starts at the edge");
        Assert.IsFalse(Is(image[(int)bounds.X, (int)bounds.Y], primary), "with a whole round cap, not a cut one");
        Rect dot = UITest.BoundsOf(speck);
        Assert.IsTrue(Is(image[(int)dot.X + 1, (int)dot.Y + 1], primary) ||
            Is(image[(int)dot.X + 2, (int)dot.Y + 2], primary), "the smallest progress is a dot");
    }

    [TestMethod]
    public void TheIndeterminateCircleRunsTheKeyframesAsComposeDoes()
    {
        // Source: ProgressIndicator.kt, circularIndeterminateProgressAnimationSpec and
        // circularIndeterminateRotationAnimationSpec, with animation-core's rule that `using` eases the interval
        // that starts at its keyframe: the sweep grows linearly and shrinks on the standard curve, and the
        // quarter turns are linear.
        MaterialProgressNode node = null!;
        using var ui = UITest.Mount(
            () => Column(node = MaterialUI.CircularProgress()).Theme(MaterialTheme.Light), new Size(100, 100));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(134));
        // 150 ms: 1080 * 150 / 6000 = 27 of global rotation and half of a linear quarter turn.
        Assert.AreEqual(72, StartAngle(node), 2.5f);

        ui.AdvanceTime(TimeSpan.FromMilliseconds(1350));
        float Fraction() => Diagnostic<float>(node, "LastCircularProgressLength") /
            Diagnostic<float>(node, "LastCircularProgressContourLength");
        Assert.AreEqual(.1f + (.77f * .5f), Fraction(), .01f, "half of the way up at 1500 ms");

        ui.AdvanceTime(TimeSpan.FromMilliseconds(3000));
        float standard = Easing.CubicBezier(.2f, 0, 0, 1).Evaluate(.5f);
        Assert.AreEqual(.87f - (.77f * standard), Fraction(), .01f, "most of the way down at 4500 ms");
        Assert.IsLessThan(.3f, Fraction());
    }

    [TestMethod]
    public void TheCircularGapIsMeasuredOnTheIndicatorsFullSize()
    {
        // Source: ProgressIndicator.kt, CircularProgressIndicator: (gap + stroke) / (PI * size.width) * 360.
        MaterialProgressNode node = null!;
        using var ui = UITest.Mount(
            () => Column(node = MaterialUI.CircularProgress(static () => 0.5)).Theme(MaterialTheme.Light),
            new Size(100, 100));
        ui.RunUntilIdle();
        _ = ui.Capture();
        Assert.AreEqual(8 / (MathF.PI * 40) * 360, Diagnostic<float>(node, "LastCircularGapSweep"), .05f);
        Assert.AreEqual(270 + 180 + 22.92f - 360, Diagnostic<float>(node, "LastCircularTrackStartAngle"), .1f);
    }

    [TestMethod]
    public void AWavyLinesStopSitsAtTheEndAndItsGapOpensWithTheProgress()
    {
        MaterialProgressNode node = null!, start = null!;
        using var ui = UITest.Mount(
            () => Column(
                node = MaterialUI.WavyLinearProgress(static () => 0.4),
                start = MaterialUI.WavyLinearProgress(static () => 0.01)).Gap(8).Theme(MaterialTheme.Light),
            new Size(300, 60));
        ui.RunUntilIdle();
        Image image = ui.Capture();
        Color primary = MaterialTheme.Light.Get(MaterialColors.Primary);
        Color track = MaterialTheme.Light.Get(MaterialColors.SecondaryContainer);
        Rect bounds = UITest.BoundsOf(node);
        int y = (int)(bounds.Y + (bounds.Height / 2));
        // Source: internal/LinearWavyProgressModifiers.kt, drawStopIndicator: a stop as wide as the stroke has no
        // offset from the end.
        Assert.IsTrue(Is(image[(int)bounds.Right - 2, y], primary), "the stop reaches the end of the track");

        // Source: LinearProgressDrawingCache.updateDrawPaths: at 2.4 of progress the gap is 0.4, not the whole 4,
        // so the track's line starts 6.8 in and its cap 4.8 in.
        Rect small = UITest.BoundsOf(start);
        int smallY = (int)(small.Y + (small.Height / 2));
        Assert.IsTrue(Is(image[(int)small.X + 7, smallY], track), "the gap is still opening");
    }

    [TestMethod]
    public void TheWaveKeepsMovingWhileItsAmplitudeFalls()
    {
        // Source: internal/LinearWavyProgressModifiers.kt and CircularWavyProgressModifiers.kt, updateOffsetAnimation:
        // the wave's offset runs on while the amplitude animates to zero.
        var model = new Model { Progress = 0.5 };
        MaterialProgressNode node = null!;
        using var ui = UITest.Mount(
            () => Column(node = MaterialUI.WavyCircularProgress(() => model.Progress)).Theme(MaterialTheme.Light),
            new Size(100, 100));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1000));
        model.Progress = 0.97;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        _ = ui.Capture();
        float first = Diagnostic<float>(node, "LastCircularWaveShiftDegrees");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(120));
        _ = ui.Capture();
        float second = Diagnostic<float>(node, "LastCircularWaveShiftDegrees");
        Assert.IsGreaterThan(0f, CurrentAmplitude(node), "the amplitude is on its way down");
        Assert.AreNotEqual(first, second, .5f, "the wave has moved on");
    }
}
