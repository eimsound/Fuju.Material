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
/// Compose's collapsed wide rail is 96 pixels wide and uses an active 56 by 32 indicator; its expanded wide rail spans
/// 220–360 pixels and uses a 56-pixel-high indicator. This desktop control uses those dimensions, keeps collapsed
/// labels visible for discoverability, and exposes named headings plus independently scrollable destination content
/// for grouped galleries.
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
    /// <summary>The vertical space between destinations, from NavigationRailBaselineItemTokens.ContainerVerticalSpace.</summary>
    public const float ItemVerticalSpace = 6;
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
    /// <summary>The collapsed destination's vertical content inset, a desktop spacing choice.</summary>
    public const float CollapsedItemVerticalPadding = 6;
    /// <summary>
    /// The modal wide rail's expanded corner radius, from NavigationRailExpandedTokens.ModalContainerShape
    /// (ShapeKeyTokens.CornerLarge). The non-modal rail is square: its ContainerShape is CornerNone.
    /// </summary>
    public const float ExpandedCorner = 16;
    /// <summary>The optional top and footer content inset, a desktop spacing choice.</summary>
    public const float SlotPadding = 12;
    /// <summary>The group-heading inset, a Gallery hook chosen to separate destination groups.</summary>
    public static readonly Insets GroupHeadingPadding = new(16, 12, 12, 4);

    /// <summary>Mounts an expanded navigation rail as a modal overlay at the logical start edge.</summary>
    internal static MaterialModalNavigationRailSession ShowModal(WindowHost host, Func<int> selectedIndex, Action<int> onSelected,
        MaterialNavigationRailEntry[] entries, float expandedWidth = MaterialNavigationRail.ExpandedWidth,
        string accessibleName = "Primary navigation", bool? rightToLeft = null) =>
        MaterialModalNavigationRailSession.Show(host, selectedIndex, onSelected, entries, expandedWidth, accessibleName, rightToLeft);
    /// <summary>
    /// Builds the reference's wide navigation rail: its container and its children follow
    /// <see cref="MaterialWideNavigationRailState"/>, which the caller drives with <c>Expand</c>, <c>Collapse</c> or
    /// <c>Toggle</c>.
    /// </summary>
    /// <param name="state">The rail's expand and collapse.</param>
    /// <param name="selectedIndex">The selected destination; tracked.</param>
    /// <param name="onSelected">Runs with the index of a destination the reader chose.</param>
    /// <param name="entries">The destinations, and the headings only an expanded rail shows.</param>
    /// <param name="expandedWidth">The expanded width, from 220 to 360 logical pixels.</param>
    /// <param name="header">Optional content above the destinations, such as a menu button or a logo.</param>
    /// <param name="footer">Optional content below them.</param>
    /// <param name="accessibleName">The navigation's name.</param>
    /// <param name="containerColor">The rail's container role; <see cref="MaterialColors.Surface"/> by default.</param>
    internal static Node Wide(MaterialWideNavigationRailState state, Func<int> selectedIndex, Action<int> onSelected,
        MaterialNavigationRailEntry[] entries, float expandedWidth = MaterialNavigationRail.ExpandedWidth,
        Node? header = null, Node? footer = null, string accessibleName = "Primary navigation",
        ColorToken? containerColor = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        return CreateAnimated(() => state.TargetValue == MaterialWideNavigationRailValue.Expanded, selectedIndex,
            onSelected, entries, expandedWidth, header, footer, accessibleName, state, containerColor);
    }

    /// <summary>Builds a rail whose width follows the supplied expanded state without rebuilding its destinations.</summary>
    internal static Node CreateAnimated(Func<bool> expanded, Func<int> selectedIndex, Action<int> onSelected,
        MaterialNavigationRailEntry[] entries, float expandedWidth = MaterialNavigationRail.ExpandedWidth,
        Node? header = null, Node? footer = null, string accessibleName = "Primary navigation",
        MaterialWideNavigationRailState? state = null, ColorToken? containerColor = null)
    {
        ArgumentNullException.ThrowIfNull(expanded);
        float maxWidth = Math.Clamp(expandedWidth, MaterialNavigationRail.ExpandedWidth,
            MaterialNavigationRail.ExpandedMaximumWidth);
        // The initial state is read once, untracked: the caller may build this rail in a Dynamic scope, and tracking the
        // expanded state here would rebuild the rail (and snap it to its target width) whenever it toggles.
        float initial = Reactive.Untracked(expanded) ? 1 : 0;
        return Reactive.Untracked(() => Build(selectedIndex, onSelected, entries, MaterialNavigationRailMode.Collapsed,
            expandedWidth, header, footer, accessibleName,
            new AnimatedRailWidth(() => expanded() ? 1 : 0, initial, maxWidth, state, containerColor)));
    }

    /// <summary>Builds a navigation landmark with reactive selection and optional top and bottom content.</summary>
    /// <param name="selectedIndex">Returns the selected destination's zero-based index; group headings are not counted.</param>
    /// <param name="onSelected">Called with the destination index when selected.</param>
    /// <param name="entries">Destination and optional group-heading entries in visual order.</param>
    /// <param name="mode">Whether labels stack below icons or sit beside them.</param>
    /// <param name="expandedWidth">Expanded rail width, clamped to the Material 220–360 pixel range.</param>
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
        string accessibleName = "Primary navigation") =>
        // Building reads the selection once for the items' first state; reads made while building are untracked, as the
        // colour picker and the date pickers read their value, so that a caller's Dynamic scope does not rebuild the rail
        // — and lose its scroll offset — whenever the selection changes. The rail follows the selection with its own
        // bindings.
        Reactive.Untracked(() => Build(selectedIndex, onSelected, entries, mode, expandedWidth, header, footer, accessibleName));

    private static Node Build(
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialNavigationRailEntry[] entries,
        MaterialNavigationRailMode mode,
        float expandedWidth,
        Node? header,
        Node? footer,
        string accessibleName, AnimatedRailWidth? animatedWidth = null)
    {
        ArgumentNullException.ThrowIfNull(selectedIndex);
        ArgumentNullException.ThrowIfNull(onSelected);
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);

        // Building the control reads the selection once; it is read untracked, as the colour picker and the date
        // pickers read their value, so that a caller's Dynamic scope does not rebuild the rail (and lose its scroll
        // offset) whenever the selection changes.
        int initialSelection = Reactive.Untracked(selectedIndex);
        RadioGroup group = RadioGroup.Vertical();
        ColumnLayout destinations = BuildDestinations(selectedIndex, onSelected, entries, mode, expandedWidth,
            initialSelection, group, animatedWidth);

        ScrollViewNode scroll = UI.ScrollView(UI.Column(destinations), ScrollAxes.Vertical).ScrollBars(false);
        scroll.Focusable(false);
        ColumnLayout rail = BuildRail(header, footer, scroll, accessibleName);
        ApplyContainer(rail, mode, expandedWidth, animatedWidth);
        return animatedWidth is null ? rail : animatedWidth.Wrap(rail);
    }

    /// <summary>The rail's destinations, each a radio-group member, with the headings an expanded rail shows.</summary>
    private static ColumnLayout BuildDestinations(
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialNavigationRailEntry[] entries,
        MaterialNavigationRailMode mode,
        float expandedWidth,
        int initialSelection,
        RadioGroup group,
        AnimatedRailWidth? animatedWidth)
    {
        ColumnLayout destinations = UI.Column().AlignItems(Align.Stretch)
            .Gap(mode == MaterialNavigationRailMode.Collapsed ? MaterialNavigationRail.ItemVerticalSpace : 0);
        int destinationIndex = 0;
        foreach (MaterialNavigationRailEntry entry in entries)
        {
            ArgumentNullException.ThrowIfNull(entry);
            if (entry.IsHeading)
            {
                if (animatedWidth is not null)
                    continue; // Dynamic rails have no heading slot, so a hidden heading consumes no vertical space.
                TextNode heading = UI.Text(entry.Label).Style(MaterialNavigationRailStyles.Heading)
                    .Role(SemanticRole.Heading).Visible(mode == MaterialNavigationRailMode.Expanded);
                destinations.Add(UI.Stack(heading).Padding(MaterialNavigationRail.GroupHeadingPadding));
                continue;
            }

            int index = destinationIndex++;
            float railWidth = mode == MaterialNavigationRailMode.Expanded
                ? Math.Clamp(expandedWidth, MaterialNavigationRail.ExpandedWidth, MaterialNavigationRail.ExpandedMaximumWidth)
                : MaterialNavigationRail.CollapsedWidth;
            Node destination = animatedWidth is null
                ? Item(entry, index, selectedIndex, onSelected, mode, railWidth, initialSelection)
                : AnimatedItem(entry, index, selectedIndex, onSelected, () => animatedWidth.Progress, expandedWidth);
            destinations.Add(group.Add(destination,
                () => selectedIndex() == index, () => onSelected(index),
                isEnabled: () => entry.IsEnabled));
        }

        return destinations;
    }

    /// <summary>The rail's column: the caller's header, the scrolling destinations and the caller's footer.</summary>
    private static ColumnLayout BuildRail(Node? header, Node? footer, ScrollViewNode scroll, string accessibleName)
    {
        ColumnLayout rail = UI.Column().AlignItems(Align.Stretch)
            .Padding(new Insets(0, MaterialNavigationRail.TopPadding, 0, 0))
            .Role(SemanticRole.Navigation)
            .Semantics(s => s.Name(accessibleName));
        if (header is not null)
            rail.Add(UI.Stack(header).Padding(new Insets(MaterialNavigationRail.SlotPadding)));
        rail.Add(scroll.Grow());
        if (footer is not null)
            rail.Add(UI.Stack(footer).Padding(new Insets(MaterialNavigationRail.SlotPadding)));
        return rail;
    }

    /// <summary>
    /// The container a rail that does not animate keeps for its whole life; the animated one paints both in
    /// <see cref="AnimatedRailWidth"/>, since its role changes with the width.
    /// </summary>
    private static void ApplyContainer(ColumnLayout rail, MaterialNavigationRailMode mode, float expandedWidth,
        AnimatedRailWidth? animatedWidth)
    {
        if (animatedWidth is not null)
            return;

        // NavigationRailCollapsedTokens puts a collapsed rail on the surface role with no corner;
        // NavigationRailExpandedTokens puts an expanded one on the surface container with a large corner.
        if (mode == MaterialNavigationRailMode.Expanded)
        {
            rail.Background(MaterialColors.SurfaceContainer)
                .CornerRadius(new RelativeCornerRadii(MaterialNavigationRail.ExpandedCorner));
        }
        else
        {
            rail.Background(MaterialColors.Surface);
        }

        rail.Width(mode == MaterialNavigationRailMode.Expanded
            ? Math.Clamp(expandedWidth, MaterialNavigationRail.ExpandedWidth, MaterialNavigationRail.ExpandedMaximumWidth)
            : MaterialNavigationRail.CollapsedWidth);
    }

    private sealed class AnimatedRailWidth : Layout
    {
        private Animated<float>? _width;
        private Effect? _effect;
        private float _target;
        private readonly float _expandedWidth;
        internal float Progress => Math.Clamp(_width?.Value ?? _target, 0, 1);
        private float Width => MaterialNavigationRail.CollapsedWidth +
            (_expandedWidth - MaterialNavigationRail.CollapsedWidth) * Progress;
        private readonly MaterialWideNavigationRailState? _state;
        private readonly ColorToken? _containerColor;
        internal AnimatedRailWidth(Func<float> target, float initial, float expandedWidth,
            MaterialWideNavigationRailState? state = null, ColorToken? containerColor = null)
        {
            this.target = target;
            _target = initial;
            _expandedWidth = expandedWidth;
            _state = state;
            _containerColor = containerColor;
        }
        private readonly Func<float> target;
        internal Node Wrap(Node child) { AddChild(child); return this; }
        protected override void OnMount()
        {
            _width = Animated.Create(_target, WindowHost?.Clock);
            // A state the caller drives pushes its target here; a plain Func<bool> is read by the frame effect instead,
            // since a property it reads is not tracked on its own.
            if (_state is not null)
                _state.TargetChanged += OnStateTargetChanged;
            _effect = Effect.Start(() =>
            {
                if (_state is null)
                    Retarget(target());
                _ = _width?.Value;
                InvalidateLayout();
            });
        }

        private void OnStateTargetChanged(bool expanded) => Retarget(expanded ? 1 : 0);
        private void Retarget(float value)
        {
            if (value == _target)
            {
                return;
            }
            _target = value;
            if (_width is not { } animation)
            {
                return;
            }
            MaterialWideNavigationRailValue reached = value >= .5f
                ? MaterialWideNavigationRailValue.Expanded
                : MaterialWideNavigationRailValue.Collapsed;
            if (WindowHost?.Clock.ReducesMotion == true)
            {
                animation.SnapTo(value);
                _state?.Reach(reached);
            }
            else
            {
                _ = Settle(animation, value, reached);
            }

            InvalidateLayout();
        }

        /// <summary>Tells the state which value the rail has reached, once the width has finished moving.</summary>
        private async Task Settle(Animated<float> animation, float value, MaterialWideNavigationRailValue reached)
        {
            // Source: WideNavigationRail.kt uses MotionSchemeKeyTokens.DefaultSpatial for the non-modal rail's width;
            // its modal form uses FastSpatial.
            if (await animation.AnimateTo(value, MaterialMotion.SpatialDefault))
                _state?.Reach(reached);
        }
        /// <summary>
        /// The rail's container: the non-modal wide rail keeps NavigationRailCollapsedTokens.ContainerColor (Surface) and
        /// ContainerShape (CornerNone) in both states; a caller may name another role, as WideNavigationRailColors does.
        /// Ours: the reference also casts a level-2 shadow, which this package leaves to the tone.
        /// </summary>
        protected override void PaintContent(PaintContext context)
        {
            Size size = Bounds.Size;
            if (size.Width <= 0 || size.Height <= 0)
                return;
            context.FillQuad(new Rect(0, 0, size.Width, size.Height),
                context.Theme.Get(_containerColor ?? MaterialColors.Surface), default, default, default);
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            float width = Math.Max(0, Width);
            children[0].Measure(constraints.WithWidth(width));
            children[0].Place(0, 0);
            return new Size(width, children[0].Size.Height);
        }
        protected override void OnUnmount()
        {
            if (_state is not null)
                _state.TargetChanged -= OnStateTargetChanged;
            _effect?.Dispose(); _effect = null;
            _width?.Stop(); _width = null;
        }
    }

    private static Node AnimatedItem(MaterialNavigationRailEntry entry, int index, Func<int> selectedIndex,
        Action<int> onSelected, Func<float> progress, float expandedWidth)
    {
        Node icon = entry.Icon is { } path
            ? UI.Icon(path).Width(MaterialNavigationRail.IconSize).Height(MaterialNavigationRail.IconSize)
            : UI.Stack().Width(MaterialNavigationRail.IconSize).Height(MaterialNavigationRail.IconSize);
        TextNode label = UI.Text(entry.Label).TextStyle(MaterialTypography.LabelMedium).MaxLines(1)
            .Foreground(() => selectedIndex() == index ? MaterialNavigationRailStyles.ActiveContent : MaterialNavigationRailStyles.InactiveContent);
        icon.Foreground(() => selectedIndex() == index ? MaterialNavigationRailStyles.ExpandedActiveContent : MaterialNavigationRailStyles.InactiveContent);
        bool Selected() => selectedIndex() == index;
        ColorToken ContentColor() => Selected()
            ? (progress() >= .5f ? MaterialNavigationRailStyles.ExpandedActiveContent : MaterialNavigationRailStyles.ActiveContent)
            : MaterialNavigationRailStyles.InactiveContent;
        var item = new RailIndicator(Selected, progress, Math.Clamp(expandedWidth,
            MaterialNavigationRail.ExpandedWidth, MaterialNavigationRail.ExpandedMaximumWidth));
        var ripple = new MaterialRipple(MaterialNavigationRailStyles.InactiveContent) { ContentColorSource = ContentColor };
        Node visual = ripple.Wrap(UI.Stack().Clip(), item);
        item.SetVisual(visual, new AnimatedDestinationContent(progress, icon, label));
        return MaterialNavigationItem.Destination(item, new MaterialNavigationItemLook
        {
            Item = () => MaterialNavigationRailStyles.Item(Selected(), progress() >= .5f),
            Ripple = ripple,
            Surface = visual,
        }, Selected, () => onSelected(index), () => entry.IsEnabled, entry.Label);
    }

    private sealed class AnimatedDestinationContent : Layout
    {
        private readonly Func<float> _progress;
        internal AnimatedDestinationContent(Func<float> progress, Node icon, Node label)
        {
            _progress = progress;
            AddChild(icon); AddChild(UI.Stack(label).Clip());
        }
        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            float p = Math.Clamp(_progress(), 0, 1);
            float w = constraints.MaxWidth;
            float h = constraints.HasBoundedHeight
                ? constraints.MaxHeight
                : MaterialNavigationRail.CollapsedItemHeight +
                    (MaterialNavigationRail.ExpandedItemHeight - MaterialNavigationRail.CollapsedItemHeight) * p;
            float itemWidth = w - (MaterialNavigationRail.ExpandedItemHorizontalInset * 2) * p;
            // Expanded, the icon sits one content padding inside the indicator, which itself sits one rail padding in.
            float expandedIconX = MaterialNavigationRail.ExpandedItemHorizontalInset +
                MaterialNavigationRail.ExpandedItemContentPadding;
            float iconX = ((w - MaterialNavigationRail.IconSize) / 2 * (1 - p)) + (expandedIconX * p);
            Size labelSize = children[1].Measure(new Constraints(0, Math.Max(0, itemWidth - 64), 0, h));
            // The indicator is the row's own middle: 32 dp high when the rail is collapsed, 56 when it is expanded, and the
            // icon is centred in it, so the icon, the label's line and the pill cannot drift apart mid-move.
            float pillHeight = MaterialNavigationRail.IndicatorHeight +
                (MaterialNavigationRail.ExpandedIndicatorHeight - MaterialNavigationRail.IndicatorHeight) * p;
            float pillY = (h - pillHeight) / 2;
            float iconY = pillY + ((pillHeight - MaterialNavigationRail.IconSize) / 2);
            // The label starts under the icon and ends beside it: it rises onto the icon's own line over the first half of
            // the move and only then travels across, so an intermediate frame reads as a label settling rather than one
            // drifting diagonally away from its icon.
            float risen = Math.Clamp(p * 2, 0, 1);
            float labelX = (w - labelSize.Width) / 2 * (1 - p) +
                (iconX + MaterialNavigationRail.IconSize + MaterialNavigationRail.ExpandedIconLabelGap * p) * p;
            float collapsedLabelY = iconY + MaterialNavigationRail.IconSize + MaterialNavigationRail.CollapsedIconLabelGap;
            float expandedLabelY = pillY + ((pillHeight - labelSize.Height) / 2);
            float labelY = collapsedLabelY + ((expandedLabelY - collapsedLabelY) * risen);
            children[0].Measure(Constraints.Tight(new Size(MaterialNavigationRail.IconSize, MaterialNavigationRail.IconSize)));
            children[0].Place(iconX, iconY);
            children[1].Place(Math.Clamp(labelX, 0, Math.Max(0, w - labelSize.Width)), labelY);
            return constraints.Constrain(new Size(w, h));
        }
    }

    private static Node Item(MaterialNavigationRailEntry entry, int index, Func<int> selectedIndex,
        Action<int> onSelected, MaterialNavigationRailMode mode, float railWidth, int initialSelection)
    {
        bool expanded = mode == MaterialNavigationRailMode.Expanded;
        Node icon = entry.Icon is { } path
            ? UI.Icon(path).Width(MaterialNavigationRail.IconSize).Height(MaterialNavigationRail.IconSize)
            : UI.Stack().Width(MaterialNavigationRail.IconSize).Height(MaterialNavigationRail.IconSize);
        TextNode label = UI.Text(entry.Label)
            .TextStyle(expanded ? MaterialTypography.LabelLarge : MaterialTypography.LabelMedium)
            .Foreground(() => Selected() ? MaterialNavigationRailStyles.ActiveContent : MaterialNavigationRailStyles.InactiveContent)
            .MaxLines(1);
        icon.Foreground(() => Selected() ? MaterialNavigationRailStyles.ExpandedActiveContent : MaterialNavigationRailStyles.InactiveContent);
        bool Selected() => selectedIndex() == index;
        ColorToken ContentColor() => Selected()
            ? expanded ? MaterialNavigationRailStyles.ExpandedActiveContent : MaterialNavigationRailStyles.ActiveContent
            : MaterialNavigationRailStyles.InactiveContent;
        var item = UI.Stack().AlignItems(Align.Center);
        float width = expanded
            ? railWidth - MaterialNavigationRail.ExpandedItemHorizontalInset * 2
            : MaterialNavigationRail.CollapsedIndicatorWidth;
        float height = expanded ? MaterialNavigationRail.ExpandedIndicatorHeight : MaterialNavigationRail.IndicatorHeight;
        Node pillContent;
        if (expanded)
        {
            pillContent = UI.Row(icon, label).AlignItems(Align.Center)
                .Gap(MaterialNavigationRail.ExpandedIconLabelGap)
                .AlignSelf(Align.Stretch)
                .Padding(new Insets(MaterialNavigationRail.ExpandedItemContentPadding, 0));
        }
        else
        {
            pillContent = UI.Stack(icon).AlignItems(Align.Center);
        }

        var ripple = new MaterialRipple(MaterialNavigationRailStyles.InactiveContent) { ContentColorSource = ContentColor };
        Node visual = ripple.Wrap(pillContent, item);
        Node indicator = new RailIndicator(Selected, visual, width, height);
        item.Add(expanded ? indicator : UI.Column(indicator, label).AlignItems(Align.Center)
            .Gap(MaterialNavigationRail.CollapsedIconLabelGap)
            .Padding(new Insets(0, MaterialNavigationRail.CollapsedItemVerticalPadding)));
        return MaterialNavigationItem.Destination(
            item.MinHeight(expanded ? MaterialNavigationRail.ExpandedItemHeight : MaterialNavigationRail.CollapsedItemHeight),
            new MaterialNavigationItemLook
            {
                Item = () => MaterialNavigationRailStyles.Item(Selected(), expanded),
                Ripple = ripple,
                Surface = visual,
            }, Selected, () => onSelected(index), () => entry.IsEnabled, entry.Label);
    }

    // NavigationRail.kt animates the backdrop independently of the fixed-size ripple.
    private sealed class RailIndicator : Layout, IAnimator
    {
        private readonly Node _backdrop = UI.Stack().Style(IndicatorStyle);
        private readonly Size _size;
        private readonly Func<float>? _progress;
        private readonly float _expandedWidth;
        private Track _width, _opacity;
        private bool _dynamic;

        internal RailIndicator(Func<bool> selected, Node visual, float width, float height)
        {
            _size = new Size(width, height);
            AddChild(_backdrop);
            AddChild(visual);
            Retarget(selected());
            Binding<bool>.Start(this, selected, static (node, value) => ((RailIndicator)node).Retarget(value));
        }

        internal RailIndicator(Func<bool> selected, Func<float> progress, float expandedWidth)
        {
            _size = default;
            _progress = progress;
            _expandedWidth = expandedWidth;
            _dynamic = true;
            AddChild(_backdrop);
            Retarget(selected());
            Binding<bool>.Start(this, selected, static (node, value) => ((RailIndicator)node).Retarget(value));
        }

        internal void SetVisual(Node rippleLayer, Node content) { AddChild(rippleLayer); AddChild(content); }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            float p = _dynamic ? Math.Clamp(_progress!(), 0, 1) : 1;
            Size size = _dynamic
                ? constraints.Constrain(new Size(Math.Min(constraints.MaxWidth, _expandedWidth),
                    MaterialNavigationRail.CollapsedItemHeight + (MaterialNavigationRail.ExpandedItemHeight - MaterialNavigationRail.CollapsedItemHeight) * p))
                : constraints.Constrain(_size);
            float widestPill = Math.Min(size.Width - 40, _expandedWidth - 40);
            float pillWidth = _dynamic
                ? Math.Max(0, MaterialNavigationRail.CollapsedIndicatorWidth
                    + ((widestPill - MaterialNavigationRail.CollapsedIndicatorWidth) * p))
                : size.Width;
            float pillHeight = _dynamic
                ? MaterialNavigationRail.IndicatorHeight + (MaterialNavigationRail.ExpandedIndicatorHeight - MaterialNavigationRail.IndicatorHeight) * p
                : size.Height;
            float width = pillWidth * Math.Clamp(_width.Value.X, 0, 1);
            children[0].Measure(Constraints.Tight(new Size(width, pillHeight)));
            children[0].Place((size.Width - width) / 2, (size.Height - pillHeight) / 2);
            // The pill sits in the middle of its row at every point of the move, and the content is centred on the pill:
            // a formula that only met the middle at the two ends left the icon a few pixels off it in between.
            float pillY = (size.Height - pillHeight) / 2;
            float pillX = (size.Width - pillWidth) / 2;
            children[1].Measure(Constraints.Tight(new Size(pillWidth, pillHeight)));
            children[1].Place(pillX, pillY);
            if (_dynamic)
            {
                children[0].Place((size.Width - width) / 2, pillY);
                children[2].Measure(Constraints.Tight(size));
                children[2].Place(0, 0);
            }
            return size;
        }

        private void Retarget(bool selected)
        {
            Vector4 target = new(selected ? 1f : 0f, 0, 0, 0);
            if (WindowHost?.Clock is { ReducesMotion: false } clock && target != _width.Target)
            {
                _width.StartSpring(_width.Value, target, MaterialMotion.SpatialFast);
                _opacity.StartSpring(_opacity.Value, target, MaterialMotion.EffectsDefault);
                clock.Add(this);
            }
            else if (target != _width.Target || WindowHost is null)
            {
                WindowHost?.Clock.Remove(this);
                _width.SnapTo(target);
                _opacity.SnapTo(target);
                UpdateVisual();
            }
        }

        private void UpdateVisual()
        {
            _backdrop.GroupOpacity = _opacity.Value.X;
            InvalidateLayout();
        }

        bool IAnimator.Tick(TimeSpan now, bool reduceMotion)
        {
            bool running = _width.Advance(now, reduceMotion) | _opacity.Advance(now, reduceMotion);
            UpdateVisual();
            return running;
        }

        protected override void OnUnmount() => WindowHost?.Clock.Remove(this);
    }

    private static Style? s_indicator;

    private static Style IndicatorStyle => s_indicator ??= new Style()
        .Background(MaterialNavigationRailStyles.ActiveIndicator)
        .CornerRadius(MaterialNavigationRailStyles.IndicatorRadius)
        .Frozen();
}
