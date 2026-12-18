using Fuju.Animation;
using Fuju.Graphics;
using static Fuju.UI;

namespace Fuju.Material;

/// <summary>
/// One destination of a navigation bar, laid out as the reference's item layouts do: NavigationBar.kt's
/// NavigationBarItemLayout for the standard bar, and NavigationItem.kt's TopIconOrIconOnlyMeasurePolicy and
/// StartIconMeasurePolicy for the short bar.
/// </summary>
/// <remarks>
/// The children are the indicator, the label, the icon and the ripple layer, in the reference's placement order, each
/// measured once. The node takes its natural width within the constraints the bar gives it, which is what the
/// reference's bar policies ask an item's intrinsic width for.
/// </remarks>
internal sealed class MaterialNavigationBarItemNode : Layout
{
    // Source: NavigationBarVerticalItemTokens.ActiveIndicatorWidth and ActiveIndicatorHeight less IconSize, halved: the
    // indicator's padding around a top icon (NavigationBar.kt IndicatorHorizontalPadding and IndicatorVerticalPadding;
    // ShortNavigationBar.kt TopIconIndicatorHorizontalPadding and TopIconIndicatorVerticalPadding).
    private const float TopIndicatorHorizontalPadding = 16;
    private const float TopIndicatorVerticalPadding = 4;
    // Source: NavigationBar.kt, NavigationBarIndicatorToLabelPadding; ShortNavigationBar.kt, TopIconIndicatorToLabelPadding.
    private const float IndicatorToLabel = 4;
    // Source: ShortNavigationBar.kt, TopIconItemVerticalPadding (NavigationBarVerticalItemTokens.ContainerBetweenSpace).
    private const float ShortTopItemVerticalPadding = 6;
    // Source: ShortNavigationBar.kt, StartIconIndicatorHorizontalPadding (NavigationBarHorizontalItemTokens.ActiveIndicatorLeadingSpace).
    private const float StartIndicatorHorizontalPadding = 16;
    // Source: ShortNavigationBar.kt, StartIconIndicatorVerticalPadding: (ActiveIndicatorHeight 40 - IconSize 24) / 2.
    private const float StartIndicatorVerticalPadding = 8;
    // Source: ShortNavigationBar.kt, StartIconToLabelPadding (NavigationBarTokens.ItemActiveIndicatorIconLabelSpace).
    private const float StartIconToLabel = 4;
    // Source: NavigationBar.kt, NavigationBarItemToIconMinimumPadding: either side of the icon in an unbounded bar.
    private const float UnboundedItemToIcon = 44;
    // Source: NavigationItem.kt, NavigationItem: defaultMinSize(LocalMinimumInteractiveComponentSize).
    private const float MinimumInteractiveSize = 48;

    private readonly bool _tall;
    private readonly bool _start;
    private readonly bool _alwaysShowLabel;
    private readonly Func<bool> _selected;
    private Animated<float>? _size;
    private Animated<float>? _alpha;
    private Effect? _effect;

    /// <param name="tall">Whether this is the standard bar's item rather than the short bar's.</param>
    /// <param name="start">Whether the icon sits at the start of the label rather than above it (short bar only).</param>
    /// <param name="alwaysShowLabel">Whether the label shows when the destination is not selected (standard bar only).</param>
    /// <param name="selected">Whether it is the selected destination; tracked.</param>
    /// <param name="indicator">The active indicator.</param>
    /// <param name="label">The label.</param>
    /// <param name="icon">The icon, with its badge if it has one.</param>
    public MaterialNavigationBarItemNode(bool tall, bool start, bool alwaysShowLabel, Func<bool> selected,
        Node indicator, Node label, Node icon)
    {
        _tall = tall;
        _start = start && !tall;
        _alwaysShowLabel = alwaysShowLabel || !tall;
        _selected = selected;
        AddChild(indicator);
        AddChild(label);
        AddChild(icon);
        Binding<bool>.Start(this, selected, static (node, chosen) => ((MaterialNavigationBarItemNode)node).Choose(chosen));
    }

    /// <summary>Adds the ripple layer, drawn over the icon and clipped to the indicator; it follows this node's interactions.</summary>
    public void AttachRipple(Node ripple) => AddChild(ripple);

    /// <summary>How far the indicator's width has grown, from 0 (not selected) to 1; a bouncy spring passes 1.</summary>
    public float ProgressValue => _size?.Value ?? TargetValue;

    /// <summary>The indicator's opacity, and a label's that shows for the selection only.</summary>
    public float AlphaValue => Math.Clamp(_alpha?.Value ?? TargetValue, 0, 1);

    /// <summary>What <see cref="ProgressValue"/> is heading for.</summary>
    public float TargetValue => _selected() ? 1 : 0;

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
        }
        else if (_tall)
        {
            // Source: NavigationBar.kt, NavigationBarItem: sizeAnimationProgress on MotionSchemeKeyTokens.FastSpatial and
            // alphaAnimationProgress on DefaultEffects.
            _ = _size.AnimateTo(target, MaterialMotionTokens.SpatialFast.At(this));
            _ = _alpha.AnimateTo(target, MaterialMotionTokens.EffectsDefault.At(this));
        }
        else
        {
            // Source: NavigationItem.kt, animateIndicatorProgressAsState: one DefaultSpatial value is both the
            // indicator's width and, coerced to at least 0, its alpha.
            _ = _size.AnimateTo(target, MaterialMotionTokens.SpatialDefault.At(this));
            _ = _alpha.AnimateTo(target, MaterialMotionTokens.SpatialDefault.At(this));
        }
    }

    protected override void OnMount()
    {
        _size = Animated.Create(TargetValue, WindowHost?.Clock);
        _alpha = Animated.Create(TargetValue, WindowHost?.Clock);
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
        // Source: "Ensure that the progress is >= 0. It may be negative on bouncy springs".
        float progress = Math.Max(0, ProgressValue);
        float maxWidth = constraints.MaxWidth;
        float maxHeight = constraints.MaxHeight;
        Size iconSize = icon.Measure(new Constraints(0, maxWidth, 0, maxHeight));
        return _tall
            ? ArrangeTall(indicator, label, icon, ripple, iconSize, constraints, progress)
            : _start
                ? ArrangeStart(indicator, label, icon, ripple, iconSize, constraints, progress)
                : ArrangeShortTop(indicator, label, icon, ripple, iconSize, constraints, progress);
    }

    // Source: NavigationBar.kt, NavigationBarItemLayout and placeLabelAndIcon.
    private Size ArrangeTall(LayoutChild indicator, LayoutChild label, LayoutChild icon, LayoutChild ripple,
        Size iconSize, Constraints constraints, float progress)
    {
        float indicatorWidth = iconSize.Width + (TopIndicatorHorizontalPadding * 2);
        float indicatorHeight = iconSize.Height + (TopIndicatorVerticalPadding * 2);
        ripple.Measure(Constraints.Tight(new Size(indicatorWidth, indicatorHeight)));
        float animatedWidth = indicatorWidth * progress;
        indicator.Measure(Constraints.Tight(new Size(animatedWidth, indicatorHeight)));
        Size labelSize = label.Measure(new Constraints(0, constraints.MaxWidth, 0, constraints.MaxHeight));

        float contentHeight = iconSize.Height + TopIndicatorVerticalPadding + IndicatorToLabel + labelSize.Height;
        float verticalPadding = Math.Max((constraints.MinHeight - contentHeight) / 2, TopIndicatorVerticalPadding);
        float height = contentHeight + (verticalPadding * 2);
        float selectedIconY = verticalPadding;
        float unselectedIconY = _alwaysShowLabel ? selectedIconY : (height - iconSize.Height) / 2;
        // How far everything sits below its selected place: the icon of a destination whose label is hidden is centred.
        float offset = (unselectedIconY - selectedIconY) * (1 - progress);
        float labelY = selectedIconY + iconSize.Height + TopIndicatorVerticalPadding + IndicatorToLabel;
        float width = constraints.HasBoundedWidth
            ? constraints.MaxWidth
            : Math.Max(constraints.MinWidth, iconSize.Width + (UnboundedItemToIcon * 2));

        indicator.Place((width - animatedWidth) / 2, selectedIconY - TopIndicatorVerticalPadding + offset);
        label.Place((width - labelSize.Width) / 2, labelY + offset);
        icon.Place((width - iconSize.Width) / 2, selectedIconY + offset);
        ripple.Place((width - indicatorWidth) / 2, selectedIconY - TopIndicatorVerticalPadding + offset);
        return new Size(width, height);
    }

    // Source: NavigationItem.kt, TopIconOrIconOnlyMeasurePolicy and placeLabelAndTopIcon, with ShortNavigationBarItem's
    // paddings.
    private static Size ArrangeShortTop(LayoutChild indicator, LayoutChild label, LayoutChild icon, LayoutChild ripple,
        Size iconSize, Constraints constraints, float progress)
    {
        float indicatorWidth = iconSize.Width + (TopIndicatorHorizontalPadding * 2);
        float indicatorHeight = iconSize.Height + (TopIndicatorVerticalPadding * 2);
        ripple.Measure(Constraints.Tight(new Size(indicatorWidth, indicatorHeight)));
        float animatedWidth = indicatorWidth * progress;
        indicator.Measure(Constraints.Tight(new Size(animatedWidth, indicatorHeight)));
        Size labelSize = label.Measure(new Constraints(0, constraints.MaxWidth, 0,
            Math.Max(0, constraints.MaxHeight - indicatorHeight - IndicatorToLabel)));

        float naturalWidth = Math.Max(MinimumInteractiveSize, Math.Max(labelSize.Width, indicatorWidth));
        float contentHeight = indicatorHeight + IndicatorToLabel + labelSize.Height + (ShortTopItemVerticalPadding * 2);
        Size size = constraints.Constrain(new Size(naturalWidth, Math.Max(MinimumInteractiveSize, contentHeight)));
        // The reference's content is centred in an item taller than it needs (Box(contentAlignment = Center)).
        float top = ((size.Height - contentHeight) / 2) + ShortTopItemVerticalPadding;
        float iconY = top + TopIndicatorVerticalPadding;
        indicator.Place((size.Width - animatedWidth) / 2, top);
        label.Place((size.Width - labelSize.Width) / 2, iconY + iconSize.Height + TopIndicatorVerticalPadding + IndicatorToLabel);
        icon.Place((size.Width - iconSize.Width) / 2, iconY);
        ripple.Place((size.Width - indicatorWidth) / 2, top);
        return size;
    }

    // Source: NavigationItem.kt, StartIconMeasurePolicy and placeLabelAndStartIcon, with ShortNavigationBarItem's paddings.
    private static Size ArrangeStart(LayoutChild indicator, LayoutChild label, LayoutChild icon, LayoutChild ripple,
        Size iconSize, Constraints constraints, float progress)
    {
        Size labelSize = label.Measure(new Constraints(0,
            Math.Max(0, constraints.MaxWidth - iconSize.Width - StartIconToLabel), 0, constraints.MaxHeight));
        float contentWidth = iconSize.Width + StartIconToLabel + labelSize.Width;
        float indicatorWidth = Math.Min(constraints.MaxWidth, contentWidth + (StartIndicatorHorizontalPadding * 2));
        float indicatorHeight = Math.Max(iconSize.Height, labelSize.Height) + (StartIndicatorVerticalPadding * 2);
        ripple.Measure(Constraints.Tight(new Size(indicatorWidth, indicatorHeight)));
        float animatedWidth = indicatorWidth * progress;
        indicator.Measure(Constraints.Tight(new Size(animatedWidth, indicatorHeight)));

        Size size = constraints.Constrain(new Size(Math.Max(MinimumInteractiveSize, indicatorWidth),
            Math.Max(MinimumInteractiveSize, indicatorHeight)));
        float iconX = (size.Width - contentWidth) / 2;
        indicator.Place((size.Width - animatedWidth) / 2, (size.Height - indicatorHeight) / 2);
        label.Place(iconX + iconSize.Width + StartIconToLabel, (size.Height - labelSize.Height) / 2);
        icon.Place(iconX, (size.Height - iconSize.Height) / 2);
        ripple.Place((size.Width - indicatorWidth) / 2, (size.Height - indicatorHeight) / 2);
        return size;
    }
}
