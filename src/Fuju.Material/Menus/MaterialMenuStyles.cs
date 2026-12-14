// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using System.Runtime.CompilerServices;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.Material.MaterialStyle;

namespace Fuju.Material;

/// <summary>The shared styles of the Material menus: the classic <c>DropdownMenu</c> and the expressive menu group.</summary>
internal static class MaterialMenuStyles
{
    private static readonly ConditionalWeakTable<PopupNode, object> s_anchorWidth = new();
    private static readonly object s_marker = new();
    private static readonly Dictionary<int, Style> s_items = [];
    private static Style? s_classic, s_standard, s_vibrant, s_classicRow, s_classicIcon, s_separator;
    private static Style? s_content, s_vibrantContent;

    /// <summary>Has a menu's popup take its anchor's width, as <c>exposedDropdownSize(matchAnchorWidth = true)</c> does.</summary>
    internal static void MatchAnchorWidth(PopupNode popup) => s_anchorWidth.AddOrUpdate(popup, s_marker);

    /// <summary>Whether a popup's menu takes its anchor's width.</summary>
    internal static bool MatchesAnchorWidth(PopupNode popup) => s_anchorWidth.TryGetValue(popup, out _);

    /// <summary>The container of a menu.</summary>
    internal static Style Container(MaterialMenuKind kind) => kind switch
    {
        // Source: MenuDefaults.groupStandardContainerColor (StandardMenuTokens.ContainerColor), MenuDefaults.groupShapes
        // (SegmentedMenuTokens.ContainerShape, CornerLarge) and MenuDefaults.ShadowElevation (Level2). The content is
        // contentColorFor(surfaceContainerLow), onSurface.
        MaterialMenuKind.Standard => s_standard ??= Group(MaterialColors.SurfaceContainerLow, MaterialColors.OnSurface),
        // Source: MenuDefaults.groupVibrantContainerColor (VibrantMenuTokens.ContainerColor); the content is
        // contentColorFor(tertiaryContainer).
        MaterialMenuKind.Vibrant => s_vibrant ??= Group(MaterialColors.TertiaryContainer, MaterialColors.OnTertiaryContainer),
        // Source: MenuDefaults.containerColor (MenuTokens.ContainerColor, SurfaceContainer), MenuDefaults.shape
        // (MenuTokens.ContainerShape, CornerExtraSmall), MenuDefaults.ShadowElevation (MenuTokens.ContainerElevation,
        // Level2, in MaterialElevation's shadow for the level) and DropdownMenu's border = null.
        _ => s_classic ??= Freeze(new Style()
            .Background(MaterialColors.SurfaceContainer)
            .Foreground(MaterialColors.OnSurface)
            .CornerRadius(MaterialCorners.ExtraSmall)
            .Elevation(MaterialElevation.Level2Popup)),
    };

    /// <summary>
    /// The row of a classic item: Menu.kt's DropdownMenuItemContent draws its text in MenuDefaults.itemColors().textColor
    /// (ListTokens.ItemLabelTextColor, OnSurface) and, disabled, in OnSurface at ListTokens.ItemDisabledLabelTextOpacity.
    /// </summary>
    internal static Style ClassicRow => s_classicRow ??= Freeze(new Style()
        .Foreground(MaterialColors.OnSurface)
        .Disabled(static s => s.Opacity(MaterialStateLayer.Disabled))); // Source: ListTokens.ItemDisabledLabelTextOpacity.

    /// <summary>
    /// The leading and trailing boxes of a classic item: ListTokens.ItemLeadingIconColor and ItemTrailingIconColor
    /// (OnSurfaceVariant), and OnSurface while disabled (ListTokens.ItemDisabledLeadingIconColor), which the row's
    /// opacity brings to 0.38.
    /// </summary>
    internal static Style ClassicIcon => s_classicIcon ??= Freeze(new Style()
        .Foreground(MaterialColors.OnSurfaceVariant)
        .Disabled(static s => s.Foreground(MaterialColors.OnSurface)));

    /// <summary>A divider's line. Source: DividerDefaults.color (DividerTokens.Color, OutlineVariant).</summary>
    internal static Style Separator => s_separator ??= Freeze(new Style().Background(MaterialColors.OutlineVariant));

    /// <summary>
    /// The content of an expressive item, which fades when the item is disabled while its container stays: the disabled
    /// text and icons are the enabled text colour at 0.38 (StandardMenuTokens.ItemDisabledLabelTextOpacity).
    /// </summary>
    internal static Style ExpressiveContent(bool vibrant) => vibrant
        ? s_vibrantContent ??= Content(MaterialColors.OnTertiaryContainer)
        : s_content ??= Content(MaterialColors.OnSurface);

    /// <summary>The container of an expressive item, by its menu's colours, its place among the items and its selection.</summary>
    /// <param name="vibrant">Whether the menu takes the vibrant colours.</param>
    /// <param name="position">The item's place, which gives its shape.</param>
    /// <param name="checkable">Whether the item is a checkable or selectable one.</param>
    /// <param name="selected">Whether it is checked or selected.</param>
    internal static Style ExpressiveItem(bool vibrant, MaterialMenuItemPosition position, bool checkable, bool selected)
    {
        int key = (vibrant ? 1 : 0) | ((int)position << 1) | (checkable ? 8 : 0) | (selected ? 16 : 0);
        if (s_items.TryGetValue(key, out Style? style))
            return style;

        // Source: MenuDefaults.itemColors (container Transparent) and itemVibrantColors (VibrantMenuTokens.ContainerColor)
        // for an item; selectableItemColors (StandardMenuTokens.ContainerColor, ItemSelectedContainerColor) and
        // selectableItemVibrantColors (VibrantMenuTokens.ContainerColor, ItemSelectedContainerColor) for a checkable one.
        ColorToken container = vibrant ? MaterialColors.TertiaryContainer
            : checkable ? MaterialColors.SurfaceContainerLow : default;
        ColorToken selectedContainer = vibrant ? MaterialColors.Tertiary : MaterialColors.TertiaryContainer;
        style = new Style()
            // Source: Menu.kt DropdownMenuItemContent: the container on FastEffects, the shape on FastSpatial.
            .Transition(StyleProperties.Background, MaterialMotion.EffectsFast)
            .Transition(StyleProperties.CornerRadii, MaterialMotion.SpatialFast);
        Fill(style, selected ? selectedContainer : container);
        // Source: SelectableMenuItemColors.containerColor: a disabled item takes disabledContainerColor, the menu's own
        // container, whether it is selected or not.
        style.Disabled(s => Fill(s, container));
        style.CornerRadius(ItemRadii(position, selected));
        return s_items[key] = Freeze(style);
    }

    /// <summary>The text of an expressive item. Source: the textColor and selectedTextColor of the four item colour sets.</summary>
    internal static ColorToken ExpressiveText(bool vibrant, bool selected) =>
        selected ? (vibrant ? MaterialColors.OnTertiary : MaterialColors.OnTertiaryContainer)
        : vibrant ? MaterialColors.OnTertiaryContainer : MaterialColors.OnSurface;

    /// <summary>
    /// The leading icon and trailing content of an expressive item. Source: StandardMenuTokens.ItemLeadingIconColor and
    /// ItemTrailingIconColor (OnSurfaceVariant), VibrantMenuTokens' (OnTertiaryContainer), and their selected forms.
    /// </summary>
    internal static ColorToken ExpressiveIcon(bool vibrant, bool selected) =>
        selected ? (vibrant ? MaterialColors.OnTertiary : MaterialColors.OnTertiaryContainer)
        : vibrant ? MaterialColors.OnTertiaryContainer : MaterialColors.OnSurfaceVariant;

    private static Style Group(ColorToken container, ColorToken content) => Freeze(new Style()
        .Background(container)
        .Foreground(content)
        .CornerRadius(MaterialCorners.Large)
        .Elevation(MaterialElevation.Level2Popup)
        // Source: Menu.kt DropdownMenuGroup, morphSpec = FastSpatial.
        .Transition(StyleProperties.CornerRadii, MaterialMotion.SpatialFast)
        // The hover layer changes nothing: it has the core track the pointer over the group, which the group's shape follows.
        .Hover(static s => s.Opacity(1)));

    private static Style Content(ColorToken disabled) => Freeze(new Style()
        .Disabled(s => s.Foreground(disabled).Opacity(MaterialStateLayer.Disabled)));

    private static void Fill(Style style, ColorToken container)
    {
        if (container.IsDefined)
            style.Background(container);
        else
            style.Background(Color.Transparent);
    }

    /// <summary>
    /// The corners of an expressive item, as values, which its container and its indication share.
    /// </summary>
    // Source: MenuDefaults.leadingItemShape, middleItemShape, trailingItemShape and standaloneItemShape: CornerValueMedium
    // (12 dp) on the menu's outer side of its first and last item and CornerValueExtraSmall (4 dp) everywhere else; and
    // MenuDefaults.selectedItemShape (SegmentedMenuTokens.ItemSelectedShape, CornerMedium) while selected.
    internal static CornerRadii ItemRadii(MaterialMenuItemPosition position, bool selected)
    {
        const float Outer = 12, Inner = 4;
        if (selected)
            return new CornerRadii(Outer);
        return position switch
        {
            MaterialMenuItemPosition.Leading => new CornerRadii(Outer, Outer, Inner, Inner),
            MaterialMenuItemPosition.Trailing => new CornerRadii(Inner, Inner, Outer, Outer),
            _ => new CornerRadii(Inner),
        };
    }
}

/// <summary>An expressive item's place among its menu's items, which <c>MenuDefaults.itemShape(index, count)</c> shapes it by.</summary>
internal enum MaterialMenuItemPosition : byte
{
    /// <summary>The only item, or one between the first and the last.</summary>
    Middle,

    /// <summary>The first of several.</summary>
    Leading,

    /// <summary>The last of several.</summary>
    Trailing,
}
