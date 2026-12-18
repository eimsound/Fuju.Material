using Fuju.Animation;
using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>
/// One destination of a wide navigation rail, laid out as NavigationItem.kt's AnimatedMeasurePolicy and
/// placeAnimatedLabelAndIcon do: a top icon over its label while the rail is collapsed, a start icon beside it once
/// expanded, and every frame between.
/// </summary>
/// <remarks>
/// The children are the indicator, the icon, the label and the ripple layer, in the reference's placement order, each
/// measured once.
/// </remarks>
internal sealed class MaterialNavigationRailItemNode : Layout
{
    // Source: WideNavigationRail.kt, WNRItemHorizontalPadding.
    private const float ItemHorizontalPadding = MaterialNavigationRail.ExpandedItemHorizontalInset;
    // Source: WideNavigationRailItemDefaults.IndicatorCollapsedPadding and IndicatorExpandedPadding: 16 horizontally in
    // both, and (indicator height - icon) / 2 vertically, 4 collapsed and 16 expanded.
    private const float IndicatorHorizontalPadding = MaterialNavigationRail.ExpandedItemContentPadding;
    private const float CollapsedIndicatorVerticalPadding =
        (MaterialNavigationRail.IndicatorHeight - MaterialNavigationRail.IconSize) / 2;
    private const float ExpandedIndicatorVerticalPadding =
        (MaterialNavigationRail.ExpandedIndicatorHeight - MaterialNavigationRail.IconSize) / 2;

    private readonly MaterialNavigationRailMotion _motion;
    private readonly Func<bool> _selected;
    private Animated<float>? _indicator;
    private Effect? _effect;

    public MaterialNavigationRailItemNode(MaterialNavigationRailMotion motion, Func<bool> selected,
        Node indicator, Node icon, Node label)
    {
        _motion = motion;
        _selected = selected;
        AddChild(indicator);
        AddChild(icon);
        AddChild(label);
        Binding<bool>.Start(this, selected, static (node, chosen) => ((MaterialNavigationRailItemNode)node).Choose(chosen));
        Binding<float>.Start(this, () => motion.Items, static (node, _) => ((MaterialNavigationRailItemNode)node).InvalidateLayout());
    }

    /// <summary>Adds the ripple layer, drawn over the icon and the label and clipped to the indicator.</summary>
    public void AttachRipple(Node ripple) => AddChild(ripple);

    /// <summary>How far the indicator's width has grown, from 0 (not selected) to 1; never below 0.</summary>
    public float IndicatorProgress => Math.Max(0, _indicator?.Value ?? (_selected() ? 1 : 0));

    /// <summary>
    /// The label's opacity on the way between the two forms: NavigationItem.kt places it with
    /// <c>alpha = 4 * (iconPositionProgress - 0.5)²</c>, so it fades out under the icon and in beside it.
    /// </summary>
    public float LabelAlpha
    {
        get
        {
            float p = _motion.Items - 0.5f;
            return Math.Clamp(4 * p * p, 0, 1);
        }
    }

    private void Choose(bool chosen)
    {
        float target = chosen ? 1 : 0;
        if (_indicator is null)
        {
            InvalidateLayout();
            return;
        }

        if (WindowHost?.Clock.ReducesMotion == true)
            _indicator.SnapTo(target);
        else
            // Source: NavigationItem.kt, animateIndicatorProgressAsState: MotionSchemeKeyTokens.DefaultSpatial, for the
            // indicator's width and, coerced to at least 0, its alpha.
            _ = _indicator.AnimateTo(target, MaterialMotionTokens.SpatialDefault.At(this));
    }

    protected override void OnMount()
    {
        _indicator = Animated.Create(_selected() ? 1 : 0, WindowHost?.Clock);
        _effect = Effect.Start(() =>
        {
            _ = _indicator.Value;
            InvalidateLayout();
        });
    }

    protected override void OnUnmount()
    {
        _effect?.Dispose();
        _effect = null;
        _indicator?.Stop();
        _indicator = null;
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        LayoutChild indicator = children[0], icon = children[1], label = children[2], ripple = children[3];
        float progress = Reactive.Untracked(() => _motion.Items);
        bool topIcon = !_motion.ExpandedNow;
        float maxWidth = constraints.MaxWidth;
        float maxHeight = constraints.MaxHeight;
        var loose = new Constraints(0, maxWidth, 0, maxHeight);
        Size iconSize = icon.Measure(loose);
        Size labelSize = label.Measure(loose);

        // DynamicPaddingValues: the indicator's padding, between its collapsed and its expanded values.
        float paddingProgress = Math.Clamp(progress, 0, 1);
        float verticalPadding = Lerp(CollapsedIndicatorVerticalPadding, ExpandedIndicatorVerticalPadding, paddingProgress);
        float horizontalPadding = IndicatorHorizontalPadding * 2;

        float topIconIndicatorWidth = iconSize.Width;
        float startIconIndicatorWidth = iconSize.Width + labelSize.Width + MaterialNavigationRail.ExpandedIconLabelGap;
        float startIconIndicatorHeight = Math.Max(iconSize.Height, labelSize.Height);
        float indicatorWidth = Math.Min(maxWidth,
            Lerp(topIconIndicatorWidth, startIconIndicatorWidth, progress) + horizontalPadding);
        float indicatorHeight = Math.Min(maxHeight,
            Lerp(iconSize.Height, startIconIndicatorHeight, progress) + (verticalPadding * 2));
        float animatedWidth = indicatorWidth * Reactive.Untracked(() => IndicatorProgress);
        ripple.Measure(Constraints.Tight(new Size(indicatorWidth, indicatorHeight)));
        indicator.Measure(Constraints.Tight(new Size(animatedWidth, indicatorHeight)));

        // placeAnimatedLabelAndIcon.
        float widthTopIcon = Math.Min(maxWidth, Math.Max(labelSize.Width,
            topIconIndicatorWidth + (ItemHorizontalPadding * 2) + horizontalPadding));
        float widthStartIcon = Math.Min(maxWidth, indicatorWidth + ItemHorizontalPadding);
        float width = widthTopIcon + ((widthStartIcon - widthTopIcon) * progress);
        float heightTopIcon = Math.Min(maxHeight,
            indicatorHeight + MaterialNavigationRail.CollapsedIconLabelGap + labelSize.Height);
        float heightStartIcon = indicatorHeight;
        float height = Lerp(heightTopIcon, heightStartIcon, progress);

        float rippleXTopIcon = ItemHorizontalPadding;
        float rippleXStartIcon = (ItemHorizontalPadding + width - indicatorWidth) / 2;
        float rippleX = Lerp(rippleXTopIcon, rippleXStartIcon, progress);
        float indicatorX = ItemHorizontalPadding;
        float iconX = ItemHorizontalPadding + IndicatorHorizontalPadding;
        float iconYTopIcon = verticalPadding;
        float iconYStartIcon = ((height - iconSize.Height) / 2) - iconYTopIcon;
        float iconY = Lerp(0, iconYStartIcon, progress) + iconYTopIcon;

        float labelXTopIcon = (iconSize.Width + horizontalPadding + (ItemHorizontalPadding * 2) - labelSize.Width) / 2;
        float labelYTopIcon = iconY + iconSize.Height + verticalPadding + MaterialNavigationRail.CollapsedIconLabelGap;
        float labelXStartIconOffset = topIcon && progress > 0 ? 0 : ItemHorizontalPadding * (1 - progress);
        float labelXStartIcon = iconX + iconSize.Width + MaterialNavigationRail.ExpandedIconLabelGap - labelXStartIconOffset;
        float labelYStartIcon = (height - labelSize.Height) / 2;
        float labelX = progress < 0.5f ? labelXTopIcon : labelXStartIcon * progress;
        float labelY = progress < 0.5f ? labelYTopIcon : labelYStartIcon;

        // The item is at least the size the rail asks of it (48 wide, and 64 high while collapsed), and what the policy
        // laid out is centred in it, as a Compose layout smaller than its minimum constraints is.
        Size size = constraints.Constrain(new Size(width, height));
        float dx = (size.Width - width) / 2;
        float dy = (size.Height - height) / 2;
        indicator.Place(indicatorX + dx, dy);
        icon.Place(iconX + dx, iconY + dy);
        label.Place(labelX + dx, labelY + dy);
        ripple.Place(rippleX + dx, dy);
        return size;
    }

    private static float Lerp(float from, float to, float fraction) => from + ((to - from) * fraction);
}
