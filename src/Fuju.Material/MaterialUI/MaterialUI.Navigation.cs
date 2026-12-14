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

    /// <summary>
    /// A docked toolbar: a full-width bar 64 high with its actions spaced between its padded ends. Actions that do not
    /// fit scroll sideways.
    /// </summary>
    public static Node DockedToolbar(params Node[] actions) =>
        MaterialDockedToolbar.Standard(MaterialDockedToolbarArrangement.SpaceBetween, actions);

    /// <summary>A docked toolbar with its actions arranged as <paramref name="arrangement"/> says.</summary>
    public static Node DockedToolbar(MaterialDockedToolbarArrangement arrangement, params Node[] actions) =>
        MaterialDockedToolbar.Standard(arrangement, actions);

    /// <summary>A docked toolbar in the vibrant colours: a primary container.</summary>
    public static Node VibrantDockedToolbar(params Node[] actions) =>
        MaterialDockedToolbar.Vibrant(MaterialDockedToolbarArrangement.SpaceBetween, actions);

    /// <summary>A vibrant docked toolbar with its actions arranged as <paramref name="arrangement"/> says.</summary>
    public static Node VibrantDockedToolbar(MaterialDockedToolbarArrangement arrangement, params Node[] actions) =>
        MaterialDockedToolbar.Vibrant(arrangement, actions);

    /// <summary>
    /// A docked toolbar that <paramref name="scrollBehavior"/> slides away as the content it is bound to scrolls:
    /// AppBar.kt's <c>FlexibleBottomAppBar</c> with <c>BottomAppBarDefaults.exitAlwaysScrollBehavior</c>.
    /// </summary>
    public static Node DockedToolbar(Node[] actions, MaterialDockedToolbarArrangement arrangement, MaterialBottomAppBarScrollBehavior scrollBehavior)
    {
        ArgumentNullException.ThrowIfNull(scrollBehavior);
        return MaterialDockedToolbar.Create(actions, arrangement, vibrant: false, scrollBehavior);
    }

    /// <summary>A vibrant docked toolbar that <paramref name="scrollBehavior"/> slides away as the content it is bound to scrolls.</summary>
    public static Node VibrantDockedToolbar(Node[] actions, MaterialDockedToolbarArrangement arrangement, MaterialBottomAppBarScrollBehavior scrollBehavior)
    {
        ArgumentNullException.ThrowIfNull(scrollBehavior);
        return MaterialDockedToolbar.Create(actions, arrangement, vibrant: true, scrollBehavior);
    }

    /// <summary>A horizontal floating toolbar: a pill at least 64 high with 8 of padding around its actions.</summary>
    public static Node HorizontalFloatingToolbar(params Node[] actions) => MaterialFloatingToolbar.Horizontal(actions);

    /// <summary>A horizontal floating toolbar with a FAB after it. Give it a <see cref="FloatingToolbarFab"/>.</summary>
    public static MaterialFloatingToolbarNode HorizontalFloatingToolbarWithFab(Node fab, params Node[] actions) => MaterialFloatingToolbar.HorizontalWithFab(fab, actions);

    /// <summary>A horizontal floating toolbar in the vibrant colours: a primary container.</summary>
    public static Node VibrantHorizontalFloatingToolbar(params Node[] actions) => MaterialFloatingToolbar.VibrantHorizontal(actions);

    /// <summary>A horizontal vibrant floating toolbar with a FAB after it. Give it a <see cref="VibrantFloatingToolbarFab"/>.</summary>
    public static MaterialFloatingToolbarNode VibrantHorizontalFloatingToolbarWithFab(Node fab, params Node[] actions) => MaterialFloatingToolbar.VibrantHorizontalWithFab(fab, actions);

    /// <summary>A vertical floating toolbar: a pill at least 64 wide with 8 of padding around its actions.</summary>
    public static Node VerticalFloatingToolbar(params Node[] actions) => MaterialFloatingToolbar.Vertical(actions);

    /// <summary>A vertical floating toolbar with a FAB below it. Give it a <see cref="FloatingToolbarFab"/>.</summary>
    public static MaterialFloatingToolbarNode VerticalFloatingToolbarWithFab(Node fab, params Node[] actions) => MaterialFloatingToolbar.VerticalWithFab(fab, actions);

    /// <summary>A vertical floating toolbar in the vibrant colours: a primary container.</summary>
    public static Node VibrantVerticalFloatingToolbar(params Node[] actions) => MaterialFloatingToolbar.VibrantVertical(actions);

    /// <summary>A vertical vibrant floating toolbar with a FAB below it. Give it a <see cref="VibrantFloatingToolbarFab"/>.</summary>
    public static MaterialFloatingToolbarNode VibrantVerticalFloatingToolbarWithFab(Node fab, params Node[] actions) => MaterialFloatingToolbar.VibrantVerticalWithFab(fab, actions);

    /// <summary>
    /// The FAB of a standard floating toolbar: a primary container that fills the size the toolbar gives it, with a
    /// level 2 shadow that rises to level 3 under the pointer.
    /// </summary>
    public static Node FloatingToolbarFab(string name, VectorPath icon, Action onClick)
    {
        ArgumentNullException.ThrowIfNull(icon);
        return MaterialFloatingToolbar.Fab(name, () => icon, onClick, vibrant: false);
    }

    /// <summary>The FAB of a vibrant floating toolbar: as <see cref="FloatingToolbarFab"/>, in a tertiary container.</summary>
    public static Node VibrantFloatingToolbarFab(string name, VectorPath icon, Action onClick)
    {
        ArgumentNullException.ThrowIfNull(icon);
        return MaterialFloatingToolbar.Fab(name, () => icon, onClick, vibrant: true);
    }

    /// <summary>
    /// A floating toolbar whose FAB opens and closes it. The toolbar keeps one size; collapsing narrows it toward the FAB
    /// and grows the FAB from 56 to 80.
    /// </summary>
    /// <param name="expanded">Reads the caller's state. The toolbar follows it and never changes it itself.</param>
    /// <param name="onExpandedChange">Called when the FAB, an action's close callback, an accessibility action or a bound scrolling container asks for a change; write the state <paramref name="expanded"/> reads.</param>
    /// <param name="toggleName">The FAB's accessible name.</param>
    /// <param name="openIcon">The FAB's icon while the toolbar is collapsed.</param>
    /// <param name="closeIcon">The FAB's icon while the toolbar is expanded.</param>
    /// <param name="vertical">Whether the toolbar is vertical, with the FAB below it.</param>
    /// <param name="vibrant">Whether the toolbar is a primary container with a tertiary-container FAB.</param>
    /// <param name="actions">The actions, from the start (the top when vertical). Each factory is called once and receives an action that asks for the toolbar to collapse.</param>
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
