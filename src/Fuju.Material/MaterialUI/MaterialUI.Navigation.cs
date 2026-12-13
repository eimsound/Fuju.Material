using System.Globalization;
using Fuju;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;

namespace Fuju.Material;

public static partial class MaterialUI
{
    /// <summary>Creates a scaffold around the app's content; add its bars, button and snackbar to it.</summary>
    /// <param name="content">The content, laid out in the space the bars leave.</param>
    public static MaterialScaffoldNode Scaffold(Node content) => MaterialScaffold.Create(content);

    /// <summary>Creates the standard bar: vertically stacked icon and label, with selected indicator and single selection.</summary>
    public static Node NavigationBar(
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialNavigationEntry[] entries,
        bool alwaysShowLabel = true,
        string accessibleName = "Primary navigation") =>
        MaterialNavigationBar.Create(selectedIndex, onSelected, entries, alwaysShowLabel, accessibleName);

    /// <summary>Creates the short bar with top or start-positioned icons and equal-weight or centered arrangement.</summary>
    public static Node ShortNavigationBar(
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialNavigationEntry[] entries,
        MaterialNavigationIconPosition iconPosition = MaterialNavigationIconPosition.Top,
        MaterialShortNavigationArrangement arrangement = MaterialShortNavigationArrangement.EqualWeight,
        string accessibleName = "Primary navigation") =>
        MaterialNavigationBar.CreateShort(selectedIndex, onSelected, entries, iconPosition, arrangement, accessibleName);

    /// <summary>Mounts an expanded navigation rail as a modal overlay at the logical start edge.</summary>
    public static MaterialModalNavigationRailSession ModalNavigationRail(
        WindowHost host,
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialNavigationRailEntry[] entries,
        float expandedWidth = MaterialNavigationRail.ExpandedWidth,
        string accessibleName = "Primary navigation",
        bool? rightToLeft = null,
        Node? header = null) =>
        MaterialNavigationRail.ShowModal(host, selectedIndex, onSelected, entries, expandedWidth, accessibleName, rightToLeft, header);

    /// <summary>
    /// Builds the reference's wide navigation rail: its container and its children follow
    /// <see cref="MaterialWideNavigationRailState"/>, which the caller drives with <c>Expand</c>, <c>Collapse</c> or
    /// <c>Toggle</c>.
    /// </summary>
    /// <param name="state">The rail's expand and collapse.</param>
    /// <param name="selectedIndex">The selected destination; tracked.</param>
    /// <param name="onSelected">Runs with the index of a destination the reader chose.</param>
    /// <param name="entries">The destinations; a rail that changes form shows no group headings.</param>
    /// <param name="expandedWidth">
    /// The expanded rail's minimum width, from 220 to 360 logical pixels; the rail is as wide as its widest destination
    /// when that is more, up to 360.
    /// </param>
    /// <param name="header">Optional content above the destinations, such as a menu button or a logo.</param>
    /// <param name="footer">Optional content below them.</param>
    /// <param name="accessibleName">The navigation's name.</param>
    /// <param name="containerColor">The rail's container role; <see cref="MaterialColors.Surface"/> by default.</param>
    public static Node WideNavigationRail(
        MaterialWideNavigationRailState state,
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialNavigationRailEntry[] entries,
        float expandedWidth = MaterialNavigationRail.ExpandedWidth,
        Node? header = null,
        Node? footer = null,
        string accessibleName = "Primary navigation",
        ColorToken? containerColor = null) =>
        MaterialNavigationRail.Wide(state, selectedIndex, onSelected, entries, expandedWidth, header, footer, accessibleName, containerColor);

    /// <summary>
    /// Builds the reference's <c>ModalWideNavigationRail</c> as it is by default (<c>hideOnCollapse = false</c>): a
    /// collapsed rail that keeps its place in the layout, and, while <paramref name="state"/> is expanded, a modal
    /// expanded rail over a scrim that grows out of it. <see cref="ModalNavigationRail"/> is the form that hides when
    /// collapsed.
    /// </summary>
    /// <param name="state">The rail's expand and collapse; the scrim and <c>Escape</c> collapse it.</param>
    /// <param name="selectedIndex">The selected destination; tracked.</param>
    /// <param name="onSelected">Runs with the index of a destination the reader chose.</param>
    /// <param name="entries">The destinations; group headings are not shown.</param>
    /// <param name="expandedWidth">The expanded rail's minimum width, from 220 to 360 logical pixels.</param>
    /// <param name="header">
    /// Builds the content above the destinations, such as a menu button; it is called once for the collapsed rail and
    /// once for each modal one, as the reference composes its header in both.
    /// </param>
    /// <param name="accessibleName">The navigation's name.</param>
    public static Node ModalWideNavigationRail(
        MaterialWideNavigationRailState state,
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialNavigationRailEntry[] entries,
        float expandedWidth = MaterialNavigationRail.ExpandedWidth,
        Func<Node>? header = null,
        string accessibleName = "Primary navigation") =>
        MaterialModalWideNavigationRail.Create(state, selectedIndex, onSelected, entries, expandedWidth, header, accessibleName);

    /// <summary>
    /// Builds the reference's baseline <c>NavigationRail</c>: 80 logical pixels wide, each destination a top icon over
    /// its label, under an optional header such as a floating action button or a logo.
    /// </summary>
    /// <param name="selectedIndex">The selected destination; tracked.</param>
    /// <param name="onSelected">Runs with the index of a destination the reader chose.</param>
    /// <param name="entries">The destinations, typically three to seven; group headings are not shown.</param>
    /// <param name="header">Optional content above the destinations.</param>
    /// <param name="accessibleName">The navigation's name.</param>
    public static Node BaselineNavigationRail(
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialNavigationRailEntry[] entries,
        Node? header = null,
        string accessibleName = "Primary navigation") =>
        MaterialBaselineNavigationRail.Create(selectedIndex, onSelected, entries, header, accessibleName);

    /// <summary>Builds a rail whose width follows the supplied expanded state without rebuilding its destinations.</summary>
    public static Node AnimatedNavigationRail(
        Func<bool> expanded,
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialNavigationRailEntry[] entries,
        float expandedWidth = MaterialNavigationRail.ExpandedWidth,
        Node? header = null,
        Node? footer = null,
        string accessibleName = "Primary navigation",
        MaterialWideNavigationRailState? state = null,
        ColorToken? containerColor = null) =>
        MaterialNavigationRail.CreateAnimated(expanded, selectedIndex, onSelected, entries, expandedWidth, header, footer, accessibleName, state, containerColor);

    /// <summary>Builds a navigation landmark with reactive selection and optional top and bottom content.</summary>
    /// <param name="selectedIndex">Returns the selected destination's zero-based index; group headings are not counted.</param>
    /// <param name="onSelected">Called with the destination index when selected.</param>
    /// <param name="entries">Destination and optional group-heading entries in visual order.</param>
    /// <param name="mode">Whether labels stack below icons or sit beside them.</param>
    /// <param name="expandedWidth">
    /// The expanded rail's minimum width, clamped to the Material 220–360 pixel range; the rail is as wide as its widest
    /// destination when that is more, up to 360.
    /// </param>
    /// <param name="header">Optional content above the scrollable destinations.</param>
    /// <param name="footer">Optional content below the scrollable destinations.</param>
    /// <param name="accessibleName">The navigation landmark's accessible name.</param>
    public static Node NavigationRail(
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialNavigationRailEntry[] entries,
        MaterialNavigationRailMode mode = MaterialNavigationRailMode.Collapsed,
        float expandedWidth = MaterialNavigationRail.ExpandedWidth,
        Node? header = null,
        Node? footer = null,
        string accessibleName = "Primary navigation") =>
        MaterialNavigationRail.Create(selectedIndex, onSelected, entries, mode, expandedWidth, header, footer, accessibleName);

    /// <summary>Creates a permanent drawer and its content in a responsive horizontal layout.</summary>
    public static Node PermanentNavigationDrawer(
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialNavigationEntry[] entries,
        Node content,
        Node? header = null,
        string accessibleName = "Primary navigation") =>
        MaterialNavigationDrawer.CreatePermanent(selectedIndex, onSelected, entries, content, header, accessibleName);

    /// <summary>Creates a host that shows the page and opens a modal drawer overlay when <paramref name="isOpen"/> becomes true.</summary>
    /// <remarks>The window's modal overlay owns pointer and keyboard input while open, moves focus into the drawer, and restores the previous focus when dismissed.</remarks>
    public static MaterialModalNavigationDrawerNode ModalNavigationDrawer(
        Func<bool> isOpen,
        Action<bool> onOpenChanged,
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialNavigationEntry[] entries,
        Node content,
        Node? header = null,
        string accessibleName = "Primary navigation",
        bool gesturesEnabled = true) =>
        MaterialNavigationDrawer.CreateModal(isOpen, onOpenChanged, selectedIndex, onSelected, entries, content, header, accessibleName, gesturesEnabled);

    /// <summary>Creates a non-modal drawer that shares the page viewport and pushes its content as it opens.</summary>
    public static MaterialDismissibleNavigationDrawerNode DismissibleNavigationDrawer(
        Func<bool> isOpen,
        Action<bool> onOpenChanged,
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialNavigationEntry[] entries,
        Node content,
        Node? header = null,
        string accessibleName = "Primary navigation",
        bool gesturesEnabled = true) =>
        MaterialNavigationDrawer.CreateDismissible(isOpen, onOpenChanged, selectedIndex, onSelected, entries, content, header, accessibleName, gesturesEnabled);

    /// <summary>Builds a labeled tab row. Selection is externally owned and updates through <paramref name="onSelected"/>.</summary>
    /// <param name="selectedIndex">Reads the selected tab; tracked.</param>
    /// <param name="onSelected">Receives the tab the user selected.</param>
    /// <param name="tabs">The tabs.</param>
    /// <param name="kind">Primary or secondary.</param>
    /// <param name="layout">Tabs of equal width filling the row, or a scrolling row of tabs as wide as their content.</param>
    /// <param name="accessibleName">The tab list's name.</param>
    /// <param name="unselectedContentColor">
    /// The colour of a tab that is not selected. <see langword="null"/> is Tab.kt's default, the selected colour; the
    /// tokens' inactive colour is <see cref="MaterialColors.OnSurfaceVariant"/>.
    /// </param>
    public static Node TabRow(
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialTab[] tabs,
        MaterialTabKind kind = MaterialTabKind.Primary,
        MaterialTabLayout layout = MaterialTabLayout.Fixed,
        string accessibleName = "Tabs",
        ColorToken? unselectedContentColor = null) =>
        MaterialTabRow.Create(selectedIndex, onSelected, tabs, kind, layout, accessibleName, unselectedContentColor);

    /// <summary>Creates a full-width horizontal divider with a logical start/end inset.</summary>
    public static Node HorizontalDivider(
        float thickness = MaterialDividerTokens.Thickness,
        float startInset = 0,
        float endInset = 0) =>
        MaterialDivider.Horizontal(thickness, startInset, endInset);

    /// <summary>Creates a full-height vertical divider with a logical top/bottom inset.</summary>
    public static Node VerticalDivider(
        float thickness = MaterialDividerTokens.Thickness,
        float topInset = 0,
        float bottomInset = 0) =>
        MaterialDivider.Vertical(thickness, topInset, bottomInset);

    /// <summary>Creates a full-width, 64-pixel docked toolbar. Actions retain 48-pixel targets and scroll horizontally when needed.</summary>
    public static Node DockedToolbar(params Node[] actions) => MaterialDockedToolbar.Standard(actions);

    /// <summary>Creates a vibrant primary-container docked toolbar.</summary>
    public static Node VibrantDockedToolbar(params Node[] actions) => MaterialDockedToolbar.Vibrant(actions);

    /// <summary>A horizontal floating toolbar with 64 px minimum height.</summary>
    public static Node HorizontalFloatingToolbar(params Node[] actions) => MaterialFloatingToolbar.Horizontal(actions);

    /// <summary>The official horizontal floating-toolbar-with-FAB form, with separate toolbar and FAB surfaces.</summary>
    public static Node HorizontalFloatingToolbarWithFab(Node fab, params Node[] actions) => MaterialFloatingToolbar.HorizontalWithFab(fab, actions);

    /// <summary>A horizontal floating toolbar with the vibrant primary-container treatment.</summary>
    public static Node VibrantHorizontalFloatingToolbar(params Node[] actions) => MaterialFloatingToolbar.VibrantHorizontal(actions);

    /// <summary>The official horizontal vibrant floating-toolbar-with-FAB form.</summary>
    public static Node VibrantHorizontalFloatingToolbarWithFab(Node fab, params Node[] actions) => MaterialFloatingToolbar.VibrantHorizontalWithFab(fab, actions);

    /// <summary>A vertical floating toolbar with 64 px minimum width.</summary>
    public static Node VerticalFloatingToolbar(params Node[] actions) => MaterialFloatingToolbar.Vertical(actions);

    /// <summary>The official vertical floating-toolbar-with-FAB form, with separate toolbar and FAB surfaces.</summary>
    public static Node VerticalFloatingToolbarWithFab(Node fab, params Node[] actions) => MaterialFloatingToolbar.VerticalWithFab(fab, actions);

    /// <summary>A vertical floating toolbar with the vibrant primary-container treatment.</summary>
    public static Node VibrantVerticalFloatingToolbar(params Node[] actions) => MaterialFloatingToolbar.VibrantVertical(actions);

    /// <summary>The official vertical vibrant floating-toolbar-with-FAB form.</summary>
    public static Node VibrantVerticalFloatingToolbarWithFab(Node fab, params Node[] actions) => MaterialFloatingToolbar.VibrantVerticalWithFab(fab, actions);

    /// <summary>Creates a controlled floating toolbar bound to tracked caller state. Its toggle remains available as action slots enter and exit.</summary>
    /// <param name="expanded">A getter that reads reactive Fuju state. External changes update the toolbar without invoking <paramref name="onExpandedChange"/>.</param>
    /// <param name="onExpandedChange">Receives toggle, selection, Escape and scroll state changes; write the reactive state read by <paramref name="expanded"/>.</param>
    /// <param name="toggleName">Accessible name of the FAB toggle.</param>
    /// <param name="openIcon">Icon shown while collapsed.</param>
    /// <param name="closeIcon">Icon shown while expanded.</param>
    /// <param name="vertical">Whether the toolbar is vertical.</param>
    /// <param name="vibrant">Whether it uses the primary-container treatment.</param>
    /// <param name="actions">Factories in leading-to-trailing or top-to-bottom order. Each receives a close-after-selection action.</param>
    public static MaterialFloatingToolbarNode FloatingToolbar(
        Func<bool> expanded,
        Action<bool> onExpandedChange,
        string toggleName,
        VectorPath openIcon,
        VectorPath closeIcon,
        bool vertical = false,
        bool vibrant = false,
        params Func<Action, Node>[] actions) =>
        MaterialFloatingToolbar.Create(expanded, onExpandedChange, toggleName, openIcon, closeIcon, vertical, vibrant, actions);
}
