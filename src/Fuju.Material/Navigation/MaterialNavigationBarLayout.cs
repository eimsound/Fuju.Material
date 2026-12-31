using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>
/// A navigation bar's row of destinations: NavigationBar.kt's weighted Row for the standard bar, and
/// ShortNavigationBar.kt's EqualWeightContentMeasurePolicy and CenteredContentMeasurePolicy for the short one.
/// </summary>
/// <remarks>
/// Each destination is measured once. Where the reference asks a destination for its intrinsic width and then fixes it,
/// the destination is given the same range instead and takes its natural width within it, which comes to the same size.
/// Ours: the reference also asks for intrinsic heights so that every destination is as tall as the tallest; the
/// destinations' one-line labels make them equal already, and a shorter one is centred.
/// </remarks>
internal sealed class MaterialNavigationBarLayout : Layout
{
    // Source: NavigationBar.kt, NavigationBarItemHorizontalPadding: Arrangement.spacedBy between the standard bar's items.
    private const float TallItemSpacing = 8;

    private readonly bool _tall;
    private readonly bool _centered;
    private readonly float _minHeight;

    public MaterialNavigationBarLayout(Node[] items, bool tall, bool centered)
    {
        _tall = tall;
        _centered = centered && !tall;
        // Source: NavigationBar.kt, NavigationBarHeight (NavigationBarTokens.TallContainerHeight) as the row's and each
        // item's defaultMinSize; ShortNavigationBar.kt, defaultMinSize(NavigationBarTokens.ContainerHeight).
        _minHeight = tall ? MaterialNavigationBar.TallContainerHeight : MaterialNavigationBar.ContainerHeight;
        foreach (Node item in items)
            AddChild(item);
    }

    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        int count = children.Count;
        float minHeight = Math.Min(Math.Max(constraints.MinHeight, _minHeight), constraints.MaxHeight);
        float maxHeight = constraints.MaxHeight;
        float spacing = _tall ? TallItemSpacing : 0;
        float x = 0;
        float height = minHeight;

        if (!constraints.HasBoundedWidth)
        {
            // "If width constraint is not bounded, let item containers widths be as big as they are."
            for (int i = 0; i < count; i++)
                height = Math.Max(height, children[i].Measure(new Constraints(0, float.PositiveInfinity, minHeight, maxHeight)).Height);
            for (int i = 0; i < count; i++)
            {
                children[i].Place(x, (height - children[i].Size.Height) / 2);
                x += children[i].Size.Width + spacing;
            }

            return constraints.Constrain(new Size(Math.Max(0, x - spacing), height));
        }

        float width = constraints.MaxWidth;
        if (_centered)
        {
            // Source: ShortNavigationBar.kt, CenteredContentMeasurePolicy: every item is at least an equal share of the
            // bar less its side padding, a wider one may take up to an equal share of the whole bar, and the padding
            // gives up half of what it took so the items stay centred.
            float padding = CenteredHorizontalPadding(count, width);
            float itemMinWidth = (width - (padding * 2)) / count;
            float itemMaxWidth = width / count;
            for (int i = 0; i < count; i++)
            {
                Size size = children[i].Measure(new Constraints(itemMinWidth, itemMaxWidth, minHeight, maxHeight));
                padding -= (size.Width - itemMinWidth) / 2;
                height = Math.Max(height, size.Height);
            }

            x = padding;
        }
        else
        {
            // Source: NavigationBar.kt, each item weight(1f) of a Row spaced by 8; ShortNavigationBar.kt,
            // EqualWeightContentMeasurePolicy, width / itemsCount each.
            float itemWidth = Math.Max(0, (width - (spacing * (count - 1))) / count);
            for (int i = 0; i < count; i++)
                height = Math.Max(height, children[i].Measure(new Constraints(itemWidth, itemWidth, minHeight, maxHeight)).Height);
        }

        for (int i = 0; i < count; i++)
        {
            children[i].Place(x, (height - children[i].Size.Height) / 2);
            x += children[i].Size.Width + spacing;
        }

        return constraints.Constrain(new Size(width, height));
    }

    // Source: ShortNavigationBar.kt, calculateCenteredContentHorizontalPadding. Ours: not rounded.
    internal static float CenteredHorizontalPadding(int itemsCount, float barWidth)
    {
        if (itemsCount > 6)
            return 0;
        float paddingPercentage = ((100 - (10 * (itemsCount + 3))) / 2f) / 100;
        return paddingPercentage * barWidth;
    }
}
