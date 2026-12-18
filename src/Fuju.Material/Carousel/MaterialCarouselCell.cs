using Fuju;

namespace Fuju.Material;

/// <summary>A carousel item's mask: a node as wide as the part of the item that shows, with the item inside it
/// at its full size.</summary>
/// <remarks>
/// <para>
/// Source: carousel/Carousel.kt, <c>Modifier.carouselItem</c>: an item is measured at the strategy's item size and
/// clipped to a mask centred on it. carousel/CarouselItemScope.kt, <c>rememberMaskShape</c>: a shape given to
/// <c>maskClip</c> is made for the mask's size, so the corners stay round where the item is cut.
/// </para>
/// <para>
/// Ours: the mask is the node's own box and the item is placed inside it, where the source keeps the item's box and
/// clips its layer; hit testing, focus and semantics then follow what is seen without further work.
/// </para>
/// </remarks>
internal sealed class MaterialCarouselCell : Layout
{
    private float _itemSize = float.NaN;

    /// <summary>The index of the item.</summary>
    internal int Index { get; }

    /// <param name="index">The index of the item.</param>
    /// <param name="content">The item.</param>
    /// <param name="cornerRadius">The corner radius of the mask.</param>
    /// <param name="masks">Whether the cell can be narrower than its item; a list's card is never cut, and keeps
    /// what it draws outside its box.</param>
    internal MaterialCarouselCell(int index, Node content, float cornerRadius, bool masks)
    {
        Index = index;
        AddChild(content);
        if (!masks)
        {
            return;
        }

        if (cornerRadius > 0)
        {
            ClipShape = new MaskShape(cornerRadius);
        }
        else
        {
            // Source: carousel/Carousel.kt, Carousel: the item's clip shape is the rectangle of its mask.
            ClipsContent = true;
        }
    }

    /// <summary>Sets the width the item inside is measured at, whatever the width of the mask.</summary>
    internal void SetItemSize(float size)
    {
        if (size == _itemSize)
        {
            return;
        }

        _itemSize = size;
        InvalidateLayout();
    }

    /// <inheritdoc/>
    protected override Size Arrange(LayoutChildren children, Constraints constraints)
    {
        float mask = float.IsFinite(constraints.MaxWidth) ? constraints.MaxWidth : _itemSize;
        float item = float.IsNaN(_itemSize) ? mask : _itemSize;
        LayoutChild child = children[0];
        child.Measure(new Constraints(item, item, constraints.MinHeight, constraints.MaxHeight));
        child.Place((mask - item) / 2f, 0);
        return new Size(mask, child.Size.Height);
    }

    // Source: foundation shape/CornerBasedShape.kt and RoundedCornerShape.kt: a corner is no larger than half the
    // shorter side.
    private sealed class MaskShape(float radius) : IShape
    {
        public ShapeOutline Outline(Size size, bool rightToLeft, PathBuilder path) => ShapeOutline.RoundedRect(
            new Rect(0, 0, size.Width, size.Height),
            new CornerRadii(MathF.Min(radius, MathF.Min(size.Width, size.Height) / 2f)));
    }
}
