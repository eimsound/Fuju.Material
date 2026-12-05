using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.Material.MaterialStyle;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 navigation drawer dimensions and styles.</summary>
public static class MaterialNavigationDrawerStyles
{
    /// <summary>Permanent drawer surface role.</summary>
    public static readonly ColorToken PermanentContainer = MaterialColors.Surface;
    /// <summary>Modal drawer surface role.</summary>
    public static readonly ColorToken ModalContainer = MaterialColors.SurfaceContainerLow;
    /// <summary>Selected destination indicator.</summary>
    public static readonly ColorToken ActiveIndicator = MaterialColors.SecondaryContainer;
    /// <summary>Selected icon and label.</summary>
    public static readonly ColorToken ActiveContent = MaterialColors.OnSecondaryContainer;
    /// <summary>Inactive icon and label.</summary>
    public static readonly ColorToken InactiveContent = MaterialColors.OnSurfaceVariant;
    /// <summary>Modal light-dismiss scrim.</summary>
    public static readonly ColorToken Scrim = MaterialColors.Scrim;
    // Source: NavigationDrawerTokens.kt, inactive hover icons and labels onSurface; StateTokens.kt defines 0.08.
    /// <summary>Inactive destination hover layer, in NavigationDrawerTokens' inactive hover colour.</summary>
    public static readonly ColorToken HoverLayer = ColorToken.Define(
        Color.Hex(0x1D1B20).WithAlpha(MaterialStateLayer.Hover), // Source: NavigationDrawerTokens.kt, inactive hover onSurface.
        Color.Hex(0xE6E0E9).WithAlpha(MaterialStateLayer.Hover), HighContrastRole.Transparent); // Ours: as above.
    // Source: NavigationDrawerTokens.kt, inactive pressed icons and labels onSurface; StateTokens.kt defines 0.10.
    /// <summary>Inactive destination pressed layer, in NavigationDrawerTokens' inactive pressed colour.</summary>
    public static readonly ColorToken PressedLayer = ColorToken.Define(
        Color.Hex(0x1D1B20).WithAlpha(MaterialStateLayer.Pressed), // Source: NavigationDrawerTokens.kt, inactive pressed onSurface.
        Color.Hex(0xE6E0E9).WithAlpha(MaterialStateLayer.Pressed), HighContrastRole.Transparent); // Ours: as above.
    /// <summary>Active destination hover layer.</summary>
    // Source: ColorLightTokens.kt and ColorDarkTokens.kt OnSecondaryContainer; StateTokens.kt defines 0.08.
    public static readonly ColorToken ActiveHoverLayer = ColorToken.Define(
        Color.Hex(0x4A4458).WithAlpha(MaterialStateLayer.Hover), // Source: ColorLightTokens.kt OnSecondaryContainer.
        Color.Hex(0xE8DEF8).WithAlpha(MaterialStateLayer.Hover), HighContrastRole.Transparent); // Ours: as above.
    /// <summary>Active destination pressed layer.</summary>
    // Source: ColorLightTokens.kt and ColorDarkTokens.kt OnSecondaryContainer; StateTokens.kt defines 0.10.
    public static readonly ColorToken ActivePressedLayer = ColorToken.Define(
        Color.Hex(0x4A4458).WithAlpha(MaterialStateLayer.Pressed), // Source: ColorLightTokens.kt OnSecondaryContainer.
        Color.Hex(0xE8DEF8).WithAlpha(MaterialStateLayer.Pressed), HighContrastRole.Transparent); // Ours: as above.
    private static Style? s_indicator;
    private static Style? s_disabled;
    private static Style? s_activeItem, s_item, s_container;

    /// <summary>The drawer's container shape: <c>CornerLargeEnd</c>, the end corners rounded by 16.</summary>
    public static Style Container => s_container ??= Freeze(new Style().CornerRadius(RelativeCornerRadii.End(16)));

    // Source: NavigationDrawerTokens.ModalContainerElevation, ElevationTokens.Level1. Ours: Fuju's two soft layers
    // approximate the platform shadow at that elevation, as the cards and buttons do.
    private static readonly Elevation ModalLevel1 = new(
        new Shadow(0, 2, new Color(0, 0, 0, 0.30f)),
        new Shadow(1, 3, new Color(0, 0, 0, 0.15f)));

    private static Style? s_modalContainer;

    /// <summary>The modal sheet's container: the end corners, and the Level1 elevation only a modal drawer has.</summary>
    public static Style ModalContainerElevation => s_modalContainer ??=
        Freeze(new Style().CornerRadius(RelativeCornerRadii.End(16)).Shadow(ModalLevel1));
    /// <summary>Active pill indicator.</summary>
    public static Style Indicator => s_indicator ??= Freeze(new Style().Background(ActiveIndicator).CornerRadius(MaterialCorners.Full)
        .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault));
    /// <summary>Disabled destination opacity.</summary>
    public static Style Disabled => s_disabled ??= Freeze(new Style().Disabled(static s => s.Opacity(MaterialStateLayer.Disabled)));
    /// <summary>Destination pill hover and pressed treatment for the current selection state.</summary>
    public static Style Item(bool selected) => selected
        ? s_activeItem ??= Freeze(new Style().Background(ActiveIndicator).CornerRadius(MaterialCorners.Full)
            .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault)
            .Hover(s => s.Background(ActiveHoverLayer)).Pressed(s => s.Background(ActivePressedLayer)))
        : s_item ??= Freeze(new Style().CornerRadius(MaterialCorners.Full).Transition(StyleProperties.Background, MaterialMotion.EffectsDefault)
            .Hover(s => s.Background(HoverLayer)).Pressed(s => s.Background(PressedLayer)));
}
