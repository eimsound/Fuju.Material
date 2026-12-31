using Fuju.Controls;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.Material.MaterialStyle;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// The rows of the core's <c>ListView</c> and <c>TreeView</c> as Material's selectable list items: ListItem.kt's shapes,
/// state layers, ripple and colours, with a Material checkbox where the list shows check boxes.
/// </summary>
/// <remarks>
/// <para>
/// The colours at rest are the core's tokens (<see cref="ListViewStyles"/> and <see cref="TreeViewStyles"/>), which
/// <see cref="MaterialDesign"/> points at Material's roles, so that a theme may change either.
/// </para>
/// <para>
/// A row is as high as its list makes it: <c>.ItemHeight(MaterialListTokens.OneLineHeight)</c> gives Material's one-line
/// item, and <c>.ItemHeight(float.NaN)</c> rows as high as what they hold.
/// </para>
/// </remarks>
public class MaterialListPresenter : ListPresenter
{
    private static Style? s_item, s_itemSelected, s_treeItem, s_treeItemSelected, s_groupHeader;

    /// <summary>A Material list item reaches the list's edges: no margin.</summary>
    /// <param name="orientation">The axis the items flow along.</param>
    public override Edges ItemMargin(Orientation orientation) => default; // Source: ListItem.kt, a list item fills its width.

    /// <summary>No bar at a selected row: its container shows the selection.</summary>
    public override bool ShowsSelectionIndicator => false; // Source: ListTokens.ItemSelectedContainerColor.

    /// <inheritdoc/>
    public override Style ItemStyle(ListItemContext item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.IsSelected
            ? s_itemSelected ??= RowStyle(ListViewStyles.ItemBackgroundSelected, ListViewStyles.ItemForegroundSelected)
            : s_item ??= RowStyle(ListViewStyles.ItemBackground, ListViewStyles.ItemForeground);
    }

    /// <inheritdoc/>
    public override Style TreeItemStyle(TreeItemContext item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.IsSelected
            ? s_treeItemSelected ??= RowStyle(TreeViewStyles.ItemBackgroundSelected, TreeViewStyles.ItemForegroundSelected)
            : s_treeItem ??= RowStyle(TreeViewStyles.ItemBackground, TreeViewStyles.ItemForeground);
    }

    /// <inheritdoc/>
    public override Node Item(ListItemContext item, Node content)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(content);
        return RowOf(item, content, CheckBoxSlot(item), MaterialListTokens.HorizontalPadding, ListViewStyles.ItemForegroundSelected.Rest,
            ListViewStyles.ItemForeground.Rest, () => ItemStyle(item));
    }

    /// <inheritdoc/>
    public override Node TreeItem(TreeItemContext item, Node content)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(content);
        // Ours: Compose has no tree. A level is indented as the core indents it, and the chevron stands where a list
        // item's leading icon does.
        Node leading = Row(Spacer().Width(item.Depth * TreeViewNode.Indentation), CheckBoxSlot(item), ExpandButton(item))
            .AlignItems(Align.Center);
        return RowOf(item, content, leading, startPadding: 4, TreeViewStyles.ItemForegroundSelected.Rest,
            TreeViewStyles.ItemForeground.Rest, () => TreeItemStyle(item));
    }

    /// <summary>
    /// A Material checkbox's box, without a state layer of its own, since the whole row is clicked. It is indeterminate
    /// for a tree's item of which only some of the items under it are selected.
    /// </summary>
    /// <param name="item">The row.</param>
    public override Node CheckBox(ListItemContext item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new MaterialCheckboxIndicator(() => item.IsPartiallySelected ? null : item.IsSelected, static () => false).AccessibilityHidden();
    }

    /// <summary>A group's header, as <see cref="MaterialUI.ListHeading"/> is.</summary>
    /// <param name="content">What the application made of the item that is the header.</param>
    public override Node GroupHeader(Node content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return Stack(content).AlignItems(Align.Start).Style(s_groupHeader ??= Freeze(new Style()
            .TextStyle(MaterialTypography.TitleSmall)
            .Foreground(MaterialListTokens.Supporting)
            .Padding(new Insets(MaterialListTokens.HorizontalPadding, 16, MaterialListTokens.HorizontalPadding, 8))));
    }

    private Node CheckBoxSlot(ListItemContext item) => Stack(CheckBox(item)).Visible(() => item.ShowsCheckBox);

    private static Node RowOf(ListItemContext item, Node content, Node leading, float startPadding, ColorToken selectedContent,
        ColorToken ownContent, Func<Style> style)
    {
        // Source: ListItem.kt InteractiveListItem: the content in ListTokens.ItemLabelTextFont, and
        // `ripple(focusRingShape = shape)` in the content colour on the item's shape.
        var layout = new MaterialListItemLayout(leading, null, null, Stack(content).TextStyle(MaterialTypography.BodyLarge), null, null)
        {
            StartPadding = startPadding,
            FitsRow = true,
        };
        var ripple = new MaterialRipple(ownContent)
        {
            ContentColorSource = () => item.IsSelected ? selectedContent : ownContent,
            Shape = () => layout.Corners,
        };
        Node row = ripple.WrapRow(layout, item.Container);
        layout.Follow(item.Container);
        row.Style(() =>
        {
            layout.SetSelected(item.IsSelected);
            return style();
        });
        return row.CornerRadius(() => layout.Corners);
    }

    // The ripple draws the hover, focus and press over the container, so the style has one fill for them all.
    private static Style RowStyle(StateTokens background, StateTokens foreground) => Freeze(new Style()
        .Background(background.Rest)
        .Foreground(foreground.Rest)
        .Transition(StyleProperties.Background | StyleProperties.Foreground, MaterialMotionTokens.EffectsDefault) // Source: ListItem.kt, colorAnimationSpec = DefaultEffects.
        .Disabled(s => s.Background(background.Disabled).Foreground(foreground.Disabled)));
}
