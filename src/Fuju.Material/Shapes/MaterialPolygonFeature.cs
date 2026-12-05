// Adapted from androidx.graphics:graphics-shapes 1.0.1 (Features.kt), Copyright 2022-2024 The Android
// Open Source Project, Apache License 2.0.

using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>One part of a polygon's outline: a rounded corner, or the straight edge that follows it.</summary>
internal sealed class MaterialPolygonFeature
{
    private MaterialPolygonFeature(IReadOnlyList<MaterialPolygonCubic> cubics, bool isCorner, bool convex, Point vertex,
        MaterialCornerRounding rounding)
    {
        Cubics = cubics;
        IsCorner = isCorner;
        Convex = convex;
        Vertex = vertex;
        Rounding = rounding;
    }

    internal IReadOnlyList<MaterialPolygonCubic> Cubics { get; }

    internal bool IsCorner { get; }

    internal bool Convex { get; }

    /// <summary>The vertex this corner rounds, which is where its point of the outline is.</summary>
    internal Point Vertex { get; }

    internal MaterialCornerRounding Rounding { get; }

    internal static MaterialPolygonFeature Corner(IReadOnlyList<MaterialPolygonCubic> cubics, bool convex, Point vertex,
        MaterialCornerRounding rounding) => new(cubics, true, convex, vertex, rounding);

    internal static MaterialPolygonFeature Edge(IReadOnlyList<MaterialPolygonCubic> cubics) =>
        new(cubics, false, false, default, default);
}
