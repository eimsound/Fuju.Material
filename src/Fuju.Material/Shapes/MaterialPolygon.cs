// Adapted from androidx.graphics:graphics-shapes 1.0.1 (RoundedPolygon.kt, Features.kt), Copyright 2022-2024 The Android
// Open Source Project, Apache License 2.0. Material3 1.5.0 pins androidx.graphics:graphics-shapes:1.0.1. The corner and
// cut-budget math, the flanking curves and the normalisation are that source's; the renderer is Fuju's.

using Fuju.Graphics;
using static Fuju.Material.MaterialMath;
using static Fuju.Material.MaterialPolygonMath;

namespace Fuju.Material;

/// <summary>
/// A closed outline of straight edges and rounded corners, from the reference's <c>RoundedPolygon</c>: the shape a
/// Material 3 Expressive component can take, and the thing two of them are morphed between.
/// </summary>
/// <remarks>
/// <para>
/// A polygon is built from its vertices and how each one is rounded. Rounding is a fraction of the room available at the
/// corner, so the same polygon draws the same way at any size; the cuts are shared out between neighbouring corners so two
/// roundings never overlap, and any room left over goes into smoothing the two flanking curves, which is what the
/// reference's smooth corners are.
/// </para>
/// <para>
/// Ours: <see cref="AddTo(PathBuilder, Rect)"/> draws the polygon into a box, which the reference leaves to each platform's
/// canvas wrapper; it normalises first, so a shape fills its box as <c>toShape</c> does.
/// </para>
/// </remarks>
public sealed class MaterialPolygon
{
    private readonly MaterialPolygonFeature[] _features;
    private MaterialPolygon? _unit;
    private Point[]? _unitOutline;
    private IShape? _shape;

    /// <summary>
    /// Creates a polygon from its vertices, each rounded the same way, from the reference's
    /// <c>RoundedPolygon(vertices, rounding)</c>.
    /// </summary>
    /// <param name="vertices">The outline's corners, in order.</param>
    /// <param name="rounding">How every corner is rounded.</param>
    /// <param name="center">The centre the polygon is described around, or the average of its points when omitted.</param>
    public MaterialPolygon(IReadOnlyList<Point> vertices, MaterialCornerRounding rounding, Point? center = null)
        : this(vertices, Repeat(rounding, vertices.Count), center)
    {
    }

    /// <summary>
    /// Creates a polygon from its vertices and how each one is rounded, from the reference's
    /// <c>RoundedPolygon(vertices, perVertexRounding)</c>.
    /// </summary>
    /// <param name="vertices">The outline's corners, in order.</param>
    /// <param name="rounding">How each corner is rounded, one entry per vertex.</param>
    /// <param name="center">The centre the polygon is described around, or the average of its points when omitted.</param>
    public MaterialPolygon(IReadOnlyList<Point> vertices, IReadOnlyList<MaterialCornerRounding> rounding,
        Point? center = null)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        ArgumentNullException.ThrowIfNull(rounding);
        if (vertices.Count < 3)
            throw new ArgumentException("A polygon has at least three vertices.", nameof(vertices));
        if (rounding.Count != vertices.Count)
            throw new ArgumentException("A rounding per vertex is needed.", nameof(rounding));

        Center = center ?? Average(vertices);
        _features = Build(vertices, rounding);
        Cubics = Flatten(_features);
    }

    /// <summary>
    /// Creates a polygon from points that already carry their roundings, which is what <see cref="Repeat(IReadOnlyList{ValueTuple{Point, MaterialCornerRounding}}, int, Point?, bool)"/> returns.
    /// </summary>
    /// <param name="points">The outline's corners with how each one is rounded, in order.</param>
    /// <param name="center">The centre the polygon is described around, or the average of its points when omitted.</param>
    public MaterialPolygon(IReadOnlyList<(Point Point, MaterialCornerRounding Rounding)> points, Point? center = null)
        : this(
            [.. points.Select(point => point.Point)],
            [.. points.Select(point => point.Rounding)],
            center)
    {
    }

    /// <summary>
    /// Creates a polygon from features that already describe its outline, which is how the reference transforms a shape: the
    /// curves are kept exactly as given rather than rebuilt from corners, which is what keeps a transformed shape exact.
    /// </summary>
    private MaterialPolygon(MaterialPolygonFeature[] features, Point center)
    {
        Center = center;
        _features = features;
        Cubics = Flatten(_features);
    }

    // Source: graphics-shapes RoundedPolygon.kt, the `cubics` initializer: the outline starts half way round the first
    // corner when that corner is three curves, curves whose ends meet are dropped and the curve before them is ended
    // where they end, and the last curve is ended exactly where the first starts.
    private static List<MaterialPolygonCubic> Flatten(MaterialPolygonFeature[] features)
    {
        List<MaterialPolygonCubic> result = [];
        MaterialPolygonCubic? first = null, last = null;
        MaterialPolygonCubic[]? splitStart = null, splitEnd = null;
        if (features.Length > 0 && features[0].Cubics.Count == 3)
        {
            (MaterialPolygonCubic start, MaterialPolygonCubic end) = features[0].Cubics[1].Split(.5f);
            splitStart = [features[0].Cubics[0], start];
            splitEnd = [end, features[0].Cubics[2]];
        }

        for (int i = 0; i <= features.Length; i++)
        {
            IReadOnlyList<MaterialPolygonCubic> cubics;
            if (i == 0 && splitEnd is not null)
                cubics = splitEnd;
            else if (i == features.Length)
            {
                if (splitStart is null)
                    break;
                cubics = splitStart;
            }
            else
                cubics = features[i].Cubics;

            foreach (MaterialPolygonCubic cubic in cubics)
            {
                if (!cubic.IsZeroLength)
                {
                    if (last is { } previous)
                        result.Add(previous);
                    last = cubic;
                    first ??= cubic;
                }
                else if (last is { } previous)
                {
                    last = new MaterialPolygonCubic(previous.Anchor0, previous.Control0, previous.Control1, cubic.Anchor1);
                }
            }
        }

        if (last is { } final && first is { } initial)
            result.Add(new MaterialPolygonCubic(final.Anchor0, final.Control0, final.Control1, initial.Anchor0));
        return result;
    }

    /// <summary>
    /// A circle of radius 1 made of <paramref name="numVertices"/> arcs, from the reference's <c>RoundedPolygon.circle</c>:
    /// a regular polygon whose vertices lie at <c>1 / cos(π / numVertices)</c>, so that each corner, rounded with radius 1,
    /// meets its neighbours on the circle.
    /// </summary>
    public static MaterialPolygon Circle(int numVertices = 8)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(numVertices, 3);
        return Regular(numVertices, MaterialCornerRounding.Arc(1f), 1f / MathF.Cos(MathF.PI / numVertices));
    }

    /// <summary>A regular polygon of <paramref name="numVertices"/> corners, from <c>RoundedPolygon(numVertices, rounding)</c>.</summary>
    public static MaterialPolygon Regular(int numVertices, MaterialCornerRounding rounding, float radius = 1f)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(numVertices, 3);
        var vertices = new Point[numVertices];
        for (int i = 0; i < numVertices; i++)
        {
            float angle = MathF.Tau * i / numVertices;
            vertices[i] = new Point(radius * MathF.Cos(angle), radius * MathF.Sin(angle));
        }

        return new MaterialPolygon(vertices, rounding);
    }

    /// <summary>A regular polygon whose corners round differently, from the same source.</summary>
    public static MaterialPolygon Regular(int numVertices, IReadOnlyList<MaterialCornerRounding> rounding,
        float radius = 1f)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(numVertices, 3);
        if (rounding.Count != numVertices)
            throw new ArgumentException("A rounding per vertex is needed.", nameof(rounding));
        var vertices = new Point[numVertices];
        for (int i = 0; i < numVertices; i++)
        {
            float angle = MathF.Tau * i / numVertices;
            vertices[i] = new Point(radius * MathF.Cos(angle), radius * MathF.Sin(angle));
        }

        return new MaterialPolygon(vertices, rounding);
    }

    /// <summary>A rectangle, from the reference's <c>RoundedPolygon.rectangle</c>.</summary>
    public static MaterialPolygon Rectangle(float width, float height, MaterialCornerRounding rounding) =>
        Rectangle(width, height, Repeat(rounding, 4));

    /// <summary>A rectangle whose corners round differently, from the same source.</summary>
    public static MaterialPolygon Rectangle(float width, float height, IReadOnlyList<MaterialCornerRounding> rounding)
    {
        float left = -width / 2, top = -height / 2, right = width / 2, bottom = height / 2;
        // Source: the reference's own order, which its per-corner roundings are written against.
        Point[] vertices =
            [new(right, bottom), new(left, bottom), new(left, top), new(right, top)];
        return new MaterialPolygon(vertices, rounding);
    }

    /// <summary>
    /// A star with alternating outer and inner corners, from the reference's <c>RoundedPolygon.star</c>.
    /// </summary>
    /// <param name="numVerticesPerRadius">How many points the star has.</param>
    /// <param name="innerRadius">The inner corners' distance, as a fraction of the outer ones'.</param>
    /// <param name="rounding">How every corner is rounded.</param>
    public static MaterialPolygon Star(int numVerticesPerRadius, float innerRadius, MaterialCornerRounding rounding)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(numVerticesPerRadius, 2);
        int count = numVerticesPerRadius * 2;
        var vertices = new Point[count];
        for (int i = 0; i < count; i++)
        {
            float radius = (i & 1) == 0 ? 1f : innerRadius;
            float angle = MathF.Tau * i / count;
            vertices[i] = new Point(radius * MathF.Cos(angle), radius * MathF.Sin(angle));
        }

        return new MaterialPolygon(vertices, rounding);
    }

    /// <summary>
    /// The corners of the polygon with the rounding each is drawn with, in outline order.
    /// </summary>
    public IReadOnlyList<Point> Vertices => [.. _features.Where(f => f.IsCorner).Select(f => f.Vertex)];

    /// <summary>The outline as cubic curves, in order, with zero-length curves dropped.</summary>
    public IReadOnlyList<MaterialPolygonCubic> Cubics { get; }

    /// <summary>
    /// The outline as the reference models it: a corner and the edge that follows it, so a morph can pair like with like
    /// and a concavity keeps its counterpart.
    /// </summary>
    internal IReadOnlyList<MaterialPolygonFeature> Features => _features;

    /// <summary>The centre the polygon is described around, which morphing and rotation use.</summary>
    public Point Center { get; }

    /// <summary>
    /// Repeats a set of points around a centre, which is how the reference's <c>customPolygon</c> builds most of its shapes.
    /// </summary>
    /// <param name="basis">The points of one sector, with their roundings.</param>
    /// <param name="repetitions">How many sectors; a mirrored polygon draws twice this many.</param>
    /// <param name="center">The centre the sectors turn around.</param>
    /// <param name="mirrored">
    /// Whether every other sector is reflected, which makes a shape symmetrical across the axis through the first point.
    /// </param>
    public static IReadOnlyList<(Point Point, MaterialCornerRounding Rounding)> Repeat(
        IReadOnlyList<(Point Point, MaterialCornerRounding Rounding)> basis, int repetitions, Point? center = null,
        bool mirrored = false)
    {
        ArgumentNullException.ThrowIfNull(basis);
        ArgumentOutOfRangeException.ThrowIfLessThan(repetitions, 1);
        Point origin = center ?? new Point(.5f, .5f);
        List<(Point, MaterialCornerRounding)> result = [];
        int sectors = mirrored ? repetitions * 2 : repetitions;
        var angles = new float[basis.Count];
        var distances = new float[basis.Count];
        for (int i = 0; i < basis.Count; i++)
        {
            Point offset = Subtract(basis[i].Point, origin);
            angles[i] = AngleDegrees(basis[i].Point, origin);
            distances[i] = Distance(offset, default);
        }

        float section = 360f / sectors;
        for (int sector = 0; sector < sectors; sector++)
        {
            bool reflected = mirrored && (sector & 1) != 0;
            for (int j = 0; j < basis.Count; j++)
            {
                int k = reflected ? basis.Count - 1 - j : j;
                if (reflected && k == 0)
                    continue;
                float angle = (section * sector) + (reflected
                    ? section - angles[k] + (2 * angles[0])
                    : angles[k]);
                float radians = ToRadians(angle);
                result.Add((new Point(
                    origin.X + (distances[k] * MathF.Cos(radians)),
                    origin.Y + (distances[k] * MathF.Sin(radians))), basis[k].Rounding));
            }
        }

        return result;
    }

    /// <summary>A copy of this polygon turned by an angle in degrees around its centre.</summary>
    public MaterialPolygon Rotated(float degrees) =>
        Transform(point => RotateDegrees(point, degrees, Center));

    /// <summary>A copy of this polygon scaled about its centre.</summary>
    public MaterialPolygon Scaled(float x, float y) => Transform(point => new Point(
        Center.X + ((point.X - Center.X) * x), Center.Y + ((point.Y - Center.Y) * y)));

    /// <summary>
    /// A copy with every point of its outline moved by the given function, from the reference's <c>transformed</c>: the
    /// curves themselves are mapped, so a moved polygon is exactly the moved shape rather than one rebuilt from its corners.
    /// </summary>
    public MaterialPolygon Transform(Func<Point, Point> transform)
    {
        ArgumentNullException.ThrowIfNull(transform);
        var features = new MaterialPolygonFeature[_features.Length];
        for (int i = 0; i < _features.Length; i++)
        {
            MaterialPolygonFeature feature = _features[i];
            var cubics = new MaterialPolygonCubic[feature.Cubics.Count];
            for (int j = 0; j < cubics.Length; j++)
            {
                MaterialPolygonCubic cubic = feature.Cubics[j];
                cubics[j] = new MaterialPolygonCubic(
                    transform(cubic.Anchor0), transform(cubic.Control0), transform(cubic.Control1), transform(cubic.Anchor1));
            }

            features[i] = feature.IsCorner
                ? MaterialPolygonFeature.Corner(cubics, feature.Convex, transform(feature.Vertex), feature.Rounding)
                : MaterialPolygonFeature.Edge(cubics);
        }

        return new MaterialPolygon(features, transform(Center));
    }

    /// <summary>
    /// A copy moved and scaled to sit in the unit square, centred when the shape is not square, from
    /// <c>normalized</c>. Every shape in <see cref="MaterialShapes"/> is normalised, as the reference's are.
    /// </summary>
    public MaterialPolygon Normalized()
    {
        Rect bounds = Bounds();
        float width = bounds.Width, height = bounds.Height;
        float side = MathF.Max(width, height);
        if (side <= 0)
            return this;
        float offsetX = ((side - width) / 2) - bounds.X;
        float offsetY = ((side - height) / 2) - bounds.Y;
        return Transform(point => new Point((point.X + offsetX) / side, (point.Y + offsetY) / side));
    }

    /// <summary>The axis-aligned box the outline covers, from <c>calculateBounds</c>.</summary>
    public Rect Bounds()
    {
        float minX = float.MaxValue, minY = float.MaxValue;
        float maxX = float.MinValue, maxY = float.MinValue;
        foreach (MaterialPolygonCubic cubic in Cubics)
        {
            minX = MathF.Min(minX, MathF.Min(MathF.Min(cubic.Anchor0.X, cubic.Control0.X), MathF.Min(cubic.Control1.X, cubic.Anchor1.X)));
            minY = MathF.Min(minY, MathF.Min(MathF.Min(cubic.Anchor0.Y, cubic.Control0.Y), MathF.Min(cubic.Control1.Y, cubic.Anchor1.Y)));
            maxX = MathF.Max(maxX, MathF.Max(MathF.Max(cubic.Anchor0.X, cubic.Control0.X), MathF.Max(cubic.Control1.X, cubic.Anchor1.X)));
            maxY = MathF.Max(maxY, MathF.Max(MathF.Max(cubic.Anchor0.Y, cubic.Control0.Y), MathF.Max(cubic.Control1.Y, cubic.Anchor1.Y)));
        }

        return Cubics.Count == 0 ? default : new Rect(minX, minY, maxX - minX, maxY - minY);
    }

    /// <summary>The box the outline itself covers, from the curves' extremes rather than their control points.</summary>
    public Rect TightBounds()
    {
        MaterialBounds bounds = default;
        foreach (MaterialPolygonCubic cubic in Cubics)
            bounds = cubic.IncludeTightBounds(bounds);
        return bounds.ToRect();
    }

    /// <summary>
    /// The radius of the smallest circle around the centre that holds the shape in any rotation, from
    /// <c>calculateMaxBounds</c>: the furthest any anchor or curve midpoint lies from the centre.
    /// </summary>
    public float MaxRadius
    {
        get
        {
            float furthest = 0;
            foreach (MaterialPolygonCubic cubic in Cubics)
            {
                furthest = MathF.Max(furthest, DistanceSquared(cubic.Anchor0, Center));
                furthest = MathF.Max(furthest, DistanceSquared(cubic.PointOnCurve(.5f), Center));
            }

            return MathF.Sqrt(furthest);
        }
    }

    /// <summary>Adds the outline to a path as it stands, centred on the polygon's own coordinates.</summary>
    public void AddTo(PathBuilder path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (Cubics.Count == 0)
            return;
        path.MoveTo(Cubics[0].Anchor0.X, Cubics[0].Anchor0.Y);
        foreach (MaterialPolygonCubic cubic in Cubics)
            path.CubicTo(cubic.Control0.X, cubic.Control0.Y, cubic.Control1.X, cubic.Control1.Y, cubic.Anchor1.X, cubic.Anchor1.Y);
        path.Close();
    }

    /// <summary>
    /// Whether a point lies inside the outline as <see cref="AddTo(PathBuilder, Rect)"/> fits it to a box of the given size,
    /// by the non-zero rule a path fills with. Each curve is followed in 16 straight steps, well under a pixel at a
    /// control's size.
    /// </summary>
    internal bool Contains(Point point, Size size)
    {
        if (!(size.Width > 0) || !(size.Height > 0))
            return false;
        Point[] outline = _unitOutline ??= Flatten(_unit ??= Normalized());
        float x = point.X / size.Width, y = point.Y / size.Height;
        int winding = 0;
        for (int i = 0; i < outline.Length; i++)
        {
            Point a = outline[i], b = outline[(i + 1) % outline.Length];
            if (a.Y <= y)
            {
                if (b.Y > y && Cross(a, b, x, y) > 0)
                    winding++;
            }
            else if (b.Y <= y && Cross(a, b, x, y) < 0)
            {
                winding--;
            }
        }

        return winding != 0;

        static float Cross(Point a, Point b, float x, float y) => ((b.X - a.X) * (y - a.Y)) - ((x - a.X) * (b.Y - a.Y));
    }

    private static Point[] Flatten(MaterialPolygon unit)
    {
        const int steps = 16;
        var points = new Point[unit.Cubics.Count * steps];
        for (int i = 0; i < unit.Cubics.Count; i++)
            for (int j = 0; j < steps; j++)
                points[(i * steps) + j] = unit.Cubics[i].PointOnCurve(j / (float)steps);
        return points;
    }

    /// <summary>Adds the outline to a path, normalised into the given box as the reference's <c>toShape</c> draws it.</summary>
    public void AddTo(PathBuilder path, Rect bounds)
    {
        ArgumentNullException.ThrowIfNull(path);
        // Normalised once: a shape drawn every frame would otherwise copy itself every frame.
        MaterialPolygon unit = _unit ??= Normalized();
        if (unit.Cubics.Count == 0)
            return;
        Point Map(Point point) => new(bounds.X + (point.X * bounds.Width), bounds.Y + (point.Y * bounds.Height));

        path.MoveTo(Map(unit.Cubics[0].Anchor0).X, Map(unit.Cubics[0].Anchor0).Y);
        foreach (MaterialPolygonCubic cubic in unit.Cubics)
        {
            Point control0 = Map(cubic.Control0), control1 = Map(cubic.Control1), anchor = Map(cubic.Anchor1);
            path.CubicTo(control0.X, control0.Y, control1.X, control1.Y, anchor.X, anchor.Y);
        }

        path.Close();
    }

    /// <summary>
    /// The polygon as a Fuju <see cref="IShape"/>, fitted to the box it is given as <see cref="AddTo(PathBuilder, Rect)"/>
    /// fits it, from the reference's <c>toShape</c>: clip any node to it with <c>.Clip(polygon.ToShape())</c>.
    /// </summary>
    /// <remarks>
    /// The node's drawing, its descendants and its hit testing are confined to the outline; its outer shadow and focus visual
    /// are not. The same instance is returned on every call, so setting it again does not resolve the clip again.
    /// </remarks>
    public IShape ToShape() => _shape ??= new PolygonShape(this);

    private sealed class PolygonShape(MaterialPolygon polygon) : IShape
    {
        public ShapeOutline Outline(Size size, bool rightToLeft, PathBuilder path)
        {
            if (!(size.Width > 0) || !(size.Height > 0))
                return ShapeOutline.Empty;
            polygon.AddTo(path, new Rect(0, 0, size.Width, size.Height));
            return ShapeOutline.FromBuilder();
        }
    }

    private static MaterialCornerRounding[] Repeat(MaterialCornerRounding rounding, int count)
    {
        var result = new MaterialCornerRounding[count];
        Array.Fill(result, rounding);
        return result;
    }

    private static Point Average(IReadOnlyList<Point> vertices)
    {
        float x = 0, y = 0;
        foreach (Point vertex in vertices)
        {
            x += vertex.X;
            y += vertex.Y;
        }

        return new Point(x / vertices.Count, y / vertices.Count);
    }

    /// <summary>
    /// Rounds each corner and joins them with straight edges, from the reference's vertex constructor: the cuts each corner
    /// needs are measured first, shared out along every side so two roundings never overlap, and only then drawn.
    /// </summary>
    private static MaterialPolygonFeature[] Build(IReadOnlyList<Point> vertices, IReadOnlyList<MaterialCornerRounding> rounding)
    {
        int count = vertices.Count;
        var corners = new Corner[count];
        for (int i = 0; i < count; i++)
        {
            corners[i] = new Corner(
                vertices[(i + count - 1) % count], vertices[i], vertices[(i + 1) % count], rounding[i]);
        }

        // How much of each side the two corners at its ends may cut, rounding first and smoothing with what is left.
        var adjustments = new (float Round, float Smooth)[count];
        for (int i = 0; i < count; i++)
        {
            float expectedRound = corners[i].ExpectedRoundCut + corners[(i + 1) % count].ExpectedRoundCut;
            float expected = corners[i].ExpectedCut + corners[(i + 1) % count].ExpectedCut;
            float sideSize = Distance(vertices[i], vertices[(i + 1) % count]);
            adjustments[i] = expectedRound > sideSize
                ? (sideSize / expectedRound, 0f)
                : expected > sideSize
                    ? (1f, (sideSize - expectedRound) / (expected - expectedRound))
                    : (1f, 1f);
        }

        var curves = new List<MaterialPolygonCubic>[count];
        for (int i = 0; i < count; i++)
        {
            var allowed = new float[2];
            for (int delta = 0; delta <= 1; delta++)
            {
                (float round, float smooth) = adjustments[(i + count - 1 + delta) % count];
                allowed[delta] = (corners[i].ExpectedRoundCut * round) +
                    ((corners[i].ExpectedCut - corners[i].ExpectedRoundCut) * smooth);
            }

            curves[i] = corners[i].Cubics(allowed[0], allowed[1]);
        }

        var features = new MaterialPolygonFeature[count * 2];
        for (int i = 0; i < count; i++)
        {
            Point current = vertices[i];
            Point previous = vertices[(i + count - 1) % count];
            Point next = vertices[(i + 1) % count];
            features[i * 2] = MaterialPolygonFeature.Corner(curves[i], IsConvex(previous, current, next), current,
                rounding[i]);
            MaterialPolygonCubic first = curves[i][^1], last = curves[(i + 1) % count][0];
            features[(i * 2) + 1] = MaterialPolygonFeature.Edge([MaterialPolygonCubic.StraightLine(first.Anchor1, last.Anchor0)]);
        }

        return features;
    }

    /// <summary>Whether the outline turns the same way at this corner as it does around the shape, as the reference decides it.</summary>
    private static bool IsConvex(Point previous, Point current, Point next)
    {
        float cross = ((current.X - previous.X) * (next.Y - current.Y)) - ((current.Y - previous.Y) * (next.X - current.X));
        return cross > 0;
    }

    /// <summary>One corner before it is drawn: the reference's <c>RoundedCorner</c>.</summary>
    private readonly struct Corner
    {
        private readonly Point _previous, _vertex, _next;
        private readonly Point _directionIn, _directionOut;
        private readonly float _radius;
        private readonly float _smoothing;
        private readonly float _cosine;
        private readonly float _sine;

        internal Corner(Point previous, Point vertex, Point next, MaterialCornerRounding rounding)
        {
            _previous = previous;
            _vertex = vertex;
            _next = next;
            float inLength = Distance(previous, vertex), outLength = Distance(next, vertex);
            if (inLength > 0 && outLength > 0)
            {
                _directionIn = Direction(previous.X - vertex.X, previous.Y - vertex.Y);
                _directionOut = Direction(next.X - vertex.X, next.Y - vertex.Y);
                _radius = rounding.Radius;
                _smoothing = rounding.Smoothing;
                _cosine = Dot(_directionIn, _directionOut);
                _sine = MathF.Sqrt(1 - Square(_cosine));
                ExpectedRoundCut = _sine > 1e-3f ? _radius * (_cosine + 1) / _sine : 0f;
            }
            else
            {
                _directionIn = default;
                _directionOut = default;
                _radius = 0;
                _smoothing = 0;
                _cosine = 0;
                _sine = 0;
                ExpectedRoundCut = 0;
            }
        }

        /// <summary>How far the side has to be cut to fit the rounding circle, before smoothing.</summary>
        internal float ExpectedRoundCut { get; }

        /// <summary>How far the side is cut once smoothing has stretched the rounding: 0 doubles the cut.</summary>
        internal float ExpectedCut => (1 + _smoothing) * ExpectedRoundCut;

        /// <summary>
        /// The corner's curves: two flanking curves and the arc between them, which is one arc when there is no smoothing.
        /// </summary>
        internal List<MaterialPolygonCubic> Cubics(float allowedCutIn, float allowedCutOut)
        {
            float allowed = MathF.Min(allowedCutIn, allowedCutOut);
            if (ExpectedRoundCut < DistanceEpsilon || allowed < DistanceEpsilon || _radius < DistanceEpsilon)
                return [MaterialPolygonCubic.StraightLine(_vertex, _vertex)];

            float roundCut = MathF.Min(allowed, ExpectedRoundCut);
            float smoothingIn = ActualSmoothing(allowedCutIn), smoothingOut = ActualSmoothing(allowedCutOut);
            float radius = _radius * roundCut / ExpectedRoundCut;
            float centerDistance = MathF.Sqrt(Square(radius) + Square(roundCut));
            Point bisector = Direction(_directionIn.X + _directionOut.X, _directionIn.Y + _directionOut.Y);
            Point center = Add(_vertex, Scale(bisector, centerDistance));
            Point intersectionIn = Add(_vertex, Scale(_directionIn, roundCut));
            Point intersectionOut = Add(_vertex, Scale(_directionOut, roundCut));

            MaterialPolygonCubic flankingIn = FlankingCurve(roundCut, smoothingIn, _previous, intersectionIn,
                intersectionOut, center, radius);
            MaterialPolygonCubic reversed = FlankingCurve(roundCut, smoothingOut, _next, intersectionOut,
                intersectionIn, center, radius);
            MaterialPolygonCubic flankingOut = new(
                reversed.Anchor1, reversed.Control1, reversed.Control0, reversed.Anchor0);
            return
            [
                flankingIn,
                MaterialPolygonCubic.CircularArc(center, flankingIn.Anchor1, flankingOut.Anchor0),
                flankingOut,
            ];
        }

        /// <summary>How much smoothing the room on this side allows, from the reference's own rule.</summary>
        private float ActualSmoothing(float allowed)
        {
            if (allowed > ExpectedCut)
                return _smoothing;
            if (allowed > ExpectedRoundCut)
                return _smoothing * (allowed - ExpectedRoundCut) / (ExpectedCut - ExpectedRoundCut);
            return 0;
        }

        /// <summary>
        /// The curve that joins a side to the rounding arc, from the reference's <c>computeFlankingCurve</c>: it leaves the
        /// side in line with it and meets the arc where the arc's tangent does.
        /// </summary>
        private MaterialPolygonCubic FlankingCurve(float roundCut, float smoothing, Point sideStart,
            Point intersection, Point otherIntersection, Point center, float radius)
        {
            Point sideDirection = Direction(sideStart.X - _vertex.X, sideStart.Y - _vertex.Y);
            Point curveStart = Add(_vertex, Scale(sideDirection, roundCut * (1 + smoothing)));
            // With smoothing, part of the arc is given up: none of it at 0, all of it at 1.
            Point between = Scale(Add(intersection, otherIntersection), .5f);
            Point target = Lerp(intersection, between, smoothing);
            Point curveEnd = Add(center, Scale(Direction(target.X - center.X, target.Y - center.Y), radius));
            Point tangent = Rotate90(Subtract(curveEnd, center));
            Point anchorEnd = LineIntersection(sideStart, sideDirection, curveEnd, tangent) ?? intersection;
            Point anchorStart = Scale(Add(curveStart, Scale(anchorEnd, 2)), 1f / 3f);
            return new MaterialPolygonCubic(curveStart, anchorStart, anchorEnd, curveEnd);
        }
    }
}

