using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.Material.MaterialStyle;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material navigation rail roles and styles.</summary>
public static class MaterialNavigationRailStyles
{
    /// <summary>The Material active indicator's full pill shape.</summary>
    public static readonly MetricToken IndicatorRadius = MaterialCorners.Full;

    // Source: WideNavigationRailItemDefaults.colors, selectedTextColorTopIconPosition (NavigationRailColorTokens.ItemActiveLabelText).
    /// <summary>The selected destination's label under a top icon, in a collapsed rail.</summary>
    public static readonly ColorToken ActiveContent = MaterialColors.Secondary;

    // Source: WideNavigationRailItemDefaults.colors, selectedIconColor and selectedTextColorStartIconPosition
    // (NavigationRailColorTokens.ItemActiveIcon for both).
    /// <summary>The selected destination's icon, and its label beside a start icon, in an expanded rail.</summary>
    public static readonly ColorToken ExpandedActiveContent = MaterialColors.OnSecondaryContainer;

    /// <summary>The selected destination's active indicator.</summary>
    public static readonly ColorToken ActiveIndicator = MaterialColors.SecondaryContainer;

    /// <summary>The inactive destination icon and label.</summary>
    public static readonly ColorToken InactiveContent = MaterialColors.OnSurfaceVariant;

    // Source: WideNavigationRailDefaults.colors: containerColor is NavigationRailCollapsedTokens.ContainerColor in both
    // states of a rail that is not modal.
    /// <summary>The rail's container role when it is not modal, collapsed or expanded.</summary>
    public static readonly ColorToken Container = MaterialColors.Surface;

    // Source: WideNavigationRailDefaults.colors, modalContainerColor (NavigationRailExpandedTokens.ModalContainerColor).
    /// <summary>The modal rail's container role.</summary>
    public static readonly ColorToken ModalContainer = MaterialColors.SurfaceContainer;

    // Source: WideNavigationRailDefaults.colors: contentColorFor(containerColor) and contentColorFor(modalContainerColor),
    // onSurface for both. A destination's ripple is composed outside its icon's and label's colours, so this is what its
    // state layer is drawn in.
    /// <summary>The rail's content role, which a destination's state layer is drawn in.</summary>
    public static readonly ColorToken Content = MaterialColors.OnSurface;

    private static Style? s_heading, s_indicator, s_icon, s_selectedIcon, s_label, s_topLabel, s_startLabel;

    // Ours: Compose's wide rail has no destination group heading; this style is a presentational hook for a catalog rail.
    /// <summary>The expanded rail's group-heading text style using Material label typography.</summary>
    public static Style Heading => s_heading ??= Freeze(new Style()
        .Foreground(MaterialColors.OnSurfaceVariant)
        .TextStyle(MaterialTypography.LabelMedium));

    /// <summary>The active indicator: the pill in its role.</summary>
    public static Style Indicator => s_indicator ??= Freeze(new Style()
        .Background(ActiveIndicator).CornerRadius(IndicatorRadius));

    // Source: NavigationItem.kt, AnimatedNavigationItem: the icon takes colors.iconColor(selected, enabled) at once.
    /// <summary>A destination's icon colour.</summary>
    public static Style Icon(bool selected) => selected
        ? s_selectedIcon ??= Freeze(new Style().Foreground(ExpandedActiveContent))
        : s_icon ??= Freeze(new Style().Foreground(InactiveContent));

    // Source: NavigationItem.kt, StyledLabel with animateColor = true: colors.textColor(selected, enabled,
    // isIconPositionTop), animated on MotionSchemeKeyTokens.DefaultEffects.
    /// <summary>A destination's label colour, which moves on the default effects spring.</summary>
    /// <param name="selected">Whether the destination is selected.</param>
    /// <param name="startIcon">Whether the rail is expanded, so the icon sits at the label's start.</param>
    public static Style Label(bool selected, bool startIcon) => !selected
        ? s_label ??= LabelStyle(InactiveContent)
        : startIcon ? s_startLabel ??= LabelStyle(ExpandedActiveContent) : s_topLabel ??= LabelStyle(ActiveContent);

    private static Style LabelStyle(ColorToken color) => Freeze(new Style().Foreground(color)
        .Transition(StyleProperties.Foreground, MaterialMotionTokens.EffectsDefault));
}
