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
            if (progress[i + 1] - progress[i] <= Tolerance)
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
        if (cutPoint < Tolerance)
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

/// <summary>A piece of a measured outline: its curve and where along the shape it starts and ends.</summary>
internal sealed class MaterialMeasuredCubic
{
    internal MaterialMeasuredCubic(MaterialPolygonCubic cubic, float startOutlineProgress, float endOutlineProgress)
    {
        Cubic = cubic;
        StartOutlineProgress = startOutlineProgress;
        EndOutlineProgress = endOutlineProgress;
        MeasuredSize = MaterialLengthMeasurer.Instance.Measure(cubic);
    }

    internal MaterialPolygonCubic Cubic { get; }

    internal float StartOutlineProgress { get; }

    internal float EndOutlineProgress { get; set; }

    internal float MeasuredSize { get; }

    /// <summary>Cuts this piece in two at a position along the outline, from the reference's <c>cutAtProgress</c>.</summary>
    internal (MaterialMeasuredCubic Before, MaterialMeasuredCubic After) CutAtProgress(float cutOutlineProgress)
    {
        float bounded = Math.Clamp(cutOutlineProgress, StartOutlineProgress, EndOutlineProgress);
        float size = EndOutlineProgress - StartOutlineProgress;
        float relative = size > 0 ? (bounded - StartOutlineProgress) / size : 0;
        float t = MaterialLengthMeasurer.Instance.FindCutPoint(Cubic, relative * MeasuredSize);
        (MaterialPolygonCubic first, MaterialPolygonCubic second) = Cubic.Split(Math.Clamp(t, 0f, 1f));
        return (
            new MaterialMeasuredCubic(first, StartOutlineProgress, bounded),
            new MaterialMeasuredCubic(second, bounded, EndOutlineProgress));
    }
}

/// <summary>A corner or edge of a measured outline with the progress it sits at, from <c>ProgressableFeature</c>.</summary>
internal sealed class MaterialMeasuredFeature
{
    internal MaterialMeasuredFeature(float progress, MaterialPolygonFeature feature, Point point)
    {
        Progress = progress;
        Feature = feature;
        Point = point;
    }

    internal float Progress { get; }

    internal MaterialPolygonFeature Feature { get; }

    /// <summary>The point that stands for the feature when two outlines' features are compared.</summary>
    internal Point Point { get; }
}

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

/// <summary>How a measured outline's curves are counted, from the reference's <c>Measurer</c>.</summary>
internal interface IMaterialMeasurer
{
    /// <summary>How big a curve is, by whatever measure the implementation counts.</summary>
    float Measure(MaterialPolygonCubic cubic);

    /// <summary>Where along the curve its measure reaches the given value.</summary>
    float FindCutPoint(MaterialPolygonCubic cubic, float measure);
}
