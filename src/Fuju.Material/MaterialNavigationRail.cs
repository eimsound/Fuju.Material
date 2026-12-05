// The dimensions and colour roles are from androidx.compose.material3 1.5.0, revision
// 919e948eaa351c590e7e6fc89d4014fad7a6e78c; see MaterialTokens.md and NavigationRail.kt/WideNavigationRail.kt.

using System.Numerics;
using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Input;
using Fuju.Platform;
using Fuju.Styling;
using Fuju.Theming;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>A destination or group heading in a <see cref="MaterialNavigationRail"/>.</summary>
public sealed class MaterialNavigationRailEntry
{
    private MaterialNavigationRailEntry(string label, VectorPath? icon, bool isHeading, bool isEnabled)
    {
        Label = label;
        Icon = icon;
        IsHeading = isHeading;
        IsEnabled = isEnabled;
    }

    /// <summary>The destination or heading text.</summary>
    public string Label { get; }

    /// <summary>The optional destination icon.</summary>
    public VectorPath? Icon { get; }

    /// <summary>Whether this entry labels a destination group.</summary>
    public bool IsHeading { get; }

    /// <summary>Whether this destination can be selected. Headings are always enabled.</summary>
    public bool IsEnabled { get; }

    /// <summary>Creates an enabled destination, optionally with an icon.</summary>
    public static MaterialNavigationRailEntry Destination(string label, VectorPath? icon = null, bool isEnabled = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        return new(label, icon, false, isEnabled);
    }

    /// <summary>Creates a group heading. Headings are visible only while the rail is expanded.</summary>
    public static MaterialNavigationRailEntry GroupHeading(string label)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        return new(label, null, true, true);
    }
}

/// <summary>The collapsed and expanded desktop navigation rail from Material 3 Expressive.</summary>
public enum MaterialNavigationRailMode : byte
{
    /// <summary>A 96-pixel rail with vertically stacked icons and labels.</summary>
    Collapsed,

    /// <summary>A 220-pixel rail with icons and labels arranged horizontally.</summary>
    Expanded,
}

/// <summary>Material navigation rail dimensions and its item state styles.</summary>
public static class MaterialNavigationRailStyles
{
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

    /// <summary>The vertical space between collapsed destinations, from NavigationRailCollapsedTokens.</summary>
    public const float ItemVerticalSpace = 4;

    /// <summary>The expanded destination's minimum height, set by its 56-pixel active indicator.</summary>
    public const float ExpandedItemHeight = 56;

    /// <summary>The gap between icons and labels in collapsed layout, from NavigationRailVerticalItemTokens.</summary>
    public const float CollapsedIconLabelGap = 4;

    /// <summary>The gap between icons and labels in expanded layout, from NavigationRailHorizontalItemTokens.</summary>
    public const float ExpandedIconLabelGap = 8;

    /// <summary>The horizontal inset between expanded items and the rail edge.</summary>
    public const float ExpandedItemHorizontalInset = 20;

    /// <summary>The horizontal padding inside an expanded item.</summary>
    public const float ExpandedItemContentPadding = 16;

    /// <summary>
    /// The expanded rail's corner radius, from NavigationRailExpandedTokens.ContainerShape (ShapeKeyTokens.CornerLarge).
    /// </summary>
    public const float ExpandedCorner = 16;

    /// <summary>The collapsed destination's vertical content inset, a desktop spacing choice.</summary>
    public const float CollapsedItemVerticalPadding = 6;

    /// <summary>The group-heading inset, a Gallery hook chosen to separate destination groups.</summary>
    public static readonly Insets GroupHeadingPadding = new(16, 12, 12, 4);

    /// <summary>The optional top and footer content inset, a desktop spacing choice.</summary>
    public const float SlotPadding = 12;

    /// <summary>The Material active indicator's full pill shape.</summary>
    public static readonly MetricToken IndicatorRadius = MaterialShapes.Full;

    /// <summary>The destination icon and label while selected.</summary>
    public static readonly ColorToken ActiveContent = MaterialColors.Secondary;

    /// <summary>The selected expanded item's content role, from NavigationRailColorTokens.ItemActiveIcon.</summary>
    public static readonly ColorToken ExpandedActiveContent = MaterialColors.OnSecondaryContainer;

    /// <summary>The selected destination's active indicator.</summary>
    public static readonly ColorToken ActiveIndicator = MaterialColors.SecondaryContainer;

    /// <summary>The inactive destination icon and label.</summary>
    public static readonly ColorToken InactiveContent = MaterialColors.OnSurfaceVariant;

    // Source: androidx.compose.material3 1.5.0, NavigationRailColorTokens.kt maps state-layer content to onSecondaryContainer;
    // ColorScheme.kt provides #4A4458 and #E8DEF8, while StateTokens.kt supplies the 0.08 and 0.10 opacities.
    /// <summary>The content-coloured hover layer, at Material's 0.08 state opacity.</summary>
    public static readonly ColorToken HoverLayer = ColorToken.Define(
        Color.Hex(0x4A4458).WithAlpha(MaterialStateLayer.Hover),
        Color.Hex(0xE8DEF8).WithAlpha(MaterialStateLayer.Hover), HighContrastRole.Transparent);

    // Source: NavigationRailColorTokens.kt uses the same onSecondaryContainer state-layer color; StateTokens.kt defines 0.10.
    /// <summary>The content-coloured pressed layer, at Material's 0.10 state opacity.</summary>
    public static readonly ColorToken PressedLayer = ColorToken.Define(
        Color.Hex(0x4A4458).WithAlpha(MaterialStateLayer.Pressed),
        Color.Hex(0xE8DEF8).WithAlpha(MaterialStateLayer.Pressed), HighContrastRole.Transparent);

    private static Style? s_item, s_selectedItem, s_expandedSelectedItem, s_heading, s_stateLayer;

    /// <summary>The resting or selected item style, including Material hover, pressed, disabled and focus states.</summary>
    public static Style Item(bool selected, bool expanded = false) => !selected
        ? s_item ??= BuildItem(false, false)
        : expanded
            ? s_expandedSelectedItem ??= BuildItem(true, true)
            : s_selectedItem ??= BuildItem(true, false);

    // Ours: Compose's wide rail has no destination group heading; this style is a presentational hook for a catalog rail.
    /// <summary>The expanded rail's group-heading text style using Material label typography.</summary>
    public static Style Heading => s_heading ??= Freeze(new Style()
        .Foreground(MaterialColors.OnSurfaceVariant)
        .TextStyle(MaterialTypography.LabelMedium));

    /// <summary>The indicator-only hover and pressed state layer.</summary>
    public static Style StateLayer => s_stateLayer ??= Freeze(new Style()
        .CornerRadius(IndicatorRadius)
        .Hover(static s => s.Background(HoverLayer))
        .Pressed(static s => s.Background(PressedLayer)));

    private static Style BuildItem(bool selected, bool expanded)
    {
        // NavigationRailColorTokens: the active label is secondary in both modes and the active icon onSecondaryContainer,
        // so the parts set their own colour and the item keeps the inactive one for anything else.
        ColorToken content = InactiveContent;
        var style = new Style()
            .Foreground(content)
            .CornerRadius(IndicatorRadius)
            .Cursor(CursorShape.Arrow)
            .FocusVisible(static s => s.FocusVisual())
            .Disabled(static s => s.Foreground(MaterialColors.OnSurfaceVariant).Opacity(MaterialStateLayer.Disabled));
        return Freeze(style);
    }

    private static Style Freeze(Style style)
    {
        style.Freeze();
        return style;
    }
}

/// <summary>Creates collapsed and expanded Material 3 Expressive desktop navigation rails.</summary>
/// <remarks>
/// Compose's collapsed wide rail is 96 pixels wide and uses an active 56 by 32 indicator; its expanded wide rail spans
/// 220–360 pixels and uses a 56-pixel-high indicator. This desktop control uses those dimensions, keeps collapsed
/// labels visible for discoverability, and exposes named headings plus independently scrollable destination content
/// for grouped galleries.
/// </remarks>
public static class MaterialNavigationRail
{
    /// <summary>Mounts an expanded navigation rail as a modal overlay at the logical start edge.</summary>
    public static MaterialModalNavigationRailSession ShowModal(WindowHost host, Func<int> selectedIndex, Action<int> onSelected,
        MaterialNavigationRailEntry[] entries, float expandedWidth = MaterialNavigationRailStyles.ExpandedWidth,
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
    public static Node Wide(MaterialWideNavigationRailState state, Func<int> selectedIndex, Action<int> onSelected,
        MaterialNavigationRailEntry[] entries, float expandedWidth = MaterialNavigationRailStyles.ExpandedWidth,
        Node? header = null, Node? footer = null, string accessibleName = "Primary navigation")
    {
        ArgumentNullException.ThrowIfNull(state);
        return CreateAnimated(() => state.TargetValue == MaterialWideNavigationRailValue.Expanded, selectedIndex,
            onSelected, entries, expandedWidth, header, footer, accessibleName, state);
    }

    /// <summary>Builds a rail whose width follows the supplied expanded state without rebuilding its destinations.</summary>
    public static Node CreateAnimated(Func<bool> expanded, Func<int> selectedIndex, Action<int> onSelected,
        MaterialNavigationRailEntry[] entries, float expandedWidth = MaterialNavigationRailStyles.ExpandedWidth,
        Node? header = null, Node? footer = null, string accessibleName = "Primary navigation",
        MaterialWideNavigationRailState? state = null)
    {
        ArgumentNullException.ThrowIfNull(expanded);
        float maxWidth = Math.Clamp(expandedWidth, MaterialNavigationRailStyles.ExpandedWidth,
            MaterialNavigationRailStyles.ExpandedMaximumWidth);
        float initial = expanded() ? 1 : 0;
        return Reactive.Untracked(() => Build(selectedIndex, onSelected, entries, MaterialNavigationRailMode.Collapsed,
            expandedWidth, header, footer, accessibleName,
            new AnimatedRailWidth(() => expanded() ? 1 : 0, initial, maxWidth, state)));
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
    public static Node Create(
        Func<int> selectedIndex,
        Action<int> onSelected,
        MaterialNavigationRailEntry[] entries,
        MaterialNavigationRailMode mode = MaterialNavigationRailMode.Collapsed,
        float expandedWidth = MaterialNavigationRailStyles.ExpandedWidth,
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
        ColumnLayout destinations = UI.Column().AlignItems(Align.Stretch)
            .Gap(mode == MaterialNavigationRailMode.Collapsed ? MaterialNavigationRailStyles.ItemVerticalSpace : 0);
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
                destinations.Add(UI.Stack(heading).Padding(MaterialNavigationRailStyles.GroupHeadingPadding));
                continue;
            }

            int index = destinationIndex++;
            float railWidth = mode == MaterialNavigationRailMode.Expanded
                ? Math.Clamp(expandedWidth, MaterialNavigationRailStyles.ExpandedWidth, MaterialNavigationRailStyles.ExpandedMaximumWidth)
                : MaterialNavigationRailStyles.CollapsedWidth;
            Node destination = animatedWidth is null
                ? Item(entry, index, selectedIndex, onSelected, mode, railWidth, initialSelection)
                : AnimatedItem(entry, index, selectedIndex, onSelected, () => animatedWidth.Progress, expandedWidth);
            destinations.Add(group.Add(destination,
                () => selectedIndex() == index, () => onSelected(index),
                isEnabled: () => entry.IsEnabled));
        }

        ScrollViewNode scroll = UI.ScrollView(UI.Column(destinations), ScrollAxes.Vertical).ScrollBars(false);
        scroll.Focusable(false);
        ColumnLayout rail = UI.Column().AlignItems(Align.Stretch)
            .Padding(new Insets(0, MaterialNavigationRailStyles.TopPadding, 0, 0))
            .Role(SemanticRole.Navigation)
            .Semantics(s => s.Name(accessibleName));
        if (header is not null)
            rail.Add(UI.Stack(header).Padding(new Insets(MaterialNavigationRailStyles.SlotPadding)));
        rail.Add(scroll.Grow());
        if (footer is not null)
            rail.Add(UI.Stack(footer).Padding(new Insets(MaterialNavigationRailStyles.SlotPadding)));
        // A rail that does not animate keeps one container for its whole life; the animated one paints both in
        // AnimatedRailWidth, since its role changes with the width. NavigationRailCollapsedTokens puts a collapsed rail on
        // the surface role with no corner; NavigationRailExpandedTokens puts an expanded one on the surface container with a
        // large corner.
        if (animatedWidth is null && mode == MaterialNavigationRailMode.Expanded)
            rail.Background(MaterialColors.SurfaceContainer)
                .CornerRadius(new RelativeCornerRadii(MaterialNavigationRailStyles.ExpandedCorner));
        else if (animatedWidth is null)
            rail.Background(MaterialColors.Surface);
        if (animatedWidth is null)
            rail.Width(mode == MaterialNavigationRailMode.Expanded
                ? Math.Clamp(expandedWidth, MaterialNavigationRailStyles.ExpandedWidth, MaterialNavigationRailStyles.ExpandedMaximumWidth)
                : MaterialNavigationRailStyles.CollapsedWidth);
        if (animatedWidth is not null)
            return animatedWidth.Wrap(rail);
        return rail;
    }

    private sealed class AnimatedRailWidth : Layout
    {
        private Animated<float>? _width;
        private Effect? _effect;
        private float _target;
        private readonly float _expandedWidth;
        internal float Progress => Math.Clamp(_width?.Value ?? _target, 0, 1);
        private float Width => MaterialNavigationRailStyles.CollapsedWidth +
            (_expandedWidth - MaterialNavigationRailStyles.CollapsedWidth) * Progress;
        private readonly MaterialWideNavigationRailState? _state;
        internal AnimatedRailWidth(Func<float> target, float initial, float expandedWidth,
            MaterialWideNavigationRailState? state = null)
        {
            this.target = target;
            _target = initial;
            _expandedWidth = expandedWidth;
            _state = state;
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
            if (value == _target) return;
            _target = value;
            if (_width is not { } animation) return;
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
            if (await animation.AnimateTo(value, MaterialMotion.SpatialFast))
                _state?.Reach(reached);
        }
        /// <summary>
        /// The rail's container, which follows the width: NavigationRailCollapsedTokens puts a collapsed wide rail on the
        /// surface role with no corner, NavigationRailExpandedTokens puts an expanded one on the surface container with a
        /// large corner (16). Ours: the reference also casts a level-2 shadow, which this package leaves to the tone.
        /// </summary>
        protected override void PaintContent(PaintContext context)
        {
            float progress = Progress;
            Size size = Bounds.Size;
            if (size.Width <= 0 || size.Height <= 0)
                return;
            var corner = new CornerRadii(MaterialNavigationRailStyles.ExpandedCorner * progress);
            Color surface = context.Theme.Get(MaterialColors.Surface);
            context.FillQuad(new Rect(0, 0, size.Width, size.Height), surface, default, default, default);
            if (progress <= 0.001f)
                return;
            // The container role is laid over the surface at the width's own progress, so the tone arrives with the labels.
            Color container = context.Theme.Get(MaterialColors.SurfaceContainer).WithAlpha(progress);
            context.FillQuad(new Rect(0, 0, size.Width, size.Height), container, default, default, corner);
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
            ? UI.Icon(path).Width(MaterialNavigationRailStyles.IconSize).Height(MaterialNavigationRailStyles.IconSize)
            : UI.Stack().Width(MaterialNavigationRailStyles.IconSize).Height(MaterialNavigationRailStyles.IconSize);
        TextNode label = UI.Text(entry.Label).TextStyle(MaterialTypography.LabelMedium).MaxLines(1)
            .Foreground(() => selectedIndex() == index ? MaterialNavigationRailStyles.ActiveContent : MaterialNavigationRailStyles.InactiveContent);
        icon.Foreground(() => selectedIndex() == index ? MaterialNavigationRailStyles.ExpandedActiveContent : MaterialNavigationRailStyles.InactiveContent);
        bool Selected() => selectedIndex() == index;
        ColorToken ContentColor() => Selected()
            ? (progress() >= .5f ? MaterialNavigationRailStyles.ExpandedActiveContent : MaterialNavigationRailStyles.ActiveContent)
            : MaterialNavigationRailStyles.InactiveContent;
        var item = new RailIndicator(Selected, progress, Math.Clamp(expandedWidth,
            MaterialNavigationRailStyles.ExpandedWidth, MaterialNavigationRailStyles.ExpandedMaximumWidth));
        var ripple = new MaterialRipple(MaterialNavigationRailStyles.InactiveContent) { ContentColorSource = ContentColor };
        Node visual = ripple.Wrap(UI.Stack().Clip(), item);
        item.SetVisual(visual, new AnimatedDestinationContent(progress, icon, label));
        item.Style(() => MaterialNavigationRailStyles.Item(Selected(), progress() >= .5f))
            .Selectable(Selected, () => onSelected(index), enterSelects: true)
            .Role(SemanticRole.Tab).Semantics(s => s.Name(entry.Label)).Enabled(entry.IsEnabled);
        var press = new RailRipple(item, visual, ripple);
        item.OnPointerPressed(press.PointerPressed);
        item.AddInteractionFollower(press);
        return item;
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
                : MaterialNavigationRailStyles.CollapsedItemHeight +
                    (MaterialNavigationRailStyles.ExpandedItemHeight - MaterialNavigationRailStyles.CollapsedItemHeight) * p;
            float itemWidth = w - (MaterialNavigationRailStyles.ExpandedItemHorizontalInset * 2) * p;
            float iconX = (w - MaterialNavigationRailStyles.IconSize) * (1 - p) / 2 + MaterialNavigationRailStyles.ExpandedItemContentPadding * p;
            Size labelSize = children[1].Measure(new Constraints(0, Math.Max(0, itemWidth - 64), 0, h));
            // The indicator is the row's own middle: 32 dp high when the rail is collapsed, 56 when it is expanded, and the
            // icon is centred in it, so the icon, the label's line and the pill cannot drift apart mid-move.
            float pillHeight = MaterialNavigationRailStyles.IndicatorHeight +
                (MaterialNavigationRailStyles.ExpandedIndicatorHeight - MaterialNavigationRailStyles.IndicatorHeight) * p;
            float pillY = (h - pillHeight) / 2;
            float iconY = pillY + ((pillHeight - MaterialNavigationRailStyles.IconSize) / 2);
            // The label starts under the icon and ends beside it: it rises onto the icon's own line over the first half of
            // the move and only then travels across, so an intermediate frame reads as a label settling rather than one
            // drifting diagonally away from its icon.
            float risen = Math.Clamp(p * 2, 0, 1);
            float labelX = (w - labelSize.Width) / 2 * (1 - p) +
                (iconX + MaterialNavigationRailStyles.IconSize + MaterialNavigationRailStyles.ExpandedIconLabelGap * p) * p;
            float collapsedLabelY = iconY + MaterialNavigationRailStyles.IconSize + MaterialNavigationRailStyles.CollapsedIconLabelGap;
            float expandedLabelY = pillY + ((pillHeight - labelSize.Height) / 2);
            float labelY = collapsedLabelY + ((expandedLabelY - collapsedLabelY) * risen);
            children[0].Measure(Constraints.Tight(new Size(MaterialNavigationRailStyles.IconSize, MaterialNavigationRailStyles.IconSize)));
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
            ? UI.Icon(path).Width(MaterialNavigationRailStyles.IconSize).Height(MaterialNavigationRailStyles.IconSize)
            : UI.Stack().Width(MaterialNavigationRailStyles.IconSize).Height(MaterialNavigationRailStyles.IconSize);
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
            ? railWidth - MaterialNavigationRailStyles.ExpandedItemHorizontalInset * 2
            : MaterialNavigationRailStyles.CollapsedIndicatorWidth;
        float height = expanded ? MaterialNavigationRailStyles.ExpandedIndicatorHeight : MaterialNavigationRailStyles.IndicatorHeight;
        Node pillContent;
        if (expanded)
        {
            pillContent = UI.Row(icon, label).AlignItems(Align.Center)
                .Gap(MaterialNavigationRailStyles.ExpandedIconLabelGap)
                .AlignSelf(Align.Stretch)
                .Padding(new Insets(MaterialNavigationRailStyles.ExpandedItemContentPadding, 0));
        }
        else
        {
            pillContent = UI.Stack(icon).AlignItems(Align.Center);
        }

        var ripple = new MaterialRipple(MaterialNavigationRailStyles.InactiveContent) { ContentColorSource = ContentColor };
        Node visual = ripple.Wrap(pillContent, item);
        Node indicator = new RailIndicator(Selected, visual, width, height);
        item.Add(expanded ? indicator : UI.Column(indicator, label).AlignItems(Align.Center)
            .Gap(MaterialNavigationRailStyles.CollapsedIconLabelGap)
            .Padding(new Insets(0, MaterialNavigationRailStyles.CollapsedItemVerticalPadding)));
        item.Style(() => MaterialNavigationRailStyles.Item(Selected(), expanded))
            .MinHeight(expanded ? MaterialNavigationRailStyles.ExpandedItemHeight : MaterialNavigationRailStyles.CollapsedItemHeight)
            .Selectable(Selected, () => onSelected(index), enterSelects: true)
            .Role(SemanticRole.Tab)
            .Semantics(s => s.Name(entry.Label))
            .Enabled(entry.IsEnabled);
        var press = new RailRipple(item, visual, ripple);
        item.OnPointerPressed(press.PointerPressed);
        item.AddInteractionFollower(press);
        return item;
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
                    MaterialNavigationRailStyles.CollapsedItemHeight + (MaterialNavigationRailStyles.ExpandedItemHeight - MaterialNavigationRailStyles.CollapsedItemHeight) * p))
                : constraints.Constrain(_size);
            float pillWidth = _dynamic
                ? Math.Max(0, MaterialNavigationRailStyles.CollapsedIndicatorWidth + (Math.Min(size.Width - 40, _expandedWidth - 40) - MaterialNavigationRailStyles.CollapsedIndicatorWidth) * p)
                : size.Width;
            float pillHeight = _dynamic
                ? MaterialNavigationRailStyles.IndicatorHeight + (MaterialNavigationRailStyles.ExpandedIndicatorHeight - MaterialNavigationRailStyles.IndicatorHeight) * p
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

    private sealed class RailRipple(Node item, Node visual, MaterialRipple ripple) : Node
    {
        private Point? _origin;
        private bool _pressed;

        internal void PointerPressed(PointerEventArgs e)
        {
            if (e.Handled || e.Button != PointerButton.Primary)
                return;
            Point origin = e.Position;
            for (Node? current = visual; current is not null && current != item; current = current.Parent)
                origin = new Point(origin.X - current.Bounds.X, origin.Y - current.Bounds.Y);
            _origin = origin;
        }

        protected override void OnStateSourceChanged()
        {
            NodeInteraction state = item.GetInteraction();
            bool pressed = item.IsEffectivelyEnabled && state.IsPressed;
            if (pressed == _pressed)
                return;
            _pressed = pressed;
            if (pressed)
            {
                Point center = new(visual.Bounds.Width / 2, visual.Bounds.Height / 2);
                ripple.Press(state.IsKeyPressed ? center : _origin ?? center);
            }
            else if (item.IsEffectivelyEnabled)
            {
                ripple.Release();
            }
            else
            {
                ripple.Cancel();
            }
            _origin = null;
        }
    }

    private static Style? s_indicator;

    private static Style IndicatorStyle => s_indicator ??= new Style()
        .Background(MaterialNavigationRailStyles.ActiveIndicator)
        .CornerRadius(MaterialNavigationRailStyles.IndicatorRadius)
        .FreezeAndReturn();
}

/// <summary>Controls a modal expanded navigation rail.</summary>
public sealed class MaterialModalNavigationRailSession : IDisposable
{
    private readonly WindowHost _host;
    private readonly ModalRailOverlay _overlay;
    private readonly Node? _returnFocus;
    private bool _closed, _closing;
    private int _generation;
    private MaterialModalNavigationRailSession(WindowHost host, ModalRailOverlay overlay)
    { _host = host; _overlay = overlay; _returnFocus = host.FocusedNode ?? host.LastFocused; }
    /// <summary>Whether the modal rail accepts interaction. Returns false as soon as dismissal starts and remains false after dismissal completes.</summary>
    public bool IsOpen => !_closed && !_closing;
    /// <summary>Starts dismissal once. The modal overlay retains input ownership until its exit transition completes, then is removed and focus returns to the opener.</summary>
    public void Close()
    {
        if (_closed || _closing) return;
        _closing = true;
        int generation = ++_generation;
        if (_host.Clock.ReducesMotion) { CompleteClose(generation); return; }
        _ = FinishClose(generation);
    }
    private async Task FinishClose(int generation)
    {
        bool finished = await _overlay.Progress.AnimateTo(0, MaterialMotion.SpatialDefault);
        if (finished) CompleteClose(generation);
    }
    private void CompleteClose(int generation)
    {
        if (_closed || generation != _generation || !_closing) return;
        _closed = true; _closing = false;
        _host.RemoveOverlay(_overlay);
        if (_returnFocus is { IsMounted: true, IsFocusable: true }) _returnFocus.Focus();
    }
    /// <summary>Reverses an in-progress dismissal while retaining the same mounted rail. Throws after dismissal has completed.</summary>
    public void Reopen()
    {
        if (_closed) throw new InvalidOperationException("A completed modal rail cannot be reopened.");
        if (!_closing) return;
        _generation++; _closing = false;
        if (_host.Clock.ReducesMotion) _overlay.Progress.SnapTo(1);
        else _ = _overlay.Progress.AnimateTo(1, MaterialMotion.SpatialDefault);
    }
    /// <inheritdoc/>
    public void Dispose()
    {
        if (_closed) return;
        _closed = true; _closing = false; _generation++;
        _overlay.Progress.Stop(); _host.RemoveOverlay(_overlay);
        if (_returnFocus is { IsMounted: true, IsFocusable: true }) _returnFocus.Focus();
    }
    internal static MaterialModalNavigationRailSession Show(WindowHost host, Func<int> selected, Action<int> select,
        MaterialNavigationRailEntry[] entries, float width, string name, bool? rightToLeft)
    {
        ArgumentNullException.ThrowIfNull(host);
        Node rail = MaterialNavigationRail.Create(selected, select, entries, MaterialNavigationRailMode.Expanded, width, accessibleName: name);
        MaterialModalNavigationRailSession? session = null;
        Node scrim = Stack().Background(MaterialColors.Scrim).Opacity(.32f).Clickable(() => session?.Close())
            .Focusable(false).TabStop(false).AccessibilityHidden()
            .TestId("material-modal-navigation-rail-scrim");
        Node close = Stack(Text("Close").TextStyle(MaterialTypography.LabelLarge)).MinHeight(48).Padding(new Insets(16, 8))
            .Clickable(() => session?.Close()).Focusable().Role(SemanticRole.Button).AccessibleName("Close navigation");
        ColumnLayout panel = Column(close, rail.Grow()).AlignItems(Align.Stretch).Background(MaterialColors.SurfaceContainerLow)
            .Width(Math.Clamp(width, MaterialNavigationRailStyles.ExpandedWidth, MaterialNavigationRailStyles.ExpandedMaximumWidth))
            .TestId("material-modal-navigation-rail-panel");
        var overlay = new ModalRailOverlay(scrim, panel, host, Math.Clamp(width, MaterialNavigationRailStyles.ExpandedWidth,
            MaterialNavigationRailStyles.ExpandedMaximumWidth), rightToLeft);
        overlay.FocusScope(contain: true).Role(SemanticRole.Dialog).Semantics(s => s.Name(name).Modal(true));
        void KeyDown(KeyEventArgs e) { if (e.Kind == KeyEventKind.Down && e.Key.Named == NamedKey.Escape) { session?.Close(); e.Handled = true; } }
        overlay.OnControlKeyDown(KeyDown, first: true);
        session = new MaterialModalNavigationRailSession(host, overlay);
        host.ShowOverlay(overlay, modal: true);
        if (host.Clock.ReducesMotion) overlay.Progress.SnapTo(1);
        else _ = overlay.Progress.AnimateTo(1, MaterialMotion.SpatialDefault);
        close.Focus();
        return session;
    }
}

internal sealed class ModalRailOverlay : Layout
{
    private readonly WindowHost _host;
    private readonly float _desiredWidth;
    private Effect? _effect;
    private float _progress;
    public ModalRailOverlay(Node scrim, Node panel, WindowHost host, float desiredWidth, bool? rightToLeft)
    {
        _host = host; _desiredWidth = desiredWidth;
        Progress = Animated.Create(0, host.Clock);
        scrim.Opacity(() => Progress.Value * .32f);
        if (rightToLeft is { } rtl) this.Direction(rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight);
        AddChild(scrim); AddChild(panel);
        Binding<float>.Start(this, () => Progress.Value, static (node, _) => ((ModalRailOverlay)node).InvalidateLayout());
    }
    internal Animated<float> Progress { get; }
    protected override void OnMount() => _effect = Effect.Start(() => { _progress = Progress.Value; InvalidateLayout(); InvalidatePaint(); });
    protected override void OnUnmount() { _effect?.Dispose(); _effect = null; Progress.Stop(); }
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float width = constraints.HasBoundedWidth ? Math.Min(constraints.MaxWidth, _host.Size.Width) : _host.Size.Width;
        float height = constraints.HasBoundedHeight ? Math.Min(constraints.MaxHeight, _host.Size.Height) : _host.Size.Height;
        Size size = constraints.Constrain(new Size(width, height));
        children[0].Measure(Constraints.Tight(size)); children[0].Place(0, 0);
        float panelWidth = Math.Min(size.Width, _desiredWidth);
        children[1].Measure(Constraints.Tight(new Size(panelWidth, size.Height)));
        children[1].Place((Math.Clamp(_progress, 0, 1) - 1) * panelWidth, 0);
        return size;
    }
}

internal static class MaterialNavigationRailStyleExtensions
{
    internal static Style FreezeAndReturn(this Style style)
    {
        style.Freeze();
        return style;
    }
}
