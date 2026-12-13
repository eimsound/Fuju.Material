using Fuju.Theming;

namespace Fuju.Material;

// Source: androidx.compose.material3 1.5.0, tokens/ListTokens.kt, ListItem.kt and ListItemDefaults.kt.
/// <summary>Material 3 list item measurements and color roles (ListTokens.kt).</summary>
public static class MaterialListTokens
{
    /// <summary>One-line item minimum height.</summary>
    public const float OneLineHeight = 56; // Source: ListTokens.ItemOneLineContainerHeight.
    /// <summary>Two-line item minimum height.</summary>
    public const float TwoLineHeight = 72; // Source: ListTokens.ItemTwoLineContainerHeight.
    /// <summary>Three-line item minimum height.</summary>
    public const float ThreeLineHeight = 88; // Source: ListTokens.ItemThreeLineContainerHeight.
    /// <summary>Leading and trailing inset.</summary>
    public const float HorizontalPadding = 16; // Source: ListTokens.ItemLeadingSpace and ItemTrailingSpace.
    /// <summary>The inset above and below an item's content.</summary>
    public const float VerticalPadding = 10; // Source: ListTokens.ItemTopSpace and ItemBottomSpace, ListItemDefaults.ContentPadding with touch sizing.
    /// <summary>Leading/trailing slot separation.</summary>
    public const float SlotGap = 12; // Source: ListTokens.ItemBetweenSpace, ListItem.kt InteractiveListInternalSpacing.
    /// <summary>Segmented item separation.</summary>
    public const float SegmentedGap = 2; // Source: ListTokens.SegmentedGap.
    /// <summary>The inner height from which an item's parts sit at its top instead of at its centre.</summary>
    // Source: ListItem.kt InteractiveListVerticalAlignmentBreakpoint: (ItemThreeLineContainerHeight + ItemTwoLineContainerHeight) / 2
    // less the top and bottom padding.
    public const float VerticalAlignmentBreakpoint = ((ThreeLineHeight + TwoLineHeight) / 2) - (2 * VerticalPadding);
    /// <summary>An item's corner at rest.</summary>
    public const float Corner = 4; // Source: ListTokens.ItemContainerExpressiveShape, CornerExtraSmall.
    /// <summary>An item's corner while the pointer is over it.</summary>
    public const float HoveredCorner = 12; // Source: ListTokens.ItemHoveredContainerExpressiveShape, CornerMedium.
    /// <summary>An item's corner while it is selected, focused or pressed.</summary>
    public const float ActiveCorner = 16; // Source: ListTokens.ItemSelectedContainerExpressiveShape, ItemFocusedContainerExpressiveShape and ItemPressedContainerExpressiveShape, CornerLarge.
    /// <summary>The outer corners of a segmented list: the top of its first item and the bottom of its last.</summary>
    public const float SegmentedOuterCorner = 16; // Source: ListTokens.ContainerShape, CornerLarge, in ListItemDefaults.segmentedShapes.
    /// <summary>Headline color.</summary>
    public static readonly ColorToken Headline = MaterialColors.OnSurface; // Source: ListTokens.ItemLabelTextColor.
    /// <summary>Supporting color, which the overline and the leading and trailing content share.</summary>
    public static readonly ColorToken Supporting = MaterialColors.OnSurfaceVariant; // Source: ListTokens.ItemSupportingTextColor, ItemOverlineColor, ItemLeadingIconColor, ItemTrailingIconColor.
    /// <summary>Container color.</summary>
    public static readonly ColorToken Container = MaterialColors.Surface; // Source: ListTokens.ItemContainerColor and ItemSegmentedContainerColor.
    /// <summary>Selected container color.</summary>
    public static readonly ColorToken SelectedContainer = MaterialColors.SecondaryContainer; // Source: ListTokens.ItemSelectedContainerColor.
    /// <summary>The color of every part of a selected item.</summary>
    public static readonly ColorToken SelectedContent = MaterialColors.OnSecondaryContainer; // Source: ListTokens.ItemSelectedLabelTextColor and the other ItemSelected… colors.
}
