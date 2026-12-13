namespace Fuju.Material;

/// <summary>Whether a wide navigation rail is showing its labels or its icons alone.</summary>
/// <remarks>The names are the reference's <c>WideNavigationRailValue</c>.</remarks>
public enum MaterialWideNavigationRailValue
{
    /// <summary>The rail is 96 pixels wide.</summary>
    Collapsed,

    /// <summary>The rail spans 220 to 360 pixels, on the same container; only a modal rail's is the surface-container role with a large corner.</summary>
    Expanded,
}
