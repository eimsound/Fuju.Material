namespace Fuju.Material;

/// <summary>The mask and parallax an item shows at one scroll position.</summary>
/// <remarks>Distances are along the carousel's main axis, measured from the item's start edge. The mask is the part of
/// the item that stays visible; the parallax moves the item's content within it.</remarks>
public readonly struct MaterialCarouselParallaxInfo : IEquatable<MaterialCarouselParallaxInfo>
{
    /// <summary>The item shows all of itself and does not move.</summary>
    public static readonly MaterialCarouselParallaxInfo None = new(0, 0, 0, 0);

    /// <summary>Creates a parallax reading.</summary>
    public MaterialCarouselParallaxInfo(float maskStart, float maskEnd, float parallax, float maskProgress)
    {
        MaskStart = maskStart;
        MaskEnd = maskEnd;
        Parallax = parallax;
        MaskProgress = maskProgress;
    }

    /// <summary>The distance from the item's start edge to the start of the visible mask.</summary>
    public float MaskStart { get; }

    /// <summary>The distance from the item's start edge to the end of the visible mask.</summary>
    public float MaskEnd { get; }

    /// <summary>The distance the item's content moves along the main axis; positive moves it towards the end.</summary>
    public float Parallax { get; }

    /// <summary>How far the mask has closed, from 0 (unmasked) to 1 (fully masked).</summary>
    public float MaskProgress { get; }

    /// <summary>The part of the item still visible along the main axis.</summary>
    public float Size => MathF.Max(0, MaskEnd - MaskStart);

    /// <inheritdoc/>
    public bool Equals(MaterialCarouselParallaxInfo other) =>
        MaskStart.Equals(other.MaskStart) && MaskEnd.Equals(other.MaskEnd) &&
        Parallax.Equals(other.Parallax) && MaskProgress.Equals(other.MaskProgress);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MaterialCarouselParallaxInfo other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(MaskStart, MaskEnd, Parallax, MaskProgress);

    /// <summary>Whether two readings are the same.</summary>
    public static bool operator ==(MaterialCarouselParallaxInfo left, MaterialCarouselParallaxInfo right) =>
        left.Equals(right);

    /// <summary>Whether two readings differ.</summary>
    public static bool operator !=(MaterialCarouselParallaxInfo left, MaterialCarouselParallaxInfo right) =>
        !left.Equals(right);
}
