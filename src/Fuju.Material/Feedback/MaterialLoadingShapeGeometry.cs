// Adapted from AndroidX Compose Material3 1.5.0 MaterialCorners.kt and androidx.graphics:graphics-shapes
// 1.0.1 RoundedPolygon.kt (Copyright 2022-2024 The Android Open Source Project), Apache License 2.0.
// The Material3 source is pinned at AndroidX revision 919e948eaa351c590e7e6fc89d4014fad7a6e78c.
// The shape library source (RoundedPolygon.kt, Morph.kt) is at
// https://android.googlesource.com/platform/frameworks/support/+/e63a2eed32b26bf8728437a88b2ed3542f439959/graphics/graphics-shapes/src/commonMain/kotlin/androidx/graphics/shapes/.
// Material3 pins androidx.graphics:graphics-shapes:1.0.1. This file uses the Apache-2.0 rounded-corner cut
// budget and samples endpoint outlines because this corpus does not vendor that transitive source.
using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>
/// The rounded-polygon outlines the loading indicator morphs through, sampled by arc length and normalised into the unit
/// square. Ours: the reference measures its shapes with <c>Morph</c> on demand; a 256-point outline per shape is cheaper to
/// evaluate on every frame of a looping indicator and lines the points up for a plain linear morph.
/// </summary>
public sealed class MaterialLoadingShapeGeometry
{
    private const int Samples = 256;
    private readonly Point[] _outline;

    private MaterialLoadingShapeGeometry(Point[] outline, float rotationSafeScale)
    {
        _outline = outline;
        RotationSafeScale = rotationSafeScale;
    }

    /// <summary>
    /// How far the shape has to shrink to stay inside a box of its own width or height while it turns, from
    /// LoadingIndicator.kt's <c>max(scaleX, scaleY)</c> choice per polygon.
    /// </summary>
    public float RotationSafeScale { get; }

    /// <summary>Builds the geometry of one shape, from the reference's own construction of it.</summary>
    /// <param name="shape">The shape to build.</param>
    /// <param name="determinateCircleRotation">Whether a circle is turned by the indicator's determinate 18 degrees.</param>
    public static MaterialLoadingShapeGeometry Create(MaterialLoadingShape shape, bool determinateCircleRotation = false)
    {
        List<Vertex> vertices = Vertices(shape, determinateCircleRotation);
        int count = vertices.Count;
        var incoming = new Point[count];
        var outgoing = new Point[count];
        var radii = new float[count];
        var roundCuts = new float[count];
        var edgeRatios = new float[count];
        for (int i = 0; i < count; i++)
        {
            Point prev = vertices[(i + count - 1) % count].Point;
            Point curr = vertices[i].Point;
            Point next = vertices[(i + 1) % count].Point;
            Point d1 = Unit(prev.X - curr.X, prev.Y - curr.Y);
            Point d2 = Unit(next.X - curr.X, next.Y - curr.Y);
            float cos = Math.Clamp(d1.X * d2.X + d1.Y * d2.Y, -1, 1);
            float sin = MathF.Sqrt(MathF.Max(0, 1 - cos * cos));
            float radius = vertices[i].Radius;
            roundCuts[i] = sin > .001f ? radius * (cos + 1) / sin : 0;
        }
        // Match RoundedPolygon's first-pass cut budget: reserve room for rounding on both corners
        // before the straight edge is drawn. Default loading shapes have zero smoothing.
        for (int i = 0; i < count; i++)
        {
            float requested = roundCuts[i] + roundCuts[(i + 1) % count];
            edgeRatios[i] = requested > Distance(vertices[i].Point, vertices[(i + 1) % count].Point)
                ? Distance(vertices[i].Point, vertices[(i + 1) % count].Point) / requested : 1;
        }
        for (int i = 0; i < count; i++)
        {
            Point v = vertices[i].Point;
            Point prev = vertices[(i + count - 1) % count].Point;
            Point next = vertices[(i + 1) % count].Point;
            float cut = MathF.Min(roundCuts[i] * edgeRatios[(i + count - 1) % count], roundCuts[i] * edgeRatios[i]);
            float radius = roundCuts[i] > 0 ? vertices[i].Radius * cut / roundCuts[i] : 0;
            Point d1 = Unit(prev.X - v.X, prev.Y - v.Y);
            Point d2 = Unit(next.X - v.X, next.Y - v.Y);
            incoming[i] = new Point(v.X + d1.X * cut, v.Y + d1.Y * cut);
            outgoing[i] = new Point(v.X + d2.X * cut, v.Y + d2.Y * cut);
            // These source profiles declare zero corner smoothing. RoundedPolygon therefore uses
            // circular corner arcs after this exact side-budget reduction.
            radii[i] = radius;
        }

        // Sample the explicit rounded path uniformly by length; use its own bounds for the same
        // centered unit-square normalization used by RoundedPolygon.normalized().
        Point[] points = SampleVertices(vertices, incoming, outgoing, radii, Samples);
        float minX = float.PositiveInfinity, minY = float.PositiveInfinity;
        float maxX = float.NegativeInfinity, maxY = float.NegativeInfinity;
        foreach (Point p in points)
        {
            minX = MathF.Min(minX, p.X);
            minY = MathF.Min(minY, p.Y);
            maxX = MathF.Max(maxX, p.X);
            maxY = MathF.Max(maxY, p.Y);
        }
        float sideLength = MathF.Max(maxX - minX, maxY - minY);
        float dx = (sideLength - (maxX - minX)) / 2 - minX;
        float dy = (sideLength - (maxY - minY)) / 2 - minY;
        for (int i = 0; i < points.Length; i++)
            points[i] = new Point((points[i].X + dx) / sideLength, (points[i].Y + dy) / sideLength);
        float maxRadius = 0;
        foreach (Point p in points)
            maxRadius = MathF.Max(maxRadius, Distance(p, new Point(.5f, .5f)));
        float shapeWidth = (maxX - minX) / sideLength, shapeHeight = (maxY - minY) / sideLength;
        float maxDiameter = MathF.Max(.0001f, maxRadius * 2);
        // Mirror LoadingIndicator.kt's max(scaleX, scaleY) choice for each polygon, then take
        // the minimum across the sequence. maxRadius approximates RoundedPolygon.calculateMaxBounds.
        float scaleFactor = MathF.Max(shapeWidth, shapeHeight) / maxDiameter;
        return new MaterialLoadingShapeGeometry(points, scaleFactor);
    }

    /// <summary>One sampled point of the outline, in outline order.</summary>
    public Point this[int index] => _outline[index];

    /// <summary>How many points each outline is sampled into.</summary>
    public static int PointCount => Samples;

    /// <summary>The point between two outlines' points at the same index, which is how the indicator morphs between them.</summary>
    /// <param name="a">The outline being left.</param>
    /// <param name="b">The outline being reached.</param>
    /// <param name="index">The point's index in both outlines.</param>
    /// <param name="progress">0 at the first outline, 1 at the second.</param>
    public static Point Interpolate(MaterialLoadingShapeGeometry a, MaterialLoadingShapeGeometry b, int index, float progress) =>
        Lerp(a._outline[index], b._outline[index], progress);

    private static Point[] SampleVertices(List<Vertex> vertices, Point[] incoming, Point[] outgoing, float[] radii, int samples)
    {
        // Each source corner contributes its circular arc and the edge to the next corner. This
        // polyline is a deterministic, high-resolution flattening of the rounded cubic path.
        int count = vertices.Count, perArc = 24;
        var dense = new List<Point>(count * (perArc + 2));
        for (int i = 0; i < count; i++)
        {
            Point v = vertices[i].Point, prev = vertices[(i + count - 1) % count].Point, next = vertices[(i + 1) % count].Point;
            float r = radii[i];
            if (r > .00001f)
            {
                Point d1 = Unit(prev.X - v.X, prev.Y - v.Y), d2 = Unit(next.X - v.X, next.Y - v.Y);
                float cos = Math.Clamp(d1.X * d2.X + d1.Y * d2.Y, -1, 1);
                float sin = MathF.Sqrt(MathF.Max(0, 1 - cos * cos));
                float cut = sin > .001f ? r * (cos + 1) / sin : 0;
                Point bis = Unit(d1.X + d2.X, d1.Y + d2.Y);
                Point center = new(v.X + bis.X * MathF.Sqrt(r * r + cut * cut), v.Y + bis.Y * MathF.Sqrt(r * r + cut * cut));
                float start = MathF.Atan2(incoming[i].Y - center.Y, incoming[i].X - center.X) * 180 / MathF.PI;
                float sweep = PositiveSweep(start, MathF.Atan2(outgoing[i].Y - center.Y, outgoing[i].X - center.X) * 180 / MathF.PI, vertices[i].Convex);
                for (int j = 0; j <= perArc; j++)
                {
                    float angle = (start + sweep * j / perArc) * MathF.PI / 180;
                    dense.Add(new Point(center.X + r * MathF.Cos(angle), center.Y + r * MathF.Sin(angle)));
                }
            }
            else { dense.Add(v); dense.Add(outgoing[i]); }
            dense.Add(incoming[(i + 1) % count]);
        }
        int n = dense.Count;
        var lengths = new float[n + 1];
        for (int i = 0; i < n; i++) lengths[i + 1] = lengths[i] + Distance(dense[i], dense[(i + 1) % n]);
        var result = new Point[samples];
        for (int k = 0; k < samples; k++)
        {
            float target = lengths[n] * k / samples;
            int i = Array.BinarySearch(lengths, target);
            if (i < 0)
                i = ~i - 1;
            i = Math.Clamp(i, 0, n - 1);
            float span = lengths[i + 1] - lengths[i];
            float t = span > 0 ? (target - lengths[i]) / span : 0;
            result[k] = Lerp(dense[i], dense[(i + 1) % n], t);
        }
        return result;
    }

    private static float PositiveSweep(float start, float end, bool convex)
    {
        float sweep = end - start;
        if (convex) while (sweep < 0) sweep += 360;
        else while (sweep > 0) sweep -= 360;
        if (MathF.Abs(sweep) > 180) sweep += sweep > 0 ? -360 : 360;
        return sweep;
    }
    private static Point Unit(float x, float y)
    {
        float n = MathF.Sqrt(x * x + y * y);
        return n > 0 ? new Point(x / n, y / n) : default;
    }

    private static Point Lerp(Point a, Point b, float t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

    private static float Distance(Point a, Point b)
    {
        float x = a.X - b.X;
        float y = a.Y - b.Y;
        return MathF.Sqrt(x * x + y * y);
    }
    private readonly struct Vertex
    {
        public Vertex(Point point, float radius, bool convex = true)
        {
            Point = point;
            Radius = radius;
            Convex = convex;
        }
        public Point Point { get; }
        public float Radius { get; }
        public bool Convex { get; }
        public Vertex WithConvex(bool convex) => new(Point, Radius, convex);
    }

    private static List<Vertex> Vertices(MaterialLoadingShape shape, bool determinateCircleRotation)
    {
        // Source: MaterialCorners.kt, softBurst/cookie9/pentagon/pill/sunny/cookie4/oval; all points are AOSP values.
        if (shape is MaterialLoadingShape.Oval) return Circle(10, 0, 0, 1, 1, .64f, -45);
        if (shape is MaterialLoadingShape.Circle) return Circle(10, 0, 0, 1, 1, 1, determinateCircleRotation ? 18 : 0);
        if (shape is MaterialLoadingShape.Cookie9) return Star(9, .8f, .5f, -90);
        if (shape is MaterialLoadingShape.Sunny) return Star(8, .8f, .15f, 0);
        if (shape is MaterialLoadingShape.Pentagon)
            return Repeat([new(.500f, -.009f, .172f), new(1.030f, .365f, .164f), new(.828f, .970f, .169f)], 1, mirror: true);
        if (shape is MaterialLoadingShape.Pill)
            return Repeat([new(.961f, .039f, .426f), new(1.001f, .428f, 0), new(1.000f, .609f, 1)], 2, mirror: true);
        if (shape is MaterialLoadingShape.Cookie4)
            return Repeat([new(1.237f, 1.236f, .258f), new(.500f, .918f, .233f)], 4);
        return Repeat([new(.193f, .277f, .053f), new(.176f, .055f, .053f)], 10);
    }

    private static List<Vertex> Circle(int n, float cx, float cy, float radius, float sx, float sy, float rotation)
    {
        var result = new List<Vertex>(n);
        float angle = rotation * MathF.PI / 180;
        for (int i = 0; i < n; i++)
        {
            float a = MathF.Tau * i / n;
            float x = radius * MathF.Cos(a), y = radius * MathF.Sin(a);
            result.Add(new Vertex(
                new Point(cx + (x * MathF.Cos(angle) - y * MathF.Sin(angle)) * sx,
                    cy + (x * MathF.Sin(angle) + y * MathF.Cos(angle)) * sy), 0));
        }
        return result;
    }
    private static List<Vertex> Star(int n, float innerRadius, float rounding, float rotation)
    {
        var result = new List<Vertex>(n * 2);
        float angle = rotation * MathF.PI / 180;
        for (int i = 0; i < n * 2; i++)
        {
            float r = (i & 1) == 0 ? 1 : innerRadius;
            float a = MathF.Tau * i / (n * 2) + angle;
            result.Add(new Vertex(new Point(.5f + r * MathF.Cos(a), .5f + r * MathF.Sin(a)), rounding));
        }
        return result;
    }
    private static List<Vertex> Repeat((float x, float y, float r)[] basis, int reps, bool mirror = false)
    {
        var result = new List<Vertex>();
        int actualReps = mirror ? reps * 2 : reps;
        var angles = new float[basis.Length]; var distances = new float[basis.Length];
        for (int i = 0; i < basis.Length; i++)
        {
            float x = basis[i].x - .5f, y = basis[i].y - .5f;
            angles[i] = MathF.Atan2(y, x);
            distances[i] = MathF.Sqrt(x * x + y * y);
        }
        float section = MathF.Tau / actualReps;
        for (int sector = 0; sector < actualReps; sector++)
        {
            for (int j = 0; j < basis.Length; j++)
            {
                int k = mirror && (sector & 1) != 0 ? basis.Length - 1 - j : j;
                if (mirror && (sector & 1) != 0 && k == 0) continue;
                float a = section * sector + ((sector & 1) == 0 ? angles[k] : section - angles[k] + 2 * angles[0]);
                if (!mirror) a = angles[k] + MathF.Tau * sector / reps;
                result.Add(new Vertex(
                    new Point(.5f + distances[k] * MathF.Cos(a), .5f + distances[k] * MathF.Sin(a)),
                    basis[k].r));
            }
        }
        // RoundedPolygon determines concavity from the turn at each vertex, including star valleys.
        float area = 0;
        for (int i = 0; i < result.Count; i++)
        {
            Point a = result[i].Point, b = result[(i + 1) % result.Count].Point;
            area += a.X * b.Y - b.X * a.Y;
        }
        if (area < 0) result.Reverse();
        for (int i = 0; i < result.Count; i++)
        {
            Point previous = result[(i + result.Count - 1) % result.Count].Point;
            Point current = result[i].Point;
            Point next = result[(i + 1) % result.Count].Point;
            float cross = (current.X - previous.X) * (next.Y - current.Y) - (current.Y - previous.Y) * (next.X - current.X);
            result[i] = result[i].WithConvex(cross > 0);
        }
        return result;
    }
}
