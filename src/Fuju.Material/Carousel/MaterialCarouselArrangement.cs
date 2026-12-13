namespace Fuju.Material;

/// <summary>A combination of large, medium and small carousel items fitted into a container.</summary>
/// <remarks>Source: carousel/Arrangement.kt, <c>Arrangement</c>.</remarks>
internal sealed class MaterialCarouselArrangement
{
    // Source: carousel/Arrangement.kt, MediumItemFlexPercentage.
    private const float MediumItemFlexPercentage = .1f;

    private readonly int _priority;

    internal MaterialCarouselArrangement(
        int priority, float smallSize, int smallCount, float mediumSize, int mediumCount, float largeSize,
        int largeCount)
    {
        _priority = priority;
        SmallSize = smallSize;
        SmallCount = smallCount;
        MediumSize = mediumSize;
        MediumCount = mediumCount;
        LargeSize = largeSize;
        LargeCount = largeCount;
    }

    internal float SmallSize { get; }
    internal int SmallCount { get; }
    internal float MediumSize { get; }
    internal int MediumCount { get; }
    internal float LargeSize { get; }
    internal int LargeCount { get; }
    internal int ItemCount => LargeCount + MediumCount + SmallCount;

    private bool IsValid()
    {
        if (LargeCount > 0 && SmallCount > 0 && MediumCount > 0)
        {
            return LargeSize > MediumSize && MediumSize > SmallSize;
        }

        if (LargeCount > 0 && SmallCount > 0)
        {
            return LargeSize > SmallSize;
        }

        return true;
    }

    private float Cost(float targetLargeSize) =>
        IsValid() ? MathF.Abs(targetLargeSize - LargeSize) * _priority : float.MaxValue;

    /// <summary>Fits every combination of the counts into the space and returns the one that changes the large
    /// size least, earlier combinations winning ties.</summary>
    // Source: carousel/Arrangement.kt, findLowestCostArrangement.
    internal static MaterialCarouselArrangement? FindLowestCost(
        float availableSpace, float itemSpacing, float targetSmallSize, float minSmallSize, float maxSmallSize,
        ReadOnlySpan<int> smallCounts, float targetMediumSize, ReadOnlySpan<int> mediumCounts,
        float targetLargeSize, ReadOnlySpan<int> largeCounts)
    {
        MaterialCarouselArrangement? lowest = null;
        int priority = 1;
        foreach (int largeCount in largeCounts)
        {
            foreach (int mediumCount in mediumCounts)
            {
                foreach (int smallCount in smallCounts)
                {
                    MaterialCarouselArrangement arrangement = Fit(
                        priority, availableSpace, itemSpacing, smallCount, targetSmallSize, minSmallSize,
                        maxSmallSize, mediumCount, targetMediumSize, largeCount, targetLargeSize);
                    if (lowest is null || arrangement.Cost(targetLargeSize) < lowest.Cost(targetLargeSize))
                    {
                        lowest = arrangement;
                        if (lowest.Cost(targetLargeSize) == 0f)
                        {
                            return lowest;
                        }
                    }

                    priority++;
                }
            }
        }

        return lowest;
    }

    // Source: carousel/Arrangement.kt, fit and calculateLargeSize.
    private static MaterialCarouselArrangement Fit(
        int priority, float availableSpace, float itemSpacing, int smallCount, float smallSize, float minSmallSize,
        float maxSmallSize, int mediumCount, float mediumSize, int largeCount, float largeSize)
    {
        int totalItemCount = largeCount + mediumCount + smallCount;
        float availableSpaceWithoutSpacing = availableSpace - ((totalItemCount - 1) * itemSpacing);
        float arrangedSmallSize = CoerceIn(smallSize, minSmallSize, maxSmallSize);
        float arrangedMediumSize = mediumSize;
        float arrangedLargeSize = largeSize;

        float totalSpaceTakenByArrangement = (arrangedLargeSize * largeCount) +
            (arrangedMediumSize * mediumCount) + (arrangedSmallSize * smallCount);
        float delta = availableSpaceWithoutSpacing - totalSpaceTakenByArrangement;
        if (smallCount > 0 && delta > 0)
        {
            arrangedSmallSize += MathF.Min(delta / smallCount, maxSmallSize - arrangedSmallSize);
        }
        else if (smallCount > 0 && delta < 0)
        {
            arrangedSmallSize += MathF.Max(delta / smallCount, minSmallSize - arrangedSmallSize);
        }

        arrangedSmallSize = smallCount > 0 ? arrangedSmallSize : 0f;
        arrangedLargeSize = (availableSpaceWithoutSpacing - ((smallCount + (mediumCount / 2f)) * arrangedSmallSize)) /
            (largeCount + (mediumCount / 2f));
        arrangedMediumSize = (arrangedLargeSize + arrangedSmallSize) / 2f;

        if (mediumCount > 0 && arrangedLargeSize != largeSize)
        {
            float targetAdjustment = (largeSize - arrangedLargeSize) * largeCount;
            float availableMediumFlex = arrangedMediumSize * MediumItemFlexPercentage * mediumCount;
            float distribute = MathF.Min(MathF.Abs(targetAdjustment), availableMediumFlex);
            if (targetAdjustment > 0f)
            {
                arrangedMediumSize -= distribute / mediumCount;
                arrangedLargeSize += distribute / largeCount;
            }
            else
            {
                arrangedMediumSize += distribute / mediumCount;
                arrangedLargeSize -= distribute / largeCount;
            }
        }

        return new MaterialCarouselArrangement(
            priority, arrangedSmallSize, smallCount, arrangedMediumSize, mediumCount, arrangedLargeSize, largeCount);
    }

    /// <summary>Kotlin's <c>coerceIn</c>: the minimum wins when the value is below it, then the maximum.</summary>
    internal static float CoerceIn(float value, float minimum, float maximum) =>
        value < minimum ? minimum : value > maximum ? maximum : value;
}
