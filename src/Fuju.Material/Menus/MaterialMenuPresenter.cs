using System.Runtime.CompilerServices;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Material-sized rows using the core menu's keyboard, accessibility and item structure.</summary>
public class MaterialMenuPresenter : MenuPresenter
{
    private Style? _supporting;
    private Style? _trailing;

    /// <inheritdoc/>
    protected override Insets ItemPadding => new(12, 0, 12, 0);

    /// <inheritdoc/>
    protected override Insets ItemMargin => default;

    /// <summary>
    /// The height Menu.kt gives a plain item (<c>MenuListItemContainerHeight</c>), 48 dp. Its segmented form is 44 dp and
    /// belongs to the segmented menu, which this package does not draw yet.
    /// </summary>
    protected override float ItemMinHeight => 48;

    /// <summary>
    /// A Material menu item, which may carry a supporting line under its label and text at its end. The core entry holds
    /// a label alone, so an item with either is laid out here; an item without them takes the core's own row.
    /// </summary>
    /// <param name="entry">The entry to lay out.</param>
    /// <param name="checkColumn">Whether some entry of the menu is checkable.</param>
    /// <param name="iconColumn">Whether some entry of the menu has an icon.</param>
    public override MenuFlyoutItemNodes Item(MenuEntry entry, bool checkColumn, bool iconColumn)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (MaterialMenuItemText.TryGet(entry) is not { } content)
            return base.Item(entry, checkColumn, iconColumn);

        // The columns the core's row builds, in the same order — the core's row is not addressable from here, so the two
        // lines are laid out in their place rather than around them.
        var row = new RowLayout();
        if (checkColumn)
            AddCheckMark(row, entry);
        if (iconColumn)
            AddIcon(row, entry);

        AddLabel(row, entry, content.Supporting);
        if (content.Trailing is { } trailing)
            AddTrailing(row, trailing);

        row.AlignItems(Align.Center).Padding(ItemPadding).Style(ItemStyle).MinHeight(ItemMinHeight);
        return new MenuFlyoutItemNodes(row, Stack(row).Padding(ItemMargin).AlignItems(Align.Stretch));
    }

    /// <summary>The style of a supporting line, which sits behind the label's own weight.</summary>
    protected virtual Style SupportingStyle => _supporting ??= TextStyle(faded: true);

    /// <summary>The style of the trailing text, which continues the label rather than fading like a shortcut.</summary>
    protected virtual Style TrailingStyle => _trailing ??= TextStyle(faded: false);

    private void AddCheckMark(RowLayout row, MenuEntry entry)
    {
        Node mark = entry switch
        {
            ToggleMenuFlyoutItemEntry toggle => Icon(Glyphs.Checkmark).Width(12).Height(12).Opacity(() => toggle.IsChecked() ? 1 : 0),
            RadioMenuFlyoutItemEntry radio => Icon(Glyphs.Dot).Width(12).Height(12).Opacity(() => radio.IsSelected() ? 1 : 0),
            _ => Spacer().Width(12).Height(12),
        };
        row.Add(Stack(mark).Padding(end: CheckGap).AlignSelf(Align.Center));
    }

    private void AddIcon(RowLayout row, MenuEntry entry)
    {
        Node icon = entry.Icon is { } path ? Icon(path) : Spacer().Width(16).Height(16);
        row.Add(Stack(icon).Padding(end: IconGap).AlignSelf(Align.Center));
    }

    /// <summary>
    /// The label, and under it the supporting line when the item has one: Menu.kt's <c>LabelWithSupportingText</c> draws
    /// the label with labelLarge and the line with bodyMedium, so both sizes come from the type scale.
    /// </summary>
    private void AddLabel(RowLayout row, MenuEntry entry, string? supporting)
    {
        TextNode label = Text(entry.Text).TextStyle(MaterialTypography.LabelLarge);
        row.Add(supporting is null
            ? Stack(label).AlignSelf(Align.Center).Grow()
            : Column(label, Text(supporting).TextStyle(MaterialTypography.BodyMedium).Style(SupportingStyle))
                .AlignSelf(Align.Center).Grow());
    }

    /// <summary>
    /// Text at the row's logical end, in a box as wide as Menu.kt's trailing content box so a column of items lines up.
    /// The row mirrors in right-to-left layout, and the text with it.
    /// </summary>
    private void AddTrailing(RowLayout row, string trailing)
    {
        TextNode text = Text(trailing).TextStyle(MaterialTypography.LabelLarge).Style(TrailingStyle);
        text.InteractionStateFrom(row);
        row.Add(Stack(text).MinWidth(TrailingMinWidth).Padding(start: TrailingGap).AlignSelf(Align.Center));
    }

    /// <summary>The width Menu.kt keeps for an item's trailing content, from <c>SegmentedMenuTokens.ItemTrailingIconSize</c>.</summary>
    private const float TrailingMinWidth = 20;

    /// <summary>A style that follows the row's state: the label's own colour, or the secondary one a supporting line takes.</summary>
    private static Style TextStyle(bool faded)
    {
        Style style = new Style()
            .Foreground(faded ? ThemeColors.ForegroundSecondary : ThemeColors.Foreground)
            .Hover(static s => s.Foreground(ThemeColors.HoverForeground))
            .Pressed(static s => s.Foreground(ThemeColors.HoverForeground))
            .Disabled(static s => s.Foreground(ThemeColors.ForegroundDisabled))
            .FocusVisible(static s => s.Foreground(ThemeColors.HoverForeground));
        style.Freeze();
        return style;
    }
}

/// <summary>
/// The second line and the trailing text a Material menu item carries. The core entry holds a label, an icon and an
/// accelerator, so the extra lines are kept beside the entry the factory made.
/// </summary>
internal static class MaterialMenuItemText
{
    private static readonly ConditionalWeakTable<MenuEntry, MaterialMenuItemContent> s_content = new();

    internal static void Register(MenuEntry entry, string? supporting, string? trailing)
    {
        if (supporting is null && trailing is null)
            return;
        s_content.Remove(entry);
        s_content.Add(entry, new MaterialMenuItemContent(supporting, trailing));
    }

    internal static MaterialMenuItemContent? TryGet(MenuEntry entry) =>
        s_content.TryGetValue(entry, out MaterialMenuItemContent? content) ? content : null;
}

/// <summary>The lines a menu item carries beyond its label, as its factory was given them.</summary>
internal sealed class MaterialMenuItemContent(string? supporting, string? trailing)
{
    /// <summary>The second line under the label, or <see langword="null"/>.</summary>
    internal string? Supporting { get; } = supporting;

    /// <summary>The text at the item's end, or <see langword="null"/>.</summary>
    internal string? Trailing { get; } = trailing;
}
