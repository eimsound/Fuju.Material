namespace Fuju.Material;

/// <summary>Builds the keylines of each carousel form for a container size.</summary>
/// <remarks>Source: carousel/Keylines.kt and <c>CarouselDefaults</c> in carousel/Carousel.kt.</remarks>
internal static class MaterialCarouselKeylines
{
    // Source: carousel/Carousel.kt, CarouselDefaults.MinSmallItemSize, MaxSmallItemSize, AnchorSize and
    // MediumLargeItemDiffThreshold.
    internal const float MinSmallItemSize = 40;
    internal const float MaxSmallItemSize = 56;
    internal const float AnchorSize = 10;
    private const float MediumLargeItemDiffThreshold = .85f;

    /// <summary>Large items at the start, then at most one medium and one small item.</summary>
    // Source: carousel/Keylines.kt, multiBrowseKeylineList.
    internal static MaterialCarouselKeylineList MultiBrowse(
        float carouselMainAxisSize, float preferredItemSize, float itemSpacing, int itemCount,
        float minSmallItemSize = MinSmallItemSize, float maxSmallItemSize = MaxSmallItemSize)
    {
        if (carouselMainAxisSize == 0f || preferredItemSize == 0f)
        {
            return MaterialCarouselKeylineList.Empty;
        }

        ReadOnlySpan<int> smallCounts = [1];
        ReadOnlySpan<int> mediumCounts = [1, 0];
        float targetLargeSize = MathF.Min(preferredItemSize, carouselMainAxisSize);
        float targetSmallSize = MaterialCarouselArrangement.CoerceIn(
            targetLargeSize / 3f, minSmallItemSize, maxSmallItemSize);
        float targetMediumSize = (targetLargeSize + targetSmallSize) / 2f;
        if (carouselMainAxisSize < minSmallItemSize * 2)
        {
            smallCounts = [0];
        }

        float minAvailableLargeSpace = carouselMainAxisSize - (targetMediumSize * 1) -
            (maxSmallItemSize * smallCounts[0]);
        int minLargeCount = Math.Max(1, (int)MathF.Floor(minAvailableLargeSpace / targetLargeSize));
        int maxLargeCount = (int)MathF.Ceiling(carouselMainAxisSize / targetLargeSize);
        int[] largeCounts = Descending(maxLargeCount, minLargeCount);
        MaterialCarouselArrangement? arrangement = MaterialCarouselArrangement.FindLowestCost(
            carouselMainAxisSize, itemSpacing, targetSmallSize, minSmallItemSize, maxSmallItemSize, smallCounts,
            targetMediumSize, mediumCounts, targetLargeSize, largeCounts);

        if (arrangement is not null && arrangement.ItemCount > itemCount)
        {
            int keylineSurplus = arrangement.ItemCount - itemCount;
            int smallCount = arrangement.SmallCount;
            int mediumCount = arrangement.MediumCount;
            while (keylineSurplus > 0)
            {
                if (smallCount > 0)
                {
                    smallCount -= 1;
                }
                else if (mediumCount > 1)
                {
                    mediumCount -= 1;
                }

                keylineSurplus -= 1;
            }

            arrangement = MaterialCarouselArrangement.FindLowestCost(
                carouselMainAxisSize, itemSpacing, targetSmallSize, minSmallItemSize, maxSmallItemSize,
                [smallCount], targetMediumSize, [mediumCount], targetLargeSize, largeCounts);
        }

        return arrangement is null
            ? MaterialCarouselKeylineList.Empty
            : LeftAligned(carouselMainAxisSize, itemSpacing, AnchorSize, AnchorSize, arrangement);
    }

    /// <summary>As many whole items of one size as fit, then one cut-off item.</summary>
    // Source: carousel/Keylines.kt, uncontainedKeylineList and calculateMediumChildSize.
    internal static MaterialCarouselKeylineList Uncontained(
        float carouselMainAxisSize, float itemSize, float itemSpacing)
    {
        if (carouselMainAxisSize == 0f || itemSize == 0f)
        {
            return MaterialCarouselKeylineList.Empty;
        }

        float largeItemSize = MathF.Min(itemSize + itemSpacing, carouselMainAxisSize);
        int largeCount = Math.Max(1, (int)MathF.Floor(carouselMainAxisSize / largeItemSize));
        float remainingSpace = carouselMainAxisSize - (largeCount * largeItemSize);
        int mediumCount = remainingSpace > 0 ? 1 : 0;

        float mediumItemSize = MathF.Max(remainingSpace * 1.5f, AnchorSize);
        float largeItemThreshold = largeItemSize * MediumLargeItemDiffThreshold;
        if (mediumItemSize > largeItemThreshold)
        {
            mediumItemSize = MathF.Min(MathF.Max(largeItemThreshold, remainingSpace * 1.2f), largeItemSize);
        }

        MaterialCarouselArrangement arrangement = new(0, 0f, 0, mediumItemSize, mediumCount, largeItemSize, largeCount);
        float xSmallSize = MathF.Min(AnchorSize, itemSize);
        float leftAnchorSize = MathF.Max(xSmallSize, mediumItemSize * .5f);
        return LeftAligned(carouselMainAxisSize, itemSpacing, leftAnchorSize, AnchorSize, arrangement);
    }

    /// <summary>Large items with one small item after them, or one on each side when centred.</summary>
    // Source: carousel/Keylines.kt, heroKeylineList.
    internal static MaterialCarouselKeylineList Hero(
        float carouselMainAxisSize, float? preferredItemSize, float itemSpacing, int itemCount, bool isCentered,
        float minSmallItemSize = MinSmallItemSize, float maxSmallItemSize = MaxSmallItemSize)
    {
        if (carouselMainAxisSize == 0f)
        {
            return MaterialCarouselKeylineList.Empty;
        }

        bool shouldCenter = isCentered && itemCount >= 3;
        int smallCount = itemCount <= 1 ? 0 : shouldCenter ? 2 : 1;
        float targetLargeSize = MathF.Min(preferredItemSize ?? carouselMainAxisSize, carouselMainAxisSize);
        float targetSmallSize = MaterialCarouselArrangement.CoerceIn(
            targetLargeSize / 3f, minSmallItemSize, maxSmallItemSize);
        float fullscreenThreshold = (minSmallItemSize * smallCount) + (minSmallItemSize * 1.25f);
        if (carouselMainAxisSize < fullscreenThreshold)
        {
            smallCount = 0;
        }

        float minAvailableLargeSpace = carouselMainAxisSize - (minSmallItemSize * smallCount);
        int minLargeCount = Math.Max(1, (int)MathF.Floor(minAvailableLargeSpace / targetLargeSize));
        int maxLargeCount = (int)MathF.Ceiling(carouselMainAxisSize / targetLargeSize);
        MaterialCarouselArrangement? arrangement = MaterialCarouselArrangement.FindLowestCost(
            carouselMainAxisSize, itemSpacing, targetSmallSize, minSmallItemSize, maxSmallItemSize, [smallCount],
            0f, [0], targetLargeSize, Descending(maxLargeCount, minLargeCount));
        if (arrangement is null)
        {
            return MaterialCarouselKeylineList.Empty;
        }

        return shouldCenter && itemCount >= arrangement.ItemCount
            ? CenterAligned(carouselMainAxisSize, itemSpacing, AnchorSize, AnchorSize, arrangement)
            : LeftAligned(carouselMainAxisSize, itemSpacing, AnchorSize, AnchorSize, arrangement);
    }

    // Kotlin's IntArray(max - min + 1) { max - it }; a negative length throws there, and yields nothing here.
    private static int[] Descending(int max, int min)
    {
        int[] counts = new int[Math.Max(0, max - min + 1)];
        for (int i = 0; i < counts.Length; i++)
        {
            counts[i] = max - i;
        }

        return counts;
    }

    // Source: carousel/Keylines.kt, createLeftAlignedKeylineList.
    private static MaterialCarouselKeylineList LeftAligned(
        float carouselMainAxisSize, float itemSpacing, float leftAnchorSize, float rightAnchorSize,
        MaterialCarouselArrangement arrangement)
    {
        List<(float, bool)> sizes = [(leftAnchorSize, true)];
        Add(sizes, arrangement.LargeSize, arrangement.LargeCount);
        Add(sizes, arrangement.MediumSize, arrangement.MediumCount);
        Add(sizes, arrangement.SmallSize, arrangement.SmallCount);
        sizes.Add((rightAnchorSize, true));
        return MaterialCarouselKeylineList.Create(
            carouselMainAxisSize, itemSpacing, MaterialCarouselAlignment.Start, sizes.ToArray());
    }

    // Source: carousel/Keylines.kt, createCenterAlignedKeylineList.
    private static MaterialCarouselKeylineList CenterAligned(
        float carouselMainAxisSize, float itemSpacing, float leftAnchorSize, float rightAnchorSize,
        MaterialCarouselArrangement arrangement)
    {
        List<(float, bool)> sizes = [(leftAnchorSize, true)];
        Add(sizes, arrangement.SmallSize, arrangement.SmallCount / 2);
        Add(sizes, arrangement.MediumSize, arrangement.MediumCount / 2);
        Add(sizes, arrangement.LargeSize, arrangement.LargeCount);
        Add(sizes, arrangement.MediumSize, arrangement.MediumCount / 2);
        Add(sizes, arrangement.SmallSize, arrangement.SmallCount / 2);
        sizes.Add((rightAnchorSize, true));
        return MaterialCarouselKeylineList.Create(
            carouselMainAxisSize, itemSpacing, MaterialCarouselAlignment.Center, sizes.ToArray());
    }

    private static void Add(List<(float, bool)> sizes, float size, int count)
    {
        for (int i = 0; i < count; i++)
        {
            sizes.Add((size, false));
        }
    }
}
