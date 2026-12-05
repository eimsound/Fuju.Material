using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.Material.MaterialStyle;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 navigation bar dimensions, colors and state styles.</summary>
public static class MaterialNavigationBarStyles
{
    /// <summary>Bar container surface role.</summary>
    public static readonly ColorToken ContainerColor = MaterialColors.SurfaceContainer;

    // Source: NavigationBarTokens.ContainerElevation, ElevationTokens.Level2. Ours: Fuju's two soft layers approximate
    // the platform shadow at that elevation, as the cards and buttons do.
    private static readonly Elevation Level2 = new(
        new Shadow(0, 2, new Color(0, 0, 0, 0.30f)),
        new Shadow(2, 6, new Color(0, 0, 0, 0.15f)));

    private static Style? s_container;

    /// <summary>The bar's container: the container role, elevated by Level2.</summary>
    public static Style Container => s_container ??= Freeze(new Style().Background(ContainerColor).Shadow(Level2));
    /// <summary>Selected icon indicator color.</summary>
    public static readonly ColorToken IndicatorColor = MaterialColors.SecondaryContainer;
    /// <summary>Selected icon color.</summary>
    public static readonly ColorToken SelectedColor = MaterialColors.OnSecondaryContainer;
    /// <summary>Unselected icon and label color.</summary>
    public static readonly ColorToken InactiveColor = MaterialColors.OnSurfaceVariant;
    // Source: NavigationBarColorTokens.kt and StateTokens.kt; onSecondaryContainer at 8% hover and 10% press.
    // Source: NavigationBarColorTokens.kt and StateTokens.kt map the active state layer to onSecondaryContainer at 8%.
    /// <summary>Selected destination hover layer.</summary>
    public static readonly ColorToken HoverLayer = ColorToken.Define(
        Color.Hex(0x4A4458).WithAlpha(MaterialStateLayer.Hover), // Source: NavigationBarTokens.kt, secondary-container hover.
        Color.Hex(0xE8DEF8).WithAlpha(MaterialStateLayer.Hover), HighContrastRole.Transparent); // Ours: as above.
    // Source: NavigationBarColorTokens.kt and StateTokens.kt map the pressed state layer to onSecondaryContainer at 10%.
    /// <summary>Selected destination pressed layer.</summary>
    public static readonly ColorToken PressedLayer = ColorToken.Define(
        Color.Hex(0x4A4458).WithAlpha(MaterialStateLayer.Pressed), // Source: NavigationBarTokens.kt, secondary-container pressed.
        Color.Hex(0xE8DEF8).WithAlpha(MaterialStateLayer.Pressed), HighContrastRole.Transparent); // Ours: as above.
    /// <summary>Unselected destination hover layer.</summary>
    // Source: ColorLightTokens.kt and ColorDarkTokens.kt OnSurfaceVariant; StateTokens.kt defines 0.08.
    public static readonly ColorToken InactiveHoverLayer = ColorToken.Define(
        Color.Hex(0x49454F).WithAlpha(MaterialStateLayer.Hover), // Source: NavigationBarTokens.kt, on-surface-variant hover.
        Color.Hex(0xCAC4D0).WithAlpha(MaterialStateLayer.Hover), HighContrastRole.Transparent); // Ours: as above.
    /// <summary>Unselected destination pressed layer.</summary>
    // Source: ColorLightTokens.kt and ColorDarkTokens.kt OnSurfaceVariant; StateTokens.kt defines 0.10.
    public static readonly ColorToken InactivePressedLayer = ColorToken.Define(
        Color.Hex(0x49454F).WithAlpha(MaterialStateLayer.Pressed), // Source: NavigationBarTokens.kt, on-surface-variant pressed.
        Color.Hex(0xCAC4D0).WithAlpha(MaterialStateLayer.Pressed), HighContrastRole.Transparent); // Ours: as above.
    private static Style? s_indicator, s_layer, s_inactiveLayer;
    private static Style? s_disabled;
    /// <summary>Full pill active indicator style.</summary>
    public static Style Indicator => s_indicator ??= Freeze(new Style().Background(IndicatorColor).CornerRadius(MaterialCorners.Full)
        .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault));
    /// <summary>Disabled destination opacity.</summary>
    public static Style Disabled => s_disabled ??= Freeze(new Style().Disabled(static s => s.Opacity(MaterialStateLayer.Disabled)));
    /// <summary>Hover and pressed state layer.</summary>
    public static Style StateLayer => s_layer ??= Freeze(new Style().CornerRadius(MaterialCorners.Full)
        .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault)
        .Hover(s => s.Background(HoverLayer)).Pressed(s => s.Background(PressedLayer)));
    /// <summary>Hover and press state layer in selected or unselected content color.</summary>
    public static Style StateLayerFor(bool selected) => selected ? StateLayer : s_inactiveLayer ??= Freeze(new Style().CornerRadius(MaterialCorners.Full)
        .Transition(StyleProperties.Background, MaterialMotion.EffectsDefault)
        .Hover(s => s.Background(InactiveHoverLayer)).Pressed(s => s.Background(InactivePressedLayer)));
}
