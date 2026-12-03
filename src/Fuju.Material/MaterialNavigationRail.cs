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
        string accessibleName)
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
                TextNode heading = UI.Text(entry.Label).Style(MaterialNavigationRailStyles.Heading)
                    .Role(SemanticRole.Heading).Visible(mode == MaterialNavigationRailMode.Expanded);
                destinations.Add(UI.Stack(heading).Padding(MaterialNavigationRailStyles.GroupHeadingPadding));
                continue;
            }

            int index = destinationIndex++;
            float railWidth = mode == MaterialNavigationRailMode.Expanded
                ? Math.Clamp(expandedWidth, MaterialNavigationRailStyles.ExpandedWidth, MaterialNavigationRailStyles.ExpandedMaximumWidth)
                : MaterialNavigationRailStyles.CollapsedWidth;
            destinations.Add(group.Add(Item(entry, index, selectedIndex, onSelected, mode, railWidth, initialSelection),
                () => selectedIndex() == index, () => onSelected(index),
                isEnabled: () => entry.IsEnabled));
        }

        ScrollViewNode scroll = UI.ScrollView(UI.Column(destinations), ScrollAxes.Vertical).ScrollBars(false);
        scroll.Focusable(false);
        ColumnLayout rail = UI.Column().AlignItems(Align.Stretch)
            .Background(MaterialColors.Surface)
            .Padding(new Insets(0, MaterialNavigationRailStyles.TopPadding, 0, 0))
            .Role(SemanticRole.Navigation)
            .Semantics(s => s.Name(accessibleName));
        if (header is not null)
            rail.Add(UI.Stack(header).Padding(new Insets(MaterialNavigationRailStyles.SlotPadding)));
        rail.Add(scroll.Grow());
        if (footer is not null)
            rail.Add(UI.Stack(footer).Padding(new Insets(MaterialNavigationRailStyles.SlotPadding)));
        rail.Width(mode == MaterialNavigationRailMode.Expanded
            ? Math.Clamp(expandedWidth, MaterialNavigationRailStyles.ExpandedWidth, MaterialNavigationRailStyles.ExpandedMaximumWidth)
            : MaterialNavigationRailStyles.CollapsedWidth);
        return rail;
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
        private Track _width, _opacity;

        internal RailIndicator(Func<bool> selected, Node visual, float width, float height)
        {
            _size = new Size(width, height);
            AddChild(_backdrop);
            AddChild(visual);
            Retarget(selected());
            Binding<bool>.Start(this, selected, static (node, value) => ((RailIndicator)node).Retarget(value));
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Size size = constraints.Constrain(_size);
            float width = size.Width * Math.Clamp(_width.Value.X, 0, 1);
            children[0].Measure(Constraints.Tight(new Size(width, size.Height)));
            children[0].Place((size.Width - width) / 2, 0);
            children[1].Measure(Constraints.Tight(size));
            children[1].Place(0, 0);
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

internal static class MaterialNavigationRailStyleExtensions
{
    internal static Style FreezeAndReturn(this Style style)
    {
        style.Freeze();
        return style;
    }
}
