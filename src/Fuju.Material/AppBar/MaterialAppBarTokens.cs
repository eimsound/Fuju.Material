namespace Fuju.Material;

/// <summary>Material 3 top app bar dimensions from AppBarSmall/MediumFlexible/LargeFlexibleTokens in pinned Compose Material3 1.5.0: 64, 112/136 and 120/152 logical pixels, respectively, with/without subtitle.</summary>
public static class MaterialAppBarTokens
{
    /// <summary>Small and collapsed app bar height (AppBarSmallTokens.ContainerHeight).</summary>
    public const float SmallHeight = 64;
    /// <summary>Medium flexible expanded height without subtitle (AppBarMediumFlexibleTokens.ContainerHeight).</summary>
    public const float MediumFlexibleHeight = 112;
    /// <summary>Large flexible expanded height without subtitle (AppBarLargeFlexibleTokens.ContainerHeight).</summary>
    public const float LargeFlexibleHeight = 120;
    /// <summary>Large title inset.</summary>
    public const float LargeTitleInset = 16;
}
