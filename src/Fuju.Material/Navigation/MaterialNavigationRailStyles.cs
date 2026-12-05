using Fuju.Graphics;
using Fuju.Input;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material navigation rail dimensions and its item state styles.</summary>
public static class MaterialNavigationRailStyles
{



















    /// <summary>The Material active indicator's full pill shape.</summary>
    public static readonly MetricToken IndicatorRadius = MaterialCorners.Full;

    /// <summary>The destination icon and label while selected.</summary>
    public static readonly ColorToken ActiveContent = MaterialColors.Secondary;

    /// <summary>The selected expanded item's content role, from NavigationRailColorTokens.ItemActiveIcon.</summary>
    public static readonly ColorToken ExpandedActiveContent = MaterialColors.OnSecondaryContainer;

    /// <summary>The selected destination's active indicator.</summary>
    public static readonly ColorToken ActiveIndicator = MaterialColors.SecondaryContainer;

    /// <summary>The inactive destination icon and label.</summary>
    public static readonly ColorToken InactiveContent = MaterialColors.OnSurfaceVariant;

    // Source: androidx.compose.material3 1.5.0, NavigationRailColorTokens.kt maps state-layer content to onSecondaryContainer;
    // ColorScheme.kt provides #4A4458 and #E8DEF8, while StateTokens.kt supplies the 0.08 and 0.10 opacities.
    /// <summary>The content-coloured hover layer, at Material's 0.08 state opacity.</summary>
    public static readonly ColorToken HoverLayer = ColorToken.Define(
        Color.Hex(0x4A4458).WithAlpha(MaterialStateLayer.Hover),
        Color.Hex(0xE8DEF8).WithAlpha(MaterialStateLayer.Hover), HighContrastRole.Transparent);

    // Source: NavigationRailColorTokens.kt uses the same onSecondaryContainer state-layer color; StateTokens.kt defines 0.10.
    /// <summary>The content-coloured pressed layer, at Material's 0.10 state opacity.</summary>
    public static readonly ColorToken PressedLayer = ColorToken.Define(
        Color.Hex(0x4A4458).WithAlpha(MaterialStateLayer.Pressed),
        Color.Hex(0xE8DEF8).WithAlpha(MaterialStateLayer.Pressed), HighContrastRole.Transparent);

    private static Style? s_item, s_selectedItem, s_expandedSelectedItem, s_heading, s_stateLayer;

    /// <summary>The resting or selected item style, including Material hover, pressed, disabled and focus states.</summary>
    public static Style Item(bool selected, bool expanded = false) => !selected
        ? s_item ??= BuildItem(false, false)
        : expanded
            ? s_expandedSelectedItem ??= BuildItem(true, true)
            : s_selectedItem ??= BuildItem(true, false);

    // Ours: Compose's wide rail has no destination group heading; this style is a presentational hook for a catalog rail.
    /// <summary>The expanded rail's group-heading text style using Material label typography.</summary>
    public static Style Heading => s_heading ??= Freeze(new Style()
        .Foreground(MaterialColors.OnSurfaceVariant)
        .TextStyle(MaterialTypography.LabelMedium));

    /// <summary>The indicator-only hover and pressed state layer.</summary>
    public static Style StateLayer => s_stateLayer ??= Freeze(new Style()
        .CornerRadius(IndicatorRadius)
        .Hover(static s => s.Background(HoverLayer))
        .Pressed(static s => s.Background(PressedLayer)));

    private static Style BuildItem(bool selected, bool expanded)
    {
        // NavigationRailColorTokens: the active label is secondary in both modes and the active icon onSecondaryContainer,
        // so the parts set their own colour and the item keeps the inactive one for anything else.
        ColorToken content = InactiveContent;
        var style = new Style()
            .Foreground(content)
            .CornerRadius(IndicatorRadius)
            .Cursor(CursorShape.Arrow)
            .FocusVisible(static s => s.FocusVisual())
            .Disabled(static s => s.Foreground(MaterialColors.OnSurfaceVariant).Opacity(MaterialStateLayer.Disabled));
        return Freeze(style);
    }

    private static Style Freeze(Style style)
    {
        style.Freeze();
        return style;
    }
}
