using Fuju.Styling;

namespace Fuju.Material;

/// <summary>The style of a FAB menu's toggle button. The menu's items cast no shadow.</summary>
public static class MaterialFabMenuStyles
{
    private static Style? s_toggle;
    /// <summary>The style of the menu's toggle button: the floating button's level-3 shadow in every state.</summary>
    // Source: FloatingActionButtonMenu.kt, ToggleFloatingActionButton: shadowElevation is FabShadowElevation
    // (FabPrimaryContainerTokens.ContainerElevation, Level3) and no interaction changes it.
    public static Style Toggle => s_toggle ??= MaterialStyle.Freeze(new Style().Shadow(MaterialElevation.Level3Shadow)
        .FocusVisible(static s => s.FocusVisual()));
}
