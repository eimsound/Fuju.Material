using System.Reflection;
using Fuju.Accessibility;
using Fuju.Testing;
using Fuju.Graphics;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

[TestClass]
public sealed class MaterialLoadingIndicatorTests
{
    private sealed class Model : Observable
    {
        public double Progress { get => Get(ref field); set => Set(ref field, value); }
    }

    [TestMethod]
    public void FourVariantsUse48SquareContainerAndExposeProgressSemantics()
    {
        var model = new Model { Progress = .4 };
        MaterialLoadingIndicatorNode a = null!, b = null!, c = null!, d = null!;
        using UITest ui = UITest.Mount(() => Stack(
            a = MaterialUI.DeterminateLoadingIndicator(() => model.Progress),
            b = MaterialUI.ContainedDeterminateLoadingIndicator(() => model.Progress),
            c = MaterialUI.IndeterminateLoadingIndicator(),
            d = MaterialUI.ContainedIndeterminateLoadingIndicator()).Theme(MaterialTheme.Light), new Size(220, 240));
        Assert.AreEqual(new Size(48, 48), a.Bounds.Size);
        Assert.AreEqual(new Size(48, 48), b.Bounds.Size);
        Assert.AreEqual(a.Bounds.Left + 24, b.Bounds.Left + 24, .001);
        Assert.AreEqual(a.Bounds.Top + 24, b.Bounds.Top + 24, .001);
        AccessibleElement sem = ui.AccessibleElementOf(a)!;
        Assert.AreEqual(SemanticRole.ProgressIndicator, sem.Role);
        Assert.AreEqual("Loading", sem.Name);
        Assert.AreEqual(.4, sem.Number, .001);
        Assert.IsTrue(double.IsNaN(ui.AccessibleElementOf(c)!.Number));
    }

    [TestMethod]
    public void AContainedLoadingIndicatorCanTakeACustomContainerShape()
    {
        MaterialLoadingIndicatorNode round = null!, square = null!;
        using var ui = UITest.Mount(() => Row(
            round = MaterialUI.ContainedDeterminateLoadingIndicator(() => .5),
            square = MaterialUI.ContainedDeterminateLoadingIndicator(() => .5)
                .SetContainerShape(MaterialShapes.Square)).Gap(24).Theme(MaterialTheme.Light),
            new Size(160, 80));
        ui.RunUntilIdle();
        Image image = ui.Capture();
        Color container = MaterialTheme.Light.Get(MaterialColors.PrimaryContainer);

        Rect roundBounds = UITest.BoundsOf(round), squareBounds = UITest.BoundsOf(square);
        int Count(Rect bounds)
        {
            int count = 0;
            for (int y = (int)bounds.Top; y < (int)bounds.Bottom; y++)
                for (int x = (int)bounds.Left; x < (int)bounds.Right; x++)
                    if (Pixel.Distance(image[x, y], Pixel.Of(container)) <= 10) count++;
            return count;
        }

        Assert.AreSame(MaterialShapes.Square, square.ContainerShape);
        Assert.IsGreaterThan(Count(roundBounds), Count(squareBounds),
            "the square container covers the corners the circle leaves");
    }

    [TestMethod]
    public void LoadingIndicatorsScaleToTheCallersSize()
    {
        MaterialLoadingIndicatorNode small = null!, large = null!;
        using var ui = UITest.Mount(() => Row(
            small = MaterialUI.ContainedDeterminateLoadingIndicator(() => .5).Width(24).Height(24),
            large = MaterialUI.ContainedDeterminateLoadingIndicator(() => .5).Width(96).Height(96)).Gap(16)
            .Theme(MaterialTheme.Light), new Size(160, 120));

        Assert.AreEqual(new Size(24, 24), small.Bounds.Size, "the official loading range starts at 24");
        Assert.AreEqual(new Size(96, 96), large.Bounds.Size, "a caller can scale the container");
        Assert.IsTrue(HasColor(ui.Capture(), UITest.BoundsOf(large),
            MaterialTheme.Light.Get(MaterialColors.PrimaryContainer)), "the scaled container still paints its role");
    }

    [TestMethod]
    public void CustomLoadingColorsReplaceTheDefaultRoles()
    {
        var colors = new MaterialLoadingIndicatorColors(MaterialColors.OnTertiaryContainer,
            MaterialColors.TertiaryContainer, MaterialColors.OnTertiaryContainer);
        MaterialLoadingIndicatorNode node = null!;
        using var ui = UITest.Mount(
            () => Column(node = MaterialUI.ContainedDeterminateLoadingIndicator(() => 1)
                .SetColors(colors)).Theme(MaterialTheme.Light),
            new Size(80, 80));
        ui.RunUntilIdle();
        Rect bounds = UITest.BoundsOf(node);
        Image image = ui.Capture();

        Assert.AreEqual(colors, node.Colors);
        Assert.IsTrue(HasColor(image, bounds, MaterialTheme.Light.Get(colors.Container)),
            "the container uses the custom container role");
        Assert.IsTrue(HasColor(image, bounds, MaterialTheme.Light.Get(colors.OnContainer)),
            "the shape uses the custom on-container role");
        Assert.IsFalse(HasColor(image, bounds, MaterialTheme.Light.Get(MaterialColors.PrimaryContainer)),
            "the default container role is gone");
        Assert.AreEqual(MaterialColors.PrimaryContainer,
            new MaterialLoadingIndicatorColors(MaterialColors.Error).Container,
            "a single indicator role keeps the default contained roles");
    }

    [TestMethod]
    public void DeterminateInputUpdatesAndClampsProgress()
    {
        var model = new Model { Progress = .2 };
        MaterialLoadingIndicatorNode node = null!;
        using UITest ui = UITest.Mount(() => Column(node = MaterialUI.DeterminateLoadingIndicator(() => model.Progress)).Theme(MaterialTheme.Dark), new Size(100, 80));
        model.Progress = 1.4;
        ui.RunUntilIdle();
        Assert.AreEqual(1, node.Progress, .001);
        Assert.AreEqual(1, ui.AccessibleElementOf(node)!.Number, .001);
    }

    [TestMethod]
    public void DeterminateEndpointFramesRenderTheMaterialCircleAndSoftBurstContours()
    {
        var model = new Model { Progress = 0 };
        MaterialLoadingIndicatorNode node = null!;
        using UITest ui = UITest.Mount(
            () => Column(node = MaterialUI.ContainedDeterminateLoadingIndicator(() => model.Progress)).Theme(MaterialTheme.Light),
            new Size(80, 80));
        Image circle = ui.Capture();
        model.Progress = 1; ui.RunUntilIdle();
        Image burst = ui.Capture();
        Assert.IsGreaterThan(0, ImageComparison.Compare(circle, burst, 0).DifferentPixels, "the source's progress endpoints have different contours");
        Assert.AreEqual(1, ui.AccessibleElementOf(node)!.Number, .001);
    }

    [TestMethod]
    public void ContainedStyleUsesThemeContainerAndForegroundColors()
    {
        foreach (Theme theme in new[] { MaterialTheme.Light, MaterialTheme.Dark, MaterialTheme.HighContrast })
        {
            MaterialLoadingIndicatorNode node = null!;
            using UITest ui = UITest.Mount(
                () => node = MaterialUI.ContainedDeterminateLoadingIndicator(static () => .5).Theme(theme),
                new Size(80, 80));
            Image image = ui.Capture();
            Rect bounds = node.Bounds;
            Assert.IsTrue(HasColor(image, bounds, theme.Get(MaterialColors.PrimaryContainer)), $"{theme} container color is painted");
            Assert.IsTrue(HasColor(image, bounds, theme.Get(MaterialColors.OnPrimaryContainer)), $"{theme} indicator color is painted");
        }
    }

    [TestMethod]
    public void SourceProfilesAreTheShapeFamily()
    {
        foreach (MaterialPolygon shape in MaterialLoadingIndicator.DefaultShapes)
        {
            Assert.IsTrue(shape.Cubics.Count >= 3, "every default shape has an outline");
            Assert.IsTrue(float.IsFinite(shape.MaxRadius) && shape.MaxRadius > 0, "and a size to scale from");
        }

        Assert.AreEqual(7, MaterialLoadingIndicator.DefaultShapes.Count, "the reference's looping sequence");
        Assert.AreEqual(2, MaterialLoadingIndicator.DefaultDeterminateShapes.Count, "and its determinate pair");
    }

    [TestMethod]
    public void HighContrastRtlAndConstrainedWindowKeepTheIndicatorInsideItsBounds()
    {
        MaterialLoadingIndicatorNode node = null!;
        using UITest ui = UITest.Mount(() => Stack(node = MaterialUI.ContainedDeterminateLoadingIndicator(static () => .6))
            .Width(20).Height(14).Direction(LayoutDirection.RightToLeft).Theme(MaterialTheme.HighContrast), new Size(20, 14));
        Assert.AreEqual(new Size(20, 14), node.Bounds.Size);
        Image frame = ui.Capture();
        Assert.IsTrue(frame[10, 7].A > 0, "the scaled contained indicator paints within a tiny RTL viewport");
        Assert.AreEqual(SemanticRole.ProgressIndicator, ui.AccessibleElementOf(node)!.Role);
    }

    [TestMethod]
    public void ConditionalUnmountStopsClockAndRemountRestartsIt()
    {
        var visible = new Signal<bool>(true);
        MaterialLoadingIndicatorNode node = null!;
        using UITest ui = UITest.Mount(
            () => Column(Show(() => visible.Value,
                () => node = MaterialUI.IndeterminateLoadingIndicator(),
                () => Text("Hidden")).Theme(MaterialTheme.Light)),
            new Size(100, 100));
        Assert.IsTrue(ui.Host.Clock.IsAnimating(node));
        visible.Value = false;
        ui.RunUntilIdle();
        Assert.IsFalse(ui.Host.Clock.IsAnimating(node), "conditional unmount unregisters the animation");
        visible.Value = true;
        ui.RunUntilIdle();
        Assert.IsTrue(ui.Host.Clock.IsAnimating(node), "a remounted indicator starts a fresh animation");
    }

    [TestMethod]
    public void IndeterminateMorphEvolvesAndReducedMotionSettles()
    {
        MaterialLoadingIndicatorNode node = null!;
        using UITest ui = UITest.Mount(
            () => Column(node = MaterialUI.ContainedIndeterminateLoadingIndicator()).Theme(MaterialTheme.Light),
            new Size(100, 100));
        Rect bounds = node.Bounds;
        Image initialFrame = ui.Capture();
        Assert.IsTrue(HasColor(initialFrame, bounds, MaterialTheme.Light.Get(MaterialColors.OnPrimaryContainer)), "the active shape is painted over the container");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(50));
        double first = node.MorphFraction;
        Image firstFrame = ui.Capture();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        double second = node.MorphFraction;
        Image secondFrame = ui.Capture();
        Assert.AreNotEqual(first, second);
        ImageDifference difference = ImageComparison.Compare(firstFrame, secondFrame, 0);
        Assert.IsGreaterThan(0, difference.DifferentPixels,
            $"two intermediate morph frames visibly differ ({first:F3} to {second:F3}; {difference.Describe()})");
        ui.Dispose();
        Assert.IsFalse(ui.Host.Clock.IsAnimating(node), "disposing the node unregisters its animation");

        AppTheme.ReducesMotion = true;
        using UITest reduced = UITest.Mount(
            () => Column(MaterialUI.IndeterminateLoadingIndicator()).Theme(MaterialTheme.Light),
            new Size(100, 100));
        Image stable = reduced.Capture();
        reduced.AdvanceTime(TimeSpan.FromMilliseconds(250));
        Assert.AreEqual(0, ImageComparison.Compare(stable, reduced.Capture(), 0).DifferentPixels, "reduced motion holds a recognizable shape steady");
        Assert.IsFalse(reduced.Window.FramePending);
    }

    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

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
    public void TheShapeIsCentredInTheIndicatorWhateverItsOwnMiddleIs()
    {
        // Source: LoadingIndicator.kt, processPath: each frame is moved so the middle of its bounds is the middle of the
        // box, and the canvas is then turned about the middle of the box. A frame that has not turned, or has turned
        // half way round, is therefore centred whatever the shape's own middle is.
        (string Name, IReadOnlyList<MaterialPolygon> Shapes)[] sequences =
        [
            ("pentagon", [MaterialShapes.Pentagon, MaterialShapes.Pentagon]),
            ("pentagon and heart", [MaterialShapes.Pentagon, MaterialShapes.Heart]),
            ("the reference's loop", MaterialLoadingIndicator.DefaultShapes),
        ];

        foreach ((string name, IReadOnlyList<MaterialPolygon> shapes) in sequences)
        {
            foreach (float progress in new[] { 0f, 1f })
            {
                (float x, float y) = InkCentre(shapes, progress);
                Assert.AreEqual(0, x, 1f, $"{name} is centred across the indicator at {progress}");
                Assert.AreEqual(0, y, 1f, $"{name} is centred down the indicator at {progress}");
            }
        }

        // Nothing centres the frame again after the turn: a pentagon, whose bounds are not centred on the point it
        // turns about, sits off the middle while it is part of the way round.
        (_, float turnedY) = InkCentre([MaterialShapes.Pentagon, MaterialShapes.Pentagon], .75f);
        Assert.IsGreaterThan(1f, MathF.Abs(turnedY), "a turned pentagon is where the turn leaves it");
    }

    private static (float X, float Y) InkCentre(IReadOnlyList<MaterialPolygon> shapes, float progress)
    {
        MaterialLoadingIndicatorNode node = null!;
        using UITest ui = UITest.Mount(
            () => Stack(node = MaterialUI.DeterminateLoadingIndicator(() => progress, "Loading", shapes))
                .Theme(MaterialTheme.Light),
            new Size(80, 80));
        (float Left, float Top, float Right, float Bottom) ink = Ink(ui.Capture(), node.Bounds);
        Rect bounds = node.Bounds;
        return (((ink.Left + ink.Right + 1) / 2) - (bounds.X + (bounds.Width / 2)),
            ((ink.Top + ink.Bottom + 1) / 2) - (bounds.Y + (bounds.Height / 2)));
    }

    [TestMethod]
    public void TheDefaultContainerIsAFullyRoundedBox()
    {
        // Source: LoadingIndicatorTokens.kt, ContainerShape = CornerFull.
        MaterialLoadingIndicatorNode node = null!;
        using var ui = UITest.Mount(
            () => Column(node = MaterialUI.ContainedDeterminateLoadingIndicator(() => .5).Width(96).Height(48))
                .AlignItems(Align.Start).Theme(MaterialTheme.Light),
            new Size(120, 80));
        Rect bounds = UITest.BoundsOf(node);
        Image image = ui.Capture();
        Pixel container = Pixel.Of(MaterialTheme.Light.Get(MaterialColors.PrimaryContainer));
        int y = (int)(bounds.Y + 24);
        Assert.IsLessThanOrEqualTo(10, Pixel.Distance(image[(int)bounds.X + 4, y], container), "the container reaches the box's ends");
        Assert.IsLessThanOrEqualTo(10, Pixel.Distance(image[(int)bounds.Right - 5, y], container));
        Assert.IsGreaterThan(10, Pixel.Distance(image[(int)bounds.X + 2, (int)bounds.Y + 2], container), "and its corners are round");
    }

    [TestMethod]
    public void TheMorphSpringOvershootsAndEndsWhereItsEstimatedDurationDoes()
    {
        // Source: LoadingIndicator.kt, LoadingIndicatorImpl: spring(0.6, 200, visibilityThreshold 0.1) estimated by
        // animation-core's SpringEstimation.kt ends 297 ms in, while the value is past 1; the raw value is drawn.
        MaterialLoadingIndicatorNode node = null!;
        using UITest ui = UITest.Mount(
            () => Column(node = MaterialUI.IndeterminateLoadingIndicator()).Theme(MaterialTheme.Light),
            new Size(100, 100));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        double start = node.MorphFraction;
        ui.AdvanceTime(TimeSpan.FromMilliseconds(280));
        double near = node.MorphFraction;
        _ = ui.Capture();
        Point overshot = Diagnostic<Point>(node, "LastFirstPoint");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(40));
        double ended = node.MorphFraction;
        _ = ui.Capture();
        Point settled = Diagnostic<Point>(node, "LastFirstPoint");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(300));
        Assert.IsLessThan(.2, start);
        Assert.IsGreaterThan(1.05, near, "the spring is past its target just before it ends");
        Assert.AreEqual(1, ended, 0, "and the animation ends on the target");
        Assert.AreEqual(1, node.MorphFraction, 0, "where it waits for the next morph");
        Assert.AreNotEqual(overshot, settled, "the overshoot is drawn, not clamped away");
        ui.AdvanceTime(TimeSpan.FromMilliseconds(100));
        Assert.IsLessThan(.9, node.MorphFraction, "which starts 650 ms after this one did");
    }

    [TestMethod]
    public void TheQuarterTurnsGoOnWhenTheShapeSequenceStartsAgain()
    {
        // Source: LoadingIndicator.kt, LoadingIndicatorImpl: morphRotationTargetAngle is 90 and takes 90 more, modulo
        // 360, after every morph, whatever the number of shapes. In the third morph of a two-shape sequence it is 270.
        MaterialLoadingIndicatorNode node = null!;
        using UITest ui = UITest.Mount(
            () => Column(node = MaterialUI.IndeterminateLoadingIndicator("Loading", [MaterialShapes.Square, MaterialShapes.Pill]))
                .Theme(MaterialTheme.Light),
            new Size(100, 100));
        ui.RunUntilIdle();
        ui.AdvanceTime(TimeSpan.FromMilliseconds(16));
        ui.AdvanceTime(TimeSpan.FromMilliseconds(1300 + 400));
        _ = ui.Capture();
        Assert.AreEqual(270 + 90, Diagnostic<float>(node, "LastMorphRotation"), .01f,
            "the third morph ends a quarter turn past 270");
    }

    [TestMethod]
    public void ACallersPolygonIsNormalizedBeforeItIsMorphed()
    {
        // Source: LoadingIndicator.kt, morphSequence: `polygons[i].normalized()`.
        MaterialPolygon big = MaterialPolygon.Rectangle(3f, 3f, MaterialCornerRounding.Arc(.9f));
        MaterialPolygon unit = big.Normalized();
        (float Left, float Top, float Right, float Bottom) Draw(MaterialPolygon shape)
        {
            MaterialLoadingIndicatorNode node = null!;
            using UITest ui = UITest.Mount(
                () => Stack(node = MaterialUI.DeterminateLoadingIndicator(() => 0, "Loading", [shape, shape]))
                    .Theme(MaterialTheme.Light),
                new Size(80, 80));
            return Ink(ui.Capture(), node.Bounds);
        }

        Assert.AreEqual(Draw(unit), Draw(big));
    }

    private static T Diagnostic<T>(MaterialLoadingIndicatorNode node, string name) =>
        (T)typeof(MaterialLoadingIndicatorNode).GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(node)!;

    private static (float Left, float Top, float Right, float Bottom) Ink(Image frame, Rect bounds)
    {
        float left = float.MaxValue, top = float.MaxValue, right = float.MinValue, bottom = float.MinValue;
        for (int y = (int)bounds.Y; y < (int)(bounds.Y + bounds.Height); y++)
        for (int x = (int)bounds.X; x < (int)(bounds.X + bounds.Width); x++)
        {
            if (frame[x, y].A <= 0 || frame[x, y].R > 200)
                continue;
            left = MathF.Min(left, x);
            top = MathF.Min(top, y);
            right = MathF.Max(right, x);
            bottom = MathF.Max(bottom, y);
        }

        return (left, top, right, bottom);
    }
}

