// Adapted from androidx.graphics:graphics-shapes 1.0.1 (FeatureMapping.kt), Copyright 2023-2024 The Android
// Open Source Project, Apache License 2.0.

namespace Fuju.Material;

/// <summary>A corner of a measured outline with the progress it sits at, from <c>ProgressableFeature</c>.</summary>
internal sealed class MaterialMeasuredFeature
{
    internal MaterialMeasuredFeature(float progress, MaterialPolygonFeature feature)
    {
        Progress = progress;
        Feature = feature;
    }

    internal float Progress { get; }

    internal MaterialPolygonFeature Feature { get; }
}
