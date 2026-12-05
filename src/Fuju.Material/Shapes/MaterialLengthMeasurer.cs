// Adapted from androidx.graphics:graphics-shapes 1.0.1 (FloatMapping.kt), Copyright 2023-2024 The Android
// Open Source Project, Apache License 2.0.

using static Fuju.Material.MaterialPolygonMath;

namespace Fuju.Material;

/// <summary>
/// Measures an outline by its length, from the reference's <c>LengthMeasurer</c>: three chords approximate each curve, which
/// is within a couple of percent of a circular arc's true length, the worst case for these shapes.
/// </summary>
internal sealed class MaterialLengthMeasurer : IMaterialMeasurer
{
    private const int Segments = 3;

    internal static MaterialLengthMeasurer Instance { get; } = new();

    /// <inheritdoc/>
    public float Measure(MaterialPolygonCubic cubic) => ClosestProgressTo(cubic, float.PositiveInfinity).Length;

    /// <inheritdoc/>
    public float FindCutPoint(MaterialPolygonCubic cubic, float measure) => ClosestProgressTo(cubic, measure).Progress;

    private static (float Progress, float Length) ClosestProgressTo(MaterialPolygonCubic cubic, float threshold)
    {
        float total = 0, remainder = threshold;
        Point previous = cubic.Anchor0;
        for (int i = 1; i <= Segments; i++)
        {
            float progress = i / (float)Segments;
            Point point = cubic.PointOnCurve(progress);
            float segment = Distance(point, previous);
            if (segment >= remainder)
                return (progress - ((1 - (remainder / segment)) / Segments), threshold);
            remainder -= segment;
            total += segment;
            previous = point;
        }

        return (1, total);
    }
}
