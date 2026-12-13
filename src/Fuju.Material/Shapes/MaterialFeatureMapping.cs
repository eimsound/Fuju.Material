// Adapted from androidx.graphics:graphics-shapes 1.0.1 (FeatureMapping.kt, FloatMapping.kt), Copyright 2023-2024 The Android
// Open Source Project, Apache License 2.0. Material3 1.5.0 pins androidx.graphics:graphics-shapes:1.0.1.

namespace Fuju.Material;

/// <summary>
/// Pairs the corners of two outlines, from the reference's <c>featureMapper</c>: each corner of the shape with fewer is
/// given, in order round the outline, the nearest corner of the other that still leaves enough for the corners after it.
/// </summary>
internal static class MaterialFeatureMapping
{
    /// <summary>The progress in the first shape of each paired corner, and the progress in the second it maps to.</summary>
    internal static MaterialProgressMapper Map(
        IReadOnlyList<MaterialMeasuredFeature> first, IReadOnlyList<MaterialMeasuredFeature> second)
    {
        List<MaterialMeasuredFeature> cornersFirst = [.. first.Where(feature => feature.Feature.IsCorner)];
        List<MaterialMeasuredFeature> cornersSecond = [.. second.Where(feature => feature.Feature.IsCorner)];
        if (cornersFirst.Count == 0 || cornersSecond.Count == 0)
        {
            // Source: FloatMapping.kt, DoubleMapper.Identity. Ours: used where a shape has no corner to pair; a
            // RoundedPolygon always has one.
            return new MaterialProgressMapper([(0, 0), (.5f, .5f)]);
        }

        List<MaterialMeasuredFeature> one, two;
        if (cornersFirst.Count > cornersSecond.Count)
        {
            one = DoMapping(cornersSecond, cornersFirst);
            two = cornersSecond;
        }
        else
        {
            one = cornersFirst;
            two = DoMapping(cornersFirst, cornersSecond);
        }

        var mapping = new (float From, float To)[Math.Min(one.Count, two.Count)];
        for (int i = 0; i < mapping.Length; i++)
            mapping[i] = (one[i].Progress, two[i].Progress);
        return new MaterialProgressMapper(mapping);
    }

    // Source: FeatureMapping.kt, featureDistSquared: corners of different concavity are infinitely far apart, and the
    // rest are as far apart as the middles of their chords.
    private static float DistanceSquared(MaterialPolygonFeature first, MaterialPolygonFeature second)
    {
        if (first.IsCorner && second.IsCorner && first.Convex != second.Convex)
            return float.MaxValue;
        float dx = ((first.Cubics[0].Anchor0.X + first.Cubics[^1].Anchor1.X) / 2) -
            ((second.Cubics[0].Anchor0.X + second.Cubics[^1].Anchor1.X) / 2);
        float dy = ((first.Cubics[0].Anchor0.Y + first.Cubics[^1].Anchor1.Y) / 2) -
            ((second.Cubics[0].Anchor0.Y + second.Cubics[^1].Anchor1.Y) / 2);
        return (dx * dx) + (dy * dy);
    }

    // Source: FeatureMapping.kt, doMapping: the first pick is the nearest of all, and each later one the nearest among
    // those after the last pick that leave one each for the features still to come.
    private static List<MaterialMeasuredFeature> DoMapping(
        List<MaterialMeasuredFeature> first, List<MaterialMeasuredFeature> second)
    {
        int m = first.Count, n = second.Count;
        int start = Nearest(first[0], second, 0, n - 1);
        List<MaterialMeasuredFeature> result = [second[start]];
        int lastPicked = start;
        for (int i = 1; i < m; i++)
        {
            int last = start - (m - i);
            if (last <= lastPicked)
                last += n;
            int best = Nearest(first[i], second, lastPicked + 1, last);
            result.Add(second[best % n]);
            lastPicked = best;
        }

        return result;
    }

    private static int Nearest(MaterialMeasuredFeature feature, List<MaterialMeasuredFeature> among, int from, int to)
    {
        int best = from;
        float nearest = float.PositiveInfinity;
        for (int i = from; i <= to; i++)
        {
            float distance = DistanceSquared(feature.Feature, among[i % among.Count].Feature);
            if (distance < nearest)
            {
                nearest = distance;
                best = i;
            }
        }

        return best;
    }

    /// <summary>Whether a progress lies in a range that may wrap, from <c>progressInRange</c>.</summary>
    internal static bool ProgressInRange(float progress, float from, float to) =>
        to >= from ? progress >= from && progress <= to : progress >= from || progress <= to;
}
