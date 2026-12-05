// Adapted from androidx.graphics:graphics-shapes 1.0.1 (FloatMapping.kt), Copyright 2023-2024 The Android
// Open Source Project, Apache License 2.0.

using static Fuju.Material.MaterialPolygonMath;

namespace Fuju.Material;

/// <summary>
/// Maps progress on one shape to progress on another, from the reference's <c>DoubleMapper</c>: the paired corners pin the
/// mapping down, and everything between them is interpolated, wrapping around the end.
/// </summary>
internal sealed class MaterialProgressMapper
{
    private readonly float[] _from;
    private readonly float[] _to;

    internal MaterialProgressMapper(IReadOnlyList<(float From, float To)> mappings)
    {
        ArgumentNullException.ThrowIfNull(mappings);
        if (mappings.Count < 2)
            throw new ArgumentException("A mapping needs at least two pinned points.", nameof(mappings));
        _from = [.. mappings.Select(entry => entry.From)];
        _to = [.. mappings.Select(entry => entry.To)];
        Array.Sort(_from, _to);
        Validate(_from);
        Validate(_to);
    }

    /// <summary>The progress on the second shape that corresponds to a progress on the first.</summary>
    internal float Map(float progress) => Linear(_from, _to, progress);

    /// <summary>The progress on the first shape that corresponds to a progress on the second.</summary>
    internal float MapBack(float progress) => Linear(_to, _from, progress);

    private static float Linear(float[] xValues, float[] yValues, float x)
    {
        x = Math.Clamp(x, 0f, 1f);
        int start = 0;
        for (int i = 0; i < xValues.Length; i++)
        {
            if (MaterialFeatureMapping.ProgressInRange(x, xValues[i], xValues[(i + 1) % xValues.Length]))
            {
                start = i;
                break;
            }
        }

        int end = (start + 1) % xValues.Length;
        float sizeX = MaterialMeasuredPolygon.PositiveModulo(xValues[end] - xValues[start], 1);
        float sizeY = MaterialMeasuredPolygon.PositiveModulo(yValues[end] - yValues[start], 1);
        float position = sizeX < 0.001f ? 0.5f : MaterialMeasuredPolygon.PositiveModulo(x - xValues[start], 1) / sizeX;
        return MaterialMeasuredPolygon.PositiveModulo(yValues[start] + (sizeY * position), 1);
    }

    /// <summary>Checks the pinned points rise with at most one wrap, which is what makes the interpolation one-to-one.</summary>
    private static void Validate(float[] values)
    {
        float previous = values[^1];
        int wraps = 0;
        foreach (float value in values)
        {
            if (value < 0 || value >= 1)
                throw new ArgumentOutOfRangeException(nameof(values), "A mapping's progress stays within [0, 1).");
            if (MaterialFeatureMapping.ProgressDistance(value, previous) <= MaterialPolygonMath.Tolerance)
                throw new ArgumentException("A mapping repeats a progress.", nameof(values));
            if (value < previous && ++wraps > 1)
                throw new ArgumentException("A mapping wraps more than once.", nameof(values));
            previous = value;
        }
    }
}
