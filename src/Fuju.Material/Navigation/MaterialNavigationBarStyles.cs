using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.Material.MaterialStyle;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material 3 navigation bar roles and styles.</summary>
public static class MaterialNavigationBarStyles
{
    // Source: NavigationBar.kt, NavigationBarDefaults.containerColor; ShortNavigationBar.kt,
    // ShortNavigationBarDefaults.containerColor (NavigationBarTokens.ContainerColor).
    /// <summary>Bar container surface role.</summary>
    public static readonly ColorToken ContainerColor = MaterialColors.SurfaceContainer;

    // Source: NavigationBar.kt, contentColorFor(containerColor); ShortNavigationBarDefaults.contentColor. It is what a
    // destination's ripple and state layer are drawn in.
    /// <summary>The bar's content role, which a destination's state layer is drawn in.</summary>
    public static readonly ColorToken ContentColor = MaterialColors.OnSurface;

    private static Style? s_container;

    // Source: NavigationBar.kt, NavigationBarDefaults.Elevation is ElevationTokens.Level0 and is passed as tonalElevation;
    // ShortNavigationBar passes no elevation. Neither bar casts a shadow, whatever NavigationBarTokens.ContainerElevation
    // says.
    /// <summary>The bar's container: the container role, with no shadow.</summary>
    public static Style Container => s_container ??= Freeze(new Style().Background(ContainerColor));
    /// <summary>Selected icon indicator color.</summary>
    public static readonly ColorToken IndicatorColor = MaterialColors.SecondaryContainer;
    // Source: NavigationBarTokens.ItemActiveIconColor.
    /// <summary>Selected icon color, and the selected label's beside a start icon.</summary>
    public static readonly ColorToken SelectedColor = MaterialColors.OnSecondaryContainer;
    // Source: NavigationBarTokens.ItemActiveLabelTextColor.
    /// <summary>Selected label color under a top icon.</summary>
    public static readonly ColorToken SelectedLabelColor = MaterialColors.Secondary;
    // Source: NavigationBarTokens.ItemInactiveIconColor and ItemInactiveLabelTextColor.
    /// <summary>Unselected icon and label color.</summary>
    public static readonly ColorToken InactiveColor = MaterialColors.OnSurfaceVariant;

    private static Style? s_indicator;
    private static readonly Style?[] s_content = new Style?[6];

    /// <summary>Full pill active indicator style.</summary>
    public static Style Indicator => s_indicator ??= Freeze(new Style().Background(IndicatorColor).CornerRadius(MaterialCorners.Full));

    /// <summary>A destination's icon colour.</summary>
    /// <param name="selected">Whether the destination is selected.</param>
    /// <param name="animated">
    /// Whether the colour moves on the default effects spring, as NavigationBarItem's animateColorAsState does; the short
    /// bar's NavigationItem changes it at once.
    /// </param>
    public static Style Icon(bool selected, bool animated) =>
        Content(selected ? SelectedColor : InactiveColor, selected ? 0 : 1, animated);

    /// <summary>A destination's label colour.</summary>
    /// <param name="selected">Whether the destination is selected.</param>
    /// <param name="startIcon">
    /// Whether the icon is at the label's start: NavigationItemColors.selectedTextColorStartIconPosition is the active
    /// icon's role there, and selectedTextColorTopIconPosition the active label's.
    /// </param>
    /// <param name="animated">Whether the colour moves on the default effects spring.</param>
    public static Style Label(bool selected, bool startIcon, bool animated) => !selected
        ? Content(InactiveColor, 1, animated)
        : startIcon ? Content(SelectedColor, 0, animated) : Content(SelectedLabelColor, 2, animated);

    private static Style Content(ColorToken color, int slot, bool animated)
    {
        int index = (slot * 2) + (animated ? 1 : 0);
        if (s_content[index] is { } style)
            return style;
        style = new Style().Foreground(color);
        // Source: NavigationBar.kt, NavigationBarItem: colorAnimationSpec is MotionSchemeKeyTokens.DefaultEffects.
        if (animated)
            style.Transition(StyleProperties.Foreground, MaterialMotionTokens.EffectsDefault);
        return s_content[index] = Freeze(style);
    }
}
