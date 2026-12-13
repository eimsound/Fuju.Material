using Fuju.Styling;

namespace Fuju.Material;

/// <summary>The style a FAB menu's action rows share: the floating button's level-3 shadow.</summary>
public static class MaterialFabMenuStyles
{
    private static Style? s_item;
    /// <summary>The style of one action row.</summary>
    public static Style Item => s_item ??= Build();
    private static Style? s_toggle;
    /// <summary>The style of the menu's toggle button: the floating button's level-3 shadow in every state.</summary>
    // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButton: shadowElevation is FabShadowElevation
    // (FabPrimaryContainerTokens.ContainerElevation, Level3) and no interaction changes it.
    public static Style Toggle => s_toggle ??= MaterialStyle.Freeze(new Style().Shadow(MaterialFabStyles.Level3)
        .FocusVisible(static s => s.FocusVisual()));
    private static Style Build()
    {
        var style = new Style().Shadow(MaterialFabStyles.Level3);
        style.Freeze();
        return style;
    }
}
