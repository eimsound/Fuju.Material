// Adapted from androidx.graphics:graphics-shapes 1.0.1 (PolygonMeasure.kt), Copyright 2023-2024 The Android
// Open Source Project, Apache License 2.0.

namespace Fuju.Material;

/// <summary>How a measured outline's curves are counted, from the reference's <c>Measurer</c>.</summary>
internal interface IMaterialMeasurer
{
    /// <summary>How big a curve is, by whatever measure the implementation counts.</summary>
    float Measure(MaterialPolygonCubic cubic);

    /// <summary>Where along the curve its measure reaches the given value.</summary>
    float FindCutPoint(MaterialPolygonCubic cubic, float measure);
}
