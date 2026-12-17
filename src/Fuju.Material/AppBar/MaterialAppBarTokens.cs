namespace Fuju.Material;

/// <summary>Material 3 top app bar dimensions in logical pixels.</summary>
public static class MaterialAppBarTokens
{
    /// <summary>Small and collapsed app bar height (AppBarSmallTokens.ContainerHeight).</summary>
    public const float SmallHeight = 64;
    // Source: AppBar.kt, TopAppBarDefaults.MediumAppBarExpandedHeight and LargeAppBarExpandedHeight.
    /// <summary>Standard medium bar height, AppBarMediumTokens.ContainerHeight.</summary>
    public const float MediumHeight = 112;
    /// <summary>Standard large bar height, AppBarLargeTokens.ContainerHeight.</summary>
    public const float LargeHeight = 152;
    /// <summary>Medium flexible expanded height without subtitle (AppBarMediumFlexibleTokens.ContainerHeight).</summary>
    public const float MediumFlexibleHeight = 112;
    /// <summary>Large flexible expanded height without subtitle (AppBarLargeFlexibleTokens.ContainerHeight).</summary>
    public const float LargeFlexibleHeight = 120;
    /// <summary>How far a title with no navigation icon before it sits from the bar's start: AppBar.kt's TopAppBarHorizontalPadding (4) and TopAppBarTitleInset (12).</summary>
    public const float LargeTitleInset = 16;
}
