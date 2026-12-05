// Adapted from androidx.graphics:graphics-shapes 1.0.1 (Cubic.kt), Copyright 2022-2024 The Android Open Source Project,
// Apache License 2.0. Material3 1.5.0 pins androidx.graphics:graphics-shapes:1.0.1.

using static Fuju.Material.MaterialPolygonMath;

namespace Fuju.Material;

/// <summary>
/// One cubic curve of a polygon's outline, from the reference's <c>Cubic</c>: two anchors and the two control points that
/// shape the curve between them.
/// </summary>
public readonly struct MaterialPolygonCubic : IEquatable<MaterialPolygonCubic>
{
    /// <summary>Creates a cubic curve from its anchors and control points, in the reference's order.</summary>
    public MaterialPolygonCubic(Point Anchor0, Point Control0, Point Control1, Point Anchor1)
    {
        this.Anchor0 = Anchor0;
        this.Control0 = Control0;
        this.Control1 = Control1;
        this.Anchor1 = Anchor1;
    }

    /// <summary>The curve's start.</summary>
    public Point Anchor0 { get; init; }

    /// <summary>The control point that shapes its start.</summary>
    public Point Control0 { get; init; }

    /// <summary>The control point that shapes its end.</summary>
    public Point Control1 { get; init; }

    /// <summary>The curve's end.</summary>
    public Point Anchor1 { get; init; }

    /// <summary>
    /// Whether the curve is a point: the reference drops such curves from an outline, since they add nothing and can leave
    /// seams in a filled shape.
    /// </summary>
    internal bool IsZeroLength =>
        Distance(Anchor0, Anchor1) < Tolerance &&
        Distance(Anchor0, Control0) < Tolerance &&
        Distance(Anchor0, Control1) < Tolerance;

    /// <summary>Whether the curve is a straight line, which the reference draws for an unrounded corner's edge.</summary>
    internal bool IsStraight => Distance(Anchor0, Anchor1) < Tolerance;

    /// <summary>The point at a fraction along the curve, from the reference's <c>Cubic.pointOnCurve</c>.</summary>
    public Point PointOnCurve(float t)
    {
        float r = 1 - t;
        float a = r * r * r, b = 3 * r * r * t, c = 3 * r * t * t, d = t * t * t;
        return new Point(
            (a * Anchor0.X) + (b * Control0.X) + (c * Control1.X) + (d * Anchor1.X),
            (a * Anchor0.Y) + (b * Control0.Y) + (c * Control1.Y) + (d * Anchor1.Y));
    }

    /// <summary>The curve's end heading, as a unit vector from its second control point to its last anchor.</summary>
    internal Point EndDirection => Direction(Anchor1.X - Control1.X, Anchor1.Y - Control1.Y);

    /// <summary>The curve's start heading, as a unit vector from its first anchor to its first control point.</summary>
    internal Point StartDirection => Direction(Control0.X - Anchor0.X, Control0.Y - Anchor0.Y);

    /// <summary>Splits the curve in two at a fraction along it, from the reference's <c>Cubic.split</c>.</summary>
    public (MaterialPolygonCubic Start, MaterialPolygonCubic End) Split(float t)
    {
        Point p0 = Lerp(Anchor0, Control0, t);
        Point p1 = Lerp(Control0, Control1, t);
        Point p2 = Lerp(Control1, Anchor1, t);
        Point q0 = Lerp(p0, p1, t);
        Point q1 = Lerp(p1, p2, t);
        Point r = Lerp(q0, q1, t);
        return (new MaterialPolygonCubic(Anchor0, p0, q0, r), new MaterialPolygonCubic(r, q1, p2, Anchor1));
    }

    /// <inheritdoc/>
    public bool Equals(MaterialPolygonCubic other) =>
        Anchor0.Equals(other.Anchor0) && Control0.Equals(other.Control0) &&
        Control1.Equals(other.Control1) && Anchor1.Equals(other.Anchor1);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialPolygonCubic other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Anchor0, Control0, Control1, Anchor1);

    /// <summary>A straight line between two points, from the reference's <c>Cubic.straightLine</c>.</summary>
    internal static MaterialPolygonCubic StraightLine(Point from, Point to) => new(
        from,
        Lerp(from, to, 1f / 3f),
        Lerp(from, to, 2f / 3f),
        to);

    /// <summary>
    /// The cubic that follows the arc of a circle from one point to another, from the reference's
    /// <c>Cubic.circularArc</c>: its control points are placed at the arc's tangents so the curve stays on the circle.
    /// </summary>
    internal static MaterialPolygonCubic CircularArc(Point center, Point from, Point to)
    {
        Point fromDirection = Direction(from.X - center.X, from.Y - center.Y);
        Point toDirection = Direction(to.X - center.X, to.Y - center.Y);
        Point rotatedFrom = Rotate90(fromDirection);
        Point rotatedTo = Rotate90(toDirection);
        bool clockwise = Dot(rotatedFrom, to.X - center.X, to.Y - center.Y) >= 0;
        float cosine = Dot(fromDirection, toDirection);
        if (cosine > 0.999f)
            return StraightLine(from, to);

        float k = Distance(from, center) * 4f / 3f *
            ((MathF.Sqrt(2 * (1 - cosine)) - MathF.Sqrt(1 - (cosine * cosine))) / (1 - cosine)) *
            (clockwise ? 1f : -1f);
        return new MaterialPolygonCubic(
            from,
            new Point(from.X + (rotatedFrom.X * k), from.Y + (rotatedFrom.Y * k)),
            new Point(to.X - (rotatedTo.X * k), to.Y - (rotatedTo.Y * k)),
            to);
    }
}
