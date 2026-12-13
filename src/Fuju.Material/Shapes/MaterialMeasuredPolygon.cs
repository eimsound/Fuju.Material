// Adapted from androidx.graphics:graphics-shapes 1.0.1 (PolygonMeasure.kt), Copyright 2023-2024 The Android Open Source
// Project, Apache License 2.0. Material3 1.5.0 pins androidx.graphics:graphics-shapes:1.0.1.

using static Fuju.Material.MaterialPolygonMath;

namespace Fuju.Material;

/// <summary>
/// A polygon's outline cut into measurable pieces with their positions along it, from the reference's
/// <c>MeasuredPolygon</c>: morphing needs to know where along each shape a curve sits before it can pair them up.
/// </summary>
internal sealed class MaterialMeasuredPolygon
{
    private readonly IMaterialMeasurer _measurer;

    // Source: PolygonMeasure.kt, MeasuredPolygon's constructor: a curve that covers no more than DistanceEpsilon of the
    // outline is left out, and the last piece is ended at 1.
    private MaterialMeasuredPolygon(IMaterialMeasurer measurer, MaterialMeasuredFeature[] features,
        List<MaterialPolygonCubic> cubics, float[] outlineProgress)
    {
        _measurer = measurer;
        Features = features;
        List<MaterialMeasuredCubic> measured = [];
        float start = 0;
        for (int i = 0; i < cubics.Count; i++)
        {
            if (outlineProgress[i + 1] - outlineProgress[i] > DistanceEpsilon)
            {
                measured.Add(new MaterialMeasuredCubic(measurer, cubics[i], start, outlineProgress[i + 1]));
                start = outlineProgress[i + 1];
            }
        }

        if (measured.Count > 0)
            measured[^1].EndOutlineProgress = 1;
        Cubics = measured;
    }

    /// <summary>The corners with the progress at which each sits.</summary>
    internal IReadOnlyList<MaterialMeasuredFeature> Features { get; }

    /// <summary>The outline's pieces, in order, each with the progress range it covers.</summary>
    internal IReadOnlyList<MaterialMeasuredCubic> Cubics { get; }

    /// <summary>
    /// Measures a polygon, from <c>measurePolygon</c>: its features' curves are laid end to end, their measures become the
    /// outline's progress, and each corner is placed at the middle of its middle curve.
    /// </summary>
    internal static MaterialMeasuredPolygon Measure(IMaterialMeasurer measurer, MaterialPolygon polygon)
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
            measures[i + 1] = measures[i] + measurer.Measure(cubics[i]);
        float total = measures[^1];
        var progress = new float[measures.Length];
        for (int i = 0; i < measures.Length; i++)
            progress[i] = total > 0 ? measures[i] / total : 0;

        var features = new MaterialMeasuredFeature[featureCubics.Count];
        for (int i = 0; i < features.Length; i++)
        {
            int index = featureCubics[i].Index;
            features[i] = new MaterialMeasuredFeature((progress[index] + progress[index + 1]) / 2, featureCubics[i].Feature);
        }

        return new MaterialMeasuredPolygon(measurer, features, cubics, progress);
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

        // The pieces keep the progress they had, moved back by the cut.
        var progress = new float[Cubics.Count + 2];
        progress[0] = 0;
        progress[^1] = 1;
        for (int i = 1; i < Cubics.Count + 1; i++)
        {
            int cubicIndex = (targetIndex + i - 1) % Cubics.Count;
            progress[i] = PositiveModulo(Cubics[cubicIndex].EndOutlineProgress - cutPoint, 1);
        }

        var features = new MaterialMeasuredFeature[Features.Count];
        for (int i = 0; i < features.Length; i++)
            features[i] = new MaterialMeasuredFeature(PositiveModulo(Features[i].Progress - cutPoint, 1), Features[i].Feature);

        return new MaterialMeasuredPolygon(_measurer, features, rotated, progress);
    }

    /// <summary>A progress wrapped into [0, 1), from the reference's <c>positiveModulo</c>.</summary>
    internal static float PositiveModulo(float value, int modulo) => ((value % modulo) + modulo) % modulo;
}
