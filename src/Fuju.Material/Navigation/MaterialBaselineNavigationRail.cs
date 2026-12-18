using Fuju.Accessibility;
using Fuju.Animation;
using Fuju.Graphics;
using Fuju.Styling;
using static Fuju.Material.MaterialStyle;

namespace Fuju.Material;

/// <summary>
/// The reference's baseline <c>NavigationRail</c>: an 80-pixel column of destinations, each a top icon over its label,
/// under an optional header.
/// </summary>
internal static class MaterialBaselineNavigationRail
{
    // Source: NavigationRail.kt, NavigationRail: widthIn(min = NavigationRailCollapsedTokens.NarrowContainerWidth), and
    // NavigationRailItemWidth is the same token.
    public const float Width = 80;
    // Source: NavigationRail.kt, NavigationRailVerticalPadding: the column's vertical padding and the space between its
    // children.
    private const float VerticalPadding = 4;
    // Source: NavigationRail.kt, NavigationRailHeaderPadding: a spacer after the header, itself one of the column's
    // spaced children.
    private const float HeaderPadding = 8;
    // Source: NavigationRail.kt, NavigationRailItemHeight (NavigationRailVerticalItemTokens.ActiveIndicatorWidth).
    private const float ItemHeight = 56;
    // Source: NavigationRail.kt, NavigationRailItemVerticalPadding: between the indicator and the label.
    private const float ItemVerticalPadding = 4;
    // Source: NavigationRail.kt, IndicatorHorizontalPadding and IndicatorVerticalPaddingWithLabel:
    // (ActiveIndicatorWidth 56 - IconSize 24) / 2 and (ActiveIndicatorHeight 32 - IconSize 24) / 2.
    private const float IndicatorHorizontalPadding = 16;
    private const float IndicatorVerticalPadding = 4;

    private static Style? s_icon, s_selectedIcon;

    // Source: NavigationRail.kt, NavigationRailItem: iconColor through animateColorAsState on
    // MotionSchemeKeyTokens.DefaultEffects.
    private static Style Icon(bool selected) => selected
        ? s_selectedIcon ??= Freeze(new Style().Foreground(MaterialNavigationRailStyles.ExpandedActiveContent)
            .Transition(StyleProperties.Foreground, MaterialMotionTokens.EffectsDefault))
        : s_icon ??= Freeze(new Style().Foreground(MaterialNavigationRailStyles.InactiveContent)
            .Transition(StyleProperties.Foreground, MaterialMotionTokens.EffectsDefault));

    public static Node Create(Func<int> selectedIndex, Action<int> onSelected, MaterialNavigationRailEntry[] entries,
        Node? header, string? accessibleName)
    {
        ArgumentNullException.ThrowIfNull(selectedIndex);
        ArgumentNullException.ThrowIfNull(onSelected);
        ArgumentNullException.ThrowIfNull(entries);
        if (accessibleName is not null)
            ArgumentException.ThrowIfNullOrWhiteSpace(accessibleName);
        return Reactive.Untracked(() =>
        {
            var group = new MaterialNavigationGroup(horizontal: false);
            var rail = new RailColumn(header);
            int destinationIndex = 0;
            foreach (MaterialNavigationRailEntry entry in entries)
            {
                ArgumentNullException.ThrowIfNull(entry);
                // Ours: the reference's rail has no group heading, so one takes no space here.
                if (entry.IsHeading)
                    continue;
                int index = destinationIndex++;
                rail.Add(group.Add(Item(entry, () => selectedIndex() == index, () => onSelected(index)),
                    () => selectedIndex() == index, () => entry.IsEnabled));
            }

            // Source: NavigationRail.kt, NavigationRail: a Surface in NavigationRailDefaults.ContainerColor
            // (NavigationRailCollapsedTokens.ContainerColor) and its content colour, given no elevation.
            rail.Background(MaterialNavigationRailStyles.Container)
                .Foreground(MaterialNavigationRailStyles.Content)
                .Role(SemanticRole.Navigation)
                .DefaultName(() => accessibleName ?? MaterialText.PrimaryNavigation);
            return (Node)rail;
        });
    }

    private static Node Item(MaterialNavigationRailEntry entry, Func<bool> selected, Action select)
    {
        // Source: NavigationRailItemDefaults.colors: a disabled destination's icon and label are the unselected roles at
        // DisabledAlpha.
        float contentOpacity = entry.IsEnabled ? 1 : MaterialStateLayer.Disabled;
        Node icon = (entry.Icon is { } path ? (Node)UI.Icon(path) : UI.Stack())
            .Width(MaterialNavigationRail.IconSize).Height(MaterialNavigationRail.IconSize)
            .Style(() => Icon(selected()))
            .Opacity(contentOpacity);
        // Source: NavigationRailItem: NavigationRailVerticalItemTokens.LabelTextFont, and textColor animated on
        // DefaultEffects; alwaysShowLabel is true by default.
        TextNode label = UI.Text(entry.Label).MaxLines(1).TextStyle(MaterialTypography.LabelMedium)
            .Style(() => MaterialNavigationRailStyles.Label(selected(), startIcon: false))
            .Opacity(contentOpacity);
        Node indicator = UI.Stack().Style(MaterialNavigationRailStyles.Indicator);
        var item = new ItemNode(selected, indicator, label, MaterialNavigationBadge.Attach(icon, entry.Badge));
        indicator.Opacity(() => item.Alpha);
        // Source: NavigationRailItem, indicatorRipple: ripple() with no colour, composed outside the icon's and the
        // label's colour providers, so the rail's content colour; clipped to the indicator's shape.
        var ripple = new MaterialRipple(MaterialNavigationRailStyles.Content, MaterialNavigationRailStyles.IndicatorRadius);
        Node surface = ripple.Wrap(UI.Stack(), item);
        item.AttachRipple(surface);
        return MaterialNavigationItem.Destination(item,
            new MaterialNavigationItemLook { Ripple = ripple, Surface = surface },
            selected, select, () => entry.IsEnabled, entry.Label);
    }

    /// <summary>
    /// One destination, as NavigationRail.kt's NavigationRailItemLayout and placeLabelAndIcon lay it out with a label
    /// that always shows. The children are the indicator, the label, the icon and the ripple layer, each measured once.
    /// </summary>
    private sealed class ItemNode : Layout
    {
        private readonly Func<bool> _selected;
        private Animated<float>? _size, _alpha;
        private Effect? _effect;

        public ItemNode(Func<bool> selected, Node indicator, Node label, Node icon)
        {
            _selected = selected;
            AddChild(indicator);
            AddChild(label);
            AddChild(icon);
            Binding<bool>.Start(this, selected, static (node, chosen) => ((ItemNode)node).Choose(chosen));
        }

        public void AttachRipple(Node ripple) => AddChild(ripple);

        /// <summary>The indicator's opacity.</summary>
        public float Alpha => Math.Clamp(_alpha?.Value ?? (_selected() ? 1 : 0), 0, 1);

        private void Choose(bool chosen)
        {
            float target = chosen ? 1 : 0;
            if (_size is null || _alpha is null)
            {
                InvalidateLayout();
                return;
            }

            if (WindowHost?.Clock.ReducesMotion == true)
            {
                _size.SnapTo(target);
                _alpha.SnapTo(target);
                return;
            }

            // Source: NavigationRailItem: sizeAnimationProgress on MotionSchemeKeyTokens.FastSpatial and
            // alphaAnimationProgress on DefaultEffects.
            _ = _size.AnimateTo(target, MaterialMotionTokens.SpatialFast.At(this));
            _ = _alpha.AnimateTo(target, MaterialMotionTokens.EffectsDefault.At(this));
        }

        protected override void OnMount()
        {
            float at = _selected() ? 1 : 0;
            _size = Animated.Create(at, WindowHost?.Clock);
            _alpha = Animated.Create(at, WindowHost?.Clock);
            _effect = Effect.Start(() =>
            {
                _ = _size.Value;
                InvalidateLayout();
            });
        }

        protected override void OnUnmount()
        {
            _effect?.Dispose();
            _effect = null;
            _size?.Stop();
            _alpha?.Stop();
            _size = _alpha = null;
        }

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            LayoutChild indicator = children[0], label = children[1], icon = children[2], ripple = children[3];
            // Source: NavigationRailItem's Box: defaultMinSize(minHeight = NavigationRailItemHeight) and
            // widthIn(min = NavigationRailItemWidth), with propagateMinConstraints.
            float minWidth = Math.Min(Math.Max(constraints.MinWidth, Width), constraints.MaxWidth);
            float minHeight = Math.Min(Math.Max(constraints.MinHeight, ItemHeight), constraints.MaxHeight);
            var loose = new Constraints(0, constraints.MaxWidth, 0, constraints.MaxHeight);
            Size iconSize = icon.Measure(loose);
            // "Ensure that the progress is >= 0. It may be negative on bouncy springs."
            float progress = Math.Max(0, Reactive.Untracked(() => _size?.Value ?? (_selected() ? 1 : 0)));
            float indicatorWidth = iconSize.Width + (IndicatorHorizontalPadding * 2);
            float indicatorHeight = iconSize.Height + (IndicatorVerticalPadding * 2);
            ripple.Measure(Constraints.Tight(new Size(indicatorWidth, indicatorHeight)));
            Size indicatorSize = indicator.Measure(Constraints.Tight(new Size(indicatorWidth * progress, indicatorHeight)));
            Size labelSize = label.Measure(loose);

            // placeLabelAndIcon, with alwaysShowLabel: nothing moves with the selection.
            float contentHeight = iconSize.Height + IndicatorVerticalPadding + ItemVerticalPadding + labelSize.Height;
            float contentVerticalPadding = Math.Max((minHeight - contentHeight) / 2, IndicatorVerticalPadding);
            float height = contentHeight + (contentVerticalPadding * 2);
            float iconY = contentVerticalPadding;
            float labelY = iconY + iconSize.Height + IndicatorVerticalPadding + ItemVerticalPadding;
            float width = Math.Clamp(Math.Max(iconSize.Width, Math.Max(labelSize.Width, indicatorSize.Width)),
                minWidth, Math.Max(minWidth, constraints.MaxWidth));
            float indicatorY = iconY - IndicatorVerticalPadding;
            indicator.Place((width - indicatorSize.Width) / 2, indicatorY);
            label.Place((width - labelSize.Width) / 2, labelY);
            icon.Place((width - iconSize.Width) / 2, iconY);
            ripple.Place((width - indicatorWidth) / 2, indicatorY);
            return new Size(width, height);
        }
    }

    /// <summary>
    /// NavigationRail.kt's Column: at least 80 wide and as tall as it may be, its children centred and 4 apart inside a
    /// vertical padding of 4, with an 8-pixel spacer after a header. Each child is measured once.
    /// </summary>
    private sealed class RailColumn : Layout
    {
        private readonly Node? _header;

        public RailColumn(Node? header)
        {
            _header = header;
            if (header is not null)
                AddChild(header);
        }

        public void Add(Node destination) => AddChild(destination);

        protected override Size Arrange(LayoutChildren children, Constraints constraints)
        {
            Span<float> widths = children.Count <= 64 ? stackalloc float[children.Count] : new float[children.Count];
            float widest = Width;
            float y = VerticalPadding;
            for (int i = 0; i < children.Count; i++)
            {
                Size size = children[i].Measure(new Constraints(0, constraints.MaxWidth, 0, float.PositiveInfinity));
                widths[i] = size.Width;
                widest = Math.Max(widest, size.Width);
                y += size.Height + VerticalPadding;
                // The header's spacer is a child of the spaced column, so it has the column's space on both sides.
                if (children[i].Node == _header)
                    y += HeaderPadding + VerticalPadding;
            }

            float width = Math.Clamp(widest, Math.Min(constraints.MinWidth, constraints.MaxWidth), constraints.MaxWidth);
            // Source: Modifier.fillMaxHeight().
            float height = constraints.HasBoundedHeight ? constraints.MaxHeight : Math.Max(constraints.MinHeight, y);
            y = VerticalPadding;
            for (int i = 0; i < children.Count; i++)
            {
                LayoutChild child = children[i];
                child.Place((width - widths[i]) / 2, y);
                y += child.Size.Height + VerticalPadding;
                if (children[i].Node == _header)
                    y += HeaderPadding + VerticalPadding;
            }

            return new Size(width, height);
        }
    }
}
