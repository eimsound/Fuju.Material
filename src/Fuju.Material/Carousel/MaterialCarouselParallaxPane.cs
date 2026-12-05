using Fuju.Graphics;

namespace Fuju.Material;

/// <summary>Clips a carousel item to its mask and moves its content by the parallax distance.</summary>
/// <remarks>The node keeps the item's own size, so keyboard anchors and semantics do not move with the mask; only
/// painting is clipped, as the reference's layer clip is.</remarks>
internal sealed class MaterialCarouselParallaxPane : Node
{
    private float _maskStart;
    private float _maskEnd;
    private float _parallax;

    internal MaterialCarouselParallaxPane(Node content) => AddChild(content);

    internal void SetParallax(in MaterialCarouselParallaxInfo info)
    {
        if (_maskStart.Equals(info.MaskStart) && _maskEnd.Equals(info.MaskEnd) &&
            _parallax.Equals(info.Parallax))
        {
            return;
        }

        _maskStart = info.MaskStart;
        _maskEnd = info.MaskEnd;
        _parallax = info.Parallax;
        InvalidatePaint();
    }

    /// <inheritdoc/>
    protected override void PaintChildren(PaintContext context)
    {
        float width = Bounds.Width;
        if (!(width > 0) || !(_maskEnd > _maskStart))
        {
            return;
        }

        // The reading direction puts the item's logical start at its right edge and turns the content the other way.
        float start = IsRightToLeft ? width - _maskEnd : _maskStart;
        float end = IsRightToLeft ? width - _maskStart : _maskEnd;
        float shift = IsRightToLeft ? -_parallax : _parallax;
        bool masked = start > 0 || end < width;
        if (masked && !context.PushClip(new Rect(start, 0, end - start, Bounds.Height), default))
        {
            return;
        }

        PaintContext.TransformState? transform = shift == 0
            ? null
            : context.PushTransform(shift, 0, 1, 0, 0, subpixel: true);
        base.PaintChildren(context);
        if (transform is { } state)
        {
            context.PopTransform(state);
        }

        if (masked)
        {
            context.PopClip();
        }
    }
}
