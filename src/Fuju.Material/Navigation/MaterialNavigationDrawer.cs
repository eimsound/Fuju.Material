using Fuju.Accessibility;
using Fuju.Graphics;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Creates permanent, dismissible and modal Material 3 navigation drawers.</summary>
public static class MaterialNavigationDrawer
{
    // The reference's measurements for this control: fixed values, so they sit here rather than in the styles,
    // which draw with them. Each names the token it comes from.
    /// <summary>Modal and permanent drawer preferred width, bounded by available width.</summary>
    public const float ContainerWidth = 360;
    /// <summary>Destination active indicator width, bounded by the drawer width.</summary>
    public const float IndicatorWidth = 336;
    /// <summary>Destination active indicator height.</summary>
    public const float IndicatorHeight = 56;
    /// <summary>Drawer destination icon size.</summary>
    public const float IconSize = 24;

    /// <summary>Creates a permanent drawer and its content in a responsive horizontal layout.</summary>
    internal static Node CreatePermanent(Func<int> selectedIndex, Action<int> onSelected, MaterialNavigationEntry[] entries,
        Node content, Node? header = null, string accessibleName = "Primary navigation")
    {
        ArgumentNullException.ThrowIfNull(content);
        Node sheet = Reactive.Untracked(() => Sheet(selectedIndex, onSelected, entries, header, false, accessibleName));
        return Row(sheet, content.Grow()).AlignItems(Align.Stretch);
    }

    /// <summary>Creates a host that shows the page and opens a modal drawer overlay when <paramref name="isOpen"/> becomes true.</summary>
    /// <remarks>The window's modal overlay owns pointer and keyboard input while open, moves focus into the drawer, and restores the previous focus when dismissed.</remarks>
    internal static MaterialModalNavigationDrawerNode CreateModal(Func<bool> isOpen, Action<bool> onOpenChanged,
        Func<int> selectedIndex, Action<int> onSelected, MaterialNavigationEntry[] entries, Node content,
        Node? header = null, string accessibleName = "Primary navigation") =>
        new(isOpen, onOpenChanged, selectedIndex, onSelected, entries, content, header, accessibleName);

    /// <summary>Creates a non-modal drawer that shares the page viewport and pushes its content as it opens.</summary>
    internal static MaterialDismissibleNavigationDrawerNode CreateDismissible(Func<bool> isOpen, Action<bool> onOpenChanged,
        Func<int> selectedIndex, Action<int> onSelected, MaterialNavigationEntry[] entries, Node content,
        Node? header = null, string accessibleName = "Primary navigation") =>
        new(isOpen, onOpenChanged, selectedIndex, onSelected, entries, content, header, accessibleName);

    internal static Node Sheet(Func<int> selected, Action<int> select, MaterialNavigationEntry[] entries,
        Node? header, bool modal, string name, List<Node>? destinations = null)
    {
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(select);
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        RadioGroup group = RadioGroup.Vertical();
        ColumnLayout body = Column().AlignItems(Align.Stretch).Padding(new Insets(12, 0));
        if (header is not null)
        {
            body.Add(header.Padding(new Insets(16, 12)));
        }
        for (int i = 0; i < entries.Length; i++)
        {
            MaterialNavigationEntry entry = entries[i] ?? throw new ArgumentException("Destinations cannot be null.", nameof(entries));
            int index = i;
            Node icon = entry.Icon is { } path
                ? Icon(path).Width(MaterialNavigationDrawer.IconSize).Height(MaterialNavigationDrawer.IconSize)
                : Stack().Width(MaterialNavigationDrawer.IconSize).Height(MaterialNavigationDrawer.IconSize);
            // NavigationDrawer.kt: the item is the indicator — a full-width pill at least 56 tall, 16 from the icon and
            // 24 after the label — rather than a fixed-width pill beside the label.
            Node row = MaterialNavigationItem.Destination(
                Row(icon, Text(entry.Label).TextStyle(MaterialTypography.LabelLarge).Grow())
                    .AlignItems(Align.Center).Gap(12).Padding(new Insets(16, 0, 24, 0))
                    .MinHeight(MaterialNavigationDrawer.IndicatorHeight)
                    // Tracked, so the row's icon and label follow the selection rather than the frame it was built in.
                    .Foreground(() => selected() == index
                        ? MaterialNavigationDrawerStyles.ActiveContent
                        : MaterialNavigationDrawerStyles.InactiveContent),
                new MaterialNavigationItemLook
                {
                    Item = () => MaterialNavigationDrawerStyles.Item(selected() == index),
                    Disabled = MaterialNavigationDrawerStyles.Disabled,
                },
                () => selected() == index, () => select(index), () => entry.IsEnabled, entry.Label);
            Node member = group.Add(row, () => selected() == index, () => select(index), isEnabled: () => entry.IsEnabled);
            member.TestId($"navigation-drawer-entry-{index}");
            destinations?.Add(member);
            body.Add(member);
        }
        ScrollViewNode scroll = ScrollView(body, ScrollAxes.Vertical).ScrollBars(false);
        scroll.Focusable(false);
        return Column(scroll).AlignItems(Align.Stretch).Width(MaterialNavigationDrawer.ContainerWidth)
            .Style(modal ? MaterialNavigationDrawerStyles.ModalContainerElevation : MaterialNavigationDrawerStyles.Container)
            .Background(modal ? MaterialNavigationDrawerStyles.ModalContainer : MaterialNavigationDrawerStyles.PermanentContainer)

            .Role(SemanticRole.Navigation).Semantics(s => s.Name(name));
    }
}
