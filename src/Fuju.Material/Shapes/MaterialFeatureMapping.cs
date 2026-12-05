// Adapted from androidx.graphics:graphics-shapes 1.0.1 (FeatureMapping.kt, FloatMapping.kt), Copyright 2023-2024 The Android
// Open Source Project, Apache License 2.0. Material3 1.5.0 pins androidx.graphics:graphics-shapes:1.0.1.

using static Fuju.Material.MaterialPolygonMath;

namespace Fuju.Material;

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

