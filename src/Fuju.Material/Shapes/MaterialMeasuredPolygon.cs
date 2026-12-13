// Adapted from androidx.graphics:graphics-shapes 1.0.1 (PolygonMeasure.kt, FloatMapping.kt), Copyright 2023-2024 The
// Android Open Source Project, Apache License 2.0. Material3 1.5.0 pins androidx.graphics:graphics-shapes:1.0.1.

using static Fuju.Material.MaterialPolygonMath;

namespace Fuju.Material;

/// <summary>
/// A polygon's outline cut into measurable pieces with their positions along it, from the reference's
/// <c>MeasuredPolygon</c>: morphing needs to know where along each shape a curve sits before it can pair them up.
/// </summary>
internal sealed class MaterialMeasuredPolygon
{
    private MaterialMeasuredPolygon(MaterialMeasuredFeature[] features, MaterialMeasuredCubic[] cubics)
    {
        Features = features;
        Cubics = cubics;
    }

    /// <summary>The corners and edges with the progress at which each sits.</summary>
    internal IReadOnlyList<MaterialMeasuredFeature> Features { get; }

    /// <summary>The outline's pieces, in order, each with the progress range it covers.</summary>
    internal IReadOnlyList<MaterialMeasuredCubic> Cubics { get; }

    /// <summary>
    /// Measures a polygon: its curves are laid end to end, their lengths (as the measurer counts them) become the outline's
    /// progress, and each corner is placed at the middle of the curve that represents it.
    /// </summary>
    internal static MaterialMeasuredPolygon Measure(MaterialPolygon polygon)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        List<MaterialPolygonCubic> cubics = [];
        List<(MaterialPolygonFeature Feature, int Index)> featureCubics = [];
        foreach (MaterialPolygonFeature feature in polygon.Features)
        {
            for (int i = 0; i < feature.Cubics.Count; i++)
            {
                if (feature.IsCorner && i == feature.Cubics.Count / 2)
                    featureCubics.Add((feature, cubics.Count));
                cubics.Add(feature.Cubics[i]);
            }
        }

        var measures = new float[cubics.Count + 1];
        for (int i = 0; i < cubics.Count; i++)
            measures[i + 1] = measures[i] + MaterialLengthMeasurer.Instance.Measure(cubics[i]);
        float total = measures[^1];
        var progress = new float[measures.Length];
        for (int i = 0; i < measures.Length; i++)
            progress[i] = total > 0 ? measures[i] / total : 0;

        List<MaterialMeasuredCubic> measured = [];
        float start = 0;
        for (int i = 0; i < cubics.Count; i++)
        {
            if (progress[i + 1] - progress[i] <= DistanceEpsilon)
                continue;
            measured.Add(new MaterialMeasuredCubic(cubics[i], start, progress[i + 1]));
            start = progress[i + 1];
        }

        if (measured.Count > 0)
            measured[^1].EndOutlineProgress = 1;

        List<MaterialMeasuredFeature> features = [];
        foreach ((MaterialPolygonFeature feature, int index) in featureCubics)
        {
            float at = PositiveModulo((progress[index] + progress[index + 1]) / 2, 1);
            features.Add(new MaterialMeasuredFeature(at, feature, MaterialFeatureMapping.Representative(feature)));
        }

        return new MaterialMeasuredPolygon([.. features], [.. measured]);
    }

    /// <summary>
    /// The same outline started at another position along it, from the reference's <c>cutAndShift</c>: the curve crossing that
    /// position is cut, and the two halves go to opposite ends so the outline still reads in order.
    /// </summary>
    internal MaterialMeasuredPolygon CutAndShift(float cutPoint)
    {
        if (cutPoint < DistanceEpsilon)
            return this;

        int targetIndex = -1;
        for (int i = 0; i < Cubics.Count; i++)
        {
            if (cutPoint >= Cubics[i].StartOutlineProgress && cutPoint <= Cubics[i].EndOutlineProgress)
            {
                targetIndex = i;
                break;
            }
        }

        if (targetIndex < 0)
            return this;

        MaterialMeasuredCubic target = Cubics[targetIndex];
        (MaterialMeasuredCubic before, MaterialMeasuredCubic after) = target.CutAtProgress(cutPoint);

        List<MaterialPolygonCubic> rotated = [after.Cubic];
        for (int i = 1; i < Cubics.Count; i++)
            rotated.Add(Cubics[(i + targetIndex) % Cubics.Count].Cubic);
        rotated.Add(before.Cubic);

        var progress = new float[Cubics.Count + 2];
        progress[0] = 0;
        progress[^1] = 1;
        for (int i = 1; i < Cubics.Count + 1; i++)
        {
            int cubicIndex = (targetIndex + i - 1) % Cubics.Count;
            progress[i] = PositiveModulo(Cubics[cubicIndex].EndOutlineProgress - cutPoint, 1);
        }

        // Re-measure the rotated outline so its pieces carry the progress they now cover.
        var measures = new float[rotated.Count + 1];
        for (int i = 0; i < rotated.Count; i++)
            measures[i + 1] = measures[i] + MaterialLengthMeasurer.Instance.Measure(rotated[i]);
        float total = measures[^1];
        List<MaterialMeasuredCubic> measured = [];
        float start = 0;
        for (int i = 0; i < rotated.Count; i++)
        {
            float end = total > 0 ? measures[i + 1] / total : 0;
            if (end - start > Tolerance)
            {
                measured.Add(new MaterialMeasuredCubic(rotated[i], start, end));
                start = end;
            }
        }

        if (measured.Count > 0)
            measured[^1].EndOutlineProgress = 1;

        List<MaterialMeasuredFeature> features = [];
        foreach (MaterialMeasuredFeature feature in Features)
            features.Add(new MaterialMeasuredFeature(PositiveModulo(feature.Progress - cutPoint, 1), feature.Feature,
                feature.Point));

        return new MaterialMeasuredPolygon([.. features], [.. measured]);
    }

    /// <summary>A progress wrapped into [0, 1), from the reference's <c>positiveModulo</c>.</summary>
    internal static float PositiveModulo(float value, int modulo) => ((value % modulo) + modulo) % modulo;
}

