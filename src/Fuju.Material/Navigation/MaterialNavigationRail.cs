using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>Creates collapsed and expanded Material 3 Expressive desktop navigation rails.</summary>
/// <remarks>
/// Compose's collapsed wide rail is 96 pixels wide and uses an active 56 by 32 indicator; its expanded wide rail is as
/// wide as its widest destination, between 220 and 360 pixels, and uses a 56-pixel-high indicator that hugs the icon and
/// label. Ours: named group headings, a footer, and destinations that scroll when they outgrow the rail.
/// </remarks>
public static class MaterialNavigationRail
{
    // The reference's measurements for this control: fixed values, so they sit here rather than in the styles,
    // which draw with them. Each names the token it comes from.
    /// <summary>The collapsed wide rail width, from NavigationRailCollapsedTokens.ContainerWidth.</summary>
    public const float CollapsedWidth = 96;
    /// <summary>The rail's top content inset, from WideNavigationRail.kt's WNRTopPadding.</summary>
    public const float TopPadding = 44;
    /// <summary>The expanded rail's minimum width, from NavigationRailExpandedTokens.ContainerWidthMinimum.</summary>
    public const float ExpandedWidth = 220;
    /// <summary>The expanded rail's maximum width, from NavigationRailExpandedTokens.ContainerWidthMaximum.</summary>
    public const float ExpandedMaximumWidth = 360;
    /// <summary>The selected icon indicator's height and collapsed width.</summary>
    public const float IndicatorHeight = 32;
    /// <summary>The selected indicator width for a vertically arranged destination.</summary>
    public const float CollapsedIndicatorWidth = 56;
    /// <summary>The selected indicator height for a horizontally arranged destination.</summary>
    public const float ExpandedIndicatorHeight = 56;
    /// <summary>The baseline navigation icon's side length.</summary>
    public const float IconSize = 24;
    /// <summary>The collapsed destination's minimum height, from the baseline item container token.</summary>
    public const float CollapsedItemHeight = 64;
    /// <summary>
    /// The vertical space between a collapsed rail's destinations, from NavigationRailCollapsedTokens.ItemVerticalSpace;
    /// WideNavigationRail.kt animates it to 0 as the rail expands.
    /// </summary>
    public const float ItemVerticalSpace = 4;
    /// <summary>
    /// The expanded destination's minimum height once the rail no longer asks for the collapsed 64: the minimum
    /// interactive size, which the 56-pixel indicator exceeds.
    /// </summary>
    public const float ExpandedItemMinimumHeight = 48;
    /// <summary>
    /// The space between a header and the first destination, WideNavigationRail.kt's WNRHeaderPadding
    /// (NavigationRailBaselineItemTokens.HeaderSpaceMinimum).
    /// </summary>
    public const float HeaderSpace = 40;
    /// <summary>The expanded destination's minimum height, set by its 56-pixel active indicator.</summary>
    public const float ExpandedItemHeight = 56;
    /// <summary>The gap between icons and labels in collapsed layout, from NavigationRailVerticalItemTokens.</summary>
    public const float CollapsedIconLabelGap = 4;
    /// <summary>The gap between icons and labels in expanded layout, from NavigationRailHorizontalItemTokens.</summary>
    public const float ExpandedIconLabelGap = 8;
    /// <summary>
    /// The rail's own horizontal padding around its destinations, from WideNavigationRail.kt's WNRItemHorizontalPadding:
    /// the indicator spans what it leaves, and the content sits inside the indicator by
    /// <see cref="ExpandedItemContentPadding"/> (NavigationRailHorizontalItemTokens.FullWidthLeadingSpace).
    /// </summary>
    public const float ExpandedItemHorizontalInset = 20;
    /// <summary>The horizontal padding inside an expanded item.</summary>
    public const float ExpandedItemContentPadding = 16;
    /// <summary>
    /// The modal wide rail's expanded corner radius, from NavigationRailExpandedTokens.ModalContainerShape
    /// (ShapeKeyTokens.CornerLarge). The non-modal rail is square: its ContainerShape is CornerNone.
    /// </summary>
    public const float ExpandedCorner = 16;
    /// <summary>The footer's inset, a desktop spacing choice: the reference's rail has no footer.</summary>
    public const float SlotPadding = 12;
    /// <summary>The group-heading inset, a Gallery hook chosen to separate destination groups.</summary>
    public static readonly Insets GroupHeadingPadding = new(16, 12, 12, 4);

    /// <summary>Mounts an expanded navigation rail as a modal overlay at the logical start edge.</summary>
    internal static MaterialModalNavigationRailSession ShowModal(WindowHost host, Func<int> selectedIndex, Action<int> onSelected,
        MaterialNavigationRailEntry[] entries, float expandedWidth = MaterialNavigationRail.ExpandedWidth,
        string? accessibleName = null, bool? rightToLeft = null, Node? header = null) =>
        MaterialModalNavigationRailSession.Show(host, selectedIndex, onSelected, entries, expandedWidth, accessibleName, rightToLeft, header);

    /// <summary>
    /// Builds the reference's wide navigation rail: its container and its children follow
    /// <see cref="MaterialWideNavigationRailState"/>, which the caller drives with <c>Expand</c>, <c>Collapse</c> or
    /// <c>Toggle</c>.
    /// </summary>
    internal static Node Wide(MaterialWideNavigationRailState state, Func<int> selectedIndex, Action<int> onSelected,
        MaterialNavigationRailEntry[] entries, float expandedWidth = MaterialNavigationRail.ExpandedWidth,
        Node? header = null, Node? footer = null, string? accessibleName = null,
        ColorToken? containerColor = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        return Reactive.Untracked(() => Build(selectedIndex, onSelected, entries, MaterialNavigationRailMode.Collapsed,
            expandedWidth, header, footer, accessibleName, new RailDrive(null, state, Animated: true, Modal: false, containerColor)));
    }

    /// <summary>Builds a rail whose width follows the supplied expanded state without rebuilding its destinations.</summary>
    internal static Node CreateAnimated(Func<bool> expanded, Func<int> selectedIndex, Action<int> onSelected,
        MaterialNavigationRailEntry[] entries, float expandedWidth = MaterialNavigationRail.ExpandedWidth,
        Node? header = null, Node? footer = null, string? accessibleName = null,
        MaterialWideNavigationRailState? state = null, ColorToken? containerColor = null)
    {
        ArgumentNullException.ThrowIfNull(expanded);
        // The initial state is read once, untracked: the caller may build this rail in a Dynamic scope, and tracking the
        // expanded state here would rebuild the rail (and snap it to its target width) whenever it toggles.
        return Reactive.Untracked(() => Build(selectedIndex, onSelected, entries, MaterialNavigationRailMode.Collapsed,
            expandedWidth, header, footer, accessibleName,
            new RailDrive(state is null ? expanded : null, state, Animated: true, Modal: false, containerColor)));
    }

    /// <summary>Builds a navigation landmark with reactive selection and optional top and bottom content.</summary>
    /// <param name="selectedIndex">Returns the selected destination's zero-based index; group headings are not counted.</param>
    /// <param name="onSelected">Called with the destination index when selected.</param>
    /// <param name="entries">Destination and optional group-heading entries in visual order.</param>
    /// <param name="mode">Whether labels stack below icons or sit beside them.</param>
    /// <param name="expandedWidth">The expanded rail's minimum width, clamped to the Material 220–360 pixel range.</param>
    /// <param name="header">Optional content above the scrollable destinations.</param>
    /// <param name="footer">Optional content below the scrollable destinations.</param>
    /// <param name="accessibleName">The navigation landmark's accessible name.</param>
    internal static Node Create(
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialNavigationRailEntry[] entries,
        MaterialNavigationRailMode mode = MaterialNavigationRailMode.Collapsed,
        float expandedWidth = MaterialNavigationRail.ExpandedWidth,
        Node? header = null,
        Node? footer = null,
        string? accessibleName = null) =>
        // Building reads the selection once for the items' first state; reads made while building are untracked, as the
        // colour picker and the date pickers read their value, so that a caller's Dynamic scope does not rebuild the rail
        // — and lose its scroll offset — whenever the selection changes. The rail follows the selection with its own
        // bindings.
        Reactive.Untracked(() => Build(selectedIndex, onSelected, entries, mode, expandedWidth, header, footer,
            accessibleName, new RailDrive(null, null, Animated: false, Modal: false, null)));

    /// <summary>The expanded rail a modal overlay shows: the modal container, with its destinations returned for focus.</summary>
    internal static Node CreateModalPanel(Func<int> selectedIndex, Action<int> onSelected,
        MaterialNavigationRailEntry[] entries, float expandedWidth, Node? header, string? accessibleName,
        List<Node> destinations) =>
        Reactive.Untracked(() => Build(selectedIndex, onSelected, entries, MaterialNavigationRailMode.Expanded,
            expandedWidth, header, null, accessibleName, new RailDrive(null, null, Animated: false, Modal: true, null),
            destinations));

    /// <summary>What moves a rail between its two forms, and which container it stands on.</summary>
    /// <param name="Expanded">A caller's own expanded flag, followed; or <see langword="null"/>.</param>
    /// <param name="State">The reference's state object, followed; or <see langword="null"/>.</param>
    /// <param name="Animated">Whether the rail changes form at all.</param>
    /// <param name="Modal">Whether it is a modal rail's container and width spring.</param>
    /// <param name="ContainerColor">The container role, or <see langword="null"/> for the form's own.</param>
    internal sealed record RailDrive(Func<bool>? Expanded, MaterialWideNavigationRailState? State, bool Animated,
        bool Modal, ColorToken? ContainerColor)
    {
        /// <summary>
        /// Receives the node that holds the destinations, which a modal rail's collapsed stand-in hides while the modal
        /// one is up.
        /// </summary>
        public Action<Node>? ContentBuilt { get; init; }

        /// <summary>Runs when the rail enters a window, with the rail and the window.</summary>
        public Action<Node, WindowHost?>? Mounted { get; init; }

        /// <summary>Runs when the rail leaves its window.</summary>
        public Action? Unmounted { get; init; }
    }

    internal static Node Build(
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialNavigationRailEntry[] entries,
        MaterialNavigationRailMode mode,
        float expandedWidth,
        Node? header,
        Node? footer,
        string? accessibleName, RailDrive drive, List<Node>? destinationNodes = null)
    {
        ArgumentNullException.ThrowIfNull(selectedIndex);
        ArgumentNullException.ThrowIfNull(onSelected);
        ArgumentNullException.ThrowIfNull(entries);
        if (accessibleName is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);

        bool expanded = drive.State is { } state
            ? state.TargetValue == MaterialWideNavigationRailValue.Expanded
            : drive.Expanded is { } flag ? flag() : mode == MaterialNavigationRailMode.Expanded;
        var motion = new MaterialNavigationRailMotion(expanded, drive.Modal);
        var group = new MaterialNavigationGroup(horizontal: false);
        var destinations = new RailDestinations(motion);
        int destinationIndex = 0;
        foreach (MaterialNavigationRailEntry entry in entries)
        {
            ArgumentNullException.ThrowIfNull(entry);
            if (entry.IsHeading)
            {
                // Ours: a rail that changes form has no heading slot, so a heading takes no space in it.
                if (drive.Animated)
                    continue;
                TextNode heading = UI.Text(entry.Label).Style(MaterialNavigationRailStyles.Heading)
                    .Role(SemanticRole.Heading).Visible(expanded);
                destinations.AddHeading(UI.Stack(heading).Padding(MaterialNavigationRail.GroupHeadingPadding));
                continue;
            }

            int index = destinationIndex++;
            Node destination = group.Add(Item(entry, () => selectedIndex() == index, () => onSelected(index), motion),
                () => selectedIndex() == index, () => entry.IsEnabled);
            destinationNodes?.Add(destination);
            destinations.AddDestination(destination);
        }

        ScrollViewNode scroll = UI.ScrollView(destinations, ScrollAxes.Vertical).ScrollBars(false);
        scroll.Focusable(false);
        drive.ContentBuilt?.Invoke(scroll);
        float expandedMinimum = Math.Clamp(expandedWidth, MaterialNavigationRail.ExpandedWidth,
            MaterialNavigationRail.ExpandedMaximumWidth);
        var rail = new RailLayout(motion, drive, expandedMinimum, header, scroll, destinations,
            footer is null ? null : UI.Stack(footer).Padding(new Insets(MaterialNavigationRail.SlotPadding)));
        // Source: WideNavigationRail.kt, WideNavigationRailLayout: a Surface in colors.containerColor, or
        // colors.modalContainerColor for a modal rail, with the matching content colour, and no shadow: neither Surface
        // is given an elevation. The shape is WideNavigationRailDefaults.shape (CornerNone), or modalExpandedShape
        // (NavigationRailExpandedTokens.ModalContainerShape, CornerLarge) for the modal rail.
        rail.Background(drive.ContainerColor ?? (drive.Modal
                ? MaterialNavigationRailStyles.ModalContainer
                : MaterialNavigationRailStyles.Container))
            .Foreground(MaterialNavigationRailStyles.Content)
            .Clip()
            .Role(SemanticRole.Navigation)
            .DefaultName(() => accessibleName ?? MaterialText.PrimaryNavigation);
        if (drive.Modal)
            rail.CornerRadius(new RelativeCornerRadii(MaterialNavigationRail.ExpandedCorner));
        return rail;
    }

    /// <summary>One destination, as WideNavigationRailItem builds it.</summary>
    private static Node Item(MaterialNavigationRailEntry entry, Func<bool> selected, Action select,
        MaterialNavigationRailMotion motion)
    {
        // Source: WideNavigationRailItemDefaults.colors: a disabled destination's icon and label are the unselected
        // roles at DisabledAlpha; its indicator is not dimmed.
        float contentOpacity = entry.IsEnabled ? 1 : MaterialStateLayer.Disabled;
        Node icon = (entry.Icon is { } path ? (Node)UI.Icon(path) : UI.Stack())
            .Width(MaterialNavigationRail.IconSize).Height(MaterialNavigationRail.IconSize)
            .Style(() => MaterialNavigationRailStyles.Icon(selected()))
            .Opacity(contentOpacity);
        // Source: NavigationItem.kt, AnimatedNavigationItem: the label is NavigationRailVerticalItemTokens.LabelTextFont
        // (LabelMedium) only while the icon position is Top and the progress is under 0.5, and
        // NavigationRailHorizontalItemTokens.LabelTextFont (LabelLarge) otherwise; so an expanding rail's label changes
        // style as it starts to move and a collapsing one's at half way.
        TextNode label = UI.Text(entry.Label).MaxLines(1)
            .TextStyle(() => !motion.Expanded && motion.Items < 0.5f ? MaterialTypography.LabelMedium : MaterialTypography.LabelLarge)
            .Style(() => MaterialNavigationRailStyles.Label(selected(), motion.Expanded));
        Node indicator = UI.Stack().Style(MaterialNavigationRailStyles.Indicator);
        var item = new MaterialNavigationRailItemNode(motion, selected, indicator,
            MaterialNavigationBadge.Attach(icon, entry.Badge), label);
        indicator.Opacity(() => Math.Clamp(item.IndicatorProgress, 0, 1));
        label.Opacity(() => item.LabelAlpha * contentOpacity);
        // Source: NavigationItem.kt, IndicatorRipple: ripple() with no colour, composed outside the icon's and the
        // label's colour providers, so it draws in the rail's content colour; clipped to the indicator's shape, which is
        // also where its focus indication is drawn.
        var ripple = new MaterialRipple(MaterialNavigationRailStyles.Content, MaterialNavigationRailStyles.IndicatorRadius);
        Node surface = ripple.Wrap(UI.Stack(), item);
        item.AttachRipple(surface);
        return MaterialNavigationItem.Destination(item,
            new MaterialNavigationItemLook { Ripple = ripple, Surface = surface },
            selected, select, () => entry.IsEnabled, entry.Label);
    }

    /// <summary>
    /// The rail's destinations and headings in a column, as WideNavigationRailLayout measures and spaces its items.
    /// </summary>
    private sealed class RailDestinations : Layout
    {
        private readonly MaterialNavigationRailMotion _motion;
        private readonly List<bool> _isHeading = [];

        public RailDestinations(MaterialNavigationRailMotion motion)
        {
            _motion = motion;
            Binding<float>.Start(this, () => motion.Items + motion.Width, static (node, _) => ((RailDestinations)node).InvalidateLayout());
        }

        /// <summary>The widest destination as last measured: what an expanded rail's width is taken from.</summary>
        public float WidestDestination { get; private set; }

        public void AddDestination(Node node) { _isHeading.Add(false); AddChild(node); }

        public void AddHeading(Node node) { _isHeading.Add(true); AddChild(node); }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            float progress = Math.Clamp(Reactive.Untracked(() => _motion.Items), 0, 1);
            bool expanded = _motion.ExpandedNow;
            // Source: itemMinHeight animates between TopIconItemMinHeight (NavigationRailBaselineItemTokens.ContainerHeight)
            // and the minimum interactive size; itemVerticalSpacedBy between ItemVerticalSpace and 0.
            float minHeight = MaterialNavigationRail.CollapsedItemHeight
                + ((MaterialNavigationRail.ExpandedItemMinimumHeight - MaterialNavigationRail.CollapsedItemHeight) * progress);
            float spacing = MaterialNavigationRail.ItemVerticalSpace * (1 - progress);
            // Source: an expanded rail's item may be as wide as the rail may be, less WNRItemHorizontalPadding; a
            // collapsed one's as wide as the rail is. The rail passes its current minimum width as this layout's.
            float itemMaxWidth = Math.Max(MaterialNavigationRail.ExpandedItemMinimumHeight, expanded
                ? constraints.MaxWidth - MaterialNavigationRail.ExpandedItemHorizontalInset
                : constraints.MinWidth);
            float y = 0;
            float widest = 0;
            float width = constraints.MinWidth;
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                if (_isHeading[i])
                {
                    Size heading = child.Measure(new Constraints(0, constraints.MaxWidth, 0, float.PositiveInfinity));
                    child.Place(0, y);
                    y += heading.Height;
                    width = Math.Max(width, heading.Width);
                    continue;
                }

                Size size = child.Measure(new Constraints(
                    Math.Min(MaterialNavigationRail.ExpandedItemMinimumHeight, itemMaxWidth), itemMaxWidth,
                    minHeight, float.PositiveInfinity));
                child.Place(0, y);
                y += size.Height + spacing;
                widest = Math.Max(widest, size.Width);
            }

            if (children.Count > 0 && !_isHeading[^1])
                y -= spacing;
            WidestDestination = widest;
            return new Size(Math.Min(constraints.MaxWidth, Math.Max(width, widest)), Math.Max(0, y));
        }
    }

    /// <summary>
    /// The rail: WideNavigationRail.kt's WideNavigationRailLayout, with the header at the top of the padded area, the
    /// destinations below it and, ours, a footer at the bottom.
    /// </summary>
    private sealed class RailLayout : Layout
    {
        private readonly MaterialNavigationRailMotion _motion;
        private readonly RailDrive _drive;
        private readonly float _expandedMinimum;
        private readonly RailDestinations _destinations;
        private readonly Node? _header, _footer;
        private readonly Node _scroll;
        private Effect? _effect;
        private float _currentWidth;
        private float _actualMaxExpandedWidth;

        public RailLayout(MaterialNavigationRailMotion motion, RailDrive drive, float expandedMinimum, Node? header,
            ScrollViewNode scroll, RailDestinations destinations, Node? footer)
        {
            _motion = motion;
            _drive = drive;
            _expandedMinimum = expandedMinimum;
            _destinations = destinations;
            _header = header;
            _footer = footer;
            _scroll = scroll;
            if (header is not null)
                AddChild(header);
            AddChild(scroll);
            if (footer is not null)
                AddChild(footer);
            Binding<float>.Start(this, () => motion.Width, static (node, _) => ((RailLayout)node).InvalidateLayout());
        }

        protected override void OnMount()
        {
            _motion.Attach(WindowHost?.Clock);
            _drive.Mounted?.Invoke(this, WindowHost);
            if (_drive.State is { } state)
            {
                state.TargetChanged += OnStateTargetChanged;
                // The state may have moved on while the rail was out of the window.
                Retarget(state.TargetValue == MaterialWideNavigationRailValue.Expanded, animate: false);
            }
            else if (_drive.Expanded is { } expanded)
            {
                // A plain Func<bool> is followed from an effect, since nothing announces its changes.
                bool first = true;
                _effect = Effect.Start(() =>
                {
                    bool value = expanded();
                    bool animate = !first;
                    first = false;
                    Reactive.Untracked(() => { Retarget(value, animate); return 0; });
                });
            }
        }

        protected override void OnUnmount()
        {
            if (_drive.State is { } state)
                state.TargetChanged -= OnStateTargetChanged;
            _effect?.Dispose();
            _effect = null;
            _motion.Detach();
            _drive.Unmounted?.Invoke();
        }

        private void OnStateTargetChanged(bool expanded, bool animate) => Retarget(expanded, animate);

        private void Retarget(bool expanded, bool animate)
        {
            MaterialWideNavigationRailValue reached = expanded
                ? MaterialWideNavigationRailValue.Expanded
                : MaterialWideNavigationRailValue.Collapsed;
            if (expanded == _motion.ExpandedNow && !(_drive.State?.IsAnimating ?? false))
            {
                _drive.State?.Reach(reached);
                return;
            }

            _ = Settle(expanded, animate && WindowHost?.Clock.ReducesMotion != true, reached);
            InvalidateLayout();
        }

        /// <summary>Tells the state which value the rail has reached, once the width has finished moving.</summary>
        private async Task Settle(bool expanded, bool animate, MaterialWideNavigationRailValue reached)
        {
            if (await _motion.MoveTo(expanded, animate))
                _drive.State?.Reach(reached);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            // A child that is not visible is not among the children, so each is found by its node.
            int headerIndex = -1, scrollIndex = -1, footerIndex = -1;
            for (int i = 0; i < children.Count; i++)
            {
                Node node = children[i].Node;
                if (node == _scroll)
                    scrollIndex = i;
                else if (node == _header)
                    headerIndex = i;
                else if (node == _footer)
                    footerIndex = i;
            }

            float widthProgress = Reactive.Untracked(() => _motion.Width);
            bool expanded = _motion.ExpandedNow;
            // Source: Modifier.widthIn(max = ExpandedRailMaxWidth).
            float looseMax = Math.Min(constraints.MaxWidth, MaterialNavigationRail.ExpandedMaximumWidth);
            // Source: "if (constraints.minWidth == 0)": a rail given no width of its own animates between the collapsed
            // and the expanded minimum; one given a width keeps it.
            bool sized = constraints.MinWidth > 0;
            float minWidth = Lerp(MaterialNavigationRail.CollapsedWidth, _expandedMinimum, widthProgress);
            float actualMinWidth = sized ? Math.Min(constraints.MinWidth, looseMax) : Math.Min(minWidth, looseMax);
            float actualExpandedMinWidth = sized ? actualMinWidth : Math.Min(_expandedMinimum, looseMax);
            float widthFullRange = Lerp(MaterialNavigationRail.CollapsedWidth, MaterialNavigationRail.ExpandedMaximumWidth,
                widthProgress);

            float top = MaterialNavigationRail.TopPadding;
            Size headerSize = headerIndex >= 0
                ? children[headerIndex].Measure(new Constraints(0, looseMax, 0, constraints.MaxHeight))
                : default;
            // Source: the header sits at the top of the padded area, and WNRHeaderPadding follows one that has a height.
            float headerOffset = headerSize.Height > 0 ? headerSize.Height + MaterialNavigationRail.HeaderSpace : 0;
            Size footerSize = footerIndex >= 0
                ? children[footerIndex].Measure(new Constraints(0, looseMax, 0, constraints.MaxHeight))
                : default;
            float remaining = constraints.HasBoundedHeight
                ? Math.Max(0, constraints.MaxHeight - top - headerOffset - footerSize.Height)
                : float.PositiveInfinity;
            Size scrollSize = scrollIndex >= 0
                ? children[scrollIndex].Measure(new Constraints(actualMinWidth, Math.Max(actualMinWidth, looseMax), 0, remaining))
                : default;

            float width = actualMinWidth;
            if (expanded)
            {
                float widest = Math.Max(
                    (scrollIndex >= 0 ? _destinations.WidestDestination + MaterialNavigationRail.ExpandedItemHorizontalInset : 0),
                    headerSize.Width);
                if (widest > actualMinWidth && widest > actualExpandedMinWidth)
                {
                    // "Use widthFullRange so there's no jump in animation for when the expanded width has to be wider
                    // than actualExpandedMinWidth."
                    float widthConstrain = Math.Min(Math.Max(widest, actualExpandedMinWidth), constraints.MaxWidth);
                    width = Math.Min(widthFullRange, widthConstrain);
                    _actualMaxExpandedWidth = width;
                }
            }
            else if (_actualMaxExpandedWidth > 0)
            {
                width = Math.Clamp(widthFullRange, actualMinWidth, Math.Max(_currentWidth, actualMinWidth));
            }

            _currentWidth = width;
            float height = constraints.HasBoundedHeight
                ? constraints.MaxHeight
                : Math.Max(constraints.MinHeight, top + headerOffset + scrollSize.Height + footerSize.Height);
            if (headerIndex >= 0)
                children[headerIndex].Place(0, top);
            if (scrollIndex >= 0)
                children[scrollIndex].Place(0, top + headerOffset);
            if (footerIndex >= 0)
                children[footerIndex].Place(0, height - footerSize.Height);
            return new Size(width, height);
        }

        private static float Lerp(float from, float to, float fraction) => from + ((to - from) * fraction);
    }
}
