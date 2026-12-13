namespace Fuju.Material;

/// <summary>The keylines of a carousel at every scroll position: the default list, and the lists that move the
/// focal range to the container's edges so that the first and the last items can be shown whole.</summary>
/// <remarks>Source: carousel/Strategy.kt, <c>Strategy</c>, and carousel/KeylineSnapPosition.kt.</remarks>
internal sealed class MaterialCarouselStrategy
{
    private readonly float _startShiftDistance;
    private readonly float _endShiftDistance;
    private readonly float[] _startShiftPoints;
    private readonly float[] _endShiftPoints;
    private MaterialCarouselKeylineList[]? _lastStartAndEndSteps;
    private float _cachedScrollOffset = -1f;
    private float _cachedMaxScrollOffset = -1f;
    private MaterialCarouselKeylineList? _cachedKeylineList;

    internal MaterialCarouselStrategy(
        MaterialCarouselKeylineList defaultKeylines, float availableSpace, float itemSpacing,
        float beforeContentPadding, float afterContentPadding)
    {
        DefaultKeylines = defaultKeylines;
        AvailableSpace = availableSpace;
        ItemSpacing = itemSpacing;
        StartKeylineSteps = GetStartKeylineSteps(defaultKeylines, availableSpace, itemSpacing, beforeContentPadding);
        EndKeylineSteps = GetEndKeylineSteps(defaultKeylines, availableSpace, itemSpacing, afterContentPadding);
        _startShiftDistance = StartKeylineSteps.Length == 0
            ? 0f
            : MathF.Max(StartKeylineSteps[^1].First.UnadjustedOffset - StartKeylineSteps[0].First.UnadjustedOffset,
                beforeContentPadding);
        _endShiftDistance = EndKeylineSteps.Length == 0
            ? 0f
            : MathF.Max(EndKeylineSteps[0].Last.UnadjustedOffset - EndKeylineSteps[^1].Last.UnadjustedOffset,
                afterContentPadding);
        _startShiftPoints = GetStepInterpolationPoints(_startShiftDistance, StartKeylineSteps, isShiftingLeft: true);
        _endShiftPoints = GetStepInterpolationPoints(_endShiftDistance, EndKeylineSteps, isShiftingLeft: false);
        float min = float.MaxValue;
        float max = 0;
        Extend(defaultKeylines, ref min, ref max);
        foreach (MaterialCarouselKeylineList step in StartKeylineSteps)
        {
            Extend(step, ref min, ref max);
        }

        foreach (MaterialCarouselKeylineList step in EndKeylineSteps)
        {
            Extend(step, ref min, ref max);
        }

        MinItemSize = min;
        MaxItemSize = max;
        IsValid = defaultKeylines.Count > 0 && defaultKeylines.FirstFocalIndex >= 0 && availableSpace != 0f &&
            ItemMainAxisSize != 0f;
    }

    internal MaterialCarouselKeylineList DefaultKeylines { get; }
    internal MaterialCarouselKeylineList[] StartKeylineSteps { get; }
    internal MaterialCarouselKeylineList[] EndKeylineSteps { get; }
    internal float AvailableSpace { get; }
    internal float ItemSpacing { get; }
    internal float MinItemSize { get; }
    internal float MaxItemSize { get; }
    internal bool IsValid { get; }

    /// <summary>The size every item is measured at: the focal size.</summary>
    internal float ItemMainAxisSize =>
        DefaultKeylines.FirstFocalIndex >= 0 ? DefaultKeylines.FirstFocal.Size : 0f;

    private static void Extend(MaterialCarouselKeylineList list, ref float min, ref float max)
    {
        min = MathF.Min(min, list.MinSize);
        max = MathF.Max(max, list.MaxSize);
    }

    /// <summary>How far the items can scroll.</summary>
    // Source: carousel/Carousel.kt, calculateMaxScrollOffset.
    internal float MaxScrollOffset(int itemCount) =>
        MathF.Max(0f, (ItemMainAxisSize * itemCount) + (ItemSpacing * (itemCount - 1)) - AvailableSpace);

    /// <summary>The keylines at a scroll offset.</summary>
    // Source: carousel/Strategy.kt, getKeylineListForScrollOffsetInternal (without roundToNearestStep, which the
    // carousel never asks for).
    internal MaterialCarouselKeylineList KeylinesAt(float scrollOffset, float maxScrollOffset)
    {
        if (scrollOffset == _cachedScrollOffset && maxScrollOffset == _cachedMaxScrollOffset &&
            _cachedKeylineList is { } cached)
        {
            return cached;
        }

        MaterialCarouselKeylineList result = Compute(scrollOffset, maxScrollOffset);
        _cachedScrollOffset = scrollOffset;
        _cachedMaxScrollOffset = maxScrollOffset;
        _cachedKeylineList = result;
        return result;
    }

    private MaterialCarouselKeylineList Compute(float scrollOffset, float maxScrollOffset)
    {
        float positiveScrollOffset = MathF.Max(0f, scrollOffset);
        float startShiftOffset = _startShiftDistance;
        float endShiftOffset = MathF.Max(0f, maxScrollOffset - _endShiftDistance);
        if (positiveScrollOffset >= startShiftOffset && positiveScrollOffset <= endShiftOffset)
        {
            return DefaultKeylines;
        }

        float interpolation = Lerp(1f, 0f, 0f, startShiftOffset, positiveScrollOffset);
        float[] shiftPoints = _startShiftPoints;
        MaterialCarouselKeylineList[] steps = StartKeylineSteps;
        if (positiveScrollOffset > endShiftOffset)
        {
            interpolation = Lerp(0f, 1f, endShiftOffset, maxScrollOffset, positiveScrollOffset);
            shiftPoints = _endShiftPoints;
            steps = EndKeylineSteps;
            if (endShiftOffset < .01f && StartKeylineSteps.Length == 2 && EndKeylineSteps.Length == 2)
            {
                steps = _lastStartAndEndSteps ??= [StartKeylineSteps[^1], EndKeylineSteps[^1]];
            }
        }

        int fromStepIndex = 0;
        int toStepIndex = 0;
        float steppedInterpolation = 0f;
        float lowerBounds = shiftPoints[0];
        for (int i = 1; i < steps.Length && i < shiftPoints.Length; i++)
        {
            float upperBounds = shiftPoints[i];
            if (interpolation <= upperBounds)
            {
                fromStepIndex = i - 1;
                toStepIndex = i;
                steppedInterpolation = Lerp(0f, 1f, lowerBounds, upperBounds, interpolation);
                break;
            }

            lowerBounds = upperBounds;
        }

        return MaterialCarouselKeylineList.Lerp(steps[fromStepIndex], steps[toStepIndex], steppedInterpolation);
    }

    /// <summary>The distance from the start of the container to the start of an item at rest in a focal
    /// position.</summary>
    // Source: carousel/KeylineSnapPosition.kt, getSnapPositionOffset.
    // Ours: the source rounds the offset to a whole pixel because its pager places pages on pixels; logical
    // positions here are fractional, so it is kept as it is.
    internal float SnapPositionOffset(int itemIndex, int itemCount)
    {
        if (!IsValid)
        {
            return 0;
        }

        float offset = DefaultKeylines.FirstFocal.UnadjustedOffset - (ItemMainAxisSize / 2f);
        int startLast = StartKeylineSteps.Length - 1;
        if (itemIndex <= startLast)
        {
            int stepIndex = Math.Clamp(startLast - itemIndex, 0, startLast);
            offset = StartKeylineSteps[stepIndex].FirstFocal.UnadjustedOffset - (ItemMainAxisSize / 2f);
        }

        int lastItemIndex = itemCount - 1;
        int endLast = EndKeylineSteps.Length - 1;
        if (itemIndex >= lastItemIndex - endLast && itemCount > DefaultKeylines.FocalCount)
        {
            int stepIndex = Math.Clamp(endLast - (lastItemIndex - itemIndex), 0, endLast);
            offset = EndKeylineSteps[stepIndex].LastFocal.UnadjustedOffset - (ItemMainAxisSize / 2f);
        }

        return offset;
    }

    /// <summary>The scroll offset at which an item rests in a focal position, within the scrollable range.</summary>
    // Source: carousel/Carousel.kt, calculateCurrentScrollOffset: a pager whose current page sits at its snap
    // position has scrolled by the page's unadjusted start less that position.
    internal float SnapScrollOffset(int itemIndex, int itemCount) => Math.Clamp(
        (itemIndex * (ItemMainAxisSize + ItemSpacing)) - SnapPositionOffset(itemIndex, itemCount),
        0f, MaxScrollOffset(itemCount));

    // Source: carousel/Strategy.kt, getStartKeylineSteps.
    private static MaterialCarouselKeylineList[] GetStartKeylineSteps(
        MaterialCarouselKeylineList defaultKeylines, float carouselMainAxisSize, float itemSpacing,
        float beforeContentPadding)
    {
        if (defaultKeylines.Count == 0 || defaultKeylines.FirstFocalIndex < 0)
        {
            return [];
        }

        List<MaterialCarouselKeylineList> steps = [defaultKeylines];
        if (defaultKeylines.IsFirstFocalItemAtStartOfContainer())
        {
            if (beforeContentPadding != 0f)
            {
                steps.Add(ShiftForContentPadding(
                    defaultKeylines, carouselMainAxisSize, itemSpacing, beforeContentPadding,
                    defaultKeylines.FirstFocal, defaultKeylines.FirstFocalIndex));
            }

            return steps.ToArray();
        }

        int startIndex = defaultKeylines.FirstNonAnchorIndex;
        int endIndex = defaultKeylines.FirstFocalIndex;
        int numberOfSteps = endIndex - startIndex;
        if (numberOfSteps <= 0 && defaultKeylines.FirstFocal.Cutoff > 0)
        {
            steps.Add(MoveKeyline(defaultKeylines, 0, 0, carouselMainAxisSize, itemSpacing));
            return steps.ToArray();
        }

        for (int i = 0; i < numberOfSteps; i++)
        {
            MaterialCarouselKeylineList prevStep = steps[^1];
            int originalItemIndex = startIndex + i;
            int dstIndex = defaultKeylines.LastIndex;
            if (originalItemIndex > 0)
            {
                float originalNeighborBeforeSize = defaultKeylines[originalItemIndex - 1].Size;
                dstIndex = prevStep.FirstIndexAfterFocalRangeWithSize(originalNeighborBeforeSize) - 1;
            }

            steps.Add(MoveKeyline(
                prevStep, defaultKeylines.FirstNonAnchorIndex, dstIndex, carouselMainAxisSize, itemSpacing));
        }

        if (beforeContentPadding != 0f)
        {
            steps[^1] = ShiftForContentPadding(
                steps[^1], carouselMainAxisSize, itemSpacing, beforeContentPadding, steps[^1].FirstFocal,
                steps[^1].FirstFocalIndex);
        }

        return steps.ToArray();
    }

    // Source: carousel/Strategy.kt, getEndKeylineSteps.
    private static MaterialCarouselKeylineList[] GetEndKeylineSteps(
        MaterialCarouselKeylineList defaultKeylines, float carouselMainAxisSize, float itemSpacing,
        float afterContentPadding)
    {
        if (defaultKeylines.Count == 0 || defaultKeylines.FirstFocalIndex < 0)
        {
            return [];
        }

        List<MaterialCarouselKeylineList> steps = [defaultKeylines];
        if (defaultKeylines.IsLastFocalItemAtEndOfContainer(carouselMainAxisSize))
        {
            if (afterContentPadding != 0f)
            {
                steps.Add(ShiftForContentPadding(
                    defaultKeylines, carouselMainAxisSize, itemSpacing, -afterContentPadding,
                    defaultKeylines.LastFocal, defaultKeylines.LastFocalIndex));
            }

            return steps.ToArray();
        }

        int startIndex = defaultKeylines.LastFocalIndex;
        int endIndex = defaultKeylines.LastNonAnchorIndex;
        int numberOfSteps = endIndex - startIndex;
        if (numberOfSteps <= 0 && defaultKeylines.LastFocal.Cutoff > 0)
        {
            steps.Add(MoveKeyline(defaultKeylines, 0, 0, carouselMainAxisSize, itemSpacing));
            return steps.ToArray();
        }

        for (int i = 0; i < numberOfSteps; i++)
        {
            MaterialCarouselKeylineList prevStep = steps[^1];
            int originalItemIndex = endIndex - i;
            int dstIndex = 0;
            if (originalItemIndex < defaultKeylines.LastIndex)
            {
                float originalNeighborAfterSize = defaultKeylines[originalItemIndex + 1].Size;
                dstIndex = prevStep.LastIndexBeforeFocalRangeWithSize(originalNeighborAfterSize) + 1;
            }

            steps.Add(MoveKeyline(
                prevStep, defaultKeylines.LastNonAnchorIndex, dstIndex, carouselMainAxisSize, itemSpacing));
        }

        if (afterContentPadding != 0f)
        {
            steps[^1] = ShiftForContentPadding(
                steps[^1], carouselMainAxisSize, itemSpacing, -afterContentPadding, steps[^1].LastFocal,
                steps[^1].LastFocalIndex);
        }

        return steps.ToArray();
    }

    // Source: carousel/Strategy.kt, createShiftedKeylineListForContentPadding.
    private static MaterialCarouselKeylineList ShiftForContentPadding(
        MaterialCarouselKeylineList from, float carouselMainAxisSize, float itemSpacing, float contentPadding,
        in MaterialCarouselKeyline pivot, int pivotIndex)
    {
        int numberOfNonAnchorKeylines = 0;
        for (int i = 0; i < from.Count; i++)
        {
            numberOfNonAnchorKeylines += from[i].IsAnchor ? 0 : 1;
        }

        float sizeReduction = contentPadding / numberOfNonAnchorKeylines;
        (float, bool)[] sizes = new (float, bool)[from.Count];
        for (int i = 0; i < sizes.Length; i++)
        {
            sizes[i] = (from[i].Size - MathF.Abs(sizeReduction), from[i].IsAnchor);
        }

        MaterialCarouselKeylineList shifted = MaterialCarouselKeylineList.Create(
            carouselMainAxisSize, itemSpacing, pivotIndex, pivot.Offset - (sizeReduction / 2f) + contentPadding,
            sizes);
        MaterialCarouselKeyline[] keylines = new MaterialCarouselKeyline[shifted.Count];
        for (int i = 0; i < keylines.Length; i++)
        {
            keylines[i] = shifted[i].WithUnadjustedOffset(from[i].UnadjustedOffset);
        }

        return new MaterialCarouselKeylineList(keylines);
    }

    // Source: carousel/Strategy.kt, moveKeylineAndCreateShiftedKeylineList.
    private static MaterialCarouselKeylineList MoveKeyline(
        MaterialCarouselKeylineList from, int srcIndex, int dstIndex, float carouselMainAxisSize, float itemSpacing)
    {
        int pivotDir = srcIndex > dstIndex ? 1 : -1;
        float pivotDelta = (from[srcIndex].Size - from[srcIndex].Cutoff + itemSpacing) * pivotDir;
        int newPivotIndex = from.PivotIndex + pivotDir;
        float newPivotOffset = from.Pivot.Offset + pivotDelta;
        List<(float, bool)> sizes = new(from.Count);
        for (int i = 0; i < from.Count; i++)
        {
            sizes.Add((from[i].Size, from[i].IsAnchor));
        }

        (float, bool) moved = sizes[srcIndex];
        sizes.RemoveAt(srcIndex);
        sizes.Insert(dstIndex, moved);
        return MaterialCarouselKeylineList.Create(
            carouselMainAxisSize, itemSpacing, newPivotIndex, newPivotOffset, sizes.ToArray());
    }

    // Source: carousel/Strategy.kt, getStepInterpolationPoints.
    private static float[] GetStepInterpolationPoints(
        float totalShiftDistance, MaterialCarouselKeylineList[] steps, bool isShiftingLeft)
    {
        if (totalShiftDistance == 0f || steps.Length == 0)
        {
            return [0f];
        }

        float[] points = new float[steps.Length];
        for (int i = 1; i < steps.Length; i++)
        {
            MaterialCarouselKeylineList prev = steps[i - 1];
            MaterialCarouselKeylineList curr = steps[i];
            float distanceShifted = isShiftingLeft
                ? curr.First.UnadjustedOffset - prev.First.UnadjustedOffset
                : prev.Last.UnadjustedOffset - curr.Last.UnadjustedOffset;
            points[i] = i == steps.Length - 1 ? 1f : points[i - 1] + (distanceShifted / totalShiftDistance);
        }

        return points;
    }

    // Source: carousel/Strategy.kt, lerp(outputMin, outputMax, inputMin, inputMax, value).
    private static float Lerp(float outputMin, float outputMax, float inputMin, float inputMax, float value)
    {
        if (value <= inputMin)
        {
            return outputMin;
        }

        if (value >= inputMax)
        {
            return outputMax;
        }

        return MaterialMath.Lerp(outputMin, outputMax, (value - inputMin) / (inputMax - inputMin));
    }
}
