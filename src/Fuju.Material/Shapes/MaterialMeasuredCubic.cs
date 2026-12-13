// Adapted from androidx.graphics:graphics-shapes 1.0.1 (PolygonMeasure.kt), Copyright 2023-2024 The Android
// Open Source Project, Apache License 2.0.

namespace Fuju.Material;

/// <summary>A piece of a measured outline: its curve and where along the shape it starts and ends.</summary>
internal sealed class MaterialMeasuredCubic
{
    private readonly IMaterialMeasurer _measurer;

    internal MaterialMeasuredCubic(IMaterialMeasurer measurer, MaterialPolygonCubic cubic, float startOutlineProgress,
        float endOutlineProgress)
    {
        _measurer = measurer;
        Cubic = cubic;
        StartOutlineProgress = startOutlineProgress;
        EndOutlineProgress = endOutlineProgress;
        MeasuredSize = measurer.Measure(cubic);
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
        float t = _measurer.FindCutPoint(Cubic, relative * MeasuredSize);
        (MaterialPolygonCubic first, MaterialPolygonCubic second) = Cubic.Split(Math.Clamp(t, 0f, 1f));
        return (
            new MaterialMeasuredCubic(_measurer, first, StartOutlineProgress, bounded),
            new MaterialMeasuredCubic(_measurer, second, bounded, EndOutlineProgress));
    }
}
