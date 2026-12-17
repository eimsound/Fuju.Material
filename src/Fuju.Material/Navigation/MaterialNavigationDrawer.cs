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
    /// <summary>The drawer's preferred and maximum width, NavigationDrawerTokens.ContainerWidth, bounded by the available width.</summary>
    public const float ContainerWidth = 360;
    /// <summary>NavigationDrawerTokens.ActiveIndicatorWidth: what a destination spans in a full-width drawer, 12 from each edge.</summary>
    public const float IndicatorWidth = 336;
    /// <summary>A destination's minimum height, NavigationDrawerTokens.ActiveIndicatorHeight.</summary>
    public const float IndicatorHeight = 56;
    /// <summary>Drawer destination icon size, NavigationDrawerTokens.IconSize.</summary>
    public const float IconSize = 24;

    /// <summary>Creates a permanent drawer and its content in a responsive horizontal layout.</summary>
    internal static Node CreatePermanent(Func<int> selectedIndex, Action<int> onSelected, MaterialNavigationEntry[] entries,
        Node content, Node? header = null, string? accessibleName = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        Node sheet = Reactive.Untracked(() => Sheet(selectedIndex, onSelected, entries, header, false, accessibleName));
        return Row(sheet, content.Grow()).AlignItems(Align.Stretch);
    }

    /// <summary>Creates a host that shows the page and opens a modal drawer overlay when <paramref name="isOpen"/> becomes true.</summary>
    /// <remarks>The window's modal overlay owns pointer and keyboard input while open, moves focus into the drawer, and restores the previous focus when dismissed.</remarks>
    internal static MaterialModalNavigationDrawerNode CreateModal(Func<bool> isOpen, Action<bool> onOpenChanged,
        Func<int> selectedIndex, Action<int> onSelected, MaterialNavigationEntry[] entries, Node content,
        Node? header = null, string? accessibleName = null, bool gesturesEnabled = true) =>
        new(isOpen, onOpenChanged, selectedIndex, onSelected, entries, content, header, accessibleName, gesturesEnabled);

    /// <summary>Creates a non-modal drawer that shares the page viewport and pushes its content as it opens.</summary>
    internal static MaterialDismissibleNavigationDrawerNode CreateDismissible(Func<bool> isOpen, Action<bool> onOpenChanged,
        Func<int> selectedIndex, Action<int> onSelected, MaterialNavigationEntry[] entries, Node content,
        Node? header = null, string? accessibleName = null, bool gesturesEnabled = true) =>
        new(isOpen, onOpenChanged, selectedIndex, onSelected, entries, content, header, accessibleName, gesturesEnabled);

    // Source: DragGestureDetector.kt, detectHorizontalDragGestures, and AnchoredDraggable.kt,
    // newOffsetForDelta. The first event includes motion past slop. Discard overshoot at either
    // anchor so a drag reversing direction starts moving the drawer at once.
    internal static float DragProgress(float progress, DragEventArgs e, float width, bool rtl)
    {
        float delta = e.Delta.X;
        if (e.Phase == DragPhase.Started)
            delta -= Math.Clamp(delta, -MaterialNavigationDrawerStyles.DragSlop, MaterialNavigationDrawerStyles.DragSlop);
        return Math.Clamp(Math.Clamp(progress, 0, 1) + (rtl ? -delta : delta) / Math.Max(1, width), 0, 1);
    }

    // Source: NavigationDrawer.kt, DrawerState, DrawerVelocityThreshold and DrawerPositionalThreshold.
    internal static bool SettlesOpen(float progress, float velocity, bool rtl) =>
        MathF.Abs(velocity) >= 400 ? (rtl ? velocity < 0 : velocity > 0)
            : progress >= MaterialNavigationDrawerStyles.PositionalThreshold;

    internal static Node Sheet(Func<int> selected, Action<int> select, MaterialNavigationEntry[] entries,
        Node? header, bool modal, string? name, List<Node>? destinations = null)
    {
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(select);
        ArgumentNullException.ThrowIfNull(entries);
        if (name is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var group = new MaterialNavigationGroup(horizontal: false);
        // Source: NavigationDrawer.kt, NavigationDrawerItemDefaults.ItemPadding: 12 either side of a destination.
        ColumnLayout body = Column().AlignItems(Align.Stretch).Padding(new Insets(12, 0));
        if (header is not null)
        {
            // Ours: the reference's sheet is a bare column; a header is inset to the destinations' own content start.
            body.Add(header.Padding(new Insets(16, 12)));
        }
        for (int i = 0; i < entries.Length; i++)
        {
            MaterialNavigationEntry entry = entries[i] ?? throw new ArgumentException("Destinations cannot be null.", nameof(entries));
            int index = i;
            Node member = group.Add(Destination(entry, () => selected() == index, () => select(index)),
                () => selected() == index, () => entry.IsEnabled);
            member.TestId($"navigation-drawer-entry-{index}");
            destinations?.Add(member);
            body.Add(member);
        }
        ScrollViewNode scroll = ScrollView(body, ScrollAxes.Vertical).ScrollBars(false);
        scroll.Focusable(false);
        // Ours: give the scroller the drawer's bounded height. A fixed column child can measure
        // as tall as every destination together and never get a scroll range.
        // Ours: a long list of destinations gets a passive position cue while it scrolls.
        Node sheet = Stack(scroll, MaterialUI.NonInteractiveScrollbar(scroll, crossAxisTrackInset: 4))
            .AlignItems(Align.Stretch).Width(MaterialNavigationDrawer.ContainerWidth)
            .Background(modal ? MaterialNavigationDrawerStyles.ModalContainer : MaterialNavigationDrawerStyles.PermanentContainer)
            .Foreground(MaterialNavigationDrawerStyles.Content)
            .Role(SemanticRole.Navigation).DefaultName(() => name ?? MaterialText.PrimaryNavigation);
        // Source: NavigationDrawer.kt: only ModalDrawerSheet takes DrawerDefaults.shape; PermanentDrawerSheet and
        // DismissibleDrawerSheet are RectangleShape.
        return modal ? sheet.Style(MaterialNavigationDrawerStyles.Container) : sheet;
    }

    /// <summary>One destination, as NavigationDrawerItem lays it out.</summary>
    private static Node Destination(MaterialNavigationEntry entry, Func<bool> selected, Action select)
    {
        ColorToken ContentColor() => selected()
            ? MaterialNavigationDrawerStyles.ActiveContent
            : MaterialNavigationDrawerStyles.InactiveContent;
        // Source: NavigationDrawer.kt, NavigationDrawerItem: Row(padding(start = 16, end = 24)) of the icon, a 12 spacer,
        // the label taking the rest, then a 12 spacer and the badge; an item without an icon has no spacer either.
        RowLayout row = Row().AlignItems(Align.Center).Gap(12).Padding(new Insets(16, 0, 24, 0))
            .MinHeight(MaterialNavigationDrawer.IndicatorHeight);
        if (entry.Icon is { } path)
        {
            Node icon = Icon(path).Width(MaterialNavigationDrawer.IconSize).Height(MaterialNavigationDrawer.IconSize)
                .Foreground(ContentColor);
            // Ours: the badge slot holds text; the dot, which has none, is worn on the icon as on a bar destination.
            row.Add(entry.Badge is { IsDot: true } dot ? MaterialNavigationBadge.Attach(icon, dot) : icon);
        }
        row.Add(Text(entry.Label).TextStyle(MaterialTypography.LabelLarge).Foreground(ContentColor).Grow());
        if (entry.Badge is { IsDot: false } badge)
        {
            // Source: NavigationDrawerItemDefaults.colors: the badge takes the label's colour. Ours: its text style,
            // the label's own, since the slot is the caller's composable in the reference.
            row.Add(Text(badge.Text).TextStyle(MaterialTypography.LabelLarge).Foreground(ContentColor).MaxLines(1));
        }
        if (!entry.IsEnabled)
            row.Opacity(MaterialNavigationDrawerStyles.DisabledContentOpacity);

        // Source: NavigationDrawer.kt, NavigationDrawerItem is a selectable Surface: its container is drawn first and
        // its ripple, in the Surface's content colour, over it. That colour is contentColorFor(SecondaryContainer) once
        // selected and the sheet's own for the transparent unselected container.
        var ripple = new MaterialRipple(MaterialNavigationDrawerStyles.Content, MaterialCorners.Full)
        {
            ContentColorSource = () => selected()
                ? MaterialNavigationDrawerStyles.ActiveContent
                : MaterialNavigationDrawerStyles.Content,
        };
        return MaterialNavigationItem.Destination(ripple.Wrap(row),
            new MaterialNavigationItemLook { Item = () => MaterialNavigationDrawerStyles.Item(selected()) },
            selected, select, () => entry.IsEnabled, entry.Label);
    }
}
