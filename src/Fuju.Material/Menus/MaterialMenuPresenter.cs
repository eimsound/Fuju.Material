// The values transcribed here are from androidx.compose.material3 1.5.0, Copyright (C) 2021 The Android Open
// Source Project, licensed under the Apache License 2.0 (https://www.apache.org/licenses/LICENSE-2.0).

using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// Material's menus over the core menu's keyboard, accessibility and entries: Menu.kt's <c>DropdownMenu</c> with
/// <c>DropdownMenuItem(text, onClick, …)</c> for every menu the core opens, and its expressive
/// <c>DropdownMenuPopup</c> with one <c>DropdownMenuGroup</c> for a menu attached with a
/// <see cref="MaterialMenus.Variant"/>.
/// </summary>
public class MaterialMenuPresenter : MenuPresenter
{
    // Source: Menu.kt: DropdownMenuVerticalPadding, MenuListItemContainerHeight, DropdownMenuItemHorizontalPadding,
    // DropdownMenuItemDefaultMinWidth and DropdownMenuItemDefaultMaxWidth.
    internal const float ClassicVerticalPadding = 8;
    private const float ClassicItemHeight = 48;
    private const float ItemHorizontalPadding = 12;
    private const float ItemMinWidth = 112;
    private const float ItemMaxWidth = 280;

    // Source: ListTokens.ItemLeadingIconSize and ItemTrailingIconSize, the least widths of a classic item's icon boxes.
    private const float ClassicIconBox = 24;

    // Source: ExposedDropdownMenu.kt, ExposedDropdownMenuItemHorizontalPadding (ExposedDropdownMenuDefaults.ItemContentPadding).
    private const float ExposedItemHorizontalPadding = 16;

    // Source: Menu.kt DropdownMenuGroupVerticalPadding (MenuDefaults.DropdownMenuGroupContentPadding),
    // SegmentedMenuTokens.SegmentedGap (MenuDefaults.GroupSpacing),
    // SegmentedMenuTokens.Item, DropdownMenuSelectableItemPadding (4 dp at each side, and 2 dp above and below an item
    // with supporting text), MenuDefaults.DropdownMenuSelectableItemContentPadding (12 dp), the 8 dp spacing of
    // MenuDefaults.DropdownMenuItemHorizontalArrangement, and SegmentedMenuTokens.ItemLeadingIconSize / ItemTrailingIconSize.
    private const float GroupVerticalPadding = 2;
    private const float GroupSpacing = 2;
    private const float ExpressiveItemHeight = 44;
    private const float ExpressiveItemMargin = 4;
    private const float ExpressiveSupportingMargin = 2;
    private const float ExpressiveContentPadding = 12;
    private const float ExpressiveSpacing = 8;
    private const float ExpressiveIconBox = 20;

    // Source: InteractiveComponentSize.kt, minimumInteractiveComponentSize: the clickable Surface of an expressive item
    // is laid out in at least 48 dp and centred in it.
    private const float MinimumInteractiveSize = 48;

    // The menu whose entries are being built: the core builds a menu's items and then asks for its surface, which takes
    // no entry to tell it which menu it is for.
    private MaterialMenuItemContent? _building;

    /// <summary>
    /// Classic menus and exposed dropdowns use Menu.kt's DropdownMenuContent, with DropdownMenuVerticalPadding
    /// above and below the items. An expressive menu is a DropdownMenuPopup, which draws nothing of its own around its
    /// groups.
    /// </summary>
    /// <param name="scroll">The scroll view around the entries.</param>
    /// <param name="entries">The column of entries.</param>
    public override Node Surface(ScrollViewNode scroll, ColumnLayout entries)
    {
        ArgumentNullException.ThrowIfNull(scroll);
        ArgumentNullException.ThrowIfNull(entries);
        bool grouped = Grouped(out MaterialMenuKind kind);
        _building = null;
        if (grouped)
            return Stack(scroll).AlignItems(Align.Stretch);
        entries.Padding(0, ClassicVerticalPadding, 0, ClassicVerticalPadding);
        return Stack(scroll).Style(MaterialMenuStyles.Container(kind));
    }

    /// <summary>
    /// A group of an expressive menu's entries: a DropdownMenuGroup shaped by <c>MenuDefaults.groupShape(index, count)</c>
    /// and padded by DropdownMenuGroupContentPadding, as GroupedMenuSample builds one per group. Classic menus and exposed
    /// dropdowns keep one surface.
    /// </summary>
    /// <param name="entries">The group's column of entries.</param>
    /// <param name="index">Which group, from 0 at the top.</param>
    /// <param name="count">How many groups the menu has.</param>
    public override Node Group(ColumnLayout entries, int index, int count)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (!Grouped(out MaterialMenuKind kind))
            return entries;
        entries.Padding(0, GroupVerticalPadding, 0, GroupVerticalPadding);
        return new MaterialMenuGroupSurface(entries, kind, index, count);
    }

    // Source: ExposedDropdownMenu.kt, ExposedDropdownMenu uses DropdownMenuContent even when its selectable items use a
    // group's colours and standaloneGroupShape (ExposedDropdownMenuSample).
    private bool Grouped(out MaterialMenuKind kind)
    {
        kind = _building?.Kind ?? MaterialMenuKind.Classic;
        return kind != MaterialMenuKind.Classic && _building?.ExposedDropdown != true;
    }

    /// <summary>
    /// Between the groups of an expressive menu, MenuDefaults.GroupSpacing; in a classic menu or an exposed dropdown,
    /// Divider.kt's HorizontalDivider, DividerDefaults.Thickness (1 dp) in DividerDefaults.color, across the menu.
    /// </summary>
    public override Node Separator()
    {
        if (Grouped(out _))
            return Stack().Height(GroupSpacing);
        return Stack(Stack().Height(1).Style(MaterialMenuStyles.Separator)).AlignItems(Align.Stretch);
    }

    /// <summary>
    /// A header: MenuDefaults.DropdownMenuGroupLabel, labelLarge in a box at least DropdownMenuGroupDefaultMinHeight
    /// (32 dp) high with DropdownMenuGroupLabelHorizontalPadding (12 dp before, 4 dp after), in the menu's content colour.
    /// </summary>
    /// <remarks>Ours: a classic menu has no label of its own in Menu.kt, so its headers take the group's.</remarks>
    /// <param name="entry">The header entry.</param>
    public override Node Header(MenuEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return Row(Content(entry, MaterialTypography.LabelLarge, wrap: false)).AlignItems(Align.Center).Padding(12, 0, 4, 0).MinHeight(32)
            .MinWidth(ItemMinWidth).MaxWidth(ItemMaxWidth);
    }

    /// <summary>
    /// How far a submenu is moved from its item's top, so that its first item is level with the item.
    /// </summary>
    // Ours: the classic container's DropdownMenuVerticalPadding, which is what separates a menu's top from its first item.
    public override Point SubMenuOffset => new(0, -ClassicVerticalPadding);

    /// <summary>
    /// A menu item: Menu.kt's DropdownMenuItemContent, in its classic form or, for an entry of an expressive menu, in the
    /// form its shape, selection and supporting text take.
    /// </summary>
    /// <param name="entry">The entry to lay out.</param>
    /// <param name="checkColumn">Whether some entry of the menu is checkable.</param>
    /// <param name="iconColumn">
    /// Whether some entry of the menu has an icon. Unused: Menu.kt gives an item without a leading icon no box for one.
    /// </param>
    public override MenuFlyoutItemNodes Item(MenuEntry entry, bool checkColumn, bool iconColumn)
    {
        ArgumentNullException.ThrowIfNull(entry);
        MaterialMenuItemContent? content = MaterialMenuItemText.TryGet(entry);
        MaterialMenuKind kind = content?.Kind ?? MaterialMenuKind.Classic;
        _building = content;
        return kind is MaterialMenuKind.Standard or MaterialMenuKind.Vibrant
            ? ExpressiveItem(entry, content!, kind == MaterialMenuKind.Vibrant)
            : ClassicItem(entry, content, checkColumn, content?.ExposedDropdown == true);
    }

    private static MenuFlyoutItemNodes ClassicItem(MenuEntry entry, MaterialMenuItemContent? content, bool checkColumn,
        bool exposed)
    {
        // Source: Menu.kt DropdownMenuItemContent: the leading icon in a box at least ListTokens.ItemLeadingIconSize wide.
        var leading = new RowLayout();
        bool hasLeading = false;
        if (checkColumn && !exposed)
        {
            // Ours: Menu.kt's classic item has no checked state, so a checkable entry's mark takes a leading icon's box,
            // and every item of a menu with a checkable entry keeps that box so the labels line up. An exposed dropdown
            // in the classic treatment shows the choice in its field alone.
            leading.Add(Stack(ClassicMark(entry)).Width(ClassicIconBox).Height(ClassicIconBox));
            hasLeading = true;
        }

        if (entry.IconContent is { } icon)
        {
            leading.Add(Icon(icon).Width(ClassicIconBox).Height(ClassicIconBox));
            hasLeading = true;
        }

        // Ours: the gap between a mark and an icon, DropdownMenuItemHorizontalPadding as between the icon and the text.
        leading.Gap(ItemHorizontalPadding).AlignItems(Align.Center).MinWidth(ClassicIconBox)
            .Style(MaterialMenuStyles.ClassicIcon);

        // Source: Menu.kt DropdownMenuItemTrailingLabel: a shortcut is text in the trailing slot, in labelLarge. The
        // arrow of a submenu item is its trailing icon, as MenuWithCascadingMenusSample places it.
        string? trailingText = content?.Trailing ?? entry.Accelerator;
        bool hasTrailing = trailingText is not null || entry is MenuFlyoutSubItemEntry;
        var trailing = new RowLayout();
        if (trailingText is not null)
            trailing.Add(Text(trailingText).TextStyle(MaterialTypography.LabelLarge));
        if (entry is MenuFlyoutSubItemEntry)
            trailing.Add(Icon(Glyphs.ChevronEnd).Width(ClassicIconBox).Height(ClassicIconBox));
        // Source: the trailing icon in a box at least ListTokens.ItemTrailingIconSize wide.
        trailing.Gap(ItemHorizontalPadding).AlignItems(Align.Center).MinWidth(ClassicIconBox)
            .Style(MaterialMenuStyles.ClassicIcon);

        Node item = ClassicRow(hasLeading ? leading : null, Label(entry, content?.Supporting),
            hasTrailing ? trailing : null, exposed, open: OpenState(entry));
        return new MenuFlyoutItemNodes(item, item);
    }

    internal static Node EditableOption(TextNode label, Func<bool> highlighted)
    {
        // Source: ExposedDropdownMenuSamples.kt, EditableExposedDropdownMenuSample uses bodyLarge for a match.
        label.TextStyle(MaterialTypography.BodyLarge).Wrap();
        return ClassicRow(null, label, null, exposed: true, highlighted);
    }

    private static Func<bool>? OpenState(MenuEntry entry) =>
        entry is MenuFlyoutSubItemEntry submenu ? () => submenu.IsOpen : null;

    private static Node ClassicRow(Node? leading, Node label, Node? trailing, bool exposed, Func<bool>? highlighted = null,
        Func<bool>? open = null)
    {
        // Source: Menu.kt DropdownMenuItemContent: the text takes the rest of the row, DropdownMenuItemHorizontalPadding
        // from a leading icon and from a trailing one; sizeIn(minWidth, maxWidth, minHeight) are the widths a menu takes
        // from its items. An exposed dropdown's menu takes its anchor's width instead (exposedDropdownSize), which the
        // items fill, and ExposedDropdownMenuDefaults.ItemContentPadding.
        var row = new MaterialMenuItemRow(leading, label, trailing,
            horizontalPadding: exposed ? ExposedItemHorizontalPadding : ItemHorizontalPadding, verticalPadding: 0,
            leadingGap: ItemHorizontalPadding, trailingGap: ItemHorizontalPadding,
            minWidth: ItemMinWidth, maxWidth: ItemMaxWidth, minHeight: ClassicItemHeight);
        row.Style(MaterialMenuStyles.ClassicRow);

        // Source: Menu.kt DropdownMenuItemContent, clickable(indication = ripple(true)): a bounded ripple in the menu's
        // content colour over the item's rectangle, with the hover and focus state layers the ripple draws.
        var ripple = new MaterialRipple(MaterialColors.OnSurface, MaterialCorners.None);
        Node item = ripple.Wrap(row);
        if (highlighted is not null)
            ripple.FollowActiveDescendant(highlighted);
        if (open is not null)
            ripple.FollowOpen(open);
        return item;
    }

    private static MenuFlyoutItemNodes ExpressiveItem(MenuEntry entry, MaterialMenuItemContent content, bool vibrant)
    {
        Func<bool>? selected = entry switch
        {
            ToggleMenuFlyoutItemEntry toggle => toggle.IsChecked,
            RadioMenuFlyoutItemEntry radio => radio.IsSelected,
            _ => null,
        };
        bool checkable = selected is not null;
        MaterialMenuItemPosition position = content.Count <= 1 ? MaterialMenuItemPosition.Middle
            : content.Index == 0 ? MaterialMenuItemPosition.Leading
            : content.Index == content.Count - 1 ? MaterialMenuItemPosition.Trailing
            : MaterialMenuItemPosition.Middle;

        Node? leading = ExpressiveLeading(entry, selected);
        if (leading is not null)
            Colored(leading, vibrant, selected, icon: true);

        Node? trailing = null;
        string? trailingText = content.Trailing ?? entry.Accelerator;
        if (trailingText is not null || entry is MenuFlyoutSubItemEntry)
        {
            var parts = new RowLayout();
            if (trailingText is not null)
                parts.Add(Text(trailingText).TextStyle(MaterialTypography.LabelLarge));
            if (entry is MenuFlyoutSubItemEntry)
                parts.Add(Icon(Glyphs.ChevronEnd).Width(ExpressiveIconBox).Height(ExpressiveIconBox));
            trailing = Colored(parts.Gap(ExpressiveSpacing).AlignItems(Align.Center).Justify(Justify.Center)
                .MinWidth(ExpressiveIconBox), vibrant, selected, icon: true);
        }

        // Source: Menu.kt DropdownMenuItemContent: Row(sizeIn(minWidth, maxWidth, SegmentedMenuTokens.Item)
        // .padding(contentPadding)) arranged by MenuArrangement, the leading box first, the text 8 dp after it and the
        // trailing box at the end.
        // Source: ExposedDropdownMenuSamples.kt, ExposedDropdownMenuSample passes bodyLarge and
        // ExposedDropdownMenuDefaults.ItemContentPadding to SelectableDropdownMenuItem.
        bool exposed = content.ExposedDropdown;
        Node label = exposed ? Content(entry, MaterialTypography.BodyLarge, wrap: true) : Label(entry, content.Supporting);
        var row = new MaterialMenuItemRow(leading, Colored(label, vibrant, selected, icon: false),
            trailing, horizontalPadding: exposed ? ExposedItemHorizontalPadding : ExpressiveContentPadding,
            verticalPadding: exposed ? 0 : ExpressiveContentPadding,
            leadingGap: ExpressiveSpacing, trailingGap: ExpressiveSpacing,
            minWidth: ItemMinWidth, maxWidth: ItemMaxWidth, minHeight: ExpressiveItemHeight);
        row.Style(MaterialMenuStyles.ExpressiveContent(vibrant));

        // The container is a node of its own, so that a disabled item's content fades and its container does not.
        Node surface = Stack(row).AlignItems(Align.Stretch);
        if (selected is null)
            surface.Style(MaterialMenuStyles.ExpressiveItem(vibrant, position, checkable: false, selected: false));
        else
            surface.Style(() => MaterialMenuStyles.ExpressiveItem(vibrant, position, checkable: true, selected()));

        // Source: Surface.kt's clickable and selectable Surface: ripple() in the surface's content colour, which is the
        // item's text colour for each of the item colour sets.
        var ripple = new MaterialRipple(MaterialMenuStyles.ExpressiveText(vibrant, selected: false), MaterialCorners.ExtraSmall)
        {
            ContentColorSource = selected is null
                ? null
                : () => MaterialMenuStyles.ExpressiveText(vibrant, selected()),
            // The indication takes the shape the container settles at; it does not follow the container's morph.
            Shape = () => MaterialMenuStyles.ItemRadii(position, selected?.Invoke() == true),
        };
        Node item = ripple.Wrap(surface);
        if (OpenState(entry) is { } open)
            ripple.FollowOpen(open);

        // Source: Menu.kt DropdownMenuItemContent: the item's Surface inside DropdownMenuSelectableItemPadding, or
        // DropdownMenuSelectableItemWithSupportTexPadding when it has supporting text.
        Node touch = Column(item).Justify(Justify.Center).AlignItems(Align.Stretch).MinHeight(MinimumInteractiveSize);
        float vertical = content.Supporting is null ? 0 : ExpressiveSupportingMargin;
        Node outer = Stack(touch).AlignItems(Align.Stretch)
            .Padding(ExpressiveItemMargin, vertical, ExpressiveItemMargin, vertical);
        return new MenuFlyoutItemNodes(item, outer);
    }

    /// <summary>
    /// The leading icon of an expressive item, in a box at least SegmentedMenuTokens.ItemLeadingIconSize wide: the entry's
    /// icon, and for a checkable entry the check mark while it is checked.
    /// </summary>
    /// <remarks>
    /// Ours: Menu.kt takes the checked icon from its caller (<c>checkedLeadingIcon</c>); a core entry has none, so the
    /// check mark is it. When there is no other icon, the mark expands and fades inside its leading box.
    /// </remarks>
    private static Node? ExpressiveLeading(MenuEntry entry, Func<bool>? selected)
    {
        if (selected is null)
        {
            return entry.IconContent is { } only
                ? Stack(Icon(only).Width(ExpressiveIconBox).Height(ExpressiveIconBox)).MinWidth(ExpressiveIconBox)
                : null;
        }

        IconNode check = Icon(Glyphs.Checkmark).Width(ExpressiveIconBox).Height(ExpressiveIconBox);
        if (entry.IconContent is not { } icon)
            return new MaterialMenuCheck(check, selected, ExpressiveIconBox);

        Node own = Icon(icon).Width(ExpressiveIconBox).Height(ExpressiveIconBox);
        check.Opacity(() => selected() ? 1 : 0);
        own.Opacity(() => selected() ? 0 : 1);
        return Stack(own, check).MinWidth(ExpressiveIconBox);
    }

    private static Node Colored(Node part, bool vibrant, Func<bool>? selected, bool icon)
    {
        if (selected is null)
            return part.Foreground(Color(vibrant, selected: false, icon));
        return part.Foreground(() => Color(vibrant, selected(), icon));
    }

    private static ColorToken Color(bool vibrant, bool selected, bool icon) => icon
        ? MaterialMenuStyles.ExpressiveIcon(vibrant, selected)
        : MaterialMenuStyles.ExpressiveText(vibrant, selected);

    /// <summary>The mark of a checkable entry of a classic menu, shown while the entry is checked.</summary>
    private static Node ClassicMark(MenuEntry entry) => entry switch
    {
        ToggleMenuFlyoutItemEntry toggle => Icon(Glyphs.Checkmark).Width(ClassicIconBox).Height(ClassicIconBox)
            .Opacity(() => toggle.IsChecked() ? 1 : 0),
        RadioMenuFlyoutItemEntry radio => Icon(Glyphs.Dot).Width(ClassicIconBox).Height(ClassicIconBox)
            .Opacity(() => radio.IsSelected() ? 1 : 0),
        _ => Spacer(),
    };

    /// <summary>
    /// The label, and under it the supporting line when the item has one: Menu.kt's ProvideTextStyle(labelLarge) around
    /// an item's text and its <c>LabelWithSupportingText</c>, which draws the line in bodyMedium and in the label's colour.
    /// </summary>
    private static Node Label(MenuEntry entry, string? supporting)
    {
        Node label = Content(entry, MaterialTypography.LabelLarge, wrap: true);
        if (supporting is null)
            return label;
        TextNode line = Text(supporting).TextStyle(MaterialTypography.BodyMedium);
        line.Wrap();
        // Not stretched: a column that stretches fills the width it may take, and the row is as wide as its content.
        return Column(label, line).AlignItems(Align.Start);
    }

    /// <summary>An entry's text in a type style, or its other content, whose texts inherit the style.</summary>
    private static Node Content(MenuEntry entry, TextStyleToken style, bool wrap)
    {
        if (!entry.TextContent.IsText)
            return Stack(entry.TextContent.ToNode()).TextStyle(style);
        return entry.TextContent.ToNode(text =>
        {
            text.TextStyle(style);
            if (wrap)
                text.Wrap();
        });
    }
}
