namespace Fuju.Material;

/// <summary>Split-button dimensions and shape values transcribed from the five pinned AndroidX token objects.</summary>
/// <remarks>Source: SplitButtonXSmallTokens.kt, SplitButtonSmallTokens.kt, SplitButtonMediumTokens.kt,
/// SplitButtonLargeTokens.kt and SplitButtonXLargeTokens.kt; ShapeTokens.kt.</remarks>
internal readonly struct MaterialSplitButtonMetrics : IEquatable<MaterialSplitButtonMetrics>
{
    public MaterialSplitButtonMetrics(float height, float gap, float leadingStart, float leadingEnd,
        float trailingStart, float trailingEnd, float trailingIcon, float innerCorner,
        float hoveredInnerCorner, float pressedInnerCorner)
    {
        Height = height;
        Gap = gap;
        LeadingStart = leadingStart;
        LeadingEnd = leadingEnd;
        TrailingStart = trailingStart;
        TrailingEnd = trailingEnd;
        TrailingIcon = trailingIcon;
        InnerCorner = innerCorner;
        HoveredInnerCorner = hoveredInnerCorner;
        PressedInnerCorner = pressedInnerCorner;
    }

    public float Height { get; }
    public float Gap { get; }
    public float LeadingStart { get; }
    public float LeadingEnd { get; }
    public float TrailingStart { get; }
    public float TrailingEnd { get; }
    public float TrailingIcon { get; }
    public float InnerCorner { get; }
    public float HoveredInnerCorner { get; }
    public float PressedInnerCorner { get; }
    public float TrailingWidth => TrailingStart + TrailingIcon + TrailingEnd;

    public bool Equals(MaterialSplitButtonMetrics other) => Height.Equals(other.Height) && Gap.Equals(other.Gap) &&
        LeadingStart.Equals(other.LeadingStart) && LeadingEnd.Equals(other.LeadingEnd) &&
        TrailingStart.Equals(other.TrailingStart) && TrailingEnd.Equals(other.TrailingEnd) &&
        TrailingIcon.Equals(other.TrailingIcon) && InnerCorner.Equals(other.InnerCorner) &&
        HoveredInnerCorner.Equals(other.HoveredInnerCorner) && PressedInnerCorner.Equals(other.PressedInnerCorner);

    public override bool Equals(object? obj) => obj is MaterialSplitButtonMetrics other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(
        HashCode.Combine(Height, Gap, LeadingStart, LeadingEnd, TrailingStart, TrailingEnd, TrailingIcon, InnerCorner),
        HoveredInnerCorner, PressedInnerCorner);

    public static MaterialSplitButtonMetrics For(MaterialButtonSize size) => size switch
    {
        // Source: SplitButtonXSmallTokens.kt; CornerValueExtraSmall/Small are 4/8 dp.
        MaterialButtonSize.XSmall => new(32, 2, 12, 10, 13, 13, 22, 4, 8, 8),
        // Source: SplitButtonSmallTokens.kt.
        MaterialButtonSize.Small => new(40, 2, 16, 12, 13, 13, 22, 4, 12, 12),
        // Source: SplitButtonMediumTokens.kt.
        MaterialButtonSize.Medium => new(56, 2, 24, 24, 15, 15, 26, 4, 12, 12),
        // Source: SplitButtonLargeTokens.kt; CornerValueSmall/LargeIncreased are 8/20 dp.
        MaterialButtonSize.Large => new(96, 2, 48, 48, 29, 29, 38, 8, 20, 20),
        // Source: SplitButtonXLargeTokens.kt; CornerValueMedium/LargeIncreased are 12/20 dp.
        _ => new(136, 2, 64, 64, 43, 43, 50, 12, 20, 20),
    };
}
