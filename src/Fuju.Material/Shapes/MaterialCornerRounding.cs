// Adapted from androidx.graphics:graphics-shapes 1.0.1 (CornerRounding.kt), Copyright 2022-2024 The Android Open Source
// Project, Apache License 2.0. Material3 1.5.0 pins androidx.graphics:graphics-shapes:1.0.1.

using System.Diagnostics;

namespace Fuju.Material;

/// <summary>
/// How one corner of a rounded polygon is drawn, from the reference's <c>CornerRounding</c>: a radius as a fraction of
/// the space available at the corner, and an optional smoothing that stretches the rounding along the two sides meeting
/// there, which turns the circular arc into a squircle-like curve.
/// </summary>
[DebuggerDisplay("radius {Radius}, smoothing {Smoothing}")]
public readonly struct MaterialCornerRounding : IEquatable<MaterialCornerRounding>
{
    /// <summary>Creates a corner rounding.</summary>
    /// <param name="Radius">How far the rounding reaches, as a fraction of the shorter side meeting the corner: 0 leaves the
    /// corner sharp, 0.5 rounds it as far as a half.</param>
    /// <param name="Smoothing">0 draws a circular arc; 1 stretches the rounding over twice the radius along the sides.</param>
    public MaterialCornerRounding(float Radius, float Smoothing = 0f)
    {
        this.Radius = Radius;
        this.Smoothing = Smoothing;
    }

    /// <summary>How far the rounding reaches, as a fraction of the shorter side meeting the corner.</summary>
    public float Radius { get; init; }

    /// <summary>How far the rounding is stretched along the sides: 0 for a circular arc, 1 for the full stretch.</summary>
    public float Smoothing { get; init; }

    /// <summary>A corner left sharp.</summary>
    public static MaterialCornerRounding Unrounded => default;

    /// <summary>A circular corner of the given radius fraction, from the reference's <c>CornerRounding(radius)</c>.</summary>
    public static MaterialCornerRounding Arc(float radius) => new(radius, 0f);

    /// <summary>A stretched corner, from the reference's <c>CornerRounding(radius, smoothing)</c>.</summary>
    public static MaterialCornerRounding Smoothed(float radius, float smoothing) => new(radius, smoothing);

    /// <inheritdoc/>
    public bool Equals(MaterialCornerRounding other) => Radius.Equals(other.Radius) && Smoothing.Equals(other.Smoothing);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialCornerRounding other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Radius, Smoothing);

    /// <summary>Whether two roundings are equal.</summary>
    public static bool operator ==(MaterialCornerRounding left, MaterialCornerRounding right) => left.Equals(right);

    /// <summary>Whether two roundings differ.</summary>
    public static bool operator !=(MaterialCornerRounding left, MaterialCornerRounding right) => !left.Equals(right);
}
