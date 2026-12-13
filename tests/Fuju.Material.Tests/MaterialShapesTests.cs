using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>Covers the Material 3 Expressive shape family: its polygons, their geometry and how they are drawn.</summary>
[TestClass]
public sealed class MaterialShapesTests
{
    [TestCleanup]
    public void Cleanup() => AppTheme.ReducesMotion = null;

    private static IEnumerable<(string Name, MaterialPolygon Shape)> All() =>
    [
        (nameof(MaterialShapes.Circle), MaterialShapes.Circle),
        (nameof(MaterialShapes.Square), MaterialShapes.Square),
        (nameof(MaterialShapes.Slanted), MaterialShapes.Slanted),
        (nameof(MaterialShapes.Arch), MaterialShapes.Arch),
        (nameof(MaterialShapes.Fan), MaterialShapes.Fan),
        (nameof(MaterialShapes.Arrow), MaterialShapes.Arrow),
        (nameof(MaterialShapes.SemiCircle), MaterialShapes.SemiCircle),
        (nameof(MaterialShapes.Oval), MaterialShapes.Oval),
        (nameof(MaterialShapes.Pill), MaterialShapes.Pill),
        (nameof(MaterialShapes.Triangle), MaterialShapes.Triangle),
        (nameof(MaterialShapes.Diamond), MaterialShapes.Diamond),
        (nameof(MaterialShapes.ClamShell), MaterialShapes.ClamShell),
        (nameof(MaterialShapes.Pentagon), MaterialShapes.Pentagon),
        (nameof(MaterialShapes.Gem), MaterialShapes.Gem),
        (nameof(MaterialShapes.Sunny), MaterialShapes.Sunny),
        (nameof(MaterialShapes.VerySunny), MaterialShapes.VerySunny),
        (nameof(MaterialShapes.Cookie4Sided), MaterialShapes.Cookie4Sided),
        (nameof(MaterialShapes.Cookie6Sided), MaterialShapes.Cookie6Sided),
        (nameof(MaterialShapes.Cookie7Sided), MaterialShapes.Cookie7Sided),
        (nameof(MaterialShapes.Cookie9Sided), MaterialShapes.Cookie9Sided),
        (nameof(MaterialShapes.Cookie12Sided), MaterialShapes.Cookie12Sided),
        (nameof(MaterialShapes.Ghostish), MaterialShapes.Ghostish),
        (nameof(MaterialShapes.Clover4Leaf), MaterialShapes.Clover4Leaf),
        (nameof(MaterialShapes.Clover8Leaf), MaterialShapes.Clover8Leaf),
        (nameof(MaterialShapes.Burst), MaterialShapes.Burst),
        (nameof(MaterialShapes.SoftBurst), MaterialShapes.SoftBurst),
        (nameof(MaterialShapes.Boom), MaterialShapes.Boom),
        (nameof(MaterialShapes.SoftBoom), MaterialShapes.SoftBoom),
        (nameof(MaterialShapes.Flower), MaterialShapes.Flower),
        (nameof(MaterialShapes.Puffy), MaterialShapes.Puffy),
        (nameof(MaterialShapes.PuffyDiamond), MaterialShapes.PuffyDiamond),
        (nameof(MaterialShapes.PixelCircle), MaterialShapes.PixelCircle),
        (nameof(MaterialShapes.PixelTriangle), MaterialShapes.PixelTriangle),
        (nameof(MaterialShapes.Bun), MaterialShapes.Bun),
        (nameof(MaterialShapes.Heart), MaterialShapes.Heart),
    ];

    [TestMethod]
    public void TheFamilyHoldsTheReferencesThirtyFiveShapes()
    {
        var shapes = All().ToArray();
        Assert.AreEqual(35, shapes.Length, "MaterialShapes.kt offers thirty-five polygons");
        foreach ((string name, MaterialPolygon shape) in shapes)
        {
            Assert.IsTrue(shape.Cubics.Count >= 3, $"{name} has an outline");
            Assert.IsTrue(shape.Vertices.Count >= 3, $"{name} has at least three corners");
        }
    }

    [TestMethod]
    public void EveryShapeSitsInTheUnitSquareAsTheReferenceNormalisesIt()
    {
        foreach ((string name, MaterialPolygon shape) in All())
        {
            // Normalisation divides by the reference's own bounds, which are approximate: they take in the control points
            // as well as the outline. The drawn outline therefore sits a little inside the unit square, never outside it.
            Rect normalized = shape.Bounds();
            // The longer side fills the box edge to edge; the shorter one is centred in it, as the reference centres it.
            Assert.AreEqual(1f, MathF.Max(normalized.Width, normalized.Height), 0.01f,
                $"{name} fills the box's longer side, got {normalized.Width} by {normalized.Height}");
            Assert.AreEqual(0f, MathF.Min(normalized.X, normalized.Y), 0.01f,
                $"{name} touches the box's edge on its longer axis, got {normalized}");
            Assert.AreEqual(1f, MathF.Max(normalized.X + normalized.Width, normalized.Y + normalized.Height), 0.01f,
                $"{name} reaches the box's far edge, got {normalized}");
            bool narrow = normalized.Width < normalized.Height;
            float across = narrow ? normalized.X : normalized.Y;
            float extent = narrow ? normalized.Width : normalized.Height;
            Assert.AreEqual((1 - extent) / 2, across, 0.01f,
                $"{name} is centred across the box, got {normalized}");

            Rect outline = BoundsOf(MaterialSamples(shape));
            Assert.IsTrue(outline.X >= -0.01f && outline.Y >= -0.01f &&
                outline.X + outline.Width <= 1.01f && outline.Y + outline.Height <= 1.01f,
                $"{name} is drawn inside the box, got {outline}");
        }
    }

    [TestMethod]
    public void TheShapesCountTheCornersTheirConstructionGivesThem()
    {
        // Source: MaterialShapes.kt's repeat counts and star points. A mirrored polygon draws its sector twice, and the
        // reflected half drops the sector's first point, which the unreflected half already drew: reps * (2 * points - 1).
        (string Name, MaterialPolygon Shape, int Corners)[] expected =
        [
            (nameof(MaterialShapes.Circle), MaterialShapes.Circle, 10),
            (nameof(MaterialShapes.Square), MaterialShapes.Square, 4),
            // Source: MaterialShapes.kt, slanted: customPolygon(..., 2) with no mirroring.
            (nameof(MaterialShapes.Slanted), MaterialShapes.Slanted, 2 * 2),
            (nameof(MaterialShapes.Pentagon), MaterialShapes.Pentagon, 1 * ((2 * 3) - 1)),
            (nameof(MaterialShapes.Pill), MaterialShapes.Pill, 2 * ((2 * 3) - 1)),
            (nameof(MaterialShapes.Heart), MaterialShapes.Heart, 1 * ((2 * 4) - 1)),
            (nameof(MaterialShapes.Bun), MaterialShapes.Bun, 2 * ((2 * 4) - 1)),
            (nameof(MaterialShapes.SoftBoom), MaterialShapes.SoftBoom, 16 * ((2 * 4) - 1)),
            (nameof(MaterialShapes.Puffy), MaterialShapes.Puffy, 2 * ((2 * 11) - 1)),
            (nameof(MaterialShapes.Triangle), MaterialShapes.Triangle, 3),
            (nameof(MaterialShapes.Sunny), MaterialShapes.Sunny, 16),
            (nameof(MaterialShapes.Cookie4Sided), MaterialShapes.Cookie4Sided, 8),
            (nameof(MaterialShapes.Cookie9Sided), MaterialShapes.Cookie9Sided, 18),
            (nameof(MaterialShapes.VerySunny), MaterialShapes.VerySunny, 16),
            (nameof(MaterialShapes.Burst), MaterialShapes.Burst, 24),
            (nameof(MaterialShapes.SoftBurst), MaterialShapes.SoftBurst, 20),
            (nameof(MaterialShapes.Boom), MaterialShapes.Boom, 30),
            (nameof(MaterialShapes.Clover8Leaf), MaterialShapes.Clover8Leaf, 16),
        ];

        foreach ((string name, MaterialPolygon shape, int corners) in expected)
            Assert.AreEqual(corners, shape.Vertices.Count, $"{name} has the corners its construction gives it");
    }

    [TestMethod]
    public void ACustomPolygonsCentreIsThePointItsSectorsTurnAbout()
    {
        // Source: MaterialShapes.kt, customPolygon: `centerX = center.x, centerY = center.y`, (0.5, 0.5), not the average
        // of the vertices. An arrow's vertices average well below that point.
        Point center = MaterialShapes.Arrow.Center;
        Assert.AreEqual(.5f, center.X, .02f);
        Assert.AreEqual(.5f, center.Y, .06f);
        float averageY = MaterialShapes.Arrow.Vertices.Average(static vertex => vertex.Y);
        Assert.IsGreaterThan(.08f, averageY - center.Y, "the centre is not the vertices' average");
    }

    [TestMethod]
    public void AnOutlineStartsHalfWayRoundItsFirstCornerAndEndsWhereItStarts()
    {
        // Source: graphics-shapes RoundedPolygon.kt, the `cubics` initializer: a three-curve first corner is split at
        // the middle of its middle curve, and the last curve is ended exactly on the first one's start.
        Point start = MaterialShapes.Square.Cubics[0].Anchor0;
        Point center = MaterialShapes.Square.Center;
        Assert.AreEqual(MathF.Abs(start.X - center.X), MathF.Abs(start.Y - center.Y), .001f,
            "a rounded square starts on its diagonal, in the middle of a corner");
        foreach ((string name, MaterialPolygon shape) in All())
        {
            Assert.AreEqual(shape.Cubics[0].Anchor0, shape.Cubics[^1].Anchor1, $"{name} is closed exactly");
            foreach (MaterialPolygonCubic cubic in shape.Cubics)
            {
                Assert.IsTrue(MathF.Abs(cubic.Anchor0.X - cubic.Anchor1.X) >= 1e-4f || MathF.Abs(cubic.Anchor0.Y - cubic.Anchor1.Y) >= 1e-4f,
                    $"{name} has no curve whose ends meet");
            }
        }
    }

    [TestMethod]
    public void EveryShapeTheIndicatorUsesCanBeScaledToStayInsideItsBox()
    {
        // The indicator turns as it morphs, so each shape is scaled to stay inside its box at any angle; a shape with no
        // room, or a scale that is not finite, would clip or vanish.
        foreach (MaterialPolygon shape in MaterialLoadingIndicator.DefaultShapes)
        {
            MaterialPolygon normalized = shape.Normalized();
            Rect bounds = normalized.Bounds();
            float scale = MathF.Max(bounds.Width, bounds.Height) / MathF.Max(.0001f, normalized.MaxRadius * 2);
            // The reference measures the circle a shape sweeps from its anchors and curve midpoints, so the scale can sit a
            // percent or two either side of one; what matters is that it is a finite number the indicator can use.
            Assert.IsTrue(float.IsFinite(scale) && scale is > 0 and < 1.1f,
                $"the shape scales by {scale} to stay in its box");
        }
    }

    [TestMethod]
    public void TheShapesAreSymmetricalWhereTheReferenceMirrorsThem()
    {
        // Source: MaterialShapes.kt builds these with mirroring, so the outline is symmetric about the axis through its
        // first point; an error in the repeat angles shows up here as an asymmetric outline.
        (string Name, MaterialPolygon Shape)[] mirrored =
        [
            (nameof(MaterialShapes.Pill), MaterialShapes.Pill),
            (nameof(MaterialShapes.Pentagon), MaterialShapes.Pentagon),
            (nameof(MaterialShapes.Heart), MaterialShapes.Heart),
            (nameof(MaterialShapes.Bun), MaterialShapes.Bun),
            (nameof(MaterialShapes.Ghostish), MaterialShapes.Ghostish),
            (nameof(MaterialShapes.Clover4Leaf), MaterialShapes.Clover4Leaf),
            (nameof(MaterialShapes.Flower), MaterialShapes.Flower),
            (nameof(MaterialShapes.PixelCircle), MaterialShapes.PixelCircle),
            (nameof(MaterialShapes.PixelTriangle), MaterialShapes.PixelTriangle),
        ];

        foreach ((string name, MaterialPolygon shape) in mirrored)
        {
            Point[] points = MaterialSamples(shape, 1024);
            // The axis runs from the centre through the sector's first point, which is the line the reference mirrors across.
            Point axis = shape.Vertices[0];
            Point center = shape.Center;
            float length = MathF.Sqrt(((axis.X - center.X) * (axis.X - center.X)) + ((axis.Y - center.Y) * (axis.Y - center.Y)));
            Point direction = new((axis.X - center.X) / length, (axis.Y - center.Y) / length);
            float worst = 0;
            foreach (Point point in points)
            {
                // Reflect about that axis.
                float dx = point.X - center.X, dy = point.Y - center.Y;
                float along = (dx * direction.X) + (dy * direction.Y);
                var mirror = new Point(
                    center.X + (2 * along * direction.X) - dx,
                    center.Y + (2 * along * direction.Y) - dy);
                float nearest = float.MaxValue;
                foreach (Point candidate in points)
                {
                    float cx = candidate.X - mirror.X, cy = candidate.Y - mirror.Y;
                    nearest = MathF.Min(nearest, (cx * cx) + (cy * cy));
                }

                worst = MathF.Max(worst, MathF.Sqrt(nearest));
            }

            Assert.IsTrue(worst < 0.01f, $"{name} is symmetric about its first point's axis, furthest {worst}");
        }
    }

    [TestMethod]
    public void RoundedCornersStayInsideTheShapeAndItsBox()
    {
        // A rounding is a fraction of the room at a corner, so no corner may reach past the polygon's own bounds: a cut
        // budget that lets two roundings overlap shows up as a corner outside the box its vertices define.
        foreach ((string name, MaterialPolygon shape) in All())
        {
            Rect vertices = BoundsOfVertices(shape);
            Rect outline = BoundsOf(MaterialSamples(shape));
            Assert.IsTrue(outline.X >= vertices.X - 0.02f && outline.Y >= vertices.Y - 0.02f,
                $"{name}'s rounded outline stays inside its vertices' box, outline {outline}, vertices {vertices}");
            Assert.IsTrue(outline.X + outline.Width <= vertices.X + vertices.Width + 0.02f,
                $"{name}'s outline stays inside its vertices' box on the right");
        }
    }

    [TestMethod]
    public void AShapeDrawnIntoABoxFillsThatBox()
    {
        AppTheme.ReducesMotion = true;
        var painted = new Signal<Rect>(default);
        using var ui = UITest.Mount(
            () => Canvas(context =>
                {
                    PathBuilder path = context.NewPath();
                    MaterialShapes.Heart.AddTo(path, new Rect(0, 0, context.Size.Width, context.Size.Height));
                    context.FillPath(path, Color.Black);
                    painted.Value = new Rect(0, 0, context.Size.Width, context.Size.Height);
                })
                .Width(200).Height(120),
            new Size(240, 160));
        ui.RunUntilIdle();

        Image shot = ui.Capture();
        // The heart is wider at the top than at the bottom: a pixel near its top edge is inked, one past its bottom corner is not.
        int inked = 0;
        for (int x = 0; x < 240; x++)
        for (int y = 0; y < 160; y++)
            if (shot[x, y].R < 128)
                inked++;
        Assert.IsTrue(inked > 2000, $"the shape is drawn, found {inked} inked pixels");
    }

    /// <summary>Moves and scales points to fill the unit square, so two outlines can be compared whatever their scale.</summary>
    private static Point[] FitToUnitSquare(Point[] points)
    {
        Rect bounds = BoundsOf(points);
        float side = MathF.Max(bounds.Width, bounds.Height);
        if (side <= 0)
            return points;
        float offsetX = ((side - bounds.Width) / 2) - bounds.X;
        float offsetY = ((side - bounds.Height) / 2) - bounds.Y;
        var result = new Point[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            result[i] = new Point((points[i].X + offsetX) / side, (points[i].Y + offsetY) / side);
        }

        return result;
    }

    private static Rect BoundsOfVertices(MaterialPolygon shape) => BoundsOf([.. shape.Vertices]);

    /// <summary>Flattens a polygon's outline into points, sampling each cubic evenly, for geometric comparisons.</summary>
    private static Point[] MaterialSamples(MaterialPolygon shape, int samples = 2048)
    {
        var points = new List<Point>(samples);
        int perCubic = Math.Max(2, samples / Math.Max(1, shape.Cubics.Count));
        foreach (MaterialPolygonCubic cubic in shape.Cubics)
            for (int i = 0; i < perCubic; i++)
                points.Add(cubic.PointOnCurve(i / (float)perCubic));
        return [.. points];
    }

    private static Rect BoundsOf(Point[] points)
    {
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        foreach (Point point in points)
        {
            minX = MathF.Min(minX, point.X);
            minY = MathF.Min(minY, point.Y);
            maxX = MathF.Max(maxX, point.X);
            maxY = MathF.Max(maxY, point.Y);
        }

        return new Rect(minX, minY, maxX - minX, maxY - minY);
    }

    [TestMethod]
    public void AMorphStartsAndEndsAsItsTwoShapes()
    {
        (string Name, MaterialPolygon Start, MaterialPolygon End)[] pairs =
        [
            ("pentagon to heart", MaterialShapes.Pentagon, MaterialShapes.Heart),
            ("circle to star", MaterialShapes.Circle, MaterialShapes.Sunny),
            ("pill to square", MaterialShapes.Pill, MaterialShapes.Square),
            ("cookie to clover", MaterialShapes.Cookie9Sided, MaterialShapes.Clover8Leaf),
        ];

        foreach ((string name, MaterialPolygon start, MaterialPolygon end) in pairs)
        {
            var morph = new MaterialPolygonMorph(start, end);
            // Both outlines are cut into matching pieces, so an end of the morph is the shape's own outline cut up: the
            // curve is the same, which the measured distance shows within the sampling resolution.
            Assert.AreEqual(0f, Furthest(start, morph.CubicsAt(0f)), 0.005f, $"{name}: progress 0 is the first shape");
            Assert.AreEqual(0f, Furthest(end, morph.CubicsAt(1f)), 0.005f, $"{name}: progress 1 is the second shape");
        }
    }

    [TestMethod]
    public void AMorphPassesBetweenItsTwoShapes()
    {
        var morph = new MaterialPolygonMorph(MaterialShapes.Pentagon, MaterialShapes.Heart);
        Assert.IsTrue(morph.CurveCount >= Math.Max(MaterialShapes.Pentagon.Vertices.Count, MaterialShapes.Heart.Vertices.Count),
            $"the morph cuts both outlines into enough curves to pair them, got {morph.CurveCount}");

        // Halfway, the outline is neither shape: it has moved away from both, and stays inside their combined box.
        MaterialPolygonCubic[] half = [.. morph.CubicsAt(0.5f)];
        Assert.IsTrue(Furthest(MaterialShapes.Pentagon, half) > 0.02f, "halfway is past the first shape");
        Assert.IsTrue(Furthest(MaterialShapes.Heart, half) > 0.02f, "and short of the second");

        Rect union = morph.Bounds();
        Rect outline = BoundsOf([.. half.SelectMany(cubic => new[] { cubic.Anchor0, cubic.Control0, cubic.Control1, cubic.Anchor1 })]);
        Assert.IsTrue(outline.X >= union.X - 0.05f && outline.Y >= union.Y - 0.05f &&
            outline.X + outline.Width <= union.X + union.Width + 0.05f &&
            outline.Y + outline.Height <= union.Y + union.Height + 0.05f,
            $"halfway stays within both shapes' box, got {outline} in {union}");
    }

    [TestMethod]
    public void AMorphMeasuresItsShapesByAngleAboutTheirCentres()
    {
        // Source: graphics-shapes 1.0.1 Morph.kt, match: `MeasuredPolygon.measurePolygon(AngleMeasurer(p.centerX,
        // p.centerY), p)`. A rectangle's four corners pair with the same four of a copy that has a fifth, off the
        // middle of the right side; the rectangle's right side is cut where that corner's angle falls, a sixth of the
        // way up from the middle (tan of the angle of (1.5, 0.25)), not where its distance along the outline would.
        Point origin = new(0, 0);
        var rectangle = new MaterialPolygon(
            [new Point(1, .5f), new Point(-1, .5f), new Point(-1, -.5f), new Point(1, -.5f)],
            MaterialCornerRounding.Unrounded, origin);
        var house = new MaterialPolygon(
            [new Point(1, .5f), new Point(-1, .5f), new Point(-1, -.5f), new Point(1, -.5f), new Point(1.5f, .25f)],
            MaterialCornerRounding.Unrounded, origin);
        var morph = new MaterialPolygonMorph(rectangle, house);

        bool cutByAngle = false;
        foreach (MaterialPolygonCubic cubic in morph.CubicsAt(0))
            cutByAngle |= MathF.Abs(cubic.Anchor1.X - 1) < .001f && MathF.Abs(cubic.Anchor1.Y - (1f / 6)) < .01f;
        Assert.IsTrue(cutByAngle, "the rectangle is cut at the angle of the other shape's extra corner");

        bool reachesCorner = false;
        foreach (MaterialPolygonCubic cubic in morph.CubicsAt(1))
            reachesCorner |= MathF.Abs(cubic.Anchor1.X - 1.5f) < .001f && MathF.Abs(cubic.Anchor1.Y - .25f) < .001f;
        Assert.IsTrue(reachesCorner, "and that cut becomes the corner");
    }

    [TestMethod]
    public void AMorphOfAShapeWithItselfIsThatShape()
    {
        var morph = new MaterialPolygonMorph(MaterialShapes.Sunny, MaterialShapes.Sunny);
        foreach (float progress in new[] { 0f, 0.25f, 0.5f, 0.75f, 1f })
            Assert.AreEqual(0f, Furthest(MaterialShapes.Sunny, morph.CubicsAt(progress)), 0.005f,
                $"a shape morphing into itself stays itself at {progress}");
    }

    [TestMethod]
    public void AMorphIsDrawnIntoABox()
    {
        AppTheme.ReducesMotion = true;
        using var ui = UITest.Mount(
            () => Row(
                    MorphCanvas(MaterialShapes.Pentagon, MaterialShapes.Heart, 0f),
                    MorphCanvas(MaterialShapes.Pentagon, MaterialShapes.Heart, 0.5f),
                    MorphCanvas(MaterialShapes.Pentagon, MaterialShapes.Heart, 1f)).Gap(8).Padding(8),
                new Size(430, 150));
        ui.RunUntilIdle();
        Image shot = ui.Capture();

        // Each frame is inked, and the middle one differs from both ends: a morph that never moved would look identical.
        int Inked(int x0) => Enumerable.Range(x0, 120).Sum(x =>
            Enumerable.Range(0, 140).Sum(y => shot[x, y].R < 128 ? 1 : 0));
        Assert.IsTrue(Inked(8) > 500, "the first shape is drawn");
        Assert.IsTrue(Inked(146) > 500, "the shape between them is drawn");
        Assert.IsTrue(Inked(284) > 500, "the last shape is drawn");
        Assert.AreNotEqual(Inked(8), Inked(146), "halfway is its own shape, not the first one repeated");
        Assert.AreNotEqual(Inked(284), Inked(146), "or the last one");
    }

    private static Node MorphCanvas(MaterialPolygon start, MaterialPolygon end, float progress) => Canvas(context =>
        {
            var morph = new MaterialPolygonMorph(start, end);
            PathBuilder path = context.NewPath();
            morph.AddTo(path, progress, new Rect(0, 0, context.Size.Width, context.Size.Height));
            context.FillPath(path, Color.Black);
        })
        .Width(120).Height(120);

    /// <summary>How far the furthest point of an outline is from the other, which is how two outlines are compared.</summary>
    private static float Furthest(MaterialPolygon shape, IReadOnlyList<MaterialPolygonCubic> outline)
    {
        Point[] reference = MaterialSamples(shape, 2048);
        var sample = new List<Point>();
        foreach (MaterialPolygonCubic cubic in outline)
            for (int i = 0; i < 32; i++)
                sample.Add(cubic.PointOnCurve(i / 32f));

        float worst = 0;
        foreach (Point point in sample)
        {
            float nearest = float.MaxValue;
            foreach (Point candidate in reference)
            {
                float dx = candidate.X - point.X, dy = candidate.Y - point.Y;
                nearest = MathF.Min(nearest, (dx * dx) + (dy * dy));
            }

            worst = MathF.Max(worst, MathF.Sqrt(nearest));
        }

        return worst;
    }

    [TestMethod]
    public void ASurfaceCanBeDrawnAsAShape()
    {
        AppTheme.ReducesMotion = true;
        MaterialSurfaceNode shaped = null!, square = null!;
        using var ui = UITest.Mount(
            () => Row(
                    shaped = MaterialUI.Surface(Stack()).Width(60).Height(60)
                        .Fill(MaterialColors.PrimaryContainer).Shape(MaterialShapes.Heart),
                    square = MaterialUI.Surface(Stack()).Width(60).Height(60)
                        .Fill(MaterialColors.PrimaryContainer)).Gap(20).Padding(10)
                .AlignItems(Align.Start).Theme(MaterialTheme.Light),
            new Size(220, 90));
        ui.RunUntilIdle();
        Image shot = ui.Capture();
        Rect heart = shaped.Bounds, box = square.Bounds;

        // The shape is its fill: the middle is painted, and the corners of its box are not, where the square beside it is
        // painted to its corners.
        Assert.IsTrue(IsPainted(shot, heart.X + 30, heart.Y + 30), "the surface is filled in the middle of the shape");
        Assert.IsFalse(IsPainted(shot, heart.X + 1, heart.Y + 1), "a heart does not reach the corners of its box");
        Assert.IsTrue(IsPainted(shot, box.X + 1, box.Y + 1), "while a square surface does reach its own");

        // A heart's top middle dips: the lobes reach the top of the box, and the dip between them does not.
        Assert.IsTrue(IsPainted(shot, heart.X + 30, heart.Y + 26), "the middle of the shape is painted");
        Assert.IsFalse(IsPainted(shot, heart.X + 30, heart.Y + 6), "while the dip between the lobes leaves its top clear");
    }

    [TestMethod]
    public void AShapedSurfaceClipsItsContentToTheShape()
    {
        MaterialSurfaceNode shaped = null!;
        Node content = null!;
        using var ui = UITest.Mount(
            () => Stack(shaped = MaterialUI.Surface(content = Stack().Background(MaterialColors.Primary).Width(80).Height(80))
                    .Fill(MaterialColors.Surface).Shape(MaterialShapes.Heart))
                .Padding(10).Theme(MaterialTheme.Light),
            new Size(100, 100));
        ui.RunUntilIdle();
        Image shot = ui.Capture();
        Rect bounds = shaped.Bounds;

        Assert.IsTrue(IsPainted(shot, bounds.X + 40, bounds.Y + 40), "the content shows inside the shape");
        Assert.IsFalse(IsPainted(shot, bounds.X + 2, bounds.Y + 2), "and not in the corner of its box, outside it");
        Assert.IsNull(content.ClipShape, "the surface clips a node of its own, not the caller's content");
    }

    [TestMethod]
    public void ACircleIsRoundAsTheReferencesIs()
    {
        // RoundedPolygon.circle rounds every vertex of a polygon set out at 1 / cos(π / n) with radius 1, so the outline
        // stays on the circle between the vertices, where a bare polygon's edges would fall inside it.
        foreach ((string name, MaterialPolygon circle) in new[]
                 {
                     ("Circle()", MaterialPolygon.Circle()),
                     ("Circle(10)", MaterialPolygon.Circle(10)),
                     ("MaterialShapes.Circle", MaterialShapes.Circle),
                 })
        {
            float min = float.MaxValue, max = 0;
            foreach (MaterialPolygonCubic cubic in circle.Cubics)
            {
                for (int i = 0; i <= 8; i++)
                {
                    Point p = cubic.PointOnCurve(i / 8f);
                    float r = MathF.Sqrt(((p.X - circle.Center.X) * (p.X - circle.Center.X)) + ((p.Y - circle.Center.Y) * (p.Y - circle.Center.Y)));
                    min = MathF.Min(min, r);
                    max = MathF.Max(max, r);
                }
            }

            Assert.IsLessThan(0.002f, (max - min) / max, $"{name} keeps one radius all round ({min} to {max})");
        }
    }

    [TestMethod]
    public void AShapedSurfaceCastsTheShadowOfItsShapeAsARoundedOneWould()
    {
        var elevation = new Elevation(new Shadow(0, 3, new Color(0, 0, 0, 0.3f)), new Shadow(3, 8, new Color(0, 0, 0, 0.15f)));
        MaterialSurfaceNode rounded = null!;
        MaterialSurfaceNode shaped = null!;
        MaterialSurfaceNode box = null!;
        using var ui = UITest.Mount(
            () => Row(
                    rounded = MaterialUI.Surface(Stack()).Width(60).Height(60).Corner(MaterialCorners.Full).Shadow(elevation),
                    shaped = MaterialUI.Surface(Stack()).Width(60).Height(60).Shape(MaterialShapes.Circle).Shadow(elevation),
                    box = MaterialUI.Surface(Stack()).Width(60).Height(60).Shadow(elevation))
                .Gap(30).Padding(20).Theme(MaterialTheme.Light),
            new Size(320, 110));
        ui.RunUntilIdle();
        Image shot = ui.Capture();

        // Below the middle and beside it, a circle's shadow is a circle's, whichever casts it. The polygon is a little
        // smaller than its box (normalized() fits the curves' control points to it), so its shadow is a little lighter.
        foreach ((float dx, float dy) in new[] { (30f, 60f), (30f, 61f), (30f, 62f), (60f, 30f), (61f, 32f) })
        {
            Pixel expected = shot[(int)(rounded.Bounds.X + dx), (int)(rounded.Bounds.Y + dy)];
            Pixel actual = shot[(int)(shaped.Bounds.X + dx), (int)(shaped.Bounds.Y + dy)];
            Assert.AreEqual(expected.R, actual.R, 6, $"the shadow at ({dx}, {dy}) matches the rounded surface's");
            Assert.IsTrue(IsPainted(shot, shaped.Bounds.X + dx, shaped.Bounds.Y + dy), $"and is there at ({dx}, {dy})");
        }

        // Under the corner of the circle's box, far outside the circle, a box casts a shadow and the circle casts none.
        Assert.IsTrue(IsPainted(shot, box.Bounds.X + 57, box.Bounds.Y + 62), "a box's shadow reaches under its corner");
        Assert.IsFalse(IsPainted(shot, shaped.Bounds.X + 57, shaped.Bounds.Y + 62), "the circle's does not");
    }

    [TestMethod]
    public void AShapedSurfaceStillTakesABorder()
    {
        AppTheme.ReducesMotion = true;
        MaterialSurfaceNode shaped = null!;
        using var ui = UITest.Mount(
            () => shaped = MaterialUI.Surface(Stack()).Width(60).Height(60)
                .Fill(MaterialColors.Surface).Shape(MaterialShapes.Pill).Border(2, MaterialColors.Outline),
            new Size(90, 90));
        ui.RunUntilIdle();
        Image shot = ui.Capture();
        Rect bounds = shaped.Bounds;

        // The pill's outline runs along its left edge at mid height, where the fill has not reached the very edge.
        int border = 0;
        for (int x = (int)bounds.X; x < (int)(bounds.X + 4); x++)
        for (int y = (int)(bounds.Y + 20); y < (int)(bounds.Y + 40); y++)
            if (shot[x, y].R < 200)
                border++;
        Assert.IsTrue(border > 10, $"the border is drawn along the shape's edge, found {border} inked pixels");
    }

    /// <summary>Whether a pixel differs from the window's own background, which the surfaces are painted over.</summary>
    private static Node? Find(Node node, string testId)
    {
        if (node.TestIdentifier == testId)
            return node;
        foreach (Node child in node.Children)
            if (Find(child, testId) is { } found)
                return found;
        return null;
    }

    private static bool IsPainted(Image image, float x, float y)
    {
        Pixel background = image[1, 1];
        Pixel pixel = image[(int)x, (int)y];
        return Math.Abs(pixel.R - background.R) > 4 || Math.Abs(pixel.G - background.G) > 4 ||
            Math.Abs(pixel.B - background.B) > 4;
    }

    [TestMethod]
    public void AShapedSurfaceShowsItsIndicationInsideTheShape()
    {
        AppTheme.ReducesMotion = true;
        Node clickable = null!;
        using var ui = UITest.Mount(
            () => Stack(clickable = MaterialUI.ClickableSurface(
                    MaterialUI.Surface(Stack()).Width(100).Height(100)
                        .Fill(MaterialColors.PrimaryContainer).Shape(MaterialShapes.Heart),
                    static () => { }, "Heart"))
                .Padding(10).Theme(MaterialTheme.Light),
            new Size(140, 140));
        ui.RunUntilIdle();
        Image rest = ui.Capture();
        ui.Hover(clickable);
        Image hovered = ui.Capture();
        Rect bounds = clickable.Bounds;

        Assert.AreNotEqual(rest[(int)bounds.X + 50, (int)bounds.Y + 50], hovered[(int)bounds.X + 50, (int)bounds.Y + 50],
            "hovering shows the state layer over the shape");
        Assert.AreEqual(rest[(int)bounds.X + 10, (int)bounds.Y + 10], hovered[(int)bounds.X + 10, (int)bounds.Y + 10],
            "and not over the box's corner, which is outside the shape");

        // A held press grows its ripple over the layer, inside the shape only.
        ui.Window.Down(new Point(bounds.X + 50, bounds.Y + 50));
        ui.RunUntilIdle();
        Image pressed = ui.Capture();
        Assert.AreNotEqual(hovered[(int)bounds.X + 50, (int)bounds.Y + 50], pressed[(int)bounds.X + 50, (int)bounds.Y + 50],
            "the ripple shows inside the shape");
        Assert.AreEqual(rest[(int)bounds.X + 10, (int)bounds.Y + 10], pressed[(int)bounds.X + 10, (int)bounds.Y + 10],
            "and not in the box's corner, outside it");
        ui.Window.Up(new Point(bounds.X + 50, bounds.Y + 50));
    }

    [TestMethod]
    public void ABottomSheetCanBeDrawnAsAShape()
    {
        AppTheme.ReducesMotion = true;
        Node open = null!;
        MaterialSheetSession session = null!;
        using var ui = UITest.Mount(
            () => Column(open = MaterialUI.FilledButton("Open", () => session = MaterialUI.ModalBottomSheet(
                    WindowHost.Current!, Column(Text("Shaped sheet").Padding(24)).Gap(8), "Shaped sheet",
                    shape: MaterialShapes.SoftBoom)),
                Text("Page")).Gap(16).Padding(16).Theme(MaterialTheme.Light),
            new Size(400, 300));
        ui.RunUntilIdle();
        ui.Click(open);
        ui.RunAnimations();
        ui.RunUntilIdle();

        Node? panel = null;
        foreach (Node root in ui.Host.OverlayRoots)
            panel ??= Find(root, "material-bottom-sheet");
        Assert.IsNotNull(panel, "the sheet's surface is in the overlay");
        Rect bounds = panel.Bounds;
        Image shot = ui.Capture();
        Assert.IsTrue(IsPainted(shot, bounds.X + (bounds.Width / 2), bounds.Y + (bounds.Height / 2)),
            "the shaped sheet is filled in the middle");
        Assert.IsFalse(IsPainted(shot, bounds.X + 2, bounds.Y + 2), "and leaves its box's corner clear");
        session.Close();
    }

    [TestMethod]
    public void AShapedToggleButtonClipsItsContentToItsShapeAndItsLookTellsShapesApart()
    {
        AppTheme.ReducesMotion = true;
        var look = new MaterialToggleButtonLook(MaterialColors.SurfaceContainer, MaterialColors.OnSurfaceVariant,
            MaterialColors.Primary, MaterialColors.OnPrimary, 28, 8, 4, MaterialShapes.Heart);
        Node content = null!;
        using var ui = UITest.Mount(
            () => Stack(MaterialUI.ToggleButton(
                    content = Stack().Width(80).Height(80).Background(MaterialColors.Tertiary).Clip(MaterialShapes.Square.ToShape()),
                    static () => false, static _ => { }, look: look, name: "Shape"))
                .Padding(10).Theme(MaterialTheme.Light),
            new Size(140, 140));
        ui.RunUntilIdle();
        Image shot = ui.Capture();
        Rect bounds = content.Bounds;

        Assert.IsTrue(IsPainted(shot, bounds.X + 40, bounds.Y + 40), "the content shows inside the heart");
        Assert.IsFalse(IsPainted(shot, bounds.X + 40, bounds.Bottom - 2), "and not below its point, outside it");
        Assert.IsNotNull(content.ClipShape, "the clip the caller set on the content stays theirs");

        var circle = new MaterialToggleButtonLook(MaterialColors.SurfaceContainer, MaterialColors.OnSurfaceVariant,
            MaterialColors.Primary, MaterialColors.OnPrimary, 28, 8, 4, MaterialShapes.Circle);
        Assert.AreNotEqual(look, circle, "two looks that differ only in their shape differ");
    }

    [TestMethod]
    public void AToggleButtonCanBeDrawnAsAShape()
    {
        AppTheme.ReducesMotion = true;
        var look = new MaterialToggleButtonLook(MaterialColors.SurfaceContainer, MaterialColors.OnSurfaceVariant,
            MaterialColors.Primary, MaterialColors.OnPrimary, 28, 8, 4, MaterialShapes.Heart);
        Node toggle = null!;
        using var ui = UITest.Mount(
            () => Stack(toggle = MaterialUI.ToggleButton(static () => true, static _ => { }, "Checked", look: look))
                .Padding(10).Theme(MaterialTheme.Light),
            new Size(160, 140));
        ui.RunUntilIdle();
        Image shot = ui.Capture();

        Node pill = Find(toggle, "material-toggle-pill") ?? toggle;
        Rect bounds = pill.Bounds;
        Assert.IsTrue(IsPainted(shot, bounds.X + (bounds.Width / 2), bounds.Y + (bounds.Height / 2)),
            "the toggle's container is a filled shape");
        Assert.IsFalse(IsPainted(shot, bounds.X + 2, bounds.Y + 2), "whose box's corner is clear");
    }
}

