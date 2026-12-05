// Adapted from androidx.graphics:graphics-shapes 1.0.1 (PolygonMeasure.kt), Copyright 2023-2024 The Android
// Open Source Project, Apache License 2.0.

namespace Fuju.Material;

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
