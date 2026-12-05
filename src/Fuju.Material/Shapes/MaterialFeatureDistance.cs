// Adapted from androidx.graphics:graphics-shapes 1.0.1 (FeatureMapping.kt), Copyright 2023-2024 The Android
// Open Source Project, Apache License 2.0.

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
