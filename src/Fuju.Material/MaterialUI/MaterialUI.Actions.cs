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

/// <summary>The Material 3 Expressive control factories, in one place.</summary>
public static partial class MaterialUI
{
    /// <summary>
    /// Creates the 64-pixel small app bar, AppBar.kt's <c>TopAppBar</c>: a navigation icon, a title an optional search
    /// field replaces, an optional subtitle under it, and the actions.
    /// </summary>
    /// <param name="title">The title; it inherits TitleLarge and OnSurface.</param>
    /// <param name="navigation">The navigation icon at the bar's start, or <see langword="null"/>.</param>
    /// <param name="actions">The actions at the bar's end, or <see langword="null"/>.</param>
    /// <param name="search">A search field shown in the title's place, or <see langword="null"/>.</param>
    /// <param name="accessibleName">The toolbar's name.</param>
    /// <param name="subtitle">A subtitle under the title, or <see langword="null"/>; it inherits LabelMedium and OnSurfaceVariant.</param>
    /// <param name="scrollBehavior">What the bar does while the content scrolls, or <see langword="null"/>.</param>
    public static Node SmallAppBar(
        Node title,
        Node? navigation = null,
        Node? actions = null,
        Node? search = null,
        string? accessibleName = null,
        Node? subtitle = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null) =>
        MaterialAppBar.Small(title, navigation, actions, search, accessibleName, subtitle, scrollBehavior);

    /// <summary>
    /// Creates the 64-pixel small app bar whose title is centred in the bar, AppBar.kt's <c>CenterAlignedTopAppBar</c>.
    /// The title is centred on the whole bar and then moved clear of the navigation icon or the actions where it would
    /// reach under them.
    /// </summary>
    /// <param name="title">The title; it inherits TitleLarge and OnSurface.</param>
    /// <param name="navigation">The navigation icon at the bar's start, or <see langword="null"/>.</param>
    /// <param name="actions">The actions at the bar's end, or <see langword="null"/>.</param>
    /// <param name="accessibleName">The toolbar's name.</param>
    /// <param name="subtitle">A subtitle under the title, or <see langword="null"/>.</param>
    /// <param name="scrollBehavior">What the bar does while the content scrolls, or <see langword="null"/>.</param>
    public static Node CenterAlignedSmallAppBar(
        Node title,
        Node? navigation = null,
        Node? actions = null,
        string? accessibleName = null,
        Node? subtitle = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null) =>
        MaterialAppBar.SmallCentered(title, navigation, actions, accessibleName, subtitle, scrollBehavior);

    /// <summary>
    /// A standard medium top bar. The title factory builds two distinct nodes, one in HeadlineSmall in the
    /// 112-pixel expanded bar and one in TitleLarge in the 64-pixel compact bar. They cross-fade as the bar scrolls.
    /// </summary>
    public static Node MediumAppBar(
        Func<Node> title,
        Node? navigation = null,
        Node? actions = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null,
        string? accessibleName = null,
        float collapsedHeight = MaterialAppBarTokens.SmallHeight,
        float expandedHeight = MaterialAppBarTokens.MediumHeight) =>
        MaterialAppBar.Standard(title, navigation, actions, scrollBehavior, accessibleName, collapsedHeight,
            expandedHeight, large: false);

    /// <summary>
    /// A standard large top bar. The title factory builds two distinct nodes, one in HeadlineMedium in the
    /// 152-pixel expanded bar and one in TitleLarge in the 64-pixel compact bar. They cross-fade as the bar scrolls.
    /// </summary>
    public static Node LargeAppBar(
        Func<Node> title,
        Node? navigation = null,
        Node? actions = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null,
        string? accessibleName = null,
        float collapsedHeight = MaterialAppBarTokens.SmallHeight,
        float expandedHeight = MaterialAppBarTokens.LargeHeight) =>
        MaterialAppBar.Standard(title, navigation, actions, scrollBehavior, accessibleName, collapsedHeight,
            expandedHeight, large: true);

    /// <summary>
    /// A two-row top bar with independently supplied titles and subtitles. The expanded group sits flush with the
    /// bottom edge. Both groups align to the start, centre or end of the bar and clear the navigation and actions.
    /// The expanded height defaults to 112, or 136 with an expanded subtitle. Tall content can enlarge either row.
    /// </summary>
    public static Node TwoRowsAppBar(
        Node expandedTitle,
        Node compactTitle,
        Node? navigation = null,
        Node? actions = null,
        Node? subtitle = null,
        Node? compactSubtitle = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null,
        string? accessibleName = null,
        Align titleAlignment = Align.Start,
        float collapsedHeight = MaterialAppBarTokens.SmallHeight,
        float? expandedHeight = null) =>
        MaterialAppBar.Custom(expandedTitle, compactTitle, navigation, actions, subtitle, compactSubtitle,
            scrollBehavior, accessibleName, titleAlignment, collapsedHeight, expandedHeight);

    /// <summary>Creates a medium flexible app bar, collapsing from 112 pixels (136 with a subtitle) to the 64-pixel small bar. Its one title travels between the two rows; the two-title form lays out Compose's two titles.</summary>
    public static Node MediumFlexibleAppBar(
        Node title,
        Node? navigation = null,
        Node? actions = null,
        Node? subtitle = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null,
        string? accessibleName = null) =>
        MaterialAppBar.MediumFlexible(title, navigation, actions, subtitle, scrollBehavior, accessibleName);

    /// <summary>Creates a large flexible app bar, collapsing from 120 pixels (152 with a subtitle) to the 64-pixel small bar. Its one title travels between the two rows; the two-title form lays out Compose's two titles.</summary>
    public static Node LargeFlexibleAppBar(
        Node title,
        Node? navigation = null,
        Node? actions = null,
        Node? subtitle = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null,
        string? accessibleName = null) =>
        MaterialAppBar.LargeFlexible(title, navigation, actions, subtitle, scrollBehavior, accessibleName);

    /// <summary>Creates a medium flexible app bar with an expanded and a compact title, as AppBar.kt's <c>MediumFlexibleTopAppBar</c> composes its title twice; <c>compactSubtitle</c> is the small row's subtitle.</summary>
    public static Node MediumFlexibleAppBarWithTitles(
        Node expandedTitle,
        Node compactTitle,
        Node? navigation = null,
        Node? actions = null,
        Node? subtitle = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null,
        string? accessibleName = null,
        Node? compactSubtitle = null) =>
        MaterialAppBar.MediumFlexibleWithTitles(expandedTitle, compactTitle, navigation, actions, subtitle, scrollBehavior, accessibleName, compactSubtitle);

    /// <summary>Creates a large flexible app bar with an expanded and a compact title, as AppBar.kt's <c>LargeFlexibleTopAppBar</c> composes its title twice; <c>compactSubtitle</c> is the small row's subtitle.</summary>
    public static Node LargeFlexibleAppBarWithTitles(
        Node expandedTitle,
        Node compactTitle,
        Node? navigation = null,
        Node? actions = null,
        Node? subtitle = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null,
        string? accessibleName = null,
        Node? compactSubtitle = null) =>
        MaterialAppBar.LargeFlexibleWithTitles(expandedTitle, compactTitle, navigation, actions, subtitle, scrollBehavior, accessibleName, compactSubtitle);

    /// <summary>
    /// Creates a search app bar, SearchBar.kt's <c>AppBarWithSearch</c>: the caller's search bar, padded 8 at its sides
    /// and 4 above and below, between 360 and 720 wide and centred, between an optional navigation icon and actions.
    /// </summary>
    /// <param name="searchField">The search bar the row holds.</param>
    /// <param name="navigation">The leading slot, or <see langword="null"/>.</param>
    /// <param name="actions">The trailing slot, or <see langword="null"/>.</param>
    /// <param name="accessibleName">The bar's accessible name.</param>
    /// <param name="scrollBehavior">
    /// How the bar follows a scroller. <see cref="MaterialAppBarScrollBehavior.EnterAlways"/> is the reference's
    /// <c>SearchBarDefaults.enterAlwaysSearchBarScrollBehavior</c>: the bar leaves with the content and returns as soon as
    /// it turns. Any behaviour gives the bar the scrolled container colour once content is under it.
    /// </param>
    public static Node SearchAppBar(
        Node searchField,
        Node? navigation = null,
        Node? actions = null,
        string? accessibleName = null,
        MaterialAppBarScrollBehavior? scrollBehavior = null) =>
        MaterialAppBar.Search(searchField, navigation, actions, accessibleName, scrollBehavior);

    /// <summary>
    /// Creates the bottom app bar, AppBar.kt's <c>BottomAppBar</c>: a full-width bar 80 high with its actions at the start
    /// and, when given, a FAB 16 from its end and 12 from its top.
    /// </summary>
    public static Node BottomAppBar(Node? floatingActionButton, params Node[] actions) =>
        MaterialBottomAppBar.Create(floatingActionButton, actions);

    /// <summary>
    /// Creates a bottom app bar that <paramref name="scrollBehavior"/> slides away as the content it is bound to scrolls:
    /// AppBar.kt's <c>BottomAppBar</c> with <c>BottomAppBarDefaults.exitAlwaysScrollBehavior</c>.
    /// </summary>
    public static Node BottomAppBar(Node? floatingActionButton, Node[] actions, MaterialBottomAppBarScrollBehavior scrollBehavior)
    {
        ArgumentNullException.ThrowIfNull(scrollBehavior);
        return MaterialBottomAppBar.Create(floatingActionButton, actions, scrollBehavior);
    }

    /// <summary>Builds a row of app bar actions that overflows at its end.</summary>
    /// <param name="items">The actions, in reading order.</param>
    /// <param name="maxItems">
    /// The most items that may show, the overflow indicator included; <see cref="int.MaxValue"/> for as many as fit.
    /// </param>
    /// <param name="accessibleName">The row's name, which its overflow menu also names.</param>
    public static Node AppBarRow(
        MaterialAppBarItem[] items,
        int maxItems = int.MaxValue,
        string? accessibleName = null) =>
        MaterialAppBarRow.Row(items, maxItems, accessibleName);

    /// <summary>Builds a column of app bar actions, which overflows at its end the same way.</summary>
    /// <param name="items">The actions, in reading order.</param>
    /// <param name="maxItems">The most items that may show, the overflow indicator included.</param>
    /// <param name="accessibleName">The column's name, which its overflow menu also names.</param>
    public static Node AppBarColumn(
        MaterialAppBarItem[] items,
        int maxItems = int.MaxValue,
        string? accessibleName = null) =>
        MaterialAppBarRow.Column(items, maxItems, accessibleName);

    /// <summary>Creates the small, decorative status dot.</summary>
    public static Node DotBadge(ColorToken? container = null) => MaterialBadge.Dot(container);

    /// <summary>Creates a content badge. Text is read dynamically when <paramref name="value"/> changes.</summary>
    public static Node ValueBadge(string value, ColorToken? container = null, ColorToken? content = null) =>
        MaterialBadge.Content(value, container, content);

    /// <summary>Creates a content badge whose value is read reactively by Fuju.</summary>
    public static Node ValueBadge(Func<string> value, ColorToken? container = null, ColorToken? content = null) =>
        MaterialBadge.Content(value, container, content);

    /// <summary>Creates a count badge, which shows "999+" once the count outgrows four characters.</summary>
    /// <param name="count">The count; tracked.</param>
    /// <param name="container">The container role, or <see langword="null"/> for the error role.</param>
    /// <param name="content">The text role, or <see langword="null"/> for on-error.</param>
    public static Node CountBadge(Func<int> count, ColorToken? container = null, ColorToken? content = null) =>
        MaterialBadge.Number(count, container, content);

    /// <summary>Creates a count badge for a count that does not change.</summary>
    /// <param name="count">The count.</param>
    /// <param name="container">The container role, or <see langword="null"/> for the error role.</param>
    /// <param name="content">The text role, or <see langword="null"/> for on-error.</param>
    public static Node CountBadge(int count, ColorToken? container = null, ColorToken? content = null) =>
        MaterialBadge.Number(count, container, content);

    /// <summary>Creates a badge around any content, such as an icon: Badge.kt's <c>Badge { content }</c>. The content
    /// is centred, at least <see cref="MaterialBadgeTokens.LargeSize"/> each way, with 4 at either side, and takes the
    /// label-small text style and the content colour. Its length is not limited.</summary>
    /// <param name="content">What the badge shows.</param>
    /// <param name="container">The container role, or <see langword="null"/> for the error role.</param>
    /// <param name="contentColor">The content's role, or <see langword="null"/> for on-error.</param>
    public static Node Badge(Node content, ColorToken? container = null, ColorToken? contentColor = null) =>
        MaterialBadge.Around(content, container, contentColor);

    /// <summary>Places a badge at the anchor's logical top-end corner, preserving anchor measurement.</summary>
    public static Node AttachBadge(Node anchor, Node badge) => MaterialBadge.Attached(anchor, badge);

    /// <summary>An elevated button: a surface-container-low fill, primary content and a level-1 shadow.</summary>
    /// <param name="label">The visible label, also the accessible name.</param>
    /// <param name="onClick">Called when the button is clicked or invoked.</param>
    /// <param name="leadingIcon">An optional icon drawn before the label.</param>
    /// <param name="shape">The shape at rest: round (a pill) by default.</param>
    /// <param name="size">The button size: Small by default.</param>
    /// <returns>The button's root node; chain modifiers such as <c>.Enabled(false)</c> on it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="label"/> or <paramref name="onClick"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is not one of its values.</exception>
    /// <remarks><inheritdoc cref="MaterialButton.Create" path="/remarks"/></remarks>
    public static Node ElevatedButton(
        string label,
        Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialButton.Elevated(label, onClick, leadingIcon, shape, size);

    /// <summary>An elevated button whose visible and accessible label follows the values read by the binding.</summary>
    public static Node ElevatedButton(
        Func<string> label,
        Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialButton.CreateBound(MaterialButtonVariant.Elevated, label, onClick, leadingIcon, shape, size);

    /// <summary>A filled button: the primary fill with on-primary content.</summary>
    /// <inheritdoc cref="MaterialButton.Elevated(string, Action, VectorPath?, MaterialButtonShape, MaterialButtonSize)"/>
    public static Node FilledButton(
        string label,
        Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialButton.Filled(label, onClick, leadingIcon, shape, size);

    /// <summary>A filled button whose visible and accessible label follows the values read by the binding.</summary>
    public static Node FilledButton(
        Func<string> label,
        Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialButton.CreateBound(MaterialButtonVariant.Filled, label, onClick, leadingIcon, shape, size);

    /// <summary>A filled tonal button: the secondary-container fill with on-secondary-container content.</summary>
    /// <inheritdoc cref="MaterialButton.Elevated(string, Action, VectorPath?, MaterialButtonShape, MaterialButtonSize)"/>
    public static Node FilledTonalButton(
        string label,
        Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialButton.FilledTonal(label, onClick, leadingIcon, shape, size);

    /// <summary>A filled tonal button whose visible and accessible label follows the values read by the binding.</summary>
    public static Node FilledTonalButton(
        Func<string> label,
        Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialButton.CreateBound(MaterialButtonVariant.FilledTonal, label, onClick, leadingIcon, shape, size);

    /// <summary>An outlined button: a transparent fill, an outline-variant stroke and on-surface-variant content.</summary>
    /// <inheritdoc cref="MaterialButton.Elevated(string, Action, VectorPath?, MaterialButtonShape, MaterialButtonSize)"/>
    public static Node OutlinedButton(
        string label,
        Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialButton.Outlined(label, onClick, leadingIcon, shape, size);

    /// <summary>An outlined button whose visible and accessible label follows the values read by the binding.</summary>
    public static Node OutlinedButton(
        Func<string> label,
        Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialButton.CreateBound(MaterialButtonVariant.Outlined, label, onClick, leadingIcon, shape, size);

    /// <summary>A text button: transparent, borderless, with primary content.</summary>
    /// <inheritdoc cref="MaterialButton.Elevated(string, Action, VectorPath?, MaterialButtonShape, MaterialButtonSize)"/>
    public static Node TextButton(
        string label,
        Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialButton.Text(label, onClick, leadingIcon, shape, size);

    /// <summary>A text button whose visible and accessible label follows the values read by the binding.</summary>
    public static Node TextButton(
        Func<string> label,
        Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialButton.CreateBound(MaterialButtonVariant.Text, label, onClick, leadingIcon, shape, size);

    /// <summary>An elevated toggle button: surface-container-low/primary unchecked, primary/on-primary checked.</summary>
    /// <param name="label">The visible label, also the accessible name.</param>
    /// <param name="isChecked">Reads the checked state; the control tracks it.</param>
    /// <param name="onCheckedChange">Writes the new checked state, usually to the state it was read from.</param>
    /// <param name="leadingIcon">An optional icon drawn before the label.</param>
    /// <param name="shape">The unselected shape: the selected shape is the other one.</param>
    /// <param name="size">The button size: Small by default.</param>
    /// <returns>The button's root node.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is not one of its values.</exception>
    /// <remarks><inheritdoc cref="MaterialButton.Toggle" path="/remarks"/></remarks>
    public static Node ElevatedToggleButton(
        string label,
        Func<bool> isChecked,
        Action<bool> onCheckedChange,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialButton.ElevatedToggle(label, isChecked, onCheckedChange, leadingIcon, shape, size);

    /// <summary>A filled toggle button: surface-container/on-surface-variant unchecked, primary/on-primary checked.</summary>
    /// <inheritdoc cref="MaterialButton.ElevatedToggle(string, Func{bool}, Action{bool}, VectorPath?, MaterialButtonShape, MaterialButtonSize)"/>
    public static Node FilledToggleButton(
        string label,
        Func<bool> isChecked,
        Action<bool> onCheckedChange,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialButton.FilledToggle(label, isChecked, onCheckedChange, leadingIcon, shape, size);

    /// <summary>A filled tonal toggle button: secondary-container unchecked, secondary/on-secondary checked.</summary>
    /// <inheritdoc cref="MaterialButton.ElevatedToggle(string, Func{bool}, Action{bool}, VectorPath?, MaterialButtonShape, MaterialButtonSize)"/>
    public static Node FilledTonalToggleButton(
        string label,
        Func<bool> isChecked,
        Action<bool> onCheckedChange,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialButton.FilledTonalToggle(label, isChecked, onCheckedChange, leadingIcon, shape, size);

    /// <summary>
    /// An outlined toggle button: transparent/on-surface-variant with an outline unchecked, inverse-surface/
    /// inverse-on-surface without one checked.
    /// </summary>
    /// <inheritdoc cref="MaterialButton.ElevatedToggle(string, Func{bool}, Action{bool}, VectorPath?, MaterialButtonShape, MaterialButtonSize)"/>
    public static Node OutlinedToggleButton(
        string label,
        Func<bool> isChecked,
        Action<bool> onCheckedChange,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialButton.OutlinedToggle(label, isChecked, onCheckedChange, leadingIcon, shape, size);

    /// <summary>Creates one of the five momentary treatments; the named factories are the usual way.</summary>
    /// <param name="variant">The treatment.</param>
    /// <param name="label">The visible label, also the accessible name.</param>
    /// <param name="onClick">Called when the button is clicked or invoked.</param>
    /// <param name="leadingIcon">An optional icon drawn before the label.</param>
    /// <param name="shape">The shape at rest.</param>
    /// <param name="size">The button size.</param>
    /// <returns>The button's root node; chain modifiers such as <c>.Enabled(false)</c> on it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="label"/> or <paramref name="onClick"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="variant"/> or <paramref name="size"/> is not one of its values.</exception>
    /// <remarks>
    /// The label and the optional icon are drawn at the material's content colour; pressing, hovering, keyboard focus
    /// and the pointer's release outside are handled by <c>.Clickable</c> and the button's observation of its own
    /// interaction state, so <c>Enter</c> and <c>Space</c> click as they do on any Fuju button. The button takes no
    /// pointer tracker, so an ancestor that drags or scrolls keeps the pointer. It is a button to assistive
    /// technologies, named by its label, and its Invoke action runs <paramref name="onClick"/>.
    /// </remarks>
    public static Node Button(
        MaterialButtonVariant variant,
        string label,
        Action onClick,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialButton.Create(variant, label, onClick, leadingIcon, shape, size);

    /// <summary>Creates one of the four toggle treatments; the named factories are the usual way.</summary>
    /// <param name="variant">The treatment. <see cref="MaterialButtonVariant.Text"/> has no toggle form.</param>
    /// <param name="label">The visible label, also the accessible name.</param>
    /// <param name="isChecked">Reads the checked state; the control tracks it.</param>
    /// <param name="onCheckedChange">Writes the new checked state, usually to the state it was read from.</param>
    /// <param name="leadingIcon">An optional icon drawn before the label.</param>
    /// <param name="shape">The unselected shape: the selected shape is the other one.</param>
    /// <param name="size">The button size.</param>
    /// <returns>The button's root node.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="variant"/> is <see cref="MaterialButtonVariant.Text"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="variant"/> or <paramref name="size"/> is not one of its values.</exception>
    /// <remarks>
    /// The button is a check box to assistive technologies: its role is <see cref="SemanticRole.CheckBox"/>, it exposes
    /// its checked state, and its Click action toggles it. <c>Space</c> and <c>Enter</c> toggle it, as
    /// <c>.Clickable</c> activates any button. Its container and content swap between the checked and unchecked colour
    /// sets, its shape rests in the opposite form while checked, its outlined form's border animates away, and its
    /// elevation follows the same state transitions as the momentary button. The button takes no pointer tracker.
    /// </remarks>
    public static Node ButtonToggle(
        MaterialButtonVariant variant,
        string label,
        Func<bool> isChecked,
        Action<bool> onCheckedChange,
        VectorPath? leadingIcon = null,
        MaterialButtonShape shape = MaterialButtonShape.Round,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialButton.Toggle(variant, label, isChecked, onCheckedChange, leadingIcon, shape, size);

    /// <summary>Builds a standard group with token spacing and the pressed-width bump.</summary>
    public static Node ButtonGroup(params Node[] buttons) => MaterialButtonGroup.Standard(buttons);

    /// <summary>
    /// Builds a Small standard group that moves trailing actions into a keyboard-operable menu when the row is too
    /// narrow. Each descriptor explicitly supplies the menu equivalent; the library never guesses an action from a Node.
    /// </summary>
    public static Node ButtonGroupWithOverflow(params MaterialButtonGroupAction[] actions) => MaterialButtonGroup.StandardWithOverflow(actions);

    /// <summary>
    /// Builds a Small standard group that moves trailing actions into a keyboard-operable menu when the row is too
    /// narrow, drawing the trigger with <paramref name="overflowIcon"/> — Compose's default is <c>Icons.Filled.MoreVert</c>
    /// — or with the core's own dots when none is given.
    /// </summary>
    public static Node ButtonGroupWithOverflow(MaterialButtonGroupAction[] actions, VectorPath? overflowIcon) => MaterialButtonGroup.StandardWithOverflow(actions, overflowIcon);

    /// <summary>Builds a connected group at Small height.</summary>
    public static Node ConnectedButtonGroup(params Node[] buttons) => MaterialButtonGroup.Connected(buttons);

    /// <summary>Builds a connected group whose outer radius follows the given button height.</summary>
    public static Node ConnectedButtonGroup(MaterialButtonSize size, params Node[] buttons) => MaterialButtonGroup.Connected(size, buttons);

    /// <summary>Builds a connected selection group with Material's full pill shape for selected items.</summary>
    public static Node ConnectedToggleButtonGroup(params MaterialButtonGroupItem[] items) => MaterialButtonGroup.ConnectedToggle(items);

    /// <summary>Builds a connected selection group at the requested size.</summary>
    public static Node ConnectedToggleButtonGroup(MaterialButtonSize size, params MaterialButtonGroupItem[] items) => MaterialButtonGroup.ConnectedToggle(size, items);

    /// <summary>A standard 56 px icon FAB.</summary>
    public static Node Fab(string name, VectorPath icon, Action onClick) => MaterialFab.Standard(name, icon, onClick);

    /// <summary>An 80 px medium icon FAB with a 28 px icon.</summary>
    public static Node MediumFab(string name, VectorPath icon, Action onClick) => MaterialFab.Medium(name, icon, onClick);

    /// <summary>A standard icon FAB using the selected color preset.</summary>
    public static Node Fab(string name, VectorPath icon, Action onClick, MaterialFab.ColorPreset preset) => MaterialFab.Standard(name, icon, onClick, preset);

    /// <summary>A small icon FAB using the selected color preset.</summary>
    public static Node SmallFab(string name, VectorPath icon, Action onClick, MaterialFab.ColorPreset preset) => MaterialFab.Small(name, icon, onClick, preset);

    /// <summary>A medium icon FAB using the selected color preset.</summary>
    public static Node MediumFab(string name, VectorPath icon, Action onClick, MaterialFab.ColorPreset preset) => MaterialFab.Medium(name, icon, onClick, preset);

    /// <summary>A large icon FAB using the selected color preset.</summary>
    public static Node LargeFab(string name, VectorPath icon, Action onClick, MaterialFab.ColorPreset preset) => MaterialFab.Large(name, icon, onClick, preset);

    /// <summary>A small 40 px icon FAB.</summary>
    public static Node SmallFab(string name, VectorPath icon, Action onClick) => MaterialFab.Small(name, icon, onClick);

    /// <summary>A large 96 px icon FAB.</summary>
    public static Node LargeFab(string name, VectorPath icon, Action onClick) => MaterialFab.Large(name, icon, onClick);

    /// <summary>An extended FAB with a leading icon and visible label.</summary>
    public static Node ExtendedFab(string label, VectorPath icon, Action onClick) => MaterialFab.Extended(label, icon, onClick);

    /// <summary>An expressive Extended FAB with a leading icon and visible label.</summary>
    public static Node ExtendedFab(string label, VectorPath icon, Action onClick, MaterialFab.ExtendedFabSize size) => MaterialFab.Extended(label, icon, onClick, size);

    /// <summary>An expressive Extended FAB controlled by observable expansion state.</summary>
    public static Node ExtendedFab(
        string label,
        VectorPath icon,
        Action onClick,
        MaterialFab.ExtendedFabSize size,
        MaterialFab.ExtendedFabExpansion expansion) =>
        MaterialFab.Extended(label, icon, onClick, size, expansion);

    /// <summary>An expressive Extended FAB whose label expands and collapses with the supplied state.</summary>
    /// <remarks><paramref name="expanded"/> must read observable state so changes can be tracked while mounted.</remarks>
    public static Node ExtendedFab(
        string label,
        VectorPath icon,
        Action onClick,
        MaterialFab.ExtendedFabSize size,
        Func<bool> expanded) =>
        MaterialFab.Extended(label, icon, onClick, size, expanded);

    /// <summary>
    /// An icon FAB drawn as a polygon from <see cref="MaterialShapes"/> — or one of the caller's own — instead of a rounded
    /// square.
    /// </summary>
    /// <param name="name">The FAB's accessible name.</param>
    /// <param name="icon">The icon.</param>
    /// <param name="onClick">What activating it does.</param>
    /// <param name="shape">The polygon the FAB is drawn as; it is fitted to the FAB's square.</param>
    /// <param name="side">The FAB's side: 40 small, 56 standard, 80 medium, 96 large.</param>
    /// <param name="iconSide">The icon's side, which follows the FAB's size.</param>
    /// <param name="preset">The container and content roles.</param>
    /// <remarks>
    /// Ours: FloatingActionButton.kt shapes a FAB with a corner radius, so a FAB takes a polygon here only through this
    /// factory. Its ripple, state layer and focus ring are drawn inside the polygon.
    /// </remarks>
    public static Node ShapedFab(
        string name,
        VectorPath icon,
        Action onClick,
        MaterialPolygon shape,
        float side = 56,
        float iconSide = 24,
        MaterialFab.ColorPreset preset = MaterialFab.ColorPreset.Primary) =>
        MaterialFab.Shaped(name, icon, onClick, shape, side, iconSide, preset);

    /// <summary>
    /// Shows and hides a floating button with separate scale and opacity springs. Its slot keeps its measured size
    /// while the button fades and takes no space once hidden. Alignment selects the point it scales towards. Without
    /// springs of its own it takes the fast spatial and fast effects springs of its theme's motion scheme.
    /// </summary>
    public static Node AnimatedFab(
        Node fab,
        Func<bool> visible,
        Align horizontalAlignment = Align.End,
        Align verticalAlignment = Align.End,
        float targetScale = 0.2f,
        Spring? scaleSpring = null,
        Spring? alphaSpring = null) =>
        new MaterialAnimatedFab(fab, visible, horizontalAlignment, verticalAlignment, targetScale,
            scaleSpring, alphaSpring);

    /// <summary>
    /// A floating toggle. The getter supplies the checked state. Activation requests a change through the callback.
    /// The two icons switch halfway through the morph and take their colours from the container roles.
    /// The button keeps its unchecked space and shrinks towards the top end by default.
    /// </summary>
    public static MaterialToggleFabNode ToggleFab(
        Func<bool> isChecked,
        Action<bool> onCheckedChange,
        string name,
        VectorPath icon,
        VectorPath checkedIcon,
        MaterialFabMenuSize size = MaterialFabMenuSize.Standard,
        ColorToken? containerColor = null,
        ColorToken? checkedContainerColor = null,
        Align horizontalAlignment = Align.End,
        Align verticalAlignment = Align.Start) =>
        new(isChecked, onCheckedChange, name, icon, checkedIcon, size, containerColor,
            checkedContainerColor, horizontalAlignment, verticalAlignment);

    /// <summary>Creates a caller-controlled FAB menu bound to a tracked expanded-state getter.</summary>
    /// <param name="expanded">A getter that reads reactive Fuju state. External changes update the menu without invoking <paramref name="onExpandedChange"/>.</param>
    /// <param name="onExpandedChange">Receives changes from the toggle, selection, Escape and outside dismissal; write the reactive state read by <paramref name="expanded"/>.</param>
    /// <param name="toggleName">Accessible name of the FAB toggle.</param>
    /// <param name="openIcon">Icon shown while collapsed.</param>
    /// <param name="closeIcon">Icon shown while expanded.</param>
    /// <param name="items">Item factories in top-to-bottom order. Each receives an after-selection callback.</param>
    public static MaterialFabMenuNode FabMenu(
        Func<bool> expanded,
        Action<bool> onExpandedChange,
        string toggleName,
        VectorPath openIcon,
        VectorPath closeIcon,
        params Func<Action, Node>[] items) =>
        MaterialFabMenu.Create(expanded, onExpandedChange, toggleName, openIcon, closeIcon, MaterialFabMenuSize.Standard, items);

    /// <summary>Creates a caller-controlled FAB menu whose toggle is of the size given while the menu is closed.</summary>
    /// <param name="expanded">A getter that reads reactive Fuju state. External changes update the menu without invoking <paramref name="onExpandedChange"/>.</param>
    /// <param name="onExpandedChange">Receives changes from the toggle, selection, Escape and outside dismissal; write the reactive state read by <paramref name="expanded"/>.</param>
    /// <param name="toggleName">Accessible name of the FAB toggle.</param>
    /// <param name="openIcon">Icon shown while collapsed.</param>
    /// <param name="closeIcon">Icon shown while expanded.</param>
    /// <param name="toggleSize">The toggle's closed size: 56, 80 or 96 px. It shrinks to the 56 px round close button towards its top end corner.</param>
    /// <param name="items">Item factories in top-to-bottom order. Each receives an after-selection callback.</param>
    public static MaterialFabMenuNode FabMenu(
        Func<bool> expanded,
        Action<bool> onExpandedChange,
        string toggleName,
        VectorPath openIcon,
        VectorPath closeIcon,
        MaterialFabMenuSize toggleSize,
        params Func<Action, Node>[] items) =>
        MaterialFabMenu.Create(expanded, onExpandedChange, toggleName, openIcon, closeIcon, toggleSize, items);

    /// <summary>Creates a labeled pill action that dismisses the menu and returns focus after its callback runs.</summary>
    public static Func<Action, Node> FabMenuItem(string label, VectorPath icon, Action onClick) => MaterialFabMenu.Item(label, icon, onClick);

    /// <summary>A standard, transparent icon button.</summary>
    public static Node IconButton(
        string name,
        VectorPath icon,
        Action onClick,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        MaterialIconButton.Standard(name, icon, onClick, size, shape, width);

    /// <summary>An elevated icon button.</summary>
    /// <summary>A filled icon button.</summary>
    public static Node FilledIconButton(
        string name,
        VectorPath icon,
        Action onClick,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        MaterialIconButton.Filled(name, icon, onClick, size, shape, width);

    /// <summary>A filled tonal icon button.</summary>
    public static Node FilledTonalIconButton(
        string name,
        VectorPath icon,
        Action onClick,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        MaterialIconButton.FilledTonal(name, icon, onClick, size, shape, width);

    /// <summary>An outlined icon button.</summary>
    public static Node OutlinedIconButton(
        string name,
        VectorPath icon,
        Action onClick,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        MaterialIconButton.Outlined(name, icon, onClick, size, shape, width);

    /// <summary>A standard icon toggle button.</summary>
    public static Node ToggleIconButton(
        string name,
        VectorPath icon,
        Func<bool> isChecked,
        Action<bool> onCheckedChange,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        MaterialIconButton.StandardToggle(name, icon, isChecked, onCheckedChange, size, shape, width);

    /// <summary>A filled icon toggle button.</summary>
    public static Node FilledToggleIconButton(
        string name,
        VectorPath icon,
        Func<bool> isChecked,
        Action<bool> onCheckedChange,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        MaterialIconButton.FilledToggle(name, icon, isChecked, onCheckedChange, size, shape, width);

    /// <summary>A filled tonal icon toggle button.</summary>
    public static Node FilledTonalToggleIconButton(
        string name,
        VectorPath icon,
        Func<bool> isChecked,
        Action<bool> onCheckedChange,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        MaterialIconButton.FilledTonalToggle(name, icon, isChecked, onCheckedChange, size, shape, width);

    /// <summary>An outlined icon toggle button.</summary>
    public static Node OutlinedToggleIconButton(
        string name,
        VectorPath icon,
        Func<bool> isChecked,
        Action<bool> onCheckedChange,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        MaterialIconButton.OutlinedToggle(name, icon, isChecked, onCheckedChange, size, shape, width);

    /// <summary>Creates a momentary treatment; use the named factories for the usual variants.</summary>
    public static Node IconButton(
        MaterialButtonVariant variant,
        string name,
        VectorPath icon,
        Action onClick,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        MaterialIconButton.Create(variant, name, icon, onClick, size, shape, width);

    /// <summary>Creates a toggle treatment; its accessible name describes its action.</summary>
    public static Node ToggleIconButton(
        MaterialButtonVariant variant,
        string name,
        VectorPath icon,
        Func<bool> isChecked,
        Action<bool> onCheckedChange,
        MaterialIconButtonSize size = MaterialIconButtonSize.Small,
        MaterialIconButtonShape shape = MaterialIconButtonShape.Round,
        MaterialIconButtonWidth width = MaterialIconButtonWidth.Uniform) =>
        MaterialIconButton.Toggle(variant, name, icon, isChecked, onCheckedChange, size, shape, width);

    /// <summary>Creates a single-choice row. Activating the selected item keeps it selected.</summary>
    public static Layout SingleChoiceSegmentedButton(
        Func<int> selectedIndex,
        Action<int> onSelected,
        params MaterialSegmentedButtonItem[] items) =>
        MaterialSegmentedButton.SingleChoice(selectedIndex, onSelected, items);

    /// <summary>Creates a multi-choice row. Each item toggles independently.</summary>
    public static Layout MultiChoiceSegmentedButton(
        Func<IReadOnlySet<int>> selectedIndices,
        Action<int, bool> onSelectionChanged,
        params MaterialSegmentedButtonItem[] items) =>
        MaterialSegmentedButton.MultiChoice(selectedIndices, onSelectionChanged, items);

    /// <summary>Builds a filled split button at Small size.</summary>
    public static Node FilledSplitButton(
        string label,
        Action onPrimary,
        string trailingName,
        VectorPath trailingIcon,
        Func<bool> isExpanded,
        Action<bool> onExpandedChange,
        MaterialButtonSize size = MaterialButtonSize.Small,
        VectorPath? leadingIcon = null) =>
        MaterialSplitButton.Filled(label, onPrimary, trailingName, trailingIcon, isExpanded, onExpandedChange, size, leadingIcon);

    /// <summary>Builds a filled tonal split button.</summary>
    public static Node FilledTonalSplitButton(
        string label,
        Action onPrimary,
        string trailingName,
        VectorPath trailingIcon,
        Func<bool> isExpanded,
        Action<bool> onExpandedChange,
        MaterialButtonSize size = MaterialButtonSize.Small,
        VectorPath? leadingIcon = null) =>
        MaterialSplitButton.FilledTonal(label, onPrimary, trailingName, trailingIcon, isExpanded, onExpandedChange, size, leadingIcon);

    /// <summary>Builds an elevated split button.</summary>
    public static Node ElevatedSplitButton(
        string label,
        Action onPrimary,
        string trailingName,
        VectorPath trailingIcon,
        Func<bool> isExpanded,
        Action<bool> onExpandedChange,
        MaterialButtonSize size = MaterialButtonSize.Small,
        VectorPath? leadingIcon = null) =>
        MaterialSplitButton.Elevated(label, onPrimary, trailingName, trailingIcon, isExpanded, onExpandedChange, size, leadingIcon);

    /// <summary>Builds an outlined split button.</summary>
    public static Node OutlinedSplitButton(
        string label,
        Action onPrimary,
        string trailingName,
        VectorPath trailingIcon,
        Func<bool> isExpanded,
        Action<bool> onExpandedChange,
        MaterialButtonSize size = MaterialButtonSize.Small,
        VectorPath? leadingIcon = null) =>
        MaterialSplitButton.Outlined(label, onPrimary, trailingName, trailingIcon, isExpanded, onExpandedChange, size, leadingIcon);

    /// <summary>Builds the chosen split treatment and size with an independently controlled trailing toggle.</summary>
    public static Node SplitButton(
        MaterialButtonVariant variant,
        string label,
        Action onPrimary,
        string trailingName,
        VectorPath trailingIcon,
        Func<bool> isExpanded,
        Action<bool> onExpandedChange,
        MaterialButtonSize size = MaterialButtonSize.Small,
        VectorPath? leadingIcon = null) =>
        MaterialSplitButton.Create(variant, label, onPrimary, trailingName, trailingIcon, isExpanded, onExpandedChange, size, leadingIcon);

    /// <summary>Builds a split button whose trailing button reports controlled external popup state.</summary>
    /// <remarks>
    /// Use this when an application hosts the popup elsewhere. The trailing region remains a button and calls
    /// <paramref name="onExpandedChange"/> with the next value; <paramref name="isExpanded"/> drives its selected
    /// shape and checked layer, and is reported as the button's toggled state.
    /// </remarks>
    public static Node ControlledSplitButton(
        MaterialButtonVariant variant,
        string label,
        Action onPrimary,
        string trailingName,
        VectorPath trailingIcon,
        Func<bool> isExpanded,
        Action<bool> onExpandedChange,
        MaterialButtonSize size = MaterialButtonSize.Small,
        VectorPath? leadingIcon = null) =>
        MaterialSplitButton.CreateControlledTrigger(variant, label, onPrimary, trailingName, trailingIcon, isExpanded, onExpandedChange, size, leadingIcon);

    /// <summary>Builds the split layout with Fuju's menu popup attached to the trailing control.</summary>
    /// <remarks>The standard Fuju menu host owns expanded state, arrow-key navigation, Escape and outside dismissal.</remarks>
    public static Node MenuSplitButton(
        MaterialButtonVariant variant,
        string label,
        Action onPrimary,
        string trailingName,
        VectorPath trailingIcon,
        MenuEntry[] menuItems,
        MaterialButtonSize size = MaterialButtonSize.Small,
        VectorPath? leadingIcon = null) =>
        MaterialSplitButton.CreateMenu(variant, label, onPrimary, trailingName, trailingIcon, menuItems, size, leadingIcon);

    /// <summary>Combines existing action controls with split-button shape geometry at the specified size.</summary>
    public static Node SplitButton(
        Node primaryAction,
        Node trailingAction,
        MaterialButtonSize size = MaterialButtonSize.Small) =>
        MaterialSplitButton.Create(primaryAction, trailingAction, size);

    /// <summary>Creates a toggle button with a label and an optional leading icon.</summary>
    /// <param name="isChecked">Reads the checked state; tracked.</param>
    /// <param name="onCheckedChange">Called with the new state when the button is activated.</param>
    /// <param name="label">The label.</param>
    /// <param name="size">The button size, from the shared button sizes.</param>
    /// <param name="icon">An optional leading icon.</param>
    /// <param name="name">The accessible name; defaults to <paramref name="label"/>.</param>
    /// <param name="height">A height other than the size's own, for a control that gives its toggles a bespoke height.</param>
    /// <param name="labelStyle">A label style other than the size's own; tracked when it reads state.</param>
    /// <param name="look">The container roles and corners, when they are not <see cref="MaterialToggleButtonStyles.Look"/>'s.</param>
    /// <param name="role">The accessibility role, a check box as ToggleButton.kt sets.</param>
    /// <param name="visualAlignment">Where the container sits in its at-least-48-pixel target.</param>
    public static Node ToggleButton(
        Func<bool> isChecked,
        Action<bool> onCheckedChange,
        string label,
        MaterialButtonSize size = MaterialButtonSize.Small,
        VectorPath? icon = null,
        string? name = null,
        float? height = null,
        Func<TextStyleToken>? labelStyle = null,
        MaterialToggleButtonLook? look = null,
        SemanticRole role = SemanticRole.CheckBox,
        Align visualAlignment = Align.Center) =>
        MaterialToggleButton.Create(isChecked, onCheckedChange, label, size, icon, name, height, labelStyle, look, role, visualAlignment);

    /// <summary>Creates a toggle button around content of the caller's own, such as a clock's hour and minute readout.</summary>
    /// <param name="content">The content, laid out inside the container.</param>
    /// <param name="isChecked">Reads the checked state; tracked.</param>
    /// <param name="onCheckedChange">Called with the new state when the button is activated.</param>
    /// <param name="size">The button size, from the shared button sizes.</param>
    /// <param name="name">The accessible name.</param>
    /// <param name="height">The container height; the size's own when omitted.</param>
    /// <param name="look">The container roles and corners, when they are not <see cref="MaterialToggleButtonStyles.Look"/>'s.</param>
    /// <param name="role">The accessibility role, a check box as ToggleButton.kt sets.</param>
    /// <param name="visualAlignment">Where the container sits in its at-least-48-pixel target.</param>
    public static Node ToggleButton(
        Node content,
        Func<bool> isChecked,
        Action<bool> onCheckedChange,
        MaterialButtonSize size = MaterialButtonSize.Small,
        string? name = null,
        float? height = null,
        MaterialToggleButtonLook? look = null,
        SemanticRole role = SemanticRole.CheckBox,
        Align visualAlignment = Align.Center) =>
        MaterialToggleButton.Create(content, isChecked, onCheckedChange, size, name, height, look, role, visualAlignment);

    /// <summary>Creates a passive elevated card with app supplied content.</summary>
    public static Node ElevatedCard(Node content) => MaterialCard.Elevated(content);

    /// <summary>Creates a passive elevated card drawn as a polygon from the shape family.</summary>
    /// <param name="content">The app supplied content.</param>
    /// <param name="shape">The polygon the card is drawn as.</param>
    public static Node ElevatedCard(Node content, MaterialPolygon shape) => MaterialCard.Elevated(content, shape);

    /// <summary>Creates a clickable elevated card.</summary>
    /// <param name="content">The app supplied content.</param>
    /// <param name="onClick">The action invoked by pointer, keyboard or assistive technology.</param>
    /// <param name="accessibleName">The card's accessible name.</param>
    /// <param name="enabled">Whether the card responds to activation.</param>
    /// <param name="shape">The polygon the card is drawn as, or <see langword="null"/> for the medium corner radius.</param>
    public static Node ElevatedCard(
        Node content,
        Action onClick,
        string accessibleName,
        bool enabled = true,
        MaterialPolygon? shape = null) =>
        MaterialCard.Elevated(content, onClick, accessibleName, enabled, shape);

    /// <summary>Creates a passive filled card with app supplied content.</summary>
    public static Node FilledCard(Node content) => MaterialCard.Filled(content);

    /// <summary>Creates a passive filled card drawn as a polygon from the shape family.</summary>
    /// <param name="content">The app supplied content.</param>
    /// <param name="shape">The polygon the card is drawn as.</param>
    public static Node FilledCard(Node content, MaterialPolygon shape) => MaterialCard.Filled(content, shape);

    /// <summary>Creates a clickable filled card.</summary>
    /// <param name="content">The app supplied content.</param>
    /// <param name="onClick">The action invoked by pointer, keyboard or assistive technology.</param>
    /// <param name="accessibleName">The card's accessible name.</param>
    /// <param name="enabled">Whether the card responds to activation.</param>
    /// <param name="shape">The polygon the card is drawn as, or <see langword="null"/> for the medium corner radius.</param>
    public static Node FilledCard(
        Node content,
        Action onClick,
        string accessibleName,
        bool enabled = true,
        MaterialPolygon? shape = null) =>
        MaterialCard.Filled(content, onClick, accessibleName, enabled, shape);

    /// <summary>Creates a passive outlined card with app supplied content.</summary>
    public static Node OutlinedCard(Node content) => MaterialCard.Outlined(content);

    /// <summary>Creates a passive outlined card drawn as a polygon from the shape family.</summary>
    /// <param name="content">The app supplied content.</param>
    /// <param name="shape">The polygon the card is drawn as.</param>
    public static Node OutlinedCard(Node content, MaterialPolygon shape) => MaterialCard.Outlined(content, shape);

    /// <summary>Creates a clickable outlined card.</summary>
    /// <param name="content">The app supplied content.</param>
    /// <param name="onClick">The action invoked by pointer, keyboard or assistive technology.</param>
    /// <param name="accessibleName">The card's accessible name.</param>
    /// <param name="enabled">Whether the card responds to activation.</param>
    /// <param name="shape">The polygon the card is drawn as, or <see langword="null"/> for the medium corner radius.</param>
    public static Node OutlinedCard(
        Node content,
        Action onClick,
        string accessibleName,
        bool enabled = true,
        MaterialPolygon? shape = null) =>
        MaterialCard.Outlined(content, onClick, accessibleName, enabled, shape);

    /// <summary>Creates an equal-card horizontal list that settles on a card after it is scrolled.</summary>
    /// <remarks>This list has no counterpart among the reference's carousels, which mask their items; see
    /// <c>MultiBrowseCarousel</c>, <c>HeroCarousel</c> and <c>UncontainedCarousel</c>.</remarks>
    /// <param name="items">Carousel item nodes, in reading order.</param>
    /// <param name="itemWidth">Stable width shared by every card in logical pixels.</param>
    /// <param name="accessibleName">Accessible name for the carousel region.</param>
    /// <param name="itemSpacing">Gap between items.</param>
    /// <param name="state">Reports the item shown and moves the carousel to another; see
    /// <see cref="MaterialCarouselState"/>.</param>
    /// <param name="userScrollEnabled">Whether the user may scroll the carousel, by gestures, the wheel, keys or
    /// assistive technology; by default always. The state and the keyboard focus still move it.</param>
    public static Node HorizontalCarousel(
        Node[] items,
        float itemWidth = 140,
        string? accessibleName = null,
        float itemSpacing = 8,
        MaterialCarouselState? state = null,
        Func<bool>? userScrollEnabled = null) =>
        MaterialCarousel.Horizontal(items, itemWidth, accessibleName, itemSpacing, state, userScrollEnabled);

    /// <summary>Creates an uncontained carousel: as many whole items of one width as fit, then one that is cut
    /// off, scrolling freely.</summary>
    /// <remarks>Items are measured once at <paramref name="itemWidth"/> plus the spacing and masked as they reach
    /// the edges.</remarks>
    /// <param name="items">Carousel item nodes, in reading order.</param>
    /// <param name="itemWidth">The width of a whole item.</param>
    /// <param name="accessibleName">Accessible name for the carousel region.</param>
    /// <param name="itemSpacing">Gap between items.</param>
    /// <param name="contentPadding">Space before the first item, after the last and across the
    /// carousel.</param>
    /// <param name="itemCornerRadius">The corner radius of each item's mask; zero masks to a rectangle.</param>
    /// <param name="fling">How the carousel comes to rest.</param>
    /// <param name="state">Reports the item shown and moves the carousel to another; see
    /// <see cref="MaterialCarouselState"/>.</param>
    /// <param name="userScrollEnabled">Whether the user may scroll the carousel, by gestures, the wheel, keys or
    /// assistive technology; by default always. The state and the keyboard focus still move it.</param>
    public static Node UncontainedCarousel(
        Node[] items,
        float itemWidth,
        string? accessibleName = null,
        float itemSpacing = 0,
        Insets contentPadding = default,
        float itemCornerRadius = 0,
        MaterialCarouselFling fling = MaterialCarouselFling.None,
        MaterialCarouselState? state = null,
        Func<bool>? userScrollEnabled = null) =>
        MaterialCarousel.HorizontalUncontained(
            items, itemWidth, accessibleName, itemSpacing, contentPadding, itemCornerRadius, fling, state,
            userScrollEnabled);

    /// <summary>Free-scrolling list whose items keep their own widths, for a mixed-aspect row.</summary>
    /// <remarks>The reference's carousels give every item one width; this is a list whose items take the
    /// reference's parallax scroll effect as they cross the edges.</remarks>
    /// <param name="items">Carousel item nodes, in reading order.</param>
    /// <param name="itemWidths">The width of each item, in the same order and count as <paramref name="items"/>.</param>
    /// <param name="accessibleName">Accessible name for the carousel region.</param>
    /// <param name="itemSpacing">Gap between items.</param>
    /// <param name="itemCornerRadius">The corner radius of each item's mask; zero masks to a rectangle.</param>
    /// <param name="state">Reports the item shown and moves the carousel to another; see
    /// <see cref="MaterialCarouselState"/>.</param>
    /// <param name="userScrollEnabled">Whether the user may scroll the carousel, by gestures, the wheel, keys or
    /// assistive technology; by default always. The state and the keyboard focus still move it.</param>
    public static Node UncontainedCarousel(
        Node[] items,
        float[] itemWidths,
        string? accessibleName = null,
        float itemSpacing = 8,
        float itemCornerRadius = 0,
        MaterialCarouselState? state = null,
        Func<bool>? userScrollEnabled = null) =>
        MaterialCarousel.HorizontalMixed(
            items, itemWidths, accessibleName, itemSpacing, itemCornerRadius, state, userScrollEnabled);

    /// <summary>Edge-to-edge list whose items fill its width and settle one at a time.</summary>
    /// <remarks>The reference has no full-screen carousel; this follows the Material 3 guidelines.</remarks>
    /// <param name="items">Carousel item nodes, in reading order.</param>
    /// <param name="accessibleName">Accessible name for the carousel region.</param>
    /// <param name="itemSpacing">Gap between items.</param>
    /// <param name="state">Reports the item shown and moves the carousel to another; see
    /// <see cref="MaterialCarouselState"/>.</param>
    /// <param name="userScrollEnabled">Whether the user may scroll the carousel, by gestures, the wheel, keys or
    /// assistive technology; by default always. The state and the keyboard focus still move it.</param>
    public static Node FullScreenCarousel(
        Node[] items,
        string? accessibleName = null,
        float itemSpacing = 16,
        MaterialCarouselState? state = null,
        Func<bool>? userScrollEnabled = null) =>
        MaterialCarousel.HorizontalFullScreen(items, accessibleName, itemSpacing, state, userScrollEnabled);

    /// <summary>Creates a multi-browse carousel: large items, then a medium and a small one.</summary>
    /// <remarks>Items are measured once at the large size and masked to the medium and small sizes as they move.
    /// The large size is the nearest to <paramref name="preferredItemWidth"/> that lets whole items fill the
    /// carousel.</remarks>
    /// <param name="items">Carousel item nodes, in reading order.</param>
    /// <param name="preferredItemWidth">The width large items aim for.</param>
    /// <param name="accessibleName">Accessible name for the carousel region.</param>
    /// <param name="itemSpacing">Gap between items.</param>
    /// <param name="minSmallItemWidth">The least width of a small item.</param>
    /// <param name="maxSmallItemWidth">The greatest width of a small item.</param>
    /// <param name="contentPadding">Space before the first item, after the last and across the
    /// carousel.</param>
    /// <param name="itemCornerRadius">The corner radius of each item's mask; zero masks to a rectangle.</param>
    /// <param name="fling">How the carousel comes to rest.</param>
    /// <param name="state">Reports the item shown and moves the carousel to another; see
    /// <see cref="MaterialCarouselState"/>.</param>
    /// <param name="userScrollEnabled">Whether the user may scroll the carousel, by gestures, the wheel, keys or
    /// assistive technology; by default always. The state and the keyboard focus still move it.</param>
    public static Node MultiBrowseCarousel(
        Node[] items,
        float preferredItemWidth,
        string? accessibleName = null,
        float itemSpacing = 0,
        float minSmallItemWidth = 40,
        float maxSmallItemWidth = 56,
        Insets contentPadding = default,
        float itemCornerRadius = 0,
        MaterialCarouselFling fling = MaterialCarouselFling.SingleAdvance,
        MaterialCarouselState? state = null,
        Func<bool>? userScrollEnabled = null) =>
        MaterialCarousel.HorizontalMultiBrowse(
            items, preferredItemWidth, accessibleName, itemSpacing, minSmallItemWidth, maxSmallItemWidth,
            contentPadding, itemCornerRadius, fling, state, userScrollEnabled);

    /// <summary>Creates a centred hero carousel: one large item with a small item on each side.</summary>
    /// <remarks>The first and the last items rest against the carousel's edges. With fewer than three items the
    /// large item starts at the leading edge.</remarks>
    /// <param name="items">Carousel item nodes, in reading order.</param>
    /// <param name="preferredItemWidth">The width large items aim for, or <see langword="null"/> for one large item
    /// that fills what the small items leave.</param>
    /// <param name="accessibleName">Accessible name for the carousel region.</param>
    /// <param name="itemSpacing">Gap between items.</param>
    /// <param name="minSmallItemWidth">The least width of a small item.</param>
    /// <param name="maxSmallItemWidth">The greatest width of a small item.</param>
    /// <param name="contentPadding">Space before the first item, after the last and across the
    /// carousel.</param>
    /// <param name="itemCornerRadius">The corner radius of each item's mask; zero masks to a rectangle.</param>
    /// <param name="fling">How the carousel comes to rest.</param>
    /// <param name="state">Reports the item shown and moves the carousel to another; see
    /// <see cref="MaterialCarouselState"/>.</param>
    /// <param name="userScrollEnabled">Whether the user may scroll the carousel, by gestures, the wheel, keys or
    /// assistive technology; by default always. The state and the keyboard focus still move it.</param>
    public static Node HeroCarousel(
        Node[] items,
        float? preferredItemWidth = null,
        string? accessibleName = null,
        float itemSpacing = 0,
        float minSmallItemWidth = 40,
        float maxSmallItemWidth = 56,
        Insets contentPadding = default,
        float itemCornerRadius = 0,
        MaterialCarouselFling fling = MaterialCarouselFling.SingleAdvance,
        MaterialCarouselState? state = null,
        Func<bool>? userScrollEnabled = null) =>
        MaterialCarousel.HorizontalCenteredHero(
            items, preferredItemWidth, accessibleName, itemSpacing, minSmallItemWidth, maxSmallItemWidth,
            contentPadding, itemCornerRadius, fling, state, userScrollEnabled);

    /// <summary>Creates a multi-browse carousel whose items are built by index as they come into view.</summary>
    /// <remarks>Source: carousel/Carousel.kt, whose carousels build each item by its index. Only the items in view,
    /// one either side of them and the item holding the keyboard focus are built; give the items one height, since
    /// the carousel is as tall as those it has built.</remarks>
    /// <param name="itemCount">The number of items; read as tracked state, so a change builds the items in view
    /// again.</param>
    /// <param name="itemContent">Builds the item at an index. It runs when the item comes into view, in a scope of
    /// its own that is disposed when the item leaves, so state an item must keep belongs outside it.</param>
    /// <param name="preferredItemWidth">The width large items aim for.</param>
    /// <param name="accessibleName">Accessible name for the carousel region.</param>
    /// <param name="itemSpacing">Gap between items.</param>
    /// <param name="minSmallItemWidth">The least width of a small item.</param>
    /// <param name="maxSmallItemWidth">The greatest width of a small item.</param>
    /// <param name="contentPadding">Space before the first item, after the last and across the
    /// carousel.</param>
    /// <param name="itemCornerRadius">The corner radius of each item's mask; zero masks to a rectangle.</param>
    /// <param name="fling">How the carousel comes to rest.</param>
    /// <param name="state">Reports the item shown and moves the carousel to another; see
    /// <see cref="MaterialCarouselState"/>.</param>
    /// <param name="userScrollEnabled">Whether the user may scroll the carousel, by gestures, the wheel, keys or
    /// assistive technology; by default always. The state and the keyboard focus still move it.</param>
    public static Node MultiBrowseCarousel(
        Func<int> itemCount,
        Func<int, Node> itemContent,
        float preferredItemWidth,
        string? accessibleName = null,
        float itemSpacing = 0,
        float minSmallItemWidth = 40,
        float maxSmallItemWidth = 56,
        Insets contentPadding = default,
        float itemCornerRadius = 0,
        MaterialCarouselFling fling = MaterialCarouselFling.SingleAdvance,
        MaterialCarouselState? state = null,
        Func<bool>? userScrollEnabled = null) =>
        MaterialCarousel.HorizontalMultiBrowse(
            MaterialCarouselItems.Built(itemCount, itemContent), preferredItemWidth, accessibleName, itemSpacing,
            minSmallItemWidth, maxSmallItemWidth, contentPadding, itemCornerRadius, fling, state, userScrollEnabled);

    /// <summary>Creates an uncontained carousel whose items are built by index as they come into view.</summary>
    /// <remarks>Source: carousel/Carousel.kt, whose carousels build each item by its index. Only the items in view,
    /// one either side of them and the item holding the keyboard focus are built; give the items one height, since
    /// the carousel is as tall as those it has built.</remarks>
    /// <param name="itemCount">The number of items; read as tracked state, so a change builds the items in view
    /// again.</param>
    /// <param name="itemContent">Builds the item at an index. It runs when the item comes into view, in a scope of
    /// its own that is disposed when the item leaves, so state an item must keep belongs outside it.</param>
    /// <param name="itemWidth">The width of a whole item.</param>
    /// <param name="accessibleName">Accessible name for the carousel region.</param>
    /// <param name="itemSpacing">Gap between items.</param>
    /// <param name="contentPadding">Space before the first item, after the last and across the
    /// carousel.</param>
    /// <param name="itemCornerRadius">The corner radius of each item's mask; zero masks to a rectangle.</param>
    /// <param name="fling">How the carousel comes to rest.</param>
    /// <param name="state">Reports the item shown and moves the carousel to another; see
    /// <see cref="MaterialCarouselState"/>.</param>
    /// <param name="userScrollEnabled">Whether the user may scroll the carousel, by gestures, the wheel, keys or
    /// assistive technology; by default always. The state and the keyboard focus still move it.</param>
    public static Node UncontainedCarousel(
        Func<int> itemCount,
        Func<int, Node> itemContent,
        float itemWidth,
        string? accessibleName = null,
        float itemSpacing = 0,
        Insets contentPadding = default,
        float itemCornerRadius = 0,
        MaterialCarouselFling fling = MaterialCarouselFling.None,
        MaterialCarouselState? state = null,
        Func<bool>? userScrollEnabled = null) =>
        MaterialCarousel.HorizontalUncontained(
            MaterialCarouselItems.Built(itemCount, itemContent), itemWidth, accessibleName, itemSpacing,
            contentPadding, itemCornerRadius, fling, state, userScrollEnabled);

    /// <summary>Creates a centred hero carousel whose items are built by index as they come into view.</summary>
    /// <remarks>Source: carousel/Carousel.kt, whose carousels build each item by its index. Only the items in view,
    /// one either side of them and the item holding the keyboard focus are built; give the items one height, since
    /// the carousel is as tall as those it has built.</remarks>
    /// <param name="itemCount">The number of items; read as tracked state, so a change builds the items in view
    /// again.</param>
    /// <param name="itemContent">Builds the item at an index. It runs when the item comes into view, in a scope of
    /// its own that is disposed when the item leaves, so state an item must keep belongs outside it.</param>
    /// <param name="preferredItemWidth">The width large items aim for, or <see langword="null"/> for one large item
    /// that fills what the small items leave.</param>
    /// <param name="accessibleName">Accessible name for the carousel region.</param>
    /// <param name="itemSpacing">Gap between items.</param>
    /// <param name="minSmallItemWidth">The least width of a small item.</param>
    /// <param name="maxSmallItemWidth">The greatest width of a small item.</param>
    /// <param name="contentPadding">Space before the first item, after the last and across the
    /// carousel.</param>
    /// <param name="itemCornerRadius">The corner radius of each item's mask; zero masks to a rectangle.</param>
    /// <param name="fling">How the carousel comes to rest.</param>
    /// <param name="state">Reports the item shown and moves the carousel to another; see
    /// <see cref="MaterialCarouselState"/>.</param>
    /// <param name="userScrollEnabled">Whether the user may scroll the carousel, by gestures, the wheel, keys or
    /// assistive technology; by default always. The state and the keyboard focus still move it.</param>
    public static Node HeroCarousel(
        Func<int> itemCount,
        Func<int, Node> itemContent,
        float? preferredItemWidth = null,
        string? accessibleName = null,
        float itemSpacing = 0,
        float minSmallItemWidth = 40,
        float maxSmallItemWidth = 56,
        Insets contentPadding = default,
        float itemCornerRadius = 0,
        MaterialCarouselFling fling = MaterialCarouselFling.SingleAdvance,
        MaterialCarouselState? state = null,
        Func<bool>? userScrollEnabled = null) =>
        MaterialCarousel.HorizontalCenteredHero(
            MaterialCarouselItems.Built(itemCount, itemContent), preferredItemWidth, accessibleName, itemSpacing,
            minSmallItemWidth, maxSmallItemWidth, contentPadding, itemCornerRadius, fling, state, userScrollEnabled);

    /// <summary>Creates an equal-card horizontal list whose cards are built by index as they come into view.</summary>
    /// <remarks>Only the cards in view, one either side of them and the card holding the keyboard focus are built;
    /// give the cards one height, since the list is as tall as the first it has built.</remarks>
    /// <param name="itemCount">The number of items; read as tracked state, so a change builds the items in view
    /// again.</param>
    /// <param name="itemContent">Builds the item at an index. It runs when the item comes into view, in a scope of
    /// its own that is disposed when the item leaves, so state an item must keep belongs outside it.</param>
    /// <param name="itemWidth">Stable width shared by every card in logical pixels.</param>
    /// <param name="accessibleName">Accessible name for the carousel region.</param>
    /// <param name="itemSpacing">Gap between items.</param>
    /// <param name="state">Reports the item shown and moves the carousel to another; see
    /// <see cref="MaterialCarouselState"/>.</param>
    /// <param name="userScrollEnabled">Whether the user may scroll the carousel, by gestures, the wheel, keys or
    /// assistive technology; by default always. The state and the keyboard focus still move it.</param>
    public static Node HorizontalCarousel(
        Func<int> itemCount,
        Func<int, Node> itemContent,
        float itemWidth = 140,
        string? accessibleName = null,
        float itemSpacing = 8,
        MaterialCarouselState? state = null,
        Func<bool>? userScrollEnabled = null) =>
        MaterialCarousel.Horizontal(
            MaterialCarouselItems.Built(itemCount, itemContent), itemWidth, accessibleName, itemSpacing, state,
            userScrollEnabled);

    /// <summary>Creates an edge-to-edge list whose items are built by index as they come into view.</summary>
    /// <remarks>Only the items in view, one either side of them and the item holding the keyboard focus are built;
    /// give the items one height, since the list is as tall as the first it has built.</remarks>
    /// <param name="itemCount">The number of items; read as tracked state, so a change builds the items in view
    /// again.</param>
    /// <param name="itemContent">Builds the item at an index. It runs when the item comes into view, in a scope of
    /// its own that is disposed when the item leaves, so state an item must keep belongs outside it.</param>
    /// <param name="accessibleName">Accessible name for the carousel region.</param>
    /// <param name="itemSpacing">Gap between items.</param>
    /// <param name="state">Reports the item shown and moves the carousel to another; see
    /// <see cref="MaterialCarouselState"/>.</param>
    /// <param name="userScrollEnabled">Whether the user may scroll the carousel, by gestures, the wheel, keys or
    /// assistive technology; by default always. The state and the keyboard focus still move it.</param>
    public static Node FullScreenCarousel(
        Func<int> itemCount,
        Func<int, Node> itemContent,
        string? accessibleName = null,
        float itemSpacing = 16,
        MaterialCarouselState? state = null,
        Func<bool>? userScrollEnabled = null) =>
        MaterialCarousel.HorizontalFullScreen(
            MaterialCarouselItems.Built(itemCount, itemContent), accessibleName, itemSpacing, state,
            userScrollEnabled);

    /// <summary>Creates an Assist chip for a contextual action.</summary>
    public static Node AssistChip(
        string label,
        Action onClick,
        VectorPath? leadingIcon = null,
        VectorPath? trailingIcon = null,
        bool elevated = false) =>
        MaterialChip.Assist(label, onClick, leadingIcon, trailingIcon, elevated);

    /// <summary>Creates an elevated Assist chip with a surface-container-low fill and level-1 elevation.</summary>
    public static Node ElevatedAssistChip(
        string label,
        Action onClick,
        VectorPath? leadingIcon = null,
        VectorPath? trailingIcon = null) =>
        MaterialChip.ElevatedAssist(label, onClick, leadingIcon, trailingIcon);

    /// <summary>Creates a Filter chip whose checked state is supplied by <paramref name="isSelected"/>.</summary>
    /// <param name="label">Visible and accessible label.</param>
    /// <param name="isSelected">Reads the current selection state.</param>
    /// <param name="onSelectedChange">Receives the toggled state when activated.</param>
    /// <param name="leadingIcon">Optional leading icon, commonly a checkmark when selected.</param>
    /// <param name="trailingIcon">Optional decorative trailing icon.</param>
    /// <param name="elevated">Uses the elevated surface treatment when true.</param>
    /// <param name="leadingIconWhenSelected">
    /// Shows the leading icon only while the chip is selected, as a filter chip's check is shown: the icon expands in
    /// and shrinks out, and the label moves with it.
    /// </param>
    public static Node FilterChip(
        string label,
        Func<bool> isSelected,
        Action<bool> onSelectedChange,
        VectorPath? leadingIcon = null,
        VectorPath? trailingIcon = null,
        bool elevated = false,
        bool leadingIconWhenSelected = false) =>
        MaterialChip.Filter(label, isSelected, onSelectedChange, leadingIcon, trailingIcon, elevated, leadingIconWhenSelected);

    /// <summary>Creates an elevated Filter chip.</summary>
    /// <param name="label">Visible and accessible label.</param>
    /// <param name="isSelected">Reads the current selection state.</param>
    /// <param name="onSelectedChange">Receives the toggled state when activated.</param>
    /// <param name="leadingIcon">Optional leading icon, commonly a checkmark when selected.</param>
    /// <param name="trailingIcon">Optional decorative trailing icon.</param>
    /// <param name="leadingIconWhenSelected">Shows the leading icon only while the chip is selected.</param>
    public static Node ElevatedFilterChip(
        string label,
        Func<bool> isSelected,
        Action<bool> onSelectedChange,
        VectorPath? leadingIcon = null,
        VectorPath? trailingIcon = null,
        bool leadingIconWhenSelected = false) =>
        MaterialChip.ElevatedFilter(label, isSelected, onSelectedChange, leadingIcon, trailingIcon, leadingIconWhenSelected);

    /// <summary>Creates an Input chip with explicit selection and a separate trailing removal action.</summary>
    /// <param name="label">Visible and accessible label.</param>
    /// <param name="isSelected">Reads the current selection state.</param>
    /// <param name="onSelectedChange">Receives the toggled state when the chip body is activated.</param>
    /// <param name="onRemove">Called only by the trailing remove button.</param>
    /// <param name="removeIcon">The visible glyph for the independent remove button.</param>
    /// <param name="leadingIcon">Optional leading icon.</param>
    /// <param name="avatar">Optional avatar node, shaped to a circle at <see cref="MaterialChip.AvatarSize"/>.</param>
    /// <remarks>The capsule hugs the label and the trailing glyph; the body's 48 px high target runs from the chip's
    /// start to the remove action's 32 by 48 px target over its glyph.</remarks>
    public static Node InputChip(
        string label,
        Func<bool> isSelected,
        Action<bool> onSelectedChange,
        Action onRemove,
        VectorPath removeIcon,
        VectorPath? leadingIcon = null,
        Node? avatar = null) =>
        MaterialChip.Input(label, isSelected, onSelectedChange, onRemove, removeIcon, leadingIcon, avatar);

    /// <summary>Creates an Input chip with explicit selection and no remove action: Chip.kt's InputChip without a
    /// trailing icon. The whole chip is one target.</summary>
    /// <param name="label">Visible and accessible label.</param>
    /// <param name="isSelected">Reads the current selection state.</param>
    /// <param name="onSelectedChange">Receives the toggled state when the chip is activated.</param>
    /// <param name="leadingIcon">Optional leading icon.</param>
    /// <param name="avatar">Optional avatar node, shaped to a circle at <see cref="MaterialChip.AvatarSize"/>.</param>
    public static Node InputChip(
        string label,
        Func<bool> isSelected,
        Action<bool> onSelectedChange,
        VectorPath? leadingIcon = null,
        Node? avatar = null) =>
        MaterialChip.Input(label, isSelected, onSelectedChange, leadingIcon, avatar);

    /// <summary>Creates a Suggestion chip for a contextual suggestion.</summary>
    public static Node SuggestionChip(string label, Action onClick, VectorPath? leadingIcon = null) => MaterialChip.Suggestion(label, onClick, leadingIcon);

    /// <summary>Creates an elevated Suggestion chip with a surface-container-low fill and level-1 elevation.</summary>
    public static Node ElevatedSuggestionChip(string label, Action onClick, VectorPath? leadingIcon = null) => MaterialChip.ElevatedSuggestion(label, onClick, leadingIcon);
}
