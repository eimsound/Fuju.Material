// Adapted from androidx.graphics:graphics-shapes 1.0.1 (FeatureMapping.kt, FloatMapping.kt), Copyright 2023-2024 The Android
// Open Source Project, Apache License 2.0. Material3 1.5.0 pins androidx.graphics:graphics-shapes:1.0.1.

using static Fuju.Material.MaterialPolygonMath;

namespace Fuju.Material;

/// <summary>Two features and how far apart their representative points are, which orders the pairs of a mapping.</summary>
/// <param name="Distance">The squared distance between the two points.</param>
/// <param name="First">The feature of the first shape.</param>
/// <param name="Second">The feature of the second shape.</param>
internal readonly struct MaterialFeatureDistance(float Distance, MaterialMeasuredFeature First, MaterialMeasuredFeature Second)
{
    /// <summary>The squared distance between the two points.</summary>
    internal float Distance { get; } = Distance;

    /// <summary>The feature of the first shape.</summary>
    internal MaterialMeasuredFeature First { get; } = First;

    /// <summary>The feature of the second shape.</summary>
    internal MaterialMeasuredFeature Second { get; } = Second;
}

/// <summary>
/// Pairs the corners of two outlines by where they sit on each shape, from the reference's <c>featureMapper</c>: the closest
/// pairs are taken first, each corner is paired once, and no pair may make the mapping cross itself.
/// </summary>
internal static class MaterialFeatureMapping
{
    /// <summary>The progress in the first shape of each paired corner, and the progress in the second it maps to.</summary>
    internal static MaterialProgressMapper Map(
        IReadOnlyList<MaterialMeasuredFeature> first, IReadOnlyList<MaterialMeasuredFeature> second)
    {
        List<MaterialMeasuredFeature> cornersFirst = [.. first.Where(feature => feature.Feature.IsCorner)];
        List<MaterialMeasuredFeature> cornersSecond = [.. second.Where(feature => feature.Feature.IsCorner)];
        return new MaterialProgressMapper(DoMapping(cornersFirst, cornersSecond));
    }

    /// <summary>The point that stands for a feature, from <c>featureRepresentativePoint</c>: the middle of its curve.</summary>
    internal static Point Representative(MaterialPolygonFeature feature) => new(
        (feature.Cubics[0].Anchor0.X + feature.Cubics[^1].Anchor1.X) / 2,
        (feature.Cubics[0].Anchor0.Y + feature.Cubics[^1].Anchor1.Y) / 2);

    private static (float From, float To)[] DoMapping(
        IReadOnlyList<MaterialMeasuredFeature> first, IReadOnlyList<MaterialMeasuredFeature> second)
    {
        var candidates = new List<MaterialFeatureDistance>();
        foreach (MaterialMeasuredFeature one in first)
        {
            foreach (MaterialMeasuredFeature two in second)
            {
                // A convex corner only pairs with a convex one: a notch that morphed into a bump would turn the shape inside
                // out on the way, so the reference refuses those pairs outright.
                if (one.Feature.Convex != two.Feature.Convex)
                    continue;
                candidates.Add(new MaterialFeatureDistance(DistanceSquared(one.Point, two.Point), one, two));
            }
        }

        candidates.Sort(static (a, b) => a.Distance.CompareTo(b.Distance));

        if (candidates.Count == 0)
            return [(0, 0), (.5f, .5f)];
        if (candidates.Count == 1)
        {
            float from = candidates[0].First.Progress, to = candidates[0].Second.Progress;
            return [(from, to), (PositiveModulo(from + .5f), PositiveModulo(to + .5f))];
        }

        var mapping = new List<(float From, float To)>();
        var usedFirst = new HashSet<MaterialMeasuredFeature>();
        var usedSecond = new HashSet<MaterialMeasuredFeature>();
        foreach (MaterialFeatureDistance candidate in candidates)
            AddMapping(mapping, usedFirst, usedSecond, candidate.First, candidate.Second);

        return mapping.Count >= 2 ? [.. mapping] : [(0, 0), (.5f, .5f)];
    }

    private static void AddMapping(List<(float From, float To)> mapping, HashSet<MaterialMeasuredFeature> usedFirst,
        HashSet<MaterialMeasuredFeature> usedSecond, MaterialMeasuredFeature one, MaterialMeasuredFeature two)
    {
        if (usedFirst.Contains(one) || usedSecond.Contains(two))
            return;

        int index = mapping.FindIndex(entry => entry.From >= one.Progress);
        int insertion = index < 0 ? mapping.Count : index;
        int count = mapping.Count;
        if (count >= 1)
        {
            (float beforeFrom, float beforeTo) = mapping[(insertion + count - 1) % count];
            (float afterFrom, float afterTo) = mapping[insertion % count];
            if (ProgressDistance(one.Progress, beforeFrom) < Tolerance ||
                ProgressDistance(one.Progress, afterFrom) < Tolerance ||
                ProgressDistance(two.Progress, beforeTo) < Tolerance ||
                ProgressDistance(two.Progress, afterTo) < Tolerance)
            {
                return;
            }

            // The mapping may wrap once; a second crossing would make it ambiguous.
            if (count > 1 && !ProgressInRange(two.Progress, beforeTo, afterTo))
                return;
        }

        mapping.Insert(insertion, (one.Progress, two.Progress));
        usedFirst.Add(one);
        usedSecond.Add(two);
    }

    /// <summary>Whether a progress lies in a range that may wrap, from <c>progressInRange</c>.</summary>
    internal static bool ProgressInRange(float progress, float from, float to) =>
        to >= from ? progress >= from && progress <= to : progress >= from || progress <= to;

    /// <summary>The distance between two progresses, which may wrap: 0.99 and 0.01 are 0.02 apart.</summary>
    internal static float ProgressDistance(float first, float second)
    {
        float difference = MathF.Abs(first - second);
        return MathF.Min(difference, 1 - difference);
    }

    private static float PositiveModulo(float value) => MaterialMeasuredPolygon.PositiveModulo(value, 1);
}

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
