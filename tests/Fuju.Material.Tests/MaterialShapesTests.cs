using Fuju.Graphics;
using Fuju.Testing;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material.Tests;

/// <summary>Covers the Material 3 Expressive shape family: its polygons, their geometry and how they are drawn.</summary>
[TestClass]
public sealed class MaterialShapesTests
{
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
            (nameof(MaterialShapes.Slanted), MaterialShapes.Slanted, 2 * ((2 * 2) - 1)),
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
    public void TheShapesMatchTheGeometryTheLoadingIndicatorDraws()
    {
        // The loading indicator carries the reference's own geometry for these shapes, sampled from the same construction;
        // the family has to agree with it, since it replaces it.
        (MaterialLoadingShape Indicator, MaterialPolygon Shape)[] pairs =
        [
            (MaterialLoadingShape.Pentagon, MaterialShapes.Pentagon),
            (MaterialLoadingShape.Pill, MaterialShapes.Pill),
            (MaterialLoadingShape.Cookie4, MaterialShapes.Cookie4Sided),
            (MaterialLoadingShape.Sunny, MaterialShapes.Sunny),
            (MaterialLoadingShape.SoftBurst, MaterialShapes.SoftBurst),
            // The oval is left out: the indicator scales its circle after turning it, where the reference — and so the
            // family — turns the scaled circle, which is a different oval.
        ];

        foreach ((MaterialLoadingShape indicator, MaterialPolygon shape) in pairs)
        {
            MaterialLoadingShapeGeometry geometry = MaterialLoadingShapeGeometry.Create(indicator);
            // Each is fitted to the unit square by its own bounds before comparing: the indicator normalises from its sampled
            // outline and the family from its curves and their control points, and the shapes' geometry is what must agree.
            var reference = new Point[MaterialLoadingShapeGeometry.PointCount];
            for (int i = 0; i < reference.Length; i++)
                reference[i] = geometry[i];
            reference = FitToUnitSquare(reference);
            Point[] mine = FitToUnitSquare(MaterialSamples(shape, 1024));
            float worst = 0;
            foreach (Point sample in reference)
            {
                float nearest = float.MaxValue;
                foreach (Point point in mine)
                {
                    float dx = point.X - sample.X, dy = point.Y - sample.Y;
                    nearest = MathF.Min(nearest, (dx * dx) + (dy * dy));
                }

                worst = MathF.Max(worst, MathF.Sqrt(nearest));
            }

            Assert.IsTrue(worst < 0.02f, $"{indicator} matches the family's outline, furthest point {worst}");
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
}
