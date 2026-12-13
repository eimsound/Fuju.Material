namespace Fuju.Material;

/// <summary>The button-group geometry values from the pinned AndroidX component and token files.</summary>
/// <remarks>Source: ButtonGroup.kt, ButtonGroupSmallTokens.kt, ConnectedButtonGroupSmallTokens.kt,
/// ShapeTokens.kt and ButtonDefaults.ContentPadding.</remarks>
public static class MaterialButtonGroupTokens
{
    /// <summary>The gap between buttons in a standard group: 12 dp.</summary>
    public const float StandardGap = 12;
    /// <summary>The gap between the segments of a connected group: 2 dp.</summary>
    public const float ConnectedGap = 2;
    /// <summary>How much of a squeezed group's width one button may add: 0.15.</summary>
    public const float ExpandedRatio = 0.15f;
    /// <summary>The most a pressed button's growth takes from one neighbour: 24 px.</summary>
    /// <remarks>
    /// Source: ButtonGroup.kt, EnlargeOnPressNode.modifyParentData and the clickable and toggleable items:
    /// <c>ButtonDefaults.ContentPadding.calculateEndPadding(...)</c>, which is BaselineButtonTokens.TrailingSpace.
    /// </remarks>
    public const float CompressionLimit = 24;
    /// <summary>The connected group's inner corner at rest: 8 dp.</summary>
    public const float ConnectedInnerCorner = 8;
    /// <summary>The connected group's inner corner while pressed: 4 dp.</summary>
    public const float ConnectedPressedInnerCorner = 4;
}
