// Adapted from androidx.graphics:graphics-shapes 1.0.1 (PolygonMeasure.kt), Copyright 2023-2024 The Android
// Open Source Project, Apache License 2.0. Material3 1.5.0 pins androidx.graphics:graphics-shapes:1.0.1.

namespace Fuju.Material;

/// <summary>
/// Measures a curve by the angle it sweeps about a polygon's centre, from the reference's <c>AngleMeasurer</c>, which is
/// what its <c>Morph</c> measures both shapes with.
/// </summary>
internal sealed class MaterialAngleMeasurer(Point center) : IMaterialMeasurer
{
    private const float TwoPi = MathF.PI * 2;

    /// <inheritdoc/>
    public float Measure(MaterialPolygonCubic cubic)
    {
        float swept = PositiveModulo(Angle(cubic.Anchor1) - Angle(cubic.Anchor0), TwoPi);
        // Avoid an empty cubic to measure almost TwoPi.
        return swept > TwoPi - MaterialPolygonMath.DistanceEpsilon ? 0 : swept;
    }

    /// <inheritdoc/>
    public float FindCutPoint(MaterialPolygonCubic cubic, float measure)
    {
        float angle0 = Angle(cubic.Anchor0);
        // Source: Utils.kt, findMinimum: a ternary search, here with tolerance 1e-5.
        float a = 0, b = 1;
        while (b - a > 1e-5f)
        {
            float c1 = ((2 * a) + b) / 3, c2 = ((2 * b) + a) / 3;
            if (Off(c1) < Off(c2))
                b = c2;
            else
                a = c1;
        }

        return (a + b) / 2;

        float Off(float t) => MathF.Abs(PositiveModulo(Angle(cubic.PointOnCurve(t)) - angle0, TwoPi) - measure);
    }

    // Source: Utils.kt, angle.
    private float Angle(Point point) => (MathF.Atan2(point.Y - center.Y, point.X - center.X) + TwoPi) % TwoPi;

    private static float PositiveModulo(float value, float modulo) => ((value % modulo) + modulo) % modulo;
}
