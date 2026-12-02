using Fuju.Theming;

namespace Fuju.Material;

/// <summary>The five Material 3 Expressive button sizes: their container height, padding, icon, type and shape.</summary>
public enum MaterialButtonSize : byte
{
    /// <summary>Extra small: 32 logical pixels high.</summary>
    XSmall = 0,

    /// <summary>Small, the default: 40 logical pixels high.</summary>
    Small = 1,

    /// <summary>Medium: 56 logical pixels high.</summary>
    Medium = 2,

    /// <summary>Large: 96 logical pixels high.</summary>
    Large = 3,

    /// <summary>Extra large: 136 logical pixels high.</summary>
    XLarge = 4,
}

/// <summary>One size's anatomy from the Material 3 Expressive button tokens.</summary>
internal readonly struct MaterialButtonMetrics
{
    public MaterialButtonMetrics(
        float height,
        float horizontalInset,
        float verticalInset,
        float iconSize,
        float iconGap,
        float squareCorner,
        float pressedCorner,
        float outlineWidth,
        TextStyleToken textStyle)
    {
        Height = height;
        HorizontalInset = horizontalInset;
        VerticalInset = verticalInset;
        IconSize = iconSize;
        IconGap = iconGap;
        SquareCorner = squareCorner;
        PressedCorner = pressedCorner;
        OutlineWidth = outlineWidth;
        TextStyle = textStyle;
    }

    /// <summary>The container height, 32, 40, 56, 96 or 136.</summary>
    public float Height { get; }

    /// <summary>The start and end inset from a size's leading/trailing space.</summary>
    public float HorizontalInset { get; }

    /// <summary>The inset above and below the label: half of the height less half the line height.</summary>
    public float VerticalInset { get; }

    /// <summary>The leading icon's side.</summary>
    public float IconSize { get; }

    /// <summary>The gap between a leading icon and the label.</summary>
    public float IconGap { get; }

    /// <summary>The square shape's corner radius at rest.</summary>
    public float SquareCorner { get; }

    /// <summary>The corner radius of every shape while pressed.</summary>
    public float PressedCorner { get; }

    /// <summary>The outlined treatment's border width.</summary>
    public float OutlineWidth { get; }

    /// <summary>The label's type role.</summary>
    public TextStyleToken TextStyle { get; }

    /// <summary>The momentary buttons' smallest drawn width, 58 for every size.</summary>
    public const float ButtonMinimumWidth = 58;

    /// <summary>The five sizes' values, from ButtonXSmallTokens.kt through ButtonXLargeTokens.kt at the pinned revision.</summary>
    public static MaterialButtonMetrics For(MaterialButtonSize size) => size switch
    {
        // Source: androidx.compose.material3 1.5.0, tokens/ButtonXSmallTokens.kt and Button.kt's
        // ExtraSmallContentPadding, ExtraSmallIconSpacing (4) and textStyleFor (labelLarge below medium).
        MaterialButtonSize.XSmall => new MaterialButtonMetrics(32, 12, 6, 20, 4, 12, 8, 1, MaterialTypography.LabelLarge),

        // Source: ButtonSmallTokens.kt, ButtonDefaults.getSmallContentPadding (16, 10) and textStyleFor.
        MaterialButtonSize.Small => new MaterialButtonMetrics(40, 16, 10, 20, 8, 12, 8, 1, MaterialTypography.LabelLarge),

        // Source: ButtonMediumTokens.kt, getMediumContentPadding (24, 16) and textStyleFor (titleMedium).
        MaterialButtonSize.Medium => new MaterialButtonMetrics(56, 24, 16, 24, 8, 16, 12, 1, MaterialTypography.TitleMedium),

        // Source: ButtonLargeTokens.kt, getLargeContentPadding (48, 32) and textStyleFor (headlineSmall).
        MaterialButtonSize.Large => new MaterialButtonMetrics(96, 48, 32, 32, 12, 28, 16, 2, MaterialTypography.HeadlineSmall),

        // Source: ButtonXLargeTokens.kt, ExtraLargeContentPadding (64, 48) and textStyleFor (headlineLarge).
        _ => new MaterialButtonMetrics(136, 64, 48, 40, 16, 28, 16, 3, MaterialTypography.HeadlineLarge),
    };
}
