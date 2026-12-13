namespace Fuju.Material;

/// <summary>One position along a carousel's scrolling axis that says how large an item centred there is.</summary>
/// <remarks>Source: carousel/KeylineList.kt, <c>Keyline</c>. Distances are in logical pixels from the start of the
/// carousel's container.</remarks>
internal readonly struct MaterialCarouselKeyline : IEquatable<MaterialCarouselKeyline>
{
    internal MaterialCarouselKeyline(
        float size, float offset, float unadjustedOffset, bool isFocal, bool isAnchor, bool isPivot, float cutoff)
    {
        Size = size;
        Offset = offset;
        UnadjustedOffset = unadjustedOffset;
        IsFocal = isFocal;
        IsAnchor = isAnchor;
        IsPivot = isPivot;
        Cutoff = cutoff;
    }

    /// <summary>The masked size of an item centred on this keyline.</summary>
    internal float Size { get; }

    /// <summary>Where the centre of the masked item is.</summary>
    internal float Offset { get; }

    /// <summary>Where the centre would be if every item kept the large size.</summary>
    internal float UnadjustedOffset { get; }

    /// <summary>Whether an item here is fully unmasked.</summary>
    internal bool IsFocal { get; }

    /// <summary>Whether the keyline only gives items a size to shrink to as they leave the container.</summary>
    internal bool IsAnchor { get; }

    /// <summary>Whether the other keylines were laid out from this one.</summary>
    internal bool IsPivot { get; }

    /// <summary>How much of an item here is outside the container.</summary>
    internal float Cutoff { get; }

    /// <summary>The keyline with another unadjusted offset.</summary>
    internal MaterialCarouselKeyline WithUnadjustedOffset(float unadjustedOffset) =>
        new(Size, Offset, unadjustedOffset, IsFocal, IsAnchor, IsPivot, Cutoff);

    /// <summary>The keyline a fraction of the way from one to another.</summary>
    // Source: carousel/KeylineList.kt, lerp(Keyline, Keyline, Float): the flags flip at one half.
    internal static MaterialCarouselKeyline Lerp(
        in MaterialCarouselKeyline start, in MaterialCarouselKeyline end, float fraction) =>
        new(MaterialMath.Lerp(start.Size, end.Size, fraction),
            MaterialMath.Lerp(start.Offset, end.Offset, fraction),
            MaterialMath.Lerp(start.UnadjustedOffset, end.UnadjustedOffset, fraction),
            fraction < .5f ? start.IsFocal : end.IsFocal,
            fraction < .5f ? start.IsAnchor : end.IsAnchor,
            fraction < .5f ? start.IsPivot : end.IsPivot,
            MaterialMath.Lerp(start.Cutoff, end.Cutoff, fraction));

    // Source: carousel/KeylineList.kt, Keyline is a data class: two keylines are equal when every value is.
    public bool Equals(MaterialCarouselKeyline other) =>
        Size == other.Size && Offset == other.Offset && UnadjustedOffset == other.UnadjustedOffset &&
        IsFocal == other.IsFocal && IsAnchor == other.IsAnchor && IsPivot == other.IsPivot && Cutoff == other.Cutoff;

    public override bool Equals(object? obj) => obj is MaterialCarouselKeyline other && Equals(other);

    public override int GetHashCode() =>
        HashCode.Combine(Size, Offset, UnadjustedOffset, IsFocal, IsAnchor, IsPivot, Cutoff);

    public static bool operator ==(MaterialCarouselKeyline left, MaterialCarouselKeyline right) => left.Equals(right);

    public static bool operator !=(MaterialCarouselKeyline left, MaterialCarouselKeyline right) => !left.Equals(right);
}

/// <summary>Where a carousel's focal items sit in its container.</summary>
/// <remarks>Source: carousel/Carousel.kt, <c>CarouselAlignment</c>.</remarks>
internal enum MaterialCarouselAlignment
{
    Start,
    Center,
    End,
}

/// <summary>The keylines of a carousel at one scroll position, in order from the start of the container.</summary>
/// <remarks>Source: carousel/KeylineList.kt, <c>KeylineList</c> and <c>KeylineListScopeImpl</c>. The comparisons of
/// sizes are exact, as the source's are.</remarks>
internal sealed class MaterialCarouselKeylineList
{
    internal static readonly MaterialCarouselKeylineList Empty = new([]);

    private readonly MaterialCarouselKeyline[] _keylines;

    internal MaterialCarouselKeylineList(MaterialCarouselKeyline[] keylines)
    {
        _keylines = keylines;
        float min = float.MaxValue;
        float max = 0;
        PivotIndex = FirstNonAnchorIndex = LastNonAnchorIndex = FirstFocalIndex = LastFocalIndex = -1;
        for (int i = 0; i < keylines.Length; i++)
        {
            ref readonly MaterialCarouselKeyline keyline = ref keylines[i];
            min = MathF.Min(min, keyline.Size);
            max = MathF.Max(max, keyline.Size);
            if (keyline.IsPivot && PivotIndex < 0)
            {
                PivotIndex = i;
            }

            if (!keyline.IsAnchor)
            {
                if (FirstNonAnchorIndex < 0)
                {
                    FirstNonAnchorIndex = i;
                }

                LastNonAnchorIndex = i;
            }

            if (keyline.IsFocal)
            {
                if (FirstFocalIndex < 0)
                {
                    FirstFocalIndex = i;
                }

                LastFocalIndex = i;
            }
        }

        MinSize = min;
        MaxSize = max;
    }

    internal int Count => _keylines.Length;
    internal ref readonly MaterialCarouselKeyline this[int index] => ref _keylines[index];
    internal float MinSize { get; }
    internal float MaxSize { get; }
    internal int PivotIndex { get; }
    internal int FirstNonAnchorIndex { get; }
    internal int LastNonAnchorIndex { get; }
    internal int FirstFocalIndex { get; }
    internal int LastFocalIndex { get; }
    internal int LastIndex => _keylines.Length - 1;
    internal ref readonly MaterialCarouselKeyline Pivot => ref _keylines[PivotIndex];
    internal ref readonly MaterialCarouselKeyline First => ref _keylines[0];
    internal ref readonly MaterialCarouselKeyline Last => ref _keylines[^1];
    internal ref readonly MaterialCarouselKeyline FirstNonAnchor => ref _keylines[FirstNonAnchorIndex];
    internal ref readonly MaterialCarouselKeyline LastNonAnchor => ref _keylines[LastNonAnchorIndex];
    internal ref readonly MaterialCarouselKeyline FirstFocal => ref _keylines[FirstFocalIndex];
    internal ref readonly MaterialCarouselKeyline LastFocal => ref _keylines[LastFocalIndex];
    internal int FocalCount => LastFocalIndex - FirstFocalIndex + 1;

    internal bool IsFirstFocalItemAtStartOfContainer()
    {
        float firstFocalLeft = FirstFocal.Offset - (FirstFocal.Size / 2);
        return firstFocalLeft >= 0 && FirstFocal == FirstNonAnchor;
    }

    internal bool IsLastFocalItemAtEndOfContainer(float carouselMainAxisSize)
    {
        float lastFocalRight = LastFocal.Offset + (LastFocal.Size / 2);
        return lastFocalRight <= carouselMainAxisSize && LastFocal == LastNonAnchor;
    }

    internal int FirstIndexAfterFocalRangeWithSize(float size)
    {
        for (int i = LastFocalIndex; i <= LastIndex; i++)
        {
            if (_keylines[i].Size == size)
            {
                return i;
            }
        }

        return LastIndex;
    }

    internal int LastIndexBeforeFocalRangeWithSize(float size)
    {
        for (int i = FirstFocalIndex - 1; i >= 0; i--)
        {
            if (_keylines[i].Size == size)
            {
                return i;
            }
        }

        return 0;
    }

    internal ref readonly MaterialCarouselKeyline KeylineBefore(float unadjustedOffset)
    {
        for (int i = _keylines.Length - 1; i >= 0; i--)
        {
            if (_keylines[i].UnadjustedOffset < unadjustedOffset)
            {
                return ref _keylines[i];
            }
        }

        return ref _keylines[0];
    }

    internal ref readonly MaterialCarouselKeyline KeylineAfter(float unadjustedOffset)
    {
        for (int i = 0; i < _keylines.Length; i++)
        {
            if (_keylines[i].UnadjustedOffset >= unadjustedOffset)
            {
                return ref _keylines[i];
            }
        }

        return ref _keylines[^1];
    }

    internal bool ContentEquals(MaterialCarouselKeylineList other) =>
        ReferenceEquals(this, other) || _keylines.AsSpan().SequenceEqual(other._keylines);

    /// <summary>The list a fraction of the way from one to another of the same length.</summary>
    internal static MaterialCarouselKeylineList Lerp(
        MaterialCarouselKeylineList from, MaterialCarouselKeylineList to, float fraction)
    {
        MaterialCarouselKeyline[] keylines = new MaterialCarouselKeyline[from.Count];
        for (int i = 0; i < keylines.Length; i++)
        {
            keylines[i] = MaterialCarouselKeyline.Lerp(from[i], to[i], fraction);
        }

        return new MaterialCarouselKeylineList(keylines);
    }

    /// <summary>Lays sizes out end to end around the first of the largest, placed by an alignment.</summary>
    internal static MaterialCarouselKeylineList Create(
        float carouselMainAxisSize, float itemSpacing, MaterialCarouselAlignment alignment,
        ReadOnlySpan<(float Size, bool IsAnchor)> sizes)
    {
        FindFocalRange(sizes, out int firstFocalIndex, out int lastFocalIndex, out float focalItemSize);
        // Source: carousel/KeylineList.kt, KeylineListScopeImpl.createWithAlignment. The count is the source's
        // `lastFocalIndex - firstFocalIndex`, one less than the number of focal items.
        int focalItemCount = lastFocalIndex - firstFocalIndex;
        float pivotOffset;
        switch (alignment)
        {
            case MaterialCarouselAlignment.Center:
            {
                float itemSpacingSplit = itemSpacing == 0f || Mod(focalItemCount, 2) == 0 ? 0f : itemSpacing / 2f;
                float itemSpaceCounts = (focalItemCount / 2) * itemSpacing;
                pivotOffset = (carouselMainAxisSize / 2) - ((focalItemSize / 2) * focalItemCount) -
                    itemSpacingSplit - itemSpaceCounts;
                break;
            }

            case MaterialCarouselAlignment.End:
                pivotOffset = carouselMainAxisSize - (focalItemSize / 2);
                break;
            default:
                pivotOffset = focalItemSize / 2;
                break;
        }

        return new MaterialCarouselKeylineList(CreateWithPivot(
            firstFocalIndex, pivotOffset, firstFocalIndex, lastFocalIndex, focalItemSize, carouselMainAxisSize,
            itemSpacing, sizes));
    }

    /// <summary>Lays sizes out end to end around one of them placed at a given offset.</summary>
    internal static MaterialCarouselKeylineList Create(
        float carouselMainAxisSize, float itemSpacing, int pivotIndex, float pivotOffset,
        ReadOnlySpan<(float Size, bool IsAnchor)> sizes)
    {
        FindFocalRange(sizes, out int firstFocalIndex, out int lastFocalIndex, out float focalItemSize);
        return new MaterialCarouselKeylineList(CreateWithPivot(
            pivotIndex, pivotOffset, firstFocalIndex, lastFocalIndex, focalItemSize, carouselMainAxisSize,
            itemSpacing, sizes));
    }

    private static int Mod(int value, int modulus) => ((value % modulus) + modulus) % modulus;

    // Source: carousel/KeylineList.kt, KeylineListScopeImpl.add and findLastFocalIndex: the focal range is the first
    // run of the largest size that is not an anchor.
    private static void FindFocalRange(
        ReadOnlySpan<(float Size, bool IsAnchor)> sizes, out int first, out int last, out float focalItemSize)
    {
        first = -1;
        focalItemSize = 0;
        for (int i = 0; i < sizes.Length; i++)
        {
            if (!sizes[i].IsAnchor && sizes[i].Size > focalItemSize)
            {
                first = i;
                focalItemSize = sizes[i].Size;
            }
        }

        last = first;
        if (first < 0)
        {
            return;
        }

        while (last < sizes.Length - 1 && sizes[last + 1].Size == focalItemSize)
        {
            last++;
        }
    }

    // Source: carousel/KeylineList.kt, KeylineListScopeImpl.createKeylinesWithPivot.
    private static MaterialCarouselKeyline[] CreateWithPivot(
        int pivotIndex, float pivotOffset, int firstFocalIndex, int lastFocalIndex, float itemMainAxisSize,
        float carouselMainAxisSize, float itemSpacing, ReadOnlySpan<(float Size, bool IsAnchor)> sizes)
    {
        if (sizes.IsEmpty || pivotIndex < 0 || pivotIndex >= sizes.Length)
        {
            return [];
        }

        MaterialCarouselKeyline[] keylines = new MaterialCarouselKeyline[sizes.Length];
        (float Size, bool IsAnchor) pivot = sizes[pivotIndex];
        float pivotCutoff = IsCutoffLeft(pivot.Size, pivotOffset)
            ? pivotOffset - (pivot.Size / 2)
            : IsCutoffRight(pivot.Size, pivotOffset, carouselMainAxisSize)
                ? pivotOffset + (pivot.Size / 2) - carouselMainAxisSize
                : 0f;
        keylines[pivotIndex] = new MaterialCarouselKeyline(
            pivot.Size, pivotOffset, pivotOffset, pivotIndex >= firstFocalIndex && pivotIndex <= lastFocalIndex,
            pivot.IsAnchor, isPivot: true, pivotCutoff);

        float offset = pivotOffset - (itemMainAxisSize / 2) - itemSpacing;
        float unadjustedOffset = offset;
        for (int i = pivotIndex - 1; i >= 0; i--)
        {
            (float Size, bool IsAnchor) tmp = sizes[i];
            float tmpOffset = offset - (tmp.Size / 2);
            float tmpUnadjustedOffset = unadjustedOffset - (itemMainAxisSize / 2);
            float cutoff = IsCutoffLeft(tmp.Size, tmpOffset) ? MathF.Abs(tmpOffset - (tmp.Size / 2)) : 0f;
            keylines[i] = new MaterialCarouselKeyline(
                tmp.Size, tmpOffset, tmpUnadjustedOffset, i >= firstFocalIndex && i <= lastFocalIndex,
                tmp.IsAnchor, isPivot: false, cutoff);
            offset -= tmp.Size + itemSpacing;
            unadjustedOffset -= itemMainAxisSize + itemSpacing;
        }

        offset = pivotOffset + (itemMainAxisSize / 2) + itemSpacing;
        unadjustedOffset = offset;
        for (int i = pivotIndex + 1; i < sizes.Length; i++)
        {
            (float Size, bool IsAnchor) tmp = sizes[i];
            float tmpOffset = offset + (tmp.Size / 2);
            float tmpUnadjustedOffset = unadjustedOffset + (itemMainAxisSize / 2);
            float cutoff = IsCutoffRight(tmp.Size, tmpOffset, carouselMainAxisSize)
                ? tmpOffset + (tmp.Size / 2) - carouselMainAxisSize
                : 0f;
            keylines[i] = new MaterialCarouselKeyline(
                tmp.Size, tmpOffset, tmpUnadjustedOffset, i >= firstFocalIndex && i <= lastFocalIndex,
                tmp.IsAnchor, isPivot: false, cutoff);
            offset += tmp.Size + itemSpacing;
            unadjustedOffset += itemMainAxisSize + itemSpacing;
        }

        return keylines;
    }

    private static bool IsCutoffLeft(float size, float offset) =>
        offset - (size / 2) < 0f && offset + (size / 2) > 0f;

    private static bool IsCutoffRight(float size, float offset, float carouselMainAxisSize) =>
        offset - (size / 2) < carouselMainAxisSize && offset + (size / 2) > carouselMainAxisSize;
}
