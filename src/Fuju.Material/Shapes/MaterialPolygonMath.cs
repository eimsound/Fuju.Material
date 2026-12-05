// Adapted from androidx.graphics:graphics-shapes 1.0.1 (Utils.kt), Copyright 2022-2024 The Android Open Source Project,
// Apache License 2.0. Material3 1.5.0 pins androidx.graphics:graphics-shapes:1.0.1.

namespace Fuju.Material;

/// <summary>A box under construction, which the shapes accumulate into point by point.</summary>
internal struct MaterialBounds
{
    private float _minX, _minY, _maxX, _maxY;
    private bool _any;

    /// <summary>Grows the box to hold a point.</summary>
    internal MaterialBounds Include(Point point)
    {
        if (!_any)
        {
            _minX = _maxX = point.X;
            _minY = _maxY = point.Y;
            _any = true;
            return this;
        }

        _minX = MathF.Min(_minX, point.X);
        _minY = MathF.Min(_minY, point.Y);
        _maxX = MathF.Max(_maxX, point.X);
        _maxY = MathF.Max(_maxY, point.Y);
        return this;
    }

    /// <summary>The box, or an empty rect when nothing was added.</summary>
    internal readonly Rect ToRect() => _any ? new Rect(_minX, _minY, _maxX - _minX, _maxY - _minY) : default;
}

/// <summary>The plane geometry the polygon family shares: distances, unit directions, turns and intersections.</summary>
internal static class MaterialPolygonMath
{
    /// <summary>How close two points have to be to count as one, from the reference's <c>DistanceEpsilon</c>.</summary>
    internal const float Tolerance = 1e-6f;

    internal static float Distance(Point from, Point to) => Distance(from.X - to.X, from.Y - to.Y);

    internal static float Distance(float x, float y) => MathF.Sqrt((x * x) + (y * y));

    internal static float DistanceSquared(Point from, Point to)
    {
        float x = from.X - to.X, y = from.Y - to.Y;
        return (x * x) + (y * y);
    }

    /// <summary>The unit direction from the origin to the point, or the origin when the point is the origin.</summary>
    internal static Point Direction(float x, float y)
    {
        float length = Distance(x, y);
        return length > 0 ? new Point(x / length, y / length) : default;
    }

    internal static float Dot(Point a, float x, float y) => (a.X * x) + (a.Y * y);

    internal static float Dot(Point a, Point b) => (a.X * b.X) + (a.Y * b.Y);

    /// <summary>Turns a vector a quarter turn clockwise, as the reference's <c>rotate90</c> does.</summary>
    internal static Point Rotate90(Point point) => new(-point.Y, point.X);

    internal static Point Add(Point a, Point b) => new(a.X + b.X, a.Y + b.Y);

    internal static Point Subtract(Point a, Point b) => new(a.X - b.X, a.Y - b.Y);

    internal static Point Scale(Point point, float by) => new(point.X * by, point.Y * by);

    internal static Point Lerp(Point from, Point to, float amount) =>
        new(from.X + ((to.X - from.X) * amount), from.Y + ((to.Y - from.Y) * amount));

    internal static float Lerp(float from, float to, float amount) => from + ((to - from) * amount);

    /// <summary>
    /// Where the line through <paramref name="point"/> along <paramref name="direction"/> meets the line through
    /// <paramref name="otherPoint"/> along <paramref name="otherDirection"/>, or nothing when they are parallel.
    /// </summary>
    internal static Point? LineIntersection(Point point, Point direction, Point otherPoint, Point otherDirection)
    {
        Point rotated = Rotate90(otherDirection);
        float denominator = Dot(direction, rotated);
        if (MathF.Abs(denominator) < Tolerance)
            return null;
        float numerator = Dot(Subtract(otherPoint, point), rotated);
        if (MathF.Abs(denominator) < Tolerance * MathF.Abs(numerator))
            return null;
        return Add(point, Scale(direction, numerator / denominator));
    }

    internal static float Square(float value) => value * value;

    internal static float ToRadians(float degrees) => degrees / 360f * MathF.Tau;

    /// <summary>The angle of the point around the given centre, in degrees.</summary>
    internal static float AngleDegrees(Point point, Point center) =>
        MathF.Atan2(point.Y - center.Y, point.X - center.X) * 180f / MathF.PI;

    /// <summary>Turns a point around a centre by an angle in degrees.</summary>
    internal static Point RotateDegrees(Point point, float degrees, Point center)
    {
        float angle = ToRadians(degrees);
        float x = point.X - center.X, y = point.Y - center.Y;
        return new Point(
            center.X + (x * MathF.Cos(angle)) - (y * MathF.Sin(angle)),
            center.Y + (x * MathF.Sin(angle)) + (y * MathF.Cos(angle)));
    }
}
