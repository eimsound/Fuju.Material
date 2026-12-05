namespace Fuju.Material;

/// <summary>Works out an item's mask and parallax as it enters and leaves a carousel viewport.</summary>
/// <remarks>
/// <para>
/// An item is masked by a share of its own main-axis size that depends on its aspect ratio, and its content moves the
/// other way as it crosses the viewport edge. Items that are fully inside the viewport are left alone.
/// </para>
/// <para>
/// Source: carousel/CarouselParallaxScrollEffect.kt, <c>calculateItemInfo</c> and <c>getMaskIntensity</c>.
/// </para>
/// </remarks>
public static class MaterialCarouselParallax
{
    private const float WideAspect = 16f / 9f;
    private const float TallAspect = 9f / 16f;

    /// <summary>Reads the mask and parallax of an item at one scroll position.</summary>
    /// <param name="itemOffset">The item's start edge, relative to the viewport's start edge.</param>
    /// <param name="itemMainAxisSize">The item's size along the scrolling axis.</param>
    /// <param name="itemCrossAxisSize">The item's size across the scrolling axis.</param>
    /// <param name="viewportStart">The viewport's start edge.</param>
    /// <param name="viewportEnd">The viewport's end edge.</param>
    public static MaterialCarouselParallaxInfo Calculate(
        float itemOffset,
        float itemMainAxisSize,
        float itemCrossAxisSize,
        float viewportStart,
        float viewportEnd)
    {
        if (!(itemMainAxisSize > 0) || !(itemCrossAxisSize > 0))
        {
            return MaterialCarouselParallaxInfo.None;
        }

        float intensity = MaskIntensity(itemMainAxisSize / itemCrossAxisSize);
        float distance = itemMainAxisSize * intensity;
        if (itemOffset < viewportStart)
        {
            float progress = Math.Clamp((viewportStart - itemOffset) / itemMainAxisSize, 0, 1);
            return new MaterialCarouselParallaxInfo(
                MaterialMath.Lerp(0, itemMainAxisSize * (1 - intensity), progress),
                itemMainAxisSize,
                MaterialMath.Lerp(0, distance, progress),
                progress);
        }

        float end = viewportEnd - itemMainAxisSize;
        if (itemOffset > end)
        {
            float progress = Math.Clamp((itemOffset - end) / itemMainAxisSize, 0, 1);
            return new MaterialCarouselParallaxInfo(
                0,
                MaterialMath.Lerp(itemMainAxisSize, itemMainAxisSize * intensity, progress),
                -MaterialMath.Lerp(0, distance, progress),
                progress);
        }

        return new MaterialCarouselParallaxInfo(0, itemMainAxisSize, 0, 0);
    }

    /// <summary>The share of an item's main axis its mask keeps, by aspect ratio.</summary>
    private static float MaskIntensity(float aspect)
    {
        if (aspect > WideAspect)
        {
            return .5f;
        }

        if (aspect < WideAspect && aspect > 1)
        {
            return MaterialMath.Lerp(1f / 3, .5f, (aspect - 1) / (WideAspect - 1));
        }

        if (aspect < 1 && aspect > TallAspect)
        {
            return MaterialMath.Lerp(.25f, 1f / 3, (aspect - TallAspect) / (1 - TallAspect));
        }

        return .25f;
    }
}
